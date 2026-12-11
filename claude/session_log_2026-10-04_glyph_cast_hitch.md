# Glyph cast hitch fix (2026-10-04)

Symptom: about one second where everything freezes when a glyph is cast, then the inscription starts.

Diagnosis (moderate confidence, not profiled):
1. First draw of glyph_sigil / glyph_aura / the fallback Label3D compiles render pipelines on the main thread. The sigil shader is large, so this is most of the freeze. Once per session, and every launch after a shader edit (the cache is invalidated).
2. Cold mask bake: SubViewport render, 2-frame wait, a GetImage() GPU readback that stalls, and CPU GenerateMipmaps. Once per distinct glyph card half.

Fix (applied directly on device, script in Claude outputs/glyph_prewarm/apply.py):
- NEW Scripts/Systems/Combat/Core/CombatManager.GlyphWarmup.cs: PrewarmGlyphs() collects glyph-preparing halves from all player decks (draw, hand, discard), bakes their masks, and WarmGlyphShaders() draws a 4mm sigil quad, aura cylinder and ✦ Label3D in front of the camera for 4 frames.
- GlyphCipherTexture.PrewarmMasks(list, px): sequential, one bake per frame.
- HexTile: GlyphDecalPixels and the two shader path constants changed from private to internal.
- CombatManager.InitializeUnitDecks calls PrewarmGlyphs() after SetActiveDeck.

Not covered: glyph cards added mid-combat (e.g. generated cards) still bake cold once.
