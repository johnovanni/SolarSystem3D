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

# The second part: buttons, planets before the Sun, a telescope

## What is new
- **The panels of the Earth and the Moon** name the next and the previous eclipse of the Sun and of the Moon, with "Show it". While one goes on there is a third row, "Now", and "Next" is the one after.
- **The panel of each planet** names when each planet nearer to the Sun passes in front of it, seen from there.
- **"Show it"** for an eclipse: an hour before its middle, 10 minutes a second, before the side where the shadow falls. For a planet before the Sun: from just above the sunny side of the planet, through the telescope, from just before the planet touches the Sun, and so fast that it takes about 40 seconds. "Back to the view before" ends it.
- **Telescope,** a slider under Scene: up to 2,500 times. The line at the bottom says how strong it is.
- **The Sun's photograph** has no planet in it any more while Mercury or Venus crosses (SS-086).

## Checked against
| What | Result |
|---|---|
| NASA's lists of eclipses, 1950 to 2050: 223 of the Sun, 145 of the Moon | all found, none too many, all of the right kind |
| Their times | up to the end of 2049: the Sun's within 3 seconds, the Moon's within 7. In 2050: within 30 seconds |
| JPL Horizons: the Earth from Jupiter on January 10, 2026, and from Mars on May 11, 1984 | within 2 minutes |
| JPL Horizons, minute by minute: Venus from the Earth (June 6, 2012) and from Mars (August 19, 2030), Mars from Neptune (March 29, 2028): when and how near to the Sun's middle | within a minute for Venus, 2 minutes for Mars; how near: the same |

## Choices made while building
1. The panels of the Earth and the Moon both name the eclipses of both.
2. Before 1950 and after 2049 the panel says "about" and gives only the date, as the places of the planets are not exact then. For Jupiter and the planets beyond it, only the month.
3. The app looks from 1800 to 2150. If there is none it says "none until 2150".
4. "Show it" sets Body size to 1 and switches the moons on. Both come back when you leave the view, unless you changed Body size meanwhile.
5. While a planet is watched before the Sun, no lines, asteroids and comets are drawn: they would look like something on the Sun.
6. The wheel then makes the telescope stronger instead of going nearer, and the view goes from the Sun to the planet.
7. The planet is drawn where it was when its light left it, as one would really see it. Elsewhere the app shows everything at one moment.
8. A crossing that only touches the Sun's edge counts too.
9. The telescope goes back to 1 when another body is centered.
10. The Moon's eclipses in the faint outer shadow alone are left out, as agreed.

## Tests
The full run: 4,050 of 4,050 passed, with the limits of speed and memory. Three tests more, against JPL's crossings, were added afterwards and passed by themselves.

## After the owner's try
SS-089, a black bite out of the Sun on May 17, 2008 (Mars seen from Saturn): SOHO's photograph of 06:43 UTC that day has nothing in the top fifth of the Sun's face. Such a part is now plain Sun, the photograph fades into it, and the Sun's information says that a part is missing. Only dark areas larger than 1% of the face count, so that no sunspot is taken away. The full run after it: 4,061 of 4,061 passed.

Not checked: the new parts on a Mac.
