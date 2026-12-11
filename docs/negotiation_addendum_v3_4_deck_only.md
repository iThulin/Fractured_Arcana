# Negotiation v3.4 addendum — The deck is the only control

**Date:** 2026-09-20. **Status:** RULED (Magos: "doing actions other than playing cards feels unintuitive. Can we make it so the deck is the only control?") and BUILT the same day on the working tree; Godot is the gate. Amends v3.3 (`docs/negotiation_contested_table_spec_v3_3.md`).

## Rules
1. **Every card play is the turn.** Playing a card spends one patience, then they pull, then you draw one. Hold, Draw and Recall are *free* (no patience, no pull, no draw-on-play beyond their own). Hold still arms the held clock for the next card. The v3.1 "one card, then act" rule is gone; there is no separate action.
2. **Terms are never clicked.** The track does the targeting. **Claim** (new effect) locks every term of theirs in its category that you have pulled to *yours* — one bundled credit check with the position bonus, one reaction, at most one counter; if nothing is at yours yet, it takes the single nearest term. A wide Claim (amount 2, Tinker's "All of a Kind") includes *contested* terms too. **Concede** locks every term of yours in its category that they have pulled to *theirs* as theirs (credit rises by their valuations; +1 goodwill for each they had pulled); if nothing is at theirs, the one they want most. `auto` on a Claim picks the category you've pulled furthest; on a Concede, the one they've pulled furthest.
3. **Three fixed cards** sit at the left of the hand, never drawn, never discarded: the **school move** (until used), **Shake Hands** (opens the settlement preview, then the v3 handshake) and **Walk Away**. The bottom bar's three buttons are gone.
4. The counter-offer, squeeze and settlement prompts remain modal prompts — they are their move or a confirmation, not a table verb.
5. Universal set is now 10: + Press the Point (Claim), Take It (Claim), Give Ground (Concede, warm). Bundle effect retired (Tinker's card is the wide Claim).

## Files
`ParleyDeck.cs` (`Claim / Concede / Shake / Walk / SchoolMove` effects, `IsFree`, `IsFixed`, `ParleyFixedCards`, rules text), `NegotiationState.cs` (`FixedCards`, `ClaimTargets`, `ConcedeTargets`, `ConcedeMany`, Auto scoring by position, `PlayCard` spends the turn / routes fixed cards), `NegotiationManager.cs` (terms display-only with the tell under each; fixed cards rendered first with a separator; Claim/Concede tiles list what they would lock; hints reworded; the three buttons and all term click handling removed), `parley_cards.json` v4, validator.

## Acceptance
35. No input handler exists for a term; every state change begins in `OnCardClicked`, a modal button, or the receipt's Return.
36. A Claim on a category with nothing at yours claims exactly the nearest term; with terms at yours it claims all of them (≤ 3) as one ask.
37. A Concede on a category with nothing at theirs concedes their top want in it; otherwise every term at theirs.
38. Patience falls by exactly 1 per non-free card; 0 per Hold/Draw/Recall; a held clock makes the next card free.
