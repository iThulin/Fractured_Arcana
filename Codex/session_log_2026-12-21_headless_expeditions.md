# Headless expeditions, 21 December 2026

Extended the existing Debug player on the working tree at `43f35be`.
See [the plan](../docs/headless_combat_v1.md) and
[the run guide](../tools/combat_playtest/README.md#play-a-campaign).

## What changed

The expedition, forage, recovery and campaign suites use one temporary
guild per case. A test party deploys through StrategicView, makes tile
orders, responds to scouts and patrols, plays real fights, drafts and
returns through the game. Calendar and world ticks advance between trips.
No save fields, balance values or finale rules changed.

The runner checks results against engine completions. It records field
events, trips, fights, carried and banked loot, injuries, recovery and deck
growth. It supports parallel batches, replay, resume and paired comparisons.
A timeline can end during a battle with no return to bank. Keep that
battle and exclude unfinished cases from aggregate outcomes.

## Decisions

* Interpret "oot" as loot. Include site rewards, combat drops, draft
  decisions and extraction because a lost trip can still add a card.
* Use the selected companion and school after founding to compare the
  same party across policies. Wait for recovery by default. Stop if that
  companion is lost so the party being measured stays consistent.
* Prefer a safe return when hunted. Emergency extraction can cost an
  injury or a death. Keep immediate extraction as a comparison.
* Seed patrol placement, the campaign pin, combat layouts and rewards
  only for the test. Separate worker processes otherwise disagreed about
  the first encounter in the same world.
* A brazier occupied the wizard's spawn in a kiln. Use the deployment
  zone and prefer a safe tile. Capture the deployed roster before the
  opening hazards so a real death cannot become a setup failure.
* Fixed a live ImbuePath cleanup error after a caster died. A fallen or
  freed caster no longer receives armor or a health bar refresh.

## Checks and observations

Compiled Debug with `bash tools/build-check.sh` and read `build.log` through
`=== exit code: 0 ===`. ExportRelease also compiled. Both builds reported
zero warnings and errors. Ran the Debug game with Godot 4.8 .NET headless
on macOS. The 247 card, 126 map and enemy field checks passed. All 15
Python tests passed. The full prologue skip logs a missing data warning
even with panels loaded. Godot also prints the macOS certificate diagnostic.

All three smoke fights passed. The four field suites and an eight case
party comparison produced 21 valid reports on the final build. Of those,
16 completed the itinerary and five stopped for injury, death or timeline
loss. The player won 49 of 57 battles and banked resources on 30 of 37
returns. These cases overlap and are for verification. Replay the wider
party comparison with `--replay playtest-results/final-20261221-variety`.

The ignored `playtest-results/final-20261221-campaign` batch recorded
three finished plans and one lost timeline. The four guilds won 17 of 20
battles, banked 611 gold, slotted 17 cards and collected four items. Nine
of eleven returns banked resources and seven met the travel targets.
All seven injuries healed while waiting. One deck grew from 10 to 16
cards. A replay matched the trip, battle and event CSV files byte for
byte. Resume launched zero workers. Separate probes excluded a round
limit, stopped for injury without waiting and stopped at day 307 before
the final moon. A dry run expanded 100 guilds and up to 300 expeditions.

## Remaining verification

The policy does not run the campus, equip drops, solve quest chains,
recruit replacements or enter the finale. Verify interactive deployment,
reward screens and the strategic return in a rendered session. Confirm
behavior on Windows and sample more worlds before balancing. The small
batches measure this player's decisions and cannot establish human win rates.

## Rulings needed

None.
