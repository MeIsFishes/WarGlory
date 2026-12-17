"""Regression tests for kill credit and value targets on each side's decision timeline."""
import gzip
from pathlib import Path
import tempfile
import unittest
from unittest.mock import Mock, patch

import orjson

from ppo import add_returns, assemble
from ppo_rollouts import receipt_file
from replay import LIVE_SCHEMA, REWARD_VERSION, policy_command


class PointReturnsTest(unittest.TestCase):
    def test_own_terminal_score_is_paid_once(self):
        for score in (1., -1.):
            steps = [{"oldValue": v, "reward": 0.} for v in (0.25, -0.1, 0.6)]
            result = add_returns(steps, score, 1.)
            for step in result:
                self.assertAlmostEqual(step["return"], score)
                self.assertAlmostEqual(step["advantage"], score - step["oldValue"])

    def test_lambda_uses_next_own_value(self):
        first, last = add_returns([{"oldValue": 0.3, "reward": 0.08}, {"oldValue": 0.5, "reward": 0.02}], -1., 0.97)
        self.assertAlmostEqual(last["return"], -0.98)
        self.assertAlmostEqual(first["advantage"], 0.08 + 0.5 - 0.3 + 0.97 * (-0.98 - 0.5))

    def test_cutoff_keeps_last_earned_reward_with_boundary_value(self):
        self.assertEqual(add_returns([], 0.4, 1.), [])
        steps = [{"oldValue": 0.1, "reward": 0.1}, {"oldValue": 0.2, "reward": 0.05}]
        first, last = add_returns(steps, 0.4, 1.)
        self.assertAlmostEqual(last["return"], 0.45)
        self.assertAlmostEqual(first["return"], 0.55)

    def test_truncated_game_uses_frozen_critic_and_a_game_with_no_learner_actions_is_retained(self):
        totals = dict(seed=7, rounds=1, winner=None, status="truncated")
        game, board = object(), {"revision": 12}
        policy = Mock()
        policy.cutoff_value.return_value = 0.4
        empty = ([], dict(totals, side=0, modelActions=0), None)
        cutoff = ([dict(oldValue=0.1, reward=0.2)], dict(totals, side=1, modelActions=1), (game, board))
        samples, matches = assemble(policy, None, [], 0.97, {}, "", prepared=[empty, cutoff])
        self.assertEqual([m["side"] for m in matches], [0, 1])
        self.assertAlmostEqual(samples[0]["return"], 0.6)
        policy.cutoff_value.assert_called_once_with(game, board, 1)

    def test_opponent_turn_rewards_go_to_previous_own_decision(self):
        command = dict(kind="EndTurn", unit=0, cell=0, target=0, attack=None, skill=None)
        sides = (1, 0, 1, 0)
        rewards = [[0.02, 0], [0.04, 0], [0.03, 0.01], [0.08, 0]]
        decisions = [(dict(revision=i, player=s), dict(type="step", player=s, before=i, action=command, legal={}, rewards=rewards[i]))
                     for i, s in enumerate(sides)]
        decisions.append(({"revision": 4, "player": 1}, dict(type="end", status="completed", actions=4,
                                                            winner=1, reason="won", roundsStarted=2, rewards=[-1, 1])))
        policy = Mock(sha="learner")
        policy.episode.return_value.encode.side_effect = lambda *args: ({}, None)
        receipts = [dict(seed=42, side=0, revision=i, action=policy_command(decisions[i][0], command),
                         oldLogP=0., oldValue=0.) for i in (1, 3)]
        with (tempfile.TemporaryDirectory() as temp, patch("ppo_samples.decision_steps", return_value=iter(decisions)),
              patch("ppo_samples.policy_episode", return_value=policy.episode.return_value),
              patch("ppo_samples.prepare_terrain")):
            folder = Path(temp)
            (folder / "side-0").mkdir()
            with gzip.open(folder / "side-0/episode-42.jsonl.gz", "wb") as replay:
                header = dict(schema=LIVE_SCHEMA, trainingRewardVersion=REWARD_VERSION, seed=42, build={},
                              policy=dict(side=0, modelSha256="learner", opponentSha256="other"))
                replay.write(orjson.dumps(header) + b'\n{"first":1,"orientation":"vertical"}\n')
            receipt_file(folder / "side-0", 42).write_bytes(orjson.dumps(receipts))
            (first, last), (match,) = assemble(policy, folder, [(0, 42, [2, 2])], 1., {}, "other")
        self.assertAlmostEqual(match["rewards"][0], -0.83)
        self.assertAlmostEqual(match["rewards"][1], 1.01)
        self.assertEqual(match["terminalRewards"], [-1, 1])
        self.assertAlmostEqual(first["reward"], 0.07)
        self.assertAlmostEqual(last["reward"], 0.08)
        self.assertAlmostEqual(first["return"], -0.85)
        self.assertAlmostEqual(last["return"], -0.92)
