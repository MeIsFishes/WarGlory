"""Train and evaluate a point-battle imitation policy on complete, disjoint episodes."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing
import json
import math
import os
from pathlib import Path
import random
import tempfile
import time

import numpy as np
import torch

from encoding import CACHE_SCHEMA, CELL_LAYOUT, compatible_encoder
from policy import DECODERS, PointPolicy, collate
from prepare import atomic_json
from replay import REWARD_VERSION

DEFAULT_BATCH_SIZE = 512


def batches(cache, split, batch_size, seed, *, across_shards=True):
    rng = np.random.default_rng(seed)
    files = sorted(cache.glob(split + "-*.npz"))
    if split == "train":
        rng.shuffle(files)
    samples = []
    for shard in files:
        with np.load(shard, allow_pickle=False) as archive:
            data = {key: archive[key] for key in archive.files}
        order = np.arange(len(data["label"]))
        if split == "train":
            rng.shuffle(order)
        for i in order:
            sample = {k: data[k][i] for k in ("label", "value", "query")}
            if "next_label" in data and data["next_label"][i] >= 0:
                sample.update(next_start=int(data["next_start"][i]), next_label=int(data["next_label"][i]))
            for key in ("board", "actors", "tokens", "choices", "effects"):
                lo, hi = data[key + "_offset"][i:i+2]
                sample[key] = data[key][lo:hi]
                if key == "board":
                    sample["board_features"] = data["board_features"][lo:hi]
                if key == "tokens":
                    sample["features"] = data["features"][lo:hi]
                if key == "choices":
                    sample["geometry"] = data["geometry"][lo:hi]
                if key == "effects":
                    sample["effect_features"] = data["effect_features"][lo:hi]
            samples.append(sample)
            if len(samples) == batch_size:
                yield samples
                samples = []
        # Older checkpoints took an optimizer step at every shard boundary.
        if samples and not across_shards:
            yield samples
            samples = []
    if samples:
        yield samples


def prefetched_batches(groups, device, *, upload_stream=None, make_batch=collate):
    cpu = torch.device("cpu")
    use_cuda = device.type == "cuda"

    def prepare_next():
        examples = next(groups, None)
        if examples is None:
            return None
        batch = make_batch(examples, cpu)
        if use_cuda:
            for name, value in batch.items():
                if torch.is_tensor(value):
                    batch[name] = value.pin_memory()
            if upload_stream is not None:
                with torch.cuda.stream(upload_stream):
                    batch = {k: v.to(device, non_blocking=True) if torch.is_tensor(v) else v
                             for k, v in batch.items()}
        return batch

    with ThreadPoolExecutor(max_workers=1, thread_name_prefix="batch-prefetch") as loader:
        pending = loader.submit(prepare_next)
        while (batch := pending.result()) is not None:
            if upload_stream is not None:
                # Wait only for this batch. Its storage must survive work on the consumer stream.
                compute = torch.cuda.current_stream(device)
                compute.wait_stream(upload_stream)
                for value in batch.values():
                    if torch.is_tensor(value):
                        value.record_stream(compute)
            pending = loader.submit(prepare_next)
            if upload_stream is None and device.type != "cpu":
                batch = {name: value.to(device, non_blocking=use_cuda) if torch.is_tensor(value) else value
                         for name, value in batch.items()}
            yield batch


def run_epoch(model, cache, split, expected, device, size, seed, optimizer=None, *, progress=None, across_shards=True):
    start = time.perf_counter()
    model.train(optimizer is not None)
    total = None
    n = 0
    mixed = device.type == "cuda" and optimizer is not None and torch.cuda.is_bf16_supported()
    groups = batches(cache, split, size, seed, across_shards=across_shards)
    with closing(prefetched_batches(groups, device)) as stream:
        for batch in stream:
            with torch.set_grad_enabled(optimizer is not None):
                with torch.autocast(device.type, dtype=torch.bfloat16, enabled=mixed):
                    loss, stats = model.objective(batch)
                if optimizer is not None:
                    optimizer.zero_grad(set_to_none=True)
                    loss.backward()
                    torch.nn.utils.clip_grad_norm_(model.parameters(), 1.)
                    optimizer.step()
            previous = n
            n += len(batch["label"])
            if total is None:
                total = torch.zeros(len(stats), device=device, dtype=torch.float64)
            total += torch.stack(tuple(stats.values())).detach()
            if progress:
                progress(n)
            if optimizer is not None and n // 40000 != previous // 40000:
                print(f"  {n}/{expected} training decisions, {time.perf_counter()-start:.1f}s", flush=True)
    if total is None or n != expected:
        raise ValueError(f"Found {n} decisions for {split}, expected {expected}")
    data = dict(zip(stats, total.tolist(), strict=True))
    if not math.isfinite(data["loss"]):
        raise FloatingPointError("Non-finite training or evaluation loss")
    def ratio(hits, count, empty=None):
        return data[hits] / data[count] if data[count] else empty
    stages = dict(unitCommands=int(data["units"]), correctUnits=int(data["greedyUnits"]),
                  correctLandings=int(data["greedyCells"]), correctActions=int(data["greedyActions"]),
                  landingAfterCorrectUnit=ratio("greedyCells", "greedyUnits"),
                  actionAfterCorrectLanding=ratio("greedyActions", "greedyCells"),
                  landingGivenTeacherUnit=ratio("givenUnitCells", "units"),
                  actionGivenTeacherLanding=ratio("givenCellActions", "units"),
                  multiActionTeacherLandings=int(data["multiple"]),
                  actionGivenMultiActionTeacherLanding=ratio("multipleActions", "multiple"))
    return dict(n=n, loss=data["loss"]/n, exact=data["exact"]/n, commandWithoutPath=data["semantic"]/n,
                actor=data["actor"]/n, kind=data["kind"]/n, nonforcedExact=ratio("discretionary", "choices", 0.),
                nonforcedCount=int(data["choices"]), attackExact=ratio("attack", "attacks", 0.), attacks=int(data["attacks"]),
                healExact=ratio("heal", "heals", 0.), heals=int(data["heals"]), valueMAE=data["error"]/n, stages=stages,
                seconds=time.perf_counter()-start)


def save(path, content):
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as f:
        torch.save(content, f)
    os.replace(f.name, path)


def main(argv=None, report=None, should_stop=None):
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("cache", type=Path)
    cli.add_argument("output", type=Path)
    cli.add_argument("--epochs", type=int, default=2)
    cli.add_argument("--batch-size", type=int, help=f"Defaults to {DEFAULT_BATCH_SIZE} decisions for new runs and the saved size on resume")
    cli.add_argument("--seed", type=int, default=1741)
    cli.add_argument("--lr", type=float, default=0.00035)
    cli.add_argument("--device", default="cuda" if torch.cuda.is_available() else "cpu")
    cli.add_argument("--resume", action="store_true")
    cli.add_argument("--decoder", choices=DECODERS, help="Default: staged for new runs, saved decoder on resume")
    cli.add_argument("--width", type=int, help="Transformer embedding dimension")
    cli.add_argument("--heads", type=int, help="Attention heads per layer")
    cli.add_argument("--layers", type=int, help="Transformer encoder layers")
    args = cli.parse_args(argv)
    if min(args.epochs, args.lr) <= 0 or not math.isfinite(args.lr) or (args.batch_size is not None and args.batch_size < 1):
        cli.error("Positive epochs, batch size and learning rate required")
    torch.set_num_threads(4)
    torch.set_float32_matmul_precision("high")
    torch.backends.mha.set_fastpath_enabled(False)
    torch.manual_seed(args.seed)
    random.seed(args.seed)
    device = torch.device(args.device)
    manifest = json.loads((args.cache / "manifest.json").read_text(encoding="utf8"))
    if (manifest["schema"] != CACHE_SCHEMA or manifest.get("inputLayout") != CELL_LAYOUT or
            manifest.get("trainingRewardVersion") != REWARD_VERSION or not compatible_encoder(manifest["encoderSha256"])):
        raise ValueError("Rebuild the training cache from the original episodes with prepare.py for the current inputs and rewards")
    args.output.mkdir(parents=True, exist_ok=True)
    latest = torch.load(args.output / "latest.pt", map_location=device, weights_only=True) if args.resume else None
    if args.batch_size is None:
        args.batch_size = latest["batchSize"] if latest is not None else DEFAULT_BATCH_SIZE
    across_shards = latest.get("batchAcrossShards", False) if latest is not None else True
    defaults = latest["identity"]["network"] if latest is not None else dict(width=128, heads=4, layers=4)
    settings = {name: defaults[name] if getattr(args, name) is None else getattr(args, name) for name in defaults}
    if min(settings.values()) < 1 or settings["width"] % settings["heads"]:
        cli.error("Width, heads and layers must be positive and width must be divisible by heads")
    if latest is not None and settings != defaults:
        cli.error("Resume must use the architecture stored in the checkpoint")
    version = latest["identity"]["format"] if latest is not None else DECODERS["staged"]
    if args.decoder is not None:
        version = DECODERS[args.decoder]
    model = PointPolicy(len(manifest["vocab"]), **settings, decoder_version=version).to(device)
    optimizer = torch.optim.AdamW(model.parameters(), lr=args.lr, weight_decay=0.01)
    identity = dict(format=version, network=settings, vocab=manifest["vocab"], catalog=manifest["catalog"],
                    trainingBuild=manifest["build"], indexSha256=manifest["indexSha256"],
                    encoderSha256=manifest["encoderSha256"], inputLayout=CELL_LAYOUT,
                    trainingRewardVersion=REWARD_VERSION, splitSeed=manifest["splitSeed"])
    first_weights = model.names.weight.detach().clone()
    history_file = args.output / "metrics.json"
    def decision_progress(phase, epoch, split):
        if report is None:
            return None
        expected = manifest["steps"][split]
        report(phase, workDone=max(0, epoch-1), workTotal=args.epochs, workUnit="epochs", stageEpoch=epoch,
               stageDone=0, stageTotal=expected, stageUnit="decisions")
        return lambda done: report(phase, transient=done<expected, stageDone=done)

    if args.resume:
        if compatible_encoder(latest["identity"].get("encoderSha256")):
            identity["encoderSha256"] = latest["identity"]["encoderSha256"]
        if (latest["identity"] != identity or latest["seed"] != args.seed or latest["batchSize"] != args.batch_size
                or latest["lr"] != args.lr):
            raise ValueError("Resume configuration or dataset differs from checkpoint")
        model.load_state_dict(latest["weights"])
        optimizer.load_state_dict(latest["optimizer"])
        history, best = latest["history"], latest["best"]
        if args.epochs < latest["epoch"]:
            raise ValueError("--epochs is the desired total and is below the saved epoch")
        atomic_json(history_file, history)
    else:
        if any(args.output.iterdir()):
            raise FileExistsError("Run directory is occupied. Use a fresh directory or --resume")
        split = {k: manifest[k] for k in ("indexSha256", "splitSeed", "splits", "steps", "build")}
        if "sources" in manifest:
            split["sources"] = manifest["sources"]
        if "actionKinds" in manifest:
            split["actionKinds"] = manifest["actionKinds"]
        atomic_json(args.output / "split.json", split)
        baseline = run_epoch(model, args.cache, "dev", manifest["steps"]["dev"], device, args.batch_size, args.seed,
                             progress=decision_progress("imitation-baseline", 0, "dev"))
        history = dict(seed=args.seed, torch=str(torch.__version__), device=str(device),
                       gpu=torch.cuda.get_device_name(device) if device.type == "cuda" else None,
                       parameters=sum(p.numel() for p in model.parameters()), batchSize=args.batch_size,
                       lr=args.lr, network=settings, decoder=next(k for k, v in DECODERS.items() if v == version),
                       baseline=baseline, epochs=[])
        best = -1.
        print("Untrained development baseline", json.dumps(baseline), flush=True)
        atomic_json(history_file, history)
    for epoch in range(len(history["epochs"])+1, args.epochs+1):
        if should_stop and should_stop():
            return "stopped"
        train = run_epoch(model, args.cache, "train", manifest["steps"]["train"], device,
                          args.batch_size, args.seed + epoch, optimizer,
                          progress=decision_progress("imitating", epoch, "train"), across_shards=across_shards)
        dev = run_epoch(model, args.cache, "dev", manifest["steps"]["dev"], device, args.batch_size, args.seed,
                        progress=decision_progress("imitation-validating", epoch, "dev"), across_shards=across_shards)
        delta = (model.names.weight.detach() - first_weights).norm().item()
        if not math.isfinite(delta) or delta == 0:
            raise ValueError("No finite parameter update")
        history["epochs"].append(dict(epoch=epoch, train=train, dev=dev, embeddingUpdateNorm=delta))
        payload = dict(identity=identity, weights=model.state_dict(), epoch=epoch)
        if dev["exact"] > best:
            best = dev["exact"]
            history["bestEpoch"] = epoch
            save(args.output / "best.pt", payload)
        save(args.output / "latest.pt", dict(**payload, seed=args.seed, optimizer=optimizer.state_dict(),
                                            lr=args.lr, batchSize=args.batch_size, batchAcrossShards=across_shards,
                                            history=history, best=best))
        atomic_json(history_file, history)
        print("Epoch", epoch, json.dumps(dev), flush=True)
        if report:
            stages = dev["stages"]
            commands = stages["unitCommands"]
            report("imitation-saved", workDone=epoch, workTotal=args.epochs, stageTotal=0,
                   accuracy=dev["exact"], devSamples=dev["n"], devLoss=dev["loss"],
                   unitAccuracy=stages["correctUnits"] / commands if commands else None,
                   actionKindAccuracy=dev["kind"], bestAccuracy=best, bestEpoch=history["bestEpoch"])
    return "finished"


if __name__ == "__main__":
    main()
