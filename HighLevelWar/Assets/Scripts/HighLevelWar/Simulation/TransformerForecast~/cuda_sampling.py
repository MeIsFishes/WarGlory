"""Optional CUDA rollout sampling for independent per-game PyTorch generators."""
from functools import lru_cache
import os
import sys

import torch


# For short float32 exponential_ calls PyTorch consumes the first word of a
# Philox4x32-10 block per candidate and advances the generator by four words.
# Use a second plane for the following release draw. The state table is pinned,
# like the other graph inputs, and is not rewritten until the reply is ready.
_LIMIT = 2048
_SOURCE = r"""
extern "C" __global__ void draws(const unsigned long long *states, float *first, float *second, int n) {
    int lane = blockIdx.y;
    int slot = blockIdx.x * blockDim.x + threadIdx.x;
    if (slot >= n) return;
    unsigned long long seed = states[2*lane];
    unsigned long long offset = states[2*lane+1] / 4 + blockIdx.z;
    unsigned a = offset, b = offset >> 32, c = slot, d = 0;
    unsigned k = seed, h = seed >> 32;
    #pragma unroll
    for (int r = 0; r < 10; r++) {
        unsigned p = __umulhi(0xD2511F53U, a) ^ d ^ h;
        unsigned q = __umulhi(0xCD9E8D57U, c) ^ b ^ k;
        b = 0xCD9E8D57U * c;
        d = 0xD2511F53U * a;
        a = q;
        c = p;
        k += 0x9E3779B9U;
        h += 0xBB67AE85U;
    }
    float u = float(a) * 0x1p-32f + 0x1p-33f;
    (blockIdx.z ? second : first)[lane*n + slot] = u >= 1.f-0x1p-24f ? 0x1p-24f : -__logf(u);
}
"""


def _submit(kernel, states, first, second):
    batch, n = first.shape
    kernel(grid=((n + 127) // 128, batch, 1 if second is None else 2), block=(128, 1, 1),
           args=[states, first, first if second is None else second, n])


@lru_cache(None)
def _verified_kernel(device):
    # NVRTC availability, the generator mapping and CUDA math vary by build.
    # Check on disposable streams of random numbers before advancing a game.
    try:
        with torch.cuda.device(device):
            kernel = torch.cuda._compile_kernel(_SOURCE, "draws")
            seeds = [0, 1741, 2**63 + 137, 2**64 - 3]
            generators = [torch.Generator(device=device).manual_seed(seed) for seed in seeds]
            states = torch.zeros((len(seeds), 2), dtype=torch.uint64, pin_memory=True)
            first = torch.empty((len(seeds), _LIMIT), device=device, dtype=torch.float32)
            second = torch.empty_like(first)
            for n in (1, 13, 256, 531, _LIMIT):
                for i, gen in enumerate(generators):
                    states.numpy()[i] = gen.initial_seed(), gen.get_offset()
                _submit(kernel, states, first, second)
                for draw in (first, second):
                    expected = torch.stack([torch.empty(n, device=device, dtype=torch.float32).exponential_(1, generator=g)
                                            for g in generators])
                    if not torch.equal(draw[:, :n], expected):
                        raise ValueError("PyTorch exponential samples differ")
                if any(g.get_offset() != int(states.numpy()[i, 1]) + 8 for i, g in enumerate(generators)):
                    raise ValueError("PyTorch generator offset differs")
            return kernel
    except (AttributeError, ImportError, OSError, RuntimeError, ValueError) as error:
        print(f"Using per-game PyTorch sampling: {error}", file=sys.stderr, flush=True)
        return None


class BatchDraws:
    def __init__(self, kernel, batch):
        self.kernel = kernel
        self.states = torch.zeros((batch, 2), dtype=torch.uint64, pin_memory=True)
        self.rows = self.states.numpy()

    def reserve(self, lane, generator, board):
        offset = generator.get_offset()
        self.rows[lane] = generator.initial_seed(), offset
        generator.set_offset(offset + (4 if board else 8))

    def submit(self, first, second):
        _submit(self.kernel, self.states, first, second)


def batch_draws(device, batch, options):
    if os.environ.get("CROWN_BATCHED_SAMPLING") == "1" and options <= _LIMIT and not torch.version.hip:
        kernel = _verified_kernel(device)
        if kernel is not None:
            return BatchDraws(kernel, batch)
    return None
