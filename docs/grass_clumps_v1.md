# Grass clumps and the meadow v1

25 December 2026. What grass is planted, where, and the ground under it. How it is drawn (distance versions, thinning, cost rules) is `grass_rendering_v2.md`.

## 1. Why

Magos, after playing v2: about 19 fps at standard range, the density does not work on the map, the blades blend into one large mesh, and there are no distinct chunks.

| Problem | Cause |
|---|---|
| An even carpet | Every grass tile got nearly the same number of tufts. The noise that varied it was weak and finer than a tile |
| One blended mesh | The unit was a small tuft of thin leaves. 45,243 of them touched each other, so nothing larger than a leaf had an outline |
| No light side or dark side | Every leaf was lit by its own facing, so the light changed from leaf to leaf |
| Grass and ground disagreed | The ground was mottled brown everywhere, whatever grew on it |
| Dark, neon greens and white flowers | `light()` multiplied by `ALBEDO`, and the engine multiplies again, so every colour was squared |
| Forest tiles were blank emerald slabs | No scene assigns `CanopyMeshes`, and grass was not allowed on them |

## 2. How it works

1. **The meadow** (`HexGridManager.Meadow.cs`) is one map of how thick the grass is, 0 bare to 1 lush, over the board and everything round it. `MeadowCover` is measured on the board, so it is the real share of covered ground on every seed. Blocked tiles are worn bare.
2. **Clumps** (`HexGridManager.PainterlyGrass.cs`). One instance is one whole clump, 0.36 to 1.2 across its radius, tall in the middle and short at the rim. The biggest are placed first, and a clump that would crowd one already standing is dropped. That is what leaves the gaps. Each clump is set on the slope that best fits the ground under its whole width. On ridges and cliff edges, where no slope fits, it stays small.
3. **Groups.** Inside a thick patch a second, finer pattern gathers the clumps. In a group they are large and grow into each other. In the opening beside it they are small and far apart, and the ground and the hex lines show.
4. **The ground is painted to match** (the `meadow` group in `terrain_splat.gdshader`): brushed green under thick grass, the old earth where it is bare, soft shade under every clump.
5. **Colour.** Each clump has one hue, cool to warm, that drifts slowly over the map. Thin grass is drier. Blades take most of their normal from a dome over the clump, so a clump has a light side and a dark side.
6. **Forest tiles** get dark ground and undergrowth: the same clumps, taller, darker and always thick.
7. **Flowers** come in drifts of one or two colours instead of a sprinkle (`FlowerDrifts`).

Wind and tide are read at the clump's root, so it moves as one plant. Snow, scorch, wet, wither and the glyph press are read at each blade, because a clump can stand on two tiles and those belong to one.

## 3. Settings

On the HexGridManager, read when a map is built.

| Setting | Now | What it does |
|---|---|---|
| `MeadowCover` | 0.7 | Share of the grassland that carries grass |
| `MeadowPatchSize` | 7 | Size of the thick and bare patches |
| `MeadowPatchSoftness` | 0.45 | How gradually thick turns to bare |
| `GrassGrouping` | 0.7 | 0 spreads clumps evenly, 1 makes tight groups with wide openings |
| `GrassGroupSize` | 3 | Size of a group and of the opening beside it |
| `GrassClumpGap` | 0.9 | Room between clumps. Below about 0.75 they merge into a mat again |
| `GrassClumpRadius`, `GrassClumpSmallest` | 1.2, 0.3 | The biggest clump, and the smallest as a share of it |
| `GrassBladeHeight`, `GrassBladeWidth` | 0.55, 0.08 | Broad blades read as brush strokes, thin ones as fur |
| `GrassBladeDensity` | 46 | Blades per square unit. The main cost of the grass |
| `GrassOnForest` | on | Undergrowth on forest tiles |

Three starting points: **sparse** `MeadowCover` 0.45, `GrassClumpGap` 1.1. **Default** as above. **Lush** `MeadowCover` 0.9, `GrassClumpGap` 0.75.

Colours are on `painterly_grass.tres`, live in the grass tuner. Ground colours are in the `meadow` group of the ground shader.

## 4. Your own meshes

`GrassMeshVariants` still works, but a mesh is now a whole clump, scaled to the clump's radius and held to 1.5 times `GrassBladeHeight`. With none assigned the clump is built in code (`GrassClumpMesh.cs`). `Grass Tuft`, `Grass Tuft B` and `Tall Grass` are small tufts, so the battlefield no longer uses them. The files are still in `Assets/Terrain`.

## 5. Numbers

`rolling_hills`, seed 4242, 1280 x 800. The render times come from a software renderer on a CPU, so only the ratios mean anything: grass costs about a third of what it did at zoom 14. "Everything else" fell because of the ground shader changes in `combat_render_performance_notes_v1.md`, section 5.

| | v2 | Clumps |
|---|---|---|
| Instances | 45,243 tufts | 1,887 clumps |
| Triangles the grass adds, zoom 14 | 591,000 | 173,000 |
| Triangles the grass adds, zoom 30 | 265,000 | 131,000 |
| Draw calls the grass adds, zoom 14 and 30 | 62, 117 | 129, 235 |
| Render time the grass adds, zoom 14 and 30 | 266 ms, 162 ms | 81 ms, 69 ms |
| Render time of everything else, zoom 14 and 30 | 357 ms, 322 ms | 322 ms, 294 ms |
| Time to plant a map | 0.1 s | 0.1 to 0.2 s |

Not measured: any real GPU.

## 6. Checked

Seven maps (`rolling_hills`, `lakeshore`, `verdant_woods`, `terraces`, `highland_crags`, `frost_steppe`, `village_place`) and the character staging scene draw without errors. Wind both ways, tide, snow, scorch, wet, wither and the glyph press all show, and a sigil on a grassy tile is fully visible. Drawing only the clumps the controller asks for gives the same picture as drawing every clump, at zooms 14, 30 and 40.

## 7. Rulings

Made here, each easy to reverse:

- Forest gets undergrowth. Forest is a tactical terrain and was a flat colour with nothing on it.
- The pattern ignores tile edges. Grass that follows the hexes reads as a grid. The gaps let the real hex lines show instead.

Needed from Magos:

1. Which density: sparse, default or lush.
2. Whether the bare patches stay earth, or turn to short dry turf.
3. Whether to make the same light fix in the ground, water, canopy and rock shaders. It would lift every one of those colours, so they would all need another look.
