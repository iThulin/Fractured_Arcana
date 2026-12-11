# Session log 2026-10-04: authored glyph tooltip text

User request: the tooltip's filtered card text cannot work for every glyph, so write tooltip text that fits the system.

## Code (apply_glyph_text_code.py)
- CardHalf.GlyphText / GlyphTriggerText, parsed from half-level `glyph_text` / `glyph_trigger` in JsonCardLoader.BuildHalf. Both added to Schemas/card.schema.json (CardHalf has additionalProperties false).
- GlyphData.GlyphText / GlyphTriggerText.
- GlyphManager.ResolvingHalf (static) and StampFromCast(g):
  - RulesManager sets ResolvingHalf to item.Ability as CardHalf around the stack item's effect loop, and restores the previous value in finally.
  - Prepare(..., stampFromCast = true) stamps the resolving half's live Name, RulesText, GlyphText and trigger text, and fills SourceCardId/SourceHalf when they are empty. Skipped when owner is null (map events).
  - Fixes upgraded names: upgrade renames happen after load, so the load-time stamp carried the base name.
  - Gives bespoke glyph effects (pillars, Mirror Ward, Spell Anchor) a source, so they can also show a cipher decal.
- Cascade copies call Prepare with stampFromCast: false, copy the parent's id, text and trigger, and get " (spread)" appended to the name. Reason: a cascade can go off during another spell's resolution.
- The legacy closure glyphs in Effect.cs (both sites) call StampFromCast and ShowGlyph(tile.Glyph).
- TooltipManager:
  - Authored text first, filled through FillGlyphTokens, then DynamicLines (cascade spread, network link).
  - Without authored text it falls back to PayloadLines, then the filtered card text.
  - Teams other than 0 and 1 are labelled "hazard" with "any unit" trigger wording.
  - Durations of 90 or more read "Permanent".
- Tokens: {damage} (EffectiveDamage), {status_turns}, {armor}, {shield}, {ally_damage}, {ally_mana}, {draw_cards}, {owner_mana}, {weave}, {heal}, {radius}, {casts}, {next_spells}, {owner}. Unknown tokens render literally.

## Data (apply_glyph_text_data.py)
17 Enchanter cards, 19 glyph halves. Base glyph_text is inserted after rules_text. Rungs are cumulative (CardUpgradeApplier.Apply), so a rung only carries a glyph_text change when the wording changes. Number-only rungs inherit through tokens. Every tier was rendered and cross-checked against the effect JSON (status words and token fields): 0 mismatches. Mirror Ward has glyph_trigger "When a spell targets a unit on this tile."

## Engine gaps found (the tooltip describes the card's intent; these mechanics do not exist yet)
The JSON fields are not read anywhere in Scripts:
- caster_cost_reduction, caster_damage, caster_weave_per_turn: Sigil of Focus line. The glyph currently does nothing.
- ally_heal_per_turn: Dominion T3+.
- on_trigger_spawn_glyph: Fate Weaver T4.
- instant_copies: Runic Cascade T2+.
- Spell Anchor (cost_reduction, on_use_weave): the cast-twice hook is not built.
- Mirror Ward (reflect_bonus): the reflection hook is not built.
- Sovereign Pillars: the enemy aura (aura_damage, weave_per_turn) is pending.
- Data mismatches: Binding Rune T3 card text claims "Silenced if Weave 3+" (no data; omitted from the tooltip). Snare T3 card text claims Rooted + Hexed, but the data has one status (Weakened 2), so the tooltip says Weakened.

Device md5 dfc994ae... over 25 files. Patch: glyph_text_cumulative_2026-10-04.patch (cloud outputs s12g). Not compiled in the cloud.
