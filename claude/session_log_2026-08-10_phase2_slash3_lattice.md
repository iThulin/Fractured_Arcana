# Session log — 2026-08-10 — Phase 2 true geometry merge — the /3 lattice rebuild

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **COMMITTED** (4 files). Supersedes the city-view approach in
`session_log_2026-08-10_phase2_city_view.md`.

## The design (user's clarified spec, this session)
Two grids: the expedition/strategic grid and the campus grid. The campus grid is the
**/3 rep-tile subdivision** of the strategic tiles the city occupies. Districts are
**1:1 with strategic map tiles**. Zooming is **camera-only** — no scene, no scale
swap, no world culling. City view fills the screen with the campus, surrounding
strategic tiles visible around the edges, with a **border around each city tile**.
Buildings visible on the strategic map (they're literally on it).

## The /3 math (verified numerically in Python before editing)
Child (campus) lattice = strategic lattice scaled **1/√3**, rotated **−30°**.
Grounds node transform does all of it: `Scale = 1/√3`, `RotationDegrees = (0,−30,0)`,
positioned on the home tile centre at plateau height, `HexRadius = 1.0`.
- District (dq,dr) = strategic-AXIAL offset from home. Its centre child in fine
  coords: **`DistrictCentre(dq,dr) = (2dq+dr, −dq+dr)`** (index-3 sublattice, basis
  (2,−1)/(1,1)) — lands exactly on that strategic tile's world centre.
- The centre child's 6 neighbours land exactly on that strategic tile's 6 **corners**
  — the /3 picture (1 whole child per tile + 6 corner children shared 3 ways).
- Discreteness: `RebuildTilesFromDistricts`'s first-claim dedup assigns each shared
  corner child to one district.
- **All 11 authored placements survive the basis change** (checked: grand_hall(0,0),
  armory(2,0), gatehouse_yard(0,2), dormitory(1,0), sanctum(1,1); landmarks belfry
  (0,−1), refectory(3,−1), infirmary(−1,0), observatory(1,2), gatehouse(0,1),
  library_wing(−1,1)) — no JSON edits needed. Founding tile sets: D(0,0) 7 tiles,
  D(1,0) 5, D(0,1) 4 (16 total).

## Changes
- **`CampusMapSaveData.cs`** — `DistrictCentre` → new basis; `LatticeVersion` field
  (0 = old index-7, 1 = /3); `GenerateDefault` stamps 1; comments rewritten
  (districts ARE strategic tiles).
- **`SaveManager.cs`** — lazy migration: `LatticeVersion < 1` →
  `RebuildTilesFromDistricts()` + unplace only buildings stranded off the new grid +
  stamp 1. Additive, no save-version bump.
- **`WorldAtlas3D.cs`** — the big rework:
  - Grounds are PERMANENT world geometry (`CityGrounds`): 1/√3 scale, −30° yaw, on
    the home tile at plateau height. No far/near transform, no `SetWorldVisible`,
    no apron/preview. At map zoom the city is simply small (buildings on the map ✓).
  - `ComputeCityFootprint()` (SetWorld, pre-Rebuild): unlocked districts → strategic
    (col,row) set `_cityTiles` via new `OffsetToAxial`/`AxialToOffset` (consistent
    with `TileOrigin`'s odd-col-down layout); derives `_cityCentre`/`_cityFitDist`.
  - **City plateau**: `TileHeightAt(col,row)` flattens every city tile to the home
    tile's height (used by RebuildTiles + MarkerPos) so the flat campus sits on one
    level surface — this kills the raised-terrain clipping for good.
  - **`BuildCityBorders`**: violet edge boxes along each city tile's 6 edges
    (`MakeEdgeLayer`), visible only in city mode. Interior shared edges double-drawn
    (perfect overlap, harmless).
  - **City mode = camera + state only**: `EnterCityMode(fly)` / `LeaveCityMode(flyOut)`
    toggle borders/seat-marker/near-plane(0.02)/zoom-floor(`CamDistMinCity = 1.5`),
    fly to `_cityCentre`@`_cityFitDist` or out to overview.
  - **Continuous zoom**: `MaybeAutoCityTransition()` after wheel/pinch — wheeling in
    under dist 7 over the city slips INTO city mode (no camera hijack), wheeling out
    past 24 slips back to the world. Prevents the stuck-mode dead-map state.
  - **Click-to-enter**: picking a city tile on the world map enters city mode
    (staging points win first so deploy from a city-tile beacon still works).
  - Seat block + label tracked again (`_homeSeatMarkers`), hidden in city mode.
- **`StrategicView.cs`** — `TryDescendToCampus` → just `EnterCityMode()` (guarded by
  new `HasCityGrounds`); removed the fly+timer and `_overlayFromCity`; overlay close
  now always means "to the world" (`LeaveCityMode` if city). City leave button +
  `OnCityModeChanged` unchanged.

## Static verification
Brace balance OK ×4 (SaveManager's raw paren skew is pre-existing comment prose —
"// 1) …" — code-only balance 0). All removed symbols at 0 refs; new symbols wired;
`DistrictCentre` callers checked (CampusGridManager's unused preview auto-follows).

## Test in Godot
1. Load a save → console shows the /3 migration line once; campus tab shows the new
   16-tile layout (3 districts), all foundational buildings/landmarks placed.
2. World map: the city now sits ON its 3 strategic tiles (flattened to one plateau),
   buildings visible small. The violet seat block marks it.
3. Click any city tile (or Return to Campus) → camera flies down; campus fills the
   screen; **violet borders outline each strategic tile of the city**; surrounding
   world tiles visible around the edges; seat block/label gone.
4. Wheel all the way in — should reach right in among the buildings (floor 1.5,
   near 0.02) with no clipping. Wheel out past ~24 → world map state returns
   (borders off, seat marker back, clicks pick world tiles again).
5. Buildings click → panels; empty city ground → nothing; clicks outside the
   grounds in city mode → nothing.
6. Deploy beacon on a city tile still opens the deploy preview (staging wins).

## Watch for
- Child-tile visual size: HexTile.tscn's mesh radius vs HexRadius=1.0 — a couple %
  oversize reads as slight overlap (good); if tiles GAP, nudge grounds scale up ~2%.
- The −30° yaw must pair with the (2dq+dr, −dq+dr) basis; if districts land on the
  wrong tiles in-engine, the rotation sign is the suspect (flip to +30 would need
  basis (dq−dr, dq+2dr) — don't mix).
- Campus tab (abstract view) renders the same save unrotated — expected.
- `CityAutoEnterDist 7` / `CityAutoExitDist 24` / `_cityFitDist ×1.15` are the knobs.

## Next
- Floating building panels over the city (so opening a menu keeps you in place) —
  then the overlay can retire.
- Growth: UnlockDistrict → annex an adjacent strategic tile (trigger + cost UI).
- Locked-district ghost preview on adjacent tiles (CampusGridManager.
  BuildSurroundingPreview retained, auto-follows the new basis).
- Decorative treatment for corner children straddling the city edge.
