# Ashfeld exploration models

Updated 2027-01-01. The map currently uses temporary geometry. Check a box after the model passes import and a review at travel and survey zoom. Append new requests to the relevant group and list variants together. The first three models count toward the totals below.

## First scale review

- [ ] `Broadleaf.glb` at 0.65 high and 0.55 wide. Ground pivot at trunk centre. Use three uneven crown masses.
- [ ] `RockCluster.glb` at 0.30 high and 0.45 wide. Ground pivot at centre with enough base to bury in slopes.
- [ ] `BridgeArch.glb` with 1.04 span, 0.42 deck width and a clear opening. Centre the pivot at bank level. Span along Godot X with Y up. Match the current walking surface, about 0.10 above ground at the ends and 0.26 at the crown.

## Travelers and moving pieces

- [ ] One reusable cloaked walker with leader and follower poses. Three walkers together fit within 1.1 across. Keep feet at ground level.
- [ ] Two removable packs with back sockets.
- [ ] Folded Academy standard with split tail, light cloth, dark edge and school tint. Use a pole socket.
- [ ] Directional patrol formation about 0.7 across with a separate forked pennant.
- [ ] Roaming merchant wagon about 0.8 long with prominent canopy and wheels.
- [ ] Walking castle about 0.8 across with separate chassis, articulated legs, hull, stacks and school heart.

## Sites

Keep camps about 0.8 to 1.0 across. Other sites generally fit within 0.9. Test silhouettes in grayscale.

- [ ] Combat tent with crossed stakes, barricade and torn standard.
- [ ] Rest awning about 0.4 high with hearth and smoke socket.
- [ ] Negotiation pavilion about 1.0 high with paired poles and hanging cloth.
- [ ] Broken story arch, 0.55 to 0.95 high. Keep the opening readable.
- [ ] Standing stone group, 0.55 to 0.95 high, with a suspended shrine focus.
- [ ] Square outpost tower, palisade, raised gate and secured banner.
- [ ] Guard barricade and held ground marker.
- [ ] Barred prison portal and square enclosure.
- [ ] Stepped citadel for a seat of power.
- [ ] Lean-to with stacked supply crates.
- [ ] Low stash chest or open cairn.
- [ ] Neutral closed seal shared by all unknown sites.
- [ ] Gold objective accent that fits existing sites and strongholds. Keep the underlying site recognizable.

Retire active cues on consumed sites. Reuse the village kit for settlements. Keep hover symbols, route strokes, ripples and selection rings in the renderer.

## Landscape and settlements

- [ ] Broadleaf family with three crowns and two trunks in total, 0.45 to 0.90 high.
- [ ] Two conifer profiles with broken tiers, 0.65 to 1.05 high.
- [ ] Three rock clusters in total, 0.15 to 0.55 high, plus one ridge.
- [ ] Two grass clumps, one reed group and one flower group, 0.05 to 0.16 high.
- [ ] Hedge section and crop row for farms.
- [ ] Ford set with shallow bed and five stepping stones. Fit the current 0.62 by 0.46 bed with stone tops near 0.126 high.
- [ ] Three village houses, bell tower and gate or wall section. Fit the cluster within 1.4 across.

## Weather, magic and the chamber

Weather, drifting pigment, route strokes, fog reveal and the spell targeting area use shaders or generated geometry. They need no exported weather meshes. These additional models can replace the temporary scenery.

- [ ] Brittle forked plant for the violet seep, two silhouettes about 0.24 high. Keep its root fixed and leave the road clear.
- [ ] Guard sentry with a shield or tall spear, sized to stand behind the existing barricade. Reuse a traveler body if possible.
- [ ] Small raised spell seal and a separate rumor seal, each about 0.5 across. Use different outlines at survey zoom. Keep target range and text separate.
- [ ] Brass scrying table with a graduated outer lip and dark pedestal. Split the rim into repeatable sections to fit the projection radius. Leave the centre clear for the live map.
- [ ] Writing desk about 7.4 by 4.2 and 3 high in chamber units. Include a separate folded note and an attachment point for the unread stack.
- [ ] Robed companion and messenger with a travel satchel. Match the chamber figure scale and use ground pivots for the door walk.
- [ ] Chamber door and frame, with a 4.4 wide and 9.6 high opening. Preserve the messenger path.
- [ ] Repeating stone pillar, brass sconce and ceiling trim. Separate the emissive surface from the bracket. The renderer supplies the light.

## Regional landmarks

Each entry needs one model with two tintable material slots for the structure and trim. Use a centred ground pivot, a base about 0.30 across and a height of 0.6 to 0.9. Keep overhangs inside a radius of 0.26. The last phrase identifies the surrounding ground treatment supplied by the renderer.

- [ ] `ashfeld_crossing` Limestone bell tower with walnut shutters. Ground uses meadow gold.
- [ ] `amber_downs` Crooked grain mill with four sails and boundary stones. Ground uses ripening grain.
- [ ] `boreal_march` Open fire court with brass observation ring. Ground uses windblown frost.
- [ ] `cogwork_reach` Rail gantry and elevated copper tank. Ground uses ochre canal spoil.
- [ ] `dustreach` Caravan well with a long pump lever. Ground uses salt streaks.
- [ ] `frontier_wilds` Broken stone gateway bound in tangled roots. Ground uses patches of scrub.
- [ ] `glacial_threshold` Ice observatory with three crystal spires. Ground uses blue ice.
- [ ] `hollow_mire` Stilt landing with hanging lantern and cellar hatch. Ground uses marsh moss.
- [ ] `jade_coast` Arch of mangrove roots with a stilt platform. Ground uses tidal jade.
- [ ] `obsidian_waste` Basalt monastery with a furnace slit. Ground uses cinder beds.
- [ ] `sunken_archive` Vaulted archive with raised gold seal. Ground uses aquifer stains.
- [ ] `the_convergence` Fractured ring on a split plinth. Ground uses ley light.
- [ ] `the_crags` Ridge watchtower with projecting winch. Ground uses exposed scree.
- [ ] `tidewrack_coast` Wreck hull workshop with tilted mast and swinging sign. Ground uses sea spray.
- [ ] `verdant_deep` Split standing stones with woven offerings. Ground uses deep leaf shade.

## Delivery and review

Phase seven reuses the same patrol and wagon meshes during movement. No additional models are required. For each delivery, check the pivot and facing after a turn, a window slide and a return to the same tile. Repeat the Ashfeld route with the imported models before approving regional variants.

Use one Blender unit per game unit. Compare against a flat-top radius 1 hex, a party, a road and a river. Apply transforms on the export copy. Include normals, UVs, materials and a forward reference. Use ground contact pivots unless a socket or centre pivot is listed. Keep repeated props near a few hundred triangles initially and landmarks near a few thousand. Measure after import.

Proposed source folder is `art_source/Overworld/Expedition/`. Export GLBs to `Assets/Overworld/Expedition/`. Integration requires wiring meshes into the renderer. Dropping files there alone will leave the temporary geometry in use.

| Model and variant | Source and GLB | Imported size and pivot | Triangles and materials | Travel and survey captures | Review date |
| --- | --- | --- | --- | --- | --- |
| First delivery pending | | | | | |
