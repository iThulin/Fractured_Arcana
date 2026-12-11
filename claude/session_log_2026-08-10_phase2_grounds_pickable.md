# Session log — 2026-08-10 — Phase 2 true geometry merge — increment 3.3c-1 (grounds pickable)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **COMMITTED**. Continues `phase2_campus_world_merge_spec_v1.md`.

## Goal (user-confirmed)
"You zoom into your city on the world map and build in place, and the separate
campus screen goes away entirely." Sequence agreed: (1) make the world-map grounds
clickable → (2) float one building's panel over the map → (3) retire the overlay.
This session is **step 1**, kept strictly **additive** so the tested overlay flow
(Return-to-Campus) is untouched.

## What changed (final, after the physics-pick fix below)
The campus grounds already render as a scaled model on the home tile
(`WorldAtlas3D.BuildHomeGrounds`). Now, when the atlas camera is zoomed into the
home city, clicking a building on that model opens that building's campus panel.

- **`CampusGridManager.cs`** — new `public bool TryPickRay(Vector3 origin, Vector3
  dir, out Vector2I coord)`: ANALYTIC pick. Intersect the ray with the grid's
  tile-centre plane (`GlobalPosition.Y`), pull the hit into local space via
  `ToLocal` (so the node's scale+translation are handled by the transform), snap to
  nearest `AxialToWorld` centre. Scale-proof by construction.
- **`WorldAtlas3D.cs`** —
  - `TryPickHomeGrounds(screenPos)` builds the camera ray and calls
    `_homeGrounds.TryPickRay`, then `GetBuildingIdAt` / `GetLandmarkIdAt`; emits
    `HomeBuildingPicked(id,coord)` / `HomeLandmarkPicked(id,coord)`.
  - `_homeInteractive` gate, recomputed in `PlaceCamera` via `UpdateHomeInteractive`:
    true only when `_camDist ≤ CampusPickDist (16)` AND `_camTarget` within
    `2.5·ColSpacing` of the home tile. On the true edge it also HIDES the violet
    "your seat" block + label (`_homeSeatMarkers`) so they stop occluding the grounds.
  - In `_UnhandledInput`, a confirmed left-click (not drag) while interactive tries
    the grounds first; a hit is consumed (world-tile `PickTile` skipped).
- **`StrategicView.cs`** — subscribes `HomeBuildingPicked/HomeLandmarkPicked`;
  `OnHomeBuildingPicked` routes via `CampusLocationRegistry.ForBuilding` (panel →
  open overlay at that panel; scene → ChangeSceneToFile; inert → nothing).
  `ShowCampusOverlay` generalized to take a `CampusPanelId`.

## FIX — physics pick was unreliable on the scaled model (screenshot report)
First pass reused `CampusInputController`'s physics raycast (`IntersectRay` vs
HexTile colliders). In-engine, **only one hex (the gatehouse) responded**; every
other building click fell through to the world map and triggered a deploy preview.
Cause: the grounds render as a small **scaled** model, and Godot's physics engine
mis-handles scaled collision shapes — the ray→collider query hit sporadically.
**Switched to analytic picking** (`TryPickRay`, no physics) which is exact under any
scale/translation. Reverted the `CampusInputController` additions (the overlay's own
path is untouched and still physics-based, which is fine there — unscaled). Also
found the violet **"your seat" marker + giant label were occluding the central
buildings** → now hidden while zoomed into the city.

## Static verification
Brace/paren/bracket balanced on all three files. `_homeInput` fully removed;
`CampusInputController` back to original; `TryPickRay`/`_homeSeatMarkers` wired.
No compiler in the cloud — needs the in-engine test loop.

## Test in Godot (ADDITIVE — Return-to-Campus unchanged)
1. World map: pan to the **violet home marker**, zoom ALL the way in. The "your
   seat" block + label should DISAPPEAR as the grounds go live (confirms the gate).
2. Click each **building**: Sanctum→deck editor; Dormitory→Companions; Grand
   Hall→Guild; Armory→Armory; gatehouse-yard→Expedition (per each JSON `hostsSystem`).
   A building with no key → nothing. Landmarks (Belfry etc.)→grounds map.
3. Click **empty ground** on the model → consumed (no world preview). Click **bare
   world** outside the model → deploy/preview as normal.
4. Zoom back out → buildings stop being clickable; "your seat" marker returns.

## Watch for (no compiler here)
- If picks land on the WRONG adjacent hex, the tile-centre plane vs raised-prism-top
  parallax is the cause — raise the plane toward the tile tops in `TryPickRay`.
- `CampusPickDist (16)` / `2.5·ColSpacing` proximity are the go-live tuning knobs.
- Scene-destination buildings (Sanctum→deck) leave the strategic scene entirely; the
  return lands on the campus scene, not the map (pre-existing 3.1 rough edge).

## Next
- **Increment 2:** float the SINGLE picked panel over the world (windowed
  CampusPanel) instead of the full overlay; make descend fly in WITHOUT the overlay
  so the interactive grounds are the landing state.
- **Increment 3:** build palette + in-place drag placement on the world grounds;
  retire the overlay.
- Deferred district-campus follow-ups (district tint/outline, growth trigger →
  UnlockDistrict, decorative cut-corner hexes).
