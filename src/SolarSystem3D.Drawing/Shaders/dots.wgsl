struct Layer {
    eyeHigh : vec4f, eyeLow : vec4f, // the eye from this layer's own zero, in two parts
    color : vec4f,                   // w: the size in dots
    days : i32, part : f32,          // since J2000: whole days, and the rest
    spare : vec2f,
};
@group(0) @binding(1) var<uniform> layer : Layer;
struct Dot { @builtin(position) at : vec4f, @location(0) @interpolate(linear) off : vec2f };

fn dot_(from_ : vec3f, corner : u32) -> Dot {
    var d : Dot;
    d.at = scene.viewProjection * vec4f(from_, 1.0);
    if (d.at.w < scene.view.z) { d.at = nowhere; return d; }
    var quad = array<vec2f, 6>(vec2f(-1, -1), vec2f(1, -1), vec2f(1, 1), vec2f(-1, -1), vec2f(1, 1), vec2f(-1, 1));
    d.off = quad[corner] * (layer.color.w * 0.5 + 0.5);
    d.at = vec4f(d.at.xy + d.off * 2.0 / scene.view.xy * d.at.w, d.at.zw);
    return d;
}

struct Place { high : vec4f, low : vec4f };
@group(0) @binding(2) var<storage, read> places : array<Place>;
@vertex fn place(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Dot {
    return dot_((places[i].high.xyz - layer.eyeHigh.xyz) + (places[i].low.xyz - layer.eyeLow.xyz), corner);
}

// A closed orbit. Turns are counted in parts of 2^32, so that whole ones fall away by themselves, for any date.
struct Orbit {
    toPerihelion : vec4f, // half the long axis, km; w: 1 - eccentricity
    sideways : vec4f,     // half the short axis, km; w: the greatest distance at which it is shown, km
    time : vec4f,         // shown from and until, days since J2000; turns a day; eccentricity
    turns : vec4u,        // at J2000; a day, whole and rest (signed, in 2^-32 of a part)
};
@group(0) @binding(3) var<storage, read> orbits : array<Orbit>;
@vertex fn orbit(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Dot {
    let o = orbits[i];
    let now = f32(layer.days) + layer.part;
    var hidden : Dot;
    hidden.at = nowhere;
    if (now < o.time.x || now > o.time.y) { return hidden; }
    let turned = o.turns.x + bitcast<u32>(layer.days) * o.turns.y + bitcast<u32>(i32(round(f32(layer.days) * (f32(bitcast<i32>(o.turns.z)) / 4294967296.0))))
        + bitcast<u32>(i32(round(layer.part * o.time.z * 4294967296.0)));
    let m = f32(bitcast<i32>(turned)) * (2.0 * pi / 4294967296.0); // from -pi to pi
    let e = o.time.w;
    let rest = o.toPerihelion.w; // 1 - e, exact also when it is small
    // Kepler: x - e sin x = m, written as rest x + e (x - sin x), as near the Sun x and sin x are almost the same.
    var x = m + 0.85 * e * sign(m);
    for (var k = 0; k < 8; k++) {
        let half = sin(x * 0.5);
        x -= (rest * x + e * less(x) - m) / (rest + e * 2.0 * half * half);
    }
    let half = sin(x * 0.5);
    let place = o.toPerihelion.xyz * (rest - 2.0 * half * half) + o.sideways.xyz * sin(x);
    if (length(place) > o.sideways.w) { return hidden; }
    return dot_((place - layer.eyeHigh.xyz) - layer.eyeLow.xyz, corner);
}
fn less(x : f32) -> f32 { // x - sin x
    let s = x * x;
    if (s > 0.6) { return x - sin(x); }
    return x * s / 6.0 * (1.0 - s / 20.0 * (1.0 - s / 42.0 * (1.0 - s / 72.0 * (1.0 - s / 110.0))));
}
@fragment fn fragment(d : Dot) -> @location(0) vec4f {
    let a = clamp(layer.color.w * 0.5 + 0.5 - length(d.off), 0.0, 1.0);
    if (a <= 0.0) { discard; } // the corners hide nothing
    return vec4f(layer.color.rgb * a, a);
}
