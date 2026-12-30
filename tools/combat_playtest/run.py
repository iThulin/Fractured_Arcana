#!/usr/bin/env python3
"""Run named Battlefield Playtest sequences in isolated Godot .NET workers."""
import argparse
import campaign
import collections
import concurrent.futures
import csv
import datetime
import hashlib
import itertools
import json
import ledger
import os
from pathlib import Path
import re
import shutil
import statistics
import subprocess
import sys
import tempfile
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
DEFAULTS = dict(map="quarry_clear", seed=1, school="Elementalist", companion="brannoc_helm",
                shuffle=11, difficulty=1, roster="regular", approach="mission", roundLimit=40, drill="")
FINISHED = ("Victory", "Defeat", "Withdrawn", "Stopped")
RECORDED = (*FINISHED, "Completed")
COUNTERS = ("rounds", "kills", "moves", "completions", "reactionsFired", "freeStrikes", "companionActions")
ACTIONS = ("cast", "support", "control", "deploy", "growth", "step", "strike",
           "maneuver", "arm", "reflex", "brace", "work", "exit")
METRICS = ("layout", "objective", "outcome", "reason", "rounds", "wizardHp", "companionHp",
           "kills", "left", "breaches", "capture", "caches", "exits", "moves", "completions")


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def save(path, data):
    scratch = path.with_suffix(".tmp")
    scratch.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    scratch.replace(path)


def expand(blocks, repeat):
    """Each block is a Cartesian product. Keep the declared order for replay."""
    tables = {
        "map": {x["id"] for x in read(ROOT / "Data/Encounters/encounter_templates.json")["templates"]},
        "companion": {p.stem for p in (ROOT / "Data/Companions").glob("*.json")},
        "school": {read(p)["school"] for p in (ROOT / "Data/StarterDecks").glob("*.json")},
        "approach": {"mission", "hold", "screen", "press", "clear", "close"},
    }
    if not isinstance(blocks, list) or not blocks:
        raise ValueError("A suite needs at least one test block.")
    if type(repeat) is not int or repeat < 1:
        raise ValueError("Use a positive repetition count.")
    cases = []
    for block in blocks:
        field = isinstance(block, dict) and "expedition" in block
        pooled = isinstance(block, dict) and "pool" in block
        if pooled and (field or "follow" in block or block.get("map", "pool") != "pool" or
                       block.get("roster", "regular") != "regular"):
            raise ValueError("Pool cases build their own encounter. Omit map, roster, follow and expedition.")
        settings = campaign.combinations(block) if field else ledger.entries(block["pool"]) if pooled else [None]
        if field:
            block = {k: v for k, v in block.items() if k not in ("expedition", "map")}
        if pooled:
            block = {k: v for k, v in block.items() if k not in ("pool", "map")}
        follow = block.get("follow", []) if isinstance(block, dict) else []
        if not isinstance(follow, list):
            raise ValueError("Follow must be an ordered list.")
        if follow:
            for stage in follow:
                if (not isinstance(stage, dict) or "map" not in stage or
                        set(stage) - {"map", "seed", "roster", "approach"} or
                        any(isinstance(v, list) or v == "*" for v in stage.values())):
                    raise ValueError("Each follow-up needs one map and optional seed, roster or approach.")
            expand(follow, 1)
        if isinstance(block, dict):
            block = {key: value for key, value in block.items() if key != "follow"}
        if not isinstance(block, dict) or set(block) - DEFAULTS.keys():
            raise ValueError(f"Unknown test fields in {block}")
        axes = []
        for key, value in {**DEFAULTS, **block}.items():
            values = sorted(tables[key]) if key in tables and value == "*" else value
            if not isinstance(values, list):
                values = [values]
            if not values:
                raise ValueError(f"Empty {key} list")
            for item in values:
                if key in tables and (not isinstance(item, str) or item not in tables[key]):
                    raise ValueError(f"Unknown {key} {item!r}")
                if key == "roster" and (not isinstance(item, str) or not re.fullmatch("[a-z][a-z0-9_]*", item)):
                    raise ValueError("Invalid roster")
                if key == "drill" and item not in ("", "necromancer", "elementalist", "druid", "tinker", "adept", "arcanist", "chronomancer", "seats", "set_piece"):
                    raise ValueError(f"Unknown drill {item!r}")
                if key in ("seed", "shuffle", "roundLimit") and type(item) is not int:
                    raise ValueError(f"{key} must be an integer")
                if key == "difficulty" and (type(item) not in (int, float) or not 0.5 <= item <= 3):
                    raise ValueError("Difficulty must be between 0.5 and 3.")
            axes.append(values)
        # Advance past the whole shuffle range so large repeats of a block
        # with multiple explicit shuffles do not silently duplicate cases.
        shuffles = axes[list(DEFAULTS).index("shuffle")]
        stride = max(shuffles) - min(shuffles) + 1
        for row in itertools.product(*axes):
            case = dict(zip(DEFAULTS, row))
            if not 0 < abs(case["seed"]) < 2**31 or not 1 <= case["roundLimit"] <= 200:
                raise ValueError("Use a nonzero map seed and a round limit from 1 to 200.")
            if case["shuffle"] < 1 or case["shuffle"] + (repeat - 1) * stride + len(follow) >= 2**31:
                raise ValueError("Use positive 32-bit shuffles.")
            if case["approach"] == "close" and (case["map"], case["seed"]) != ("quarry_clear", 1):
                raise ValueError("Close starts require quarry_clear seed 1.")
            if follow:
                case["follow"] = follow
            for offset in range(repeat):
                for config in settings:
                    item = dict(case, shuffle=case["shuffle"] + offset * stride)
                    if field:
                        if case["approach"] == "close" or item["shuffle"] > 2**31 - 10001:
                            raise ValueError("Use normal deployment and leave room for campaign shuffles.")
                        item.update(map="field", expedition=config)
                    if pooled:
                        if case["approach"] == "close":
                            raise ValueError("Close starts require quarry_clear seed 1.")
                        item.update(map="pool", pool=config)
                    cases.append(item)
    if any("expedition" in c for c in cases) and not all("expedition" in c for c in cases):
        raise ValueError("Keep campaigns and individual battle suites separate.")
    return cases


def engine_path(value):
    if value:
        resolved = shutil.which(value) or value
        if Path(resolved).is_file():
            return str(Path(resolved).resolve())
        raise ValueError(f"Godot executable not found at {value}")
    for name in ("godot-mono", "godot4-mono", "godot4", "godot"):
        if shutil.which(name):
            return shutil.which(name)
    for folder in (Path("/Applications"), Path.home() / "Applications", Path.home() / "Downloads"):
        apps = sorted(folder.glob("Godot*mono*.app/Contents/MacOS/Godot"),
                      key=lambda item: item.stat().st_mtime, reverse=True)
        if apps:
            return str(apps[0])
    raise ValueError("Pass --godot with the path to Godot .NET or set GODOT.")


def fight(engine, folder, number, case, timeout, keep, prefix):
    start = time.monotonic()
    log_path = folder / (prefix + ".log")
    if log_path.exists():
        log_path.replace(folder / f"{prefix}.previous-{time.time_ns()}.log")
    result = {"number": number, **case}
    try:
        with tempfile.TemporaryDirectory(prefix="fa-case-") as tmp:
            home = Path(tmp).resolve()
            save(home / "case.json", case)
            env = dict(os.environ, HOME=str(home), APPDATA=str(home), LOCALAPPDATA=str(home),
                       XDG_DATA_HOME=str(home), XDG_CONFIG_HOME=str(home), XDG_CACHE_HOME=str(home),
                       FA_PLAYTEST_HOME=str(home), FA_FIELD_TEST="" if case["roster"] == "regular" else case["roster"])
            if "DOTNET_ROOT" not in env and shutil.which("dotnet"):
                env["DOTNET_ROOT"] = str(Path(shutil.which("dotnet")).resolve().parent)
            cmd = [engine, "--headless", "--path", str(ROOT), "--fixed-fps", "60",
                   "--log-file", str(home / "engine.log"), "--", "--play-combat"]
            with log_path.open("w", encoding="utf-8") as stream:
                proc = subprocess.run(cmd, cwd=ROOT, env=env, stdout=stream, stderr=subprocess.STDOUT,
                                      timeout=timeout, check=False)
            log = log_path.read_text(encoding="utf-8", errors="replace")
            errors = [line for line in log.splitlines() if line.startswith(
                ("ERROR:", "SCRIPT ERROR", "PLAYTEST FAILED", "[DebugLauncher]")) and
                'Condition "ret != noErr"' not in line]
            if errors or proc.returncode or not (home / "report.json").exists():
                raise ValueError(errors[0] if errors else f"Missing result or engine exit {proc.returncode}")
            report = read(home / "report.json")
            if case["roster"] != "regular" and f"[FieldTest] {case['roster']} " not in log:
                raise ValueError("The requested roster did not load.")
            logged = log.count("[Outcome] ")
            if "expedition" in case:
                result.update(campaign.metrics(report, case, logged))
                history = [a for f in report["battles"] for a in f["battle"]["actions"]]
            else:
                if (report["outcome"] not in ("Victory", "Defeat", "Withdrawn", "Limit") or
                        not report["turns"] or report["completions"] != int(report["outcome"] != "Limit")):
                    raise ValueError("Invalid combat report")
                if logged != report["completions"]:
                    raise ValueError("Combat result count mismatch")
                history = report["actions"]
            result.update(report)
            actions = collections.Counter(a["action"] for a in history)
            result.update({name: actions[name] for name in ACTIONS})
            if "expedition" in case:
                result["companionActions"] = sum(
                    a["actor"] == entry["battle"]["fieldCompanion"] and a["action"] in ACTIONS
                    for entry in report["battles"] for a in entry["battle"]["actions"])
            else:
                result["companionActions"] = sum(a["actor"] == case["companion"] and a["action"] in ACTIONS
                                                 for a in history)
            result["freeStrikes"] = log.count("[ZoC] ")
            result["reactionsFired"] = sum(map(int, re.findall(r"reactions armed, (\d+) fired", log)))
    except subprocess.TimeoutExpired:
        result.update(outcome="Timeout", reason=f"Exceeded {timeout} seconds")
    except (OSError, KeyError, ValueError, TypeError) as error:
        result.update(outcome="Error", reason=str(error)[:400])
    result["seconds"] = round(time.monotonic() - start, 2)
    if not keep and result["outcome"] in RECORDED:
        log_path.unlink(missing_ok=True)
    return result


def run_case(engine, folder, number, case, timeout, keep):
    prefix = f"{number:06d}"
    follow = case.get("follow")
    if not follow:
        result = fight(engine, folder, number, case, timeout, keep, prefix)
    else:
        stages = []
        first = {k: case[k] for k in DEFAULTS}
        for index, step in enumerate([first, *follow]):
            setup = dict(DEFAULTS, **step)
            setup.update(school=case["school"], companion=case["companion"], difficulty=case["difficulty"],
                         roundLimit=case["roundLimit"], shuffle=case["shuffle"] + index, attrition=True)
            if stages:
                setup.update(wizardStart=last["wizardHp"], companionStart=last["companionHp"])
            last = fight(engine, folder, number, setup, timeout, keep, f"{prefix}.{index+1:02d}")
            stages.append(last)
            if last["outcome"] != "Victory" or min(last["wizardHp"], last["companionHp"]) <= 0:
                break
        result = dict(compact(last), **case)
        result.update(stages=stages, played=len(stages), planned=len(follow) + 1, lastMap=last["map"],
                      seconds=round(sum(s["seconds"] for s in stages), 2))
        for key in (*COUNTERS, *ACTIONS):
            result[key] = sum(s.get(key, 0) for s in stages)
        if result["outcome"] == "Victory" and len(stages) < result["planned"]:
            result.update(outcome="Stopped", reason="HeroDown")
    save(folder / (prefix + ".json"), result)
    return compact(result)


def compact(row):
    return {k: v for k, v in row.items()
            if k not in ("actions", "turns", "stages", "sources", "enemies", *campaign.DETAILS)}


def summarize(rows):
    if rows and "expedition" in rows[0]:
        return campaign.summary(rows)
    complete = [r for r in rows if r["outcome"] in FINISHED]
    wins = [r for r in complete if r["outcome"] == "Victory"]
    return dict(cases=len(rows), completed=len(complete), wins=len(wins),
                losses=sum(r["outcome"] == "Defeat" for r in rows),
                withdrawals=sum(r["outcome"] == "Withdrawn" for r in rows),
                stopped=sum(r["outcome"] == "Stopped" for r in rows),
                limits=sum(r["outcome"] == "Limit" for r in rows),
                timeouts=sum(r["outcome"] == "Timeout" for r in rows),
                errors=sum(r["outcome"] == "Error" for r in rows),
                incomplete=len(rows) - len(complete),
                winRate=round(len(wins) / len(complete), 4) if complete else "",
                medianRounds=statistics.median(r["rounds"] for r in complete) if complete else "",
                wizardDown=sum(r["wizardHp"] <= 0 for r in complete),
                companionDown=sum(r["companionHp"] <= 0 for r in complete))


def export(folder, results):
    rows = [results[k] for k in sorted(results)]
    fields = ["number", *DEFAULTS, *METRICS, *ACTIONS, "reactionsFired", "freeStrikes",
              "companionActions", "seconds", "planned", "played", "lastMap"]
    field = bool(rows and "expedition" in rows[0])
    ledger.export(folder, rows)
    pooled = any("pool" in r for r in rows)
    if pooled:
        fields[1:1] = ["encounter", "encounterName", *ledger.POOL_KEYS]
        rows = [dict(r, **r["pool"]) if "pool" in r else r for r in rows]
    if field:
        campaign.export_details(folder, rows)
        fields = ["number", *DEFAULTS, *campaign.OPTIONS, "outcome", "reason", *campaign.TOTALS,
                  *COUNTERS, "breaches", *ACTIONS, "seconds"]
        rows = [dict(r, **r["expedition"]) for r in rows]
    if any(r.get("follow") for r in rows):
        with (folder / "stages.csv").open("w", newline="", encoding="utf-8") as output:
            writer = csv.DictWriter(output, ["stage", "wizardStart", "companionStart", *fields],
                                    extrasaction="ignore")
            writer.writeheader()
            for row in rows:
                if row.get("follow"):
                    report = read(folder / f"{row['number']:06d}.json")
                    for i, stage in enumerate(report["stages"], 1):
                        start = stage.get("turns", [{}])[0].get("party", [])
                        if len(start) == 2:
                            stage.update(wizardStart=start[0]["hp"], companionStart=start[1]["hp"])
                        writer.writerow(dict(stage, stage=i))
    with (folder / "results.csv").open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, fields, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)
    groups = [{"group": "overall", "value": "all", **summarize(rows)}]
    axes = (*campaign.OPTIONS, "seed") if field else ("map", "roster", "region", "tier") if pooled else ("map", "roster")
    for key in ("school", "companion", "approach", "difficulty", *axes):
        for value in sorted({r.get(key, "") for r in rows}, key=str):
            groups.append({"group": key, "value": value, **summarize([r for r in rows if r.get(key, "") == value])})
    with (folder / "summary.csv").open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, groups[0].keys())
        writer.writeheader()
        writer.writerows(groups)
    return groups[0]


def fingerprint():
    """Protect resumes from mixing builds or edited data under one heading."""
    digest = hashlib.sha256()
    library = ROOT / ".godot/mono/temp/bin/Debug/FracturedArcana.dll"
    built = library.stat().st_mtime_ns if library.exists() else 0
    if not built or any(p.stat().st_mtime_ns > built for p in (ROOT / "Scripts").rglob("*.cs")):
        raise ValueError("Missing or stale Debug build. Run tools/build-check.sh or tools/build-check.cmd.")
    for path in [library, ROOT / "project.godot", Path(__file__).resolve(), HERE / "campaign.py", HERE / "ledger.py",
                 *sorted((ROOT / "Data").rglob("*.json")), *sorted((ROOT / "Scenes").rglob("*.tscn"))]:
        digest.update(path.relative_to(ROOT).as_posix().encode())
        digest.update(path.read_bytes())
    return digest.hexdigest()


def execute(args):
    suites = {} if args.resume or args.replay else read(args.plan)
    if not isinstance(suites, dict):
        raise ValueError("A plan must be an object keyed by suite name.")
    if args.list:
        for name, blocks in suites.items():
            print(name, len(expand(blocks, 1)))
        return 0
    if args.resume or args.replay:
        previous = read((args.resume or args.replay) / "manifest.json")
        if args.replay:
            # Older manifests predate optional guild decisions. Replay them with those policies off.
            for case in previous["cases"]:
                if isinstance(case.get("expedition"), dict):
                    case["expedition"] = {**campaign.OPTIONS, **case["expedition"]}
        cases = expand(previous["cases"], 1)
        if cases != previous["cases"]:
            raise ValueError("Expected fully expanded cases in the saved manifest.")
        name = previous["suite"]
    else:
        name = args.suite
        if name not in suites:
            raise ValueError("Unknown suite. Use --list to see the available suites.")
        cases = expand(suites[name], args.repeat)
    if args.case is not None:
        if args.resume or not 1 <= args.case <= len(cases):
            raise ValueError("Choose an existing case number for a new run or replay.")
        cases = [cases[args.case - 1]]
    if args.dry_run:
        print(json.dumps(cases, indent=2))
        if "expedition" in cases[0]:
            print(f"{len(cases)} guilds, up to {sum(c['expedition']['trips'] for c in cases)} expeditions")
        else:
            print(f"{len(cases)} cases, up to {sum(1 + len(c.get('follow', [])) for c in cases)} fights")
        return 0

    if args.timeout is None:
        args.timeout = 120 * max(c.get("expedition", {}).get("trips", 1) for c in cases)
    engine = engine_path(args.godot)
    version = subprocess.check_output([engine, "--version"], text=True, timeout=20).strip()
    if "mono" not in version.lower():
        raise ValueError("Use the .NET build of Godot.")
    stamp = datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    if not args.resume and not args.output:
        parent = ROOT / "playtest-results"
        parent.mkdir(exist_ok=True)
        (parent / ".gdignore").touch()
        args.output = parent / (stamp + "-" + re.sub(r"[^A-Za-z0-9_]", "_", name))
    folder = args.resume or args.output
    folder = folder.resolve()
    revision = "unknown"
    if shutil.which("git") and (ROOT / ".git").exists():
        revision = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    identity = fingerprint()
    if args.resume:
        if identity != previous["fingerprint"] or version != previous["engine"]:
            raise ValueError("Build, data or engine changed. Use --replay in a new folder.")
    else:
        folder.mkdir(parents=True, exist_ok=False)
        save(folder / "manifest.json", dict(suite=name, cases=cases, revision=revision, engine=version,
                                           fingerprint=identity, started=stamp))
    print(f"{name}  |  {len(cases)} cases  |  {folder}", flush=True)
    results = {}
    pending = []
    for number, case in enumerate(cases, 1):
        old = folder / f"{number:06d}.json"
        if args.resume and old.is_file():
            row = read(old)
            if row.get("number") != number or any(row.get(k) != v for k, v in case.items()):
                raise ValueError(f"Existing result {number} differs from the manifest.")
            if row["outcome"] in RECORDED:
                results[number] = compact(row)
                continue
        pending.append((number, case))
    print(f"Running {len(pending)} cases on up to {args.jobs} workers.", flush=True)
    with concurrent.futures.ThreadPoolExecutor(args.jobs) as pool:
        work = [pool.submit(run_case, engine, folder, i, case, args.timeout, args.logs) for i, case in pending]
        try:
            for future in concurrent.futures.as_completed(work):
                row = future.result()
                number = row["number"]
                results[number] = row
                print(f"{len(results)}/{len(cases)}  #{number}  {row['map']}  {row['outcome']}  {row['reason']}",
                      flush=True)
        except KeyboardInterrupt:
            for future in work:
                future.cancel()
            print(f"Interrupted. Resume with --resume '{folder}'", file=sys.stderr)
            raise
        finally:
            total = export(folder, results)
    if fingerprint() != identity:
        raise ValueError("Inputs changed during this run. Discard the comparison and replay the batch.")
    print(json.dumps(total))
    return int(total["incomplete"] > 0)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("suite", nargs="?")
    parser.add_argument("--plan", type=Path)
    parser.add_argument("--list", action="store_true", help="show suites and their base case counts")
    parser.add_argument("--repeat", type=int, default=1, help="repeat each setup with new shuffles")
    parser.add_argument("--case", type=int, help="run a single numbered case, starting at 1")
    parser.add_argument("--dry-run", action="store_true", help="print the expanded plan without launching Godot")
    parser.add_argument("--jobs", type=int, default=2, help="number of concurrent Godot processes")
    parser.add_argument("--timeout", type=int, help="seconds per worker, including a whole campaign")
    parser.add_argument("--logs", action="store_true", help="also retain engine logs for completed fights")
    parser.add_argument("--moments", choices=("record", "reload"),
                        help="save the fight after every action, and with reload also close and reopen it there")
    parser.add_argument("--godot", default=os.environ.get("GODOT"), help="Godot .NET executable")
    parser.add_argument("--output", type=Path, help="new output directory")
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--resume", type=Path, help="skip completed fights in this batch")
    source.add_argument("--replay", type=Path, help="start a fresh batch from a recorded manifest")
    args = parser.parse_args()
    if min(args.jobs, args.repeat) < 1 or args.jobs > 32 or args.timeout is not None and args.timeout < 1:
        parser.error("Use 1 to 32 workers and positive repeats and timeouts.")
    if (args.resume or args.replay) and (args.list or args.suite is not None or args.plan is not None):
        parser.error("Use a saved manifest on its own without a suite name, --list or --plan.")
    if args.moments:
        os.environ["FA_MOMENTS"] = args.moments
    args.plan = args.plan or HERE / "suites.json"
    args.suite = args.suite or "smoke"
    if args.resume and args.output or (args.resume or args.replay) and args.repeat != 1:
        parser.error("A saved manifest fixes the repeats. Resume uses its original directory.")
    try:
        return execute(args)
    except (ValueError, KeyError, OSError, subprocess.SubprocessError) as error:
        parser.error(str(error))
    except KeyboardInterrupt:
        return 130


if __name__ == "__main__":
    sys.exit(main())
