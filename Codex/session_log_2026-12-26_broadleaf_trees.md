# 26 December 2026 | Broadleaf trees

Reworked both deciduous meshes in the existing [woodland canopy](../docs/painted_terrain_v1.md). The spreading tree carries low, uneven lateral limbs. The taller tree splits into two unequal leaders. Tapering curved wood and fine twigs support separated fans of leaves. Four new brush shapes share one filtered texture. Wind response increases towards the outer leaves. The opening mask clears the branches with their leaves.

Kept the original scatter, three batches, palette, ground, grass, gameplay and custom mesh slots. Verified that the evergreen mesh, pine brush texture and shared leaf marks stayed byte identical. No new obstacles, collision or scatter system. The two deciduous shapes still repeat with the existing rotation, scale and tint variation.

## Verification

Compiled using bash tools/build-check.sh with zero errors and warnings and exit code 0. Ran Godot 4.8 Mono on Apple M2. Canopy verification passed in Forward Mobile and Forward+, including both brush textures and their mipmaps, mesh coordinates, 18 actors, camera changes, hidden units, targets, focus markers, deployment and rebuilding.

In a 25 × 25 Forest battle with seed 422, HUD visible, Metal Mobile at 2940 by 1846, scale 1, 2x MSAA and VSync off, 180 warmed frames per view averaged 24.48 ms at opening and 24.74 ms wide (40.4 fps). The previous wide test was 23.40 ms (42.7 fps).

Compared nine matched views. Staged a pair in a clearing for four close views and a rising camera move, then checked the ordinary woodland layout and the canopy opening during a staged walk. Checked playback and seeking in WebKit. The video captures use fixed timing. Other hardware and longer fights still need testing. Verdant Woods retains its existing tactical cover and visibility warnings.

## Rulings needed

None.
