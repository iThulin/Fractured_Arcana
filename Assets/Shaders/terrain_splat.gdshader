// ============================================================
// terrain_splat.gdshader  (v6 — Ghibli rock: contact shadow + moss, solid skirts)
//
// v6 over v5.1:
//   - CLIFF TREATMENT reworked toward the painted-rock reference: the primary
//     cue is now CONTACT SHADOW (faces darken toward their base, where rocks
//     stack), not regular strata. Strata removed. Cracks are an irregular,
//     dialed-DOWN world-space noise. Moss is TOP-BIASED (settles on upward
//     parts of the face), not random.
//   - SOLID BOUNDARY SKIRTS: map-edge skirts (flagged by HexMeshBuilder via
//     vertex-colour alpha = 1) are painted a flat colour and skip cliff
//     treatment + grid lines. Interior cliffs (alpha = 0) are unaffected.
//   - Fixes the v5 hand-edit compile error (stray 'albedo' ref).
//
// COMPATIBILITY: custom light() works on GL Compatibility (rock/grass already
// do). If terrain renders black, delete light() and add diffuse_toon.
// REQUIRES: HexMeshBuilder GenerateTangents(); section-4 skirt alpha flag.
// ============================================================

shader_type spatial;
render_mode specular_disabled;

// Snow that settles on upward faces: snow_cover_mask(), driven by the global snow_cover.
#include "res://Assets/Shaders/snow_cover.gdshaderinc"

group_uniforms debug;
/** Diagnostic false-coloring by surface kind (GREEN backface, MAGENTA skirt, RED wall, ORANGE steep top, dim = ordinary). Solved the 2026-07-24 black-triangle hunt in one screenshot — leave available. */
uniform bool debug_surfaces = false;

/** Packed per-terrain albedo array (sRGB). Layer index = (int)TileTerrainType. */
uniform sampler2DArray terrain_textures : source_color, filter_linear_mipmap, repeat_enable;
/** Packed per-terrain normal array (linear). Same layer indices as albedo. */
uniform sampler2DArray terrain_normals : filter_linear_mipmap, repeat_enable;

/** World units to UV for terrain texture sampling. Lower = larger features. */
uniform float texture_scale : hint_range(0.02, 1.0) = 0.22;
/** Flat PBR roughness for the terrain surface. */
uniform float roughness_value : hint_range(0.0, 1.0) = 0.85;
/** Triplanar blend sharpness. Higher = tighter plane transitions. */
uniform float triplanar_sharpness : hint_range(1.0, 8.0) = 4.0;

/** Strength of the terrain normal-map perturbation. */
uniform float normal_strength : hint_range(0.0, 2.0) = 1.0;
/** Flip normal green channel if maps are DirectX (-Y) not OpenGL (+Y). */
uniform bool flip_normal_y = false;

group_uniforms performance;
/** Skip texture lookups that cannot affect the pixel: layers with no weight, side projections on flat ground, and the rock, cliff, grass and water treatments where those are absent. Same picture, far fewer lookups per pixel. Off = the old always-sample-everything path, for comparison. */
uniform bool lean_sampling = true;
/** One bit per layer that has no texture of its own. Its colour comes from layer_colors, without a lookup. Set by TerrainTextureLibrary. */
uniform int  flat_albedo_layers = 0;
/** One bit per layer that has no normal map. Set by TerrainTextureLibrary. */
uniform int  flat_normal_layers = 0;
/** The colours of the layers without a texture. Set by TerrainTextureLibrary. */
uniform vec4 layer_colors[16] : source_color;
group_uniforms;

// ── Cliff retexturing ──────────────────────────────────────────
group_uniforms cliff_retexture;
/** Terrain array layer used for steep cliff faces. = (int)TileTerrainType rock. */
uniform int cliff_layer = 4;
/** Steepness (0 flat .. 1 vertical) where faces begin blending to the cliff layer. */
uniform float cliff_blend_start : hint_range(0.0, 1.0) = 0.55;
/** How abruptly the top texture gives way to the cliff layer. */
uniform float cliff_blend_sharpness : hint_range(0.5, 16.0) = 8.0;
/** Residual darkening multiplied onto cliff faces on top of the texture. */
uniform float wall_darkening : hint_range(0.0, 1.0) = 0.12;

// ── Slope dirt / scree (S9) ────────────────────────────────────
// Moderate slopes (below the cliff/rock threshold) expose earth — the band
// between flat grass tops and vertical rock. Without it, hill/mountain faces
// read as extruded grass columns. Procedural (house style: no textures).
group_uniforms slope_dirt;
/** Master toggle for the slope earth band. */
uniform bool use_slope_dirt = true;
/** Steepness (0 flat .. 1 vertical) where earth begins showing on slopes. */
uniform float slope_dirt_start : hint_range(0.0, 1.0) = 0.22;
/** Softness of the grass→earth ramp. */
uniform float slope_dirt_soft : hint_range(0.01, 0.5) = 0.18;
/** Overall strength of the earth band (fades out into the rock cliff above). */
uniform float slope_dirt_strength : hint_range(0.0, 1.0) = 0.55;
/** Darker exposed-earth tone (hollows). */
uniform vec3  slope_dirt_low : source_color = vec3(0.40, 0.32, 0.22);
/** Lighter scree/dry-earth tone (crests). */
uniform vec3  slope_dirt_high : source_color = vec3(0.52, 0.44, 0.32);
/** Scale of the earth mottle noise. */
uniform float slope_dirt_noise_scale : hint_range(0.005, 0.4) = 0.06;

// ── Toon lighting (match the grass tuner) ──────────────────────
group_uniforms toon;
/** Number of flat shading steps. Match the scene contract (6). */
uniform float toon_bands : hint_range(1.0, 6.0) = 6.0;
/** Band-edge softness. 1.0 = near-smooth ramp (current look). */
uniform float toon_softness : hint_range(0.0, 1.0) = 1.0;
/** Wrap light so the shadowed side isn't pure black. */
uniform float toon_wrap : hint_range(0.0, 1.0) = 0.27;
/** Floor on lit value so faces keep colour and never crush to black. */
uniform float ambient_fill : hint_range(0.0, 1.0) = 0.45;

// ── Boundary skirts (map edge) ─────────────────────────────────
group_uniforms boundary_skirt;
/** Paint map-edge skirt faces a flat solid colour (the "edge of the board"). */
uniform bool  use_solid_skirt = true;
/** The flat skirt colour. Dark, reads as off-board. */
uniform vec3  skirt_color : source_color = vec3(0.10, 0.09, 0.14);

// ── Pastel ground gradient ─────────────────────────────────────
group_uniforms pastel_ground;
/** Wash a soft pastel gradient over grassland tops (cliffs keep rock). */
uniform bool  use_pastel_ground = true;
/** Terrain layer the pastel applies to. = (int)TileTerrainType.Grass. */
uniform int   grass_layer = 0;
/** 0 = keep terrain albedo, 1 = full flat pastel. */
uniform float pastel_strength : hint_range(0.0, 1.0) = 0.7;
/** Pastel gradient — valley colour. Warm cream. */
uniform vec3  pastel_low : source_color  = vec3(0.93, 0.89, 0.76);
/** Pastel gradient — slope colour. Soft sage. */
uniform vec3  pastel_mid : source_color  = vec3(0.80, 0.86, 0.64);
/** Pastel gradient — hilltop colour. Pale mint. */
uniform vec3  pastel_high : source_color = vec3(0.90, 0.94, 0.82);
/** Where mid sits along valley->hilltop (0..1). */
uniform float pastel_mid_pos : hint_range(0.05, 0.95) = 0.5;
/** HEIGHT MODE: world Y mapping to gradient 0 (valley). */
uniform float pastel_height_low = 0.0;
/** HEIGHT MODE: world Y mapping to gradient 1 (hilltop). */
uniform float pastel_height_high = 4.0;
/** Drive the gradient from world-space noise instead of height. */
uniform bool      pastel_from_noise = false;
/** Seamless noise used when pastel_from_noise is on. */
uniform sampler2D pastel_noise_tex : hint_default_white, repeat_enable, filter_linear;
/** World-space scale of the pastel noise. Lower = larger patches. */
uniform float     pastel_noise_scale : hint_range(0.005, 0.4) = 0.05;

group_uniforms painted_ground;
#include "res://Assets/Shaders/woodland_light.gdshaderinc"
/** Generated by tools/bake_terrain_paint.gd. Linear RGBA stores planes, lichen, strokes and flecks. */
uniform sampler2D terrain_paint : repeat_enable, filter_linear_mipmap;
uniform bool use_terrain_paint = false;
uniform int forest_layer = 3;
uniform vec3 forest_shade : source_color = vec3(0.13, 0.26, 0.25);
uniform vec3 forest_moss : source_color = vec3(0.41, 0.51, 0.25);
uniform vec3 forest_leaf : source_color = vec3(0.85, 0.66, 0.31);
uniform float forest_strength : hint_range(0.0, 1.0) = 0.93;
uniform sampler2D root_ground : hint_default_black, repeat_disable, filter_linear;
uniform vec4 root_ground_rect = vec4(0.0);

group_uniforms stone_ground;
/** Recolour stone tops with cool<->warm tonal drift instead of flat grey. */
uniform bool  use_stone_ground = true;
uniform int   stone_layer = 4;
/** Rebuilt by HexGridManager.Rocks.cs when the large stones are placed. */
uniform sampler2D rock_contacts : hint_default_black, repeat_disable, filter_linear;
uniform vec2 rock_contact_corner;
uniform float rock_contact_span = 1.0;
uniform float rock_contact_strength : hint_range(0.0, 1.0) = 0.68;
uniform float stone_paint_scale : hint_range(0.02, 0.3) = 0.087;
uniform vec3 stone_chalk : source_color = vec3(0.88, 0.81, 0.66);
uniform vec3 stone_lichen : source_color = vec3(0.56, 0.61, 0.32);
uniform float stone_lichen_strength : hint_range(0.0, 1.0) = 0.78;
/** 0 = keep terrain albedo, 1 = full tonal recolour of stone tops. */
uniform float stone_strength : hint_range(0.0, 1.0) = 0.85;
/** Seamless noise driving the tonal drift. ASSIGN (Painterly_wind_noise). */
uniform sampler2D stone_noise_tex : hint_default_white, repeat_enable, filter_linear;
/** Cool end of the stone hue drift. Desaturated. */
uniform vec3  stone_cool : source_color = vec3(0.34, 0.35, 0.41);
/** Warm end of the stone hue drift. */
uniform vec3  stone_warm : source_color = vec3(0.58, 0.52, 0.43);
/** World-space scale of the cool/warm drift. Lower = bigger masses. */
uniform float stone_tint_scale : hint_range(0.005, 0.4) = 0.05;
/** Finer brightness mottle, sampled independently of hue. */
uniform float stone_mottle : hint_range(0.0, 0.5) = 0.12;
/** World-space scale of the brightness mottle. */
uniform float stone_mottle_scale : hint_range(0.01, 1.0) = 0.25;
/** Horizontal rock strata: alternating darker/lighter layers by world Y. The signature of a cliff face — shows on vertical faces, near-uniform on flat tops. */
uniform float stone_strata_strength : hint_range(0.0, 0.6) = 0.16;
/** Strata band frequency (bands per world unit of height). */
uniform float stone_strata_freq : hint_range(0.5, 8.0) = 2.6;
/** World Y where elevation lightening begins (peaks catch warm light). */
uniform float stone_elev_low : hint_range(-2.0, 4.0) = 0.2;
/** World Y where elevation lightening saturates. */
uniform float stone_elev_high : hint_range(-2.0, 6.0) = 2.6;
/** How much peaks lighten/warm toward sunlit rock. */
uniform float stone_elev_lighten : hint_range(0.0, 1.0) = 0.45;

// ── Sand ground tonal mass ─────────────────────────────────────
group_uniforms sand_ground;
/** Painterly flat-color sand treatment — matches pastel/stone: NO textures, all procedural. Leave the Sand Texture/Normal exports empty. */
uniform bool  use_sand_ground = true;
/** Texture-array layer of Sand ( = (int)TileTerrainType.Sand = 7 ). */
uniform int   sand_layer = 7;
/** Blend strength over the base sand splat color. */
uniform float sand_strength : hint_range(0.0, 1.0) = 0.95;
/** Pale dry-sand tone (dune crests, light masses). */
uniform vec3  sand_light : source_color = vec3(0.85, 0.76, 0.57);
/** Warm deeper tan (hollows, wet-adjacent masses). */
uniform vec3  sand_warm : source_color = vec3(0.70, 0.56, 0.38);
/** Scale of the large dune color masses. */
uniform float sand_tint_scale : hint_range(0.005, 0.4) = 0.065;
/** Scale of the wind-stroke bands (stretched long across X, like the gusts). */
uniform float sand_stroke_scale : hint_range(0.01, 1.0) = 0.16;
/** Strength of the soft posterized stroke banding. */
uniform float sand_stroke_strength : hint_range(0.0, 0.5) = 0.18;
/** Fine grain mottle scale. */
uniform float sand_mottle_scale : hint_range(0.01, 1.0) = 0.3;
/** Fine grain mottle strength. */
uniform float sand_mottle : hint_range(0.0, 0.5) = 0.13;
/** Fake dune undulation bent into the normal (the water trick) — hides low-poly faceting under the flat colour. */
uniform float sand_normal_strength : hint_range(0.0, 1.0) = 0.35;

// ── Snow ground (snow tops only) ───────────────────────────────
group_uniforms snow_ground;
/** Painterly snow, all procedural like sand: NO texture. Warm white where lit, blue only in the hollows, dry ground breaking through. */
uniform bool  use_snow_ground = true;
/** Texture-array layer of Snow ( = (int)TileTerrainType.Snow = 8 ). */
uniform int   snow_layer = 8;
/** Blend strength over the base splat colour. */
uniform float snow_strength : hint_range(0.0, 1.0) = 1.0;
/** Sunlit snow. Keep it WARM and just under white, or the sun blows it out. */
uniform vec3  snow_lit : source_color = vec3(0.82, 0.81, 0.78);
/** Snow in the hollows. This is the only place blue belongs on a snow map. */
uniform vec3  snow_shade : source_color = vec3(0.66, 0.74, 0.90);
/** How far hollows go toward snow_shade. Lower this first if the board still reads blue. */
uniform float snow_shade_amount : hint_range(0.0, 1.0) = 0.45;
/** Scale of the large drift masses. Lower = bigger drifts. */
uniform float snow_tint_scale : hint_range(0.005, 0.4) = 0.022;
/** Dry grass and earth showing through thin snow. The warm accent. */
uniform vec3  snow_bare_color : source_color = vec3(0.60, 0.50, 0.33);
/** How much ground shows through. 0 = unbroken snow. Raise for a thawing or windswept look. */
uniform float snow_bare_amount : hint_range(0.0, 1.0) = 0.24;
/** Scale of the bare patches. Higher = smaller, more scattered patches. */
uniform float snow_bare_scale : hint_range(0.01, 1.0) = 0.05;
/** Fine break-up of the bare patch edges. 0 = clean blobs, 1 = speckled. */
uniform float snow_bare_speckle : hint_range(0.0, 1.0) = 0.15;
/** Fine brightness mottle scale. */
uniform float snow_mottle_scale : hint_range(0.01, 1.0) = 0.4;
/** Fine brightness mottle strength. Keep low: snow is smooth. */
uniform float snow_mottle : hint_range(0.0, 0.5) = 0.05;
/** Fake drift relief bent into the normal so toon light rolls over the snow. */
uniform float snow_normal_strength : hint_range(0.0, 1.0) = 0.1;
/** How fully snow covers the slopes between snow tiles. 0 = slopes show rock and earth (the old look), 1 = unbroken snow banks. */
uniform float snow_drape : hint_range(0.0, 1.0) = 0.9;
/** Steepness above which a face counts as a real cliff wall and stays rock. */
uniform float snow_drape_wall : hint_range(0.3, 1.0) = 0.55;
/** How much of the out-of-bounds dimming (vista mute and horizon melt) applies to snow ground. 1 = same as other terrain, 0 = none. */
uniform float snow_vista_mute : hint_range(0.0, 1.0) = 0.2;
/** How well flat STONE tops hold settled snow (snow_cover). Below 1 leaves rock showing in patches. */
uniform float snow_on_stone : hint_range(0.0, 1.0) = 0.75;

// ── Ice ground (ice tops only) ─────────────────────────────────
group_uniforms ice_ground;
/** Dark glassy ice, all procedural. The darkest ground on a snow map, so the tiles that slide read from the material. */
uniform bool  use_ice_ground = true;
/** Texture-array layer of Ice ( = (int)TileTerrainType.Ice = 6 ). */
uniform int   ice_layer = 6;
/** Blend strength over the base splat colour. */
uniform float ice_strength : hint_range(0.0, 1.0) = 1.0;
/** Deep ice. Darker than snow, and GREENER and greyer than water: hue is what separates the two. */
uniform vec3  ice_deep : source_color = vec3(0.22, 0.40, 0.42);
/** Lighter, cloudier ice. */
uniform vec3  ice_light : source_color = vec3(0.56, 0.72, 0.72);
/** Scale of the deep and cloudy masses. */
uniform float ice_tint_scale : hint_range(0.005, 0.4) = 0.09;
/** Pale fracture lines. */
uniform vec3  ice_crack_color : source_color = vec3(0.80, 0.90, 0.94);
/** Scale of the crack pattern. Higher = more, shorter cracks. */
uniform float ice_crack_scale : hint_range(0.02, 2.0) = 0.35;
/** Crack line width. */
uniform float ice_crack_width : hint_range(0.002, 0.08) = 0.012;
/** Crack visibility. 0 = clean ice. */
uniform float ice_crack_strength : hint_range(0.0, 1.0) = 0.55;
/** Sky colour the ice picks up at a glancing view. Stands in for specular, which this shader disables. */
uniform vec3  ice_sheen_color : source_color = vec3(0.86, 0.92, 0.93);
/** Sheen amount. */
uniform float ice_sheen_strength : hint_range(0.0, 1.0) = 0.35;
/** Wind-blown snow lying in streaks across the sheet. Water never has it, so it is the clearest ice-or-water cue. 0 = bare ice. */
uniform float ice_dusting : hint_range(0.0, 1.0) = 0.45;
/** Scale of the snow streaks. */
uniform float ice_dusting_scale : hint_range(0.01, 1.0) = 0.22;
/** Sheen falloff. Lower = sheen reaches further toward the camera. */
uniform float ice_sheen_power : hint_range(0.5, 8.0) = 1.5;
/** Width of the frosted rim where ice meets other ground. */
uniform float ice_rim_width : hint_range(0.0, 0.6) = 0.25;
/** Softness of the frosted rim. */
uniform float ice_rim_softness : hint_range(0.01, 0.4) = 0.15;
/** Strength of the frosted rim. 0 = none. */
uniform float ice_rim_strength : hint_range(0.0, 1.0) = 0.7;

// ── Cliff treatment (steep faces: contact shadow + sparse cracks + top moss) ──
group_uniforms cliff_treatment;
/** Distinct rock tone, base contact shadow, sparse cracks, and top-settled moss. */
uniform bool  use_cliff_treatment = true;
/** Cool blue-grey rock tone (Ghibli target — keep cool, the purple ambient helps). */
uniform vec3  cliff_tint : source_color = vec3(0.44, 0.45, 0.48);
/** How strongly the cliff tint replaces the face albedo. */
uniform float cliff_tint_strength : hint_range(0.0, 1.0) = 0.5;
/** PRIMARY CUE: darken faces toward their base, where rocks stack (contact shadow). */
uniform float cliff_contact_strength : hint_range(0.0, 1.0) = 0.45;
/** World-Y height above a face's foot over which the contact shadow fades out. */
uniform float cliff_contact_height : hint_range(0.1, 4.0) = 1.2;
/** Seamless noise (reuse stone_noise_tex) for irregular crevices. */
uniform sampler2D cliff_crack_tex : hint_default_white, repeat_enable, filter_linear;
/** World-space scale of cracks. Higher = finer. */
uniform float cliff_crack_scale : hint_range(0.05, 2.0) = 0.5;
/** Depth of crevice darkening. Kept LOW — reference rock is smooth. */
uniform float cliff_crack_strength : hint_range(0.0, 0.8) = 0.15;
/** Moss colour settling on upward parts of the face. */
uniform vec3  cliff_moss : source_color = vec3(0.40, 0.50, 0.28);
/** Moss coverage. 0 = bare; raise for mossier ledges. */
uniform float cliff_moss_amount : hint_range(0.0, 1.0) = 0.0;
/** S11: fake rocky relief bent into the cliff-face normal so toon light breaks the flat wall into craggy rock (no geometry change). This is what stops tall steps reading as smooth extruded columns. */
uniform float cliff_relief_strength : hint_range(0.0, 1.0) = 0.5;
/** Scale of the cliff-face relief bumps (face-plane world units). */
uniform float cliff_relief_scale : hint_range(0.05, 2.0) = 0.5;
/** S11: vertical crevice facets — dark seams running DOWN the face that split one wide hex pane into stacked rock columns. The key de-extrusion cue. */
uniform float cliff_facet_strength : hint_range(0.0, 0.8) = 0.35;
/** Horizontal frequency of the vertical facet crevices. */
uniform float cliff_facet_scale : hint_range(0.2, 4.0) = 1.3;
/** Steepness above which a face counts as a sheer wall and gets the facet seams. Below it the face is a slope and stays smooth rock. 1 = never. */
uniform float cliff_wall_start : hint_range(0.5, 1.0) = 0.85;

// ── Painterly ground detail (mottling + small stones) ──────────
group_uniforms ground_detail;
/** Add value mottling, soil patches, and painted pebbles to the pastel ground. */
uniform bool      use_ground_detail = false;
/** Detail field (seamless or cellular NoiseTexture2D), sampled in world XZ. */
uniform sampler2D ground_detail_tex : hint_default_white, repeat_enable, filter_linear;
/** World-space scale of the ground detail field. */
uniform float     ground_detail_scale : hint_range(0.05, 2.0) = 0.6;
/** Soft value mottling across the ground. */
uniform float     ground_mottle : hint_range(0.0, 0.5) = 0.12;
/** Warm-brown soil colour blended into the detail patches. */
uniform vec3      soil_tint : source_color = vec3(0.52, 0.40, 0.28);
/** Soil-tint strength. 0 = off. */
uniform float     soil_tint_strength : hint_range(0.0, 1.0) = 0.0;
/** World-space scale of soil patches. Lower = bigger. */
uniform float     soil_tint_scale : hint_range(0.01, 1.0) = 0.12;
/** Cellular (Voronoi) NoiseTexture2D for painted pebbles. */
uniform sampler2D stone_tex : hint_default_white, repeat_enable, filter_linear;
/** World-space scale of the pebble field. */
uniform float     stone_scale : hint_range(0.05, 2.0) = 0.5;
/** Pebble colour. */
uniform vec3      rock_color : source_color = vec3(0.55, 0.52, 0.48);
/** Pebble coverage. 0 = none. */
uniform float     rock_amount : hint_range(0.0, 1.0) = 0.0;
/** How much of the pebble field becomes stone. */
uniform float     rock_threshold : hint_range(0.0, 1.0) = 0.42;
/** Pebble edge hardness. */
uniform float     rock_sharpness : hint_range(0.5, 16.0) = 5.0;
/** Per-pebble value jitter. */
uniform float     rock_variation : hint_range(0.0, 0.5) = 0.15;

/** Highlight emission colour (hover/move; added after lighting). */
uniform vec3 highlight_color = vec3(0.0);
/** Highlight emission intensity. 0 = none. */
uniform float highlight_strength : hint_range(0.0, 3.0) = 0.0;

// ── Water (water-layer tops: depth colour + ripple + shore foam) ──
group_uniforms water;
/** Shade water tiles with depth colour, toon ripple, and shore foam. */
uniform bool  use_water = true;
/** = (int)TileTerrainType.Water. VERIFY (grass=0, stone=2 confirmed; water likely 3). */
uniform int   water_layer = 3;
/** Shallow water colour (near shore / high ground). */
uniform vec3  water_shallow : source_color = vec3(0.30, 0.62, 0.78);
/** Deep water colour (low ground). Reads as the impassable barrier body. */
uniform vec3  water_deep : source_color = vec3(0.10, 0.26, 0.52);
/** World Y at/below which water is fully deep. */
uniform float water_deep_at : hint_range(-4.0, 2.0) = -1.0;
/** World Y at/above which water is fully shallow. */
uniform float water_shallow_at : hint_range(-2.0, 4.0) = 0.5;
/** Ripple flow direction (x, z). */
uniform vec2  water_flow = vec2(1.0, 0.35);
/** Big swell spatial size. Lower = broader. */
uniform float water_wave_scale : hint_range(0.01, 1.0) = 0.12;
/** Swell scroll speed. */
uniform float water_wave_speed : hint_range(0.0, 3.0) = 0.4;
/** Fine ripple spatial size. */
uniform float water_detail_scale : hint_range(0.1, 6.0) = 1.4;
/** Fine ripple scroll speed. */
uniform float water_detail_speed : hint_range(0.0, 3.0) = 0.3;
/** Ripple value variation strength. */
uniform float water_ripple_strength : hint_range(0.0, 0.6) = 0.18;
/** Sun-glint colour on ripple crests. */
uniform vec3  water_glint : source_color = vec3(0.80, 0.92, 1.0);
/** Glint intensity. */
uniform float water_glint_strength : hint_range(0.0, 1.0) = 0.25;
/** Bright shore foam where water meets land. */
uniform vec3  water_foam : source_color = vec3(0.92, 0.96, 1.0);
/** Foam band width (water-weight below this is foam). */
uniform float water_foam_width : hint_range(0.0, 0.6) = 0.30;
/** Foam edge softness. */
uniform float water_foam_softness : hint_range(0.01, 0.4) = 0.12;
/** Reuse stone_noise_tex (or wind noise) for the ripple. ASSIGN it. */
uniform sampler2D water_noise_tex : hint_default_black, repeat_enable, filter_linear;
/** World-space scale of the colour tonal drift. Lower = bigger colour masses. Drives variety, not height. */
uniform float water_tone_scale : hint_range(0.005, 0.4) = 0.06;
/** Fake-undulation strength: how hard the ripple perturbs the lit normal. The "moving surface" cue. */
uniform float water_normal_strength : hint_range(0.0, 1.0) = 0.3;

// ── Persistent hex grid lines ──────────────────────────────────
group_uniforms grid_lines;
/** Darken a thin furrow along every hex tile edge. */
uniform bool  use_grid_lines = false;
/** Colour of the grid furrow. */
uniform vec3  grid_line_color : source_color = vec3(0.18, 0.22, 0.16);
/** Must equal HexGridManager.HexRadius (set from code). */
uniform float grid_hex_radius = 1.0;
/** Line half-width in world units from each edge. */
uniform float grid_line_width : hint_range(0.0, 0.3) = 0.04;
/** Softness of the line's outer falloff. */
uniform float grid_line_softness : hint_range(0.001, 0.2) = 0.02;
/** Grid line opacity. 0 = off. */
uniform float grid_line_strength : hint_range(0.0, 1.0) = 0.4;
/** World Y below which grid lines fade out. Set from code to the map's waterline (HexGridManager.WaterPlane) — submerged grid lines read as hard geometric outlines beneath the organic water edge. -1000 = never fade. */
uniform float grid_fade_below_y = -1000.0;
/** Vertical span of the underwater grid fade. */
uniform float grid_fade_span : hint_range(0.01, 1.0) = 0.15;

// ── Imbuement response (the GROUND under an imbued tile) ───────
//
// OFF BY DEFAULT, and that is load-bearing. This shader draws every tile on the
// board; with use_imbuement_field false every line below is skipped and the file
// behaves exactly as it did. ImbuementField.Attach() is the only thing that
// turns it on, and it sets the texture and the switch together.
//
// This exists because clearing the grass off a tile is only half the job: what
// it reveals is the terrain's own albedo, and a bare green pad reads worse than
// the grass did. The ground has to agree that something happened to it.
//
// Same texture, same channels, same world-space lookup as painterly_grass —
// that shared field was the entire argument for building it as a texture rather
// than as per-instance data.
group_uniforms imbuement;

/** Master switch. ImbuementField.Attach sets this; never enable it by hand without also assigning the texture. */
uniform bool use_imbuement_field = false;

/**
 * Board-wide RGBA lookup from ImbuementField.cs. R=snow G=bare B=wet A=wither.
 * hint_default_transparent, NOT hint_default_black: Godot's default black is
 * (0,0,0,1) and alpha here is WITHER, so an unassigned texture would drain every
 * tile on the map.
 */
uniform sampler2D imbuement_field : hint_default_transparent, repeat_disable, filter_linear;

/** World XZ centre of the field. Must match ImbuementField.Origin. */
uniform vec2  field_origin = vec2(0.0, 0.0);

/** World units spanned by the field. Must match ImbuementField.Extent. */
uniform float field_extent = 96.0;

/** Colour bare ground tends toward — turned earth. Fire drives this to full and reads as char; Earth stops partway and reads as churned soil. */
uniform vec3  imbue_bare_color : source_color = vec3(0.26, 0.19, 0.13);

/** How far toward imbue_bare_color fully bare ground goes. */
uniform float imbue_bare_strength : hint_range(0.0, 1.0) = 0.85;

/** Colour snow-covered ground tends toward. */
uniform vec3  imbue_snow_color : source_color = vec3(0.86, 0.90, 0.95);

/** How far toward imbue_snow_color fully frosted ground goes. */
uniform float imbue_snow_strength : hint_range(0.0, 1.0) = 0.80;

/** Frost laid on SNOW ground shows as a dark ice glaze, not a white tint: white on white hid the tiles that slide. Other ground keeps the white dusting. */
uniform bool  imbue_frost_glazes_snow = true;

/** Colour wet ground tends toward. */
uniform vec3  imbue_wet_color : source_color = vec3(0.22, 0.28, 0.26);

/** How far toward imbue_wet_color fully soaked ground goes. */
uniform float imbue_wet_strength : hint_range(0.0, 1.0) = 0.45;

/** How far withered ground desaturates toward its own luminance. */
uniform float imbue_wither_strength : hint_range(0.0, 1.0) = 0.70;

group_uniforms;

// ── Vista de-emphasis (non-playable perimeter tiles) ───────────
group_uniforms vista;
/** PER-INSTANCE flag (Forward+ instance uniform), set to 1.0 by HexTile.MarkAsVista(). Vista tiles render without grid lines and slightly muted so the playable boundary stays readable. Playable tiles never set it (default 0 = no effect). */
instance uniform float vista_fade : hint_range(0.0, 1.0) = 0.0;
/** How far vista tiles desaturate toward grey. */
uniform float vista_desaturation : hint_range(0.0, 1.0) = 0.18;
/** How much vista tiles darken. */
uniform float vista_darken : hint_range(0.0, 0.6) = 0.05;
/** PER-INSTANCE horizon melt (0 = inner vista, 1 = outermost ring), set by HexTile.MarkAsVista from the ring index. Blends the tile toward horizon_color so the world dissolves into the atmosphere instead of ending on a rim. */
instance uniform float vista_horizon : hint_range(0.0, 1.0) = 0.0;
/** Colour the outer vista rings melt toward — set from code to the active theme's fog colour on every atmosphere apply. */
uniform vec3 horizon_color : source_color = vec3(0.75, 0.78, 0.82);
/** Horizon melt on vista tile TOP faces. Keep SUBTLE — the vista is close to the camera, and a strong colour melt at close range reads as frosted/icy geometry, not atmosphere. The scene fog handles the rest. */
uniform float horizon_strength : hint_range(0.0, 1.0) = 0.18;
/** Horizon melt on the outer SKIRT/void faces (the literal edge of the world). These can dissolve much harder than the tops — they're what reads as "the board ends here". */
uniform float horizon_skirt_strength : hint_range(0.0, 1.0) = 0.85;
/** PER-INSTANCE flag, 1.0 on the far-field mesh only (HexGridManager.FarField.cs). Enables the distance melt below. Hex tiles never set it. */
instance uniform float far_field : hint_range(0.0, 1.0) = 0.0;
/** World XZ the far-field melt is measured from (the board centre). Set from code. */
uniform vec2 far_field_center = vec2(0.0, 0.0);
/** Distance from the board centre where the far-field melt begins. Set from code. */
uniform float far_melt_start = 45.0;
/** Distance where the far-field melt reaches far_melt_strength. Set from code. */
uniform float far_melt_end = 230.0;
/** Strongest far-field melt toward horizon_color. Set from code. */
uniform float far_melt_strength : hint_range(0.0, 1.0) = 0.8;

// ── Shore splat dither ─────────────────────────────────────────
group_uniforms shore_dither;
/** Mottles the land↔water splat handoff with world noise so the bed transition reads as organic patches instead of a clean fade that kinks exactly at the hex boundary. */
uniform bool use_shore_dither = true;
// (Reuses the existing water_layer uniform from the water group below.)
/** Spatial scale of the dither noise (world units). Lower = larger, calmer patches. */
uniform float shore_dither_scale : hint_range(0.1, 4.0) = 0.55;
/** How far the noise pushes the handoff around. 0 = the old clean gradient. */
uniform float shore_dither_strength : hint_range(0.0, 1.5) = 0.4;

// NOTE: the former inline hash/value-noise helpers were REMOVED — that hash
// produced flat plateaus with straight lattice seams. Sample the shared
// ground-noise textures (stone_noise_tex etc.) for any procedural variation.

varying vec3 v_world_pos;
varying vec3 v_world_normal;
varying vec4 v_indices;
varying vec4 v_weights;
varying vec2 v_local_xz;
varying vec2 v_vista;     // UV2 from the continuous ground: x = 2 + mute, y = horizon melt. x below 1.5 = not supplied
varying float v_skirt;   // 1.0 on map-edge skirt faces (from vertex-colour alpha)

float toon_band(float x, float bands, float softness) {
	x = clamp(x, 0.0, 1.0);
	float scaled = x * bands;
	float lower = floor(scaled);
	float f = scaled - lower;
	float soft = smoothstep(0.5 - softness * 0.5, 0.5 + softness * 0.5, f);
	return (lower + soft) / bands;
}

void vertex() {
	v_world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_world_normal = MODEL_NORMAL_MATRIX * NORMAL;
	v_indices = CUSTOM0;
	v_weights = COLOR;
	v_skirt = COLOR.a;          // section-4 skirts set A=1; interior faces A=0
	v_local_xz = VERTEX.xz;
	v_vista = UV2;
}

vec3 sample_albedo(float layer, vec3 wp, vec3 bw) {
	vec3 cx = texture(terrain_textures, vec3(wp.zy * texture_scale, layer)).rgb;
	vec3 cy = texture(terrain_textures, vec3(wp.xz * texture_scale, layer)).rgb;
	vec3 cz = texture(terrain_textures, vec3(wp.xy * texture_scale, layer)).rgb;
	return cx * bw.x + cy * bw.y + cz * bw.z;
}

vec3 decode_n(vec3 s) {
	vec3 n = s * 2.0 - 1.0;
	if (flip_normal_y) n.y = -n.y;
	return n;
}

vec3 sample_normal_top(float layer, vec3 wp) {
	return decode_n(texture(terrain_normals, vec3(wp.xz * texture_scale, layer)).rgb);
}

vec3 sample_normal_wall(float layer, vec3 wp, vec3 bw) {
	vec3 nx = decode_n(texture(terrain_normals, vec3(wp.zy * texture_scale, layer)).rgb);
	vec3 nz = decode_n(texture(terrain_normals, vec3(wp.xy * texture_scale, layer)).rgb);
	float wsum = max(bw.x + bw.z, 0.0001);
	return (nx * bw.x + nz * bw.z) / wsum;
}

vec3 pastel_gradient(float t) {
	t = clamp(t, 0.0, 1.0);
	if (t < pastel_mid_pos)
		return mix(pastel_low, pastel_mid, t / max(pastel_mid_pos, 0.0001));
	return mix(pastel_mid, pastel_high, (t - pastel_mid_pos) / max(1.0 - pastel_mid_pos, 0.0001));
}

// Fracture lines run obliquely to the hexes on the flat and turn
// onto longer, shallower beds on banks.
vec2 rock_uv(vec3 p) {
	return vec2(0.93 * p.x - 0.37 * p.z, 0.37 * p.x + 0.93 * p.z + 0.54 * p.y);
}

// Both faces use the same gently inclined bedding plane. Projecting the
// height along the slope keeps strata together as a ridge changes direction.
vec3 strata_coords(vec3 p) {
	return vec3(p.x, p.y + dot(p.xz, vec2(0.085, -0.058)), p.z);
}

vec4 paint_at(vec2 p, vec2 dx, vec2 dy, vec2 scale) {
	return textureGrad(terrain_paint, p * scale, dx * scale, dy * scale);
}

vec3 rock_paint(vec3 wp, vec3 dx, vec3 dy, vec3 geom, float steep) {
	float hue = texture(stone_noise_tex, wp.xz * stone_tint_scale).r;
	float wash = texture(stone_noise_tex, wp.xz * stone_mottle_scale + vec2(0.37, 0.61)).r;
	float elev = smoothstep(stone_elev_low, stone_elev_high, wp.y);
	vec3 c = mix(stone_cool, stone_warm, hue);
	if (use_terrain_paint) {
		vec2 scale = vec2(stone_paint_scale);
		vec4 marks = paint_at(rock_uv(wp), rock_uv(dx), rock_uv(dy), scale);
		float side = smoothstep(0.025, 0.38, steep);
		vec3 bed = strata_coords(wp);
		if (side > 0.001) {
			vec3 bx = strata_coords(dx);
			vec3 by = strata_coords(dy);
			vec2 face_scale = scale * vec2(0.76, 1.13);
			vec4 x_face = paint_at(bed.zy, bx.zy, by.zy, face_scale);
			vec4 z_face = paint_at(bed.xy, bx.xy, by.xy, face_scale);
			float z_weight = geom.z * geom.z / max(0.001, dot(geom.xz, geom.xz));
			marks = mix(marks, mix(x_face, z_face, z_weight), side);
		}
		// The wash crosses the whole outcrop. Individual planes can borrow
		// a different hue without drawing a border around every stone.
		float pigment = (marks.b - 0.5) * 0.39 + (wash - 0.5) * 0.16;
		float warmth = 0.27 + (hue - 0.5) * 0.68 + 0.40 * elev - 0.20 * side;
		warmth = smoothstep(0.05, 0.98, warmth + pigment + (marks.r - 0.5) * 0.48);
		c = mix(stone_cool, stone_warm, warmth);
		c *= 1.0 - 0.22 * side;
		c *= pool_colour(sun_pool(stone_noise_tex, wp.xz, marks.b), 0.34);
		// Soften seams at tactical zoom, keeping the broad colour groups.
		float footprint = max(dot(dx, dx), dot(dy, dy));
		float detail = 1.0 - 0.45 * smoothstep(0.0001, 0.0016, footprint);
		c *= 1.0 + ((marks.r - 0.5) * 0.96 + pigment * 0.61) * detail;
		c = mix(c, stone_chalk, smoothstep(0.68, 0.9, marks.r + pigment * 0.35) * 0.53 * detail);
		// Let moss follow sheltered joints, with a few yellow tips in light.
		vec3 lichen = stone_lichen * (0.46 + marks.b * 0.82 + marks.a * 0.57);
		c = mix(c, lichen, marks.g * stone_lichen_strength * (1.0 - steep) * (1.2 - 0.62 * hue));
		c = mix(c, stone_chalk, marks.a * smoothstep(0.47, 0.76, wash) * 0.68);
	}
	float bed_y = use_terrain_paint ? strata_coords(wp).y + wash * 0.12 : wp.y + wash * 0.37;
	float band = sin(bed_y * stone_strata_freq * 3.14159);
	c *= 1.0 + band * stone_strata_strength * steep + (wash - 0.5) * stone_mottle * 2.0;
	return mix(c, min(c * 1.3 + vec3(0.06, 0.05, 0.03), vec3(1.0)), elev * stone_elev_lighten);
}

// One splat layer's albedo and top normal, sampled only where it can show. Uses
// explicit gradients (taken once, outside any branch), so skipping a lookup can
// never disturb the mip level of its neighbours.
void lean_layer(float layer, float wt, vec3 tp, vec3 bw,
		vec2 dx_zy, vec2 dy_zy, vec2 dx_xz, vec2 dy_xz, vec2 dx_xy, vec2 dy_xy,
		inout vec3 alb, inout vec3 nrm) {
	if (wt <= 0.001) {
		return;
	}
	int l = int(layer + 0.5);
	if (((flat_normal_layers >> l) & 1) == 1) {
		nrm.z += wt;
	} else {
		nrm += decode_n(textureGrad(terrain_normals, vec3(tp.xz, layer), dx_xz, dy_xz).rgb) * wt;
	}
	if (((flat_albedo_layers >> l) & 1) == 1) {
		alb += layer_colors[l].rgb * wt;
		return;
	}
	vec3 c = vec3(0.0);
	float used = 0.0;
	if (bw.x > 0.01) {
		c += textureGrad(terrain_textures, vec3(tp.zy, layer), dx_zy, dy_zy).rgb * bw.x;
		used += bw.x;
	}
	if (bw.y > 0.01) {
		c += textureGrad(terrain_textures, vec3(tp.xz, layer), dx_xz, dy_xz).rgb * bw.y;
		used += bw.y;
	}
	if (bw.z > 0.01) {
		c += textureGrad(terrain_textures, vec3(tp.xy, layer), dx_xy, dy_xy).rgb * bw.z;
		used += bw.z;
	}
	alb += c / max(used, 0.0001) * wt;
}

void fragment() {
	vec3 geom = normalize(v_world_normal);
	vec3 bw = pow(abs(geom), vec3(triplanar_sharpness));
	bw /= (bw.x + bw.y + bw.z);

	vec4 w = v_weights;

	// 1 above the map waterline, 0 submerged (waterline pushed from code;
	// -1000 when the map has no water → always 1).
	// The far field always counts as dry land (its water sinks under the backdrop plane).
	float above_water = max(smoothstep(grid_fade_below_y - grid_fade_span, grid_fade_below_y, v_world_pos.y), far_field);

	// ── Shore splat dither: organic land↔water texture handoff ──
	// Strength fades CONTINUOUSLY through the waterline (a hard submerged
	// gate leaves a visible seam mid-band) and is zero on dry land, so water
	// texture can never be pushed onto the emerged bank.
	float dither_amt = use_shore_dither && v_skirt < 0.75
		? shore_dither_strength * (1.0 - above_water)
		: 0.0;
	if (dither_amt > 0.01) {
		vec4 is_water = vec4(
			abs(v_indices.r - float(water_layer)) < 0.5 ? 1.0 : 0.0,
			abs(v_indices.g - float(water_layer)) < 0.5 ? 1.0 : 0.0,
			abs(v_indices.b - float(water_layer)) < 0.5 ? 1.0 : 0.0,
			abs(v_indices.a - float(water_layer)) < 0.5 ? 1.0 : 0.0);
		float total_w = max(w.r + w.g + w.b + w.a, 0.0001);
		float frac = dot(w, is_water) / total_w;
		if (frac > 0.02 && frac < 0.98) {
			// Second octave rotated ~37° so the value-noise grid alignment
			// can't read as blocky squares along the transition.
			vec2 dp = v_world_pos.xz * shore_dither_scale;
			vec2 dr = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * dp;
			float n = texture(stone_noise_tex, dp * 0.15).r * 0.6
				+ texture(stone_noise_tex, dr * 0.4 + vec2(0.13, 0.71)).r * 0.4;
			float shifted = clamp(frac + (n - 0.5) * dither_amt, 0.0, 1.0);
			// gentle contrast: painted patches, not mud
			shifted = mix(shifted, smoothstep(0.2, 0.8, shifted), 0.45);
			float ws = shifted / max(frac, 0.001);
			float ls = (1.0 - shifted) / max(1.0 - frac, 0.001);
			w *= mix(vec4(ls), vec4(ws), is_water);
		}
	}
	w /= max(w.r + w.g + w.b + w.a, 0.0001);

	// ── Base terrain albedo ──────────────────────────────────────
	// Texture-space position and its screen gradients, taken here, outside every branch.
	vec3 world_dx = dFdx(v_world_pos);
	vec3 world_dy = dFdy(v_world_pos);
	vec3 tp = v_world_pos * texture_scale;
	vec2 dx_zy = dFdx(tp.zy);
	vec2 dy_zy = dFdy(tp.zy);
	vec2 dx_xz = dFdx(tp.xz);
	vec2 dy_xz = dFdy(tp.xz);
	vec2 dx_xy = dFdx(tp.xy);
	vec2 dy_xy = dFdy(tp.xy);

	vec3 terrain_albedo = vec3(0.0);
	vec3 terrain_n = vec3(0.0);
	if (lean_sampling) {
		lean_layer(v_indices.r, w.r, tp, bw, dx_zy, dy_zy, dx_xz, dy_xz, dx_xy, dy_xy, terrain_albedo, terrain_n);
		lean_layer(v_indices.g, w.g, tp, bw, dx_zy, dy_zy, dx_xz, dy_xz, dx_xy, dy_xy, terrain_albedo, terrain_n);
		lean_layer(v_indices.b, w.b, tp, bw, dx_zy, dy_zy, dx_xz, dy_xz, dx_xy, dy_xy, terrain_albedo, terrain_n);
		lean_layer(v_indices.a, w.a, tp, bw, dx_zy, dy_zy, dx_xz, dy_xz, dx_xy, dy_xy, terrain_albedo, terrain_n);
	} else {
		terrain_albedo =
			sample_albedo(v_indices.r, v_world_pos, bw) * w.r +
			sample_albedo(v_indices.g, v_world_pos, bw) * w.g +
			sample_albedo(v_indices.b, v_world_pos, bw) * w.b +
			sample_albedo(v_indices.a, v_world_pos, bw) * w.a;

		terrain_n =
			sample_normal_top(v_indices.r, v_world_pos) * w.r +
			sample_normal_top(v_indices.g, v_world_pos) * w.g +
			sample_normal_top(v_indices.b, v_world_pos) * w.b +
			sample_normal_top(v_indices.a, v_world_pos) * w.a;
	}

	// ── Cliff layer (rock) ───────────────────────────────────────
	// Painterly rock (strata + elevation) instead of the flat cliff-layer
	// texture sample — the empty slot rendered steep faces as solid grey,
	// the biggest reason mountains read as clay.
	float cl = float(cliff_layer);
	float steep = 1.0 - abs(geom.y);
	float cliff_mix = smoothstep(0.0, 1.0,
		clamp((steep - cliff_blend_start) * cliff_blend_sharpness, 0.0, 1.0));

	// Stone tiles and cliffs use one paint sample even on the transition.
	vec4 stone_layers = vec4(1.0) - step(vec4(0.5), abs(v_indices - vec4(float(stone_layer))));
	float stone_weight = use_stone_ground ? dot(stone_layers, w) : 0.0;
	vec4 grass_layers = vec4(1.0) - step(vec4(0.5), abs(v_indices - vec4(float(grass_layer))));
	vec4 forest_layers = vec4(1.0) - step(vec4(0.5), abs(v_indices - vec4(float(forest_layer))));
	float grass_weight = use_pastel_ground ? dot(grass_layers, w) : 0.0;
	float forest_weight = use_terrain_paint ? dot(forest_layers, w) : 0.0;
	vec3 cliff_albedo = vec3(0.5);
	if (!lean_sampling || max(cliff_mix, stone_weight) > 0.001) {
		cliff_albedo = rock_paint(v_world_pos, world_dx, world_dy, geom, steep);
	}
	vec3 cliff_n = vec3(0.0, 0.0, 1.0);
	if (!lean_sampling) {
		cliff_n = sample_normal_wall(cl, v_world_pos, bw);
	} else if (cliff_mix > 0.001 && ((flat_normal_layers >> cliff_layer) & 1) == 0) {
		vec3 wnx = decode_n(textureGrad(terrain_normals, vec3(tp.zy, cl), dx_zy, dy_zy).rgb);
		vec3 wnz = decode_n(textureGrad(terrain_normals, vec3(tp.xy, cl), dx_xy, dy_xy).rgb);
		cliff_n = (wnx * bw.x + wnz * bw.z) / max(bw.x + bw.z, 0.0001);
	}
	// No cliff retexture UNDERWATER: shore-corner welds create steep little
	// bed wedges that this slope test painted dark grey — the "black
	// triangles at land-water corners" bug. Submerged slopes keep their own
	// texture; the water surface provides the depth mood instead.
	cliff_mix *= above_water;

	// Snow drapes slopes. Without this every ramp between two snow tiles crossed the
	// steepness line and was repainted as striped rock, which drew a dark band round
	// each hex. Only near-vertical faces (real cliff walls) stay rock.
	float snow_drape_w = 0.0;
	if (use_snow_ground) {
		float dsl = float(snow_layer);
		snow_drape_w =
			(abs(v_indices.r - dsl) < 0.5 ? w.r : 0.0) +
			(abs(v_indices.g - dsl) < 0.5 ? w.g : 0.0) +
			(abs(v_indices.b - dsl) < 0.5 ? w.b : 0.0) +
			(abs(v_indices.a - dsl) < 0.5 ? w.a : 0.0);
		snow_drape_w *= snow_drape * (1.0 - smoothstep(snow_drape_wall, snow_drape_wall + 0.08, steep));
		cliff_mix *= 1.0 - snow_drape_w;
	}

	vec3 albedo = mix(terrain_albedo, cliff_albedo, cliff_mix);
	vec3 tn = normalize(mix(terrain_n, cliff_n, cliff_mix));

	albedo *= mix(1.0, 1.0 - wall_darkening, cliff_mix);

	// Skirt detection: section-4 boundary faces carry vertex-colour alpha = 1.
	// THRESHOLD 0.75, NOT 0.5: COLOR.a doubles as the slot-3 corner splat
	// weight, which legitimately reaches EXACTLY 0.5 at shore corners
	// (2-member texture component: own + one land neighbour, water excluded).
	// step(0.5, ...) misread those fragments as skirt faces and painted them
	// skirt_color (near-black) — THE black-triangle-at-shore-corners bug,
	// identified via the debug_surfaces magenta classification. Ancient: it
	// predates the water work (the old "grey triangles at water corners").
	float is_skirt = step(0.75, v_skirt);

	// Compose meadow and woodland once. Sequential overlays let the old
	// base textures leak through most strongly where the two regions meet.
	float meadow = grass_weight * pastel_strength;
	float woods = forest_weight * forest_strength;
	float cover = meadow + woods;
	if (cover > 0.001) {
		vec2 p = v_world_pos.xz;
		// Distant meadow keeps its broad colour. Fade the old soil grain
		// and small pebbles out before skipping their three lookups.
		float fine = use_terrain_paint ? 1.0 - smoothstep(24.0, 45.0, -VERTEX.z) : 1.0;
		vec3 roots = vec3(0.0);
		if (meadow > 0.0) {
			float gt = pastel_from_noise
				? texture(pastel_noise_tex, p * pastel_noise_scale).r
				: smoothstep(pastel_height_low, pastel_height_high, v_world_pos.y);
			roots = pastel_gradient(gt);
			if (use_ground_detail && fine > 0.0) {
				vec3 base = roots;
				float d = texture(ground_detail_tex, p * ground_detail_scale).r;
				roots *= 1.0 + (d - 0.5) * ground_mottle * 2.0;
				float st = texture(ground_detail_tex, p * soil_tint_scale).r;
				roots = mix(roots, soil_tint, smoothstep(0.35, 0.85, st) * soil_tint_strength);
				float sd = texture(stone_tex, p * stone_scale).r;
				float rock = (1.0 - smoothstep(rock_threshold, rock_threshold + 1.0 / rock_sharpness, sd)) * rock_amount;
				vec3 stone = rock_color * (1.0 + (sd - 0.5) * rock_variation * 2.0);
				roots = mix(base, mix(roots, stone, rock), fine);
			}
		}
		vec3 floor_col = roots;
		if (use_terrain_paint) {
			// Carry short marks over sloping banks instead of stretching them down the face.
			vec2 flow = p + v_world_pos.y * vec2(0.28, -0.59);
			vec2 fx = world_dx.xz + world_dx.y * vec2(0.28, -0.59);
			vec2 fy = world_dy.xz + world_dy.y * vec2(0.28, -0.59);
			vec4 leaf = paint_at(flow, fx, fy, vec2(0.105, 0.08));
			float light_pool = texture(stone_noise_tex, p * 0.056).r;
			float sun = sun_pool(stone_noise_tex, p, leaf.b);
			float value = light_pool + (leaf.b - 0.5) * 0.46;
			roots = mix(roots, forest_moss, 0.34 * smoothstep(0.42, 0.80, value));
			roots *= (0.78 + leaf.b * 0.42) * pool_colour(sun, 0.68);
			if (woods > 0.0) {
				vec4 moss = paint_at(flow.yx, fx.yx, fy.yx, vec2(0.18, 0.23));
				// Roll lighter greens around the shoulder and let gold flecks thin
				// toward steep faces. The two palettes share the same broken edge.
				value += (moss.b - 0.5) * 0.28 + 0.048 - 0.17 * smoothstep(0.04, 0.35, steep);
				vec3 litter = mix(forest_shade, forest_moss, smoothstep(0.28, 0.85, value));
				litter *= 0.68 + moss.b * 0.46 + leaf.g * 0.38;
				litter = mix(litter, forest_moss, pool_strength * sun * 0.39);
				float leaves = max(leaf.a, moss.a * 0.7) * smoothstep(0.39, 0.68, value + leaf.g * 0.34);
				leaves *= 1.0 - smoothstep(0.10, 0.48, steep);
				leaves *= mix(1.0, 0.52 + 0.60 * sun, pool_strength);
				floor_col = mix(litter, forest_leaf, leaves) * pool_colour(sun, 1.0);
				// A cool wash anchors each root flare. Let the leaf litter
				// break the edge and lose the small patches at battle distance.
				if (root_ground_rect.z > 0.0 && -VERTEX.z < 22.0) {
					vec2 uv = (p - root_ground_rect.xy) / root_ground_rect.zw;
					float shade = textureLod(root_ground, uv, 0.0).g;
					shade *= (0.78 + 0.44 * moss.b) * (1.0 - smoothstep(9.0, 22.0, -VERTEX.z));
					floor_col *= vec3(1.0) - shade * vec3(0.76, 0.63, 0.34);
				}
				// Feather the undergrowth under the last short blades.
				float edge = 4.0 * meadow * woods;
				roots = mix(roots, floor_col, edge * (0.28 + 0.55 * leaf.b));
			}
		}
		vec3 undergrowth = mix(roots, floor_col, woods / cover);
		albedo = mix(albedo, undergrowth, cover * (1.0 - cliff_mix) * (1.0 - is_skirt));
	}

	// Snow cover settles on stone tops, leaving rock showing in patches.
	if (stone_weight > 0.001) {
		float stone_snow_n = texture(stone_noise_tex, v_world_pos.xz * 0.19 + vec2(0.45, 0.08)).r;
		vec3 stone_col = mix(cliff_albedo, snow_lit, snow_cover_mask(geom.y * snow_on_stone, stone_snow_n));
		vec2 contact_uv = (v_world_pos.xz - rock_contact_corner) / max(rock_contact_span, 0.001);
		float contact = texture(rock_contacts, contact_uv).r * rock_contact_strength;
		stone_col *= vec3(1.0) - contact * vec3(1.0, 0.93, 0.79);
		float stone_mask = (1.0 - cliff_mix) * stone_strength * stone_weight * (1.0 - is_skirt);
		albedo = mix(albedo, stone_col, stone_mask);
	}

	// ── Sand ground tonal mass (sand tops only) ──────────────────
	if (use_sand_ground) {
		float sdl = float(sand_layer);
		float sand_weight =
			(abs(v_indices.r - sdl) < 0.5 ? w.r : 0.0) +
			(abs(v_indices.g - sdl) < 0.5 ? w.g : 0.0) +
			(abs(v_indices.b - sdl) < 0.5 ? w.b : 0.0) +
			(abs(v_indices.a - sdl) < 0.5 ? w.a : 0.0);

		if (sand_weight > 0.001) {
			// Noise from the SHARED ground-noise texture (stone_noise_tex — the
			// same sampler the stone treatment uses). The earlier inline hash
			// noise produced flat plateaus meeting at perfectly straight lattice
			// seams across the map. Two rotated octaves for organic dune masses.
			vec2 sp = v_world_pos.xz * sand_tint_scale;
			vec2 spr = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * sp;
			float dune = texture(stone_noise_tex, sp).r * 0.6
				+ texture(stone_noise_tex, spr * 2.3 + vec2(0.31, 0.77)).r * 0.4;
			vec4 swath = vec4(0.5, 0.0, 0.5, 0.0);
			if (use_terrain_paint) {
				swath = paint_at(v_world_pos.xz, world_dx.xz, world_dy.xz, vec2(0.78, 0.92) * sand_stroke_scale);
			}
			float stroke = (swath.b - 0.5) * sand_stroke_strength;
			float valley = smoothstep(0.16, 0.86, dune - stroke);
			vec3 sand_col = mix(sand_light, sand_warm, valley);
			// Cool lavender shadows under broken scallops of windblown sand.
			sand_col = mix(sand_col, sand_warm.bgr, swath.g * (0.09 + valley * 0.12));
			float smv = texture(stone_noise_tex, v_world_pos.xz * sand_mottle_scale + vec2(0.41, 0.12)).r;
			sand_col *= 1.0 + stroke * 0.85 + (smv - 0.5) * sand_mottle;
			// Group pale and dark grains in the hollows, leaving stretches
			// of uninterrupted warm colour between them.
			float grit = smoothstep(0.33, 0.77, smv + swath.g * 0.18) * swath.a;
			vec3 grain = mix(sand_warm * 0.4, sand_light * 1.55, smoothstep(0.44, 0.56, swath.b));
			sand_col = mix(sand_col, grain, grit);

			float sand_mask = (1.0 - cliff_mix) * sand_strength * sand_weight * (1.0 - is_skirt);
			albedo = mix(albedo, sand_col, sand_mask);

			// FAKE UNDULATION (water-section trick): bend the normal with the
			// dune-noise gradient so toon light rolls across the sand and the
			// low-poly facets stop reading through the flat colour.
			float eps = 0.02;
			vec2 sp2 = v_world_pos.xz * sand_tint_scale * 2.0;
			float hR = texture(stone_noise_tex, sp2 + vec2(eps, 0.0)).r - texture(stone_noise_tex, sp2 - vec2(eps, 0.0)).r;
			float hU = texture(stone_noise_tex, sp2 + vec2(0.0, eps)).r - texture(stone_noise_tex, sp2 - vec2(0.0, eps)).r;
			vec3 sn = normalize(vec3(-hR * sand_normal_strength * 8.0, 1.0, -hU * sand_normal_strength * 8.0));
			tn = normalize(mix(tn, sn, sand_mask));
		}
	}

	// ── Snow ground (snow tops only) ─────────────────────────────
	// Kept outside the block: the imbuement pass reads it to glaze frost on snow.
	float snow_ground_weight = 0.0;
	if (use_snow_ground) {
		float snl = float(snow_layer);
		float snow_weight =
			(abs(v_indices.r - snl) < 0.5 ? w.r : 0.0) +
			(abs(v_indices.g - snl) < 0.5 ? w.g : 0.0) +
			(abs(v_indices.b - snl) < 0.5 ? w.b : 0.0) +
			(abs(v_indices.a - snl) < 0.5 ? w.a : 0.0);
		snow_ground_weight = snow_weight;

		if (snow_weight > 0.001) {
			// Drift masses from the shared ground noise, two rotated octaves.
			vec2 np = v_world_pos.xz * snow_tint_scale;
			vec2 npr = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * np;
			float drift = texture(stone_noise_tex, np).r * 0.8
				+ texture(stone_noise_tex, npr * 2.3 + vec2(0.57, 0.19)).r * 0.2;

			// Hollows go blue. Crests stay warm white.
			float hollow = 1.0 - smoothstep(0.20, 0.70, drift);
			vec3 snow_col = mix(snow_lit, snow_shade, hollow * snow_shade_amount);

			float nmv = texture(stone_noise_tex, v_world_pos.xz * snow_mottle_scale + vec2(0.23, 0.48)).r;
			snow_col *= 1.0 + (nmv - 0.5) * snow_mottle * 2.0;

			// Dry ground breaking through thin snow: the warm accent.
			float bn = mix(texture(stone_noise_tex, v_world_pos.xz * snow_bare_scale + vec2(0.71, 0.33)).r,
				texture(stone_noise_tex, npr * 5.1 + vec2(0.11, 0.86)).r, snow_bare_speckle);
			float bare = (1.0 - smoothstep(snow_bare_amount, snow_bare_amount + 0.04, bn)) * step(0.001, snow_bare_amount);
			snow_col = mix(snow_col, snow_bare_color * (0.85 + nmv * 0.3), bare);

			float snow_mask = (1.0 - cliff_mix) * snow_strength * snow_weight * (1.0 - is_skirt);
			albedo = mix(albedo, snow_col, snow_mask);

			// Fake drift relief. Tangent space, Z up: NORMAL_MAP reads X and Y only.
			float seps = 0.02;
			vec2 np2 = np;
			float dR = texture(stone_noise_tex, np2 + vec2(seps, 0.0)).r - texture(stone_noise_tex, np2 - vec2(seps, 0.0)).r;
			float dU = texture(stone_noise_tex, np2 + vec2(0.0, seps)).r - texture(stone_noise_tex, np2 - vec2(0.0, seps)).r;
			vec3 dn = normalize(vec3(-dR * snow_normal_strength * 8.0, -dU * snow_normal_strength * 8.0, 1.0));
			tn = normalize(mix(tn, dn, snow_mask * (1.0 - bare)));
		}
	}

	// ── Ice ground (ice tops only) ───────────────────────────────
	if (use_ice_ground) {
		float il = float(ice_layer);
		float ice_weight =
			(abs(v_indices.r - il) < 0.5 ? w.r : 0.0) +
			(abs(v_indices.g - il) < 0.5 ? w.g : 0.0) +
			(abs(v_indices.b - il) < 0.5 ? w.b : 0.0) +
			(abs(v_indices.a - il) < 0.5 ? w.a : 0.0);

		if (ice_weight > 0.001) {
			// Deep and cloudy masses.
			float itone = texture(stone_noise_tex, v_world_pos.xz * ice_tint_scale + vec2(0.62, 0.15)).r;
			vec3 ice_col = mix(ice_deep, ice_light, itone);

			// Cracks: thin contour lines of the shared noise, at two scales.
			vec2 cp = v_world_pos.xz * ice_crack_scale;
			vec2 cpr = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * cp;
			float c1 = abs(texture(stone_noise_tex, cp).r - 0.5);
			float c2 = abs(texture(stone_noise_tex, cpr * 2.1 + vec2(0.37, 0.91)).r - 0.5);
			float crack = max(1.0 - smoothstep(0.0, ice_crack_width, c1),
				(1.0 - smoothstep(0.0, ice_crack_width * 0.6, c2)) * 0.6);
			ice_col = mix(ice_col, ice_crack_color, crack * ice_crack_strength);

			// Wind-blown snow in long streaks (stretched along X, like the sand strokes).
			float dust = texture(stone_noise_tex, vec2(v_world_pos.x * 0.3, v_world_pos.z) * ice_dusting_scale + vec2(0.19, 0.64)).r;
			dust = smoothstep(1.0 - ice_dusting * 0.6, 1.0 - ice_dusting * 0.6 + 0.12, dust);
			ice_col = mix(ice_col, snow_lit, dust * 0.85);

			// Sky sheen at a glancing view (specular is disabled in this shader).
			float ndv = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
			ice_col = mix(ice_col, ice_sheen_color, pow(1.0 - ndv, ice_sheen_power) * ice_sheen_strength);

			// Frosted rim where the sheet meets other ground.
			float irim = 1.0 - smoothstep(ice_rim_width, ice_rim_width + ice_rim_softness, ice_weight);
			ice_col = mix(ice_col, snow_lit, irim * ice_rim_strength);

			float ice_mask = (1.0 - cliff_mix) * ice_strength * ice_weight * (1.0 - is_skirt);
			albedo = mix(albedo, ice_col, ice_mask);

			// A sheet of ice is smooth: flatten the normal against the drifted snow around it.
			tn = normalize(mix(tn, vec3(0.0, 0.0, 1.0), ice_mask));
		}
	}

	// ── Slope dirt / scree (S9): earth on moderate slopes ────────
	// Lives in the band between grass tops and rock cliffs: ramps in above
	// slope_dirt_start and fades out as cliff_mix (rock) takes over, so the
	// progression reads grass → earth → rock. Gated to dry, above-water,
	// non-skirt faces so it never muddies water beds or the map-edge skirt.
	if (use_slope_dirt) {
		float dirt = smoothstep(slope_dirt_start, slope_dirt_start + slope_dirt_soft, steep);
		dirt *= (1.0 - cliff_mix) * above_water * (1.0 - is_skirt) * slope_dirt_strength * (1.0 - snow_drape_w);
		// The painted rock and root layers supply their own slope colours.
		if (use_terrain_paint) {
			float mossy_bank = cover * (1.0 - smoothstep(0.22, 0.64, steep));
			dirt *= 1.0 - clamp(mossy_bank + stone_weight * stone_strength, 0.0, 1.0);
		}
		if (dirt > 0.001) {
			float dn = texture(stone_noise_tex, v_world_pos.xz * slope_dirt_noise_scale).r * 0.6
				+ texture(stone_noise_tex, v_world_pos.xz * slope_dirt_noise_scale * 2.7 + vec2(5.3, 1.9)).r * 0.4;
			vec3 dirt_col = mix(slope_dirt_low, slope_dirt_high, dn);
			albedo = mix(albedo, dirt_col, dirt);
		}
	}

	// ── Water (water-layer tops only) ────────────────────────────
	if (use_water) {
		float wl = float(water_layer);
		float water_weight =
			(abs(v_indices.r - wl) < 0.5 ? w.r : 0.0) +
			(abs(v_indices.g - wl) < 0.5 ? w.g : 0.0) +
			(abs(v_indices.b - wl) < 0.5 ? w.b : 0.0) +
			(abs(v_indices.a - wl) < 0.5 ? w.a : 0.0);

		if (!lean_sampling || water_weight > 0.001) {
		vec2 ndir = normalize(water_flow);
		vec2 perp = vec2(-ndir.y, ndir.x);
		float along = dot(v_world_pos.xz, ndir);
		float across = dot(v_world_pos.xz, perp);

		// Two ripple layers moving in DIFFERENT directions (crossed flow) so the
		// surface doesn't all translate one way. Slow — water moves under grass.
		float wave = texture(water_noise_tex,
			vec2(along * water_wave_scale + TIME * water_wave_speed, across * water_wave_scale)).r * 2.0 - 1.0;
		float det = texture(water_noise_tex,
			vec2(across * water_detail_scale + TIME * water_detail_speed, along * water_detail_scale)).r * 2.0 - 1.0;

		// Tonal-mass colour drift (NOT height) — low-freq world-space, like stone.
		// This is what gives the pool cool/warm variety instead of one flat blue.
		float tone = texture(water_noise_tex, v_world_pos.xz * water_tone_scale + vec2(0.4, 0.7)).r;
		vec3 wcol = mix(water_deep, water_shallow, tone);

		// Ripple value variation on top of the tonal drift.
		wcol *= 1.0 + (wave * 0.6 + det * 0.4) * water_ripple_strength;

		// FAKE UNDULATION: perturb the surface normal with the ripple gradient so
		// toon lighting bands across the "waves". No geometry change, no seam risk.
		vec3 wn = normalize(vec3(wave * water_normal_strength, 1.0, det * water_normal_strength));
		tn = normalize(mix(tn, wn, water_weight * (1.0 - is_skirt)));

		// Glint on crests — does NOT scroll with the flow, so it shimmers in place
		// instead of gliding. Sampled static-ish for a sparkle that sits on the water.
		float crest = smoothstep(0.5, 0.9, texture(water_noise_tex,
			v_world_pos.xz * water_detail_scale + vec2(TIME * 0.05)).r);
		wcol += water_glint * crest * water_glint_strength;

		// Shore foam.
		float foam = 1.0 - smoothstep(water_foam_width, water_foam_width + water_foam_softness, water_weight);
		wcol = mix(wcol, water_foam, foam);

		float water_mask = water_weight * (1.0 - is_skirt);
		albedo = mix(albedo, wcol, water_mask);
		}
	}

	// ── Cliff treatment (interior steep faces only — skirts excluded) ──
	if (use_cliff_treatment && (!lean_sampling || cliff_mix > 0.001)) {
		float face = cliff_mix * (1.0 - is_skirt);
		// How close this face is to a true vertical wall. The facet seams and base shadow
		// were drawn for sheer walls. On the continuous ground a cliff is a steep slope,
		// and there they stretch into blocky dark shapes, so they fade out with the lean.
		float wallness = smoothstep(cliff_wall_start, cliff_wall_start + 0.12, steep);

		vec3 cliff_col = mix(albedo, cliff_tint, cliff_tint_strength);

		// Sparse irregular crevices (kept low — reference rock is smooth).
		// Sample on the face plane so cracks run down the wall, not around it.
		vec2 crack_uv = mix(v_world_pos.zy, v_world_pos.xy, step(abs(geom.x), abs(geom.z)));
		float crack = texture(cliff_crack_tex, crack_uv * cliff_crack_scale).r;
		cliff_col *= 1.0 - (1.0 - smoothstep(0.35, 0.55, crack)) * cliff_crack_strength;

		// Top-settled moss: bias to the more upward-facing part of the band.
		float upface = smoothstep(0.15, 0.5, geom.y);
		float li = texture(cliff_crack_tex, crack_uv * cliff_crack_scale * 0.4 + vec2(0.7, 0.2)).r;
		cliff_col = mix(cliff_col, cliff_moss, smoothstep(0.6, 0.9, li) * upface * cliff_moss_amount);

		// Snow cover settles on the upward parts of the face, the same place moss does.
		cliff_col = mix(cliff_col, snow_lit, snow_cover_mask(upface, li));

		// S11 — vertical facet crevices: dark seams running DOWN the face that
		// split one wide flat hex pane into stacked rock columns. Keyed on the
		// horizontal position across the face, wandered by noise so seams
		// aren't evenly spaced. This is the primary "stop reading as an
		// extruded prism" cue.
		float acrossf = crack_uv.x * cliff_facet_scale + texture(cliff_crack_tex, crack_uv * 0.25).r * 0.8;
		float seam = abs(fract(acrossf) - 0.5) * 2.0;
		seam = 1.0 - smoothstep(0.0, 0.16, seam);
		cliff_col *= 1.0 - seam * cliff_facet_strength * wallness;

		// S11 — fake rocky relief: bend the working normal on the face plane so
		// toon light rolls over crags instead of a mirror-flat wall (the sand /
		// water undulation trick, applied to cliffs). No geometry change.
		vec2 rp = crack_uv * cliff_relief_scale;
		float rR = texture(cliff_crack_tex, rp + vec2(0.03, 0.0)).r - texture(cliff_crack_tex, rp - vec2(0.03, 0.0)).r;
		float rU = texture(cliff_crack_tex, rp + vec2(0.0, 0.03)).r - texture(cliff_crack_tex, rp - vec2(0.0, 0.03)).r;
		vec3 relief_n = normalize(vec3(rR * cliff_relief_strength * 6.0, rU * cliff_relief_strength * 6.0, 1.0));
		tn = normalize(mix(tn, relief_n, face));

		albedo = mix(albedo, cliff_col, face);
	}
	// ── Solid boundary skirt ─────────────────────────────────────
	if (use_solid_skirt) {
		albedo = mix(albedo, skirt_color, is_skirt);
	}

	// ── Persistent hex grid lines (skip skirts + vista tiles) ────
	if (use_grid_lines) {
		float apothem = grid_hex_radius * 0.8660254;
		float hx = max(abs(dot(v_local_xz, vec2(0.8660254, 0.5))),
			max(abs(dot(v_local_xz, vec2(0.0, 1.0))),
				abs(dot(v_local_xz, vec2(-0.8660254, 0.5)))));
		float dist_to_edge = apothem - hx;
		float line = 1.0 - smoothstep(grid_line_width, grid_line_width + grid_line_softness, dist_to_edge);
		float top_face = smoothstep(0.45, 0.8, abs(geom.y));
		albedo = mix(albedo, grid_line_color, line * grid_line_strength * top_face * (1.0 - is_skirt) * (1.0 - vista_fade) * above_water);
	}

	// ── Imbuement: the ground itself ────────────────────────────
	// TOP FACES ONLY. A tile's skirt is the side of a cliff and nothing was
	// imbued onto it; tinting it turns a stone tile into a striped box.
	if (use_imbuement_field)
	{
		// Recomputed, NOT borrowed: the grid-line block declares its own `top_face`
		// inside its braces, so reading it here would not compile. Same expression,
		// deliberately duplicated rather than hoisted — hoisting edits a block this
		// change has no other business touching.
		float imb_top = smoothstep(0.45, 0.8, abs(geom.y));

		vec2 fuv = (v_world_pos.xz - field_origin) / max(field_extent, 0.0001) + 0.5;
		// Outside the field is NOT the edge texel smeared to the horizon, and NOT
		// a wrapped copy of the far side of the board. repeat_disable handles the
		// wrap; this handles the clamp.
		if (fuv.x >= 0.0 && fuv.x <= 1.0 && fuv.y >= 0.0 && fuv.y <= 1.0)
		{
			vec4 imb = texture(imbuement_field, fuv) * imb_top * (1.0 - is_skirt);

			float frost_glaze = imbue_frost_glazes_snow ? clamp(snow_ground_weight, 0.0, 1.0) : 0.0;
			vec3 frost_col = mix(imbue_snow_color, mix(ice_deep, ice_light, 0.5), frost_glaze);
			albedo = mix(albedo, frost_col, clamp(imb.r, 0.0, 1.0) * imbue_snow_strength);
			albedo = mix(albedo, imbue_wet_color,  clamp(imb.b, 0.0, 1.0) * imbue_wet_strength);

			float ilum = dot(albedo, vec3(0.2126, 0.7152, 0.0722));
			albedo = mix(albedo, vec3(ilum) * 0.75, clamp(imb.a, 0.0, 1.0) * imbue_wither_strength);

			// Bare last: it is the only one that wins outright, same ordering the
			// grass shader uses so a tile and the blades standing on it agree.
			albedo = mix(albedo, imbue_bare_color, clamp(imb.g, 0.0, 1.0) * imbue_bare_strength);
		}
	}

	// ── Vista de-emphasis: mute non-playable perimeter tiles ─────
	// Out-of-bounds dimming. The continuous ground supplies it per vertex, blended
	// between tiles, so it has no step per ring. Older meshes use the per-tile values.
	bool vista_per_vertex = v_vista.x > 1.5;
	float vista_mute_amt = vista_per_vertex ? clamp(v_vista.x - 2.0, 0.0, 1.0) : vista_fade;
	float vista_melt_amt = vista_per_vertex ? clamp(v_vista.y, 0.0, 1.0) : vista_horizon;
	if (vista_mute_amt > 0.001) {
		float v_luma = dot(albedo, vec3(0.299, 0.587, 0.114));
		vec3 muted = mix(albedo, vec3(v_luma), vista_desaturation) * (1.0 - vista_darken);
		// On snow the mute is scaled down: greying and darkening white ground reads as a
		// different material, not as distance (snow_vista_mute).
		albedo = mix(albedo, muted, vista_mute_amt * mix(1.0, snow_vista_mute, clamp(snow_ground_weight, 0.0, 1.0)));
	}

	// ── Horizon melt: outer vista rings dissolve toward the theme
	//    fog colour — SUBTLE on top faces (close-range melt reads as
	//    ice, not haze), STRONG on the skirt/void faces at the rim ──
	if (vista_melt_amt > 0.001) {
		// Top-face melt is suppressed underwater — the water SURFACE carries
		// the horizon dissolve out there (painterly_water horizon group);
		// melting the bed just reads as a white seabed through the water.
		// Same scaling on snow: the melt steps once per ring of tiles, and on white
		// ground each step shows as a seam between hexes.
		float snow_melt_scale = mix(1.0, snow_vista_mute, clamp(snow_ground_weight, 0.0, 1.0));
		float melt = vista_melt_amt * mix(horizon_strength * above_water * snow_melt_scale, horizon_skirt_strength, is_skirt);
		albedo = mix(albedo, horizon_color, melt);
	}

	// Far-field distance melt (camera_lens_slice1). Only the far-field mesh sets
	// far_field. The distant ground dissolves toward the horizon colour by its
	// distance from the board, however thin the scene fog is tuned.
	if (far_field > 0.001) {
		float fd = length(v_world_pos.xz - far_field_center);
		float fmelt = smoothstep(far_melt_start, far_melt_end, fd) * far_melt_strength * far_field;
		albedo = mix(albedo, horizon_color, fmelt);
	}

	// ── TEMP DIAGNOSTIC OVERRIDE ──
	if (debug_surfaces) {
		float dbg_top = smoothstep(0.45, 0.8, abs(v_world_normal.y));
		vec3 dbg;
		if (!FRONT_FACING) dbg = vec3(0.0, 1.0, 0.0);            // backface: hole / flipped winding
		else if (v_skirt > 0.5) dbg = vec3(1.0, 0.0, 1.0);        // skirt face
		else if (dbg_top < 0.5) dbg = vec3(1.0, 0.0, 0.0);        // wall / vertical side face
		else if (steep > 0.45) dbg = vec3(1.0, 0.6, 0.0);         // steep top surface
		else dbg = albedo * 0.45;                                  // ordinary ground, dimmed
		ALBEDO = dbg;
		EMISSION = dbg * 0.6; // readable regardless of lighting
		ROUGHNESS = 1.0;
		NORMAL_MAP = vec3(0.5, 0.5, 1.0);
		NORMAL_MAP_DEPTH = 0.0;
	} else {
		ALBEDO = albedo;
		ROUGHNESS = roughness_value;
		NORMAL_MAP = tn * 0.5 + 0.5;
		NORMAL_MAP_DEPTH = normal_strength;
		EMISSION = highlight_color * highlight_strength;
	}
}

void light() {
	vec3 N = normalize(NORMAL);
	float ndl = dot(N, normalize(LIGHT));
	ndl = clamp((ndl + toon_wrap) / (1.0 + toon_wrap), 0.0, 1.0);
	float banded = max(toon_band(ndl, toon_bands, toon_softness), ambient_fill);
	DIFFUSE_LIGHT += banded * ATTENUATION * LIGHT_COLOR * ALBEDO;
}
