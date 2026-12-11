# Provinces v1, section 7d: provinces on every lens

Status: proposed 2026-11-03, 21:50; the defaults ruled at 22:29 (PR24 to PR29); built and applied to the Windows checkout by 22:50, uncommitted ("As built", at the end). This is section 7d of docs/provinces_v1.md, kept in its own doc because the main spec has outgrown a single read. The main spec's section 7d points here.

---

Magos, at 21:27, with screenshots of the Reach lens (mostly black, a faint grey near the seat) and the Political lens (pastel realms, province tones barely there): provinces can only be seen on the Political lens, and not clearly there either. How should the lenses change to show them?

**Why they do not read today.**

- **Political.** A province's tone moves its brightness by 7 to 24 percent against a neighbour's (tones 1.00, 0.90, 1.08 and 0.82), and the tile on one side of a border inside a kingdom is 30 percent darker. The ground moves brightness as much inside one province: the lens multiplies the realm's colour by the terrain's luminance, and grassland (1.10) against forest (0.78) is a 29 percent step, marsh (0.40) a 64 percent one. Every tile also wobbles by up to 5.5 percent, and the atlas adds terraces, light, and trees and peaks drawn over the tiles in their own colours. A darkened border tile looks like a forest tile. On flat hexes the darker tiles do read, as heavy bands (the mock below). In the atlas they sink into the ground, as the screenshot shows.
- **Reach.** Each province fills from the void, (0.10, 0.10, 0.13), toward its realm's stance colour by influence over 100. For a Neutral realm, 25 (where a fresh cycle starts the home kingdom) draws (0.20, 0.20, 0.24), and 40, as far as presence goes, draws (0.25, 0.26, 0.30). The whole range presence can reach is near black. Where neighbouring provinces have equal influence (0, over most of the world), nothing separates them, and the terrain is gone. The three lines that decide play (40, 50 and 60) have no step of their own; only a held province's gold edge is categorical. And one colour carries two facts: its hue is the court's stance, its brightness the influence.
- **Terrain and Corruption.** Nothing of provinces.
- **The realm ink (A7).** The strokes along realm borders are 0.06 world units wide. On the default world (158 by 96 tiles) the whole-world view frames about 173 units of height, so a 1080-pixel view draws 6.25 px per unit and the ink is 0.37 px wide: a faint hairline under the atlas's 4x MSAA, or nothing. It reaches 1 px at about camera distance 43 and 7 px at the closest zoom. So lines on this map need a least width on screen, as the labels keep a constant size (UpdateLabelScales).

**The case against, first.**

The strongest argument against putting provinces on every lens is what it costs the map's look. The A-series art passes made the atlas read as a painting: raw canvas where nothing is known, a wet edge at the frontier, ink only where realms meet. This proposal draws about sixty provinces' borders on every lens, thickens the realm ink at the whole-world view, and adds about sixty names when zoomed in. That moves the atlas toward a board-game map, and it lays lines over the Terrain and Corruption lenses, where the player is reading something else. It also makes the partition loud before PV1's gate has passed, so a ragged border becomes one of the most visible things on the map. A weaker argument: PV3 (fronts) and PV4 (the castle's routes) will add overlays of their own, so lens work now may be redone.

Why proceed anyway. Since PV2a the province is the unit of the strategic loop: influence, holds and the PV2 gate's choice of which province to work all live there, so a province border is now what a realm border was, something the player needs on any lens. The tile tint has failed by Magos's own report, and only lines drawn over the scene survive the ground, the light and the props. PV1's gate cannot be judged without the borders in view, and PV3's gate ("a line moving across named provinces") needs exactly the ink, the names and the rim. Only the Reach bands could move with PV2b, and they read ProvinceInfluence's constants, so a retune moves them too. The look is kept by hierarchy: realm ink heavy and solid, province ink lighter and dashed, names only when zoomed in, and nothing added to the Terrain and Corruption lenses but the ink. Confidence that lines are needed: high. Confidence in the widths, opacities and zoom thresholds: low until they are seen in the atlas.

**Proposed.**

1. **Province ink on every lens (PR24).**
   - A second ink layer, built where A7 builds the realm ink (RebuildEdges): one stroke per hex edge between two land tiles of the same kingdom in different provinces. A tile outside every province counts as a different province. Realm edges keep A7's ink, so no edge is drawn twice. Both tiles must be painted (Charted or Explored), or the debug reveal on, as for A7.
   - Dashed by its geometry: each stroke covers 0.6 of its hex edge, centred, so the gaps fall at the hex corners and the zigzag reads as dashes. The realm ink keeps its full-length strokes.
   - A least width on screen for both inks: 3 px for the realm ink and 2 px for the province ink, and never thinner than the painted 0.06 units when zoomed close. One small ink shader widens each stroke along its own width axis by a uniform, and PlaceCamera sets the uniform where it rescales the labels. The province ink draws at 80 percent opacity.
   - Hidden in city view, as A7's is.
   - Depth-tested like A7, so a peak can hide a stretch of border. If trees hide too much, the fallback is one flag on the ink material that draws it over the props.
   - On four stand-in worlds: about 1,400 to 1,800 province strokes and 400 to 650 realm strokes, one MultiMesh each.
2. **The Political lens loses its darker border tile (PR25).** The ink replaces it. The four tones stay: they cost nothing, and they still tell neighbours apart where trees cover the ink.
3. **Province names when zoomed in (PR26).**
   - One name per province, at its most interior painted tile: the tile farthest from the province's edge in hex steps, ties going to the tile nearest the province's centroid as drawn, then to the lower index. Settlement tiles are skipped when the province has others, so a name never sits on a seat's label.
   - Spaced capitals in dark ink on a parchment outline, about 14 px on a 1080-pixel view (a screen fraction of 0.013). That is smaller than the seat labels, so a region's name reads apart from a place's. Label3D's Uppercase and OutlineModulate, and a FontVariation for the letter spacing.
   - They fade in as the camera comes down. At the whole-world view they are gone and the seat labels stay the only text (RebuildMarkers already stopped labelling every town, because those labels buried the map). They start to show below zoom01 0.45 (camera distance 71) and are whole from 0.34 (distance 55), about twice as close as the whole-world view. The existing UpdateLabelScales keeps their size.
   - Rebuilt with the markers, so a province gains its name as it is painted.
   - The placeholder names repeat. One neighbourhood of the mock reads West Downs, Far West Downs, Outer West Downs and Northwest Downs, and two realms there each have a Southeast Downs. On the map that will grate, so PR1 (real names) should come before PV3 at the latest.
4. **The Reach lens in bands over a quiet map (PR27).** The base is the Political colour quieted: its saturation cut to a quarter, then moved 28 percent of the way to the canvas colour. Untouched land reads as known ground, the terrain's light and dark stay, and the ink shows realms and provinces. The guild's influence is a wash of its blue (UITheme.ArcaneBlue, the readout's bar), in steps keyed to the rules rather than a ramp:

| Band | When | Drawn |
|---|---|---|
| Untouched | not held, influence 0 | the base |
| Growing | not held, 1 to 39 | a light wash, 26 percent at 1 rising to 46 at 39 |
| Ready | not held, 40 or more: as far as presence goes, so only deeds take it further | a strong wash, 62 percent |
| Held, slipping | held, below 60 | the strong wash, its edge tiles gold |
| Held | held, 60 or more | gold, 62 percent |

- One function decides the band, ProvinceInfluence.BandOf, from Held, PassiveCap and HoldLine. The lens, the numbers on the map, the readout and the key all use it, so they cannot drift apart, and a retune in PV2b moves them together.
- The court's stance leaves this lens. The readout gains its line: "Stance of <realm> toward the guild: Friendly."
- The key becomes: "Reach: blue is the guild's influence, stepping up at 40, as far as presence goes. Gold is held. A gold edge on blue is held but below 60, and lost below 50. Point at a province for its numbers."

5. **Numbers with the names on the Reach lens (PR28, in place of PR23).** On the Reach lens each name carries the province's influence beneath it: light for a province not held, gold for a held one, grey at 0. They come and go with the names, so the whole-world view stays clear (PR23's objection), and a gamepad player reads the numbers by zooming in.
6. **A rim on the readout's province (PR29).** While the readout shows a province, its whole outline, coast and map edge included, draws as a light rim (UITheme.TextPrimary), 3 px on screen, over any lens. Pointing at a province shows where it ends. It is rebuilt only when the pointed province changes: about 100 strokes, at most about 300 on the stand-in worlds.
7. **A key per lens.** The Reach key becomes a key for each lens. Political: "Political: heavy ink is a realm's border, light dashes a province's. Point at a province for its numbers." Terrain and Corruption: none.

**Not proposed.** A fifth lens: the command column holds four, and the point is provinces on every lens. A hue per province: it breaks the realm read, and there are no sixty hues to tell apart. Province fills on the Terrain and Corruption lenses: they would fight the data those lenses carry. The 2D standalone map.

**Tuning (proposed).**

| Constant | Value | Meaning |
|---|---|---|
| RealmInkPx | 3 | The realm ink's least width on screen |
| ProvinceInkPx | 2 | The province ink's least width on screen |
| ProvinceInkDash | 0.6 | A province stroke's share of its hex edge |
| ProvinceInkAlpha | 0.8 | The province ink's opacity |
| NameFadeFrom, NameFullAt | 0.45, 0.34 | zoom01 where names start to show, and where they are whole |
| NameScreenFrac | 0.013 | A name's height as a share of the view's |
| ReachBaseSaturation, ReachBaseToCanvas | 0.25, 0.28 | The quiet base |
| ReachGrowFrom, ReachGrowTo, ReachStrong | 0.26, 0.46, 0.62 | The blue wash's strengths |
| ReachGold, ReachEdgeGold | 0.62, 0.80 | A held province's gold, and a slipping one's gold edge |
| RimPx | 3 | The rim's width on screen |

**The mock.** A flat render of a stand-in world (seed 23, 62 provinces, built by the PV1 port) through today's colour formulas and these: KingdomPalette, the terrain luminance table, the tones, the jitter hash, the canvas colour, ArcaneBlue and Gold. Today's Political and Reach lenses against the proposal at about the whole-world view, then the proposal zoomed in with names and numbers. It has no prism heights, light, trees or peaks, so today's Political lens reads better there than in the atlas. Shared in the session's chat as lens_mock_7d.png; its generator goes into the slice's bundle when 7d is built.

**Cost.** One new partial, WorldAtlas3D.Provinces.cs: the province ink, the ink shader and its widths, the names and their fade, the rim. About 250 lines. Hooks in WorldAtlas3D.cs: the realm ink takes the ink material; the city-view toggles hide the new layers; PlaceCamera sets the widths and the fade; RebuildMarkers adds the names; ProvinceShade loses the darker tile; ProvinceReach is rewritten, and LensBaseColor's Reach case follows it. ProvinceInfluence.cs gains BandOf. StrategicView.ProvinceHover.cs gains the key per lens, the stance line and the rim hook. ProvinceSaveAssert.cs gains the band boundaries and the label tile on the scratch world. About 450 lines in all, one slice, through an apply script with blob checks as before.

**Gate 7d (Magos, by eye, on the strategic map):** at the whole-world view, on every lens, a realm's provinces can be told apart and their borders followed by eye; zoomed in to about a kingdom's width, every painted province is named and no two names collide; on the Reach lens a fresh cycle shows the home kingdom in a light wash on a quiet map, Owe +3 Lunations steps the castle's province up to the strong wash at 40, and Province Deed +20 turns it gold; pointing at a province rims it. If the ink reads as clutter on the Terrain or Corruption lens, lighten the province ink there before changing anything else.

---

## As built (2026-11-03, 22:29 to 22:50)

Magos at 22:29: "lets go with the defaults for now and then tweak from there." So PR24 to PR29 are ruled as recommended, built as one slice. Decisions D261 to D272 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 12.

**Files.** All through `Claude outputs/provinces_lens_7d/apply_provinces_lens_7d.py`, a dry run and then the run, on the checkout at the readout's blobs. Every result was verified against the blob it was validated at.

| File | Change | Blob |
|---|---|---|
| Scripts/Systems/Strategic/WorldAtlas3D.Provinces.cs | new: the province ink, the inks' least widths, the names and numbers, the rim, the label tile | 838ff2c |
| Scripts/Systems/Strategic/WorldAtlas3D.cs | hooks (RebuildEdges, city view, PlaceCamera, RebuildMarkers, RecolorTiles); ProvinceShade without the darker tile; ProvinceReach and ReachLensColor rewritten; its StanceColor removed | 6da524d to 6429483 |
| Scripts/Systems/Strategic/StrategicView.ProvinceHover.cs | the rim hook, the stance line, the key per lens | 7106b00 to 0d88ebd |
| Scripts/Systems/Strategic/StrategicView.cs | BuildReachKey and UpdateReachKey become BuildLensKey and UpdateLensKey | db22b78 to 341dfab |
| Scripts/Systems/Strategic/ProvinceInfluence.cs | Band and BandOf | f0c5a8f to d8a6941 |
| Scripts/Systems/Verification/ProvinceSaveAssert.cs | AssertBands, AssertLabelTiles, AssertLensScales | a44eca9 to dc55e3c |

**Differences from the proposal.**

- The least widths are shares of the view's height, the labels' own measure (3/1080, 2/1080 and 3/1080), so they hold at any resolution: 3 px and 2 px on a 1080-pixel view, more on a larger one.
- The ink is unshaded, so A7's realm ink no longer darkens and lightens with the sun.
- The rim and the label tiles follow painted ground only, so neither outlines nor hints at unexplored land.
- The label tiles are worked out once per rebuild of the world and reused by every later RebuildMarkers (pieces, warfronts, refreshes).

**Verified without a compiler.**

- A line-for-line Python mirror of the label tile (`tools/test_label_tiles.py`) on the assert's scratch world (all painted, then only x < 18) and on four stand-in worlds (all painted, then a painted patch): 351 labels; every depth from the walk equals one less than the hex distance to the nearest place outside the region, found by searching rings outward; every label is as deep as any candidate; no failure.
- The structural lexer and the scope checker pass all six files. No member collides across the WorldAtlas3D or StrategicView partials, and every member the new code reads exists.
- The added text is ASCII apart from box drawing, and both CLAUDE.md greps are empty. A second run of the script refuses.

**Risks.** FontVariation.SpacingGlyph is the one API not used elsewhere in the codebase; if the build rejects it, `SetSpacing(TextServer.SpacingType.Glyph, NameGlyphSpacing)` does the same. The ink shader compiles at run time, so a mistake there shows in the Output panel, not the build. The widths, opacities and zoom thresholds are first guesses; they are the constants at the top of WorldAtlas3D.Provinces.cs.

**To test (Magos).**

1. Build. Any error is mine: paste it.
2. Assert Round-Trips: under PROVINCES expect `Bands: PASS`, `Label tiles (12 provinces): PASS` and `Lens scales: PASS`, with the earlier lines.
3. The strategic map at the whole-world view, on each of the four lenses: realm borders solid and dark, province borders light dashes. No province names yet.
4. Zoom in to about twice as close: the names fade in, in spaced capitals, and keep their size as you zoom further.
5. Reach: a quiet map, the home kingdom in a light blue wash on a fresh cycle, the numbers under the names when zoomed in. Owe +3 Lunations: the castle's province steps up to the strong wash at 40. Province Deed +20: it turns gold.
6. Point at a province: a light rim around it, and the readout's new stance line under the realm line.
7. Political shows its key line; Terrain and Corruption show none. City view shows no province ink, names or rim.
