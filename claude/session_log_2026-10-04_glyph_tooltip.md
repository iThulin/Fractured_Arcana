# Session log 2026-10-04: glyph tile tooltip (+ light-blue glyph tones)

## Light-blue tones (apply_glyph_cool.py, shader md5 737b8806...)
glyph_sigil.gdshader gained cool_color (0.55, 0.82, 1.0) and cool_amount (master, 1.0). Cool: outer ring, rune band, sigil rim, ticks, satellites, sparkles, flash. Half-cool: hexagram lines. Stave bloom leans 35% cool, ground pool 35%. Still violet: band ring and stave cores. Rose: function layer. core_color is now icy (0.88, 0.95, 1.0).

## Glyph tooltip (apply_glyph_tooltip.py, md5 a749c298... over 6 files)
The cipher is decoration and not readable at a glance, so hovering a glyph tile now explains it in the existing tile tooltip.
- GlyphData: SourceName and SourceRulesText fields, plus EffectiveDamage(s, bonus). Fire now uses EffectiveDamage, so the preview and the hit share one formula (base + linked bonus + owner BonusSpellDamage, x2 under Grand Design).
- JsonCardLoader.StampGlyphSource(IEffect, CardHalf, depth): also stamps the half's Name and RulesText. These come from the upgrade-patched JSON, so they match the tier that was cast.
- PrepareGlyphEffect carries SourceName and SourceRulesText onto the glyph.
- Legacy closure glyphs in Effect.cs mirror Damage/Status/StatusDuration (and Reusable) for display only; Fire ignores them when OnTrigger is set.
- Cascade copies inherit the parent's name (suffixed " (spread)") and its text.
- TooltipManager.AddGlyphSection, inserted after reactions and before Height:
  - Name in the glyph accent colour, with yours/enemy shown in green/red. "Set by" appears for enemy glyphs.
  - Triggers line, worded from the player's point of view (player team 0).
  - Payload lines: damage/status, ally grants, owner payoffs, cascade, link.
  - Single use or Reusable, plus turns left or "Until triggered".
  - Hidden enemy glyphs and consumed glyphs are skipped.

## Pass 2 (apply_glyph_tooltip2.py, TooltipManager md5 9ddb22ef...)
User feedback: the card text duplicated the payload and included placement text ("Prepare a glyph within 3").
- Card text is now a fallback, shown only when the structured payload is empty, e.g. effects GlyphData does not model, like Sigil of Focus's cost aura.
- When shown, it goes through GlyphEffectText, which drops sentences starting with "Prepare ", "Lasts ", "Gain " or "Leave a glyph".
- Tooltip padding fix: content now sits in its own padded MarginContainer (10/6), so text no longer touches the panel border. This applies to every tile tooltip.
- New AddPairRow helper for the coloured name row.

Not compiled in the cloud. Patch: Claude outputs/glyph_tooltip_2026-10-04.patch (pass 1).
