# SolarSystem3D spacecraft missions: design

**Date:** 2026-12-15
**Status:** approved by the owner 2026-12-15. Stages 1 and 2 are built and on GitHub (2026-12-16). Stage 3 is split into four groups; the first, Mars, is built and on GitHub (2026-12-16). The second, the outer planets, is split in two (owner, 2026-12-17): B1, Cassini and Huygens, is built, tried by the owner and on GitHub (2026-12-17); B2, Pioneer 10 and 11, Galileo with its probe, New Horizons and Juno, is built, tried by the owner and on GitHub (2026-12-19). The third, asteroids, a comet, Mercury and Venus, is split in two (owner, 2026-12-19): C1, NEAR Shoemaker, Rosetta, Hayabusa2, OSIRIS-REx and Dawn, with real shapes, is built and on GitHub, released as v1.3.0 (2026-12-20); C2, Mariner 2, Magellan, MESSENGER, Akatsuki and BepiColombo with Mio, is built, tried by the owner and on GitHub, released as v1.4.0 (2026-12-21). The fourth, the Moon, is planned (2026-12-21): the owner brought Apollo and Chang'e into it from stage 4 and raised the data limit to 30 MB (§6.6, §7). Its part 1, GRAIL, Artemis I and II and Chandrayaan-3, is built on a local branch (2026-12-21), with the measurement of the method for Apollo and Chang'e. The owner approved the limits for Apollo and Chang'e (2026-12-21); part 2, Apollo 8 and 11 to 17, is built on the same branch (2026-12-22), and Apollo 10 after it, on the owner's "Try the Moon's north" (2026-12-22). Parts 1 and 2 are tried by the owner and on GitHub, released as v1.5.0 (2026-12-22). Part 3, Chang'e 3 to 6, is built, tried by the owner and on GitHub (2026-12-22), released as v1.6.0 (2026-12-23). Stage 4, Mariner 4, Viking, Venera and Vega, is planned (2026-12-23); tracked data turned up for Viking and for Vega at Venus. Its parts 1, Mariner 4 and Viking 1 and 2, and 2, Venera 7, 9, 10, 13 and 14, are built, tried by the owner and on GitHub (2026-12-23). Part 3, Vega 1 and 2 with Halley's Comet, is built on the local branch `missions-vega` (2026-12-24), for the owner to try.
**Repos:** C:\repos\SolarSystem3D (main f5914a9) and C:\repos\AstroCore (main 92b461c)

Choices marked **(my call)** were made by Claude, not by the owner. Change any of them.

## 1. Intent

The owner wants to see and follow the paths of famous spacecraft: the Voyagers, Mariner 4 (1965), the Viking landers,
Apollo, the Soviet Venus probes, the recent Mars landers and the Titan probe. They are open to other missions of
significance (Mercury probes, comet and asteroid landers) and asked that the Chinese missions not be forgotten.

You pick a mission, the clock goes to its launch, and you ride along or watch it trace its path.

Accuracy matters most. A spacecraft must meet its planet where and when it really did, and the app must say which
paths were tracked and which were calculated. Nothing may depend on sound.

## 2. Goals, non-goals, anti-goals

**Goals**
- Precise positions for the planets, Pluto and the Moon, 1950 to 2050, as a new option in AstroCore.
- Precise positions for the other moons, comets and asteroids a mission visits, during that mission.
- A Missions tab with the missions in §7, each with its path, events and facts.
- Ride along with a spacecraft, or see its whole path.
- Works without the internet.

**Non-goals (for now)**
- Detailed 3D models of spacecraft. Each is a bright marker with its name **(my call)**.
- Simulating other planetary systems. That is a later project of its own.
- Planning or flying invented missions.
- Switching EarthWatch3D, EarthRelief3D or GlobeCore to the new planet positions.

**Anti-goals** (it would be a failure if)
- a path missed its planet, or was quietly bent to make it fit;
- a calculated, approximate or predicted path could be mistaken for a tracked one;
- a message disappeared before it could be read;
- leaving a mission lost the date and view the user had before.

## 3. What was measured first (2026-12-15)

The app's planets use JPL's approximate formulas: steady ellipses that leave out most of the planets' pull on each
other. Compared with JPL Horizons:

| Date | Planet | App is off by | Spacecraft's closest distance to the planet's center (JPL Horizons) |
|---|---|---|---|
| 1979-03-05 | Jupiter | 98,000 km | Voyager 1: 348,000 km |
| 1980-11-12 | Saturn | 1,606,000 km | Voyager 1: 184,000 km |
| 2005-01-14 | Saturn | 3,601,000 km | Huygens landed on Titan |
| 1986-01-24 | Uranus | 1,093,000 km | Voyager 2: 107,000 km |
| 1989-08-25 | Neptune | 476,000 km | Voyager 2: 29,000 km |
| 2015-07-14 | Pluto | 554,000 km | New Horizons: 14,000 km |

Paths calculated from only the dates and the Sun's gravity, compared with five tracked missions: the largest error was
0.05% of the trip's length for Spirit, 0.07% Perseverance, 0.09% InSight, 0.16% Mariner 2 and 0.20% Curiosity.

**Not everything at JPL is tracked.** JPL's own notes say Voyager 1 before 1981 and Voyager 2 before its Neptune flyby
in August 1989 are a mission-design path of "rough accuracy", that the final tracking was in 1992, and that the Huygens
descent is the predicted one. NASA's NAIF archive has separate files for every Voyager planet encounter. The notes for
Voyager 1 at Saturn say that file was fitted to real tracking; the notes for the others are still to be read.

**The app's small bodies are also too rough.** The reviewer estimated errors on mission dates of about 6 million km for
Vesta and 2 million km for Eros and Ceres. Bennu and Ryugu are not in the built-in asteroid list.

## 4. Approaches considered

**Where a path should meet its planet**

| Approach | Trade-off |
|---|---|
| **Fix the planets first (owner's choice)** | More work first and a larger installer; paths are drawn where they really were |
| Pin the paths to today's planets | Quicker; bends the paths by up to millions of km |
| Download paths from JPL each time | Needs the internet and does not fix the planets |

**Where the controls go**

| Approach | Trade-off |
|---|---|
| **A Missions tab in the main window (owner's choice)** | Easy to find; the Explore checkboxes are one click away |
| A new section in the existing left panel | Buried under seven other sections |
| A separate window | Covers the view on a laptop |

## 5. What the user sees

### 5.1 Left panel
- Two tabs at the top: **Explore** (everything there today, unchanged) and **Missions**.
- Missions has a "Find a mission" box and a list grouped by destination.
- A key below the list: solid line "Tracked", dashed line "Not tracked".
- Switching tabs does not leave the mission.

### 5.2 Starting and leaving
- Choosing a mission goes to its launch, turns on Ride along and starts the clock.
- The app first remembers the date, play state, speed, selection and view. **Leave mission** restores them.
- Choosing another mission while in one keeps the first remembered state.
- One mission is shown at a time **(my call)**. Cassini and Huygens are one mission with two craft; so are an Apollo
  command ship and its lander.
- A mission with two craft starts on the main one. Two buttons in the facts panel switch between them, and clicking a
  lander's event switches to the lander **(my call)**.

### 5.3 Following
- **Ride along:** the camera stays with the spacecraft. The user can still rotate and zoom.
- **Whole path:** steps back to fit the entire path.
- The path is bright and thick where the craft has been, and the same color but thin where it is going.
- **Solid means fitted to real tracking. Dashed means anything else.** Each piece of a path has its own label:

| Line | Label | Example |
|---|---|---|
| Solid | Tracked | Voyager 1 at Saturn |
| Dashed | Approximate (JPL design path) | Voyager 1 between planets, before 1981 |
| Dashed | Predicted | Voyager after 1992 |
| Dashed | Calculated | Venera 9 |

  The last three all mean "not tracked". The facts panel gives the label for where the craft is now, so one mission can
  change from dashed to solid and back **(my call, following the owner's rule that untracked paths be marked)**.

### 5.4 Paths near a planet or moon
Planets move fast, so a swing-by looks different seen from the Sun and seen from the planet. While riding along close to
a body, the path is drawn as seen from that body, with a small note such as "Path shown as seen from Saturn". In Whole
path it is drawn as seen from the Sun. Moon missions are always drawn as seen from Earth or the Moon.

### 5.5 Timeline
- A bar at the bottom of the 3D view, shown only during a mission.
- Events are evenly spaced, each with its name and date. Click one to go there.
- **Previous event** and **Next event** buttons.

### 5.6 Speed
- A new "Auto" choice in the speed box, on when a mission starts. It says what it is doing, for example "Auto, slowed
  for Saturn".
- Each stretch between events takes about 20 seconds, and each flyby or landing about 30 **(my call; tune by eye)**.
- Choosing any other speed turns Auto off. Outside a mission, Auto is not offered.

### 5.7 Messages
- Each event shows a short written message at the top of the view. It stays until it was read and its event is no longer near, and then says what comes next (changed 2026-12-27, SS-063; before, it stayed until the next event), or until it is closed.
- If the clock goes before launch or after the mission's data ends, the marker is hidden and a message says why.

### 5.8 Facts
The right panel shows, for the spacecraft: who flew it, launch date, nearest body and distance to it, distance from the
Sun and Earth, speed relative to the Sun and to the nearest body, the path's label here (§5.3), the source,
and the calculated path's expected error.

### 5.9 Readability
New mission text is at least size 14. Event messages are larger. Tabs, list, timeline and buttons all work from the
keyboard, and nothing is shown by color alone.

## 6. Accuracy and data

### 6.1 Planets (AstroCore)
- Positions from JPL's current planetary ephemeris for the eight planets, Pluto and the Moon, 1950-01-01 to 2050-01-01.
  They are the centers of the bodies, not of the planet-and-moons systems.
- Target: within 100 km of JPL Horizons on at least 20 dates per body that were not used to make the data. Pluto:
  within 1,000 km.
- The code and data are a separate library in the AstroCore repo, so apps that don't use it don't grow **(my call)**.
  Nothing that exists in AstroCore changes.
- Outside 1950 to 2050 the app uses today's formulas. Over the year before 1950 and the year after 2050 it blends from
  one to the other, so nothing jumps **(my call)**. The info panel names the source in use.
- The README's accuracy table gives the planets' error on one date in 2026 only. Replace it with a range over many dates.

### 6.2 Moons, comets and asteroids on a mission
- The app's Titan is about 0.5° (about 10,000 km) from JPL's. During a mission, every moon, comet or asteroid it visits
  uses JPL's position, so the craft and its target agree. Outside the mission it returns to today's model, and the
  change is blended so nothing jumps **(my call)**.
- Bennu and Ryugu are added to the app.
- AstroCore gets Titan's official rotation, as an addition, so Huygens' landing site can be placed.

### 6.3 Paths from JPL and NASA
- From JPL Horizons and NASA's NAIF archive, prepared in advance and shipped with the app.
- The source's own notes decide each piece's label. Near a planet, use an encounter file fitted to tracking where one
  exists.
- Stored relative to the Sun in cruise, and relative to the planet or moon when close to it.
- Target against the source: 100 km when within 1 million km of a planet or moon, 10,000 km in cruise. Around a comet or
  asteroid: 1% of the craft's distance from it. Closest approach within 1% in distance and 1 minute in time.
- Flyby distances are also checked against published ones, not only against the file they came from.
- Tianwen-1's path was worked out by volunteers from their own tracking. It is drawn solid and labeled "Tracked by
  volunteers, unofficial". It has no tracked path after it reaches Mars.

### 6.4 Calculated paths
- Between planets: the path under the Sun's gravity from the launch planet to the arrival planet on the known dates.
- A flyby passes the planet at its published distance, not through the center. Mariner 4 is the example.
- Moon missions: a path under the gravity of Earth, Moon and Sun, fitted to published times and, where they exist,
  published positions and speeds.
- Each shows "Calculated, not tracked" and its expected error, measured by running the same method on tracked missions.
  Interplanetary limit: 0.3% of the path's length. A method that misses its limit is not shipped without asking the owner.
- Moon missions need their own limit. At the start of stage 4 (for the Moon: in part 1 of stage 3D, owner 2026-12-21), measure the method on Artemis II and Chandrayaan-3, then
  ask the owner to approve a number before any are shipped.
- Not used for craft that ran their engines for long stretches, because gravity alone would be wrong.
- Launch, arrival and landing times and places come from a named published source, recorded in a credits file.

### 6.5 In orbit and on the ground
- If a craft's orbits are in the data and fit the size limit, they are drawn. If not, the marker stays with the planet
  and the panel says "In orbit (orbits not drawn)". No orbit is invented.
- After landing on a planet, the Moon or Titan, the marker stays at the landing site and turns with it.
- Comets and asteroids are drawn as plain balls that don't turn, so a landing there says "Landing place approximate".
- Where no tracked descent exists, a dashed line goes from arrival to the site, and the message says so.

### 6.6 Size and speed limits
- All planet and mission data together: at most 30 MB added to the installer, compressed. It was 20 MB **(my call)**; at 19.1 MB the owner raised it to 30 MB (2026-12-21).
- Drawing a mission slows the view by at most 10%.

## 7. Missions and stages

Each stage is built, checked and tried by the owner before the next one starts.

| Stage | Contents |
|---|---|
| 1 | Precise planets and Moon in AstroCore; SolarSystem3D switches to them |
| 2 | The Missions tab and everything in §5, with Voyager 1 and Voyager 2 |
| 3 | The other missions with paths from JPL or NASA |
| 4 | The calculated missions |

**Stage 3, paths from JPL or NASA** (each piece labeled as in §5.3)
- Outer planets: Pioneer 10 and 11, Galileo, Cassini and Huygens, New Horizons, Juno.
- Mars: Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance, Tianwen-1 (China).
- Venus and Mercury: Mariner 2, MESSENGER, BepiColombo.
- Comets and asteroids: NEAR Shoemaker, Rosetta and Philae, Hayabusa2, OSIRIS-REx, Dawn.
- Moon: Artemis I and II, Chandrayaan-3, and GRAIL (owner's extra, 2026-12-21). The owner moved Apollo and Chang'e here from stage 4 (2026-12-21): calculated, after the owner approves the method's error limit.

**Stage 4, calculated**
- Mars: Mariner 4, Viking 1 and 2.
- Venus: Venera 7, 9, 10, 13 and 14; Vega 1 and 2. Both Vegas flew on to Halley's Comet in 1986. That leg was to be left out;
  it is in since 2026-12-24, as JPL's orbits past Venus and at the comet were found. During a Vega mission the comet is where JPL has it.
- Moon: Apollo 8 and 10 to 17; Chang'e 3, 4, 5 and 6 (China). Moved to stage 3D by the owner on 2026-12-21.

**Left out for now:** Tianwen-2, because its path has not been published and I have not found enough to calculate it.

**To check at the start of stage 4, in case tracked data exists:** NASA's HelioWeb (may list Venera; its server refused
connections on 2026-12-15), NASA's Vega file, NASA's Viking orbiter files, its two days of Apollo 15 near the Moon, and
amateur tracking of Chang'e. If a tracked path turns up, use it.

## 8. Checks

- AstroCore: every existing test still passes unchanged, plus the new comparisons in §6.1.
- Every mission from JPL or NASA: compared with its source at dates not used to make the data, and at each closest approach.
- Every landing on a planet, the Moon or Titan: the marker is at the published landing site.
- Every calculated mission: starts at the launch planet, ends at the target on the right date, and is labeled calculated.
- No piece of any path is solid unless its source says it was fitted to tracking (or, for Tianwen-1, to volunteers' tracking).
- Starting and leaving a mission restores the date, speed, selection and view.
- Pictures for review, drawn by the app itself with its `--snapshot` option (no screen capture): Voyager 1 at Jupiter
  and Saturn, Huygens at Titan, Perseverance landed, and each Whole path view.
- The wheel, mouse, keyboard and timeline are tested with real input, not only by placing the camera.
- The existing globes, day/night lines and Sun pictures still pass their tests after the planets move.

## 9. Left to the builder

How positions are stored and interpolated, class and file names, the exact distance at which a path switches from the Sun
to a planet, line widths and colors, message wording, and the order of work inside a stage.
