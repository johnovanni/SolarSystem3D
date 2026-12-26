// The rings of a planet, reckoned dot by dot in their own plane: where the way through a dot meets it, how many km of ring that dot covers outward, and what is there. The light is that of RingLight,
// and the values on the screen are those of RingTone. All lengths are the true km of the planet, however large it is drawn. The numbers are those of RingPainter.cs.
struct Narrow { way : vec4f, what : vec4f }; // its middle distance, eccentricity, least and greatest width; cosine and sine of where it is nearest to the planet, thickness, how much light it sends back
struct Rings {
    center : vec4f, // from the eye, km as drawn; w: how much larger than it is the planet is drawn
    axisX : vec4f,  // w: how far out the flat piece goes that the rings are painted on
    axisY : vec4f,  // w: how much of the rings is there, 0 to 1
    axisZ : vec4f,  // the pole; w: the planet's radius at its poles in parts of that at its equator
    eye : vec4f,    // from the planet, in the axes of the rings; w: the planet's radius at its equator
    sun : vec4f,    // the way to the Sun, there; w: how far in the piece goes
    color : vec4f,  // w: 0 as bright as they are, 1 thin and dark, 2 dust
    counts : vec4f, // bands, narrow rings, arcs; w: how wide a line is at least, in dots
    more : vec4f,   // the greatest thickness, how far out the arcs are, whether there is a profile, how much farther away the rings are for what is behind them
    bands : array<vec4f, 6>, // from, to, thickness, how much light it sends back
    narrow : array<Narrow, 12>,
    arcs : array<vec4f, 8>,  // the middle and half the length, in radians
};
@group(0) @binding(1) var<storage, read> rings : array<Rings>;
@group(0) @binding(2) var<storage, read> profile : array<f32>; // from where, how many km a step, how many; then how thick the ring is at each step
@group(0) @binding(3) var<storage, read> table : array<vec2f>; // for each height of the eye: what is hidden, and light sent back, summed up from the first step to each
@group(0) @binding(4) var<storage, read_write> made : array<vec2f>;

const exposure = 2.7;
const heights = 64u;
const perLog = 6.8401440; // 63 / -ln(1e-4): the heights of the eye are even in their logarithm

fn grows(x : f32) -> f32 { return select(1.0 - exp(-x), x * (1.0 - x / 2.0 + x * x / 6.0), abs(x) < 0.01); } // 1 - exp(-x), exact also for a small one
fn hiddenBy(tau : f32, sinView : f32) -> f32 { return select(grows(tau / max(sinView, 1e-6)), 0.0, tau <= 0.0); }
fn bright(tau : f32, sinSun : f32, sinView : f32, lit : bool) -> f32 { // RingLight.Bright
    if (tau <= 0.0 || sinSun < 1e-6) { return 0.0; }
    let v = max(sinView, 1e-6);
    if (lit) { return sinSun / (sinSun + v) * grows(tau / sinSun + tau / v); }
    let more = tau * (sinSun - v) / (sinSun * v);
    if (abs(more) < 1e-4) { return tau / v * exp(-tau / sinSun); }
    return select(sinSun / (v - sinSun) * exp(-tau / v) * grows(-more), sinSun / (sinSun - v) * exp(-tau / sinSun) * grows(more), more > 0.0);
}

fn thickness(km : f32) -> f32 {
    let at = (km - profile[0]) / profile[1];
    let last = profile[2] - 1.0;
    if (at < 0.0 || at > last) { return 0.0; }
    let k = min(floor(at), last - 1.0);
    return mix(profile[3 + u32(k)], profile[4 + u32(k)], at - k);
}
fn sendsBack(i : u32, km : f32) -> f32 {
    for (var k = 0u; k < u32(rings[i].counts.x); k++) { let b = rings[i].bands[k]; if (km >= b.x && km < b.y) { return b.w; } }
    return 0.0;
}
fn at(i : u32, km : f32, sinSun : f32, sinView : f32, lit : bool) -> vec2f {
    let tau = thickness(km);
    return vec2f(hiddenBy(tau, sinView), sendsBack(i, km) * bright(tau, sinSun, sinView, lit));
}

// The table, for all heights of the eye. The card does many pieces of it at the same time: each sums up from its own first step on, and after the rows are the sums of all pieces before each.
// It is made for the planet with the number of the last group in y.
const pieces = 64u;
fn stepsAPiece() -> u32 { return (u32(profile[2]) + pieces - 1u) / pieces; }
@compute @workgroup_size(64) fn sumUp(@builtin(local_invocation_id) lane : vec3u, @builtin(workgroup_id) group : vec3u, @builtin(num_workgroups) groups : vec3u) {
    const parts = 4u;
    let i = groups.y - 1u;
    if (group.y != i) { return; }
    let sun = rings[i].sun.z;
    let lit = (sun >= 0.0) == (rings[i].eye.z >= 0.0);
    let sinView = exp((f32(lane.x) - f32(heights - 1u)) / perLog);
    let count = u32(profile[2]);
    var sum = vec2f(0.0);
    for (var k = group.x * stepsAPiece(); k < min((group.x + 1u) * stepsAPiece(), count); k++) {
        if (k > 0u) {
            var step = vec2f(0.0);
            for (var p = 0u; p < parts; p++) { step += at(i, profile[0] + profile[1] * (f32(k - 1u) + (f32(p) + 0.5) / f32(parts)), abs(sun), sinView, lit); }
            sum += step / f32(parts);
        }
        made[lane.x * count + k] = sum;
    }
}
@compute @workgroup_size(64) fn addPieces(@builtin(local_invocation_id) lane : vec3u) {
    let count = u32(profile[2]);
    var sum = vec2f(0.0);
    for (var k = 0u; k < pieces; k++) {
        made[heights * count + lane.x * pieces + k] = sum;
        let last = min((k + 1u) * stepsAPiece(), count) - 1u;
        if (k * stepsAPiece() < count) { sum += made[lane.x * count + last]; }
    }
}
fn upTo(row : u32, k : u32) -> vec2f { return table[row * u32(profile[2]) + k] + table[heights * u32(profile[2]) + row * pieces + k / stepsAPiece()]; }
fn summed(row : u32, step : f32) -> vec2f {
    let last = profile[2] - 1.0;
    let s = clamp(step, 0.0, last);
    let k = min(floor(s), last - 1.0);
    return mix(upTo(row, u32(k)), upTo(row, u32(k) + 1u), s - k);
}
// The mean over what a dot covers.
fn wide(i : u32, km : f32, covers : f32, sinView : f32) -> vec2f {
    if (covers < 8.0 * profile[1]) {
        const parts = 16;
        let sun = rings[i].sun.z;
        let lit = (sun >= 0.0) == (rings[i].eye.z >= 0.0);
        let needed = clamp(i32(ceil(covers / profile[1] * 2.0)) + 1, 1, parts);
        var sum = vec2f(0.0);
        for (var p = 0; p < needed; p++) { sum += at(i, km + covers * ((f32(p) + 0.5) / f32(needed) - 0.5), abs(sun), sinView, lit); }
        return sum / f32(needed);
    }
    let height = clamp(f32(heights - 1u) + log(max(sinView, 1e-5)) * perLog, 0.0, f32(heights - 1u));
    let low = min(u32(height), heights - 2u);
    let from_ = (km - covers * 0.5 - profile[0]) / profile[1];
    let to = (km + covers * 0.5 - profile[0]) / profile[1];
    return mix(summed(low, to) - summed(low, from_), summed(low + 1u, to) - summed(low + 1u, from_), height - f32(low)) * profile[1] / covers;
}

fn againstSun(degrees : f32) -> f32 { // RingLight.AgainstSun
    var phase = array<f32, 7>(90.0, 120.0, 150.0, 172.0, 174.0, 177.5, 178.5);
    var times = array<f32, 7>(1.0, 2.0, 9.0, 43.0, 83.0, 520.0, 2200.0);
    if (degrees <= phase[0]) { return 1.0; }
    for (var k = 1; k < 7; k++) { if (degrees <= phase[k]) { return times[k - 1] * pow(times[k] / times[k - 1], (degrees - phase[k - 1]) / (phase[k] - phase[k - 1])); } }
    return times[6];
}
fn balls(angle : f32) -> f32 { return max(0.0, (sin(angle) + (pi - angle) * cos(angle)) / pi); }
fn onScreen(light : f32) -> f32 { return select(pow(light, 1.0 / 2.2), 0.0, light <= 0.0); }
fn level(tau : f32, greatest : f32) -> f32 { return select(0.35 * pow(tau / greatest, 0.25), 0.0, tau <= 0.0); }

struct Point { @builtin(position) at : vec4f, @location(0) @interpolate(flat) i : u32 };

// A flat ring that the rings lie in, with some dots to spare at its edges.
fn piece(corner : u32, i : u32) -> vec4f {
    const round = 96u;
    let g = &rings[i]; // not a copy: that would be 600 bytes
    let cell = vec2u(corner / 6u, corner % 6u);
    let outside = cell.y == 1u || cell.y == 2u || cell.y == 4u;
    let turn = 2.0 * pi * f32((cell.x + select(0u, 1u, cell.y == 2u || cell.y == 4u || cell.y == 5u)) % round) / f32(round);
    let km = select(g.sun.w, g.axisX.w / cos(pi / f32(round)), outside) * g.center.w;
    let at = scene.viewProjection * vec4f(g.center.xyz + (g.axisX.xyz * cos(turn) + g.axisY.xyz * sin(turn)) * km, 1.0);
    return vec4f(at.xy, 0.0, at.w); // how near it is, is reckoned for each dot: so the rings are there also nearer to the eye than the nearest distance of the picture
}
@vertex fn vertex(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point { return Point(piece(corner, i), i); }

fn inRings(i : u32, v : vec3f) -> vec3f { return vec3f(dot(v, rings[i].axisX.xyz), dot(v, rings[i].axisY.xyz), dot(v, rings[i].axisZ.xyz)); }
fn part(km : f32, covers : f32, from_ : f32, to : f32) -> f32 { return max(min(km + covers * 0.5, to) - max(km - covers * 0.5, from_), 0.0) / covers; }

struct Seen { @location(0) color : vec4f, @builtin(frag_depth) near : f32 }; // the light and how much is hidden
fn seen(p : Point) -> Seen {
    let g = &rings[p.i];
    let look = g.color.w;
    let way = inRings(p.i, scene.forward.xyz + scene.right.xyz * (p.at.x / scene.view.x * 2.0 - 1.0) + scene.up.xyz * (1.0 - p.at.y / scene.view.y * 2.0));
    let far = -g.eye.z / way.z;
    if (!(far > 0.0)) { return Seen(vec4f(0.0), 0.0); }
    let place = g.eye.xy + way.xy * far;
    let km = max(length(place), 1.0);
    let outward = place / km;
    // How the place moves from dot to dot, to the right and up.
    let r = inRings(p.i, scene.right.xyz) * (2.0 / scene.view.x);
    let u = inRings(p.i, scene.up.xyz) * (2.0 / scene.view.y);
    let dx = (r.xy - way.xy * (r.z / way.z)) * far;
    let dy = (u.xy - way.xy * (u.z / way.z)) * far;
    let covers = max(length(vec2f(dot(dx, outward), dot(dy, outward))), 1e-3);
    let n = normalize(way);
    let sinView = abs(n.z);
    let sinSun = abs(g.sun.z);
    let lit = (g.sun.z >= 0.0) == (g.eye.z >= 0.0);
    let phase = angleOf(length(cross(n, g.sun.xyz)), -dot(n, g.sun.xyz));

    // The planet's shadow. With its axis stretched the planet is a ball: a place is dark if the way to the Sun passes the middle nearer than its radius.
    let s = normalize(vec3f(g.sun.xy, g.sun.z / g.axisZ.w) + vec3f(0.0, 0.0, 1e-20));
    let along = dot(place, s.xy);
    var open = 1.0;
    if (along < 0.0) {
        let off = vec3f(place, 0.0) - s * along;
        let missed = length(off);
        let aside = off.xy / missed;
        open = clamp(0.5 + (missed - g.eye.w) / max(length(vec2f(dot(dx, aside), dot(dy, aside))), 1e-3), 0.0, 1.0);
    }

    var light = 0.0; // as bright as they are: light, which becomes a value at the end
    var value = 0.0;
    var hides = 0.0;
    if (g.more.z > 0.0) {
        let w = wide(p.i, km, covers, sinView);
        hides = w.x;
        light = w.y;
    } else {
        for (var k = 0u; k < u32(g.counts.x); k++) {
            let b = g.bands[k];
            let c = part(km, covers, b.x, b.y);
            hides += c * hiddenBy(b.z, sinView);
            if (look == 0.0) { light += c * b.w * bright(b.z, sinSun, sinView, lit); } else { value += c * level(b.z, g.more.x); }
        }
    }
    let toSun = 1.0 + 0.5 * log(againstSun(degrees(phase))) / log(10.0);
    value *= toSun * open;
    for (var k = 0u; k < u32(g.counts.y); k++) {
        let ring = g.narrow[k];
        let e = ring.way.y;
        let middle = ring.way.x * (1.0 - e * e) / (1.0 + e * dot(outward, ring.what.xy));
        let width = mix(ring.way.z, ring.way.w, select(0.5, clamp((middle / ring.way.x - 1.0 + e) / (2.0 * e), 0.0, 1.0), e > 0.0));
        let tau = ring.what.z;
        if (look == 0.0) {
            let c = part(km, covers, middle - width * 0.5, middle + width * 0.5);
            light += c * ring.what.w * bright(tau, sinSun, sinView, lit);
            hides = 1.0 - (1.0 - hides) * (1.0 - c * hiddenBy(tau, sinView));
            continue;
        }
        let half_ = max(width, covers * g.counts.w) * 0.5;
        let c = part(km, covers, middle - half_, middle + half_) * open; // in the shadow there is nothing to see of it
        var own = level(tau, g.more.x) * toSun;
        if (look == 1.0) {
            let front = bright(tau, sinSun, sinView, true);
            own = onScreen(exposure * ring.what.w * select(select(0.25, clamp(bright(tau, sinSun, sinView, lit) / max(front, 1e-12), 0.25, 1.0), front > 0.0), 1.0, lit));
        }
        value = mix(value, own, c);
        hides = mix(hides, 1.0, c);
    }
    if (g.counts.z > 0.0) {
        let half_ = covers * g.counts.w * 1.25; // 2.5 lines wide
        let across = part(km, covers, g.more.y - half_, g.more.y + half_) * open;
        let side = vec2f(-outward.y, outward.x);
        let kmAlong = max(length(vec2f(dot(dx, side), dot(dy, side))), 1e-3);
        let angle = angleOf(place.y, place.x);
        for (var k = 0u; k < u32(g.counts.z); k++) {
            let a = g.arcs[k];
            let off = angle - a.x;
            let c = across * clamp(0.5 + (a.y - abs(off - round(off / (2.0 * pi)) * 2.0 * pi)) * km / kmAlong, 0.0, 1.0);
            value = mix(value, 0.6 * toSun, c);
            hides = mix(hides, 1.0, c);
        }
    }
    if (look == 0.0) { value = onScreen(exposure * light * open * max(0.1, balls(phase))); }
    return Seen(vec4f(g.color.rgb * min(value, 1.0), min(hides, 1.0)) * g.axisY.w, min(scene.view.z / (far * g.center.w), 1.0));
}
@fragment fn fragment(p : Point) -> Seen {
    let s = seen(p);
    if (s.color.a <= 0.0 && s.color.r <= 0.0) { discard; }
    return s;
}
// Where the ring hides more than half it hides the lines and dots behind it. This paints nothing, it only says how near the ring is.
@fragment fn covered(p : Point) -> Seen {
    let s = seen(p);
    if (s.color.a < 0.5) { discard; }
    return Seen(vec4f(0.0), s.near / (1.0 + rings[p.i].more.w));
}
