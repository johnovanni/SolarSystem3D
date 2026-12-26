// All lengths are km. Everything is drawn relative to the eye, so that numbers stay small and exact near it. The numbers are SceneNumbers of Frame.cs.
struct Scene {
    viewProjection : mat4x4f,
    right : vec4f, up : vec4f, forward : vec4f, // the way through a dot = forward + x right + y up, x and y from -1 to 1
    view : vec4f,                    // width and height in dots, the nearest distance that is drawn, dots in a radian
    eyeHigh : vec4f, eyeLow : vec4f, // the eye from the body in the middle, in two parts
};
@group(0) @binding(0) var<uniform> scene : Scene;
const pi = 3.14159265358979;
const nowhere = vec4f(2.0, 2.0, 2.0, 1.0);

// Colors come as the values of the screen. Light is reckoned with what they are in truth, and then turned back.
fn toLight(value : vec3f) -> vec3f { return select(pow((value + 0.055) / 1.055, vec3f(2.4)), value / 12.92, value <= vec3f(0.04045)); }
fn toValue(light : vec3f) -> vec3f {
    let l = clamp(light, vec3f(0.0), vec3f(1.0));
    return select(1.055 * pow(l, vec3f(1.0 / 2.4)) - 0.055, 12.92 * l, l <= vec3f(0.0031308));
}

// The angle of a place from the x axis, to 7 digits. The card's own atan2 may be off by as much as it likes; on one of Intel it was half a dot near the ground.
// The formula is that of the Cephes library (atanf): below tan(pi/8) as it is, above it by way of pi/4.
fn angleOf(y : f32, x : f32) -> f32 {
    let a = abs(x);
    let b = abs(y);
    let low = min(a, b);
    let high = max(max(a, b), 1e-30);
    let over = low > 0.41421356 * high;
    let t = select(low / high, (low - high) / (low + high), over);
    let z = t * t;
    let part = select(0.0, 0.78539816, over) + (((8.05374449538e-2 * z - 1.38776856032e-1) * z + 1.99777106478e-1) * z - 3.33329491539e-1) * z * t + t;
    let first = select(part, 1.57079633 - part, b > a);
    let half_ = select(first, pi - first, x < 0.0);
    return select(half_, -half_, y < 0.0);
}

fn grain(at : vec4f) -> vec3f { return vec3f((fract(52.9829189 * fract(dot(at.xy, vec2f(0.06711056, 0.00583715)))) - 0.5) / 255.0); } // of less than one step, against bands
