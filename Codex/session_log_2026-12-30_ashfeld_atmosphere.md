# Ashfeld phase six atmosphere and interface

Built on 2026-12-30. The Windows build gate finished with exit code 0 and one existing CS0649 warning in SceneMomentAssert. Ran Godot 4.8 .NET Forward+ with a disposable seed 9 profile. The windowed launcher checked the 3840 by 2160 primary landscape monitor and verified screen 1 again inside Godot. No player saves were used.

## Delivered

- Replaced the field's weather walls, flat tile discs and square emitters with surface shading and directional, soft-edged particles. Rain and storms, low fog, gales, blizzards and ashfall use the existing per-tile results. Front velocities orient the motion. Only revealed cells contribute to the effect. The rules still move fronts once per committed step.
- Added fog reveal transitions, violet seep staining and plants, guard sentries and outlines, broken province borders and inspection details. Unknown sites retain a neutral seal. A city model waits until its full footprint is revealed because it renders as a unit.
- Added Inspect as an alternative to Alt, plus Reduce motion and Low effects in the field. The latter two persist in settings.cfg. Low effects keeps static weather shading, names, costs and inspection boundaries. The HUD reports last-step losses and counts down to the next harmful weather toll.
- Kept the map locked during both chamber transitions. The chamber has brass trim, a lit desk and a panel that fits the viewport. The map supports three simultaneous acoustic voices on Master. Temporary generated sounds cover wind, rain, nearby water, village work, wagon wheels, footsteps and arrival.
- Added eight entries to the [model checklist](../docs/ashfeld_model_checklist_v1.md). Existing geometry and temporary models remain in use.

## Checks

Disposable profiles under Codex outputs used staged weather fronts to cover all six types. The grayscale test in p6gray started from partly hidden terrain. Four forest steps under a storm cost three rations each as previewed. The balance went from 90 to 78, and health went from 17 to 15 on the fourth step. The reveal effect appeared on new ground and audio player count held at three.

Final rendered tests p6final and p6snow exercised rain, storm, fog, ashfall, gale, blizzard and seep. Checked keyboard focus, 150% UI, low effects, zooming out, the chamber, a desk note and a messenger. Wayfarer's Beacon displayed four legal targets and cleared all four on cancel. Movement during look up and look down stayed blocked. Low effects removed all drift meshes. The next map order after returning moved the party.

Two early exits reported an intermittent four-object shutdown warning. Added explicit voice cleanup. Neither final run reproduced it. Verbose Vulkan output still reported a missing Epic overlay manifest on the host. Both games rendered and exited with code 0.

## Remaining checks

The tests used the dummy audio driver. Check the balance of the generated effects on speakers. Review transitions and performance on other hardware and with final models. Mage Sight and changes to weather balance are outside this presentation pass. No new save types.

## Rulings needed

None for phase six. The earlier march affordability question remains open.
