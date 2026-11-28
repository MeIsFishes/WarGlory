"""Run the simulator's independent Node.js replay verifier."""
from collections import deque
import os
from pathlib import Path
import shutil
import subprocess

import orjson
from encoding import HISTORY_LENGTH, model_decision, unit_release

REWARD_VERSION = 3
LIVE_SCHEMA = 9
TRAINING_REPLAY_SCHEMAS = (5, 6, 7, 8, LIVE_SCHEMA)


def decision_steps(lines, initial):
    """Yield the exact pre-action history before consuming either player's next command."""
    releases = deque(maxlen=HISTORY_LENGTH)
    release_count = 0
    before = initial["observation"]
    skills = {(u["id"], a["id"]): a for u in initial["catalog"] for a in u["skills"]}
    for raw in lines:
        step = orjson.loads(raw)
        if step["type"] == "end":
            yield dict(before, recentReleases=tuple(releases), releaseCount=release_count), step
            return
        if step["type"] != "step" or step["before"] != before["revision"] or step["player"] != before["player"]:
            raise ValueError("Broken recorded decision boundary")
        yield dict(before, recentReleases=tuple(releases), releaseCount=release_count), step
        release = unit_release(before, step["action"], skills)
        if release is not None:
            releases.append(release)
            release_count += 1
        before = step["after"]
    raise ValueError("Missing terminal record")


def policy_command(before, action):
    cell = action["cell"]
    landing = next(u["cell"] for u in before["units"] if u["id"] == action["unit"]) if action["kind"] == "Skill" else cell
    return model_decision(action["kind"], action["unit"], landing, cell, action["skill"] or action["attack"], action["target"])


def verifier_node():
    name = os.environ.get("CROWN_VERIFY_NODE") or "node"
    executable = shutil.which(name)
    if executable is None:
        raise FileNotFoundError(f"Node.js is required for replay verification: {name}")
    return executable


def verify_files(files):
    command = [verifier_node(), str(Path(__file__).with_name("verify.mjs")), *map(str, files)]
    proc = subprocess.run(command, capture_output=True)
    if proc.returncode:
        message = proc.stderr.decode("utf8", errors="replace").strip()
        raise RuntimeError(f"Replay verification failed (exit {proc.returncode}). {message}")
    return [orjson.loads(line) for line in proc.stdout.splitlines()]


def verify_matches(folder, matches):
    output = []
    for start in range(0, len(matches), 24):
        group = matches[start:start+24]
        files = [folder / f"side-{m['side']}" / f"episode-{m['seed']}.jsonl.gz" for m in group]
        for match, file, row in zip(group, files, verify_files(files), strict=True):
            if any(row[k] != match[k] for k in ("seed", "status", "winner", "actions", "rewards")):
                raise ValueError("Verified trace disagrees with rollout summary")
            if row.get("trainingRewardVersion") != REWARD_VERSION:
                raise ValueError("No verified per-decision kill rewards for this replay schema")
            match["recordedRewards"] = match["rewards"]
            match["rewards"] = row["trainingRewards"]
            match["terminalRewards"] = row["terminalRewards"]
            match["stepRewards"] = row["stepRewards"]
            match["recordedSchema"] = row["schema"]
            row.update(file=file.relative_to(folder).as_posix(), modelSide=match["side"])
            output.append(orjson.dumps(row))
    (folder / "verified.jsonl").write_bytes(b"\n".join(output)+b"\n")


def discard_match_replays(folder):
    folder = folder.resolve(strict=True)
    for side in ("side-0", "side-1"):
        directory = folder / side
        if directory.resolve().parent != folder:
            raise ValueError(f"Replay directory is outside the match output: {directory}")
        for episode in directory.glob("episode-*.jsonl.gz"):
            episode.unlink()
    (folder / "sampling.jsonl.gz").unlink(missing_ok=True)
