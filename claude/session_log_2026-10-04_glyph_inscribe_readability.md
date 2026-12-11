# Session log 2026-10-04: glyph cast readability

User feedback from playtest:
- The cast splash hid the glyph completely.
- They missed the piece-by-piece build animation.
- Grass clips through the glyphs.
- They asked how readable the glyphs feel.

## Changes (apply_glyph_inscribe.py, device md5 3f6787d0... over 3 files)
- **Cast burst removed for glyphs.** The splash was CombatPresenter's ArchBurst: a tile-targeted cast spawns a flash sphere, sparks and a ground ring at radius 0.9.
  - VisualEvent.ForCast now sets VfxArchetype = ArchNone when the half prepares a glyph and the card authored no archetype of its own. Glyph-preparing effects are PrepareGlyph, ReflectWard, SpellAnchor and EnchantPillar, found by a recursive scan.
  - The inscription is the cast visual. Glyph Bolt and similar damage halves keep their projectiles.
- **Inscription is sequential again** and longer: GlyphInscribeSeconds goes from 1.35 to 2.2.
  - Order: rings 0-0.24, runes 0.12-0.36, inner pattern 0.26-0.40, cipher arms 0.38-0.94 (one sector per beat, struck from the hub outward), hub seal, twinkles at 0.90+.
  - A glowing "pen" point rides the tip of the arm being struck.
- **Seal flash softened.** It is now a ripple on the band ring (0.08 base, versus 0.35 over the whole circle). Core heat during the flash is x(1+0.4f); GlyphFlashSeconds goes from 0.7 to 0.5.
- **Hub calmer.** Hub fill drops from 0.42 to 0.30, and the hub bloom (g.g 1.0, g.b 0.25) no longer blows out to white, which was worst on the blue glyphs.

## Readability assessment given to the user
- Colour family (blue vs pink) reads instantly at the default camera.
- The hostile star rim reads as spiky.
- Fine runes and cipher detail mostly vanish at range. That is acceptable, since the tooltip carries the information.
- Grass covers roughly a third of the lines, mainly hurting the centre spokes.
- Offered fix: part or flatten grass blades on glyph tiles in painterly_grass (world-space mask, like ImbuementField). Not done yet; pending the user's call.
