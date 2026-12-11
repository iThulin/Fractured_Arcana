# Session log 2026-12-09: PF1, the village as a place

Stage PF1 of `docs/place_first_maps_v1.md`. Delivered as one patch (`pf1_village_place.patch`) against `combat/c3-posts` at `52cfbf5`. **Not compiled and not run by Claude**: the session had no checkout on a connected computer and no dotnet. The patch was checked to apply cleanly, and the layout was checked with a Python mirror of the footprint, wall and connectivity rules.

## What was built

- `Data/Places/village.json`: the village in metres. x along the main street, y south, the square at 0,0. 21 buildings, 11 of them touching the fight; a 5 m street, a paved square, a lane south, fences, a churchyard wall, props. Three areas (`west_street`, `square`, `east_street`) and one fight, `street_to_square`.
- `PlaceLayout.cs` (new): the data classes and `PlaceRegistry` (loads `Data/Places/*.json`, System.Text.Json).
- `HexGridManager.Places.cs` (new partial): `PlaceBoardCoords` (the board is the tiles inside the fight's areas, kept to the part connected to the party), `ApplyPlaceAnchors` (the fight's two points are the layout anchors, its facing is the layout axis), `PaintActivePlace` (ground, buildings, walls, props, before the spawn plan), `PaintPlaceScenery` (streets carry on across the out-of-bounds ground; that ground grows nothing under a building; logs the map's size).
- `HexGridManager.PlaceKits.cs` (Claude's own file, reworked): a structure is now stored by its centre. `PlaceStructureAt` is the core in metres; the tile-based `structure` feature calls it and places the same footprint as before. A place's building is drawn even when none of it is on the board, standing on the out-of-bounds ground.
- `Data/Maps/pl_village_street.json`: recipe `village_street`, which names `place: village`, `fight: street_to_square`. Flat ground.
- `encounter_templates.json`: `occupied_village` now uses `village_street`; its pursuit arrives at `player_anchor` (was `axis:-5`).

Live-file patches (each matched exactly once): `MapRecipe.cs` (fields `Place`, `Fight`; parse; copy in `WithSkin`), `HexGridManager.Generation.cs` (`GenerateBaseGrid` asks the place for its tiles first), `HexGridManager.cs` (`GenerateMap` calls `ApplyPlaceAnchors`, `PaintActivePlace`, `PaintPlaceScenery`).

## Departures from the spec

- Part of PF2 came early: every building of the place is drawn, on or off the board, and the streets are painted on the out-of-bounds ground. Still PF2: walls and props past the board, and closing an edge that crosses open ground.
- Place x runs along a hex row (30 degrees off world X at facing 0), not along world X. A street along x is then a clean row of tiles.
- The village's ground is flat. Relief for a place has no authoring yet.

## Simulated numbers (not measured in the game)

370 tiles on the board, 280 open. Party to far end: 26 tiles apart, 27 to walk. House front to house front: 7 open rows (10.5 m), 3 of them paved. The point half way between the two ends is the middle of the square and is open. Every open tile can be walked to from the party.

## Known limits

- The street is one straight sight line and every piece of cover on it is low. Expect the tactics log to warn about visibility.
- The west and east ends of the street are open board edges (the street carries on past them as scenery).
- `tp_village.json` is no longer used by a template. It is retired with the others in PF4.
- A reach fight still logs "board grown by 3"; the growth has no effect on a place.
- Spec section 7: tile counts are logged (`[Place] ... tile(s) on the board`). Longest enemy turn and frame time at round 1 are not logged yet.

## To verify in the game

1. Build. Then debug launcher, template `occupied_village`.
2. Log shows `[Place] Loaded 1 place(s)`, the anchors line and the size line; no `[Place]` warning.
3. Buildings stand where the blocked tiles are; houses past the board stand on the ground, with no grass or trees through them.
4. The enemy starts in the square, the way out is at the east end with its barricade, the pursuit arrives behind the party.
5. Mountain pass and siege templates look as they did (they go through the reworked structure code).
6. The gate: the street is as wide as a street, and nothing about the layout is explained by a board edge.
