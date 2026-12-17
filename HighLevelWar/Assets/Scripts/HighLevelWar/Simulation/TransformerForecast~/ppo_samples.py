"""Encode a published PPO game on the CPU using its recorded decisions and rewards."""
import gzip

import numpy as np
import orjson

from encoding import TERRAIN_COLUMNS, WINDOW_SIDE
from prepare import digest
from replay import LIVE_SCHEMA, REWARD_VERSION, decision_steps, policy_command, policy_episode, receipt_file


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


def prepare_terrain(trajectory, game):
    """Share each immutable feature prefix once per episode before crossing the process boundary."""
    windows = {}

    def split(sample, name, field, window, kinds):
        n = len(kinds)
        if window not in windows:
            # Preserve the batch's x, y, terrain, objective ordering across maps.
            x, y = sample[name][:n, 2:].astype(np.int64).T
            keys = (x * (1 << 32) + y) * (2 * len(TERRAIN_COLUMNS)) + kinds
            windows[window] = keys, sample[field][:n].copy()
        sample[name + "_terrain"] = windows[window]
        sample[field] = sample[field][n:].copy()

    for sample in trajectory:
        split(sample, "board", "board_features", None, game.terrain_kinds)
        indices = sample.pop("terrain_indices", None)
        if indices is not None:
            split(sample, "tokens", "features", indices.tobytes(), (indices - 1) // WINDOW_SIDE**2)


def encode_episode(folder, episode, identity, model_sha, opponent_sha, build, gae_lambda):
    side, seed, counts = episode
    directory = folder / f"side-{side}"
    receipts_path = receipt_file(directory, seed)
    receipts = iter(orjson.loads(receipts_path.read_bytes()))
    trajectory, step_rewards, kill_totals = [], {}, [0., 0.]
    with gzip.open(directory / f"episode-{seed}.jsonl.gz", "rb") as src:
        header, initial = orjson.loads(next(src)), orjson.loads(next(src))
        provenance = dict(side=side, modelSha256=model_sha, opponentSha256=opponent_sha)
        if (header["schema"] != LIVE_SCHEMA or header["trainingRewardVersion"] != REWARD_VERSION or
                header["seed"] != seed or header["build"] != build or header["policy"] != provenance):
            raise ValueError(f"Unexpected PPO trajectory for seed {seed}, side {side}")
        game = policy_episode(initial, identity)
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
    cutoff = None
    if trajectory:
        prepare_terrain(trajectory, game)
        if terminal is None:
            cutoff = game, before
        else:
            add_returns(trajectory, terminal[side], gae_lambda)
    match = dict(seed=seed, side=side, first=initial["first"], orientation=initial["orientation"],
                 openingSha256=digest(orjson.dumps(initial, option=orjson.OPT_SORT_KEYS)), build=header["build"],
                 status=step["status"], winner=step["winner"], reason=step["reason"], rounds=step["roundsStarted"],
                 actions=step["actions"], modelActions=counts[side], recordedSchema=header["schema"],
                 stepRewards=step_rewards, recordedRewards=terminal, terminalRewards=terminal,
                 rewards=[a+b for a, b in zip(kill_totals, terminal or (0, 0), strict=True)])
    receipts_path.unlink()
    return trajectory, match, cutoff
