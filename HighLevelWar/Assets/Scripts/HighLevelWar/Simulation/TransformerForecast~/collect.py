"""Collect a version-matched batch of teacher games and audit each trajectory with the simulator verifier."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import gzip
import hashlib
from pathlib import Path
import subprocess
import time

import orjson

from prepare import atomic_json
from replay import REWARD_VERSION, TRAINING_REPLAY_SCHEMAS, verify_files


def generate(job):
    player, folder, seeds = job
    first, last = seeds[0], seeds[-1]
    log = folder / "audit" / "logs" / f"seeds-{first}-{last}.log"
    args = [str(player), "-batchmode", "-nographics", "-job-worker-count", "1", "-logFile", str(log),
            "--seed", str(first), "--episodes", str(len(seeds)), "--zone-size", "7", "--protected-rounds", "3",
            "--output", str(folder / "episodes")]
    subprocess.run(args, cwd=player.parent, creationflags=subprocess.CREATE_NO_WINDOW, check=True)


def audit(job):
    folder, build, seeds = job
    files = [folder / "episodes" / f"episode-{s}.jsonl.gz" for s in seeds]
    data = verify_files(files)
    for row, file, seed in zip(data, files, seeds, strict=True):
        with gzip.open(file, "rb") as trace:
            header, initial = orjson.loads(next(trace)), orjson.loads(next(trace))
        if (header["seed"] != seed or header["build"] != build or header.get("policy") is not None or
                row["seed"] != seed or row["status"] != "completed" or row["schema"] not in TRAINING_REPLAY_SCHEMAS or
                row.get("trainingRewardVersion") != REWARD_VERSION or row["trainingRewards"] is None or
                row["zoneSize"] != 7 or row["protectedRounds"] != 3 or row["requiredOpponentTurns"] != 2 or
                initial["armyBudgetRange"] != dict(min=1500, max=2000, maxDifference=100)):
            raise ValueError(f"Incompatible or incomplete teacher game at {file}")
        row.update(file=file.name, sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    return data


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("player", type=Path)
    cli.add_argument("output", type=Path)
    cli.add_argument("--reference", type=Path, required=True, help="Required simulation-build.json")
    cli.add_argument("--seed", type=int, required=True)
    cli.add_argument("--games", type=int, required=True)
    cli.add_argument("--workers", type=int, default=10)
    cli.add_argument("--audit-only", action="store_true", help="Verify existing games in the output directory")
    args = cli.parse_args()
    player, folder = args.player.resolve(strict=True), args.output.resolve()
    if min(args.games, args.workers) < 1 or not 0 <= args.seed <= 2**31 - args.games:
        cli.error("Invalid worker count or seed range")
    build = orjson.loads(player.with_name("simulation-build.json").read_bytes())
    if build != orjson.loads(args.reference.read_bytes()):
        raise ValueError("Teacher Player differs from the reference dataset")
    seeds = list(range(args.seed, args.seed + args.games))
    episodes, records = folder / "episodes", folder / "audit"
    started = time.monotonic()
    if not args.audit_only:
        folder.mkdir(parents=True, exist_ok=True)
        if any(folder.iterdir()):
            raise FileExistsError("A new run requires an empty directory")
        episodes.mkdir()
        (records / "logs").mkdir(parents=True)
        atomic_json(records / "simulation-build.json", build)
        chunk = (len(seeds) + args.workers - 1) // args.workers
        with ThreadPoolExecutor(max_workers=args.workers) as pool:
            jobs = [(player, folder, seeds[i:i+chunk]) for i in range(0, len(seeds), chunk)]
            atomic_json(records / "launch.json", dict(first=seeds[0], last=seeds[-1], games=len(seeds),
                                                       workers=len(jobs), buildGuid=build["buildGuid"]))
            list(pool.map(generate, jobs))
        print(f"Generated {len(seeds)} teacher games in {time.monotonic()-started:.1f}s", flush=True)
    if (len(list(episodes.iterdir())) != args.games or
            orjson.loads((records / "simulation-build.json").read_bytes()) != build):
        raise ValueError("Expected one complete file per requested seed and the matching build manifest")
    jobs = [(folder, build, seeds[i:i+32]) for i in range(0, len(seeds), 32)]
    with ThreadPoolExecutor(max_workers=min(args.workers, 8)) as pool:
        index = []
        for group in pool.map(audit, jobs):
            index.extend(group)
            if len(index) % 1024 == 0:
                print(f"Verified {len(index)}/{len(seeds)} games", flush=True)
    index_tmp = records / "episodes-index.jsonl.tmp"
    index_tmp.write_bytes(b"".join(orjson.dumps(row) + b"\n" for row in index))
    index_tmp.replace(records / "episodes-index.jsonl")
    summary = dict(buildGuid=build["buildGuid"], completed=len(index), firstSeed=seeds[0], lastSeed=seeds[-1],
                   commands=sum(row["actions"] for row in index), gzipBytes=sum(row["gzipBytes"] for row in index),
                   meanRounds=sum(row["roundsStarted"] for row in index)/len(index))
    atomic_json(records / "summary.json", summary)
    print(orjson.dumps(summary).decode(), flush=True)


if __name__ == "__main__":
    main()
