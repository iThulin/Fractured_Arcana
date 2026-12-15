# Combat map approaches (2026-12-14)

This extends village variety, advancing fights and the cover report. See
`docs/village_variety_v1.md`, `docs/advancing_fights_v1.md` and
`docs/cover_and_zoc_v1.md`.

## Scale

Keep the scene radius, the movement rules and the scale of units. Place files
use metres with a one metre hex radius. Convert between the two spaces when
placing the board, the buildings and the scenery. The layout and the number
of tiles should agree with the design even when the scene radius changes.

## Village sites

Keep the existing junctions. Give some sites a market hall with streets on
both sides, others a river with a main crossing and a second way across.
The site seed chooses the plan and its orientation. Keep the hall low enough
to see the two streets, and use the same paths for the scenery and the board.

* For a stand, contest the main crossing or the space beside the hall.
* For a fixed reach fight, defend that point. The player can go around.
* For an advance, keep the first defenders on the approach, open the two
  routes together at the first gate and post the second group by the main
  route. Keep the exit gated until the last stage.
* Keep object sites and closed ground out of initial deployment. Check the
  routes to work each winch and reach each post in stage order.
* Keep the existing authored fallback and template frequencies.

## Opening sightlines

Use the existing visibility target on generated villages and rolling field
maps. Look at lines between actual deployment tiles after the existing
connectivity pass. Only intervene on an exposed opening. Add at most two
pieces of high cover, with low cover beside them where space permits. Use
the biome palette in the field and a temporary barricade in a village.
Preserve a walkable way around every addition, including on the current
side of a gate. Protect spawns, objectives and map objects. A missed target
remains a warning. Never reroll the board for cover.

## Verification

Compare the same seeds with the battlefield scene's actual radius. Check
visibility, cover, connected spawns, staged access and repeat visits. Review
both routes in each new plan. Recheck the authored village and ordinary
field recipes. Camera readability and pacing still need playtesting.

## Try it

Use the combat debug launcher with the biome and deployment left on their
defaults. Pick a template and enter a map seed. Zero rolls a new seed.
Keep the template, terrain, roster and other settings fixed for a replay.
The map seed controls the grid, not the encounter director's template roll.

* Seed 9 has two river crossings. Try `village_push` and work the first winch.
* Seed 12 has a market hall. Try `occupied_village` and go behind the hall,
  then `village_square` to hold the street in front.
* Seed 11 has a ruined hall. Seed 6 has a bend.

After building, run `godot --headless -- --verify-maps` with the Mono build.
This uses the grid from Battlefield.tscn, stops before drawing scenery,
and exits with code 1 on a failed check. It checks the opening deployment,
objective access, both alternate routes on the new plans, closed stages,
winches, defender posts and the route to the exit. The usual tactical
warnings remain advisory outside the selected village regression cases.
