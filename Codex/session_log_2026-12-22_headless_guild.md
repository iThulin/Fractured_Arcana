# Headless guild decisions, 22 December 2026

Extended the existing campaign player, plan validation, CSV exports, replay
and comparison. The rules are in `docs/headless_combat_v1.md`. See
`tools/combat_playtest/README.md` for commands and policy options.

## Decisions

* Keep all four policies off in old plans to preserve comparisons. Use
  the existing test guild and game services. No new save types, changes
  to balance or finale rules, or access to a player's save.
* Keep the starting companion on trip one to make the opening comparable.
  Use only available new recruits as substitutes. Label every field battle
  with the deployed companion so summary groups retain their original inputs.
* Fill the field companion's equipment slots before the wizard's. Keep
  gear with its wearer so a rotation cannot silently strip the reserve.
  Prefer class stats and passives, with stable ties to make decisions
  inspectable. The score is a heuristic.
* Protect one treasury reserve for hiring, campus choices and construction.
  Allow one legally placed building tier per visit to spread investments
  across trips. Record actual charges, stock and functional tiers.
* Use enabled choices at the campus and on the road. Prefer scout contracts
  within reach because the atlas already supports revealing districts.
  Count each newly revealed district once and collect through the board.
  Leave aid and purge contracts open until the corresponding city deeds.
* Let the worker release the field scene before shutdown. One short case
  initially reported a leaked collision shape. It passed on its own and
  in the full rerun without suppressing the error.

## Compiled and run

The Mac Debug gate ended with `=== exit code: 0 ===`. ExportRelease also
compiled with zero warnings and errors. Ran the Debug game headless under
Godot 4.8 .NET. The card, map and enemy field checks passed. All 20 Python
tests passed. A dry run expanded 25 repeats into 100 guilds and up to 300
trips. The 100 guild batch was not executed.

The six suites `guild`, `equipment`, `recruitment`, `relief`, `campus` and
`quests` under `playtest-results/guild-20261221-*` recorded
25 cases, 52 returns and 75 battles. All reports passed validation. All 23
ordinary plans finished. Both 3x difficulty relief cases stopped in game.
The fixed party stopped after injury. The replacement deployed for trip
two and lost the timeline. The three combat smoke cases also passed.

* The combined suite recorded 12 trips, 18 equipment changes, five belt
  items, four hires, four substitutions, nine investments, 12 campus
  choices, nine road choices and four contract payouts. Nine trips met
  their field targets. The sample is too small for balance conclusions.
* The 180 gold reserve prevented both types of construction. A separate
  500 gold reserve probe skipped both hiring and investment. Checked
  decisions against the recorded roster, buildings and trip loadouts.
* All 18 short seed checks completed. Replaying combined case 3 matched
  all 50 decisions, 11 battles, 135 field events and three trips. The
  only differences were run time and case number. Resume launched zero
  workers. An earlier forage case replayed with no metric differences.
* The Mac worker still logs the existing certificate lookup message.
  Campus scenes report fallback resource paths for some building UIDs.

## Additional stress checks

These probes are separate from the six suites. Replay their recorded
manifests with the regular runner. In `guild-20261221-growth`, one guild
lost its timeline and one completed five trips. Neither could buy a tier
two upgrade. In `guild-20261221-upgrade` the 210 gold reserve prevented
the initial investment. The party reached the 40 round limit during a
village push. The campaign's moves counter read zero, but the fight
trace recorded 31 move actions through round 8 and none thereafter.
The counter increments only in debug combat. Use the action history
when investigating field movement. The runner excluded that case from
balance totals and retained the fight trace. Check the movement policy for that
objective separately. No changes were made to combat or movement rules.
With 125 gold reserved, `guild-20261221-save-up` completed four trips.
Extending it to ten in `guild-20261221-long` built all four training
priorities, then lost the timeline on trip eight with 48 materials left.
The next Training Grounds tier needed 150.

## Remaining verification

The rendered UI and Windows were not tested. Verify a road rescue and
a building upgrade in a longer run. The sampled recruits came from hiring
halls. District event and enclave fights, guardian launches, diplomacy
and the finale remain outside the automated policies.

## Rulings needed

None.
