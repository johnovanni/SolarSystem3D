# Group C: asteroids, a comet, Mercury and Venus

**Status:** the owner chose C1 first on 2026-12-19. Its plan: `2026-12-19-missions-stage3c1-small-worlds.md`. C2 comes later.

Group C has eight missions. They fall into two parts.

## C1: asteroids and a comet, with their real shapes

| Mission | What it did | The path |
|---|---|---|
| **Rosetta and Philae** (Europe, 2004 to 2016) | First to orbit a comet, 67P, and first to land on one | NASA's archive of Rosetta has Philae's fall and its bounces, as rebuilt by the science team's own working group. JPL's Horizons does not |
| **Hayabusa2** (Japan, 2014, still flying) | Brought back pieces of the asteroid Ryugu | NASA's archive has Japan's final files, with the approach and the time at Ryugu |
| **OSIRIS-REx** (NASA, 2016, still flying) | Brought back pieces of the asteroid Bennu | NASA's archive has the navigation team's files from the months at Bennu; the gap in Horizons in 2018 is covered |
| **NEAR Shoemaker** (NASA, 1996 to 2001) | First to orbit an asteroid, Eros, and first to land on one | NASA's archive has the whole flight, with the landing |
| **Dawn** (NASA, 2007 to 2018) | Orbited both Vesta and Ceres | "Reconstructed" files for nearly all of it |

**New for the app:**
- **Real shapes.** The comet with its two lobes, Ryugu and Bennu like spinning tops, Eros like a shoe. The shapes come from the missions' own measurements. Gaspra, Ida and Arrokoth,
  now plain balls, get theirs too. So can Mars's moons Phobos and Deimos.
- **Landing on ground that is not round.** The app now works out heights and landing places on round worlds only.
- **Very slow, very close orbits.** Rosetta went round its comet at walking speed. The automatic speed must handle that.
- **Perhaps maps of Ceres and Vesta** from Dawn's pictures. To be looked at for the plan.

The shape of the comet takes 1.5 MB at a good size, and the paths are small. It should be about as much work as the outer five.

## C2: Mercury and Venus

| Mission | What it did | The path |
|---|---|---|
| **Mariner 2** (NASA, 1962) | First to reach another planet, Venus | Tracked near Venus; before that it is a calculation, so dashed |
| **MESSENGER** (NASA, 2004 to 2015) | First to orbit Mercury, for four years | NASA's archive has the navigation team's files to the end. About 3.8 MB |
| **BepiColombo** (Europe and Japan, 2018, still flying) | Reached Mercury on November 21, 2026; its two orbiters separated on December 9 | JPL has only one of the two. On December 15 it wrote that the Japanese one, Mio, will be added "if/when ESA trajectory data becomes available" |

Nothing new is needed in the app. It is the smaller part.

## My advice: C1 first

BepiColombo arrived a month ago. Its European orbiter is still moving to the orbit it will work from, until about April 2027, and Mio's path is not out yet. If the Mercury missions wait a little, both
orbiters can be shown. Nothing holds up the asteroids and the comet.

The other way round gives something sooner, with less that can go wrong, but BepiColombo would have to be done again.

## Not settled yet

- The terms of use of each shape file. NASA's archive is open; Japan's and Europe's files there must be read one by one.
- How well the paths fit the shapes near the ground. A few meters matter on a comet 4 km across.
- The files were listed, not opened.

## Sources

- NASA's archive of paths and shapes (NAIF): https://naif.jpl.nasa.gov/pub/naif/ (folders ROSETTA, pds/pds4/hyb2, pds/pds4/orex, pds/data/near-a-spice-6-v1.0, pds/data/dawn-m_a-spice-6-v1.0,
  pds/data/mess-e_v_h-spice-6-v1.0, BEPICOLOMBO), listed 2026-12-19. Philae: ROSETTA/kernels/spk/aareadme.txt
- JPL Horizons, object -121 (BepiColombo), revised December 15, 2026
- ESA on the arrival: https://www.esa.int/articles/about-us/directorates/science/bepicolombo/latest-updates-bepicolombo-s-arrival-at-mercury
- The separation: https://eos.org/research-and-developments/bepicolombo-arrives-at-mercury
