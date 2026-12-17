# Battlefield Playtest Alpha

15 December 2026. Extend the encounter director, existing objective evaluator,
place data, post assignments, debug launcher and map verifier. Keep the 34%
director roll, scripted fights, saves and campaign outcome pipeline intact.
Use existing terrain, shapes and theme colours. No art dependency.

## Start a playtest

Choose **Battlefield Playtest** on the title screen of a debug build, or
open the combat launcher from Settings with Debug Mode enabled. Press
**Play 1/12**. You start at Quarry Rim on seed 1. Replay the same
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
  differ between missions. Use the same debug deck and a nonzero Wizard shuffle for
  repeatable wizard draws. AI choices, dice and other decks can still vary.

## Circuit tuning, 17 December 2026

Start with Quarry, Village Square, Mountain Pass and Siege Battery. The next
stops are Oldgrowth, Ferry, Abbey Relic, Harbour, Observatory Ritual, Broken
Spans, Abbey Ritual and Street by Street. The Siege shortcut adds a second
soldier to the standard trio so someone can light the fire. Manual launch
preserves your roster. With no save, the debug wizard uses the selected
school's starter deck. Wizard shuffle defaults to 11. Try 13 and 33 as
alternate hands, or 0 for normal random shuffling.

* Movement trails still imbue every tile. Each cast earns armor only on
  actual movement, up to the number of bonus tiles it grants. Tremor Step
  can grant 6 armor at base, Frost Step 4 and Glare Ice 3. This applies
  to those cards throughout the game.
* The timed hold and protect templates honor incoming reinforcements
  shown for the next round. Arrivals beyond the deadline are suppressed.
  The second relic wave approaches from the party entrance. A breach on
  ordinary hold maps requires just one enemy in the zone at round end.
* A Harbour extraction win adds 15 campaign gold through the normal
  reward path. Clearing still ends the encounter with its ordinary reward.
  The exit includes tiles within three walking steps of the party anchor.
  One interceptor approaches that entrance on round 4.
* Ritual sites are independent of the stores. A sentry covers the inner
  Abbey room or the Observatory outer arc. Shooters watch the other sites.
  The six-round timer and two-anchor target are unchanged.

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
