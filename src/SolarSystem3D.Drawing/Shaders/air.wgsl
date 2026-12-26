// The air of the Earth: sunlight that it scatters once. Figures: Hillaire (2020), "A Scalable and Production Ready Sky and Atmosphere Rendering Technique", table 1. It follows globe.wgsl.
// All is reckoned in Earth's round axes, in km of the true Earth, however large it is drawn. The numbers are SkyNumbers of EarthAir.cs.
struct Sky {
    eye : vec4f, // from the middle of the Earth; w: 0, or in how many steps each dot is reckoned by itself (for the tests)
    sun : vec4f, // the way to the Sun; w: how far the eye is from the middle
};
@group(0) @binding(4) var<uniform> sky : Sky;
@group(0) @binding(5) var toSun : texture_2d<f32>;      // how much sunlight comes through, by the height and the height of the Sun
@group(0) @binding(6) var evenly : sampler;
@group(0) @binding(7) var airLight : texture_2d<f32>;   // the table: how much light the air gives
@group(0) @binding(8) var airThrough : texture_2d<f32>; // and how much comes through it
const earth = 6371.0;
const thick = 100.0;
const rayleigh = vec3f(5.802e-3, 13.558e-3, 33.1e-3);
const dust = 3.996e-3;
const dustLoss = 4.440e-3;
const ozone = vec3f(0.650e-3, 1.881e-3, 0.085e-3);
const bright = 1.8; // how long the picture is exposed: white ground under a high Sun would be 1.8 times too bright. With no clouds, nothing on this Earth is that white but ice

fn sunlight(height : f32, up : f32) -> vec3f {
    let q = earth / (earth + height);
    let horizon = -sqrt(max(1.0 - q * q, 0.0));
    let above = up - horizon;
    let uv = vec2f(sqrt(clamp(above / (1.0 - horizon), 0.0, 1.0)), sqrt(clamp(height / thick, 0.0, 1.0)));
    return textureSampleLevel(toSun, evenly, uv * (vec2f(255.0, 63.0) / vec2f(256.0, 64.0)) + vec2f(0.5 / 256.0, 0.5 / 64.0), 0.0).rgb * smoothstep(-0.0047, 0.0047, above);
}

struct Air { light : vec3f, through : vec3f };
fn air(start : vec3f, way : vec3f, long : f32, steps : i32) -> Air { // start: from the middle of the Earth
    let step = long / f32(steps);
    let c = dot(way, sky.sun.xyz);
    let phaseAir = 3.0 / (16.0 * pi) * (1.0 + c * c);
    const g = 0.8;
    let phaseDust = 3.0 / (8.0 * pi) * (1.0 - g * g) * (1.0 + c * c) / ((2.0 + g * g) * pow(1.0 + g * g - 2.0 * g * c, 1.5));
    var a = Air(vec3f(0.0), vec3f(1.0));
    for (var i = 0; i < steps; i++) {
        let p = start + way * ((f32(i) + 0.5) * step);
        let r = length(p);
        let height = max(r - earth, 0.0);
        let thin = exp(-height / 8.0);
        let low = exp(-height / 1.2);
        let loss = rayleigh * thin + dustLoss * low + ozone * max(1.0 - abs(height - 25.0) / 15.0, 0.0);
        let half_ = exp(-loss * step * 0.5);
        a.light += a.through * half_ * sunlight(height, dot(p, sky.sun.xyz) / r) * (rayleigh * thin * phaseAir + dust * low * phaseDust) * step;
        a.through *= half_ * half_;
    }
    a.light *= pi; // in the measure of white ground under a high Sun
    return a;
}

// Before the ground: from where the way comes into the air to the place on the ground.
fn airToGround(on : vec3f, steps : i32) -> Air {
    let toEye = normalize(sky.eye.xyz - on);
    let b = dot(on, toEye);
    let long = min(-b + sqrt(b * b + (earth + thick) * (earth + thick) - earth * earth), distance(sky.eye.xyz, on));
    return air(on + toEye * long, -toEye, long, steps);
}
// Beside the ground: all through the air. near: the place on the way that is nearest to the middle of the Earth.
fn airBeside(near : vec3f, way : vec3f, steps : i32) -> Air {
    let half_ = sqrt(max((earth + thick) * (earth + thick) - dot(near, near), 0.0));
    return air(near - way * half_, way, 2.0 * half_, steps);
}

// ------------------------------------------------------------------ the table
// Worked out once for each picture. Across: the way round from the Sun's side, 0 to 180 degrees (the other half is its mirror image).
// Upper half: the air before the ground, from the point under the eye out to the horizon. Lower half: the air beside the ground, from the horizon up.
const across = 256.0;
const down = 192.0; // in each half
fn farthest() -> f32 { return sqrt((1.0 - earth / sky.sun.w) / 2.0); } // the sine of half the angle from under the eye to the horizon
fn sunSide(n : vec3f) -> vec3f { // square to n, on the side of the Sun
    let s = sky.sun.xyz - n * dot(n, sky.sun.xyz);
    return select(square(n), normalize(s), dot(s, s) > 1e-10);
}
fn place(n : vec3f, v : vec3f) -> f32 {
    let side = v - n * dot(n, v);
    let s = sunSide(n);
    return select(0.0, angleOf(length(cross(side, s)), dot(side, s)) / pi, dot(side, side) > 1e-14 * dot(v, v)) * (across - 1.0) + 0.5;
}
fn groundPlace(n : vec3f) -> vec2f { // n: from the middle of the Earth to the place on the ground, length 1
    let toEye = normalize(sky.eye.xyz);
    let part = clamp(distance(toEye, n) * 0.5 / farthest(), 0.0, 1.0);
    return vec2f(place(toEye, n) / across, ((1.0 - sqrt(1.0 - part)) * (down - 1.0) + 0.5) / (2.0 * down));
}
fn skyPlace(near : vec3f) -> vec2f {
    let part = clamp((length(near) - earth) / thick, 0.0, 1.0);
    return vec2f(place(normalize(sky.eye.xyz), near) / across, (sqrt(part) * (down - 1.0) + 0.5 + down) / (2.0 * down));
}
@group(0) @binding(9) var lightOut : texture_storage_2d<rgba16float, write>;
@group(0) @binding(10) var throughOut : texture_storage_2d<rgba16float, write>;
@compute @workgroup_size(8, 8) fn fill(@builtin(global_invocation_id) id : vec3u) {
    const steps = 64;
    let at = vec2f(id.xy);
    let toEye = normalize(sky.eye.xyz);
    let s = sunSide(toEye);
    let round = at.x / (across - 1.0) * pi;
    let side = normalize(s * cos(round) + cross(toEye, s) * sin(round));
    var a : Air;
    if (at.y < down) {
        let y = 1.0 - at.y / (down - 1.0);
        let h = farthest() * (1.0 - y * y);
        a = airToGround((toEye * (1.0 - 2.0 * h * h) + side * (2.0 * h * sqrt(1.0 - h * h))) * earth, steps);
    } else {
        let y = (at.y - down) / (down - 1.0);
        let off = earth + thick * y * y;
        let sine = off / sky.sun.w;
        let cosine = sqrt(max(1.0 - sine * sine, 0.0));
        a = airBeside((toEye * sine + side * cosine) * off, side * sine - toEye * cosine, steps);
    }
    textureStore(lightOut, id.xy, vec4f(a.light, 1.0));
    textureStore(throughOut, id.xy, vec4f(a.through, 1.0));
}

// ------------------------------------------------------------------ what is seen
fn grain(at : vec4f) -> vec3f { return vec3f((fract(52.9829189 * fract(dot(at.xy, vec2f(0.06711056, 0.00583715)))) - 0.5) / 255.0); } // of less than one step, against bands

@fragment fn groundInAir(p : Point) -> @location(0) vec4f {
    let g = globes[p.i];
    let on = ground(g, p.place);
    let n = normalize(p.place);
    let at = groundPlace(n);
    var a = Air(textureSampleLevel(airLight, evenly, at, 0.0).rgb, textureSampleLevel(airThrough, evenly, at, 0.0).rgb);
    if (sky.eye.w > 0.0) { a = airToGround(n * earth, i32(sky.eye.w)); }
    let day = max(on.high, 0.0);
    let bare = on.light * (g.axisY.w + (1.0 - g.axisY.w) * day);
    let inAir = (on.light * day * sunlight(0.0, on.high) * a.through + a.light) * bright + on.light * g.axisY.w;
    return vec4f(mix(toValue(mix(bare, inAir, g.axisZ.w)) + grain(p.at), g.line.rgb, on.line), 1.0);
}

// A ring about the ground, from a little inside its edge to a little outside the air, through the places that are nearest to the middle of the Earth. It writes no depth, so what is behind shines through.
@vertex fn ring(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    const round = 256u;
    let g = globes[i];
    let cell = vec2u(corner / 6u, corner % 6u);
    let outside = cell.y == 1u || cell.y == 2u || cell.y == 4u;
    let turn = 2.0 * pi * f32((cell.x + select(0u, 1u, cell.y == 2u || cell.y == 4u || cell.y == 5u)) % round) / f32(round);
    let toEye = normalize(sky.eye.xyz);
    let s = square(toEye);
    let off = select(earth - 1.0, (earth + thick) * 1.0001, outside); // the straight pieces of the ring cut its corners by less than that
    let sine = min(off / sky.sun.w, 1.0);
    var p : Point;
    p.i = i;
    p.place = (toEye * sine + normalize(s * cos(turn) + cross(toEye, s) * sin(turn)) * sqrt(1.0 - sine * sine)) * off / earth;
    p.at = scene.viewProjection * vec4f(g.center.xyz + g.axisX.xyz * p.place.x + g.axisY.xyz * p.place.y + g.axisZ.xyz * p.place.z, 1.0);
    p.at.z *= 0.98; // a little farther away than the ground's edge, which is drawn already
    return p;
}
@fragment fn beside(p : Point) -> @location(0) vec4f {
    let to = p.place * earth;
    let way = normalize(to - sky.eye.xyz);
    let near = to - way * dot(to, way);
    if (length(near) >= earth + thick) { discard; }
    let at = skyPlace(near);
    var a = Air(textureSampleLevel(airLight, evenly, at, 0.0).rgb, textureSampleLevel(airThrough, evenly, at, 0.0).rgb);
    if (sky.eye.w > 0.0) { a = airBeside(near, way, i32(sky.eye.w)); }
    let part = globes[p.i].axisZ.w;
    return vec4f(max(toValue(a.light * bright) + grain(p.at), vec3f(0.0)), 1.0 - dot(a.through, vec3f(0.2126, 0.7152, 0.0722))) * part;
}
