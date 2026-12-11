# Session log 2026-10-05: Arcanist slice 14a, the Register's leaf

Magos confirmed slice 13b works; Enchanter complete. Starting the Arcanist (`docs/class_identity_arcanist_v1.md`), build-order steps 1 and 2. Magos leaves on vacation 2026-10-06.

Applied directly on device (scripts in `Claude outputs/slice14a/`: apply_engine.py, apply_wiring.py, apply_ui.py, rewrite_cards.py, apply_schema_barks.py; new files ArcanistLeafEffects.cs, CombatManager.Leaf.cs). Combined md5 over files.txt (18 files): f679d03967c51a84d2a493fd59d8b6b2. Not compiled here.

## Engine
- **UnitDeckData**: Pages (max 3, oldest first), Memorized (fourth page), FreeTopPages, FreeLeafCasts, IsLeafCard, Pen(card) (from hand or draw pile). Discard also takes a card off a page.
- **Casting from a page** (CombatManager.Leaf.cs): LeafCastAllowed runs after the CanAct check in OnCardDroppedOnTile (needs 1 Charge unless free; the memorized page can't be cast by hand). PayLeafCast runs at the top of the success block, before the discard: free top (Overcharge bottom), then a free leaf cast (Grimoire Dive bottom), else Spend(1).
- **Babble**: LeafEndOfTurn at the start of EndPlayerTurn's per-unit loop. A full leaf recites its oldest page's top half for free and exiles the card; then the memorized page recites its top half for 1 Charge. ReciteHalf aims at the nearest enemy (lowest-HP ally for a purely helpful half), pins ActiveCasterUnit / ResolvingAbilityName / GlyphManager.ResolvingHalf / RetargetOrigin, resolves the effects directly, then drains. Two-step halves fizzle (the card is still exiled).
- **Overcharge lockout**: ArcaneAttunement.LockTurns; Add refuses while locked; OnTurnStart decrements; reset at combat start.
- **New effects**: pen (hand / deck_top / reveal; up_to, free_top, charge_per_bottomed), free_leaf_cast, memorize, recite_oldest (GameState.OnReciteOldest), charge_lock, spend_charge.
- **UI**: pages share the hand container. DeckUiManager shows Hand + Pages + Memorized; the fan lays out only hand cards; pages sit in a row above the left of the fan at 0.55 scale (CardUi.RestScale, grow to full on hover) with a plate: "PAGE · +1 CHARGE", "PAGE · FREE", "MEMORIZED", "BABBLES AT END OF TURN". The oldest page also pulses amber when the leaf is full (DeckManager.RefreshDiscardFlags).
- **Register**: barks arc.first_pen (explain, once) and arc.babble (comment).

## Cards rewritten (doc §4), full ladders
- Grimoire Dive: top = reveal 4, pen 1, Charge per bottomed; bottom renamed **Open the Leaf** = next leaf cast free. (Was seek + return from discard.)
- Marginalia top: pen the top card of the deck, gain 1 Charge. (Was scry.)
- Second Verse bottom (Marginal Note): pen a card from hand, draw 1. (Was scry.) Only a T1 node, as before.
- Overcharge top: no HP cost; Charge locked until the end of the next turn (T3/T4: this turn only). Bottom (Tome Bind): pen from hand, its top half free of Charge.
- Infinity Loop bottom (Living Spell): memorize onto the fourth page. (Was summon_living_spell.)
- Cascade Bolt bottom renamed **Arcane Study**: spend 1 Charge, draw 1. (Was return from discard.)

## Known edges
- A card that pens from hand could offer itself if it is still in hand at resolution; it would then be discarded off the page by the normal post-cast discard.
- Affordability tint on pages reads mana only, not the extra Charge.
- The leaf exists for every unit with a deck (not only Arcanists); only Arcanist cards pen.

## Next (Arcanist)
14b: RiderSuppressed (Strike the Clause), Red Ink hook, Purloin; then metamagic and structures; the remaining §4 rewordings (Eldritch Catalyst, Omniscience, Repulsor Ring, Spell Fracture, Spell Prism); the 14 new cards.
