// A world with a measured shape, with shadows of one part on another, and dust about it that shines in the Sun. All is reckoned in its own turning axes, in parts of its greatest radius.
// The numbers are ShapeNumbers of ShapePainter.cs.
struct Shape {
    center : vec4f, // from the eye, km; w: its greatest radius as drawn
    axisX : vec4f,  // its axes in the picture; w: the light of the night side, where white ground under a high Sun is 1
    axisY : vec4f,  // w: how much of the map is seen, 0 to 1
    axisZ : vec4f,  // w: 1 if it has shadows on itself
    sun : vec4f,    // the way to the Sun; w: how bright the dust is: its light where one looks past the middle at one radius would be this, times pi
    sideA : vec4f,  // two ways across the light: the axes of the picture from the Sun
    sideB : vec4f,
    color : vec4f,  // where there is no map
    dust : vec4f,   // its color
};
struct Corner { place : vec4f, normal : vec4f };
@group(0) @binding(1) var<storage, read> shapes : array<Shape>;
@group(0) @binding(2) var<storage, read> corners : array<Corner>;
@group(0) @binding(3) var<storage, read> triangles : array<u32>;
@group(0) @binding(4) var map : texture_2d<f32>;
@group(0) @binding(5) var smoothly : sampler;
@group(0) @binding(6) var fromSun : texture_depth_2d;
@group(0) @binding(7) var isLit : sampler_comparison;

const margin = 1.03; // the picture from the Sun goes a little beyond the shape

// ------------------------------------------------------------------ the picture from the Sun: 1 is nearest to it
fn inSunPicture(s : Shape, p : vec3f) -> vec3f { return vec3f(dot(p, s.sideA.xyz), dot(p, s.sideB.xyz), 0.5 * dot(p, s.sun.xyz)) / margin + vec3f(0.0, 0.0, 0.5); }
@vertex fn sunView(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> @builtin(position) vec4f {
    return vec4f(inSunPicture(shapes[i], corners[triangles[corner]].place.xyz), 1.0);
}
fn open(s : Shape, p : vec3f, closer : f32) -> f32 {
    let q = inSunPicture(s, p);
    if (any(abs(q.xy) >= vec2f(1.0))) { return 1.0; }
    return textureSampleCompareLevel(fromSun, isLit, vec2f(q.x * 0.5 + 0.5, 0.5 - q.y * 0.5), max(q.z, 0.0) + closer);
}

// ------------------------------------------------------------------ dust
// Dust that thins with the square of the distance, as it does when it streams out evenly, along the way from the eye to a distance: its light, less what is in the shadow of the rock. The steps are
// even in the angle seen from the middle of the rock: each then holds the same amount of dust, however far the shadow goes. Only the part of the way that can be behind the rock is looked at.
fn haze(s : Shape, eye : vec3f, way : vec3f, to : f32, at : vec4f) -> f32 {
    let along = -dot(eye, way);
    let off = max(length(eye + way * along), max(0.005, 0.5 * length(eye) / scene.view.w)); // seen from afar, not finer than a dot
    let all = (atan((to - along) / off) + atan(along / off)) / off;
    let start = inSunPicture(s, eye);
    var go = inSunPicture(s, way) - vec3f(0.0, 0.0, 0.5);
    go = select(go, vec3f(1e-9), abs(go) < vec3f(1e-9));
    let one = (vec2f(-1.0) - start.xy) / go.xy;
    let two = (vec2f(1.0) - start.xy) / go.xy;
    let top = (1.0 - start.z) / go.z; // nearer to the Sun than the rock there is no shadow
    let a = max(max(min(one.x, two.x), min(one.y, two.y)), select(max(top, 0.0), 0.0, go.z > 0.0));
    let b = min(min(max(one.x, two.x), max(one.y, two.y)), select(to, min(top, to), go.z > 0.0));
    var dark = 0.0;
    if (b > a) {
        let low = atan((a - along) / off);
        let angle = atan((b - along) / off) - low;
        let steps = clamp(i32(ceil(angle * 10.0)), 3, 16); // none is wider than 6 degrees, or 11 where the way passes the rock from far to far
        let step = angle / f32(steps);
        let first = fract(52.9829189 * fract(dot(at.xy, vec2f(0.06711056, 0.00583715))));
        for (var i = 0; i < steps; i++) { dark += 1.0 - open(s, eye + way * (along + off * tan(low + (f32(i) + first) * step)), 0.0); }
        dark *= step / off;
    }
    return max(all - dark, 0.0) * s.sun.w;
}

// ------------------------------------------------------------------ the ground
struct Point {
    @builtin(position) at : vec4f,
    @location(0) place : vec3f,
    @location(1) normal : vec3f,
    @location(2) @interpolate(flat) i : u32,
};
@vertex fn vertex(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    let s = shapes[i];
    let c = corners[triangles[corner]];
    let p = c.place.xyz * s.center.w;
    return Point(scene.viewProjection * vec4f(s.center.xyz + s.axisX.xyz * p.x + s.axisY.xyz * p.y + s.axisZ.xyz * p.z, 1.0), c.place.xyz, c.normal.xyz, i);
}
fn inOwn(s : Shape, v : vec3f) -> vec3f { return vec3f(dot(v, s.axisX.xyz), dot(v, s.axisY.xyz), dot(v, s.axisZ.xyz)); }

@fragment fn fragment(p : Point) -> @location(0) vec4f {
    let s = shapes[p.i];
    let u = angleOf(p.place.y, p.place.x) / (2.0 * pi) + 0.5;
    let v = 0.5 - angleOf(p.place.z, length(p.place.xy)) / pi;
    let other = fract(u + 0.5); // where the edges of the map meet, u jumps and this does not
    let dx = vec2f(select(dpdx(other), dpdx(u), abs(dpdx(u)) < abs(dpdx(other))), dpdx(v));
    let dy = vec2f(select(dpdy(other), dpdy(u), abs(dpdy(u)) < abs(dpdy(other))), dpdy(v));
    let ground = mix(toLight(s.color.rgb), textureSampleGrad(map, smoothly, vec2f(u, v), dx, dy).rgb, s.axisY.w);
    let n = normalize(p.normal);
    let high = dot(n, s.sun.xyz);
    var day = max(high, 0.0) * s.dust.w;
    if (high > 0.0 && s.axisZ.w > 0.0) {
        var sum = 0.0;
        for (var x = -1; x <= 1; x++) {
            for (var y = -1; y <= 1; y++) { sum += open(s, p.place + n * 0.0045 + (s.sideA.xyz * f32(x) + s.sideB.xyz * f32(y)) * 0.002, 0.0005); }
        }
        day *= sum / 9.0;
    }
    var light = ground * (s.axisX.w + (1.0 - s.axisX.w) * day);
    if (s.sun.w > 0.0) {
        let eye = inOwn(s, -s.center.xyz) / s.center.w;
        let far = distance(p.place, eye);
        light += s.dust.rgb * haze(s, eye, (p.place - eye) / far, far, p.at);
    }
    return vec4f(toValue(light), 1.0);
}

// The dust beside the rock, over all that is empty behind it.
struct Everywhere { @builtin(position) at : vec4f, @location(0) @interpolate(flat) i : u32 };
@vertex fn everywhere(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Everywhere {
    return Everywhere(vec4f(f32(corner & 1u) * 4.0 - 1.0, f32(corner >> 1u) * 4.0 - 1.0, 0.0, 1.0), i);
}
@fragment fn beside(p : Everywhere) -> @location(0) vec4f {
    let s = shapes[p.i];
    let way = scene.forward.xyz + scene.right.xyz * (p.at.x / scene.view.x * 2.0 - 1.0) + scene.up.xyz * (1.0 - p.at.y / scene.view.y * 2.0);
    let light = haze(s, inOwn(s, -s.center.xyz) / s.center.w, inOwn(s, normalize(way)), 1e9, p.at);
    if (light < 1e-5) { discard; }
    let value = toValue(s.dust.rgb * light);
    return vec4f(max(value + grain(p.at) * min(light * 5e3, 1.0), vec3f(0.0)), value.g);
}
