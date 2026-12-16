"""Dispatch ready requests from independent games by policy, decision stage and board size."""
from collections import Counter, defaultdict, deque
from concurrent.futures import Future
from threading import Condition, Thread

import torch


CUDA_ROLLOUT_WORKERS = 16
CUDA_BATCH_SIZE = 16


class RolloutBatcher:
    def __init__(self, capacity):
        self.capacity = capacity
        self.pending = defaultdict(deque)
        self.changed = Condition()
        self.closed = False
        self.thread = Thread(target=self.run, name="rollout inference")
        self.sizes = Counter()

    def __enter__(self):
        self.thread.start()
        return self

    def __exit__(self, *exc):
        with self.changed:
            self.closed = True
            self.changed.notify_all()
        self.thread.join()

    def submit(self, rollout, mode, request):
        key = rollout, mode, len(request[0].terrain)
        reply = Future()
        with self.changed:
            if self.closed:
                raise RuntimeError("The rollout queue is closed")
            self.pending[key].append((request, reply))
            self.changed.notify()
        return reply.result()

    def next_key(self):
        return next(iter(self.pending))

    @torch.inference_mode()
    def run(self):
        while True:
            with self.changed:
                self.changed.wait_for(lambda: self.closed or self.pending)
                if not self.pending:
                    return
                # Serve even a single request immediately. A busy policy with leftovers
                # goes to the back so the other side can make progress.
                key = self.next_key()
                queue = self.pending.pop(key)
                batch = [queue.popleft() for _ in range(min(self.capacity, len(queue)))]
                if queue:
                    self.pending[key] = queue
            rollout, mode, _ = key
            requests, replies = zip(*batch)
            self.sizes[len(batch)] += 1
            try:
                results = rollout.decide_batch(mode, requests)
                if len(results) != len(replies):
                    raise ValueError("Incomplete decision batch")
            except BaseException as error:
                for reply in replies:
                    reply.set_exception(error)
            else:
                for reply, result in zip(replies, results, strict=True):
                    reply.set_result(result)
