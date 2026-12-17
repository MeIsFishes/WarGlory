"""CUDA graphs for a frozen point policy, shared across decisions and simulator games."""

from collections import Counter
import math
import sys

import numpy as np
import torch
from torch.nn import functional as F

from encoding import (FEATURES, FORECAST_FIELDS, RADIUS, TOKEN_FIELDS, model_decision,
                      TERRAIN_COLUMNS, OBJECTIVE_FEATURE, WINDOW_SIDE, TOKEN_TYPES)
from policy import action_log_probs, actions_at_cell
from rollout_batch import BoardRequest, MixedMode
from cuda_sampling import batch_draws
from managed_batch import backend


class _Projections:
    def __init__(self, model):
        self.model = model
        self.width = model.names.embedding_dim
        self.eps = model.layers[0].norm1.eps
        weights, biases = [], []
        for layer in model.layers:
            # All layers attend to the original memory. Fold each frozen layer's
            # normalization scale and bias into its own K/V weights.
            weight = layer.self_attn.in_proj_weight[self.width:]
            weights.append(weight * layer.norm1.weight)
            biases.append(F.linear(layer.norm1.bias, weight, layer.self_attn.in_proj_bias[self.width:]))
        self.weight = torch.cat(weights)
        self.bias = torch.cat(biases)
        self.bank = None
        self.capture_stream = None
        self.terrain_rows = 2 * len(TERRAIN_COLUMNS) * WINDOW_SIDE**2

    def kv(self, memory, board):
        end = 2 * self.width if board else len(self.weight)
        normalized = F.layer_norm(memory, (self.width,), eps=self.eps)
        projected = F.linear(normalized, self.weight[:end], self.bias[:end])
        return projected.unflatten(-1, (-1, self.width)).movedim(-2, 0)

    def terrain(self, game):
        device = self.weight.device
        rows = torch.as_tensor(game.board_tiles, dtype=torch.long, device=device)
        features = torch.as_tensor(game.terrain, dtype=torch.float32, device=device)
        memory = self.model.embed_rows(rows, features)
        return torch.cat((memory[None], self.kv(memory, True)))

    def local_table(self, extra):
        # Frozen relative terrain dictionary. It is independent of map dimensions and game identity.
        device = self.weight.device
        n = self.terrain_rows
        # The rollout queue serializes replays. Stages can share the scratch rows after
        # the immutable prefix. Growth must leave older graphs' addresses valid.
        if self.bank is not None and len(self.bank) >= n + 1 + extra:
            return self.bank[:n + 1 + extra]
        bank = torch.zeros((n + 1 + max(1024, extra), 1 + 2 * len(self.model.layers), self.width), device=device)
        if self.bank is not None:
            bank[:n+1].copy_(self.bank[:n+1])
            self.bank = bank
            return bank[:n + 1 + extra]
        self.bank = bank
        self._fill_terrain()
        return bank[:n + 1 + extra]

    def _fill_terrain(self):
        bank = self.bank
        n, device = self.terrain_rows, bank.device
        index = torch.arange(n, device=device)
        kinds = index // WINDOW_SIDE**2
        tokens = torch.zeros((n, TOKEN_FIELDS), dtype=torch.long, device=device)
        tokens[:, 0] = TOKEN_TYPES.index("<cell>")
        tokens[:, 2] = index % WINDOW_SIDE - RADIUS
        tokens[:, 3] = index // WINDOW_SIDE % WINDOW_SIDE - RADIUS
        features = torch.zeros((n, FEATURES), device=device)
        features[index, torch.tensor(list(TERRAIN_COLUMNS.values()), device=device)[kinds // 2]] = 1
        features[:, OBJECTIVE_FEATURE] = kinds % 2
        base = self.model.embed_rows(tokens, features)
        bank[1:n+1, 0] = base
        bank[1:n+1, 1:] = self.kv(base, False).movedim(0, 1)


class _Stage:
    def __init__(self, engine, device, capacities, terrain_count, batch_size=1, dynamic=0):
        self.engine, self.model = engine, engine.model
        self.capacities = capacities
        self.terrain_count = terrain_count
        self.board = terrain_count > 0
        self.dynamic = dynamic
        self.graph = self.outputs = self.mode = None
        # Capture the tiny reply transfer with the decision instead of allocating a
        # pageable CPU tensor and submitting a second transfer after each replay.
        self.pinned = torch.empty((batch_size, 3 if self.board else 2), dtype=torch.float64, pin_memory=True)
        self.replies = self.pinned.numpy()
        rows, options, effects = capacities
        width = engine.width
        fields = [("tokens", torch.long, (dynamic or rows, TOKEN_FIELDS)), ("features", torch.float32, (dynamic or rows, FEATURES))]
        fields.append(("sampled", torch.bool, ()))
        if self.board:
            total = rows + terrain_count
            storage = torch.zeros((3, batch_size, total, width), dtype=torch.float32, device=device)
            self.memory, self.keys_values = storage[0], storage[1:]
            self.tile_lanes = storage[:, :, :terrain_count].unbind(1)
            self.indices = torch.arange(total, device=device)
            self.lanes = torch.arange(batch_size, device=device)[:, None]
            self.terrain = [None] * batch_size
            fields.extend([("count", torch.long, ()), ("actor_rows", torch.long, (options,)),
                           ("selectable", torch.bool, (options,)), ("present", torch.bool, (options,))])
        else:
            if dynamic:
                self.bank = engine.local_table(batch_size * dynamic)
                start = len(self.bank) - batch_size * dynamic
                self.scratch = self.bank[start:]
                self.slots = np.arange(start, len(self.bank)).reshape(batch_size, dynamic)
                fields.append(("lookup", torch.long, (rows,)))
            fields.extend([("query", torch.long, ()), ("actor_logp", torch.float32, ()),
                           ("choices", torch.long, (options, 6)), ("geometry", torch.float32, (options, 8)),
                           ("valid", torch.bool, (options,)), ("effects", torch.long, (effects, 3)),
                           ("effect_features", torch.float32, (effects, FORECAST_FIELDS))])
        # Match the encoder's int32 and float16 arrays on the wire. Widen each
        # contiguous group once on the GPU. The sampled log probability stays fp32.
        groups = {}
        for name, dtype, shape in fields:
            packed = {torch.long: torch.int32, torch.float32: torch.float16}.get(dtype, dtype)
            if name == "actor_logp":
                packed = dtype
            groups.setdefault((packed, dtype), []).append((name, shape))
        stride = sum((sum(math.prod(shape) for _, shape in group) * packed.itemsize + 7) // 8 * 8
                     for (packed, _), group in groups.items())
        self.host = torch.zeros((batch_size, stride), dtype=torch.uint8, pin_memory=True)
        self.host_bytes = self.host.numpy()
        # A short batch leaves unused lanes alone; all indices must start in bounds.
        self.device = torch.zeros_like(self.host, device=device)
        self.inputs, self.batch = [{} for _ in range(batch_size)], {}
        self.expand = []
        start = 0
        for (packed, dtype), group in groups.items():
            length = sum(math.prod(shape) for _, shape in group)
            end = start + length * packed.itemsize
            host = self.host[:, start:end].view(packed).numpy()
            data = self.device[:, start:end].view(packed)
            if packed != dtype:
                expanded = torch.zeros(data.shape, dtype=dtype, device=device)
                self.expand.append((expanded, data))
                data = expanded
            offset = 0
            for name, shape in group:
                section = slice(offset, offset + math.prod(shape))
                for lane, inputs in enumerate(self.inputs):
                    inputs[name] = host[lane, section].reshape(shape)
                self.batch[name] = data[:, section].view(batch_size, *shape)
                offset = section.stop
            start = (end + 7) // 8 * 8
        if not self.board:
            self.batch["groups"] = options
        self.draws = batch_draws(device, batch_size, options)
        self.first_draw = torch.ones((batch_size, options), dtype=torch.float32, device=device)
        self.second_draw = None if self.board else torch.ones_like(self.first_draw)
        # Views share the graph's storage. Only draw the actual choices for each game.
        self.first_lanes = self.first_draw.unbind()
        self.second_lanes = None if self.board else self.second_draw.unbind()
        self.zero = torch.zeros(batch_size, dtype=torch.float32, device=device)
        self.ready = torch.cuda.Event()
        self.uploaded = False
        self.managed_layout = None
        self.uploader = None

    def load_lane(self, lane, sample, actor_logp):
        inputs = self.inputs[lane]
        if self.board:
            tokens, features = sample["board"], sample["board_features"]
            actors = sample["actors"]
            inputs["count"][()] = self.terrain_count + len(sample["board"])
            inputs["actor_rows"][:len(actors)] = actors[:, 0]
            inputs["selectable"][:len(actors)] = actors[:, 1]
            inputs["present"][:len(actors)] = True
        else:
            tokens, features = sample["tokens"], sample["features"]
            if self.dynamic:
                keys = sample["terrain_indices"]
                n = len(keys)
                lookup = inputs["lookup"]
                lookup[:n] = keys
                lookup[n:len(tokens)] = self.slots[lane, :len(tokens)-n]
                tokens, features = tokens[n:], features[n:]
            inputs["query"][()] = sample["query"]
            inputs["actor_logp"][()] = actor_logp
            if "action_rows" in sample:
                sample["action_rows"].write(inputs)
            else:
                for name in ("choices", "geometry", "effects", "effect_features"):
                    data = sample[name]
                    inputs[name][:len(data)] = data
            inputs["valid"][:len(sample["choices"])] = True
        inputs["tokens"][:len(tokens)] = tokens
        if self.dynamic:
            parents = tokens[:, 1]
            inputs["tokens"][:len(tokens), 1] = np.where(parents < 0, 0, lookup[parents])
        inputs["features"][:len(features)] = features

    def load(self, items, sizes=None):
        if self.uploaded:
            self.ready.synchronize()
            self.uploaded = False
        if sizes is None:
            self.host_bytes[:len(items)].fill(0)
        else:
            backend().fill(self)
        for lane, (sample, generator, actor_logp) in enumerate(items):
            if sizes is None:
                self.load_lane(lane, sample, actor_logp)
                self.inputs[lane]["sampled"][()] = generator is not None
            if self.board and sample["terrain"] is not self.terrain[lane]:
                self.tile_lanes[lane].copy_(sample["terrain"])
                self.terrain[lane] = sample["terrain"]
            if generator is not None and self.draws is not None:
                self.draws.reserve(lane, generator, self.board)
            elif generator is not None:
                # Draw only real candidates, with the generator owned by this game and side.
                if sizes is not None:
                    count = sizes[lane][4]
                elif self.board:
                    count = len(sample["actors"])
                elif "action_rows" in sample:
                    count = sample["action_rows"].groups
                else:
                    count = int(sample["choices"][:, 1].max()) + 1
                self.first_lanes[lane][:count].exponential_(1, generator=generator)
                if not self.board:
                    options = sizes[lane][1] if sizes is not None else len(sample["choices"])
                    self.second_lanes[lane][:options].exponential_(1, generator=generator)

    def upload(self):
        if self.uploader is None:
            self.device.copy_(self.host, non_blocking=True)
        else:
            self.uploader.upload(self)
        for expanded, packed in self.expand:
            expanded.copy_(packed)

    def draw(self, scores, noise):
        if self.mode == "greedy":
            return scores.argmax(1), self.zero
        mixed = isinstance(self.mode, MixedMode)
        logp = action_log_probs(scores, self.mode.noise if mixed else self.mode)
        # The one-sample multinomial used by the policy takes argmax(p / Exp(1)).
        chosen = (logp.exp() / noise).argmax(1, keepdim=True)
        index, propensity = chosen[:, 0], logp.gather(1, chosen)[:, 0]
        if mixed:
            sampled = self.batch["sampled"]
            index = torch.where(sampled, index, scores.argmax(1))
            propensity = torch.where(sampled, propensity, self.zero)
        return index, propensity

    def forward(self):
        if self.draws is not None and self.mode not in (None, "greedy"):
            self.draws.submit(self.first_draw, self.second_draw)
        batch = self.batch
        if self.board:
            tokens = batch["tokens"]
            features = batch["features"]
            base = self.model.embed_rows(tokens, features)
            parents = tokens[:, :, 1]
            terrain = self.memory[:, :self.terrain_count]
            parent = terrain[self.lanes, parents.clamp_min(0)].masked_fill(parents.unsqueeze(-1) < 0, 0)
            units = base + self.model.parent(parent)
            self.memory[:, self.terrain_count:].copy_(units)
            self.keys_values[:, :, self.terrain_count:].copy_(self.engine.kv(units, True))
            encoded = self.memory, self.indices[None] >= batch["count"][:, None], self.keys_values
            actors, value = self.model.select_units(batch, encoded=encoded)
            if self.mode is None:
                return actors, value
            chosen, logp = self.draw(actors, self.first_draw)
            return torch.stack((chosen.double(), value, logp), dim=1)

        if self.dynamic:
            tokens = batch["tokens"]
            base = self.model.embed_rows(tokens, batch["features"]).flatten(0, 1)
            self.scratch[:, 0].copy_(base)
            parents = self.bank[:, 0][tokens[:, :, 1].flatten()]
            units = base + self.model.parent(parents)
            self.scratch[:, 0].copy_(units)
            self.scratch[:, 1:].copy_(self.engine.kv(units, False).movedim(0, 1))
            packed = self.bank[batch["lookup"]]
            encoded = packed[:, :, 0], batch["lookup"].eq(0), packed[:, :, 1:].movedim(2, 0)
        else:
            memory, padding = self.model.memory(batch["tokens"], batch["features"])
            encoded = memory, padding, self.engine.kv(memory, False)
        options, opportunities = self.model.score_releases(batch, encoded=encoded)
        actions, places = self.model.unit_scores(batch, options, opportunities, batch["choices"][:, 0, 0])
        if self.mode is None:
            return actions, places
        landing, p2 = self.draw(places, self.first_draw)
        selected, p3 = self.draw(actions_at_cell(actions, batch["choices"][:, :, 1], landing), self.second_draw)
        return torch.stack((selected.double(), batch["actor_logp"] + p2 + p3), dim=1)

    def capture(self):
        # Captures run serially. Reuse the side stream and its matrix-multiply workspace
        # across stage sizes, keeping graph buffers and replay state separate.
        if self.engine.capture_stream is None:
            self.engine.capture_stream = torch.cuda.Stream(device=self.device.device)
        stream = self.engine.capture_stream
        stream.wait_stream(torch.cuda.current_stream(self.device.device))
        with torch.cuda.stream(stream):
            self.upload()
            self.forward()
        stream.synchronize()
        graph = torch.cuda.CUDAGraph()
        with torch.cuda.graph(graph, stream=stream):
            self.upload()
            self.outputs = self.forward()
            if self.mode is not None:
                self.pinned.copy_(self.outputs, non_blocking=True)
        self.graph = graph


class CudaRollout:
    """Derived weights belong to this frozen policy. Each game owns its terrain memory."""

    def __init__(self, model, device):
        self.model = model
        self.device = torch.device(device)
        if self.device.index is None:
            self.device = torch.device("cuda", torch.cuda.current_device())
        self.parameters = tuple(p for p in model.parameters() if not torch.is_inference(p))
        self.versions = None
        self.engine = None
        self.stages = {}
        self.batcher = None
        self.captures = 0
        self.disabled_reason = None
        self.stats = Counter()

    def release_games(self):
        """Called after the dispatcher joins. Keep only reusable frozen-policy workspaces."""
        self.batcher = None
        self.captures = 0
        self.stats.clear()
        for stage in self.stages.values():
            if stage.board:
                stage.terrain[:] = [None] * len(stage.terrain)

    @torch.inference_mode()
    def refresh_weights(self, model):
        """After the dispatcher joins, update only contents, never captured addresses."""
        if self.batcher is not None:
            raise RuntimeError("Cannot replace weights during collection")
        self.model.load_state_dict(model.state_dict())
        old = self.engine
        if old is None:
            return
        fresh = _Projections(self.model)
        # Graphs reference the folded KV tensors and possibly several generations
        # of the local table: growing the scratch space leaves old views alive.
        fresh.weight = old.weight.copy_(fresh.weight)
        fresh.bias = old.bias.copy_(fresh.bias)
        fresh.capture_stream = old.capture_stream
        fresh.bank = old.bank
        if fresh.bank is not None:
            fresh._fill_terrain()
            stop = fresh.terrain_rows + 1
            banks = {stage.bank.data_ptr(): stage.bank for stage in self.stages.values() if stage.dynamic}
            for ptr, bank in banks.items():
                if ptr != fresh.bank.data_ptr():
                    bank[:stop].copy_(fresh.bank[:stop])
            self.stats["localTerrainRowsProjected"] += fresh.terrain_rows
        # A new identity also invalidates per-game board terrain projections.
        self.engine = fresh
        for stage in self.stages.values():
            stage.engine = fresh
        self.versions = tuple(p._version for p in self.parameters)

    def _current_projections(self):
        versions = tuple(p._version for p in self.parameters)
        if self.versions != versions:
            self.engine = _Projections(self.model)
            self.versions = versions
            self.stages.clear()
        return self.engine

    def selection(self, game, obs, legal, projections=None, prepared=None):
        if projections is None:
            projections = self._current_projections()
        sample, ids = prepared if prepared is not None else game.selection(obs, legal, units_only=True)
        cached = game.terrain_projections.get(self)
        if cached is None or cached[0] is not projections:
            cached = game.terrain_projections[self] = projections, projections.terrain(game)
            self.stats["boardTerrainRowsProjected"] += len(game.terrain)
        sample["terrain"] = cached[1]
        return sample, ids

    def score(self, sample, *, board, mode=None, generator=None, actor_logp=0.0):
        result = self.score_batch([(sample, generator, actor_logp)], board, mode)
        return result[0] if mode is not None else result

    def batch_size(self, count):
        # Bound the number of graph shapes while padding less than a full extra batch
        # of useful rows. The last size may be a non-power-of-two worker count.
        if self.batcher is None or count >= self.batcher.capacity:
            return count
        return min(self.batcher.capacity, 1 << (count - 1).bit_length())

    def score_batch(self, items, board, mode, *, submitted=None, defer=False):
        samples = [sample for sample, _, _ in items]
        tiles = len(samples[0]["terrain"][0]) if board else 0
        size = self.batch_size(len(items))
        key = board, size
        stage = self.stages.get(key)
        managed = backend() if "packet" in samples[0] else None
        if managed is not None:
            sizes = managed.prepare(items)
            rows, options, effects = (max(s[i] for s in sizes) for i in range(3))
            dynamic = 0 if board else max(s[0] - s[3] for s in sizes)
        else:
            sizes = None
            options = max(len(s["actors" if board else "choices"]) for s in samples)
            rows = max(len(s["board" if board else "tokens"]) for s in samples)
            effects = 0 if board else max(len(s["effects"]) for s in samples)
            dynamic = 0 if board else max(len(s["tokens"]) - len(s["terrain_indices"]) for s in samples)
        needed = rows, options, effects
        if stage is None or stage.terrain_count != tiles or dynamic > stage.dynamic or any(n > cap for n, cap in zip(needed, stage.capacities)):
            previous = stage.capacities if stage is not None else (0, 0, 0)
            step = (16, 16, 32) if board else (64, 64, 32)
            caps = tuple(max(b, (n + s - 1) // s * s) for n, b, s in zip(needed, previous, step))
            if not board:
                caps = max(caps[0], max(s.get("window_capacity", 0) for s in samples)), caps[1], max(caps[2], step[2])
            cap = max(stage.dynamic if stage else 0, (dynamic+31)//32*32)
            cold = cap and self.engine.bank is None
            stage = self.stages[key] = _Stage(self.engine, self.device, caps, tiles, size, cap)
            if cold:
                self.stats["localTerrainRowsProjected"] += self.engine.terrain_rows
        with torch.cuda.device(self.device):
            uploader = managed if managed is not None and managed.copy else None
            if stage.uploader is not uploader:
                stage.graph = stage.outputs = None
                stage.uploader = uploader
            stage.load(items, sizes)
            if sizes is not None:
                self.stats["csharpBatches"] += 1
                self.stats["csharpBoardInputs" if board else "csharpLocalInputs"] += len(items)
                if uploader is not None:
                    self.stats["csharpUploadBytes"] += stage.host.numel()
            self.stats["inputBytes"] += stage.host.numel()
            if stage.draws is not None and mode not in (None, "greedy"):
                self.stats["batchedDraws"] += 1
            if board:
                self.stats["boardTerrainRowsRead"] += tiles * len(items)
                self.stats["boardUnitRowsRead"] += (sum(s[0] for s in sizes) if sizes is not None else
                                                     sum(len(s["board"]) for s in samples))
                self.stats["boardUnitRowsProjected"] += stage.capacities[0] * size
            else:
                self.stats["localTerrainRowsRead"] += (sum(s[3] for s in sizes) if sizes is not None else
                                                        sum(len(s["terrain_indices"]) for s in samples))
                self.stats["localUnitAndAbilityRowsProjected"] += stage.dynamic * size
            if stage.mode != mode:
                stage.mode, stage.graph, stage.outputs = mode, None, None
            if self.disabled_reason is None:
                try:
                    if stage.graph is None:
                        stage.capture()
                        self.captures += 1
                    stage.graph.replay()
                except RuntimeError as error:
                    if not isinstance(error, torch.OutOfMemoryError) and not any(
                            name in str(error).lower() for name in ("captur", "cudagraph", "not supported")):
                        raise
                    self.disabled_reason = str(error)
                    for allocated in self.stages.values():
                        allocated.graph = allocated.outputs = None
                    print(f"CUDA graph unavailable. Continuing in eager CUDA. {error}", file=sys.stderr, flush=True)
            if self.disabled_reason is not None:
                stage.upload()
                result = stage.forward()
            else:
                result = stage.outputs
            if mode is None:
                # Only tensor-returning callers can reuse the pinned input before
                # the stream has completed. Decision calls wait for their reply.
                stage.ready.record(torch.cuda.current_stream(self.device))
                stage.uploaded = True
            if mode is not None:
                if self.disabled_reason is not None:
                    stage.pinned.copy_(result, non_blocking=True)
                stage.ready.record(torch.cuda.current_stream(self.device))
                if submitted is not None:
                    submitted()
                prepare = getattr(self.batcher, "prepare_ready", None)
                if prepare is not None:
                    prepare()
                count = len(items)

                def read():
                    stage.ready.synchronize()
                    return stage.replies[:count].tolist()

                return read if defer else read()
        first, second = result
        if board:
            return first[:, :options], second
        groups = (max(s[4] for s in sizes) if sizes is not None else
                  max(int(s["choices"][:, 1].max()) for s in samples) + 1)
        return first[:, :options], second[:, :groups], stage.batch["choices"][:, :options, 1]

    def decision_mode(self, generator, noise):
        mixed = getattr(self.batcher, "mixed_mode", None)
        if mixed is not None and (generator is None or noise == mixed.noise):
            return mixed
        # A sampling-only batch is the all-sampled case of the mixed graph.
        # Keep greedy-only opponents on their own graph.
        if self.batcher is not None and generator is not None:
            return MixedMode(noise)
        return "greedy" if generator is None else noise

    def decide(self, game, obs, legal, generator, noise):
        mode = self.decision_mode(generator, noise)
        request = game, obs, legal, generator
        if self.batcher is not None:
            return self.batcher.submit(self, mode, BoardRequest(request))
        return self.decide_batch(mode, [request])[0]

    def choose_destination(self, game, sample, generator, noise):
        mode = ("skillDestination", self.decision_mode(generator, noise))
        request = game, sample, generator
        if self.batcher is None:
            index, logp = self.decide_batch(mode, [request])[0]
        else:
            index, logp = self.batcher.submit(self, mode, request)
        return int(index), logp

    def decide_batch(self, mode, requests):
        return self.start_batch(mode, requests)()

    def start_batch(self, mode, requests, board_submitted=None):
        """Submit the board before delivering the previous batch's local actions."""
        if isinstance(mode, tuple):
            items = [(sample, generator, 0.0) for _, sample, generator in requests]
            return self.score_batch(items, False, mode[1], defer=True)
        if isinstance(mode, MixedMode):
            learners = sum(r[3] is not None for r in requests)
            if 0 < learners < len(requests):
                self.stats["mixedBatches"] += 1
                self.stats["mixedDecisions"] += len(requests)
        boards, unit_ids = [], []
        projections = self._current_projections()
        for request in requests:
            game, obs, legal, generator = request
            board, ids = self.selection(game, obs, legal, projections, getattr(request, "board", None))
            if "packet" not in board and not board["actors"][:, 1].any():
                raise ValueError("No selectable unit or end turn")
            boards.append((board, generator, 0.0))
            unit_ids.append(ids)
        selections = self.score_batch(boards, True, mode, submitted=board_submitted)
        results = [None] * len(requests)
        local_inputs, commands_by_game = [], []
        for i, ((game, obs, legal, generator), ids, (picked, value, logp)) in enumerate(
                zip(requests, unit_ids, selections, strict=True)):
            slot = int(picked)
            if ids[slot] == 0:
                results[i] = model_decision("EndTurn", 0, 0, 0, None, 0), value, logp
                continue
            if "actionRows" in legal:
                sample, commands = game.local_options(obs, legal, ids[slot], slot, direct=True)
            else:
                sample, commands = game.local_options(obs, legal, ids[slot], slot)
            typical = min(game.width, 2 * RADIUS + 1) * min(game.height, 2 * RADIUS + 1)
            sample["window_capacity"] = (typical + 63) // 64 * 64
            local_inputs.append((sample, generator, logp))
            commands_by_game.append((i, value, commands))
        if not local_inputs:
            return lambda: results
        read = self.score_batch(local_inputs, False, mode, defer=True)

        def complete():
            for (i, value, commands), (selected, logp) in zip(commands_by_game, read(), strict=True):
                kind, unit, cell, ability, target, landing = commands[int(selected)]
                results[i] = model_decision(kind, unit, landing, cell, ability, target), value, logp
            return results

        return complete
