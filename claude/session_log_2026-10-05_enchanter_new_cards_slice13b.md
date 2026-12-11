# Session log 2026-10-05: Enchanter new cards, slice 13b (Benefactor, Wardwright, The Seventh Name)

Magos confirmed slice 13a works as intended. Applied directly on device (scripts in `Claude outputs/slice13b/`: apply_engine.py, apply_registry.py, apply_schema.py, make_cards.py; new file EnchanterBenefactorEffects.cs). Combined md5 over files.txt (23 files): 53876c872b152892f5d5991cb9286cfe. Not compiled here. The Enchanter pool is now 36, as the doc targets. All Enchanter cards validate against the schema.

## Engine
- **Boons (Names on allies)**: NameCondition gains BonusDamage, ImmuneWeakened, Warding, FirstCardDiscount, IsBoon; chip and tooltip text for boons. name_condition flags `allies`, `all_allies`, `all_enemies`, `bonus_damage`, `immune_weakened`, `warding`, `first_card_discount`. Ally Names get Triggers None (never break). Structures, objective wards and map objects are never Named as allies.
- Names.StartBoon / EndBoon add and remove Courage's damage (BonusSpellDamage and AttackDamage), called from Write, Tick (expiry) and Move. Unit.ApplyStatus refuses "weakened" while ImmuneToWeakened.
- **Warding**: ResolveStrike's main hit branch calls OnWardedStruck: attacker Weakened 1, Namer +1 Weave.
- **Litany discount**: ManaCost.EffectiveAmount adds Names.FirstCardDiscount(u) (only while !Stats.HasPlayedCardThisTurn).
- **The Seventh Name**: Names.SeventhName (team -> extra turns, glyph damage), reset per combat. Names.Lengthen before a Name is written; Names.GlyphBeneath after an enemy is Named (StartOfTurn glyph, 3 turns). Wired into NameConditionEffect and MisdirectAttackEffect (not into glyph-written Names such as Binding Rune's).
- **Seven-Layer Ward**: GlyphData.Layers; PrepareGlyphEffect `layers` (forces Reusable); OnGlyphFired peels one and returns false at 0. Tooltip shows "N layers left".
- **Tripwire Sentence**: GlyphData.PairId; PrepareGlyphEffect `pair` gives the placed glyphs one id (GlyphManager.NewPairId); OnGlyphFired removes the rest of the pair. Targeting tile_then_tile, dest_range 1, friendly_glyphs false.
- **Inscribe** (`inscribe`): prepares the glyph at cast, then a CardChoiceRequest to discard a hand card; the glyph gets OnTrigger that resolves the card's bottom half at the triggering enemy (ActiveCasterUnit pinned to the owner, caster PlayerA). With no card it deals fallback_damage. Counts as a glyph-preparing half (GlyphManager.PreparesGlyph, cipher InscribeTypes).
- New effects: weave_per_named, move_name (unit_then_unit now parses friendlies_only; second-pick filter added), shield_named_allies, seventh_name.
- Schema: all new props and effect types, plus friendly_glyphs on Targeting.

## Cards (full T1 to T4 ladders)
Name of Courage / Count the Named (C); Name of Warding / Pass the Name (U); Litany of Names / Litany of Shields (U); Inscribe / Margin Note (C); Tripwire Sentence / Trip (C); Seven-Layer Ward / Recite the Layers (R); The Seventh Name / Speak Every Name (L, top is once per fight).

## Deviations from doc §3
- Tripwire Sentence: "linked" implemented as a pair that is spent together (the existing link fires every linked glyph, which would double-hit).
- The Seventh Name's glyph fires if the enemy starts its turn on it (it is placed under a standing unit), and lasts 3 turns.
- Speak Every Name: "whenever" is once per kind of action per round (per_trigger), so a long walk is not charged per tile.
- Name of Courage's "+2 damage" applies to both spells (BonusSpellDamage) and attacks (AttackDamage).

## Known edges
- An inscribed half that itself prepares a glyph has no resolving card to stamp art from.
- The Inscribe card could in principle be offered itself if it is still in hand at resolution.
