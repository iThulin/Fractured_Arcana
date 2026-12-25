# Balance baseline and offline dashboard, 22 December 2026

## What was built

* Added the baseline plan, working targets and offline report to the
  existing Python playtest tools. See [the guide](../tools/combat_playtest/README.md#balance-dashboard)
  and [the design](../docs/balance_dashboard_v1.md). The report has seven
  views, case details, individual replays and CSV exports.
* The [frozen reference](../tools/combat_playtest/baseline-v1.json.gz)
  contains expanded inputs and compact results. It rebuilds without
  Godot. Keep raw results locally for full logs. The original local report
  is `playtest-results/balance-v1/dashboard.html`.
* Count moves in headless field combat. Use the test guild's starter deck
  in fixed fights. During setup a companion could cause the debug deck
  editor to infer another school. Discarded that trial before measuring.
* Keep recorded stops. Exclude entire incomplete cases and any pair
  missing a recorded outcome. Preserve the earlier snapshot on replay so
  interrupted batches can resume. Keep engine and input fingerprints
  separate across snapshots. Targets are provisional and apply to the bot.

## Frozen reference

The baseline recorded HEAD `5a6c49d` with local headless changes later
included in `18c5905`. Its build and data fingerprint starts with
`befb895337d5`. It predates the newer item work. All 496 inputs ran.
482 cases scored, including ten recorded stops, with 690 battles in those
cases. Fourteen hit the round limit. There were no engine errors or timeouts.

| Suite | Scored / planned | What happened |
| --- | ---: | --- |
| School pairs | 328 / 336 | 280 victories. All eight limits were against Workshop. |
| Regional | 44 / 44 | 44 victories with the default pair. |
| Circuit | 23 / 24 | 23 victories. Case 12 hit the limit in the marsh. |
| Attrition | 12 / 12 | Six routes won. Two stopped early. |
| Guild | 21 / 24 | 16 plans finished. Five stopped. 78 wins in 86 battles. |
| Equipment | 23 / 24 | 22 plans finished. Seven complete off versus best pairs. |
| Strategy | 27 / 28 | 25 finished. Four seeds per policy at most. |
| Growth | 4 / 4 | All reached seven trips. None upgraded a building. |

### Next balance tests in priority order

1. Inspect expedition costs first. In Guild, 49 of 55 trips extracted,
   including 16 emergency returns. Only 28 trips met both field targets.
   Injuries affected 13 of 16 emergency returns, 4 of 33 ordinary
   extractions and all 6 failed extractions. A difficult encounter can
   explain both outcomes. Compare return policies on more matched worlds
   while keeping gear, route preference and school fixed. Track injuries,
   days, loot, deaths and targets together.
2. Inspect the limits before changing enemy values. All eight stalled
   school pairs had a Clockwork Bulwark at the start of the final round.
   In all five Adept limits it was the sole remaining enemy. Check target
   selection, reachable attacks and the bot's card choices. Enchanter
   won 20 of 41 and Necromancer 25 of 42. Arcanist and Elementalist each
   won 42 of 42. This matrix covers a single quarry seed and shuffle.
   Repeat across shuffles and maps before changing schools or enemy HP.
3. Check whether the bot should save for a tier before buying more
   buildings. All four long campaigns built at least one new building.
   They ended with 29 to 87 materials. Tier two of Training Grounds
   requires 150 materials and 150 gold. Try more worlds and more time
   before changing prices or rewards.
4. In the equipment suite, fill and best each improved battle win rate
   by 6.9 percentage points over off across seven matched cases, with
   two fewer injuries and 42 fewer days. Test more distinct loadouts
   and seeds to separate the two selection policies.

## Newer item build

The worktree advanced to `f39b590` with local item edits during this
session. Left those edits intact. Replayed all 80 field cases against
fingerprint `d73fb2d74eb6`. See
`playtest-results/balance-campaign/dashboard.html`. There were 69 recorded
results, ten round limits and one rejected order. Both builds had scored
outcomes for 64 pairs. Totals below use only those pairs.

| Suite | Pairs | Battle win rate change | Extractions | Injuries | Days |
| --- | ---: | ---: | ---: | ---: | ---: |
| Guild | 17 | +3.1 pp | +2 | +5 | +124 |
| Equipment | 23 | -4.3 pp | -2 | +3 | +114 |
| Strategy | 22 | -5.7 pp | -2 | -1 | -77 |
| Growth | 2 | +6.3 pp | -4 | 0 | -88 |

Changes are after minus before. The new routes can differ in length.
Shorter elapsed time can reflect earlier stops. All five strategy limits
on the newer build repeated the same village objective on seed 9.
An independent equipment run on this build returned the same 24 compact
case records. Several item changes landed together. Isolate changes
before assigning an effect to one item.

Guild case 2 exposed a headless order that required marching across
guarded ground when the low health safety halt applied. Shared the
existing march predicate with the test planner. Skip only routes that
require that blocked march. The health threshold and legal orders are
unchanged. Rebuilt and replayed that case separately on `3a3f5948b6f4`.
The same inputs completed three trips with three ordinary extractions
and no injuries. See `playtest-results/balance-guard-recheck/dashboard.html`.
Kept the original error visible in the earlier comparison.

## Verification and scope

* Compiled Debug with `bash tools/build-check.sh` and checked `build.log`
  for exit code 0. ExportRelease also compiled. Both final builds had
  zero warnings and errors. Ran Godot headlessly in isolated profiles.
  The earlier card, combat map and enemy field verifiers passed.
* Ran `python3 -m unittest discover -s tools/combat_playtest` with Node.
  All 28 checks passed. Compared the archive against the raw manifests
  and outcomes for every case. Rebuilt a standalone reference without
  Godot. Checked all seven views, filters, dialogs, paired details,
  generated CSV and mobile width in headless Chrome.
* No balance values, save format or finale rules changed. The full
  baseline was not rerun after the newer item changes or the final bot
  correction. The 80-case replay and the single correction check are
  separate builds. Still verify flagged fights, the guard approach and
  campaign pacing in the rendered game with human decisions.

## Rulings needed

None. The target bands are editable starting points because human
playtest targets are still uncalibrated.
