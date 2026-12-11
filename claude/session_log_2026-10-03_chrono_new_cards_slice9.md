# Session log 2026-10-03: the 13 new Chronomancer cards (slice 9)

Magos confirmed slice 8c works ("everything is working now") and asked for the §3 cards. Cumulative patch vs 9d6d1ef: `Claude outputs/slice6_9_cumulative_2026-10-03.patch` (66 files; device md5 matches mirror). Not compiled here. The Chronomancer pool is now 40, as the doc targets.

## Engine (new file `ChronoNewCardEffects.cs` + edits)
- **New effects:**

  | Effect | Params | Notes |
  |---|---|---|
  | `gain_foresight_per_deferred` | max | |
  | `cancel_deferred` | foresight_cost | Requires having the Foresight; `IntentTime.CancelHook`, then `CombatManager.CancelDeferred` (sets Spent, leaves the queue) |
  | `delay_scheduled` | turns | |
  | `move_scheduled` | reach | Re-aims the nearest own Almanac entry or foreseen strike onto the target tile |
  | `ephemeris` | | Unit flag; `ChronoHooks.OnSpellResolved` in RulesManager after LastResolvedItem copies the first player card spell each player turn into the Almanac (TurnsRemaining 1); reset per turn in StartPlayerTurn |
  | `damage_per_overdraft` | per, min | Via DealDamageEffect |
  | `repay_overdraft` | amount | |
  | `hasten_decay` | bonus | Burn 3 / Bleed 2 per remaining turn, then removed |
  | `extend_buffs` | turns | Explicit buff whitelist in `ChronoStatuses.Buffs` |
  | `wither` | | Shield 0 + buffs removed |
  | `gain_foresight_per_status` | max | |
  | `gain_foresight_per_moved` | max | Uses RoundStartTile |
  | `fixed_hour` | | `GameState.FixedHourActive` makes every plan and next beat permanently revealed, new plans included; `Unit.HasFixedHour` gives a once-per-round "Defer (free)" action-bar button, armed, then click an enemy |

- **New predicate:** `overdrawn`.
- **Params added to existing effects:**
  - `peek_intent.target_only`
  - `advance_intent.deferred_only` / `reverse_speed`. Victims are now always ordered by speed: fastest first, or slowest with `reverse_speed`.
  - `lose_foresight.to_overdraft`
  - `return_to_round_start.all_units`: multi-pass, so chains of swapped tiles resolve.
- The Spent-activation log now reads "acts without its attack" (cancelled attacks also use Spent).
- The schema enum has the slice 8 and 9 effect types added.

## Cards
- Read Ahead (C), The Gathering Hour (U), The Hour Comes Due (R).
- Slow Fuse (C), Patient Hand (U), Ephemeris (R).
- Borrowed Strength (C), Compound Interest (U), Mortgage the Hour (R).
- Hasten Decay (C), Wither the Hour (U), Return to the Moment (R).
- The Fixed Hour (L).
- Each card has a full T1 to T4 ladder.
- Starter deck: Stolen Moment 2 to 1, plus Slow Fuse 1.

## Deviations from doc §3
- Schedules fire at the start of the next turn (how the Almanac ticks), so the text says "start of your next turn", not "end".
- **Gathering Hour bottom:** deferred tiles are already shown on the board, so it is "Gain 1 Foresight per Deferred attack (max 3)" instead of "reveal the locked tile of every deferred attack".
- **Mortgage the Hour bottom:** the cost system prices a card, not a half, so "Reflex halves cost 1 less while Overdrawn" was not buildable cheaply. It is now "Gain 1 mana, or 2 if you are Overdrawn".
- **Wither the Hour:** removes all shield and buffs, not only those gained this round. Nothing tracks when a buff was gained.
- **Hasten Decay:** covers Burn and Bleed only. Poison is permanent max-HP drain, so it has no remaining ticks.
- **Ephemeris bottom:** "all your scheduled spells resolve now" (fast_forward), rather than at the end of this turn.
