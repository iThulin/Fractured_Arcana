# HANDOFF — campus-as-world-region (Phase 2 done) → what's next

Read this first, then the four most recent session logs (below). Continue the build
from "Immediate next step". Written 2026-08-10.

## The original goal (3 parts)
1. **Campus becomes a real region in the world** where the guild sits — DONE.
2. **Large cities built around the map the same way** — NOT STARTED (Phase 3).
3. **Founding region selection → difficulty** — DONE (Phase 1).

So the remaining piece of the *original* integration is Phase 3 (large cities). But
finish the Phase-2 interaction loose end first (see Immediate next step) — Phase 3
should reuse it.

## Where Phase 2 landed (working, user-approved)
The guild's campus is the **/3 "flower" subdivision of the strategic map tiles the
city occupies**, anchored permanently in world space. Zooming into the city is a
**camera move only** — no scene swap, no separate campus scene, no scale swap.

- **Lattice** (`Scripts/Data/SaveState/CampusMapSaveData.cs`, `LatticeVersion = 3`):
  child grid = strategic grid at **1/3 scale, UNROTATED**. `DistrictCentre(dq,dr) =
  (3dq, 3dr)`. A district (= one strategic tile, `dq,dr` = axial offset from home)
  lays a whole 7-hex flower (centre Plaza + 6 ring Lawn) that fits WHOLLY inside its
  tile. The six **vertex cells** (`CornerDirs`) are shared 3 ways — a corner tile
  appears only when all three owner districts are unlocked (`CornerOwners`), which is
  the "expand into both neighbours → bonus tile" growth mechanic.
  `GenerateDefault` = 3 founding districts (0,0),(1,0),(0,1) → 22 tiles.
  `UnlockDistrict(dq,dr)` flips a district + `RebuildTilesFromDistricts()`.
- **Atlas** (`Scripts/Systems/Strategic/WorldAtlas3D.cs`):
  - `BuildHomeGrounds` builds a `CampusGridManager` ("CityGrounds") at `Scale = 1/3`,
    on the home tile at plateau height. Always present (small at map zoom).
  - `ComputeCityFootprint` → `_cityTiles` (strategic tiles the city occupies, via
    `OffsetToAxial`/`AxialToOffset`), `_cityCentre`, `_cityFitDist`, `_cityPlateau`.
  - **City plateau**: `TileHeightAt(col,row)` renders every city tile at one height
    (max of the city + neighbours + step) so the city stands proud — no clipping.
    Routed through RebuildTiles, RebuildEdges, MarkerPos, GhostPos, window preview.
  - **City view** = camera + state only: `EnterCityMode`/`LeaveCityMode` toggle the
    violet per-tile borders (`_cityBorders`), hide markers on city tiles
    (`_cityHiddenMarkers` — includes the gold beacon = the PORTAL building), tighten
    near/far + shadow range (`_sun.DirectionalShadowMaxDistance` 350→60) to kill the
    up-close grain, and fly to `_cityCentre`. `MaybeAutoCityTransition` gives
    continuous wheel-zoom entry/exit (`CityAutoEnterDist 7` / `CityAutoExitDist 24`).
  - **Picking** is analytic: `CampusGridManager.TryPickRay` (transform-space, physics-
    free — Godot mis-handles scaled colliders). Clicking a building → `HomeBuildingPicked`.
- **Descend/overlay wiring** (`Scripts/Systems/Strategic/StrategicView.cs`):
  Return-to-Campus / clicking a city tile → `EnterCityMode`. `HomeBuildingPicked` →
  `CampusLocationRegistry.ForBuilding` → opens the building's panel via the campus
  OVERLAY today (this is the loose end); scene destinations (deck/library/upgrade)
  `ChangeSceneToFile`. `_cityLeaveLayer` = the "↑ To the World Map" button.
- **Migration** (`Scripts/Data/SaveState/SaveManager.cs`): `LatticeVersion < 3`
  regenerates the map (dock preserved) + unplaces buildings stranded off the new grid.
  Additive field, NO save-version bump (the version guard rejects mismatched saves).
- **Placements**: buildings' `startsBuiltAt` in `Data/Buildings/*.json`; landmark Q/R
  in `Scripts/Systems/Campus/CampusLandmarkData.cs`. All 11 valid on the flower lattice.

## Working discipline (important)
- No .NET SDK was reachable in the previous (cloud) environment → verification was
  STATIC (brace/paren balance, presence greps, Python geometry checks) and the USER
  compiled/tested in the Godot editor each increment. On desktop you may have `dotnet`
  — if so, actually build. Keep the tight increment→compile→screenshot loop.
- Lattice/geometry claims were verified numerically in Python before editing. Do the
  same for any new coordinate math (mind C# `%` truncates toward zero for negatives).
- Save migrations must be additive-field + lazy-backfill; never bump the save version.

## Immediate next step — retire the overlay (finish "build in place")
Float the SINGLE picked building's panel over the city instead of opening the
full-screen `CampusScene` overlay, so opening a building's menu keeps you in the city
view. Then the overlay is only a fallback.
- `CampusScreen`'s panels are extracted classes (CampusGuildPanel, CampusCompanions-
  Panel, CampusArmoryPanel, CampusTrainingPanel, CampusExpeditionPanel,
  CampusCouncilPanel) — host ONE of them in a `CanvasLayer` over the strategic scene,
  driven by `OnHomeBuildingPicked` (`StrategicView`), with a close button that returns
  to city view (not the world). Deck/library/upgrade stay scene changes for now.
- Acceptance: click Grand Hall → Guild panel floats over the city, world still behind;
  close → still in city view. No full-screen campus scene for panel-hosted buildings.

## Then
- **District growth**: a spend/gate → `CampusMapSaveData.UnlockDistrict` (annex an
  adjacent strategic tile); re-run `ComputeCityFootprint` + `BuildHomeGrounds`; a
  reveal beat when a vertex's third district completes its bonus corner tile.
- **Phase 3 — large cities**: NPC settlements (`WorldData.Settlements`, Tier == City)
  rendered as districted regions on the map the same way (services / siege / explore,
  per the earlier design answer). Reuse the /3 lattice + plateau + border machinery;
  generalize `_cityTiles`/`ComputeCityFootprint` from "the home city" to "any city".
- **Polish** (cosmetic, non-blocking): rivers/roads (`RebuildEdges`, the blue/tan edge
  boxes) look like litter at city zoom — hide or draw continuous in city view; label
  legibility at the city-view zoom floor (1.5); decorative dressing for the locked
  vertex notches; building MODELS/LOD (author at any scale + import-scale; swap the
  placeholder prisms per-tile under CampusGridManager; LOD keyed off `_camDist`/
  `CityMode` — no restructuring needed, do it whenever).

## Session logs (chronological, most detail last)
- `claude/session_log_2026-08-10_phase2_grounds_pickable.md`
- `claude/session_log_2026-08-10_phase2_city_view.md`
- `claude/session_log_2026-08-10_phase2_slash3_lattice.md`
- `claude/session_log_2026-08-10_phase2_strict_corners_plateau.md`
- `claude/session_log_2026-08-10_phase2_flower_lattice.md`  ← current lattice
- Specs: `docs/phase2_campus_world_merge_spec_v1.md`,
  `docs/world_locales_and_founding_spec_v1.md`.
