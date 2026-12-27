# Session log 2026-12-18: headless fight simulator

## What was built

A headless fight simulator. It loads the real `Battlefield.tscn` under
`godot --headless`, plays the party's turns with a heuristic through the same
methods the mouse reaches, and writes per-fight, per-card-half and per-enemy
statistics. Spec and usage: `docs/fight_simulator_v1.md`. Merge tool for
parallel runs: `tools/fight_sim_report.py`.

Ruling taken (recorded in the spec): drive the real scene instead of
extracting the rules into plain C#. The rules live in about 48
`CombatManager` partials plus `Unit` and `HexGridManager`, all scene nodes.
An extraction would touch most of that code and create a second copy of the
rules. Godot's headless mode already runs the map verifier, so the cheap,
exact option was to run the game itself.

New files:

- `Scripts/Dev/FightSim/FightSimRunner.cs`
- `Scripts/Dev/FightSim/FightSimStats.cs`
- `Scripts/Systems/Combat/Core/CombatManager.Autopilot.cs`
- `docs/fight_simulator_v1.md`, `tools/fight_sim_report.py`

Small edits to existing files:

- `GameBootstrap.cs`: the `--sim-fights` switch.
- `CombatManager.cs`: a simulated fight does not return to the campus.
- `Unit.cs`: static `DamageResolved` event, fired once per real hit after
  mitigation. Nothing in the rules listens.
- `EncounterPoolLoader.cs`: `GetTierList` and `BuildDefinition` made
  `internal` so the runner can enumerate every composition.
- `SchoolSigilView.cs`: skip drawing when the control's size is zero or NaN.
  In headless runs a hand card reports size (88, NaN), and every redraw logged
  a "Vector2 cannot be normalized" warning: about 2 million per 35 fights. It
  may also happen in a windowed game for one frame before layout; the guard is
  harmless either way.

## Build and run status

- Compiled: yes, `tools/build-check.sh` ends in `=== exit code: 0 ===`.
- Run: yes, 1,468 fights in a Linux container (Godot 4.8 stable mono,
  headless). 768 fights as Elementalist (every region pool composition, all
  four tiers, 3 seeds) and 700 as the other seven schools (battle tier, every
  region, 1 seed). Party: wizard with the school's starter deck and no gear,
  plus Brannoc Helm. Difficulty: each region's `enemyDifficultyMult`.
- Not verified in the editor or a windowed build. The simulator has only run
  headless.

## Results (high-level; full tables in the project's fight_sim folder)

Elementalist, 768 fights: 91% won, 7% lost, 2% hit the 20-round cap. Wins
take 4.4 rounds. Skirmish 99%, battle 92%, ambush 90%, siege 84%. Hardest
regions: obsidian_waste 78%, the_convergence 76%, glacial_threshold 81%,
boreal_march 84%. Easiest: tidewrack_coast 100%, frontier_wilds 98%,
jade_coast 98%.

Schools on the battle tier (100 fights each): Druid 98%, Arcanist 89%,
Elementalist 88%, Tinker 85%, Necromancer 83%, Adept 74%, Chronomancer 71%,
Enchanter 57%.

Enemies: the Brute is the clear outlier. Across the school runs it deals 9.6
health per appearance (mean 3.8), is killed in only 58% of its appearances,
and the party loses 43% of fights it is in. Every composition the
Elementalist won 0% or 33% of the time, bar two, contains a Brute. The
Ranger (8.2 per appearance, 27% losses when present) is second.
Enemies that dealt almost nothing in the Elementalist run (0 to 0.7 per
appearance): Hourglass Magus, Archive Ward, Veil-Witch, Basalt Spitter,
Shieldsworn. Some of these are support or ward units by design.

Cards: Brannoc Helm, with no weapon, deals more damage with his basic strike
than the wizard's whole hand in five of the eight schools (Adept, Druid,
Tinker, Chronomancer, Enchanter). Elementalist, Arcanist and Necromancer deal
more than he does. The
Enchanter starter deck deals about 4.5 card damage per fight (Compel is its
only damage half that lands, 0.9 per cast). Halves the policy tried hundreds
of times and never cast: Enchanter Charm Drift (top), Adept Force Push (top)
and Fade (bottom), Elementalist Gust (bottom), Necromancer Shove (bottom).
These may be targeting the policy does not understand rather than broken
cards; check them by hand.

## Limits that bias the numbers

The policy never uses reactions, maneuvers, stances, consumables, Edge or
two-step cards, and casts support halves wherever they first succeed.
Schools whose strength is in those systems (Enchanter Names, Chronomancer
Defer and Advance, Adept reactions) are under-rated by it. Objectives other
than annihilate are played as kill fights (the region pools have almost no
other objectives: 3 survive fights in 768). Compare rows with each other
rather than reading the win rates as a player's.

## To verify in the game

1. The Brute numbers: play two of the 0% compositions by hand
   (obsidian_waste battle `ash_warband`, the_convergence battle
   `convergence_guard`) and see whether the Brute feels as dangerous.
2. Charm Drift, Force Push, Fade, Gust and Shove: cast each by hand and
   confirm they can be cast at all from a normal hand.
3. Hourglass Magus and Basalt Spitter: watch one fight each and confirm they
   act (0 damage across 17 and 10 appearances).
4. `SchoolSigilView` NaN height: check whether a windowed build ever lays a
   hand card out at NaN height.

## Rulings needed

- Default party for balance runs. Wizard plus helmsman is the floor of a
  real run. Should the reference party add one recruited companion?
- Difficulty basis. The runner uses each region's `enemyDifficultyMult`. The
  expedition multiplies more on top (kingdom, affixes, guard tiles). Which
  multiplier should balance runs use?
- Is a better player seat wanted (reactions, Enchanter Names, Chronomancer
  timing)? That is the main lever for trusting the per-school numbers.
