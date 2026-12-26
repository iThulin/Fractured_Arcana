# 25 December 2026 | Forest edges and mountain relief

Extended the painted terrain pass on combat/c3-posts at 100ff57. See [the terrain spec](../docs/painted_terrain_v1.md).

The shared ground sampler still drives placement and rendering. Smoothing the whole map in a test softened cliff edges too far. Changed only stone and forest surface noise in Battlefield and Character Staging. Stone now uses amplitude 0.21 and frequency 0.195 for longer rises. Forest uses 0.145 and 0.365 for a quieter floor beside meadow.

Rock colour follows height and slope, with shared bedding on side faces. The grass and woodland palettes meet in one blend with common marks. The dirt wash recedes on moss and painted stone. Fading fine soil and pebble detail under distant grass saved about 1 ms at full zoom on the M2. Kept the brushwork, wind and tracks. No edits to grass meshes, canopy, tile heights, rules, saves or the map generator.

## Verification

Compiled with bash tools/build-check.sh. The log ended in exit code 0 with zero errors and warnings. Ran Godot 4.8 Mono on Metal. The terrain checks passed on Mobile and Forward+. The meadow interaction and profile checks passed on Mobile. Compared the prior paint, new paint on the original surface and both changes together at the coastal forest edge and mountain (seed 422) and Verdant Woods (seed 822).

Measured seed 422 at 25 × 25 with the HUD on Apple M2, Mobile, native 3D scale, 2x MSAA, VSync off. Each average covers 180 frames after warmup. The 2940 by 1846 meadow deployment test averaged 34.5 fps at deployment, 34.3 with a moving unit and 32.8 at full zoom (30.51 ms mean, 30.67 ms p95). First turn wide views averaged 41.0 fps on Mountain and 40.0 on Forest. The 2940 by 1782 Coast averaged 31.0 wide and 29.7 at the opening camera.

The empty canopy warning remains. The Highland Crags test also reports high deployment visibility. Check the staging scene visually, additional seeds and sustained combat with spell effects. These frame times cover the measured cameras only.

## Rulings needed

None.
