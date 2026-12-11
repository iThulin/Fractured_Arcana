# Session log 2026-10-03: deferred movement + Grand Design payoff (slice 8b)

**Report (Magos):** after Grand Design's bottom half, the camera visited each enemy, nobody moved, and then the attacks landed.

**Diagnosis:**
- `RunTimedActivation` (slice 6) only moved a melee attacker that was out of reach. Ranged kiting, flank-for-clear-shot, skirmisher retreat and charge sprints were all skipped, which contradicts doc §2a ("the enemy still moves on its turn").
- Design gap: attacks already lock onto tiles, so Defer's only effects are ordering, enemies walking into allied locked tiles, and attacks lost when the attacker dies. Grand Design therefore had no payoff of its own.

**Fixes (Magos approved both):**
- **Full movement for deferred enemies.** A Deferred or Spent enemy now runs its own `ExecuteMeleeIntent` / `ExecuteRangedIntent`, so all of its planned movement happens, with `_holdStrikeFor` set.
  - `StrikeTile` returns early for that enemy.
  - The melee path returns before the pack and charge bonus block, so no false "+1" logs appear.
  - Channels, imbues and shoves keep the old behaviour, since they have no movement step.
- **Grand Design bottom half.** It now gains 1 Foresight per attack actually Deferred, using the new `defer_intent` param `foresight_per`.
  - Ladder: T1 +draw 1; T2 3 mana +draw 1; T3 3 mana +draw 2; T4 2 mana +draw 2.

Cumulative patch: `Claude outputs/slice6_8b_cumulative_2026-10-03.patch`. Device md5 matches the mirror on the touched files. Not compiled here.
