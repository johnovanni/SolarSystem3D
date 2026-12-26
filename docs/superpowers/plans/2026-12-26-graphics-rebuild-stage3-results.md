# Stage 3 of the graphics rebuild, rings and small worlds: results

Plan: [2026-12-26-graphics-rebuild-stage3.md](2026-12-26-graphics-rebuild-stage3.md). Branch `graphics-rebuild`. Measured on 2026-12-26 on the owner's laptop (Intel i7-1165G7, Iris Xe, 60 Hz screen).

## What there is now

In the new app Jupiter, Saturn, Uranus and Neptune have their rings, with the notes of 1.8.1. The card reckons them dot by dot, with the same numbers as before, so they are sharp from any distance. The
fourteen small worlds with a measured shape, Phobos and Deimos among them, are drawn with it. New since 1.8.1: one part of such a world throws its shadow on another, and Halley's Comet has a haze of dust
within 3 AU of the Sun. Vesta and Ceres have their maps and the names of places. A world that turns too fast to show holds still and then catches up, as before. The panels say what each app draws: the text
"There are no shadows of one part on another" stays in the old one and is gone in the new one. The old app is unchanged for its users.

## The gate

| Asked for | Result |
|---|---|
| Edges of the rings within 0.5 dot | Yes, for all four planets, from outside, from near the plane and from between the rings (`RingTests`) |
| Brightness within 2 of 255 of `RingLight` | Yes, on both sides, for wide and narrow rings (`RingTests`) |
| Shadows on the small worlds as Core's shapes say | Yes: every place that was asked about, in 7 views of Halley, 67P, Eros and Phobos, was lit or dark as it should be. Places within 0.6% of a radius of a shadow's edge were not asked (`ShapeTests`) |
| Edges of the shapes within 0.5 dot, in the open as bright as a globe | Yes (`ShapeTests`) |

What differs from 1.8.1 on purpose: a dot that covers several fine rings has the mean of their light, as in a camera, and not of their values on the screen, so the finest lines are a little brighter.

What was chosen and is no measured number: how bright Halley's haze is, and that it fades to nothing at 3 AU. The app says so when the haze shows. The tail is not drawn. Comet 67P has no haze.
The rings throw no shadow on their planet, as in 1.8.1.
