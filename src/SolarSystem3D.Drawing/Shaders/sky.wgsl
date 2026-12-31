// What is infinitely far away. Directions are taken relative to the one in the middle of the view, so that the small numbers in a telescope stay exact. The numbers are SkyNumbers of SkyPainter.cs.
struct Sky {
    middleHigh : vec4f, middleLow : vec4f, // the direction in the middle, in two parts
    rowX : vec4f, rowY : vec4f, rowW : vec4f, // from a direction relative to the middle to the picture; w: what the middle itself gives
    pictureX : vec4f, pictureY : vec4f, pictureZ : vec4f, // the axes of the picture; the first w: its strength, the second: how much smaller a copy of it is read
    stars : vec4f,                   // what the stars' size and strength are multiplied by; the strength of the lines
};
@group(0) @binding(1) var<uniform> sky : Sky;

fn seen(high : vec3f, low : vec3f) -> vec3f { // x, y and w
    let d = (high - sky.middleHigh.xyz) + (low - sky.middleLow.xyz);
    return vec3f(dot(d, sky.rowX.xyz) + sky.rowX.w, dot(d, sky.rowY.xyz) + sky.rowY.w, dot(d, sky.rowW.xyz) + sky.rowW.w);
}

struct Star { high : vec4f, low : vec4f, color : vec4f }; // high.w: size in dots; color.w: strength
@group(0) @binding(2) var<storage, read> stars : array<Star>;
struct Point { @builtin(position) at : vec4f, @location(0) @interpolate(linear) off : vec2f, @location(1) @interpolate(flat) color : vec4f, @location(2) @interpolate(flat) wide : f32 };

@vertex fn star(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    var p : Point;
    p.at = nowhere;
    let s = stars[i];
    let at = seen(s.high.xyz, s.low.xyz);
    if (at.z < 1e-4) { return p; }
    var quad = array<vec2f, 6>(vec2f(-1, -1), vec2f(1, -1), vec2f(1, 1), vec2f(-1, -1), vec2f(1, 1), vec2f(-1, 1));
    p.wide = s.high.w * sky.stars.x;
    p.off = quad[corner] * (p.wide * 0.5 + 0.5);
    p.at = vec4f(at.xy / at.z + p.off * 2.0 / scene.view.xy, 0.0, 1.0);
    p.color = vec4f(s.color.rgb, clamp(s.color.a * sky.stars.y, 0.0, 1.0) * sky.stars.w);
    return p;
}
@fragment fn starDot(p : Point) -> @location(0) vec4f {
    let a = clamp(p.wide * 0.5 + 0.5 - length(p.off), 0.0, 1.0) * p.color.a;
    return vec4f(p.color.rgb * a, a);
}

struct Piece { fromHigh : vec4f, fromLow : vec4f, toHigh : vec4f, toLow : vec4f, color : vec4f }; // fromHigh.w: width in dots; color.w: opacity
@group(0) @binding(3) var<storage, read> pieces : array<Piece>;

@vertex fn line(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    var p : Point;
    p.at = nowhere;
    let piece = pieces[i];
    var a = seen(piece.fromHigh.xyz, piece.fromLow.xyz);
    var b = seen(piece.toHigh.xyz, piece.toLow.xyz);
    let near = 1e-3;
    if (a.z < near && b.z < near) { return p; }
    if (a.z < near) { a = mix(a, b, (near - a.z) / (b.z - a.z)); } else if (b.z < near) { b = mix(b, a, (near - b.z) / (a.z - b.z)); }
    let half_ = scene.view.xy * 0.5;
    let along = (b.xy / b.z - a.xy / a.z) * half_;
    let long = length(along);
    let way = select(vec2f(1.0, 0.0), along / long, long > 1e-4);
    var quad = array<vec2f, 6>(vec2f(0, -1), vec2f(1, -1), vec2f(1, 1), vec2f(0, -1), vec2f(1, 1), vec2f(0, 1));
    let q = quad[corner];
    p.wide = piece.fromHigh.w;
    p.off = vec2f(q.y * (p.wide * 0.5 + 1.0), 0.0);
    let end = select(a, b, q.x > 0.5);
    p.at = vec4f(end.xy + vec2f(-way.y, way.x) * p.off.x / half_ * end.z, 0.0, end.z);
    p.color = vec4f(piece.color.rgb, piece.color.a * sky.stars.z);
    return p;
}
@fragment fn linePart(p : Point) -> @location(0) vec4f {
    let a = clamp(p.wide * 0.5 + 0.5 - abs(p.off.x), 0.0, 1.0) * min(p.wide, 1.0) * p.color.a;
    return vec4f(p.color.rgb * a, a);
}

@group(0) @binding(4) var picture : texture_2d<f32>;
@group(0) @binding(5) var between : sampler;
struct Whole { @builtin(position) at : vec4f, @location(0) @interpolate(linear) xy : vec2f };

@vertex fn whole(@builtin(vertex_index) corner : u32) -> Whole {
    var w : Whole;
    w.xy = vec2f(f32(corner & 1u) * 4.0 - 1.0, f32(corner >> 1u) * 4.0 - 1.0);
    w.at = vec4f(w.xy, 0.0, 1.0);
    return w;
}
@fragment fn pictureDot(w : Whole) -> @location(0) vec4f {
    let way = normalize(scene.forward.xyz + scene.right.xyz * w.xy.x + scene.up.xyz * w.xy.y);
    let x = dot(way, sky.pictureX.xyz);
    let y = dot(way, sky.pictureY.xyz);
    let z = dot(way, sky.pictureZ.xyz);
    let at = vec2f(0.5 - angleOf(y, x) / (2.0 * pi), 0.5 - angleOf(z, length(vec2f(x, y))) / pi);
    let light = textureSampleLevel(picture, between, at, sky.pictureY.w).rgb;
    return vec4f(max(toValue(light) * sky.pictureX.w + grain(w.at), vec3f(0.0)), 0.0); // light is added to what is there: nothing is hidden
}
