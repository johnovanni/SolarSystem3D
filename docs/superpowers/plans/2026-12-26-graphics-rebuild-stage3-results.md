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

## Speed

At one month a second, 1915 x 940 dots, alone on the computer. The goal is 60. Jupiter and Saturn were measured by turns with the copy of stage 2, which draws no rings.

| View | Pictures a second | Stage 2, without rings |
|---|---|---|
| Halley's Comet with its haze, 40 km | 58 | - |
| Vesta with its map and names, 1,300 km | 58 | - |
| Jupiter, 700,000 km | 57 (48 to 57 in five runs) | 60 |
| Saturn, 700,000 km | 39 to 42 | 42 |

Saturn does not reach the goal, but its rings cost only about 3 pictures a second of that: stage 2 had the same trouble. The likely cause is the paths of its many moons, which are made anew for each picture; that was
not measured by itself. The rings took up to 73 ms a picture on the card at first and now take about 7. In a larger window (2373 x 1140) Saturn is at about 35.

New tests hold the time on the card (`CardSpeedTests`): at most 12 ms for rings, 20 for dust.

## Memory

All 15 small worlds with a shape, thirty times round with the Sun from other sides: no growth after the fifth round (`CardMemoryTests`). This is the drawing alone, not the whole app.

## Tests and review

All 3,237 tests ran: 3,236 passed. The one that failed expected an empty panel at Phobos, which now tells of its shape; the test was out of date. After the fixes from the review all 375 tests of the new app
passed. A second memory test came after that, and passes. `Run-Tests.ps1 -NewAppOnly` is new: it runs only the new app's tests, in 4 minutes.

One fresh reviewer read the whole stage and found nothing serious, and seven small things. Mended, the first two with a test that failed first:

- Going to a small world in the first second after the start stopped the picture until its shape was ready. It is a ball until then.
- The note about Halley's haze went away when the comet itself was out of the picture, and did not say whose dust it is.
- Tests for a lost graphics card with rings and shapes, and for straight edges in the haze in both directions.

Left as it is:

- Neptune's arcs jump about 56 degrees from picture to picture at a month a second, as in 1.8.1.
- Ceres gets a 16 MB store for shadows that it does not need.

For stage 5: the mission texts at Comet 67P and Philae say that no shadows and no haze are drawn. They must depend on the app.

## Not checked

- **The Mac.** The copy is packed, but nothing of stage 3 has run there yet: look, speed, memory and accuracy.
- **The strength of Halley's haze** against Giotto's pictures. It is chosen.
- **The new graphics card** with rings and shapes was tried by taking the card away in a test, not with a real driver change or sleep.
- **Touch and the USB screens** with the new things.
- Which worlds were compared by eye with 1.8.1: Saturn, Uranus, Vesta and Eros. Halley and Phobos were looked at in the new app only. Jupiter's and Neptune's rings and the other small worlds only by the tests.

## The owner's try on Windows, 2026-12-26

The rings and Halley's Comet look good. One remark:

- **Uranus has two moons named Puck** (SS-054): JPL's table has it twice, from two reckonings, and the app made a moon of each, also in 1.8.1. The newer one counts now. It is within 0.7 degrees of JPL Horizons from
  2014 to 2037; the other was up to 2.7 off. No other moon was there twice. The tests failed first.
- Found on the way, and mended when the owner asked for it:
  - **Helene, Polydeuces and Hyperion** were up to 167 degrees from JPL Horizons in other years (SS-056). The tool that fits the moons had left the turning of their orbits out of the speed. Beside about 800 places
    from Horizons, 1990 to 2050 or 2060, they are now at most 17, 32 and 15 degrees off, which is their own swing. On 2026-12-26 Polydeuces is further off than before (24 degrees, was 10), Helene and Hyperion are nearer.
  - **Megaclite and Philophrosyne** are spelled right (SS-057). JPL's table has them wrong.
  - **24 inner moons** have their sizes, instead of 5 km for each (SS-055): 18 measured in pictures and 6 reckoned from the brightness, which the panel marks "(estimate)". `tools/mend_satellites.py` names the sources.
    For S/2009 S 2 no size was found; 0.2 km is taken from its neighbor S/2009 S 1.
- **Jupiter's rings are fainter** (the owner, 2026-12-26: "too bright", all else good on both computers). In truth they are about a hundred thousand times fainter than Saturn's and could not be seen
  at all beside the planet, so any strength is a choice. The brightest ring has now 25% of the light of a full ring (before 35%), and the two wide outer ones are much nearer to a veil. Neptune's are
  as they were. The same in the old app, which paints them by the same rule (`RingSystem.Shine`).
