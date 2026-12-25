#!/usr/bin/env python3
"""Run the balance plan or build a standalone dashboard from local playtest reports."""
import argparse
import gzip
import json
from pathlib import Path
import re
import subprocess
import sys

import campaign
import run

HERE = Path(__file__).resolve().parent
PLAN = HERE / "baseline.json"
TARGETS = HERE / "targets.json"
REFERENCE = HERE / "baseline-v1.json.gz"
FORMAT = "fractured-arcana.balance.1"


def read_targets(path):
    settings = run.read(path)
    if set(settings) != {"minSample", "extraction", "emergency", "injury", "death", "upgradeTrip"}:
        raise ValueError("Use the same keys as targets.json.")
    for name, value in settings.items():
        if name == "minSample":
            if type(value) is not int or value < 1:
                raise ValueError("minSample must be a positive integer.")
        elif (not isinstance(value, list) or len(value) != 2 or
              not all(type(n) in (int, float) for n in value) or
              not 0 <= value[0] <= value[1] <= (24 if name == "upgradeTrip" else 100)):
            raise ValueError(f"Invalid range for {name}.")
    return settings


def select(row, keys):
    return {key: row[key] for key in keys.split() if key in row}


def battle(row, trip):
    """Keep battle endpoints and movement diagnostics without embedding every turn."""
    actions = [a for a in row.get("actions", []) if a["action"] == "move"]
    result = select(row, "recipe template objective outcome reason rounds kills wizardHp companionHp "
                         "fieldCompanion mapSeed shuffleSeed moves left")
    result.update(trip=trip, moveActions=len(actions),
                  lastMove=max((a["round"] for a in actions), default=0))
    if row.get("outcome") in ("Limit", "Defeat"):
        result["closing"] = [select(a, "round actor action target detail") for a in row.get("actions", [])[-6:]]
        if row.get("turns"):
            result["foes"] = [select(f, "name hp") for f in row["turns"][-1].get("foes", [])]
    return result


def compact(name, number, case, row):
    if row is None:
        row = dict(case, number=number, outcome="Pending", reason="No report")
    if row.get("number") != number or any(row.get(k) != v for k, v in case.items()):
        raise ValueError(f"{name} #{number} differs from its manifest.")
    field = "expedition" in case
    kind = "field" if field else "route" if case.get("follow") else "combat"
    if field:
        case = dict(case, expedition={**campaign.OPTIONS, **case["expedition"]})
    result = dict(suite=name, number=number, input=case, kind=kind,
                  outcome=row["outcome"], reason=row.get("reason", ""),
                  fights=[], trips=[], decisions=[], totals={})
    if row["outcome"] in ("Pending", "Timeout", "Error"):
        return result
    allowed = ("Completed", "Stopped") if field else run.FINISHED
    if row["outcome"] not in (*allowed, "Limit"):
        raise ValueError(f"Unknown outcome for {name} #{number}.")
    if not field:
        stages = row["stages"] if kind == "route" else [row]
        result["fights"] = [battle(s, i) for i, s in enumerate(stages, 1) if "rounds" in s]
        if not result["fights"] and row["outcome"] in run.RECORDED:
            raise ValueError(f"Missing battle report for {name} #{number}.")
        return result

    result["totals"] = {k: row[k] for k in campaign.TOTALS if k in row}
    result["fights"] = [battle(f["battle"], f["trip"]) for f in row["battles"]]
    result["decisions"] = [select(d, "trip kind target detail gold materials treasury stock")
                           for d in row.get("decisions", [])]
    for key in ("initial", "final"):
        result[key] = select(row[key], "day gold materials roster buildings anchors deck")
    for t in row["trips"]:
        record = select(t, "trip companion startDay endDay targetMet emergency extracted injury dead "
                           "gold materials cards items steps sites")
        record["balance"] = select(t["ready"], "gold materials deck buildings")
        record["loadouts"] = t.get("departure", {}).get("loadouts", {})
        result["trips"].append(record)
    if len(result["trips"]) != row["expeditions"] or len(result["fights"]) != row["battlesPlayed"]:
        raise ValueError(f"Incorrect totals for {name} #{number}.")
    return result


def check_name(name):
    if not re.fullmatch(r"[a-zA-Z0-9_-]+", name):
        raise ValueError(f"Invalid suite name {name!r}.")


def project_path(folder):
    try:
        return folder.resolve().relative_to(run.ROOT).as_posix()
    except ValueError:
        return folder.resolve().as_posix()


def collect(folder):
    """Each batch keeps its own case numbering. Missing observations remain visible."""
    # A reference export has replay manifests but no raw case histories.
    if (folder / "snapshot.json").exists() and (folder / "reference.txt").exists():
        data = read_snapshot(folder / "snapshot.json")
        data["relative"] = project_path(folder)
        return data
    single = (folder / "manifest.json").exists()
    paths = [folder] if single else sorted(p.parent for p in folder.glob("*/manifest.json"))
    if not paths:
        raise ValueError(f"No playtest manifests in {folder}.")
    planned = run.read(folder / "inputs.json") if (folder / "inputs.json").exists() else {}
    info, records, locations = {}, [], {}
    for batch in paths:
        meta = run.read(batch / "manifest.json")
        name = meta["suite"]
        check_name(name)
        if name in info:
            raise ValueError(f"Duplicate suite {name}. Use separate report folders.")
        if planned and planned.get(name) != meta["cases"]:
            raise ValueError(f"Unexpected suite or input change in {batch}.")
        info[name] = select(meta, "fingerprint engine revision started")
        locations[name] = "." if single else batch.name
        for number, case in enumerate(meta["cases"], 1):
            path = batch / f"{number:06}.json"
            records.append(compact(name, number, case, run.read(path) if path.is_file() else None))
    if len({(m["engine"], m["fingerprint"]) for m in info.values()}) != 1:
        raise ValueError("Different builds or engines in the same report. Compare separate snapshots.")
    for name, cases in planned.items():
        if name in info:
            continue
        check_name(name)
        info[name] = dict(next(iter(info.values())), started="", revision="pending")
        locations[name] = name
        records.extend(compact(name, i, c, None) for i, c in enumerate(cases, 1))
    if not records:
        raise ValueError("Empty balance report.")
    names = {p.stem: run.read(p).get("name", p.stem)
             for p in (run.ROOT / "Data/Companions").glob("*.json")}
    return dict(format=FORMAT, name=folder.name, meta=info, locations=locations, names=names,
                relative=project_path(folder), cases=records)


def read_snapshot(path):
    if path.is_dir():
        return collect(path)
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8") as stream:
            data = json.load(stream)
    else:
        data = run.read(path)
    if data.get("format") != FORMAT or not data.get("cases"):
        raise ValueError("Expected a balance snapshot or a folder of runs.")
    if len({(m["engine"], m["fingerprint"]) for m in data["meta"].values()}) != 1:
        raise ValueError("Snapshot contains more than one build or engine.")
    return data


def plans(data):
    suites = {}
    for case in data["cases"]:
        name = case["suite"]
        check_name(name)
        suites.setdefault(name, []).append(case["input"])
    return suites


def freeze(path, data):
    if any(c["outcome"] == "Pending" for c in data["cases"]):
        raise ValueError("A reference cannot contain pending cases.")
    if not path.name.endswith(".json.gz"):
        raise ValueError("Archive names must end in .json.gz.")
    portable = {key: value for key, value in data.items() if key != "relative"}
    with path.open("xb") as stream:
        stream.write(gzip.compress(embed(portable).encode("utf-8"), mtime=0))


def play(folder, suites, jobs, resume=False, godot=None, before=None):
    """Delegate profile isolation, engine checks, retries and identity checks to run.py."""
    if folder.exists() and not resume:
        raise ValueError("Choose a new output folder or use --resume.")
    if not suites:
        raise ValueError("No suites in this plan.")
    for name, cases in suites.items():
        check_name(name)
        if not cases or run.expand(cases, 1) != cases:
            raise ValueError(f"Expected fully expanded cases for {name}.")
    folder.mkdir(exist_ok=resume, parents=True)
    if (run.ROOT / "playtest-results") in folder.resolve().parents:
        ignore = run.ROOT / "playtest-results" / ".gdignore"
        if not ignore.exists():
            ignore.touch()
    saved = folder / "inputs.json"
    if saved.exists() and run.read(saved) != suites:
        raise ValueError("The requested plan differs from the original inputs.")
    if not saved.exists():
        run.save(saved, suites)
    if before:
        run.save(folder / "before.json", before)
    for name, cases in suites.items():
        check_name(name)
        batch = folder / name
        cmd = [sys.executable, str(HERE / "run.py"), "--jobs", str(jobs)]
        if godot:
            cmd += ["--godot", godot]
        if resume and batch.exists():
            if run.read(batch / "manifest.json")["cases"] != cases:
                raise ValueError(f"Unexpected inputs in {batch}.")
            cmd += ["--resume", str(batch)]
        else:
            cmd += [name, "--plan", str(saved), "--output", str(batch)]
        status = subprocess.run(cmd, check=False).returncode
        if status not in (0, 1) or not (batch / "summary.csv").is_file():
            raise ValueError(f"Suite {name} failed. Check its runner output.")


def embed(obj):
    return json.dumps(obj, ensure_ascii=False, separators=(",", ":"), allow_nan=False).replace("<", "\\u003c")


def render(folder, data, before, targets):
    template = (HERE / "dashboard.html").read_text(encoding="utf-8")
    page = template.replace("/* STYLES */", (HERE / "balance.css").read_text(encoding="utf-8"))
    page = page.replace("/* SCRIPT */", (HERE / "balance.js").read_text(encoding="utf-8"))
    page = page.replace("/* DATA */", embed(dict(current=data, before=before, targets=targets)))
    run.save(folder / "snapshot.json", data)
    path = folder / "dashboard.html"
    temp = path.with_suffix(".html.tmp")
    temp.write_text(page, encoding="utf-8")
    temp.replace(path)
    print(path.resolve())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["run", "report", "reference"])
    parser.add_argument("folder", type=Path, help="directory for a suite collection or a single report")
    parser.add_argument("--jobs", type=int, default=3)
    parser.add_argument("--suite", action="append", help="run a named suite only, repeat to select several")
    parser.add_argument("--godot")
    parser.add_argument("--targets", type=Path, default=TARGETS)
    parser.add_argument("--before", type=Path, help="compare with this run directory or saved snapshot")
    parser.add_argument("--freeze", type=Path, help="archive a finished report to a new .json.gz file")
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--plan", type=Path, help="run every suite in this plan")
    source.add_argument("--replay", type=Path, help="repeat the saved inputs and compare with this snapshot")
    source.add_argument("--resume", action="store_true")
    args = parser.parse_args()
    try:
        if args.action != "run" and (args.plan or args.replay or args.resume):
            parser.error("Use run for --plan, --replay or --resume.")
        if args.suite and (args.action != "run" or args.resume):
            parser.error("Choose suites when starting a new run or replay.")
        if args.before and args.replay:
            parser.error("--replay already selects the reference for comparison.")
        if not 1 <= args.jobs <= 32:
            parser.error("Use 1 to 32 workers.")
        settings = read_targets(args.targets)
        reference = args.before or args.replay
        retained = args.folder / "before.json"
        if not reference and (args.resume or args.action == "report") and retained.exists():
            reference = retained
        before = read_snapshot(reference) if reference else None
        if args.action == "run":
            if args.resume:
                suites = run.read(args.folder / "inputs.json")
            elif args.replay:
                suites = plans(before)
            else:
                suites = {name: run.expand(blocks, 1) for name, blocks in run.read(args.plan or PLAN).items()}
            if args.suite:
                unknown = set(args.suite) - suites.keys()
                if unknown:
                    raise ValueError("Unknown suites: " + ", ".join(sorted(unknown)))
                suites = {key: suites[key] for key in args.suite}
                if before:
                    before = dict(before, cases=[c for c in before["cases"] if c["suite"] in suites],
                                  meta={k: v for k, v in before["meta"].items() if k in suites},
                                  locations={k: v for k, v in before["locations"].items() if k in suites})
                    if not before["cases"]:
                        raise ValueError("The comparison has no selected suites.")
            play(args.folder, suites, args.jobs, args.resume, args.godot,
                 before if reference != retained else None)
        if args.action == "reference":
            data = read_snapshot(REFERENCE)
            args.folder.mkdir(parents=True, exist_ok=False)
            (args.folder / "reference.txt").write_text("Archived results and replay manifests only.\n", encoding="utf-8")
            data["locations"] = {}
            for name, cases in plans(data).items():
                path = args.folder / name
                path.mkdir()
                run.save(path / "manifest.json", dict(data["meta"][name], suite=name, cases=cases))
            data["relative"] = project_path(args.folder)
        else:
            data = collect(args.folder)
        if args.action != "run" and before and reference != retained:
            run.save(retained, before)
        render(args.folder, data, before, settings)
        if args.freeze:
            freeze(args.freeze, data)
        incomplete = sum(c["outcome"] not in run.RECORDED for c in data["cases"])
        count = len(data["cases"])
        print(f"{count} {'case' if count == 1 else 'cases'}, {incomplete} incomplete")
        return int(args.action == "run" and incomplete > 0)
    except (KeyError, ValueError, OSError, TypeError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    sys.exit(main())
