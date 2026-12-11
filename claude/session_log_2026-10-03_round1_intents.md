# Session log 2026-10-03: round-1 enemy intents (slice 7d)

**Report:** Glimpse does nothing on turn 1 because enemies have no intent. Magos confirmed the slice 7c drag-hang fix works.

**Cause:** Plans are locked at the tail of each enemy phase and once in `StartDeploymentPhase`. Two things left round 1 without plans:
- Enemies now spawn after deployment (`SpawnAndPlaceEnemies` on confirm, "reactive spawn"), so the deployment-time plan ran before any enemy existed.
- The skip-deploy path never planned at all.

So round 1 showed no intents, reveals had nothing to show, and the round-1 enemy phase improvised.

**Fix:** In `StartPlayerTurn`, a one-shot `_openingIntentsPlanned` guard calls `PlanAllEnemyIntents()` if any living enemy lacks a plan. It is wrapped in try/catch, because the round-1 skip-deploy `StartPlayerTurn` has thrown before.

**Side effect:** round-1 enemies now follow telegraphed plans instead of improvising, which matches the intent design. Cumulative patch: `Claude outputs/slice6_7d_cumulative_2026-10-03.patch`.
