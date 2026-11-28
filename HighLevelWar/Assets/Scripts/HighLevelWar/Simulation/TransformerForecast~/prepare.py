"""Convert audited point episodes into shuffled-by-episode training shards."""
import argparse
from collections import Counter
from concurrent.futures import ProcessPoolExecutor
import gzip
import hashlib
import json
import os
from pathlib import Path
import random
import tempfile

import numpy as np
import orjson

from encoding import CACHE_SCHEMA, CELL_LAYOUT, Episode, encoder_sha256, vocabulary
from replay import REWARD_VERSION, TRAINING_REPLAY_SCHEMAS, decision_steps, verify_files


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def atomic_json(path, data):
    with tempfile.NamedTemporaryFile(mode="w", dir=path.parent, delete=False, encoding="utf8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")
    os.replace(f.name, path)


def convert(job):
    folder, dest, records, vocab, build, catalog = job
    samples = []
    kinds = Counter()
    audited = verify_files([folder / r["file"] for r in records])
    for record, checked in zip(records, audited, strict=True):
        if (any(record[k] != checked[k] for k in ("seed", "status", "winner", "rewards", "actions")) or
                checked.get("trainingRewardVersion") != REWARD_VERSION or checked["trainingRewards"] is None or
                record.get("trainingRewardVersion") not in (None, 2, REWARD_VERSION) or
                (record.get("trainingRewardVersion") == REWARD_VERSION and
                 any(record.get(key) != checked[key] for key in ("trainingRewards", "terminalRewards", "stepRewards")))):
            raise ValueError("Training targets disagree with the verified replay")
        raw = (folder / record["file"]).read_bytes()
        if digest(raw) != record["sha256"]:
            raise ValueError(f"Wrong episode hash for {record['seed']}")
        lines = iter(gzip.decompress(raw).splitlines())
        header, initial = orjson.loads(next(lines)), orjson.loads(next(lines))
        if header.get("policy") is not None:
            raise ValueError("Model-controlled episodes cannot be used as teacher demonstrations")
        if (header["schema"] not in TRAINING_REPLAY_SCHEMAS or header["seed"] != record["seed"] or header["build"] != build or
                initial["catalog"] != catalog):
            raise ValueError("Episode header or catalog disagrees with its batch")
        game = Episode(initial, vocab)
        remaining = checked["trainingRewards"].copy()
        executed = 0
        for before, step in decision_steps(lines, initial):
            if step["type"] == "end":
                if (step["status"] != "completed" or step["actions"] != executed or
                        step["rewards"] != record["rewards"] or executed != record["actions"]):
                    raise ValueError("Episode termination disagrees with audited index")
                if not np.allclose(remaining, checked["terminalRewards"], rtol=0, atol=1e-10):
                    raise ValueError("Kill rewards do not reconcile with the outcome")
                if next(lines, None) is not None:
                    raise ValueError("Trailing episode records")
                break
            executed += 1
            value = remaining[before["player"]]
            rewards = checked["stepRewards"].get(str(step["before"]))
            if rewards:
                for side in (0, 1):
                    remaining[side] -= rewards[side]
            if step["action"]["kind"] == "Defer":
                continue
            sample, _ = game.encode(before, step["legal"], step["action"])
            sample["value"] = value
            kinds[step["action"]["kind"]] += 1
            samples.append(sample)
        else:
            raise ValueError("Missing terminal record")
    arrays = {}
    for key in ("board", "board_features", "actors", "tokens", "features", "choices", "geometry", "effects", "effect_features"):
        arrays[key] = np.concatenate([s[key] for s in samples])
    for key in ("board", "actors", "tokens", "choices", "effects"):
        arrays[key + "_offset"] = np.cumsum([0] + [len(s[key]) for s in samples], dtype=np.int32)
    arrays["label"] = np.asarray([s["label"] for s in samples], dtype=np.int32)
    arrays["next_start"] = np.asarray([s.get("next_start", len(s["choices"])) for s in samples], dtype=np.int32)
    arrays["next_label"] = np.asarray([s.get("next_label", -1) for s in samples], dtype=np.int32)
    arrays["query"] = np.asarray([s["query"] for s in samples], dtype=np.int32)
    arrays["value"] = np.asarray([s["value"] for s in samples], dtype=np.float32)
    with tempfile.NamedTemporaryFile(dir=dest.parent, delete=False) as f:
        np.savez_compressed(f, **arrays)
    os.replace(f.name, dest)
    return dest.name.split("-", 1)[0], len(samples), kinds


def main(argv=None, report=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dataset", type=Path)
    parser.add_argument("cache", type=Path)
    parser.add_argument("--dev-games", type=int, default=200)
    parser.add_argument("--seed", type=int, default=7241)
    parser.add_argument("--workers", type=int, default=6)
    parser.add_argument("--extra-training", type=Path, help="Add a second teacher batch entirely to training")
    parser.add_argument("--split-from", type=Path, help="Require the same base episode split as a previous run")
    args = parser.parse_args(argv)
    root, cache = args.dataset.resolve(), args.cache.resolve()
    index = (root / "audit/episodes-index.jsonl").read_bytes()
    records = [orjson.loads(line) for line in index.splitlines()]
    if len({r["seed"] for r in records}) != len(records) or not 0 < args.dev_games < len(records):
        raise ValueError("Invalid episode split")
    records.sort(key=lambda r: r["seed"])
    random.Random(args.seed).shuffle(records)
    build = orjson.loads((root / "audit/simulation-build.json").read_bytes())
    with gzip.open(root / "episodes" / records[args.dev_games]["file"], "rb") as f:
        if orjson.loads(next(f))["schema"] not in TRAINING_REPLAY_SCHEMAS:
            raise ValueError("教师回放缺少行动前攻击预览，请用新版模拟器重新采集教师对局。")
        catalog = orjson.loads(next(f))["catalog"]
    vocab = vocabulary(catalog)
    dev, train = records[:args.dev_games], records[args.dev_games:]
    if args.split_from:
        frozen = orjson.loads(args.split_from.read_bytes())
        if (frozen["indexSha256"] != digest(index) or frozen["build"] != build or
                frozen["splits"] != {"dev": [r["seed"] for r in dev], "train": [r["seed"] for r in train]}):
            raise ValueError("The base training or development seeds differ from the frozen split")
    groups = [("dev", root, dev), ("train", root, train)]
    sources = [dict(name=root.name, indexSha256=digest(index), games=len(records))]
    if args.extra_training:
        extra = args.extra_training.resolve()
        extra_index = (extra / "audit/episodes-index.jsonl").read_bytes()
        extra_rows = [orjson.loads(line) for line in extra_index.splitlines()]
        all_seeds = [r["seed"] for r in records + extra_rows]
        if (not extra_rows or len(set(all_seeds)) != len(all_seeds) or
                orjson.loads((extra / "audit/simulation-build.json").read_bytes()) != build):
            raise ValueError("Extra training batch has overlapping seeds or a different teacher build")
        extra_rows.sort(key=lambda r: r["seed"])
        random.Random(args.seed + 1).shuffle(extra_rows)
        groups.append(("train", extra, extra_rows))
        sources.append(dict(name=extra.name, indexSha256=digest(extra_index), games=len(extra_rows)))
    fingerprint = sources[0]["indexSha256"] if len(sources) == 1 else digest(
        "\n".join(s["indexSha256"] for s in sources).encode("ascii"))
    manifest = dict(schema=CACHE_SCHEMA, inputLayout=CELL_LAYOUT, trainingRewardVersion=REWARD_VERSION,
                    build=build, vocab=vocab, catalog=catalog,
                    indexSha256=fingerprint, sources=sources, splitSeed=args.seed, splits={}, steps={},
                    encoderSha256=encoder_sha256())
    cache.mkdir(parents=True, exist_ok=True)
    marker = cache / "manifest.json"
    if marker.exists() or any(cache.iterdir()):
        raise FileExistsError("Use a fresh cache directory or reuse a finished cache with train.py")
    jobs = []
    for split, source, rows in groups:
        split_seeds = manifest["splits"].setdefault(split, [])
        offset = len(split_seeds)
        split_seeds.extend(r["seed"] for r in rows)
        for start in range(0, len(rows), 4):
            name = f"{split}-{offset+start:05}.npz"
            jobs.append((source / "episodes", cache / name, rows[start:start+4], vocab, build, catalog))
    total = 0
    kinds = {"dev": Counter(), "train": Counter()}
    if report:
        report("preparing-imitation", workDone=0, workTotal=len(jobs), workUnit="shards")
    with ProcessPoolExecutor(max_workers=args.workers) as pool:
        for n, (split, count, counts) in enumerate(pool.map(convert, jobs), 1):
            total += count
            manifest["steps"][split] = manifest["steps"].get(split, 0) + count
            kinds[split].update(counts)
            if n % 10 == 0 or n == len(jobs):
                print(f"Encoded {n}/{len(jobs)} shards, {total} decisions", flush=True)
            if report:
                report("preparing-imitation", transient=n<len(jobs), workDone=n)
    if any(not manifest["steps"].get(split) or sum(kinds[split].values()) != manifest["steps"][split] for split in kinds):
        raise ValueError("Encoded step count mismatch")
    manifest["actionKinds"] = kinds
    atomic_json(marker, manifest)
    print(manifest["steps"], flush=True)


if __name__ == "__main__":
    main()
