"""Local visibility, translation, observation deltas and target-bound attack forecasts."""

from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
from types import SimpleNamespace
from unittest.mock import patch
import base64
import gzip
import math
import socket
import struct
import tempfile
import unittest

import numpy as np
import orjson
import torch

from encoding import ATTACKS_RECEIVED_FEATURE, CELL_LAYOUT, Episode, UNIT_ACTED_FEATURE, encoder_sha256, model_decision, vocabulary
from encoding import FLYING_FEATURE, CAVALRY_FEATURE, MAGICAL_FEATURE
from infer import LiveEpisode, Policy
from policy import PointPolicy, collate, ppo_batch, decode_command, predict, selection_batch, local_batch
from ppo import RolloutPolicy, main
from prepare import atomic_json
from replay import LIVE_SCHEMA, REWARD_VERSION, decision_steps, policy_command


def unit(key, side, cell, kind="scout", **changes):
    base = dict(
        id=key,
        type=kind,
        side=side,
        cell=cell,
        hp=8,
        maxHp=10,
        shield=0,
        maxShield=0,
        armor=0,
        sp=4,
        maxSp=6,
        move=3,
        remainingMove=3,
        attacksReceivedThisTurn=0,
        acted=False,
        moved=False,
        Healed=False,
        NextAttackTurn=0,
        MovementSpent=0,
        TemporaryArmor=0,
        TemporaryMove=0,
        TemporaryShield=0,
        FacingLeft=False,
        UsedFirstAttackModes=0,
        Buffs=[],
        FormationShieldRemaining=0,
        GrantedShieldRemaining=0,
        attacks=[],
        Skills=[],
    )
    return dict(base, **changes)


def wait_at(key, cell):
    return dict(kind="Wait", unit=key, cell=cell, attack=None, skill=None, target=0)


END = dict(kind="EndTurn", unit=0, cell=0, attack=None, skill=None, target=0)


class CellTokenTest(unittest.TestCase):
    def setUp(self):
        attack = dict(
            id="bolt",
            Minimum=4,
            Maximum=8,
            Strikes=2,
            MinRange=1,
            MaxRange=3,
            ReloadTurns=1,
            Scatter=False,
            Indirect=False,
            SkillOnly=False,
        )
        skill = dict(
            id="beam",
            type="Spell",
            mode="Target",
            AttackId="bolt",
            Cooldown=3,
            SpCost=4,
            IsPassive=False,
            UsesAttackAction=True,
            cast=dict(
                targetType=1,
                minRange=2,
                range=7,
                radius=3,
                count=2,
                relocation=4,
                ownerOnly=False,
                woundedOnly=True,
            ),
        )
        self.catalog = [
            dict(id=k, attacks=[attack], skills=[skill], FootprintWidth=w, FootprintHeight=h)
            for k, w, h in (("scout", 1, 1), ("beast", 2, 3))
        ]
        self.initial = dict(
            size=20,
            roleIds=[None, None],
            catalog=self.catalog,
            prices={"scout": 20, "beast": 30},
            center=10 * 20 + 10,
            zoneSize=1,
            budget=100,
            terrain=[],
        )
        self.obs = dict(revision=0, player=0, ownTurns=[1, 1], units=[])
        self.legal = dict(endTurn=True, moves=[], skills=[])
        torch.set_num_threads(1)

    def test_unit_and_attack_names_only_identify_commands(self):
        def encode(name, mode, tags):
            attack = dict(self.catalog[0]["attacks"][0], id=mode, damageType="Physical")
            catalog = [dict(self.catalog[0], id=name, attacks=[attack], tags=tags)]
            game = Episode(dict(self.initial, catalog=catalog, prices={name: 20}), vocabulary(catalog))
            actor = unit(7, 0, 210, name, attacks=[attack], Skills=[dict(Id="beam", ReadyOwnTurn=0)])
            obs = dict(self.obs, units=[actor, unit(9, 1, 211, name)])
            target = dict(kind="Attack", id=mode, targets=[9], forecasts=[])
            legal = dict(self.legal, moves=[dict(unit=7, cell=210, attacks=[target])])
            sample, commands = game.encode(obs, legal, dict(wait_at(7, 210), kind="Attack", attack=mode, target=9))
            self.assertEqual(commands[sample["label"]], ("Attack", 7, 210, mode, 9, 210))
            self.assertEqual(set(game.vocab), {"<pad>", "<cell>", "<unit>", "<attack>", "skill/beam", "<end-turn>"})
            return sample

        original = encode("scout", "bolt", "Infantry, ShieldBearer")
        renamed = encode("other", "alt", "Beast, Hero")
        for field in original:
            np.testing.assert_array_equal(original[field], renamed[field], err_msg=field)

    def test_flags_use_effective_snapshots_and_keep_distinct_attack_rows(self):
        first = dict(self.catalog[0]["attacks"][0], damageType="Physical")
        second = dict(first, id="second", damageType="Magical")
        self.catalog[0].update(tags="Flying, Beast", attacks=[first, second])
        game = Episode(self.initial, vocabulary(self.catalog))
        actor = unit(1, 0, 210, attacks=[first, second])
        obs = dict(self.obs, units=[actor, unit(2, 1, 211, tags="Cavalry")])
        attacks = [dict(kind="Attack", id=a["id"], targets=[2], forecasts=[]) for a in actor["attacks"]]
        legal = dict(self.legal, moves=[dict(unit=1, cell=210, attacks=attacks)])
        sample, commands = game.encode(obs, legal, wait_at(1, 210))
        columns = [FLYING_FEATURE, CAVALRY_FEATURE, MAGICAL_FEATURE]
        roots = sample["board_features"][[game.board_index[1], game.board_index[2]]]
        np.testing.assert_array_equal(roots[:, columns], [[1, 0, 0], [0, 1, 0]])
        rows = sample["choices"][1:, 3]
        self.assertNotEqual(*rows)
        self.assertEqual([c[3] for c in commands[1:]], ["bolt", "second"])
        np.testing.assert_array_equal(sample["features"][rows][:, columns], [[0, 0, 0], [0, 0, 1]])
        updated = dict(actor, tags="CavalryOrFlying, ShieldBearer", attacks=[dict(first, damageType="Magical"), second])
        game.observe(dict(self.obs, baseRevision=0, revision=1, changedUnits=[updated], removedUnits=[]))
        _, features, _ = game.fragments[1]
        np.testing.assert_array_equal(features[:, columns], [[1, 1, 0], [0, 0, 1], [0, 0, 1]])

    def test_old_forecast_checkpoint_collapses_ids_without_losing_skill_or_forecast(self):
        names = ["<pad>", "<cell>", "unit/beast", "unit/scout", "attack/bolt", "skill/beam", "<end-turn>"]
        network = dict(width=16, heads=2, layers=1)
        identity = dict(format=2, catalog=self.catalog, vocab={k: i for i, k in enumerate(names)}, network=network,
                        inputLayout="board-selection-local5-forecasts-v1", trainingRewardVersion=REWARD_VERSION,
                        encoderSha256="c2bc7979aba76aeb02e31bc6295e8d48deb51f736fff685621b04247680ea5c4")
        old = PointPolicy(len(names), **network).state_dict()
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "policy.pt"
            torch.save(dict(identity=identity, weights=old), path)
            policy = Policy(path, "cpu")
            self.assertTrue(policy.transferred)
            weights, vocab = policy.model.state_dict(), policy.identity["vocab"]
            torch.testing.assert_close(weights["names.weight"][vocab["<unit>"]], old["names.weight"][2:4].mean(0))
            torch.testing.assert_close(weights["names.weight"][vocab["<attack>"]], old["names.weight"][4])
            torch.testing.assert_close(weights["names.weight"][vocab["skill/beam"]], old["names.weight"][5])
            for key in ("forecast_out.weight", "forecast.weight", "end_query"):
                torch.testing.assert_close(weights[key], old[key])
            self.assertEqual(weights["features.weight"][:, 27:30].count_nonzero(), 0)
            torch.testing.assert_close(weights["offset.weight"], 2 * old["offset.weight"])
            torch.save(dict(identity=policy.identity, weights=weights), path)
            self.assertFalse(Policy(path, "cpu").transferred)

    def test_optional_objectives_map_origin_terrain_and_no_unit_price(self):
        from encoding import TERRAIN_COLUMNS, OBJECTIVE_FEATURE
        init = dict(self.initial, width=37, height=23,
                    terrain=[dict(cell=i, kind=k) for i,k in enumerate(TERRAIN_COLUMNS)])
        for k in ("roleIds", "prices", "budget", "center", "zoneSize"):
            del init[k]
        game = Episode(init, vocabulary(self.catalog))
        self.assertEqual(game.pivot, (18, 11))
        np.testing.assert_array_equal(game.terrain[:8, list(TERRAIN_COLUMNS.values())], np.eye(8))
        self.assertFalse(game.terrain[:, 5:7].any())
        objectives = Episode(dict(init, objectiveCells=[1, 3, 335]), game.vocab)
        np.testing.assert_array_equal(np.flatnonzero(objectives.terrain[:, OBJECTIVE_FEATURE]), [1, 3, 335])
        np.testing.assert_array_equal(objectives.board_tiles, game.board_tiles)
        legacy = Episode(dict(init, center=0, zoneSize=3, budget=5, prices={"scout": 100}), game.vocab)
        np.testing.assert_array_equal(np.flatnonzero(legacy.terrain[:, OBJECTIVE_FEATURE]), [0, 1, 37, 38])
        self.assertFalse(legacy.terrain[:, 5].any())
        obs = dict(self.obs, units=[unit(1, 0, 389, attacks=self.catalog[0]["attacks"])])
        for episode in (game, legacy):
            board, _ = episode.selection(obs, self.legal)
            self.assertEqual(board["board_features"][-1, 3], 0)
            self.assertEqual(episode.fragments[1][1][1, 3], 4/32)
        np.testing.assert_array_equal(game.fragments[1][1], legacy.fragments[1][1])

    def test_shared_price_layout_migrates_without_zeroing_other_row_types(self):
        vocab = vocabulary(self.catalog)
        network = dict(width=16, heads=2, layers=1)
        old = PointPolicy(len(vocab), **network).state_dict()
        identity = dict(format=2, catalog=self.catalog, vocab=vocab, network=network,
                        inputLayout="board-selection-local10-shared-forecasts-v2", trainingRewardVersion=REWARD_VERSION,
                        encoderSha256="3686b738eb69aa4aea4c7935ea3ad47a9c05e63e95d22c90b0fef01f24565f1e")
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "weights.pt"
            torch.save(dict(identity=identity, weights=old), path)
            loaded = Policy(path, "cpu")
            self.assertTrue(loaded.transferred)
            self.assertEqual(loaded.identity["inputLayout"], CELL_LAYOUT)
            torch.testing.assert_close(old, loaded.model.state_dict())

    def test_edge_and_multicell_footprint_include_overlapping_entities(self):
        game = Episode(dict(self.initial, size=25), vocabulary(self.catalog))
        actor = unit(1, 0, 312, kind="beast")
        # A 2x3 footprint still observes [2,22] around (12,12). The hostile overlaps x=2.
        obs = dict(self.obs, units=[actor, unit(2, 1, 301, kind="beast"), unit(3, 1, 323)])
        game.observe(obs)
        rows, _, ids, _, tiles = game.view(actor, self.legal)
        self.assertEqual(set(tiles), {y * 25 + x for x in range(2, 23) for y in range(2, 23)})
        self.assertEqual(set(ids), {1, 2})
        self.assertTrue(np.all(rows[ids[1], 2:4] == 0))
        self.assertEqual(len(game.window(unit(5, 0, 0))[0]), 121)
        self.assertEqual(len(game.window(unit(5, 0, 312))[0]), 441)
        board = Episode(dict(self.initial, size=16, center=119), game.vocab)
        self.assertEqual(len(board.window(unit(5, 0, 119))[0]), 256)
        rectangle = Episode(dict(self.initial, width=8, height=5, center=20), game.vocab)
        self.assertEqual(len(rectangle.window(unit(5, 0, 3))[0]), 8 * 5)

    def test_translation_board_size_and_offscreen_units_do_not_change_input_or_score(self):
        def position(width, shift):
            at = lambda x, y: (y + shift) * width + x + shift
            initial = dict(
                self.initial, size=width, center=at(9, 9), terrain=[dict(kind="Forest", cell=at(11, 10))]
            )
            game = Episode(initial, vocabulary(self.catalog))
            obs = dict(
                self.obs,
                units=[unit(1, 0, at(10, 10)), unit(2, 1, at(12, 10)), unit(3, 1, at(21, 10))],
            )
            legal = dict(self.legal, moves=[dict(unit=1, cell=at(11, 10), attacks=[])])
            action = wait_at(1, at(11, 10))
            sample = game.encode(obs, legal, action)[0]
            changed = dict(
                obs, revision=1, units=[*obs["units"][:2], dict(obs["units"][2], hp=1, cell=at(22, 10))]
            )
            other = game.encode(changed, legal, action)[0]
            self.assertFalse(np.array_equal(sample["board"], other["board"]))
            for name in ("tokens", "features", "query", "geometry", "choices"):
                np.testing.assert_array_equal(other[name], sample[name])
            return sample

        a, b = position(23, 0), position(29, 3)
        for key in ("tokens", "features", "query", "geometry", "choices"):
            np.testing.assert_array_equal(a[key], b[key])
        model = PointPolicy(len(vocabulary(self.catalog)), width=16, heads=2, layers=1).eval()
        with torch.no_grad():
            for scores in model.score_releases(local_batch([a, b], "cpu")):
                torch.testing.assert_close(scores[0], scores[1])

    def test_selection_reads_only_terrain_and_units_then_builds_one_or_zero_windows(self):
        game = Episode(self.initial, vocabulary(self.catalog))
        actors = [unit(1, 0, 42, attacks=self.catalog[0]["attacks"]), unit(2, 0, 315, acted=True)]
        obs = dict(self.obs, units=[*actors, unit(3, 1, 316)])
        legal = dict(endTurn=False, moves=[dict(unit=1, cell=42, attacks=[])], skills=[], defer=[1, 2])
        board, candidates = game.selection(obs, legal)
        self.assertEqual(candidates, [0, 1, 2])
        self.assertEqual(len(board["board"]), 400 + 3)
        self.assertEqual(set(board["board"][:, 0]), {game.vocab["<cell>"], game.vocab["<unit>"]})
        self.assertEqual(board["actors"][:, 1].tolist(), [0, 1, 0])
        supplied, _ = game.selection(obs, {"endTurn": False, "actors": [1]})
        np.testing.assert_array_equal(supplied["actors"], board["actors"])
        self.assertEqual(board["board_features"][board["actors"][1:, 0], UNIT_ACTED_FEATURE].tolist(), [0, 1])
        changed = dict(
            obs,
            revision=1,
            recentReleases=({"kind": "never-read-by-selection"},),
            units=[dict(actors[0], attacks=[]), actors[1], obs["units"][2]],
        )
        second, _ = game.selection(changed, legal)
        for key in board:
            np.testing.assert_array_equal(board[key], second[key])
        model = PointPolicy(len(game.vocab), width=16, heads=2, layers=1).eval()
        with torch.no_grad():
            _, v = model.select_units(selection_batch([board], "cpu"))
            cutoff, _ = game.selection(obs, self.legal)
            torch.testing.assert_close(model.select_units(selection_batch([cutoff], "cpu"))[1], v)
        with patch.object(game, "view", wraps=game.view) as window:
            command, _ = predict(model, game, obs, legal, "cpu")
            self.assertEqual(set(command), {"unit", "landing", "release"})
            self.assertEqual(command["unit"], 1)
            self.assertEqual(window.call_count, 1)
            self.assertEqual(window.call_args.args[0]["id"], 1)
            end, _ = predict(model, game, obs, self.legal, "cpu")
            self.assertEqual(end["release"]["kind"], "EndTurn")
            self.assertEqual(window.call_count, 1)
            with self.assertRaisesRegex(ValueError, "selectable"):
                predict(model, game, obs, dict(self.legal, endTurn=False), "cpu")

    def test_deltas_match_full_rebuild_after_move_death_spawn_and_cooldown(self):
        actor = unit(1, 0, 210, NextAttackTurn=3)
        other = unit(2, 1, 209)
        init = dict(self.initial, observation=dict(self.obs, units=[actor, other]))
        game = Episode(init, vocabulary(self.catalog))
        unchanged = game.fragments[1]
        legal = dict(self.legal, moves=[dict(unit=1, cell=211, attacks=[])])
        replacement = unit(3, 1, 190)
        diff = dict(
            baseRevision=0, revision=1, player=0, ownTurns=[1, 1], changedUnits=[replacement], removedUnits=[2]
        )
        game.encode(diff, legal, wait_at(1, 211))
        self.assertIs(game.fragments[1], unchanged)
        self.assertFalse(any(2 in line for line in game.occupants))
        for obs, units in (
            (diff, [actor, replacement]),
            (
                dict(
                    baseRevision=1,
                    revision=2,
                    player=0,
                    ownTurns=[2, 1],
                    changedUnits=[dict(replacement, cell=191, hp=2)],
                    removedUnits=[],
                ),
                [actor, dict(replacement, cell=191, hp=2)],
            ),
        ):
            incremental = game.encode(obs, legal, wait_at(1, 211))[0]
            snapshot = dict(revision=obs["revision"], player=0, ownTurns=obs["ownTurns"], units=units)
            full = Episode(self.initial, game.vocab).encode(snapshot, legal, wait_at(1, 211))[0]
            for field in full:
                np.testing.assert_array_equal(full[field], incremental[field])
        self.assertEqual(game.fragments[1][1][0, 16], np.float16(1 / 5))
        with self.assertRaisesRegex(ValueError, "revision"):
            game.encode(dict(diff, baseRevision=8, revision=9), legal, wait_at(1, 211))

    def teleport(self):
        actor = unit(1, 0, 210, Skills=[dict(Id="beam", ReadyOwnTurn=0)])
        obs = dict(self.obs, units=[actor, unit(2, 0, 211), unit(3, 0, 212)])
        game = Episode(self.initial, vocabulary(self.catalog))
        skill = dict(unit=1, id="beam")
        legal = dict(self.legal, endTurn=False, actors=[1], skills=[
            dict(skill, cell=211, destinations=[230]), dict(skill, cell=212, destinations=[231, 230, 232])])
        return game, obs, legal

    def ppo_examples(self):
        game, obs, legal = self.teleport()
        action = dict(kind="Skill", unit=1, cell=230, skill="beam", attack=None, target=3, source=212)
        skill = game.encode(obs, legal, action)[0]
        end = game.encode(obs, dict(legal, endTurn=True), END)[0]
        actor = unit(7, 0, 2, attacks=self.catalog[0]["attacks"])
        victim = unit(9, 1, 19)
        forecast = dict(aim=9, target=9, hpMin=1, hpMax=5, shieldMin=0, shieldMax=1, roll=-1,
                        expected=3, healing=False, chance=.5)
        attack = dict(kind="Attack", id="bolt", targets=[9], forecasts=[forecast])
        legal = dict(self.legal, moves=[dict(unit=7, cell=2, attacks=[attack])])
        other = Episode(self.initial, game.vocab)
        strike = other.encode(dict(self.obs, units=[actor, victim]), legal,
                              dict(wait_at(7, 2), kind="Attack", attack="bolt", target=9))[0]
        return [strike, end, skill]

    def test_ppo_padded_inputs_preserve_values_probabilities_and_gradients(self):
        samples = self.ppo_examples()
        torch.manual_seed(351)
        model = PointPolicy(len(vocabulary(self.catalog)), width=32, heads=4, layers=2).eval()
        for device in ("cpu", "cuda") if torch.cuda.is_available() else ("cpu",):
            model.to(device)
            def evaluate(batch):
                model.zero_grad(set_to_none=True)
                scores, value = model.policy_logprob(batch, .05)
                (scores.sum() + value.sum()).backward()
                return [scores.detach(), value.detach()] + [w.grad.clone() for w in model.parameters()]
            gold = evaluate(collate(samples, device))
            batch = ppo_batch(samples, device)
            self.assertEqual(batch["local_rows"].tolist(), [0, 2])
            self.assertEqual(batch["next_rows"].tolist(), [1])
            self.assertEqual(batch["board_padding"].shape, (3, max(len(s["board"]) for s in samples)))
            self.assertLess(batch["board"].size(1), sum(len(s["board"]) for s in samples))
            self.assertLess(batch["tokens"].size(1), sum(len(samples[i]["tokens"]) for i in (0, 2)))
            self.assertEqual(batch["tokens_padding"].shape, (2, max(len(samples[i]["tokens"]) for i in (0, 2))))
            for ref, actual in zip(gold, evaluate(batch), strict=True):
                torch.testing.assert_close(actual, ref, rtol=1e-4, atol=2e-5)
            end = ppo_batch([samples[1]], device)
            self.assertNotIn("tokens", end)
            self.assertNotIn("choices", end)

    def test_trajectory_preparation_preserves_ppo_batches(self):
        from ppo_samples import prepare_terrain
        game, _, _ = self.teleport()
        examples = self.ppo_examples()
        prepared = [dict(sample) for sample in examples]
        prepare_terrain(prepared, game)
        self.assertIs(prepared[0]["board_terrain"], prepared[1]["board_terrain"])
        for order in ([2, 0, 1, 2], [1]):
            expected = ppo_batch([examples[i] for i in order], "cpu")
            actual = ppo_batch([prepared[i] for i in order], "cpu")
            torch.testing.assert_close(actual, expected, rtol=0, atol=0)
        # Future terrain fields with the same key must disable sharing.
        other = [dict(examples[0])]
        prepare_terrain(other, game)
        other[0]["board_terrain"][1][0, 0] += 1
        batch = ppo_batch([prepared[0], other[0]], "cpu")
        self.assertNotIn("board_lookup", batch)
        self.assertEqual(batch["board_features"][1, 0, 0] - batch["board_features"][0, 0, 0], 1.)

    def test_ppo_terrain_lookup_keeps_objectives_parents_and_padding_separate(self):
        from copy import deepcopy
        from encoding import OBJECTIVE_FEATURE
        strike, end, skill = self.ppo_examples()
        other = deepcopy(strike)
        other["board_features"][0, OBJECTIVE_FEATURE] = 1 - strike["board_features"][0, OBJECTIVE_FEATURE]
        other["tokens"][0, 2] += 1
        samples = [strike, other, skill, end]
        batch = ppo_batch(samples, "cpu")
        for key, features, entries in (("board", "board_features", samples),
                                       ("tokens", "features", samples[:-1])):
            mask = batch[key + "_padding"]
            lookup = batch[key + "_lookup"].view_as(mask)
            self.assertNotEqual(lookup[0, 0], lookup[1, 0])
            self.assertEqual(lookup[0, 1], lookup[1, 1])
            for i, sample in enumerate(entries):
                n = len(sample[key])
                self.assertFalse(mask[i, :n].any())
                self.assertTrue(mask[i, n:].all())
                ids = lookup[i, :n]
                np.testing.assert_array_equal(batch[features][0, ids].numpy(), sample[features])
                expected = sample[key].copy()
                parents = expected[:, 1]
                linked = parents >= 0
                parents[linked] = ids[parents[linked]].numpy()
                np.testing.assert_array_equal(batch[key][0, ids].numpy(), expected)
        # An offset must never cross over into the next sample.
        other["tokens"][-1, 1] = batch["tokens_padding"].size(1)
        with self.assertRaisesRegex(ValueError, "parent"):
            ppo_batch(samples, "cpu")

    def test_end_turn_skips_network_and_preserves_adam_momentum(self):
        from ppo import update
        strike, end, _ = self.ppo_examples()
        torch.manual_seed(14)
        model = PointPolicy(len(vocabulary(self.catalog)), width=16, heads=2, layers=2).eval()
        device = torch.device("cpu")
        with torch.no_grad():
            logp, _ = model.policy_logprob(collate([strike, end], device), .05)
        steps = [dict(s, oldLogP=float(logp[i]), advantage=i, **{"return": .5}) for i, s in enumerate([strike, end])]
        settings = dict(batchSize=1, lr=.0001, epochs=1, actionNoise=.05, valueWeight=.5, targetKL=.025, clip=.2)
        dtypes = []
        hook = model.actor[-1].register_forward_hook(lambda _m, _x, out: dtypes.append(out.dtype))
        self.addCleanup(hook.remove)
        with patch.object(model, "score_releases", wraps=model.score_releases) as local:
            opt, stats = update(SimpleNamespace(model=model), steps, None, device,
                                dict(settings, skipEndTurn=0, packedTokens=1, bf16=0), 0)
            self.assertEqual(local.call_count, 1)
            self.assertEqual(stats["gradientSteps"], 2)
            self.assertTrue(stats["skipEndTurn"])
            self.assertTrue(stats["bf16"])
            self.assertEqual(dtypes, [torch.bfloat16, torch.bfloat16])
            self.assertFalse(stats["packedTokens"])
            self.assertEqual(opt.state[model.command[-1].weight]["step"].item(), 2)

    @unittest.skipUnless(torch.cuda.is_available(), "requires CUDA")
    def test_restored_adamw_steps_stay_on_host(self):
        from ppo import update
        if not torch.cuda.is_bf16_supported(including_emulation=False):
            self.skipTest("requires native BF16")
        device = torch.device("cuda")
        model = PointPolicy(len(vocabulary(self.catalog)), width=16, heads=2, layers=2).to(device).eval()
        policy = SimpleNamespace(model=model)
        steps = [dict(s, oldLogP=-1., advantage=i, **{"return": .5}) for i, s in enumerate(self.ppo_examples())]
        settings = dict(batchSize=3, lr=.0001, epochs=1, actionNoise=.05, valueWeight=.5, targetKL=.025, clip=.2)
        original, _ = update(policy, steps, None, device, settings, 3)
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "optimizer.pt"
            old = original.state_dict()
            for state in old["state"].values():
                state["step"] = state["step"].cuda()
            torch.save(old, path)
            restored, _ = update(policy, steps, path, device, settings, 4)
        for state in restored.state.values():
            self.assertEqual(state["step"].device.type, "cpu")
            self.assertEqual(state["step"].item(), 2)
            self.assertTrue(state["exp_avg"].is_cuda and state["exp_avg_sq"].is_cuda)

    def test_ppo_requires_native_cuda_bf16(self):
        from ppo import check_precision
        with patch("torch.cuda.is_bf16_supported", return_value=False) as supported:
            with self.assertRaisesRegex(ValueError, "BF16"):
                check_precision(torch.device("cuda"))
            supported.assert_called_once_with(including_emulation=False)

    def test_skill_choices_use_the_selected_origins_destinations_and_read_old_replays(self):
        game, obs, legal = self.teleport()
        executed = dict(kind="Skill", unit=1, cell=230, skill="beam", attack=None, target=3, source=212)
        sample, commands = game.encode(obs, legal, executed)
        self.assertEqual((sample["label"], sample["next_start"], sample["next_label"]), (1, 2, 3))
        self.assertEqual(len(sample["effects"]), 0)
        self.assertEqual([c[2] for c in commands], [211, 212])
        with self.assertRaises(ValueError):
            game.encode(obs, legal, dict(executed, source=211, cell=232))
        self.assertEqual(model_decision("Skill", 1, 210, 230, "beam", None)["release"],
                         {"kind": "Skill", "mode": "beam", "cell": 230})
        self.assertEqual(policy_command(obs, executed)["release"], {"kind": "Skill", "mode": "beam", "source": 212, "cell": 230})
        old_action = {k: v for k, v in executed.items() if k != "source"}
        old_legal = dict(self.legal, skills=[dict(unit=1, id="beam", cell=dest, target=i+2)
                         for i, row in enumerate(legal["skills"]) for dest in row["destinations"]])
        old = game.encode(obs, old_legal, old_action)[0]
        for field in ("choices", "geometry", "label", "next_label", "next_start"):
            np.testing.assert_array_equal(sample[field], old[field])
        self.assertEqual(policy_command(obs, old_action, game), policy_command(obs, executed))

    def test_teleport_probability_matches_both_clicks_in_imitation_and_ppo(self):
        from cuda_rollout import CudaRollout
        from rollout_batch import RolloutBatcher
        from contextlib import nullcontext
        game, obs, legal = self.teleport()
        model = PointPolicy(len(game.vocab), width=16, heads=2, layers=1).eval()
        samples, probabilities = [], {}
        for i, row in enumerate(legal["skills"]):
            for point in row["destinations"]:
                source = row["cell"]
                action = dict(kind="Skill", unit=1, cell=point, skill="beam", attack=None, target=i+2, source=source)
                samples.append(game.encode(obs, legal, action)[0])
                probabilities[source, point] = 0.5 / len(row["destinations"])
        with torch.no_grad():
            for parameter in model.parameters():
                parameter.zero_()
        for device in ("cpu", "cuda") if torch.cuda.is_available() else ("cpu",):
            model.to(device)
            batch = collate(samples, device)
            logp, _ = model.policy_logprob(batch, 0.2)
            torch.testing.assert_close(logp.exp().cpu(), torch.tensor(list(probabilities.values())))
            loss, totals = model.objective(batch)
            self.assertAlmostEqual(loss.detach().item(), -sum(map(math.log, probabilities.values())) / len(samples), places=5)
            self.assertEqual(totals["exact"].item(), 1)
            loss.backward()
            rollout = CudaRollout(model, device) if device == "cuda" else None
            generator = torch.Generator(device=device).manual_seed(17)
            with RolloutBatcher(16) if rollout else nullcontext() as batcher:
                if rollout:
                    from rollout_batch import MixedMode
                    rollout.batcher = batcher
                    batcher.mixed_mode = MixedMode(0.2)
                sampled = set()
                for _ in range(64):
                    cmd, _, joint = decode_command(model, game, obs, legal, device, generator, action_noise=0.2, rollout=rollout)
                    key = cmd["release"]["source"], cmd["release"]["cell"]
                    self.assertAlmostEqual(joint, math.log(probabilities[key]), places=5)
                    sampled.add(key)
                    if sampled == probabilities.keys():
                        break
                self.assertEqual(sampled, set(probabilities))

    def test_batched_evaluation_resolves_each_teleport_on_its_own_connection(self):
        from evaluation_batch import GreedyRollout
        from rollout_batch import RolloutBatcher
        from threading import Barrier

        games = [self.teleport() for _ in range(2)]
        model = PointPolicy(len(games[0][0].vocab), width=16, heads=2, layers=1).eval()
        with torch.no_grad():
            for parameter in model.parameters():
                parameter.zero_()
        for device in ("cpu", "cuda") if torch.cuda.is_available() else ("cpu",):
            model.to(device)
            waiting_for_points = Barrier(2, timeout=5)
            def play(lane):
                game, obs, legal = games[lane]
                def points(unit_id, mode, source):
                    self.assertEqual((unit_id, mode, source), (1, "beam", 212))
                    waiting_for_points.wait()
                    return [230 + lane, 232]
                game.request_skill_points = points
                live = dict(legal, skills=[dict(unit=1, id="beam", cell=212, followup=True)])
                return predict(model, game, obs, live, device, rollout=rollout)[0]["release"]

            with RolloutBatcher(2) as batcher, ThreadPoolExecutor(2) as pool:
                if device == "cuda":
                    from cuda_rollout import CudaRollout
                    rollout = CudaRollout(model, device)
                    rollout.batcher = batcher
                else:
                    rollout = GreedyRollout(model, device, batcher)
                releases = list(pool.map(play, (0, 1)))
            self.assertEqual([r["cell"] for r in releases], [230, 231])

    def test_live_teleport_requests_destinations_after_first_click(self):
        from infer import receive, send, serve
        game, obs, legal = self.teleport()
        model = PointPolicy(len(game.vocab), width=16, heads=2, layers=1).eval()
        with torch.no_grad():
            for parameter in model.parameters():
                parameter.zero_()
        policy = SimpleNamespace(sha="a"*64, begin=lambda *args: game,
                                 decide=lambda g, o, mask: predict(model, g, o, mask, "cpu"))
        seed = 27
        live_skills = [dict(unit=1, id="beam", cell=row["cell"], followup=True) for row in reversed(legal["skills"])]
        with ThreadPoolExecutor(1) as pool:
            server, player = socket.socketpair()
            with server, player, player.makefile("rb") as stream:
                player.settimeout(4)
                future = pool.submit(serve, policy, server, 0)
                send(player, dict(type="hello", protocol=1, schema=LIVE_SCHEMA))
                self.assertEqual(receive(stream)["type"], "ready")
                send(player, dict(type="begin", side=0, seed=seed, initial=self.initial))
                self.assertEqual(receive(stream)["type"], "ok")
                send(player, dict(type="decide", seed=seed, revision=0, observation=obs, legal=dict(legal, skills=live_skills)))
                first = receive(stream)
                self.assertEqual(first, dict(type="skillSource", seed=seed, revision=0, unit=1, mode="beam", source=212))
                send(player, dict(first, type="skillDestinations", points=legal["skills"][1]["destinations"]))
                reply = receive(stream)
                self.assertEqual(reply["type"], "command")
                self.assertEqual(reply["action"]["release"], dict(kind="Skill", mode="beam", source=212, cell=231))
                send(player, dict(type="decide", seed=seed, revision=1, observation=dict(obs, revision=1),
                                  legal=dict(legal, skills=[dict(unit=1, id="beam", cell=210)])))
                reply = receive(stream)
                self.assertEqual(reply["action"]["release"], dict(kind="Skill", mode="beam", cell=210))
                player.shutdown(socket.SHUT_WR)
                self.assertEqual(future.result(timeout=5), {seed: [2, 0]})

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for asynchronous PPO uploads")
    def test_prefetched_ppo_batches_match_direct_collation(self):
        from train import prefetched_batches
        game, obs, legal = self.teleport()
        action = dict(kind="Skill", unit=1, cell=232, skill="beam", attack=None, target=3, source=212)
        skill, _ = game.encode(obs, legal, action)
        end, _ = game.encode(obs, self.legal, END)
        groups = [[skill, end], [end, skill], [end]]
        device = torch.device("cuda")
        with torch.cuda.stream(torch.cuda.Stream()):
            stream = prefetched_batches(iter(groups), device, upload_stream=torch.cuda.Stream())
            for actual, examples in zip(stream, groups, strict=True):
                expected = collate(examples, device)
                torch.testing.assert_close(actual, expected, atol=0, rtol=0)

    def test_teacher_shard_keeps_the_conditional_destination_label(self):
        from prepare import convert, digest
        from train import batches
        game, obs, legal = self.teleport()
        action = dict(kind="Skill", unit=1, cell=232, skill="beam", attack=None, target=3, source=212)
        expected, _ = game.encode(obs, legal, action)
        record = dict(seed=7, status="completed", winner=0, rewards=[1, -1], actions=1, file="episode.jsonl.gz")
        checked = dict(record, trainingRewardVersion=REWARD_VERSION, trainingRewards=[1, -1],
                       terminalRewards=[1, -1], stepRewards={})
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            lines = [dict(schema=LIVE_SCHEMA, seed=7, build={}), dict(self.initial, observation=obs),
                     dict(type="step", before=0, player=0, action=action, legal=legal, after=dict(obs, revision=1)),
                     dict(type="end", actions=1, status="completed", rewards=[1, -1])]
            raw = gzip.compress(b"\n".join(orjson.dumps(line) for line in lines))
            (root / record["file"]).write_bytes(raw)
            with patch("prepare.verify_files", return_value=[checked]):
                convert((root, root/"dev-0.npz", [dict(record, sha256=digest(raw))], game.vocab, {}, self.catalog))
            restored = next(batches(root, "dev", 1, 13))[0]
            for field in ("choices", "geometry", "label", "next_start", "next_label"):
                np.testing.assert_array_equal(restored[field], expected[field])

    def test_forecasts_are_bound_to_command_attack_and_target_including_remote_units(self):
        bolt = self.catalog[0]["attacks"][0]
        actor = unit(1, 0, 210, attacks=[bolt], Skills=[dict(Id="beam", ReadyOwnTurn=0)])
        enemy = unit(2, 1, 218, attacksReceivedThisTurn=6)
        nearby = unit(3, 1, 211)
        obs = dict(self.obs, units=[actor, enemy, nearby])
        game = Episode(self.initial, vocabulary(self.catalog))
        def hit(aim, target, roll, expected, chance=1):
            return dict(aim=aim, target=target, hpMin=1, hpMax=5, shieldMin=2, shieldMax=4,
                        roll=roll, expected=expected, healing=False, chance=chance)
        legal = dict(self.legal, moves=[
            dict(unit=1, cell=212, attacks=[
                dict(kind="Attack", id="bolt", targets=[2], forecasts=[hit(2, 2, -1, 3)]),
                dict(kind="Scatter", id="bolt", targets=[217], forecasts=[hit(217, 2, 0, 4, 0.5),
                                                                          hit(217, 3, 1, 5, 0.25)])]),
            dict(unit=1, cell=213, attacks=[dict(kind="Attack", id="bolt", targets=[2], forecasts=[hit(2, 2, 1, 7)])])],
            skills=[dict(unit=1, cell=218, id="beam", attack="bolt", target=2, forecasts=[hit(218, 2, 0, 4)])])
        sample, commands = game.encode(obs, legal, wait_at(1, 212))
        self.assertEqual([commands[i][0] for i in sample["effects"][:, 0]], ["Attack", "Scatter", "Scatter", "Attack"])
        self.assertEqual([commands[i][2] for i in sample["effects"][:, 0]], [212, 212, 212, 213])
        self.assertTrue(np.all(sample["tokens"][sample["effects"][:, 1], 0] == game.vocab["<attack>"]))
        self.assertEqual(sample["features"][sample["effects"][:, 2], ATTACKS_RECEIVED_FEATURE].tolist(),
                         [0.75, 0.75, 0., 0.75])
        self.assertEqual(sample["effect_features"][:, 4].tolist(), [-1, 0, 1, 1])
        self.assertEqual(sample["effect_features"][:, 5].tolist(), [3/32, 4/32, 5/32, 7/32])
        self.assertEqual(sample["effect_features"][0, :4].tolist(), [1/32, 5/32, 2/32, 4/32])
        self.assertEqual(sample["effect_features"][:, -1].tolist(), [1, .5, .25, 1])
        self.assertEqual(sample["tokens"][sample["effects"][0, 2], 2], 8)
        self.assertEqual(sample["board_features"][game.board_index[2], ATTACKS_RECEIVED_FEATURE], .75)
        # Historical skill forecasts are discarded when converting the recorded choices to aim points.
        self.assertEqual(sample["tokens"][sample["choices"][-1, 3], 0], game.vocab["skill/beam"])
        step = dict(type="step", player=0, before=0, action=wait_at(1, 212), after=dict(obs, revision=1))
        pairs = list(decision_steps(map(orjson.dumps, (step, dict(type="end"))), dict(self.initial, observation=obs)))
        self.assertEqual(pairs[0][0], obs)
        self.assertEqual(pairs[1][0], step["after"])
        self.assertEqual(sample["tokens"].shape[1], 4)
        self.assertFalse(any(name.startswith("release/") for name in game.vocab))
        torch.manual_seed(17)
        model = PointPolicy(len(game.vocab), width=16, heads=2, layers=1).eval()
        batch = local_batch([sample], "cpu")
        original = model.score_releases(batch)[0].detach()
        batch["effect_features"][0, 0, 5] += 1
        changed = model.score_releases(batch)[0].detach()
        delta = torch.where(changed[0] != original[0])[0].tolist()
        self.assertEqual(delta, [int(sample["effects"][0, 0])])
        if torch.cuda.is_available():
            from cuda_rollout import CudaRollout

            with torch.inference_mode():
                runner = CudaRollout(model.cuda(), "cuda")
                runner.selection(game, obs, legal)
                device_local, actual_commands = game.local_options(obs, legal, 1, 1)
                scores, places, _ = runner.score(device_local, board=False)
                batch = local_batch([sample], "cuda")
                raw, opportunities = model.score_releases(batch)
                expected = model.unit_scores(batch, raw, opportunities, batch["choices"][:, 0, 0])
                self.assertEqual(actual_commands, commands)
                self.assertIsNone(runner.disabled_reason)
                torch.testing.assert_close(scores, expected[0], rtol=1e-4, atol=2e-5)
                torch.testing.assert_close(places, expected[1], rtol=1e-4, atol=2e-5)

    def test_window_follows_remote_targets_and_changes_without_field_events(self):
        actor = unit(1, 0, 207, attacks=self.catalog[0]["attacks"])
        target = unit(2, 1, 218)
        nearby = unit(3, 1, 211)
        game = Episode(dict(self.initial, observation=dict(self.obs, units=[actor, target, nearby])), vocabulary(self.catalog))
        move = dict(unit=1, cell=207, attacks=[])
        effects = [dict(aim=2, target=2, hpMin=1, hpMax=2, shieldMin=0, shieldMax=0,
                        roll=0, expected=1.5, healing=False, chance=1)]
        remote = dict(self.legal, moves=[dict(move, attacks=[dict(kind="Attack", id="bolt", targets=[2], forecasts=effects)])])
        local = dict(self.legal, moves=[move])
        self.assertNotIn(2, game.view(actor, local)[2])
        rows, _, units, _, _ = game.view(actor, remote)
        self.assertEqual(rows[units[2], 2], 11)
        moved = dict(target, cell=217)
        obs = dict(player=0, ownTurns=[1, 1], baseRevision=0, revision=1, changedUnits=[moved], removedUnits=[],
                   tokenChanges=[])
        game.observe(obs)
        rows, _, units, _, _ = game.view(actor, local)
        self.assertEqual(rows[units[2], 2], 10)
        game.observe(dict(obs, baseRevision=1, revision=2, changedUnits=[dict(nearby, side=0, hp=4)]))
        _, features, units, _, _ = game.view(actor, local)
        self.assertEqual(features[units[3], 0], 1)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required")
    def test_optional_draws_preserve_independent_generators(self):
        import cuda_sampling
        device = torch.device("cuda", torch.cuda.current_device())
        with patch.dict("os.environ", {"CROWN_BATCHED_SAMPLING": "1"}):
            self.assertIsNone(cuda_sampling.batch_draws(device, 2, 2049))
            draws = cuda_sampling.batch_draws(device, 2, 128)
        if draws is None:
            self.skipTest("NVRTC or a verified sampling kernel is unavailable")
        streams = [torch.Generator(device=device).manual_seed(seed) for seed in (19, 2**63 + 99)]
        expected = [torch.Generator(device=device).manual_seed(seed) for seed in (19, 2**63 + 99)]
        first = torch.empty((2, 128), device=device)
        for board, order in ((True, [1, 0]), (False, [0, 1]), (False, [1, 0])):
            for lane, game in enumerate(order):
                draws.reserve(lane, streams[game], board)
            second = None if board else torch.empty_like(first)
            draws.submit(first, second)
            for lane, game in enumerate(order):
                for draw in ((first,) if board else (first, second)):
                    count = 9 if game else 83
                    ref = torch.empty(count, device=device).exponential_(1, generator=expected[game])
                    self.assertTrue(torch.equal(draw[lane, :count], ref))
                self.assertEqual(streams[game].get_offset(), expected[game].get_offset())

    def _remote_skill_case(self):
        actor = unit(7, 0, 203, attacks=self.catalog[0]["attacks"], Skills=[dict(Id="beam", ReadyOwnTurn=0)])
        victim = unit(42, 1, 219)
        obs = dict(self.obs, units=[actor, victim])
        initial = dict(self.initial, observation=obs)
        game = LiveEpisode(initial, vocabulary(self.catalog))
        ref = Episode(initial, vocabulary(self.catalog))
        aim = 205
        forecast = dict(target=42, aim=aim, hpMin=1, hpMax=3, shieldMin=0, shieldMax=1, roll=-1,
                        expected=2, healing=False, chance=1/3)
        attack = dict(kind="Scatter", id="bolt", targets=[aim], forecasts=[forecast])
        skill = dict(unit=7, id="beam", cell=204, destinations=[206, 207])
        legal = dict(self.legal, moves=[dict(unit=7, cell=203, attacks=[attack])], skills=[skill])
        gold, commands = ref.local_options(obs, legal, 7, 1)
        tile = ref.window(actor)[1]
        # Wire rows refer to three objects: empty, the remote victim, and the first skill tile.
        data = (struct.pack("<8h8b", 203, 0, 1, 0, 0, tile[203], 203, 0, 0, 0, 0, 0, 0, 0, 10, 0)
                + struct.pack("<8h8b", 203, 0, 4, 1, 0, tile[203], aim, 0, 0, 0, 2, 0, 2, 0, 10, 0)
                + struct.pack("<8h8b", 203, 0, 5, 2, 2, tile[203], 204, 1, 1, 0, 1, 0, 0, 0, 10, 10)
                + struct.pack("<3i8d", 1, 1, 1, 1/32, 3/32, 0, 1/32, -1, 2/32, 0, 1/3))
        block = dict(offset=0, count=3, effects=1, refs=[0, 42, ~tile[204]], groups=1)
        wire = dict(actors=[7], blocks=[block], actionRows=base64.b64encode(data).decode())
        return game, ref, obs, wire, gold, commands

    def test_live_actions_match_replay_for_remote_scatter_and_two_click_skill(self):
        game, ref, obs, wire, gold, commands = self._remote_skill_case()
        for direct in (False, True):
            sample, rows = game.local_options(obs, wire, 7, 1, direct=direct)
            if direct:
                buffers = {k: np.empty_like(gold[k]) for k in ("choices", "geometry", "effects", "effect_features")}
                rows.write(buffers)
                sample.update(buffers)
            self.assertEqual([rows[i] for i in range(3)], commands)
            for key in ("choices", "geometry", "effects", "effect_features", "tokens", "features"):
                np.testing.assert_array_equal(sample[key], gold[key])
            args = (obs["revision"], 7, "beam", 204, [206, 207])
            actual, expected = game.destination_options(*args), ref.destination_options(*args)
            for key in actual:
                np.testing.assert_array_equal(actual[key], expected[key])

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA required for pinned input comparison")
    @torch.inference_mode()
    def test_csharp_graph_inputs_match_live_rows_and_skill_destination(self):
        from cuda_rollout import CudaRollout
        from managed_batch import BatchGame, backend
        from rollout_batch import MixedMode

        if backend() is None:
            self.skipTest("C# batch runtime unavailable")
        game, _, obs, wire, _, commands = self._remote_skill_case()
        native = LiveEpisode(dict(game.initial, modelRows=True), game.vocab)
        native.compiled = BatchGame(native)
        keys = sorted(game.units)
        header = b"".join(struct.pack("<ii", key, game.units[key]["cell"]) for key in keys)
        data = header + b"".join(game.fragments[key][1].tobytes() for key in keys)
        frame = dict(obs, featureWidth=40, tokenRows=base64.b64encode(data).decode())
        wire = dict(wire, endTurn=False)
        with self.assertRaises(ValueError):
            native.selection(dict(frame, tokenRows=data[:-1]), wire, units_only=True)
        model = PointPolicy(len(game.vocab), width=16, heads=2, layers=1).cuda().eval()
        baseline, managed = (CudaRollout(model, "cuda") for _ in range(2))
        for runner in (baseline, managed):
            runner.batcher = SimpleNamespace(capacity=4)
        mode = MixedMode(.05)

        def check(expected, actual, board):
            def run(runner, sample):
                rng = torch.Generator(device="cuda").manual_seed(159)
                items = [(sample, rng, -.125), (sample, None, 0.), (sample, rng, -.25)]
                result = runner.score_batch(items, board, mode)
                stage = runner.stages[board, 4]
                self.assertIsNone(runner.disabled_reason)
                np.testing.assert_array_equal(stage.device.cpu().numpy(), stage.host_bytes)
                return result, rng.get_offset(), stage.host_bytes.copy()
            a, b = run(baseline, expected), run(managed, actual)
            self.assertEqual(a[:2], b[:2])
            np.testing.assert_array_equal(a[2], b[2])

        expected, ids = baseline.selection(game, obs, wire)
        actual, actor_ids = managed.selection(native, frame, wire)
        self.assertEqual(ids, actor_ids)
        check(expected, actual, True)
        expected, _ = game.local_options(obs, wire, 7, 1, direct=True)
        actual, decoded = native.local_options(frame, wire, 7, 1, direct=True)
        self.assertEqual([decoded[i] for i in range(3)], commands)
        check(expected, actual, False)
        args = (obs["revision"], 7, "beam", 204, [206, 207, 219])
        check(game.destination_options(*args), native.destination_options(*args), False)
        self.assertEqual(managed.stats["csharpBoardInputs"], 3)
        self.assertEqual(managed.stats["csharpLocalInputs"], 6)
        if backend().copy:
            self.assertEqual(managed.stats["csharpUploadBytes"], managed.stats["inputBytes"])
        with self.assertRaises(ValueError):
            native.destination_options(1, *args[1:])

    def test_packed_rows_match_full_observation_across_move_and_cooldown(self):
        attack = dict(self.catalog[0]["attacks"][0], damageType="Physical")
        actor = unit(1, 0, 210, "beast", attacks=[attack], Skills=[dict(Id="beam", ReadyOwnTurn=1)])
        initial = dict(self.initial, observation=dict(self.obs, units=[actor]))
        vocab = vocabulary(self.catalog)
        live = LiveEpisode(initial, vocab)
        live.selection(initial["observation"], self.legal, units_only=True)
        before = live.fragments[1]
        updated = dict(actor, cell=237, attacks=[dict(attack, Maximum=12, damageType="Magical")],
                       hp=5, shield=2, attacksReceivedThisTurn=1, Skills=[dict(Id="beam", ReadyOwnTurn=4)])
        oracle = Episode(dict(self.initial, observation=dict(self.obs, units=[updated])), vocab)
        root = oracle.fragments[1][1][0, 4:29]
        raw = (struct.pack("<iii25f", 1, 0, 237, *root) +
               struct.pack("<ii6f", 1, 1, 4/32, 12/32, 2/4, 1/8, 3/8, 1) +
               struct.pack("<iif", 1, -2, 3/5))
        delta = dict(baseRevision=0, revision=1, player=0, ownTurns=[1, 1], changedUnits=[], removedUnits=[],
                     tokenRows=base64.b64encode(raw).decode())
        live.observe(delta)
        self.assertIs(before, live.fragments[1])
        self.assertEqual(actor["cell"], 210)
        self.assertEqual(live.occupants, oracle.occupants)
        self.assertEqual(live.board_dirty, {1})
        for actual, expected in zip(live.fragments[1][:2], oracle.fragments[1][:2], strict=True):
            np.testing.assert_array_equal(actual, expected)
        live.selection(delta, self.legal, units_only=True)
        cooldown = base64.b64encode(struct.pack("<iif", 1, -2, 2/5)).decode()
        live.observe(dict(delta, baseRevision=1, revision=2, ownTurns=[2, 1], tokenRows=cooldown))
        self.assertEqual(live.fragments[1][1][2, 6], np.float16(2/5))
        self.assertFalse(live.board_dirty)
        with self.assertRaises(ValueError):
            live.observe(dict(delta, baseRevision=1, revision=3))

    def test_shared_rows_match_replay_after_moves_cooldowns_and_roster_changes(self):
        from contextlib import nullcontext
        attack = dict(self.catalog[0]["attacks"][0], damageType="Physical")
        actor = unit(7, 0, 210, "beast", attacks=[attack], Skills=[dict(Id="beam", ReadyOwnTurn=4)])
        other = unit(3, 1, 54)
        vocab = vocabulary(self.catalog)
        initial = dict(self.initial, observation=dict(self.obs, units=[actor, other]))
        live = LiveEpisode(initial, vocab)
        with patch.object(Episode, "fragment", side_effect=AssertionError("numeric encoding ran")):
            direct = LiveEpisode(dict(initial, modelRows=True), vocab)

        def check(revision, units, changed=(), removed=()):
            obs = dict(self.obs, units=units, revision=revision, ownTurns=[revision + 1, 1], player=revision % 2)
            ref = Episode(self.initial, vocab)
            expected, ids = ref.selection(obs, self.legal, units_only=True)
            block = bytearray()
            for u in sorted(units, key=lambda u: u["id"]):
                f = ref.fragments[u["id"]][1]
                block.extend(struct.pack("<ii25f", u["id"], u["cell"], *f[0, 4:29]))
                for row in f[1:1 + len(u["attacks"])]:
                    block.extend(struct.pack("<6f", *row[3:8], row[MAGICAL_FEATURE]))
                for row in f[1 + len(u["attacks"]):]:
                    block.extend(struct.pack("<f", row[6]))
            delta = dict(baseRevision=max(0, revision - 1), revision=revision, ownTurns=obs["ownTurns"],
                         player=obs["player"], changedUnits=changed, removedUnits=removed,
                         sharedRows=True, tokenRows=bytes(block))
            ordered = sorted(ref.units)
            header = b"".join(struct.pack("<ii", k, ref.units[k]["cell"]) for k in ordered)
            matrix = b"".join(ref.fragments[k][1].tobytes() for k in ordered)
            full = dict(delta, tokenRows=header + matrix, featureWidth=40)
            for game, frame in [(live, delta), (direct, full)]:
                with patch.object(Episode, "fragment", side_effect=AssertionError("numeric encoding ran")) \
                        if game is direct else nullcontext():
                    actual, actual_ids = game.selection(frame, self.legal, units_only=True)
                self.assertEqual(actual_ids, ids)
                self.assertEqual(game.occupants, ref.occupants)
                for key in ("board", "board_features", "actors"):
                    np.testing.assert_array_equal(actual[key], expected[key])
                for key in ref.units:
                    for j in (0, 1):
                        np.testing.assert_array_equal(game.fragments[key][j], ref.fragments[key][j])

        check(0, [actor, other])
        actor = dict(actor, cell=237, hp=3, attacks=[dict(attack, damageType="Magical", Maximum=12)])
        check(1, [actor, other])
        check(2, [actor], removed=[3])
        summon = unit(8, 1, 56)
        check(3, [actor, summon], changed=[summon])
        actor = dict(actor, side=1, Skills=[])
        check(4, [actor, summon], changed=[actor])
        with self.assertRaisesRegex(ValueError, "size"):
            direct.apply_dense(b"")
        with self.assertRaisesRegex(ValueError, "order"):
            direct.apply_dense(bytes(16 + 3 * 40 * 2))
        with self.assertRaisesRegex(ValueError, "layout"):
            live.observe(dict(revision=5, baseRevision=4, changedUnits=[], removedUnits=[], ownTurns=[6, 1],
                              tokenRows=b"", sharedRows=True))

    def test_packed_layout_changes_and_legacy_snapshots(self):
        actor = unit(1, 0, 210)
        game = LiveEpisode(dict(self.initial, observation=dict(self.obs, units=[actor])), vocabulary(self.catalog))
        summon = unit(2, 1, 230, "beast", Skills=[dict(Id="beam", ReadyOwnTurn=4)])
        delta = dict(baseRevision=0, revision=1, player=0, ownTurns=[1, 1], changedUnits=[summon],
                     removedUnits=[3], tokenRows="")
        game.observe(delta)
        self.assertIn(("skill", "beam"), game.fragments[2][2])
        converted = dict(summon, side=0, Skills=[])
        game.observe(dict(delta, baseRevision=1, revision=2, changedUnits=[converted], removedUnits=[1]))
        self.assertEqual(list(game.units), [2])
        self.assertEqual(game.fragments[2][1].shape[0], 1)
        self.assertEqual(game.fragments[2][1][0, 0], 1)
        game.observe(dict(baseRevision=2, revision=3, player=0, ownTurns=[2, 1],
                          changedUnits=[dict(converted, hp=4)], removedUnits=[]))
        self.assertEqual(game.fragments[2][1][0, 5], 4/64)

    def test_unit_snapshots_cover_damage_attacks_and_cooldowns_without_field_events(self):
        vocab = vocabulary(self.catalog)
        actor = unit(1, 0, 210, attacks=self.catalog[0]["attacks"], Skills=[dict(Id="beam", ReadyOwnTurn=1)])
        game = Episode(dict(self.initial, observation=dict(self.obs, units=[actor])), vocab)
        attacked = dict(actor, hp=5, shield=2, attacksReceivedThisTurn=1, Buffs=[dict(Kind="Fatigue")])
        strengthened = dict(attacked, attacks=[dict(actor["attacks"][0], Maximum=12)])
        casting = dict(strengthened, Skills=[dict(Id="beam", ReadyOwnTurn=4)])
        for rev, state in enumerate((attacked, strengthened, casting), 1):
            obs = dict(baseRevision=rev-1, revision=rev, player=0, ownTurns=[1, 1], changedUnits=[state], removedUnits=[])
            game.observe(obs)
            oracle = Episode(dict(self.initial, observation=dict(self.obs, units=[state])), vocab)
            for actual, expected in zip(game.fragments[1][:2], oracle.fragments[1][:2], strict=True):
                np.testing.assert_array_equal(actual, expected)

    def test_imitation_loss_accepts_int32_labels_from_compressed_shards(self):
        vocab = vocabulary(self.catalog)
        game = Episode(self.initial, vocab)
        sample, _ = game.encode(self.obs, self.legal, END)
        sample["label"] = np.int32(0)
        for device in ("cpu", "cuda") if torch.cuda.is_available() else ("cpu",):
            batch = collate([sample], device)
            self.assertEqual(batch["label"].dtype, torch.long)
            model = PointPolicy(len(vocab), width=16, heads=2, layers=1).to(device)
            self.assertTrue(torch.isfinite(model.objective(batch)[0]).item())

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for full board updates")
    def test_board_matches_full_state_across_events_and_model_updates(self):
        from cuda_rollout import CudaRollout
        from encoding import TERRAIN_COLUMNS
        init = dict(self.initial, width=47, height=28, objectiveCells=list(range(1, 8)),
                    terrain=[dict(cell=i, kind=t) for i,t in enumerate(TERRAIN_COLUMNS)])
        game = Episode(init, vocabulary(self.catalog))
        model = PointPolicy(len(game.vocab), width=32, heads=4, layers=2).cuda().eval()
        runner = CudaRollout(model, "cuda")
        states = {i: unit(i, i%2, i, attacks=self.catalog[0]["attacks"]) for i in range(1, 42)}
        states[40].update(NextAttackTurn=5, Skills=[dict(Id="beam", ReadyOwnTurn=4)])
        rev = 0
        @torch.inference_mode()
        def check(changed=(), removed=(), side=0, turn=1):
            nonlocal rev
            for i in removed:
                states.pop(i)
            states.update((u["id"], u) for u in changed)
            turns = [turn, 1]
            obs = dict(revision=rev, player=side, ownTurns=turns, units=list(states.values()))
            delta = dict(revision=rev, baseRevision=rev-1, player=side, ownTurns=turns,
                         changedUnits=changed, removedUnits=removed)
            sample, _ = runner.selection(game, delta if rev else obs, self.legal)
            full, _ = Episode(init, game.vocab).selection(obs, self.legal)
            before = runner.stats["boardUnitRowsProjected"]
            scores, value = runner.score(sample, board=True)
            self.assertEqual(runner.stats["boardUnitRowsProjected"] - before, runner.stages[True, 1].capacities[0])
            ref = model.select_units(selection_batch([full], "cuda"))
            torch.testing.assert_close(scores, ref[0], atol=2e-5, rtol=1e-4)
            torch.testing.assert_close(value, ref[1], atol=2e-5, rtol=1e-4)
            # Inspect all unit K/V rows including masked actors and opponents.
            stage = runner.stages[True, 1]
            b = selection_batch([full], "cuda")
            mem, _ = model.memory(b["board"], b["board_features"])
            torch.testing.assert_close(stage.memory[:, :mem.size(1)], mem, atol=2e-5, rtol=1e-4)
            torch.testing.assert_close(stage.keys_values[:, :, :mem.size(1)], runner.engine.kv(mem, True),
                                       atol=2e-5, rtol=1e-4)
            rev += 1
        check()
        check()
        check([dict(states[39], cell=480, hp=1, side=0, shield=4, tags="Flying", Buffs=[dict(Kind="Slow")])])
        check(turn=2)
        check(side=1, turn=2)
        check([dict(states[41], hp=5, attacksReceivedThisTurn=2)], side=1, turn=2)
        check([unit(90, 1, 60)], removed=[20], side=1, turn=2)
        check([dict(states[i], hp=2) for i in range(1, 14)], side=1, turn=2)
        with torch.no_grad():
            model.features.weight.add_(0.03)
        check(side=1, turn=2)
        check(side=1, turn=2)
        runner.release_games()
        check(side=1, turn=2)
        self.assertIsNone(runner.disabled_reason)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for graph replay")
    @torch.inference_mode()
    def test_cached_local_terrain_tracks_features_and_relative_position(self):
        from cuda_rollout import CudaRollout
        from encoding import TERRAIN_COLUMNS
        vocab = vocabulary(self.catalog)
        model = PointPolicy(len(vocab), width=32, heads=4, layers=2).cuda().eval()
        runner = CudaRollout(model, "cuda")
        for w,h in [(33, 48), (48, 33), (33, 48)]:
            terrain = [dict(cell=i, kind=k) for i,k in enumerate(TERRAIN_COLUMNS)]
            init = dict(self.initial, width=w, height=h, terrain=terrain, objectiveCells=list(range(1, 9)))
            game = Episode(init, vocab)
            for revision, pos in enumerate([0, 1, w*12+11, w*h-1]):
                actor = unit(1, 0, pos, attacks=self.catalog[0]["attacks"])
                obs = dict(self.obs, revision=revision, units=[actor])
                legal = dict(self.legal, moves=[dict(unit=1, cell=pos, attacks=[])])
                runner.selection(game, obs, legal)
                sample, _ = game.local_options(obs, legal, 1, 1)
                runner.score(sample, board=False)
                stage = runner.stages[False, 1]
                b = local_batch([sample], "cuda")
                mem, _ = model.memory(b["tokens"], b["features"])
                keys = stage.batch["lookup"][:, :mem.size(1)]
                bank = stage.bank[keys]
                torch.testing.assert_close(bank[:, :, 0], mem, atol=2e-5, rtol=1e-4)
                torch.testing.assert_close(bank[:, :, 1:].movedim(2, 0), runner.engine.kv(mem,False),
                                           atol=2e-5, rtol=1e-4)
        self.assertEqual(runner.stats["localTerrainRowsProjected"], runner.engine.terrain_rows)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for graph replay")
    def test_learner_graphs_refresh_parameters_and_all_terrain_banks(self):
        from cuda_rollout import CudaRollout
        from ppo_rollouts import LearnerGraphs
        from rollout_batch import MixedMode

        vocab = vocabulary(self.catalog)
        def model():
            return PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()

        game = Episode(self.initial, vocab)
        obs = dict(self.obs, revision=0, units=[unit(1, 0, 210), unit(2, 1, 213)])
        legal = dict(endTurn=False, skills=[], moves=[dict(unit=1, cell=c, attacks=[]) for c in (210, 211, 212)])
        learner = SimpleNamespace(model=model(), device=torch.device("cuda"))
        graphs = LearnerGraphs()
        graphs.bind(learner)
        runner = learner.rollout
        self.assertIsNot(runner.model, learner.model)

        @torch.inference_mode()
        def scores(r):
            board, _ = r.selection(game, obs, legal)
            local, _ = game.local_options(obs, legal, 1, 1)
            result = (*r.score(board, board=True), *r.score(local, board=False))
            return [x.clone() for x in result]

        previous = scores(runner)
        captured = {key: stage.graph for key, stage in runner.stages.items()}
        self.assertEqual(runner.captures, 2)
        with torch.inference_mode():
            runner.engine.local_table(2048)  # The captured local stage still reads its older bank.
        learner.model = model()
        runner.batcher = SimpleNamespace(capacity=2)
        with self.assertRaisesRegex(RuntimeError, "collection"):
            graphs.bind(learner)
        runner.release_games()
        graphs.bind(learner)
        self.assertIs(learner.rollout, runner)
        actual = scores(runner)
        fresh = CudaRollout(learner.model, learner.device)
        expected = scores(fresh)
        self.assertEqual(runner.captures, 0)
        for key, graph in captured.items():
            self.assertIsNotNone(graph)
            self.assertIs(runner.stages[key].graph, graph)
        self.assertFalse(torch.equal(previous[1], actual[1]))
        torch.testing.assert_close(actual, expected, rtol=1e-4, atol=2e-5)

        runner.batcher = SimpleNamespace(capacity=2, mixed_mode=MixedMode(.05))
        rng = torch.Generator(device="cuda").manual_seed(453)
        reference = torch.Generator(device="cuda").manual_seed(453)
        with torch.inference_mode():
            for shared in (True, False):
                runner.batcher.mixed_mode = MixedMode(.05) if shared else None
                mode = runner.decision_mode(rng, .05)
                result = runner.decide_batch(mode, [(game, obs, legal, rng)])[0]
                target = fresh.decide_batch(.05, [(game, obs, legal, reference)])[0]
                self.assertEqual(result[0], target[0])
                np.testing.assert_allclose(result[1:], target[1:], atol=2e-5)
                torch.testing.assert_close(rng.get_state(), reference.get_state())
                self.assertIsNone(runner.disabled_reason)
                self.assertEqual(runner.captures, 2)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for graph replay")
    @torch.inference_mode()
    def test_cuda_graph_masks_reuse_grow_and_preserve_sampling(self):
        from cuda_rollout import CudaRollout

        vocab = vocabulary(self.catalog)
        game = Episode(self.initial, vocab)
        model = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        graph = CudaRollout(model, torch.device("cuda"))
        sampler = CudaRollout(model, torch.device("cuda"))
        eager_rng = torch.Generator(device="cuda").manual_seed(453)
        graph_rng = torch.Generator(device="cuda").manual_seed(453)
        for revision, (position, destinations) in enumerate(((0, [0, 1]), (210, range(151, 226)), (1, [0, 1]))):
            obs = dict(self.obs, revision=revision, units=[unit(1, 0, position)])
            legal = dict(endTurn=False, skills=[], moves=[dict(unit=1, cell=c, attacks=[]) for c in destinations])
            board, _ = game.selection(obs, legal)
            resident, _ = graph.selection(game, obs, legal)
            actual = graph.score(resident, board=True)
            self.assertIsNotNone(actual, graph.disabled_reason)
            for observed, expected in zip(actual, model.select_units(selection_batch([board], "cuda")), strict=True):
                torch.testing.assert_close(observed, expected, rtol=1e-4, atol=2e-5)
            local, _ = game.local_options(obs, legal, 1, 1)
            actions, places, cells = graph.score(local, board=False)
            batch = local_batch([local], "cuda")
            raw, opportunity = model.score_releases(batch)
            reference = model.unit_scores(batch, raw, opportunity, batch["choices"][:, 0, 0])
            torch.testing.assert_close(actions, reference[0], rtol=1e-4, atol=2e-5)
            torch.testing.assert_close(places, reference[1], rtol=1e-4, atol=2e-5)
            torch.testing.assert_close(cells, batch["choices"][:, :, 1])
            a = decode_command(model, game, obs, legal, "cuda", eager_rng, action_noise=.05)
            b = decode_command(model, game, obs, legal, "cuda", graph_rng, action_noise=.05, rollout=sampler)
            self.assertEqual(a[0], b[0])
            np.testing.assert_allclose(a[1:], b[1:], atol=2e-5)
            torch.testing.assert_close(eager_rng.get_state(), graph_rng.get_state())
        self.assertEqual(graph.captures, 3)
        self.assertEqual(sampler.captures, 3)
        self.assertIsNone(graph.disabled_reason)
        self.assertIsNone(sampler.disabled_reason)

    def test_batch_capacity_tracks_ready_requests_and_worker_limit(self):
        from cuda_rollout import CudaRollout
        # Sizing is independent of CUDA and the map.
        runner = CudaRollout(torch.nn.Identity(), "cuda:0")
        self.assertEqual(runner.batch_size(3), 3)
        for capacity in (1, 2, 3, 6, 15, 16, 33):
            runner.batcher = SimpleNamespace(capacity=capacity)
            for count in range(1, capacity + 1):
                size = runner.batch_size(count)
                self.assertTrue(count <= size <= capacity)
                self.assertLess(size, 2 * count)
                self.assertTrue(size == capacity or size.bit_count() == 1)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for cross-game batching")
    @torch.inference_mode()
    def test_partial_cuda_batches_preserve_each_games_choices_and_random_stream(self):
        from cuda_rollout import CudaRollout
        from rollout_batch import BoardRequest, MixedMode, RolloutBatcher

        vocab = vocabulary(self.catalog)
        model = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        combined, single = CudaRollout(model, "cuda"), CudaRollout(model, "cuda")
        combined.batcher = RolloutBatcher(5)
        games = []
        for index, cell in enumerate((0, 210, 318, 42, 105)):
            initial = dict(self.initial, terrain=[dict(kind="Forest", cell=cell)])
            obs = dict(self.obs, units=[unit(1, 0, cell)])
            moves = [dict(unit=1, cell=c, attacks=[]) for c in (cell, cell + 1)]
            legal = self.legal if index == 1 else dict(endTurn=False, moves=moves, skills=[])
            games.append((Episode(initial, vocab), obs, legal))
        for mode in (0.05, "greedy", MixedMode(0.05)):
            def generators():
                return [None if mode == "greedy" or isinstance(mode, MixedMode) and i % 2
                        else torch.Generator(device="cuda").manual_seed(100+i) for i in range(len(games))]
            batch_rng, single_rng = generators(), generators()
            # Revisit previously used stages with shuffled lanes and local end-turn skips.
            for indices in ((0, 1, 2, 3, 4), (2, 1), (3, 0, 1), (1,), (4, 0), (2, 3, 4, 0), (4, 3, 2, 1, 0)):
                requests = [(*games[i], batch_rng[i]) for i in indices]
                requests[0] = BoardRequest(requests[0])
                requests[0].prepare()
                with patch.object(requests[0][0], "selection", side_effect=AssertionError("board prepared twice")), \
                        patch.object(combined, "_current_projections", wraps=combined._current_projections) as check:
                    actual = combined.decide_batch(mode, requests)
                check.assert_called_once_with()
                self.assertFalse(combined.stages[True, combined.batch_size(len(indices))].uploaded)
                for i, (action, value, logp) in zip(indices, actual, strict=True):
                    command, expected_value, expected_logp = single.decide(*games[i], single_rng[i], 0.05)
                    self.assertEqual(action, command)
                    np.testing.assert_allclose([value, logp], [expected_value, expected_logp], atol=2e-5)
                    if batch_rng[i] is not None:
                        self.assertTrue(torch.equal(batch_rng[i].get_state(), single_rng[i].get_state()))
        self.assertGreater(combined.stats["mixedBatches"], 0)
        self.assertIsNone(combined.disabled_reason)
        self.assertEqual({size for board, size in combined.stages if board}, {1, 2, 4, 5})
        self.assertEqual({size for board, size in combined.stages if not board}, {1, 2, 4})
        self.assertIsNotNone(combined.engine.capture_stream)
        local = combined.stages[False, 1]
        self.assertEqual(local.inputs[0]["actor_logp"].dtype, np.float32)
        self.assertEqual(local.inputs[0]["features"].dtype, np.float16)
        self.assertEqual(local.inputs[0]["choices"].dtype, np.int32)
        self.assertEqual(local.batch["features"].dtype, torch.float32)
        self.assertEqual(local.batch["choices"].dtype, torch.long)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for resident rollout")
    @torch.inference_mode()
    def test_unavailable_graph_falls_back_once_and_unrelated_errors_propagate(self):
        from cuda_rollout import CudaRollout, _Stage

        vocab = vocabulary(self.catalog)
        model = PointPolicy(len(vocab), width=16, heads=2, layers=1).cuda().eval()
        runner = CudaRollout(model, "cuda")
        game = Episode(self.initial, vocab)
        obs = dict(self.obs, units=[unit(1, 0, 5)])
        sample, _ = runner.selection(game, obs, self.legal)
        with patch("sys.stderr"):
            with patch.object(_Stage, "capture", side_effect=RuntimeError("invalid index")):
                with self.assertRaisesRegex(RuntimeError, "invalid index"):
                    runner.score(sample, board=True)
            with patch.object(_Stage, "capture", side_effect=RuntimeError("capture is not supported")) as attempt:
                first = runner.score(sample, board=True)
                repeated, _ = runner.selection(game, obs, self.legal)
                second = runner.score(repeated, board=True)
                attempt.assert_called_once()
        reference, _ = game.selection(obs, self.legal)
        expected = model.select_units(selection_batch([reference], "cuda"))
        for a, b, c in zip(first, second, expected, strict=True):
            torch.testing.assert_close(a, b)
            torch.testing.assert_close(a, c, rtol=1e-4, atol=2e-5)
        self.assertEqual(runner.stats["boardTerrainRowsProjected"], len(game.terrain))
        ref_rng = torch.Generator(device="cuda").manual_seed(41)
        run_rng = torch.Generator(device="cuda").manual_seed(41)
        self.assertEqual(decode_command(model, game, obs, self.legal, "cuda", ref_rng)[0],
                         decode_command(model, game, obs, self.legal, "cuda", run_rng, rollout=runner)[0])
        self.assertTrue(torch.equal(ref_rng.get_state(), run_rng.get_state()))
        self.assertEqual(runner.captures, 0)
        self.assertEqual(runner.disabled_reason, "capture is not supported")

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for a resident opponent")
    @torch.inference_mode()
    def test_frozen_opponent_reuses_graphs_without_reusing_game_state(self):
        from cuda_rollout import CudaRollout
        vocab = vocabulary(self.catalog)
        model = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        runner = CudaRollout(model, "cuda")
        obs = dict(self.obs, units=[unit(1, 0, 210)])
        legal = dict(endTurn=False, moves=[dict(unit=1, cell=210, attacks=[])], skills=[])
        runner.decide(Episode(self.initial, vocab), obs, legal, None, 0.)
        self.assertEqual(runner.captures, 2)
        runner.batcher = SimpleNamespace(capacity=4)
        runner.release_games()
        self.assertIsNone(runner.batcher)
        self.assertFalse(runner.stats)
        self.assertEqual(runner.stages[True, 1].terrain, [None])
        second = dict(self.initial, terrain=[dict(kind="Forest", cell=210)])
        changed = dict(obs, units=[unit(1, 0, 210, hp=2, shield=3)])
        actual = runner.decide(Episode(second, vocab), changed, legal, None, 0.)
        fresh = CudaRollout(model, "cuda").decide(Episode(second, vocab), changed, legal, None, 0.)
        self.assertEqual(runner.captures, 0)
        self.assertIsNone(runner.disabled_reason)
        self.assertGreater(runner.stats["boardUnitRowsProjected"], 0)
        self.assertEqual(runner.stats["boardTerrainRowsProjected"], 400)
        self.assertEqual(actual[0], fresh[0])
        np.testing.assert_allclose(actual[1:], fresh[1:], atol=2e-5)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for terrain KV")
    def test_terrain_kv_is_scoped_to_game_and_frozen_weights(self):
        from cuda_rollout import CudaRollout

        vocab = vocabulary(self.catalog)
        first = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        second = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        runner, opponent = CudaRollout(first, "cuda"), CudaRollout(second, "cuda")
        maps = [Episode(self.initial, vocab), Episode(dict(self.initial, terrain=[dict(kind="Forest", cell=21)]), vocab)]
        opening = dict(self.obs, units=[unit(1, 0, 210), unit(2, 1, 212)])

        def board(policy, engine, game, obs):
            sample, _ = engine.selection(game, obs, self.legal)
            complete, _ = game.selection(obs, self.legal)
            for found, expected in zip(engine.score(sample, board=True),
                                       policy.select_units(selection_batch([complete], "cuda")), strict=True):
                torch.testing.assert_close(found, expected, rtol=1e-4, atol=2e-5)
            return sample["terrain"]

        with torch.inference_mode():
            with patch("cuda_rollout._Projections", side_effect=RuntimeError("projection failed")):
                with self.assertRaisesRegex(RuntimeError, "projection failed"):
                    runner.selection(maps[0], opening, self.legal)
            terrain = board(first, runner, maps[0], opening)
            other = board(second, opponent, maps[0], dict(opening, player=1))
            self.assertIsNot(terrain, other)
            self.assertIsNot(terrain, board(first, runner, maps[1], opening))
            update = dict(baseRevision=0, revision=1, player=1, ownTurns=[1, 1], removedUnits=[2],
                          changedUnits=[unit(i, 1, i) for i in range(3, 44)])
            self.assertIs(terrain, board(first, runner, maps[0], update))
            self.assertEqual(runner.stats["boardTerrainRowsProjected"], 2 * len(maps[0].terrain))
        with torch.no_grad():
            first.layers[0].self_attn.in_proj_weight.add_(0.01)
        with torch.inference_mode():
            self.assertIsNot(terrain, board(first, runner, maps[0], update))
            self.assertEqual(runner.stats["boardTerrainRowsProjected"], 3 * len(maps[0].terrain))

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for GPU sampling")
    def test_cuda_rollout_draws_from_the_opening_and_side_stream(self):
        self.addCleanup(torch.set_num_threads, torch.get_num_threads())
        self.addCleanup(torch.backends.mha.set_fastpath_enabled, torch.backends.mha.get_fastpath_enabled())
        vocab = vocabulary(self.initial["catalog"])
        network = dict(width=16, heads=2, layers=1)
        identity = dict(
            format=2,
            network=network,
            vocab=vocab,
            catalog=self.initial["catalog"],
            inputLayout=CELL_LAYOUT,
            encoderSha256=encoder_sha256(),
            trainingRewardVersion=REWARD_VERSION,
        )
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "model.pt"
            torch.save(dict(identity=identity, weights=PointPolicy(len(vocab), **network).state_dict()), path)
            policy = RolloutPolicy(path, 31416, device="cuda")
        game = policy.begin(self.initial, 17, 0)
        stream_seed = policy.generator.initial_seed()
        self.assertEqual(next(policy.model.parameters()).device.type, "cuda")
        self.assertEqual(policy.generator.device.type, "cuda")
        action, _ = policy.decide(game, dict(self.obs, revision=0), self.legal)
        self.assertEqual(action["release"]["kind"], "EndTurn")
        self.assertEqual(policy.receipts[17, 0, 0]["oldLogP"], 0.0)
        policy.begin(self.initial, 17, 1)
        self.assertNotEqual(policy.generator.initial_seed(), stream_seed)
        policy.begin(self.initial, 17, 0)
        self.assertEqual(policy.generator.initial_seed(), stream_seed)

    def test_legacy_experiment_cannot_resume_in_place(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            atomic_json(root / "config.json", dict(format=1))
            with self.assertRaisesRegex(ValueError, "Start a new experiment"):
                main(["old.pt", "player.exe", str(root), "--resume"])
            self.assertEqual([p.name for p in root.iterdir()], ["config.json"])


if __name__ == "__main__":
    unittest.main()
