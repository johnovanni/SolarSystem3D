# Stage 1 of the graphics rebuild: results

Plan: [2026-12-25-graphics-rebuild.md](2026-12-25-graphics-rebuild.md). Branch `graphics-rebuild`, from main 423e86c (1.8.1). Measured on 2026-12-25 on the owner's laptop (Intel i7-1165G7, Iris Xe, 60 Hz screen).

## What there is

A new app, `src/SolarSystem3D.Desktop`, with the clock and calendar, the Sun, planets, dwarf planets, moons, asteroids and comets, their orbits and names; turning, sliding, zooming, clicking and
double-clicking. It draws through our own bridge to Dawn with a Dawn file built from Google's source. The old app is unchanged for its users; what both share has moved to `src/SolarSystem3D.Presentation`.

## The two apps side by side

Ten views, drawn by both at the same size (the old one with `--no-globes`). "Found" is how many of the bright dots of one picture have a bright dot in the other within 2 dots.

| View | Old found in new | New found in old |
|---|---|---|
| Overview, 2026-12-15 | 99.4 % | 100.0 % |
| Earth and the Moon | 96.8 % | 97.3 % |
| Jupiter | 98.9 % | 99.9 % |
| Saturn | 99.7 % | 99.6 % |
| Pluto | 99.9 % | 95.8 % |
| Halley's Comet, 1986-02-20 | 99.6 % | 99.9 % |
| 1000-06-01 | 100.0 % | 100.0 % |
| 3000-06-01 | 100.0 % | 100.0 % |
| 200,000 asteroids | 99.9 % | 100.0 % |
| "Body size" 1000 | 99.4 % | 100.0 % |

What still differs, as far as it was looked into:

- Lines have no gaps, so near Earth there is more line in the new picture.
- The old app draws Pluto's own orbit as a wedge that begins at Pluto; the new one draws it on both sides.
- Dots are round, not square. 200,000 of them look a little finer.
- Names keep out of each other's way in another manner, so Venus has its name in the overview.

The comparison found three mistakes of the new app, all mended: Pluto's orbit passed beside Pluto, Halley's Comet had no name when it was in the middle, and lines were hidden by dots behind them.

## Speed

At one month a second, 1918 x 910 dots, alone on the computer. The laptop's screen shows 60 pictures a second at most.

| View | Pictures a second | Goal |
|---|---|---|
| Nine of the ten views | 59.0 to 60.3 | 60 |
| 200,000 asteroids | 33.8 | 30 |

The first seconds after a start are slower (39 to 54), as .NET still makes its code faster. 200,000 asteroids first gave 21: every picture looked through all of them for the comets. The lists are
now kept, in Core, so the old app gains too.

## An hour of play

The overview at one month a second, while the test run and other work went on beside it. Private memory in MB:

| Minutes | 1 | 7 | 16 | 24 | 35 | 36 | 48 | 60 |
|---|---|---|---|---|---|---|---|---|
| Memory | 502 | 531 | 532 | 528 | 531 | 469 | 467 | 467 |

It does not grow, and neither do the handles or the threads. In the 36th minute it fell by 60 MB at once and stayed there; the reason is not known (nothing in Windows' own log). The pictures went on: 61.8 a
second at the end. This run is of the code before the fixes from the review.

## Tests

All 783 tests of the old app's windows and all 2,066 of the core pass after the move of the shared parts. So do all 192 of the new app, two of them only since the Mac's Dawn file is there. The card is opened and closed
200 times with our own Dawn without its memory growing.

## The review

One fresh reviewer read the whole branch. Nothing critical; three important findings, mended, and three of the five smaller ones too. Deferred:

- `DotPainter.CanMove` accepts orbits of less than two days round, which the card's program would get wrong. No asteroid or comet has one. To be mended before another app uses the library for satellites.
- While the window's edge is being dragged, the picture can stand still until the drag stops.

## Not checked

- **The new app on the Mac, by numbers.** The owner tried it on a MacBook Air M2 on 2026-12-26 and it works. Its speed, memory and accuracy there have not been measured. One finding: a MacBook has no Home key (SS-051, for later).
- **Sleep, a new driver, and pulling out a USB screen**, with a real computer. The tests take the card away in every way we could think of, but only by our own hand.
- **Fingers on a touch screen, and the pinch on a Mac's touch pad.**
- **Speed on the USB screens** (75 Hz).
- **Moving the window between screens of another scale.** Tested without a screen at 100, 125 and 200 %.
- The real 200,000 asteroids from JPL. Those in the test were made from the built-in 5,500 with other angles.
