"""Regression cases for the probabilities and terminal scores used in online self-play."""
import json
import math
from concurrent.futures import ThreadPoolExecutor, wait
from pathlib import Path
import shutil
import tempfile
from threading import Event
import unittest
from unittest.mock import MagicMock, Mock, patch

import numpy as np
import torch

from encoding import CELL_LAYOUT, FEATURES, TOKEN_FIELDS, encoder_sha256
from policy import MASKED_SCORE, PointPolicy, action_log_probs, collate, decode_command
from ppo import lock_output, main, publish_round, snapshot, train_round, update
from ppo_rollouts import WORKER_PROTOCOL
from prepare import atomic_json, digest
from replay import REWARD_VERSION


class ResumeControlTest(unittest.TestCase):
    def test_round_publication_retries_only_transient_windows_errors(self):
        busy = PermissionError("directory busy")
        busy.winerror = 5
        staging, published = Mock(), Mock()
        published.exists.return_value = False
        staging.rename.side_effect = [busy, None]
        with patch("ppo.time.sleep") as sleep:
            publish_round(staging, published)
            sleep.assert_called_once()
            self.assertEqual(staging.rename.call_count, 2)
        for exists, error, attempts in [(True, busy, 1), (False, PermissionError(), 1), (False, busy, 11)]:
            staging.reset_mock()
            published.exists.return_value = exists
            staging.rename.side_effect = error
            with patch("ppo.time.sleep"), self.assertRaises(PermissionError):
                publish_round(staging, published)
            self.assertEqual(staging.rename.call_count, attempts)

    def test_failed_encoding_drains_in_flight_file_readers_before_discarding_generation(self):
        reading, finish_reading, read_complete = Event(), Event(), Event()
        def encode(folder, episode, *args):
            if episode[0] == 0:
                self.assertTrue(reading.wait(5))
                raise ValueError("Mismatched live PPO decision")
            reading.set()
            self.assertTrue(finish_reading.wait(5))
            (folder / "reader-finished").touch()
            read_complete.set()

        def play(player, folder, *args, on_episode, learner, opponent, learner_graphs, lanes):
            self.assertEqual(lanes, 1)
            self.assertIsNone(learner_graphs)
            self.assertIsNone(opponent)
            folder.mkdir()
            episodes = [(0, 1, [1, 1]), (1, 1, [1, 1])]
            for episode in episodes:
                on_episode(episode)
            return episodes, {}

        def drain(pending):
            finish_reading.set()
            return wait(pending)

        with (tempfile.TemporaryDirectory() as tmp, ThreadPoolExecutor(2) as pool,
              patch("ppo.RolloutPolicy", return_value=Mock(sha=digest(b"initial"), identity={})),
              patch("ppo.encode_episode", side_effect=encode), patch("ppo.collect_games", side_effect=play),
              patch("ppo.wait", side_effect=drain), patch("ppo.update") as optimize):
            root = Path(tmp)
            (root / "initial.pt").write_bytes(b"initial")
            config = {"build": {}, "randomSeed": 1, "ppo": {"actionNoise": 0., "lambda": 0.97}}
            with self.assertRaisesRegex(ValueError, "Mismatched"):
                train_round(root, None, config, 1, "cpu", 1, 1, sample_pool=pool)
            optimize.assert_not_called()
            self.assertTrue(read_complete.is_set())
            self.assertEqual([f.name for f in root.iterdir()], ["initial.pt"])

    def test_one_pool_spans_generations_and_closes_after_requested_save(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            player, source = root / "player.exe", root / "weights.pt"
            player.touch()
            source.write_bytes(b"weights")
            atomic_json(root / "simulation-build.json", {"policyWorkerProtocol": WORKER_PROTOCOL})
            lifetime = MagicMock()
            saved = []

            def initialize(selected, initial):
                shutil.copyfile(selected, initial)
                return digest(initial.read_bytes())

            def train(root, player, config, generation, device, seed, pairs, skipped, report, *, rollout_device,
                      reserve_players, sample_pool, initial_opponent, learner_graphs):
                self.assertIsNone(learner_graphs)
                self.assertIsNone(initial_opponent)
                self.assertIs(reserve_players, lifetime.__enter__.return_value)
                if saved:
                    self.assertIs(sample_pool, self.encoder)
                self.encoder = sample_pool
                lifetime.__exit__.assert_not_called()
                return dict(generation=generation, wins=1, losses=1, truncated=0, meanScore=0.)

            def report(phase, **fields):
                if phase == "saved":
                    lifetime.__exit__.assert_not_called()
                    saved.append(fields["savedGeneration"])

            with (patch("ppo.initialize_checkpoint", side_effect=initialize), patch("ppo.train_round", side_effect=train),
                  patch("ppo.resident_players", return_value=lifetime) as open_pool):
                run = root / "run"
                result = main([str(source), str(player), str(run), "--iterations", "3", "--pairs", "1", "--device", "cpu"],
                              report, should_stop=lambda: len(saved) == 2)
            self.assertEqual((result, saved), ("stopped", [1, 2]))
            open_pool.assert_called_once_with(player, run / "player-logs", lanes=1)
            lifetime.__exit__.assert_called_once_with(None, None, None)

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

            def play(player, games, seed, pairs, *args, **kwargs):
                games.mkdir()
                episodes = [(side, seed, [1, 1]) for side in (0, 1)]
                for side in (0, 1):
                    directory = games / f"side-{side}"
                    directory.mkdir()
                    (directory / f"episode-{seed}.jsonl.gz").touch()
                for episode in reversed(episodes):
                    kwargs["on_episode"](episode)
                return episodes, {"rolloutWorkers": 2}

            def encode(games, episode, identity, model_sha, opponent_sha, build, gae_lambda):
                side, seed, counts = episode
                match = dict(build=build, status="completed", winner=0, side=side, seed=seed, rounds=1,
                             openingSha256="opening", rewards=[1., -1.], modelActions=counts[side])
                return [side], match, None

            optimizer = Mock(**{"state_dict.return_value": {"step": 1}})
            args = [str(source), str(player), str(run), "--additional-games", "2"]
            with (patch("infer.verify_matches", side_effect=AssertionError("PPO ran the replay verifier")),
                  patch("ppo.initialize_checkpoint", side_effect=initialize), patch("ppo.RolloutPolicy", side_effect=load_policy) as learner,
                  patch("ppo.Policy", side_effect=load_policy) as seed_policy,
                  patch("ppo.collect_games", side_effect=play) as collector, patch("ppo.encode_episode", side_effect=encode),
                  patch("ppo.ProcessPoolExecutor", side_effect=lambda *a, **kw: ThreadPoolExecutor(1)),
                  patch("ppo.update", side_effect=lambda *args: (optimizer, {})) as update):
                self.assertEqual(main(args + ["--device", "cpu"]), "finished")
                self.assertEqual(str(learner.call_args.kwargs["device"]), "cpu")
                self.assertEqual(str(collector.call_args.args[9]), "cpu")
                self.assertEqual(update.call_args.args[1], [0, 1])
                first = snapshot(run, 1)
                optimizer_file = first.with_name("optimizer.pt")
                with (patch("torch.cuda.is_available", return_value=True),
                      patch("torch.cuda.is_bf16_supported", return_value=True),
                      patch("ppo.retire_checkpoint", side_effect=OSError("interrupted cleanup"))):
                    with self.assertRaisesRegex(OSError, "interrupted cleanup"):
                        main(args + ["--resume", "--device", "cuda"])
                self.assertEqual(str(learner.call_args.kwargs["device"]), "cuda")
                self.assertEqual(str(collector.call_args.args[9]), "cuda")
                seed_policy.assert_called_once_with(snapshot(run, 0), torch.device("cuda"))
                self.assertEqual(collector.call_args.kwargs["opponent"].sha, digest(source.read_bytes()))
                self.assertTrue(first.is_file())
                self.assertTrue(snapshot(run, 2).is_file())
                self.assertEqual(update.call_args.args[2], optimizer_file)
                with patch("torch.cuda.is_available", return_value=True), patch("torch.cuda.is_bf16_supported", return_value=True):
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
            saved = json.loads((root / "summary.json").read_bytes())["config"]["ppo"]
            self.assertEqual(saved["actionNoise"], 0.)
            retired = dict(skipEndTurn=0, packedTokens=1, bf16=0)
            self.assertFalse(saved.keys() & retired.keys())
            legacy = json.loads((root / "config.json").read_bytes())
            legacy["ppo"].update(retired)
            atomic_json(root / "config.json", legacy)
            args = [str(initial), str(player), str(root), "--resume", "--device", "cpu"]
            self.assertEqual(main(args, should_stop=lambda: True), "stopped")
            self.assertEqual(json.loads((root / "config.json").read_bytes()), legacy)
            self.assertEqual(json.loads((root / "summary.json").read_bytes())["config"]["ppo"], saved)
            with self.assertRaisesRegex(ValueError, "Resume source"):
                main(args + ["--epochs", "10"])
            for name in ("skip-end-turn", "packed-tokens", "bf16"):
                for prefix in ("--", "--no-"):
                    with self.subTest(option=prefix+name), patch("sys.stderr"), self.assertRaises(SystemExit) as error:
                        main(args + [prefix+name])
                    self.assertEqual(error.exception.code, 2)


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
                    ("Wait", 1, 17, None, 0, 17), ("Skill", 1, 200, "cast", None, 16)]
        tokens = np.zeros((2,TOKEN_FIELDS),dtype=np.int32)
        tokens[:,0], tokens[:,1] = [1,2], -1
        board = dict(board=tokens[:,:4].copy(), board_features=np.zeros((2, FEATURES), np.float16),
                     actors=np.array([[-1,1],[1,1]], np.int32))
        local = dict(tokens=tokens, effects=np.zeros((0,3), np.int32), effect_features=np.zeros((0,8), np.float16), query=1, features=np.zeros((2, FEATURES), np.float16), value=0.)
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
