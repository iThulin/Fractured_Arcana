shader_type spatial;
// ---------------------------------------------------------------------------
// painterly_rock.gdshader
//
// The Blender material's ramp, patches and height masks use the same baked
// marks as the ground. Triplanar sampling keeps the side faces readable.
// See docs/painted_terrain_v1.md and tools/bake_terrain_paint.gd.
render_mode cull_back, specular_disabled;

// Snow that settles on upward faces: snow_cover_mask(), driven by the global snow_cover.
#include "res://Assets/Shaders/snow_cover.gdshaderinc"

// --------------------------------------------------------------- 1. mosaic --
group_uniforms coords;
/** Blender's "Generated" coords are 0..1 across the object bounding box — they
	are SCALE-INVARIANT, so a pebble and a boulder get the same number of
	voronoi cells across them. Raw local vertex coords are not: on a small mesh
	every procedural feature ends up larger than the rock and the whole rock
	collapses to one flat colour. On = project onto a unit sphere (scale-
	invariant, correct for blob-shaped rocks). Off = raw local space / height_extent. */
uniform bool normalize_coords = true;
/** Overall feature density multiplier once coords are normalised. */
uniform float coord_scale : hint_range(0.1, 4.0) = 1.0;

group_uniforms mosaic;
/** Linear masks shared with terrain_splat. */
uniform sampler2D terrain_paint : repeat_enable, filter_linear_mipmap;
/** Density of the weathered planes on each stone. */
uniform float plate_scale : hint_range(0.5, 40.0) = 7.0;
/** Density of smaller paint marks across the planes. */
uniform float chip_scale : hint_range(1.0, 80.0) = 24.8;
/** Contribution of smaller marks to the value of each plane. */
uniform float chip_mix : hint_range(0.0, 1.0) = 0.55;

// ------------------------------------------------------------ 2. base ramp --
group_uniforms base_ramp;
/** Ramp stop positions, ascending. Defaults are rock_shader.001 (cool blue-grey).
	NOTE: `source_color` uniforms are sRGB-encoded and Godot converts them to
	linear. The node-to-python dump gives LINEAR values, so every colour here is
	the Blender value re-encoded to sRGB — otherwise it lands ~8x too dark. */
uniform float ramp_pos_0 : hint_range(0.0, 1.0) = 0.0409;
uniform float ramp_pos_1 : hint_range(0.0, 1.0) = 0.6659;
uniform float ramp_pos_2 : hint_range(0.0, 1.0) = 0.9682;
uniform vec3 ramp_col_0 : source_color = vec3(0.423, 0.479, 0.544);
uniform vec3 ramp_col_1 : source_color = vec3(0.329, 0.345, 0.271);
uniform vec3 ramp_col_2 : source_color = vec3(0.590, 0.615, 0.670);

// ----------------------------------------------------------- 3. patch tints --
group_uniforms patch_tints;
/** Cool scratches inside fissures, lichen and small mineral chips. */
uniform vec3 patch_a_color : source_color = vec3(0.25, 0.29, 0.38);
uniform float patch_a_strength : hint_range(0.0, 1.0) = 0.6;
uniform vec3 patch_b_color : source_color = vec3(0.52, 0.57, 0.29);
uniform float patch_b_strength : hint_range(0.0, 1.0) = 0.8;
uniform vec3 patch_c_color : source_color = vec3(0.82, 0.78, 0.66);
uniform float patch_c_strength : hint_range(0.0, 1.0) = 0.5;
uniform float patch_coverage : hint_range(0.1, 2.0) = 0.8;

// --------------------------------------------------------- 4/5/6. height ----
group_uniforms height_masks;
/** How much the plate mosaic breaks up the height bands (Blender Mix.003 fac 0.3). */
uniform float height_break : hint_range(0.0, 1.0) = 0.3;
/** Only used when normalize_coords is OFF: local-space half-height in metres. */
uniform float height_extent : hint_range(0.1, 20.0) = 1.0;
/** Lower mask ramp (ColorRamp.002): below lo = fully shaded, above hi = clean. */
uniform float lower_lo : hint_range(0.0, 1.0) = 0.3909;
uniform float lower_hi : hint_range(0.0, 1.0) = 0.4909;
/** Strength of the MULTIPLY darkening on the lower body (Blender Mix.004 fac 0.9). */
uniform float lower_darken : hint_range(0.0, 1.0) = 0.9;
/** Floor on the lower-body multiply, so the base does not go pure black. */
uniform float lower_floor : hint_range(0.0, 1.0) = 0.30;
/** Top mask ramp (ColorRamp.003). */
uniform float top_lo : hint_range(0.0, 1.0) = 0.7182;
uniform float top_hi : hint_range(0.0, 1.0) = 0.8455;
/** Sunlit top flood colour (Blender Mix.005 B input). */
uniform vec3 top_color : source_color = vec3(0.663, 0.663, 0.600);
/** Ceiling on the top flood, so tops do not blow out completely. */
uniform float top_strength : hint_range(0.0, 1.0) = 1.0;

// ------------------------------------------------------------ instancing ----
group_uniforms instancing;
/** Multiply the result by the per-instance palette tint from INSTANCE_CUSTOM. */
uniform bool use_instance_tint = true;
/** Tint used when no custom data is supplied (previewing the mesh alone). */
uniform vec3 fallback_tint : source_color = vec3(1.0, 1.0, 1.0);
/** Per-instance noise offset, so identical meshes do not share a mosaic. */
uniform float instance_variation : hint_range(0.0, 50.0) = 12.0;
/** Saturation. 1.0 = unchanged. */
uniform float saturation : hint_range(0.0, 2.0) = 1.0;
/** Overall brightness trim. */
uniform float brightness : hint_range(0.0, 3.0) = 1.0;

// ---------------------------------------------------------------- lighting --
group_uniforms lighting;
/** 0.0 = fully unlit (matches the Blender Emission output). 1.0 = full toon shade. */
uniform float shade_mix : hint_range(0.0, 1.0) = 0.25;
/** Toon band threshold. */
uniform float shade_threshold : hint_range(0.0, 1.0) = 0.45;
/** How dark the toon shadow band gets. */
uniform float shade_depth : hint_range(0.0, 1.0) = 0.45;

group_uniforms debug;
/** Isolate a stage to diagnose a bad look. 0 = off, 1 = plate mosaic,
	2 = height gradient, 3 = lower mask, 4 = top mask, 5 = base ramp only
	(no patches, no height masks), 6 = combined blotch coverage. */
uniform int debug_view : hint_range(0, 6) = 0;

// ---------------------------------------------------------------- varyings --
varying vec3 v_local_pos;
varying vec3 v_seed;
varying vec3 v_tint;

varying vec3 v_local_normal;

vec4 rock_marks(vec3 p, vec3 local_n) {
	vec3 w = local_n * local_n;
	w *= w;
	w /= max(w.x + w.y + w.z, 0.0001);
	return texture(terrain_paint, p.zy) * w.x
		+ texture(terrain_paint, p.xz) * w.y
		+ texture(terrain_paint, p.xy) * w.z;
}

// Three-stop colour ramp with Blender's linear interpolation.
vec3 rk_ramp3(float t, float p0, vec3 c0, float p1, vec3 c1, float p2, vec3 c2) {
	if (t <= p0) { return c0; }
	if (t >= p2) { return c2; }
	if (t < p1) { return mix(c0, c1, (t - p0) / max(p1 - p0, 0.0001)); }
	return mix(c1, c2, (t - p1) / max(p2 - p1, 0.0001));
}

void vertex() {
	v_local_pos = VERTEX;
	v_local_normal = NORMAL;
	// Blender feeds Object Info -> Location into the Mapping node so every
	// instance samples a different part of the noise field. The instance
	// world origin is the equivalent hook here.
	vec3 origin = MODEL_MATRIX[3].xyz;
	v_seed = fract(origin * 0.13) * instance_variation;
	v_tint = fallback_tint;
	if (use_instance_tint && dot(INSTANCE_CUSTOM.rgb, vec3(1.0)) > 0.0) {
		v_tint = INSTANCE_CUSTOM.rgb;
	}
}

void fragment() {
	// --- 0. object-space coords (Blender "Generated" equivalent) ------------
	vec3 lp = v_local_pos;
	vec3 dir = lp / max(length(lp), 0.0001);
	vec3 obj = normalize_coords
		? dir * coord_scale
		: lp / max(height_extent, 0.0001);
	// Normalised height: -1..1 down the object, remapped to 0..1.
	float h = clamp((normalize_coords ? dir.y : lp.y / max(height_extent, 0.0001))
		* 0.5 + 0.5, 0.0, 1.0);
	vec3 world_n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec4 marks = rock_marks(obj * (plate_scale * 0.012) + v_seed, v_local_normal);
	vec4 chips = rock_marks(obj * (chip_scale * 0.009) - v_seed, v_local_normal);
	float mosaic = marks.r + (marks.b - 0.5) * 0.26 + (chips.b - 0.5) * chip_mix * 0.39;
	// Broad sky-facing facets and a cool foot anchor the rock to the bank.
	float facet = smoothstep(0.22, 0.44, world_n.y + (marks.r - 0.5) * 0.66);
	mosaic = clamp(mosaic * 0.75 + facet * 0.19 - 0.07, 0.0, 1.0);

	// --- 2. base ramp ------------------------------------------------------
	vec3 col = rk_ramp3(mosaic,
		ramp_pos_0, ramp_col_0,
		ramp_pos_1, ramp_col_1,
		ramp_pos_2, ramp_col_2);

	vec3 base_only = col;

	// --- 3. patch tints ----------------------------------------------------
	float na = 1.0 - smoothstep(0.16, 0.37, marks.r);
	float nb = max(marks.g, chips.g * 0.6) * (0.54 + facet * 0.46);
	float nc = max(marks.a, chips.a);
	vec3 patches = clamp(vec3(na, nb, nc) * patch_coverage, vec3(0.0), vec3(1.0));
	col = mix(col, patch_a_color, patches.x * patch_a_strength);
	col = mix(col, patch_b_color * (0.6 + chips.b), patches.y * patch_b_strength);
	col = mix(col, patch_c_color, patches.z * patch_c_strength);

	float grad = mix(h, mosaic, height_break);

	// --- 5. lower mask MULTIPLY -------------------------------------------
	float lower = mix(lower_floor, 1.0, smoothstep(lower_lo, lower_hi, grad));
	col = mix(col, col * lower, lower_darken);

	// --- 6. top mask flood -------------------------------------------------
	float top = smoothstep(top_lo, top_hi, grad) * (0.26 + facet * 0.74);
	col = mix(col, top_color, top * top_strength);

	// --- instance tint / grade --------------------------------------------
	col *= v_tint;
	float lum = dot(col, vec3(0.2126, 0.7152, 0.0722));
	col = max(mix(vec3(lum), col, saturation) * brightness, vec3(0.0));

	// --- snow cover ---------------------------------------------------------
	// Caps whatever faces the sky. World normal, so a tilted rock is capped on
	// its true top, not its model top. No-op while the global snow_cover is 0.
	float cap_noise = marks.b;
	col = mix(col, snow_cover_color, snow_cover_mask(world_n.y, cap_noise));

	// --- debug isolation ---------------------------------------------------
	if (debug_view == 1) { col = vec3(mosaic); }
	if (debug_view == 2) { col = vec3(grad); }
	if (debug_view == 3) { col = vec3(lower); }
	if (debug_view == 4) { col = vec3(top); }
	if (debug_view == 5) { col = base_only; }
	if (debug_view == 6) { col = patches; }

	// The Blender material is Emission-only. Route (1 - shade_mix) of the
	// colour through EMISSION so shade_mix = 0 is exactly flat, and leave the
	// remainder in ALBEDO for the toon light() pass below.
	ALBEDO = col * shade_mix;
	EMISSION = col * (1.0 - shade_mix);
	ROUGHNESS = 1.0;
	METALLIC = 0.0;
	SPECULAR = 0.0;
}

void light() {
	float ndotl = clamp(dot(NORMAL, LIGHT), 0.0, 1.0);
	float light_face = smoothstep(shade_threshold - 0.1, shade_threshold + 0.1, ndotl);
	float band = mix(1.0 - shade_depth, 0.88, light_face);
	DIFFUSE_LIGHT += ALBEDO * ATTENUATION * LIGHT_COLOR * band;
}
