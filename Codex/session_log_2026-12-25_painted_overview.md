# 25 December 2026 | Painted overview on Apple M2

Built and run on combat/c3-posts at 01cf300, on top of the interactive meadow.
See [the meadow spec](../docs/meadow_grass_v1.md).

## Changes

* Tinted washes cover groups of blades. Narrower warm strokes run along the
  breeze. The wind still drives a separate moving highlight. Character Staging
  has Cool Wash, Warm Strokes, Stroke Frequency and colour controls.
* Grass uses vertex lighting and a flat ambient fill from the current theme.
  Optional texture detail is sampled at the vertices. The sun, fog, shadow
  maps, imbuement and footprints remain active. No change to wind timing,
  density settings, bloom placement or trail recovery.
* A generated blade eases from seven vertices to four before the LOD controller
  changes meshes. Both profiles keep the same ten moving tips per tuft.
* The renderer is selected at launch. On Apple silicon the whole game uses
  Forward Mobile on Metal. The native 3D scale and 2x MSAA stay intact on
  Quality. The battlefield skips 2D MSAA on this Mac, saving about 4.5 ms
  in the large test. This can affect edges of 2D polygons. The previous
  window setting returns on exit. Other platforms keep their renderer.
* For an A/B test, launch with `--rendering-method forward_plus`. To retain
  the separate 2D pass, turn off SingleSampleMacHud on the battlefield grid.
  The game did not change the user's saved graphics settings.

## Measurements

Godot 4.8 Mono, Apple M2, 2940 by 1846 render area, seed 422 grassland,
Quality at scale 1.0. Each new result uses elapsed wall time for 180 frames
after warmup. The full deployment HUD and two units are visible. Moving
oscillates one body to exercise the live track updates. Full zoom centres the
camera on the map at the controller's distance ceiling and a 45 degree pitch.

| Board | View | fps | Mean ms | 95th percentile ms |
| --- | --- | ---: | ---: | ---: |
| 14 by 12 | Deployment | 60.0 | 16.67 | 16.97 |
| 14 by 12 | Moving | 60.0 | 16.67 | 16.94 |
| 14 by 12 | Full zoom out | 51.7 | 19.34 | 19.62 |
| 25 by 25 | Deployment | 36.4 | 27.49 | 27.73 |
| 25 by 25 | Moving | 36.1 | 27.70 | 27.94 |
| 25 by 25 | Full zoom out | 34.6 | 28.86 | 29.09 |

The previous meadow averaged 50.71 ms (19.7 fps) in the same 14 by 12
deployment, three samples of 45 frames each. The new view reached the
60 Hz display limit. A separate 25 by 25 first turn run confirmed deployment,
kept the opening hand and displayed the card fan, two allies and three enemies.
The opening averaged 29.51 ms and the centred wide view 29.48 ms, both
33.9 fps over 180 frames. A heavy spell exchange was outside this sample.

## Reproduce

Use the local Godot Mono executable from the project directory. These runs
used DOTNET_ROLL_FORWARD=Major for the locally installed runtime. Check the
reported window size because macOS can restore a different window.

```sh
godot --fullscreen --audio-driver Dummy --script tools/verify_meadow.gd -- --benchmark
godot --fullscreen --audio-driver Dummy --script tools/verify_meadow.gd -- --benchmark --large
godot --fixed-fps 30 --audio-driver Dummy --script tools/verify_meadow.gd
```

## Verification and limits

Compiled with `bash tools/build-check.sh`. The build log ended with exit
code 0, zero warnings and zero errors. Ran interaction, profile and canvas
restoration checks on both renderers with zero failures. Inspected Character
Staging, the coast with water, the title screen and the active turn. Also
rendered fire, frost, glyph pressure and flood. The silent preview is a
fixed time step capture. Its last walk is deliberately slowed for visibility.

No changes to combat rules, saves, forest eligibility or the existing empty
canopy setup. Bare forest patches are still visible. Check long sessions,
busy spell and local light combinations, and the rest of the campaign on
Apple silicon. Windows and Intel Macs were not available.

## Rulings needed

None for the measured battlefield.
