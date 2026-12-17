"""Prepare the next game's board while the current CUDA graph is running."""
from dataclasses import dataclass
from itertools import islice
from pathlib import Path
import sys

import torch

sys.path.append(str(Path(__file__).resolve().parents[1] / "TransformerCommon~"))
from rollout_dispatch import CUDA_BATCH_SIZE, CUDA_ROLLOUT_WORKERS, RolloutBatcher as _Dispatcher


@dataclass(frozen=True)
class MixedMode:
    noise: float


class BoardRequest(tuple):
    """One outstanding observation per game. Preparation never touches CUDA or RNG."""

    board = None

    def prepare(self):
        game, obs, legal, _ = self
        self.board = game.selection(obs, legal, units_only=True)


def _compiled(request):
    return isinstance(request, tuple) and getattr(request[0], "compiled", None) is not None


class RolloutBatcher(_Dispatcher):
    # A singleton can yield to a larger ready batch once, never twice.
    # No timer or minimum batch size: when only one group is ready it runs now.
    yielded = False

    def next_key(self):
        first = super().next_key()
        if not self.yielded and len(self.pending) > 1 and len(self.pending[first]) == 1:
            largest = max(self.pending, key=lambda key: len(self.pending[key]))
            if largest != first:
                self.yielded = True
                return largest
        self.yielded = False
        return first

    mixed_mode = None
    outstanding = None
    pipelined = 0

    def board_submitted(self):
        if self.outstanding is not None:
            self.pipelined += 1
            self.finish()

    def finish(self):
        # The board and local stages have separate pinned buffers. Retire the
        # previous local reply before any local stage can load another batch.
        if self.outstanding is None:
            return
        read, replies = self.outstanding
        self.outstanding = None
        try:
            results = read()
            if len(results) != len(replies):
                raise ValueError("Incomplete decision batch")
        except BaseException as error:
            for reply in replies:
                reply.set_exception(error)
        else:
            for reply, result in zip(replies, results, strict=True):
                reply.set_result(result)

    @torch.inference_mode()
    def run(self):
        while True:
            # Never wait for a new request when a game is waiting for us.
            if self.outstanding is not None and not self.pending:
                self.finish()
            with self.changed:
                self.changed.wait_for(lambda: self.closed or self.pending)
                if not self.pending:
                    return
                key = self.next_key()
                queue = self.pending.pop(key)
                # Workers may negotiate different input formats (e.g. mapping unavailable).
                # Keep FIFO order while ensuring each stage has a single input ABI.
                batch = [queue.popleft()]
                compiled = _compiled(batch[0][0])
                while queue and len(batch) < self.capacity and _compiled(queue[0][0]) == compiled:
                    batch.append(queue.popleft())
                if queue:
                    self.pending[key] = queue
            rollout, mode, _ = key
            requests, replies = zip(*batch)
            self.sizes[len(batch)] += 1
            try:
                if hasattr(type(rollout), "start_batch"):
                    if isinstance(mode, tuple):
                        self.finish()  # Skill destinations use the local stage directly.
                    read = rollout.start_batch(mode, requests, self.board_submitted)
                else:
                    self.finish()
                    results = rollout.decide_batch(mode, requests)
                    read = lambda results=results: results
            except BaseException as error:
                self.finish()
                for reply in replies:
                    reply.set_exception(error)
            else:
                self.outstanding = read, replies

    def prepare_ready(self):
        # Only the inference thread consumes requests. Producers can append while
        # selection runs, so those arrivals can still join the same forward pass.
        if not self.pending:
            return
        with self.changed:
            key = next(iter(self.pending))
            queue = self.pending[key]
            if not isinstance(queue[0][0], BoardRequest):
                return
            ready = list(islice(queue, self.capacity))
        for request, reply in ready:
            if request.board is None:
                try:
                    request.prepare()
                except BaseException as error:
                    with self.changed:
                        queue.remove((request, reply))
                        if not queue:
                            del self.pending[key]
                    reply.set_exception(error)
                else:
                    key[0].stats["boardsPreparedAhead"] += 1
