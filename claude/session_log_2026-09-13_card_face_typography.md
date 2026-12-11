# Session log 2026-09-13: card face typography pass

## Ruling

A keyword shorthand ("gist") for the split-half card text was proposed and rejected: too mechanical for the game's voice. `rules_text` stays the only authored text and stays on the style guide v1 contract. The cramping seen in the Card Library came from layout and typography, not word count: measured, 12 of 394 halves overflowed the five-line budget under the fallback font, and only 6 do under the new one.

Readability rule adopted for all later face work: colour, texture and imagery live in the chrome (frame, pip, corners, art slot), never under the rules text. The text box stays flat parchment. A per-school watermark (layer 2, below) is the one deliberate exception and is capped at about 7 percent alpha.

Element tags are load-bearing: each tag on a half is one level of attunement in that element (stated by Magos 2026-09-13). Every tag must stay visible on the face; they may change form (word chip to colour swatch) but never collapse or drop.

## Pass 1: typography (verified in-engine by Magos, screenshot 2026-09-13)

- `Assets/Fonts/Carlito-Regular.ttf`, `Carlito-Bold.ttf`, `Carlito-OFL.txt`: OFL humanist sans (Lato metrics, Calibri widths). At 13px it fits 36 chars per 185px line versus 31 for the fallback at 12px. Chosen because it was the best face reachable from the session; Source Sans 3 or Alegreya Sans remain the named alternatives and are a two-file swap.
- `Assets/UI/GameTheme.tres`: project Theme, default font Carlito, `RichTextLabel/fonts/bold_font` Carlito Bold. Wired through `project.godot` `[gui] theme/custom`. This is project-wide. To scope it to cards only, drop the project.godot line and set the theme on the CardUi root Control instead.
- `Scenes/Cards/CardUI.tscn`: rules labels top-aligned (removed `vertical_alignment = 1`), `bbcode_enabled`, 13px normal and bold sizes; name label in ink `#1A1614` (font and size revised in pass 2); rules ink `#1A1614` instead of pure black.
- `Scripts/Cards/CardTextMarkup.cs` (new): `Emphasize(rulesText)` returns BBCode. Bold on every integer except durations (`N turn(s)`), ordinals, `xN` multipliers and parenthetical stat blocks containing `HP`. Status keywords and school resources (the style guide's capitalization lists) bold in `UITheme.CardKeywordInk`. Square brackets in source are escaped.
- `Scripts/Cards/CardUi.cs`: `ApplyRulesText` shared by split halves and full view (the "two views read identically" rule holds, both go through the same pass). `MakeChip` replaces the two inline pip builders: tinted fill + 1px border on parchment, solid fill on the full view's dark art panel (`onDark`).
- `Scripts/UI/UITheme.cs`: `CardInk`, `CardInkMuted`, `CardKeywordInk`, `CardSpeedReflex`, `CardSpeedStudied`, `CardChipBolt/Burst/Arc/Ground`, `CardChipFillAlpha`, `CardNameFontSize`, `CardRulesFontSize`, `CardChipFontSize`. The inline aim-pip colours in CardUi.cs moved here.

## Pass 2: face decor, layer 1

Plan agreed: layer 1 material and school identity (this pass); layer 2 per-school procedural watermark sigils seeded by card id, modelled on `GlyphCipherView`, needs the eight motifs decided first; layer 3 spell VFX captured to a SubViewport texture as card art (prototype one school first; cache so the library does not render 394 effects on open); layer 4 rarity as frame material (four variants). Hand-illustrated art explicitly deferred.

Review of the first build (screenshot 2026-09-13): the rough-edged frame and paper grain are the keeper ("old school embossed Magic cards", meaning Alpha-era borders). Rejected: the school-tinted header band, and the mana gem as built (a 48px texture with the default TextureRect expand mode forced the pip to 48px and covered the name). Also asked for: a bolder title, and better contrast on the pale tag chips (Glyph, Construct, Ice text was unreadable as tinted text).

Second revision (approved in-engine):

- `Assets/UI/Cards/frame_top.png`, `frame_bottom.png` regenerated: a solid 3px border band with a rough inner edge (Alpha-style), rounded on the outer corners of the half, white so `Modulate` colours it. `bevel_top.png`, `bevel_bottom.png` (new): unmodulated light line on top/left and shadow line on bottom/right just inside the border, plus a fainter inner plate line, for the embossed read. `paper_grain.png` (256, tileable, alpha 0 to 26) unchanged. `mana_gem.png` unchanged (48, white faceted diamond, ink outline). All PIL-generated; generator not in the repo.
- `Assets/Fonts/Caladea-Bold.ttf` (+ OFL): Cambria-metric serif for the card name, 15px on the split halves and 16 in the full view, replacing Carlito Bold 14/15. The serif title against the sans body is the Alpha cue; rules text stays Carlito.
- `Scripts/Cards/CardUi.cs`: header band code removed. `MakeOverlay` builds every decor TextureRect with `ExpandMode = IgnoreSize` (the gem bug). Order inside each half panel: Grain (index 0), TopControl, Frame (modulated), Bevel. Chip text is now `UITheme.CardInk` always; the tint stays on the chip border and fill.
- `Scripts/UI/UITheme.cs`: bevel texture paths; header band constants removed; `CardNameFontSize` 15.

Between the halves the chrome is now 3px frame + 4px rarity divider + 3px frame. If that reads heavy, thin the frame band in the generator (the `B` constant), not the divider.

Third revision (approved in-engine): mana gem 20px to 24px (`ManaPip` and `ManaLabel` in the scene, all three pips), label 12px; split name bars 24px tall to carry it, which costs 4px of rules height and still leaves five lines at 13px. Speed became a small-caps badge (16 percent fill, 1px border, 3px radius, 10px). `CardSpeedStudied` moved from the muted brown to a slate `#4D4D75` so STUDIED stops disappearing into the body text; Reflex stays ember.

Fourth revision (approved in-engine for every school but Elementalist), for the 69 of 394 half names that truncated with the speed badge sharing the name bar:

- The speed badge left the name bar. `MakeSpeedBadge` builds it and `PopulateElementTags` appends it to the tag row after the chips, pushed to the far right by an expanding spacer on the split halves; on the full view it joins the art panel's tag row, which is now the full panel width (`ElementTagContainer` offset_left 26, right-aligned) and renders the badge solid on the dark art. The three `SpeedLabel` nodes are gone from the scene, and so are the `_topSpeedLabel` / `_botSpeedLabel` / `_fullSpeedLabel` fields, the `speed` parameter on `PopulateSplitHalf`, and `ApplySpeedLabel`.
- `FitName(label, text, maxWidth)` sets the name and steps the font size down from `CardNameFontSize` (15) to `CardNameMinFontSize` (13) until `Font.GetStringSize` fits `CardNameMaxWidth` (160, the bar less the gem). Measured against the corpus in Caladea Bold: with the full bar only "Artificer's Magnum Opus" exceeds 160 at 15px, and it fits at 14. The ellipsis stays as the floor behaviour for anything longer than that in future data.
- `UITheme`: `CardNameMinFontSize`, `CardNameMaxWidth`, `CardSpeedFontSize`; `CardSpeedEdgePad` removed.

Two-line names were considered and rejected: at 17px a second line costs a full rules line on exactly the cards (legendaries) that are already at the five-line budget.

Fifth revision (unbuilt at time of writing): Elementalist halves tagged Fire, Ice, Storm and Earth overflowed the tag row, and because the row's minimum width drove the VBox wider than the panel, the rules text on those cards was clipped at the right edge too (Primordial Surge, Terraform, Worldshaper).

- A first cut collapsed three-plus element tags into one "Elements" chip. Reverted the same session: the tags are attunement levels, one per element, so all four must show.
- What stands: every tag is its own chip. `CompactRowIfOverflowing` runs after the row is built on the split halves: it sums the chips' combined minimum sizes plus separation, and if that exceeds `CardTagRowWidth` (184) it turns every element chip (tagged with `SetMeta("element")`) into a 14px colour swatch, one per tag, with "<Element> (+1 attunement)" as its tooltip. Three- and four-element halves therefore show three or four swatches; one- and two-tag halves keep the word chips. The same guard covers a long aim label beside two element chips, and is what keeps the row from pushing the rules label wider than the panel.

## Still over the five-line budget after the pass (6 halves, all legendary)

Proposed rewrites, not applied:

- `tinker_artificer_s_magnum_opus/top`: "Deploy the Arcanomechanical Colossus within 2 (HP 40 / DMG 13 / SPD 2 / RNG 3). Each turn it builds a free Drone. On death: 6 damage to adjacent enemies."
- `necromancer_the_memorial_seat/top`: "Place the Memorial Seat on target tile (HP 30). While it stands, spirits gain +2 damage and +2 armor, and heal and release effects trigger twice. If destroyed, take 8 damage."
- `enchanter_maze_of_mirrors/top`: "Create 4 Mirror copies of yourself nearby (HP 2). Enemies target you or a copy at random. A destroyed copy triggers its tile's glyph. Lasts 3 turns."
- `arcanist_spell_prism/top`: "Create a Prism on a tile within 2 (HP 8). A spell that crosses its line of sight splits: it also resolves on the nearest enemy within 2 of the Prism."
- `arcanist_magnum_opus/top`: "Choose a card in your hand. For the rest of the fight it is Perfected: both halves cost 0, gain +3 damage and healing, and it is not discarded after use."
- `enchanter_sovereign_will/top`: still 6 lines at "Raise 3 indestructible Sovereign Pillars for the rest of the fight. Allies on them gain +2 to all stats. Adjacent enemies deal 2 less and are Hexed if they end their turn there." The Hex rider is the clause to move to a tier description if it has to fit.

## Vocabulary drift noticed while measuring (not fixed)

`necromancer_unfinished_business` uses "Immobilize" for what is Rooted; `chronomancer_delay_rune` invents "Temporal Drag: half movement" beside Slowed; Enchanter uses "Name", "Bind" and "Lay a compulsion" for what read as one mechanic.
