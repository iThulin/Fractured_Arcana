# Ashfeld phase seven performance

2026-12-30. Compiled and ran on the primary landscape display with disposable copies of the same test save. No region rollout, save changes or new models.

## What changed

- ExpeditionManager.cs preserves the move and arrival feeds. ExpeditionWindow3D.Performance.cs times them with ASHFELD_PROFILE=1. Stage and total times in visual.log are microseconds. Bytes cover managed allocation on the calling thread. Frees count explicit retirements, excluding recursive children.
- ExpeditionWindow3D.cs and ExpeditionWindow3D.Refresh.cs compare fog, geography, weather, dressing, site, price and actor inputs. Keep unchanged layers. Recompute terrain samples around changed cells including bank, water and colour influence. Recalculate normals across the grid. Slides rebuild the continuous mesh and edge layers, moving the chamber if the radius stays constant. ASHFELD_FULL_REBUILD=1 forces layer reconstruction using the new geometry path.
- Indexed terrain and water uploads replace per-triangle calls. Terrain samples use up to eight workers on read-only field data. ExpeditionWindow3D.Atmosphere.cs batches front vertices and repositions labels independently. OverworldFactionManager.cs supplies live token IDs for reusable patrol figures. Wagon ID zero is reserved for the single caravan.
- [Model checklist](../docs/ashfeld_model_checklist_v1.md) retains 45 entries. Added review steps for movement and streaming.

## Measurements

Godot 4.8 Mono, Ryzen 9 9950X3D and RTX 4090 at 1600 by 900. Provisional target 60 fps, 16.7 ms. Staged forest from (67,47) to (77,47), three refreshes before timing. All single passes reached the same destination with 77 of 90 rations. Times in ms. Memory columns are peak samples from Godot static and video counters in MiB, excluding startup. Frame samples include first order, movement and settling.

| Profile folder | Mean move | Mean arrival | Median frame | P95 | Worst | Frames over 33 | Static | Video |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| p7baseline | 111.70 | 105.02 | 16.04 | 256.26 | 360.65 | 11/85 | 849 | 468 |
| p7finalforce | 27.27 | 26.95 | 16.02 | 76.07 | 192.18 | 10/87 | 252 | 415 |
| p7finalreuse | 12.87 | 2.27 | 16.46 | 35.08 | 160.09 | 4/79 | 140 | 371 |
| p7fogforce | 25.74 | 24.45 | 16.12 | 69.42 | 196.04 | 10/85 | 243 | 413 |
| p7fogreuse | 25.09 | 0.52 | 16.33 | 36.40 | 161.83 | 8/80 | 158 | 378 |

Optimized median move 7.21 and arrival 0.52. Worst 41.13 and 17.89. Average managed kB per move and arrival fell from 2049 and 2031 to 1335 and 179. Explicit retirements fell from 116 and 109 to 100 and zero. Five identical end feeds held 1308 nodes and 5471 objects. Hidden terrain held 1305 nodes and 5481 objects. The first order and three slides account for the four long frames. A save occurred on the first step. The 160 ms frame exceeds the 41 ms renderer call, so more profiling outside the view is needed. Reveals still reconstruct roads, water and decoration batches.

p7warm traversed the route three times. Final forward pass median 16.54, P95 18.03, worst 42.39, two frames over 33, peaks 187 and 392 MiB. Weather changed across repeated passes. All 30 arrival calls were under 1 ms. End refreshes held 1303 nodes. Longer memory soak still needed.

## Verification

- Windows build gate ended with exit code 0. One existing CS0649 warning in SceneMomentAssert.World.Never. Git whitespace and prohibited character checks clean.
- Local [comparison and five second test](../Codex%20outputs/ashfeld-review.html). Raw frames.csv, visual.log, before.png and after.png live under Codex outputs in the profile folders above. Each profile has its own crossing.gd. p7warm also has repeat0.csv and repeat1.csv.
- Separate runs can reroll fronts at the world window boundary. p7same compared a forced reframe with the incremental view in the same session after ten steps through fog. Both had 455 descendants in the 3D sample. No visible seam or missing scenery at the shore. Animated mist, water and the reframed party pose differed. Average absolute channel difference 1.48/255 at 57,600 sampled pixels.
- p7junction crossed the ford twice for 12 each and the bridge twice for 2 each. One stash resolved. p7warm showed the chamber after repeated slides. p7scale checked the narrow window (minimum 1280 by 900), 1080p, 1440p, 4K, focus, targeting, 150% UI, reduced motion, low effects and blocked movement during Look Up. All launches used screen 1 with a primary display check and the dummy audio driver.
- Two direct quits reported four leaked objects. p7leak identified two AudioStreamWAV and two AudioStreamPlaybackWAV references. p7leave verified three active voices and clean scene unload before quitting. Investigate abrupt shutdown separately. Verbose Vulkan also reports a missing Epic overlay manifest on this machine.

## Remaining release checks

Keep the existing regional art scope until Ashfeld passes. Check the five second view with an unfamiliar player, record errors and review the first three GLBs. Repeat across at least three seeds, on lower hardware and in an export. Only 4.6.2 Mono export templates were found locally for the 4.8 runtime. Recheck all interruption and hidden information cases, party swaps, combat return, Atlas, new timeline, camera angles and focus recovery with production assets. Earlier phase tests do not cover this entire matrix.

## Rulings needed

Choose a minimum target machine for performance signoff. The phase five march affordability decision remains open. No travel rules were changed.
