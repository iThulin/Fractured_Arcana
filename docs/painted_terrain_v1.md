# Painted terrain v1

Stone reads as exposed bedrock. Use long, broken planes, cool crevices, sunlit chips and groups of lichen. Keep the surface quiet enough that hexes and movement rings remain legible. Ground and loose stones share brushwork. The larger silhouette still comes from map elevation. The surface noise settings on the grid affect placement and mesh height together.

Use a single seamless, mipmapped data texture for the marks. Bake it offline from a fixed seed. Red carries rock planes and chipped edges, green carries lichen, blue carries layered strokes and alpha carries small flecks. Colours stay in the materials. Sample in world coordinates on terrain, and on the existing rock meshes with per-instance variation. Avoid additional draw calls, scatter or per-frame generation.

Shade the footprint of each large boulder on the stone beneath it. Build one mask from the existing instance transforms when rocks spawn. Replacing or disabling the props must clear old footprints. Keep these marks off indoor floors.

Break up the dark forest floor with moss and fallen leaves. Give sand longer sweeps of colour. Group sun glints on moving water so the underlying water colour survives. Keep wind, grass interaction, theme lighting, snow, imbuements, tile logic and overlays intact.

Follow the existing ground surface. Give stone wider rises and forest a softer floor using the grid's surface noise settings. Keep the main elevation, cliff edges and shoreline blending in the shared generator. Carry rock marks over the slope, with warm upper ledges and cooler cuts. Use the same tilted plane for the bands and the side projections.

Mix meadow roots and forest as a single weighted layer. Carry the moss marks under the last blades and limit the dirt wash where painted roots or rock already supply the slope colour. Let fine soil grain and small pebble marks under grass fade between 24 and 45 units of camera depth. Keep the painted marks, leaf litter and grass motion at overview zoom.

Check identical seeds at play and overview zoom on the Mac. Check the full grassland overview against the 30 fps goal. Inspect the mountain, forest and water under their own lighting as well as the mixed terrain at the shore.
