shader_type spatial;
// One camera mask across every layer of leaves, including framing trees.
// Cut out the centre completely and feather only the fringe. Keep depth writes.
render_mode cull_disabled, specular_disabled;
#include "res://Assets/Shaders/woodland_light.gdshaderinc"

uniform sampler2D leaf_marks : hint_default_white, repeat_enable, filter_linear_mipmap;
uniform sampler2D pine_sprays : hint_default_white, repeat_disable, filter_linear_mipmap;
uniform sampler2D broadleaf_fans : hint_default_white, repeat_disable, filter_linear_mipmap;
uniform sampler2D bark_marks : hint_default_white, repeat_enable, filter_linear_mipmap;
uniform sampler2D root_ground : hint_default_black, repeat_disable, filter_linear;
uniform vec4 root_ground_rect = vec4(0.0);
uniform bool tuft_coordinates = false;

// ---- Multi-stop height gradient (base = shaded underside, tip = lit crown) ----
group_uniforms gradient;

/** Colour at the canopy base / underside. The darkest, most-shadowed stop. */
uniform vec3  base_color : source_color = vec3(0.125, 0.186, 0.238);

/** Dominant canopy green at mid-height. */
uniform vec3  mid_color : source_color = vec3(0.228, 0.359, 0.330);

/** Colour toward the lit crown, before the highlight. */
uniform vec3  tip_color : source_color = vec3(0.452, 0.556, 0.406);

/** Sun-catch highlight blended into the very top (above highlight_start). */
uniform vec3  highlight_color : source_color = vec3(0.632, 0.633, 0.43);

/** Where mid_color sits along base->crown (0 = base, 1 = crown). Push >0.5 so most of the mass reads shadowed and only the top lights up. */
uniform float mid_position : hint_range(0.05, 0.95) = 0.55;

/** Curves the height ramp. >1 pushes colour toward the base (darker lower mass). */
uniform float tip_bias : hint_range(0.5, 4.0) = 1.06;

/** Height (0..1) at which the crown highlight begins. */
uniform float highlight_start : hint_range(0.0, 1.0) = 0.92;

/** Per-canopy brightness jitter (world-space hash) so blobs don't look cloned. */
uniform float color_variation : hint_range(0.0, 0.3) = 0.10;

/** Saturation / vibrance. ~1.1 for richer Ghibli greens. */
uniform float color_saturation : hint_range(0.0, 2.0) = 0.96;

// ---- Per-instance tint (from custom data; MULTIPLIES the gradient) ----
group_uniforms instance_tint;

/** Multiply the gradient by the per-instance palette tint in INSTANCE_CUSTOM.rgb (set by the scatter). Keep palette entries near-white — they nudge tone, not recolour. */
uniform bool use_instance_tint = true;

/** Tint used when no custom data is supplied (e.g. a hand-placed test blob). */
uniform vec3 fallback_tint : source_color = vec3(1.0, 1.0, 1.0);

// ---- Mass clumping (world-space colour masses — different clumps run warmer/cooler) ----
group_uniforms mass_clumping;

/** Recolour whole world-space regions (canopy masses), not single blobs. */
uniform bool      use_mass_tint = false;

/** Low-frequency noise defining the mass regions. Sample the same field the grass uses for cohesion. */
uniform sampler2D mass_tex : hint_default_white, repeat_enable, filter_linear;

/** Colour multiplied into the darker patches of the mass field. */
uniform vec3      mass_tint_color : source_color = vec3(0.30, 0.46, 0.22);

/** Strength of the mass tint. 0 = off. */
uniform float     mass_strength : hint_range(0.0, 1.0) = 0.45;

/** World-space scale of the mass pattern. Lower = larger masses. */
uniform float     mass_scale : hint_range(0.005, 0.4) = 0.05;

/** Scroll the mass pattern along the wind with the gust, so colour masses drift with the sway. 0 = static. */
uniform float     mass_wind_follow : hint_range(0.0, 1.0) = 0.0;

// ---- AO (under-canopy contact darkening at the base) ----
group_uniforms ambient_occlusion;

/** Darken the canopy base for under-canopy shadow depth. 0 = off. */
uniform float ao_strength : hint_range(0.0, 1.0) = 0.40;

/** Height up the canopy over which the base darkening fades out. */
uniform float ao_height : hint_range(0.0, 0.6) = 0.30;

// ---- Wind (same field as grass, slower motion) ----
group_uniforms wind;

/** Seamless noise driving the wind. Use the SAME texture as the grass so canopy and field share the gust. */
uniform sampler2D wind_noise : hint_default_black, repeat_enable, filter_linear;

/** Wind direction on the ground plane (x, z). Match the grass. */
uniform vec2  wind_dir = vec2(1.0, 0.35);

/** Bend of the crown in the wind. Use a low value so the blades carry the motion. */
uniform float wind_bend : hint_range(0.0, 1.0) = 0.068;

/** Constant baseline lean so the canopy never stands perfectly still. */
uniform float wind_amplitude : hint_range(0.0, 1.0) = 0.12;

/** Spatial size of the big rolling gust. Match the grass. */
uniform float wave_scale : hint_range(0.01, 1.0) = 0.024;

/** Scroll speed of the canopy gust. */
uniform float wave_speed : hint_range(0.0, 3.0) = 0.042;

/** Strength of the main gust. */
uniform float wave_strength : hint_range(0.0, 2.0) = 0.7;

/** Stretches the gust across the wind. Lower = long streaky gusts. Match the grass. */
uniform float wave_stretch : hint_range(0.05, 1.0) = 0.42;

/** Spatial size of the fine flutter layer. */
uniform float detail_scale : hint_range(0.1, 6.0) = 0.34;

/** Scroll speed of the fine flutter. */
uniform float detail_speed : hint_range(0.0, 3.0) = 0.10;

/** Strength of the fine flutter. */
uniform float detail_strength : hint_range(0.0, 1.0) = 0.09;

// ---- Toon ----
group_uniforms toon;

/** Flat shading steps. Lower for chunkier cel canopy; 2-3 keeps it soft and voluminous. */
uniform float toon_bands : hint_range(1.0, 6.0) = 3.0;

/** Softness of the band edges. 0 = hard cel. */
uniform float toon_softness : hint_range(0.0, 1.0) = 0.15;

/** Wraps light around so shadowed canopy sides aren't pure black. Higher = flatter, softer. */
uniform float toon_wrap : hint_range(0.0, 1.0) = 0.30;

// ---- Tip translucency / backlight (sun through the leaves — the Ghibli signature) ----
group_uniforms translucency;

/** Light passing through the canopy toward the viewer — rim-glow when the sun is behind the leaves. */
uniform bool  use_translucency = true;

/** Colour of the through-leaf glow. */
uniform vec3  translucency_color : source_color = vec3(0.55, 0.85, 0.30);

/** Intensity of the backlight glow. */
uniform float translucency_strength : hint_range(0.0, 3.0) = 0.035;

/** Tightness of the glow rim. Higher = sharper, narrower rim. */
uniform float translucency_power : hint_range(1.0, 12.0) = 3.5;

/** How much the surface normal bends the through-light direction. */
uniform float translucency_distortion : hint_range(0.0, 1.0) = 0.3;

group_uniforms occlusion;
uniform bool use_occlusion_cutout = true;
uniform sampler2D opening_mask : hint_default_black, repeat_disable, filter_linear;

// ---- Distance fade (kills far-field canopy crawl; reads as soft depth) ----
group_uniforms distance_fade;

/** Fade far canopy out instead of letting it alias into shimmering noise. */
uniform bool  use_distance_fade = true;

/** DEPRECATED (v1.1): dithered discard is now the only fade path — writing ALPHA put the canopy in the transparent pass on GL Compatibility (the tile-order overwrite bug, see grass v7.2). Kept only so existing materials load without warnings; the value is ignored. */
uniform bool  use_dither_fade = false;

/** Camera distance where canopy begins fading. */
uniform float fade_start : hint_range(1.0, 120.0) = 47.0;

/** Camera distance where canopy is fully gone. */
uniform float fade_end : hint_range(1.0, 160.0) = 78.0;

// ---- Atmospheric depth tint (distant canopy drifts toward haze) ----
group_uniforms atmospheric_depth;

/** Tint distant canopy toward a haze colour for aerial recession. */
uniform bool  use_depth_tint = true;

/** Haze colour. Match your fog/sky for the best recession. */
uniform vec3  depth_color : source_color = vec3(0.55, 0.66, 0.60);

/** Distance where the haze tint begins. */
uniform float depth_start : hint_range(0.0, 120.0) = 12.0;

/** Distance where the haze tint reaches full strength. */
uniform float depth_end : hint_range(0.0, 160.0) = 45.0;

/** Maximum haze blend amount. */
uniform float depth_strength : hint_range(0.0, 1.0) = 0.135;

// ---- Stiffness (base=0 -> crown=1; drives sway weight + translucency weighting) ----
group_uniforms stiffness;

/** Derive the base->crown weight from local mesh height instead of UV.y. Default ON for canopy — blob meshes rarely have clean vertical UVs. */
uniform bool  stiffness_from_model_height = true;

/** Mesh height used to normalise height-based stiffness. Set to the canopy mesh's local height. */
uniform float model_height : hint_range(0.05, 12.0) = 2.0;

varying float v_stiffness;
varying float v_jitter;
varying vec2  v_world_xz;
varying float v_height;
varying float v_view_dist;
varying float v_wave;          // signed coherent wind wave, shared with the mass tint
varying vec2  v_wind_ndir;     // normalized wind direction, shared with the mass tint
varying vec3  v_tint;          // per-instance tint  (INSTANCE_CUSTOM.rgb)
varying float v_permanent;     // permanent flag     (INSTANCE_CUSTOM.a)

float hash21(vec2 p)
{
	p = fract(p * vec2(123.34, 345.45));
	p += dot(p, p + 34.345);
	return fract(p.x * p.y);
}

float toon_band(float x, float bands, float softness)
{
	x = clamp(x, 0.0, 1.0);
	float scaled = x * bands;
	float lower = floor(scaled);
	float f = scaled - lower;
	float soft = smoothstep(0.5 - softness * 0.5, 0.5 + softness * 0.5, f);
	return (lower + soft) / bands;
}

float screen_grain(vec2 pixel)
{
	return fract(52.982 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}

// Lens compensation (camera_lens_slice1, 2026-10-06). The far-fade and depth-tint
// distances in this shader were tuned under a 75 degree lens. A narrower lens frames
// the same board from farther back, so a blade of the same SCREEN size sits at a
// larger true distance. lens_k rescales those thresholds by exactly the camera's
// zoom scale. The near fade keeps true distance: it is about the lens touching blades.
group_uniforms;
uniform bool lens_compensate_distance = true;

float lens_k(mat4 proj)
{
	// |proj[1][1]| = 1 / tan(vertical half-FOV) for a perspective camera; 0.767327 is
	// tan(37.5 deg), the reference half-angle. The MAGNITUDE matters: Godot's Forward+
	// renderer folds a Y flip into PROJECTION_MATRIX, so [1][1] is negative there (the
	// signed value clamped to 0.05 and faded every blade as if it were 20x farther
	// away). proj[3][3] is 1 for orthographic passes (directional shadow maps), which
	// keep the raw distance.
	if (!lens_compensate_distance || proj[3][3] > 0.5)
		return 1.0;
	return max(abs(proj[1][1]) * 0.767327, 0.05);
}

void vertex()
{
	float stiffness = stiffness_from_model_height
		? clamp(VERTEX.y / max(model_height, 0.0001), 0.0, 1.0)
		: clamp(UV.y, 0.0, 1.0);
	v_tint = INSTANCE_CUSTOM.rgb;
	v_permanent = INSTANCE_CUSTOM.a;

	v_jitter = hash21(MODEL_MATRIX[3].xz) * 2.0 - 1.0;
	bool root = tuft_coordinates && UV.x < -1.5 && UV.x > -2.5;
	if (root)
	{
		// Vary the reach beyond the flare without moving the join.
		VERTEX.xz *= 1.0 + v_jitter * vec2(0.21, -0.15) * smoothstep(0.28, 1.0, length(VERTEX.xz));
		stiffness = 0.0;
	}
	v_stiffness = stiffness;
	vec3 world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	if (tuft_coordinates && UV.x < -1.5 && root_ground_rect.z > 0.0 && VERTEX.y < 0.98)
	{
		vec2 ground_uv = (world_pos.xz - root_ground_rect.xy) / root_ground_rect.zw;
		float ground = textureLod(root_ground, ground_uv, 0.0).r;
		// Undo instance tilt at the ground. The scatter has uniform scale,
		// so the transposed basis divided by scale squared takes Y back to local.
		float scale = length(MODEL_MATRIX[1].xyz);
		float follow = root ? 1.0 : 1.0 - smoothstep(0.08, 0.98, VERTEX.y);
		// Limit stretching on cliffs or beyond the edge of the map.
		float shift = clamp(ground + UV.y * scale - world_pos.y, -2.0 * scale, 2.0 * scale) * follow;
		VERTEX += vec3(MODEL_MATRIX[0].y, MODEL_MATRIX[1].y, MODEL_MATRIX[2].y) * (shift / (scale * scale));
		world_pos.y += shift;
	}
	v_height = world_pos.y;
	v_world_xz = world_pos.xz;

	v_view_dist = length((VIEW_MATRIX * vec4(world_pos, 1.0)).xyz);

	// Wind moves in the same direction as the grass, with more inertia.
	vec2 ndir = normalize(wind_dir);
	vec2 perp = vec2(-ndir.y, ndir.x);
	v_wind_ndir = ndir;

	float along = dot(world_pos.xz, ndir);
	float across = dot(world_pos.xz, perp);

	vec2 wave_uv = vec2(along * wave_scale + TIME * wave_speed,
						across * wave_scale * wave_stretch);
	float wave = texture(wind_noise, wave_uv).r * 2.0 - 1.0;

	vec2 detail_uv = vec2(along, across) * detail_scale + ndir * TIME * detail_speed;
	float detail = texture(wind_noise, detail_uv).r * 2.0 - 1.0;

	// The main boughs follow the low gust. Flutter stays on the sprays.
	float tip = tuft_coordinates ? smoothstep(0.35, 1.0, UV.y) : stiffness;
	if (tuft_coordinates && UV.x < 0.0)
		tip = 0.0;
	else if (tuft_coordinates && UV.x > 1.5)
		tip = UV.x - (UV.x > 3.5 ? 4.0 : 2.0);
	float gust = wave * wave_strength + detail * detail_strength * tip + wind_amplitude;
	v_wave = wave * wave_strength + detail * detail_strength;

	float sway = gust * wind_bend * stiffness * (0.65 + 0.35 * stiffness) * (0.88 + 0.24 * v_jitter);
	VERTEX.x += ndir.x * sway;
	VERTEX.z += ndir.y * sway;
	VERTEX.y -= abs(sway) * 0.15 * stiffness;
}

void fragment()
{
	// Sample before discard to keep derivatives continuous at leaf edges.
	vec2 brush = v_world_xz + vec2(0.30, -0.48) * v_height;
	if (tuft_coordinates)
		brush = UV2 + vec2(v_jitter * 7.4, v_height * 0.08);
	bool wood = tuft_coordinates && UV.x < 0.0;
	bool spray = tuft_coordinates && UV.x > 1.5;
	vec4 leaf;
	vec4 flecks;
	if (wood)
	{
		leaf = texture(bark_marks, UV2 + vec2(v_jitter * 1.71, v_jitter * 2.38));
		flecks = leaf;
	}
	else if (spray)
	{
		// Follow the bend of the bough. The edge and pigment share a stroke.
		leaf = UV.x > 3.5 ? texture(broadleaf_fans, UV2) : texture(pine_sprays, UV2);
		flecks = texture(leaf_marks, UV2 * 0.62 + vec2(v_jitter, v_height * 0.035));
		leaf.g = mix(leaf.g, flecks.g, 0.27);
	}
	else
	{
		leaf = texture(leaf_marks, brush * vec2(0.126, 0.142));
		flecks = texture(leaf_marks, brush.yx * vec2(0.26, 0.36));
		leaf.g = mix(leaf.g, flecks.g, 0.34);
		leaf.b = max(leaf.b * 0.68, flecks.b);
	}
	float dist = v_view_dist / lens_k(PROJECTION_MATRIX);
	float opening = use_occlusion_cutout ? texture(opening_mask, SCREEN_UV).r : 0.0;
	float near_alpha = smoothstep(1.5, 4.5, v_view_dist);
	float far_alpha = use_distance_fade ? 1.0 - smoothstep(fade_start, fade_end, dist) : 1.0;
	float fade = near_alpha * mix(far_alpha, 1.0, v_permanent);
	float fringe = (leaf.r - 0.5) * 0.46 + (leaf.g - 0.5) * 0.36;
	float keep = 1.0 - smoothstep(0.30, 0.70, opening - clamp(fringe, -0.28, 0.28));
	float rim = 0.65 + leaf.a * 0.38 + flecks.a * 0.16 + fringe * 0.36;
	if (tuft_coordinates && (spray ? leaf.a < 0.48 : UV.x > rim))
		discard;
	// Break the last few centimetres of exposed root into the litter.
	if (wood && UV.x > -2.5 && UV.x < -1.5 && UV.y < (leaf.g - 0.21) * 0.068)
		discard;
	if (keep * fade <= screen_grain(FRAGCOORD.xy))
		discard;

	float tuft = tuft_coordinates ? mix(UV.y, v_stiffness, 0.33) : v_stiffness;
	float sun = sun_pool(wind_noise, v_world_xz, leaf.r);
	float h = pow(clamp(tuft, 0.0, 1.0), tip_bias);
	// A soft wash under broken, directional dabs of lighter paint.
	h = clamp(h * 0.74 + (leaf.r - 0.5) * 0.33 + (leaf.g - 0.5) * 0.43 + 0.153, 0.0, 1.0);
	vec3 col;
	if (h < mid_position)
		col = mix(base_color, mid_color, h / max(mid_position, 0.0001));
	else
		col = mix(mid_color, tip_color, (h - mid_position) / max(1.0 - mid_position, 0.0001));
	col = mix(col, highlight_color, smoothstep(highlight_start, 1.0, h));

	// Group colour by tree. Keep the warmer ochres on a few upper
	// branches and reserve the brightest yellow for the ground.
	float warmth = tuft_coordinates && use_instance_tint ? v_jitter : 0.0;
	float warm = smoothstep(-0.64, 0.64, warmth);
	float russet = smoothstep(0.76, 0.96, warmth);
	col *= mix(vec3(0.69, 0.94, 1.24), vec3(1.31, 1.06, 0.76), warm);
	col = mix(col, col * vec3(1.55, 0.60, 0.50), russet * smoothstep(0.18, 0.72, h));
	col *= 0.86 + flecks.g * 0.28;
	col = mix(col, highlight_color, leaf.b * (0.10 + 0.19 * sun) * h);
	col *= pool_colour(sun, 0.31);
	if (wood)
	{
		// Lavender in the furrows, sienna on raised bark and moss catching
		// the same sunlight as the floor. Quiet the fine limbs in the crown.
		float grain = smoothstep(0.08, 0.94, leaf.r * 0.62 + leaf.g * 0.38);
		vec3 ridge = mix(vec3(0.153, 0.128, 0.115), vec3(0.237, 0.136, 0.081), warm);
		col = mix(vec3(0.043, 0.036, 0.056), ridge, grain);
		col += vec3(0.26, 0.19, 0.11) * leaf.b * (0.68 + 0.32 * sun);
		if (UV.x < -1.5)
		{
			float base = 1.0 - smoothstep(0.13, 0.98, UV.y);
			float soil = 1.0 - smoothstep(0.008, 0.090, UV.y);
			float moss = base * smoothstep(0.18, 0.91, leaf.a + 0.33 * base + 0.22 * leaf.g + 0.34 * soil);
			vec3 green = mix(vec3(0.046, 0.079, 0.058), vec3(0.27, 0.36, 0.098), leaf.g);
			green += vec3(0.53, 0.38, 0.05) * leaf.b;
			col = mix(col, green, moss);
			col *= 1.0 - 0.23 * soil;
		}
		col *= pool_colour(sun, 0.48) * (1.0 - 0.37 * smoothstep(0.14, 0.44, v_stiffness));
	}

	// Multiply the tint after the height ramp.
	if (use_instance_tint)
	{
		vec3 tint = v_tint;
		if (dot(tint, vec3(1.0)) < 0.003)
			tint = fallback_tint;
		col *= tint;
	}

	// 3. Per-canopy brightness jitter.
	col *= 1.0 + v_jitter * color_variation;

	// 4. Mass clumping — world-space colour masses.
	if (use_mass_tint)
	{
		vec2 mass_flow = v_wind_ndir * v_wave * mass_wind_follow;
		float m = texture(mass_tex, v_world_xz * mass_scale + mass_flow).r;
		float darken = (1.0 - m) * mass_strength;
		col = mix(col, col * mass_tint_color, darken);
	}

	// 5. Saturation.
	if (color_saturation != 1.0)
	{
		float luma = dot(col, vec3(0.299, 0.587, 0.114));
		col = mix(vec3(luma), col, color_saturation);
	}

	// 6. AO base-darkening (under-canopy shadow).
	float ao = mix(1.0 - ao_strength, 1.0, smoothstep(0.0, max(ao_height, 0.0001), v_stiffness));
	col *= ao;

	// 7. Atmospheric depth tint.
	if (use_depth_tint)
	{
		float dt = smoothstep(depth_start, depth_end, v_view_dist / lens_k(PROJECTION_MATRIX)) * depth_strength;
		col = mix(col, depth_color, dt);
	}

	ALBEDO = col;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;

}

void light()
{
	// Two-sided multi-band toon diffuse (abs NdotL) so away-facing canopy and
	// backfaces under cull_disabled don't crush to black.
	vec3 N = normalize(NORMAL);
	float ndl = abs(dot(N, normalize(LIGHT)));
	ndl = (ndl + toon_wrap) / (1.0 + toon_wrap);
	float banded = toon_band(ndl, toon_bands, toon_softness);
	DIFFUSE_LIGHT += banded * ATTENUATION * LIGHT_COLOR * ALBEDO * 0.33;

	// Tip translucency — sun through the leaves, weighted to the crown.
	if (use_translucency)
	{
		vec3 through = normalize(LIGHT + N * translucency_distortion);
		float back = pow(clamp(dot(VIEW, -through), 0.0, 1.0), translucency_power);
		DIFFUSE_LIGHT += back * translucency_strength * v_stiffness
						 * translucency_color * LIGHT_COLOR * ATTENUATION;
	}
}
