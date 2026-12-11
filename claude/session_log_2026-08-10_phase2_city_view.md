# Session log — 2026-08-10 — Phase 2 true geometry merge — increment 3.3c-2 (city view)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **COMMITTED**. Follows `session_log_2026-08-10_phase2_grounds_pickable.md`.

## Why
In-engine, the shrunk campus model sat in a field of raised, uneven world hex
prisms: it read as a flat grid fighting the terrain, and you couldn't zoom in to
build without tiles clipping. Root cause: a miniature glued onto bumpy terrain is
the wrong foundation for "zoom in and build." The campus tab looks good precisely
because it renders the grounds full-size with nothing bumpy underneath.

User decision (AskUserQuestion): **"campus becomes full size and only the immediate
surroundings of the campus should render."**

## What changed — CITY VIEW
A new in-scene mode on `WorldAtlas3D`. Descending no longer opens the overlay
grounds map; it enters city view in the same 3D scene.

- **`WorldAtlas3D.cs`**
  - `EnterCityMode()` / `LeaveCityMode()` + `CityMode` + `CityModeChanged` event.
    Enter: scale the grounds to FULL size (`Scale = One`) centred at the home
    position, `SetWorldVisible(false)` (cull land/water/edges/deco/markers),
    `BuildCityApron` (immediate surroundings), frame the camera and drop the near
    plane to 0.02 so you can get in close. Leave: restore the map-scale model
    (`_groundsFarScale/_groundsFarPos`), free the apron, reveal the world, fly out.
  - `BuildHomeGrounds` now stores BOTH the far (map) transform and the natural
    bounds, so the same node serves as the tiny map icon and the full-size city.
  - `CamDistMinCity = 2.5` via `MinDist()` (used in the wheel/pinch clamps) — much
    closer zoom in city view than the world floor (6).
  - `BuildCityApron`: a low hexagonal ground plate, tinted with the home tile's
    `TileColor`, a touch wider than the grounds — the "immediate surroundings" so the
    campus sits on something, not in the void. (Deliberately simple; a neighbour-
    terrain skirt is a later pass.)
  - Grounds picking now gated on `_cityMode` (was the old zoom-proximity gate).
    Removed `_homeInteractive` / `CampusPickDist` / `UpdateHomeInteractive` /
    `_homeSeatMarkers` (the world is fully hidden in city view, so no seat-marker
    special-casing needed).
- **`StrategicView.cs`**
  - `TryDescendToCampus` → fly in, then `EnterCityView()` → `EnterCityMode()`
    (replaces the overlay open).
  - `OnCityModeChanged`: reuse `PlayerSession.CampusOverlayOpen` to hide the world
    HUD, and toggle a host **"↑ To the World Map"** button (`_cityLeaveLayer`,
    Layer 40) that calls `LeaveCityMode`.
  - Building click in city view → `OnHomeBuildingPicked` opens the building's panel
    via the overlay AS BEFORE, but sets `_overlayFromCity`; `HideCampusOverlay` then
    calls `LeaveCityMode` so you end up on the world map (consistent with the
    overlay's own "To the World Map" button). Scene destinations (deck/library/
    upgrade) still `ChangeSceneToFile`.
  - `OnHomeLandmarkPicked` is now a no-op (city view already shows the grounds).

## Static verification
Brace/paren/bracket balanced (WorldAtlas3D 194/194; StrategicView 405/405). No
leftover refs to removed symbols. `TileColor(in WorldTile,int,int)` and
`_world.GetTile` confirmed. No compiler in cloud — needs the in-engine loop.

## Test in Godot
1. World map → **Return to Campus**: swoop in, then the campus should appear at
   FULL size on a terrain-tinted hex plate, the rest of the world gone. A
   **"↑ To the World Map"** button appears top-right; the world HUD hides.
2. Zoom/pan around the full-size campus — you should get right in among the
   buildings with NO clipping (near plane 0.02, min zoom 2.5).
3. Click buildings: Sanctum→deck; Grand Hall→Guild; Dormitory→Companions; etc.
   Closing that menu returns to the WORLD map (expected this pass).
4. "↑ To the World Map" → world returns, campus shrinks back to its map icon,
   camera swoops to overview.

## Watch for (no compiler here)
- Framing: `span*1.2/OrthoSizeFactor` for the initial city distance, apron radius
  `span/2 + 2.5·ColSpacing`, apron y=-0.28 — all tunable if the fit is off.
- The StrategicView per-screen HUD (View: Political/Terrain… + calendar box) is NOT
  hidden in city view yet — harmless clutter; hide next if it bothers.
- Closing a building menu drops you to the world (not back into the city). That's
  this pass's simplification; increment 2 (floating panels) makes it seamless.

## Next
- **Increment 2:** float the single picked panel over the city instead of the full
  overlay, so viewing a building's system keeps you in city view.
- **Increment 3:** build palette + in-place drag placement in city view; retire the
  overlay.
- Apron polish: real neighbour-terrain skirt instead of the flat plate.
- Optional: hide the per-screen lens/calendar HUD while in city view.
