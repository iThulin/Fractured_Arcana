# Atlas ↔ Expedition Convergence — v1

**Question this answers:** how does the 3D World Atlas (`WorldAtlas3D.cs`) become the actual expedition + strategic layer, replacing the 2D `OverworldHexGrid` scene and the 2D `StrategicView` render? Grounded in a full coupling audit of `ExpeditionManager.cs` (2026-08-08).

## Status at a glance (2026-08-09)
The 3D conversion is **functionally COMPLETE and confirmed in play** on both layers, then paused by the user ("we'll leave this system for now").

- **Expedition layer (Stages 1–3):** the run renders + drives in 3D via `ExpeditionWindow3D`; real HUD toggle + M/Esc + deploy-tab CheckButton + sticky `PlayerSession.ExpeditionView3D` + run-start auto-open. Movement feel polished (pawn glides, deadzone camera leash).
- **Strategic layer:** the strategic scene now renders in 3D via `WorldAtlas3D` hosted inside `StrategicView` (approach: **swap the renderer, keep the controller** — every tick/convergence/lifecycle flow stays in `StrategicView`, untouched). Orthographic default, "View: Strategic / Cinematic" toggle, cinematic fly-in/out on deploy, side-drawer deploy UI, loud warfront beacons, macOS trackpad pinch/pan, full-screen aspect-aware framing, Terrain default lens. `Use3DStrategicMap` bool is the instant 2D fallback.
- **Prototype tabs removed (2026-08-09):** the campus **Atlas** and **Window** comparison tabs are gone (dropped from `CampusScreen` tab bar + wiring + `CampusPanelId` enum). Their panel classes `CampusAtlasPanel.cs` / `CampusWindowPanel.cs` (+ `.uid`) were moved to the repo's `_to_delete/` folder for the user to delete. The renderers they hosted (`WorldAtlas3D`, `ExpeditionWindow3D`) live on in the real strategic scene + expedition overlay.

**Not compile-verified beyond what the user hit at build** (no .NET SDK in the sandbox; static brace/symbol checks + Mac-vs-local diffs only). One real build error surfaced and was fixed: CS0117 — Godot's enum is `Camera3D.ProjectionType.Orthogonal`, NOT `Orthographic`.

**Only remaining item is OPTIONAL:** physically delete `StrategicView.cs` by extracting its controller (tick/convergence/lifecycle) into a renderer-agnostic class — pure architecture, nothing player-visible. See Open items #1.

## How the strategic 3D swap works (2026-08-09)
`StrategicView` (still the root of `StrategicScene.tscn`, still the controller) renders the map in 3D instead of its old 2D MultiMesh:
- **`StrategicView.BuildRender`** — when `Use3DStrategicMap && !Standalone`, builds a full-rect `WorldAtlas3D` in a `CanvasLayer` (below the HUD) + the HUD, and RETURNS before any 2D layer. The 2D `Camera2D` is skipped (`_UnhandledInput`/`FrameCamera` early-return on null `_camera`, so all 2D input auto-disables and `WorldAtlas3D` owns the camera). `SetLens` forwards to `_atlas3D` and skips the null 2D recolor. Discovery is passed via `SetRevealAll(_debugReveal)` before `SetWorld` (WorldAtlas3D defaults to revealed — a comparison-prototype default).
- **Pick routing — `OnAtlas3DTilePicked(col,row)`** (fed by `WorldAtlas3D.TilePicked`): supply cache (exact tile, checked first — catches cache sieges) → warfront (`!IsCacheSiege`, near-exact, tolerance 1) → staging (snap to nearest available within `StagingClickTolerance = 3`, since a hex is a tiny target at whole-world zoom). Each routes to the SAME existing dialog (`ShowSupplyCacheDialog` / `ShowWarfrontIntervene` / `OnStagingClicked→ShowDeployConfirm`). `Deploy()` and all controller logic are untouched.
- **Deploy UX** — clicking a staging beacon: `WorldAtlas3D.FlyToTile(col,row, 30f, SidebarWidth*0.5f)` swoops the camera in (pan+zoom+pitch rake, 0.8s cubic) and offsets so the beacon sits centered in the map area LEFT of the drawer. `ShowDeployConfirm` is now a **full-height right sidebar drawer** that slides out from off-screen (`offset_left`/`offset_right` tween) and slides back on Cancel (`CloseDeploy`), which also `FlyToOverview()`s back out.
- **Warfronts** are cycle state (not `WorldData`): `StrategicView` passes active front tiles via `WorldAtlas3D.SetWarfronts(List<Vector2I>)`, which draws tall red spike + bright orb + "⚔ War" label markers in `RebuildMarkers`.
- **`WorldAtlas3D` camera additions:** `FlyToTile`/`FlyToOverview`/`FlyTo` (tweened), `FocusTile` (instant), `OverviewDist()` (aspect-aware whole-world fill), `SetProjection`/`IsOrthographic`, trackpad `InputEventMagnifyGesture` (zoom) + `InputEventPanGesture` (pan), staging-beacon size bump (spike + orb).

## The 3D expedition view — how it's wired (Stages 1–3)
- **`ExpeditionWindow3D.cs`** — renders one window in its own `SubViewport` from `WorldData` + `ExpeditionFogModel` + `WindowOverlayModel` + a party coord. `SelfDrive` (standalone) vs host-driven (`MoveRequested`). Pawn glides (0.18s); deadzone camera **leash** (`LeashCameraToParty`, `0.42 × zoom`). Colours from shared `Hex3DPalette`; fog/jitter/height/POIColor local.
- **`ExpeditionManager.cs`** — overlay is a full-rect `SubViewportContainer` at HUD index 0 (panels draw over it). `MoveRequested → OnWindow3DMove → _party.TryMoveTo`. `FeedWindow3D` projects live grid-LOCAL fog/overlay into WORLD-offset copies. Persistent `_view3DButton` + M/Esc (before the DebugMode gate); `_Ready()` auto-opens if `PlayerSession.ExpeditionView3D`.
- **`CampusExpeditionPanel.cs`** — deploy-tab "Launch in 3D expedition view" CheckButton (sticky pref, synced via `SetPressedNoSignal`).
- **`PlayerSession.ExpeditionView3D`** — player-facing, session-persistent, not reset in `ClearRunState`.
- **`Hex3DPalette.cs`** (`Scripts/Systems/Overworld/`) — shared `TerrainColor`/`TerrainColorOf`/`Grade` for both 3D renderers.

## Refactor foundation (all DONE + verified) — no gameplay rule reads render state
Fog → `ExpeditionFogModel`; window POI/stamps → `WindowOverlayModel`; terrain/edges → `WorldData` authority; token+spell rules → injected queries (node reads only as null-delegate fallbacks). Coordinate reconciliation: live models keyed grid-local (axial), renderer works world-offset; manager re-keys at the boundary; a mismatch degrades to a no-op, never a crash.

## Open items (resume here)
1. **OPTIONAL — physically delete `StrategicView.cs`.** It survives as the strategic *controller* driving the 3D map (deploy, the `RunLunationTick` world tick, the Convergence/Conjunction finale = the only writer of the campaign win/lose flags, and four `_Ready` lifecycle mutators). Deleting the file means extracting ~2000 lines of that campaign-critical logic into a renderer-agnostic class. Nothing player-visible; do only if the file's existence bothers you architecturally. The player-facing "2D system" is already retired.
2. Delete the repo `_to_delete/` folder to finish removing `CampusAtlasPanel.cs` / `CampusWindowPanel.cs` (+ old junk already in there). They still compile as dead code until then (harmless).
3. **Optional — formalize `IExpeditionWindowView`** + wrap the 2D expedition grid as the first impl, for a clean renderer swap (eventually retire the 2D `OverworldHexGrid` expedition scene too — separate from the strategic swap above).
4. **4c (optional)** coord/AI lift — positions purely from data rather than the token.
5. `RaiseHexHovered` (grid) is a vestigial wrapper (no live caller); harmless, left in place.
6. **`.cs.uid` for `Hex3DPalette.cs`** — Godot generates it on import; commit the sibling to git.
7. Strategic-view tuning knobs: `OrthoSizeFactor` (1.5, fill amount), fly-in `targetDist` (30, ~26 tiles), `StagingClickTolerance` (3), `SidebarWidth` (420), the beacon-centering shift; the framing reads viewport size at load (16:9 fallback if unsized) — if first-open framing ever looks off, add a deferred re-frame.

## Note on the authoring sandbox
The cloud checkout at `/home/claude/work/atlas` is **partial** (~16 `.cs`; no `.tscn`, no `PlayerSession.cs`; stale `CampusScreen.cs`/`CampusExpeditionPanel.cs`). The Mac repo (`/Users/ianthulin/Development/Fractured_Arcana`, via the device bridge) is the source of truth. `WorldAtlas3D.cs`/`ExpeditionWindow3D.cs`/`ExpeditionManager.cs`/`FogOfWarManager.cs`/etc. ARE local (edit + diff-vs-Mac + commit). Everything else: stage the Mac copy, edit that, commit. **Guard-mtime gotcha:** a commit advances the Mac mtime, so the guard for the NEXT commit must be re-fetched AFTER the previous write (a stale guard from before the write → rejection; re-stage and diff to confirm nothing external changed, then re-commit). No .NET SDK → static verification only (`/tmp/csbrace.py` C#-aware brace scanner + symbol grep + Mac-vs-local diffs); engine-API mistakes surface only at the user's build. Bridge can't `rm` — move files to `_to_delete/` for the user to delete. HTML mockups re-render headlessly via Playwright (`/opt/pw-browsers/chromium`).
