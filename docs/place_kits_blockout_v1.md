# Place kits, blockout (v1.1, 2026-12-08)

**Status, 2026-12-27:** superseded. The village, the pass and the siege lines are now built as places (`docs/place_first_maps_v1.md`), and the recipe features below were removed with the last map that used them. The building shapes and the scale ruling (one tile is about 2 metres) still stand.

**Status:** written to the Mac checkout (`combat/c3-posts`, on top of the uncommitted PC1 work). v1 compiled and ran; **v1.1 is not compiled or played.** Blockout shapes only; finished art replaces them later without changing footprints or rules.

## Why

PC1 was built and played on 2026-12-08. Magos: the three templates could be told apart, "but only from the actions required. The maps were all basically identical." The PC1 gate is passed on play and failed on place. He supplied three painted mockups and ruled: block the maps out now, finished art later, buildings are full cover.

## Rulings after playing v1 (Magos, 2026-12-08)

- **Scale: one tile is roughly 2 metres.** v1's buildings were a scale model of a village. The player should be fighting between buildings.
- **The Mountain Pass must change the playable board itself** into a long narrow channel. Rock pieces laid on an ordinary board left ground outside them that a unit could teleport onto.
- The siege map had the same scale problem, less badly.

## What a place kit is

A purpose-built recipe per template: a short fixed list of pieces placed relative to the fight's own axis. The pieces block and give cover, so the place changes how the fight is played as well as how it looks.

| Template | Recipe | Board | Pieces |
|---|---|---|---|
| Mountain Pass | `pass_ruins` | A strip 18 by 7 along the axis; the two outer rows are cliff, leaving a channel 5 tiles wide | Cliff both sides with three rows of rock drawn beyond them off the board, an old wall across the enemy's side with one gap, a low broken wall on yours, a roofless ruin against the cliff, two standing stones, a path |
| Occupied Village | `village` | 18 by 9, grown to 24 by 14 by the reach rule (336 tiles) | A road three tiles wide, a lane across it, two houses (3 by 4), a barn (3 by 5), a church (3 by 6) with a 12 metre tower, a well, haystacks, a fence |
| Siege Battery | `siege_lines` | 20 by 13 | The barrier as a 6 metre curtain wall, two 9 metre towers and two houses behind it, siege works, two tents, a barricade and crates in front |

All three boards are parallelograms with the deployment axis fixed along their length, so "along" and "across" in the recipe are the board's own rows. All three use a warm, low sun.

## Recipe features (`HexGridManager.PlaceKits.cs`)

| Feature | What it does |
|---|---|
| `path` | A strip of ground (`terrain`, default sand, standing in for dirt) from `from` to `to`, `width` tiles each side, cleared of obstacles. Paves water (a ford). Goes round structures |
| `structure` | A building `length` by `width` tiles. Blocks movement and sight, cannot be broken. The footprint is every tile whose centre is inside the building's rectangle, so walls and blocked tiles agree. `style`: house, barn, church, tower, gatehouse, ruin, siege_works, tent |
| `edge_walls` | Cliff on every tile along the board's two long sides, and `rows` of taller rock drawn beyond them, off the board |
| `kit_line` | A wall or fence run with gaps |
| `kit_obstacle` | One obstacle on one tile |
| `kit_patch` | A patch of ground |

Every coord takes `<key>_axis` and `<key>_flank` offsets from the usual token (default the midpoint).

Shape sizes in metres: house walls 3.0 with a 2.2 roof; barn 3.4 and 2.6; church nave 5.0 and 3.0, tower 12 with a 4 metre spire; tower 9; tent 2.8; curtain wall 6; cliff 5 with 8 to 13 beyond.

## Other changes

- **Templates** gain `terrains` and `barrier_wall`.
- **Obstacle catalog:** `curtain_wall`, `ruined_wall`, `well`, `haystack`, `cliff`.
- Each template lists only its kit recipe. The older battlefields stay in the ordinary rotation.

Patched live files: `HexGridManager.Recipes.cs`, `HexGridManager.Visuals.cs`, `CombatManager.Obstructions.cs`, `EncounterTemplate.cs`, `EncounterDirector.cs`, `obstacle_catalog.json`, `encounter_templates.json`.

## How the layouts were checked

No engine was available, so the three recipes were run through a small script that applies the same footprint, path and edge rules to the same board shape and prints the board. It confirmed: no building overlaps another, the road is clear end to end, neither anchor nor the midpoint is covered, and the pass has no playable tile outside its cliffs. It does not model spawn zones, the barrier's gate, the reach exit's barricade ring or terrain height.

## Known limits

- **The village is 336 tiles**, about three times an ordinary board. The MacBook was at 13 fps on a bare grassland board in November.
- **No stream or bridge in the village.**
- **The pass's ends are open ground**, not cliff: the rock runs along the sides only.
- **The barrier's start line still says "palisade"** when the wall is stone.
- **Sand stands in for dirt.**
- **A connectivity pass can clear a tile inside a building.** The shape is still drawn whole.
- **Camera and light are untouched** beyond the recipes' own sun.
- A building at 60 or 120 degrees to the road is possible (`dir`), but the three kits use only "along the axis".

## Verification owed (Magos)

1. Build.
2. Mountain Pass: no tile outside the cliffs can be targeted or teleported to. The channel is 5 wide. Rock rises beyond the cliffs.
3. Village: a unit beside a house is clearly smaller than its wall. The road is three tiles wide and walkable end to end. Frame rate on the MacBook.
4. Siege Battery: the wall stands well above a unit; the gate and winch still work; the towers stand behind it.
5. Structures: a unit cannot enter one, cannot target through one, and shows full cover behind one.
6. Regenerate each several times: no piece lands on a deployment tile, and the village's far exit is not buried.

## Rulings needed

- **PK1.** Templates use only their kit recipe for now. Default: yes.
- **PK2.** Next after play: camera pitch and light, then a placed stream and bridge. Default: yes.
- **PK3.** If the village is too slow on the MacBook: shrink the board, or accept it and fix it in the performance pass. Default: accept and note it.
