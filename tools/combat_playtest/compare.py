#!/usr/bin/env python3
"""Compare matching cases in two recorded combat batches, including partial batches."""
import argparse
import collections
import csv
import json
from pathlib import Path
import sys

import campaign
from run import DEFAULTS, RECORDED, compact, read, summarize


def load_batch(folder):
    """Index the original inputs, even for cases with no report yet."""
    manifest = read(folder / "manifest.json")
    batch = collections.defaultdict(collections.deque)
    for number, case in enumerate(manifest["cases"], 1):
        path = folder / f"{number:06d}.json"
        if path.exists():
            row = compact(read(path))
            if row.get("number") != number or any(row.get(k) != v for k, v in case.items()):
                raise ValueError(f"Report differs from manifest at {path}")
        else:
            row = dict(case, number=number, outcome="Pending")
        # Older expedition batches predate the optional guild decisions.
        if "expedition" in case and "equipment" not in case["expedition"]:
            case = dict(case, expedition={**campaign.OPTIONS, **case["expedition"]})
            row["expedition"] = case["expedition"]
            for name in campaign.GUILD_TOTALS:
                row.setdefault(name, 0)
        # Repeated identical cases are paired in manifest order.
        key = json.dumps(case, sort_keys=True)
        batch[key].append(row)
    return batch


def compare(before, after):
    pairs = []
    for key, originals in before.items():
        pairs.extend(zip(originals, after.get(key, ())))
    if not pairs:
        raise ValueError("No matching case inputs. Use --replay to repeat an existing setup.")
    field = "expedition" in pairs[0][0]
    aggregate = campaign.summary if field else summarize
    measures = campaign.TOTALS if field else ("wizardHp", "companionHp")
    rows = []
    left, right = [], []
    for a, b in pairs:
        complete = a["outcome"] in RECORDED and b["outcome"] in RECORDED
        row = {key: a[key] for key in DEFAULTS}
        if field:
            row.update(a["expedition"])
        row.update(before=a["number"], after=b["number"], beforeResult=a["outcome"],
                   afterResult=b["outcome"], paired=complete)
        if complete:
            left.append(a)
            right.append(b)
            for metric in ("rounds", "kills", "breaches", *measures):
                row[metric + "Change"] = b[metric] - a[metric]
        rows.append(row)
    result = dict(matched=len(pairs), incomplete=len(pairs) - len(left),
                  unmatchedBefore=sum(map(len, before.values())) - len(pairs),
                  unmatchedAfter=sum(map(len, after.values())) - len(pairs),
                  before=aggregate(left), after=aggregate(right))
    if field:
        result["changes"] = {k: result["after"][k] - result["before"][k] for k in campaign.TOTALS}
    else:
        result.update(winsGained=sum(a["outcome"] != "Victory" == b["outcome"] for a, b in zip(left, right)),
                      winsLost=sum(a["outcome"] == "Victory" != b["outcome"] for a, b in zip(left, right)))
    return result, rows


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("--csv", type=Path, help="new CSV for individual changes")
    args = parser.parse_args()
    try:
        report, rows = compare(load_batch(args.before), load_batch(args.after))
        if args.csv:
            fields = list(dict.fromkeys(k for row in rows for k in row))
            with args.csv.open("x", encoding="utf-8", newline="") as stream:
                writer = csv.DictWriter(stream, fields)
                writer.writeheader()
                writer.writerows(rows)
        print(json.dumps(report, indent=2))
        return int(not report["before"]["completed"])
    except (ValueError, KeyError, OSError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    sys.exit(main())
