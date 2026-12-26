# Meadow grass v1, addendum 1.1: what the grass must not hide

25 December 2026. Goes with `meadow_grass_v1.md`. Built in PR 4.

## Why

The meadow is 0.82 high and covers the ground. The grass before it was 0.3 high and full of gaps. On grass tiles the meadow hid threat, deployment tiles, targets, event warnings, the edge of the battlefield, the closed edges of a place, most element forms, the plain glyph star and the casting circle.

## One way for each kind of sign

A new sign on a tile uses one of these. Look at it on a grassy board before calling it done, because stone and forest tiles carry no grass. Then look at it on a forest map, because the trees stand over it there.

| Sign | How it shows in the grass | Where |
|---|---|---|
| A tile's mark: anything that goes through `HexTile.SetTint` | The blades on that tile take the mark's colour and glow like the ground under them | `HexGridManager.GrassMarks.cs`, `tile_marks` in `painterly_grass.gdshader` |
| An element's or a reaction's form | The grass parts around it through the movement texture, like a foot that stays | `HexGridManager.GrassTracks.cs` |
| A flat line or sign on the ground | It is drawn on top of the grass | `MeadowTopAt` and `FlatSignHeight` in `HexGridManager.GrassMarks.cs` |
| A label standing on a tile | It skips the depth test | `HexTile.cs` |
| A drawn glyph | The glyph press that was already there. Looked at in the meadow, no change needed | `GlyphGrassField.cs` |

## Details

- A mark covers exactly its own tiles, as section 4 of `readability_style_guide_v1.md` asks. `tile_marks` holds one texel for each playable tile and is never blurred. `INSTANCE_CUSTOM.a` is the number of the tile a tuft stands on, 0 outside the board.
- While no tile is marked the shader skips the lookup. With marks on, it costs one texel fetch for each blade vertex.
- `tile_mark_strength` (0.85) is how far a strong mark replaces the blade's own colour and light. A faint mark replaces about half, so the two strengths of threat stay apart. What is left of the green turns grey first, because green under a faint red looks amber, and amber means a warning.
- The clearing around a form is 1.45 hexes in radius. It reaches past the tile on purpose: from the battle camera the blades of the tile in front cover a form too.
- Frozen grass ignores the movement texture, so frost shortens its own grass instead. `snow_shorten` in the material went from 0.3 to 0.65. That leaves blades of 0.29, and the frost crystals are 0.44 high.
- The element patterns shown while Alt is held were drawn half a unit up for each level of height. A level is 0.6 and the ground has bumps, so they lay under the ground on most tiles, with the old grass as well. They now ask for the height of the ground.

## Open

- Coloured blades stand as high as any others, so from the battle camera a marked tile also colours the front of the tile behind it. Shorter blades on marked tiles would cut that down, but the grass would then jump under the cursor. Not done.
- `MovementZoneRenderer` still counts half a unit for each level in the borders and fills of the movement and threat zones. The borders draw through everything, so they show, but they sit too low on high ground. Not changed here.
- On forest maps the trees (`painted_terrain_v1.md`) open over units, highlighted tiles, zones and the tile under the cursor. They do not open over elements, reactions or the Alt patterns, so those stay hidden until the player moves, aims or points there. Not changed here. Opening the trees over them only while Alt is held would show them without leaving lasting holes in the woodland.
