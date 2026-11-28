"""Check that paired evaluation reports completed games before an entire side finishes."""
import gzip
import json
from pathlib import Path
import tempfile
from threading import Barrier, local
import unittest
from unittest.mock import MagicMock, Mock, patch

import torch

from infer import play_pairs
from replay import LIVE_SCHEMA


class EvaluationProgressTest(unittest.TestCase):
    def test_published_replays_advance_progress_across_both_sides(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            player = root / "player.exe"
            player.touch()
            policy = Mock(sha="test-model", rollout=None, device=torch.device("cpu"))
            lane = local()
            initial = {"first": 0, "orientation": "vertical"}
            seed, pairs = 100, 9
            simultaneous = Barrier(16, timeout=10)
            counts = []
            logs = set()

            def listen(*args):
                server = MagicMock()
                server.__enter__.return_value = server
                server.getsockname.return_value = ("127.0.0.1", 9000)
                server.accept.return_value = (MagicMock(), None)
                return server

            def launch_player(args, **kwargs):
                output = Path(args[args.index("--output") + 1])
                side = int(args[args.index("--policy-side") + 1])
                start = int(args[args.index("--seed") + 1])
                games = int(args[args.index("--episodes") + 1])
                logs.add(args[args.index("-logFile") + 1])
                simultaneous.wait()
                process = Mock(returncode=None)
                process.poll.side_effect = lambda: process.returncode

                def publish(game_seed):
                    with gzip.open(output / f"episode-{game_seed}.jsonl.gz", "wt", encoding="utf8") as trace:
                        for row in ({"policy": {"side": side, "modelSha256": policy.sha}, "mirroredOpening": True, "build": {}},
                                    initial, {"type": "end", "status": "truncated", "winner": None,
                                              "reason": "round_limit", "roundsStarted": 1, "rewards": None, "actions": 0}):
                            trace.write(json.dumps(row) + "\n")

                def messages():
                    yield {"type": "hello", "protocol": 1, "schema": LIVE_SCHEMA, "tokenEvents": 1}
                    for offset in range(games):
                        if offset:
                            publish(start + offset - 1)
                        yield {"type": "begin", "side": side, "seed": start + offset, "initial": initial}
                        if offset:
                            self.assertGreaterEqual(len(counts), offset)
                    yield None

                def wait_for_exit(**kwargs):
                    publish(start + games - 1)
                    process.returncode = 0
                    return 0

                lane.messages = messages()
                process.wait.side_effect = wait_for_exit
                return process

            expected = list(range(1, 2 * pairs + 1))
            before_verify = Mock(side_effect=lambda: self.assertEqual(counts, expected))
            metrics = {}
            with (patch("infer.socket.socket", side_effect=listen), patch("infer.receive", side_effect=lambda _: next(lane.messages)),
                  patch("infer.subprocess.Popen", side_effect=launch_player), patch("infer.verify_matches") as verifier):
                matches = play_pairs(policy, player, root / "matches", seed, pairs, mirror_opening=True,
                                     on_progress=counts.append, before_verify=before_verify, batch_metrics=metrics)
            self.assertEqual([(m["side"], m["seed"]) for m in matches],
                             [(side, n) for side in (0, 1) for n in range(seed, seed + pairs)])
            self.assertEqual(len(logs), 16)
            self.assertEqual(metrics["rolloutWorkers"], 16)
            self.assertEqual(counts, expected)
            self.assertIsNone(policy.rollout)
            before_verify.assert_called_once()
            verifier.assert_called_once_with((root / "matches").resolve(), matches)

    def test_failed_player_prevents_verification_and_propagates(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            player = root / "player.exe"
            player.touch()
            policy = Mock(sha="test-model", rollout=None, device=torch.device("cpu"))
            with (patch("infer.run_side", side_effect=ValueError("bad replay")), patch("infer.verify_matches") as verifier):
                with self.assertRaisesRegex(ValueError, "bad replay"):
                    play_pairs(policy, player, root / "matches", 100, 1)
            verifier.assert_not_called()
            self.assertFalse((root / "matches/matches.json").exists())


if __name__ == "__main__":
    unittest.main()
