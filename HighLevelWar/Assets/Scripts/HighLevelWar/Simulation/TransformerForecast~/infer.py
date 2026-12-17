"""Reload a point policy for a recorded decision or a paired match in the Windows simulator."""
import argparse
import base64
from contextlib import ExitStack, contextmanager, nullcontext
from functools import lru_cache
import gzip
import hashlib
import io
from pathlib import Path
import socket
import struct
import subprocess
import sys
import time

import numpy as np
import orjson
import torch

sys.path.append(str(Path(__file__).resolve().parents[1] / "TransformerCommon~"))
from evaluation_batch import run_batched_pairs

from encoding import (ATTACKS_RECEIVED_FEATURE, CACHE_SCHEMA, CELL_LAYOUT, FEATURES, KINDS,
                      FLYING_FEATURE, CAVALRY_FEATURE, MAGICAL_FEATURE, RADIUS,
                      TOKEN_FIELDS, Episode, compatible_encoder, encoder_sha256, vocabulary)
from policy import PointPolicy, predict
from prepare import atomic_json
from replay import LIVE_SCHEMA, REWARD_VERSION, TRAINING_REPLAY_SCHEMAS, decision_steps, policy_command, policy_episode, verify_matches


LEGACY_ENCODER_SHA256 = "6181d226aef398740c4a1be8c8c31b5bac0583eeb7975e07d1410b81a127a02d"
PRE_DEFER_ENCODER_SHA256 = "90a574f8bf3e12c696278dbc08140419791cc74e47f5fa90814b27cbc5388353"
CELL_V1_ENCODER_SHA256 = "a6923c3eb8d3f511b6ba37ca21273475c7c6a5f9cb7d115ac1f8bc3810f07172"
WINDOW_ENCODERS = {
    "d323f7572df9df7a0c57116ee63fb33d5ff197fd52d375221f9ccaa143f46458",
    "2ceb12211b54a03e273de9cd8bc1cc1f51c532e7ce140aa02196e772718e93ff",
}


FORECAST_V1_ENCODERS = {
    "1cf2471d1ef141db493004ed9609ad390159408388903b5f71eba6b30d4f96fd",
    "15d5a2278b0f98cec6fc78cc70c400cccb34105bd151797ce95e71536a2b15b7",
    "c8f1edcd07fd2dbd3c054aee197691811c871b4c8a0602342dbb45c92d44bc20",
    "e2cbf76774ca75442efae9a1ca1dd1cdfc376c7bb2629898446a360090ff9c94",
    "c2bc7979aba76aeb02e31bc6295e8d48deb51f736fff685621b04247680ea5c4",
}


def checkpoint_vocabulary(catalog, global_input, old_cells, old_forecast):
    names = ["<pad>", "<cell>"]
    names.extend(sorted({"unit/" + u["id"] for u in catalog}))
    names.extend(sorted({"attack/" + a["id"] for u in catalog for a in u["attacks"]}))
    names.extend(sorted({"skill/" + a["id"] for u in catalog for a in u["skills"]}))
    if global_input:
        names[1] = "<global>"
    if old_forecast:
        names.append("<end-turn>")
    elif not old_cells:
        abilities = [name for name in names if name.startswith(("attack/", "skill/"))]
        names.extend(["<end-turn>", "release/none", *("release/" + name for name in abilities)])
        for prefix, family, key in (("cast/", "skills", "mode"), ("type/", "skills", "type"),
                                    ("damage/", "attacks", "damageType")):
            names.extend(sorted({prefix + a[key] for u in catalog for a in u[family] if a.get(key)}))
    return {name: index for index, name in enumerate(names)}


# Little endian, matching CrownPointActions.ActionRows. Keep views into the
# received buffer until the selected actor's rows have been written to the batch.
_CHOICE = np.dtype([("fields", "<i2", 8), ("geometry", "i1", 8)])
_EFFECT = np.dtype([("fields", "<i4", 3), ("values", "<f8", 8)])


def row_bytes(data):
    return data if isinstance(data, bytes) else base64.b64decode(data, validate=True)


class ActionRows:
    def __init__(self, legal, unit, slot):
        info = legal["blocks"][legal["actors"].index(unit)]
        raw = row_bytes(legal["actionRows"])
        start, n = info["offset"], info["count"]
        if n <= 0 or info["effects"] < 0 or start < 0:
            raise ValueError("Invalid action block")
        rows = np.frombuffer(raw, _CHOICE, n, start)
        effects = np.frombuffer(raw, _EFFECT, info["effects"], start + n * _CHOICE.itemsize)
        self.block = memoryview(raw)[start:start + rows.nbytes + effects.nbytes]
        self.choices, self.geometry = rows["fields"], rows["geometry"]
        self.effects, self.values = effects["fields"], effects["values"]
        self.refs, self.groups = info["refs"], info["groups"]
        self.unit, self.slot = unit, slot

    def bind(self, units, modes):
        self.query = units[self.unit]
        self.targets = np.asarray([units[key] if key > 0 else ~key for key in self.refs], np.int32)
        self.modes = modes

    def write(self, inputs):
        # The wire stores actor-relative mode offsets and compact object references.
        # Resolve these only once, directly in the final (normally pinned) arrays.
        n, m = len(self.choices), len(self.effects)
        choices = inputs["choices"][:n]
        choices[:, 1:3] = self.choices[:, 1:3]
        choices[:, 0] = self.slot
        mode = self.choices[:, 3]
        np.add(mode, self.query, out=choices[:, 3])
        choices[mode == 0, 3] = -1
        choices[:, 4] = self.targets[self.choices[:, 4]]
        choices[:, 5] = self.choices[:, 5]
        np.divide(self.geometry, RADIUS, out=inputs["geometry"][:n])
        if m:
            effects = inputs["effects"][:m]
            effects[:, 0] = self.effects[:, 0]
            np.add(self.effects[:, 1], self.query, out=effects[:, 1])
            effects[:, 2] = self.targets[self.effects[:, 2]]
            inputs["effect_features"][:m] = self.values

    def __getitem__(self, index):
        landing, _, code, offset, obj, _, aim, source = map(int, self.choices[index])
        kind = KINDS[code]
        mode = next((key for (_, key), row in self.modes.items() if row == offset), None)
        if kind == "Skill":
            return kind, self.unit, aim, mode, aim if source else None, landing
        target = aim if kind == "Scatter" else self.refs[obj]
        return kind, self.unit, landing, mode, target, landing


@lru_cache(maxsize=256)
def feature_layout(counts):
    """Offsets shared by rosters with the same ordered attack and skill counts."""
    headers, fields = [], []
    row = 0
    for attacks, skills in counts:
        headers.append(len(fields))
        fields.extend((-1, -1))
        fields.extend(range(row * FEATURES + 4, row * FEATURES + 29))
        row += 1
        for _ in range(attacks):
            fields.extend(row * FEATURES + c for c in (3, 4, 5, 6, 7, MAGICAL_FEATURE))
            row += 1
        for _ in range(skills):
            fields.append(row * FEATURES + 6)
            row += 1
    headers = np.asarray(headers, dtype=np.intp)
    fields = np.asarray(fields, dtype=np.intp)
    src = (fields >= 0).nonzero()[0]
    return len(fields), headers, headers + 1, src, fields[src]


class LiveEpisode(Episode):
    """Apply the simulator's compact rows to the same board/local caches as replay."""

    def local_units(self, actor, cells, legal):
        if not isinstance(legal, ActionRows):
            yield from super().local_units(actor, cells, legal)
            return
        # Include a remote forecast victim once, after the visible unit blocks.
        remote = {key for key in legal.refs if key > 0}
        for key, count in super().local_units(actor, cells, {"moves": ()}):
            remote.discard(key)
            yield key, count
        for key in sorted(remote):
            yield key, 1

    def local_options(self, obs, legal, unit, slot, action=None, *, direct=False):
        if "actionRows" not in legal or not unit:
            return super().local_options(obs, legal, unit, slot, action)
        rows = ActionRows(legal, unit, slot)
        if direct and self.compiled is not None:
            return self.compiled.local(rows)
        actor = self.units[unit]
        tokens, features, units, modes, tiles = self.view(actor, rows)
        rows.bind(units, self.fragments[unit][2])
        n, m = len(rows.choices), len(rows.effects)
        sample = dict(tokens=tokens, features=features, query=rows.query,
                      terrain_indices=self.windows[actor["cell"]][4])
        if direct:
            sample.update(action_rows=rows, choices=rows.choices, effects=rows.effects)
        else:
            sample.update(choices=np.empty((n, 6), np.int32), geometry=np.empty((n, 8), np.float16),
                          effects=np.empty((m, 3), np.int32), effect_features=np.empty((m, 8), np.float16))
            rows.write(sample)
        # A second click reuses this view but has its own candidates.
        self.skill_view = None
        if rows.choices[:, 7].any():
            first = dict(sample, choices=np.asarray([[slot]], np.int32),
                         effect_features=np.empty((0, 8), np.float16))
            self.skill_view = (obs["revision"], unit, first, tiles, modes)
        return sample, rows

    dense_layout = None
    compiled = None

    def selection(self, obs, legal, *, units_only=False):
        if self.compiled is not None and units_only:
            return self.compiled.selection(obs, legal, row_bytes(obs["tokenRows"]))
        return super().selection(obs, legal, units_only=units_only)

    def destination_options(self, revision, unit, mode, source, points):
        if self.compiled is not None:
            return self.compiled.destinations(revision, unit, mode, source, points)
        return super().destination_options(revision, unit, mode, source, points)

    def fragment(self, unit):
        if not self.initial.get("modelRows"):
            return super().fragment(unit)
        # The simulator supplies every numeric column. Only the vocabulary,
        # mode indices and geometry are local to the Python encoder.
        count = 1 + len(unit["attacks"]) + len(unit["Skills"])
        tokens = np.empty((count, TOKEN_FIELDS), np.int32)
        tokens[0, 0] = self.vocab["<unit>"]
        tokens[:, 1] = np.arange(count)
        tokens[:, 2:4] = self.xy(unit["cell"])
        modes = {}
        for i, attack in enumerate(unit["attacks"], 1):
            tokens[i, 0] = self.vocab["<attack>"]
            modes["attack", attack["id"]] = i
        for i, skill in enumerate(unit["Skills"], 1 + len(unit["attacks"])):
            tokens[i, 0] = self.vocab["skill/" + skill["Id"]]
            modes["skill", skill["Id"]] = i
        return tokens, None, modes

    def move_unit(self, key, cell):
        unit = self.units[key]
        for y in self.footprint(unit)[0]:
            del self.occupants[y][key]
        unit = self.units[key] = dict(unit, cell=cell)
        lines, span = self.footprint(unit)
        for y in lines:
            self.occupants[y][key] = span
        self.fragments[key][0][:, 2:4] = self.xy(cell)
        self.board_dirty.add(key)

    def prepare_dense(self):
        # Topology changes rebind the views for local actions. The compact protocol
        # needs static columns from the encoder, the FP16 protocol supplies them all.
        keys = sorted(self.units)
        units = [self.units[k] for k in keys]
        layout = None
        if not self.initial.get("modelRows"):
            layout = feature_layout(tuple((len(u["attacks"]), len(u["Skills"])) for u in units))
        data = np.empty((sum(len(self.fragments[k][0]) for k in keys), FEATURES), dtype="<f2")
        roots = []
        start = 0
        for key in keys:
            tokens, features, modes = self.fragments[key]
            roots.append(start)
            block = data[start:start + len(tokens)]
            if layout is not None:
                block[:] = features
            self.fragments[key] = tokens, block, modes
            start += len(tokens)
        cells = np.asarray([u["cell"] for u in units], dtype="<i4")
        self.dense_layout = layout, np.asarray(keys, dtype="<i4").tobytes(), cells, data, np.asarray(roots, dtype=np.intp)

    def apply_dense(self, raw):
        if self.dense_layout is None:
            self.prepare_dense()
        layout, ids, cells, data, roots = self.dense_layout
        if layout is None:
            # [id, cell] pairs followed by a single block in the pinned input dtype.
            offset = len(cells) * 8
            if len(raw) != offset + data.nbytes:
                raise ValueError("Invalid simulator model row size")
            header = np.frombuffer(raw, "<i4", 2 * len(cells))
            keys, current = header[::2], header[1::2]
            if keys.tobytes() != ids:
                raise ValueError("Simulator model row order mismatch")
            data[:] = np.frombuffer(raw, "<f2", offset=offset).reshape(data.shape)
        else:
            size, headers, positions, src, dst = layout
            values = np.frombuffer(raw, dtype="<f4")
            words = values.view("<i4")
            if len(words) != size:
                raise ValueError("Simulator unit layout size mismatch")
            keys, current = words[headers], words[positions]
            if keys.tobytes() != ids:
                raise ValueError("Simulator unit layout mismatch")
            data.reshape(-1)[dst] = values[src]
        for i in (current != cells).nonzero()[0]:
            self.move_unit(int(keys[i]), int(current[i]))
        cells[:] = current
        if not self.board_membership_dirty:
            self.board_data[len(self.board_tiles):] = data[roots]

    def observe(self, obs):
        if "tokenRows" not in obs:
            self.dense_layout = None
            return super().observe(obs)
        if self.revision == obs["revision"] and (not obs.get("sharedRows") or self.dense_layout is not None):
            return
        # Only topology changes carry whole units. Turn-based cooldowns are already
        # normalized by the sender, so never re-encode stale initial unit attributes.
        self.cooling.clear()
        super().observe(obs)
        raw = row_bytes(obs["tokenRows"])
        if self.board_membership_dirty or obs["changedUnits"] or not obs.get("sharedRows"):
            self.dense_layout = None
        if obs.get("sharedRows"):
            return self.apply_dense(raw)
        values = np.frombuffer(raw, dtype="<f4")
        words = values.view("<i4")
        offset = 0
        while offset < len(words):
            key, row = int(words[offset]), int(words[offset + 1])
            offset += 2
            tokens, features, _ = self.fragments[key]
            if row == 0:
                cell = int(words[offset])
                offset += 1
                unit = self.units[key]
                if cell != unit["cell"]:
                    self.move_unit(key, cell)
                features[0, 4:29] = values[offset:offset + 25]
                offset += 25
                self.board_dirty.add(key)
            elif row > 0:
                features[row, 3:8] = values[offset:offset + 5]
                features[row, MAGICAL_FEATURE] = values[offset + 5]
                offset += 6
            else:
                features[-row, 6] = values[offset]
                offset += 1
        if offset != len(words):
            raise ValueError("Incomplete simulator token row")


class Policy:
    def __init__(self, checkpoint, device):
        raw = checkpoint.read_bytes()
        self.sha = hashlib.sha256(raw).hexdigest()
        self.device = torch.device(device)
        saved = torch.load(io.BytesIO(raw), map_location=self.device, weights_only=True)
        self.identity = saved["identity"]
        layout = self.identity.get("inputLayout")
        signature = self.identity["encoderSha256"]
        global_input = layout is None and signature == LEGACY_ENCODER_SHA256
        old_cells = global_input or (layout == "cells-v1" and signature in (PRE_DEFER_ENCODER_SHA256, CELL_V1_ENCODER_SHA256))
        old_windows = layout == "unit-window5-releases-v1" and signature in WINDOW_ENCODERS
        old_board = layout == "board-selection-local5-releases-v1" and signature in {
            "41c9cf52dfa0462a04d6bbe63ff781db9038b3340aa9869ba53d78b81d681553",
            "cbeb2eed3a93a7db61f283b76fd9cc04257be926611492b3e49c4c2a56791f5d",
            "547b992a7a316c42566c2d204255041d664c944e102bd6c6b33af67b1e78487c",
        }
        old_forecast = layout == "board-selection-local5-forecasts-v1" and signature in FORECAST_V1_ENCODERS
        old_shared = (layout == "board-selection-local10-shared-forecasts-v2" and
                      signature == "3686b738eb69aa4aea4c7935ea3ad47a9c05e63e95d22c90b0fef01f24565f1e")
        old_ids = old_cells or old_windows or old_board or old_forecast
        self.transferred = old_ids or old_shared
        if (not self.transferred and (layout != CELL_LAYOUT or not compatible_encoder(signature)) or
                not global_input and self.identity.get("trainingRewardVersion") not in (2, REWARD_VERSION)):
            raise ValueError("Input encoder differs from training")
        catalog = self.identity["catalog"]
        old_vocab = self.identity["vocab"]
        vocab = vocabulary(catalog)
        expected = checkpoint_vocabulary(catalog, global_input, old_cells, old_forecast) if old_ids else vocab
        if old_vocab != expected:
            raise ValueError("Checkpoint vocabulary differs from its input layout")
        weights = saved["weights"]
        if old_cells:
            weights = {k: v for k, v in weights.items() if not k.startswith(("route.", "terrain.", "tile.", "cell_choice."))}
            old_features = weights["features.weight"]
            features = old_features.new_zeros((old_features.size(0), FEATURES))
            features[:, :old_features.size(1)] = old_features
            weights["features.weight"] = features
            weights["offset.weight"] = old_features[:, 1:3].clone()
            for key in ("weight", "bias"):
                weights["landing_choice."+key] = weights["actor_choice."+key].clone()
            kinds = weights["choice_kind.weight"]
            if len(kinds) not in (len(KINDS), len(KINDS)+1):
                raise ValueError("Unknown checkpoint action vocabulary")
            weights["choice_kind.weight"] = kinds[:len(KINDS)].clone()
        if old_ids:
            old_names = weights["names.weight"]
            end_name = "<global>" if global_input else "<cell>" if old_cells else "<end-turn>"
            # Collapse the old ID rows once. No per-unit or per-attack parameters survive.
            shared = old_names.new_zeros((len(vocab), old_names.size(1)))
            for name, index in vocab.items():
                if name in ("<unit>", "<attack>"):
                    prefix = name[1:-1] + "/"
                    rows = [i for key, i in old_vocab.items() if key.startswith(prefix)]
                    if rows:
                        shared[index] = old_names[rows].mean(0)
                else:
                    source = end_name if name == "<end-turn>" else name
                    if global_input and name == "<cell>":
                        source = "<global>"
                    shared[index] = old_names[old_vocab[source]]
            weights["names.weight"] = shared
            if not old_board and not old_forecast:
                weights["end_query"] = old_names[old_vocab[end_name]].clone()
            if not old_forecast:
                weights["features.weight"][:, ATTACKS_RECEIVED_FEATURE] = 0
            weights["features.weight"][:, [FLYING_FEATURE, CAVALRY_FEATURE, MAGICAL_FEATURE]] = 0
            # Offsets, the first six geometry inputs and the skill radius used to be divided by five.
            scale = RADIUS / 5
            weights["offset.weight"] *= scale
            weights["geometry.weight"][:, :6] *= scale
            weights["features.weight"][:, 35] *= scale
        if self.transferred:
            self.identity = dict(self.identity, vocab=vocab, inputLayout=CELL_LAYOUT,
                                 encoderSha256=encoder_sha256(), trainingRewardVersion=REWARD_VERSION)
        torch.set_num_threads(2)
        torch.backends.mha.set_fastpath_enabled(False)
        self.model = PointPolicy(len(self.identity["vocab"]), **self.identity["network"],
                                 decoder_version=self.identity["format"]).to(self.device)
        if old_ids and not old_forecast:
            # Keep old action scores independent of the new channels until they receive gradients.
            weights["forecast.weight"] = weights["geometry.weight"].clone()
            weights["forecast.bias"] = weights["geometry.bias"].clone()
            weights["forecast_out.weight"] = torch.zeros_like(self.model.forecast_out.weight)
        self.model.load_state_dict(weights)
        self.model.eval()
        self.rollout = None

    def prepare_rollout(self):
        if self.device.type == "cuda" and self.rollout is None:
            from cuda_rollout import CudaRollout
            self.rollout = CudaRollout(self.model, self.device)

    def episode(self, initial):
        return policy_episode(initial, self.identity, LiveEpisode)

    def begin(self, initial, seed, side, game=None):
        if game is not None and self.identity["catalog"] != initial["catalog"]:
            raise ValueError("Opponent unit/ability definitions differ from this episode")
        self.prepare_rollout()
        return game if game is not None else self.episode(initial)

    def decide(self, game, obs, legal):
        return predict(self.model, game, obs, legal, self.device, rollout=self.rollout)


def recorded(policy, path, revision):
    with gzip.open(path, "rb") as source:
        header, initial = orjson.loads(next(source)), orjson.loads(next(source))
        if header["schema"] not in TRAINING_REPLAY_SCHEMAS:
            raise ValueError(f"Expected a teacher or policy replay in schemas {TRAINING_REPLAY_SCHEMAS}")
        game = policy.episode(initial)
        for before, step in decision_steps(source, initial):
            if step["type"] == "end":
                break
            if before["revision"] == revision:
                command, value = policy.decide(game, before, step["legal"])
                print(orjson.dumps(dict(seed=header["seed"], revision=revision, predicted=command,
                                        recorded=step["action"], exact=command == policy_command(before, step["action"], game),
                                        value=value, modelSha256=policy.sha)).decode())
                return
    raise ValueError(f"Decision at revision {revision} missing from {path}")


def evaluate(policy, cache):
    from train import DEFAULT_BATCH_SIZE, run_epoch
    manifest = orjson.loads((cache / "manifest.json").read_bytes())
    if (manifest["schema"] != CACHE_SCHEMA or not compatible_encoder(manifest.get("encoderSha256")) or
            any(manifest.get(k) != policy.identity.get(k) for k in ("vocab", "catalog", "inputLayout", "trainingRewardVersion"))):
        raise ValueError("Development cache and checkpoint inputs are incompatible")
    torch.set_float32_matmul_precision("high")
    metrics = run_epoch(policy.model, cache, "dev", manifest["steps"]["dev"], policy.device, DEFAULT_BATCH_SIZE, 0)
    print(orjson.dumps(dict(modelSha256=policy.sha, decoderVersion=policy.identity["format"],
                            indexSha256=manifest["indexSha256"], splitSeed=manifest["splitSeed"], dev=metrics)).decode())


def receive(stream):
    header = stream.read(4)
    if not header:
        return None
    if len(header) != 4:
        raise EOFError("Incomplete policy frame header")
    size = struct.unpack("!I", header)[0]
    if not 1 < size <= 16 * 1024 * 1024:
        raise ValueError("Unexpected policy frame size")
    data = stream.read(size)
    if len(data) != size:
        raise EOFError("Incomplete policy request")
    return orjson.loads(data)


def send(connection, payload):
    data = orjson.dumps(payload)
    connection.sendall(struct.pack("!I", len(data)) + data)


def serve(policy, connection, side, opponent=None, *, on_begin=None, policy_lock=None):
    connection.settimeout(90)
    handshake = dict(type="ready", modelSha256=policy.sha, tokenRows=1, actionRows=1)
    if opponent is not None:
        handshake["opponentSha256"] = opponent.sha
    with connection.makefile("rb") as stream:
        hello = receive(stream)
        protocol = 2 if opponent is not None else 1
        if not isinstance(hello, dict) or (hello.get("type"), hello.get("protocol"), hello.get("schema")) != (
                "hello", protocol, LIVE_SCHEMA):
            raise ValueError(f"Rebuild the point simulator for skill aim points (schema {LIVE_SCHEMA})")
        send(connection, handshake)
        return serve_games(policy, opponent, connection, stream, side, on_begin=on_begin, policy_lock=policy_lock)


def serve_games(policy, opponent, connection, stream, side, *, assigned_seed=None, on_begin=None, policy_lock=None, shared_frame=None):
    players = {side: policy}
    if opponent is not None:
        players[1-side] = opponent
    inputs, seed, game, revision = {}, None, None, -1
    guard = policy_lock if policy_lock is not None else nullcontext()

    def request_skill_points(unit, mode, source):
        selection = dict(seed=seed, revision=revision, unit=unit, mode=mode, source=source)
        send(connection, dict(type="skillSource", **selection))
        reply = receive(stream)
        if (not isinstance(reply, dict) or reply.get("type") != "skillDestinations" or
                any(reply.get(k) != v for k, v in selection.items()) or not reply.get("points")):
            raise ValueError("Skill destinations do not match the selected first point")
        return reply["points"]

    while (msg := receive(stream)) is not None:
        if msg["type"] == "begin":
            seed, initial = msg["seed"], msg["initial"]
            width = msg.get("featureWidth", 0)
            if width:
                if width != FEATURES or shared_frame is None:
                    raise ValueError("Unsupported simulator feature width")
                initial = dict(initial, modelRows=True)
            if msg["side"] != side or seed in inputs or (assigned_seed is not None and seed != assigned_seed):
                raise ValueError("Unexpected or repeated game")
            if on_begin:
                on_begin()
            game = None
            with guard:
                for p, controller in players.items():
                    game = controller.begin(initial, seed, p, game)
            if (width and shared_frame.compiled and isinstance(game, LiveEpisode)
                    and max(game.width, game.height) <= 512):
                from managed_batch import BatchGame
                game.compiled = BatchGame(game)
            if isinstance(game, Episode):
                game.request_skill_points = request_skill_points
            revision = -1
            inputs[seed] = [0, 0]
            send(connection, dict(type="ok", seed=seed))
        elif msg["type"] == "decide":
            obs = msg["observation"]
            actor = obs["player"]
            if (game is None or actor not in players or seed != msg["seed"] or
                    msg["revision"] != obs["revision"] or obs["revision"] <= revision):
                raise ValueError("Unexpected policy side, seed or revision")
            revision = obs["revision"]
            if obs.get("featureWidth", 0) != width or (width and not obs.get("sharedRows")):
                raise ValueError("Simulator feature layout changed mid-game")
            if obs.get("sharedRows"):
                if shared_frame is None:
                    raise ValueError("Unnegotiated simulator frame")
                shared_frame.read(seed, revision, obs, msg["legal"])
            with guard:
                action, _ = players[actor].decide(game, obs, msg["legal"])
            inputs[seed][actor] += 1
            send(connection, dict(type="command", seed=seed, revision=revision, action=action))
        elif msg["type"] == "published" and assigned_seed is not None:
            if seed != assigned_seed or msg["seed"] != seed or msg["side"] != side:
                raise ValueError("Simulator published a different episode")
            return inputs
        else:
            raise ValueError(f"Unexpected request {msg['type']}")
    if assigned_seed is not None:
        raise EOFError(f"Simulator disconnected before publishing seed {assigned_seed}, side {side}")
    return inputs


def run_player(policy, player, folder, side, seed, games, opponent=None, *, mirror_opening=False, on_progress=None,
               log_path=None, policy_lock=None):
    log_path = log_path or folder / "player.log"
    completed = 0
    def report_published_games():
        nonlocal completed
        # The Player publishes the previous replay before sending the next begin request.
        while completed < games and (folder / f"episode-{seed + completed}.jsonl.gz").is_file():
            completed += 1
            on_progress(completed)

    options = ["--episodes", str(games), "--seed", str(seed), "--output", str(folder), "--policy-side", str(side)]
    if opponent is not None:
        options.extend(["--policy-both", "1"])
    if mirror_opening:
        options.extend(["--mirror-opening", "1"])
    with player_connection(player, log_path, options) as connection:
        decisions = serve(policy, connection, side, opponent, policy_lock=policy_lock,
                          on_begin=report_published_games if on_progress else None)
    if on_progress:
        report_published_games()
    return decisions


@contextmanager
def player_connection(player, log_path, options, *, lanes=1):
    """Own one local Player and its policy sockets, including cleanup on failed startup or inference."""
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as server:
        server.bind(("127.0.0.1", 0))
        server.listen(lanes)
        server.settimeout(1)
        args = [str(player), "-batchmode", "-nographics", "-job-worker-count", "1", "-logFile", str(log_path),
                "--zone-size", "7", "--protected-rounds", "3", "--policy-port", str(server.getsockname()[1]), *options]
        if lanes > 1:
            args.extend(["--policy-lanes", str(lanes)])
        proc = subprocess.Popen(args, cwd=player.parent, creationflags=subprocess.CREATE_NO_WINDOW)
        try:
            deadline = time.monotonic() + 90
            with ExitStack() as sockets:
                connections = []
                while len(connections) < lanes:
                    if time.monotonic() >= deadline or proc.poll() is not None:
                        raise RuntimeError(f"Simulator did not connect, see {log_path}")
                    try:
                        connection, _ = server.accept()
                    except socket.timeout:
                        continue
                    sockets.enter_context(connection)
                    connection.settimeout(90)
                    connections.append(connection)
                server.close()
                yield connections if lanes > 1 else connections[0]
            if proc.wait(timeout=45) != 0:
                raise RuntimeError(f"Simulator failed, see {log_path}")
        finally:
            if proc.poll() is None:
                proc.kill()
                proc.wait()


def run_side(policy, player, folder, side, seed, games, opponent=None, *, mirror_opening=False, on_progress=None,
             log_path=None):
    decisions = run_player(policy, player, folder, side, seed, games, opponent,
                           mirror_opening=mirror_opening, on_progress=on_progress, log_path=log_path)
    matches = []
    for game_seed in range(seed, seed + games):
        path = folder / f"episode-{game_seed}.jsonl.gz"
        with gzip.open(path, "rb") as trace:
            header, initial = orjson.loads(next(trace)), orjson.loads(next(trace))
            opening = hashlib.sha256(orjson.dumps(initial, option=orjson.OPT_SORT_KEYS)).hexdigest()
            end = None
            actions = [0, 0]
            for raw in trace:
                row = orjson.loads(raw)
                if row["type"] == "step":
                    actions[row["player"]] += 1
                elif row["type"] == "end":
                    end = row
        provenance = dict(side=side, modelSha256=policy.sha)
        if opponent is not None:
            provenance["opponentSha256"] = opponent.sha
        if (header["policy"] != provenance or header.get("mirroredOpening", False) != mirror_opening or
                end is None or end["status"] not in ("completed", "truncated") or
                actions[side] != decisions[game_seed][side] or
                (end["status"] == "completed" and actions[side] < 1) or
                (opponent is not None and actions != decisions[game_seed])):
            raise ValueError(f"Policy provenance or decision count mismatch in {path}")
        matches.append(dict(seed=game_seed, side=side, first=initial["first"], orientation=initial["orientation"],
                            openingSha256=opening, build=header["build"], status=end["status"],
                            winner=end["winner"], reason=end["reason"], rounds=end["roundsStarted"],
                            actions=end["actions"], modelActions=actions[side], rewards=end["rewards"]))
    return matches


def play_pairs(policy, player, folder, seed, pairs, opponent=None, *, mirror_opening=False, before_verify=None,
               on_progress=None, batch_metrics=None):
    folder, player = folder.resolve(), player.resolve(strict=True)
    if pairs < 1 or not 0 <= seed <= 2**31 - pairs:
        raise ValueError("Invalid game seed range")
    folder.mkdir(parents=True, exist_ok=True)
    if any(folder.iterdir()):
        raise FileExistsError("Use an empty match directory")
    matches = run_batched_pairs(policy, opponent, player, folder, seed, pairs, run_side=run_side,
                                mirror_opening=mirror_opening, on_progress=on_progress, metrics=batch_metrics)
    return finish_pairs(folder, matches, seed, pairs, policy.sha, opponent.sha if opponent else None,
                        mirror_opening=mirror_opening, before_verify=before_verify)


def finish_pairs(folder, matches, seed, pairs, model_sha, opponent_sha, *, mirror_opening=False, verify=True,
                 before_verify=None):
    # Keep the PPO sample order independent of which simulator finished first.
    matches.sort(key=lambda match: (match["side"], match["seed"]))
    expected = ((side, value) for side in (0, 1) for value in range(seed, seed + pairs))
    for match, key in zip(matches, expected, strict=True):
        if (match["side"], match["seed"]) != key:
            raise ValueError("Missing, repeated or unexpected paired game")
    for a, b in zip(matches[:pairs], matches[pairs:], strict=True):
        if a["openingSha256"] != b["openingSha256"] or a["build"] != b["build"]:
            raise ValueError("Paired openings or game versions differ")
    if verify:
        if before_verify:
            before_verify()
        verify_matches(folder, matches)
    summary = dict(modelSha256=model_sha, trainingRewardVersion=REWARD_VERSION, matches=matches)
    if mirror_opening:
        summary["mirroredOpening"] = True
    if opponent_sha is not None:
        summary["opponentSha256"] = opponent_sha
    atomic_json(folder / "matches.json", summary)
    return matches


def match_statistics(matches):
    completed = [match for match in matches if match["status"] == "completed"]
    wins = sum(match["winner"] == match["side"] for match in completed)
    losses = sum(match["winner"] == 1 - match["side"] for match in completed)
    scores = [match["rewards"][match["side"]] for match in completed if match["rewards"] is not None]
    return dict(games=len(matches), completed=len(completed), wins=wins, losses=losses,
                draws=len(completed)-wins-losses, truncated=len(matches)-len(completed),
                winRate=wins/len(completed) if completed else None,
                meanRounds=sum(match["rounds"] for match in matches)/len(matches) if matches else None,
                meanScore=sum(scores)/len(scores) if scores else None)


def main(argv=None, report=None):
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("checkpoint", type=Path)
    cli.add_argument("--device", help="Override inference device (play automatically uses CUDA when available)")
    command = cli.add_subparsers(dest="mode", required=True)
    replay = command.add_parser("predict", help="Predict a single recorded decision")
    replay.add_argument("episode", type=Path)
    replay.add_argument("--revision", type=int, required=True)
    dev = command.add_parser("evaluate", help="Measure complete commands and conditional stages on a development split")
    dev.add_argument("cache", type=Path)
    play = command.add_parser("play", help="Swap sides on fresh openings against unit trees or a frozen model")
    play.add_argument("player", type=Path)
    play.add_argument("output", type=Path)
    play.add_argument("--seed", type=int, required=True)
    play.add_argument("--pairs", type=int, default=3)
    play.add_argument("--mirror-opening", action="store_true", help="Give both sides identical units on mirrored cells and terrain")
    play.add_argument("--opponent", type=Path, help="Checkpoint for the opposite side (default: unit trees)")
    play.add_argument("--discard-replays", action="store_true", help="Keep evaluation results and discard raw replay files")
    args = cli.parse_args(argv)
    device = args.device or ("cuda" if args.mode == "play" and torch.cuda.is_available() else "cpu")
    policy = Policy(args.checkpoint, device)
    if args.mode == "predict":
        recorded(policy, args.episode, args.revision)
    elif args.mode == "evaluate":
        evaluate(policy, args.cache)
    else:
        opponent = None
        if args.opponent is not None:
            opponent = policy if args.opponent.resolve() == args.checkpoint.resolve() else Policy(args.opponent, device)
        batch_metrics = {}
        total = 2 * args.pairs
        def progress(done):
            report("evaluating", workDone=done, workTotal=total)
        if report:
            progress(0)
        matches = play_pairs(policy, args.player, args.output, args.seed, args.pairs, opponent,
                             mirror_opening=args.mirror_opening, on_progress=progress if report else None,
                             batch_metrics=batch_metrics,
                             before_verify=(lambda: report("evaluation-verifying")) if report else None)
        stats = match_statistics(matches)
        stats.update(batch_metrics)
        atomic_json(args.output / "evaluation.json", dict(stats, seed=args.seed, pairs=args.pairs,
                    modelSha256=policy.sha, opponentSha256=opponent.sha if opponent else None,
                    mirrorOpening=args.mirror_opening))
        if args.discard_replays:
            from replay import discard_match_replays
            discard_match_replays(args.output)
        print("Evaluation", orjson.dumps(stats).decode(), flush=True)
        if report:
            report("evaluation-saved", **stats)
    return "finished"


if __name__ == "__main__":
    main()
