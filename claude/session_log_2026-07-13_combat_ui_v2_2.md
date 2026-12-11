# Session log — 2026-07-13 — combat_ui v2.2 audit + HUD withered + threat overlay/walls/skirts/depth-fill + scene-node

## ⚠ MACHINE / SYNC WORKFLOW (user rule — HONOR THIS)
- User has the repo on **BOTH** a Windows box (`desktop-2e3anmt`, `D:\Development\Fractured Arcana`) and a Mac (`mac-lan`, `/Users/ianthulin/Development/Fractured_Arcana`), and **syncs between them with git**.
- **RULE: the machine connected to a session IS main and holds the latest COMMITTED state.** Assume it. Binding is set at session start — to work on a given machine, start the session there.
- **Windows is the primary machine.** The Mac is a secondary clone.
- Paths differ: Windows `...\Fractured Arcana\` (space); Mac `.../Fractured_Arcana/` (underscore).

## ⚠ HANDOFF STATE at end of this session (IMPORTANT)
- This session was bound to **mac-lan**; ALL work was delivered to the **Mac clone** as UNCOMMITTED working-tree files (via device_commit_files) built on commit **`39e335f`**. Mid-session mac-lan **disconnected** and the bridge became unreachable from this conversation (bound to the dead device). The Windows folder was then connected but this conversation could NOT route to it (binding stays with mac-lan).
- Because work was uncommitted on the Mac, it is **NOT in git** and therefore **NOT on Windows** unless the user integrates it.
- **RESOLUTION (bridge-independent):** delivered the COMPLETE final file set to the user via chat (SendUserFile) to land on the Windows repo and commit. The 5 files, all built on `39e335f`:
  - `Scripts/Systems/Combat/Core/CombatManager.cs` (197276 b) — threat overlay + **scene-node change** (prefers a `MovementZoneRenderer` scene node under HexGridManager via `grid.GetNodeOrNull<MovementZoneRenderer>(...)`, falls back to `new`).
  - `Scripts/Systems/Combat/Core/MovementZoneRenderer.cs` (20274 b) — threat overlay + tiered walls + skirts + depth-tested-fill/lip.
  - `Scripts/Systems/Combat/Terrain/HexGridManager.Pathfinding.cs` (16004 b) — `GetReachableTilesWithBudget`.
  - `Scripts/UI/CombatUI.cs` (57952 b) — 2D-HUD withered render.
  - `Scripts/UI/UITheme.cs` (42930 b) — `WitherFill` + threat ramp colors.
- CAVEAT for integration: these are based on `39e335f`. If the Windows committed state for any of these 5 files diverges, reconcile (git) before overwriting. The scene node the user added in-editor needs `CombatManager.cs`'s scene-node code to actually be USED (otherwise it's inert / duplicate).

## Feature summary (what the 5 files deliver)
1. **2D-HUD withered render** (CombatUI.cs, UITheme.cs): `SetHpBarWithered` + `UITheme.WitherFill`; unit card + party chips paint withered-max span + `(−w)`.
2. **Tiered AP-scaled threat overlay** (CombatManager.cs, MovementZoneRenderer.cs, HexGridManager.Pathfinding.cs, UITheme.cs): per-tile `floor((MaxActionPoints − ceil(pathCost/moveRange)) / attackCost)` → graded fill.
3. **Tiered threat walls** (MovementZoneRenderer.cs): nested vertical walls at tier step-ups, height + blood-red darkness scaling with tier, animated dashed panels fading at top.
4. **Fill skirts** (MovementZoneRenderer.cs): fill wraps down risers at height steps (`SkirtVoidDepth`).
5. **Depth-tested fill + material split + player lip** (MovementZoneRenderer.cs): fill/skirt on a depth-TESTED material (grounds to terrain), walls stay NoDepthTest (x-ray); skirt pushed out `SkirtOutwardOffset` to avoid z-fight; player move-edge = `PlayerLipHeight` lip, not a wall.
6. **Scene-node** (CombatManager.cs): renderer resolvable as an in-scene node under HexGridManager so its `[Export]`s are Inspector-tunable. User adds a `Node3D` named exactly `MovementZoneRenderer` (script attached) as a child of HexGridManager in `Battlefield.tscn`.

## Tunables (MovementZoneRenderer `[Export]`s + UITheme colors)
- MovementZoneRenderer.cs (~lines 19–33): `WallHeight` 0.6, `WallBaseAlphaMin` 0.35, `WallBaseAlphaMax` 0.70, `SkirtVoidDepth` 1.0, `SkirtOutwardOffset` 0.03, `PlayerLipHeight` 0.1, `PlayerColor`, `EnemyColor`, `AnimSpeed`, `DashLength`, `LineHeight`. (`LineWidth` now dead.)
- UITheme.cs (~245–248): `ThreatMoveOnly`, `ThreatTierLow`, `ThreatTierHigh`, `ThreatMaxTier`.

## Bridge hazards (for any device session)
- `git` via `device_bash` leaves a stale `.git/index.lock` (bridge can't unlink) → blocks `git commit`; `mv .git/index.lock _to_delete/` or `rm -f` natively. (Moved several times this session — all in `_to_delete/`.)
- device_stage_files can serve stale cache for host-edited files; use fresh `git show HEAD:f > temp` copies. device_bash reads lag after device_commit_files; verify via device_list_dir size.

## Doc-vs-code drift
combat_ui V-phases largely already committed. Audit → `claude/combat_ui_v2_2.md` build-status table + docx §16 (supersedes §14). Pick targets from the audit's unbuilt list: valence tags, damage preview, ability-state widgets (EveryN/mimic/spent-dim), aura extents, stack "stops". Gated: context strip (E1), boss frame (U6).

## Next
- On Windows (main): land the 5 files, add the scene node under HexGridManager if not done, compile, commit. Then tune the exports/colors live via the Inspector (now that it's a scene node) or Debugger→Remote.
- Standing: delete `_to_delete/`; optional rebase to drop buried `a7e372a`; reaction-card gap (4 schools at 0 Reflex); color-blind pass on threat ramp (deferred).
