# Session log 2026-10-02: slice 6, Chronomancer Defer and Advance

**Base:** `9d6d1ef` (Register crash fix committed; build clean). Slice 6 is applied on the Mac checkout and is **not compiled yet**.
- Diff: `Claude outputs/chrono_defer_slice6_2026-10-02.patch`.
- New, untracked files: `Scripts/Cards/Effects/IntentTimeEffects.cs`, `Scripts/Systems/Combat/Core/CombatManager.IntentTime.cs` and `Data/Cards/chronomancer_written_in_the_stars.json`.
- Appliers (already run; don't run them again): `Claude outputs/apply_slice6.py` and `chrono_cards_s6.py`.
- Cloud mirror and device checked identical by combined md5.

Covers `class_identity_chronomancer_v1` §7 build step 1. Steps 2–3 come next: the Overdrawn bank and ManaDebt retirement, Matured schedules, lookahead and the round snapshot.

## Engine (§2a)
- **`IntentTiming`** {Normal, Deferred, Spent} on `Unit.AttackTiming`, reset whenever intents are planned and for overdraw's second beat.
- **`IntentTime`** static seam (`DeferHook` / `AdvanceHook`), installed and removed by `CombatManager`, the same pattern as `ElementReactions`. Card effects only pick targets.
- **Timeable intents:** melee, ranged, imbue spells, and the generic channel Release. Ritualist and warp releases refuse, because they run bespoke scripts. Channel starts, Guard and Shove refuse ("not attacking this round").
- **Defer:**
  - Flags the attack.
  - In its activation the enemy still moves (melee walks toward its mark via `MoveTowardTile`) but does not strike.
  - The intent is queued, and after every activation the queue resolves in speed order, on the locked tile. Whoever stands there is hit, including other enemies through the existing friendly-fire path in `ResolveStrike`.
  - A dead attacker's attack is lost.
  - Deferring twice does nothing more.
  - The enemy that is mid-activation can't be deferred ("already under way").
- **Advance:**
  - Resolves the attack now, synchronously through `ResolveStrike`, or the imbue or release core.
  - Pumps triggers with `KickTriggerDrain`.
  - Marks the attack Spent: the enemy still moves on its turn without striking.
  - A deferred attack can be advanced, and is pulled out of the queue if it was already queued.
- **Timed attacks skip range, line-of-sight and AP checks:** the blow was already thrown, only its moment moved. Melee lands at `BaseValue`, with no charge or pack bonus.
- **UI:**
  - The nameplate adds "DEFERRED" or "SPENT".
  - A deferred attack keeps its threat tile; a spent one stops painting it.
  - Log lines are added at defer, hold, land and lost.
  - **Not built yet:** the ghost marker with hourglass and portrait on the locked tile, and the cast preview showing who will be standing there. The threat tile plus nameplate carry it for now.
- **Register:** explain notes `chrono.defer` and `chrono.advance`.

## Cards
**JSON keys:** `defer_intent` and `advance_intent`, both with an optional `radius` (99 means every enemy). Added to the schema.

**Hasten & Hinder, bottom (Hinder):** Defer target enemy's attack.

| Tier | Name | Effect |
|---|---|---|
| T1 | Hinder+ | Defer + Slowed |
| T2 | Held Breath | Defer + Slowed + 1 Foresight |
| T3 | Gridlock | Defer within 1 + Slowed + 1 Foresight |
| T4 | The Frozen Stack | Defer every enemy + 1 Foresight |

**Sands of Time, bottom (Drag):** Defer + 1 Foresight. Cost unchanged at 2.

| Tier | Name | Effect |
|---|---|---|
| T1 | Drag+ | adds Slowed |
| T2 | Molasses | Temporal Drag 2 |
| T3 | Sandbag | radius 1 |
| T4 | Lost Hour | radius 2 + 2 Foresight |

The old T3 rungs on both cards changed only text, not effect, so they claimed effects they didn't have. Every rung now sets both effect and text. Top halves are untouched.

**New: Written in the Stars (U).**
- Top: 2 mana, Studied. Advance target enemy's attack.
- Bottom: 1 mana, Reflex. Gain 2 Foresight.

| Tier | Top | Bottom |
|---|---|---|
| T1 (both) | +1 Foresight | +draw 1 |
| T2 | Foretold: + Slowed | Long Night: 3 Foresight, draw 1 |
| T3 | Fixed Star: radius 1 | Starlit: 3 Foresight, draw 2 |
| T4 | The Appointed Hour: radius 2, 2 Foresight | Every Star in Place: 4 Foresight, draw 2 |

`barks.json` was re-serialised with 2-space JSON when the two notes were inserted. Formatting changed, content didn't.

## Build gate
Run `tools/build-check.sh`. Then, in a Chronomancer debug fight with Hasten & Hinder, Sands of Time and Written in the Stars in the deck:
1. Hinder a melee enemy whose mark is your tile. It walks up and doesn't swing, and its nameplate reads DEFERRED. Step off the tile: at the end of the round the blow lands on empty ground.
2. Defer an enemy aimed at a tile, then shove another enemy onto that tile before the round ends. The enemy takes the hit.
3. Kill a deferred attacker before the round ends. "A deferred attack is lost."
4. Written in the Stars on an enemy aimed at an empty tile: the blow lands immediately, the nameplate reads SPENT, and the enemy moves on its turn but doesn't strike.
5. The first Defer and first Advance each show a Register note.
