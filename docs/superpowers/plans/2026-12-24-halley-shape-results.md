# Halley's shape: results

**Date:** 2026-12-24. **Where:** local branch `halley-shape`, not on GitHub, waiting for your try. Choice 4 of `2026-12-24-planet-rings.md`, built after you said "Start Halley's shape".

Halley's Comet is no longer a plain ball. It has the shape that Philip Stooke and Alain Abergel worked out from the pictures of Vega 1, Vega 2 and Giotto, and it tumbles as published. A note at the bottom of the view says how well both are known.

## Try it

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Explore:** type **Halley** under Find an object, and center on it. The note says that the shape is known to about 1 km, and that nobody knows which way it faces today.
2. Set the date to **March 14, 1986**, and turn it with the mouse. The note changes: which way it faced is known to about 10 degrees.
3. **Vega 1** or **Vega 2**, at **Halley's Comet**: the comet is a dot from the craft, 8,000 km away, as before. Double-click it to see its shape.
4. Choose the speed **1 day / s**: it is held still, and a note says why. At **6 hours / s** it tumbles, once around in about 11 seconds.

## How well it agrees

| Which way the big end pointed | Off by |
|---|---|
| Vega 2, March 9 (used to set it) | 0.3 degrees from NASA's table, 3.7 from Sagdeev et al. |
| Vega 1, March 6 (not used) | 1.3 degrees, with the ends the other way round, as later papers found |
| Giotto, March 14 (not used) | 1.8 degrees from one of its two possible answers |

The best test is Giotto's picture, as nothing was fitted to it:

| | Giotto's outline, measured in the paper of 1987 | The app's shape |
|---|---|---|
| End to end | about 15 km | 14.9 km |
| Top to bottom | 10.7 km | 10.4 km |
| The right end above the lowest place | 4 km | 4.0 km |

## Your find: the orbit had corners

You selected Halley and saw its orbit as a few straight lines near the Sun. The orbit was right, but its line was not. It went through places close together around the comet, which is now near its far end, and 115 days apart on the other side, where
the comet hurries round the Sun. It had been so since the app's first version, for every long narrow orbit.

| Sharpest corner | Before | Now |
|---|---|---|
| Halley's Comet, December 2026 | 68 degrees | 1 degree |
| The Great March Comet of 1843 | 173 degrees | 1 degree |
| Neptune's moon Nereid | 9 degrees | 1 degree |
| The thin lines of all periodic comets | 45 degrees | 7 degrees |

Halley's line now passes the Sun at 0.575 AU, as it should. Before it was 0.98. I also found that the line of a body with an orbit of thousands of years did not go exactly through the body. It does now. Listed as SS-049.

## Decisions I made

1. **The shape shows everywhere,** also in Explore, not only during the Vegas' missions. In Explore the note says that its direction is not known, except within a month of March 9, 1986.
2. **Its mean radius is now 4.6 km, not 5.5.** That is a ball of the same volume as the shape. JPL's 11 km across is another kind of average.
3. **Which way it rolls:** Stooke's text and the published figures seem to disagree. I followed the figures, and Giotto's picture agrees with them.
4. **At fast speeds it is held still,** as other small worlds are, and starts again without a jump.

## Tests and speed

All 2,816 tests passed with the shape and the new orbit lines. After that I made the code of the lines leaner, as it had cost time: near Saturn a picture took 4.8 ms instead of 3.8. The tests of the orbits and of Halley pass with the leaner code.
Voyager 2's mission, played with the old and the new version in turns, twice each, now takes the same time per picture: 2.98 and 2.97 ms. Both Vega missions were timed before the orbit lines were changed, and were within the limits you approved.

## What is not right, or not checked

- The shape was made with an older idea of the spin. Details that only Vega 1 saw may lie on the wrong side.
- The small creases in the form of a star at both ends come from the file's grid, not from the comet.
- Its haze and tail are not shown, nor shadows of one part on another. It is plain gray.
- After about a year its periods are not known well enough to say how it is turned. The app runs them on evenly.
- I read the abstracts, not the whole papers, of Belton (1990), Belton et al. (1991) and Samarasinha and A'Hearn (1991).

Four new entries, 166 to 169, are in `docs/research/scientific-inconsistencies.md`. Every source is in `SHAPES-CREDITS.md`.
