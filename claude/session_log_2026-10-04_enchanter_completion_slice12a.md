# Session log 2026-10-04: Enchanter completion, slice 12a (glyph engine)

User request: build the missing Enchanter mechanics found during the glyph tooltip work, plus any other missing Enchanter items.

## Audit
I compared the Enchanter card JSON fields against what the loader reads, and checked the effects marked "pending" in code. The doc's 14 new cards are NOT in scope here; this covers unimplemented behaviour on the existing 22 cards.

Unread or unimplemented fields:
- caster_cost_reduction, caster_damage, caster_weave_per_turn: Sigil of Focus.
- ally_heal_per_turn: Dominion.
- on_trigger_spawn_glyph: Fate Weaver.
- instant_copies: Runic Cascade.
- Spell Anchor fields; reflect_ward fields; pillar aura fields.
- link persist / on_trigger_weave; trigger_all repeat / on_trigger_weave.
- mana_tithe (it was a status with no hook).
- Maze summon fields, swap_units / swap_glyphs extras, teleport_to_glyph refresh, dominate move_tiles, absolute_territory and grand_design_passive fields.

Other gaps:
- GlyphManager.OnSpellCastAt was never called, so Fate Weaver never fired.
- SelfStand glyphs had no handling anywhere.
- Ward glyphs added armor and spell damage PERMANENTLY on every entry.
- Phase Shift and Glyph Warp target one thing but need two.
- Dispel Walk dispelled its own (self) target.

## Rulings (Magos, 2026-10-04, via question)
- Puppeteer: auto-walk each enemy toward your nearest glyph (walked rules); card reworded.
- Mana Tithe: casting hurts the Named enemy (damage) plus the mana/Weave payoffs.
- Mirror Ward: reflects enemy attacks AND spells.
- Absolute Territory: zone only (half damage, X per tile walked, no teleport, Named at T3+); drop the "glyph effects" clause.

## Slice 12a (applied on device, md5 3e9a4a83... over 22 files; patch Claude outputs/slice12a_2026-10-04.patch)

Glyph data and wards:
- GlyphData fields: InstantCopies, HaltsMovement, NameOnTrigger, CasterCostReduction/Damage/WeavePerTurn, AnchorCasts/CostReduction/Weave, AllyHealPerTurn, SpawnGlyphDamage, ReflectCharges/Bonus, Pillar, AuraDamageReduction/Status/Damage, OwnerWeavePerTurn.
- IsWardAura is defined as Reusable && AllyEnter.
- Wards (GlyphManager.GrantWard/RevokeWard):
  - Armor and spell damage hold while the ally stands on the ward. They are revoked on leaving (via the OnUnitEnteredTile hook), on removal and on swap.
  - Shield and mana come once per ally per ward per round (Names.Round).
  - A ward prepared under an ally applies at once.
- Single-use ally glyphs keep their grants, but AllyDamage becomes Unit.NextSpellBonusDamage, consumed by the resolver.

Standing glyphs:
- StandingGlyph, StandingCostReduction, StandingDamageBonus and StandingAnchor (static).
- The cost reduction lives in ManaCost.EffectiveAmount (player units only), so pips, affordability and payment agree.
- The damage bonus is pinned/unpinned in Resolver.ResolveTop like Perfected.
- Spell Anchor: the anchor under the caster is captured BEFORE the effects run. The effect loop is re-run (AnchorCasts - 1) times, then SpendAnchor pays Weave and removes the anchor unless it is reusable.

Fate Weaver:
- OnSpellCastAt(points) now fires from the resolver for card casts (caster tile + first target tile) and from the enemy executor on Channel/Release/Imbue.
- The Great Loom spawns a 3-damage "Thread of Fate" glyph within 2.

Per-turn ticks (GlyphManager.Tick → TickAuras):
- Ward heal per turn.
- Self-stand Weave per turn.
- Owner Weave per turn (pillars: first pillar only).
- Pillar aura: adjacent enemies take AuraDamage and AuraStatus for 1.
- PillarDamageReduction applies in ResolveStrike (largest pillar, not the sum).

Strikes:
- Mirror Ward: TryReflectStrike in ResolveStrike. The full damage times (1 + bonus) goes to the attacker and the victim takes none. Charges at 99 or more are unlimited.
- Mirror glyphs are Manual, Reusable, cover a radius and last a set duration.

Glyph mechanics:
- Cascade: copies inherit InstantCopies and go off at once on an enemy standing where they land (recursion bounded by spread - 1).
- Links: persist keeps a team network open (Prepare auto-joins new glyphs). on_trigger_weave pays Weave per glyph LINKED at cast time.
- TriggerAll: repeat, plus Weave per glyph fired.

Names:
- Mana Tithe is now NameConditionEffect(Cast, damage 1 + 2*amount or an explicit "damage", OwnerMana = refund, OwnerWeave = weave_on_cast).
- NameCondition gained OwnerMana/OwnerWeave, paid on Break.

§4 rewordings done in this slice:
- Snare Glyph: no root; halt_movement (MovementInterrupted); 4 damage. All tiers reworded; T4 effect gets halt too.
- Binding Rune top: no root; name_on_trigger true (a Name "if it moves" for 1 turn, damage equal to the glyph's). T1-T3 texts; T2's status_duration change removed.

Data and tooltip:
- Mana Tithe and Mirror Ward texts reworded for all tiers.
- Ward glyph_text says "While it stands here it has ... It gains N shield once per round."
- Tooltip tokens added: {next_hits}, {heal_turn}; {casts} now uses AnchorCasts.

Also: GlyphManager.Swap and Rearm now redraw the light circle (ShowGlyph(g)).

## Slice 12b (next)
- Maze of Mirrors: count, hp, copies attack, reflect on hit, glyph on death, random enemy targeting.
- Puppeteer: auto-walk to glyphs.
- The Architecture: spread, glyph cost reduction, Weave per prepare, trigger count, rest of fight.
- Absolute Territory as ruled.
- Phase Shift and Seventh Layer bottom: a new unit_then_unit two-step targeter. The bottom becomes "swap locked tiles of two enemy attacks" (§4).
- Glyph Warp: a new tile_then_tile targeter; count, trigger_after, Weave.
- Rune Step: choose a glyph tile, trigger, refresh.
- Dispel Walk: adjacency.
- Remaining §4: Binding Chains and Dominion become Names; Contingency bottom becomes "Gain 1 Weave. Draw 1 card."

Local cloud mirror has two local-only commits (device state, s12a) on top of 817732a; they are not pushed.
