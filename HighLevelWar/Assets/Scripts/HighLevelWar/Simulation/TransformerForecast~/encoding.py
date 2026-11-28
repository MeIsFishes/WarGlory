"""Footprint-local point policy inputs shared by live games and recorded decisions."""

import hashlib
from pathlib import Path

import numpy as np


CELL_LAYOUT = "board-selection-local5-forecasts-v1"
RADIUS = 5
FEATURES = 40
TOKEN_FIELDS = 4
FORECAST_FIELDS = 8
ATTACKS_RECEIVED_FEATURE = 26
CACHE_SCHEMA = 12
UNIT_ACTED_FEATURE = 13
KINDS = ("EndTurn", "Wait", "Attack", "Heal", "Scatter", "Skill")


def encoder_sha256():
    return hashlib.sha256(Path(__file__).read_text(encoding="utf8").encode("utf8")).hexdigest()


def compatible_encoder(signature):
    # These checkpoints have compatible parameter shapes. Prepared samples use CACHE_SCHEMA.
    return signature in {
        "1cf2471d1ef141db493004ed9609ad390159408388903b5f71eba6b30d4f96fd",
        "15d5a2278b0f98cec6fc78cc70c400cccb34105bd151797ce95e71536a2b15b7",
        "c8f1edcd07fd2dbd3c054aee197691811c871b4c8a0602342dbb45c92d44bc20",
        "e2cbf76774ca75442efae9a1ca1dd1cdfc376c7bb2629898446a360090ff9c94",
    } or signature == encoder_sha256()


def vocabulary(catalog):
    names = ["<pad>", "<cell>"]
    names.extend(sorted({"unit/" + u["id"] for u in catalog}))
    names.extend(sorted({"attack/" + a["id"] for u in catalog for a in u["attacks"]}))
    names.extend(sorted({"skill/" + a["id"] for u in catalog for a in u["skills"]}))
    names.append("<end-turn>")
    return {name: i for i, name in enumerate(names)}


def relative(owner, player):
    return 0 if owner < 0 else (1 if owner == player else -1)


def model_decision(kind, unit, landing, cell, mode, target_or_source):
    if kind == "Skill":
        release = dict(kind=kind, mode=mode, cell=cell)
        if target_or_source is not None:
            release["source"] = target_or_source
    else:
        release = dict(kind=kind, mode=mode, target=target_or_source, cell=None)
    return dict(unit=unit, landing=None if kind == "EndTurn" else landing, release=release)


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
        self.request_skill_points = None
        self.skill_view = None
        self.occupants = [set() for _ in range(self.width * self.height)]
        self.terrain_projections, self.window_cells_cache = {}, {}
        self.revision = self.last_units = None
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
        row[ATTACKS_RECEIVED_FEATURE] = u["attacksReceivedThisTurn"] / 8

    def install_unit(self, unit):
        key = unit["id"]
        old = self.units.get(key)
        if old is None:
            self.board_membership_dirty = True
        if old is None or old["cell"] != unit["cell"] or old["type"] != unit["type"]:
            if old is not None:
                for cell in self.footprint(old):
                    self.occupants[cell].discard(key)
            for cell in self.footprint(unit):
                self.occupants[cell].add(key)
        self.units[key] = unit
        self.fragments[key] = self.fragment(unit)
        self.board_dirty.add(key)
        side = unit["side"]
        if side >= 0 and (unit["NextAttackTurn"] > self.own_turns[side] or
                          any(a["ReadyOwnTurn"] > self.own_turns[side] for a in unit["Skills"])):
            self.cooling.add(key)
        else:
            self.cooling.discard(key)

    def observe(self, obs):
        revision = obs.get("revision")
        delta = "changedUnits" in obs
        if delta and self.revision == revision:
            return
        if delta and self.revision != obs["baseRevision"]:
            raise ValueError("Unit delta does not follow the installed board revision")
        turns = tuple(obs.get("ownTurns", (0, 0)))
        previous_turns, self.own_turns = self.own_turns, turns
        if delta:
            edits = {u["id"]: u for u in obs["changedUnits"]}
            removed = obs["removedUnits"]
            self.last_units = None
        else:
            units = obs["units"]
            if units is self.last_units and turns == previous_turns and revision == self.revision:
                return
            self.last_units = units
            edits = {u["id"]: u for u in units}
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
        if delta and previous_turns and turns != previous_turns:
            for key in self.cooling:
                unit = self.units[key]
                side = unit["side"]
                if turns[side] != previous_turns[side]:
                    edits.setdefault(key, unit)
        for unit in edits.values():
            self.install_unit(unit)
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

    def local_units(self, actor, cells, legal):
        unit = actor["id"]
        visible = set().union(*(self.occupants[cell] for cell in cells))
        targets = {f["target"] for move in legal["moves"] if move["unit"] == unit
                   for attack in move["attacks"] for f in attack["forecasts"]}
        # An action can reach beyond the terrain window. Include its actual targets' roots.
        for key in sorted(visible):
            yield key, len(self.fragments[key][0])
        for key in sorted(targets - visible):
            yield key, 1

    def view(self, actor, legal):
        cells, tiles, terrain_rows, terrain_features = self.window(actor)
        x, y = self.xy(actor["cell"])
        player = actor["side"]
        rows, features = [terrain_rows], [terrain_features]
        index, modes, count = {}, {}, len(cells)
        for key, size in self.local_units(actor, cells, legal):
            u = self.units[key]
            raw, data, offsets = self.fragments[key]
            unit_rows, unit_data = raw[:size].copy(), data[:size].copy()
            ax, ay = self.xy(u["cell"])
            unit_rows[:, 2:4] = (ax - x, ay - y)
            unit_rows[:, 1] = count
            unit_rows[0, 1] = tiles.get(u["cell"], -1)
            unit_data[:, 0] = relative(u["side"], player)
            index[key] = count
            for mode, offset in offsets.items():
                if offset < size:
                    modes[(key, *mode)] = count + offset
            rows.append(unit_rows)
            features.append(unit_data)
            count += size
        return np.concatenate(rows), np.concatenate(features), index, modes, tiles

    def selection(self, obs, legal, *, units_only=False):
        """One board shared by all candidate queries. Only terrain and unit roots are present."""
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
        first = start if units_only else 0
        tokens = self.board_rows[first:] if units_only else self.board_rows.copy()
        features = self.board_data[first:].copy()
        if obs["player"] == 1:
            features[start - first:, 0] *= -1
        actors, unit_ids = self.selection_actors(self.board_index, obs["player"], legal)
        return dict(board=tokens, board_features=features, actors=actors), unit_ids

    def selection_actors(self, index, player, legal):
        if "actors" in legal:
            available = set(legal["actors"])
        else:
            # Older players and replays supply only the legal moves and casts.
            available = {move["unit"] for move in legal["moves"]}
            available.update(skill["unit"] for skill in legal["skills"])
        unit_ids, actors = [0], [(-1, legal["endTurn"])]
        for key, row in index.items():
            u = self.units[key]
            if u["side"] == player:
                unit_ids.append(key)
                actors.append((row, key in available))
        return np.asarray(actors, np.int32), unit_ids

    def skill_source(self, actor, mode, entry):
        if entry.get("followup") or "destinations" in entry:
            return entry["cell"]
        if "source" in entry or "target" not in entry:
            return entry.get("source")
        # Schema 10 identified the unit being relocated instead of its starting cell.
        definition = self.skills.get((actor["type"], mode), {})
        if definition.get("cast", {}).get("relocation", 0):
            return self.units[entry["target"]]["cell"]
        return None

    def recorded_destinations(self, legal, unit, mode, source):
        points = []
        for entry in legal["skills"]:
            if entry["unit"] != unit or entry["id"] != mode:
                continue
            if self.skill_source(self.units[unit], mode, entry) == source:
                if "destinations" in entry:
                    return entry["destinations"]
                if not entry.get("followup"):
                    points.append(entry["cell"])
        if not points:
            raise ValueError("Missing destinations for the selected first skill point")
        return points

    def destination_options(self, revision, unit, mode, source, points):
        # Both clicks use the same local observation, token rows and caster. Only candidate geometry changes.
        cached_revision, caster, first, tiles, modes = self.skill_view
        if (revision, unit) != (cached_revision, caster) or not points:
            raise ValueError("Missing or stale skill destination request")
        x, y = self.xy(self.units[unit]["cell"])
        sx, sy = self.xy(source)
        origin = tiles.get(source, -1)
        skill = modes[unit, "skill", mode]
        choices, geometry = [], []
        for point in points:
            dx, dy = self.xy(point)
            aim = tiles.get(point, -1)
            choices.append((first["choices"][0, 0], 0, KINDS.index("Skill"), skill, aim, origin))
            geometry.append(((sx-x)/RADIUS, (sy-y)/RADIUS, (dx-x)/RADIUS, (dy-y)/RADIUS,
                             (dx-sx)/RADIUS, (dy-sy)/RADIUS, origin >= 0, aim >= 0))
        return dict(tokens=first["tokens"], features=first["features"], query=first["query"],
                    choices=np.asarray(choices, np.int32), geometry=np.asarray(geometry, np.float16),
                    effects=first["effects"][:0], effect_features=first["effect_features"][:0])

    def local_options(self, obs, legal, unit, slot, action=None):
        if unit == 0:
            tokens = np.zeros((1, TOKEN_FIELDS), np.int32)
            tokens[0, :2] = self.vocab["<end-turn>"], -1
            features = np.zeros((1, FEATURES), np.float16)
            query = 0
        else:
            actor = self.units[unit]
            tokens, features, units, modes, tiles = self.view(actor, legal)
            query = units[unit]
        choices, geometry, commands, landings = [], [], [], {}

        effects, effect_features = [], []

        def add_forecast(choice, attack, forecast):
            effects.append((choice, modes[unit, "attack", attack], units[forecast["target"]]))
            effect_features.append((
                forecast["hpMin"] / 32, forecast["hpMax"] / 32,
                forecast["shieldMin"] / 32, forecast["shieldMax"] / 32,
                forecast["roll"], forecast["expected"] / 32, forecast["healing"], forecast["chance"],
            ))

        def option(kind, cell, mode, target=None, *, source=None):
            if kind == "EndTurn":
                landing, ability, obj, square, geo = 0, -1, -1, -1, (0,) * 8
            else:
                origin = actor["cell"]
                landing = origin if kind == "Skill" else cell
                ability = modes.get((unit, "skill" if kind == "Skill" else "attack", mode), -1)
                if kind == "Skill":
                    obj = tiles.get(cell if source is None else source, -1)
                else:
                    obj = units.get(target, -1) if kind in ("Attack", "Heal") else -1
                square = tiles.get(landing, -1)
                aim = (
                    cell
                    if kind == "Skill"
                    else target
                    if kind == "Scatter"
                    else self.units[target]["cell"]
                    if kind in ("Attack", "Heal")
                    else landing
                )
                x, y = self.xy(origin)
                lx, ly = self.xy(landing if source is None else source)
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
            commands.append((kind, unit, cell, mode, source if kind == "Skill" else target, landing))

        if unit == 0 and legal["endTurn"]:
            option("EndTurn", 0, None, 0)
        for m in legal["moves"]:
            if m["unit"] != unit:
                continue
            option("Wait", m["cell"], None, 0)
            for a in m["attacks"]:
                option_by_aim = {}
                for target in a["targets"]:
                    option_by_aim[target] = len(choices)
                    option(a["kind"], m["cell"], a["id"], target)
                for forecast in a["forecasts"]:
                    add_forecast(option_by_aim[forecast["aim"]], a["id"], forecast)
        first_points = set()
        for a in legal["skills"]:
            if a["unit"] == unit:
                source = self.skill_source(actor, a["id"], a)
                if source is None:
                    option("Skill", a["cell"], a["id"])
                elif (a["id"], source) not in first_points:
                    first_points.add((a["id"], source))
                    option("Skill", source, a["id"], source=source)
        if not choices:
            raise ValueError("No legal release")
        label = 0
        if action is not None:
            source = self.skill_source(actor, action["skill"], action) if action["kind"] == "Skill" else None
            identity = (
                action["kind"],
                action["unit"],
                action["cell"] if source is None else source,
                action["skill"] or action["attack"],
                source if action["kind"] == "Skill" else action["target"],
            )
            label = next(i for i, c in enumerate(commands) if c[:5] == identity)
        sample = dict(
            tokens=tokens,
            features=features,
            query=query,
            choices=np.asarray(choices, np.int32),
            geometry=np.asarray(geometry, np.float16),
            effects=np.asarray(effects, np.int32).reshape(-1, 3),
            effect_features=np.asarray(effect_features, np.float16).reshape(-1, FORECAST_FIELDS),
            label=label,
            value=0.0,
        )
        self.skill_view = (obs["revision"], unit, sample, tiles, modes) if first_points else None
        return sample, commands

    def encode(self, obs, legal, action):
        """Teacher forcing and PPO use the same conditional masks as the live game."""
        board, ids = self.selection(obs, legal)
        unit = action["unit"]
        slot = ids.index(unit)
        if not board["actors"][slot, 1]:
            raise ValueError("Recorded unit is outside the selection mask")
        local, commands = self.local_options(obs, legal, unit, slot, action)
        sample = {**board, **local}
        kind, _, _, mode, source, _ = commands[local["label"]]
        if kind == "Skill" and source is not None:
            points = self.recorded_destinations(legal, unit, mode, source)
            second = self.destination_options(obs["revision"], unit, mode, source, points)
            start = len(local["choices"])
            sample["next_start"] = start
            sample["next_label"] = start + points.index(action["cell"])
            for key in ("choices", "geometry"):
                sample[key] = np.concatenate((local[key], second[key]))
        return sample, commands
