// Share broad, stationary colour masses. Each surface supplies its own
// smaller marks to break up the edges. The same noise drives the meadow.
uniform float pool_strength : hint_range(0.0, 1.0) = 1.0;

float sun_pool(sampler2D field, vec2 world, float mark) {
    vec2 uv = vec2(world.x + 0.32 * world.y, world.y - 0.26 * world.x) * vec2(0.008, 0.013);
    float light = textureLod(field, uv + vec2(0.28, 0.46), 0.0).r + 0.12 * (mark - 0.5);
    return smoothstep(0.405, 0.645, light);
}

vec3 pool_colour(float sun, float strength) {
    vec3 tint = mix(vec3(0.48, 0.63, 0.82), vec3(1.78, 1.48, 1.02), sun);
    return mix(vec3(1.0), tint, pool_strength * strength);
}
