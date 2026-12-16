"""Exercise the per-game queue while seven of the original eight games are still running."""
from concurrent.futures import Future, ThreadPoolExecutor
from collections import Counter
from contextlib import contextmanager
import multiprocessing
from pathlib import Path
import socket
import tempfile
import threading
from types import SimpleNamespace
import unittest
from unittest.mock import Mock, patch

from infer import receive, send, serve_games
from ppo_rollouts import GameQueue, WORKER_PROTOCOL, collect_games, collect_slot, connect_worker, resident_players
from replay import LIVE_SCHEMA


class RolloutQueueTest(unittest.TestCase):
    def test_singleton_yields_once_and_dispatcher_drains_on_close(self):
        from rollout_batch import RolloutBatcher

        calls = []
        model = Mock()
        def decide(mode, requests):
            calls.append((mode, requests))
            return requests
        model.decide_batch.side_effect = decide
        batcher = RolloutBatcher(2)
        replies = []
        for mode, size, items in (("greedy", 7, [0]), (0.05, 7, [1, 2, 3]), ("greedy", 9, [4, 5])):
            for item in items:
                reply = Future()
                batcher.pending[model, mode, size].append((item, reply))
                replies.append(reply)
        with batcher:
            pass
        self.assertEqual(calls, [(0.05, (1, 2)), ("greedy", (0,)), ("greedy", (4, 5)), (0.05, (3,))])
        self.assertEqual([reply.result(timeout=0) for reply in replies], list(range(6)))

    def test_preparing_a_board_once_isolates_errors_and_skips_skill_requests(self):
        from rollout_batch import BoardRequest, RolloutBatcher

        batcher = RolloutBatcher(4)
        model = Mock(stats=Counter())
        game = Mock()
        game.selection.side_effect = [ValueError("bad delta"), ("board", "ids")]
        bad, good = Future(), Future()
        key = model, "greedy", 7
        request = BoardRequest((game, 2, {}, None))
        batcher.pending[key].extend([(BoardRequest((game, 1, {}, None)), bad), (request, good)])
        batcher.prepare_ready()
        batcher.prepare_ready()
        with self.assertRaisesRegex(ValueError, "bad delta"):
            bad.result(timeout=0)
        self.assertEqual(list(batcher.pending.pop(key)), [(request, good)])
        self.assertEqual(request.board, ("board", "ids"))
        self.assertEqual(model.stats["boardsPreparedAhead"], 1)
        batcher.pending[model, ("skillDestination", "greedy"), 7].append(((game, {}, None), good))
        batcher.prepare_ready()
        self.assertEqual(game.selection.call_count, 2)

    def test_resident_slots_survive_shorter_generations_and_all_stop_together(self):
        stopped = []

        @contextmanager
        def start(player, log, options):
            local, remote = socket.socketpair()
            with local, remote, remote.makefile("rb") as stream:
                send(remote, dict(type="hello", protocol=WORKER_PROTOCOL, schema=LIVE_SCHEMA))
                yield local
                self.assertEqual(receive(stream), {"type": "stop"})
                stopped.append(log.name)

        with tempfile.TemporaryDirectory() as tmp, patch("ppo_rollouts.player_connection", side_effect=start) as launch:
            with resident_players(None, Path(tmp)) as reserve:
                slots = reserve(2)
                self.assertEqual(reserve(1), slots[:1])
                self.assertEqual(reserve(2), slots)
                self.assertEqual(launch.call_count, 2)
                self.assertFalse(stopped)
            self.assertCountEqual(stopped, ["player-1.log", "player-2.log"])
            self.assertTrue(all(slot.fileno() == -1 for slot in slots))

    def test_failed_resident_startup_releases_the_other_workers(self):
        sockets = []

        @contextmanager
        def start(player, log, options):
            local, remote = socket.socketpair()
            with local, remote:
                sockets.append(local)
                protocol = WORKER_PROTOCOL if log.name == "player-1.log" else 2
                send(remote, dict(type="hello", protocol=protocol, schema=LIVE_SCHEMA))
                yield local

        with tempfile.TemporaryDirectory() as tmp, patch("ppo_rollouts.player_connection", side_effect=start):
            with self.assertRaisesRegex(ValueError, "handshake"), resident_players(None, Path(tmp)) as reserve:
                reserve(2)
            self.assertEqual(len(sockets), 2)
            self.assertTrue(all(sock.fileno() == -1 for sock in sockets))

    def test_resident_episode_requires_matching_publication_after_begin(self):
        for final, error in ((dict(type="published", seed=7, side=1), ValueError), (None, EOFError)):
            with self.subTest(final=final):
                local, remote = socket.socketpair()
                with local, remote, local.makefile("rb") as stream:
                    send(remote, dict(type="begin", seed=7, side=0, initial={}))
                    if final is not None:
                        send(remote, final)
                    remote.shutdown(socket.SHUT_WR)
                    with self.assertRaises(error):
                        serve_games(Mock(), Mock(), local, stream, 0, assigned_seed=7)

    def test_dispatcher_finishes_short_batches_and_returns_inference_errors(self):
        from rollout_batch import RolloutBatcher

        model = Mock()
        model.decide_batch.side_effect = [ValueError("invalid input"), ["command"]]
        request = (SimpleNamespace(terrain=(0, 0)), {}, {}, None)
        with RolloutBatcher(8) as batcher:
            with self.assertRaisesRegex(ValueError, "invalid input"):
                batcher.submit(model, "greedy", request)
            self.assertEqual(batcher.submit(model, "greedy", request), "command")
        self.assertEqual(batcher.sizes, {1: 2})
        with self.assertRaisesRegex(RuntimeError, "closed"):
            batcher.submit(model, "greedy", request)

    def test_first_free_slot_drains_the_queue_while_other_games_are_busy(self):
        queue = GameQueue(multiprocessing.get_context("spawn"), 100, 5)
        connect_worker(queue)
        first_eight = threading.Barrier(8)
        last_started = threading.Event()
        owners = {}
        def simulate(learner, player, folder, side, seed, games, opponent, **kwargs):
            job = (seed, side)
            owners[job] = id(learner)
            if seed < 104:
                first_eight.wait(timeout=10)
                if job != (100, 0):
                    self.assertTrue(last_started.wait(10))
            if job == (104, 1):
                last_started.set()
            return {seed: [0, 0]}

        with (tempfile.TemporaryDirectory() as tmp, ThreadPoolExecutor(8) as pool,
              patch("ppo_rollouts.RolloutPolicy", side_effect=lambda *a, **kw: Mock(sha="a", receipts={}, rollout=None)),
              patch("ppo_rollouts.Policy", side_effect=lambda *a: Mock(sha="b", rollout=None)),
              patch("ppo_rollouts.run_player", side_effect=simulate)):
            folder = Path(tmp)
            for side in (0, 1):
                (folder / f"side-{side}").mkdir()
            futures = [pool.submit(collect_slot, slot, None, folder, None, None, "a", "b", 1, "cpu", 0.)
                       for slot in range(queue.workers)]
            for future in futures:
                future.result()
            games = queue.published_since(0)
        self.assertEqual(sorted((seed, side) for side, seed, _ in games),
                         [(seed, side) for seed in range(100, 105) for side in (0, 1)])
        self.assertEqual(owners[104, 0], owners[100, 0])
        self.assertEqual(owners[104, 1], owners[100, 0])
        self.assertEqual(sum(queue.completed), 10)
        self.assertEqual(sum(queue.active), 0)

    def test_short_generation_and_failed_worker(self):
        queue = GameQueue(multiprocessing.get_context("spawn"), 9, 1)
        self.assertEqual(queue.workers, 2)
        connect_worker(queue)
        with patch("ppo_rollouts.RolloutPolicy", side_effect=RuntimeError("failed to load weights")):
            with self.assertRaisesRegex(RuntimeError, "failed to load weights"):
                collect_slot(0, None, None, None, None, "a", "b", 1, "cpu", 0.)
        self.assertIsNone(queue.take())
        self.assertEqual(sum(queue.completed), 0)

    def test_cuda_slots_share_frozen_inference_and_isolate_receipts(self):
        progress = threading.Barrier(2)
        visits = []
        def frozen(sha):
            rollout = SimpleNamespace(captures=2, disabled_reason=None, stats=Counter(inputBytes=19))
            return SimpleNamespace(sha=sha, rollout=rollout, receipts={}, prepare_rollout=lambda: None)

        learner, opponent = frozen("a"), frozen("b")
        def simulate(controller, player, directory, side, seed, count, other, *, policy_lock, **kwargs):
            controller.on_opening(seed, side)
            controller.receipts[side] = {"side": side}
            visits.append((controller, other, policy_lock))
            progress.wait(timeout=10)
            self.assertEqual(list(controller.receipts), [side])
            controller.on_decision(1)
            return {seed: [1, 1]}

        with (tempfile.TemporaryDirectory() as tmp,
              patch("ppo_rollouts.RolloutPolicy", return_value=learner) as load_learner,
              patch("ppo_rollouts.Policy", return_value=opponent) as load_opponent,
              patch("ppo_rollouts.run_player", side_effect=simulate)):
            games, metrics = collect_games(None, Path(tmp), 100, 1, None, None, "a", "b", 1, "cuda", 0.)
        self.assertEqual(len(games), 2)
        load_learner.assert_called_once()
        load_opponent.assert_called_once()
        self.assertIsNot(visits[0][0], visits[1][0])
        self.assertIs(visits[0][2], visits[1][2])
        for controller, other, _ in visits:
            self.assertIs(controller.rollout, learner.rollout)
            self.assertIs(other, opponent)
        self.assertEqual(learner.receipts, {})
        self.assertEqual(metrics["cudaRolloutGraphs"], {"learner": 2, "opponent": 2})
        self.assertEqual(metrics["cudaRolloutTokens"]["inputBytes"], 38)

    def test_published_game_reaches_encoder_while_another_game_is_still_running(self):
        released = threading.Event()
        publication_order = []
        def simulate(controller, player, directory, side, seed, count, other, **kwargs):
            if side == 0:
                self.assertTrue(released.wait(5))
            return {seed: [0, 0]}

        with (tempfile.TemporaryDirectory() as tmp,
              patch("ppo_rollouts.RolloutPolicy", return_value=Mock(sha="a", receipts={}, rollout=None)),
              patch("ppo_rollouts.Policy", return_value=Mock(sha="b", rollout=None)),
              patch("ppo_rollouts.run_player", side_effect=simulate)):
            def on_episode(episode):
                side, seed, _ = episode
                self.assertEqual((Path(tmp) / f"side-{side}" / f"sampling-{seed}.json").read_bytes(), b"[]")
                publication_order.append(side)
                released.set()
            games, _ = collect_games(None, Path(tmp), 10, 1, None, None, "a", "b", 1, "cuda", 0.,
                                     on_episode=on_episode)
        self.assertEqual(publication_order, [1, 0])
        self.assertEqual([side for side, _, _ in games], [0, 1])
