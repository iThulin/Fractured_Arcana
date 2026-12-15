# Combat map generation, 2026-12-14

See `docs/combat_map_approaches_v1.md` for the design and launcher seeds.

## Built

Place coordinates and footprints now use the same hex scale as the live
scene. Market halls and double river crossings join the village plans.
A village spawn search stops at closed ground. Exposed procedural openings
can receive up to two sight blockers and adjacent low cover. The debug
launcher accepts a seed and a random launch starts at its reported seed.

## Checked

Compiled using `bash tools/build-check.sh` and ran in Godot 4.8 Mono on
macOS, headless. The new `--verify-maps` pass covered 24 boards. A separate
harness launched `village_push` (seed 9) and `occupied_village` (seed 12)
through the launcher and into the first player turn. Both restored the seed.
Both gates and winches stood on 9. The exit barricade stood on 12.

For seeds 1 through 36, three party slots and six enemy slots, the mean
fraction of deployment pairs with sight fell from 98% to 18% across
reach, hold and push. All 108 revised village layouts met the 50% maximum.
For 15 seeds each on rolling_hills, ford, heathland, shattered_grove,
highland_crags, warren and terraces, with a midpoint hold and no obstruction,
the mean fell from 90% to 47%. Some field maps still miss the recipe targets.
These measurements describe deployment zones before AI posts and objects.

## Still to play

Check camera clearance, performance and time to first contact on the bigger
boards. Play the two ways round the hall and across the river, and complete
a push by working, breaking and clearing gates in separate runs. The checks
simulate stage opening and do not test the cards or play through a victory.
The existing scene UID fallback for CombatUI and empty canopy warning remain.
There are no new art assets, objective rules, enemy AI changes or save fields.

## Rulings needed

None to run this pass. Decide after play whether the longer village
approaches need shorter start distances.
