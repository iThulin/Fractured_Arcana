# Six field locations (2026-12-14)

Added six authored places to the encounter director with 18 mission templates
and 24 layouts. See `docs/field_places_v1.md`. The first template in each row
uses different ground with seeds 1 and 2 in the combat launcher. Leave the
recipe and objective at their template defaults.

| Place | Two layouts | Other templates |
| --- | --- | --- |
| Oldgrowth Forest | oldgrowth_shrine | oldgrowth_hunt, oldgrowth_ambush |
| Flooded Marsh | marsh_hamlet | marsh_ferry, marsh_caches |
| Ruined Abbey | abbey_relic | abbey_procession, abbey_stores |
| Open Pit Quarry | quarry_foreman | quarry_rim, quarry_stores |
| Smugglers' Harbour | harbour_raid | harbour_blockade, harbour_escape |
| Fractured Observatory | observatory_anchor | observatory_crossing, observatory_ring |

Solid trees and masonry, permanent water and rifts, and graded quarry roads
shape the walkable ground. Plank walks follow the paths. The harbour has
a wreck and the observatory has an orrery. Stores and caches use the authored
sites. Seize needs two carriers, so bring at least one companion. Crossings
use the existing stage and winch rules. No save changes.

Compiled and ran Godot headless. All 80 map checks passed, including both
roster sizes on every new layout. A temporary launcher test reached the first
player turn on all 24. It also checked access beside the mission objects,
picked up two caches and checked the route out on every extraction layout.
The abbey and observatory each kept the exit closed until the second winch.
Moving a broken wall brought the abbey entrance from 39 to 52 reachable
tiles before opening the first gate.

The art uses the current blockout materials. Check the camera past trees
and walls, readability of the planks and steps, enemy timing over full
fights and the frequency of these places during a campaign in the game.
No full campaign or manual playthrough was run.

## Rulings needed

None.
