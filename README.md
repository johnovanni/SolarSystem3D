# Qapow Solar System 3D

An interactive 3D map of the solar system for Windows and the Mac, written in C# with [Avalonia](https://avaloniaui.net) and drawn by the graphics card through [Dawn](docs/dawn.md).
You can set the calendar and clock to any moment from 1000 AD to 3000 AD and see where everything is:
the Sun, all eight planets, the dwarf planets, all 461 known planetary moons, thousands of asteroids
(up to 200,000 if you download them), and every comet in JPL's Small-Body Database.

## Features

- **Settable calendar and clock**, in UTC or local time. Step buttons (±1 hour, day, month, year),
  forward and reverse play, and speeds from real time to 10 years per second.
- **A 3D view you can explore.** Left-drag rotates, right-drag pans and the mouse wheel zooms.
  Click an object to select it. Double-click to center on it: the camera then follows that object while time runs.
- **Spacecraft missions.** Pick one of sixty on the Missions tab: seventeen to the Moon (Apollo 8, 10, 11, 12, 13, 14, 15, 16 and 17, GRAIL's twins Ebb and Flow, China's Chang'e 3, Chang'e 4, the first to land on the far side, and Chang'e 5 and 6, which brought back samples, Artemis I, India's Chandrayaan-3 with its lander Vikram, and Artemis II), ten to the outer planets (Pioneer 10 and 11, Voyager 1 and 2, Galileo, Cassini–Huygens, New Horizons,
  Juno, and JUICE and Europa Clipper, which are still on their way), eleven to asteroids and comets (Giotto, NEAR Shoemaker, Rosetta with Philae, Dawn, Japan's Hayabusa2 with MASCOT, OSIRIS-REx, DART with LICIACube, Hera, Lucy and Psyche), twelve to Mercury and Venus (Mariner 2, the Soviet landers Venera 7, 9, 10, 13 and 14, Vega 1 and 2, which flew on to Halley's Comet, Magellan, MESSENGER,
  Japan's Akatsuki, and BepiColombo with Europe's MPO and Japan's Mio), and eleven to Mars (Mariner 4, the first to take pictures there, the orbiters and landers of Viking 1 and 2, Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance, and China's Tianwen-1 with its Zhurong rover). Ride along with the spacecraft or see its whole path,
  step through its launch, flybys and later events, and read what happened at each in a message on the screen. The automatic speed slows
  down for the events. The path is solid where it was fitted to radio tracking and dashed where it was not, and the panel says which.
  Watch a Mars landing from the side; the marker then stays at the landing place as Mars turns. Near a moon with a map, a button shows it close by. Leaving the mission brings back the date, speed, selection and view from before.
  Cassini–Huygens has two craft, and two buttons switch between them: fly with Cassini past Venus, Earth and Jupiter to Saturn, ride with the
  Huygens probe from its separation down to the ground of Titan, then follow Cassini through 13 years of orbits around Saturn to its end in 2017.
  An event belongs to one craft, and choosing it, or the clock reaching it, follows that craft. Around Saturn the line shows the orbit Cassini is on
  and the one before; Whole path shows all 294.
  Galileo and its probe work the same way: fly with Galileo past Venus, Earth twice and the asteroids Gaspra and Ida to its eight years around Jupiter, or ride the
  probe into Jupiter's clouds, where it sends data for an hour. The Pioneers were first at Jupiter and Saturn, New Horizons flies past Pluto and little Arrokoth, and
  Juno still circles over Jupiter's poles: for today's date you see where JPL's forecast has it.
  At the asteroids and the comet you see their measured shapes. Come down on Eros with NEAR, bounce over comet 67P with Philae, touch Ryugu and Bennu, and bring the samples home to Earth.
  These small worlds turn in hours while the craft stays for months, so at high speed they would only flicker. There the app shows a time lapse: the world holds still or turns slowly, the date
  goes on, and a note on the screen says so.
  Mariner 4 took the first close pictures of Mars in 1965. The two Vikings circled Mars from 1976, and each let a lander go: follow the orbiter, or ride the lander down to the ground.
  Mariner 2 was the first craft to reach another planet. Five Veneras landed on Venus: ride along through its thick air to the ground, and see the first orbits around Venus, of Venera 9 and 10. Vega 1 and 2 each left a lander and a balloon there: drift with the balloon a third of the way around the planet, and then fly past Halley's Comet. Magellan mapped Venus by radar through its clouds (turn on Feature names to see its map) and braked in the planet's air;
  MESSENGER circled Mercury for four years and fell onto it; Akatsuki missed its orbit at Venus in 2010 and made it five years later; BepiColombo passed Mercury six times before its two
  orbiters parted there in December 2026. Thousands of short orbits rest on screen with a note instead of flickering, and when there are too many to draw, every n-th is drawn and the note says so.
  The missions to the Moon are drawn as seen from Earth, and from the Moon near it, so a trip out and back is one loop and not a smear along Earth's path round the Sun; the Moon is shown during
  them, also with moons switched off. GRAIL's twins flew a year one behind the other, about 50 km above the Moon and later lower; Vikram landed near its south pole; Artemis II took four people around its far side. On the Apollo missions the command module,
  the lunar module and its ascent stage are each a craft of their own, docked or apart: the landers come down on the places where LRO has seen them, and the ascent stages lift off from there.
- **Real shapes.** Fourteen small worlds have the shape that spacecraft measured: Eros, Mathilde, Gaspra, Ida, Lutetia, Steins, Ryugu, Bennu, Vesta, Arrokoth, comet 67P, Halley's Comet, and
  Mars's moons Phobos and Deimos. Find one by its name and center on it to see it turn. Vesta and Ceres also have a map from Dawn's pictures, with the names of their places.
- **Orbits for every kind of body**, each switchable on or off: planets, dwarf planets, moons
  (shown when you zoom in), comets near perihelion or all periodic comets, the brightest N asteroids,
  and the selected object (highlighted).
- **Names for planets, dwarf planets, moons, asteroids and comets**, each switchable, with overlap avoidance.
- **True-scale bodies.** Spheres are drawn at real size and get bigger as you zoom in.
  A slider can exaggerate their size.
- **Eclipses.** Moons and planets throw their shadows on each other, with the soft edge that the size of the Sun gives them, and rings on their planet. In the Earth's shadow the Moon turns red; it is drawn brighter there than it is, and a note on the screen says so.
- **When the next one is.** The panels of the Earth and the Moon name the next and the previous eclipse, checked against NASA's lists for 1950 to 2050. The panel of each planet names when the planets nearer to the Sun pass in front of it, seen from there. "Show it" sets the clock and the view.
- **A telescope.** A slider enlarges the view up to 2,500 times while you stay where you are.
- **The stars behind it all.** Switched on, 2,849 stars down to magnitude 5.5, the Milky Way and the line of the ecliptic show where in the sky a planet stands; the figures and names of the constellations and the names of bright stars have switches of their own. A click on a star says what it is, and the panel of each body says in which constellation it stands as seen from Earth. The stars are drawn brighter beside the planets than an eye would see them.
- **The rings of all four outer planets.** Saturn's come from Cassini's measurements, look different from their lit and unlit sides, and lie in the planet's shadow behind it. Uranus's, Jupiter's and Neptune's are drawn easier to see than they are, and a note on the screen says so.
- **Information panel** for the selected object: distances from the Sun and Earth, light time,
  heliocentric coordinates, radius, orbital elements, period and data source.
- **Search** across all objects by name or ID.
- **Live catalog updates.** One click downloads current asteroid and comet orbits from NASA/JPL
  (20,000 to 200,000 asteroids). The program also works offline with the built-in snapshot.

## Get it

[The latest release](https://github.com/johnovanni/SolarSystem3D/releases/latest) has an installer and a zip for Windows, and a zip for the Mac.

- **Windows** 10 (version 1809) or 11, 64-bit, with a graphics card for Direct3D 11.1 or newer. The installer tries whether the computer can draw the app before it changes anything.
- **A Mac** with an Apple chip (M1 or newer) and macOS 26 or newer.

Version 1, for Windows only, ended with [1.8.1](https://github.com/johnovanni/SolarSystem3D/releases/tag/v1.8.1).

## Build and run

You need the .NET 10 SDK or later, on Windows or on a Mac with an Apple chip.

The shared astronomy code comes from [AstroCore](https://github.com/johnovanni/AstroCore), a git submodule
in `external/AstroCore`, so clone with `--recursive`:

```bash
git clone --recursive https://github.com/johnovanni/SolarSystem3D.git
```

If you already cloned without it, fetch the submodule with:

```bash
git submodule update --init
```

Then build and run:

```bash
dotnet run --project src/SolarSystem3D.Desktop -c Release
```

Or open `SolarSystem3D.sln` in Visual Studio 2026 and run `SolarSystem3D.Desktop`. The program it makes is called `SolarSystem3D.App`.

`--check report.txt picture.png` says whether a computer can draw the app, and how fast. The exit code is 0 if it can, 1 if it cannot, and 2 if there was no answer.

How the Mac's application is packed is said in [`tools/pack-mac.py`](tools/pack-mac.py), and how it is signed in [`docs/apple-signing.md`](docs/apple-signing.md).

### Pictures from the command line

The app can draw one view into a file and quit:

```bash
SolarSystem3D.App.exe --snapshot Saturn 2026-12-15T18:30:00Z saturn.png --distance 3.5e6 --size 1700x900
```

`--distance` is in km, `--field-of-view` in degrees, and `--catalog` names a folder with other catalogs (`asteroids.tsv`, `comets.tsv`). A mistake is written beside the picture, and the exit code is then 1.
`--mission`, `--craft` and `--whole-path` show a mission, `--names` the names, and `--about` the About window.

### Running the tests

The core tests compare positions with JPL Horizons. The others play the missions, use the window without showing it, and draw pictures with the graphics card and measure them. Run all with PowerShell 7:

```bash
pwsh tools/Run-Tests.ps1
```

This builds once, runs the core tests, and then those of the missions, the window and the drawing side by side: one process uses one core for them, so they are shared out among several.
Tests with a limit in milliseconds or in memory come last, one part after another. On a computer with 4 cores that does nothing else the whole run takes about 22 minutes. The script prints a line for each part and the total, and ends with
exit code 1 if a test fails or a part runs no test. The results are in `artifacts/tests`. New tests are found by themselves; if the script says that some have no time yet, run it
once with `-SaveTimes`, which measures the times, writes them to `tools/test-times.csv` and so shares the work out better the next time.

`PlayThroughTests.PlayedToItsEnd1` to `4` play every mission from launch to end. With the environment variable `SOLARSYSTEM3D_PLAY_OUT`, which names a folder for its tables, it also times every picture; run it alone then, on a quiet computer.

While working, `-Set Quick` leaves out the tests that go through all missions and those with limits in milliseconds. A full run is still needed before each merge and release.
`-Set Core` runs only the core tests and those of the panels' texts, which need no window and no graphics card. GitHub does that on Windows and on a Mac for each pull request and each change to `main` (`.github/workflows/tests.yml`).

A few core tests also have a limit in milliseconds. The script runs those last, by themselves; a new one belongs in the list `$timed` in the script.
`DownloadTests` needs an internet connection and is left out too: `dotnet test tests/SolarSystem3D.Tests --filter Category=Network`.

> If the solution sits in a very deep folder, `Directory.Build.props` puts `bin`/`obj` under
> `%TEMP%\SolarSystem3D.build` instead, to stay under Windows' 260-character path limit.

## How positions are computed

| Objects | Model | Accuracy vs. JPL Horizons (2026‑11‑10) |
|---|---|---|
| Planets, Pluto and the Moon, 1950–2050 | JPL Horizons positions, stored as short polynomial pieces (AstroCore.Ephemeris) | within 10 km, checked on 33 dates per body |
| The same, other years | Approximate formulas: JPL "Keplerian elements for approximate positions" (Standish), and ELP‑2000/82 principal terms (Meeus, ch. 47) for the Moon | see below |
| Planetary moons | JPL mean elements in Laplace or equatorial frames with node and apsis precession; phase and rate **calibrated against JPL Horizons** (2000–2026) | Galileans 0.06°–0.8°, Titan 0.5°, Titania 0.04°, Triton 0.007° |
| The 393 outer moons, which the Sun pulls hard | An ellipse whose axis and node turn evenly, all of it **fitted to JPL Horizons**, 1950–2050 | over those years half of them are within 4.4° on the average, all within 17°; at single moments a few on long orbits are off by up to 98° |
| Styx, Nix, Kerberos and Hydra | The same, about the common center of Pluto and Charon | within 1° |
| 19 moons of Jupiter, Saturn, Uranus and Neptune, during the Voyager flybys | JPL Horizons positions, stored as short polynomial pieces; eased into the row above over a day on either side | within 1 km on the dates checked |
| Voyager 1 and 2, 1977–2050 | NASA/JPL path files, stored as short polynomial pieces | the copy is within 1 km near planets and 10 km in cruise on the dates checked, except in October 1989: two of the files disagree by 280 km where they meet, and the correction for that fades out over 30 days. How good the path itself is depends on the part: see below |
| Cassini, 1997–2017, and Huygens, 2004–2005, with its landing place on Titan | NASA's Navigation and Ancillary Information Facility, JPL Horizons, and the Huygens team's reconstruction of the descent in NASA's Planetary Data System | the copy is within 1 km near planets and moons, 10 km in cruise and 0.1 km within 1,500 km of Titan's ground; where two files meet, the join moves the path by at most 32 km, faded out over minutes to days. The marker is within 1 km of the published landing place. How good the path itself is: see below |
| Pioneer 10 and 11, 1972–2050; Galileo, 1989–2003, and its probe, 1995; New Horizons, 2006–2050; Juno, 2011–2028; and the moons and the asteroids (Gaspra, Ida, Arrokoth) they passed | NASA/JPL path files, JPL Horizons, and the probe's own data in NASA's Planetary Data System | the copy is within 1 km near planets, moons and asteroids and 10 km in cruise on the dates checked where no join moves it. Joins move Juno by at most 40 km, New Horizons 324 km and Galileo 659 km, faded out over days. The Pioneers' old files jump by up to 459,000 km. How good the path itself is: see below |
| NEAR Shoemaker, 1996–2001; Rosetta, 2004–2016, and Philae; Dawn, 2007–2043; Hayabusa2, 2014–2027, and MASCOT; OSIRIS-REx, 2016–2030, and its capsule; and the worlds they visited | NASA/JPL path files, JPL Horizons, the archives of ESA and JAXA and the laser measurements of Hayabusa2 | the copy is within 10 m of its source within 100 km of a small world (2 m for Philae and MASCOT), on the dates checked where no join moves it. A craft at rest is within 5 m of the drawn ground. How good the path itself is: see below |
| Shapes of eighteen small worlds | The missions' own shape models, made simpler | within 0.2 km for Vesta and a few meters for the smallest; Halley's Comet is known to about 1 km; Psyche is known from radar and telescopes only; how well half-seen worlds (Mathilde, Arrokoth, Steins, Lutetia, Dimorphos, Donaldjohanson) are known is in [`SHAPES-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Shapes/SHAPES-CREDITS.md) |
| GRAIL, 2011–2012; Artemis I, 2022; Chandrayaan-3, 2023, and its propulsion module; Artemis II, 2026 | JPL Horizons: the navigation of NASA (JSC and JPL) and of ISRO with JPL | the copy is within 1 km on the dates checked, where no join moves it. Where two of the teams' solutions meet more than 1 km apart, the hour before is dashed and eased onto the next (at most 818 km, far out on Artemis II's way to the Moon); where they meet more than 200 km apart in a low orbit, the solution before had drifted and is partly left out (Chandrayaan-3's module, three holes). Vikram's marker is on its landing place. How good the path itself is: see below |
| Apollo 8 and 10 to 17, 1968–1972: the command modules, landers and ascent stages | Worked out from the tables of places and speeds in NASA's mission reports (`tools/missions/build_apollo_paths.py`); two days of Apollo 15 from NAIF's tracked file | the copy passes within 1 km of every row used; between rows the path may be off by up to about 200 km around the Moon and 800 km on the way (the approved limits). Apollo 15's tracked days are within 1 km of NAIF's file; each lander is on LRO's place of it |
| Mariner 2, 1962; Magellan, 1989–1994; MESSENGER, 2004–2015; Akatsuki, 2010–2025; BepiColombo, 2018–2027, and Mio | NASA/JPL path files, JPL Horizons, the navigation teams' files of Magellan at NAIF, and ESA's archive for Mio | the copy is within 1 km near the planets and 10 km in cruise on the dates checked, where no join moves it. Joins move Magellan by at most 45 km, Akatsuki 118 km and BepiColombo 58 km, faded over hours to days. How good the path itself is: see below |
| Eight Mars missions, 1996–2021, and their landing places | NASA/JPL path files, JPL Horizons, NASA's Planetary Data System, positions that Tianwen-1 radioed home, and China's published flight data | the copy is within 1 km near planets and 10 km in cruise on the dates checked; each marker is within 1 km of the published landing place. How good the path itself is: see below |
| Mariner 4, 1964–1967 | Worked out from the states and orbits printed in JPL Technical Report 32-881 (`tools/missions/build_early_paths.py`) | on October 1, 1965, 11 weeks after Mars, 0.03% from JPL's own distance from Earth and 0.07% from its distance from the Sun, which were not used |
| Viking 1 and 2, 1975–1982: the orbiters and the landers | The orbits: JPL's fit to the tracking, at NAIF. The way there and the way down: worked out from JPL Publication 78-38 | the orbits are within 0.1 km of the file on the dates checked, where no join moves them. Joins move them by at most 45 km (Viking 1) and 148 km (Viking 2), faded over hours. The landers' places are within 0.1 km of NAIF's. The way to Mars may be off by some ten thousand km |
| Venera 7, 9, 10, 13 and 14, 1970–1982: the landers, and the orbiters of Venera 9 and 10 | Worked out for this app from published times, places and orbits (NASA's history of 2018; NASA TM-75120) | the way to Venus may be off by up to 300,000 km: on three craft with known paths the same method was off by 22,000 to 283,000 km, and that is no proven limit. The speed and angle at the top of the air agree with the published ones within 0.2 km/s and 1 degree, but for Venera 7's angle (50 degrees against 60 to 70). The landing places are known to about 150 km |
| Vega 1 and 2, 1984–1987: the craft, a lander and a balloon each | Past Venus JPL's orbits (TDA Progress Report 42-93); the balloons as radio telescopes tracked them (NASA Planetary Data System); at Halley's Comet JPL's file of 1994 (NAIF); the rest worked out for this app | past Venus about 4 and 6 km. On the way there up to 300,000 km off, as the Veneras. From Venus on, the distance from the Sun was compared with two Russian files that were not used: Vega 2 is within 19,000 km, Vega 1 within 215,000 km before the comet and 4,000 after it. The comet is passed at 8,886 and 8,065 km (NASA: 8,889 and 8,030) |
| Rings of Jupiter, Saturn, Uranus and Neptune | Tables of NASA's Ring-Moon Systems Node, two star measurements by Cassini, and later papers | places as in the sources; what is chosen for the eye is listed in [`RINGS-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Rings/RINGS-CREDITS.md) |
| Helene, Polydeuces and Hyperion, moons of Saturn | JPL mean elements, fitted to Horizons over 60 to 70 years. Their slow swings about the mean place are left out | at most 17°, 32° and 15° off between 1990 and 2050 (Polydeuces) or 2060 |
| Irregular (outer) moons | JPL mean elements, phase anchored to Horizons at 2026‑11‑10 | a few degrees near now; drifts years away |
| Dwarf planets, asteroids | JPL SBDB osculating elements, two-body propagation | Ceres 0.014°, Eris 0.01° |
| Comets | JPL SBDB elements (elliptic, parabolic and hyperbolic) | Encke 0.6° (planetary perturbations) |

During 1949 and 2050 the planets glide from one model to the other, so nothing jumps. The approximate formulas leave out most of the
planets' pull on each other. Compared with JPL Horizons every 100 days or so from 1950 to 2050, they are off by this much, and
further off again outside 1800–2050:

| Planet | Typically | At worst |
|---|---|---|
| Mercury | 1,500 km | 6,400 km |
| Venus | 5,700 km | 14,600 km |
| Earth | 5,500 km | 16,500 km |
| The Moon, from Earth | 33 km | 150 km |
| Mars | 26,000 km | 95,000 km |
| Jupiter | 666,000 km | 1,861,000 km |
| Saturn | 2,661,000 km | 3,963,000 km |
| Uranus | 956,000 km | 1,663,000 km |
| Neptune | 828,000 km | 1,606,000 km |
| Pluto | 837,000 km | 1,394,000 km |

NASA's Voyager paths come in several files, and the app labels every part. **Tracked** parts were fitted to radio tracking: the flybys, and
after the last of them the years up to 1992. (The files for the two Jupiter flybys do not say how they were made. Their author describes such fits, but does not name these files, so "Tracked" is
inferred there. They do hold two small course corrections, on the dates in NASA's bulletins, that the design path lacks.) **Approximate** parts are JPL's design path, mostly
the cruise between the planets: where they meet tracked parts they were mostly within 15,000 km of them, at worst 65,000 km, and in between their error
is not known. After 1992 the path is **Predicted** from the last tracking in the file. Details are in the missions'
[`CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/CREDITS.md).

NASA's Mars landers are **Tracked** from start to ground, the descent being worked out from the craft's own sensors. Pathfinder's first two months, 49 seconds
before its descent and the last two minutes are **Calculated**, because no tracked path was found. Tianwen-1 is **Tracked by volunteers, unofficial** to
November 5, 2020, then Predicted and Calculated; its orbits are not drawn, and its descent has the shape of China's published flight data. The last part of each
descent is lifted by up to 5 km, because the app's Mars is smooth. Details are in
[`MARS-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/MARS-CREDITS.md).

Cassini and Huygens are **Tracked** all the way. For the 3.3 years before Saturn, JPL Horizons has only a forecast, off by up to 6,200 km, so the app
uses NASA's reconstruction from the archive instead. Huygens' coast to Titan is fitted to Cassini's radio tracking and to pictures of the probe; its
entry and descent are the Huygens team's 2007 reconstruction, whose own notes say its heights do not quite match the probe's radar. The landing place,
10.573° S, 167.665° E on today's map of Titan (2011), is known to about 10 km. Cassini's path ends at its last signal, 10:32 UTC on September 15, 2017.
Details are in [`CASSINI-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/CASSINI-CREDITS.md).

**The Pioneers** are dashed almost all the way: NASA's old files are of unknown origin, and the label is "Approximate (old NASA files)". From 1990 on the path is Predicted. Only
Pioneer 11's pass of Saturn (August 20 to September 5, 1979) is **Tracked**. **Galileo** is Tracked to September 13, 2003; its last eight days are a forecast. **Its probe** is
Tracked to its last data: in the fall, the height is from its own sensors, and the place is worked out from its tracked entry and the wind measured there. **New Horizons** is Tracked to
July 20, 2026, and **Juno** to November 30, 2026. After that both are Predicted: New Horizons by JPL's forecast, Juno by a forecast of November 23, 2026 and then JPL's plan, to
September 2, 2028. Details are in [`PIONEER-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/PIONEER-CREDITS.md),
[`GALILEO-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/GALILEO-CREDITS.md),
[`NEWHORIZONS-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/NEWHORIZONS-CREDITS.md) and
[`JUNO-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/JUNO-CREDITS.md).

**At the asteroids and the comet** the paths are Tracked, except where the line is dashed. **NEAR** is Tracked from start to landing. **Rosetta** is Tracked past Earth in 2005, past Mars in 2007 and from January 2014 on, so all the time at the comet. The rest of its cruise
is dashed: ESA's mission file does not say how it was made, and for the sleep of 2011 to 2014 it is a forecast. Philae's fall is Calculated; its bounces are the science team's reconstruction. **Hayabusa2**'s time at Ryugu is pieced together from five kinds of files, with dashed lines over
the holes; after the copper shot of April 2019 the way back is only a guess. **OSIRIS-REx** is Tracked to October 16, 2023, just after it dropped its capsule. From then on it changes between
Tracked and Predicted, as far as each of NASA's files was fitted to tracking; after October 19, 2026 it is Predicted. The fall of the capsule is NASA's simulation and lands
3.5 minutes later than the real one. **Dawn** is Tracked, every orbit, to its last signal on October 31, 2018. It is still in orbit around Ceres; the app says so and draws no orbit after December 2018, except
JPL's last forecast for October 2043. Details are in [`NEAR-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/NEAR-CREDITS.md), [`ROSETTA-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/ROSETTA-CREDITS.md),
[`HAYABUSA2-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/HAYABUSA2-CREDITS.md), [`OSIRISREX-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/OSIRISREX-CREDITS.md) and
[`DAWN-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/DAWN-CREDITS.md).

**Giotto** is Tracked for twelve days around Halley's Comet, from the positions that ESA's controllers worked out, and for six days around Comet Grigg-Skjellerup in 1992. The months and years between are Calculated from what was
published about its burns and its pass of Earth in 1990. Details are in [`GIOTTO-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/GIOTTO-CREDITS.md).

**The craft on their way.** **Europa Clipper**, **JUICE**, **Lucy**, **Psyche** and **Hera** are where JPL Horizons has them: Tracked to the last tracking in its files of December 2026, and Predicted after it, as a dashed line. A forecast changes with every correction
of the course, and the years of Europa Clipper at Jupiter are the plan from before its launch. So these paths are fetched again before each release. JUICE's ends a day before it arrives, and Psyche's five months before. **DART** is Tracked to the second in which it hit Dimorphos, and its companion
LICIACube to some days after. Details are in [`CLIPPER-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/CLIPPER-CREDITS.md), [`JUICE-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/JUICE-CREDITS.md), [`LUCY-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/LUCY-CREDITS.md),
[`PSYCHE-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/PSYCHE-CREDITS.md), [`DART-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/DART-CREDITS.md) and [`HERA-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/HERA-CREDITS.md).

**The early missions to Mars.** **Mariner 4** is Tracked from July 11 to 19, 1965, the days JPL fitted at Mars; the rest is Calculated from the numbers in JPL's report. The **Viking** orbiters are
Tracked, to July 1978 and December 1978. Viking 1's worked on until August 1980, and no tracked orbit of that time was found: "in orbit, orbit not drawn". The hours next to a trim of an orbit are often
Calculated: the file carries the old orbit on past the trim, and the app changes over where the two orbits cross. The way to Mars, the burn into orbit and the landers' way down are Calculated. Details are in
[`MARINER4-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/MARINER4-CREDITS.md), [`VIKING1-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VIKING1-CREDITS.md) and [`VIKING2-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VIKING2-CREDITS.md).

**The Veneras.** No tracked path of any was ever published, so all of it is Calculated: from the published times and landing places, the pull of the Sun and the planets, the drag of the air of Venus, and its winds as the Veneras measured them (NASA TM-75726). For Venera 9 and
10 the orbits are those that their flight controllers printed (NASA TM-75120). The landing places are known to about 150 km, Venera 7's less well. The mother ships of Venera 13 and 14 are not drawn. The credits:
[`VENERA7-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VENERA7-CREDITS.md), [`VENERA9-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VENERA9-CREDITS.md), [`VENERA10-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VENERA10-CREDITS.md),
[`VENERA13-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VENERA13-CREDITS.md) and [`VENERA14-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VENERA14-CREDITS.md).

**The Vegas** are Tracked for the 16 days around Venus and for the 42 hours in which their balloons were followed. The rest is Calculated. **Halley's Comet** is where JPL has it in 1986 only while a Vega mission is on; in Explore it
keeps the app's own simple orbit, which is about 6.6 million km off then. Its shape was worked out from the blurred pictures of the Vegas and Giotto, and it tumbles as published (Belton et al. 1991): a note on the
screen says how well both are known. Its haze and tail are not shown. The credits: [`VEGA1-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VEGA1-CREDITS.md) and [`VEGA2-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/VEGA2-CREDITS.md).

**At Mercury and Venus.** **Mariner 2** is Tracked over the eight days of its flyby, the only tracking left; before and after it is Calculated. **MESSENGER** is Tracked from start to its fall
onto Mercury on April 30, 2015, except the last two minutes. **Magellan**'s cruise is Calculated: no tracked path of it was found. Around Venus it is Tracked where the tapes could be read: the first
cycle of mapping, the aerobraking and the last weeks. Where one of the navigation team's forecasts had drifted, the orbit is left out, and the last day is Predicted. **Akatsuki** is Tracked
until contact was lost in April 2024, except the night it went into orbit, where three of the team's solutions are joined; then JAXA's forecast to July 30, 2025. **BepiColombo**'s MPO is Tracked to December 14, 2026, then ESA's forecast to April 10, 2027. **Mio** is ESA's forecast
of May 2026, made before the arrival: its orbit is the one Mio reached, but the app reads it 93 minutes later so that Mio starts where it left MPO. Details are in
[`MARINER2-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/MARINER2-CREDITS.md), [`MAGELLAN-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/MAGELLAN-CREDITS.md), [`MESSENGER-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/MESSENGER-CREDITS.md),
[`AKATSUKI-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/AKATSUKI-CREDITS.md) and [`BEPICOLOMBO-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/BEPICOLOMBO-CREDITS.md).

**At the Moon.** **GRAIL**, **Artemis I**, **Chandrayaan-3** and **Artemis II** are Tracked: chains of the navigation teams' solutions in JPL Horizons. Where two solutions meet more than 1 km
apart, the hour before is Calculated, eased from one onto the next. Artemis II's forecast made without a burn, on April 3 and 4, 2026, is Predicted. Around the Moon in September and October
2023, three of the solutions for Chandrayaan-3's propulsion module had drifted by 578 to 2,213 km: each is kept while its drift, taken to grow evenly, is under 200 km, and the rest is a
hole, "in orbit, orbit not drawn". Vikram's last two minutes are eased 0.6 km onto its landing place as the app's Moon has it. Details are in
[`GRAIL-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/GRAIL-CREDITS.md), [`ARTEMIS1-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/ARTEMIS1-CREDITS.md),
[`CHANDRAYAAN3-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/CHANDRAYAAN3-CREDITS.md) and [`ARTEMIS2-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/ARTEMIS2-CREDITS.md).

**Apollo.** No tracked path of an Apollo craft was published but two days of Apollo 15, so the nine Apollo missions are Calculated, worked out from the table of places and speeds in each
mission report: each coast follows gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places with its start speed changed by at most 30 m/s, or, where that
does not work, is drawn as two halves eased together, at most 200 km apart where they are eased together near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21); no coast goes under the Moon. The path passes
within 1 km of every row it uses. Misprinted rows are read or left out with the evidence named; Apollo 10's three misprinted launch rows are set right from Boeing's postflight trajectory of its Saturn V, and its table counts three ways (two norths, two radii), as if joined from three solutions. Apollo 15's two days of NAIF's tracked path (apollo15-1.bsp, A. Konopliv's fit) are
Tracked, and the report's rows are within 2 to 5 km of them. Details are in [`APOLLO8-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO8-CREDITS.md), [`APOLLO10-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO10-CREDITS.md), [`APOLLO11-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO11-CREDITS.md), [`APOLLO12-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO12-CREDITS.md), [`APOLLO13-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO13-CREDITS.md), [`APOLLO14-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO14-CREDITS.md), [`APOLLO15-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO15-CREDITS.md), [`APOLLO16-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO16-CREDITS.md) and
[`APOLLO17-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO17-CREDITS.md); the report pages that were read are kept in [`docs/research/apollo-reports`](docs/research/apollo-reports/README.md).

Orbital elements are two-body approximations. Expect asteroid and comet positions to drift slowly
as you move away from their element epochs, mostly because of Jupiter's pull. Planet accuracy drops outside 1950–2050
(see the table) and again outside 1800–2050, where the status bar warns you.

The clock shows UTC, and the positions need dynamical time. The conversion is exact from 1972 to today and within a fraction of a second
from 1950 to 1971. Future leap seconds can't be known, so dates up to 2049 assume there are none.

## Project layout

```
external/AstroCore         Shared astronomy core (git submodule): Vector3d, Matrix3d, AstroTime (Julian dates, ΔT),
                           Frames, Conic (Kepler solvers), IOrbitModel → PlanetOrbit, LunarOrbit, EarthOrbit
                           AstroCore.Ephemeris: JPL positions of the planets, Pluto and the Moon, 1950–2050
                           AstroCore.Stars: the stars, as a folder of files that can be replaced
src/SolarSystem3D.Core     Solar-system model (no UI), built on AstroCore
  Orbits/                  KeplerOrbit (two-body orbits for moons, asteroids and comets)
  Bodies/                  CelestialBody → Star, Planet, DwarfPlanet, NaturalSatellite, Asteroid, Comet
  Data/                    Catalog store/reader/downloader, built-in planet data, SolarSystemFactory
  Data/Embedded/           Offline catalog snapshot (moons, 5,500 asteroids, 4,088 comets), feature names, and the missions' paths
  Missions/                The missions and their events, the paths and their labels, the automatic speed, facts, messages, and camera rules
  Sky/                     The constellations' borders, where a body is seen from Earth, and how bright a star is drawn
  SolarSystem.cs           The body collection and per-instant update
src/SolarSystem3D.Presentation  What the app does that needs no window: the clock, selection, search and catalogs, the missions, the camera's rules, orbit paths, colors
src/SolarSystem3D.Drawing  Drawing with the graphics card, for any app: the camera, balls, dots, lines, and pictures shared with a window
  Dawn/                    Our bridge to Dawn (docs/dawn.md)
  Shaders/                 What the card runs, in WGSL
src/SolarSystem3D.Desktop  The app for Windows and the Mac (Avalonia, MVVM)
  Views/                   The panels, the bars, the message over the view, and the About window
  Scene/                   What is in the picture, the names over it, and what a click means
  Controllers/             The clock and the camera, the mouse, the touch pad and the keys
native/dawn                Dawn's library for both systems, its description, licenses and source
packaging                  The installer for Windows, and the signing of the Mac's application
tests/SolarSystem3D.Tests  Accuracy tests against JPL Horizons, maths and live-download tests
tests/SolarSystem3D.Presentation.Tests  The clock, the view models and the words
tests/SolarSystem3D.Drawing.Tests  The drawing, measured in pictures
tests/SolarSystem3D.Desktop.Tests, tests/SolarSystem3D.Desktop.MissionTests  The window without a screen, and all missions
tools/                     Python scripts that build and calibrate the embedded catalogs, the globe maps (maps/), the small worlds' shapes (shapes/) and the missions' paths (missions/); Run-Tests.ps1 runs the tests
```

### Making the mission paths

The app includes the paths, so you only need this to change them. `tools/missions/build_paths.py` (Python 3.13) downloads NASA's files and JPL's
positions and writes `src/SolarSystem3D.Core/Data/Embedded/Missions/voyager.paths`:

```bash
python -m venv tools/missions/.cache/venv
tools/missions/.cache/venv/Scripts/python -m pip install -r tools/missions/requirements.txt
tools/missions/.cache/venv/Scripts/python tools/missions/build_paths.py fetch
```

Then run it again with `build`, `reference` and `check`. `tools/missions/build_mars_paths.py` does the same for the Mars missions, in `mars.paths`, and
`tools/missions/build_cassini_paths.py` for Cassini and Huygens, in `cassini.paths`. `build_pioneer_paths.py`, `build_galileo_paths.py`, `build_newhorizons_paths.py` and
`build_juno_paths.py`, in the same folder, make the files of those missions, and so do `build_near_paths.py`, `build_rosetta_paths.py`, `build_hayabusa2_paths.py`, `build_osirisrex_paths.py` and
`build_dawn_paths.py`; `build_inner_paths.py` makes the five missions to Mercury and Venus, `build_moon_paths.py` those to the Moon, and `build_apollo_paths.py` the Apollo missions from
the tables of their reports (`tools/missions/apollo/*.json`); `keep_report_pages.py` keeps the report pages that were read. `moon_gravity.py` works out a path
under the pull of Earth, the Moon (GRAIL's field) and the Sun, for the missions whose paths were never published; `measure_moon_method.py` measures how far off that is.
`tools/shapes/build_shapes.py` makes the shapes.
[`tools/missions/README.md`](tools/missions/README.md) explains each step.

## Data sources

Data comes from the NASA/JPL Solar System Dynamics group:
[Small-Body Database](https://ssd-api.jpl.nasa.gov/doc/sbdb_query.html),
[planetary satellite mean elements](https://ssd.jpl.nasa.gov/sats/elem/) and
[physical parameters](https://ssd.jpl.nasa.gov/sats/phys_par/) (the sizes of 24 small moons that are missing there come from the papers named in [`mend_satellites.py`](tools/mend_satellites.py)),
[approximate planetary positions](https://ssd.jpl.nasa.gov/planets/approx_pos.html) and
[Horizons](https://ssd.jpl.nasa.gov/horizons/), which gives the planet, Pluto and Moon positions for 1950–2050 and was used for
calibration and testing.
The Voyager paths are from NASA's Navigation and Ancillary Information Facility
([NAIF](https://naif.jpl.nasa.gov/pub/naif/VOYAGER/kernels/spk/)). Credit: NASA/JPL-Caltech. Every file, correction and event source is listed in the
missions' [`CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/CREDITS.md). The Mars missions have their own page,
[`MARS-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/MARS-CREDITS.md): NASA/JPL-Caltech; Daniel Estévez and AMSAT-DL, and Bill Gray, for
Tianwen-1's flight (CC BY 4.0 where his data has a license); and the published papers on its landing (CC BY 4.0).
Cassini and Huygens have theirs, [`CASSINI-CREDITS.md`](src/SolarSystem3D.Core/Data/Embedded/Missions/CASSINI-CREDITS.md): NASA/JPL-Caltech, ESA;
Cassini's path from NAIF and JPL Horizons; Huygens' entry and descent from the Huygens Descent Trajectory Working Group (B. Kazeminejad and others), in
NASA's Planetary Data System (Atmospheres node); the landing place from Atkinson, Kazeminejad and Lebreton (2011).
The Pioneers, Galileo, New Horizons and Juno have theirs too (the four pages named above): NASA/JPL-Caltech, NAIF and JPL Horizons; for New Horizons also the Johns Hopkins University
Applied Physics Laboratory, the Southwest Research Institute and the navigation team at KinetX; for the probe's fall NASA's Planetary Data System (Atmospheres node).
Mariner 4 and the Vikings have the three pages named above: NASA/JPL; for the Viking orbits A. S. Konopliv (JPL) and NAIF.
The Veneras have the five pages named above: A. A. Siddiqi's history (NASA) and S. K. Abramovich and others (NASA TM-75120), and V. V. Kerzhanovich and others (NASA TM-75726).
The Vegas have the two pages named above: J. Ellis and T. P. McElrath (NASA/JPL), R. D. Lorenz, D. Crisp and L. Huber (NASA Planetary Data System), D. Yeomans (JPL) and NAIF, R. Z. Sagdeev and others (NASA TM-88516).
The missions to Mercury and Venus have the five pages named above: NASA/JPL-Caltech, NAIF and JPL Horizons; for Mariner 2 John D. Anderson's fit; for Magellan its navigation team and
JPL's work of 2006 on the gravity data; for MESSENGER the Johns Hopkins University Applied Physics Laboratory and KinetX; for Akatsuki JAXA/ISAS; for BepiColombo ESA and JAXA.
The missions to the Moon have the four pages named above: NASA/JPL-Caltech and JPL Horizons; for GRAIL also MIT; for Artemis I and II NASA's Johnson Space Center; for Chandrayaan-3
ISRO. The Apollo missions have a page each, named above: NASA's mission reports (public domain), the Apollo Lunar Surface Journal's editions of them,
NASA's Apollo by the Numbers (SP-4029), NAIF for Apollo 15's tracked days, and the landing places from LRO (Wagner et al. 2017, LROC). The Moon's gravity in `tools/missions` is GRAIL's field GRGM1200A (NASA Goddard, from NASA's Planetary Data System), and its axes NAIF's DE440 files.
The missions to asteroids and the comet have the five pages named above: NASA/JPL-Caltech, NAIF and JPL Horizons; for NEAR also the Johns Hopkins University Applied Physics Laboratory; for Rosetta and Philae ESA
and its Planetary Science Archive; for Hayabusa2 and MASCOT JAXA, DLR and CNES; for OSIRIS-REx the University of Arizona and KinetX. The makers of each shape are in `SHAPES-CREDITS.md`.
Downloaded catalogs are cached in `%LOCALAPPDATA%\SolarSystem3D`.

The stars are from NASA's SKY2000 Master Catalog, the Milky Way from NASA's Deep Star Maps 2020 (Gaia DR2: ESA/Gaia/DPAC), the lines and borders of the constellations from Olaf Frohn's d3-celestial, and the names of the stars
from the International Astronomical Union. Terms and changes are in [`CREDITS.md`](https://github.com/johnovanni/AstroCore/blob/main/src/AstroCore.Stars/Stars/real-sky/CREDITS.md) of the star set in AstroCore. `tools/sky/build_borders.py` makes the file of the borders.

## Map credits

The globe maps (the planets, the Moon, Pluto, Ceres, Vesta, and the moons Io, Europa, Ganymede, Callisto, Titan, Triton, Mimas, Enceladus, Tethys, Dione, Rhea, Iapetus and Charon) and the feature names are credited in full
(sources, licenses and conversions) in [`src/SolarSystem3D.Desktop/Assets/Maps/CREDITS.md`](src/SolarSystem3D.Desktop/Assets/Maps/CREDITS.md).

- Earth: NASA Earth Observatory (Blue Marble Next Generation)
- Moon: NASA's Scientific Visualization Studio (CGI Moon Kit, LROC WAC)
- Mars: USGS Astrogeology (Viking MDIM 2.1 colorized)
- Mercury: Applied Coherent Technology Corp.; NASA/JHU APL/ASU/Carnegie Science (MESSENGER MDIS); USGS Astrogeology
- Venus (radar, shown with Feature names on): PDS Geosciences Node (NASA Magellan); USGS Astrogeology
- Jupiter, Saturn, Uranus and Neptune: NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL), licensed CC BY 4.0
- Jupiter's poles: NASA/JPL/SwRI/MSSS/Gerald Eichstädt/John Rogers (Juno, 2019, 2024 and 2025), licensed CC BY, changed to fit Hubble's map
- Saturn's far north and the band behind its rings are from Hubble's map of 2022, around Uranus's equator from 2015
- Uranus's far south: NASA/JPL (Voyager 2, 1986), PDS Ring-Moon Systems Node. Neptune's far north is a plain color, not a picture
- Pluto: New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology
- Ceres and Vesta: NASA/JPL-Caltech/UCLA/MPS/DLR/IDA (Dawn); Roatsch and others (2012, 2016); USGS Astrogeology
- Io, Europa, Ganymede and Callisto: USGS Astrogeology Science Center; NASA/JPL (Voyager, Galileo)
- Titan (infrared, shown with Feature names on): NASA/JPL-Caltech/SSI (Cassini ISS); USGS Astrogeology Science Center
- Triton: NASA/JPL (Voyager 2); Paul Schenk (Lunar and Planetary Institute); USGS Astrogeology Science Center. Much of its north is a plain color, not a picture
- Mimas, Enceladus, Tethys, Dione, Rhea and Iapetus: NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk). The colors are stronger than the eye would see
- Charon: New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology

The same credit shows in the info panel when one of these bodies is selected.

### The Sun

When you zoom in on the Sun, the app downloads the real white-light picture of the Sun for the date on the clock (one
picture per hour, cached in `%LOCALAPPDATA%\SolarSystem3D\SunPictures`) from [Helioviewer](https://api.helioviewer.org/docs/v2/),
and shows the side that faced Earth with that day's sunspots. While Helioviewer is behind, it shows the newest picture there is, up to a week old, and says so. Before May 19, 1996, more than a day ahead of now, offline, or until a picture has
downloaded, it shows a plain Sun with its edge darkening. The info panel says which. Credits, shown in the info panel with the picture:

- SDO/HMI (2010 on): "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams."
  ([SDO data rules](https://sdo.gsfc.nasa.gov/data/rules.php))
- SOHO/MDI (1996 to 2011): "Courtesy of SOHO/MDI consortium. SOHO is a project of international cooperation between ESA and NASA."
  ([SOHO copyright notice](https://soho.nascom.nasa.gov/data/summary/copyright.html))
- Pictures served by Helioviewer.org, part of the Helioviewer Project, funded by ESA and NASA.
- SOHO and SDO encourage non-commercial and educational use of their pictures and need no permission for it; other uses are not covered.

Details, terms and how each picture is processed are in the same `CREDITS.md`.

## Developer notes

- **Sun picture server (test only).** Set the environment variable `SOLARSYSTEM3D_SUN_API` to another base URL to send the
  Sun picture requests (normally `https://api.helioviewer.org/v2/`) there instead, for example `http://127.0.0.1:9/` to check the
  offline fallback. Pictures already in the cache are shown without any request, so use a date that is not cached, or empty
  `%LOCALAPPDATA%\SolarSystem3D\SunPictures` first.
- **Snapshots.** `SolarSystem3D.App.exe --snapshot <body> <utcIso> <out.png>` renders one view to a PNG and exits. It waits for the globe maps and
  for the Sun picture (or its failure). The window is placed off the screen, never takes the keyboard, and is not in the taskbar.
  - `--from-earth` or `--from-sun`: look from there. `--names`: feature names. `--no-globes`: plain balls. `--select`: show the body in the right panel.
  - `--mission voyager-1` (or `voyager-2`, `pioneer-10`, `pioneer-11`, `galileo`, `cassini-huygens`, `new-horizons`, `juno`, `juice`, `europa-clipper`, `giotto`, `near`, `rosetta`, `dawn`, `hayabusa2`, `osiris-rex`, `dart`, `hera`, `lucy`, `psyche`, `mariner-2`, `venera-7`, `venera-9`, `venera-10`, `venera-13`, `venera-14`, `vega-1`, `vega-2`, `magellan`, `messenger`, `akatsuki`, `bepicolombo`, `apollo8`, `apollo10`, `apollo11`, `apollo12`, `apollo13`, `apollo14`, `apollo15`, `apollo16`, `apollo17`, `grail`, `change3`, `change4`, `change5`, `change6`, `artemis1`, `chandrayaan3`, `artemis2`, `mariner-4`, `viking-1`, `viking-2`, `pathfinder`, `spirit`, `opportunity`, `phoenix`, `curiosity`, `insight`, `perseverance`, `tianwen-1`): the mission's own view, Ride along, or its whole path with `--whole-path`. The body is then only used
    by `--select`.
  - `--craft huygens` (with `--mission cassini-huygens`) `--craft galileo-probe` (with `--mission galileo`), `--craft philae` (with `--mission rosetta`), `--craft mascot` (with `--mission hayabusa2`) `--craft capsule` (with `--mission osiris-rex`), `--craft mio` (with `--mission bepicolombo`), `--craft module` (with `--mission chandrayaan3`), `--craft lander` or `--craft ascent` (with `--mission change5` or `change6`; `lander` with `viking-1`, `viking-2`, `venera-9`, `venera-10`, `vega-1` or `vega-2` too), `--craft liciacube` (with `--mission dart`), `--craft balloon` (with `vega-1` or `vega-2`) or `--craft flow` (with `--mission grail`): follow that craft of the mission, as its button does, instead of the main one. It must be one that
    can be followed on the date.
  - `--about`: the picture is of the About window.
  - `--body-size 50`: "Body size" on the Explore tab, from 1 to 1000.
  - `--size 1536x816`: the size of the window with its frame, at least 1000x640. Without it, the window is as large as a maximized one.
  - `--bench`: write the time of 200 steps of the clock to `<out.png>.txt`. Error messages go there too.
