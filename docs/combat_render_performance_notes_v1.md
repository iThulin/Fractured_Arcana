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
- Surround grass: outer density 0.05, falloff 3.5, tufts widened to keep cover (`SurroundGrassFill`).
- **Lean sampling** in `terrain_splat.gdshader` (`lean_sampling`, group "performance", default on): skips layers with no weight, side projections on flat ground, and the rock, cliff, grass and water treatments where absent. Mipmapped array lookups use `textureGrad` with gradients taken outside every branch. Untick it on `Assets/Materials/terrain_splat.tres` to compare.
- **Solid near grass** (`GrassSolidNearChunks`, read at map build): chunks wholly inside the full-visibility range draw with a copy of the grass shader that has `discard` compiled out (`GRASS_SOLID`). `GrassLodController` swaps materials, copies every parameter across each frame, and logs `[GrassLod] N of M`. Effect not yet measured.

## 4. Open

- Owner reports "some artifacting" on the desert after lean sampling. Not yet identified: confirm by unticking `lean_sampling`.
- Owner rejects lowering render scale: both trial presets (0.67 with FSR 1 and FXAA, 0.75 with MSAA 2x) "looked bad", with noisy grass. The dithered grass fade and upscalers do not mix.
- Not yet tried: MSAA 3D 2x at scale 1.0.
- Remaining suspects for the desert's 45 ms: MSAA 4x over the ground's dense small triangles, the sand block (8 lookups, 4 of them for fake relief), shadow filtering.
- The canopy shader also discards and has a 16-entry occluder loop per pixel. Not examined.
- `project.godot` gained `[shader_globals]` (`snow_cover`). The editor must reload the project or its shader previews fail to compile.

## 5. Changes made on 2026-12-25

- **Blank textures skipped.** No scene assigns any `TerrainTextures`, so every layer of the ground's texture arrays is one flat colour, and the shader looked it up 2 to 8 times a pixel on flat ground, more on slopes. `TerrainTextureLibrary` now tells the shader which layers are flat (`flat_albedo_layers`, `flat_normal_layers`) and passes their colours directly. Assigning a texture turns the lookups back on for that layer. Same picture on five maps. On the software renderer, with the grass hidden, a frame takes about 14% less time. Checked again on 26 December on the painted terrain (`painted_terrain_v1.md`): same picture on nine maps (at most 7 of 255 off, on a few pixels), and about 15% less time with the grass, flowers and trees hidden. Not yet timed on a GPU.
- The solid near grass of section 3 is gone. The meadow (`meadow_grass_v1.md`) draws with one opaque shader at every distance.
- **Left out: mipmaps on the ground's noise.** The noise textures are read at full size at any distance, which wastes texture cache. Mipmaps would help, but nearly all of those lookups sit inside branches, where a GPU cannot choose the mip level by itself. They need explicit gradients first, like the terrain layers have.
