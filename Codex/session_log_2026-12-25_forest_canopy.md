# 25 December 2026 | Forest canopy and pooled light

Extended the existing canopy scatter, shader and occlusion manager on top of 1ed282d. See [Painted terrain](../docs/painted_terrain_v1.md) for authoring and controls.

Built three reusable crown meshes, a seamless leaf texture and a deterministic baker. Ground, grass and canopy share a world space light pattern. Used painted shade so clearing the view leaves the forest floor shaded. Limited automatic crowns to the Forest theme and heavily wooded maps to preserve open terrain. Kept height generation, blades, wind response, colliders and game rules. Added no custom understory props, trunks or new gameplay objects.

Replaced the capped array of vertical cutouts with a projected opening texture. It tracks visible units, authored focus markers, tile highlights and the zone renderers. The feathered edge uses opaque depth and pixel discard. Removed the exemption for framing trees where they block the camera.

## Verification

Compiled using bash tools/build-check.sh. The log ended in exit code 0 with zero warnings and errors. Ran the game in Godot 4.8 Mono on Metal on Apple M2. Canopy checks passed in Forward Mobile and Forward+, including rotation, 18 actors, movement, recovery, focus deletion, tile highlights, repeated scattering, disabling and indoor reset. An initial test process waited at shutdown after the hall reset. Explicitly freeing the test scene after the queued work completed fixed the reruns. Terrain and grass checks passed on Mobile.

For seed 422 at 25 × 25 with the HUD, native 2940 by 1846, 2x MSAA and VSync off, timed 180 frames per view after warmup. Forest with the final crowns averaged 18.54 ms opening and 19.13 ms wide (52.3 fps). Meadow averaged 31.05 ms at full zoom (32.2 fps). The staged 12 second clip uses fixed timing and a turning camera. The comparisons use matching live scene views with the lighting, canopy and openings switched independently.

Check extended fights with large overlapping range and objective zones, future authored models, and other hardware. The older tactical visibility warnings on Highland Crags and Verdant Woods are outside this visual pass.

## Rulings needed

None.
