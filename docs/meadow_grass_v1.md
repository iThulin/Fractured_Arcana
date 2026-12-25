# Meadow grass v1

25 December 2026. Applies to the painterly combat field and character staging.

## Appearance

Aim for the sweeping green field and the brief wake behind the moving ball around
[0:18 in the reference](https://www.youtube.com/watch?v=_AHNpoJtz4A&t=18s).
Use narrow, tapered blades in overlapping tufts. Leave occasional shorter
patches and keep blooms visible. Protect the silhouette of the small combat
pieces by parting grass around their feet. Keep the existing terrain exclusions,
height sampling, seeded scatter and painterly gradient.

## Motion

1. Sample travelling gusts in world space and bend every blade downwind regardless
   of the instance rotation. The root stays fixed. The tip arcs down as it bends
   and catches light with the gust. Flowers should follow the same wind.
2. Track visible unit bodies. Their gameplay destinations can lead their animations
   by several tiles. A walking or pushed unit sweeps a soft track, strongest under
   its feet. Recover over about a second. A snap across a tile or more leaves no
   connecting line. Placement, hiding, death and regeneration must leave no
   permanent tracks. This effect never changes combat or save data.
3. The existing imbuement texture has no free channels and glyph sites represent
   radial presses. Use one small transient movement texture per grid so the cost
   per vertex stays constant as unit count grows. Keep the data separate from
   colour so future foliage can sample it. Frost resists motion and burnt or
   drowned grass stays down. Keep glyph presses.

## Overview and paint

Target 30 frames per second on the M2 with the deployment HUD visible at native
Retina resolution and 2x 3D MSAA. Measure real elapsed time in a seeded battle.
Keep every planted tuft, individual moving tips, continuous gusts and the
existing unit contact field. Check both the opening and low cameras.

Paint neighbouring blades together. Break broad pools of cool shade with
smaller warm strokes. Anchor the pigment to the ground and carry a separate
band of light with the wind. Soften bright tip contrast in the overview and
leave silhouettes legible near a unit. Preserve the theme lighting, tactical
overlays and flower accents.

Generated blades keep their original feet and tips. CUSTOM0 stores the
position and height ramp of a four point blade with the same approximate
area. INSTANCE_CUSTOM.b enables the transition for generated tufts with LOD.
Blend between reference distances 10 and 14. Swap the chunk mesh at 15
and swap back below 14, before the profile opens. Keep the previous
density thresholds. Imported meshes do not take part in this transition.

The Mac arm64 renderer override selects Forward Mobile at launch. Keep
the scene at its chosen 3D quality. SingleSampleMacHud skips the separate
2D multisample pass for the battlefield window and restores it on exit.
Other scenes keep their canvas settings.

## Rendering and checks

Use one opaque material for near and far chunks. Contract geometry at the ends of
the visibility range to avoid dither noise and per-frame material copying. Keep
camera lens compensation, chunk culling and density LOD. Keep mesh and tint
choices in the existing variant palette. No new biome, season or foliage rules.

Compare a seeded grassland with grass on and off on the M2. Check the opening
camera and a close view. Verify wind, travel, recovery, teleports, hidden units,
regeneration and the effects above. Run the C# build gate and render in Godot.
