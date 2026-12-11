# Session log — 2026-09-20 (later) — v3.4: deck is the only control

The v3.3 trace showed a healthy table after Let It Sit and then no input at all: the "play a card, then act on a term" split was the problem, not a bug. Magos ruled the deck the only control. Built as `docs/negotiation_addendum_v3_4_deck_only.md`: every card is the turn (Hold/Draw/Recall free), Claim and Concede are cards that lock what the track has already positioned, three fixed cards (school move / Shake Hands / Walk Away) at the left of the hand, terms display-only with the tell under each. Checksums verified on all four committed files; validator 0/0. Also this session: the bridge's stale-write behaviour is confirmed to key on the staged path — every commit now uses a hash-named staged file and is md5-checked on the device.

Next: build; the first thing to feel is a Pull → Claim pair on the same category, and whether their per-turn pull now lands between every card.
