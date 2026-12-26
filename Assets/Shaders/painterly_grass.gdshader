shader_type spatial;
// Opaque throughout. Each tuft contracts at the camera limits before
// the chunk LOD stops drawing it. See docs/meadow_grass_v1.md.
// The scene supplies a flat sky fill. Keep the sun, shadow maps and fog,
// but shade the thin, overlapping ribbons at their vertices.
render_mode cull_disabled, specular_disabled, vertex_lighting, ambient_light_disabled;

// ---- Multi-stop height gradient ----
group_uniforms gradient;

/** Colour at the blade base (root). The darkest stop of the height gradient. */
uniform vec3  base_color : source_color = vec3(0.10, 0.34, 0.09);

/** Colour at mid-height. The dominant meadow green. */
uniform vec3  mid_color : source_color = vec3(0.32, 0.62, 0.18);

/** Colour at the blade tips. The lightest green before the highlight kicks in. */
uniform vec3  tip_color : source_color = vec3(0.65, 0.90, 0.35);

/** Near-white highlight blended into the very tips (above highlight_start) for sun-catch. */
uniform vec3  highlight_color : source_color = vec3(0.96, 1.00, 0.78);

/** Where the mid_color sits along the base->tip height (0 = base, 1 = tip). Shifts the gradient balance. */
uniform float mid_position : hint_range(0.05, 0.95) = 0.5;

/** Curves the height ramp. >1 pushes colour toward the base (greener lower down); <1 toward the tips. */
uniform float tip_bias : hint_range(0.5, 4.0) = 1.5;

/** Height (0..1) at which highlight_color begins blending in. Higher = highlight only at the very tips. */
uniform float highlight_start : hint_range(0.0, 1.0) = 0.78;

/** Per-blade brightness jitter (world-space hash) so blades don't look uniform. */
uniform float color_variation : hint_range(0.0, 0.3) = 0.07;

/** Saturation / vibrance. 1.0 = unchanged; push to ~1.3-1.5 for richer Ghibli greens. */
uniform float color_saturation : hint_range(0.0, 2.0) = 1.0;

// ---- Mass clumping (world-space, low frequency) ----
group_uniforms mass_clumping;
#include "res://Assets/Shaders/woodland_light.gdshaderinc"

/** Cool washes across several neighbouring tufts. */
uniform bool use_mass_tint = false;
uniform sampler2D mass_tex : hint_default_white, repeat_enable, filter_linear;
uniform vec3 mass_tint_color : source_color = vec3(0.23, 0.49, 0.48);
uniform float mass_strength : hint_range(0.0, 1.0) = 0.55;
uniform float mass_scale : hint_range(0.005, 0.4) = 0.06;
/** Broken strokes of warm pigment on the upper parts of the blades. */
uniform bool use_mass_tint2 = false;
uniform vec3 mass_tint_color2 : source_color = vec3(0.76, 0.72, 0.36);
uniform float mass_strength2 : hint_range(0.0, 1.0) = 0.40;
/** The second sample is stretched along the wind. Higher values give finer marks. */
uniform float stroke_scale : hint_range(0.01, 0.3) = 0.075;
/** Set to zero to keep the paint fixed as the light moves. */
uniform float mass_wind_follow : hint_range(0.0, 1.0) = 0.0;

group_uniforms wind_shimmer;

/** Tie a colour shift to the SAME value that bends each blade (the coherent gust wave). A gust then crosses the field as ONE synchronized bend + colour ripple. Unlike mass_wind_follow — which pushes a static pattern through a random texture lookup and so never locks to the bend — this maps colour straight from the bend wave, so it cannot drift out of sync. */
uniform bool  use_wind_shimmer = false;

/** Colour blended in at the crest of the wind wave (blades leaning hardest into the gust). A pale silver-green reads as the classic wheat-field shimmer. */
uniform vec3  wind_shimmer_color : source_color = vec3(0.80, 0.93, 0.58);

/** How strongly the wind wave shifts blade colour. */
uniform float wind_shimmer_strength : hint_range(0.0, 1.0) = 0.4;

/** Concentrate the shift toward the tips, where deflection is largest. 0 = whole blade shifts evenly; 1 = tips only. */
uniform float wind_shimmer_tip_bias : hint_range(0.0, 1.0) = 0.6;

/** Shimmer on BOTH lean directions (grass catching light as it rocks either way) instead of only the forward crest. */
uniform bool  wind_shimmer_two_sided = true;

// ---- AO root-darkening ----
group_uniforms ambient_occlusion;

/** Darkens the blade roots for contact-shadow depth. 0 = off. */
uniform float ao_strength : hint_range(0.0, 1.0) = 0.45;

/** Height up the blade over which the root darkening fades out. */
uniform float ao_height : hint_range(0.0, 0.6) = 0.28;

// ---- Per-blade albedo / detail texture (multiply) ----
group_uniforms albedo_texture;

/** Multiply a detail/albedo texture over the blades. */
uniform bool      use_albedo_tex = false;

/** The detail texture, multiplied into the gradient colour. */
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_enable;

/** Blend amount of the detail texture. 0 = none, 1 = full multiply. */
uniform float     albedo_tex_strength : hint_range(0.0, 1.0) = 0.5;

/** Sample the texture by object-space position instead of mesh UV (for instanced blades without unique UVs). */
uniform bool      albedo_tex_object_space = false;

/** Scale of the object-space texture sampling (only used when albedo_tex_object_space is on). */
uniform float     albedo_obj_scale : hint_range(0.1, 8.0) = 2.0;

// ---- Per-blade tangent-space normal map ----
group_uniforms normal_map;

/** Apply a tangent-space normal map. Requires mesh tangents (call GenerateTangents on the SurfaceTool). */
uniform bool      use_normal_map = false;

/** The tangent-space normal map. */
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap, repeat_enable;

/** Normal map intensity. */
uniform float     normal_strength : hint_range(0.0, 2.0) = 1.0;

// ---- Stiffness (root->tip weight) ----
group_uniforms stiffness;

/** Derive the base->tip weight from local mesh height instead of UV.y. Use for meshes without clean vertical UVs. */
uniform bool  stiffness_from_model_height = false;

/** Mesh height used to normalise height-based stiffness (when stiffness_from_model_height is on). */
uniform float model_height : hint_range(0.05, 4.0) = 1.0;

/** Per-MESH height normalisation from MultiMesh custom data (INSTANCE_CUSTOM.r), which the spawner fills with each variant's own object-space height. Use this when mixing grass meshes of DIFFERENT heights so each gets a correct 0->1 gradient — the single model_height uniform can't. Takes priority over stiffness_from_model_height for any instance whose custom-data .r > 0. */
uniform bool  stiffness_from_instance_height = false;

#include "res://Assets/Shaders/meadow_wind.gdshaderinc"

group_uniforms tracks;
uniform bool use_tracks = false;
uniform sampler2D track_field : hint_default_black, repeat_disable, filter_linear;
uniform vec2 track_corner;
uniform float track_extent = 1.0;
/** How far a foot pushes a blade sideways, relative to blade length. */
uniform float track_bend : hint_range(0.0, 1.0) = 0.78;
/** How far a foot presses the blades down. */
uniform float track_flatten : hint_range(0.0, 1.0) = 0.84;

// ---- Tile marks ----
// Threat, deployment, targets, warnings and the tile under the cursor are painted on
// the ground, which thick grass covers. The blades on a marked tile take its colour.
group_uniforms tile_marks;
uniform bool use_tile_marks = false;
/** One texel per tile, in the colours HexTile paints on the ground. INSTANCE_CUSTOM.a is the tile's number, 0 = none. Set by HexGridManager.GrassMarks.cs. */
uniform sampler2D tile_marks : hint_default_black, repeat_disable, filter_nearest;
/** How far a strong mark replaces the blade's own colour and light. */
uniform float tile_mark_strength : hint_range(0.0, 1.0) = 0.85;

// ---- Tide ----
group_uniforms tide;
/** Map event tide_rises: blades whose base sits below this world Y are swept away. -1000 = no tide. Set by HexGridManager.SetFloodSurface. */
uniform float flood_surface_y = -1000.0;
/** 0 -> 1 over the swell (shared with the water's rise_t). At 1 every drowned blade is gone. */
uniform float flood_t : hint_range(0.0, 1.0, 0.01) = 1.0;
/** Where the tide comes from (world XZ) and how far it reaches; blades nearer the origin go first, matching the water front. */
uniform vec2 flood_origin = vec2(0.0);
uniform float flood_reach = 0.0;

// ---- Toon lighting ----
group_uniforms toon;

/** Number of flat shading steps in the toon ramp. Higher = smoother, lower = chunkier cel banding. */
uniform float toon_bands : hint_range(1.0, 6.0) = 3.0;

/** Softness of the edge between toon bands. 0 = hard cel edges. */
uniform float toon_softness : hint_range(0.0, 1.0) = 0.12;

/** Wraps light around the blade so shadowed sides aren't pure black. Higher = flatter, softer light. */
uniform float toon_wrap : hint_range(0.0, 1.0) = 0.25;

// ---- Imbuement response (snow settles, fire scorches) --------------------
//
// OFF BY DEFAULT AND THAT IS LOAD-BEARING. This is the most widely used shader
// in the game; a regression here is a regression everywhere. With
// use_imbuement_field false every line below is skipped and this file behaves
// exactly as it did. ImbuementField.Attach() is the only thing that turns it on.
group_uniforms imbuement;

/** Master switch. ImbuementField.Attach sets this; never enable it by hand without also assigning the texture. */
uniform bool use_imbuement_field = false;

/**
 * Board-wide RGBA lookup from ImbuementField.cs. R=snow G=scorch B=wet A=wither.
 *
 * hint_default_transparent, NOT hint_default_black: Godot's default black is
 * (0,0,0,1), and alpha here is WITHER — an unassigned texture would desaturate
 * every blade on the map. Confirmed to parse in this project (painterly_water
 * uses it).
 */
uniform sampler2D imbuement_field : hint_default_transparent, repeat_disable, filter_linear;

/** World XZ centre of the field. Must match ImbuementField.Origin. */
uniform vec2  field_origin = vec2(0.0, 0.0);

/** World units spanned by the field. Must match ImbuementField.Extent. */
uniform float field_extent = 96.0;

/** Colour snow-laden blades tend toward. Tip-weighted — snow settles on top, not on stems. */
uniform vec3  snow_color : source_color = vec3(0.88, 0.92, 0.96);

/** How far toward snow_color a fully frosted blade goes. */
uniform float snow_strength : hint_range(0.0, 1.0) = 0.85;

/** How much of the blade is buried. Frost shortens grass; it does not remove it. */
uniform float snow_shorten : hint_range(0.0, 1.0) = 0.30;

/** How rigid frost makes the grass. 1.0 = FROZEN GRASS DOES NOT SWAY, which is the whole point of the element. */
uniform float snow_stiffen : hint_range(0.0, 1.0) = 1.0;

/**
 * Colour blades on BARE ground tend toward. The G channel is shared: Fire drives
 * it to 1.0 and reads as char, Earth stops at ~0.55 and lands roughly halfway,
 * which reads as churned mud. Retune this and you restyle both — Earth's share is
 * set by ImbuementField.StrengthOf, which is where to tune that element.
 */
uniform vec3  scorch_color : source_color = vec3(0.16, 0.13, 0.11);

/** How far toward scorch_color a fully burnt blade goes. */
uniform float scorch_strength : hint_range(0.0, 1.0) = 0.92;

/** How much of the blade bare ground removes. At 1.0 the blade collapses to nothing — the grass is GONE, not merely dark. Fire reaches full strength; Earth (sharing this channel) only ever drives it partway, so its tiles thin rather than clear. */
uniform float scorch_consume : hint_range(0.0, 1.0) = 0.95;

/** Colour wet blades tend toward. Darker and a touch bluer, as wet vegetation is. */
uniform vec3  wet_color : source_color = vec3(0.42, 0.55, 0.44);

/** How far toward wet_color a fully soaked blade goes. */
uniform float wet_strength : hint_range(0.0, 1.0) = 0.55;

/** How far withered grass desaturates toward its own luminance. */
uniform float wither_strength : hint_range(0.0, 1.0) = 0.80;

group_uniforms;

// ---- Glyph press (2026-10-04) ----
// Prepared glyphs press the turf around them flat and push it outward, with a
// ripple running away from the sigil, like grass under a downdraught. Sites come
// from GlyphGrassField.cs: (world x, world z, radius, strength 0..1). With no
// sites every line below is skipped.
group_uniforms glyph_press;

/** Live sites. Set by GlyphGrassField; never edit by hand. */
uniform int   glyph_site_count = 0;
/** (world x, world z, radius, strength). Size must match GlyphGrassField.MaxSites. */
uniform vec4  glyph_sites[24];

/** How far a pressed blade's tip is pushed away from the sigil (world units at full strength). */
uniform float glyph_press_bend : hint_range(0.0, 1.5) = 0.42;
/** How much a pressed blade lies down (0 = upright, 1 = flat). */
uniform float glyph_press_flatten : hint_range(0.0, 1.0) = 0.72;
/** How far past the sigil's radius the press still reaches, as a multiple of it. */
uniform float glyph_press_reach : hint_range(1.0, 2.5) = 1.25;
/** Size of the outward ripple on top of the steady press. */
uniform float glyph_ripple : hint_range(0.0, 1.0) = 0.35;
/** Ripple speed (radians per second). */
uniform float glyph_ripple_speed : hint_range(0.0, 12.0) = 4.0;
/** Ripple spacing (waves per world unit, times TAU). */
uniform float glyph_ripple_freq : hint_range(0.0, 20.0) = 7.0;
/** How much of the ambient wind a fully pressed blade ignores. */
uniform float glyph_press_calm : hint_range(0.0, 1.0) = 0.7;

group_uniforms;

// ---- Distance fade (kills far-field blade crawl; reads as soft depth) ----
group_uniforms distance_fade;

/** Fade far blades out instead of letting them alias into shimmering noise. */
uniform bool  use_distance_fade = true;

/** Camera distance (world units) where blades begin fading. */
uniform float fade_start : hint_range(1.0, 80.0) = 18.0;

/** Camera distance (world units) where blades are fully gone. */
uniform float fade_end : hint_range(1.0, 120.0) = 40.0;

// ---- Near-camera fade (dissolve blades the camera is about to touch) ----
group_uniforms near_fade;

/** Shrink tufts as the camera approaches them to prevent clipping. */
uniform bool  use_near_fade = false;

/** Camera distance (world units) at which blades become fully visible. Keep comfortably above near_fade_end. */
uniform float near_fade_start : hint_range(0.1, 12.0) = 2.8;

/** Camera distance (world units) at or below which a blade is fully gone. */
uniform float near_fade_end : hint_range(0.0, 10.0) = 1.1;

// ---- Atmospheric depth tint (distant grass drifts toward haze) ----
group_uniforms atmospheric_depth;

/** Tint distant grass toward a haze colour for aerial recession. */
uniform bool  use_depth_tint = true;

/** Haze colour distant grass drifts toward. Match your fog/sky for the best recession. */
uniform vec3  depth_color : source_color = vec3(0.62, 0.68, 0.72);

/** Distance where the haze tint begins. */
uniform float depth_start : hint_range(0.0, 80.0) = 8.0;

/** Distance where the haze tint reaches full strength. */
uniform float depth_end : hint_range(0.0, 120.0) = 30.0;

/** Maximum haze blend amount. */
uniform float depth_strength : hint_range(0.0, 1.0) = 0.5;

// ---- Tip translucency / backlight (sun through the blades) ----
group_uniforms translucency;

/** Light passing through the blades toward the viewer — rim-glow when the sun is behind the grass. */
uniform bool  use_translucency = true;

/** Colour of the through-blade glow. */
uniform vec3  translucency_color : source_color = vec3(0.75, 0.95, 0.40);

/** Intensity of the backlight glow. */
uniform float translucency_strength : hint_range(0.0, 3.0) = 1.0;

/** Tightness of the glow rim. Higher = sharper, narrower rim. */
uniform float translucency_power : hint_range(1.0, 12.0) = 4.0;

/** How much the blade normal bends the through-light direction. */
uniform float translucency_distortion : hint_range(0.0, 1.0) = 0.3;

group_uniforms lighting;
// Linear sky colour times ambient energy, set when the theme is applied.
uniform vec3 sky_fill = vec3(0.255, 0.255, 0.483);
uniform vec3 sun_direction = vec3(-0.5, 0.707107, 0.5);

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
	float edge = max(softness * 0.5, 0.0001);
	float soft = smoothstep(0.5 - edge, 0.5 + edge, f);
	return (lower + soft) / bands;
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
	// Generated tufts carry a separate foot and height ramp for each blade.
	// Imported meshes retain the existing height and UV options.
	bool meadow = INSTANCE_CUSTOM.g > 0.5;
	float distance_to_tuft = distance(CAMERA_POSITION_WORLD, MODEL_MATRIX[3].xyz);
	float view_dist = distance_to_tuft / lens_k(PROJECTION_MATRIX);
	float h_norm = UV.y;
	// Fold the extra edges onto the distant profile before the chunk
	// switches mesh. Both profiles go through the same wind and track math.
	if (meadow && INSTANCE_CUSTOM.b > 0.5)
	{
		float morph = smoothstep(10.0, 14.0, view_dist);
		VERTEX = mix(VERTEX, CUSTOM0.xyz, morph);
		h_norm = mix(h_norm, CUSTOM0.w, morph);
	}
	if (!meadow && stiffness_from_instance_height && INSTANCE_CUSTOM.r > 0.0001)
		h_norm = VERTEX.y / INSTANCE_CUSTOM.r;
	else if (!meadow && stiffness_from_model_height)
		h_norm = VERTEX.y / max(model_height, 0.0001);
	float stiffness = clamp(h_norm, 0.0, 1.0);
	vec2 obj_uv = VERTEX.xy * albedo_obj_scale;

	vec3 root = MODEL_MATRIX[3].xyz;
	if (meadow)
		root += MODEL_MATRIX[0].xyz * UV2.x + MODEL_MATRIX[2].xyz * UV2.y;
	float jitter = hash21(root.xz) * 2.0 - 1.0;

	float size = use_distance_fade ? 1.0 - smoothstep(fade_start, max(fade_start + 0.01, fade_end), view_dist) : 1.0;
	if (use_near_fade)
		size *= smoothstep(near_fade_end, max(near_fade_start, near_fade_end + 0.01), distance_to_tuft);

	// Keep locations outside the board clear even when an edge texel is painted.
	vec4 imbue = vec4(0.0);
	if (use_imbuement_field)
	{
		vec2 fuv = (root.xz - field_origin) / max(field_extent, 0.0001) + 0.5;
		if (fuv.x >= 0.0 && fuv.x <= 1.0 && fuv.y >= 0.0 && fuv.y <= 1.0)
			imbue = textureLod(imbuement_field, fuv, 0.0);
		VERTEX.y *= 1.0 - clamp(imbue.g * scorch_consume + imbue.r * snow_shorten, 0.0, 1.0);
	}
	float flexible = 1.0 - clamp(imbue.r * snow_stiffen, 0.0, 1.0);
	vec2 ndir = wind_direction();
	vec2 waves = meadow_waves(root.xz, ndir, TIME);
	float wave = (waves.x * wave_strength + waves.y * detail_strength) * flexible;
	float crest = waves.x * flexible;

	// Tip drag and a little crosswind break up the leading edge of a gust.
	vec2 bend = ndir * (wind_amplitude * flexible + wave);
	bend += vec2(-ndir.y, ndir.x) * (waves.y * detail_strength * flexible);
	bend *= wind_bend * (1.0 + 0.14 * jitter);
	vec2 against = vec2(0.0);
	float flatten = 0.0;
	float rise = max(VERTEX.y, 0.0) * length(MODEL_MATRIX[1].xyz);
	float trampled = 0.0;
	if (use_tracks)
	{
		vec2 tuv = (root.xz - track_corner) / track_extent;
		vec3 footprint = textureLod(track_field, tuv, 0.0).rgb * flexible;
		trampled = footprint.b * track_flatten;
		bend *= 1.0 - footprint.b;
		crest *= 1.0 - footprint.b;
		against = (2.0 * footprint.rg - footprint.bb) * track_bend * rise;
		flatten = trampled;
	}

	// TIDE (map event tide_rises): a blade rooted below the flood surface is
	// swept flat away from the tide's origin as the front passes it, then
	// consumed (scaled to nothing, same trick as scorch). Blades on ground
	// that stays dry are untouched. Instance origin = the blade's root.
	float drowned = 1.0 - smoothstep(flood_surface_y - 0.20, flood_surface_y + 0.02, root.y);
	if (drowned > 0.0)
	{
		vec2 from_origin = root.xz - flood_origin;
		float phase = flood_reach > 0.0 ? clamp(length(from_origin) / flood_reach, 0.0, 1.0) : 0.0;
		float stagger = hash21(floor(root.xz * 3.0)) * 0.12;
		float gone = drowned * clamp((flood_t - phase * 0.6 - stagger) / 0.25, 0.0, 1.0);
		vec2 away = flood_reach > 0.0 ? normalize(from_origin + vec2(0.001, 0.0)) : ndir;
		bend *= 1.0 - gone;
		against = mix(against, away * rise, gone);
		size *= 1.0 - gone;
	}

	// GLYPH PRESS: blades near a prepared glyph are pushed away from its centre
	// and laid down, strongest under the sigil and fading just past its rim, with a
	// ripple travelling outward. Pressed blades mostly ignore the wind.
	vec2 press = vec2(0.0);
	float pressed = 0.0;
	for (int i = 0; i < glyph_site_count; i++)
	{
		if (i >= 24)
			break;
		vec4 gs = glyph_sites[i];
		vec2 off = root.xz - gs.xy;
		float d = length(off);
		float reach = gs.z * glyph_press_reach;
		if (gs.w <= 0.0 || d >= reach)
			continue;
		float fall = 1.0 - smoothstep(gs.z * 0.85, reach, d);   // full press across the sigil
		float ripple = sin(TIME * glyph_ripple_speed - d * glyph_ripple_freq + float(i) * 1.7);
		float amount = gs.w * fall * (1.0 + glyph_ripple * ripple);
		vec2 away = d > 0.001 ? off / d : vec2(1.0, 0.0);
		press += away * amount;
		pressed = max(pressed, gs.w * fall);
	}
	if (pressed > 0.0)
	{
		bend *= 1.0 - pressed * glyph_press_calm;
		against = against * (1.0 - pressed) + press * glyph_press_bend * stiffness;
		flatten = max(flatten, clamp(pressed * glyph_press_flatten, 0.0, 0.95));
	}

	// Approximate an arc. Horizontal travel grows quadratically up the
	// blade and the height lost to the bend grows faster toward the tip.
	bend *= stiffness * inversesqrt(1.0 + dot(bend, bend));
	VERTEX += local_bend(MODEL_MATRIX, bend * rise + against);
	VERTEX.y *= (1.0 - 0.60 * dot(bend, bend)) * (1.0 - flatten);
	VERTEX *= size;

	// Paint a cool wash, then break up its edges with shorter angled strokes.
	// Sample at the foot. Camera motion and blade rotation leave
	// the pigment anchored to the ground.
	vec2 drift = ndir * wave * mass_wind_follow;
	float wash = 0.5;
	float mark = 0.5;
	if (use_mass_tint)
		wash = textureLod(mass_tex, root.xz * mass_scale + drift, 0.0).r;
	if (use_mass_tint2)
	{
		vec2 stroke = vec2(dot(root.xz, ndir), dot(root.xz, vec2(-ndir.y, ndir.x)));
		mark = textureLod(mass_tex, stroke * vec2(1.0, 4.8) * stroke_scale + drift + vec2(0.5, 0.37), 0.0).r;
	}
	float lightness = wash + (mark - 0.5) * 0.26;
	float shade = 1.0 - smoothstep(0.38, 0.55, lightness);
	float paint = smoothstep(0.574, 0.642, mark + (wash - 0.5) * 0.48);

	// At the overview pull isolated highlights back toward the middle green.
	// The clump colours and the travelling glints keep their full range.
	float far_mix = smoothstep(4.0, 13.0, view_dist);
	float h = pow(stiffness, tip_bias);
	float glint = smoothstep(min(highlight_start, 0.999), 1.0, h);
	h = mix(h, mid_position, far_mix * 0.57);
	vec3 col = mix(base_color, mid_color, min(h / max(mid_position, 0.0001), 1.0));
	col = mix(col, tip_color, max(0.0, (h - mid_position) / max(1.0 - mid_position, 0.0001)));
	col = mix(col, highlight_color, glint * (0.26 + 0.42 * paint) * (1.0 - far_mix * 0.72));
	col *= 1.0 + jitter * color_variation;
	if (use_mass_tint)
		col = mix(col, col * mass_tint_color, shade * mass_strength);
	if (use_mass_tint2)
		col = mix(col, mass_tint_color2, paint * mass_strength2 * smoothstep(0.16, 0.93, stiffness));

	if (use_wind_shimmer)
	{
		float w = wind_shimmer_two_sided ? abs(crest) : max(crest, 0.0);
		float tipw = mix(1.0, stiffness, wind_shimmer_tip_bias);
		float catch_light = smoothstep(0.08, 0.62, w + (mark - 0.5) * 0.30);
		col = mix(col, wind_shimmer_color, catch_light * wind_shimmer_strength * tipw);
	}

	if (use_imbuement_field)
	{
		col = mix(col, snow_color, imbue.r * snow_strength * mix(0.25, 1.0, stiffness));
		col = mix(col, wet_color, imbue.b * wet_strength);
		float lum = dot(col, vec3(0.2126, 0.7152, 0.0722));
		col = mix(col, vec3(lum) * 0.75, imbue.a * wither_strength);
		col = mix(col, scorch_color, imbue.g * scorch_strength);
	}

	float luma = dot(col, vec3(0.299, 0.587, 0.114));
	col = mix(vec3(luma), col, color_saturation);
	if (use_mass_tint)
		col *= pool_colour(sun_pool(mass_tex, root.xz, mark), 0.62);
	float ao = mix(1.0 - ao_strength, 1.0, smoothstep(0.0, max(ao_height, 0.0001), stiffness));
	col *= ao * (1.0 - 0.45 * trampled);
	if (use_albedo_tex)
	{
		vec2 tuv = albedo_tex_object_space ? obj_uv : UV;
		col *= mix(vec3(1.0), textureLod(albedo_tex, tuv, 0.0).rgb, albedo_tex_strength);
	}
	if (use_depth_tint)
		col = mix(col, depth_color, smoothstep(depth_start, depth_end, view_dist) * depth_strength);

	// Soften differences between adjacent blade faces while preserving
	// directional light and contact shadows. Backlight follows the scene sun.
	if (use_normal_map)
	{
		vec3 map = textureLod(normal_tex, UV, 0.0).xyz * 2.0 - 1.0;
		NORMAL = normalize(mix(NORMAL, mat3(TANGENT, BINORMAL, NORMAL) * map, normal_strength));
	}
	vec3 n = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	float facing = abs(dot(n, sun_direction));
	float toon = toon_band((facing + toon_wrap) / (1.0 + toon_wrap), toon_bands, toon_softness);
	col *= mix(0.74, 1.065, toon);
	if (meadow)
		NORMAL = normalize(mix(NORMAL, vec3(0.0, 1.0, 0.0), 0.45 * far_mix));
	if (use_translucency)
	{
		vec3 through = normalize(sun_direction + n * translucency_distortion);
		float back = pow(max(0.0, dot(normalize(root - CAMERA_POSITION_WORLD), through)), translucency_power);
		col += back * translucency_strength * stiffness * translucency_color;
	}
	COLOR.rgb *= col;

	// A mark glows by itself on the ground, so it does here too. COLOR.a is how much.
	COLOR.a = 0.0;
	if (use_tile_marks && INSTANCE_CUSTOM.a > 0.5)
	{
		int number = int(INSTANCE_CUSTOM.a + 0.5);
		int side = textureSize(tile_marks, 0).x;
		vec3 tile_mark = texelFetch(tile_marks, ivec2(number % side, number / side), 0).rgb;
		float power = max(tile_mark.r, max(tile_mark.g, tile_mark.b));
		if (power > 0.0)
		{
			// Keep the foot to tip shading and the strokes, so the tile still reads as grass.
			vec3 painted = tile_mark * max(1.0, 0.35 / power) * mix(0.45, 1.3, stiffness) * mix(0.9, 1.15, paint);
			COLOR.a = tile_mark_strength * mix(0.55, 1.0, smoothstep(0.1, 0.35, power));
			// Grey what is left of the green first. Under a faint red it would turn amber.
			COLOR.rgb = mix(COLOR.rgb, vec3(dot(COLOR.rgb, vec3(0.299, 0.587, 0.114))), COLOR.a);
			COLOR.rgb = mix(COLOR.rgb, painted, COLOR.a);
		}
	}
}

void fragment()
{
	ALBEDO = COLOR.rgb * (1.0 - COLOR.a);
	EMISSION = COLOR.rgb * mix(sky_fill, vec3(1.0), COLOR.a);
	ROUGHNESS = 1.0;
}
