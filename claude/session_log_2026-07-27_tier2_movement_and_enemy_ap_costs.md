# Session log — 2026-07-27 — Tier-2 movement + enemies pay AP for actions

Follows `claude/session_log_2026-07-27_enemy_ap_movement_fix.md` (tier 1). Uncommitted in the working
tree. User rulings: **AP = BaseSpeed + own attack cost**, and **keep the player's ranged AP premium**.

## The model was already written down
`ShowEnemyThreatZone` (2026-07-13) documents it verbatim: *"1 AP = one move of up to
EffectiveMoveRange tiles; attack costs 1 (melee) / 2 (ranged) AP; multi-move + multi-attack allowed."*
The overlay has been **drawing envelopes up to 9 tiles wide while the AI moved 1** since it shipped.
This pass makes the AI obey the contract the UI already advertised, rather than inventing a new one.

## Why AP could not simply be BaseSpeed
Ranged attacks cost 2 AP; every `caster_*` and `generic_wizard` has BaseSpeed 1, every turret has 0.
A strict "enemies pay like players" would have **disarmed 210 of 953 pool slots (22%)** — all eight
per-school casters, `generic_wizard` at 75 slots, and all five immobile turrets could never attack
again. Hence the budget grant.

## Changes

| # | Change | Where |
|---|---|---|
| 1 | `MaxActionPoints = BaseSpeed + MartialAPCosts.AttackCost(AttackRange)` | 3 enemy spawn sites: `SpawnAndPlaceEnemies`, `SpawnRegistryUnit` (deathburst/summons), the construct path. Player spawns untouched. |
| 2 | `StrikeTile` spends `AttackRanged` (2) / `AttackMelee` (1) | the single chokepoint for all three enemy attack paths — melee, ranged, charged-blast release |
| 3 | `BestMoveDestination(enemy, score)` — best tile reachable in ONE move action (path cost ≤ `EffectiveMoveRange`) | new helper, `EnemyIntents.cs` |
| 4 | `ReservedAttackAP` / `CanSpendMoveAP` — movers loop while `AP ≥ attackCost + 1` | new helpers; gate all three movers |
| 5 | `MoveTowardTile`, `MoveToDistance`, `MoveAwayFrom` rewritten onto (3)+(4) | `EnemyIntents.cs`, `CombatManager.cs` |
| 6 | `SprintTowardTile` reduced to a thin wrapper over `MoveTowardTile` | tier 2 made the two identical |
| 7 | Threat-zone envelope drawn from `ap - attackCost`, not `ap` | `ShowEnemyThreatZone` — without it the zone over-draws by 3–6 tiles now that AP includes the attack |

**Scoring.** Distance is weighted ×100 against `StepPreferenceScore`'s max of 15, so pack/scout
preference still only breaks TIES — the units-doc rule that a tag never trades progress for
formation. `MoveToDistance` scores `-100 × |dist − desired|`; `MoveAwayFrom` scores
`100 × min(dist, minDist)` so a retreating unit stops at its band instead of running for the corner.

**Ally-boxed fallback.** `GetReachableTilesWithBudget` refuses to path *through* occupied tiles —
stricter than the old `GetFirstStep*` helpers. Every mover falls back to its original single-step
helper when the reachable set is empty, so a unit boxed in by its own allies shuffles forward instead
of freezing. Net effect: strictly no worse than tier 1 on pathing.

## Result — enemy mobility, slot-weighted (953 slots)

| tier | slots | original | tier 1 | **tier 2** | distribution (tiles/turn) |
|---|---|---|---|---|---|
| skirmish | 128 | 1.21 | 2.06 | **6.19** | 0:4% · 3:22% · 6:38% · 9:36% |
| battle | 342 | 1.12 | 1.65 | **4.96** | 0:2% · 3:49% · 6:30% · 9:19% |
| siege | 309 | 1.05 | 1.52 | **4.57** | 0:3% · 3:55% · 6:27% · 9:14% |
| ambush | 174 | 1.13 | 1.99 | **5.97** | 0:1% · 3:31% · 6:36% · 9:32% |
| **all** | 953 | 1.11 | 1.73 | **5.18** | 0:3% · 3:44% · 6:31% · 9:22% |

Player reference: arcane companion 6 tiles/turn (AP 2 × reach 3); martial up to 12 (AP 3 × reach 4,
before attack AP). **AP-3 melee now covers 9 tiles and outruns the wizard** — pack, scout, stalker and
charge chassis. That is the answer to the original complaint: disengaging from a wolf pack or a
stalker now costs a movement card.

**Budget audit:** all 62 units can afford their own attack, and **no unit has AP left over** after
full movement plus one strike — the grant is exact, not padded. Turrets land at AP 2 / 0 moves /
can shoot, which is exactly right.

## Knock-on effects
- **`slowed` finally bites enemies.** `EffectiveMovement` halves the budget 3 → 1, which used to be
  invisible because enemies only moved 1 tile anyway. A slowed enemy's hop is now 1 tile instead of 3
  — the Chronomancer's signature rider went from inert to a two-thirds mobility cut.
- **`rooted` still hard-stops.** Verified through all three movers: reach 0 → `BestMoveDestination`
  returns null → single-step fallback → `TryMoveTo` rejects cost 1 > reach 0 → loop breaks.
- **`frozen`/`stunned`/`bound` now also deny the attack**, since `StartTurn` zeroes AP and `StrikeTile`
  needs it. Previously they only blocked via `CanAct()`. Same outcome, one more path enforcing it.
- **Enemy AP pips are now visible and meaningful** in the roster (`CombatUI` ~1463 has no `isEnemy`
  guard) — 2–4 pips instead of 0–3.
- **`charge` has no movement identity left.** Every mobile unit spends its full AP now. It keeps the
  AP-3 chassis, the +1 arrival rider, and the telegraph estimate. Re-sharpening options if it reads
  flat: a movement-only extra AP, or terrain-cost immunity on the first tile.

## Verification
Static only — no .NET SDK on the device.
- **The critical one: enemy AP refresh is confirmed.** `CombatManager.cs:2127` — the enemy phase
  calls `StartTurn()` on every living enemy, which sets `CurrentActionPoints = MaxActionPoints`.
  Without this the whole change would have frozen enemies after one turn.
- Bracket deltas balance pairwise across all five touched `.cs` files; all eight rewritten/edited
  methods close at brace depth 0.
- Mobility and budget census as tabled above.
- Dead `tiles` accumulator removed from `MoveToDistance`.

**Smoke test.** The action log is the tell: `advances on its mark (6 tiles)`, `falls back (2 moves)`,
`repositions (2 moves)`. A bare "advances on its mark" or a 1-tile count means the old path is live.
Then check a `bolt_sentry` still shoots (AP 2, ranged costs 2 — if it goes silent, the grant did not
land), and that a `dire_wolf` pack crosses roughly 9 tiles in one enemy phase.

## Still open
- Bosses remain hardcoded generics (Step 3).
- Multi-attack is reachable by the AP economy but not by the architecture — `RunEnemyTurn` executes
  exactly one intent per enemy per turn. The threat zone's tiered heat map therefore still
  over-reports attack counts on high-AP units (it renders possibility space by its own doc). Left
  alone deliberately; capping it at 1 would flatten the overlay to two colours.
