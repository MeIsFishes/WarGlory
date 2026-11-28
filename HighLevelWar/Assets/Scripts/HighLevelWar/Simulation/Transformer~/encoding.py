"""Footprint-local point policy inputs shared by live games and recorded decisions."""

import hashlib
from pathlib import Path

import numpy as np


CELL_LAYOUT = "board-selection-local5-releases-v1"
HISTORY_LENGTH = 10
RADIUS = 5
FEATURES = 40
TOKEN_FIELDS = 9
CACHE_SCHEMA = 9
LEGACY_ENCODER_SHA256 = "6181d226aef398740c4a1be8c8c31b5bac0583eeb7975e07d1410b81a127a02d"
PRE_DEFER_ENCODER_SHA256 = "90a574f8bf3e12c696278dbc08140419791cc74e47f5fa90814b27cbc5388353"
CELL_V1_ENCODER_SHA256 = "a6923c3eb8d3f511b6ba37ca21273475c7c6a5f9cb7d115ac1f8bc3810f07172"
WINDOW_ENCODERS = {
    "d323f7572df9df7a0c57116ee63fb33d5ff197fd52d375221f9ccaa143f46458",
    "2ceb12211b54a03e273de9cd8bc1cc1f51c532e7ce140aa02196e772718e93ff",
}
ROOT_ROW, ATTACK_ROWS, UNIT_LAYOUT, FOOTPRINT = 1, 2, 4, 8
UNIT_ACTED_FEATURE = 13
KINDS = ("EndTurn", "Wait", "Attack", "Heal", "Scatter", "Skill")
ATTACK_STATS = ("Minimum", "Maximum", "Strikes", "MinRange", "MaxRange")


def encoder_sha256():
    return hashlib.sha256(Path(__file__).read_bytes()).hexdigest()


def compatible_encoder(signature):
    # Both encoders produce identical board, local, history and command tensors.
    return signature in {
        "41c9cf52dfa0462a04d6bbe63ff781db9038b3340aa9869ba53d78b81d681553",
        "cbeb2eed3a93a7db61f283b76fd9cc04257be926611492b3e49c4c2a56791f5d",
    } or signature == encoder_sha256()


def vocabulary(catalog, *, legacy=False, history=True):
    names = ["<pad>", "<global>" if legacy else "<cell>"]
    names.extend(sorted({"unit/" + u["id"] for u in catalog}))
    names.extend(sorted({"attack/" + a["id"] for u in catalog for a in u["attacks"]}))
    names.extend(sorted({"skill/" + a["id"] for u in catalog for a in u["skills"]}))
    if history:
        abilities = [name for name in names if name.startswith(("attack/", "skill/"))]
        names.extend(["<end-turn>", "release/none", *("release/" + name for name in abilities)])
        for prefix, family, key in (
            ("cast/", "skills", "mode"),
            ("type/", "skills", "type"),
            ("damage/", "attacks", "damageType"),
        ):
            names.extend(sorted({prefix + a[key] for u in catalog for a in u[family] if a.get(key)}))
    return {name: i for i, name in enumerate(names)}


def relative(owner, player):
    return 0 if owner < 0 else (1 if owner == player else -1)


def model_decision(kind, unit, landing, cell, mode, target):
    return dict(
        unit=unit,
        landing=None if kind == "EndTurn" else landing,
        release=dict(kind=kind, mode=mode, target=target, cell=cell if kind == "Skill" else None),
    )


def unit_release(before, action, skills=None):
    """Snapshot the caster, target and effective attack before the command takes effect."""
    kind, unit = action["kind"], action["unit"]
    if kind in ("EndTurn", "Defer"):
        return None
    units = {u["id"]: u for u in before["units"]}
    caster = units[unit]
    target = units.get(action["target"]) if kind in ("Skill", "Heal", "Attack") else None
    cell, aim = action["cell"], action["cell"]
    mode = action["skill"] or action["attack"]
    attack_id = mode
    if kind == "Skill":
        cell = caster["cell"]
        attack_id = (skills or {}).get((caster["type"], mode), {}).get("AttackId")
    elif kind in ("Attack", "Heal"):
        aim = target["cell"]
    elif kind == "Scatter":
        aim = action["target"]
    attack = next((a for a in caster["attacks"] if a["id"] == attack_id), None)
    return dict(
        player=before["player"],
        unit=unit,
        unitType=caster["type"],
        kind=kind,
        mode=mode,
        cell=cell,
        aim=aim,
        target=target["id"] if target else -1,
        targetType=target["type"] if target else None,
        targetSide=target["side"] if target else -1,
        targetCell=target["cell"] if target else aim,
        attack=[attack[k] for k in ATTACK_STATS] if attack else None,
    )


class Episode:
    def __init__(self, initial, vocab):
        self.initial, self.vocab = initial, vocab
        self.width = initial.get("width", initial.get("size"))
        self.height = initial.get("height", initial.get("size"))
        if min(self.width, self.height) < 1 or initial["fog"] or initial["roleIds"] != [None, None]:
            raise ValueError("Expected a fully visible point scenario")
        if vocab != vocabulary(initial["catalog"]):
            raise ValueError("Unit or ability vocabulary differs from training")
        self.catalog = {u["id"]: u for u in initial["catalog"]}
        self.attacks = {(u["id"], a["id"]): a for u in initial["catalog"] for a in u["attacks"]}
        self.skills = {(u["id"], a["id"]): a for u in initial["catalog"] for a in u["skills"]}
        self.cast_features = {}
        for key, definition in self.skills.items():
            if "cast" in definition:
                c = definition["cast"]
                self.cast_features[key] = (
                    (c["targetType"] + 1) / 4,
                    c["minRange"] / 8,
                    c["range"] / 8,
                    c["radius"] / RADIUS,
                    c["count"] / 8,
                    c["relocation"] / 8,
                    c["ownerOnly"],
                    c["woundedOnly"],
                )
        self.units, self.fragments, self.windows = {}, {}, {}
        self.occupants = [set() for _ in range(self.width * self.height)]
        self.device_tokens, self.window_cells_cache = {}, {}
        self.revision = self.last_units = None
        self.releases, self.release_count, self.history_epoch = (), 0, 0
        self.last_history_snapshot = None
        self.cooling = set()
        self.board_membership_dirty = True
        self.own_turns = ()
        # Immutable terrain tokens, shared by every window and player.
        self.terrain = np.zeros((len(self.occupants), FEATURES), np.float16)
        self.terrain[:, 2] = 1
        for row in initial["terrain"]:
            cell = row["cell"]
            self.terrain[cell, 2] = 0
            self.terrain[cell, {"Forest": 3, "Mountain": 4}[row["kind"]]] = 1
        center = initial["center"]
        self.terrain[center, 5] = 1
        cx, cy = self.xy(center)
        self.pivot = cx, cy
        self.board_tiles = np.zeros((len(self.terrain), 4), np.int32)
        grid = np.arange(len(self.terrain))
        self.board_tiles[:, 0], self.board_tiles[:, 1] = vocab["<cell>"], -1
        self.board_tiles[:, 2], self.board_tiles[:, 3] = grid % self.width - cx, grid // self.width - cy
        r = initial["zoneSize"] // 2
        for y in range(max(0, cy - r), min(self.height, cy + r + 1)):
            self.terrain[y * self.width + max(0, cx - r) : y * self.width + min(self.width, cx + r + 1), 6] = 1
        self.board_rows, self.board_data = self.board_tiles, self.terrain
        self.board_index, self.board_dirty = {}, set()
        if "observation" in initial:
            self.observe(initial["observation"])

    def xy(self, cell):
        return cell % self.width, cell // self.width

    def bounds(self, unit, radius=0):
        x, y = self.xy(unit["cell"])
        definition = self.catalog[unit["type"]]
        return (
            max(0, x - radius),
            min(self.width, x + definition.get("FootprintWidth", 1) + radius),
            max(0, y - definition.get("FootprintHeight", 1) + 1 - radius),
            min(self.height, y + 1 + radius),
        )

    def footprint(self, unit):
        left, right, top, bottom = self.bounds(unit)
        return (y * self.width + x for y in range(top, bottom) for x in range(left, right))

    def fragment(self, u):
        """Encode a changed entity once in board space, independent of the reading unit."""
        name = u["type"]
        rows = np.zeros((1 + len(u["attacks"]) + len(u["Skills"]), TOKEN_FIELDS), np.int32)
        f = np.zeros((len(rows), FEATURES), np.float16)
        rows[0, 0] = self.vocab["unit/" + name]
        turn = self.own_turns[u["side"]] if u["side"] >= 0 else 0
        self.write_root(u, f[0], turn)
        modes = {}
        for i, a in enumerate(u["attacks"], 1):
            key = a["id"]
            definition = self.attacks[name, key]
            rows[i, 0] = self.vocab["attack/" + key]
            f[i, 3:12] = (
                a["Minimum"] / 32,
                a["Maximum"] / 32,
                a["Strikes"] / 4,
                a["MinRange"] / 8,
                a["MaxRange"] / 8,
                definition["ReloadTurns"] / 5,
                definition["Scatter"],
                definition["Indirect"],
                definition["SkillOnly"],
            )
            modes["attack", key] = i
        for i, a in enumerate(u["Skills"], 1 + len(u["attacks"])):
            key = a["Id"]
            definition = self.skills[name, key]
            rows[i, 0] = self.vocab["skill/" + key]
            f[i, 3:7] = (
                definition["IsPassive"],
                definition["Cooldown"] / 5,
                definition["SpCost"] / 10,
                max(0, a["ReadyOwnTurn"] - turn) / 5,
            )
            if (name, key) in self.cast_features:
                f[i, 32:40] = self.cast_features[name, key]
            modes["skill", key] = i
        return rows, f, modes

    def write_root(self, u, row, turn):
        name = u["type"]
        row[3:26] = (
            self.initial["prices"][name] / self.initial["budget"],
            u["hp"] / max(1, u["maxHp"]),
            u["hp"] / 64,
            u["maxHp"] / 64,
            u["shield"] / 32,
            u["maxShield"] / 32,
            u["armor"] / 16,
            u["sp"] / max(1, u["maxSp"]),
            u["move"] / 8,
            u["remainingMove"] / 8,
            u["acted"],
            u["moved"],
            u["Healed"],
            max(0, u["NextAttackTurn"] - turn) / 5,
            u["MovementSpent"] / 8,
            u["TemporaryArmor"] / 16,
            u["TemporaryMove"] / 8,
            u["TemporaryShield"] / 32,
            u["FacingLeft"],
            u["UsedFirstAttackModes"] / 8,
            len(u["Buffs"]) / 8,
            u["FormationShieldRemaining"] / 32,
            u["GrantedShieldRemaining"] / 32,
        )

    def observe_history(self, obs):
        count = obs.get("releaseCount")
        if "newReleases" in obs:
            arrivals = obs["newReleases"]
            if not isinstance(count, int) or count < self.release_count or len(arrivals) != min(count-self.release_count, HISTORY_LENGTH):
                raise ValueError("Release events do not follow the installed sequence")
            if arrivals:
                self.releases = (self.releases + tuple(arrivals))[-HISTORY_LENGTH:]
            self.release_count = count
        elif "recentReleases" in obs:
            # Recorded snapshots always carry the causal sequence from decision_steps.
            # A caller supplying only a raw history snapshot explicitly replaces it.
            history = obs["recentReleases"]
            if len(history) > HISTORY_LENGTH or count is not None and len(history) != min(count, HISTORY_LENGTH):
                raise ValueError("Invalid release history length")
            if count is None:
                if history is self.last_history_snapshot:
                    return
                self.history_epoch += 1
                count = len(history)
            elif count < self.release_count:
                self.history_epoch += 1
            self.releases, self.release_count = tuple(history), count
            self.last_history_snapshot = history
        elif "changedUnits" not in obs and self.releases:
            self.releases, self.release_count = (), 0
            self.last_history_snapshot = None
            self.history_epoch += 1

    def install_unit(self, u, mask, skill_ids):
        key, side = u["id"], u["side"]
        old = self.units.get(key)
        if old is None:
            mask |= UNIT_LAYOUT
            self.board_membership_dirty = True
        if mask & (UNIT_LAYOUT | FOOTPRINT):
            if old is not None:
                for cell in self.footprint(old):
                    self.occupants[cell].discard(key)
            for cell in self.footprint(u):
                self.occupants[cell].add(key)
        self.units[key] = u
        turn = self.own_turns[side] if side >= 0 else 0
        offsets = set()
        if mask & (UNIT_LAYOUT | ATTACK_ROWS):
            previous = self.fragments.get(key)
            fragment = self.fragments[key] = self.fragment(u)
            if mask & UNIT_LAYOUT or previous is None or len(previous[0]) != len(fragment[0]):
                offsets = None  # The entire fragment occupies new or reassigned slots.
            else:
                offsets.update(range(1, 1 + len(u["attacks"])))
        else:
            fragment = self.fragments[key]
            if mask & ROOT_ROW:
                self.write_root(u, fragment[1][0], turn)
        if offsets is not None:
            if mask & ROOT_ROW:
                offsets.add(0)
            for skill in skill_ids:
                row = fragment[2]["skill", skill]
                owned = u["Skills"][row - 1 - len(u["attacks"])]
                fragment[1][row, 6] = max(0, owned["ReadyOwnTurn"] - turn) / 5
                offsets.add(row)
        if offsets is None or 0 in offsets:
            self.board_dirty.add(key)
        if side >= 0 and (u["NextAttackTurn"] > turn or any(a["ReadyOwnTurn"] > turn for a in u["Skills"])):
            self.cooling.add(key)
        else:
            self.cooling.discard(key)
        for store in self.device_tokens.values():
            store.invalidate(key, offsets)

    def observe(self, obs):
        revision = obs.get("revision")
        delta = "changedUnits" in obs
        if delta and self.revision == revision:
            if obs.get("releaseCount", self.release_count) != self.release_count:
                raise ValueError("Repeated board revision has a different release sequence")
            return
        if delta and self.revision != obs["baseRevision"]:
            raise ValueError("Unit delta does not follow the installed board revision")
        self.observe_history(obs)
        turns = tuple(obs.get("ownTurns", (0, 0)))
        previous_turns, self.own_turns = self.own_turns, turns
        edits = {}
        if delta:
            changed, removed = obs["changedUnits"], obs["removedUnits"]
            marks = obs.get("tokenChanges")
            if marks is None:
                edits = {u["id"]: (u, UNIT_LAYOUT, set()) for u in changed}
            else:
                for u, mark in zip(changed, marks, strict=True):
                    if u["id"] != mark["id"]:
                        raise ValueError("Unit event and snapshot IDs differ")
                    edits[u["id"]] = (u, mark["mask"], set(mark["skills"] or ()))
            self.last_units = None
        else:
            units = obs["units"]
            if units is self.last_units and turns == previous_turns and revision == self.revision:
                self.revision = revision
                return
            self.last_units = units
            edits = {u["id"]: (u, UNIT_LAYOUT, set()) for u in units}
            removed = self.units.keys() - edits.keys()
        for key in removed:
            old = self.units.pop(key, None)
            if old is None:
                continue  # A summon can appear and die between two model requests.
            for cell in self.footprint(old):
                self.occupants[cell].discard(key)
            del self.fragments[key]
            self.board_dirty.discard(key)
            self.cooling.discard(key)
            self.board_membership_dirty = True
            for store in self.device_tokens.values():
                store.invalidate(key, None)
        if delta and previous_turns and turns != previous_turns:
            # Tick only registered timers on the side whose turn counter advanced.
            for key in self.cooling:
                u, mask, skills = edits.get(key, (self.units[key], 0, set()))
                side = u["side"]
                if mask & UNIT_LAYOUT or side < 0 or turns[side] == previous_turns[side]:
                    continue
                start = min(turns[side], previous_turns[side])
                if u["NextAttackTurn"] > start:
                    mask |= ROOT_ROW
                skills.update(a["Id"] for a in u["Skills"] if a["ReadyOwnTurn"] > start)
                edits[key] = u, mask, skills
        for u, mask, skills in edits.values():
            self.install_unit(u, mask, skills)
        self.revision = revision

    def window_cells(self, actor):
        bounds = self.bounds(actor, RADIUS)
        if bounds not in self.window_cells_cache:
            left, right, top, bottom = bounds
            cells = [j * self.width + i for j in range(top, bottom) for i in range(left, right)]
            self.window_cells_cache[bounds] = cells, {c: i for i, c in enumerate(cells)}
        return self.window_cells_cache[bounds]

    def window(self, actor):
        key = (actor["cell"], self.bounds(actor, RADIUS))
        if key not in self.windows:
            cells, tiles = self.window_cells(actor)
            x, y = self.xy(actor["cell"])
            rows = np.zeros((len(cells), TOKEN_FIELDS), np.int32)
            rows[:, 0], rows[:, 1] = self.vocab["<cell>"], -1
            rows[:, 2] = [c % self.width - x for c in cells]
            rows[:, 3] = [c // self.width - y for c in cells]
            self.windows[key] = cells, tiles, rows, self.terrain[cells]
        return self.windows[key]

    def view(self, actor, releases):
        cells, tiles, terrain_rows, terrain_features = self.window(actor)
        x, y = self.xy(actor["cell"])
        player = actor["side"]
        visible = sorted(set().union(*(self.occupants[c] for c in cells)))
        rows, features = [terrain_rows], [terrain_features]
        index, modes, count = {}, {}, len(cells)
        for key in visible:
            u = self.units[key]
            raw, data, offsets = self.fragments[key]
            unit_rows, unit_data = raw.copy(), data.copy()
            ax, ay = self.xy(u["cell"])
            unit_rows[:, 2:4] = (ax - x, ay - y)
            unit_rows[:, 1] = count
            unit_rows[0, 1] = tiles.get(u["cell"], -1)
            unit_data[:, 0] = relative(u["side"], player)
            index[key] = count
            for mode, offset in offsets.items():
                modes[(key, *mode)] = count + offset
            rows.append(unit_rows)
            features.append(unit_data)
            count += len(raw)
        if releases:
            history_rows, h = self.release_rows(releases, index, x, y, player, actor["id"])
            rows.append(history_rows)
            features.append(h)
        return np.concatenate(rows), np.concatenate(features), index, modes, tiles

    def release_rows(self, releases, index, x, y, player, observer):
        """Encode release events in the supplied coordinate system and player perspective."""
        history_rows = np.zeros((len(releases), TOKEN_FIELDS), np.int32)
        h = np.zeros((len(releases), FEATURES), np.float16)
        for i, r in enumerate(releases):
            kind, source, mode = r["kind"], r["unitType"], r["mode"]
            family = "skill/" if kind == "Skill" else "attack/"
            key = "release/none" if kind == "Wait" else "release/" + family + mode
            hx, hy = self.xy(r["cell"])
            tx, ty = self.xy(r["aim"])
            ox, oy = self.xy(r["targetCell"])
            row = history_rows[i]
            row[:6] = (
                self.vocab[key],
                index.get(r["unit"], -1),
                hx - x,
                hy - y,
                self.vocab["unit/" + source],
                self.vocab["unit/" + r["targetType"]] if r["targetType"] else 0,
            )
            h[i, :11] = (
                relative(r["player"], player),
                (HISTORY_LENGTH - len(releases) + 1 + i) / HISTORY_LENGTH,
                r["unit"] == observer,
                r["target"] == observer,
                relative(r["targetSide"], player),
                (tx - x) / RADIUS,
                (ty - y) / RADIUS,
                (ox - x) / RADIUS,
                (oy - y) / RADIUS,
                r["target"] >= 0,
                r["unit"] == r["target"],
            )
            h[i, 11 + KINDS.index(kind) - 1] = 1
            if r["attack"] is not None:
                lo, hi, strikes, minimum, maximum = r["attack"]
                h[i, 16:21] = (lo / 32, hi / 32, strikes / 4, minimum / 8, maximum / 8)
            attack = mode
            if kind == "Skill":
                definition = self.skills[source, mode]
                if (source, mode) in self.cast_features:
                    h[i, 32:40] = self.cast_features[source, mode]
                row[6] = self.vocab.get("type/" + str(definition.get("type")), 0)
                row[7] = self.vocab.get("cast/" + str(definition.get("mode")), 0)
                attack = definition.get("AttackId")
                h[i, 21:25] = (
                    definition["Cooldown"] / 5,
                    definition["SpCost"] / 10,
                    definition["IsPassive"],
                    definition.get("UsesAttackAction", False),
                )
            definition = self.attacks.get((source, attack))
            if definition:
                row[8] = self.vocab["attack/" + attack]
                if kind != "Skill":
                    row[6] = self.vocab.get("damage/" + str(definition.get("damageType")), 0)
                h[i, 25:30] = (
                    definition["ReloadTurns"] / 5,
                    definition["Scatter"],
                    definition["Indirect"],
                    definition["SkillOnly"],
                    definition.get("ScatterCount", 0) / 8,
                )
            # Stable identities disambiguate two releases by/of the same unit type.
            h[i, 30:32] = (np.log1p(r["unit"]) / 8, np.log1p(max(0, r["target"])) / 8)
        return history_rows, h

    def selection(self, obs, legal):
        """One board shared by all candidate queries. The four fields cannot contain ability or history IDs."""
        self.observe(obs)
        start = len(self.board_tiles)
        if self.board_membership_dirty:
            self.board_membership_dirty = False
            self.board_index = {key: row for row, key in enumerate(sorted(self.units), start)}
            self.board_rows = np.empty((start + len(self.units), 4), np.int32)
            self.board_data = np.empty((len(self.board_rows), FEATURES), np.float16)
            self.board_rows[:start], self.board_data[:start] = self.board_tiles, self.terrain
            self.board_dirty = set(self.units)
        for key in self.board_dirty:
            u, row = self.units[key], self.board_index[key]
            root, data, _ = self.fragments[key]
            x, y = self.xy(u["cell"])
            self.board_rows[row] = root[0, 0], u["cell"], x - self.pivot[0], y - self.pivot[1]
            self.board_data[row] = data[0]
            self.board_data[row, 0] = relative(u["side"], 0)
        self.board_dirty.clear()
        # A replay batch can retain this observation after the next cache edit.
        tokens, features = self.board_rows.copy(), self.board_data.copy()
        if obs["player"] == 1:
            features[start:, 0] *= -1
        actors, unit_ids = self.selection_actors(self.board_index, obs["player"], legal)
        return dict(board=tokens, board_features=features, actors=actors), unit_ids

    def selection_actors(self, index, player, legal):
        available = {move["unit"] for move in legal["moves"]}
        available.update(skill["unit"] for skill in legal["skills"])
        unit_ids, actors = [0], [(-1, legal["endTurn"])]
        for key, row in index.items():
            u = self.units[key]
            if u["side"] == player:
                unit_ids.append(key)
                actors.append((row, key in available))
        return np.asarray(actors, np.int32), unit_ids

    def local_options(self, obs, legal, unit, slot, action=None, *, references=None):
        history = obs.get("recentReleases", self.releases)
        if len(history) > HISTORY_LENGTH:
            raise ValueError("Too many unit releases")
        if unit == 0:
            tokens = np.zeros((1, TOKEN_FIELDS), np.int32)
            tokens[0, :2] = self.vocab["<end-turn>"], -1
            features = np.zeros((1, FEATURES), np.float16)
            query = 0
        else:
            actor = self.units[unit]
            if references is None:
                tokens, features, units, modes, tiles = self.view(actor, history)
            else:
                units, modes, tiles = references
                tokens = features = None
            query = units[unit]
        choices, geometry, commands, landings = [], [], [], {}

        def option(kind, cell, mode, target):
            if kind == "EndTurn":
                landing, ability, obj, square, geo = 0, -1, -1, -1, (0,) * 8
            else:
                origin = actor["cell"]
                landing = origin if kind == "Skill" else cell
                ability = modes.get((unit, "skill" if kind == "Skill" else "attack", mode), -1)
                obj = units.get(target, -1) if kind in ("Attack", "Heal", "Skill") else -1
                square = tiles.get(landing, -1)
                aim = (
                    cell
                    if kind == "Skill"
                    else target
                    if kind == "Scatter"
                    else self.units[target]["cell"]
                    if obj >= 0
                    else landing
                )
                x, y = self.xy(origin)
                lx, ly = self.xy(landing)
                tx, ty = self.xy(aim)
                geo = (
                    (lx - x) / RADIUS,
                    (ly - y) / RADIUS,
                    (tx - x) / RADIUS,
                    (ty - y) / RADIUS,
                    (tx - lx) / RADIUS,
                    (ty - ly) / RADIUS,
                    square >= 0,
                    obj >= 0,
                )
            group = landings.setdefault(landing, len(landings))
            choices.append((slot, group, KINDS.index(kind), ability, obj, square))
            geometry.append(geo)
            commands.append((kind, unit, cell, mode, target, landing))

        if unit == 0 and legal["endTurn"]:
            option("EndTurn", 0, None, 0)
        for m in legal["moves"]:
            if m["unit"] != unit:
                continue
            option("Wait", m["cell"], None, 0)
            for a in m["attacks"]:
                for target in a["targets"]:
                    option(a["kind"], m["cell"], a["id"], target)
        for a in legal["skills"]:
            if a["unit"] == unit:
                option("Skill", a["cell"], a["id"], a["target"])
        if not choices:
            raise ValueError("No legal release")
        label = 0
        if action is not None:
            identity = (
                action["kind"],
                action["unit"],
                action["cell"],
                action["skill"] or action["attack"],
                action["target"],
            )
            label = next(i for i, c in enumerate(commands) if c[:5] == identity)
        return dict(
            tokens=tokens,
            features=features,
            query=query,
            choices=np.asarray(choices, np.int32),
            geometry=np.asarray(geometry, np.float16),
            label=label,
            value=0.0,
        ), commands

    def encode(self, obs, legal, action):
        """Teacher forcing and PPO replay use the same two stages as a sampled command."""
        board, ids = self.selection(obs, legal)
        unit = action["unit"]
        slot = ids.index(unit)
        if not board["actors"][slot, 1]:
            raise ValueError("Recorded unit is outside the selection mask")
        local, commands = self.local_options(obs, legal, unit, slot, action)
        return {**board, **local}, commands
