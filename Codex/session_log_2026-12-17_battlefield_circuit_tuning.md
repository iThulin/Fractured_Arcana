# Battlefield circuit tuning, 17 December 2026

## Built

* The debug circuit starts in the quarry. The wizard can repeat a shuffle,
  including without a save. The Siege shortcut supplies a runner for the
  standard party of enemies. See docs/battlefield_playtest_alpha_v1.md.
* Capped armor from movement trails at the steps each card grants. All
  movement still imbues tiles. Updated the three cards and their upgrades.
* Separated the ritual sites from the stores and protected distinct approaches.
  The second relic wave approaches from the party entrance. Timed holds and
  protection fights respect imminent reinforcements through the deadline.
* Extended the Harbour extraction area, added an interceptor and gave full
  extraction a 15 gold campaign bonus via CombatOutcome and EncounterRouter.
  The value is a first test against the battle gold range of 18 to 30.
* Added breach, winch, arrival and exit information. Fixed lethal Storm Burst
  chaining and selection loss when a free strike kills a moving party member.

## Verification

The Mac build passed with the existing unreachable code warning in
CombatManager.EnemyIntents.cs. Ran the checkout headless with --verify-maps.
It passed all 126 map cases and the cargo award checks.

Ran the actual combat loop in an isolated Godot copy with scripted player
inputs. Matched the 12 layouts and three opening hands from the first pass.
The 36 mission runs won 31 times. Wins at full party HP fell from 17 to 12
with a six-round median. Of 36 pursuit runs, 32 won, two failed capture
and two were still chasing the rear wave in round 16. Both repetitions of
the lethal Storm Burst advanced past round 15. The six-enemy Abbey replay
continued to a normal defeat after the wizard died during movement.

No new assets, saves or campaign frequency changes. Human HUD readability,
the expedition payout screen and tactical play with other schools remain
unverified. The controller passed reactions. It measured rounds and actions.
Real player time still needs a human session.

## Rulings needed

None blocking. Check whether the bonus justifies taking both caches into
a real expedition and whether players notice the breach warning in time.
