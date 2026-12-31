# Eclipse shadows, first part: results

December 30, 2026. Branch `eclipse-shadows`. Built from the [design](../specs/2026-12-30-eclipse-shadows-design.html); the owner said yes to all six picks. This is the first part. The buttons for eclipses and crossings and the telescope come after the owner has tried it.

## What the app now draws
- **On every globe:** the shadows of its moons, or of its planet and the other moons, dark in the middle and soft at the edge as far as the size of the Sun makes them so. Balls too small for a map have them as well.
- **The Moon in the Earth's shadow:** red, and brighter than it is. A note on the screen says so while its middle is in the full shadow.
- **The Earth's air** is dark in the Moon's shadow too.
- **Rings on their planet:** Saturn's and Uranus's, each part letting through as much light as was measured.
- **Phobos and Deimos** (and other small worlds with a shape) turn dark as a whole.
- **A body near the eye** is no longer cut away when another is in the middle (SS-087).
- **Io and Europa** are where JPL has them (SS-085), as their shadows would come many minutes off otherwise.

## Found on the way: flashing dots at the rim of the Earth's air (SS-088)
A strict test failed only now and then. The cause was older than the shadows and is in 2.0.0 as well: on this laptop (Intel Iris Xe, Direct3D 11) up to one picture in fifteen had a small patch of dots, 32 at most in one place, with the wrong brightness at the rim of the Earth's air. The sums were right when they were looked at one by one, so the fault seems to lie in how the graphics driver translates that shader; this is not proven. Written a little differently, the shader gave 6,600 pictures without one wrong dot, alone and with the computer busy. `SteadyTests` now draws the same picture again and again and looks for it. Not known: whether other graphics cards or the Mac ever had it.

## Checked against
| What | Result |
|---|---|
| NASA's eclipses of the Sun: time and place of the greatest | within 0.4 s and 0.1 degrees |
| NASA's eclipses of the Moon: time; how long | within 2.1 s; 0.1 minute |
| Hubble's pictures of January 24, 2015: three shadows on Jupiter at 6:28, two at 7:10 | the same |
| Io's shadow on Jupiter, May 31 to June 1, 2016: an amateur's picture of 01:07:48 UT on ALPO-Japan's page for June 1 (Kevin Quin, https://alpo-j.sakura.ne.jp/kk16/j160601z.htm) | in both the shadow is 14% of Jupiter's width from the edge |
| The same crossing, reckoned from JPL Horizons' places alone | the middle of the shadow is on Jupiter from 22:37 to 00:51 there; the app: 22:36 to 00:49 |
| Io's shadow on April 7, 2016, seen from the Earth: a published table, 02:32 to 04:47 UT (http://bobmoler.blog/2016/04/06/, from Project Pluto) | 02:32 to 04:46 |
| Io and Europa, JPL Horizons 1950 to 2050 | 0.03 and 0.12 degrees at worst |
| Each dot on the card against the same sum in double precision | worst 0.8 to 3.5 of 255 |
| Pictures without a shadow | as before, dot for dot |

## Choices made while building
1. The Sun counts as evenly bright. In truth its edge is darker, which changes the soft part a little and not its size.
2. The Earth counts as 1% larger for its shadow on the Moon, for its air.
3. The night side keeps the faint light that the app always gives it, also in a full shadow.
4. At most eight bodies shade a globe at once; the most ever found was seven, on Saturn.
5. A body that never covers a hundredth of the Sun throws no shadow.
6. Shadows have their true size whatever Body size is set to.
7. Moons that are switched off throw no shadows.
8. The dust rings of Jupiter and Neptune throw none, and neither do planets on other planets.
9. Phobos and Deimos have one light for the whole body; the soft edge does not pass over them.

## Left out, as agreed
Shadows of Saturn's moons on its rings.

## Tests
The full run on the final code: 3,984 of 3,985 passed. The one that failed is a speed limit: preparing a picture at Saturn took 10.9 ms, over its limit of 8, right after 27 minutes of heavy work. Alone afterwards, by turns with the code from before the shadows, it took 5.2 to 7.0 ms and the old code 5.3 to 5.5. So the shadows cost Saturn a little, and it is within the limit.

A globe that fills the picture, with eight shadows and rings, takes the card at most 6.6 ms, against a limit of 12.
