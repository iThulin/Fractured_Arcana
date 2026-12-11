# Session log 2026-10-04: friendly vs hostile glyph circles

User request: the glyph renderer should show who a glyph is for. Friendly glyphs are round and blue; glyphs aimed at enemies are pointy, geometric and pink/purple.

## Classification
GlyphData.AffectsEnemies:
- true for Enter and StartOfTurn glyphs, and for Manual glyphs without reflect charges.
- false for AllyEnter (wards, pillars), SelfStand (Sigil of Focus, Spell Anchor), SpellCastNear (Fate Weaver), and Manual glyphs with ReflectCharges (Mirror Ward).
- It is decided by function, not owner, so a map-event hazard reads as hostile.

## Shader (glyph_sigil.gdshader)
New uniform `hostile` (0/1).

Hostile shapes:
- Outer ring becomes a 12-point star: sd_star, tips 0.499, valleys 0.452.
- Band ring becomes a shallow 6-point star: tips 0.447, valleys 0.412.
- Hexagram.
- Radial diamond satellites.

Friendly shapes:
- Round rings.
- A rosette of 6 circles (radius 0.112, centred at r 0.330, offset half a sector).
- Circular satellites.

Unchanged in both: the sigil rim stays a circle, plus the runes and the cipher.

New SDF helpers: sd_ngon (unused for now, kept for tuning) and sd_star.

## Palettes (HexTile.ShowGlyph, per glyph)
- Friendly: light (0.36, 0.58, 1.0), cool (0.52, 0.90, 1.0), accent (0.50, 0.78, 1.0), core (0.86, 0.96, 1.0).
- Hostile: light (0.74, 0.34, 0.95), cool (1.0, 0.44, 0.76), accent UITheme.CipherFunction (rose), core (1.0, 0.88, 0.96).
- Tooltip glyph name: blue (0.62, 0.82, 1.0) for friendly, pink (1.0, 0.56, 0.84) for hostile.

Verified in a WebGL port, preview at Claude outputs/glyph_friendly_hostile_preview.png. Device md5 2f793e8a... over 4 files. Applied on top of slice 12a; not compiled in the cloud.
