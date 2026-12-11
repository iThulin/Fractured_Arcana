# Glyph light column removed; deck editor search finds bottom halves (2026-10-04)

Applied directly on device; script in Claude outputs/search_aura/apply.py.

- HexTile: new `internal const bool GlyphAuraEnabled = false`. EnsureGlyphDecal skips building the aura cylinder; all aura uses were already null-checked. glyph_aura.gdshader kept on disk (flip the const to restore). CombatManager.GlyphWarmup.cs no longer warms the aura shader.
- DeckEditorUi: library search also matches TopHalf.Name and BottomHalf.Name (HalfNamesMatch). Stash search matched only BlueprintId; it now also matches CardName and both half names (MatchesSearch via CardDatabase.GetByName). Library rows show "Top / Bottom" when the halves differ.
