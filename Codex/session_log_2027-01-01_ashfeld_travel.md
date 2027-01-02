# Ashfeld travel verification

2027-01-01. This follows [phase seven](session_log_2026-12-30_ashfeld_performance.md).

## Hardware ruling

The provisional minimum is Windows 11, Ryzen 5 3600 or equivalent, GTX 1660 Super with 6 GB VRAM, 16 GB RAM and SSD storage. Target 1920 by 1080 at 30 fps minimum with the default effects. Aim for 60 fps on development hardware. The six core CPU and dedicated graphics memory are a reasonable test for the parallel terrain sampler, 3D props and full screen effects. This is a proposed test configuration. There is no claim of measured performance on it.

## Changes

- ExpeditionManager keeps each movement charge and both view updates. Routine saves wait for a safe stop instead of writing the whole world at move start. The field schedules its own flush after 500 ms from the last step, including programmatic orders. GameExit still handles idle input and quit. Direct checkpoints still write immediately. A crash during an uninterrupted march can lose more steps than with the old three second throttle.
- ExpeditionWindow3D.Refresh prepares terrain, water, edges and the final scenery swap over successive frames. An incoming feed completes pending work before replacing the inputs. The full rebuild option remains available through ASHFELD_FULL_REBUILD=1.
- ExpeditionWindow3D, ExpeditionMiniatures, the Atmosphere partial and CampusGridManager reuse upload buffers and primitive faces. They prepare water, silhouettes and nearby cities ahead of movement. Distant cities are evicted. A cached city stays hidden until the site and entire footprint are known. This trades higher scene setup time and more resident nodes for less work during travel. The interactive campus still loads synchronously.
- The Performance partial records managed pause duration and separates price, site and signal timings. ASHFELD_PROFILE=1 also records host and staged layer costs. Manager projection buffers alternate so the previous fog is available to compare.
- CsvSink and RunEventLog reuse the field journal's two handles and flush each line. They close the handles when leaving the scene. ChronicleScheduler prepares the story files when entering the field so discovering a shard zone does not trigger the first load.
- AshfeldSeedProbe is a debug fixture generator restricted to empty scratch profiles. No save schema, costs, region rollout or model changes. The [model checklist](../docs/ashfeld_model_checklist_v1.md) still has 45 entries.

## Reproduction

Godot 4.8 Mono debug build on Ryzen 9 9950X3D and RTX 4090, 1920 by 1080 on primary landscape screen 1. All runs used isolated profiles with dummy audio. Generated The Ashfeld Reach for each seed, picked routes in kingdoms with template ashfeld_crossing and staged a field party with 150 fuel and 50 health. Reused the test sortie's initial weather and held patrols and caravan contact out of these timing runs. Terrain, roads, rivers and settlements were generated. The prologue used the debug skip fallback. No user save was loaded.

[Compare the captures](../Codex%20outputs/ashfeld-seeds.html). Under Codex outputs, ash-seeds-01 has the generated slots. ash-natural-0 through 2 contain the earlier pass with delayed autosave and staged ground already present. ash-final-0 through 2 contain the final test.gd, before.png, after.png, full.png, visual.log, frames.csv and run_logs under each isolated profile. Frame samples include the order and arrival settling after three refreshes. The idle save and initial loading are outside that interval. Memory columns are peak sampled Godot static and video MiB.

| Seed | Steps | Arrival | Fuel | Median ms | P95 ms | Worst ms | Frames over 33 ms | Static | Video |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 9 | 10 | 73,55 | 131 | 16.67 | 21.23 | 35.47 | 1/81 | 143 | 471 |
| 20261 | 13 | 61,54 | 130 | 16.67 | 18.39 | 29.69 | 0/101 | 153 | 478 |
| 104729 | 9 | 56,19 | 98 | 16.48 | 18.91 | 30.83 | 0/73 | 124 | 419 |

Each route reached the same tiles in the same order as its earlier pass. Verified one arrival and one sequential journal step per move. All three reloaded with their final position and fuel. Five unchanged refreshes held stable node counts. The incremental view and a forced reframe in the same session matched the direct ArrayMesh vertex and MultiMesh instance buffers sampled by the runner. This test does not compare every material, child node, sound or animation.

- Earlier worst frames were 121.74, 454.27 and 49.33 ms respectively. Isolated outliers remain. These measurements do not establish a locked 60 fps.
- ash-bridge used the real junction at (79,55) on 20261. Bridge travel cost 2 each way. A rest site granted 4 on return. The ford cost 8. The balance changed from 150 to 148, 150 and 142. This separate crossing check preceded the final journal and story preload changes.
- ash-endurance and ash-endurance-final used a controlled forest patch on seed 9, out and back and out again. All 30 charged steps and arrival coordinates agreed. Both runs entered the vault and fired the first shard-zone remark once. Rerolled weather differed, so the health events differed. The return leg peaked at 114.75 ms before story preload and 20.04 ms after. Final leg peak was 20.67 ms. The outbound leg still had a 36.22 ms frame including a 16.79 ms managed pause.
- Compiled with tools/build-check.cmd. build.log ends with exit code 0 and the existing CS0649 warning in SceneMomentAssert.World.Never. Rendered the game separately. Checked git whitespace and prohibited characters.

## Remaining verification and rulings

No expansion. Run the minimum machine and exported build checks, an unfamiliar player's five second read and final model review before rollout. This host has 4.6.2 Mono export templates for the 4.8 runtime. Repeat the broader information, camera, interruption and continuity matrix from the guide on production art. No new hardware ruling is needed. The earlier march affordability question stays open.
