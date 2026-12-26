# 26 December 2026 | Trunks, bark and roots

Updated the three default [woodland trees](../docs/painted_terrain_v1.md). The low broadleaf tree has six main roots, the forked tree five and the pine four. Uneven rings widen into root flares. Short side roots split from the longer ridges. Bark follows the grain into the forks and along the roots, with cool furrows, warm broken marks and olive moss at the soil. The shared ground texture places roots on the continuous surface and cools the moss under each base. That subtle wash stays on the floor during camera openings and fades with distance.

Kept the original tree placement, twig paths, foliage, wind, mask, three canopy batches and custom mesh slots. Compared all 1,747 foliage vertices against the previous bake. Positions, normals and both UV sets match. The three leaf textures were byte identical. No additional actors, scatter slots, collision, pathfinding, visibility or save changes.

## Verification

Compiled with bash tools/build-check.sh. The log ended with zero errors, zero warnings and exit code 0. Ran Godot 4.8 Mono on Apple M2. The canopy checks passed on Mobile and Forward+, including terrain alignment, bark mipmaps, root spread, actor and target openings, a clean rebuild and the indoor reset.

On a steep bank, the first height map gave a 34 cm difference between the filtered height at one tree and its scatter pivot. Increasing sample density reduced that difference to 9 cm. The test checks linear filtering between texel centres. The shared image is capped at 4 MiB and height queries are limited to the area around the scattered trees.

On the same loaded 25 × 25 Forest battle with seed 422 and the HUD visible, the M2 averaged 27.62 ms at the opening and 27.62 ms wide (36.2 fps). Switching to the previous tree meshes and shaders gave 24.81 ms wide (40.3 fps). Both wide views had 647 draws. Measured 180 warmed frames per view on Metal Mobile at 2940 by 1846, scale 1, 2x MSAA and VSync off. A separate 2940 by 1782 run gave 32.9 fps wide. These are averages for this scene. The terrain paint regression checks also passed.

Compared 11 matched views with six close views staged for inspection. Captured a camera move around the roots and a staged walk through the canopy. The clips use fixed timing. Checked the local comparison in WebKit, including playback and seeking.

Hard ground keeps the baked root shape. Inspect very steep cliffs and unusual custom scales for clipping, especially on larger maps where the height texture hits its cap. Other GPUs and long fights still need checking. Verdant Woods still logs its preexisting warnings about cover and visibility.

## Rulings needed

None.
