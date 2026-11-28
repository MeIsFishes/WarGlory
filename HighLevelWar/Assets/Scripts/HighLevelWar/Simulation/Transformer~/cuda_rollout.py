"""CUDA graphs for frozen policies. Live token contents belong to the episode."""

from collections import Counter
import math
import sys

import torch

from encoding import HISTORY_LENGTH, RADIUS, TOKEN_FIELDS
from resident_tokens import AIM_X, CASTER, FEATURE_END, TARGET, TARGET_Y, WORDS, ResidentTokens


class _Stage:
    def __init__(self, model, device, capacities, *, board, lanes=1):
        rows, options = capacities
        self.capacities = capacities
        self.model, self.board, self.graph = model, board, None
        fields = [("context", torch.int32, (6,))]
        if board:
            fields.extend(
                (
                    ("actor_rows", torch.long, (options,)),
                    ("selectable", torch.bool, (options,)),
                    ("present", torch.bool, (options,)),
                )
            )
        else:
            fields.extend(
                (
                    ("refs", torch.int32, (rows, 3)),
                    ("query", torch.long, ()),
                    ("choices", torch.long, (options, 6)),
                    ("geometry", torch.float32, (options, 8)),
                    ("valid", torch.bool, (options,)),
                )
            )
        # Only indices, perspective and current legal choices cross this slab.
        offsets, size = [], 0
        for _, dtype, shape in fields:
            start = (size + 7) // 8 * 8
            size = start + math.prod(shape) * dtype.itemsize
            offsets.append((start, size))
        stride = (size + 7) // 8 * 8
        self.host = torch.empty((lanes, stride), dtype=torch.uint8, pin_memory=True)
        self.host_bytes = self.host.numpy()
        self.data = torch.zeros_like(self.host, device=device)
        self.inputs, self.control = [{} for _ in range(lanes)], {}
        for (name, dtype, shape), (start, stop) in zip(fields, offsets, strict=True):
            for lane, fields_in_lane in enumerate(self.inputs):
                fields_in_lane[name] = self.host[lane, start:stop].view(dtype).reshape(shape).numpy()
            self.control[name] = self.data[:, start:stop].view(dtype).reshape(lanes, *shape)
        self.raw = torch.zeros((lanes, rows, WORDS), device=device, dtype=torch.int32)
        self.lanes = torch.arange(lanes, device=device)[:, None]
        self.row_numbers = torch.arange(rows, device=device)
        self.ages = (torch.arange(HISTORY_LENGTH + 1, device=device) / HISTORY_LENGTH).half().float()
        self.host_ready = torch.cuda.Event()
        self.uploaded = False

    def fill_lane(self, fields, sample):
        order = sample["order"]
        fields["context"][:] = (
            *sample["origin"],
            1 - 2 * sample["player"],
            sample.get("observer", 0),
            sample.get("history_start", len(order)),
            len(order),
        )
        if self.board:
            actors = sample["actors"]
            fields["actor_rows"][: len(actors)] = actors[:, 0]
            fields["selectable"][: len(actors)] = actors[:, 1]
            fields["present"][: len(actors)] = True
        else:
            choices = sample["choices"]
            fields["refs"][: len(order)] = order
            fields["query"][()] = sample["query"]
            fields["choices"][: len(choices)] = choices
            fields["geometry"][: len(choices)] = sample["geometry"]
            fields["valid"][: len(choices)] = True

    def load(self, sample):
        self.load_batch([sample])

    def load_batch(self, samples):
        if self.uploaded:
            self.host_ready.synchronize()
        count = len(samples)
        self.host_bytes[:count].fill(0)
        for lane, sample in enumerate(samples):
            self.fill_lane(self.inputs[lane], sample)
        self.data[:count].copy_(self.host[:count], non_blocking=True)
        self.host_ready.record()
        self.uploaded = True
        for lane, sample in enumerate(samples):
            records, order = sample["store"].data, sample["order"]
            if self.board:
                torch.index_select(records, 0, order, out=self.raw[lane, :len(order)])
                self.raw[lane, len(order):].zero_()
            else:
                torch.index_select(records, 0, self.control["refs"][lane, :, 0], out=self.raw[lane])

    def model_batch(self):
        controls, raw = self.control, self.raw
        context = controls["context"]
        origin, sign = context[:, None, :2], context[:, None, 2:3]
        data = raw[:, :, TOKEN_FIELDS:FEATURE_END].view(torch.float32)
        used = raw[:, :, :1].ne(0)
        if self.board:
            tokens = torch.cat((raw[:, :, :2], (raw[:, :, 2:4] - origin) * used), -1).long()
            features = torch.cat((data[:, :, :1] * sign, data[:, :, 1:]), -1)
            return dict(
                board=tokens,
                board_features=features,
                actor_rows=controls["actor_rows"],
                selectable=controls["selectable"],
                present=controls["present"],
            )

        refs = controls["refs"]
        anchors = refs[:, :, 2].long()
        offsets = (raw[:, :, 2:4][self.lanes, anchors] - origin) * used
        tokens = torch.cat((raw[:, :, :1], refs[:, :, 1:2], offsets, raw[:, :, 4:TOKEN_FIELDS]), -1).long()
        history = (self.row_numbers >= context[:, 4:5]) & (self.row_numbers < context[:, 5:6])
        ages = self.ages[(HISTORY_LENGTH + 1 - context[:, 5:6] + self.row_numbers).clamp(0, HISTORY_LENGTH)]
        locations = raw[:, :, AIM_X : TARGET_Y + 1].unflatten(-1, (2, 2))
        distances = ((locations - origin.unsqueeze(2)).float() / RADIUS).half().float().flatten(2)
        release = torch.cat(
            (
                ages.unsqueeze(-1),
                raw[:, :, CASTER : CASTER + 1].eq(context[:, None, 3:4]),
                raw[:, :, TARGET : TARGET + 1].eq(context[:, None, 3:4]),
                data[:, :, 4:5] * sign,
                distances,
            ),
            -1,
        )
        features = torch.cat(
            (data[:, :, :1][self.lanes, anchors] * sign, torch.where(history.unsqueeze(-1), release, data[:, :, 1:9]),
             data[:, :, 9:]), -1
        )
        return dict(
            tokens=tokens,
            features=features,
            query=controls["query"],
            choices=controls["choices"],
            geometry=controls["geometry"],
            valid=controls["valid"],
            groups=self.capacities[1],
        )

    def forward(self):
        batch = self.model_batch()
        if self.board:
            return self.model.select_units(batch)
        scores, opportunities = self.model.score_releases(batch)
        return self.model.unit_scores(batch, scores, opportunities, batch["choices"][:, 0, 0])

    def capture(self):
        stream = torch.cuda.Stream(device=self.raw.device)
        stream.wait_stream(torch.cuda.current_stream(self.raw.device))
        with torch.cuda.stream(stream):
            for _ in range(3):
                self.forward()
        stream.synchronize()
        graph = torch.cuda.CUDAGraph()
        with torch.cuda.graph(graph, stream=stream):
            self.outputs = self.forward()
        self.graph = graph


class CudaRollout:
    """Reuse graph buffers per stage and batch size. Each episode owns its shared token store."""

    def __init__(self, model, device):
        self.model = model
        self.device = torch.device(device)
        if self.device.index is None:
            self.device = torch.device("cuda", torch.cuda.current_device())
        self.stages = {}
        self.captures = 0
        self.disabled_reason = None
        self.stats = Counter()

    def selection(self, game, obs, legal):
        game.observe(obs)
        store = game.device_tokens.get(self.device)
        if store is None:
            store = game.device_tokens[self.device] = ResidentTokens(game, self.device, self.stats)
        store.synchronize(game, self.stats)
        return store.selection(game, obs, legal)

    def score(self, sample, *, board):
        return self.score_batch([sample], board=board)

    def score_batch(self, samples, *, board):
        rows = max(len(s["order"]) for s in samples)
        options = max(len(s["actors" if board else "choices"]) for s in samples)
        lanes = 1 << (len(samples) - 1).bit_length()
        key = board, lanes
        stage = self.stages.get(key)
        if stage is None or rows > stage.capacities[0] or options > stage.capacities[1]:
            before = stage.capacities if stage is not None else (0, 0)
            row_step, option_step = (64, 16) if board else (64, 64)
            capacities = (
                max(before[0], (rows + row_step - 1) // row_step * row_step),
                max(before[1], (options + option_step - 1) // option_step * option_step),
            )
            stage = self.stages[key] = _Stage(self.model, self.device, capacities, board=board, lanes=lanes)
        with torch.cuda.device(self.device):
            stage.load_batch(samples)
            self.stats["controlBytes"] += stage.host_bytes.shape[1] * len(samples)
            if self.disabled_reason is None:
                try:
                    if stage.graph is None:
                        stage.capture()
                        self.captures += 1
                    stage.graph.replay()
                except RuntimeError as error:
                    if not isinstance(error, torch.OutOfMemoryError) and not any(
                        word in str(error).lower() for word in ("captur", "cudagraph", "not supported")
                    ):
                        raise
                    self.disabled_reason = str(error)
                    for allocated in self.stages.values():
                        allocated.graph = allocated.outputs = None
                    print(
                        f"CUDA graph unavailable. Continuing with resident tokens in eager CUDA. {error}",
                        file=sys.stderr,
                        flush=True,
                    )
            if self.disabled_reason is not None:
                first, second = stage.forward()
            else:
                first, second = stage.outputs
        first, second = first[:len(samples)], second[:len(samples)]
        if board:
            return first[:, :options], second
        groups = max(int(s["choices"][:, 1].max()) for s in samples) + 1
        return first[:, :options], second[:, :groups], stage.control["choices"][:len(samples), :options, 1]
