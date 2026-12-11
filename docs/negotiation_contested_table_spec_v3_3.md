# Negotiation v3.3 — The Contested Table (spec)

**Date:** 2026-09-20. **Status:** RULED (Magos: "I like the old system where there were multiple cards that each had a possession you were fighting over … both players negotiating for the same resources. I want to try the new card system with the old layout." Rulings: **pull + lock**; **they pull one term per turn, their top want**). Built the same day on the working tree; Godot is the gate.
**Amends** `docs/negotiation_parley_deck_spec_v1.md` (v3.1) and `docs/negotiation_parley_deck_addendum_v3_2_sweeps.md` (v3.2). Keeps: the drawn hand, categories and sweeps, their face-down cards, tells-not-numbers, tone, credit arithmetic, counters, beats, grievance/squeeze, par and stars, every reward verb and integration.
**Reverses** v3's "no positions" ruling. v3 read the v2 complaint as *the tug-of-war is the problem*; the ruling now is that the tug-of-war was the point and the *verb* was the problem. What made v2 flat — symmetric pulls that netted to zero, one term at a time, a token click with no character — is exactly what the deck already fixed: a card sweeps a category, their pulls are named cards, draw luck breaks the symmetry.

---

## 1. The board

One column of **terms**, each a thing both of you want. The two-column THEY HOLD / YOU HOLD split is gone; a term's authored `side` only says who holds it *at the start*.

Each open term has a **position** on a three-step track: **theirs (−1) · contested (0) · yours (+1)**. "Yours" means it ends in your hands (you receive a term they held, or keep a term you held). Theirs-side terms open at −1, yours-side terms at +1. Locked terms leave the track and sit in the ledger (v3 agreed = locked).

Every term shows your seal (value to you) and, once read, their band. Positions are drawn as the term's marker sliding along the track; nothing numeric is added to the table.

## 2. Pulls (soft) and locks (hard)

**Pull** — a category sweep (v3.2) that moves every touched open term one step **toward you**, both sides: their charts slide from theirs to contested, your escort slides from contested back to yours. `Argue` becomes `Pull`; it no longer edits their valuation (their hidden number stays clean information). Conditions on a pulled term still come off.

**Their pull** — after every table action that spends patience, they move **one** open term one step toward them: their top want among your terms (highest valuation, position > −1); if none, the term of theirs you've pulled that they value most. It is spoken ("I'll want the escort back in this.") and the marker slides. `Hold` skips it along with the clock. **Mid beat**: their pull sweeps their whole top category (all touched terms one step). **Final warning**: unchanged ultimatum.

**Claim** (v3 Ask, on a term they held or any term at contested/yours) — succeeds iff `npcValue ≤ Credit + PositionBonus`, with bonus **0 / 1 / 2** at theirs / contested / yours. Success locks the term **yours**. Counter and refuse as v3 (a refused term drops to −1 and is off the table).
**Concede** (v3 Give, on a term you held) — locks it **theirs**; credit rises by its valuation; if they had pulled it to −1 this table, +1 goodwill on top ("you saw what it meant to me").

Position is therefore *leverage on the lock*: pulling a category makes claiming it cheaper by a visible amount, and their pulls make it dearer again. That is the tug, with the ledger economy underneath it.

## 3. Settlement at the handshake

Locked terms sign as written. Then, in this order:
1. Your terms still at **theirs (−1)** are **taken** — they sign as conceded (credit rises by each).
2. Their terms at **yours (+1)** are **swept in**, cheapest-to-them first, while `Credit + 2 ≥ npcValue` for each; the rest fall back to them.
3. Terms at contested (0) and your terms at contested/yours stay where they were held; nothing signs for them.
Grievance-gated squeeze fires before settlement, as v3. The handshake prompt previews the three lists (names only — the receipt keeps the numbers).

## 4. Cards (delta to v3.2)
`Argue` → **`Pull`** (category sweep, both sides, one step toward you; conditions come off). Everything else unchanged: Read, ReadTop, Sweeten, Warm, Force (next Claim ignores credit), Purse, Display, Hold, Flip, Bundle (claim all of a category), Bluff (they lock their cheapest term yours), Draw, Recall. Card names/lines unchanged; "Argue" cards now read "pull".

## 5. Tunables
`PullStepsPerCard = 1`, `TheirPullPerTurn = 1`, `ClaimBonusContested = 1`, `ClaimBonusYours = 2`, `SettleSweepBonus = 2`, `ConcedePulledGoodwill = 1`.

## 6. Acceptance
30. A Pull never moves a locked term; positions clamp to [−1, +1].
31. Their pull picks the highest-valuation open yours-side term with position > −1; with none, the highest-valuation theirs-side term with position > −1; with none, nothing.
32. Claim uses the position bonus; a term at yours needs 2 less credit than the same term at theirs.
33. Settlement: taken → swept → fallback, in that order; sweep respects credit including the bonus; no term signs twice.
34. Par is unchanged (positions do not enter the par solver; par is the credit-only best package, as v3).
