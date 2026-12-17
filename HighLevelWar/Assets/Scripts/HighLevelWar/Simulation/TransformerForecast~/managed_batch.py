"""Windows CUDA rollout bridge. No simulator changes or per-process GPU contexts."""
import ctypes
from functools import lru_cache
import hashlib
import os
from pathlib import Path
import struct
import subprocess
import sys
import tempfile

import numpy as np
import torch

from encoding import FEATURES, RADIUS, TERRAIN_COLUMNS


def _compile(source):
    compiler = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    cache = Path.home() / ".cache/highlevelwar-point-ai/batches"
    path = cache / ("RolloutBatch-" + hashlib.sha256(source.read_bytes()).hexdigest() + ".dll")
    if not path.exists():
        cache.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=cache) as tmp:
            target = Path(tmp) / path.name
            subprocess.run([str(compiler), "/nologo", "/target:library", "/optimize+", "/out:" + str(target),
                            str(source)], check=True, creationflags=subprocess.CREATE_NO_WINDOW)
            try:
                target.rename(path)
            except FileExistsError:
                pass  # Another training process compiled the same source.
    return path


@lru_cache(None)
def backend():
    if sys.platform != "win32" or struct.calcsize("P") != 8:
        return None
    try:
        return ManagedBatch()
    except (ImportError, OSError, RuntimeError, subprocess.CalledProcessError, AttributeError) as error:
        print(f"C# batching unavailable, using Python inputs: {error}", file=sys.stderr, flush=True)
        return None


class ManagedBatch:
    fields = ("tokens", "features", "sampled", "count", "actor_rows", "selectable", "present",
              "lookup", "query", "choices", "geometry", "valid", "effects", "effect_features", "actor_logp")

    def __init__(self):
        import clr_loader
        if FEATURES != 40 or RADIUS != 10 or len(TERRAIN_COLUMNS) != 8:
            raise RuntimeError("Unsupported input layout")
        self.runtime = clr_loader.get_netfx()
        assembly = self.runtime.get_assembly(_compile(Path(__file__).resolve().with_name("RolloutBatch.cs")))
        # clr-loader resolves the bootstrap once. All long-lived callbacks are
        # owned by static delegates in the assembly, including across CLR GCs.
        pointers = bytearray(32)
        if assembly.get_function("Crown.Training.Batch", "Bind")(pointers):
            raise RuntimeError("Could not bind rollout entry points")
        from cffi import FFI
        self.ffi = FFI()
        self.prepare_batch, self.set_layout, self.fill_batch, self.upload_batch = (
            self.ffi.cast("int(*)(void *, int)", address) for address in struct.unpack("<4Q", pointers)
        )
        self.copy = None
        dll = Path(torch.__file__).parent / "lib" / "cudart64_12.dll"
        if dll.exists() and torch.version.cuda and torch.version.cuda.startswith("12."):
            self.cuda = ctypes.WinDLL(str(dll))
            self.copy = ctypes.cast(self.cuda.cudaMemcpyAsync, ctypes.c_void_p).value

    def call(self, function, data):
        buffer = self.ffi.from_buffer("char[]", data)
        return function(buffer, len(buffer))

    def prepare(self, items):
        # Send one batch, in lane order. Descriptors and snapshots are immutable
        # until this call returns. The CLR overwrites the prefix with exact sizes.
        batch = bytearray(struct.pack("<i", len(items)))
        for sample, generator, logp in items:
            kind, payload = sample["packet"]
            batch.extend(struct.pack("<iiif", 12 + len(payload), kind, generator is not None, logp))
            batch.extend(payload)
        if self.call(self.prepare_batch, batch):
            raise ValueError("Invalid C# rollout batch")
        return list(struct.iter_unpack("<5i", memoryview(batch)[:20*len(items)]))

    def layout(self, stage):
        # Query the actual layouts chosen by PyTorch, including alignment gaps.
        inputs = stage.inputs[0]
        base = stage.host.data_ptr()
        offsets = [inputs[k].ctypes.data - base if k in inputs else -1 for k in self.fields]
        first = int(stage.slots[0, 0]) if stage.dynamic else 0
        return struct.pack("<21i", stage.host.stride(0), *stage.capacities, stage.dynamic, first, *offsets)

    def fill(self, stage):
        if stage.managed_layout is None:
            stage.managed_layout = self.layout(stage)
        if self.call(self.set_layout, stage.managed_layout) or self.call(self.fill_batch, stage.host_bytes):
            raise RuntimeError("C# pinned batch packing failed")

    def upload(self, stage):
        # Only this trusted, process-local call contains tensor addresses.
        stream = torch.cuda.current_stream(stage.device.device)
        data = struct.pack("<5Q", self.copy, stage.device.data_ptr(), stage.host.data_ptr(),
                           stage.host.numel(), stream.cuda_stream)
        code = self.call(self.upload_batch, data)
        if code:
            raise RuntimeError(f"C# CUDA input upload failed ({code})")


def _ints(values):
    return struct.pack(f"<{len(values)}i", *values)


class BatchGame:
    """Per-game topology and wire metadata. C# constructs both model stages."""

    def __init__(self, game):
        self.width, self.height = game.width, game.height
        self.catalog, self.vocab = game.catalog, game.vocab
        self.terrain = game.terrain_kinds.astype(np.uint8).tobytes()
        self.revision = game.revision
        self.units = dict(game.units)
        self.topology = None
        self.pending = None

    def rebuild(self):
        layout = [len(self.units)]
        self.frame_bytes = 8 * len(self.units)
        self.ids = [[0], [0]]
        self.modes = {}
        for key in sorted(self.units):
            unit = self.units[key]
            definition = self.catalog[unit["type"]]
            side = unit["side"]
            if side >= 0:
                self.ids[side].append(key)
            names = [self.vocab["<unit>"]]
            modes = self.modes[key] = {}
            for attack in unit["attacks"]:
                modes["attack", attack["id"]] = len(names)
                names.append(self.vocab["<attack>"])
            for skill in unit["Skills"]:
                modes["skill", skill["Id"]] = len(names)
                names.append(self.vocab["skill/" + skill["Id"]])
            self.frame_bytes += len(names) * FEATURES * 2
            layout.extend((key, side, definition.get("FootprintWidth", 1), definition.get("FootprintHeight", 1),
                           len(names), *names))
        self.topology = _ints(layout)

    def selection(self, obs, legal, data):
        if obs["revision"] != self.revision:
            if obs["baseRevision"] != self.revision:
                raise ValueError("Missing simulator revision")
            for key in obs["removedUnits"]:
                if self.units.pop(key, None) is not None:
                    self.topology = None
            for unit in obs["changedUnits"]:
                self.units[unit["id"]] = unit
                self.topology = None
            self.revision = obs["revision"]
        if self.topology is None:
            self.rebuild()
        if len(data) != self.frame_bytes:
            raise ValueError("Invalid simulator model row size")
        side = obs["player"]
        self.common = struct.pack("<3i", self.width, self.height, side) + self.topology + data
        actors = legal["actors"]
        self.pending = None
        payload = self.common + _ints((legal["endTurn"], len(actors), *actors))
        return dict(packet=(0, payload)), self.ids[side]

    def local(self, rows):
        unit, slot, refs = rows.unit, rows.slot, rows.refs
        rows.modes = self.modes[unit]
        prefix = self.common + struct.pack("<2i", unit, slot) + self.terrain
        header = _ints((len(rows.choices), len(rows.effects), rows.groups, len(refs), *refs))
        self.pending = self.revision, unit, prefix, refs
        return dict(packet=(1, prefix + header + rows.block)), rows

    def destinations(self, revision, unit, mode, source, points):
        if not self.pending or self.pending[:2] != (revision, unit) or not points:
            raise ValueError("Stale destination request")
        _, _, prefix, refs = self.pending
        offset = self.modes[unit]["skill", mode]
        return dict(packet=(2, prefix + _ints((len(points), 0, 1, len(refs), *refs, offset, source, *points))))
