# Session log — 2026-09-21 — v3.6 layout pass; first build confirmed working

Magos: "Everything looks to be working." First in-engine confirmation of the whole negotiation rebuild since v3 on 09-16. This log is the handoff for the state of the system.

## What is on the tree (all UNCOMMITTED — commit it)
Negotiation v3 "The Ledger" (09-16) → v3.1 parley deck (09-19) → v3.2 category sweeps (09-19) → v3.3 contested table with pull + lock (09-20) → v3.4 deck-only control (09-20) → v3.5 five-step track, big meters, no ledger column, no tells (09-20) → v3.6 layout: portrait-first strip, card grid with gold dividers, one colour language, type hierarchy, directional motion (09-21). Plus the debug launcher (09-17), the sample-bank portrait voice (09-17), 24 rewritten tables, `parley_cards.json` v4 (42 cards), and `tools/verify_negotiations.py` (0 errors).

Files: `Scripts/Systems/Negotiation/{NpcArchetype,NegotiationTuning,NegotiationState,NegotiationBarks,NegotiationManager,NegotiationPortrait,NegotiationContext,NegotiationEncounterLoader,NegotiationTelemetry,ParleyDeck}.cs`, `Scripts/Dev/NegotiationDebugLauncher.cs`, `Scripts/Systems/Campus/CampusGuildPanel.cs`, `Scripts/Data/SaveState/{PlayerSession,GrimoireState}.cs`, `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`, `Data/Negotiations/*.json`, `tools/{verify_negotiations,generate_voice_placeholders}.py`. `NegotiationDragDrop.cs` is dead code that still compiles (safe to delete).

## The system, in one paragraph (for whoever reads this next)
One column of terms both parties want, each on a five-step track (theirs · leaning theirs · contested · leaning yours · yours). The player's only control is a hand of cards drawn from a deck built from school, companions, buildings and court: Pull cards slide a category toward you, Read cards show a band of what a category is worth to them, Claim locks what you've pulled to leaning-yours-or-past (one credit check with a position bonus), Concede gives what they've pulled to leaning-theirs-or-past, plus Warm/Force/Purse/Display/Hold/Flip/Sweeten/Bluff/Draw/Recall. Every card is a turn; after each, they pull one term back (their top want), and the mid beat pulls a whole category. Three fixed cards: school move, Shake Hands (settlement preview), Walk Away. No number on the table except the seals and the patience count; their credit is a posture, their valuation a band. Handshake settles: locked terms sign, terms leaning theirs are taken, terms leaning yours sweep in while credit covers them; par and stars as v3.

## Spec chain
`docs/negotiation_ledger_spec_v1.md` (rules, par, stars, integrations) → `docs/negotiation_parley_deck_spec_v1.md` → `docs/negotiation_parley_deck_addendum_v3_2_sweeps.md` → `docs/negotiation_contested_table_spec_v3_3.md` → `docs/negotiation_addendum_v3_4_deck_only.md` → session logs 09-20 (v3.5) and this one (v3.6).

## Open items, ranked
1. **Commit.** A week of work on the working tree.
2. Balance from play: `SweepSomeCount` (universal reach), `TheirPullPerTurn`, a two-step Pull card (`amount`), `ClaimAtPosition`. Telemetry rows in `user://negotiation_telemetry_v3.csv`.
3. Claim's "nearest term" fallback lets a first-turn Claim burn a refusal on a term still at theirs — decide whether Claim should be unplayable until something is contested.
4. Their pull line is a fixed sentence; an archetype barks pass for pulls.
5. Debug launcher: "Extra tokens" label is stale (it adds cards); add a card picker and "flip all".
6. Deck panel in the guild (deferred since v3.1).
7. Portrait art rigs (6 × 9 PNG layers) and voice clips (`tools/generate_voice_placeholders.py` for placeholders); the portrait is now 250 px, so the procedural face is prominent.
8. Delete `NegotiationDragDrop.cs`, `tools/negotiation_squeeze_sim.py`, `_to_delete*` folders (need a hand on the keyboard).

## Working-tree hygiene learned this week
The device bridge writes a stale copy when the same staged path is committed twice. Every commit now uses a hash-named staged file and is md5-checked on the device afterward. Keep doing that.
