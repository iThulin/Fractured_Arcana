# Session log, 2026-12-27: an on-screen hint about holding Alt

**Asked:** a short on-screen hint in battle about holding Alt. Magos said yes to it on 27 December. Branch `claude/project-thread-0ysacz`, from `combat/c3-posts` at `88115bc` (PRs 13 to 15 merged).

## Built

- `CombatUI.cs`: one more line in the turn panel (top right), under the hint: "Hold Alt to show element tiles." It has its own label, because every action rewrites the hint above it. Godot names the key, so a Mac says "Hold Option".
- `CombatManager.Outcome.cs`: the 0.2 s tick shows the line in deployment and in both sides' turns. It is off after the fight ends and in the Sundering's climax and frozen hall.
- `MovementZoneRenderer.GroundMarks.cs`, `HasElementsToShow`: the line shows only while Alt would show something. That is a frost, fire, lightning or earth tile on any map or, on a map with trees, any element or reaction. `HexGridManager.Canopy.cs` got `HasCanopy` for this. The trees themselves are unchanged.
- `tools/verify_canopy.gd`: four checks of that rule, with and without trees.

## Checked

**Compiled and run by Claude** in a Linux container with Godot 4.8 and a software renderer, Forward Mobile. Not run on the M2 or on Windows. The build ran on `88115bc`. The test and the battle ran just before PR 15, which touches none of the files here.

- `tools/build-check.sh`: exit code 0, no warnings.
- `tools/verify_canopy.gd`: 0 failures.
- The battle scene, seed 422, 14 by 12. On grassland the line stays off on an untouched map and with only an arcane tile. It comes on with a frost tile and goes again when fire turns that tile into steam. In the forest an arcane tile brings it on. It shows in deployment and in the player's turn, with Alt up or held. For the enemy's turn (on), victory, defeat, the frozen hall and the climax (all off) the phase was set by hand.
- The line fits on one line, also with the Mac's wording and under a hint of two lines.

## Not done

- The other key hints still name the Windows keys on a Mac: "Alt+click" for a station weapon, and "Ctrl+click" to shove. On a Mac the game takes Command+click for the shove, and macOS turns Ctrl+click into a right click.

## To verify in the game

1. A fight on a map with frost, fire, lightning or earth tiles: the line shows under the turn's hint, and goes when the last such tile is gone.
2. On the Mac: the line says "Hold Option".

## Rulings needed

None.
