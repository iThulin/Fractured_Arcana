# Far field terrain and far sea v1

Status: BUILT 2026-11-24 in the Mac checkout, uncommitted, never compiled or rendered by Claude. Follows `docs/continuous_ground_v1.md` (G1 and the cliffs confirmed in play the same day: "the cliffs look about as good as they ever have").

Owner report (2026-11-24, snow, shore and mountain maps zoomed out): "The generation algorithm for the land outside the map is definitely not great. You get a bunch of weird streaks when you zoom out and the water never extends outside of the map area."

## 1. Causes (read from `HexGridManager.FarField.cs`)

The far field is one mesh: a fan of rays from the edge of the out-of-bounds tiles to a rim 320 m out, in loops that each get wider (0.5 m first, times 1.2 per loop, 28 loops).

1. **Streaks.** Far terrain was looked up per hex (a pattern a few metres across) at each mesh vertex, one terrain per vertex. Along a ray the vertices are soon 10 to 50 m apart, so the lookup came out as noise. Neighbouring rays are close together, so the noise smeared along the rays. Heights already avoided this by handing over to a broad noise. Terrain did not.
2. **No water beyond the tiles.** The water surface is built over water tiles only. A far vertex classified as water was pushed under the grey backdrop plane, one vertex at a time, which drew the jagged grey shapes at the edge of every sea.

## 2. Fixes

### 2.1 Smooth far terrain (`FarFieldTerrainSmooth`, in `HexGridManager.FarSea.cs`)
- Elevation and moisture are interpolated between hexes near the tiles (`FieldSmooth01`), and hand over with distance to two broad noises at `FarFieldHillWavelength` (90 m). The pattern is always wider than the gap between samples.
- The handover completes about 40 m out (was: never, for terrain).
- The world-adjacency bias (a side of the board that borders a named terrain) still wins.
- `FarFieldStepGrowth` default 1.2 to 1.12: more loops, less stretched triangles.
- `FarFieldPeakHeight` (new, default 6): where the far elevation is at the top of its range the ground stands up, so stone country shows as hills on the horizon. Never over a tile, eased off before the rim.

### 2.2 Far sea (`BuildFarSea`)
- Built only when a body of water reaches the outer edge of the out-of-bounds tiles.
- One flat sheet at that body's level (the lowest, if several reach the edge), from the tile edge to the far-field rim, drawn with the tile water's own material and vertex layout.
- No shoreline logic: where the far ground rises above the sheet it hides it, where the ground dips below there is water.
- At a shared edge the sheet takes the tile water's depth there, then deepens to open sea over 10 m. Beside a land tile it starts under the ground and rises to sea level over 3 m, so no water shows along a low bank.
- Called at the end of `SpawnWaterPlane`, so a mid-fight flood rebuilds it. It is in the tile water's group, so `ClearWaterPlane` removes both.
- The water's dissolve into the horizon colour used to finish just past the tiles. With a far sea it finishes at 60% of `FarFieldMeltEnd`.
- Far ground: a vertex classified as water is a sea bed (0.3 m under the lowest edge bed) when there is a far sea. On maps where no water reaches the edge, far water is reclassified as the commonest edge terrain. Nothing is pushed under the backdrop plane any more.
- `EnableFarSea` (default true) turns all of 2.2 off.

## 3. Files

New: `Scripts/Systems/Combat/Terrain/HexGridManager.FarSea.cs`.
Patched: `HexGridManager.FarField.cs` (terrain block, growth default), `HexGridManager.WaterPlane.cs` (one call).

## 4. Open questions for the first look

- A sea that reaches the edge may be closed by far land within 20 to 60 m unless that side has a world-adjacency bias of water. That is a bay, which may or may not be wanted on a coast map.
- Two bodies at different levels reaching the edge: the sheet uses the lower, so the higher body meets it at a step.
- The sheet does not animate with the tide swell. It appears at the new level.
- The first 8 m beyond the tiles still copies the edge tile's terrain outward along the ray. Short streaks there are possible.
- The join between tile water and the sheet may show as a change of foam or tone. Shore distance is not matched at the edge, only depth.
- Far terrain is still one terrain per vertex, with three terrains at most across the whole far field.
