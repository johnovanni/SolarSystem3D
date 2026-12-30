# Stage 2 of the graphics rebuild, the worlds: results

Plan: [2026-12-26-graphics-rebuild-stage2.md](2026-12-26-graphics-rebuild-stage2.md). Branch `graphics-rebuild`. Measured on 2026-12-26 on the owner's laptop (Intel i7-1165G7, Iris Xe, 60 Hz screen).

## What there is now

In the new app the planets and large moons are globes with their maps, turned as on the date, with the day/night line and the names of places. Venus and Titan show their clouds, or their radar map with
the names. Earth has its air. The Sun has its picture of the day. A small panel in the upper right corner has "Feature names", "Earth's air" and "Body size", and says what the map in the middle is and
whose it is. The old app is unchanged for its users.

## The gate

| Asked for | Result |
|---|---|
| Places within 0.5 dot of `GlobeGeometry` | Yes, also near the ground, across the map's seam and at the poles (`GlobeTests`) |
| The same view from both apps for every mapped body, looked at side by side | Done for all 17, for Venus and Titan with and without names, and for the Sun on 2014-10-24 (SDO) and 2003-10-29 (SOHO). Same places, same day/night line, same spots |
| Quick air within 2 of 255 of the 300-step one, except on edge dots | Yes, in 11 views from 1.05 to 60 radii (`AirTests`). A reckoning by the book, outside the shader, agrees within 2.5 |

What differs from 1.8.1 on purpose: the day side is brightest under the Sun and nowhere burnt out (Venus and Uranus were), the day/night line has no gaps, and the note about black parts of a map shows
always, not only during a mission. Rings are not there yet (stage 3).

## Speed

At one month a second, 1917 x 940 dots, alone on the computer.

| View | Pictures a second | Goal |
|---|---|---|
| Overview, Jupiter, Venus with names, the Sun, Mars with names | 59.1 to 60.2 | 60 |
| Earth from 6, 2 and 1.05 radii, with air | 58.8 to 59.6 | 60 |
| The Moon with 40 names whirling round once in a second | 57.1 to 60.1 | 60 |
| 200,000 asteroids | 42.9 | 30 |

## Memory

After all 17 globes were visited: 1.2 GB of private memory, 1.3 GB after four rounds, and it goes up and down rather than on. .NET holds 90 MB of it. At most eight large maps are on the card (43 MB each); the rest
is what the graphics driver keeps for itself. Usual use, with a few globes, stays well below.

## Tests and review

3,135 tests passed (both apps, core and drawing) before the fixes from the review; after them all 166 of the new app and its 3 speed tests, which are the only ones the fixes touch. One fresh reviewer read
the whole stage. Mended, each with a test that failed first:

- With "Body size" the planet in the middle could vanish: the camera stopped at its mean radius, inside its equator.
- With Earth drawn a hundred times as large, the Moon's places had their names on Earth. 1.8.1 does that too.
- Names and clicks at the edge of Jupiter and Saturn went by the mean radius.
- The panel could not be scrolled in a small window, and the credit was cut off.
- A snapshot of the Sun after a benchmark came without its picture.

Deferred: if a graphics card fails halfway through being opened, what was made for it so far is not given back. And the two of stage 1.

## Not checked

- **The Mac.** The copy is packed, but nothing of stage 2 has run there yet: look, speed, memory and accuracy.
- **Speed on the USB screens**, and with a warm laptop over a long time.
- **Hours of use** with maps coming and going. The tour above took a minute.
- **A map that is lost to a sleeping computer or a new driver**, for real. The tests take the card away by their own hand.
- **Fingers on a touch screen**, also on the new panel.
- The real 200,000 asteroids from JPL. Those here are the owner's 22,000 with other angles.

## The owner's try on Windows, 2026-12-26

Sleep (at Mercury), touch screens and the USB screens (Mercury and Earth) work. Three remarks:

- **Comet lines with corners near the Sun:** mended, also for the old app, which shares the code. A line leaves its orbit by at most 0.03 degrees seen from the Sun; before, by up to 1.4. A test failed first.
- **Black and gray shapes on Ganymede, blurred ones on Io:** they are in the USGS maps. The notes now name the gray areas and the straight edges.
- **The Sun does not grow beyond x10:** on purpose, as in 1.8.1. The panel now says so.

Tests afterwards: 3,154 of 3,155 passed. The one that failed asks that a picture at Saturn is prepared in less than 8 ms: it took 8.0. By turns, old and new code take the same time (7.4 to 12 ms, a build without optimizing), so it was at
its limit before.
