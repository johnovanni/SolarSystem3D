struct Line {
    eyeHigh : vec4f, eyeLow : vec4f, // the eye from this line's own zero, in two parts; the first w: the width in dots; the second: how far from its place a line that fades is gone, or 0
    color : vec4f,                   // w: opacity, 0 for a line that is not shown
    fade : vec4f,                    // the place, from the eye; w: how far from it the line begins to fade
};
@group(0) @binding(1) var<storage, read> lines : array<Line>;
struct Place { high : vec4f, low : vec4f }; // high.w: which line; low.w: 1 at the end of a line
@group(0) @binding(2) var<storage, read> places : array<Place>;
struct Point { @builtin(position) at : vec4f, @location(0) @interpolate(linear) off : f32, @location(1) @interpolate(flat) color : vec4f, @location(2) @interpolate(flat) wide : f32,
    @location(3) from_ : vec3f, @location(4) @interpolate(flat) fades : vec2f }; // where this is from the place that the line fades away from; between which distances

@vertex fn vertex(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    var p : Point;
    p.at = nowhere;
    let from_ = places[i];
    let to = places[i + 1u];
    let line = lines[u32(from_.high.w)];
    if (from_.low.w > 0.5 || line.color.w <= 0.0) { return p; }
    var atA = (from_.high.xyz - line.eyeHigh.xyz) + (from_.low.xyz - line.eyeLow.xyz);
    var atB = (to.high.xyz - line.eyeHigh.xyz) + (to.low.xyz - line.eyeLow.xyz);
    var a = scene.viewProjection * vec4f(atA, 1.0);
    var b = scene.viewProjection * vec4f(atB, 1.0);
    let near = scene.view.z;
    if (a.w < near && b.w < near) { return p; }
    if (a.w < near) {
        let t = (near - a.w) / (b.w - a.w);
        a = mix(a, b, t);
        atA = mix(atA, atB, t);
    } else if (b.w < near) {
        let t = (near - b.w) / (a.w - b.w);
        b = mix(b, a, t);
        atB = mix(atB, atA, t);
    }
    let half_ = scene.view.xy * 0.5;
    let along = (b.xy / b.w - a.xy / a.w) * half_;
    let long = length(along);
    let way = select(vec2f(1.0, 0.0), along / long, long > 1e-4);
    var quad = array<vec2f, 6>(vec2f(0, -1), vec2f(1, -1), vec2f(1, 1), vec2f(0, -1), vec2f(1, 1), vec2f(0, 1));
    let q = quad[corner];
    p.wide = line.eyeHigh.w;
    p.off = q.y * (p.wide * 0.5 + 1.0);
    let end = select(a, b, q.x > 0.5);
    p.at = vec4f(end.xy + vec2f(-way.y, way.x) * p.off / half_ * end.w, end.zw);
    p.color = line.color;
    p.from_ = select(atA, atB, q.x > 0.5) - line.fade.xyz;
    p.fades = vec2f(line.fade.w, line.eyeLow.w);
    return p;
}
@fragment fn fragment(p : Point) -> @location(0) vec4f {
    var a = clamp(p.wide * 0.5 + 0.5 - abs(p.off), 0.0, 1.0) * min(p.wide, 1.0) * p.color.a;
    if (p.fades.y > 0.0) { a *= 1.0 - smoothstep(p.fades.x, p.fades.y, length(p.from_)); }
    return vec4f(p.color.rgb * a, a);
}
