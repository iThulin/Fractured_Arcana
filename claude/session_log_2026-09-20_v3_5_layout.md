# Session log — 2026-09-20 (later still) — v3.5 layout pass

Rulings from Magos after seeing v3.4: meters more prominent; no tell text on terms; five-step track; no ledger column — locked terms stay in place, red for theirs / green for yours. All four built and verified on the device (md5 on every file).

- **Track is five steps**: `TrackMax = 2`; positions −2 theirs · −1 leaning theirs · 0 contested · +1 leaning yours · +2 yours. Terms open at ±2. Claim locks at ≥ +1 (wide ≥ 0); Concede gives at ≤ −1 (wide ≤ 0); settlement takes ≤ −1 and sweeps ≥ +1; claim credit bonus 0/0/1/1/2; refusal drops to −2; their pull stops at −2. All in `NegotiationTuning` (`ClaimAtPosition`, `ConcedeAtPosition`, `SettleTakeAt`, `SettleSweepAt`, `ClaimBonusMax`).
- **Meters**: own 400-px column on the portrait strip; goodwill cells 34×22 with the mood word in header size, coloured by mood; patience pips 26×14 with the caption in small text; both tooltips rewritten for the card game.
- **Ledger column removed.** One table column at full width; a locked term stays in its category slot, tinted green with "✔ LOCKED — YOURS" (a term of theirs you won) or red with "✔ LOCKED — THEIRS" (a term of yours they keep), track hidden, band pip hidden. `BuildLedgerRow`, `_ledgerCol`, `_ledgerSum` gone. The hand is its own strip under the table, full width, tiles 120×72.
- **Tell text removed** from terms (`TellText` deleted); the track and the cheap/fair/dear pip are the read.

Next: build; then judge whether five steps with one pull per card and one pull back per turn gives a contest or a stalemate — the levers are `SweepSomeCount` (universal reach), `TheirPullPerTurn`, and Pull card `amount` (a 2-step pull card is one JSON edit away).
