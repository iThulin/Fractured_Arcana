# Continuous ground v1

Status: G1 BUILT and CONFIRMED IN PLAY 2026-11-24 on the Snow battlefield (owner: "infinitely better than what we had before"). G2 BUILT 2026-11-24, not yet seen. Mac checkout, uncommitted. Claude compiles and renders nothing.

## 1. The problem

The combat ground was built one tile at a time by `HexMeshBuilder` (974 lines): a flat inner hexagon, a bridge band to each neighbour, hand-blended corners, vertical wall faces at height drops above the cliff threshold, and a weld of each wall foot to the tile below. Three recurring faults came from that construction, not from any one bug:

1. **Plateaus.** The inner 60% of each hex was flat, with a straight ramp in the outer band. Every tile read as a hexagon held at its own height.
2. **Seams.** Each tile computed its normals from its own triangles, so light changed abruptly along every shared edge. Busy textures hid it. Smooth snow did not.
3. **Wall faces ("curtains").** Cliffs were vertical quads with a welded foot. The file header records repeated rounds of weld and corner fixes.

## 2. The design

One height function defines the ground everywhere: `GroundSurface.Sample(grid, x, z)`.

- **Height.** Each tile pulls the ground toward its own height with a weight that is 1 near its centre and falls smoothly to 0 at `GroundBlendRadius` (a fraction of the centre-to-centre spacing). The ground at a point is the weighted mean of the tiles in reach. Only a tile and its six neighbours can ever be in reach.
- **Level centres.** Within `1 - GroundBlendRadius` of a centre no neighbour has weight, so the tile is level there and units stand flat.
- **Noise.** Each terrain's own amplitude and frequency (the existing exports) are blended with the same weights. One noise sample per distinct terrain.
- **Cliffs.** No special case. Where the tiles in reach differ by more than `CliffHeightThreshold`, the weights are raised to a power (`GroundCliffSharpness`), which squeezes the drop into a narrow steep face at the hex edge. Still one continuous surface. Movement rules are untouched.
- **Normals.** Taken from the slope of the height function at the world position. Two tiles that share a point get the identical normal.
- **Tile meshes stay.** Each tile's mesh is the patch of the surface over its hex (six sectors, `GroundSubdiv` rows each). Highlights, picking, grid lines and runtime rebuilds keep working unchanged, because the per-tile mesh instance and material still exist. The patches meet exactly because edge points depend on world position only.
- **Texture.** The same weights, sharpened by `GroundTextureSharpness`, become splat weights. Each triangle draws with its three strongest terrains. Water rule carried over: land never takes the water texture, and on a water tile the land texture runs fully to the shared edge and fades toward the middle of the bed.
- **World rim.** Edges with no tile beyond them get a skirt to the world floor, flagged for the shader exactly as before.
- **Everything that sits on the ground** (grass, flowers, rocks, canopy, water depth, the far field rim) already calls `HexMeshBuilder.SampleSurfaceWorldY`, which now hands over to `GroundSurface.Sample`.

## 3. Switch and tuning (HexGridManager, group "Continuous Ground")

| Export | Default | Effect |
|---|---|---|
| `UseContinuousGround` | true | Off restores the old builder |
| `GroundSubdiv` | 6 | Triangle rows per sector. Higher is smoother and sharper at cliffs |
| `GroundBlendRadius` | 0.78 | Reach of a tile's pull. Higher is softer slopes and a smaller level centre |
| `GroundCoreRadius` | 0.25 | Radius of full pull. Higher pushes slopes toward edges |
| `GroundCliffSharpness` | 5 | 0 makes cliffs long slopes. Higher makes a harder face |
| `GroundTextureSharpness` | 2.5 | How tightly each terrain keeps to its tile |

The old builder still runs for:
- interiors (`InteriorActive`): floors and steps are built things with hard edges
- recipes marked `"hard_ground": true`. `CastleDefenseCompiler` sets it, because the castle deck is a built platform.

## 4. G2: out-of-bounds dimming without steps

The dimming of out-of-bounds tiles (mute, and the fade toward the horizon colour) was one value per tile, so each ring of tiles was a visibly different tone.

- `TileData.VistaHorizon`: below 0 on playable tiles, 0 to 1 on out-of-bounds tiles by ring.
- `GroundSurface` blends it between tiles with the height weights and writes it to UV2: X = 2 + mute, Y = horizon fade. The 2 is a flag.
- The mute is remapped to start exactly at the board's edge, so a playable tile is never dimmed, even at its rim.
- `terrain_splat.gdshader` reads UV2. X above 1.5 means "supplied per vertex". Otherwise it uses the old per-tile values, so the far field and the old builder are unaffected.
- Grid lines still switch per tile.

## 5. Files

New: `Scripts/Systems/Combat/Terrain/GroundSurface.cs`, `Scripts/Systems/Combat/Terrain/HexGridManager.Ground.cs`.

Patched: `HexMeshBuilder.cs` (hand-over at the top of `Build` and `SampleSurfaceWorldY`, `NoiseParams` made internal), `TileData.cs` (`VistaHorizon`), `HexGridManager.Vista.cs`, `MapRecipe.cs` (`HardGround`), `CastleDefenseCompiler.cs`, `terrain_splat.gdshader` (UV2 dimming, `snow_drape_wall` default 0.55 so cliff faces stay rock under snow).

## 6. Open questions

- **Cliffs may not read as barriers.** A 3-step drop is a steep face about two triangle rows wide, not a wall. If it reads as climbable: raise `GroundCliffSharpness` and `GroundSubdiv`, and consider a drawn cliff-edge line (not built). Not yet judged in play.
- **City maps.** Walls there are separate prisms and are unaffected. Building stamps raise the tile under them, which is now a mound under the building. Not yet looked at in play.
- **Castle deck** uses the old builder, so it still has the old seams and wall faces.
- **Shores.** `WaterShoreCornerSink` and the beach-blend corner rules are not used by the new surface. Not yet judged in play.
- **`TerrainSolidFactor`, `TerrainRampEase`, `TerrainTerraceSteps`** do nothing while the continuous ground is on.
- **Build time.** About 500 height samples per tile. Not measured.

## 7. Later

- G3: delete the old builder once interiors and the castle deck have their own answer, and remove the three dead settings.
