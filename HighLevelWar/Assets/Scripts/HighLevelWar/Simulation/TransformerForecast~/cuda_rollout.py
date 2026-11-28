"""CUDA graphs for a frozen point policy, shared across decisions and simulator games."""

from collections import Counter
import math
import sys

import torch
from torch.nn import functional as F

from encoding import FEATURES, FORECAST_FIELDS, RADIUS, TOKEN_FIELDS, model_decision
from policy import action_log_probs, actions_at_cell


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
        return memory, self.kv(memory, True)


class _Stage:
    def __init__(self, engine, device, capacities, terrain_count, batch_size=1):
        self.engine, self.model = engine, engine.model
        self.capacities = capacities
        self.terrain_count = terrain_count
        self.board = terrain_count > 0
        self.graph = self.outputs = self.mode = None
        rows, options, effects = capacities
        width = engine.width
        fields = [("tokens", torch.long, (rows, TOKEN_FIELDS)), ("features", torch.float32, (rows, FEATURES))]
        if self.board:
            total = rows + terrain_count
            self.memory = torch.zeros((batch_size, total, width), dtype=torch.float32, device=device)
            self.keys_values = torch.zeros((2, batch_size, total, width), dtype=torch.float32, device=device)
            self.indices = torch.arange(total, device=device)
            self.lanes = torch.arange(batch_size, device=device)[:, None]
            self.terrain = [None] * batch_size
            fields.extend([("count", torch.long, ()), ("actor_rows", torch.long, (options,)),
                           ("selectable", torch.bool, (options,)), ("present", torch.bool, (options,))])
        else:
            fields.extend([("query", torch.long, ()), ("actor_logp", torch.float32, ()),
                           ("choices", torch.long, (options, 6)), ("geometry", torch.float32, (options, 8)),
                           ("valid", torch.bool, (options,)), ("effects", torch.long, (effects, 3)),
                           ("effect_features", torch.float32, (effects, FORECAST_FIELDS))])
        offsets, size = [], 0
        for _, dtype, shape in fields:
            start = (size + 7) // 8 * 8
            size = start + math.prod(shape) * dtype.itemsize
            offsets.append((start, size))
        stride = (size + 7) // 8 * 8
        self.host = torch.empty((batch_size, stride), dtype=torch.uint8, pin_memory=True)
        self.host_bytes = self.host.numpy()
        # A short batch leaves unused lanes alone; all indices must start in bounds.
        self.device = torch.zeros_like(self.host, device=device)
        self.inputs, self.batch = [{} for _ in range(batch_size)], {}
        for (name, dtype, shape), (start, end) in zip(fields, offsets, strict=True):
            for lane, inputs in enumerate(self.inputs):
                inputs[name] = self.host[lane, start:end].view(dtype).reshape(shape).numpy()
            self.batch[name] = self.device[:, start:end].view(dtype).reshape((batch_size, *shape))
        if not self.board:
            self.batch["groups"] = options
        self.first_draw = torch.ones((batch_size, options), dtype=torch.float32, device=device)
        self.second_draw = None if self.board else torch.ones_like(self.first_draw)
        self.zero = torch.zeros(batch_size, dtype=torch.float32, device=device)
        self.ready = torch.cuda.Event()
        self.uploaded = False

    def load_lane(self, lane, sample, actor_logp):
        inputs = self.inputs[lane]
        if self.board:
            terrain = sample["terrain"]
            if terrain is not self.terrain[lane]:
                self.memory[lane, :self.terrain_count].copy_(terrain[0])
                self.keys_values[:, lane, :self.terrain_count].copy_(terrain[1])
                self.terrain[lane] = terrain
            tokens, features = sample["board"], sample["board_features"]
            actors = sample["actors"]
            inputs["count"][()] = self.terrain_count + len(tokens)
            inputs["actor_rows"][:len(actors)] = actors[:, 0]
            inputs["selectable"][:len(actors)] = actors[:, 1]
            inputs["present"][:len(actors)] = True
        else:
            tokens, features = sample["tokens"], sample["features"]
            inputs["query"][()] = sample["query"]
            inputs["actor_logp"][()] = actor_logp
            for name in ("choices", "geometry", "effects", "effect_features"):
                data = sample[name]
                inputs[name][:len(data)] = data
            inputs["valid"][:len(sample["choices"])] = True
        inputs["tokens"][:len(tokens)] = tokens
        inputs["features"][:len(features)] = features

    def load(self, items):
        if self.uploaded:
            self.ready.synchronize()
        self.host_bytes[:len(items)].fill(0)
        for lane, (sample, generator, actor_logp) in enumerate(items):
            self.load_lane(lane, sample, actor_logp)
            if generator is not None:
                # Draw only real candidates, with the generator owned by this game and side.
                if self.board:
                    count = len(sample["actors"])
                else:
                    count = int(sample["choices"][:, 1].max()) + 1
                self.first_draw[lane, :count].exponential_(1, generator=generator)
                if not self.board:
                    self.second_draw[lane, :len(sample["choices"])].exponential_(1, generator=generator)
        self.device[:len(items)].copy_(self.host[:len(items)], non_blocking=True)
        self.ready.record(torch.cuda.current_stream(self.device.device))
        self.uploaded = True

    def draw(self, scores, noise):
        if self.mode == "greedy":
            return scores.argmax(1), self.zero
        logp = action_log_probs(scores, self.mode)
        # The one-sample multinomial used by the policy takes argmax(p / Exp(1)).
        chosen = (logp.exp() / noise).argmax(1, keepdim=True)
        return chosen[:, 0], logp.gather(1, chosen)[:, 0]

    def forward(self):
        batch = self.batch
        if self.board:
            tokens = batch["tokens"]
            base = self.model.embed_rows(tokens, batch["features"])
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
        stream = torch.cuda.Stream(device=self.device.device)
        stream.wait_stream(torch.cuda.current_stream(self.device.device))
        with torch.cuda.stream(stream):
            self.forward()
        stream.synchronize()
        graph = torch.cuda.CUDAGraph()
        with torch.cuda.graph(graph, stream=stream):
            self.outputs = self.forward()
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

    def _current_projections(self):
        versions = tuple(p._version for p in self.parameters)
        if self.versions != versions:
            self.engine = _Projections(self.model)
            self.versions = versions
            self.stages.clear()
        return self.engine

    def selection(self, game, obs, legal, projections=None):
        if projections is None:
            projections = self._current_projections()
        sample, ids = game.selection(obs, legal, units_only=True)
        cached = game.terrain_projections.get(self)
        if cached is None or cached[0] is not projections:
            cached = game.terrain_projections[self] = projections, projections.terrain(game)
            self.stats["boardTerrainRowsProjected"] += len(game.terrain)
        sample["terrain"] = cached[1]
        return sample, ids

    def score(self, sample, *, board, mode=None, generator=None, actor_logp=0.0):
        result = self.score_batch([(sample, generator, actor_logp)], board, mode)
        return result[0] if mode is not None else result

    def score_batch(self, items, board, mode):
        samples = [sample for sample, _, _ in items]
        tiles = len(samples[0]["terrain"][0]) if board else 0
        size = self.batcher.capacity if self.batcher is not None and len(items) > 1 else len(items)
        key = board, size
        stage = self.stages.get(key)
        options = max(len(s["actors" if board else "choices"]) for s in samples)
        rows = max(len(s["board" if board else "tokens"]) for s in samples)
        effects = 0 if board else max(len(s["effects"]) for s in samples)
        needed = rows, options, effects
        if stage is None or stage.terrain_count != tiles or any(n > cap for n, cap in zip(needed, stage.capacities)):
            previous = stage.capacities if stage is not None else (0, 0, 0)
            step = (16, 16, 32) if board else (64, 64, 32)
            caps = tuple(max(b, (n + s - 1) // s * s) for n, b, s in zip(needed, previous, step))
            if not board:
                caps = max(caps[0], max(s.get("window_capacity", 0) for s in samples)), caps[1], max(caps[2], step[2])
            stage = self.stages[key] = _Stage(self.engine, self.device, caps, tiles, size)
        with torch.cuda.device(self.device):
            stage.load(items)
            self.stats["inputBytes"] += stage.host.shape[1] * len(items)
            if board:
                self.stats["boardTerrainRowsRead"] += tiles * len(items)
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
            result = stage.forward() if self.disabled_reason is not None else stage.outputs
            if mode is not None:
                return result[:len(items)].tolist()
        first, second = result
        if board:
            return first[:, :options], second
        groups = max(int(s["choices"][:, 1].max()) for s in samples) + 1
        return first[:, :options], second[:, :groups], stage.batch["choices"][:, :options, 1]

    def decide(self, game, obs, legal, generator, noise):
        mode = "greedy" if generator is None else noise
        request = game, obs, legal, generator
        if self.batcher is not None:
            return self.batcher.submit(self, mode, request)
        return self.decide_batch(mode, [request])[0]

    def choose_destination(self, game, sample, generator, noise):
        mode = ("skillDestination", "greedy" if generator is None else noise)
        request = game, sample, generator
        if self.batcher is None:
            index, logp = self.decide_batch(mode, [request])[0]
        else:
            index, logp = self.batcher.submit(self, mode, request)
        return int(index), logp

    def decide_batch(self, mode, requests):
        if isinstance(mode, tuple):
            items = [(sample, generator, 0.0) for _, sample, generator in requests]
            return self.score_batch(items, False, mode[1])
        boards, unit_ids = [], []
        projections = self._current_projections()
        for game, obs, legal, generator in requests:
            board, ids = self.selection(game, obs, legal, projections)
            if not board["actors"][:, 1].any():
                raise ValueError("No selectable unit or end turn")
            boards.append((board, generator, 0.0))
            unit_ids.append(ids)
        selections = self.score_batch(boards, True, mode)
        results = [None] * len(requests)
        local_inputs, commands_by_game = [], []
        for i, ((game, obs, legal, generator), ids, (picked, value, logp)) in enumerate(
                zip(requests, unit_ids, selections, strict=True)):
            slot = int(picked)
            if ids[slot] == 0:
                results[i] = model_decision("EndTurn", 0, 0, 0, None, 0), value, logp
                continue
            sample, commands = game.local_options(obs, legal, ids[slot], slot)
            typical = min(game.width, 2 * RADIUS + 1) * min(game.height, 2 * RADIUS + 1)
            sample["window_capacity"] = (typical + 63) // 64 * 64
            local_inputs.append((sample, generator, logp))
            commands_by_game.append((i, value, commands))
        if local_inputs:
            outcomes = self.score_batch(local_inputs, False, mode)
            for (i, value, commands), (selected, logp) in zip(commands_by_game, outcomes, strict=True):
                kind, unit, cell, ability, target, landing = commands[int(selected)]
                results[i] = model_decision(kind, unit, landing, cell, ability, target), value, logp
        return results
