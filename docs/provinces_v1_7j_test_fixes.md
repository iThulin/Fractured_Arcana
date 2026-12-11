# Provinces 7j: fixes from the first play of the build-out

Written and built 2026-11-07, for Magos. Applied through `Claude outputs/provinces_7j/apply_provinces_7j.py` (dry run, run, a second run refused; both em dash greps empty). Not compiled yet: the first proof is the next Godot build.

## 0. Asked

Magos, 2026-11-07 13:52, with six screenshots, after the build of PV3b to PV8a-1 compiled and Assert Round-Trips passed (the provinces block ended "RESULT: ALL PASSED"):

> Theer is something clipping with all of the capitla cities. The main hub also has the information stacked in ne area making the text hard to read. AS you zoom in the tags appear to stack vertically, which helps, but the actual land tiles are hard to distinguish. The district tiles only draw on the top of a given tile, so there are situations where the line is non continuous. There is also alot of clipping on the bottom side of the screen as you continue to zoom in. The roads are not working well with the overall map as they are just straight lines that clip into the overall hex grid and appear non continuous. Rivers feel small on the map now that we have the permanent borders for districts. The castle march popup style does not match the existing design and it does not follow the camera position so it can appear offset from teh main view. Revaling the strategic map does not mean the castle can march into unknown territory and you get a pop up instead. I dont know how to access the font. I have not yet began testing the army mechanics

## 1. The case against, first

Most of this is the 3D atlas's look from slices 7d to 7h, not the provinces systems the gates test, and every look fix needs eyes Claude does not have. Each fix below is built to its best reading of the screenshots, with its numbers in one place to tune, and some will want a second pass. The army, the Keeper and the annexation are still untested, and this slice does not touch them; the test plan's sections 5 to 7 stand as written.

## 2. What was wrong, and the fix

| # | Report | Cause found in the code | Fix | Confidence |
|---|---|---|---|---|
| 1 | Something clipping at every capital; the hub's text hard to read | Every seat's name was garbled ("The Cagwerk Reach", the guild's seat unreadable), and only the seats' names: they are drawn at font size 64 and shown near 45 pixels, sampled with mipmaps from the font copy 7f made (PR38). The smaller mips blend the glyphs packed beside each letter in the font atlas into it. The province names, drawn at 24 and shown larger, never touch the small mips and were clean. | Every map name is rasterized at the size it shows at (its share of the screen times the viewport's height, 8 to 200 pixels, its halo kept at the same share of the glyph) and sampled linear, without mipmaps. The size changes only when the window's height does. | Moderate: the mechanism is read from the pixels, not proven in the engine. The fix also rebuilds every name's glyphs, which would clear a stale-atlas cause as well. |
| 2 | Trees and spires at the capitals | Snow spires, peaks and trees stood on a city's grey footprint, among its district marks. | A city's footprint, and the guild's own city, wears no props. | High that they are gone; moderate that they were the clipping meant. |
| 3 | Land tiles hard to tell apart close in | Neighbouring tiles of one colour and one height meet at a 4 percent taper, which the banded light barely shows. | Faint seams on each edge between two painted land tiles of one height where no border is inked and neither lies in a city: the border ink at 24 percent, at least 1 pixel wide, shown from zoom01 0.30 (camera distance about 49) and whole from 0.18 (about 32). | Moderate: the strength is a guess. |
| 4 | Province lines break at height steps | Each stroke lies on the higher of its two tiles, so two strokes meeting at a corner at different heights met nowhere. | At each corner where strokes of the realm ink or the province rim meet at different heights, an upright post (two crossed strokes, so it reads from any side) joins them. The dashed province ink keeps its gaps at the corners, by design. | High for the geometry (checked in Python: every inner corner is shared by its three edges); moderate for the look. |
| 5 | Clipping at the foot of the screen close in | The orthographic camera stood its zoom distance from its target, 6 at the closest, so its near plane cut the tiles nearest it. | It stands at least 30 back. An orthographic view is the same from any distance along its line of sight, so nothing else changes; the zoom is still the ortho size. | High. |
| 6 | Roads as straight lines clipping into the hexes | Each half of a road sloped from its tile's centre to the average of the two heights at the edge, so the taller tile's half ran inside its own prism and vanished. | Each half keeps to its own tile's top out to the edge, and the higher tile drops a riser (an upright post as wide and deep as the road) to its neighbour's top. Roads still run centre to edge in straight strokes. | Moderate. |
| 7 | Rivers small beside the borders | Ribbon width 0.36. | 0.5. Their handling of steps (the average height) is unchanged. | Moderate: the width is a guess. |
| 8 | The march popup: the wrong style, and offset | Arming March opened the game theme's grey dialog, its text on one line wider than the screen, so the dialog ran off it. | Arming March, or a party's move, opens nothing: the rules go to the hint line at the foot of the screen while the mode is armed. Every notice wraps at 460 pixels. Every dialog the strategic screen opens is recoloured to the HUD's slate and violet with a gold title and the HUD's buttons (the theme's own boxes recoloured, so margins hold). | Moderate for the dialogs' look (the project theme's boxes are recoloured only where they are flat boxes); high for the rest. |
| 9 | Reveal Strategic Map, and the castle still refused unseen ground | The reveal draws unseen ground; the march still asked whether it was charted. | With the debug reveal on, the castle may march onto unseen ground. Without it, the refusal now says how the map grows: march to the edge of the charted map, and the lens charts that province and the ones beside it. | High. |
| 10 | Could not find the font | The Maneuvers and Army buttons stood top right, apart from the castle's other orders, and Maneuvers was greyed out while no spell is known (a new guild knows none). | Both sit in the castle's orders card under Sortie and March castle. Maneuvers stays live with nothing learned ("Maneuvers (none known)"), and pressing it says the spells are learned on expeditions (lore places, deals closed on cordial terms, the fallen, scrolls), with the lever named in a debug build. | High. |

## 3. Not fixed

- **Every realm's capital province is named "Crownland".** The screenshots show The Free Charter's and The Cinderbound Pact's, so "The castle: Crownland, Ashfeld Crossing" does not say which. This is the carried realm-naming item and wants a ruling; the default would put the realm's short name in front (for example, "Cinderbound Crownland").
- **The one error in the Output**, there before Assert Round-Trips was pressed: its text is needed.
- **River ribbons at height steps** still slope to the average height.
- **The cycle save is 8.5 MB** ("cycle 8491335 chars" in the log), written whole on every save. Not asked about; noted in case saves hitch.

## 4. As built

| File | Blobs | What changed |
|---|---|---|
| Scripts/Systems/Strategic/WorldAtlas3D.Legibility.cs | new, 91ba9b0 | Names at their shown size, corner posts, seams, a city's ground, road risers, the camera's stand-off |
| Scripts/Systems/Strategic/StrategicView.Notices.cs | new, 78868ed | Dialogs in the HUD's colours, the hint lines while a move is armed |
| WorldAtlas3D.cs | 6bd5f82, 0fb5227 | Names unmipmapped and resized; the camera stands back; roads step with risers; rivers 0.5; the realm ink's corner posts; seams built; no props on a city |
| WorldAtlas3D.Names.cs | ecf16d6, 850d2b9 | A framed name's measured size keyed on its font size |
| WorldAtlas3D.Provinces.cs | 24e5f6a, 13bd27c | The rim's corner posts; the seams follow the zoom and hide in city view |
| StrategicView.cs | 9980be6, f717404 | The dialog hook; notices wrap; arming a move refreshes the hint line instead of opening a notice |
| StrategicView.Bastion.cs | a880687, e8fa9be | Maneuvers live with nothing learned, and its notice says where spells come from |
| StrategicView.Dispatch.cs | afa9a7b, d85ae7e | Maneuvers and Army join the castle's orders |
| CastleMarch.cs | e6c3f32, dcfe673 | Unseen ground under the debug reveal; the refusal's words |

Checks without a compiler: the structural lexer and the scope checker pass all nine files; every new name was checked against the whole Scripts tree (no collision); the corner keys were checked in Python on the hex layout (each inner corner shared by the three edges that meet there, every corner a hex radius from both centres).

## 5. Gate 7j (run before the test plan's section 3)

1. Build. Every capital's name and the guild's seat read cleanly at every zoom, and after the window is resized.
2. Come close: no tiles cut at the foot of the screen; seams show between same-coloured tiles and fade as the camera pulls back; the black realm borders and the white rim of the province under the pointer run unbroken over steps.
3. Roads lie on the tiles and step at cliffs; no stroke runs inside a hex. Rivers read wider. The capitals' grey footprints carry no trees or spires.
4. Select the castle: Sortie, March castle, Maneuvers and Army in its card. Press March castle: no popup, and the hint line gives the rules. A refused march's notice is slate and violet and wraps.
5. Reveal Strategic Map on: the castle marches onto unseen ground. Off: the refusal names the edge of the charted map.

By eye: the seams' strength and the rivers' width are guesses; say stronger, weaker, wider or narrower.

## 6. Where to tune

- WorldAtlas3D.Legibility.cs: SeamAlpha 0.24, SeamFadeFrom 0.30, SeamFullAt 0.18, SeamWidth 0.02, OrthoStandOff 30, RoadRiserDepth 0.14, ShownFontMin 8 and ShownFontMax 200.
- WorldAtlas3D.cs: the river ribbon's width, 0.5, in RebuildEdges.
- StrategicView.Notices.cs: NoticeTextWidth 460; the hint lines' words.
