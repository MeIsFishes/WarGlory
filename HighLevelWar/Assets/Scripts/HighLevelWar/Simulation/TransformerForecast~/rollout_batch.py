"""Expose the shared inference dispatcher to forecast self-play scripts."""
from pathlib import Path
import sys

sys.path.append(str(Path(__file__).resolve().parents[1] / "TransformerCommon~"))
from rollout_dispatch import CUDA_BATCH_SIZE, CUDA_ROLLOUT_WORKERS, RolloutBatcher
