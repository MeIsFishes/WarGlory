"""Run paired evaluation across both sides using frozen, greedy policies."""
from concurrent.futures import ThreadPoolExecutor, as_completed
from copy import copy
from threading import Event, Lock

from policy import local_batch, model_decision, pick_command, selection_batch
from rollout_dispatch import CUDA_BATCH_SIZE, CUDA_ROLLOUT_WORKERS, RolloutBatcher


class GreedyRollout:
    def __init__(self, model, device, batcher, resident=None):
        self.model, self.device, self.batcher = model, device, batcher
        self.resident = resident

    def decide(self, game, obs, legal, generator=None, noise=0.0):
        return self.batcher.submit(self, "greedy", (game, obs, legal))

    def choose_destination(self, game, sample, generator, noise):
        return self.batcher.submit(self, "skillDestination", (game, sample))

    def decide_batch(self, mode, requests):
        if mode == "skillDestination":
            batch = local_batch([sample for _, sample in requests], self.device)
            scores, _ = self.model.score_releases(batch)
            return [(index, 0.0) for index in scores.argmax(1).tolist()]

        if self.resident is None:
            boards, ids = zip(*(game.selection(obs, legal) for game, obs, legal in requests))
        else:
            boards, ids = zip(*(self.resident.selection(*request) for request in requests))
        if any(not board["actors"][:, 1].any() for board in boards):
            raise ValueError("No selectable unit or end turn")
        if self.resident is None:
            actors, values = self.model.select_units(selection_batch(boards, self.device))
        else:
            actors, values = self.resident.score_batch(boards, board=True)
        slots = actors.argmax(1).tolist()
        results = [None] * len(boards)
        samples, commands_by_game = [], []
        for i, ((game, obs, legal), unit_ids, slot, value) in enumerate(
                zip(requests, ids, slots, values.tolist(), strict=True)):
            unit = unit_ids[slot]
            if unit == 0:
                results[i] = model_decision("EndTurn", 0, 0, 0, None, 0), value, 0.0
            else:
                if self.resident is None:
                    sample, commands = game.local_options(obs, legal, unit, slot)
                else:
                    sample, commands = boards[i]["store"].local(game, obs, legal, unit, slot)
                samples.append(sample)
                commands_by_game.append((i, commands, value))
        if samples:
            if self.resident is None:
                batch = local_batch(samples, self.device)
                options, opportunities = self.model.score_releases(batch)
                actions, places = self.model.unit_scores(batch, options, opportunities, batch["choices"][:, 0, 0])
                cells = batch["choices"][:, :, 1]
            else:
                actions, places, cells = self.resident.score_batch(samples, board=False)
            indices = pick_command(actions, places, cells).tolist()
            for (i, commands, value), index in zip(commands_by_game, indices, strict=True):
                kind, unit, cell, mode, target, landing = commands[index]
                results[i] = model_decision(kind, unit, landing, cell, mode, target), value, 0.0
        return results


def evaluation_policy(policy, batcher):
    # A queue belongs to this evaluation. Only the read-only weights are shared with the caller.
    frozen = copy(policy)
    frozen.rollout = None
    if frozen.device.type == "cuda":
        frozen.prepare_rollout()
    if frozen.rollout is not None and hasattr(frozen.rollout, "decide_batch"):
        frozen.rollout.batcher = batcher
    else:
        frozen.rollout = GreedyRollout(frozen.model, frozen.device, batcher, resident=frozen.rollout)
    return frozen


def run_batched_pairs(policy, opponent, player, folder, seed, pairs, *, run_side, mirror_opening,
                      on_progress, metrics):
    lanes_per_side = min(pairs, CUDA_ROLLOUT_WORKERS // 2)
    workers = 2 * lanes_per_side
    completed, progress_lock, failed = 0, Lock(), Event()

    def published(_):
        nonlocal completed
        with progress_lock:
            if failed.is_set():
                raise RuntimeError("Another evaluation simulator failed")
            completed += 1
            if on_progress:
                on_progress(completed)

    matches = []
    with RolloutBatcher(min(CUDA_BATCH_SIZE, workers)) as batcher:
        first = evaluation_policy(policy, batcher)
        other = None
        if opponent is not None:
            other = (first if (opponent.sha, opponent.device) == (policy.sha, policy.device)
                     else evaluation_policy(opponent, batcher))
        with ThreadPoolExecutor(max_workers=workers, thread_name_prefix="evaluation player") as pool:
            futures = []
            chunk, extra = divmod(pairs, lanes_per_side)
            for side in (0, 1):
                output = folder / f"side-{side}"
                output.mkdir()
                start = seed
                for lane in range(lanes_per_side):
                    count = chunk + (lane < extra)
                    log = output / ("player.log" if lane == 0 else f"player-{start}.log")
                    futures.append(pool.submit(run_side, first, player, output, side, start, count, other,
                                               mirror_opening=mirror_opening, on_progress=published, log_path=log))
                    start += count
            try:
                for future in as_completed(futures):
                    chunk_matches = future.result()
                    for item in chunk_matches:
                        print(f"seed {item['seed']} model side {item['side']}: {item['status']} winner {item['winner']}, "
                              f"round {item['rounds']}, {item['modelActions']} policy decisions", flush=True)
                    matches.extend(chunk_matches)
            except BaseException:
                failed.set()
                for future in futures:
                    future.cancel()
                raise
    if metrics is not None:
        device = policy.device.type
        metrics.update(rolloutDevice=str(policy.device), rolloutWorkers=workers,
                       **{f"{device}RolloutBatches": {str(n): count for n, count in sorted(batcher.sizes.items())}})
    return matches
