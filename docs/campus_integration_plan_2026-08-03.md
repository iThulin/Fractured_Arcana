# Campus integration plan — 2026-08-03

Follows `docs/campus_merge_analysis_2026-08-03.md`.

**Decision taken:** adopt Grant's rectangular campus schema
(`GridWidth`/`GridHeight`, `Ground`, `IsBuildable`, `EntryDockType`, `Seed`) as
the single campus data model. `main` is promoted to the current work tip first so
integration happens on trunk.

---

## Phase 1 — promote `main` to `f18f8e5`

`origin/main` (`aca2cf3`, 2026-06-22) is a strict ancestor of `u3-enemy-identity`
(`f18f8e5`, 2026-08-02). Verified: pure fast-forward locally and remotely, no
`--force` anywhere, no history rewritten.

Run in a terminal at `D:\Development\Fractured Arcana` (not through the
Cowork device bridge — see Phase 0 caveat):

```bash
git fetch origin --prune

# 1. Backup ref for the old main, pushed so it survives locally-lost clones
git tag main-jun22-backup aca2cf3
git push origin main-jun22-backup

# 2. Fast-forward REMOTE main without ever checking main out
git push origin u3-enemy-identity:main

# 3. Move the local ref to match, also without a checkout
git fetch origin
git branch -f main u3-enemy-identity

# 4. Adopt main as the working branch — this checkout moves ZERO files,
#    because main and u3-enemy-identity now point at the same commit.
#    Godot will not reimport anything.
git switch main
git branch -u origin/main
```

Verify — all three must print `f18f8e5`:

```bash
git rev-parse --short main origin/main u3-enemy-identity
```

Effect: the Claude Project's GitHub sync (pinned to `main`) stops indexing a
June 22 snapshot and picks up all 111 commits on its next cycle.

`u3-enemy-identity` can be retired once this is confirmed; keep the remote branch
until then.

---

## Phase 0 caveat — do not run git writes through the device bridge

The Cowork device bridge mounts the folder on a filesystem that refuses `unlink`.
Observed on 2026-08-03:

- every git command that touches the index leaves a stale `.git/index.lock`
  (`warning: unable to unlink ... Operation not permitted`)
- `git update-ref -d` fails outright: `error: unable to unlink
  '.git/refs/heads/<ref>': Operation not permitted` — refs can be created but not
  deleted
- `packed-refs.lock` is also left behind after ref writes

Reads (`log`, `diff`, `merge-file`, `show`, `grep`, `rev-list`) are safe and were
used for all analysis. Writes must be run from a normal terminal on the machine.
The VM also has no network (`403 from proxy after CONNECT`), so pushes cannot
originate there regardless.

---

## Phase 2 — cost correction: adopting the rectangle is cheaper than it looked

Two findings materially reduce the estimated work:

**1. `SaveManager.cs` and `EternalLedger.cs` merge clean *and* compile.**
Grant's factory is `GenerateDefault(int radius = 5, int seed = 0)` — defaulted
parameters. Both branches' call sites are the zero-arg `GenerateDefault()`, so
they bind without edits. This was the main suspected clean-merge-but-broken risk;
it is a non-issue.

**2. `CampusHexGrid.cs` needs a rename, not a rewrite.**
The 493-line renderer touches the divergent fields only four times total:

| field | uses |
|---|---|
| `.Q` | 8 |
| `.R` | 7 |
| `.IsPlaced` | 3 |
| `.Buildable` | 2 |
| `.Tiles` | 1 |
| `.Terrain` | 1 |

`.Q` / `.R` / `.IsPlaced` are identical on both schemas. Only `.Buildable` → `.IsBuildable`
and `.Terrain` → `.Ground` change — four call sites. The renderer iterates
`map.Tiles`, so it draws whatever geometry `GenerateDefault` produced; a
rectangle renders as readily as a disc.

**Consequence:** take Grant's data layer wholesale and keep the existing view
layer. `CampusLandmarkData.cs` depends on `CampusHexGrid`, so retiring it would
cost the landmark system for no gain.

---

## Phase 3 — the merge

```bash
git switch -c campus-integration main
git merge origin/campus-and-city-seige
```

Expect exactly four conflicts. Resolutions:

| File | Resolution |
|---|---|
| `Scripts/Data/SaveState/CampusMapSaveData.cs` | `git checkout --theirs` — take Grant's class whole |
| `Scripts/Data/SaveState/CampusMapSaveData.cs.uid` | `git checkout --theirs`. Harmless either way — verified neither `uid://climi28wgjw6a` nor `uid://dop4m75bpxvnn` is referenced anywhere in either tree |
| `Scripts/Data/SaveState/GuildSaveData.cs` | One hunk. Take Grant's block — it is a strict superset: `Q`/`R`/`IsPlaced` plus `IsFunctional`, `Rotation`, `MaxIntegrity`/`CurrentIntegrity`, `ApplyDamage()`. Non-conflicting parts of the local +32 lines merge in untouched |
| `Scripts/Systems/Campus/CampusScreen.cs` | Two hunks, hand-resolve. Keep the local `CampusHexGrid` wiring (`TileClicked`/`BuildingClicked`/`LandmarkClicked`) and the +813 lines around it. Grant's side of hunk 1 is `AcceptInput = false` gating on `_campusCameraController`/`_campusInput` — only take it if his input controller is also adopted (see Phase 5) |

Then the rename pass:

```bash
# in Scripts/Systems/Campus/CampusHexGrid.cs
#   .Terrain    -> .Ground
#   .Buildable  -> .IsBuildable
```

Grep the whole tree afterward for stragglers:

```bash
git grep -n '\.Terrain\|\.Buildable' -- Scripts/Systems/Campus Scripts/Data/SaveState
```

---

## Phase 4 — save-file migration (required, silent failure otherwise)

`SaveManager` regenerates the campus only when `ledger.CampusMap == null ||
ledger.CampusMap.Tiles.Count == 0`.

An existing save written under the disc schema has `Tiles` **populated**. Under
the new schema its per-tile `Terrain` and `Buildable` keys are unknown to
`System.Text.Json` and are dropped; `Ground` and `IsBuildable` are absent and
take defaults (`"Lawn"`, `true`). The count check passes, so no regeneration
fires.

Net effect: every previously unbuildable tile silently becomes buildable, and all
ground dressing resets — with no error, no warning, and no crash.

Mitigation, pick one:

- bump the save version stamp and null `CampusMap` for any ledger below it,
  forcing `GenerateDefault()` on load; or
- accept a campus reset for existing saves and say so explicitly.

Back up `%APPDATA%\Godot\app_userdata\FracturedArcana\saves\` before the first
test run either way.

---

## Phase 5 — open question: Grant's renderer and input controller

`CampusGridManager.cs` (296 lines) and `CampusInputController.cs` (263 lines)
arrive conflict-free as pure adds, and duplicate the existing 493-line
`CampusHexGrid.cs`. Leaving all three in the tree compiles but means two campus
renderers coexist.

Recommendation: keep `CampusHexGrid.cs`, and port only the `AcceptInput` gating
concept from `CampusInputController` if the focus behaviour is wanted. Delete
Grant's two files in the integration commit rather than letting them rot.

Not a blocker for Phase 3 — decide after the merge compiles.

---

## Phase 6 — verification gate

1. `dotnet build` — zero errors.
2. Open in Godot **4.6.1** exactly. Read the errors panel: `failed to load`,
   missing `uid://`, orphaned node paths.
3. New-game path: `NewGameScreen` → campus generates at 11×11 → buildings site
   correctly at `Q`/`R`.
4. Load an existing save (from the backup copy) and confirm the migration in
   Phase 4 fires rather than silently degrading.
5. `scrying_chambers` and `teleport_sigil` appear and their effects apply
   (`BuildingEffectApplier` changed on Grant's side — confirm it does not assume
   `IsFunctional` semantics the local `BuildingDatabase` does not provide).
6. Run `claude/u3_playtest_guide.md` and `claude/u3e_playtest_guide.md`.

Only then merge `campus-integration` into `main`.
