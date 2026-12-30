// How much of the Sun is seen from a place, where other bodies stand before it. All lengths are radii of the equator of the body that the shadows fall on, in its own axes, from its middle.
// SunCover of Core reckons the same. The numbers are those of Shading.cs.
struct Shade {
    at : vec4f,   // where the other body is; w: its radius
    pole : vec4f, // the way to its pole; w: how much longer its axis has to be for it to be a ball, 0 for one that is
    rest : vec4f, // the light that still comes where all of the Sun is covered, or 0. With no Sun left nothing else is seen by it, so it is one color all over
};
@group(0) @binding(11) var<storage, read> shades : array<Shade>;

struct Open {
    sun : f32,    // how much of the Sun is seen, 0 to 1
    rest : vec3f, // the light in the full shadow,
    full : f32,   // and how much of the full shadow is there
};

fn asBall(s : Shade, v : vec3f) -> vec3f { return v + s.pole.xyz * (dot(v, s.pole.xyz) * s.pole.w); }

// sun: where the Sun is; w: its radius. dot_: how far it is from the middle of one dot to the next. As the mean over the Sun softens the edge of a shadow, so does the mean over a dot, and the two are one
// larger Sun together: else the shadow of a small moon, narrower than a dot, would come and go as it moves.
fn sunFrom(place : vec3f, sun : vec4f, first : u32, count : u32, dot_ : f32) -> Open {
    var open = Open(1.0, vec3f(0.0), 0.0);
    for (var k = first; k < first + count; k++) {
        let s = shades[k];
        let toBody = asBall(s, s.at.xyz - place);
        let toSun = asBall(s, sun.xyz - place);
        let farBody = length(toBody);
        let farSun = length(toSun);
        let beside = length(cross(toBody, toSun)); // by way of the cross product the angle is exact also when it is small
        let ahead = dot(toBody, toSun);
        if (ahead <= 0.0 || beside > 1.6 * (s.at.w * farSun + sun.w * farBody + dot_ * farSun)) { continue; } // far aside: for most places that is all there is to do
        let sunSize = length(vec2f(sun.w / farSun, 0.5 * dot_ / farBody));
        let b = angleOf(s.at.w, sqrt(max(farBody * farBody - s.at.w * s.at.w, 1e-12))) / sunSize; // the size of the body, and how far apart the two are, in radii of the Sun
        let d = angleOf(beside, ahead) / sunSize;
        if (d >= 1.0 + b) { continue; }
        var seen = 0.0;
        if (d <= abs(b - 1.0)) { seen = select(1.0 - b * b, 0.0, b >= 1.0); }
        else {
            let four = sqrt(max((1.0 + b - d) * (d + 1.0 - b) * (d + b - 1.0) * (d + 1.0 + b), 0.0));
            seen = clamp(1.0 - (angleOf(four, d * d + 1.0 - b * b) + b * b * angleOf(four, d * d + b * b - 1.0) - 0.5 * four) / pi, 0.0, 1.0);
        }
        open.sun *= seen;
        if (s.rest.x > 0.0) { open.rest = s.rest.xyz; open.full = max(open.full, clamp(1.0 - seen / 0.015, 0.0, 1.0)); }
    }
    return open;
}

// The light on the ground. day: that of the Sun with nothing before it, by its height; high: the sine of that; night: the light where there is no Sun.
fn lightWith(open : Open, day : f32, high : f32, night_ : f32) -> vec3f {
    return mix(vec3f(night_ + (1.0 - night_) * day * open.sun), open.rest, open.full * smoothstep(0.0, 0.3, high));
}
