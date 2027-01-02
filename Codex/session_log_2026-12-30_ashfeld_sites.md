# Ashfeld Phase D, sites and actors

ExpeditionMiniatures bakes temporary silhouettes into shared single-surface
meshes. ExpeditionWindow3D checks the live overlay, fog, consumption and
site knowledge before choosing a shape. A closed seal covers an unknown
site. Town and city scenery take precedence over a duplicate settlement.
Objective rings, guard barricades and rumors remain separate cues.

ExpeditionManager sends patrol positions with their permitted intent,
hostility and destination in one feed. The renderer offsets shared tiles,
stacks site, cost and actor information for inspection, and shows neutral
paths on inspection. A hunt keeps a visible warning. The party carries
a folded school standard. Castle movement begins with a weight shift.

## Model handoff

Use GLB, one Blender unit per game unit, applied transforms, normals and UVs.
Place the origin at ground contact, with local forward along Godot negative Z.
Use a socket pivot for detachable flags and packs. Suggested runtime folder
is `Assets/Overworld/Expedition/`. Keep source scenes in `art_source/`.

| Priority | Models | Starting size in game units |
| --- | --- | --- |
| First | Barricaded tent with crossed stakes, low rest awning with hearth, raised negotiation pavilion with paired poles | 0.8 to 1.0 across. Vary height from 0.4 at rest to 1.0 for the pavilion. |
| First | Cloaked walker, two packs, folded Academy pennant, patrol group with forked pennant, covered wagon | Party within 1.1 across. Patrol about 0.7 across. Wagon 0.8 long. |
| Next | Broken arch, shrine stones with floating focus, chest, cache lean-to with crates, neutral closed seal | 0.6 to 0.9 across. Leave open space through the arch. |
| Next | Watchtower, guard barricade, barred prison gate, stepped citadel, town roofs and bell tower | About 0.9 across per site, 1.4 across for a village. |
| Later | Walking castle with separate legs, hull, stacks and school heart | Match existing chassis, about 0.8 across. |

## Verification

The Windows build gate exited 0 with one existing CS0649 warning.
Godot 4.8 Forward+ ran at 1600 by 900 on primary landscape screen 1.
The review used a disposable seed 9 save with extra sites and patrols
arranged around (67,47). See `Codex outputs/sites-final/quiet.png` and
`Codex outputs/sites-final/review.png`. These are a staged comparison.
Two unknown kinds shared the same seal mesh. The consumed combat site
had no active combat mesh. A rest site, patrol and party shared one tile.
A screen pick moved to (68,48) and spent three rations. Patrol interception
then loaded Battlefield.tscn. An earlier probe tried to read the departed
scene. The corrected final run checked the transition and exited cleanly.

Still to verify in play are a warfront objective, Foreboding and True Names
combinations, the castle gait and a fresh player's grayscale recognition.
Crowded labels can reach the HUD at the edges of the view. Final model
imports and animation rigs await the art kit.

## Rulings needed

None for gameplay. Review the first silhouettes at travel zoom before
producing variants.
