"""Collect one PPO generation from a work-conserving queue of independent simulator games."""
from collections import Counter
from contextlib import ExitStack, contextmanager, nullcontext
from concurrent.futures import ProcessPoolExecutor, ThreadPoolExecutor
from copy import copy
import math
import multiprocessing
from threading import Lock

import orjson
import torch

from infer import Policy, player_connection, receive, run_player, send, serve_games
from policy import decode_command
from prepare import digest
from replay import LIVE_SCHEMA, receipt_file
from rollout_batch import CUDA_BATCH_SIZE, CUDA_ROLLOUT_WORKERS, RolloutBatcher

ROLLOUT_WORKERS = 8
WORKER_PROTOCOL = 3


@contextmanager
def resident_players(player, logs):
    """Start each slot on first use and keep its Player until the whole training run exits."""
    connections = []
    with ExitStack() as lifetime:
        def start(slot, owner):
            log = logs / f"player-{slot + 1}.log"
            connection = owner.enter_context(player_connection(player, log, ["--policy-both", "1", "--policy-worker", "1"]))
            with connection.makefile("rb") as stream:
                hello = receive(stream)
            if not isinstance(hello, dict) or (hello.get("type"), hello.get("protocol"), hello.get("schema")) != (
                    "hello", WORKER_PROTOCOL, LIVE_SCHEMA):
                raise ValueError(f"Unexpected resident simulator handshake, see {log}")
            return connection

        def reserve(count):
            slots = range(len(connections), count)
            if slots:
                logs.mkdir(parents=True, exist_ok=True)
                # Register every owner before launching, including workers still starting if a sibling fails.
                owners = [lifetime.enter_context(ExitStack()) for _ in slots]
                with ThreadPoolExecutor(max_workers=len(slots)) as startup:
                    connections.extend(startup.map(start, slots, owners))
            return connections[:count]

        yield reserve
        # Notify all idle processes before waiting for their exit via the owning contexts.
        for connection in connections:
            send(connection, dict(type="stop"))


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
    def __init__(self, context, seed, pairs, max_workers=ROLLOUT_WORKERS):
        self.seed, self.total = seed, 2 * pairs
        self.workers = min(max_workers, self.total)
        self.cursor = context.Value("q", 0)
        self.completed = context.RawArray("i", self.workers)
        self.active = context.RawArray("b", self.workers)
        self.decisions = context.RawArray("q", self.workers)
        self.changed = context.Condition(self.cursor.get_lock())
        # One fixed-size notification per game, also shared with spawned CPU slots.
        self.publications = context.RawArray("i", 4 * self.total)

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

    def publish(self, slot, side, seed, counts):
        with self.changed:
            start = 4 * sum(self.completed)
            self.publications[start:start + 4] = (side, seed, *counts)
            self.active[slot] = 0
            self.completed[slot] += 1
            self.changed.notify()

    def published_since(self, seen):
        with self.changed:
            end = 4 * sum(self.completed)
            rows = self.publications[4 * seen:end]
        result = []
        for offset in range(0, len(rows), 4):
            side, seed, left, right = rows[offset:offset + 4]
            result.append((side, seed, [left, right]))
        return result


def connect_worker(queue):
    # Shared ctypes objects are inherited when spawn starts the worker, not sent as task arguments.
    global work_queue
    work_queue = queue


def rollout_profiles(learner, opponent):
    return [(role, policy.rollout.captures, policy.rollout.disabled_reason, policy.rollout.stats)
            for role, policy in (("learner", learner), ("opponent", opponent)) if policy.rollout is not None]


def collect_slot(slot, player, folder, checkpoint, opponent_path, model_sha, opponent_sha, sample_seed, device, noise,
                 shared=None, connection=None):
    queue = work_queue if shared is None else shared[0]
    try:
        def opening(seed, side):
            with queue.cursor.get_lock():
                queue.active[slot] = 1
        def decision(count):
            queue.decisions[slot] = previous_decisions + count

        if shared is None:
            torch.set_float32_matmul_precision("highest")
            torch.backends.cudnn.allow_tf32 = False
            learner = RolloutPolicy(checkpoint, sample_seed, device=device, action_noise=noise)
            opponent = Policy(opponent_path, device)
            guard = None
        else:
            _, template, opponent, guard = shared
            learner = copy(template)
            learner.receipts = {}
        learner.on_opening, learner.on_decision = opening, decision
        if (learner.sha, opponent.sha) != (model_sha, opponent_sha):
            raise ValueError("Rollout checkpoints changed during the generation")
        previous_decisions = 0
        if connection is not None:
            connection.settimeout(90)  # CPU workers receive a duplicated socket from the training process.
        while (job := queue.take()) is not None:
            seed, side = job
            directory = folder / f"side-{side}"
            if connection is None:
                counts = run_player(learner, player, directory, side, seed, 1, opponent, policy_lock=guard,
                                    log_path=folder / f"player-{slot + 1}.log")[seed]
            else:
                send(connection, dict(type="play", seed=seed, side=side, output=str(directory.resolve()),
                                      modelSha256=model_sha, opponentSha256=opponent_sha))
                with connection.makefile("rb") as stream:
                    counts = serve_games(learner, opponent, connection, stream, side, assigned_seed=seed,
                                         policy_lock=guard)[seed]
            if len(learner.receipts) != counts[side]:
                raise ValueError(f"Missing live PPO decisions for {seed}, side {side}")
            receipt_file(directory, seed).write_bytes(orjson.dumps(list(learner.receipts.values())))
            learner.receipts.clear()
            previous_decisions += counts[side]
            queue.publish(slot, side, seed, counts)
        return rollout_profiles(learner, opponent) if shared is None else []
    except BaseException:
        queue.cancel()
        raise


def collect_games(player, folder, seed, pairs, checkpoint, opponent_path, model_sha, opponent_sha, sample_seed,
                  device, noise, report=None, reserve_players=None, *, on_episode=None, learner=None, opponent=None):
    context = multiprocessing.get_context("spawn")
    use_cuda = torch.device(device).type == "cuda"
    queue = GameQueue(context, seed, pairs, CUDA_ROLLOUT_WORKERS if use_cuda else ROLLOUT_WORKERS)
    for side in (0, 1):
        (folder / f"side-{side}").mkdir(parents=True)
    episodes, profiles = [], []
    def progress():
        if report:
            with queue.cursor.get_lock():
                completed, active = sum(queue.completed), sum(queue.active)
            report(completed, active, sum(queue.decisions))

    progress()
    shared = None
    batcher = None
    resident_opponent = use_cuda and opponent is not None
    if use_cuda:
        torch.set_float32_matmul_precision("highest")
        torch.backends.cudnn.allow_tf32 = False
        if learner is None:
            learner = RolloutPolicy(checkpoint, sample_seed, device=device, action_noise=noise)
        if opponent is None:
            opponent = Policy(opponent_path, device)
        elif opponent.sha != opponent_sha or opponent.device != torch.device(device):
            raise ValueError("Resident opponent does not match this generation")
        learner.prepare_rollout()
        opponent.prepare_rollout()
        if queue.workers > 2 and CUDA_BATCH_SIZE > 1:
            batcher = RolloutBatcher(min(CUDA_BATCH_SIZE, queue.workers))
            learner.rollout.batcher = opponent.rollout.batcher = batcher
        guard = Lock() if batcher is None else None
        shared = queue, learner, opponent, guard
    connections = reserve_players(queue.workers) if reserve_players is not None else [None] * queue.workers
    executor = (ThreadPoolExecutor(max_workers=queue.workers) if use_cuda else
                ProcessPoolExecutor(max_workers=queue.workers, mp_context=context,
                                    initializer=connect_worker, initargs=(queue,)))
    with (batcher or nullcontext()), executor as pool:
        pending = {pool.submit(collect_slot, slot, player, folder, checkpoint, opponent_path, model_sha, opponent_sha,
                               sample_seed, device, noise, shared, connection) for slot, connection in enumerate(connections)}
        def wake_collector(_):
            with queue.changed:
                queue.changed.notify()
        for future in pending:
            future.add_done_callback(wake_collector)
        try:
            while pending:
                with queue.changed:
                    queue.changed.wait_for(lambda: sum(queue.completed) > len(episodes) or any(f.done() for f in pending),
                                           timeout=.35)
                    finished = {f for f in pending if f.done()}
                    published = queue.published_since(len(episodes))
                for episode in published:
                    if on_episode is not None:
                        on_episode(episode)
                episodes.extend(published)
                for future in finished:
                    profiles.extend(future.result())
                pending -= finished
                progress()
        finally:
            queue.cancel()
    if shared is not None:
        profiles.extend(rollout_profiles(learner, opponent))
    captures, fallbacks, tokens = Counter(), {}, Counter()
    for role, count, reason, stats in profiles:
        captures[role] += count
        tokens.update(stats)
        if reason:
            fallbacks[role] = reason
    metrics = dict(rolloutWorkers=queue.workers)
    if batcher:
        metrics["cudaRolloutBatches"] = {str(size): count for size, count in sorted(batcher.sizes.items())}
    if captures:
        metrics.update(cudaRolloutGraphs=dict(captures), cudaRolloutTokens=dict(tokens))
    if fallbacks:
        metrics["cudaRolloutFallback"] = fallbacks
    if resident_opponent:
        opponent.rollout.release_games()
    return sorted(episodes), metrics

