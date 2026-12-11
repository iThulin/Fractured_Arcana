# Session log — 2026-09-16 — Negotiation v3: the Ledger (spec + prototype)

## Problem (user report)
The v2 negotiation "isn't hitting": too complicated to understand, the NPC seems to get ahead via hidden clauses, click-a-button-and-a-slider-moves is not interesting. Three legibility/tuning passes since July (fairness, readability, Monte Carlo) had not changed the feel.

## Diagnosis (mine; user accepted)
Structural, not tuning: (1) symmetric tug-of-war verb — every pull mirrored, so nothing happens; (2) hidden information only ever costs the player (face-down penalties, Guile fine print, Offering→Resolve); (3) complexity spent on governors (tension × stance × three NPC pools × weights × squeeze) around one boring verb. Full argument in `docs/negotiation_ledger_spec_v1.md` §0.

## Rulings (user, this session)
- **Ledger rebuild** approved — clauses as concrete trades with hidden NPC valuations; Ask/Concede replace positions/pulls.
- **Stances killed.**
- **Closing squeeze kept but made rare**: gated on a Grievance (creed clash via `distrustsSchools`, faction standing ≤ −1, or Intimidate played this table). Never fires on a clean neutral table.
- Cut-the-minigame fallback was offered and *not* taken.

## Delivered
- `docs/negotiation_ledger_spec_v1.md` — full spec: objects (Clause, Goodwill, Credit, Mood, Patience, Grievance), verbs, NPC reaction model (agree / counter / refuse with honest bands, two demand beats, Opportunist visible twist), archetype valuation tables, school moves re-targeted, par-relative star scoring (brute-force optimum at table open), JSON v3 schema, worked decodes §9 (Corvo, S=9=par, 5★) and §9b (Maretta with Necromancer creed clash → squeeze), migration map v2→v3, integrations table, 16 acceptance tests, 4 rulings still needed.
- Artifact **The Ledger Table** — clickable prototype implementing every rule for Corvo (Merchant, greedy counters) and Sister Maretta (Idealist, fair counters, distrusts Necromancer/Enchanter), all 8 schools, faction standing selector, "show their values" study toggle, post-mortem valuation table on close.
- Verification: `ledger_solve.py` brute force confirms par 9 / 9; a headless Playwright replay of the §9 line through the prototype reproduces the spec's credit column and lands S=9, 5★ (log captured in session).

## Rulings still needed before code (spec §13)
1. Credit shown as a band (spec) vs exact number always.
2. Refused clauses permanently refused (spec) vs re-askable.
3. Survivor exploitation: author negative rep on exploitative asks (default) vs a rule.
4. Portrait art contract shrink 36 → 24 PNGs.

## Next
Playtest the prototype (does "which trade" feel like the game? does a counter-proposal read as the NPC talking? is the squeeze rare enough and earned when it fires?) → answer §13 → data + `NpcArchetype.cs` + `NegotiationTuning.cs` → headless `NegotiationState` harness against §12 → barks → Manager (live paste first) → Godot build gate.
