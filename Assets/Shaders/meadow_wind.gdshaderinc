// Shared by meadow blades and flower surfaces. Sample both waves at the
// foot so a blade can turn as a whole without stretching across a gust.
group_uniforms wind;
uniform sampler2D wind_noise : hint_default_black, repeat_enable, filter_linear;
uniform vec2 wind_dir = vec2(1.0, 0.35);
/** Tip travel as a fraction of plant height. */
uniform float wind_bend : hint_range(0.0, 1.0) = 0.72;
/** Steady lean under the travelling gusts. */
uniform float wind_amplitude : hint_range(0.0, 1.0) = 0.32;
/** Smaller scales give broader patches of wind. */
uniform float wave_scale : hint_range(0.01, 1.0) = 0.024;
uniform float wave_speed : hint_range(0.0, 3.0) = 0.058;
uniform float wave_strength : hint_range(0.0, 2.0) = 0.86;
/** Lower values stretch gusts across the wind. */
uniform float wave_stretch : hint_range(0.05, 1.0) = 0.42;
uniform float detail_scale : hint_range(0.1, 6.0) = 0.135;
uniform float detail_speed : hint_range(0.0, 3.0) = 0.17;
uniform float detail_strength : hint_range(0.0, 1.0) = 0.17;
group_uniforms;

vec2 wind_direction()
{
	return wind_dir / max(length(wind_dir), 0.0001);
}

vec2 meadow_waves(vec2 root, vec2 direction, float seconds)
{
	vec2 p = vec2(dot(root, direction), dot(root, vec2(-direction.y, direction.x)));
	vec2 front = p * vec2(1.0, wave_stretch) * wave_scale - vec2(seconds * wave_speed, 0.0);
	vec2 eddy = p * detail_scale - vec2(1.0, 0.23) * (seconds * detail_speed);
	return vec2(textureLod(wind_noise, front, 0.0).r,
				textureLod(wind_noise, eddy, 0.0).r) * 2.0 - 1.0;
}

// Yaw plus equal X/Z scale for grass. Flowers may also tilt, with uniform
// scale. In both cases this projects a world offset into local mesh space.
vec3 local_bend(mat4 model, vec2 offset)
{
	return transpose(mat3(model)) * vec3(offset.x, 0.0, offset.y)
			/ max(dot(model[0].xyz, model[0].xyz), 0.000001);
}
