# 25 December 2026 | Interactive meadow

Built on combat/c3-posts at 01cf300. See [the design](../docs/meadow_grass_v1.md).

## Built

The battlefield and Character Staging both use the Meadow variant. Each tuft has
ten independently rooted, tapered blades, 70 vertices and 50 triangles. The
previous fill mesh used 76 vertices and 52 triangles. Short grass at bare edges
keeps paths readable. The original meshes are still available in the palette
folder. The terrain eligibility rules and combat logic are unchanged.

The grass and existing flower heads share a wind function. Random mesh yaw
no longer changes the direction of a gust. Grass receives an additional
world-space texture that records the path of visible unit bodies. The same
lookup works for stationary feet, walking and pushes. Direct snaps over
1.6 hex radii skip the connecting path. The field stops uploading when still.
All chunks use one opaque material with a geometric fade and retain density LOD.

## Tuning

* In Character Staging, change Wind Bend, Gust Highlight, Foot Push and
  Trampling in the live tuner. Preview changes last until the scene closes.
  Save chosen shader values in `Assets/Materials/PainterlyMaterials/painterly_grass.tres`.
* In the scene's HexGridManager, GrassBladeHeight sets the generated height.
  GrassTrackRadius defaults to 1.25 world units and GrassRecoveryTime to 0.95
  seconds. Rebuild the field after changing the radius.
* To mix in another shape, add a GrassMeshVariant with a Mesh, Tint and Weight.
  A generated tuft uses UV2 for its blade feet and INSTANCE_CUSTOM.g as a flag.
  Imported meshes keep their height or UV ramps. Future colour changes can
  use the gradient or variant tints independently of the pressure texture.

## Verification

Compiled with `bash tools/build-check.sh`. The build log ended with exit code 0,
zero warnings and zero errors. Ran Godot 4.8 Mono with Forward+ on the M2.
The local SDK is 11 so these runs used `DOTNET_ROLL_FORWARD=Major` for the
net10.0 project. No project runtime setting changed.

Ran `godot --fixed-fps 30 --audio-driver Dummy --script tools/verify_meadow.gd`
with a graphics window. All 20 checks passed, including real presenter walks,
pushes, teleports, hiding, multiple units, recovery, rebuilds and switching off
grass and LOD. Inspected the deployment HUD and Character Staging. Also rendered
fire and frost via SetElement, plus glyph pressure and flood via shader uniforms.
The preview shows a normal walk and a slower scripted pass with the HUD hidden.

A short comparison used a 14 by 12 grassland, seed 422, the battlefield terrain
and camera without the combat UI. Each measurement averaged 45 frames after
warmup with the same display settings. Godot reported a 2940 by 1846 window.
Times include the rest of the rendered scene. The opening view had no units.
The close view had one stationary wizard.

| View | Previous frame time | Meadow frame time |
| --- | ---: | ---: |
| Opening | 47.2 ms | 44.2 ms |
| Opening, grass hidden | 28.9 ms | 29.4 ms |
| Close | 36.9 ms | 31.2 ms |

The opening camera still misses the proposed 30 fps Quality target. Recheck
on larger fights with the full UI and on Windows. Very low views across an
uphill foreground can obscure the lower part of a piece. Forest tiles keep
their previous grass exclusion and can look bare where canopy meshes are
unassigned. No seasonal colour transitions or new foliage types were added.

## Rulings needed

None for this pass.
