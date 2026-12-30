// A globe with a map, flattened at its poles. Everything is reckoned in its "round" axes: its own turning axes, in radii of its equator, with z divided by the polar ratio. There it is a ball of
// radius 1, straight lines are straight, and its edge as the eye sees it is a circle. The numbers are GlobeNumbers of GlobePainter.cs.
struct Globe {
    center : vec4f, // from the eye, km; w: 1 for the Sun, which glows
    axisX : vec4f,  // from the round axes to km; w: the polar ratio
    axisY : vec4f,  // w: the light of the night side, where white ground under a high Sun is 1
    axisZ : vec4f,  // w: how much of the air is seen, or for the Sun of its darker edge, 0 to 1
    eye : vec4f,    // in round axes; w: the pieces round the mesh
    sun : vec4f,    // the way to the Sun: as a unit vector in its own axes, z divided by the polar ratio; w: the pieces from the middle of the mesh to its edge
    color : vec4f,  // where there is no map; w: how much of the map is seen, 0 to 1
    line : vec4f,   // the color of the day/night line; w: its width in dots, or 0
    sunAt : vec4f,  // where the Sun is, in its own axes and true radii; w: how large it is
    shades : vec4f, // the first of its shades (shade.wgsl), how many, and where the numbers of the rings that shade it begin, or -1
};
@group(0) @binding(1) var<storage, read> globes : array<Globe>;
@group(0) @binding(2) var map : texture_2d<f32>;
@group(0) @binding(3) var smoothly : sampler;
// For each planet with rings: how far in the measured ones begin, how many km a step, how many steps; how many narrow rings; the planet's radius; how much of the rings is there. Then for each narrow
// ring eight numbers: its middle distance, eccentricity, least and greatest width, the way to where it is nearest, how much of the light it keeps. Then for each step how much is kept from there inward.
@group(0) @binding(12) var<storage, read> ringed : array<f32>;

struct Point {
    @builtin(position) at : vec4f,
    @location(0) place : vec3f, // in round axes
    @location(1) @interpolate(flat) i : u32,
};

fn square(n : vec3f) -> vec3f { return normalize(cross(select(vec3f(0.0, 0.0, 1.0), vec3f(1.0, 0.0, 0.0), abs(n.z) > 0.9), n)); }

// The part of the ball that can be seen, from the point under the eye out to the horizon.
@vertex fn vertex(@builtin(vertex_index) corner : u32, @builtin(instance_index) i : u32) -> Point {
    let g = globes[i];
    let round = u32(g.eye.w);
    var corners = array<vec2u, 6>(vec2u(0, 0), vec2u(1, 0), vec2u(1, 1), vec2u(0, 0), vec2u(1, 1), vec2u(0, 1));
    let cell = vec2u(corner / 6u / round, corner / 6u % round) + corners[corner % 6u];
    let far = length(g.eye.xyz);
    let n = g.eye.xyz / far;
    let a = square(n);
    let b = cross(n, a);
    let angle = acos(1.0 / far) * f32(cell.x) / g.sun.w;
    let turn = 2.0 * pi * f32(cell.y % round) / g.eye.w;
    var p : Point;
    p.i = i;
    p.place = normalize(n * cos(angle) + (a * cos(turn) + b * sin(turn)) * sin(angle)); // the card's sine and cosine are not exact: without this the ground is a hair too high or too low
    p.at = scene.viewProjection * vec4f(g.center.xyz + g.axisX.xyz * p.place.x + g.axisY.xyz * p.place.y + g.axisZ.xyz * p.place.z, 1.0);
    return p;
}

// How much of the Sun is seen from a place: past other bodies, and through the rings.
fn openOver(g : Globe, n : vec3f, dot_ : f32) -> Open { return sunFrom(vec3f(n.xy, n.z * g.axisX.w), g.sunAt, u32(g.shades.x), u32(g.shades.y), dot_); }

fn keptUpTo(at : u32, step : f32, last : f32) -> f32 {
    let s = clamp(step, 0.0, last);
    let k = min(floor(s), last - 1.0);
    return mix(ringed[at + u32(k)], ringed[at + u32(k) + 1u], s - k);
}
fn throughRings(g : Globe, n : vec3f, dx : vec3f, dy : vec3f) -> f32 { // dx, dy: how n moves from dot to dot
    if (g.shades.z < 0.0) { return 1.0; }
    let o = u32(g.shades.z);
    let polar = g.axisX.w;
    let sun = normalize(g.sunAt.xyz);
    let long = -n.z * polar / sun.z; // to the plane of the rings
    if (long <= 0.0) { return 1.0; }
    let radius = ringed[o + 4u];
    let place = (n.xy + sun.xy * long) * radius;
    let km = max(length(place), 1.0);
    let outward = place / km;
    // Outward, the mean is taken over what the dot covers there and over what the width of the Sun does.
    let x = dot(dx.xy - sun.xy * (dx.z * polar / sun.z), outward) * radius;
    let y = dot(dy.xy - sun.xy * (dy.z * polar / sun.z), outward) * radius;
    let level = max(length(sun.xy), 1e-9);
    let toward = dot(sun.xy, outward) / level;
    let soft = 2.0 * g.sunAt.w / length(g.sunAt.xyz) * long * radius * length(vec2f(toward / sun.z, sqrt(max(1.0 - toward * toward, 0.0))));
    let covers = max(length(vec3f(x, y, soft)), 1e-3);
    var kept = 0.0;
    let narrow = u32(ringed[o + 3u]);
    for (var k = 0u; k < narrow; k++) {
        let r = o + 6u + 8u * k;
        let e = ringed[r + 1u];
        let middle = ringed[r] * (1.0 - e * e) / (1.0 + e * dot(outward, vec2f(ringed[r + 4u], ringed[r + 5u])));
        let width = mix(ringed[r + 2u], ringed[r + 3u], select(0.5, clamp((middle / ringed[r] - 1.0 + e) / (2.0 * e), 0.0, 1.0), e > 0.0));
        let part = max(min(km + covers * 0.5, middle + width * 0.5) - max(km - covers * 0.5, middle - width * 0.5), 0.0) / covers;
        kept = 1.0 - (1.0 - kept) * (1.0 - part * ringed[r + 6u]);
    }
    let last = ringed[o + 2u] - 1.0;
    if (last > 0.0) {
        let at = o + 6u + 8u * narrow;
        let step = ringed[o + 1u];
        let wide = max(covers / step, 0.05); // the sums are exact to a few ten thousandths of a step
        let middle = (km - ringed[o]) / step;
        kept = 1.0 - (1.0 - kept) * (1.0 - clamp((keptUpTo(at, middle + wide * 0.5, last) - keptUpTo(at, middle - wide * 0.5, last)) / wide, 0.0, 1.0));
    }
    return 1.0 - kept * ringed[o + 5u];
}

struct Ground { light : vec3f, high : f32, line : f32 }; // the color of the ground, the sine of the Sun's height, and how much of the dot the day/night line covers

fn ground(g : Globe, place : vec3f) -> Ground {
    let n = normalize(place);
    let polar = g.axisX.w;
    let u = angleOf(n.y, n.x) / (2.0 * pi) + 0.5;
    let v = 0.5 - angleOf(n.z * polar, length(n.xy)) / pi;
    let other = fract(u + 0.5); // where the edges of the map meet, u jumps and this does not
    let dx = vec2f(select(dpdx(other), dpdx(u), abs(dpdx(u)) < abs(dpdx(other))), dpdx(v));
    let dy = vec2f(select(dpdy(other), dpdy(u), abs(dpdy(u)) < abs(dpdy(other))), dpdy(v));
    var made : Ground;
    made.light = mix(toLight(g.color.rgb), textureSampleGrad(map, smoothly, vec2f(u, v), dx, dy).rgb, g.color.w);
    let toSun = dot(n, g.sun.xyz);
    made.high = toSun / length(vec3f(n.xy, n.z / polar));
    let dots = abs(toSun) / max(length(vec2f(dpdx(toSun), dpdy(toSun))), 1e-12);
    made.line = clamp(g.line.w * 0.5 + 0.5 - dots, 0.0, min(g.line.w, 1.0));
    return made;
}

@fragment fn fragment(p : Point) -> @location(0) vec4f {
    let g = globes[p.i];
    let on = ground(g, p.place);
    let n = normalize(p.place);
    let dx = dpdx(p.place);
    let dy = dpdy(p.place);
    var open = openOver(g, n, 0.5 * (length(dx) + length(dy)));
    open.sun *= throughRings(g, n, dx, dy);
    let mu = clamp(dot(n, normalize(g.eye.xyz - n)), 0.0, 1.0);
    let lit = select(lightWith(open, max(on.high, 0.0), on.high, g.axisY.w), vec3f(mix(1.0, 0.3 + 0.93 * mu - 0.23 * mu * mu, g.axisZ.w)), g.center.w > 0.5); // the Sun: LimbDarkening.Relative
    return vec4f(mix(toValue(on.light * lit), g.line.rgb, on.line), 1.0);
}
