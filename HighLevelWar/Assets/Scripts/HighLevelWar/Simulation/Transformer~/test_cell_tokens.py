"""Local visibility, translation, observation deltas and causal release history."""

from pathlib import Path
from unittest.mock import patch
import tempfile
import unittest

import numpy as np
import orjson
import torch

from encoding import CELL_LAYOUT, Episode, HISTORY_LENGTH, UNIT_ACTED_FEATURE, encoder_sha256, vocabulary
from policy import PointPolicy, collate, decode_command, predict, selection_batch, local_batch
from ppo import RolloutPolicy, main
from prepare import atomic_json
from replay import REWARD_VERSION, decision_steps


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
            fog=False,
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

    def test_edge_and_multicell_footprint_include_overlapping_entities(self):
        game = Episode(self.initial, vocabulary(self.catalog))
        actor = unit(1, 0, 210, kind="beast")
        # Actor occupies x=10..11, y=8..10. A hostile 2x3 just overlaps the left edge.
        obs = dict(self.obs, units=[actor, unit(2, 1, 4 + 10 * 20, kind="beast"), unit(3, 1, 17 + 10 * 20)])
        game.observe(obs)
        rows, _, ids, _, tiles = game.view(actor, [])
        self.assertEqual(len(tiles), 12 * 13)
        self.assertEqual((min(tiles) % 20, max(tiles) % 20, min(tiles) // 20, max(tiles) // 20), (5, 16, 3, 15))
        self.assertEqual(set(ids), {1, 2})
        self.assertTrue(np.all(rows[ids[1], 2:4] == 0))
        self.assertEqual(len(game.window(unit(5, 0, 0))[0]), 36)
        self.assertEqual(len(game.window(unit(5, 0, 210))[0]), 121)
        rectangle = Episode(dict(self.initial, width=8, height=5, center=20), game.vocab)
        self.assertEqual(len(rectangle.window(unit(5, 0, 3))[0]), 8 * 5)

    def test_translation_board_size_and_offscreen_units_do_not_change_input_or_score(self):
        def position(width, shift):
            at = lambda x, y: (y + shift) * width + x + shift
            initial = dict(
                self.initial, size=width, center=at(9, 9), terrain=[dict(kind="Forest", cell=at(11, 10))]
            )
            game = Episode(initial, vocabulary(self.catalog))
            history = [
                dict(
                    player=1,
                    unit=3,
                    unitType="scout",
                    kind="Skill",
                    mode="beam",
                    cell=at(17, 10),
                    aim=at(10, 9),
                    target=1,
                    targetType="scout",
                    targetSide=0,
                    targetCell=at(10, 10),
                    attack=[4, 8, 2, 1, 3],
                )
            ]
            obs = dict(
                self.obs,
                recentReleases=history,
                units=[unit(1, 0, at(10, 10)), unit(2, 1, at(12, 10)), unit(3, 1, at(17, 10))],
            )
            legal = dict(self.legal, moves=[dict(unit=1, cell=at(11, 10), attacks=[])])
            action = wait_at(1, at(11, 10))
            sample = game.encode(obs, legal, action)[0]
            changed = dict(
                obs, revision=1, units=[*obs["units"][:2], dict(obs["units"][2], hp=1, cell=at(18, 10))]
            )
            other = game.encode(changed, legal, action)[0]
            self.assertFalse(np.array_equal(sample["board"], other["board"]))
            for name in ("tokens", "features", "query", "geometry", "choices"):
                np.testing.assert_array_equal(other[name], sample[name])
            return sample

        a, b = position(22, 0), position(29, 3)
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
        self.assertEqual(set(board["board"][:, 0]), {game.vocab["<cell>"], game.vocab["unit/scout"]})
        self.assertEqual(board["actors"][:, 1].tolist(), [0, 1, 0])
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
        self.assertNotIn(2, game.occupants[209])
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
        self.assertIs(game.fragments[1], unchanged)
        self.assertEqual(unchanged[1][0, 16], np.float16(1 / 5))
        with self.assertRaisesRegex(ValueError, "revision"):
            game.encode(dict(diff, baseRevision=8, revision=9), legal, wait_at(1, 211))

    def test_history_is_causal_bounded_and_describes_a_remote_cast_and_target(self):
        caster = unit(2, 1, 377, attacks=self.catalog[0]["attacks"], Skills=[dict(Id="beam", ReadyOwnTurn=0)])
        target = unit(3, 0, 378, kind="beast")
        viewer = unit(1, 0, 42)
        before = dict(self.obs, player=1, units=[viewer, caster, target])
        initial = dict(self.initial, observation=before)
        steps = []
        for i, kind in enumerate(["Wait"] * 11 + ["Skill", "Defer", "EndTurn", "Wait"]):
            act = dict(
                kind=kind,
                unit=2,
                cell=378 if kind == "Skill" else 377,
                target=3 if kind == "Skill" else 0,
                attack=None,
                skill="beam" if kind == "Skill" else None,
                path=None,
            )
            after = dict(before, revision=i + 1, player=0 if i >= 13 else 1)
            steps.append(
                orjson.dumps(dict(type="step", before=i, player=before["player"], action=act, after=after))
            )
            before = after
        steps.append(orjson.dumps(dict(type="end")))
        observed = list(decision_steps(steps, initial))
        self.assertEqual(observed[0][0]["recentReleases"], ())
        hist = observed[-2][0]["recentReleases"]
        self.assertEqual(len(hist), HISTORY_LENGTH)
        self.assertEqual([r["kind"] for r in hist], ["Wait"] * 9 + ["Skill"])
        self.assertEqual(
            (hist[-1]["target"], hist[-1]["targetType"], hist[-1]["attack"]), (3, "beast", [4, 8, 2, 1, 3])
        )
        game = Episode(self.initial, vocabulary(self.catalog))
        game.observe(dict(self.obs, units=[viewer]))
        rows, data, visible, _, _ = game.view(viewer, hist)
        self.assertEqual(set(visible), {1})
        self.assertEqual(rows[-1, 0], game.vocab["release/skill/beam"])
        self.assertEqual(rows[-1, 5], game.vocab["unit/beast"])
        self.assertEqual(rows[-1, 6], game.vocab["type/Spell"])
        self.assertEqual(rows[-1, 8], game.vocab["attack/bolt"])
        np.testing.assert_allclose(data[-1, 21:25], [3 / 5, 4 / 10, 0, 1], rtol=0.001)
        np.testing.assert_allclose(data[-1, 32:40], [0.5, 2 / 8, 7 / 8, 3 / 5, 2 / 8, 4 / 8, 0, 1], rtol=0.001)
        self.assertGreater(rows[-1, 2], 5)
        self.assertEqual(data[-1, 1], 1)
        self.assertGreater(data[-1, 5], 1)
        self.assertLess(data[-1, 0], 0)
        self.assertEqual(data[-10, 1], np.float16(0.1))

    def test_notified_fields_cover_damage_attacks_and_individual_skill_cooldowns(self):
        vocab = vocabulary(self.catalog)
        actor = unit(1, 0, 210, attacks=self.catalog[0]["attacks"], Skills=[dict(Id="beam", ReadyOwnTurn=1)])
        game = Episode(dict(self.initial, observation=dict(self.obs, units=[actor])), vocab)
        fragment = game.fragments[1]
        attacked = dict(actor, hp=5, shield=2, Buffs=[dict(Kind="Fatigue")])
        strengthened = dict(attacked, attacks=[dict(actor["attacks"][0], Maximum=12)])
        casting = dict(strengthened, Skills=[dict(Id="beam", ReadyOwnTurn=4)])
        for rev, (unit_state, mask, skills) in enumerate(
            ((attacked, 1, []), (strengthened, 3, []), (casting, 0, ["beam"])), 1
        ):
            obs = dict(baseRevision=rev-1, revision=rev, player=0, ownTurns=[1, 1],
                       changedUnits=[unit_state], removedUnits=[], tokenChanges=[dict(id=1, mask=mask, skills=skills)],
                       newReleases=[], releaseCount=0)
            game.observe(obs)
            oracle = Episode(dict(self.initial, observation=dict(self.obs, units=[unit_state])), vocab)
            for actual, expected in zip(game.fragments[1][:2], oracle.fragments[1][:2], strict=True):
                np.testing.assert_array_equal(actual, expected)
            if rev == 1:
                self.assertIs(game.fragments[1], fragment)
            fragment = game.fragments[1]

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

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for graph replay")
    @torch.inference_mode()
    def test_cuda_graph_masks_reuse_grow_and_preserve_sampling(self):
        from cuda_rollout import CudaRollout

        vocab = vocabulary(self.catalog)
        game = Episode(self.initial, vocab)
        model = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        graph = CudaRollout(model, torch.device("cuda"))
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
            device_local, _ = resident["store"].local(game, obs, legal, 1, 1)
            actions, places, cells = graph.score(device_local, board=False)
            batch = local_batch([local], "cuda")
            raw, opportunity = model.score_releases(batch)
            reference = model.unit_scores(batch, raw, opportunity, batch["choices"][:, 0, 0])
            torch.testing.assert_close(actions, reference[0], rtol=1e-4, atol=2e-5)
            torch.testing.assert_close(places, reference[1], rtol=1e-4, atol=2e-5)
            torch.testing.assert_close(cells, batch["choices"][:, :, 1])
            a = decode_command(model, game, obs, legal, "cuda", eager_rng, action_noise=.05)
            b = decode_command(model, game, obs, legal, "cuda", graph_rng, action_noise=.05, rollout=graph)
            self.assertEqual(a[0], b[0])
            np.testing.assert_allclose(a[1:], b[1:], atol=2e-5)
            torch.testing.assert_close(eager_rng.get_state(), graph_rng.get_state())
        self.assertEqual(graph.captures, 3)
        self.assertIsNone(graph.disabled_reason)

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for resident rollout")
    @torch.inference_mode()
    def test_batched_greedy_cuda_keeps_each_games_resident_tokens_and_choices(self):
        from cuda_rollout import CudaRollout
        from evaluation_batch import GreedyRollout

        vocab = vocabulary(self.catalog)
        model = PointPolicy(len(vocab), width=16, heads=2, layers=2).cuda().eval()
        resident = CudaRollout(model, "cuda")
        rollout = GreedyRollout(model, "cuda", None, resident=resident)
        requests = []
        for lane, cell in enumerate((210, 0, 78)):
            side = lane % 2
            obs = dict(self.obs, player=side, units=[unit(1, side, cell), unit(2, 1-side, 155)])
            legal = dict(self.legal, endTurn=lane == 2, moves=[] if lane == 2 else
                         [dict(unit=1, cell=c, attacks=[]) for c in range(cell, cell + 1 + lane)])
            requests.append((Episode(self.initial, vocab), obs, legal))
        reference = [predict(model, *request, "cuda") for request in requests]
        for order in ((0, 1, 2), (1, 0), (2,)):
            result = rollout.decide_batch("greedy", [requests[i] for i in order])
            for i, (command, value, _) in zip(order, result, strict=True):
                self.assertEqual(command, reference[i][0])
                self.assertAlmostEqual(value, reference[i][1], places=4)
        self.assertEqual(resident.stats["terrainRows"], 3 * len(requests[0][0].terrain))
        self.assertIsNone(resident.disabled_reason)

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
        self.assertEqual(runner.stats["observationsWithoutTokenUpload"], 1)
        self.assertEqual(runner.captures, 0)
        self.assertEqual(runner.disabled_reason, "capture is not supported")

    @unittest.skipUnless(torch.cuda.is_available(), "CUDA is required for resident rollout")
    @torch.inference_mode()
    def test_resident_rows_persist_through_events_both_sides_and_capacity_growth(self):
        from cuda_rollout import CudaRollout
        from resident_tokens import WORDS

        vocab = vocabulary(self.catalog)
        game = Episode(self.initial, vocab)
        first, other = CudaRollout(None, "cuda"), CudaRollout(None, "cuda:0")
        caster = unit(1, 0, 210, Skills=[dict(Id="beam", ReadyOwnTurn=5)])
        enemy = unit(2, 1, 212, kind="beast")
        obs = dict(self.obs, units=[caster, enemy])
        opening, _ = first.selection(game, obs, self.legal)
        store = opening["store"]
        ptr = store.data.data_ptr()
        self.assertEqual((first.stats["terrainRows"], first.stats["unitRows"]), (400, 3))
        same, _ = other.selection(game, dict(obs, player=1), self.legal)
        self.assertIs(same["store"], store)
        self.assertEqual(other.stats["tokenBytes"], 0)
        self.assertEqual(ptr, same["store"].data.data_ptr())
        start = first.stats["tokenBytes"]
        moved = dict(obs, baseRevision=0, revision=1, changedUnits=[dict(caster, cell=211)], removedUnits=[],
                     tokenChanges=[dict(id=1, mask=9, skills=None)], releaseCount=0, newReleases=[])
        first.selection(game, moved, self.legal)
        self.assertEqual(first.stats["tokenBytes"] - start, WORDS * 4)
        first.selection(game, moved, self.legal)
        self.assertEqual(first.stats["observationsWithoutTokenUpload"], 1)
        turns = dict(moved, baseRevision=1, revision=2, changedUnits=[], tokenChanges=[], ownTurns=[2, 1])
        first.selection(game, turns, self.legal)
        self.assertEqual(first.stats["tokenBytes"] - start, 2 * WORDS * 4)
        release = dict(player=0, unit=1, unitType="scout", kind="Skill", mode="beam", cell=211,
                       aim=212, target=2, targetType="beast", targetSide=1, targetCell=212,
                       attack=[4, 8, 2, 1, 3])
        for pos in range(17):
            history = [dict(release, aim=i) for i in range(max(0, pos-9), pos+1)]
            event = dict(turns, baseRevision=2+pos, revision=3+pos, releaseCount=pos+1, newReleases=history[-1:])
            first.selection(game, event, self.legal)
        self.assertEqual(first.stats["historyRows"], 17)
        # Read the same rolling spells from a second footprint and perspective.
        # The latest target is the observing enemy, the caster is elsewhere.
        from cuda_rollout import _Stage
        history_obs = dict(turns, player=1, recentReleases=history)
        enemy_legal = dict(endTurn=False, skills=[], moves=[dict(unit=2, cell=212, attacks=[])])
        local, commands = store.local(game, history_obs, enemy_legal, 2, 1)
        expected, expected_commands = game.local_options(history_obs, enemy_legal, 2, 1)
        stage = _Stage(None, first.device, (len(local["order"]), len(commands)), board=False)
        stage.load(local)
        actual = stage.model_batch()
        for name in ("tokens", "features", "choices", "geometry"):
            np.testing.assert_array_equal(actual[name][0].cpu().numpy(), expected[name])
        self.assertEqual(commands, expected_commands)
        # More than ten intervening actions arrive as the ten surviving events.
        burst = dict(turns, baseRevision=19, revision=35, releaseCount=33, newReleases=[release]*10)
        first.selection(game, burst, self.legal)
        self.assertEqual(first.stats["historyRows"], 27)
        # A new identical release still overwrites its slot. A redelivered revision does not.
        identical = dict(turns, baseRevision=35, revision=36, releaseCount=34, newReleases=[release])
        first.selection(game, identical, self.legal)
        self.assertEqual(first.stats["historyRows"], 28)
        same_count = first.stats["tokenBytes"]
        first.selection(game, identical, self.legal)
        self.assertEqual(first.stats["tokenBytes"], same_count)
        spawning = dict(turns, baseRevision=36, revision=37, removedUnits=[2], releaseCount=34,
                        tokenChanges=[dict(id=i, mask=4, skills=None) for i in range(3,44)],
                        changedUnits=[unit(i, 1, i) for i in range(3, 44)])
        final, _ = first.selection(game, spawning, self.legal)
        self.assertNotEqual(ptr, store.data.data_ptr())
        self.assertNotIn(2, store.board_index)
        self.assertEqual(first.stats["terrainRows"], 400)
        self.assertEqual(first.stats["tokenBytes"]-same_count, 41 * WORDS * 4)
        self.assertEqual(len(final["order"]), 442)
        # Trust a named row event even when its value is identical to its prior payload.
        skill = dict(spawning, baseRevision=37, revision=38, removedUnits=[], changedUnits=[game.units[1]],
                     tokenChanges=[dict(id=1, mask=0, skills=["beam"])])
        first.selection(game, skill, self.legal)
        self.assertEqual(first.stats["tokenBytes"]-same_count, 42 * WORDS * 4)
        missing = dict(skill, baseRevision=38, revision=40, newReleases=[], releaseCount=35)
        with self.assertRaisesRegex(ValueError, "Release events"):
            first.selection(game, missing, self.legal)
        self.assertEqual(store.data[store.slots[1][0], 1].item(), 211)
        with self.assertRaisesRegex(ValueError, "revision"):
            first.selection(game, dict(spawning, baseRevision=8, revision=9), self.legal)
        new_game = Episode(self.initial, vocab)
        self.assertIsNot(first.selection(new_game, obs, self.legal)[0]["store"], store)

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
