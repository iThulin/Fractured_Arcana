"""Runner checks that do not need a built game or write a player profile."""
import contextlib
import csv
import io
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

import compare
import ledger
import run


class Plans(unittest.TestCase):
    def test_suites_and_stable_order(self):
        plans = run.read(run.HERE / "suites.json")
        for name, blocks in plans.items():
            with self.subTest(name=name):
                cases = run.expand(blocks, 1)
                self.assertEqual(cases, run.expand(cases, 1))
        self.assertEqual(len(run.expand(plans["circuit"], 1)), 12)
        party = sorted(p.stem for p in (run.ROOT / "Data/Companions").glob("*.json"))
        self.assertEqual([c["companion"] for c in run.expand([{"companion": "*"}], 1)], party)

    def test_bulk_shuffles_are_distinct(self):
        rows = run.expand([{"shuffle": [11, 23, 37], "seed": [1, 3]}], 500)
        self.assertEqual(len({(r["seed"], r["shuffle"]) for r in rows}), 3000)
        self.assertEqual(run.expand([{}], 2)[1]["shuffle"], 12)

    def test_invalid_inputs(self):
        for block in ({"seed": 0}, {"seed": True}, {"seed": 2 ** 31}, {"map": "missing"},
                      {"school": []}, {"companion": "missing"}, {"approach": "random"},
                      {"roundLimit": 0}, {"difficulty": 4}, {"shufle": 2}, {"roster": "../foo"},
                      {"shuffle": 2 ** 31 - 1}, {"approach": "close", "seed": 3},
                      {"follow": [{"map": "missing"}]}, {"follow": [{"map": "quarry_clear", "seed": [1]}]}):
            with self.subTest(block=block), self.assertRaises(ValueError):
                run.expand([block], 2)


class Reports(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.folder = Path(temp.name)

    def result(self, number=1, outcome="Victory", **extra):
        return dict(dict(run.DEFAULTS, number=number, outcome=outcome, rounds=3, wizardHp=11,
                         companionHp=4, kills=2, breaches=0, seconds=1, reason="Objective"), **extra)

    def test_summary_denominator(self):
        rows = [self.result(outcome=x) for x in (*run.FINISHED, "Error", "Timeout", "Limit")]
        total = run.summarize(rows)
        self.assertEqual((total["completed"], total["incomplete"], total["winRate"]), (4, 3, 0.25))
        self.assertEqual(total["stopped"], 1)
        self.assertEqual(run.summarize(rows[-3:])["winRate"], "")

    def test_timeout_profile_cleanup_and_log(self):
        def timeout(command, **kwargs):
            env = kwargs["env"]
            self.home = Path(env["FA_PLAYTEST_HOME"])
            self.assertEqual(env["HOME"], str(self.home))
            self.assertEqual(run.read(self.home / "case.json"), run.DEFAULTS)
            self.assertIn("--headless", command)
            raise subprocess.TimeoutExpired(command, 1)

        with patch.object(subprocess, "run", side_effect=timeout):
            row = run.run_case("godot", self.folder, 1, run.DEFAULTS, 1, False)
        self.assertEqual(row["outcome"], "Timeout")
        self.assertTrue((self.folder / "000001.log").exists())
        self.assertFalse(self.home.exists())

    def test_duplicate_result_rejected(self):
        def duplicate(command, **kwargs):
            home = Path(kwargs["env"]["FA_PLAYTEST_HOME"])
            run.save(home / "report.json", self.result(turns=[{}], actions=[], completions=2))
            kwargs["stdout"].write("[Outcome] A\n[Outcome] B\n")
            return subprocess.CompletedProcess(command, 0)

        with patch.object(subprocess, "run", side_effect=duplicate):
            row = run.run_case("godot", self.folder, 1, run.DEFAULTS, 10, False)
        self.assertEqual(row["outcome"], "Error")

    def test_route_carries_hp_and_stops_before_next_stage(self):
        case = dict(run.DEFAULTS, follow=[{"map": "village_square"}, {"map": "oldgrowth_capture"}])
        with patch.object(run, "fight", side_effect=[self.result(), self.result(companionHp=0)]) as play:
            row = run.run_case("godot", self.folder, 1, case, 10, False)
        second = play.call_args.args[3]
        self.assertEqual((second["wizardStart"], second["companionStart"], second["shuffle"]), (11, 4, 12))
        self.assertEqual((row["outcome"], row["played"], row["rounds"]), ("Stopped", 2, 6))
        run.export(self.folder, {1: row})
        with (self.folder / "stages.csv").open() as stages:
            self.assertEqual([r["outcome"] for r in csv.DictReader(stages)], ["Victory", "Victory"])

    def test_resume_and_build_guard(self):
        run.save(self.folder / "manifest.json", dict(cases=[run.DEFAULTS, run.DEFAULTS], suite="saved",
                                                    engine="4.8.mono", fingerprint="v1"))
        run.save(self.folder / "000001.json", self.result())
        run.save(self.folder / "000002.json", self.result(2, "Timeout"))
        with patch.object(sys, "argv", ["run.py", "--resume", str(self.folder)]), \
                patch.object(run, "engine_path", return_value="test"), \
                patch.object(subprocess, "check_output", return_value="4.8.mono"), \
                patch.object(run, "fingerprint", return_value="v1") as fingerprint, \
                patch.object(run, "run_case", return_value=self.result(2)) as play, \
                contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO()):
            self.assertEqual(run.main(), 0)
            play.assert_called_once()
            self.assertEqual(play.call_args.args[2], 2)
            fingerprint.return_value = "v2"
            with self.assertRaises(SystemExit) as error:
                run.main()
            self.assertEqual(error.exception.code, 2)
            play.assert_called_once()

    def test_compare_reordered_and_unfinished_cases(self):
        before, after = self.folder / "first", self.folder / "second"
        for folder, seeds in ((before, [1, 2, 3]), (after, [3, 1])):
            folder.mkdir()
            cases = run.expand([{"seed": seeds}], 1)
            run.save(folder / "manifest.json", {"cases": cases})
            for i, case in enumerate(cases, 1):
                if folder == after and case["seed"] == 3:
                    continue
                run.save(folder / f"{i:06d}.json", self.result(i, "Victory" if folder == after else "Defeat", **case))
        totals, details = compare.compare(compare.load_batch(before), compare.load_batch(after))
        self.assertEqual(totals["winsGained"], 1)
        self.assertEqual((totals["incomplete"], totals["unmatchedBefore"]), (1, 1))
        self.assertEqual((details[0]["before"], details[0]["after"]), (1, 2))


class Pools(unittest.TestCase):
    def test_pool_expansion(self):
        pools = ledger.region_pools()
        cases = run.expand([{"pool": {"region": "amber_downs", "tier": "battle"}, "seed": [1, 2]}], 1)
        self.assertEqual(len(cases), 2 * len(pools["amber_downs"]["battle"]))
        self.assertEqual(cases, run.expand(cases, 1))
        self.assertEqual(cases[0]["map"], "pool")
        self.assertEqual(cases[0]["pool"], dict(region="amber_downs", tier="battle", entry=0, terrain="Grassland"))
        everything = sum(len(v) for tiers in pools.values() for v in tiers.values())
        self.assertEqual(len(run.expand([{"pool": {}}], 1)), everything)

    def test_invalid_pools(self):
        for block in ({"pool": {"region": "missing"}}, {"pool": {"tier": "duel"}},
                      {"pool": {"region": "amber_downs", "tier": "battle", "entry": 99}},
                      {"pool": {"terrain": "Moon"}}, {"pool": {"area": 1}}, {"pool": {}, "map": "quarry_clear"},
                      {"pool": {}, "roster": "pack"}, {"pool": {}, "approach": "close", "seed": 1},
                      {"pool": {}, "follow": [{"map": "quarry_clear"}]}):
            with self.subTest(block=block), self.assertRaises(ValueError):
                run.expand([block], 1)


class Ledger(unittest.TestCase):
    def test_export(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)

            def battle(outcome, damage):
                return dict(outcome=outcome, turns=[{"party": [{"id": "wizard", "hand": ["bolt", "idle"]}]}],
                            sources=[dict(key="card|bolt|top|Bolt", side="party", actor="wizard", plays=2, hits=2,
                                          damage=damage, mitigated=1, kills=1),
                                     dict(key="foe|brute", side="foe", actor="brute", plays=0, hits=1,
                                          damage=5, mitigated=0, kills=0)],
                            enemies=[dict(type="brute", name="Brute", firstRound=1, dealt=5, taken=damage,
                                          killed=outcome == "Victory")])
            run.save(folder / "000001.json", dict(number=1, **battle("Victory", 8)))
            run.save(folder / "000002.json", dict(number=2, stages=[battle("Victory", 6), battle("Defeat", 2)]))
            self.assertEqual(ledger.export(folder, [{"number": 1}, {"number": 2}, {"number": 3}]), 3)
            with (folder / "cards.csv").open(encoding="utf-8") as stream:
                card = next(csv.DictReader(stream))
            self.assertEqual((card["plays"], card["damage"], card["battles"], card["winRate"]), ("6", "16", "3", "0.667"))
            with (folder / "enemies.csv").open(encoding="utf-8") as stream:
                foe = next(csv.DictReader(stream))
            self.assertEqual((foe["appearances"], foe["dealtPerAppearance"], foe["lossRate"]), ("3", "5.0", "0.333"))
            report = (folder / "damage.md").read_text(encoding="utf-8")
            self.assertIn("wizard: idle (in hand in 3 battles)", report)
            self.assertNotIn("wizard: bolt", report)
            self.assertEqual(ledger.export(folder, []), 0)


if __name__ == "__main__":
    unittest.main()
