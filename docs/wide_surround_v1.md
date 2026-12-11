# Wide surround v1

Status: BUILT 2026-11-24 in the Mac checkout, uncommitted, never compiled or rendered by Claude. Follows `docs/continuous_ground_v1.md` and `docs/far_field_sea_v1.md`.

Owner (2026-11-24): "I'm wondering if we shouldn't just generate a much larger map and then restrict the player to the location, rather than building out this skirt... the playable area is rendered in much higher resolution and with more objects, so the difference in the outer areas is very noticeable. The boundary box for any given map also feels kind of arbitrary."

## 1. What was there

| Layer | Reach | What it was |
|---|---|---|
| Board | the play area | full tiles, full objects, recipe features |
| Out-of-bounds ring | 4 tiles (about 11 m) | real tiles from the same generator, at half object density (`VistaScatterDensity` 0.5), dimmed from the first tile |
| Far field | to 320 m | one coarse mesh, no objects |

A full tile costs about six nodes, a material copy, a collision body and a draw call. Fourteen rings of them would be over a thousand of each. So "just make the map bigger" needs the outside built differently from the inside.

## 2. What is built

**The out-of-bounds ground is generated like the board, 14 rings deep, and drawn as one mesh.**

- **Generation** is unchanged in kind: `GenerateVistaRing` already made out-of-bounds tile data from the map's own elevation, moisture and palette. It now runs `SurroundRingDepth` (14) rings instead of `VistaRingDepth` (4). The height limit that keeps the ground beside the board from walling it in loosens by one step per ring, so beyond the first few rings the raw terrain shows.
- **One node per tile, not six.** Each out-of-bounds tile gets a `SurroundTile`: a HexTile subclass with no mesh, collision, label or overlay. The scatters, the water and the far field only ever read a tile's position, and they still can.
- **One mesh.** `BuildSurroundMesh` asks `GroundSurface.AppendTile` for every out-of-bounds tile's patch of the continuous ground, in world space, into a single surface drawn with the shared terrain material. It joins the board with no seam because it is cut from the same height function.
- **Two levels of detail, stitched.** The `SurroundFineRings` (3) rings nearest the board use the board's own subdivision (`GroundSubdiv`). Rings beyond use half. Where a coarse tile meets a fine one, the coarse tile's outer row of triangles is split at the fine tile's extra edge points, so the two share every point along the edge and no crack can open.
- **Objects.** Grass, rocks, flowers and canopy are at full density beside the board and ease down to `SurroundOuterDensity` (0.15) at the outer ring, at a rate set by `SurroundDensityFalloff`.
- **Dimming.** Out-of-bounds ground is no longer dimmed from the first tile. The mute and the fade toward the horizon colour both follow distance from the board.
- **The far field** is unchanged. It now starts beyond the surround, as the distant backdrop.
- **The board edge** stays a plain outline (`BuildArenaBoundary`, unchanged).

Only with the continuous ground. Interiors and hard-ground maps (the castle deck) keep the old thin ring of full tiles.

## 3. Settings (HexGridManager, group "Wide Surround")

| Export | Default | Effect |
|---|---|---|
| `EnableWideSurround` | true | Off restores the old thin ring |
| `SurroundRingDepth` | 14 | Rings generated. Each adds build time |
| `SurroundFineRings` | 3 | Rings at the board's mesh detail |
| `SurroundOuterDensity` | 0.15 | Object density at the outer ring |
| `SurroundDensityFalloff` | 1.6 | How fast density falls. 2 reaches the outer value halfway out |

## 4. Files

New: `SurroundTile.cs`, `HexGridManager.Surround.cs` (both in `Scripts/Systems/Combat/Terrain`).

Patched: `GroundSurface.cs` (`AppendTile`, `SubdivFor`, edge stitching, grid position cached, dimming by distance), `HexGridManager.Vista.cs` (ring depth, stand-in nodes, density, mesh hand-over), `HexGridManager.WaterPlane.cs` (uses the active ring depth), `TileData.cs` (`VistaRing`).

## 5. Risks for the first run

- **Load time.** About 1,100 more tiles of data, a quarter of a million height samples for the mesh, and three times the grass. Not measured. If it is slow: lower `SurroundRingDepth` first, then `SurroundOuterDensity`.
- **Frame rate** from the extra grass and props. Same levers.
- **`SurroundTile`** must only ever be asked for its position. A caller that uses a highlight or height method on an out-of-bounds tile will fail. None was found in the code read.
- **No recipe features outside the board.** Lakes, outcrops and woods come from the palette (elevation and moisture) and do appear. Placed features (a crevice, a cover line, a named lake) are board-only, so the board can still look more composed than its surroundings.
- **Runtime terrain changes at the board's edge** rebuild playable tiles only. The surround mesh beside a changed edge tile goes stale. This was already true of the old ring.

## 6. Parked: the edge as a way out

Owner (2026-11-24): "The withdraw mechanic using the edge of the tile is an interesting option." Not built.

Today Withdraw (C1) needs the leader in the player's deployment zone and two presses. The idea: any edge of the board is a way out, so the outline means "leave the fight here". Open questions before it is specced:
- Does the whole party have to reach the edge, or the leader only?
- Is any edge an exit, or only some (the side you came from)?
- Do enemies use it too (a runner that escapes is the "enemy runner" goal already on the overhaul list)?
- What stops it trivialising reach and slay objectives?
