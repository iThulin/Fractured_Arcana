# Session log 2026-10-03: playtest fixes (slice 8c)

## Report (Magos, with screenshots)
1. No Foresight bank is visible.
2. The choose-one modal (Stutter Step) is broken: one word per line, and the label is duplicated.
3. Blink Between ("when an enemy attacks: teleport") teleported immediately.
4. Grand Design: the soldier, ranger and wizard did not move. The player stood still. The camera hid the attacks landing.

## Causes and fixes
1. **The attunement comes from the wizard's school**, which the debug launcher sets (`PlayerSession.SelectedSchool`). A debug deck of Chronomancer cards on a non-Chronomancer wizard has no FateAttunement: no bar, and every Foresight effect is a no-op. **Fix:** `MatchDebugAttunement` runs after the wizard's deck is built, in debug-deck mode only. When one school holds at least 50% of the deck's school cards and differs from the wizard's school, the wizard plays as that school for the fight (School + InitializeAttunement). It is logged as `[DebugDeck]`.
2. **The synthetic-option VBox sat in a plain Panel with no width**, so autowrap collapsed it. **Fix:** an explicit width; a synthetic option shows its label (gold) plus the description only.
3. **Reflex "When X:" wording is timing advice, not a trigger.** Reworded:
   - Blink Between (Misdirection bottom) and Stolen Moment bottom: "Teleport to ...".
   - Ward of Hours (Glimpse bottom) ladder. T2 "the attacker takes 3" actually dealt 3 to the caster (self-targeted damage). T3 and T4 promised a refresh, reflection and all-ally shields that don't exist. The ladder is now shield 6/8/8/10/12 (until your next turn) plus Foresight at T2 and up.
   - Only these 3 cards in the whole pool used "When ..." texts.
4. **Grand Design:** working as built. No enemy needed to move: the soldier was already adjacent, the ranger was in its preferred band and the wizard was channelling. Its Foresight payoff did nothing because there was no bank (cause 1). **Camera fix:** `ResolveDeferredAttacksAsync` frames the midpoint of the attacker and its locked tile, waits 0.6 s for the glide, strikes, then holds 0.8 s.

Cumulative patch: `Claude outputs/slice6_8c_cumulative_2026-10-03.patch`. Device md5 matches. Not compiled here.
