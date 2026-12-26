# 25 December 2026 | Woodland silhouette

Updated the default crowns from the forest canopy pass. The baker now makes a spreading tree, a tall tapered tree and a forked tree. Integral branches and trunks clear with the foliage so the open spaces between trees reveal supported crowns. Kept three batches and the existing placement. The shader uses cool shadows, muted sage, occasional russet and a slower wind with fine motion near the tips. See [Painted terrain](../docs/painted_terrain_v1.md) for authoring details.

Kept the ground, grass, camera openings, gameplay, collision and user mesh slots. No separate decorative scatter or new game objects. Branches are visual only.

## Verification

Compiled with bash tools/build-check.sh. The build log ended with exit code 0 and no errors or warnings. Ran Godot 4.8 Mono on Apple M2. The canopy test finished with zero failures on both Forward Mobile and Forward+. Added checks for height separation, ground contact at the pivot and wind height. Compared all three baked surface arrays with the tested prototypes. All matched.

Timed the first turn on the Forest map with seed 422, 25 × 25, HUD on, 2940 by 1846, Metal Mobile, scale 1, 2x MSAA and VSync off. After warmup, 180 frames averaged 22.29 ms at opening and 22.63 ms wide (44.2 fps). In a separate comparison in one battle, the previous version took 19.21 ms wide and the final crowns took 22.55 ms. The first detailed prototype took 24.81 ms. Removing inner rings on small sprays and tapered boughs brought the final version closer to the old geometry count.

Compared five staged views with the palette and shapes varied independently. Recorded and decoded the same 12 second walk with a turning camera and a target highlight. This clip uses fixed timing. Verified playback and seeking in WebKit.

Check longer battles, custom painted props and other machines. The existing Verdant Woods tactical visibility and cover warnings are outside this visual pass.

## Rulings needed

None.
