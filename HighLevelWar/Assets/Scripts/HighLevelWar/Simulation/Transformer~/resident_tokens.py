"""Per-episode CUDA token storage shared by the live policies on the same device."""

import numpy as np
import torch

from encoding import FEATURES, HISTORY_LENGTH, TOKEN_FIELDS, relative

# One int32 record can be uploaded/scattered in a single operation. The feature
# lanes hold float32 bit patterns converted from the reference encoder's float16.
FEATURE_END = TOKEN_FIELDS + FEATURES
CASTER, TARGET, AIM_X, AIM_Y, TARGET_X, TARGET_Y = range(FEATURE_END, FEATURE_END + 6)
WORDS = FEATURE_END + 6


def features(records):
    return records[:, TOKEN_FIELDS:FEATURE_END].view(np.float32)


class ResidentTokens:
    def __init__(self, game, device, stats):
        self.device = device
        self.tiles = len(game.terrain)
        self.history_base = 1 + self.tiles
        self.next_slot = self.history_base + HISTORY_LENGTH
        capacity = self.next_slot + max(16, sum(len(f[0]) for f in game.fragments.values()))
        self.host = np.zeros((capacity, WORDS), np.int32)
        self.data = torch.empty((capacity, WORDS), device=device, dtype=torch.int32)
        # Slot zero is permanent padding. Every terrain slot keeps its identity for the entire game.
        tiles = self.host[1 : self.history_base]
        tiles[:, :4] = game.board_tiles
        tiles[:, 2:4] += game.pivot
        features(tiles)[:] = game.terrain
        self.data[: self.history_base].copy_(torch.from_numpy(self.host[: self.history_base]))
        self.slots, self.free = {}, []
        self.dirty = dict.fromkeys(game.units)
        self.membership_dirty = True
        self.history_slots = []
        self.release_count, self.history_epoch = 0, game.history_epoch
        self.board_index, self.board_order = {}, None
        stats["games"] += 1
        stats["terrainRows"] += self.tiles
        stats["tokenBytes"] += self.host[: self.history_base].nbytes

    def allocate(self):
        if self.free:
            return self.free.pop()
        slot = self.next_slot
        self.next_slot += 1
        if slot == len(self.host):
            capacity = 2 * len(self.host)
            host = np.zeros((capacity, WORDS), np.int32)
            data = self.data.new_empty((capacity, WORDS))
            host[:slot] = self.host
            data[:slot].copy_(self.data)
            self.host, self.data = host, data
        return slot

    def invalidate(self, key, offsets):
        if key not in self.dirty or offsets is None:
            self.dirty[key] = None if offsets is None else set(offsets)
        elif self.dirty[key] is not None:
            self.dirty[key].update(offsets)

    def update_unit(self, game, key, offsets, changed):
        slots = self.slots.get(key)
        if key not in game.units:
            if slots is not None:
                self.free.extend(self.slots.pop(key))
                self.membership_dirty = True
            return
        tokens, values, _ = game.fragments[key]
        count = len(tokens)
        if slots is None:
            self.slots[key] = slots = []
            self.membership_dirty = True
        if len(slots) != count:
            self.free.extend(slots[count:])
            del slots[count:]
            slots.extend(self.allocate() for _ in range(count - len(slots)))
            offsets = None
        unit = game.units[key]
        for offset in range(count) if offsets is None else offsets:
            slot = slots[offset]
            row = self.host[slot]
            row[:TOKEN_FIELDS] = tokens[offset]
            data = row[TOKEN_FIELDS:FEATURE_END].view(np.float32)
            data[:] = values[offset]
            if offset == 0:
                row[1] = unit["cell"]
                row[2:4] = game.xy(unit["cell"])
                data[0] = relative(unit["side"], 0)
            changed.append(slot)

    def update_history(self, game, changed):
        end = game.release_count
        if game.history_epoch == self.history_epoch and self.release_count == end:
            return
        start = end - len(game.releases)
        first = start if game.history_epoch != self.history_epoch else max(start, self.release_count)
        arrivals = game.releases[first-start:]
        if arrivals:
            tokens, values = game.release_rows(arrivals, {}, x=0, y=0, player=0, observer=None)
            values[:, 1:4] = 0
            values[:, 5:9] = 0
            for i, release in enumerate(arrivals):
                slot = self.history_base + (first+i) % HISTORY_LENGTH
                row = self.host[slot]
                row[:TOKEN_FIELDS] = tokens[i]
                row[TOKEN_FIELDS:FEATURE_END].view(np.float32)[:] = values[i]
                row[CASTER:] = (release["unit"], release["target"], *game.xy(release["aim"]), *game.xy(release["targetCell"]))
                changed.append(slot)
        self.history_slots = [self.history_base + seq % HISTORY_LENGTH for seq in range(start, end)]
        self.release_count, self.history_epoch = end, game.history_epoch

    def synchronize(self, game, stats):
        changed = []
        for key, offsets in self.dirty.items():
            self.update_unit(game, key, offsets, changed)
        self.dirty.clear()
        unit_count = len(changed)
        self.update_history(game, changed)
        if changed:
            # Put indices alongside their changed records so each observation uses one patch upload.
            packet = np.empty((len(changed), WORDS + 1), np.int32)
            packet[:, 0], packet[:, 1:] = changed, self.host[changed]
            device_packet = torch.from_numpy(packet).to(self.device, non_blocking=True)
            self.data.index_copy_(0, device_packet[:, 0].long(), device_packet[:, 1:])
            stats["unitRows"] += unit_count
            stats["historyRows"] += len(changed) - unit_count
            stats["tokenBytes"] += len(changed) * WORDS * 4
            stats["indexBytes"] += len(changed) * 4
        else:
            stats["observationsWithoutTokenUpload"] += 1
        if self.membership_dirty:
            self.membership_dirty = False
            keys = sorted(game.units)
            self.board_index = {key: i for i, key in enumerate(keys, self.tiles)}
            order = torch.arange(1, self.tiles + len(keys) + 1, device=self.device)
            roots = np.array([self.slots[k][0] for k in keys], np.int64)
            order[self.tiles :].copy_(torch.from_numpy(roots), non_blocking=True)
            self.board_order = order
            stats["indexBytes"] += roots.nbytes
        stats["observations"] += 1

    def selection(self, game, obs, legal):
        actors, ids = game.selection_actors(self.board_index, obs["player"], legal)
        return dict(store=self, order=self.board_order, actors=actors, origin=game.pivot, player=obs["player"]), ids

    def local(self, game, obs, legal, unit, slot):
        actor = game.units[unit]
        cells, tiles = game.window_cells(actor)
        visible = sorted(set().union(*(game.occupants[c] for c in cells)))
        size = len(cells) + sum(len(self.slots[key]) for key in visible)
        count = size + len(self.history_slots)
        # Each row contains a canonical slot, its local model parent and its anchor.
        # Ability placement is inherited from its root, so a move changes one stored row.
        refs = np.empty((count, 3), np.int32)
        cursor = len(cells)
        refs[:cursor, 0] = cells
        refs[:cursor, 0] += 1
        refs[:cursor, 1] = -1
        refs[:, 2] = np.arange(count)
        index, modes = {}, {}
        for key in visible:
            slots = self.slots[key]
            end = cursor + len(slots)
            refs[cursor:end, 0] = slots
            refs[cursor:end, 1:] = cursor
            refs[cursor, 1] = tiles.get(game.units[key]["cell"], -1)
            index[key] = cursor
            modes.update(((key, *mode), cursor + offset) for mode, offset in game.fragments[key][2].items())
            cursor = end
        refs[size:, 0] = self.history_slots
        refs[size:, 1] = [index.get(r["unit"], -1) for r in game.releases]
        sample, commands = game.local_options(obs, legal, unit, slot, references=(index, modes, tiles))
        sample.update(
            store=self,
            order=refs,
            origin=game.xy(actor["cell"]),
            player=actor["side"],
            observer=unit,
            history_start=size,
        )
        return sample, commands
