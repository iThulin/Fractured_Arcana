# Session log — 2026-07-27 — Enemy AP was inert: the one-step mover fix

Triggered by a playtest observation: *"my wizard easily outflanks all enemies and I can just run away
without needing to use movement abilities."* Correct, and the cause was a bug, not tuning.

## The defect
`unit.MaxActionPoints = def.BaseSpeed` is set at spawn for every registry enemy, and `MoveRange`
falls through to the `Unit` `[Export]` default of **3**. Paper ceiling: AP × 3 ≈ 5 tiles/turn.

Actual behaviour was **1 tile/turn for ~90% of authored pool slots**, because all three enemy movers
took exactly one step and returned:

| mover | used by | old behaviour |
|---|---|---|
| `MoveTowardTile` | all non-`charge` melee | one `GetFirstStepToward` (BFS → a single *adjacent* tile) + one `TryMoveTo` |
| `MoveToDistance` | all ranged, wizard channel-start | one `GetFirstStepToDistance` + one `TryMoveTo` |
| `MoveAwayFrom` | all ranged retreat, wizard kite | one `GetFirstStepAwayFrom` + one `TryMoveTo` |

`SprintTowardTile` (the `charge` tag) was the **only** mover in the codebase that looped until AP ran
out. `TrySpendAP` appears in three places total and the other two are player-side (attack cost,
stance switch) — so 1–2 AP per enemy per turn were allocated, displayed, and never spent.

Against a 2-AP / MoveRange-3 arcane companion covering **6 tiles/turn** (and a 3-AP / MoveRange-4
martial covering up to **12**), that is a 6:1 mobility ratio. Kiting was free and movement cards were
decorative.

### Two consequences that fell out of the same root cause
- **Enemy `MoveRange` is entirely dead.** Even `charge` units step to *adjacent* tiles
  (`SprintTowardTile` → `ChooseStepTowardTile`), so per-move reach is never exercised by anything.
  The SPD figure in the enemy inspect panel describes a stat that affects nothing. **Still true after
  this fix** — see "Not done" below.
- **`slowed` is inert against enemies.** `EffectiveMovement` halves the *budget* (3 → 1), but enemies
  only ever used 1. On the player it halves 3 → 1, a real penalty. The Chronomancer's signature rider
  is asymmetric in the player's disfavour.

## The fix (tier 1 of 2 — deliberately the smaller one)
All three movers rewritten as AP loops with the same shape as `SprintTowardTile`: step, spend 1 AP,
repeat while AP remains and the goal is unmet. Guards on each iteration — `IsValidActor`, live target,
`CanMove()`, goal reached, `GetFirstStep*` returned null, `TryMoveTo` refused (blocked/occupied) —
plus a `SafetyCap` of 12. `GetFirstStepToDistance` / `GetFirstStepAwayFrom` re-BFS each iteration and
return null once the unit is already at its best destination, so termination does not depend on the
cap. Per-step beat dropped 0.35s → 0.15s (matching `SprintTowardTile`), and the per-move log line is
now emitted once after the loop with a tile count instead of once per step.

Files: `CombatManager.EnemyIntents.cs` (`MoveTowardTile`), `CombatManager.cs` (`MoveToDistance`,
`MoveAwayFrom`). No data changes.

## Effect (slot-weighted across all 953 region + archmage pool slots)

| tier | slots | tiles/turn before | after | distribution after |
|---|---|---|---|---|
| skirmish | 128 | 1.21 | **2.06** | 0:4% · 1:22% · 2:38% · 3:36% |
| battle | 342 | 1.12 | **1.65** | 0:2% · 1:49% · 2:30% · 3:19% |
| siege | 309 | 1.05 | **1.52** | 0:3% · 1:55% · 2:27% · 3:14% |
| ambush | 174 | 1.13 | **1.99** | 0:1% · 1:31% · 2:36% · 3:32% |
| **all** | 953 | 1.11 | **1.73** | 0:3% · 1:44% · 2:31% · 3:22% |

Average enemy AP is 1.73, so post-fix movement now equals AP exactly for every mobile unit — which is
the point: the stat finally does what it says.

Who changed most: **AP-3 units** (pack, scout, stalker, charge — `dire_wolf`, `crag_ambusher`,
`mire_lurker`, `wenna_invigilator`, `hess_watching_pack`…) now cover 3 tiles/turn. The stalkers
(`melee_hunt_wounded`) are the biggest behavioural shift — they hunt lowest-current-HP and can now
actually reach a backline. AP-1 units (all casters, all bulwarks, brute, defender, wizard, most
elites) are unchanged at 1 tile.

## Design consequence to watch
The `charge` tag no longer differentiates on *distance* — every mobile unit now spends its full AP.
Charge retains its higher base AP chassis (3), its +1 arrival rider, and its telegraph estimate, but
"the one that actually walks" is no longer its identity. If it needs re-sharpening, options are an
extra movement-only AP, ignoring the first tile of terrain cost, or the tier-2 change below.

## Not done (measure first)
**Tier 2: make each move action path up to `EffectiveMoveRange` (3) instead of one adjacent hex.**
That would take the average to ~4.5–5 tiles/turn — near parity with the wizard's 6 — make enemy
`MoveRange` meaningful, and make `slowed` bite. It is also a large difficulty swing across every fight
simultaneously, and it changes the Charge rider (`TilesMovedThisTurn` accumulates path cost). Play
tier 1 first.

Also still open: enemy attacks cost no AP (player attacks do), so an enemy can now move its full
budget *and* strike. One intent per enemy per turn limits the blast radius, but the asymmetry is real
and worth a ruling.

## Verification
Static only — no .NET SDK on the device, no in-engine run. Brace/paren/bracket deltas balance pairwise
in all five touched `.cs` files; each rewritten method's body closes at depth 0. **Smoke test before
trusting the numbers:** field a `dire_wolf` pack and a `generic_ranger` in the debug launcher and
confirm the action log reads "advances on its mark (3 tiles)" / "falls back (2 tiles)" — if it still
reads a bare "advances on its mark", the old method is being hit and the edit did not land.
