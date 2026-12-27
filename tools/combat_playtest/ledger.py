"""Region pool cases and the damage ledger reports (headless_combat_addendum_v1_1)."""
import collections
import csv
import json
from pathlib import Path
import re
import statistics

ROOT = Path(__file__).resolve().parents[2]
TIERS = ("skirmish", "battle", "siege", "ambush")
POOL_KEYS = ("region", "tier", "entry", "terrain")
COMPLETE = ("Victory", "Defeat", "Withdrawn")
OUTLIER_Z = 2.0
OUTLIER_MIN = 10


def region_pools():
    """Region id to the composition names of each tier, read from the region files."""
    pools = {}
    for path in sorted((ROOT / "Data/Regions").glob("*.json")):
        data = json.loads(path.read_text(encoding="utf-8")).get("encounterPools")
        if data:
            pools[path.stem] = {t: [c.get("name", "") for c in data.get(t) or []] for t in TIERS}
    return pools


def terrains():
    source = (ROOT / "Scripts/Systems/Overworld/Grid/OverworldHex.cs").read_text(encoding="utf-8")
    match = re.search(r"enum TerrainType \{([^}]*)\}", source)
    return {name.strip() for name in match.group(1).split(",")} if match else {"Grassland"}


def entries(spec):
    """Expand one pool block into concrete compositions, in file order."""
    if not isinstance(spec, dict) or set(spec) - set(POOL_KEYS):
        raise ValueError("A pool block takes region, tier, entry and terrain.")
    pools = region_pools()
    lands = terrains()

    def values(key, default, everything):
        value = spec.get(key, default)
        if value == "*" and everything is not None:
            return everything
        value = value if isinstance(value, list) else [value]
        if not value:
            raise ValueError(f"Empty pool {key} list")
        return value

    found = []
    for region in values("region", "*", sorted(pools)):
        if region not in pools:
            raise ValueError(f"Unknown pool region {region!r}")
        for tier in values("tier", "*", [t for t in TIERS if pools[region][t]]):
            if tier not in TIERS:
                raise ValueError(f"Unknown pool tier {tier!r}")
            count = len(pools[region][tier])
            for entry in values("entry", "*", list(range(count))):
                if type(entry) is not int or not 0 <= entry < count:
                    raise ValueError(f"{region} has no {tier} entry {entry!r}")
                for terrain in values("terrain", "Grassland", None):
                    if terrain not in lands:
                        raise ValueError(f"Unknown terrain {terrain!r}")
                    found.append(dict(region=region, tier=tier, entry=entry, terrain=terrain))
    return found


def battles(report):
    """Every battle record in a saved case, for fixtures, attrition routes and guilds."""
    if "battles" in report:
        found = [b["battle"] for b in report["battles"]]
    elif report.get("stages"):
        found = report["stages"]
    else:
        found = [report]
    return [b for b in found if "sources" in b]


def kind(key):
    return key.split("|", 1)[0]


def ratio(a, b, digits=2):
    return round(a / b, digits) if b else ""


def collect(folder, rows):
    plays = collections.OrderedDict()
    foes = {}
    split = collections.Counter()
    hands = collections.defaultdict(lambda: collections.Counter())
    played = collections.defaultdict(set)
    count = 0
    for row in rows:
        path = folder / f"{row['number']:06d}.json"
        if not path.is_file():
            continue
        for battle in battles(json.loads(path.read_text(encoding="utf-8"))):
            count += 1
            outcome = battle.get("outcome")
            done, won = outcome in COMPLETE, outcome == "Victory"
            for source in battle["sources"]:
                side, key, actor = source["side"], source["key"], source["actor"]
                if side == "foe":
                    split["foe"] += source["damage"]
                    continue
                if side == "none":
                    split["none " + key.split("|")[-1]] += source["damage"]
                    continue
                split[kind(key) if side == "party" else "ally"] += source["damage"]
                line = plays.setdefault((key, actor), collections.Counter())
                for name in ("plays", "hits", "damage", "mitigated", "kills"):
                    line[name] += source[name]
                if source["plays"] or source["damage"]:
                    line["battles"] += 1
                    line["completed"] += done
                    line["wins"] += won
                if kind(key) == "card" and source["plays"]:
                    played[actor].add(key.split("|")[1])
            seen = set()
            for foe in battle["enemies"]:
                line = foes.setdefault(foe["type"], collections.Counter())
                line["appearances"] += 1
                line["dealt"] += foe["dealt"]
                line["taken"] += foe["taken"]
                line["killed"] += foe["killed"]
                if foe["type"] not in seen:
                    seen.add(foe["type"])
                    line["battles"] += 1
                    line["completed"] += done
                    line["losses"] += outcome == "Defeat"
            held = set()
            for turn in battle.get("turns", []):
                for hero in turn.get("party", []):
                    held.update((hero["id"], card) for card in hero.get("hand") or [])
            for actor, card in held:
                hands[actor][card] += 1
    return count, plays, foes, split, hands, played


def export(folder, rows):
    """Write cards.csv, enemies.csv and damage.md. Returns the number of battles read."""
    count, plays, foes, split, hands, played = collect(folder, rows)
    if not count:
        return 0
    card_fields = ["key", "actor", "kind", "blueprint", "half", "plays", "hits", "damage", "mitigated",
                   "kills", "battles", "damagePerPlay", "winRate"]
    with (folder / "cards.csv").open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, card_fields)
        writer.writeheader()
        for (key, actor), line in sorted(plays.items(), key=lambda item: -item[1]["damage"]):
            parts = key.split("|")
            writer.writerow(dict(key=key, actor=actor, kind=parts[0],
                                 blueprint=parts[1] if parts[0] == "card" else "",
                                 half=parts[3] if parts[0] == "card" else parts[-1] if len(parts) > 1 else "",
                                 **{k: line[k] for k in ("plays", "hits", "damage", "mitigated", "kills",
                                                         "battles")},
                                 damagePerPlay=ratio(line["damage"], line["plays"]),
                                 winRate=ratio(line["wins"], line["completed"], 3)))

    rates = {t: line["dealt"] / line["appearances"] for t, line in foes.items()
             if line["appearances"] >= OUTLIER_MIN}
    mean = statistics.mean(rates.values()) if rates else 0
    spread = statistics.pstdev(rates.values()) if len(rates) > 1 else 0
    enemy_rows = []
    for unit, line in foes.items():
        per = line["dealt"] / line["appearances"]
        enemy_rows.append(dict(type=unit, appearances=line["appearances"], battles=line["battles"],
                               killRate=ratio(line["killed"], line["appearances"], 3),
                               dealtPerAppearance=round(per, 2),
                               takenPerAppearance=ratio(line["taken"], line["appearances"]),
                               lossRate=ratio(line["losses"], line["completed"], 3),
                               z=round((per - mean) / spread, 2) if unit in rates and spread else ""))
    enemy_rows.sort(key=lambda r: -r["dealtPerAppearance"])
    with (folder / "enemies.csv").open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, ["type", "appearances", "battles", "killRate", "dealtPerAppearance",
                                         "takenPerAppearance", "lossRate", "z"])
        writer.writeheader()
        writer.writerows(enemy_rows)

    lines = ["# Damage ledger", "", f"{count} battles with a ledger.", "",
             "## Damage dealt by the party side", "", "| Source | Damage | Share |", "|---|---:|---:|"]
    dealt = {k: v for k, v in split.items() if k in ("card", "strike", "technique", "other", "ally")}
    total = sum(dealt.values())
    for name, value in sorted(dealt.items(), key=lambda item: -item[1]):
        lines.append(f"| {name} | {value} | {ratio(100 * value, total, 1)}% |")
    lines += ["", "## Damage from enemies and from no source", "", "| Source | Damage |", "|---|---:|",
              f"| enemies | {split['foe']} |"]
    lines += [f"| {name} | {value} |" for name, value in sorted(split.items()) if name.startswith("none ")]
    lines += ["", f"## Enemy outliers (|z| of {OUTLIER_Z} or more, at least {OUTLIER_MIN} appearances)", ""]
    outliers = [r for r in enemy_rows if r["z"] != "" and abs(r["z"]) >= OUTLIER_Z]
    lines += [f"- {r['type']}: {r['dealtPerAppearance']} dealt per appearance (mean {mean:.2f}), "
              f"z {r['z']}, killed {r['killRate']}, party loss rate {r['lossRate']}" for r in outliers]
    if not outliers:
        lines.append("None.")
    lines += ["", "## Cards held but never played", ""]
    idle = [(actor, card, seen) for actor in sorted(hands) for card, seen in hands[actor].most_common()
            if card not in played[actor]]
    lines += [f"- {actor}: {card} (in hand in {seen} battles)" for actor, card, seen in idle]
    if not idle:
        lines.append("None.")
    (folder / "damage.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    return count
