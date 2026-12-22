"""Regression checks for expedition plans, banking and comparisons."""
import csv
from pathlib import Path
import tempfile
import unittest

import campaign
import compare
import run


class FieldPlans(unittest.TestCase):
    def test_replay_and_repeats(self):
        plan = [{"seed": [9, 11], "expedition": {"trips": 3, "draft": ["slot", "skip"],
                                                 "returnPolicy": ["safe", "immediate"]}}]
        cases = run.expand(plan, 50)
        self.assertEqual(len(cases), 400)
        self.assertEqual(len({c["shuffle"] for c in cases}), 50)
        self.assertEqual(run.expand(cases, 1), cases)
        self.assertTrue(all(c["map"] == "field" for c in cases))

    def test_guild_options(self):
        baseline = run.expand([{"expedition": {}}], 1)[0]["expedition"]
        for policy in ("equipment", "recruitment", "campus", "quests"):
            self.assertEqual(baseline[policy], "off")
        self.assertEqual(baseline["partyPolicy"], "fixed")
        options = dict(equipment=["fill", "best"], recruitment=["cheapest", "diverse"],
                       partyPolicy=["relief", "newest"], campus=["training", "research"],
                       quests=["progress", "reward"], maxRecruits=1, reserveGold=80)
        cases = run.expand([{"expedition": options}], 2)
        self.assertEqual(len(cases), 64)
        self.assertEqual(run.expand(cases, 1), cases)
        suites = run.read(run.HERE / "suites.json")
        self.assertEqual(len(run.expand(suites["guild"], 25)), 100)

    def test_invalid_plans(self):
        for config in (None, {"trips": True}, {"trips": 25}, {"maxSteps": 0}, {"sites": 0, "fights": 0},
                       {"waitDays": -1}, {"travel": "far"}, {"recovery": []}, {"waitForRecovery": 1},
                       {"draft": "all"}, {"returnPolicy": "ignore"}, {"unknown": "value"},
                       {"equipment": "all"}, {"recruitment": "random"}, {"maxRecruits": 0},
                       {"maxRecruits": 25}, {"partyPolicy": "newest"}, {"reserveGold": True},
                       {"reserveGold": -1}, {"campus": "free"}, {"quests": "anything"}):
            with self.subTest(config=config), self.assertRaises(ValueError):
                run.expand([{"expedition": config}], 1)
        for conflict in ({"follow": []}, {"map": "quarry_clear"}, {"approach": "close"}, {"roster": "hess"}):
            with self.subTest(conflict=conflict), self.assertRaises(ValueError):
                run.expand([dict(conflict, expedition={})], 1)
        with self.assertRaises(ValueError):
            run.expand([{}, {"expedition": {}}], 1)


class FieldReports(unittest.TestCase):
    def setUp(self):
        self.case = run.expand([{"expedition": {"fights": 0}}], 1)[0]
        start = dict(day=0, cards=10, deck=10, items=0, anchors=2, dead=False)
        self.trip = dict(trip=1, extracted=True, emergency=False, targetMet=True, fights=0,
                         injury=0, recovered=False, gold=20, supplies=0, splinters=1, materials=2)
        self.report = dict(worldSeed=1, outcome="Completed", initial=start, final=dict(start, day=7),
                           trips=[self.trip], battles=[], events=[dict(type="step"), dict(type="stash")])
        self.battle = dict(outcome="Defeat", turns=[{}], completions=1, kills=1, rounds=2, moves=3,
                           breaches=0, wizardHp=0, companionHp=0)

    def row(self, count=0):
        return dict(self.case, number=1, **self.report, **campaign.metrics(self.report, self.case, count))

    def test_no_battle_and_export(self):
        row = self.row()
        self.assertEqual((row["steps"], row["sitesVisited"], row["bankedGold"]), (1, 1, 20))
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            run.save(folder / "000001.json", row)
            total = run.export(folder, {1: run.compact(row)})
            self.assertEqual((total["finishedPlans"], total["battleWinRate"]), (1, ""))
            for name, count in (("trips", 1), ("battles", 0), ("events", 2), ("results", 1)):
                with (folder / (name + ".csv")).open() as stream:
                    data = csv.DictReader(stream)
                    self.assertEqual(len(list(data)), count)
                    self.assertEqual(len(data.fieldnames), len(set(data.fieldnames)))

    def test_guild_decisions(self):
        self.case["expedition"].update(trips=2, recruitment="cheapest", partyPolicy="relief",
                                       equipment="fill", campus="training", quests="progress",
                                       reserveGold=50, maxRecruits=1)
        self.report["trips"].append(dict(self.trip, trip=2, companion="new"))
        hire = dict(kind="recruit", trip=1, target="new", gold=-60, treasury=140)
        change = dict(kind="change_party", trip=2, target="new")
        self.report["decisions"] = [
            hire, dict(kind="invest", trip=1, gold=-80, materials=-70, treasury=60),
            dict(kind="equip", trip=1), dict(kind="accept", trip=1), dict(kind="scout", trip=1),
            dict(kind="turn_in", trip=1, gold=75), change, dict(kind="quest_done", trip=2)]
        row = self.row()
        self.assertEqual((row["recruits"], row["hireGold"], row["partyChanges"]), (1, 60, 1))
        self.assertEqual((row["equips"], row["campusGold"], row["campusMaterials"]), (1, 80, 70))
        self.assertEqual((row["questsCompleted"], row["districtsScouted"], row["contractGold"]), (1, 1, 75))
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            run.save(folder / "000001.json", row)
            total = run.export(folder, {1: run.compact(row)})
            self.assertEqual((total["contractsAccepted"], total["contractsPaid"]), (1, 1))
            with (folder / "decisions.csv").open() as stream:
                decisions = list(csv.DictReader(stream))
                self.assertEqual(len(decisions), 8)
                self.assertEqual(decisions[0]["gold"], "-60")
        for invalid in ([hire, hire], [hire, dict(hire, target="other")], [dict(hire, treasury=49), change],
                        [change, hire], [hire, dict(change, trip=1)], [hire, dict(change, target="other")]):
            self.report["decisions"] = invalid
            with self.subTest(decisions=invalid), self.assertRaises(ValueError):
                self.row()

    def test_disabled_recruitment_and_fixed_party(self):
        hire = dict(kind="recruit", target="hire", trip=1, gold=0)
        self.report["decisions"] = [hire]
        with self.assertRaisesRegex(ValueError, "disabled"):
            self.row()
        self.case["expedition"].update(trips=2, recruitment="cheapest")
        self.report["trips"].append(dict(self.trip, trip=2, companion="hire"))
        self.report["decisions"].append(dict(kind="change_party", target="hire", trip=2))
        with self.assertRaisesRegex(ValueError, "replacement"):
            self.row()

    def test_deployed_companion_follows_replacement(self):
        self.case["expedition"].update(trips=3, recruitment="diverse", partyPolicy="newest")
        self.report["decisions"] = [dict(kind="recruit", target="hire", trip=1, gold=0),
                                    dict(kind="change_party", target="hire", trip=2)]
        second = dict(self.trip, trip=2, companion="hire")
        third = dict(self.trip, trip=3, companion="hire", fights=1)
        self.report["trips"].extend([second, third])
        self.battle["fieldCompanion"] = "hire"
        self.report["battles"] = [dict(trip=3, battle=self.battle)]
        self.assertEqual(self.row(1)["partyChanges"], 1)
        self.battle["fieldCompanion"] = self.case["companion"]
        with self.assertRaisesRegex(ValueError, "Battle used the wrong companion"):
            self.row(1)
        third["companion"] = self.case["companion"]
        with self.assertRaisesRegex(ValueError, "Expedition used the wrong companion"):
            self.row(1)

    def test_older_campaign_matches_disabled_policies(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            before, after = folder / "before", folder / "after"
            before.mkdir()
            after.mkdir()
            old = dict(self.case, expedition=dict(self.case["expedition"]))
            for key in ("recruitment", "equipment", "reserveGold", "maxRecruits", "campus", "partyPolicy", "quests"):
                del old["expedition"][key]
            legacy = dict(self.row(), **old)
            for key in campaign.GUILD_TOTALS:
                del legacy[key]
            run.save(before / "manifest.json", dict(cases=[old]))
            run.save(before / "000001.json", legacy)
            run.save(after / "manifest.json", dict(cases=[self.case]))
            run.save(after / "000001.json", self.row())
            totals, rows = compare.compare(compare.load_batch(before), compare.load_batch(after))
            self.assertEqual((totals["matched"], rows[0]["campusGoldChange"]), (1, 0))

    def test_lost_return_and_terminal_battle(self):
        self.case["expedition"]["trips"] = 2
        self.report.update(outcome="Stopped", reason="TimelineLost",
                           battles=[dict(trip=i, battle=self.battle) for i in (1, 2)])
        self.report["final"].update(anchors=0, day=28, cards=11, deck=11)
        self.trip.update(injury=1, recovered=True, fights=1, extracted=False, carriedGold=45,
                         gold=0, splinters=0, materials=0)
        row = self.row(2)
        self.assertEqual((row["expeditions"], row["anchorsSpent"], row["deckGrowth"]), (1, 2, 1))
        self.assertEqual((row["bankedGold"], row["recoveries"], row["battlesLost"]), (0, 1, 2))
        self.assertEqual(run.summarize([row])["battleWinRate"], 0)
        self.trip["gold"] = 45
        with self.assertRaises(ValueError):
            self.row(2)

    def test_limit_and_mismatches(self):
        self.report.update(outcome="Limit", trips=[], battles=[
            dict(trip=1, battle=dict(self.battle, outcome="Limit", completions=0))])
        totals = run.summarize([self.row()])
        self.assertEqual((totals["limits"], totals["battlesLost"], totals["battleWinRate"]), (1, 0, ""))
        with self.assertRaises(ValueError):
            self.row(1)
        self.report.update(outcome="Completed", battles=[])
        with self.assertRaises(ValueError):
            self.row()
        self.report.update(trips=[self.trip], battles=[dict(trip=1, battle=self.battle)])
        with self.assertRaises(ValueError):
            self.row(1)

    def test_compare_completed_and_missing(self):
        a = self.row()
        b = dict(a, bankedGold=28)
        sums, rows = compare.compare({"case": [a]}, {"case": [b]})
        self.assertEqual(sums["changes"]["bankedGold"], 8)
        self.assertEqual(rows[0]["bankedGoldChange"], 8)
        sums, rows = compare.compare({"case": [a]}, {"case": [dict(b, outcome="Pending")]})
        self.assertEqual((sums["incomplete"], sums["after"]["bankedGold"]), (1, 0))
        self.assertFalse(rows[0]["paired"])
