# Session log 2026-12-25: damage ledger and region pools in the headless player

Magos chose to retire the fight simulator from PR 2 and port its reports
into the headless player (`tools/combat_playtest`, `Scripts/Dev/Headless`).
Spec: `docs/headless_combat_addendum_v1_1_damage_and_pools.md`. PR 3 into
`combat/c3-posts` replaces PR 2, which is closed.

## Built

* `CombatManager.HeadlessDamage.cs`: a ledger on `Unit.DamageResolved`.
  Each battle report gains `sources` and `enemies`. The policy's cast,
  strike and technique calls open and close plays.
* Pool cases: `PoolCase` on `CombatCase`, `HeadlessCombat.BuildPoolEncounter`,
  a pool branch in `LaunchHeadless` and in the deployment check.
* `ledger.py`: pool expansion and the `cards.csv`, `enemies.csv` and
  `damage.md` reports. `run.py` calls both. New suites `pools` and
  `pools-battle`. Three new runner tests.
* Removed the `--sim-fights` simulator, its autopilot partial, its spec and
  `tools/fight_sim_report.py`.

## Compiled and run

Compiled with `tools/build-check.sh` (exit code 0). 31 runner tests pass.
Run headless in Godot 4.8 mono: 6 pool cases, `smoke`, `attrition --case 1`
and `expedition --case 1`, then the full `pools` suite.

`pools`, 768 cases (every composition in 15 regions, map seeds 1 to 3,
Elementalist plus Brannoc Helm, no errors, timeouts or limits):

* 97.5% won (749 of 768), median 4 rounds. Skirmish and ambush 100%,
  battle 98%, siege 93%. The Convergence 82%, Obsidian Waste 93%, every
  other region 96% or better.
* Losses cluster in sieges: Ashen Tide, Convergence Host and Nexus
  Ascendant lost 3 of 3 each. Glacier Brutes lost 2 of 3.
* Party damage: cards 66%, Brannoc's strike 23%, other hero damage 11%,
  techniques under 1%. Brannoc's strike is the single largest source
  (11,991), ahead of Chain Lightning (11,449) and Ember Bolt (10,815).
* Enemy outliers by damage per appearance: Pyre Tender (5.1, z 2.8) and
  Brute (4.4, z 2.2, survives 10% of appearances, party loses 8.5% of
  battles with one against 2.5% overall). Ranger is just under (z 2.0).

Results are in project files `fight_sim/pools_2026-12-25/`.

## Not done, to verify

* The dashboard does not read the ledger.
* No `.uid` for the new C# file. The next editor import writes it.
* Damage with no source unit (burns, hazards) lands in `none|<side>`, not
  on the card that applied it. 2,543 such damage to foes in the sweep.

## Rulings needed

* Should damage over time credit the card that applied it? That needs a
  source on status ticks, which is a rules-side change.
* How should ledgers pair across compared batches in the dashboard?
* Is a 97.5% bot win rate on pools the intended baseline, given the bot's
  strike-heavy damage split?
