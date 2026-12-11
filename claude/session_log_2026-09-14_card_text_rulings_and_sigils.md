# Session log 2026-09-14: card text rulings applied, layer 2 sigils built

Continues `claude/session_log_2026-09-13_card_face_typography.md`. Everything here is in the working tree, uncommitted and unbuilt (no dotnet on the session's side of the folder link).

## Rulings received

1. The five legendary rewrites: approved and applied.
2. "Immobilize" is Rooted with drift. Temporal Drag stays as a named status. Enchanter's Name / Bind / "Lay a compulsion" condense to one vocabulary.
3. Carlito theme stays project-wide.
4. Fonts stay as they are for now.
5. Layer 2 motifs approved as proposed, as a starting place; then revised in review (below).
6. Layer 3 (spell VFX card art): defaults, Elementalist first, baked PNGs committed. Not started.
7. Layer 4 (rarity as frame material): after layer 2. Not started.

Sigil rulings from the same session: sigils are centred in the body box, not bottom-right. One fixed mark per school; only Enchanter (cipher) varies per card, and the Elementalist star varies with the half's element tags, which is information, not variation. The Necromancer stele was rejected (a headstone says graveyard; the school is about remembrance) and replaced by a stone circle. The Elementalist seven-cell lattice was rejected (six sectors do not map to four elements, and it was not flashy enough) and replaced by a four-point element star. Both replacements approved.

## Data edits (`Data/Cards`, rules_text only, raw-string replacement so file formatting is untouched)

- `tinker_artificer_s_magnum_opus/top`, `necromancer_the_memorial_seat/top`, `enchanter_maze_of_mirrors/top`, `arcanist_spell_prism/top`, `arcanist_magnum_opus/top`: the rewrites from the 09-13 log, verbatim.
- `enchanter_sovereign_will/top`: "Raise 3 indestructible Sovereign Pillars for the rest of the fight. Allies on them gain +2 to all stats. Adjacent enemies deal 2 less and end their turn Weakened." Five lines, whole rule kept, no effect change. Note the old text said Hexed while `effect.aura_status` is `"weakened"`; the new text follows the effect. Hex Mark's face still calls its own status Hexed (`"hexed"` is a real engine status), so Enchanter has both words for two different statuses. Not a drift, but worth knowing.
- `necromancer_unfinished_business/top`: "The target is Rooted for 1 turn. Requires a memorial or spirit within 2 of the target." The effect already applied `rooted`; only the word was wrong.
- `enchanter_mana_tithe/top`: "Name an enemy for 3 turns: its spells cost 1 more, and you gain 1 mana each time it casts. Gain 1 Weave."
- `enchanter_geas/top`: "Name an enemy for 2 turns: if it moves, it takes 6 damage. Gain 1 Weave."

Read of the Enchanter ruling: this is a vocabulary condensation. The three effect types (`apply_status named`, `mana_tithe`, `geas`) are unchanged and still three mechanics. If the ruling meant one engine mechanic (every Name applies the Named status plus its rider), that is an effect change with gameplay consequences and was not made.

## Style guide (`docs/card_text_style_guide_v1.md`)

- Temporal Drag added to the capitalized status list, with the Haunted rule (rate stated once at its source).
- The Name keyword verb entry now says Name is the one Enchanter binding verb; Mana Tithe and Geas use it with their own rider after the colon; "Bind" and "Lay a compulsion" are retired.
- `CardTextMarkup` keyword list gained "Temporal Drag" so it gets the keyword ink.

## Layer 2: `Scripts/UI/SchoolSigilView.cs` (new) and `CardUi.ApplySigil`

- `SchoolSigilView : Control`, `_Draw` per school. Seed: FNV-1a of `"school/" + school` for every school except Enchanter, which seeds from `cardId + "/" + half`. All ink at `UITheme.CardSigilAlpha` (0.07) with a stroke width scaled to the rect.
- Motifs as they stand: Adept wax seal (wobbly rim fill at 55 percent of ink alpha, inner ring, 5 to 7 spokes). Elementalist four-point star inside a pointy-top hex with a ring: points at fixed bearings, Fire N, Storm E, Ice S, Earth W; a point the half carries is filled in its element colour with a five-ray burst past the ring, a point it lacks is a thin ink outline; no seed, the mark is a function of the tag set. Druid ring of 7 to 9 leaves with midribs around a small ring. Necromancer oblique stone circle: 7 to 9 upright stones of varying height and lean on an elliptical ground ring, a wisp rising from the centre; outlines only (no occlusion fill, which would punch the grain). Tinker gear (8 to 12 teeth) with a hub and a dimension line with end ticks. Arcanist 3 or 4 nested arcs over seeded sectors with end nodes. Chronomancer three concentric rings each broken by one seeded gap, plus one hand. Enchanter parks a `GlyphCipherView` child (Card LOD, parchment paper colour) at `CardSigilAlpha * CardSigilCipherBoost` and calls `SetSpell`.
- `CardUi.ApplySigil(panel, half, cardId, whichHalf)` runs in `ApplyCardData` right after `ApplyPanelBorder`, creating a `Sigil` child at index 1 (after Grain, before the content control) sized `CardSigilSize` (88) and centred in the body box: x `(200 - 88) / 2`, y `CardBodyTop + (bodyHeight - 88) / 2` where the body runs from `CardBodyTop` (31) to `148 - CardTagRowHeight` (26). Card id comes from `CardInstance.BlueprintId`, falling back to the half's `SourceCardId`. The split view only; the full view keeps its art panel.
- `UITheme`: `CardSigilSize`, `CardBodyTop`, `CardTagRowHeight`, `CardSigilAlpha` (0.07), `CardSigilCipherBoost` (1.6), `CardSigilTintBoost` (1.8, raised from 1.4 for the star's colour).

Geometry of the leaf ring, gear, seal, stone circle and star was checked with PIL sketches; arcs and rings are straightforward.

Because the six school marks are now deterministic, a `SchoolSigilView` at full alpha can serve as the school emblem elsewhere (badges, class select, campus signs). When that first use appears, move the alpha out of `_Draw` into a property.

## To look at when it runs

- 7 percent will either be right or invisible on the grain; `CardSigilAlpha` is the single knob for ink, `CardSigilTintBoost` for the star's colour, `CardSigilCipherBoost` for the cipher.
- The Adept seal (the only filled disc) and the Enchanter cipher (the densest lines) under the second and third lines of text, now that the mark is centred.
- The stone circle's overlapping outlines: if it reads as tangled rather than sketched, draw the stones back to front with a `SurfaceLight` occlusion fill and accept the grain loss under each stone.
- A four-element half (Ragnarok, Primordial Surge) with all four points lit at 13 percent colour; if it competes with the text, lower `CardSigilTintBoost`.

## Next

Layer 4 (rarity as frame material), then the layer 3 prototype: an editor tool that plays each Elementalist half's VFX into a SubViewport, grabs the peak frame, and writes `Assets/UI/CardArt/<cardId>_<half>.png`.
