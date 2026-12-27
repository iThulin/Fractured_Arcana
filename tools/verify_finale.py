#!/usr/bin/env python3
"""verify_finale.py: play the Convergence from start to finish on each path.

Runs `--verify-finale` (Scripts/Dev/FinaleWalk.cs) in an empty throwaway profile, so no
real guild is touched. The panels are walked with every fight decided, not fought. At the
same time the Fracture's and Kassian's battlefields are opened and checked, and the three
Thresholds are played to their objectives, and every power is used once. Exits non-zero on any failure.

  python3 tools/verify_finale.py --godot <path> [--text finale.txt]

--text keeps every panel's words, in order, for reading.
"""
import argparse, os, shutil, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools/combat_playtest"))
from run import engine_path  # noqa: E402

parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
parser.add_argument("--godot", default=os.environ.get("GODOT"))
parser.add_argument("--text", help="write every panel's text here")
parser.add_argument("--timeout", type=int, default=300, help="seconds for each part")
args = parser.parse_args()



def play(part):
    """One part of the check in its own process and profile. Returns its lines and result."""
    with tempfile.TemporaryDirectory(prefix="fa-case-") as tmp:
        home = str(Path(tmp).resolve())
        env = dict(os.environ, HOME=home, APPDATA=home, LOCALAPPDATA=home, XDG_DATA_HOME=home,
                   XDG_CONFIG_HOME=home, XDG_CACHE_HOME=home, FA_PLAYTEST_HOME=home, FA_FINALE_PART=part)
        if "DOTNET_ROOT" not in env and shutil.which("dotnet"):
            env["DOTNET_ROOT"] = str(Path(shutil.which("dotnet")).resolve().parent)
        command = [engine_path(args.godot), "--headless", "--path", str(ROOT), "--fixed-fps", "60",
                   "--log-file", str(Path(home) / "engine.log"), "--", "--verify-finale"]
        try:
            run = subprocess.run(command, cwd=ROOT, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                 text=True, errors="replace", timeout=args.timeout)
            output, code = run.stdout, run.returncode
        except subprocess.TimeoutExpired as late:
            output = (late.stdout or b"").decode(errors="replace") + f"\nStopped after {args.timeout} seconds."
            code = 1
        lines = output.splitlines()
        errors = [line for line in lines if line.startswith(("ERROR:", "SCRIPT ERROR"))
                  and 'Condition "ret != noErr"' not in line]
        if part == "panels" and args.text and (Path(home) / "finale.txt").exists():
            shutil.copy(Path(home) / "finale.txt", args.text)
        return lines, errors, code == 0 and not errors and "[FinaleWalk] PASS" in lines


with ThreadPoolExecutor() as pool:
    results = list(pool.map(play, ("panels", "bosses", "thresholds", "powers")))
for lines, errors, passed in results:
    print("\n".join([line for line in lines if "[FinaleWalk]" in line] + errors))
    if not passed:
        print("\n".join(lines[-40:]))
sys.exit(0 if all(passed for _, _, passed in results) else 1)
