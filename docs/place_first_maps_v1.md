# Place-first maps (spec v1.1, 2026-12-09)

**Status:** spec, ruled. No code written. Build waits on one thing: PC1 and the place kits are still uncommitted in the Mac checkout (20 files on `combat/c3-posts`, on top of `fde9551`), and PF-R4 says they are committed first.

Follows `docs/place_kits_blockout_v1.md`, whose v1.1 build compiled and played on 2026-12-08.

## 1. Why

Magos, after playing the place kits at 2 metres a tile: "nominally correct, but it feels like the size of the map constrained our build, rather than the map build being a consequence of the terrain we built." And: "building a bigger map and then restricting it is going to be the key to what I want the game to play like."

The kits chose a board size first and fitted a village into it. This spec reverses the order: build the place at its real size, then cut the fight out of it.

## 2. Rulings (Magos, 2026-12-09)

- **Build the place bigger than the fight and restrict play to part of it.**
- **Fixed play area for most fight types; advancing where it fits** ("advancing feels correct for what I want").
- **No tile budget.** A cap would be arbitrary while it is unknown what limits the Mac and the fight types are still being prototyped. Measure instead (section 7).
- **Village first.**
- **PF-R1.** Places are authored by hand as data files, in metres, for the first three. Generating places comes after the pattern is proven.
- **PF-R2.** A template names a place and a fight in it, replacing its recipe list.
- **PF-R3.** In an advancing fight, the area behind stays open.
- **PF-R4.** Commit PC1 and the place kits before this work starts.
- No streaming or loading as you move (Claude's recommendation on the 2026-11-24 measurements: the frame is bound by pixels shaded, not by how much map exists). Not objected to.

## 3. What the engine already has

Read from the live checkout (`combat/c3-posts`):

- `Tiles` is the board. Everything with rules reads it (about 400 references in `Combat/Core` alone). `GenerateBaseGrid` fills it from `MapShapeBuilder.Build`, one `HexTile` node per tile.
- **`VistaTiles`** (`HexGridManager.Vista.cs`): the ground outside the board. Each is a real `TileData` (terrain, height) with a bare `SurroundTile` node, sampled from the same field as the board, "NEVER in Tiles", so pathfinding, spawns, zones and AI cannot see it. Drawn as one merged mesh, with grass and objects thinned by distance. Grown ring by ring outward from the board's edge, up to 24 rings.

So the engine already has both kinds of ground: ground with rules and ground that is only drawn, in the same data shape. The work is deciding which is which from the place, not from a rectangle.

## 4. The model

**A place** is authored once, in metres, with its own orientation and no board in mind:

- streets (lines with a width), buildings (centre, size, rotation, style), walls and fences, fields and yards, props;
- **areas**: named patches of ground (the street, the square, the churchyard, the mill yard), each a simple outline in metres. An area's tiles are the tiles inside its outline that no building stands on.

**A fight** names which areas are in play, where the party starts, where the enemy starts and where the objective is. The deployment axis comes from those points.

- Tiles in the fight's areas go into `Tiles` and have rules.
- Everything else in the place is scenery on `VistaTiles`: the same buildings and roads, with no rules.
- The edge of play is whatever the place puts there: a house wall, a fence, a cliff, the curtain wall. Where an area's outline crosses open ground, a low feature (hedge, fence, ditch) is placed along it.

Board size and shape are outputs.

## 5. Stages

| Stage | Work | Gate (by play) |
|---|---|---|
| PF1 | The place file and its loader. A `layout` board shape: `Tiles` is the union of the fight's areas. Structures, paths and walls placed from metres, reusing the place-kit paints. The village, with one fixed fight in the street and square | The street is as wide as a street. Nothing about the layout is explained by a board edge |
| PF2 | Scenery: the rest of the place on `VistaTiles` (roads and fields painted onto vista ground, buildings drawn with no tiles) | The village visibly continues past the edge of play in every direction |
| PF3 | Advancing: a fight lists its areas in order with a gate between them. Reaching a gate opens the next area: its vista ground becomes tiles with rules | A reach fight is played as a push through three areas, and the enemy's turn does not slow as the areas open |
| PF4 | The pass and the siege lines rebuilt as places. The three `tp_*.json` kit recipes retired | All three templates pass PF1's gate |

PF1 and PF2 are the "fixed" ruling. PF3 is "advancing", and the risky one: `Tiles` changes mid-fight and the ground is one merged mesh.

## 6. Findings and what is still to verify

Found:
- Vista ground is `TileData`, so a road or a field can be painted on it by setting its terrain, and a building's shape can be placed at a vista tile's position. PF2 needs no new kind of ground.
- PF3 is a move of `TileData` from `VistaTiles` to `Tiles` plus a real tile node, not a new generation pass.
- Vista ground reaches at most 24 rings (about 40 metres) from the nearest playable tile. Scenery further out than that has no ground under it. A village wider than that needs areas spread across it, or the depth raised.

Still to verify before PF1 is built:
- What assumes the board is one connected, roughly convex blob: spawn zones, `EnsureConnectivityBetweenSpawns`, the camera's framing, the barrier's run-off, the vista height relaxation at the seam.
- How the continuous ground mesh and the surround mesh join, and what a mid-fight rebuild of both costs (PF3).
- Enemy planning: what scales with the size of `Tiles`.

## 7. Measuring instead of a budget

Each fight writes to the log, and to telemetry: playable tiles, scenery tiles, the longest enemy turn in milliseconds, and the frame time at the start of round 1. After the three places have been played on the MacBook, a limit is set from those numbers, if one is needed at all.
