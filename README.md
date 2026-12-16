# Solar System 3D

An interactive 3D map of the solar system for Windows, written in C# with WPF.
You can set the calendar and clock to any moment from 1000 AD to 3000 AD and see where everything is:
the Sun, all eight planets, the dwarf planets, all 461 known planetary moons, thousands of asteroids
(up to 200,000 if you download them), and every comet in JPL's Small-Body Database.

## Features

- **Settable calendar and clock**, in UTC or local time. Step buttons (±1 hour, day, month, year),
  forward and reverse play, and speeds from real time to 10 years per second.
- **A 3D view you can explore.** Left-drag rotates, right-drag pans and the mouse wheel zooms.
  Click an object to select it. Double-click to center on it: the camera then follows that object while time runs.
- **Orbits for every kind of body**, each switchable on or off: planets, dwarf planets, moons
  (shown when you zoom in), comets near perihelion or all periodic comets, the brightest N asteroids,
  and the selected object (highlighted).
- **Names for planets, dwarf planets, moons, asteroids and comets**, each switchable, with overlap avoidance.
- **True-scale bodies.** Spheres are drawn at real size and get bigger as you zoom in, with Saturn's rings.
  A slider can exaggerate their size.
- **Information panel** for the selected object: distances from the Sun and Earth, light time,
  heliocentric coordinates, radius, orbital elements, period and data source.
- **Search** across all objects by name or ID.
- **Live catalog updates.** One click downloads current asteroid and comet orbits from NASA/JPL
  (20,000 to 200,000 asteroids). The program also works offline with the built-in snapshot.

## Build and run

You need the .NET 10 SDK or later on Windows.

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
dotnet run --project src/SolarSystem3D.App -c Release
```

Or open `SolarSystem3D.sln` in Visual Studio 2026 and run `SolarSystem3D.App`.
To run the accuracy tests, which compare positions with JPL Horizons:

```bash
dotnet test
```

`DownloadTests` needs an internet connection. To skip it, run `dotnet test --filter Category!=Network`.

> If the solution sits in a very deep folder, `Directory.Build.props` puts `bin`/`obj` under
> `%TEMP%\SolarSystem3D.build` instead, to stay under Windows' 260-character path limit.

## How positions are computed

| Objects | Model | Accuracy vs. JPL Horizons (2026‑11‑10) |
|---|---|---|
| Planets, Pluto and the Moon, 1950–2050 | JPL Horizons positions, stored as short polynomial pieces (AstroCore.Ephemeris) | within 10 km, checked on 33 dates per body |
| The same, other years | Approximate formulas: JPL "Keplerian elements for approximate positions" (Standish), and ELP‑2000/82 principal terms (Meeus, ch. 47) for the Moon | see below |
| Planetary moons | JPL mean elements in Laplace or equatorial frames with node and apsis precession; phase and rate **calibrated against JPL Horizons** (2000–2026) | Galileans 0.06°–0.8°, Titan 0.5°, Titania 0.04°, Triton 0.007° |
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
src/SolarSystem3D.Core     Solar-system model (no UI), built on AstroCore
  Orbits/                  KeplerOrbit (two-body orbits for moons, asteroids and comets)
  Bodies/                  CelestialBody → Star, Planet, DwarfPlanet, NaturalSatellite, Asteroid, Comet
  Data/                    Catalog store/reader/downloader, built-in planet data, SolarSystemFactory
  Data/Embedded/           Offline catalog snapshot (moons, 5,500 asteroids, 4,088 comets)
  SolarSystem.cs           The body collection and per-instant update
src/SolarSystem3D.App      WPF application (MVVM)
  Views/                   The Missions tab, the bar with its events, the message over the view, and the spacecraft's panel
  ViewModels/              MainViewModel (clock, selection, search, catalogs), MissionsViewModel (spacecraft missions), converters
  Simulation/              SimulationClock, TimeRate
  Rendering/               SceneRenderer (HelixToolkit), LabelOverlay, Projector, OrbitCache, Palette
  Controllers/             SceneController (frame loop, picking, camera focus), MissionController (camera during a mission),
                           KeyboardShortcuts
tests/SolarSystem3D.Tests  Accuracy tests against JPL Horizons, maths and live-download tests
tests/SolarSystem3D.App.Tests  The app's clock, view models, camera and window, tested without showing anything
tools/                     Python scripts that build and calibrate the embedded catalogs
```

## Data sources

Data comes from the NASA/JPL Solar System Dynamics group:
[Small-Body Database](https://ssd-api.jpl.nasa.gov/doc/sbdb_query.html),
[planetary satellite mean elements](https://ssd.jpl.nasa.gov/sats/elem/) and
[physical parameters](https://ssd.jpl.nasa.gov/sats/phys_par/),
[approximate planetary positions](https://ssd.jpl.nasa.gov/planets/approx_pos.html) and
[Horizons](https://ssd.jpl.nasa.gov/horizons/), which gives the planet, Pluto and Moon positions for 1950–2050 and was used for
calibration and testing.
Downloaded catalogs are cached in `%LOCALAPPDATA%\SolarSystem3D`.

## Map credits

The globe maps (Earth, Moon, Mars, Mercury, Venus, Jupiter, Saturn, Uranus, Neptune and Pluto) and the feature names are credited in full
(sources, licenses and conversions) in [`src/SolarSystem3D.App/Assets/Maps/CREDITS.md`](src/SolarSystem3D.App/Assets/Maps/CREDITS.md).

- Earth: NASA Earth Observatory (Blue Marble Next Generation)
- Moon: NASA's Scientific Visualization Studio (CGI Moon Kit, LROC WAC)
- Mars: USGS Astrogeology (Viking MDIM 2.1 colorized)
- Mercury: Applied Coherent Technology Corp.; NASA/JHU APL/ASU/Carnegie Science (MESSENGER MDIS); USGS Astrogeology
- Venus (radar, shown with Feature names on): PDS Geosciences Node (NASA Magellan); USGS Astrogeology
- Jupiter, Saturn, Uranus and Neptune: NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL), licensed CC BY 4.0
- Pluto: New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology

The same credit shows in the info panel when one of these bodies is selected.

### The Sun

When you zoom in on the Sun, the app downloads the real white-light picture of the Sun for the date on the clock (one
picture per hour, cached in `%LOCALAPPDATA%\SolarSystem3D\SunPictures`) from [Helioviewer](https://api.helioviewer.org/docs/v2/),
and shows the side that faced Earth with that day's sunspots. Before May 19, 1996, more than a day ahead of now, offline, or until a picture has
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
- **Snapshots.** `SolarSystem3D.App.exe --snapshot <body> <utcIso> <out.png> [--from-earth | --from-sun] [--names] [--no-globes] [--bench] [--select]`
  renders one view to a PNG and exits. It waits for the globe maps and for the Sun picture (or its failure).
