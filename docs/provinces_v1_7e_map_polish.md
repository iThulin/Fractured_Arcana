# Provinces v1, section 7e: the strategic map after 7d

Status: proposed 2026-11-03, 23:30. Ruled 2026-11-04, 00:10 ("defaults": PR30 to PR35 as recommended, paper for the void, the Next line under the bar). Built and applied the same night, uncommitted; see section 4 for what changed in the building. Follows docs/provinces_v1_7d_lenses.md (built 22:50). PR30 to PR35 are recorded in the main spec's section 16.

Correction, 2026-11-04 03:45: section 1's water diagnosis (item 1) was wrong. With PR30 built the panes are unchanged; they are the sky band and the glints, the colour noise after all. See docs/provinces_v1_7f_desk_and_hud.md, section 1. The paper (PR31) is to be replaced there too.

Magos, 23:01, after building 7d, with screenshots of the four lenses on a revealed map at 3840 by 2160. The map is much improved and shows what was missing. Open points:

- the water carries a fractal-like overlay, which he takes for the noise on the water;
- the navy border around the map is not what he wants; a map that always fills the screen is tempting, but the menus might then cover too much of it;
- cities and towns now all but disappear;
- the seat names are hard to read;
- the lunation bar belongs in the top bar, in place of the Next line;
- the Next line for objectives is not loved, but it serves.

Kept as they are: the province tooltip (readable from a distance) and the placeholder trees (they stand out).

Screen sizes below are pixels at 1920 by 1080. The project stretches canvas items from that size with the aspect expanded, so his 4K screen is the same layout at twice the scale, and the UI is never narrower than 1920.

## 1. Causes, from the code and the screenshots

1. **The water.** At full resolution the sea shows straight-edged, translucent panes at several sizes, on a few diagonals, with a fine speckle at their edges in places. That is the atlas's own shadow artifact. The water layer is thousands of coplanar prisms that both cast the sun's shadow and receive it, so the sea shadows itself. The canvas layer had the same fault and lost its shadow casting for it; WorldAtlas3D's comment there calls the result "the diagonal slash artifacts". The water layer never did.
   - The noise is involved, but only through the shadow. The swell moves the water's tops in the shadow pass as well, so the patches that flip in and out of shadow follow the swell's noise (about 20 world units across, the size of the panes). The shadow's soft sampling turns their edges into the speckle.
   - It is not the colour noise. The sky band is fractal noise (fbm2), but it is soft-edged, and the glints are dabs too small to see at this zoom.
   - Confidence: high.
   - **Wrong (found 2026-11-04, from the 03:08 screenshots of the build).** With the sea's shadow casting off, the panes are unchanged. The sky band's value noise, sharpened by its smoothstep, makes the straight-edged panes, and the glint's hard-edged dabs make the speckle. See 7f, section 1.1.
2. **The navy border.** The void is the environment's background (UITheme.WorldDeep). The whole-world view (OverviewDist) fits the world to the whole viewport, ignoring both the panels and the camera's pitch.
   - At that zoom the pitch is about 61 degrees, which shortens the world's north to south depth to 88 percent on screen; the fit sizes for the full depth.
   - Result: the world draws 1480 by 910, with 220 pixels of void at each side and 85 above and below.
   - The command column (16 to 336) covers the world's westernmost 116 pixels; in all four screenshots the west seat's name runs under it. The time bar covers about 50 pixels of the world's north.
3. **Settlements.** A town is a blue block 0.65 world units wide: 4 pixels at the whole-world view, the size of the round point-of-interest pips. A city is a 1.2 block (7.5 pixels) on a slate-grey footprint. The footprint sits close in value to snow, to pale ground and to 7d's quiet Reach base, and 7d's new ink draws the eye away. Only seats carry a name.
4. **Seat names.** 88-point text with MakeLabel's outline of 10 (about 11 percent of the glyph), drawn at about a third of that size: the halo comes out a pixel or so wide. Gold on the gold of the Corruption lens or of a held province, or on snow, has nothing left to separate it. The piece names ("Castle", "Field Party") have the same thin halo.
5. **The time bar and Next.** The time bar is StrategicView's own card, under the global bar (HudManager). The global bar already shows the lunation and the day at its left, and its centre holds the Next button. Between the bar's two clusters about 950 pixels are free; the time bar's content takes about 670.

## 2. The case against, first

- **Against moving the time controls into the global bar.** The bar is the one strip every screen shares. The time controls exist only on the strategic map, so the bar gains a second layout, and the Next line (the onboarding's spine: FirstLunation and the Standing Orders chapters lead a new player by it) has to leave its spot. Why proceed anyway: on the map, passing time is the main action; the time bar today covers the world's north; and Next can stay where players already look, one row down (proposal 6). Confidence: moderate.
- **Against fitting the world inside the panels (the full-screen instinct).** A map that always fills the screen draws tiles about 30 percent larger at the widest zoom (8.1 pixels a world unit, against 6.2 today). But then about 29 percent of the world is off screen or under a panel at any moment. The fit below keeps today's size within 1 percent and shows all of it. Size comes from zooming in; the whole-world view is for seeing the whole world. Confidence: high on the arithmetic.

## 3. Proposed

1. **Water (PR30).** The atlas's water layer stops casting shadows: one property, as on the canvas layer. Land still throws its shadow on the sea, so coasts keep their depth. The swell, the sky band and the glints stay.
   - Fallbacks if any pane remains: the water ignores the sun's shadow map in the shader as the canvas does (the shader is shared with the expedition window, so this comes second); then the atlas's water with no swell.
   - A check before the build, if wanted (about a minute): run the game and open the strategic map; in the editor's Remote scene tree find WaterLayer and set its Cast Shadow to Off. The panes should go at once.
2. **The frame (PR31).**
   - **The fit.** StrategicView hands the atlas the screen its panels leave free: left 352 (the column and its margins), top 96 (the bar and the Next line below it), bottom 44 (the hint line), right 16. The whole-world view fits the world into that rectangle with the pitch counted, and the camera's centre of view moves to the middle of it, so the overview and every "centre on" land there too. Pointing and clicking stay exact. The world draws 1467 by 904, within 1 percent of today's size, and no panel covers it.
   - The two buttons at the top right (Forces, How this works) still sit over a corner of the world's north-east, sea on this map. If that bothers you, they move into the column.
   - **The void, default: paper.** A sheet of the canvas material, paper grain and all, laid just under the world and far past it. The world then sits on the sheet its unexplored ground is already painted on: under fog the map's edge dissolves into the sheet, and a revealed world reads as a painted chart.
   - **The void, alternative: sea.** A deep-water plane past the edge. It is true to the world: ContinentShaper rings every world in ocean (OceanFrameMargin 0.96 and an edge taper), so in a revealed world the sea simply continues and the frame vanishes. Under fog it is odd: an unpainted sheet floating in a painted sea.
   - Either way one edge keeps its hex teeth: the painted sea's on paper, or the unpainted sheet's in the sea.
   - Confidence: high on the fit; paper or sea is taste.
3. **Settlements (PR32).** Map marks: flat squares that keep their size on screen, drawn over the terrain and edged in ink, like the symbols on a printed map.
   - A town: a small paper square, about 6 pixels.
   - A city: a larger square filled with its blue, about 9 pixels.
   - A seat: larger again, in gold, with a double edge, about 12 pixels. The guild's seat: the same in violet.
   - Squares, so a settlement never reads as a round point-of-interest pip. They fade out as the camera comes close enough to see the pieces themselves (the opposite of the province names), and they hide in city view.
   - Confidence: high that every settlement can be found at the whole-world view on every lens; moderate on the sizes.
   - Alternatives: ink rings around the footprints (they read as one-tile provinces among the province dashes); or the blocks held to a least size on screen with an ink shell (cheaper, but small cubes and round pips still look alike).
4. **Names (PR33).** Every map label MakeLabel builds (the seat names, the guild's seat, the piece names) gets a halo of about 30 percent of its glyph size, 26 at 88 points and 10 at 34, in near-black ink at 90 percent. The colours keep their meaning: gold seat, violet guild, blue castle. The province names from 7d keep their own style.
   - Confidence: high.
   - Alternatives: dark lettering on a parchment halo like the province names (loses the colour code); a dark plate behind each name (heavier on the map).
5. **The time bar (PR34).** While the strategic map is up (world and city view), the date lines, the moon button and +1 day sit in the global bar's centre, without their card frame, and the moon button takes the height of the bar's buttons. The bar's own lunation label hides there, since the date shows beside it.
   - StrategicView keeps owning the controls, on a canvas layer just above the bar's (91: under the help layer at 95 and the pause menu at 100), so they are freed with the scene. HudManager only learns to step its centre aside and back.
   - Every other screen is unchanged.
6. **Next (PR35).** On the strategic map the Next line drops to a slim line just below the bar's centre: the time bar's old spot, at a third of its height. Same text, tooltip and click. It pulses once when its step changes and hides when there is none. It stays inside HudManager (moved from one row of its own to another), so nothing crosses between scenes.
   - The steps send the player all over: the city's buildings, the column (forces, the sortie), the bar (pass time, the quest log). The top centre is where a new player already looks, so it stays the place.
   - Alternative: the top of the command column.
   - Not the bottom line: during the onboarding it would push out the controls hint, when a new player needs both.

**Not proposed:** a map that always fills the screen (section 2); any change to the tooltip or the trees.

**Cost:** about 300 lines.

- WorldAtlas3D: the water property, the label halo, the paper sheet, the inset fit and the view centre.
- A new partial, WorldAtlas3D.Marks.cs, for the settlement marks (one more Godot .uid).
- HudManager: stepping the centre aside, and the Next line's second row.
- StrategicView and StrategicView.Dispatch: the time controls' layer, and the insets handed to the atlas.

**Gate 7e (Magos, by eye, at the whole-world view):**

- no panes on the water, revealed or not;
- the world sits clear of every panel, on paper (or sea) out to the screen's edge;
- every city and town can be found on all four lenses;
- every seat name reads over snow and over gold;
- the time controls sit in the top bar;
- the Next line is seen at once when a new step appears.

## 4. As built (2026-11-04, 00:10 to 00:45)

Decisions D273 to D283 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 14.

**Files.** Through `Claude outputs/provinces_map_7e/apply_provinces_map_7e.py`: a dry run, then the run, on the Windows checkout. All seven blobs were verified after writing, with LF endings, both CLAUDE.md greps empty, and a second run refused (tested on a copy first).

| File | Change | Blob |
|---|---|---|
| Scripts/Systems/Strategic/WorldAtlas3D.Frame.cs | new: the free screen, the fit, the view centre, the paper | f278879 |
| Scripts/Systems/Strategic/WorldAtlas3D.Marks.cs | new: the settlement marks, the names' halo | d9a5af3 |
| Scripts/Systems/Strategic/WorldAtlas3D.cs | eleven hooks: the water, the sheet, the background, OverviewDist, the pitch, the view centre, the marks, the seat names, the halo | 6429483 to 64166fb |
| Scripts/Systems/Strategic/WorldAtlas3D.Provinces.cs | the province ink's draw order | 838ff2c to f894b5f |
| Scripts/Systems/HudManager.cs | the centre claim, the Next strip, the pulse | 5748ab8 to 91d92ff |
| Scripts/Systems/Strategic/StrategicView.cs | the insets before the first framing, the tick, the release on exit | 341dfab to dec72fc |
| Scripts/Systems/Strategic/StrategicView.Dispatch.cs | the clock in the bar, the insets, the tick | a76c5ae to 2887f9e |

Beside the script: `tools/test_frame_7e.py`, a Python mirror of the fit and of the two fades.

**Changed in the building.**

- **The marks are printed on the ground, not drawn over everything.** A mark drawn without a depth test would have covered the castle standing on its own seat at the whole-world view. So each mark lies flat on its settlement's centre tile, 0.12 above the tile top, depth-tested: the pieces and any higher ground draw over it. A block standing on its mark would hide the mark's middle, so the blocks stand down while the marks show in full (zoom01 0.30 and out) and come back as the marks fade (gone at 0.20). The seat's "double edge" is gold, then ink, then a parchment rim.
- **Seat names stand above their marks.** A seat's name was centred about 8 pixels above the block, which would have covered its mark. It is now bottom-aligned at the same anchor, and the labels stacked after it on that tile (the pieces) start half a line higher to clear it.
- **Draw order.** The province ink (translucent) now draws first, then the marks, then the labels, so a dash never paints over a mark.
- **The clock's layer is rebuilt with the HUD.** The old guard (`_timeBar != null`) would have kept a freed bar if the HUD were ever rebuilt; BuildTimeBar now replaces the layer.
- **The two top-right buttons stay where they are.** At the whole-world view they sit over the world's north-east corner (about 200 by 46 pixels at 1080, sea on Magos's world).

**The numbers (the mirror).** On a 1920 by 1080 UI, the default world (158 by 96) fits at camera distance 116.4 (it was 115.3), pitch 61.5 degrees, 6.19 pixels a world unit. It draws 1466 by 904 at x 395 to 1861 and y 114 to 1018, inside the free screen (x 352 to 1904, y 96 to 1036). At 16:10, 21:9 and 4:3 it also fits inside. At the whole-world view the marks show in full and the province names are hidden. Both show between zoom01 0.30 and 0.45.

**Verification.** No compiler, as before. The structural lexer and the scope checker pass all seven files, and every new name was checked against the four partials and HudManager for collisions. The apply script checks every blob and anchor and refuses a second run.

**Risks.**

- Label3D's bottom alignment is read from Godot's source, not tested: if the seat names drop below their marks instead, the alignment is one word to change (Top).
- Camera3D's offsets move the picture, the picking rays and UnprojectPosition together (Godot's camera transform includes them). If a click lands beside its tile, that is the place to look.
- The mark shader compiles at run time; an error would show in the Output panel and the marks would not draw.
- PaperVoid is an estimate of the lit paper, used only past the far plane (a very low manual pitch). The sheet itself uses the canvas material, so it matches the unexplored ground by construction.

**To test (Magos).**

1. Build. Expect no errors; any that appear are mine.
2. Open the strategic map and leave the city (Escape) for the whole-world view. The world sits right of the column and below the bar, on paper out to the screen's edges, and nothing covers it.
3. The water: no panes, revealed or not. The coasts still take the land's shadow.
4. Every settlement shows a square on all four lenses: towns small and pale, cities blue, seats gold, the guild's seat violet. Wheel in: about eight notches from the whole-world view the blocks return and the squares start to fade; by about eleven the squares are gone. City view shows no squares.
5. Seat names have a thick dark halo, read over snow and over the Corruption lens's gold, and sit above their squares.
6. The top bar: the date, the moon button and +1 day in its centre; the bar's own lunation-and-day readout at its left is gone on this screen; the Next line hangs in a tab under the bar's centre and pulses when its step changes. Open another screen (the deck editor, say): Next and the date are back in the bar.
7. Open a building in the city (the campus overlay): the bar and the clock hide together, and come back together.
