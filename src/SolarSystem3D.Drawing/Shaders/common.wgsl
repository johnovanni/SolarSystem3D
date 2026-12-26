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
