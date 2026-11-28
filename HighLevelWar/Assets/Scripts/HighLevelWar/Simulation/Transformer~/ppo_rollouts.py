"""Collect one PPO generation from a work-conserving queue of independent simulator games."""
from collections import Counter
from concurrent.futures import FIRST_COMPLETED, ProcessPoolExecutor, wait
import math
import multiprocessing

import orjson
import torch

from infer import Policy, run_player
from policy import decode_command
from prepare import digest

ROLLOUT_WORKERS = 8


class RolloutPolicy(Policy):
    """Keep the action propensity and value returned by the policy that played."""
    def __init__(self, checkpoint, sample_seed, on_opening=None, *, device="cpu", action_noise=0., on_decision=None):
        super().__init__(checkpoint, device)
        if self.identity["format"] != 2:
            raise ValueError("Self-play requires a staged cell-token checkpoint")
        self.sample_seed = sample_seed
        self.receipts = {}
        self.on_opening = on_opening
        self.action_noise = action_noise
        self.on_decision = on_decision

    def begin(self, initial, seed, side, game=None):
        self.game_seed = seed
        self.game_decisions = 0
        if self.on_opening is not None:
            self.on_opening(seed, side)
        # Independent streams per opening and player, also when resuming a generation.
        key = orjson.dumps([self.sample_seed, seed, side])
        self.generator = torch.Generator(device=self.device).manual_seed(int(digest(key)[:16], 16))
        return super().begin(initial, seed, side, game)

    def decide(self, game, obs, legal):
        action, value, logp = decode_command(self.model, game, obs, legal, self.device, self.generator,
                                             action_noise=self.action_noise, rollout=self.rollout)
        key = self.game_seed, obs["player"], obs["revision"]
        if key in self.receipts or not math.isfinite(logp) or logp > 1e-5 or not math.isfinite(value):
            raise ValueError("Repeated decision or invalid rollout probability/value")
        self.receipts[key] = dict(seed=key[0], side=key[1], revision=key[2], action=action, oldLogP=logp, oldValue=value)
        if self.on_decision:
            self.game_decisions += 1
            self.on_decision(self.game_decisions)
        return action, value


    def cutoff_value(self, game, observation, side):
        # Query the frozen critic on the final observation. The sole candidate is never executed.
        _, value = super().decide(game, dict(observation, player=side), {"endTurn": True, "moves": [], "skills": []})
        return value


class GameQueue:
    """Each claim reserves exactly one (opening, learner side) in this generation."""
    def __init__(self, context, seed, pairs):
        self.seed, self.total = seed, 2 * pairs
        self.workers = min(ROLLOUT_WORKERS, self.total)
        self.cursor = context.Value("q", 0)
        self.completed = context.RawArray("i", self.workers)
        self.active = context.RawArray("b", self.workers)
        self.decisions = context.RawArray("q", self.workers)

    def take(self):
        with self.cursor.get_lock():
            index = self.cursor.value
            if index >= self.total:
                return None
            self.cursor.value += 1
        return self.seed + index // 2, index % 2

    def cancel(self):
        with self.cursor.get_lock():
            self.cursor.value = self.total


def connect_worker(queue):
    # Shared ctypes objects are inherited when spawn starts the worker, not sent as task arguments.
    global work_queue
    work_queue = queue


def collect_slot(slot, player, folder, checkpoint, opponent_path, model_sha, opponent_sha, sample_seed, device, noise):
    queue = work_queue
    try:
        torch.set_float32_matmul_precision("highest")
        torch.backends.cudnn.allow_tf32 = False
        def opening(seed, side):
            with queue.cursor.get_lock():
                queue.active[slot] = 1
        def decision(count):
            queue.decisions[slot] = previous_decisions + count

        learner = RolloutPolicy(checkpoint, sample_seed, opening, device=device, action_noise=noise, on_decision=decision)
        opponent = Policy(opponent_path, device)
        if (learner.sha, opponent.sha) != (model_sha, opponent_sha):
            raise ValueError("Rollout checkpoints changed during the generation")
        episodes = []
        previous_decisions = 0
        while (job := queue.take()) is not None:
            seed, side = job
            directory = folder / f"side-{side}"
            counts = run_player(learner, player, directory, side, seed, 1, opponent,
                                log_path=folder / f"player-{slot + 1}.log")[seed]
            if len(learner.receipts) != counts[side]:
                raise ValueError(f"Missing live PPO decisions for {seed}, side {side}")
            receipt_file(directory, seed).write_bytes(orjson.dumps(list(learner.receipts.values())))
            learner.receipts.clear()
            episodes.append((side, seed, counts))
            previous_decisions += counts[side]
            with queue.cursor.get_lock():
                queue.active[slot] = 0
                queue.completed[slot] += 1
        profiles = []
        for policy in (learner, opponent):
            if policy.rollout is not None:
                profiles.append((policy.rollout.captures, policy.rollout.disabled_reason, policy.rollout.stats))
        return episodes, profiles
    except BaseException:
        queue.cancel()
        raise


def receipt_file(directory, seed):
    return directory / f"sampling-{seed}.json"


def collect_games(player, folder, seed, pairs, checkpoint, opponent_path, model_sha, opponent_sha, sample_seed,
                  device, noise, report=None):
    context = multiprocessing.get_context("spawn")
    queue = GameQueue(context, seed, pairs)
    for side in (0, 1):
        (folder / f"side-{side}").mkdir(parents=True)
    episodes, captures, fallbacks, tokens = [], Counter(), {}, Counter()
    def progress():
        if report:
            with queue.cursor.get_lock():
                completed, active = sum(queue.completed), sum(queue.active)
            report(completed, active, sum(queue.decisions))

    progress()
    with ProcessPoolExecutor(max_workers=queue.workers, mp_context=context, initializer=connect_worker,
                             initargs=(queue,)) as pool:
        pending = {pool.submit(collect_slot, slot, player, folder, checkpoint, opponent_path, model_sha, opponent_sha,
                               sample_seed, device, noise) for slot in range(queue.workers)}
        try:
            while pending:
                ready, pending = wait(pending, timeout=.35, return_when=FIRST_COMPLETED)
                for future in ready:
                    games, profiles = future.result()
                    episodes.extend(games)
                    for role, (count, reason, stats) in zip(("learner", "opponent"), profiles):
                        captures[role] += count
                        tokens.update(stats)
                        if reason:
                            fallbacks[role] = reason
                progress()
        finally:
            queue.cancel()
    metrics = dict(rolloutWorkers=queue.workers)
    if captures:
        metrics.update(cudaRolloutGraphs=dict(captures), cudaRolloutTokens=dict(tokens))
    if fallbacks:
        metrics["cudaRolloutFallback"] = fallbacks
    return sorted(episodes), metrics

