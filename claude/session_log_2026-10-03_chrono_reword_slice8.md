# Session log 2026-10-03: Chronomancer §4 rewording (slice 8)

Uncommitted on the Mac checkout on top of 9d6d1ef, stacked on slices 6 to 7d. Cumulative patch: `Claude outputs/slice6_8_cumulative_2026-10-03.patch`. Device and mirror md5 match over 49 files. Not compiled here.

## Engine additions
- **New file `ChronoRewordEffects.cs`:**
  - **`schedule_last` {turns, value_mult}**: captures the last resolved spell now (ability + targets) and schedules a replay. The entry is labelled "Afterimage: <name>". It refuses enemy spells and copy-of-copy chains.
  - **`gain_foresight_per_scheduled` {max}**: counts the caster's visible Almanac entries plus its foreseen strikes.
  - **Predicate `foresight_at_least` {value}**: registered in JsonCardLoader.
- **`defer_intent` gains two modes:**
  - `aimed_within` (n >= 0): every enemy whose locked or threat tile is within n of the caster.
  - `near_decoy` (bool): every enemy within `radius` of one of the caster's decoys.
- `IntentTimeEffects.cs` now has `using Godot;` and `using System.Linq;`.

## Cards (per doc §4, ladders rewritten so every rung is real)
- **Afterimage:**
  - Top: schedule a copy of your last spell for the start of your next turn. Mana 2, then 1 from T1. T3/T4 schedule two copies.
  - Bottom (Recurrence): +1 Foresight per scheduled spell (max 3, then 4). **Cost changed 3 to 1** (Claude's call: 3 mana for at most 3 Foresight was unplayable). T4 is free.
- **Borrowed Time** top: a cast-time choice between "Borrow" (move, lose 1 Foresight, draw) and "Just move". The bottom ladder lost Postpone and the random redirect; Defer is used instead.
- **Decoy of Hours:**
  - Top: the existing decoy + aura mechanics, honestly worded ("aim at it when they next plan"). The doc's "echo on your own tile" was not built.
  - Bottom: Defer every enemy adjacent to (later: within 2 or 3 of) your echo.
- **Grand Design** bottom: Defer every enemy attack now (plans are already locked for the coming enemy turn). 4 mana, 3 from T2. The top half is unchanged (doc: keep), but its ladder text still over-promises.
- **Misdirection** top: "Defer every attack aimed at your tile". T3 also covers adjacent tiles, T4 everything within 2. A live attack (the acting enemy) still can't be deferred, so this is a proactive card rather than a "when attacked" reaction.
- **Split Second** top and **Paradox Bolt** (Temporal Anchor bottom): scale on Foresight held instead of spells cast this turn.
- **Time Walk:**
  - Bottom: Slowed (Rooted at T3+) plus Defer, aoe around the target point.
  - Top T3/T4 text now matches the single scheduled hit, which matures while it waits.
- **Undertow:**
  - Top: Defer target enemy's attack or spell, +1 Foresight. The radius widens on the ladder.
  - Bottom (Riptide): choose between Advance and Defer. T4 resolves all schedules and Defers every attack.

## Still not done
- The 14 new §3 cards.
- Starter deck swap (Stolen Moment to Slow Fuse).
- Non-§4 ladders that still mention Postpone or redirect: Temporal Inversion top, Grand Design top.
