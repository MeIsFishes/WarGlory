"""Prepare the next game's board while the current CUDA graph is running."""
from itertools import islice
from pathlib import Path
import sys

sys.path.append(str(Path(__file__).resolve().parents[1] / "TransformerCommon~"))
from rollout_dispatch import CUDA_BATCH_SIZE, CUDA_ROLLOUT_WORKERS, RolloutBatcher as _Dispatcher


class BoardRequest(tuple):
    """One outstanding observation per game. Preparation never touches CUDA or RNG."""

    board = None

    def prepare(self):
        game, obs, legal, _ = self
        self.board = game.selection(obs, legal, units_only=True)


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
