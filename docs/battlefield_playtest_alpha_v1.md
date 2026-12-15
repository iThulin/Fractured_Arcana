# Battlefield Playtest Alpha

15 December 2026. Extend the encounter director, existing objective evaluator,
place data, post assignments, debug launcher and map verifier. Keep the 34%
director roll, scripted fights, saves and campaign outcome pipeline intact.
Use existing terrain, shapes and theme colours. No art dependency.

## Start a playtest

Choose **Battlefield Playtest** on the title screen of a debug build, or
open the combat launcher from Settings with Debug Mode enabled. Press
**Play 1/12**. You start at the village crossing on seed 9. Replay the same
setup, select **New seed**, or try **Same ground** to change the mission.
Repeat and comparison buttons restore the previous form. To change a party
member or enemy, edit the form and press **Launch Combat**. A new seed can
pick the same layout again.

| Key | View |
| --- | --- |
| O | Cycle the current objectives, including the next gate |
| F | Return to the last focused unit |
| F4 | Walkable ground, obstacles, boundaries and hazards |
| F5 | Relative height, brighter at the top |
| F6 | Sight from the selected unit |
| F7 | Enemy positions, with a second ring for guards and leaders |

Press an overlay key again to hide it. The double line follows blocked edges.
Small wedges point up traversable slopes. Gold names identify mission pieces.
The four overlays are available in launcher fights. They do not consume AP.

| Location | Compare on the same seed |
| --- | --- |
| Village | `village_square` and `village_capture` |
| Mountain Pass | `mountain_pass` and `pass_capture` |
| Oldgrowth Forest | `oldgrowth_shrine` and `oldgrowth_capture` |
| Ruined Abbey | `abbey_stores` and `abbey_ritual` |
| Fractured Observatory | `observatory_ring` and `observatory_ritual` |
| Open Pit Quarry | `quarry_rim` and `quarry_clear` |

## Rules

* Capture requires a surviving party member in the marked ground with no
  living enemy on it at two consecutive round ends. Structures, wards,
  absent units and friendly summons cannot claim ground. An empty or
  contested zone resets progress. The second tick at the end of round 6
  wins before the deadline is checked. Killing the defenders alone does
  not claim ground. A suitable defender keeps watch over the centre.
* Ritual uses three fixed, destructible anchors on open ground. Break two
  by the end of round 6. The ritual continues without defenders. Losing
  either deadline is a defeat. Existing objectives retain their end rules.
* Explicit annihilation in a template suppresses the generic objective
  roll. Normal null objectives outside templates still use it.
* A protection site belongs to a fight, is kept out of spawn slots and
  cannot be moved in deployment. Use the existing castle heart or ordinary
  ward rules on other maps. Both abbey and observatory variants have sites.
* Reuse legal, connected ground and the original map seed for comparisons.
  Sibling templates share the same fight selection. Authored pressure may
  differ between missions. Replaying a setup does not freeze card draws,
  AI choices or dice.

## Testing

Use the debug launcher to repeat a setup, roll a seed, switch to a compatible
mission or play the next curated setup. Keep school, party, deck and roster.
Show the last result in the launcher. Report ordinary player move actions,
losses, objective and round, with the template, layout and resolved seed.
Inspect final deployments after guards and pickets. Report sight and basic
attack reach separately. These report potential attacks. Enemy intent may differ.
Use optional, noninteractive overlays for terrain, height, sight and enemy
positions. Ground edges mark impassable boundaries. Keep gates up to date.

Run the map checks, including compact and large parties, alternate routes,
sentry and objective access, and test both sides of each deadline. Exercise
the launcher in Godot. Human playtests should compare the first meaningful
decision, contact round, turns spent travelling and time after the fight
feels decided. Defer escort, new locations and campaign frequency tuning.
