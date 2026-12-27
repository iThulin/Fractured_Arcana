#!/usr/bin/env python3
"""verify_finale.py: play the Convergence from start to finish on each path.

Runs `--verify-finale` (Scripts/Dev/FinaleWalk.cs) in an empty throwaway profile, so no
real guild is touched. Fights are built and then decided, not fought. Exits non-zero on
any failure.

  python3 tools/verify_finale.py --godot <path> [--text finale.txt]

--text keeps every panel's words, in order, for reading.
"""
import argparse, os, shutil, subprocess, sys, tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools/combat_playtest"))
from run import engine_path  # noqa: E402

parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
parser.add_argument("--godot", default=os.environ.get("GODOT"))
parser.add_argument("--text", help="write every panel's text here")
args = parser.parse_args()

with tempfile.TemporaryDirectory(prefix="fa-case-") as tmp:
    home = str(Path(tmp).resolve())
    env = dict(os.environ, HOME=home, APPDATA=home, LOCALAPPDATA=home, XDG_DATA_HOME=home,
               XDG_CONFIG_HOME=home, XDG_CACHE_HOME=home, FA_PLAYTEST_HOME=home)
    if "DOTNET_ROOT" not in env and shutil.which("dotnet"):
        env["DOTNET_ROOT"] = str(Path(shutil.which("dotnet")).resolve().parent)
    run = subprocess.run([engine_path(args.godot), "--headless", "--path", str(ROOT), "--fixed-fps", "60",
                          "--log-file", str(Path(home) / "engine.log"), "--", "--verify-finale"],
                         cwd=ROOT, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                         text=True, errors="replace", timeout=300)
    lines = run.stdout.splitlines()
    errors = [line for line in lines if line.startswith(("ERROR:", "SCRIPT ERROR"))
              and 'Condition "ret != noErr"' not in line]
    print("\n".join(line for line in lines if "[FinaleWalk]" in line))
    print("\n".join(errors))
    if args.text and (Path(home) / "finale.txt").exists():
        shutil.copy(Path(home) / "finale.txt", args.text)
    passed = "[FinaleWalk] PASS" in lines
    if not passed:
        print("\n".join(lines[-40:]))
    sys.exit(0 if passed and not run.returncode and not errors else 1)
