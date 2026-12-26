# 25 December 2026 | Painted terrain

## Built

Outdoor stone has cool and warm planes, broken chalk edges, small deposits of lichen and quieter relief. The stone blockers, scree and boulders use the same paint as the ground. The boulder field tapers between clusters without changing placement rolls. Its shadows use a single R8 contact mask made from the placed transforms. Indoor dressed floors keep their own tones and joints.

The forest floor has moss and ochre leaf marks. Sand has wind strokes and warm and cool grains. Sunlight on the water follows the swell in short strokes. Grass, wind, interaction, tile rules and building art are unchanged. See docs/painted_terrain_v1.md.

The mipmapped masks are checked in at Assets/Terrain/terrain_paint.res. Rebuild only when changing the shapes with Godot --headless --script tools/bake_terrain_paint.gd. The rock shader replaces the live Voronoi loops and per-patch noise scales with this lookup. Plate and chip scales now control the projections. Colours remain adjustable in the materials.

## Checks

Compiled C# with bash tools/build-check.sh. The final build.log ended in `=== exit code: 0 ===` with no errors or warnings. Ran Godot 4.8 Mono on Apple M2. Verified saved paint data and mip levels. Ran tools/verify_terrain_paint.gd on Mobile and Forward+ with zero failures, including scatter removal and rebuild, a Grand Hall floor and return to the Highland Crags. Ran tools/verify_meadow.gd with zero failures. Godot still reports the pre-existing empty canopy pool. The seeded Highland Crags recipe also warns about deployment visibility.

Compared seed 422 on the mountain, forest and Smugglers' Harbour with matching cameras. Inspected sand, reflected sunlight, snow and the Grand Hall. The 14 by 12 mountain opening without combat UI went from 38.73 ms to 18.27 ms per frame. In the full 25 by 25 first turn with five units and HUD at 2940 by 1846, the wide camera averaged 24.46 ms (40.9 fps) in the mountains and 31.28 ms (32.0 fps) on grassland. These are 180 frame means in Mobile at full 3D scale and 2x MSAA. Grassland was measured before the final mountain-only size taper. The separate meadow full zoom benchmark returned 32.4 fps.

## Remaining checks

No changes to the building or dock meshes, other props, spell rules, ice or snow shaders. The shared water shader also serves the expedition window. Check it in that window and check spell-heavy turns and extended play on other hardware. No packaged export or thermal soak was run.

## Rulings needed

None.
