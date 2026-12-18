#!/usr/bin/env python3
"""Merge fight simulator output folders and print one report.

Usage: python3 tools/fight_sim_report.py <folder> [<folder> ...]

Each folder is a --sim-out folder from `godot --headless -- --sim-fights`
(see docs/fight_simulator_v1.md). Parallel runs over different regions or
schools write separate folders; this reads every fights.csv, cards.csv and
enemies.csv and prints the combined tables as Markdown.
"""
import csv
import math
import sys
from collections import defaultdict


def read(path):
    try:
        with open(path, newline="") as f:
            return list(csv.DictReader(f))
    except FileNotFoundError:
        return []


def pct(n, d):
    return f"{100 * n / d:.0f}%" if d else "-"


def mean(xs):
    xs = list(xs)
    return sum(xs) / len(xs) if xs else 0.0


def main(folders):
    fights, cards, enemies = [], defaultdict(lambda: defaultdict(float)), defaultdict(lambda: defaultdict(float))
    labels = {}
    for d in folders:
        fights += read(f"{d}/fights.csv")
        for r in read(f"{d}/cards.csv"):
            key = (r["card"], r["half"], r["half_name"])
            for k in ("casts", "support_casts", "failed_tries", "damage", "kills", "fights_in", "wins_in"):
                cards[key][k] += float(r[k] or 0)
        for r in read(f"{d}/enemies.csv"):
            labels[r["unit"]] = r["label"]
            for k in ("appearances", "killed", "damage_dealt", "damage_taken", "fights_in", "party_losses_in"):
                enemies[r["unit"]][k] += float(r[k] or 0)

    n = len(fights)
    print(f"# Fight simulator report ({n} fights)\n")
    if not n:
        return

    def group(title, keyf):
        print(f"## By {title}\n")
        print(f"| {title} | fights | win | loss | timeout or stall | rounds (wins) | dealt | taken | party downed |")
        print("|---|---|---|---|---|---|---|---|---|")
        g = defaultdict(list)
        for f in fights:
            g[keyf(f)].append(f)
        for k in sorted(g):
            rows = g[k]
            w = [f for f in rows if f["result"] == "Victory"]
            l = [f for f in rows if f["result"] == "Defeat"]
            rounds = f"{mean(int(f['rounds']) for f in w):.1f}" if w else "-"
            print(f"| {k} | {len(rows)} | {pct(len(w), len(rows))} | {pct(len(l), len(rows))} | "
                  f"{pct(len(rows) - len(w) - len(l), len(rows))} | {rounds} | "
                  f"{mean(int(f['damage_dealt']) for f in rows):.1f} | {mean(int(f['damage_taken']) for f in rows):.1f} | "
                  f"{mean(int(f['party_downed']) for f in rows):.2f} |")
        print()

    group("all", lambda f: "all")
    group("school", lambda f: f["school"])
    group("tier", lambda f: f["tier"])
    group("objective", lambda f: f["objective"])
    group("region", lambda f: f["region"])

    print("## Hardest compositions (lowest win rate, then most damage taken)\n")
    print("| region | tier | composition | fights | win | avg rounds | avg taken | enemies |")
    print("|---|---|---|---|---|---|---|---|")
    comp = defaultdict(list)
    for f in fights:
        comp[(f["region"], f["tier"], f["composition"])].append(f)
    ranked = sorted(comp.items(), key=lambda kv: (sum(f["result"] == "Victory" for f in kv[1]) / len(kv[1]),
                                                  -mean(int(f["damage_taken"]) for f in kv[1])))
    for (region, tier, name), rows in ranked[:20]:
        w = sum(f["result"] == "Victory" for f in rows)
        print(f"| {region} | {tier} | {name} | {len(rows)} | {pct(w, len(rows))} | "
              f"{mean(int(f['rounds']) for f in rows):.1f} | {mean(int(f['damage_taken']) for f in rows):.1f} | "
              f"{rows[0]['enemies'].replace('|', ', ')} |")
    print()

    seen = {u: a for u, a in enemies.items() if a["appearances"] >= 3}
    if seen:
        dpa = {u: a["damage_dealt"] / a["appearances"] for u, a in seen.items()}
        m = mean(dpa.values())
        sd = math.sqrt(mean((v - m) ** 2 for v in dpa.values()))
        print(f"## Enemies by damage dealt per appearance (mean {m:.1f}, sd {sd:.1f}; seen 3+ times)\n")
        print("| unit | label | seen | dealt per appearance | z | taken per appearance | killed | party loss rate when present |")
        print("|---|---|---|---|---|---|---|---|")
        for u in sorted(seen, key=lambda u: -dpa[u]):
            a = seen[u]
            z = (dpa[u] - m) / sd if sd else 0
            print(f"| {u} | {labels.get(u, u)} | {int(a['appearances'])} | {dpa[u]:.1f} | {z:+.1f} | "
                  f"{a['damage_taken'] / a['appearances']:.1f} | {pct(a['killed'], a['appearances'])} | "
                  f"{pct(a['party_losses_in'], a['fights_in'])} |")
        print()

    print("## Card halves by damage\n")
    print("| card | half | casts | damage | per cast | kills | fights in | win rate when cast |")
    print("|---|---|---|---|---|---|---|---|")
    for key, a in sorted(cards.items(), key=lambda kv: -kv[1]["damage"]):
        if a["casts"] == 0 and a["damage"] == 0:
            continue
        per = a["damage"] / a["casts"] if a["casts"] else 0
        print(f"| {key[0]} | {key[2]} ({key[1]}) | {int(a['casts'])} | {int(a['damage'])} | {per:.1f} | "
              f"{int(a['kills'])} | {int(a['fights_in'])} | {pct(a['wins_in'], a['fights_in'])} |")
    print()

    never = [(k, a) for k, a in cards.items() if a["casts"] == 0 and a["failed_tries"] > 0
             and k[0] not in ("strike", "other")]
    if never:
        print("## Halves tried and never cast\n")
        for k, a in sorted(never, key=lambda kv: -kv[1]["failed_tries"]):
            print(f"- {k[0]} {k[2]} ({k[1]}): {int(a['failed_tries'])} tries")
        print()


if __name__ == "__main__":
    main(sys.argv[1:])
