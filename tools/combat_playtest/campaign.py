"""Validate field plans and aggregate reports from a single persistent test guild."""
import collections
import contextlib
import csv
import itertools
import json

OPTIONS = dict(trips=1, maxSteps=20, fights=1, sites=1, travel="nearest", draft="first",
               returnPolicy="safe", recovery="wounded", waitForRecovery=True, waitDays=0,
               equipment="off", recruitment="off", maxRecruits=2, partyPolicy="fixed",
               campus="off", reserveGold=0, quests="off")
BOUNDS = dict(trips=(1, 24), maxSteps=(1, 100), fights=(0, 10), sites=(0, 30), waitDays=(0, 84),
              maxRecruits=(1, 24), reserveGold=(0, 1000000))
CHOICES = dict(travel=("nearest", "loot", "battle"), draft=("first", "slot", "skip"),
               returnPolicy=("safe", "immediate"),
               recovery=("wounded", "always", "never"), equipment=("off", "fill", "best"),
               recruitment=("off", "cheapest", "diverse"), partyPolicy=("fixed", "relief", "newest"),
               campus=("off", "training", "research"), quests=("off", "progress", "reward"))
TOTALS = ("expeditions", "extractions", "targetsMet", "emergencies", "days", "steps", "sitesVisited",
          "rests", "injuries", "recoveries", "deaths", "bankedGold", "bankedSplinters", "bankedMaterials",
          "bankedSupplies", "cardsGained", "deckGrowth", "itemsGained", "anchorsSpent", "battlesPlayed", "battlesWon",
          "battlesLost", "battlesWithdrawn", "wizardDown", "companionDown")
GUILD_TOTALS = ("equips", "beltItems", "recruits", "hireGold", "partyChanges", "investments", "campusGold",
                "campusMaterials", "missions", "roadChoices", "contractsAccepted", "districtsScouted",
                "contractsPaid", "contractGold", "questsUnlocked", "objectivesDone", "questsCompleted")
TOTALS += GUILD_TOTALS
DETAILS = ("trips", "events", "battles", "initial", "final", "decisions")


def combinations(block):
    options = block["expedition"]
    if not isinstance(options, dict) or options.keys() - OPTIONS.keys():
        raise ValueError("Unknown expedition options. See the playtest guide.")
    if ("follow" in block or block.get("map", "field") != "field" or
            block.get("roster", "regular") != "regular"):
        raise ValueError("Expeditions use real encounters. Omit map, roster and follow.")
    axes = []
    for key, value in {**OPTIONS, **options}.items():
        values = value if isinstance(value, list) else [value]
        if not values:
            raise ValueError(f"Empty expedition {key} list")
        for v in values:
            if key in BOUNDS:
                lo, hi = BOUNDS[key]
                if type(v) is not int or not lo <= v <= hi:
                    raise ValueError(f"Expedition {key} needs an integer between {lo} and {hi}.")
            if key in CHOICES and v not in CHOICES[key]:
                raise ValueError(f"Unknown expedition {key}. Choose from {CHOICES[key]}.")
            if key == "waitForRecovery" and type(v) is not bool:
                raise ValueError("waitForRecovery must be true or false.")
        axes.append(values)
    configs = [dict(zip(OPTIONS, row)) for row in itertools.product(*axes)]
    if any(not c["sites"] and not c["fights"] for c in configs):
        raise ValueError("Choose at least one site or fight per expedition.")
    if any(c["partyPolicy"] != "fixed" and c["recruitment"] == "off" for c in configs):
        raise ValueError("Changing the field companion requires recruitment.")
    return configs


def metrics(report, case, logged):
    trips = report["trips"]
    fights = [entry["battle"] for entry in report["battles"]]
    limits = int(report["outcome"] == "Limit")
    if (report["worldSeed"] != case["seed"] or report["outcome"] not in ("Completed", "Stopped", "Limit")
            or report["outcome"] == "Completed" and len(trips) != case["expedition"]["trips"]
            or len(trips) > case["expedition"]["trips"] or limits > len(fights)
            or logged != len(fights) - limits
            or [t["trip"] for t in trips] != list(range(1, len(trips) + 1))):
        raise ValueError("Campaign report does not match this itinerary or the engine outcome count.")
    by_trip = collections.Counter(entry["trip"] for entry in report["battles"])
    if any(i < 1 or i > len(trips) + int(report["outcome"] != "Completed") for i in by_trip):
        raise ValueError("Fight outside the itinerary.")
    for trip in trips:
        if (trip["fights"] != by_trip[trip["trip"]] or
                not trip["extracted"] and any(trip[k] for k in ("gold", "splinters", "materials", "supplies"))):
            raise ValueError("Inconsistent expedition fight or banking totals.")
    for index, fight in enumerate(fights):
        limit = limits and index == len(fights) - 1
        if (fight["outcome"] not in (("Limit",) if limit else ("Victory", "Defeat", "Withdrawn"))
                or not fight["turns"] or fight["completions"] != int(not limit)):
            raise ValueError("Invalid field combat report.")
    start, end = report["initial"], report["final"]
    outcomes = collections.Counter(f["outcome"] for f in fights)
    events = collections.Counter(e["type"] for e in report["events"])
    decisions = report.get("decisions", [])
    counts = collections.Counter(d["kind"] for d in decisions)
    recruits = [d["target"] for d in decisions if d["kind"] == "recruit"]
    options = case["expedition"]
    if len(set(recruits)) != len(recruits) or len(recruits) > options["maxRecruits"]:
        raise ValueError("Duplicate recruit or recruitment cap exceeded.")
    if recruits and options["recruitment"] == "off":
        raise ValueError("Recruitment was disabled.")
    hired = set()
    members = {}
    for d in decisions:
        if not 1 <= d["trip"] <= options["trips"]:
            raise ValueError("Decision outside the itinerary.")
        if d["kind"] in ("invest", "recruit", "mission") and d["gold"] < 0 and d["treasury"] < options["reserveGold"]:
            raise ValueError("A purchase spent reserved gold.")
        if d["kind"] == "recruit":
            hired.add(d["target"])
        if d["kind"] == "change_party":
            if d["trip"] == 1 or options["partyPolicy"] == "fixed" or d["target"] not in hired:
                raise ValueError("Invalid field replacement.")
            members[d["trip"]] = d["target"]
    deployed = case["companion"]
    for t in trips:
        deployed = members.get(t["trip"], deployed)
        if t.get("companion", deployed) != deployed:
            raise ValueError("Expedition used the wrong companion.")
    for entry in report["battles"]:
        if entry["trip"] <= len(trips):
            companion = trips[entry["trip"] - 1].get("companion", case["companion"])
            if entry["battle"].get("fieldCompanion", companion) != companion:
                raise ValueError("Battle used the wrong companion.")

    def delta(kind, resource="gold"):
        return sum(d[resource] for d in decisions if d["kind"] == kind)

    return dict(expeditions=len(trips), extractions=sum(t["extracted"] for t in trips),
                targetsMet=sum(t["targetMet"] for t in trips), emergencies=sum(t["emergency"] for t in trips),
                days=end["day"] - start["day"], steps=events["step"], sitesVisited=sum(
                    events[k] for k in ("rest_site", "outpost", "stash", "shrine")),
                rests=events["rest_site"] + events["outpost"],
                injuries=sum(t["injury"] > 0 for t in trips), recoveries=sum(t["recovered"] for t in trips),
                deaths=end.get("fallen", int(end["dead"])) - start.get("fallen", 0),
                bankedGold=sum(t["gold"] for t in trips),
                bankedSplinters=sum(t["splinters"] for t in trips),
                bankedMaterials=sum(t["materials"] for t in trips),
                bankedSupplies=sum(t["supplies"] for t in trips),
                cardsGained=end["cards"] - start["cards"], itemsGained=end["items"] - start["items"],
                deckGrowth=end["deck"] - start["deck"],
                anchorsSpent=start["anchors"] - end["anchors"], battlesPlayed=len(fights),
                battlesWon=outcomes["Victory"], battlesLost=outcomes["Defeat"],
                battlesWithdrawn=outcomes["Withdrawn"], completions=logged,
                wizardDown=sum(f["wizardHp"] <= 0 for f in fights),
                companionDown=sum(f["companionHp"] <= 0 for f in fights),
                equips=counts["equip"], beltItems=counts["belt"], recruits=len(recruits),
                hireGold=-delta("recruit"), partyChanges=counts["change_party"],
                investments=counts["invest"], campusGold=-delta("invest"),
                campusMaterials=-delta("invest", "materials"), missions=counts["mission"],
                roadChoices=counts["road"], contractsAccepted=counts["accept"], districtsScouted=counts["scout"],
                contractsPaid=counts["turn_in"],
                contractGold=delta("turn_in"), questsUnlocked=counts["quest_unlock"],
                objectivesDone=counts["quest_obj"], questsCompleted=counts["quest_done"],
                **{k: sum(f[k] for f in fights) for k in ("kills", "rounds", "moves", "breaches")})


def summary(rows):
    completed = [r for r in rows if r["outcome"] in ("Completed", "Stopped")]
    totals = {key: sum(r[key] for r in completed) for key in TOTALS}
    outcomes = collections.Counter(r["outcome"] for r in rows)
    battles = totals["battlesPlayed"]
    return dict(cases=len(rows), completed=len(completed), finishedPlans=outcomes["Completed"],
                stopped=outcomes["Stopped"], incomplete=len(rows) - len(completed),
                limits=outcomes["Limit"], timeouts=outcomes["Timeout"], errors=outcomes["Error"],
                battleWinRate=round(totals["battlesWon"] / battles, 4) if battles else "", **totals)


def export_details(folder, rows):
    """Stream a case at a time so long histories stay out of the batch table."""
    tables = dict(
        decisions="trip day companion kind target detail gold materials treasury stock",
        trips="trip companion startDay endDay steps sites fights wins targetMet extracted emergency injury recovered dead "
              "carriedGold gold splinters materials supplies cards items deckGrowth",
        events="trip day type detail coord gold splinters rations hp remaining wizardHp companionHp",
        battles="trip fieldCompanion encounter recipe template mapSeed shuffleSeed layout objective outcome reason rounds wizardHp companionHp "
                "kills left breaches capture caches exits moves completions")
    with contextlib.ExitStack() as stack:
        writers = {}
        for name, columns in tables.items():
            stream = stack.enter_context((folder / (name + ".csv")).open("w", newline="", encoding="utf-8"))
            writers[name] = csv.DictWriter(stream, ["number", *columns.split()], extrasaction="ignore")
            writers[name].writeheader()
        for row in rows:
            number = row["number"]
            report = json.loads((folder / f"{number:06d}.json").read_text(encoding="utf-8"))
            for name, writer in writers.items():
                for record in report.get(name, []):
                    if name == "battles":
                        record = dict(record["battle"], trip=record["trip"])
                    writer.writerow(dict(record, number=number))
