# Headless combat player, 20 December 2026

Built on the updated checkout at `43f35be`. See
[the run guide](../tools/combat_playtest/README.md) and
[design record](../docs/headless_combat_v1.md).

## Built and run

Extended Battlefield Playtest with a Debug player for movement, objectives,
weapon techniques, reactions and supported starter spells. Each encounter
gets a fresh headless Godot process and a checked temporary profile to keep
the real guild out of the tests. Added eight suites, custom plans, concurrent
workers, per-case JSON, CSV summaries, resume, replay and paired comparisons.
Added potential entry and last breach warnings for ordinary zone defense.

Shared legacy speed parsing with the card verifier. Accepted all and highest
only as gain_attunement selectors. The 247 cards passed. A bad speed and an
invalid selector in a temporary copy still produced two errors. No card
data or speed behavior changed.

Compiled Debug with `bash tools/build-check.sh` and read `build.log` through
`=== exit code: 0 ===`. Debug and ExportRelease had zero errors and warnings.
Ran Godot 4.8 .NET headless on macOS. All 126 map checks, enemy field checks
and nine Python tests passed. A launch without a scratch profile failed
safely. Forced a timeout, resumed and checked that finished cases were
skipped. The engine still printed its macOS certificate diagnostic. An
isolated experiment build also reported NU1900 during package restore.

## Decisions and observations

Local results are in the ignored `playtest-results/` directory. The
`20261220-balance` folder retains development runs and isolated variants.
The `checked-*` folders contain checks against the final build.

* During development the player won 83/84 companion fights with 19
  companion knockouts, 12/12 circuit fights and 22/22 regional fights.
  Track losses of party members separately from the fight result.
* In paired Miro trials, a free first disengage raised wins from 18 to 19
  across 29 completed pairs. Two more starting HP raised wins from 19 to
  21 across 30 pairs with the same 18 companion knockouts. Leave both
  changes out. These small differences mix close and ordinary starts.
* Standard forest capture produced 9/12 wins. Substituting Hess produced
  1/12. Moving the first wave to round four or reducing the death spawn
  from two packs to one each left the same 1/12. Neither variant changed
  the losing outcomes, so keep the original settings.
* The final village suite produced 6/12 wins. Verified the warning strings
  in round snapshots. Replayed the Deathburst stall after the player began
  waiting for open priority before ending the turn. It won on round 14.
  Miro case 23 still reaches round 40 with opposing turrets after both
  heroes fall. The runner reports an incomplete case. Keep survivor rules.
* Across 12 three-fight routes Brannoc's parties cleared 6/6 and Miro's
  cleared 0/6. Four parties lost a fight and two stopped after a victory
  with a fallen hero. All 17 HP transitions in 29 fights matched, including
  12 carrying damage. Repeated the routes with the same outcomes. Prioritize
  human testing of Miro's positioning before tuning HP.

## Remaining verification

No full campaign or expedition travel, recovery, loot or reward tests.
The route carries HP only. Check warning fit at narrow resolutions in the
rendered game. Verify other operating systems and player decisions for
unsupported card choices. No finale changes or tests. No commits.

## Rulings needed

None.
