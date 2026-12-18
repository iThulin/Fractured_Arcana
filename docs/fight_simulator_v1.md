# Fight simulator v1 (headless balance runs, 2026-12-18)

Status: built and run on 2026-12-18 in a Linux container (Godot 4.8 stable
mono, headless). Dev tooling only. Nothing in a normal game session changes.

## Purpose

Play many fights without a person at the controls and report how they went:
win rate, rounds to win, damage dealt and taken, which card halves carry the
damage, and which enemies hit harder than the rest. It is a balance signal,
not a measure of how a good player does.

## Ruling: drive the real scene, do not extract the rules

The fight rules live in `CombatManager` (a `Node3D` partial class of about 48
files), `Unit` (a `Node3D`), and `HexGridManager`. Effects call into units,
the grid and the presenter directly, and the enemy phase awaits scene-tree
timers. Pulling the rules out into plain C# would touch most of that code and
would put a second copy of every rule at risk of drifting from the first.

Godot runs the whole game with `--headless` (no window, no GPU), and the map
verifier already does this. So the simulator loads `Battlefield.tscn` as a
normal fight does and plays it through the same methods the mouse reaches.
Every rule, cost, trigger and enemy intent runs as it does for a player.

The cost is speed: a fight takes about 1 to 7 seconds of wall time with
`Engine.TimeScale` raised to 40 (the enemy phase's timers and tweens are
scaled; nothing else changes).

## Running it

```
godot --headless --log-file /dev/null --path . -- --sim-fights [options]
```

Keep `--log-file /dev/null` (or a real path you will delete). Godot also
copies everything printed into `user://logs/godot.log`, and a long run
prints a great deal: one run filled 59 GB before this was found.

| option | default | meaning |
|---|---|---|
| `--sim-regions=a,b` | every file in `Data/Regions` | region pools to play |
| `--sim-tiers=skirmish,battle` | all four | tiers to play |
| `--sim-seeds=N` | 2 | seeds per composition (map seed and RNG) |
| `--sim-seed-base=N` | 1 | first seed |
| `--sim-school=Name` | Elementalist | the wizard's school; deck is that school's starter |
| `--sim-party=id,id` or `none` | `brannoc_helm` | companions beside the wizard |
| `--sim-difficulty=region` or a number | region | enemy difficulty multiplier; `region` uses the region's `enemyDifficultyMult` |
| `--sim-max-rounds=N` | 20 | past this round the fight is a timeout |
| `--sim-limit=N` | 0 (no limit) | stop after N fights |
| `--sim-timescale=N` | 40 | `Engine.TimeScale` while running |
| `--sim-out=folder` | `Claude outputs/fight_sim` | where the reports go |

The project has to be imported once first (`godot --headless --import`). In
a fresh checkout without Blender, move the `.blend` files aside for that one
import or the importer stops early and fonts are missing.

Outputs, rewritten every 10 fights and at the end:

- `fights.csv`: one row per fight.
- `cards.csv`: one row per card half, plus `strike` (martial basic attacks)
  and `other` (damage with no cast or strike in progress: burn and other
  ticks, reactions, summons, map events, enemy friendly fire).
- `enemies.csv`: one row per enemy unit id.
- `summary.md`: the tables a person reads first.

## How a fight is set up

Each fight is one composition from a region's `encounterPools`, built with
`EncounterPoolLoader.BuildDefinition` exactly as the expedition builds it,
on the region's base terrain. The launch path is the debug launcher's
(`PlayerSession.DebugCombat`, no campaign save), with two differences:
`DebugMode` stays off (it gives the wizard 99 mana), and the runner, not the
launcher, handles the end of the fight. With no save the wizard fields the
chosen school's starter deck and no equipment. Combat telemetry is switched
off so a simulation never writes into the player's balance logs.

## The player's seat (the heuristic)

In `CombatManager.Autopilot.cs`. Each frame the runner asks for one action.
For each unit that can still act:

1. Cast the card half whose damage preview deals the most health damage,
   plus 6 for each kill; ties go to the cheaper half. The preview is the R22
   `CombatSim` run, the same numbers the drag preview shows. Candidates are
   every enemy within 10 tiles, the tiles beside them, and the caster's tile.
   A cast the rules reject (range, sight, cover) is tried at most once per
   turn from that tile.
2. A martial unit strikes the nearest reachable enemy, weakest first.
3. Move one step of a route. Martial units head for a tile next to an enemy.
   A caster holding a damage half that could not land heads for a tile where
   it would (that half's range and line of sight). Other casters head for a
   tile 2 to 4 from the nearest enemy. Routes come from a distance field over
   the walking rules (walkable, unblocked, no magma, no cliff), so walls are
   walked around.
4. When nothing above applies, cast any half that previews no damage
   (shields, buffs, summons, ground) on self, then the most hurt ally, then
   the nearest enemy, then the ground beside it. First target that works.

Reaction windows are passed, choose-one cards take option 0, two-step
targets are cancelled, and a post-cast card choice takes its default pick.
Martial maneuvers, stances, items, Edge, withdraw and every objective other
than killing are ignored.

## Limits that bias the numbers

- The policy never uses a reaction, a maneuver, a consumable, a stance
  switch or a two-step card. Cards that only matter through those read as
  dead weight.
- Support halves are cast wherever they first succeed, not where they help.
  Their damage column is zero and their win rate is mostly noise.
- Objectives other than annihilate are played as kill fights. A reach,
  seize, destroy or protect fight that the party wins by killing everyone
  counts as a win; one that cannot be won that way times out.
- The party is the wizard with a starter deck and no gear, plus the
  helmsman. Real parties grow. Treat absolute win rates as a floor for an
  early run and compare rows against each other.
- Damage dealt counts enemy health lost, after shield and armour. Shield and
  armour spent are in their own columns.

## Files

- `Scripts/Dev/FightSim/FightSimRunner.cs`: queue, launch, frame loop, end.
- `Scripts/Dev/FightSim/FightSimStats.cs`: recording and reports.
- `Scripts/Systems/Combat/Core/CombatManager.Autopilot.cs`: the seat.
- Small edits: `GameBootstrap` (the `--sim-fights` switch), `CombatManager`
  (a simulated fight does not return to the campus), `Unit.DamageResolved`
  (one static event per real hit), `EncounterPoolLoader` (two methods made
  `internal`), `SchoolSigilView` (skip drawing at a zero or NaN size).
