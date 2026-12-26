# 26 December 2026 | Canopy brushwork

Extended the previous woodland pass with painted evergreen boughs. The fir uses curved, overlapping branches around a thin core, uneven shoots at the top and four baked sprays of directional brush marks. The brush follows the branch in the wind. The shader uses the same surface colours with more distinct marks in the broadleaf clusters and streaks on the bark. The two broadleaf meshes and their leaf texture were byte identical after baking.

Kept the three batches, tree heights, scatter, camera openings, grass and ground. No new gameplay, collision, trees outside the existing layer or separate ground props. See [Painted terrain](../docs/painted_terrain_v1.md) for the brush coordinates and controls.

## Verification

Compiled with bash tools/build-check.sh. The build ended in exit code 0 with zero errors and warnings. Ran Godot 4.8 Mono on Apple M2. After fixing a type declaration in the test, both Forward Mobile and Forward+ finished the canopy checks with zero failures. Covered the spray texture binding, mipmaps, clear borders and painted centres, mesh coordinates, 18 actors, movement, recovery, camera changes, targets, focus, regeneration and indoor reset.

Timed a Forest battle with 25 × 25 tiles, seed 422, HUD visible, Metal Mobile at 2940 by 1846, 2x MSAA, scale 1 and VSync off. The first turn averaged 23.12 ms at opening and 23.40 ms wide (42.7 fps) over 180 warmed frames each. The previous wide run averaged 22.63 ms (44.2 fps). The separate fixed timing videos show a staged orbit and walk.

Compared seven matched views. Checked the slider, links and movie controls and verified playback and seeking in WebKit. Check other hardware, longer sessions, and artist supplied models as they become available. The existing Verdant Woods tactical cover and visibility warnings remain separate from this visual work.

## Rulings needed

None.
