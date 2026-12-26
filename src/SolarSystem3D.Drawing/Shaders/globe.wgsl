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
};
@group(0) @binding(1) var<storage, read> globes : array<Globe>;
@group(0) @binding(2) var map : texture_2d<f32>;
@group(0) @binding(3) var smoothly : sampler;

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
    let mu = clamp(dot(n, normalize(g.eye.xyz - n)), 0.0, 1.0);
    let lit = select(g.axisY.w + (1.0 - g.axisY.w) * max(on.high, 0.0), mix(1.0, 0.3 + 0.93 * mu - 0.23 * mu * mu, g.axisZ.w), g.center.w > 0.5); // the Sun: LimbDarkening.Relative
    return vec4f(mix(toValue(on.light * lit), g.line.rgb, on.line), 1.0);
}
