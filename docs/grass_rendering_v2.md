# Grass rendering v2

25 December 2026. Replaces the drawing half of the painterly grass. Tuft placement is unchanged: the same map seed puts every tuft where it was.

## 1. What was wrong

| Problem | Where | Effect |
|---|---|---|
| Every leaf in `Grass Tuft B` is modelled as two back-to-back sheets, and the shader already draws both faces | the mesh | Half of the 52 triangles per tuft were never needed |
| The same mesh was drawn at every distance. The mesh's own LODs never engaged, probably because Godot judges them by the unscaled mesh and tufts are drawn at about 0.12 scale | the engine | Triangles a few pixels across when zoomed out. The GPU shades pixels in blocks of four, so tiny triangles waste most of that work |
| Three texture reads per grass pixel. The normal map read the same texel for every blade, because all of the mesh's UVs are (0, 1) | the shader | Pixel cost with nothing to show for it |
| Fading by `discard` | the shader | The GPU could not skip hidden blades in fading chunks, the fade was noisy, and a second copy of the material had to be kept in step by copying every parameter each frame |
| Wind was added in object space, and each tuft has a random yaw | the shader | Every tuft leaned its own way, so gusts never read as wind. The glyph press and the tide had the same fault. So did the flowers |

## 2. How it works now

1. `HexGridManager.PainterlyGrass.cs` scatters tufts, groups them by 3 x 3 tiles, shuffles each group and stores each tuft's rank (0 to 1) in the shuffle.
2. `GrassMeshLod` builds three versions of the tuft: as modelled with one sheet per leaf (26 triangles), two triangles per leaf (12), one per leaf (6). The simpler ones keep each leaf's root, tip, lean and area.
3. A density curve on the material says what share of tufts stands at each distance. The shader shrinks a tuft to nothing as the density falls past its rank. Survivors widen to cover the gap.
4. `GrassLodController` works out the same curve at each chunk's nearest point, draws only that many tufts, and picks the mesh version. What it leaves out is already zero-sized, so nothing pops when the count changes.
5. The pixel shader reads no textures. Tints, haze and imbuement are worked out per tuft.

## 3. Rules to keep it fast

- No `discard` and no `ALPHA` in `painterly_grass.gdshader`.
- No texture reads in its `fragment()`.
- `grass_density()` in the shader and `Density()` in `GrassLodController` must match, and so must `RANK_BAND` and `RankBand`.

## 4. Tuning

On `painterly_grass.tres`, live in the grass tuner. Distances are for a 75 degree lens.

| Setting | Now | Lower it to |
|---|---|---|
| `thin_fraction` | 0.9 | draw fewer tufts when zoomed out. The first thing to try if zoomed-out fights are slow |
| `thin_start` | 14 | start thinning closer |
| `thin_widen` | 0.8 | keep survivors at their own width |
| `fade_start`, `fade_end` | 28, 55 | end the grass sooner |

On the HexGridManager: `GrassNearMeshDistance` (10) and `GrassMidMeshDistance` (22).

## 5. Measurements

Software renderer in a Linux container (llvmpipe, Forward+, MSAA 2x), `rolling_hills`, seed 4242, 45,243 tufts. Extra render time with the grass shown, in milliseconds. Use the ratios only: this is a CPU standing in for a GPU.

| Zoom | Before | After | Ratio |
|---|---|---|---|
| 5 | 571 (first run 1002) | 296 | about 2x |
| 14 | 1011 | 290 | about 3.5x |
| 30 | 1338 | 184 | about 7x |

Not measured: any real GPU. The case that matters is the M2 MacBook in `combat_render_performance_notes_v1.md`.

Checked in the same setup: drawing the controller's count and drawing every tuft give identical pictures at zooms 14 and 30. Glyph press, tide, frost, scorch and wither all show.

## 6. Considered and not done

- **Culling on the GPU with a compute shader.** It pays off for open worlds with millions of blades. A board has tens of thousands of tufts in about 150 chunks, and the chunk test costs almost nothing.
- **Grass as flat textured cards.** Fewer triangles, but it needs cut-out pixels, which is the cost this redesign removes.
