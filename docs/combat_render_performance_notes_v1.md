# Combat render performance notes v1

Status: investigation of 2026-11-24, in progress. Measured by the owner on a MacBook (Apple M2, Metal, Forward+, 2940 x 1912 Retina, 60 Hz). This machine is the owner's chosen "average player" test case. Claude measured nothing itself.

## 1. Measured facts

| Test | Result |
|---|---|
| Grassland, native resolution, MSAA 3D 4x, everything on (after the wide surround) | 13 fps (77 ms) |
| Same, grass off | 21 fps |
| Same, far field off | no change |
| Scale 0.5, MSAA 4x | 24 fps |
| Scale 0.5, MSAA off | 31 fps, then 42 fps after the surround ground stopped casting shadows and surround grass was thinned |
| Scale 0.5, MSAA off, shadows off | 47 fps |
| Scale 0.5, MSAA off, grass off | about 50 to 55 fps |
| Root viewport "Disable 3D" on (scripts and UI still running) | 143 fps (7 ms) |
| Desert (no grass, few objects), native, MSAA 4x | 15 fps (72 ms) |
| Desert, same, after lean sampling in the ground shader | 22 fps, 31 fps zoomed fully in |

## 2. Conclusions

- **Scripts and UI are not the problem.** 7 ms with 3D disabled.
- **Post-processing is not the problem.** `Combat_Environment.tres` has no SSAO, SSIL, SSR, SDFGI, glow or volumetric fog.
- **The frame is bound by pixels shaded.** Cost scales almost linearly with resolution.
- **The ground shader was the largest single cost**: about 45 texture lookups per pixel on every pixel. The desert test isolated it.
- **Grass is mostly a pixel cost** (overlapping cut-out blades), not a triangle cost.
- **MSAA 4x is roughly as expensive as the ground or the grass** at native resolution.
- **Shadows cost about 3 ms** at half resolution.
- The Monitors "Total Primitives Drawn" figure did not change when grass was switched off, so it is not a reliable guide to grass load.
- The Visual Profiler shows 0.0 ms for every GPU row on this Mac, and the Profiler does not break down C# functions. Neither can locate GPU or script cost here.

## 3. Changes made on 2026-11-24

- Surround ground mesh no longer casts shadows (`HexGridManager.Surround.cs`).
- Surround grass: outer density 0.05, falloff 3.5, tufts widened to keep cover (`SurroundGrassFill`). Undone on 2026-12-25: clumps are cheap enough to grow at full density out to the edge.
- **Lean sampling** in `terrain_splat.gdshader` (`lean_sampling`, group "performance", default on): skips layers with no weight, side projections on flat ground, and the rock, cliff, grass and water treatments where absent. Mipmapped array lookups use `textureGrad` with gradients taken outside every branch. Untick it on `Assets/Materials/terrain_splat.tres` to compare.
- **Solid near grass** (`GrassSolidNearChunks`, read at map build): chunks wholly inside the full-visibility range draw with a copy of the grass shader that has `discard` compiled out (`GRASS_SOLID`). `GrassLodController` swaps materials, copies every parameter across each frame, and logs `[GrassLod] N of M`. Effect not yet measured.

The solid near grass was replaced on 2026-12-25 by the grass redesign (`grass_rendering_v2.md`): no grass pixel is discarded at any distance now, so there is no second shader.

## 4. Open

- Owner reports "some artifacting" on the desert after lean sampling. Not yet identified: confirm by unticking `lean_sampling`.
- Owner rejects lowering render scale: both trial presets (0.67 with FSR 1 and FXAA, 0.75 with MSAA 2x) "looked bad", with noisy grass. The dithered grass fade and upscalers do not mix.
- Not yet tried: MSAA 3D 2x at scale 1.0.
- Remaining suspects for the desert's 45 ms: MSAA 4x over the ground's dense small triangles, the sand block (8 lookups, 4 of them for fake relief), shadow filtering.
- The canopy shader also discards and has a 16-entry occluder loop per pixel. Not examined.
- `project.godot` gained `[shader_globals]` (`snow_cover`). The editor must reload the project or its shader previews fail to compile.

## 5. Changes made on 2026-12-25

Owner's reading before these: about 19 fps on grassland at standard range, with grass v2.

- **Grass as clumps** (`grass_clumps_v1.md`): under a third of the triangles at zoom 14.
- **Blank textures skipped.** No scene assigns any `TerrainTextures`, so every layer of the ground's texture arrays was one flat colour, looked up 2 to 8 times a pixel. `TerrainTextureLibrary` now tells the shader which layers are flat (`flat_albedo_layers`, `flat_normal_layers`) and passes their colours directly. Assigning a texture turns the lookups back on for that layer.
- **Mipmaps on the ground's noise.** Six noise samplers read the full-size texture at any distance, skipping 7 to 10 texels per pixel at standard zoom. That misses the texture cache on a GPU. They now use `filter_linear_mipmap`.

On the software renderer the ground takes about 10% less time than before with the picture unchanged. The mipmap gain only exists on a GPU, so it is not in that figure.

### To try on the MacBook

1. **Balanced preset.** It was rejected because the grass turned to noise. That came from the dithered fade, which is gone. In a side-by-side at 0.8 scale the new grass is slightly softer and has no noise. It shades 36% fewer pixels.
2. **Depth prepass off.** Project Settings, Rendering, Driver, Depth Prepass, Enable, then restart. It draws all solid geometry twice. Godot's list of graphics makers to skip it for names Apple, but the 4.8 Forward+ renderer does not read that list (it reads only `rendering/driver/depth_prepass/enable`). It may help on grassland and may hurt where a lot of cut-out foliage overlaps, so it was left alone.
