# Session log — 2026-09-20 — v3.3 The Contested Table built

Ruled by Magos: the v2 tug-of-war ("both players negotiating for the same resources") was the point; keep the card system, bring back one contested column. Rulings: pull + lock; they pull one term per turn (their top want). Spec: `docs/negotiation_contested_table_spec_v3_3.md`. Built the same day, uncommitted, unbuilt (no toolchain here; Godot is the gate). Checksums verified on every committed file.

## What changed
- `NpcArchetype.cs` — `Clause.Position` (−1 theirs · 0 contested · +1 yours) and `PulledByThem` (runtime, never serialized).
- `NegotiationTuning.cs` — `ClaimBonusContested 1`, `ClaimBonusYours 2`, `SettleSweepBonus 2`, `ConcedePulledGoodwill 1`, `TheirPullPerTurn 1`.
- `ParleyDeck.cs` — `ParleyEffect.Argue` → `Pull` (no longer edits their valuation; moves touched open terms a step toward you, both sides; conditions come off).
- `NegotiationState.cs` — positions set at open (theirs −1 / yours +1); `EffectPull`; `ClaimBonus`, `PositionWord`; `Ask` = Claim with the position bonus (refused → −1); `Concede` +1 goodwill if they had pulled it; `TheirPull` after every patience-spending action except the mid beat, which does `TheirCategoryPull` on their top category; `PreviewSettlement` / `Settle` inside `Sign` (taken → swept → fallback, credit-gated with the sweep bonus); `CanShake` also true when something would settle; rewind snapshot carries positions; new `ReactionKind.Pull / TheirPull / Settle`.
- `NegotiationManager.cs` — THEY HOLD / YOU HOLD → one **ON THE TABLE** column (stretch 2) grouped by category, each term row with a three-cell track (red / gold / green marker), "they brought it / you brought it" on the kind line; THE LEDGER (stretch 1) holds locked terms ("YOURS — LOCKED" / "THEIRS — LOCKED") with the hand at its foot; buttons read **Claim it / Claim all coin / Concede it**; tells prefix the position word; **settlement preview modal** on Shake Hands (comes with you / they take / stays with them; grievance warning) → "Shake on it" runs the v3 handshake; FX for Pull (green pop + wash), TheirPull (red shiver; table shake on the category pull), Settle (gold); hint lines re-worded to claim/concede.
- `parley_cards.json` v3 — six `Argue` cards → `Pull`; names/lines unchanged. Validator effect list updated; 0 errors.

## Deliberate choices to check in play
- Their per-turn pull is spoken with a fixed line ("I'll want the X back in this" / "The X stays with me, for now"); archetype-flavoured pull lines are a barks pass for later.
- Settlement sweeps their terms at *yours* cheapest-to-them first; a dearer term you pulled all the way can still fall back if credit runs out. The preview shows it before you commit.
- Par is unchanged (credit-only). Positions are leverage on locks, not value; stars still measure the deal.

## Risks
`(List<Clause> taken, List<Clause> swept, List<Clause> fallback)` named tuple return and deconstruction (C# 7 — fine); `SizeFlagsStretchRatio` on PanelContainer (Control property — fine); the settle modal reuses `MakeModalPanel`.

## Next
Build; Merchant table with a Tinker (Itemised → All of a Kind on coin) and an Idealist with a Druid (Old Roots on standing, then concede what they pulled). Judge: does the track move enough per turn to feel like a contest, and does their single pull read as pressure or as noise.
