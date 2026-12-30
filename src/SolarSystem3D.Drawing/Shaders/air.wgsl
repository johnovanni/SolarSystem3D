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

// From inside the air, up to the sky: from the eye to where the way leaves the air. up: the sine of how high it goes. Going up, the steps are short near the eye, where the air is thickest.
fn airAbove(way : vec3f, up : f32, steps : i32) -> Air {
    let b = sky.sun.w * up;
    let long = -b + sqrt(max(b * b + (earth + thick) * (earth + thick) - sky.sun.w * sky.sun.w, 0.0));
    if (up <= 0.0) { return air(sky.eye.xyz, way, long, steps); }
    let quarter = long / 4.0;
    let near = air(sky.eye.xyz, way, quarter / 4.0, steps / 2);
    let middle = air(sky.eye.xyz + way * (quarter / 4.0), way, quarter * 0.75, steps / 4);
    let far = air(sky.eye.xyz + way * quarter, way, long - quarter, steps / 4);
    return Air(near.light + near.through * (middle.light + middle.through * far.light), near.through * middle.through * far.through);
}

// ------------------------------------------------------------------ the table
// Worked out once for each picture. Across: the way round from the Sun's side, 0 to 180 degrees (the other half is its mirror image).
// Upper half: the air before the ground, from the point under the eye out to the horizon. Lower half: the air beside the ground, from the horizon up; for an eye inside the air up to right overhead.
const across = 256.0;
const down = 192.0; // in each half
fn farthest() -> f32 { return sqrt((1.0 - earth / sky.sun.w) / 2.0); } // the sine of half the angle from under the eye to the horizon
fn sunSide(n : vec3f) -> vec3f { // square to n, on the side of the Sun
    let s = sky.sun.xyz - n * dot(n, sky.sun.xyz);
    return select(square(n), normalize(s), dot(s, s) > 1e-10);
}
// The way to the side is made 1 long before its angle is reckoned. The angle does not need that, but without it about one picture in thirty had some dots at the rim with the light of others on an Intel Iris Xe under
// Direct3D 11 (measured 2026-12-30, also in 2.0.0). Every number on the way was right when it was looked at, so the fault seems to lie in how the shader is translated there. SteadyTests watches over it.
fn place(n : vec3f, v : vec3f) -> f32 {
    let aside = v - n * dot(n, v);
    let far = length(aside);
    let side = aside / max(far, 1e-20);
    let s = sunSide(n);
    return select(0.0, angleOf(length(cross(side, s)), dot(side, s)) / pi, far > 1e-7 * length(v)) * (across - 1.0) + 0.5;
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
fn isInside() -> bool { return sky.sun.w < earth + thick; }
fn horizon() -> f32 { return -angleOf(sqrt(max(sky.sun.w * sky.sun.w - earth * earth, 0.0)), earth); } // how high it is for the eye: below 0
struct Up { sine : f32, part : f32 }; // of a way from an eye inside the air: how high it goes, and where that is from the horizon, 0, to overhead, 1
fn upward(way : vec3f) -> Up {
    let toEye = normalize(sky.eye.xyz);
    let sine = dot(way, toEye);
    let high = angleOf(sine, length(way - toEye * sine));
    return Up(sine, clamp((high - horizon()) / (pi / 2.0 - horizon()), 0.0, 1.0));
}
fn abovePlace(way : vec3f, part : f32) -> vec2f {
    return vec2f(place(normalize(sky.eye.xyz), way) / across, (sqrt(part) * (down - 1.0) + 0.5 + down) / (2.0 * down));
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
        if (isInside()) {
            let high = mix(horizon(), pi / 2.0, y * y);
            a = airAbove(toEye * sin(high) + side * cos(high), sin(high), steps);
        } else {
            let off = earth + thick * y * y;
            let sine = off / sky.sun.w;
            let cosine = sqrt(max(1.0 - sine * sine, 0.0));
            a = airBeside((toEye * sine + side * cosine) * off, side * sine - toEye * cosine, steps);
        }
    }
    textureStore(lightOut, id.xy, vec4f(a.light, 1.0));
    textureStore(throughOut, id.xy, vec4f(a.through, 1.0));
}

// ------------------------------------------------------------------ what is seen
@fragment fn groundInAir(p : Point) -> @location(0) vec4f {
    let g = globes[p.i];
    let on = ground(g, p.place);
    let n = normalize(p.place);
    let at = groundPlace(n);
    var a = Air(textureSampleLevel(airLight, evenly, at, 0.0).rgb, textureSampleLevel(airThrough, evenly, at, 0.0).rgb);
    if (sky.eye.w > 0.0) { a = airToGround(n * earth, i32(sky.eye.w)); }
    let open = openOver(g, n, 0.5 * (length(dpdx(p.place)) + length(dpdy(p.place)))).sun;
    let day = max(on.high, 0.0) * open;
    let bare = on.light * (g.axisY.w + (1.0 - g.axisY.w) * day);
    let inAir = (on.light * day * sunlight(0.0, on.high) * a.through + a.light * open) * bright + on.light * g.axisY.w;
    return vec4f(mix(toValue(mix(bare, inAir, g.axisZ.w)) + grain(p.at), g.line.rgb, on.line), 1.0);
}

// A ring about the ground, from a little inside its edge to a little outside the air. It writes no depth, so what is behind shines through.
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
    let eye = sky.eye.xyz / earth;
    let way = (toEye * sine + normalize(s * cos(turn) + cross(toEye, s) * sin(turn)) * sqrt(1.0 - sine * sine)) * off / earth - eye;
    p.place = eye + way * (sqrt(sky.sun.w * sky.sun.w - earth * earth) / earth / length(way)); // as far away as the horizon: near the air the ring would else lean over the ground
    p.at = scene.viewProjection * vec4f(g.center.xyz + g.axisX.xyz * p.place.x + g.axisY.xyz * p.place.y + g.axisZ.xyz * p.place.z, 1.0);
    p.at.z *= 0.999; // a little farther away than the ground's edge, which is drawn already
    return p;
}
@fragment fn beside(p : Point) -> @location(0) vec4f {
    let to = p.place * earth;
    let way = normalize(to - sky.eye.xyz);
    let near = to - way * dot(to, way);
    if (length(near) >= earth + thick || dot(way, sky.eye.xyz) >= 0.0) { discard; } // or its air lies behind the eye: just above the air the ring reaches overhead
    let at = skyPlace(near);
    var a = Air(textureSampleLevel(airLight, evenly, at, 0.0).rgb, textureSampleLevel(airThrough, evenly, at, 0.0).rgb);
    if (sky.eye.w > 0.0) { a = airBeside(near, way, i32(sky.eye.w)); }
    a.light *= openOver(globes[p.i], normalize(near), 0.0).sun;
    return seen(a, p);
}
fn seen(a : Air, p : Point) -> vec4f {
    return vec4f(max(toValue(a.light * bright) + grain(p.at), vec3f(0.0)), 1.0 - dot(a.through, vec3f(0.2126, 0.7152, 0.0722))) * globes[p.i].axisZ.w;
}

// For an eye inside the air: a triangle over the whole picture, as far away as the horizon, so that all of the ground is before it and what is in space is behind it.
@vertex fn whole(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    let g = globes[i];
    let at = vec2f(select(-1.0, 3.0, corner == 1u), select(-1.0, 3.0, corner == 2u));
    let way = scene.forward.xyz + scene.right.xyz * at.x + scene.up.xyz * at.y;
    let far = length(g.eye.xyz);
    var p : Point;
    p.i = i;
    p.place = vec3f(dot(way, g.axisX.xyz) / dot(g.axisX.xyz, g.axisX.xyz), dot(way, g.axisY.xyz) / dot(g.axisY.xyz, g.axisY.xyz), dot(way, g.axisZ.xyz) / dot(g.axisZ.xyz, g.axisZ.xyz)) * length(g.axisX.xyz);
    p.at = vec4f(at, clamp(scene.view.z / (1.001 * sqrt(max(far * far - 1.0, 1e-12)) * length(g.axisX.xyz)), 0.0, 1.0), 1.0);
    return p;
}
@fragment fn above(p : Point) -> @location(0) vec4f {
    let way = normalize(p.place);
    let up = upward(way);
    let at = abovePlace(way, up.part);
    var a = Air(textureSampleLevel(airLight, evenly, at, 0.0).rgb, textureSampleLevel(airThrough, evenly, at, 0.0).rgb);
    if (sky.eye.w > 0.0) { a = airAbove(way, up.sine, i32(sky.eye.w)); }
    a.light *= openOver(globes[p.i], normalize(sky.eye.xyz), 0.0).sun; // the air about the eye has the light of the ground under it
    return seen(a, p);
}
