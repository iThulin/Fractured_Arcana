# Provinces v1, section 7f: the desk, the frame, a sharp map, a lighter HUD

Status: proposed 2026-11-04, 03:45. Ruled 12:53 ("go ahead and use the defaults to build this out": PR36 to PR43 as recommended, layout B). Built and applied the same afternoon, uncommitted; see section 8 for what changed in the building. Follows docs/provinces_v1_7e_map_polish.md (built 00:45). Mockups: `mock_7f_layout_B.png` and `mock_7f_layout_A2.png` (sent in chat, 2026-11-04).

Magos, 03:08, after building 7e, with five screenshots at 3840 by 2160 (Terrain, Political, Corruption, Reach):

- keep the top bar changes and the Next tab under it;
- the map looks unfinished on the tan background; a border on the map, with a wall or a wooden desk behind it, would be better;
- the Forces and "How this works" buttons feel out of place;
- the information panel on the left takes a lot of the screen for what it shows; many games keep a persistent bar at the lower left for the unit or thing selected (not yet convinced, but cleaner than today);
- the Register's book is always in the way: its popup covers a menu or a large part of the battlefield; it should have a region of its own;
- the map text is better, but its edges look pixelated, and the transparency does not help.

Screen sizes are in design pixels at 1920 by 1080 unless stated. His screen is the same layout at twice the scale.

## 1. Two corrections first

### 1.1 The water: 7e's diagnosis was wrong

PR30 (the sea casts no shadow) is in the build and the panes are unchanged. The shadow theory was wrong; his first guess (the noise on the water) was right. PR30 stays: it is harmless and saves the shadow pass some work. The causes, from the shader (Assets/Shaders/painterly_world_prism.gdshader, water mode) and the screenshots:

- **The panes are the sky band.** `band = fbm2(xz * 0.08 + TIME * 0.15)`: two octaves of value noise on lattices turned 18 and 49 degrees, with cells of 12.5 and 4.6 world units, pushed through smoothstep(0.25, 0.75) and mixed 30 percent over the sea's colour. Value noise with a quintic fade is flat near its lattice points and steep between them. The smoothstep turns the steep parts into edges, and the two turned lattices give those edges four directions. A contrast-stretched crop of the Political screenshot shows exactly that: facets of 8 to 16 world units with straight edges in four directions, drifting slowly with TIME. Nothing else in the water has structure at that size (the swell moves the tops' vertices and never touches the normal).
- **The speckle is the glint.** `step(0.62, vnoise(xz * 3 + TIME * 0.25))` cuts value noise with cells a third of a world unit wide into hard-edged dabs: 2 pixels at the whole-world view, 4 on his screen. Measured: the speckle's grain is 4 to 6 pixels at 4K, and it lies along the bottom of the screen (a residual of 4 to 7 levels there, 1 to 2 elsewhere), where the sun's reflection can reach the camera.
- **A faint honeycomb under both:** the plus or minus 2 percent per-tile brightness wobble (Hex3DPalette.JitterAmp gives water 0.02). It works against the water mesh's own intent (its comment: the sea should read as one surface, not a grid).
- Confidence: high that the band makes the panes and the glint makes the speckle (each is the only term at its scale); moderate on why the speckle sits only at the bottom (the view vector following the screen position); moderate on how visible the honeycomb stays once the other two go.

### 1.2 The text: the halo could not fix the edges

The atlas is a SubViewport inside a SubViewportContainer with Stretch on. Under the project's canvas_items stretch the container measures 1920 by 1080 design units, so the 3D renders 1920 by 1080 pixels and the screen draws that image at twice its size. The UI renders at 3840 by 2160; the map does not.

- Measured on the screenshots: the UI text's edges ramp over 1 pixel, the map text's over 3 to 5.
- Everything in the atlas pays for it: the names, the province ink, the settlement marks, the tiles.
- Separately, the project font has no mipmaps, so a 42-point label drawn 22 design pixels tall is minified 2 to 1 without them. Godot's documentation warns about exactly this for 3D text.
- "The transparency" is the halo: near-black at 0.9 alpha, and soft and grey once stretched.
- Confidence: high.

## 2. The case against, first

- **Against "the left panel takes a lot of the screen".** At 16:9 the column costs the whole-world view nothing. The fit is bound by height there: 6.19 pixels a world unit with the column or without it. In close play the column as built covers 8.8 percent of the screen (321 by 569). Layout B's three corner blocks cover 5.2 percent, and a compacted column (A2, below) covers 3.7 percent with two forces. So the case for B is not area. It is where the area sits (corners, which are sea at the whole-world view, against the left-centre band), the convention players already read (selection at lower left, map controls at lower right), and a free corner for the Register. B does gain on narrower screens: 10 percent more map at 16:10, 17 percent at 4:3. Confidence: high on the numbers.
- **Against the desk and the frame.** A textured background competes with the map. It has to stay darker and lower in contrast than any lens, or the map loses. A frame also says "a finite board", which is honest for a world that ContinentShaper rings in ocean. It costs 4 percent of the whole-world scale (6.19 to 5.95 pixels a unit). Why proceed: the tan paper read as unfinished, and a dark desk puts the map's edge where the eye expects one. Confidence: moderate (taste; see the mockups).
- **Against a dedicated Register region.** A region kept for something that speaks now and then costs space all the time. Answer: the region is reserved, not painted. Nothing else may be placed there, but while the Register is silent it is just map (or battlefield).
- **Against moving Forces and Help into the bar.** The bar is shared by every screen, so screen buttons there mix scopes. Answer: Help goes into the bar (every screen has a "how this works", and the screen binds its own). Forces does not: the muster board belongs beside the roster it expands.

## 3. Proposed

1. **Water (PR36).** On the strategic atlas only (the material is the atlas's own; the expedition window and the rivers are untouched):
   - the sky band off at every zoom (`sky_mix` 0);
   - the glints fade by zoom: full at zoom01 0.10 and closer, gone at 0.30 (the whole-world view is about 0.80);
   - no per-tile wobble on atlas water (the depth bands stay);
   - PR30 stays.
   - Alternatives: a calm wash (the band's value noise replaced by a smooth gradient noise at about 40 units, `sky_mix` about 0.12; an art pass of its own); or the band faded at the whole-world view only.
   - Optional one-minute check before the build: in the editor's Remote scene tree, WaterLayer, then Multimesh, Mesh, Material, Shader Parameters: set `sky_mix` to 0 and `sparkle_strength` to 0. The panes and the speckle should go at once. (If the inspector will not edit the sub-resource live, skip it.)
2. **A sharp map (PR37).** The atlas renders at the window's own pixels.
   - The container keeps Stretch on but is sized to the window in pixels and scaled down by the same factor (on his screen: 3840 by 2160 at a scale of 0.5). The SubViewport follows the container, so the 3D renders 3840 by 2160, drawn one pixel to one pixel. Recomputed when the window resizes. At 1080p nothing changes.
   - Input arrives in the SubViewport's pixels, so three places that count pixels learn the factor (`RenderScale`): the drag pan, the orbit, and FlyToTile's sideways shift. Picking, hover, the ink widths, the marks and the label sizes are screen fractions or ray casts and need nothing.
   - MSAA 4x at a factor of 1, 2x at 1.5 and above, to hold back part of the cost.
   - The cost: about four times the atlas's pixel work on a 4K screen. Unknown on his GPU; measured at the gate. A constant keeps the old path one edit away.
   - Alternative: draw the map's text as 2D labels over the atlas (text only, no GPU cost, but about ten label sites and the stacking and fades rewritten), or both.
   - Confidence: high on the cause and that this sharpens text, ink and marks together; moderate on the cost.
3. **Names (PR38).** The halo becomes opaque (alpha 1.0, from 0.9). The map labels get their own copy of the font with mipmaps, so a name drawn smaller than its font size stays smooth.
   - Alternative: an MSDF copy instead (crisp at any size; Godot requires its pixel range to be at least twice the widest halo; worth it if the mipmapped names look soft).
   - Option: the seat names in Caladea Bold (the project's serif), a map-lettering convention. Default: Carlito, as now.
   - Plates behind the names stay in reserve (heavier on the map).
4. **The desk and the frame (PR39).** The paper sheet goes.
   - **The desk:** a plane under the world and far past it, dark walnut planks running east to west, unshaded, darkening toward the screen's edges, with a soft contact shadow along the frame. A procedural placeholder with a texture slot for painted art.
   - **The frame:** four wooden bars, 3 world units wide (18 pixels at the whole-world view) and 0.5 high, around the world. The inner edge sits half a unit inside the outermost tiles, so the hex teeth are covered; the outer ring is ocean on every world. A thin gold fillet runs along the inner edge. The frame takes the sun, so its west and south bars cast a shadow onto the map's margin.
   - The environment's background turns dark wood.
   - The whole-world fit counts the frame: 5.95 pixels a world unit (it was 6.19).
   - The unexplored world stays parchment inside the frame: a parchment map, framed, on a desk.
   - Alternatives: a wall (plaster or stone) instead of the desk; the frame on a plain dark ground.
5. **Layout B, the corners (PR40).** The command column retires. Default: B.
   - **Top left:** the Register's region (PR42). Nothing else goes there.
   - **Bottom left:** a row of roster chips (each force, then "Muster") over the selection panel: the picked force's name and status, its blocked reason if any, its verbs in two columns, and "Destinations". With nothing picked it shows the castle (as the Forces screen already does). 420 by 176, chips 34 high.
   - **Destinations:** a drawer opening to the right of the selection panel, bottom-aligned, up to 360 high with a scroll. It opens from its button or when march mode is armed. The rings stay on the map either way.
   - **Bottom right:** the four lenses. The lens's one-line description shows above them for a few seconds on a switch, and as their tooltip.
   - **Bottom centre:** the hint line, between the two blocks.
   - **Top right:** empty on the world map. The city's own buttons (Annex, Build, City Services) and "Word from the frontier" stay there in city view.
   - The atlas insets become left 16, top 96, right 16, bottom 44. At the whole-world view the bottom-left block covers part of the world's south-west corner, which is sea.
   - **Alternative A2, a slim column:** 272 wide; the lenses, then one card per force with the picked one opened in place (status, verbs, Destinations), then nothing. The Register's region moves to the bottom left. A smaller change to the code than B.
6. **The bar (PR41).**
   - "?" (How this works) joins the bar's right cluster, before Menu. HudManager learns screen buttons: a screen adds one with itself as owner, and it goes when the owner releases it or leaves the tree (the centre claim's rule from 7e).
   - Forces (the muster board) becomes the roster's last chip, "Muster" (in A2: a small button on the FORCES heading).
   - The column's "To the home city" retires. On the strategic map the bar's "Return to Campus" becomes the view toggle: "Home city" on the world, "World map" in a city, both through the existing OnViewTogglePressed, so the door rules are kept. On every other screen it stays "Return to Campus".
7. **The Register's region (PR42).**
   - **The book lives in the bar:** a 44-pixel slot at the bar's left end. The glyph stays the Register's own node on its own layer (130), placed over the slot: built once, never reparented, so the node lifetime rule holds. It pulses there when an explanation waits. When the bar is hidden (the prologue) the book stands at the top-left corner.
   - **Regions:** a screen claims the Register's region (owner, rectangle, grow up or down). The slip and the margin notes open only inside it. The claim goes when the owner leaves the tree. Screens that claim nothing keep today's spot (left edge, 36 percent down), so nothing changes for them.
   - **The strategic map (B):** top left under the bar, from x 16 to 436, from y 76 down, up to 520 high. (A2: bottom left, growing up from above the hint.)
   - **Combat:** above the bottom-left block (the party chips over the log ticker), growing up, 360 wide to match it: what happened below, why above. Provisional until checked against a combat screenshot from this build.
   - **Reserved, not painted** (section 2).
8. **The hint line (PR43).** 75 percent white with a 2-pixel dark outline (it was 50 percent on paper, hard to read). It stays at the bottom centre.

**Not proposed:** plates behind the map names; a map that fills the screen (7e, section 2 still holds); any change to the Next tab or the clock.

## 4. Numbers

The 7e mirror with the frame added (world 158 by 96; the frame's outer box 3 units past the hidden teeth):

| UI | Layout | Pixels a unit | World and frame on screen |
|---|---|---|---|
| 1920 by 1080 | 7e as built | 6.19 | 1466 by 904, x 395 to 1861 |
| 1920 by 1080 | column + frame | 5.95 | 1446 by 904, x 405 to 1851 |
| 1920 by 1080 | A2 + frame | 5.95 | 1446 by 904, x 381 to 1827 |
| 1920 by 1080 | B + frame | 5.95 | 1446 by 904, x 237 to 1683 |
| 1920 by 1200 | column + frame | 6.14 | 1492 by 947 |
| 1920 by 1200 | B + frame | 6.74 | 1638 by 1019 |
| 1920 by 1440 | column + frame | 6.40 | 1555 by 1017 (at the camera's farthest; 2 pixels past the free width) |
| 1920 by 1440 | B + frame | 7.47 | 1815 by 1149 |
| 2560 by 1080 | every layout + frame | 5.95 | 1446 by 904 |

In close play, the share of a 1920 by 1080 screen under the HUD's left and corner blocks: the column as built 8.8 percent; B 5.2 percent (chips 380 by 34, selection 420 by 176, lenses 384 by 52); A2 3.7 percent with two forces (it grows with forces and with Destinations open).

## 5. The mockups

Both are composites at 1920 by 1080. The map pixels are the game's own 7e render, scaled to the new fit, so the names on the map are still today's soft ones; the text fix is PR37 and PR38, not the mockup. The bar is the build's own, rearranged. The rest is drawn with UITheme's colours and the project's fonts. The cyan callouts are notes, not UI.

- `mock_7f_layout_B.png`: B, with the Register's slip open in its region and the frame and desk.
- `mock_7f_layout_A2.png`: A2 for comparison, the Register's slip at the bottom left.
- The wood is a placeholder in the mockup as it would be in the game.

## 6. Building it

Three slices, in this order:

- **7f-a, the map (PR36 to PR39), about 350 lines.** WorldAtlas3D.cs (the water's parameters and wobble, the halo, the label font, RenderScale in the pan, the orbit and FlyToTile), WorldAtlas3D.Frame.cs (the desk and the frame replace the paper sheet; the fit counts the frame), two new shaders under Assets/Shaders (the desk, the frame; two more .uid files), and StrategicView.BuildAtlas3D (the container's size and scale, and the resize hook). It answers four of the six points and depends on nothing else.
- **7f-b, the HUD (PR40, PR41, PR43), about 500 lines.** StrategicView.cs and StrategicView.Dispatch.cs (the column's cards rebuilt as the corner blocks), HudManager.cs (screen buttons, the view toggle). The largest slice.
- **7f-c, the Register (PR42), about 150 lines.** RegisterManager.cs (the slot, the regions), HudManager.cs (the slot), CombatUI.cs (its claim).

**Risks.**

- PR37's input path: SubViewportContainer turns pointer events into the SubViewport's pixels through its own transform, scale included. That is read from Godot's source, not tested. If clicks land off their tile after 7f-a, that is the first place to look.
- PR37's cost on his GPU, at 4K with 2x MSAA, is unknown until measured.
- The label font copy: a duplicated imported font with mipmaps switched on should rasterise with mipmaps; read from the documentation, not tested. MSDF is the fallback.
- The frame's shadow on the map's margin depends on the sun's shadow distance (350); at the whole-world view it should show; if it acnes, the frame's bars stop receiving shadows.
- 7f-b changes where every strategic-map control lives, and some text names today's places: the hint line ("Pick a force in FORCES"), two lines of the help card ("To the home city at the head of FORCES", "FORCES lists the castle and your parties") and one Register note in Data/Register/barks.json ("pick one in FORCES"). They get reworded in the same slice.

**Gate 7f-a (Magos, by eye, at 3840 by 2160):**

- no panes and no speckle on the sea at the whole-world view, revealed or not; glints return close in;
- the seat names as sharp as the bar's text, with a solid dark halo;
- the map in a wooden frame on a dark desk, no hex teeth anywhere, the hint line readable;
- clicks and drags land where they did; the pan keeps up with the pointer;
- the frame rate on the map, before and after (the editor's Debugger, Monitors).

## 7. Decisions wanted

| Item | Default | Alternatives |
|---|---|---|
| PR36 water | band off, glints fade by zoom, no wobble | a calm wash; the band faded at the overview only |
| PR37 sharp map | native resolution | 2D labels; both |
| PR38 names | opaque halo, mipmapped font, Carlito | MSDF; Caladea Bold for seats |
| PR39 background | walnut desk, wooden frame, gold fillet | a wall; the frame on a plain dark ground |
| PR40 layout | B, the corners | A2, the slim column |
| PR41 bar | "?" in the bar, Muster on the roster, Home city and World map toggle | Forces in the bar too |
| PR42 Register | book in the bar; regions per screen; map top left; combat above the log | none |
| PR43 hint | brighter, outlined | none |

"defaults" builds 7f-a first, then 7f-b and 7f-c together.

## 8. As built (2026-11-04, 12:53 to 13:25)

Ruled "go ahead and use the defaults to build this out". All three slices went in together. Decisions D284 to D295 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 16.

**Files.** Through `Claude outputs/provinces_desk_7f/apply_provinces_desk_7f.py`: a dry run, then the run, on the Windows checkout. All twelve blobs were verified after writing, with LF endings, both CLAUDE.md greps empty, and a second run refused (tested on a copy first). A follow-up beside it, `apply_provinces_names_7f.py`, gives the province names the same mipmapped font (the table's last row), with the same checks and the same result.

| File | Change | Blob |
|---|---|---|
| Scripts/Systems/Strategic/WorldAtlas3D.Frame.cs | replaced: the fit counts the frame; the desk and the frame replace the paper | f278879 to 53010d7 |
| Scripts/Systems/Strategic/WorldAtlas3D.Marks.cs | replaced: the halo opaque | d9a5af3 to 0f862f4 |
| Scripts/Systems/Strategic/WorldAtlas3D.Clarity.cs | new: the sea by zoom, RenderScale, the names' font | 3fbb7e9 |
| Scripts/Systems/Strategic/StrategicView.Corners.cs | new: the corners, Muster, the view toggle's state, the Register's region, the atlas at full pixels | 96a26d4 |
| Scripts/Systems/Strategic/WorldAtlas3D.cs | eleven hooks: the background, the sea, the pan, the orbit, FlyToTile, the desk, the label font, the wobble | 64166fb to afebf38 |
| Scripts/Systems/Strategic/WorldAtlas3D.Dispatch.cs | the screen pick in design pixels | 195e745 to 7076137 |
| Scripts/Systems/Strategic/StrategicView.cs | the atlas's size, the chips, the toggle gone, the help button and the region, the hint, the lens corner, the help card's text | dec72fc to 707a338 |
| Scripts/Systems/Strategic/StrategicView.Dispatch.cs | the corners, the orders' grid, Destinations folded, the insets, the tick | 2887f9e to f2bbcdb |
| Scripts/Systems/HudManager.cs | the Register's slot, screen buttons, the view toggle | 91d92ff to c03034f |
| Scripts/Systems/Register/RegisterManager.cs | the book in the slot, regions | 3216561 to f03867d |
| Scripts/UI/CombatUI.cs | the Register's region above the log | 8c0fc94 to b15d420 |
| Data/Register/barks.json | strategic.first_world's note | acc386f to f7f7767 |
| Scripts/Systems/Strategic/WorldAtlas3D.Provinces.cs | the follow-up: the province names' FontVariation takes the mipmapped font as its base | f894b5f to 5f678ce |

Beside the script: `tools/test_frame_7f.py`, a mirror of the framed fit, the corner overlaps and the glints' fade.

**Changed in the building.**

- **Destinations stays a card, folded, inside the corner.** A drawer to the right of the selection panel would have run under the hint line. The card sits first in the bottom-left stack, so it opens upward and the chips and the orders under it never move. It starts folded to its header (DESTINATIONS with its count and its + button), and the rings stay on the map.
- **Nothing selected, no selection panel.** As the Orders card did, it hides when no force is picked (a double click on the map); the proposal had it show the castle.
- **Muster stands outside the chips' flow,** at the row's end, so it stays in city view, where the chips hide: "where is everyone" has an answer in every mode.
- **The pick's radii count design pixels too.** WorldAtlas3D.Dispatch's screen pick (pieces, beacons, labels) measured in render pixels, which would have halved every pick radius on a 4K screen. Not in the proposal's list of three; found while building.
- **The campus overlay keeps its own layout.** The strategic map gives the Register's region back while the campus overlay is up (it has its own chrome) and claims it again when the overlay closes.
- **With the bar hidden, the book keeps its old spot** (left edge, 36 percent down), not the top-left corner as proposed, so a screen without the bar (the prologue) behaves exactly as it did before 7f.
- **Mipmaps, not MSDF,** for the names' font: the documented fix for 3D text drawn smaller than its size, with less to go wrong. MSDF stays the next step if the names look soft.
- **The province names take the copy too,** through the follow-up script. Their FontVariation had no base font, so it fell back to the project's font without mipmaps; found while recording the build. At 3840 by 2160 those names draw a little larger than their 24-point raster, so the gain shows at 1080p and on the fallback path more than on his screen.
- **The shaders live in WorldAtlas3D.Frame.cs** as strings, as 7e's mark shader does, so no new asset files (section 6 had planned two under Assets/Shaders).
- **Combat's block is the log ticker alone** (the party chips moved to the top centre on 2026-10-26), and the region is 420 wide, the slip's 400 with room, not 360.

**The numbers (the mirror).** On a 1920 by 1080 UI the default world (158 by 96) fits with its frame at distance 121.3, pitch 62.4 degrees, 5.94 pixels a world unit (6.19 before); the frame is 18 pixels wide. The framed world draws 1437 by 899 at x 237 to 1674 and y 114 to 1013, inside the free screen (x 16 to 1904, y 96 to 1036); it also fits at 16:10, 21:9 and 4:3. At the whole-world view the bottom-left stack covers 219 by 219 pixels of the framed world's south-west corner (the frame and sea), the lenses one pixel row of its south-east. The glints are off at that view; they show from zoom01 0.30 in, in full from 0.10.

**Verification.** No compiler, as before. The structural lexer and the scope checker pass all twelve C# files, the follow-up's included; no new member collides across the partials of WorldAtlas3D (seven files) or StrategicView (seven); no removed member is referenced anywhere in Scripts; every member the new code calls exists. The apply script checks every blob and anchor and the added text's characters, and refuses a second run.

**Risks.**

- The input path at full pixels is read from Godot's source, not tested: SubViewportContainer turns pointer events into the SubViewport's pixels through its own transform, scale included. If clicks land beside their tile, or the pan runs ahead of the pointer, that is the place to look.
- The cost of rendering the atlas at 3840 by 2160 (2x MSAA) is unknown until measured. `AtlasNativeResolution` in StrategicView.Corners.cs set to false restores 7e's render in one edit.
- The names' font is a duplicate of the imported Carlito with mipmaps switched on, read from the documentation, not tested. If it fails to load, MapLabelFont returns null and the labels keep the default font, as before.
- The desk and frame shaders compile at run time; an error would show in the Output panel.
- Combat's region is placed from CombatUI's code, without a screenshot of a fight in this build. A slip in combat may sit one frame at the wrong height the first time it shows, until its height is known.
- A second BuildHud would add its cards to the first HUD's corners, as it did to the first column: unchanged from before 7f.

**To test (Magos).**

1. Build. Expect no errors; any that appear are mine. Godot makes .uid files for WorldAtlas3D.Clarity.cs and StrategicView.Corners.cs at the next editor scan.
2. Open the strategic map and go up to the whole-world view (Escape from the city). The world lies in a dark wooden frame with a thin gold inner edge, on dark planks; no hex teeth; the sea shows no panes and no speckle, revealed or not.
3. Zoom in near a coast: the glints come back close in.
4. Names: seat names sharp-edged with a solid dark halo, on all four lenses.
5. Click a tile, a piece and a beacon; drag the map (it should stay under the pointer); middle-drag to orbit; double-click to deselect. All as before.
6. Frame rate on the map (Debugger, Monitors). If it is poor, set AtlasNativeResolution to false and compare.
7. The corners: the chips (Castle, the parties) and Muster at the lower left, the picked force's panel under them with its verbs two to a row, DESTINATIONS folded above (+ opens it); the lenses and their key at the lower right; the hint readable at the bottom centre; the top right empty on the world map.
8. The bar: the Register's book at its far left; Home city on the world map and World map in a city (greyed when the door is shut, with the door's line as its tooltip); "?" before Menu opens How this works. Muster opens the Forces screen, also from the city.
9. The Register: a new note opens top left, under the bar; click the book and the margin notes open there too. In a fight, a note opens above the log ticker. With the campus overlay up, as before.

## 9. Follow-ups, shelved (2026-11-04, 14:46)

Magos sent four screenshots of the build at 3840 by 2160 (the whole-world view unrevealed and revealed, a coast close in, the Reach lens with the Register's margin notes open) and asked what I would change. By eye they pass most of Gate 7f-a: no panes or speckle on the sea at the whole-world view, sharp names with a solid halo, the frame and the desk, the corners. Frame rate, input and a fight with a Register note open were not reported. He then chose the provinces work over more polish ("lets go ahead an continue with the provinces work then"). The list, kept for a later pass:

1. **The Register's margin notes run past their region** (a bug): 579 design pixels tall in a 520 region, because the list's minimum height alone is 520 and the header and padding come on top. Fit the list to the live region.
2. **The glints close in are hard-edged blotches:** the glint's step-cut noise, magnified. Turn them off on the atlas (SeaGlintStrength 0).
3. **Names cross the frame:** "The Boreal March Seat" sits on the top bar, "The Dustreach Seat" hangs over the left bar. Keep each name inside the frame's inner edge on screen, rotation included.
4. **Seat names are too big:** 2.8 percent of the screen's height with a halo 30 percent of the glyph; one spans a seventh of the screen's width. 2.0 percent, the pieces' size.
5. **Every capital reads "<realm> Seat":** world generation names no settlements, so the label falls back to the realm's name and "Seat". Drop "Seat".
6. **Piece names collide at the whole-world view** (Castle and Field Party, on the seat's name). Hide them there.
7. **The selection panel shows grid coordinates.** Show the province and realm, with the coordinates in the tooltip.
8. **Folded Destinations is a full-width band for one line.** Make it a chip in the row.
9. Later: **the sea still reads as tiles**, each hex its own depth shade. A smooth sea needs a depth texture sampled with filtering, a change to how the sea is built.
10. Later: **realm names at the whole-world view**, with city names closer in, once real names exist (PR1).
