# Session log — 2026-07-27 — Reach baseline 2 for everyone; charge buys the difference back

Fourth movement change of the day. Supersedes the mobility figures in
`session_log_2026-07-27_tier2_movement_and_enemy_ap_costs.md` and the `MOVn` samples in
`placeholder_intent_markers_2026-07-27.md`. Uncommitted in the working tree.

## Rationale (user's)
`slowed` halves the move budget (`EffectiveMovement`: `Math.Max(1, budget / 2)`). At reach 3 that is
3 → 1, a 67% cut dressed up as "half movement". Dropping the baseline to **2 for every unit, player
and enemy**, makes it an honest halving (2 → 1). Charge then earns the lost stride back as its
identity — which tier-2 movement had erased, since once every mover spent its full AP budget, "the one
that actually covers ground" described everything.

## Changes
| file | change |
|---|---|
| `Unit.cs` | `[Export] MoveRange` 3 → **2** (the default every enemy uses) |
| `Unit.cs` | `EffectiveMoveRange` adds `ChargeMoveRangeBonus = 1` when the unit has the `charge` tag |
| `CombatManager.cs` | player companions `isMartial ? 4 : 3` → **2** for both |
| `CombatManager.cs` | debug wizard `MoveRange = 3` → **2** |
| `CombatManager.EnemyIntents.cs` | charge telegraph predicts against `PredictedMoveTiles`, not raw AP |
| `Bestiary.cs` | comment: default is now 2 |

**The bonus is applied inside `EffectiveMovement`'s budget**, not after it, so `slowed` halves the
bonus too and `rooted` still zeroes it outright. Every consumer picks it up for free — reachable-tile
highlight, cost map, `TryMoveTo`, the threat-zone envelope, the enemy movers, the `MOVn` marker, and
the `SPD 2→3` readout in the inspect panel (which now surfaces the tag without any UI work).

**Charge grants stride, not actions**, so it closes distance without gaining attacks — the same
principle `BonusMoveRange` already follows for Dash-style player effects.

**The telegraph fix was load-bearing.** `ApplyPlanTags` compared `dist - 1 <= MaxActionPoints` — tiles
against action points. That only ever lined up while a move action was worth one hex; after tier 2 it
was quietly wrong, and with a variable charge reach it would have been wrong in a new direction. It
now shares `PredictedMoveTiles` with the marker display, so the telegraph and the readout cannot drift.

## Enemy mobility (slot-weighted, 953 slots)

| tier | slots | tier-2 (reach 3) | **now (reach 2 + charge)** | distribution now |
|---|---|---|---|---|
| skirmish | 128 | 6.19 | **4.50** | 0:4% · 2:22% · 4:38% · 6:23% · 9:12% |
| battle | 342 | 4.96 | **3.52** | 0:2% · 2:49% · 4:30% · 6:11% · 9:7% |
| siege | 309 | 4.57 | **3.17** | 0:3% · 2:55% · 4:27% · 6:10% · 9:4% |
| ambush | 174 | 5.97 | **4.18** | 0:1% · 2:31% · 4:36% · 6:25% · 9:7% |
| **all** | 953 | 5.18 | **3.66** | 0:3% · 2:44% · 4:31% · 6:15% · 9:7% |

Charge now separates cleanly at the same BaseSpeed:

| unit | speed | AP | moves | reach | tiles |
|---|---|---|---|---|---|
| Dire Wolf (pack) | 3 | 4 | 3 | 2 | 6 |
| Crag Ambusher (scout) | 3 | 4 | 3 | 2 | 6 |
| Mire Lurker (stalker) | 3 | 4 | 3 | 2 | 6 |
| **Dire Boar (charge)** | 3 | 4 | 3 | **3** | **9** |

## Player impact — the biggest single change here
| | before | after |
|---|---|---|
| martial (AP 3) | reach 4, max 12 tiles | reach 2, max **6** |
| martial, move+move+attack | 8 tiles | **4** |
| arcane companion (AP 2) | reach 3, max 6 tiles | reach 2, max **4** |

Martials lose their reach premium entirely. Their mobility edge is now purely the AP count (3 vs an
arcane companion's 2), not a longer stride. This is a real nerf to the party's ability to disengage —
which was the original complaint in reverse, so watch that it has not overshot: an arcane companion at
4 tiles/turn is only barely ahead of the 3.66 average enemy, and behind every AP-3 chassis.

## Emergent property worth knowing
`slowed` now bites chargers hardest: reach 3 → 1 is a 67% cut, versus 50% for everyone else
(`Math.Max(1, budget / 2)` floors at 1). Slowing the boar is strictly better than slowing the wolf.
That is a defensible piece of counterplay, not a bug, but it was not designed — it falls out of the
floor.

## Verification
Static only — no .NET SDK on the device.
- Bracket deltas balance pairwise across all seven touched `.cs` files.
- Every movement consumer routes through `EffectiveMoveRange` → `EffectiveMovement(MoveRange)`;
  confirmed there are no other callers of either, so the charge bonus cannot leak past a code path
  that forgot about it.
- Player units carry empty `BehaviorTags`, so no companion can accidentally pick up the charge bonus.
- Construct (`st.Speed`) and bestiary (`beast.MoveRange`) reaches are explicitly authored and were
  left alone; only the fall-through default moved.

**Smoke test.** Inspect a `beast_direboar` — the panel should read `SPD 2→3` and its marker line
`MOV9`, while a `dire_wolf` beside it reads `SPD 2` / `MOV6`. Slow the boar and confirm `SPD 2→1`.
Then check a martial companion's move highlight is 2 tiles per action, not 4.
