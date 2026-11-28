"""Regression cases for the probabilities and terminal scores used in online self-play."""
import json
import math
from pathlib import Path
import shutil
import tempfile
import unittest
from unittest.mock import Mock, patch

import numpy as np
import torch

from encoding import CELL_LAYOUT, FEATURES, TOKEN_FIELDS, encoder_sha256
from policy import MASKED_SCORE, PointPolicy, action_log_probs, collate, decode_command
from ppo import lock_output, main, snapshot, update
from prepare import atomic_json, digest
from replay import REWARD_VERSION


class ResumeControlTest(unittest.TestCase):
    def test_rotates_checkpoints_and_recovers_after_interrupted_cleanup(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            player, source, run = root / "player.exe", root / "selected.pt", root / "run"
            player.touch()
            source.write_bytes(b"selected weights")
            atomic_json(root / "simulation-build.json", {"buildGuid": "test"})

            def initialize(selected, initial):
                shutil.copyfile(selected, initial)
                return digest(initial.read_bytes())

            def load_policy(path, *args, **kwargs):
                return Mock(sha=digest(path.read_bytes()), identity={}, rollout=None,
                            **{"model.state_dict.return_value": {"weight": torch.ones(1)}})

            def play(player, games, seed, pairs, *args):
                games.mkdir()
                for side in (0, 1):
                    directory = games / f"side-{side}"
                    directory.mkdir()
                    (directory / f"episode-{seed}.jsonl.gz").touch()
                return [(side, seed, [1, 1]) for side in (0, 1)], {"rolloutWorkers": 2}

            def assemble(learner, games, episodes, gae_lambda, build, opponent_sha):
                return [], [dict(build=build, status="completed", winner=0, side=side, seed=seed,
                                 openingSha256="opening", rewards=[1., -1.], modelActions=counts[side])
                            for side, seed, counts in episodes]

            optimizer = Mock(**{"state_dict.return_value": {"step": 1}})
            args = [str(source), str(player), str(run), "--additional-games", "2"]
            with (patch("infer.verify_matches", side_effect=AssertionError("PPO ran the replay verifier")),
                  patch("ppo.initialize_checkpoint", side_effect=initialize), patch("ppo.RolloutPolicy", side_effect=load_policy) as learner,
                  patch("ppo.collect_games", side_effect=play) as collector, patch("ppo.assemble", side_effect=assemble),
                  patch("ppo.update", side_effect=lambda *args: (optimizer, {})) as update):
                self.assertEqual(main(args + ["--device", "cpu"]), "finished")
                self.assertEqual(str(learner.call_args.kwargs["device"]), "cpu")
                self.assertEqual(str(collector.call_args.args[9]), "cpu")
                first = snapshot(run, 1)
                optimizer_file = first.with_name("optimizer.pt")
                with patch("torch.cuda.is_available", return_value=True), patch("ppo.retire_checkpoint", side_effect=OSError("interrupted cleanup")):
                    with self.assertRaisesRegex(OSError, "interrupted cleanup"):
                        main(args + ["--resume", "--device", "cuda"])
                self.assertEqual(str(learner.call_args.kwargs["device"]), "cuda")
                self.assertEqual(str(collector.call_args.args[9]), "cuda")
                self.assertTrue(first.is_file())
                self.assertTrue(snapshot(run, 2).is_file())
                self.assertEqual(update.call_args.args[2], optimizer_file)
                with patch("torch.cuda.is_available", return_value=True):
                    # Execution devices can change at a generation boundary in an existing experiment.
                    self.assertEqual(main(args + ["--resume", "--device", "cuda", "--rollout-device", "cpu"]), "finished")
                self.assertEqual(str(learner.call_args.kwargs["device"]), "cpu")
                self.assertEqual(str(collector.call_args.args[9]), "cpu")
                self.assertEqual(str(update.call_args.args[3]), "cuda")
                self.assertEqual(update.call_args.args[4]["actionNoise"], 0.05)

            self.assertEqual((run / "initial.pt").read_bytes(), source.read_bytes())
            self.assertEqual(list(run.glob("round-*/policy.pt")), [snapshot(run, 3)])
            self.assertEqual(list(run.glob("round-*/optimizer.pt")), [snapshot(run, 3).with_name("optimizer.pt")])
            self.assertTrue(first.with_name("metrics.json").is_file())
            self.assertTrue(first.with_name("games").is_dir())
            self.assertTrue((first.with_name("games") / "matches.json").is_file())
            self.assertEqual(list(run.glob("round-*/games/**/*.jsonl.gz")), [])
            self.assertEqual(len(list(run.glob("round-*/metrics.json"))), 3)
            self.assertEqual(json.loads((run / "summary.json").read_bytes())["rounds"][-1]["actionNoise"], 0.05)

    def test_output_lock_is_released_after_an_exception(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            with self.assertRaisesRegex(RuntimeError, "Another training process"):
                with lock_output(root), lock_output(root):
                    self.fail("Two writers acquired the same run")
            with lock_output(root):
                self.assertTrue((root / ".training.lock").is_file())

    def test_additional_games_start_after_an_existing_short_generation(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            player, initial = root / "player.exe", root / "initial.pt"
            player.touch()
            initial.write_bytes(b"seed")
            atomic_json(root / "simulation-build.json", {"buildGuid": "test"})
            settings = dict(epochs=1, batchSize=31, lr=0.00002, clip=0.2, valueWeight=0.5,
                            targetKL=0.025, gamma=1., **{"lambda":0.97})
            sha = digest(initial.read_bytes())
            atomic_json(root / "config.json", dict(format=2, sourceSha256=sha, inputLayout=CELL_LAYOUT,
                        trainingRewardVersion=REWARD_VERSION, encoderSha256=encoder_sha256(), pairs=12, firstSeed=90, randomSeed=13,
                        initialSha256=sha, ppo=settings, build={"buildGuid": "test"}))
            first = root / "round-001"
            first.mkdir()
            (first / "policy.pt").write_bytes(b"model")
            (first / "optimizer.pt").write_bytes(b"optimizer")
            atomic_json(first / "metrics.json", dict(generation=1, pairs=8, firstSeed=90, completed=15,
                        truncated=1, opponentGeneration=0, opponentSha256=sha, parentSha256=sha,
                        checkpointSha256=digest(b"model"), optimizerSha256=digest(b"optimizer")))
            report = Mock()
            end = main([str(initial), str(player), str(root), "--resume", "--additional-games", "4",
                        "--device", "cpu"], report, should_stop=lambda: True)
            self.assertEqual(end, "stopped")
            report.assert_called_once_with("ready", generation=1, savedGeneration=1, savedGames=16,
                                           startGames=16, targetGames=20)
            self.assertEqual(json.loads((root / "summary.json").read_bytes())["config"]["ppo"]["actionNoise"], 0.)


class PointCommandProbabilityTest(unittest.TestCase):
    def test_noise_uses_uniform_legal_candidates_only(self):
        scores = torch.tensor([[math.log(9), MASKED_SCORE, 0.], [MASKED_SCORE, 0., MASKED_SCORE]], requires_grad=True)
        mixed = action_log_probs(scores, 0.2)
        torch.testing.assert_close(mixed.exp(), torch.tensor([[0.82, 0., 0.18], [0., 1., 0.]]))
        (-mixed[0, 2]).backward()
        self.assertTrue(torch.isfinite(scores.grad).all())
        self.assertEqual(scores.grad[0, 1].item(), 0.)

    def test_rollout_and_update_use_the_same_unit_landing_and_release_probabilities(self):
        obs = {"player": 0, "units": [{"id": 1, "side": 0, "cell": 16}]}
        legal = {"routes": [{"unit": 1, "start": 16, "budget": 2, "cells": [16, 17], "costs": [1, 1]}]}
        rows = [(0, 0, 0, -1, -1, -1), (1, 1, 1, -1, -1, 0), (1, 2, 1, -1, -1, 0),
                (1, 1, 5, 0, -1, 0)]
        commands = [("EndTurn", 0, 0, None, 0, 0), ("Wait", 1, 16, None, 0, 16),
                    ("Wait", 1, 17, None, 0, 17), ("Skill", 1, 200, "cast", 0, 16)]
        tokens = np.zeros((2,TOKEN_FIELDS),dtype=np.int32)
        tokens[:,0], tokens[:,1] = [1,2], -1
        board = dict(board=tokens[:,:4].copy(), board_features=np.zeros((2, FEATURES), np.float16),
                     actors=np.array([[-1,1],[1,1]], np.int32))
        local = dict(tokens=tokens, query=1, features=np.zeros((2, FEATURES), np.float16), value=0.)
        finish = dict(local, choices=np.asarray(rows[:1], np.int32), geometry=np.zeros((1,8), np.float16))
        activate = dict(local, choices=np.asarray(rows[1:], np.int32), geometry=np.zeros((3,8), np.float16))
        # Each enabled conditional choice has uniform probability under zero logits.
        by_action = {("EndTurn", None): 0.5, ("Wait", 16): 0.125, ("Wait", 17): 0.25, ("Skill", 16): 0.125}
        samples = [dict(board, **finish, label=0), *(dict(board, **activate, label=i) for i in range(3))]

        model = PointPolicy(3, width=16, heads=2, layers=1).eval()
        device = torch.device("cpu")
        threads = torch.get_num_threads()
        self.addCleanup(torch.set_num_threads, threads)
        torch.set_num_threads(1)
        with torch.no_grad():
            for param in model.parameters():
                param.zero_()
            logp, _ = model.policy_logprob(collate(samples, device))
        torch.testing.assert_close(logp.exp(), torch.tensor(list(by_action.values())))
        self.assertAlmostEqual(logp.exp().sum().item(), 1.)

        game = Mock()
        game.selection.return_value = (board, [0,1])
        game.local_options.return_value = (activate, commands[1:])
        generator = torch.Generator().manual_seed(20)
        observed = set()
        for _ in range(160):
            action, _, logged = decode_command(model, game, obs, legal, device, generator)
            key = action["release"]["kind"], action["landing"]
            self.assertAlmostEqual(math.exp(logged), by_action[key], places=6)
            observed.add(key)
            if observed == by_action.keys():
                break
        self.assertEqual(observed, set(by_action))

        with torch.random.fork_rng(devices=[]):
            torch.manual_seed(21)
            model = PointPolicy(3, width=16, heads=2, layers=1).eval()
        noise = 0.3
        batch = collate(samples, device)
        noisy_logp, _ = model.policy_logprob(batch, noise)
        plain_logp, _ = model.policy_logprob(batch)
        self.assertFalse(torch.allclose(noisy_logp, plain_logp))
        self.assertAlmostEqual(noisy_logp.exp().sum().item(), 1., places=6)
        expected = dict(zip(by_action, noisy_logp.detach().tolist(), strict=True))
        generator.manual_seed(22)
        observed.clear()
        for _ in range(160):
            action, _, logged = decode_command(model, game, obs, legal, device, generator, action_noise=noise)
            key = action["release"]["kind"], action["landing"]
            self.assertAlmostEqual(logged, expected[key], places=5)
            observed.add(key)
            if observed == expected.keys():
                break
        self.assertEqual(observed, set(expected))
        with torch.no_grad():
            _, values = model.policy_logprob(batch, noise)
        trajectories = [dict(s, oldLogP=logp, oldValue=value, advantage=i, **{"return": float(i)})
                        for i, (s, logp, value) in enumerate(zip(samples, expected.values(), values.tolist(), strict=True))]
        reports = []
        _, stats = update(Mock(model=model), trajectories, None, device,
                          dict(lr=0.001, batchSize=2, actionNoise=noise, epochs=1,
                               clip=0.2, valueWeight=0.5, targetKL=0.025), seed=17,
                          report=lambda phase, **fields: reports.append(fields))
        self.assertGreater(stats["policyHeadsChangeL2"], 0)
        expected_batches = (len(samples) + 1) // 2
        self.assertEqual({r["stageUnit"] for r in reports}, {"optimizer-batches"})
        self.assertEqual([r["stageDone"] for r in reports], list(range(expected_batches + 1)))
        self.assertEqual(reports[-1]["stageEpoch"], 1)


if __name__ == "__main__":
    unittest.main()
