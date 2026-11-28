"""Train a staged policy against a frozen copy or the initial policy in the Windows simulator."""
import argparse
from contextlib import contextmanager
import gzip
import math
import os
from pathlib import Path
import shutil
import tempfile
import time

import numpy as np
import orjson
import torch
from torch.nn import functional as F

from encoding import CELL_LAYOUT, compatible_encoder, encoder_sha256
from infer import Policy, finish_pairs
from policy import collate
from ppo_rollouts import RolloutPolicy, collect_games, receipt_file
from prepare import atomic_json, digest
from replay import LIVE_SCHEMA, REWARD_VERSION, decision_steps, discard_match_replays, policy_command
from train import save


def add_returns(steps, final_value, gae_lambda):
    """GAE on own decisions. The boundary is the outcome or the critic's value at the cutoff."""
    next_value = final_value
    trace = 0.
    for step in reversed(steps):
        delta = step["reward"] + next_value - step["oldValue"]
        trace = delta + gae_lambda * trace
        step["advantage"] = trace
        step["return"] = step["oldValue"] + trace
        next_value = step["oldValue"]
    return steps


def assemble(policy, folder, episodes, gae_lambda, build, opponent_sha):
    """Read each recorded trajectory once to encode its decisions and the rewards emitted by the Player."""
    samples, matches = [], []
    for side, seed, counts in episodes:
        directory = folder / f"side-{side}"
        receipts_path = receipt_file(directory, seed)
        receipts = iter(orjson.loads(receipts_path.read_bytes()))
        trajectory, step_rewards, kill_totals = [], {}, [0., 0.]
        with gzip.open(directory / f"episode-{seed}.jsonl.gz", "rb") as src:
            header, initial = orjson.loads(next(src)), orjson.loads(next(src))
            provenance = dict(side=side, modelSha256=policy.sha, opponentSha256=opponent_sha)
            if (header["schema"] != LIVE_SCHEMA or header["trainingRewardVersion"] != REWARD_VERSION or
                    header["seed"] != seed or header["build"] != build or header["policy"] != provenance):
                raise ValueError(f"Unexpected PPO trajectory for seed {seed}, side {side}")
            game = policy.episode(initial)
            for before, step in decision_steps(src, initial):
                if step["type"] == "end":
                    break
                if step["player"] == side:
                    entry = next(receipts, None)
                    if (entry is None or (entry["seed"], entry["side"], entry["revision"]) != (seed, side, step["before"])
                            or entry["action"] != policy_command(before, step["action"])):
                        raise ValueError("Missing or mismatched live PPO decision")
                    sample, _ = game.encode(before, step["legal"], step["action"])
                    sample.update(oldLogP=entry["oldLogP"], oldValue=entry["oldValue"], reward=0.)
                    trajectory.append(sample)
                rewards = step["rewards"]
                if any(rewards):
                    step_rewards[str(step["before"])] = rewards
                    for player in (0, 1):
                        kill_totals[player] += rewards[player]
                    if trajectory:
                        trajectory[-1]["reward"] += rewards[side]
        terminal = step["rewards"]
        if (step["status"] not in ("completed", "truncated") or (step["status"] == "completed") != (terminal is not None)
                or step["actions"] != sum(counts) or len(trajectory) != counts[side] or next(receipts, None) is not None):
            raise ValueError(f"Incomplete PPO trajectory for seed {seed}, side {side}")
        if trajectory:
            final_value = terminal[side] if terminal is not None else policy.cutoff_value(game, before, side)
            samples.extend(add_returns(trajectory, final_value, gae_lambda))
        matches.append(dict(seed=seed, side=side, first=initial["first"], orientation=initial["orientation"],
                            openingSha256=digest(orjson.dumps(initial, option=orjson.OPT_SORT_KEYS)), build=header["build"],
                            status=step["status"], winner=step["winner"], reason=step["reason"], rounds=step["roundsStarted"],
                            actions=step["actions"], modelActions=counts[side], recordedSchema=header["schema"],
                            stepRewards=step_rewards, recordedRewards=terminal, terminalRewards=terminal,
                            rewards=[a+b for a, b in zip(kill_totals, terminal or (0, 0), strict=True)]))
        receipts_path.unlink()
        print(f"seed {seed} model side {side}: {step['status']} winner {step['winner']}, "
              f"round {step['roundsStarted']}, {counts[side]} policy decisions", flush=True)
    if not samples:
        raise ValueError("Empty PPO rollout")
    return samples, matches


def update(policy, samples, previous_optimizer, device, settings, seed, report=None):
    model = policy.model.to(device)
    model.eval()  # Same attention/dropout behavior as the frozen sampler, with gradients enabled below.
    optimizer = torch.optim.AdamW(model.parameters(), lr=settings["lr"], weight_decay=0.)
    if previous_optimizer is not None:
        optimizer.load_state_dict(torch.load(previous_optimizer, map_location=device, weights_only=True))
    size = settings["batchSize"]
    batches = (len(samples) + size - 1) // size
    def progress(unit, done, epoch=0):
        if report:
            report("optimizing", transient=0<done<batches, stageUnit=unit, stageDone=done, stageTotal=batches,
                   stageEpoch=epoch, stageEpochs=settings["epochs"])

    action_noise = settings["actionNoise"]
    def tensor(key):
        return torch.tensor([s[key] for s in samples], dtype=torch.float32, device=device)
    old_logp = tensor("oldLogP")
    advantages, returns = tensor("advantage"), tensor("return")
    advantages = (advantages - advantages.mean()) / advantages.std(unbiased=False).clamp_min(1e-6)
    before = {k:p.detach().clone() for k,p in model.named_parameters()}
    rng = np.random.default_rng(seed)
    n, updates = 0, 0
    totals = np.zeros(4, dtype=np.float64)
    for epoch in range(1, settings["epochs"]+1):
        progress("optimizer-batches", 0, epoch)
        order = rng.permutation(len(samples))
        epoch_kl, epoch_n = 0., 0
        for start in range(0, len(order), size):
            ids = order[start:start+size]
            batch = collate([samples[i] for i in ids], device)
            index = torch.as_tensor(ids, device=device)
            logp, value = model.policy_logprob(batch, action_noise)
            diff = logp - old_logp[index]
            ratio = diff.exp()
            clipped = ratio.clamp(1-settings["clip"], 1+settings["clip"])
            pg = -torch.minimum(ratio * advantages[index], clipped * advantages[index]).mean()
            value_loss = F.smooth_l1_loss(value, returns[index])
            loss = pg + settings["valueWeight"] * value_loss
            if not torch.isfinite(loss):
                raise FloatingPointError("Nonfinite PPO update")
            with torch.no_grad():
                kl = (ratio - 1 - diff).mean().item()
                clip_fraction = ((ratio - 1).abs() > settings["clip"]).float().mean().item()
            optimizer.zero_grad(set_to_none=True)
            loss.backward()
            torch.nn.utils.clip_grad_norm_(model.parameters(), 0.5, error_if_nonfinite=True)
            optimizer.step()
            updates += 1
            totals += len(ids) * np.asarray([pg.item(), value_loss.item(), kl, clip_fraction])
            n += len(ids)
            epoch_kl += kl * len(ids)
            epoch_n += len(ids)
            progress("optimizer-batches", start//size+1, epoch)
        if epoch_kl / epoch_n > settings["targetKL"]:
            break
    with torch.no_grad():
        delta = {k:(v - before[k]).square().sum().item() for k,v in model.named_parameters()}
    change = math.sqrt(sum(delta.values()))
    actor_change = math.sqrt(sum(v for k,v in delta.items() if k.startswith(("actor.", "destination.", "command."))))
    if not math.isfinite(change) or actor_change <= 0:
        raise FloatingPointError("No finite policy-head update")
    stats = dict(zip(("policyLoss", "valueLoss", "approxKL", "clipFraction"), (totals/n).tolist(), strict=True))
    stats.update(samples=len(samples), optimizedDecisions=n, gradientSteps=updates, parameterChangeL2=change,
                 updateDevice=str(device), cudnnTF32=torch.backends.cudnn.allow_tf32 if device.type == "cuda" else None,
                 policyHeadsChangeL2=actor_change)
    return optimizer, stats


def snapshot(root, generation):
    return root / f"round-{generation:03}" / "policy.pt" if generation else root / "initial.pt"


def verify_checkpoint(folder, stats):
    if (digest((folder / "policy.pt").read_bytes()) != stats["checkpointSha256"] or
            digest((folder / "optimizer.pt").read_bytes()) != stats["optimizerSha256"]):
        raise ValueError(f"Invalid checkpoint in {folder}")


def retire_checkpoint(root, stats):
    if stats.get("checkpointRetention") == "latest":
        policy = snapshot(root, stats["generation"])
        policy.unlink(missing_ok=True)
        policy.with_name("optimizer.pt").unlink(missing_ok=True)


def initialize_checkpoint(source, target):
    # Freeze the source once, including when latest.pt is replaced during another training run.
    shutil.copyfile(source, target)
    policy = Policy(target, "cpu")
    if policy.identity["format"] != 2:
        raise ValueError("Self-play requires a staged checkpoint")
    if policy.transferred or policy.identity.get("trainingRewardVersion") != REWARD_VERSION:
        identity = dict(policy.identity, trainingRewardVersion=REWARD_VERSION)
        method = "release_history_transfer" if policy.transferred else "reward_transfer"
        save(target, dict(identity=identity, weights=policy.model.state_dict(),
                          training=dict(method=method, sourceSha256=policy.sha)))
    return policy.sha


def current_experiment(config):
    return (config.get("format") == 2 and config.get("inputLayout") == CELL_LAYOUT and
            config.get("trainingRewardVersion") == REWARD_VERSION and compatible_encoder(config.get("encoderSha256")))


def train_round(root, player, config, generation, device, seed, pairs, skipped_seeds=0, report=None, *, rollout_device=None):
    started = time.perf_counter()
    parent = generation - 1
    opponent_id = parent if parent % 2 == 0 else 0
    checkpoint, opponent_path = snapshot(root, parent), snapshot(root, opponent_id)
    settings = config["ppo"]
    rollout_device = torch.device(rollout_device or device)
    model_sha, opponent_sha = digest(checkpoint.read_bytes()), digest(opponent_path.read_bytes())
    sample_seed = config["randomSeed"] + generation
    last_completed = -1
    def progress(completed, active, decisions):
        nonlocal last_completed
        report("playing", transient=completed == last_completed, generation=generation, game=min(completed+1, 2*pairs),
               roundGames=2*pairs, roundCompleted=completed, activeGames=active, gameDecisions=decisions, stageTotal=0)
        last_completed = completed

    with tempfile.TemporaryDirectory(prefix=f".round-{generation:03}-", dir=root) as temporary:
        staging = Path(temporary)
        folder = staging / "games"
        episodes, rollout_stats = collect_games(player, folder, seed, pairs, checkpoint, opponent_path, model_sha,
                                                 opponent_sha, sample_seed, rollout_device, settings["actionNoise"],
                                                 progress if report else None)
        if report:
            report("assembling", roundCompleted=len(episodes), activeGames=0)
        learner = RolloutPolicy(checkpoint, sample_seed, device=rollout_device, action_noise=settings["actionNoise"])
        if learner.sha != model_sha:
            raise ValueError("Learner checkpoint changed during collection")
        learner.prepare_rollout()
        samples, matches = assemble(learner, folder, episodes, settings["lambda"], config["build"], opponent_sha)
        finish_pairs(folder, matches, seed, pairs, model_sha, opponent_sha, verify=False)
        learner.rollout = None
        previous_optimizer = checkpoint.with_name("optimizer.pt") if generation > 1 else None
        if report:
            report("optimizing")
        optimizer, stats = update(learner, samples, previous_optimizer, device, settings, sample_seed, report)
        inference = dict(identity=learner.identity, weights=learner.model.state_dict(),
                         training=dict(method="PPO", generation=generation, parentSha256=learner.sha, opponentSha256=opponent_sha))
        save(staging / "policy.pt", inference)
        save(staging / "optimizer.pt", optimizer.state_dict())
        done = [m for m in matches if m["status"] == "completed"]
        wins = sum(m["winner"] == m["side"] for m in done)
        values = [m["rewards"][m["side"]] for m in done]
        stats.update(generation=generation, checkpointRetention="latest", actionNoise=settings["actionNoise"], parentSha256=learner.sha,
                     opponentGeneration=opponent_id, opponentSha256=opponent_sha,
                     checkpointSha256=digest((staging/"policy.pt").read_bytes()), optimizerSha256=digest((staging/"optimizer.pt").read_bytes()),
                     firstSeed=seed, pairs=pairs, completed=len(done), truncated=len(matches)-len(done),
                     wins=wins, losses=len(done)-wins, meanScore=sum(values)/len(values) if values else None,
                     modelDecisions=sum(m["modelActions"] for m in matches), rolloutDevice=str(rollout_device),
                     seconds=time.perf_counter()-started)
        stats.update(rollout_stats)
        if skipped_seeds:
            stats["skippedOpeningSeeds"] = skipped_seeds
        atomic_json(staging / "metrics.json", stats)
        published = snapshot(root, generation).parent
        staging.rename(published)
        discard_match_replays(published / "games")
    print("PPO round", orjson.dumps(stats).decode(), flush=True)
    return stats


@contextmanager
def lock_output(root):
    """Keep CLI and editor writers mutually exclusive, including after a crash."""
    root.mkdir(parents=True, exist_ok=True)
    with (root / ".training.lock").open("a+b") as lock:
        lock.seek(0)
        try:
            if os.name == "nt":
                import msvcrt
                msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
            else:
                import fcntl
                fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError as exc:
            raise RuntimeError(f"Another training process is using {root}") from exc
        yield  # Closing the handle releases the OS lock.


def main(argv=None, report=None, should_stop=None):
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("checkpoint", type=Path)
    cli.add_argument("player", type=Path)
    cli.add_argument("output", type=Path)
    budget = cli.add_mutually_exclusive_group()
    budget.add_argument("--iterations", type=int, default=3, help="Desired total number of complete PPO generations")
    budget.add_argument("--total-games", type=int, help="Cumulative game count including completed generations (even)")
    budget.add_argument("--additional-games", type=int, help="New games to play from the last published generation (even)")
    cli.add_argument("--pairs", type=int, help="Paired openings per training generation (default: 12)")
    cli.add_argument("--seed", type=int, help="First training opening (default: 20281000)")
    cli.add_argument("--opening-floor", type=int, default=0,
                     help="Start new openings at or above this seed, e.g. beyond old evaluation ranges")
    cli.add_argument("--random-seed", type=int)
    cli.add_argument("--epochs", type=int)
    cli.add_argument("--batch-size", type=int)
    cli.add_argument("--lr", type=float)
    cli.add_argument("--clip", type=float)
    cli.add_argument("--action-noise", type=float, help="Uniform legal exploration per choice in [0, 1); new runs default to 0.05")
    cli.add_argument("--value-weight", type=float)
    cli.add_argument("--target-kl", type=float)
    cli.add_argument("--gae-lambda", type=float)
    cli.add_argument("--device", choices=("cpu","cuda"), default="cuda" if torch.cuda.is_available() else "cpu")
    cli.add_argument("--rollout-device", choices=("cpu","cuda"),
                     help="Device for both self-play policies (defaults to --device)")
    cli.add_argument("--resume", action="store_true")
    args = cli.parse_args(argv)
    root = args.output.resolve()
    if args.resume:
        if not (root / "config.json").is_file():
            raise FileNotFoundError(f"No saved training configuration in {root}")
        if not current_experiment(orjson.loads((root / "config.json").read_bytes())):
            raise ValueError("Input or reward version changed. Start a new experiment from the last staged policy.pt.")
    with lock_output(root):
        return run(args, root, report, should_stop)


def run(args, root, report, should_stop):
    player = args.player.resolve(strict=True)
    cfg_path = root / "config.json"
    old = orjson.loads(cfg_path.read_bytes()) if args.resume else {}
    def setting(value, source, key, default):
        return source.get(key, default) if value is None else value
    args.pairs = setting(args.pairs, old, "pairs", 12)
    args.seed = setting(args.seed, old, "firstSeed", 20281000)
    args.random_seed = setting(args.random_seed, old, "randomSeed", 31415)
    previous = old.get("ppo", {})
    if args.resume:
        previous.setdefault("actionNoise", 0.)
    settings = dict(epochs=setting(args.epochs, previous, "epochs", 2),
                    batchSize=setting(args.batch_size, previous, "batchSize", 128),
                    lr=setting(args.lr, previous, "lr", 0.000015),
                    clip=setting(args.clip, previous, "clip", 0.2),
                    actionNoise=setting(args.action_noise, previous, "actionNoise", 0.05),
                    valueWeight=setting(args.value_weight, previous, "valueWeight", 0.5),
                    targetKL=setting(args.target_kl, previous, "targetKL", 0.025), gamma=1.)
    settings["lambda"] = setting(args.gae_lambda, previous, "lambda", 0.97)
    if (min(args.iterations, args.pairs) < 1 or not 0 <= args.seed < 2**31
            or not 0 <= args.opening_floor < 2**31 or args.random_seed < 0):
        raise ValueError("Invalid training budget or seed range")
    games = args.total_games if args.total_games is not None else args.additional_games
    if games is not None and (games < 2 or games % 2):
        raise ValueError("The game budget must be positive and even for paired openings")
    requested_pairs = games // 2 if games is not None else args.pairs * args.iterations
    if not args.resume and max(args.seed, args.opening_floor) + requested_pairs > 2**31:
        raise ValueError("Training openings exceed the simulator seed range")
    if not 0 <= settings["actionNoise"] < 1:
        raise ValueError("Action noise must be in [0, 1)")
    if (not all(math.isfinite(v) for v in settings.values()) or min(settings["epochs"], settings["batchSize"]) < 1
            or min(settings["lr"], settings["targetKL"]) <= 0 or settings["valueWeight"] < 0
            or not 0 < settings["clip"] < 1 or not 0 <= settings["lambda"] <= 1):
        raise ValueError("Invalid PPO parameters")
    if "cuda" in (args.device, args.rollout_device) and not torch.cuda.is_available():
        raise ValueError("CUDA is unavailable in this Python environment")
    config = dict(format=2, inputLayout=CELL_LAYOUT, encoderSha256=encoder_sha256(), trainingRewardVersion=REWARD_VERSION,
                  pairs=args.pairs, firstSeed=args.seed,
                  randomSeed=args.random_seed, build=orjson.loads(player.with_name("simulation-build.json").read_bytes()),
                  ppo=settings)
    if args.resume:
        source_sha = digest(args.checkpoint.read_bytes())
        config.update(sourceSha256=old["sourceSha256"], initialSha256=old["initialSha256"], encoderSha256=old["encoderSha256"])
        if source_sha not in (config["sourceSha256"], config["initialSha256"]) or old != config:
            raise ValueError("Resume source, simulator, seeds or optimizer settings differ")
    else:
        if any(p.name != ".training.lock" for p in root.iterdir()):
            raise FileExistsError("Use a fresh output folder or --resume for a completed generation")
        with tempfile.TemporaryDirectory(dir=root) as staging:
            seed_file = Path(staging) / "initial.pt"
            source_sha = initialize_checkpoint(args.checkpoint, seed_file)
            config.update(sourceSha256=source_sha, initialSha256=digest(seed_file.read_bytes()))
            seed_file.replace(snapshot(root, 0))
        atomic_json(cfg_path,config)
    if digest(snapshot(root,0).read_bytes()) != config["initialSha256"]:
        raise ValueError("Seed checkpoint digest mismatch")
    torch.set_float32_matmul_precision("highest")
    # The optimizer uses the same FP32 settings as the sampling processes.
    torch.backends.cudnn.allow_tf32 = False
    device = torch.device(args.device)
    history = []
    completed_pairs = 0
    next_seed = args.seed
    folders = sorted(root.glob("round-*"), key=lambda p:int(p.name.split("-")[1]))
    for folder in folders:
        stats = orjson.loads((folder/"metrics.json").read_bytes())
        gen = len(history)+1
        opponent_id = stats["opponentGeneration"]
        skipped = stats.get("skippedOpeningSeeds", 0)
        if (folder != snapshot(root,gen).parent or stats["generation"] != gen or
                not isinstance(skipped, int) or skipped < 0 or stats["firstSeed"] != next_seed + skipped or
                not 1 <= stats["pairs"] <= args.pairs or stats["firstSeed"] + stats["pairs"] > 2**31 or
                stats["completed"] + stats["truncated"] != 2 * stats["pairs"] or
                not 0 <= opponent_id < gen or
                stats["opponentSha256"] != (history[opponent_id-1]["checkpointSha256"] if opponent_id else config["initialSha256"]) or
                stats["parentSha256"] != (history[-1]["checkpointSha256"] if history else config["initialSha256"])):
            raise ValueError("Invalid stored generation chain")
        if folder == folders[-1] or stats.get("checkpointRetention") != "latest":
            verify_checkpoint(folder, stats)
        history.append(stats)
        completed_pairs += stats["pairs"]
        next_seed = stats["firstSeed"] + stats["pairs"]
    if args.additional_games is not None:
        requested_pairs += completed_pairs
    elif args.total_games is None:
        if len(history) > args.iterations:
            raise ValueError("Generation count is smaller than the completed history")
        requested_pairs = completed_pairs + (args.iterations - len(history)) * args.pairs
    if requested_pairs < completed_pairs or max(next_seed, args.opening_floor) + (requested_pairs - completed_pairs) > 2**31:
        raise ValueError("Game budget precedes the completed history or exceeds the simulator seed range")
    # A process may have exited after publishing a generation and before retiring its predecessor.
    for stats in history[:-1]:
        retire_checkpoint(root, stats)
    if report:
        report("ready", generation=len(history), savedGeneration=len(history), savedGames=2*completed_pairs,
               startGames=2*completed_pairs, targetGames=2*requested_pairs)
    while completed_pairs < requested_pairs:
        if should_stop and should_stop():
            break
        pairs = min(args.pairs, requested_pairs - completed_pairs)
        first_seed = max(next_seed, args.opening_floor)
        stats = train_round(root, player, config, len(history)+1, device, first_seed, pairs, first_seed-next_seed, report,
                            rollout_device=args.rollout_device)
        if history:
            retire_checkpoint(root, history[-1])
        history.append(stats)
        next_seed = first_seed + pairs
        completed_pairs += pairs
        atomic_json(root/"summary.json",dict(config=config, rounds=history))
        if report:
            report("saved", savedGeneration=len(history), savedGames=2*completed_pairs, stageTotal=0, wins=stats["wins"],
                   losses=stats["losses"], truncated=stats["truncated"], meanScore=stats["meanScore"])
    if args.resume:
        atomic_json(root/"summary.json",dict(config=config, rounds=history))
    return "finished" if completed_pairs == requested_pairs else "stopped"


if __name__ == "__main__":
    main()
