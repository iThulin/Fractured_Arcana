# Session log — 2026-08-09 — Phase 2 Stage 3 (single-scene merge) — increment 3.1

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **UNCOMMITTED**. Continues `phase2_campus_world_merge_spec_v1.md`.

## Increment 3.1 — campus as an in-world overlay (no scene swap)
The first real step of the single-scene merge. The descend no longer swaps to the
campus scene; it hosts the campus INSIDE the strategic scene as an overlay, and
leaving frees it and swoops back out. Symmetric, testable.

Files (committed):
- **`PlayerSession.CampusOverlayOpen`** (new flag) — true while the campus overlay
  is up.
- **`HudManager.RefreshVisibility`** — made public; hides the global top bar while
  `CampusOverlayOpen` (the campus draws its own chrome).
- **`CampusScreen.OverlayLeaveHandler`** (new static Action) — when set,
  `EnterStrategicMap` invokes it (free overlay + ascend) instead of
  `ChangeSceneToFile`. Null in the standalone campus scene → classic behaviour.
- **`StrategicView`** — `_campusOverlay` field; `TryDescendToCampus` now fires
  `ShowCampusOverlay` at the bottom of the swoop; `ShowCampusOverlay` loads
  `CampusScene.tscn` into a `CanvasLayer{Layer=50}` child, hides `_atlas3DLayer` +
  atlas input, sets the flag + handler, refreshes the HUD; `HideCampusOverlay`
  reverses it and `FlyToOverview()`; `_ExitTree` clears the static handler + flag.

Verify (static): brace/paren 0 on all four; presence-greps pass;
`HudManager.Instance` confirmed `public static`. NOT compile-run — this is the
increment that needs the in-engine test loop.

## Test checklist (in Godot)
1. Enter the world (strategic map) from the campus.
2. Top bar → **Return to Campus**: camera swoops INTO the home city, then the
   campus appears with NO scene-load flash; global top bar disappears.
3. In the campus, take the action that goes to the world (Expedition/Deploy):
   the campus overlay vanishes, the atlas reveals and swoops OUT to overview.
4. Confirm: no double top bar; clicking Return-to-Campus again while in the
   overlay is impossible (button hidden); the deploy flow still reaches an
   expedition; deck editor / other campus scene-buttons still work (they leave to
   the standalone campus — acceptable for 3.1).

## Watch for (likely failure points, no compiler here)
- `GetTree().CreateTimer(0.85).Timeout += ShowCampusOverlay;` — Godot 4 C# signal
  event bound to a method group. If it rejects, wrap in a lambda.
- `CanvasLayer{Layer=50}` must sit above the atlas (Layer 0) and cover it. If the
  atlas shows through, the layer number or the campus bg is the culprit.
- The campus overlay instantiates a SECOND 3D SubViewport (its grounds grid) while
  the atlas one is hidden — watch for camera/input bleed or perf.
- `OverlayLeaveHandler == HideCampusOverlay` delegate comparison in `_ExitTree`.

## 3.1 fixes (committed) — tested OK by user
- Overlay opens on the **Campus grounds map** (`CampusScreen.InitialPanel =
  CampusPanelId.Campus`, consumed once in BuildUI), not the Guild menu.
- A host-drawn **"↑ To the World Map"** button (top-right of the overlay) →
  `HideCampusOverlay` → ascend. (Sits over the campus title bar's right end;
  relocate below the tab bar if it bothers.)

## Increment 3.3a — campus grounds as a model on the home tile (committed)
User chose the **true geometry merge**. First step is additive + visual: render
the real campus grounds INSIDE the atlas at the home tile. Overlay stays the
entry, so nothing breaks if the numbers are off.
- `WorldAtlas3D._homeGrounds` (CampusGridManager) built in `BuildHomeGrounds()`,
  called at the end of `SetWorld`. Instantiates a CampusGridManager (same
  HexTile.tscn / HexRadius 1.025 / UseBlendedTerrainMesh=false as the campus
  scene), `LoadFromSave(Ledger.CampusMap, Buildings)` + `LoadLandmarks(HasFlag)`,
  then scales to ~3 world tiles (`3f*ColSpacing / span`) and centres on
  `TileOrigin(Home)`, lifted +2.0 (all first-pass, tune in-engine).
- No-op when Home unset (pre-Phase-2 saves) or no campus layout.

Test: enter the world, zoom into the home tile — the campus (buildings +
landmarks) should sit there as a small model.

Watch: scale/lift (the `3f*ColSpacing` footprint + `2.0f` lift are the knobs);
lighting (campus materials under the atlas sun); whether CampusGridManager (a
HexGridManager subclass) instantiates cleanly in the atlas subviewport; a load
hitch from ~90 tile instantiations. If HexGridManager has scene/singleton
assumptions that throw, the errors panel will show it and I'll adjust or gate it.

## District campus (2026-08-10) — the campus grid redesign
User reframed the merge: campus = big "district" hexes (the city outline), each filled
with small build-slot hexes (hex rep-tile subdivision, `/3` ≈ 7 slots = their density
choice); edge/corner hexes decorative. Chosen: shape GROWS over the game (not tied to a
city); world map shows the FOOTPRINT only.
- **Increment 1 (committed):** `CampusMapSaveData` is now `CampusDistrict` list; each
  unlocked district lays a 7-hex flower into `Tiles` (`RebuildTilesFromDistricts`);
  `UnlockDistrict` grows it; `GenerateDefault` starts 3 unlocked. Migration regenerates
  pre-district saves + unplaces buildings. Renderer unchanged (draws `Tiles`).
- **Tessellation fix (committed):** flowers were floating with gaps. `DistrictCentre`
  now uses the index-7 super-lattice basis `(3,-1)/(1,2)` so the 7-hex flowers TILE —
  contiguous campus grouped into districts, no gaps. Verified in Python: no overlap over
  5×5 districts, full coverage within radius 2.
- **World map (committed):** `BuildHomeGrounds` gutted to cleanup-only — the shrunk-campus
  blob is gone (it read as an unreadable lump at map scale). Home marker stays. Per the
  "city footprint only" decision; footprint hex-tinting is the next world-map step.

Test: descend (Return to Campus → grounds view) — a CONTIGUOUS hex field of ~19–21 tiles
(3 founding districts tessellating), buildable, buildings unplaced. World map: no blob,
just the violet home marker.

## Next steps for the district campus
1. District visualization — tint / outline the 7-hex groups so districts read as districts.
2. Growth trigger — spend currency / hit a milestone → UnlockDistrict (the "grows" verb).
3. World-map footprint — tint the district world-hexes so the city reads on the map.
4. Decorative edge treatment for the cut corner hexes (the rep-tile slivers).

## Remaining true-merge increments (planned)
- **3.3b** — descend flies the atlas camera INTO the grounds model (continuous
  zoom) instead of the overlay pop.
- **3.3c** — host the campus panels in the strategic scene so clicking a building
  ON the model opens it (Show(panelId)); retire the overlay.
- **3.3d** — LOD/hide the surrounding world at closest zoom; grounds input.

## Next (if 3.1 tests clean)
3.2 — reconcile the departures: deck editor / card library / combat launched from
the overlay currently leave to the standalone campus scene on return; route them
back to the overlay (or accept + document). Then 3.3 — fold the two 3D cameras so
the descend is a TRUE continuous zoom into the grounds rather than an overlay pop.
