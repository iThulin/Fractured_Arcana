# Ashfeld miniature kit and placement

Phase C uses the guide's fallback because the checkout had no approved
Ashfeld models. ExpeditionWindow3D reuses the canopy meshes and decoration
batches. Town lots have pale walls, red roofs and a taller slate tower.
The field places hedges and rows near settlements, groups cut rocks along
slopes and leaves room for roads, river bends, bridge approaches and sites.
The larger props use a centre and four footprint samples. World coordinates
and fixed salts select lots, orientation and variation.

Small dressing hides at distance 23 and returns below 21. Secondary crowns
and field rows hide at 31 and return below 29. Primary trees and roofs stay.

## First art delivery

Use one Blender unit per Godot unit. Apply rotation and scale on the export
copy. Include normals, UVs and materials. Put editable sources in
`art_source/Overworld/Expedition/` and GLBs in `Assets/Overworld/Expedition/`.
These are proposed delivery paths. The current implementation draws the
procedural kit. Integrate and review the first three GLBs before making variants.

| File | Dimensions in game units | Pivot and shape |
| --- | --- | --- |
| Broadleaf.glb | 0.65 high, about 0.55 wide | Ground at trunk centre. Three uneven crown masses with cool shadow planes. |
| RockCluster.glb | 0.30 high, about 0.45 wide | Ground at centre. A few angled stone faces with a little base below ground. |
| BridgeArch.glb | 1.04 span, 0.42 deck width | Centre at bank height. Span on Godot local X, up on Y. Keep the opening clear. |

After scale approval, the remaining landscape kit needs crown, trunk and
conifer variants, stone variants and a ridge, two grasses, reeds, flowers,
ford stones, three houses, a tower and a gate or wall. The destination,
traveler and patrol models belong to the next site and actor pass.

## Verification

Compiled with tools/build-check.cmd. Exit 0 with the known CS0649 warning.
Godot 4.8 Forward+ ran at 1600 by 900 on the verified primary landscape
display with two isolated copies of the seed 9 drill save. The probes
called SlideWindow, fed the renderer and returned to the starting window.
They compared sorted instance transforms and colours within 10 world units
of the party. All 326 entries at Ashfeld Crossing (67,47) and all 142 at
the Hollow Mire crossing (119,56) matched after the slide and return.
The probe renamed outgoing batches to avoid temporary Godot name collisions
while queued nodes were still alive. Small detail disappeared at survey
zoom and returned on approach. Roof batches stayed visible.

Travel, slide, close and survey captures are in `Codex outputs/miniature-test-ashfeld/`
and `Codex outputs/miniature-test/`. The comparison covers the central area.
The visible rim changes as the window moves. The party ring can overlap
the nearest house at the crossing. Verify a combat return, save reload,
other seeds and the final GLB materials and bounds in play.

## Rulings needed

Review the first three models at travel scale before producing variants.
