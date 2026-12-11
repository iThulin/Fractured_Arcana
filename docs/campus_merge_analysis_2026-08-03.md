# Campus branch merge analysis — 2026-08-03

Analysis of `origin/campus-and-city-seige` (Grant Thulin) against
`u3-enemy-identity` (live working branch). Performed read-only via three-way
`git merge-file` simulation; no working tree was modified.

**Headline: a straight `git merge` will not compile, whichever way you resolve it.**
This is not a text-conflict problem. Both branches independently implemented the
campus system from the same design docs, with incompatible schemas and two
different renderers.

---

## 1. Branch facts

| | |
|---|---|
| Branch | `origin/campus-and-city-seige` (note: "seige" is misspelled) |
| Author | Grant Thulin `<b3ilnar@gmail.com>` — already a repo collaborator, 5 commits in history |
| Fork point vs `u3-enemy-identity` | `e85e5a0` "campus design doc", 2026-07-14 |
| Divergence | u3 ahead 55 · Grant ahead 2 |
| Grant's commits | `426c950` "added 3d campus screen", `980ac0d` "small bug fix on campus screen" (2026-08-03) |
| Files Grant changed | 18 |
| Files u3 changed since fork | 660 |
| **Overlap (can conflict)** | **8** |

The branch was already published — it was never invisible. GitHub profiles list
repositories, not branches, which is why it did not appear there.

### Godot-specific hazards: all moot

Grant touched **no** `.tscn`, `.tres`, `project.godot`, `.csproj`, or `.import`
files. Every scene-merge and autoload hazard in `docs/merge_runbook_v1.md` is
inapplicable to this particular merge.

---

## 2. `main` is six weeks stale — separate problem

`origin/main` tip is `aca2cf3`, **2026-06-22**. `u3-enemy-identity` is **111
commits and 1064 files** ahead of it. All work since June — negotiation, glyph
cipher, imbuement, enemy identity, post-cast design space — lives on
`u3-enemy-identity`.

The Claude Project's GitHub sync is configured for `branch: main`. It is
therefore indexing a **June 22 snapshot**. Project knowledge does not reflect
six weeks of work. Fix by either merging `u3-enemy-identity` into `main`, or
repointing the Project's synced branch.

---

## 3. Conflict surface — 8 files, 4 clean, 4 conflicting

Verified clean by three-way simulation, and checked for duplicate member
declarations in the merged output (none found):

- `Scripts/Data/SaveState/CycleState.cs`
- `Scripts/Data/SaveState/EternalLedger.cs`
- `Scripts/Data/SaveState/SaveManager.cs`
- `Scripts/UI/CameraController.cs`

Conflicting:

| File | Kind | Nature |
|---|---|---|
| `CampusMapSaveData.cs` | **add/add** | Both sides wrote the class from scratch. Incompatible schemas. |
| `CampusMapSaveData.cs.uid` | add/add | `uid://climi28wgjw6a` (u3) vs `uid://dop4m75bpxvnn` (Grant). **Harmless** — verified neither UID is referenced anywhere else in either tree. Keep one, discard the other. |
| `GuildSaveData.cs` | edit/edit | Both added campus siting fields to `BuildingSaveData`. Grant's is a strict superset. |
| `CampusScreen.cs` | edit/edit, 2 hunks | Two different input/render architectures. u3 +813 lines; Grant +274/−86 on a 2459-line base. |

---

## 4. The real problem: duplicate implementation

### Schema divergence — `CampusMapSaveData`

| Concept | u3-enemy-identity | campus-and-city-seige |
|---|---|---|
| Tile ground | `Terrain = "grass"` | `Ground = "Lawn"` |
| Buildability | `Buildable` | `IsBuildable` |
| Map extent | `Radius = 5` (hex disc) | `GridWidth = 11`, `GridHeight = 11` (rectangle) |
| Extra | — | `EntryDockType` ("Dock"/"Skydock") |

The map is **a different shape** on each branch. That is a game-design decision,
not a merge decision.

### Renderer divergence

- u3: `Scripts/Systems/Campus/CampusHexGrid.cs` — the only campus consumer of the schema on this side.
- Grant: `Scripts/Systems/Campus/CampusGridManager.cs` + `CampusInputController.cs` — a separate renderer plus an input controller with `AcceptInput` gating.

**Why the merge cannot compile:** Grant never edited `CampusHexGrid.cs`, so it
merges in silently as-is. Grant's `CampusGridManager.cs` is a pure add, so it
merges in too. The merged tree therefore contains *both* renderers, both reading
a `CampusMapSaveData` that can only have one schema. Resolve the schema toward
Grant and `CampusHexGrid.cs` breaks; resolve toward u3 and `CampusGridManager.cs`
breaks.

### Save-file corruption risk

Per the header comments, these are serialized with `System.Text.Json`,
`IncludeFields`. Renaming `Terrain`→`Ground`, `Buildable`→`IsBuildable`, and
replacing `Radius` with `GridWidth`/`GridHeight` means existing saves in
`%APPDATA%\Godot\app_userdata\FracturedArcana\saves\` will **silently load
defaults** for the missing keys rather than erroring. Playtest saves degrade
quietly. Back the saves folder up before testing any resolution.

### What Grant has that u3 does not

His `GuildSaveData.cs` includes the siege damage model that the u3 version
explicitly defers ("Rotation / MaxIntegrity / CurrentIntegrity / IsDestroyed land
here additively when the siege work starts"):

- `IsFunctional => Tier > 0 && IsPlaced`
- `Rotation` (0–5 hex steps against the building footprint)
- `MaxIntegrity` / `CurrentIntegrity` (flat 20)
- `ApplyDamage(int)` — clamps, destroys at 0, returns true exactly once

This is the single highest-value thing on his branch and it is schema-independent
enough to port by hand.

---

## 5. Recommended path — salvage, do not merge

Take Grant's additive work; keep u3's campus architecture (it carries 111 commits
of surrounding context and roughly 3× the `CampusScreen.cs` investment).

**Free — no conflict, take wholesale:**

- `Data/Buildings/scrying_chambers.json`, `Data/Buildings/teleport_sigil.json`
- `Scripts/Data/FeatureBuilders/BuildingDatabase.cs`, `BuildingDefinition.cs`, `BuildingEffectApplier.cs`
- `Scripts/UI/NewGameScreen.cs`

```bash
git switch -c campus-salvage u3-enemy-identity
git checkout origin/campus-and-city-seige -- \
  Data/Buildings/scrying_chambers.json \
  Data/Buildings/teleport_sigil.json \
  Scripts/Data/FeatureBuilders/BuildingDatabase.cs \
  Scripts/Data/FeatureBuilders/BuildingDefinition.cs \
  Scripts/Data/FeatureBuilders/BuildingEffectApplier.cs \
  Scripts/UI/NewGameScreen.cs
```

Then verify those six compile against u3's schema before going further — the
`BuildingEffectApplier` change may assume `IsFunctional`.

**Port by hand:** the siege damage model onto u3's `BuildingSaveData`.

**Discard:** Grant's `CampusMapSaveData.cs`, `CampusGridManager.cs`,
`CampusInputController.cs`, and his `CampusScreen.cs` changes — unless the
decision below goes the other way.

**Decision required (design, not engineering):** disc campus (u3, `Radius`) or
rectangular campus (Grant, `GridWidth`/`GridHeight`)? Everything else follows
from that answer.

---

## 6. Repo hygiene noticed in passing

- `FracturedArcana.csproj.old.1` and `src_s4_tmp.tgz` are **tracked** despite `.gitignore`. `.gitignore` does not untrack already-committed files, and `*.old` does not match `.old.1`. Fix with `git rm --cached` and a `*.old.*` pattern.
- `.gitattributes` contains only EOL normalization. Adding `*.tscn -merge` / `*.tres -merge` would force explicit conflicts on concurrent scene edits — not a factor in this merge, but cheap insurance.
- `FracturedArcana.csproj.old`, `_wtest_.tmp`, `build.log`, `_to_delete/` are present but correctly ignored.

## 7. Caveat

The device VM has no network access, so this analysis used the remote-tracking
refs cached on the local clone. Grant's 2026-08-03 commit is present, but he may
have pushed more since the last `git fetch`. Re-fetch before acting.
