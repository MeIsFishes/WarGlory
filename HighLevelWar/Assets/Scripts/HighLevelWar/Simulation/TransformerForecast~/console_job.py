"""Run training independently of the desktop console and persist its progress."""
from contextlib import redirect_stderr, redirect_stdout
import json
import os
from pathlib import Path
import sys
import time
import traceback

TERMINAL_PHASES = {"finished", "stopped", "failed"}


def publish_status(folder, status):
    temporary = folder / "status.tmp"
    destination = folder / "status.json"
    payload = json.dumps(status, ensure_ascii=False, allow_nan=False)
    for delay in (0., 0.01, 0.025, 0.05):
        if delay:
            time.sleep(delay)
        try:
            temporary.write_text(payload, encoding="utf8")
            temporary.replace(destination)
            return True
        except PermissionError:
            # Windows can reject replacement while another process has the previous snapshot open.
            continue
    if status["phase"] in TERMINAL_PHASES:
        # Preserve the outcome even if a reader is still holding status.json.
        terminal = folder / "status-terminal.tmp"
        terminal.write_text(payload, encoding="utf8")
        terminal.replace(folder / "status-terminal.json")
        return True
    return False


def imitate(arguments, folder, report, should_stop):
    from prepare import main as prepare
    from train import main as train

    source = Path(arguments[0])
    cache = source
    if not (source / "manifest.json").is_file():
        cache = folder / "imitation-cache"
        index = source / "audit" / "episodes-index.jsonl"
        with index.open("rb") as lines:
            games = sum(1 for line in lines if line.strip())
        prepare([str(source), str(cache), "--dev-games", str(min(200, max(1, games // 10)))], report)
    if should_stop():
        return "stopped"
    return train([str(cache), *arguments[1:]], report, should_stop)


def execute(folder):
    status = {"phase": "starting", "pid": os.getpid()}
    last_write = 0.
    status_locked = False
    def report(phase, *, transient=False, **fields):
        nonlocal last_write, status_locked
        status.update(fields, phase=phase)
        now = time.monotonic()
        if transient and now - last_write < 0.5:
            return
        last_write = now
        published = publish_status(folder, status)
        if not published and not status_locked:
            print("Progress snapshot is locked; training continues and the next update will retry.", flush=True)
        status_locked = not published

    with (folder / "console.log").open("w", encoding="utf8", buffering=1) as log, redirect_stdout(log), redirect_stderr(log):
        try:
            report("starting")
            request = json.loads((folder / "arguments.json").read_text(encoding="utf-8-sig"))
            kind, arguments = ("ppo", request) if isinstance(request, list) else (request["kind"], request["args"])
            should_stop = (folder / "stop").exists
            if kind == "ppo":
                from ppo import main
                phase = main(arguments, report, should_stop)
            elif kind == "imitation":
                phase = imitate(arguments, folder, report, should_stop)
            elif kind == "evaluation":
                from infer import main
                phase = main(arguments, report)
            else:
                raise ValueError(f"Unknown console task: {kind}")
            report(phase)
        except (Exception, SystemExit) as exc:
            traceback.print_exc()
            report("failed", error=str(exc) or type(exc).__name__)
            return 1
    return 0


if __name__ == "__main__":
    sys.exit(execute(Path(sys.argv[1]).resolve(strict=True)))
