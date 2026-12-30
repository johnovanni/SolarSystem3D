struct Ball {
    center : vec4f, // from the eye, km; w: the radius
    toSun : vec4f,  // of length 1; w: 1 for a ball that glows by itself
    color : vec4f,  // w: the least size in dots
    sunAt : vec4f,  // where the Sun is, in true radii; w: how large it is
    shades : vec4f, // the first of its shades (shade.wgsl), and how many
};
@group(0) @binding(1) var<storage, read> balls : array<Ball>;
const night = 0.0331048; // 0.2 on the screen
struct Point {
    @builtin(position) at : vec4f,
    @location(0) @interpolate(perspective, sample) off : vec3f, // from the ball's middle, square to the way to it, in radii
    @location(1) @interpolate(flat) i : u32,
    @location(2) @interpolate(flat) radius : f32, // as it is drawn, km
    @location(3) @interpolate(flat) lit : f32,    // 0 for a dot, 1 for a ball
};

@vertex fn vertex(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    let b = balls[i];
    let far = length(b.center.xyz);
    let n = b.center.xyz / far;
    let dotsInKm = scene.view.w / far;
    var p : Point;
    p.i = i;
    let least = b.color.w * 0.5;
    let true_ = b.center.w * dotsInKm;
    p.radius = max(b.center.w, least / dotsInKm);
    p.lit = select(smoothstep(least, 2.0 * least, true_), 1.0, least <= 0.0);
    let q = far / p.radius;
    let half_ = q / sqrt(max(q * q - 1.0, 1e-4)); // the edge of the ball as the eye sees it, on the plane through its middle
    let a = normalize(cross(n, select(vec3f(0.0, 0.0, 1.0), vec3f(1.0, 0.0, 0.0), abs(n.z) > 0.9)));
    let c = cross(n, a);
    var quad = array<vec2f, 6>(vec2f(-1, -1), vec2f(1, -1), vec2f(1, 1), vec2f(-1, -1), vec2f(1, 1), vec2f(-1, 1));
    p.off = (a * quad[corner].x + c * quad[corner].y) * half_;
    p.at = scene.viewProjection * vec4f(b.center.xyz + p.off * p.radius, 1.0);
    return p;
}

struct Painted { @location(0) color : vec4f, @builtin(frag_depth) depth : f32 };
@fragment fn fragment(p : Point) -> Painted {
    let b = balls[p.i];
    let far = length(b.center.xyz);
    let n = b.center.xyz / far;
    // The way through this sample in radii: from the eye through p.off. Reckoned from the ball's middle, so that it is exact at any distance.
    let way = normalize(n + p.off * (p.radius / far));
    let nearest = p.off - way * dot(p.off, way);
    let inside = 1.0 - dot(nearest, nearest);
    if (inside < 0.0) { discard; }
    let normal = nearest - way * sqrt(inside);
    var out : Painted;
    let place = b.center.xyz + normal * p.radius * p.lit; // a dot is flat
    let clip = scene.viewProjection * vec4f(place, 1.0);
    if (clip.w < scene.view.z) { discard; }
    out.depth = clamp(clip.z / clip.w, 0.0, 1.0);
    // The same light as on a globe (globe.wgsl), with the same night.
    let high = dot(normal, b.toSun.xyz);
    let light = mix(vec3f(1.0), lightWith(sunFrom(normal, b.sunAt, u32(b.shades.x), u32(b.shades.y), far / (scene.view.w * p.radius)), max(high, 0.0), high, night), p.lit * (1.0 - b.toSun.w));
    out.color = vec4f(select(toValue(toLight(b.color.rgb) * light), b.color.rgb, light.g >= 1.0), 1.0);
    return out;
}
