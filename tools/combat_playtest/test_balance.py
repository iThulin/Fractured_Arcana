"""Regression checks for balance reports and the frozen playtest reference."""
import contextlib
import io
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

import balance
import run


class BalanceChecks(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)

    def batch(self, name, fingerprint="first"):
        folder = self.root / name
        folder.mkdir()
        case = dict(run.DEFAULTS)
        run.save(folder / "manifest.json", dict(suite=name, cases=[case, case], revision="abc",
                                             started="20261222", fingerprint=fingerprint, engine="4.8"))
        run.save(folder / "000001.json", dict(case, number=1, outcome="Victory", rounds=2,
                                              actions=[dict(action="move", round=1)]))
        return folder

    def test_snapshot_preserves_missing_inputs_and_order(self):
        folder = self.batch("pairs")
        run.save(self.root / "inputs.json", dict(pairs=[run.DEFAULTS]*2, circuit=[run.DEFAULTS]))
        report = balance.collect(self.root)
        self.assertEqual([r["outcome"] for r in report["cases"]], ["Victory", "Pending", "Pending"])
        self.assertEqual(report["cases"][0]["fights"][0]["moveActions"], 1)
        self.assertEqual(balance.plans(report), run.read(self.root / "inputs.json"))
        self.assertEqual(balance.collect(folder)["locations"], {"pairs": "."})
        with self.assertRaisesRegex(ValueError, "pending"):
            balance.freeze(self.root / "incomplete.json.gz", report)

    def test_rejects_mixing_and_manifest_mismatch(self):
        folder = self.batch("one")
        self.batch("two", "other")
        with self.assertRaisesRegex(ValueError, "Different builds"):
            balance.collect(self.root)
        run.save(folder / "000002.json", dict(run.DEFAULTS, number=2, seed=2, outcome="Error"))
        with self.assertRaisesRegex(ValueError, "manifest"):
            balance.collect(folder)

    def test_unsafe_names_and_targets(self):
        for name in ("../outside", "", "a/b"):
            with self.assertRaises(ValueError):
                balance.check_name(name)
        target = self.root / "target.json"
        for bad in (dict(injury=[12, 3]), dict(minSample=False), dict(extraction=[0, 110])):
            run.save(target, dict(run.read(balance.TARGETS), **bad))
            with self.assertRaises(ValueError):
                balance.read_targets(target)

    def test_safe_inline_data_and_round_trip(self):
        folder = self.batch("pairs")
        message = "</script><script>alert(1)</script>"
        run.save(folder / "000002.json", dict(run.DEFAULTS, number=2, outcome="Error", reason=message))
        report = balance.collect(folder)
        frozen = self.root / "reference.json.gz"
        balance.freeze(frozen, report)
        with self.assertRaises(FileExistsError):
            balance.freeze(frozen, report)
        loaded = balance.read_snapshot(frozen)
        self.assertEqual(loaded["cases"], report["cases"])
        with contextlib.redirect_stdout(io.StringIO()):
            balance.render(folder, report, loaded, balance.read_targets(balance.TARGETS))
        self.assertNotIn(message, (folder / "dashboard.html").read_text())
        self.assertEqual(report, balance.read_snapshot(folder / "snapshot.json"))

    def test_archived_baseline_can_be_viewed_and_replayed(self):
        archive = balance.read_snapshot(balance.REFERENCE)
        self.assertEqual(len(archive["cases"]), 496)
        self.assertEqual(sum(c["outcome"] == "Limit" for c in archive["cases"]), 14)
        self.assertEqual(len({m["fingerprint"] for m in archive["meta"].values()}), 1)
        output = self.root / "viewer"
        with patch.object(sys, "argv", ["balance.py", "reference", str(output)]), contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(balance.main(), 0)
        self.assertEqual(balance.collect(output)["cases"], archive["cases"])
        for name, inputs in balance.plans(archive).items():
            self.assertEqual(run.read(output / name / "manifest.json")["cases"], inputs)
            self.assertEqual(run.expand(inputs, 1), inputs)

    def test_selected_replay_survives_interruption(self):
        output = self.root / "after"
        argv = ["balance.py", "run", str(output), "--replay", str(balance.REFERENCE),
                "--suite", "guild", "--suite", "growth"]
        with patch.object(sys, "argv", argv), patch.object(subprocess, "run", side_effect=KeyboardInterrupt):
            with self.assertRaises(KeyboardInterrupt):
                balance.main()
        before = balance.read_snapshot(output / "before.json")
        self.assertEqual(set(before["meta"]), {"growth", "guild"})
        self.assertEqual(len(before["cases"]), 28)
        self.assertEqual(balance.plans(before), run.read(output / "inputs.json"))

    def test_unknown_suite_rejected_before_launch(self):
        output = self.root / "after"
        argv = ["balance.py", "run", str(output), "--replay", str(balance.REFERENCE), "--suite", "unknown"]
        with patch.object(sys, "argv", argv), contextlib.redirect_stderr(io.StringIO()) as err:
            with self.assertRaises(SystemExit):
                balance.main()
        self.assertIn("Unknown suites", err.getvalue())
        self.assertFalse(output.exists())

    @unittest.skipUnless(shutil.which("node"), "Node is optional for dashboard checks")
    def test_display_calculations(self):
        script = balance.HERE / "test_balance.js"
        subprocess.run(["node", str(script)], check=True)
