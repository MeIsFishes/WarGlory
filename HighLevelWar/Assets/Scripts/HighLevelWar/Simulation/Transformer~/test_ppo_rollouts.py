"""Exercise the per-game queue while seven of the original eight games are still running."""
from concurrent.futures import ThreadPoolExecutor
import multiprocessing
from pathlib import Path
import tempfile
import threading
import unittest
from unittest.mock import Mock, patch

from ppo_rollouts import GameQueue, collect_slot, connect_worker


class RolloutQueueTest(unittest.TestCase):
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
            games = [game for future in futures for game in future.result()[0]]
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
