# Expedition frame times and arrival saves

2027-01-01. Follows [regional rollout](session_log_2027-01-01_ashfeld_regions.md). See [save and session](../docs/save_and_session_v1.md).

## Built and run

The input idle timer and expedition idle timer now use the same field save path. SaveManager still captures gameplay, progression and the canonical JSON on the game thread. Two reusable buffers hold a stable pair while a single worker stages and deserializes the files. The main thread checks the slot, active save, serial and scene moment before the ordinary moon backup and pair swaps. An intervening direct save wins. A later dirty mark remains outstanding. The field drains its pending write on exit. No schema, travel price or model changes.

The existing scene setup collection now finishes before travel. This trades some time entering a field for more consistent travel. Weather geometry uses a six element stack buffer for neighbours. During a staged slide the renderer rebuilds the atmosphere with water, which had the most time to spare. This moves weather visuals two render passes later. Weather rules still update immediately. An incoming refresh drains the pending passes.

Built with tools/build-check.cmd and read build.log through exit code 0. One existing CS0649 in SceneMomentAssert.World.Never. Ran Godot 4.8 Mono debug on Ryzen 9 9950X3D with RTX 4090, 1920 by 1080, primary landscape screen 1. Each profile used a private save folder and dummy audio. Local traces and replay scripts are under the ignored Codex outputs folder.

## Ashfeld baseline

The previous run sampled about 105 ms near the post-arrival save on seeds 9 and 104729. The 20261 route had a 43.23 ms movement frame. The first pass here (idle-a-0 through idle-a-2) isolated the save and allocation changes. All three matched full rebuilds and reloaded the same coordinates and fuel.

| Seed | Peak through arrival, ms | Next 78 frames peak, ms | Tile | Fuel |
| --- | ---: | ---: | --- | ---: |
| 9 | 31.28 | 22.16 | 73,55 | 131 |
| 20261 | 30.88 | 22.16 | 61,54 | 130 |
| 104729 | 25.20 | 21.33 | 56,19 | 98 |

## Controlled regional comparison

The first comparison (idle-matrix-a and b) still showed 38.33 ms on the first Hollow Mire order and 34.18 ms in Tidewrack Coast. The second comparison (idle-matrix-c and d) includes the weather scheduling change. Each test uses the same generated seed 20261 route, substitutes the art template and records intervals from the order through the first goal frame and 78 additional frames. Each run includes the 500 ms idle delay.

All 15 templates rendered the correct regional batch. Every incremental geometry comparison matched the full rebuild. All 15 captured on-disk pairs had serial 6 and the party at 61,54 with 130 fuel before the subsequent refreshes. Across 1,273 movement intervals the 95th percentile was 19.28 ms. Across 1,170 post-arrival intervals it was 19.46 ms. No measured interval exceeded 33.33 ms. These are Godot process-frame intervals, not display presentation timings.

| Template | Movement peak, ms | Post-arrival peak, ms |
| --- | ---: | ---: |
| ashfeld_crossing | 26.67 | 21.88 |
| amber_downs | 27.46 | 20.56 |
| boreal_march | 19.93 | 20.62 |
| cogwork_reach | 19.48 | 20.65 |
| dustreach | 19.68 | 19.47 |
| frontier_wilds | 21.01 | 20.07 |
| glacial_threshold | 27.79 | 18.95 |
| hollow_mire | 26.82 | 21.92 |
| jade_coast | 19.77 | 19.81 |
| obsidian_waste | 20.13 | 19.93 |
| sunken_archive | 18.21 | 17.70 |
| the_convergence | 17.51 | 17.72 |
| the_crags | 17.20 | 17.39 |
| tidewrack_coast | 17.31 | 17.57 |
| verdant_deep | 17.59 | 19.61 |

## Save safety

All 16 groups in the headless save suite passed (idle-save-suite). The isolated fault test (idle-fault-1) blocked the cycle staging path with an empty test directory. The expected write error left both prior file hashes unchanged. Removed the test obstruction, moved and issued another order while the cycle was staged. The updated save reloaded at 69,56 with 142 fuel. This tests a new dirty mark arriving before the preceding save publishes.

## Generated routes and follow-up work

The generated routes used seeds 9, 20261 and 104729 (idle-natural-1 and 2). Compare the actual party stops on the screenshots and in the logs. Guard and scout screens can stop a route before its goal. These timings exercise real terrain. They are separate from the controlled template comparison above. The first generated runs exposed a cold 41.97 ms Boreal March continuation, a 53.58 ms first Hollow Mire order and a 79.72 ms Tidewrack story checkpoint. Repeating Boreal in a fresh process gave 42.12 ms.

The field now prepares the movement callbacks on JIT runtimes, loads the companion arc cache at scene setup and gives the first continuing stride one extra frame before its second edge. The pre-choice snapshot and post-outpost checkpoint stage immediately through the verified field path. A busy worker falls back to the direct checkpoint. Exit drains outstanding work. The next run (idle-natural-4) reached 39.01 ms in Boreal, 17.48 ms in Hollow Mire and 18.05 ms in Tidewrack. The two repeated Ashfeld routes matched the same endpoints.

In a fresh process the story run (idle-story) peaked at 34.04 ms. It reopened a pending decision at 17,13 with 145 fuel. The page changed from A Familiar Face to Somebody Else's Camp. The existing resume design saves the unconsumed site before the random selection. It does not pin that selection. No encounter or save schema changes were made.

The last pass moved marker, hint and weather uploads on explored ground to the following frame and reserved bounded save buffer capacity based on the existing slot.

## Final build

The five generated reruns (idle-natural-5) all matched full rebuilds and the appropriate on-disk serial, tile and fuel. These are the highest recorded intervals from the order through the post-arrival wait, including the first order after launch in Boreal. The Tidewrack event stopped the order short of the target and presented a story choice. Its interval includes the checkpoint. The other checks reached their goals.

| Generated route | Peak, ms | Saved tile | Fuel |
| --- | ---: | --- | ---: |
| Boreal March, seed 9 | 31.40 | 113,17 | 133 |
| Hollow Mire, seed 104729 | 20.51 | 55,81 | 131 |
| Tidewrack Coast, seed 9 | 20.11 | 17,13 | 145 |
| Ashfeld, seed 9 | 20.48 | 73,55 | 131 |
| Ashfeld, seed 104729 | 20.13 | 56,19 | 98 |

The final controlled comparison (idle-matrix-e) passed all 15 template IDs. All geometry comparisons matched, and the saved pairs each recorded serial 6, tile 61,54 and 130 fuel. There were no intervals over 33.33 ms across 1,289 movement samples and 1,170 post-arrival samples. Their respective 95th percentiles were 18.81 and 18.76 ms. The final headless suite (idle-save-final) passed all 16 groups.

| Template | Movement peak, ms | Post-arrival peak, ms |
| --- | ---: | ---: |
| ashfeld_crossing | 26.45 | 27.70 |
| amber_downs | 19.38 | 19.34 |
| boreal_march | 19.46 | 19.75 |
| cogwork_reach | 19.68 | 19.99 |
| dustreach | 17.90 | 17.97 |
| frontier_wilds | 17.78 | 17.97 |
| glacial_threshold | 17.57 | 18.13 |
| hollow_mire | 17.66 | 17.85 |
| jade_coast | 18.00 | 17.85 |
| obsidian_waste | 18.37 | 17.77 |
| sunken_archive | 18.22 | 18.46 |
| the_convergence | 18.77 | 19.19 |
| the_crags | 19.32 | 19.18 |
| tidewrack_coast | 19.25 | 19.17 |
| verdant_deep | 18.79 | 19.35 |

## Still to verify

The samples cover short routes in a debug build on the development machine. Test long sessions, exported minimum hardware, cold loads and production meshes separately. Profile scene entry since setup now does more work. Direct saves, including urgent checkpoints when the worker is busy, can still block. The outpost change shares the field path but was not separately exercised on a live outpost. Audio used the dummy driver.

## Rulings needed

Decide whether to persist the selected encounter ID to guarantee identical story text on reload. The older march affordability question remains open. No performance ruling needed.
