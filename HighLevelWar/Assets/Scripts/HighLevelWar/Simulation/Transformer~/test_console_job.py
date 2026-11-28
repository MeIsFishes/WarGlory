"""Regression cases for Windows progress-file contention."""
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from console_job import execute, publish_status


class StatusPublicationTest(unittest.TestCase):
    def test_retries_atomic_replace(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            replace = Path.replace
            attempts = 0

            def replace_once_locked(path, destination):
                nonlocal attempts
                attempts += 1
                if attempts == 1:
                    raise PermissionError("status file is open")
                return replace(path, destination)

            with patch.object(Path, "replace", replace_once_locked), patch("console_job.time.sleep"):
                self.assertTrue(publish_status(root, {"phase": "playing", "gameDecisions": 11}))

            self.assertEqual(attempts, 2)
            self.assertEqual(json.loads((root / "status.json").read_bytes())["gameDecisions"], 11)

    def test_locked_progress_does_not_interrupt_training_and_completion_is_saved(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "arguments.json").write_text("[]", encoding="utf8")
            replace = Path.replace

            def replace_while_reading(path, destination):
                if destination.name == "status.json":
                    raise PermissionError("status file is open")
                return replace(path, destination)

            def train(arguments, report, should_stop):
                report("playing", gameDecisions=16)
                report("saved", savedGeneration=6, savedGames=144)
                return "finished"

            with (patch("ppo.main", side_effect=train), patch.object(Path, "replace", replace_while_reading),
                  patch("console_job.time.sleep")):
                self.assertEqual(execute(root), 0)

            terminal = json.loads((root / "status-terminal.json").read_bytes())
            self.assertEqual((terminal["phase"], terminal["savedGeneration"], terminal["savedGames"]),
                             ("finished", 6, 144))
            self.assertEqual((root / "console.log").read_text(encoding="utf8").count("snapshot is locked"), 1)


if __name__ == "__main__":
    unittest.main()
