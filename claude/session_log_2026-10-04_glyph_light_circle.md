# Session log 2026-10-04: Enchanter glyph light-circle renderer

Request: the tile glyph renderer looked crude where lines overlap; restyle it toward a glowing arcane summoning circle (violet light, rune band, hexagram, satellites, sparkles).

## Cause of the crude overlaps
The v1 decal baked the cipher as ink (RGB + alpha) into a transparent SubViewport, then alpha-blended it over a dark backing. Antialiased polylines, round-cap discs and crossing strokes doubled their alpha at overlaps, and the transparent viewport premultiplied ink toward black at edges. Result: blotches and dark fringes at every joint and crossing.

## Fix
- GlyphCipherView.LightMask: coverage-mask bake with an additive CanvasItemMaterial. R = stave, G = function strokes, markers and hub outline, B = hub fill. Rim, backing and pips are skipped. The Ally hub becomes an annulus (no subtractive punch under additive blending).
- GlyphCipherTexture.RequestMaskForBlueprint: separate cache key (#mask), Card LOD weights, 512 px.
- glyph_sigil.gdshader v2: blend_premul_alpha, so ALBEDO is emitted light and ALPHA is ground darkening in one pass. Procedural rings (outer, band, sigil rim) plus bearing ticks, a counter-rotating rune band (40 hashed runes), a rotating hexagram with 6 satellite circles, cipher bloom from the mask mip chain (lod 2, 4 x4 taps, 5.5), hot white cores, twinkles, a ground light pool and a finish flash. The mask is sampled without source_color. Fine detail fades out by pixel footprint. cipher_spin defaults to 0 so spoke bearings stay put.
- Inscription schedule: ground, then rings and runes sweep, then the hexagram, then the cipher arms in sectors, then sparkles. HexTile tweens progress over 1.35 s, then flash 1 to 0 over 0.7 s.
- HexTile: decal 1.68 wide (radius 0.84, under the 0.866 hex inradius), 512 px mask, accent_color = UITheme.CipherFunction.

## Verification
Shader ported to WebGL2 and rendered in headless Chromium (compiles; preview at Claude outputs/glyph_light_preview.png, top-down plus perspective plus mid-inscription). No Godot compile is possible in the cloud. Device md5 0a8bb266e0c6b4efb509ae8038b86b8d over the 4 files. Patch: Claude outputs/glyph_light_2026-10-04.patch.

## Not touched
Card art, F11 gallery and element runes (ImbuementOverlay) still use the ink path.
