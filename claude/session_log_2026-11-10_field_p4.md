# Session log 2026-11-10: the field, P4 (guards, fords, the border)

Spec: `docs/province_field_v1.md`, rule F6. Applied to the Mac checkout over
`923f96c` by `Claude outputs/field_p4/apply_p4.py`. Not compiled on Claude's side.

Ruled by Magos before this stage: clicking empty ground to move stays (F2). Sites-only
movement would be a node graph, and guards and patrols need free ground to go around.

## What changed

- **Guards.** `WorldPoi.Guard`. `ProvinceField.PostGuards` runs once per province
  (`Province.GuardsPosted`), after the fill: 1 to 3 guards, on bridges first, then roads
  through hills or mountains, then roads at the province border. Spacing 4. Each guard posted
  turns the nearest ordinary fight into a stash, so the share of fights holds.
- **Held ground.** A guard holds its tile and the six around it. `ExpeditionManager`
  (`GuardBlocks`, `IsGuardTile`) keeps the planner, the blind step and the single step off
  held ground unless the order's goal is that guard. The march stops on the tile beside the
  guard and opens the scout report from there, so the party never stands on an unbeaten
  guard. Falling back leaves it on the near side.
- **Strength.** A guard's fight is x1.25 (`ProvinceField.GuardFightMult`, inside
  `DifficultyMultAt`). The site card says it is a guard.
- **Fords.** `OverworldMovementCost.FordPenalty` is 6 in the field (a day and a half), 2
  elsewhere. Set in `_Ready`, put back in a new `_ExitTree`, because worldgen reads it.
- **Drawn in 3D.** `ExpeditionWindow3D.FieldMark`: a red spike on a guard, a red disc on
  held ground, a small pale disc on each tile at the edge of the outing's province.

## Known limits

- Chokepoints are soft. A guarded bridge can be forded at a day and a half. FR3 (half the
  landmarks cannot be bypassed) is not built.
- A province with no river, no road through high ground and no road at its border gets no
  guards.
- A guard pays the same gold as an ordinary fight.
- Crossing the border does not end the outing yet (F1).
- The 2D view does not draw any of this.
- Sites inside held ground cannot be reached until the guard is beaten.

## Next

P5: patrols with visible intents.
