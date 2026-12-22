# Missions Stage 3D: The Moon Implementation Plan

**Status:** part 1 approved by the owner on 2026-12-21 ("Build part 1") and built (results: `2026-12-21-missions-stage3d1-results.md`). Part 2 approved the same day with
the limits proposed in `2026-12-21-moon-method-results.md` ("Yes, those limits"). The owner chose: Apollo and Chang'e in this plan, GRAIL as the extra, the data limit raised to 30 MB, and
"gravity from each published moment, built in three parts".

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended here) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ride with seventeen missions to the Moon: Artemis I and II, India's Chandrayaan-3, the twin GRAIL craft, Apollo 8 and 10 to 17, and China's Chang'e 3 to 6.

**Architecture:** Part 1 builds what the Moon needs and the four missions JPL has tracked: a mission that stays near Earth is drawn as seen from Earth, not the Sun; the Moon
becomes ground to land on and a body to orbit, with the time lapse; and a gravity tool works a path out from published moments, its error measured on the tracked missions. The
owner approves that error before part 2 (Apollo, which also needs lifting off and docking) and part 3 (Chang'e).

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tools only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5.4 "Moon missions are always drawn as seen from Earth or the Moon", §6.4
"Calculated paths", §6.5, §6.6 as changed on 2026-12-21, §7 stage 3 "Moon" and the Moon of stage 4, moved here by the owner)
**Facts behind this plan:** `docs/research/2026-12-21-moon-sources.md`, with the full notes `2026-12-21-apollo-trajectory-notes.md` and `2026-12-21-change-trajectory-notes.md`

---

# For the owner: what you would get

**Seventeen missions,** under a new heading "The Moon", first in the list, by launch date. Built in three parts; each part ends with you trying it, and nothing of a later part is
started before you say so.

**Part 1, tracked by the space agencies (solid lines):**
- **Artemis I (2022).** Orion without crew, out past the Moon into a wide orbit around it, and back.
- **Artemis II (April 2026).** Four astronauts around the far side of the Moon and home: the farthest any people have been from Earth.
- **Chandrayaan-3 (2023).** India's lander Vikram comes down near the south pole. Its propulsion module stays in orbit, then goes back to Earth orbit. Two buttons.
- **GRAIL (2011–2012).** Twin craft, Ebb and Flow, flying one behind the other 50 km above the Moon for a year to map its gravity, until they were flown into a mountain. Two buttons.
- **Then the measurement for you:** how far off a path is when worked out from published moments by gravity, tested on these tracked missions. You approve a number, or not,
  before any Apollo or Chang'e mission is built.

**Part 2, Apollo (calculated, dashed, except where tracked):**
- **Apollo 8** (the first people around the Moon), **10** (the rehearsal down to 15 km), **11** to **17** (the six landings, and 13, the one that turned back).
- Each has its command module and its lunar module as craft you can follow. The lunar module lands, its upper part lifts off and docks with the command module again.

**Part 3, Chang'e (calculated, dashed):** **Chang'e 3** and **4** (the first landing on the far side), **5** and **6** (samples brought home, 6 from the far side).

## What is solid and what is dashed

Solid means the path was fitted to real tracking.

| Mission | Solid | Dashed |
|---|---|---|
| Artemis I | From about two hours after launch to the return: NASA's "as flown" path | The last minutes down to the sea, if the file ends before the splashdown |
| Artemis II | From Orion's separation from its upper stage (3 h 24 min after launch) to the return | Joins between the navigation team's solutions, where they are more than 1 km apart |
| Chandrayaan-3 | The whole path of both craft, ISRO's and JPL's navigation | Joins, as above |
| GRAIL | All of both craft | Joins, as above |
| Apollo | Apollo 15's command module for the two days NAIF has, around the Moon | Everything else: worked out by gravity from the mission reports' tables |
| Chang'e | Nothing | Everything: fitted to published times and orbit sizes |

## Choices I made (change any)

1. **Seen from Earth.** A Moon mission is drawn as seen from Earth: the whole path shows the loops out to the Moon and back, not a smear along Earth's path round the Sun. Near the
   Moon (within 66,000 km, about where the Moon's pull wins) the path is stored and drawn from the Moon. Other missions are not changed.
2. **The Moon is shown** during a Moon mission even when "Moons" is switched off, and goes back to your setting when you leave.
3. **The time lapse at the Moon.** GRAIL went round every 113 minutes and Apollo every 2 hours. As at the planets, when a trip round would take less than 4 seconds the marker rests on
   its orbit and a note says so.
4. **The clock after a landing on the Moon** stops a day later, as after a splashdown, not a whole lunar day (29.5 days) later as on Mars.
5. **Chandrayaan-3's main craft is the lander Vikram;** the propulsion module is the second craft, moving with it until they parted on August 17, 2023.
6. **Apollo's craft.** The command module is the main craft. The lunar module rides with it until they part, and lands; its lower part stays. Its upper part is a third craft from
   lift-off: it docks with the command module, and after it is cast off it goes on to where it ended (it was crashed into the Moon on Apollo 12 and 14 to 17; Apollo 11's was left
   in orbit, and Apollo 10's went round the Sun). Apollo 13's two craft stayed joined all the way and are one.
7. **How Apollo's path is worked out.** Each row of a mission report's table (time, place, height, speed and direction) is a starting point. From it the path follows the pull of
   Earth, the Moon (with its uneven gravity, as GRAIL measured it) and the Sun until the next row, and back from the next row; the two meet in the middle, and the gap there is that
   piece's error. Burns join one row to the next smoothly. The way down to the landing site and up from it are smooth curves through the published moments, and say so.
8. **Chang'e's path** is fitted to published times and orbit sizes. Where the tilt of an orbit is not published, it is chosen so that the orbit passes over the landing site at the
   landing time, and the panel says that it is assumed.
9. **Left out:** the Saturn V third stages, Apollo 15's and 16's small subsatellites, the moon cars, the rovers Yutu and Pragyan, the Chinese relay craft Queqiao, the later travels
   of the Chang'e 5 and 6 orbiters, and Artemis's small cubesats. LRO, LADEE, SLIM, CAPSTONE and the others JPL has could follow later.

## Events

Times are UTC. ✓ = read today from a file or a page (Horizons' notes; NASA's "Apollo by the Numbers", SP-4029, for Apollo). **All others are from memory and are checked against the
agency's page in their task.**

| Artemis I | |
|---|---|
| 2022-11-16 06:47:44 ✓ | Launch |
| 2022-11-16 08:17 ✓ | Toward the Moon (trans-lunar injection, launch + 1 h 29 min 27 s) |
| 2022-11-21 12:58 ✓ | Past the Moon, about 130 km above it (1,868 km from its center) |
| 2022-11-25 | Into the distant retrograde orbit |
| 2022-11-28 | Farthest from Earth, about 432,000 km |
| 2022-12-01 | Out of that orbit |
| 2022-12-05 16:45 ✓ | Past the Moon again (1,867 km from its center) |
| 2022-12-11 17:40:30 ✓ | Splashdown off Baja California |

| Artemis II | |
|---|---|
| 2026-04-01 22:35:12 ✓ | Launch, with Reid Wiseman, Victor Glover, Christina Koch and Jeremy Hansen |
| 2026-04-02 23:49 ✓ | Toward the Moon (5 min 55 s burn) |
| 2026-04-06 23:01 ✓ | Around the far side, 8,282 km from the Moon's center |
| 2026-04-06 23:05 ✓ | Farthest from Earth: 413,146 km |
| 2026-04-10 23:53 ✓ | Into the air, 122 km up |
| 2026-04-11 00:07 ✓ | Splashdown off Baja California |

| Chandrayaan-3 | Craft | |
|---|---|---|
| 2023-07-14 09:05 ✓ | Both | Launch, into an Earth orbit 170 × 36,500 km |
| 2023-08-01 | Both | Toward the Moon |
| 2023-08-05 | Both | Into orbit around the Moon |
| 2023-08-17 | Vikram | The two part |
| 2023-08-23 12:32 ✓ | Vikram | Lands at 69.373°S, 32.319°E, "Shiv Shakti Point" |
| 2023-09-03 | Vikram | A hop of about 40 cm |
| 2023-11-10 ✓ | Module | Leaves the Moon for Earth orbit |

| GRAIL | |
|---|---|
| 2011-09-10 13:08 | Launch, both on one rocket |
| 2011-12-31 / 2012-01-01 | Ebb, then Flow, into orbit |
| 2012-03-01 | Mapping begins |
| 2012-12-17 22:28:48 / 22:29:17 ✓ | Ebb, then Flow, strike a mountain near the north pole |

| Apollo ✓ (SP-4029) | Launch | Landing | Lift-off | Splashdown |
|---|---|---|---|---|
| 8 | 1968-12-21 12:51 | — (10 orbits) | — | 1968-12-27 15:51:42 |
| 10 | 1969-05-18 16:49 | — (down to about 15 km) | — | 1969-05-26 16:52:23 |
| 11 | 1969-07-16 13:32 | 1969-07-20 20:17:39 | 1969-07-21 17:54:00 | 1969-07-24 16:50:35 |
| 12 | 1969-11-14 16:22 | 1969-11-19 06:54:36 | 1969-11-20 14:25:47 | 1969-11-24 20:58:25 |
| 13 | 1970-04-11 19:13 | — (turned back) | — | 1970-04-17 18:07:41 |
| 14 | 1971-01-31 21:03:02 | 1971-02-05 09:18:11 | 1971-02-06 18:48:42 | 1971-02-09 21:05:00 |
| 15 | 1971-07-26 13:34 | 1971-07-30 22:16:29 | 1971-08-02 17:11:23 | 1971-08-07 20:45:53 |
| 16 | 1972-04-16 17:54 | 1972-04-21 02:23:35 | 1972-04-24 01:25:47 | 1972-04-27 19:45:05 |
| 17 | 1972-12-07 05:33 | 1972-12-11 19:54:58 | 1972-12-14 22:54:37 | 1972-12-19 19:24:59 |

| Chang'e (from Wikipedia and search summaries; all to be checked) | Launch | Landing | Home |
|---|---|---|---|
| 3 | 2013-12-01 17:30 | 2013-12-14 13:11, Sinus Iridum | — |
| 4 | 2018-12-07 18:23 | 2019-01-03 02:26, Von Kármán crater, far side | — |
| 5 | 2020-11-23 20:30 | 2020-12-01 15:11, Oceanus Procellarum | 2020-12-16, Inner Mongolia |
| 6 | 2024-05-03 09:27 | 2024-06-01 22:23, Apollo basin, far side | 2024-06-25 06:07, Inner Mongolia |

**Downloads:** about 0.5 GB into the tools' cache (Horizons samples, the mission reports, a GRAIL gravity field, NAIF's planet and Moon files). The whole group adds at most 8 MB,
keeping all the data under 30 MB compressed.

## What could go wrong

- **The error of the worked-out paths may be large.** The tables give heights to 0.1 nautical mile and angles to 0.01°; over a day that may grow to tens of km. If it is worse than
  you would accept, Apollo is drawn only near the published moments, or not at all: your choice after part 1.
- **The reports' Moon map of 1969 is not today's.** Their longitudes on the Moon may be off by up to a few km from today's. The gap where two pieces meet will show it.
- **Chang'e's published figures disagree** with each other by minutes, once by two hours. Part 3 first checks them against China's own pages.

**How I would build it:** by myself, one task after another, with one fresh reviewer at the end of each part, as for the asteroids and the comet.

---

## Global Constraints

- Work on the local branch `missions-moon` in `C:\repos\SolarSystem3D`, from main 0178399 (plus the local commit de39347). Commit locally; **never push, merge or tag** without the
  owner's OK. **No change to AstroCore or GlobeCore.**
- **Parts in order, each stopped for the owner:** part 2 starts only after the owner has tried part 1 and approved the error limit of Task 5; part 3 only after part 2 is tried.
- **Solid line = fitted to real tracking. Dashed = anything else.** A file whose notes do not say how it was made is dashed.
- Accuracy against a tracked source: 1 km everywhere. A worked-out path meets its tracked neighbor within 1 km, eased over at most a day. Worked-out paths keep within the limits
  the owner approves after Task 5, and every piece's own gap is recorded in its credits file.
- Every distance in a message is the path's own, to three figures at most, and within 1% of the published one. Where it is not, the message uses the path's and the disagreement goes
  to `docs/research/scientific-inconsistencies.md`. Every landing site is within 1 km of LRO's measured place.
- The twenty-six missions in the app keep working exactly as now, except the list of missions. Every existing test passes; a test changes only where this plan names it.
- **Nothing flickers:** no marker or line goes round faster than once in 4 real seconds, on Auto or at any speed chosen by hand. No frame speeds up the clock more than 3 times.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline. English beside any
  foreign name or quoted text.
- **Speed:** the app's own work for a frame while riding along is at most 1.5 times Voyager 2's cruise in the same harness in a Release build, 95% of frames under 13 ms; a whole
  path appears within 0.5 s. Nothing after the first second of a mission stalls the window for over 0.1 s.
- Size: the new `.paths` files at most 8 MB compressed for the whole group; all planet and mission data under 30 MB compressed.
- Pictures only from the app's own `--snapshot`. No screen capture. At most 10 launches in a row. Tests stay off the screen and take no focus; any test of motion runs at 60 pictures
  a second as well as 30.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details. Any command given to the owner to start the app uses `explorer.exe`.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Crossing the line where a path changes from Earth's center to the Moon's** (66,000 km), in the mission view, Ride along and the whole path, forward and back, on Auto and by
   hand: no jump of the marker, the line or the camera. Pinned in Task 1.
2. **Leaving a Moon mission** for another mission or for Explore: the Moon's visibility goes back to the owner's own setting, and every other mission is drawn from the Sun as
   before. Pinned in Task 1.
3. **A lander on the turning Moon,** seen from Earth for two weeks, and Chandrayaan-3's hop: the marker stays within 1 km of the site, in the Moon's own frame. Pinned in Task 2.
4. **The time lapse at the Moon at a speed chosen by hand** ("1 hour / s" with GRAIL's 113-minute and Apollo's 2-hour orbits), at 30 and 60 pictures a second. Pinned in Task 4.
5. **Docking:** following the upper part of a lunar module, the view passes to the command module at the docking without a jump; following the command module, nothing changes.
   Pinned in Task 7.

---

# Part 1: the Moon, and the four tracked missions

### Task 1: Artemis I, seen from Earth

**Files:** Create `tools/missions/build_moon_paths.py` (fetch, inspect, build, reference, check; one step per mission, on the helpers of `small_worlds.py`),
`Data/Embedded/Missions/artemis1.paths`, `ARTEMIS1-CREDITS.md`, `tests/SolarSystem3D.Tests/Data/Missions/artemis1-reference.json`, `ArtemisOneTests.cs`. Modify
`MissionCatalog.cs`, `PathLines.cs`, `MissionLine.cs`, `MissionSession.cs`, `PathExtent.cs`, `MissionFacts.cs`; App: `MissionsViewModel.cs` (`GroupOrder`), `SceneController.cs`
(the Moon shown); the list tests (`MissionCatalogTests`, `MissionTextTests`, `MissionWindowTests`, `OuterFiveWindowTests`).

| From | Source | Center | Label |
|---|---|---|---|
| 2022-11-16 08:46 TDB | Horizons -1023 | 399 beyond 66,000 km of the Moon, 301 within | Tracked |
| the file's end to the splashdown | worked out, as in Task 5 if ready, else a straight fall along the last speed | 399 | Calculated |

**Interfaces — Produces:** `Mission.AroundEarth` (true when every piece of every craft is centered on 399 or 301); `MissionSession.FrameFor` gives Earth, not the Sun, for such a
mission's far view; `PathLines` draws a 301 piece in Earth's frame by adding the app's Moon at each point's time; `PathExtent` frames such a path at its own size; the Moon is
shown during such a mission whatever the "Moons" switch says; a main craft may land on Earth (a splashdown).

- [ ] **Step 1:** build the data. Find NASA's published splashdown place; if none, the path ends at the file's last point and the message says where it came down, with no site.
- [ ] **Step 2: Failing tests:** `ArtemisOneMatchesItsSource` (1 km); `PassesTheMoonAsMeasured` (1,868 and 1,867 km, 1%); `IsDrawnAsSeenFromEarth` (the whole path's points all
  lie within 500,000 km of Earth in the frame used); `NoJumpWhereTheCenterChanges` (marker and line within 10 km either side of each 399/301 change, every view, forward and back);
  `TheMoonIsShownAndThenRestored` (switch off, open Artemis I: shown; leave: off again); `OtherMissionsAreStillSeenFromTheSun` (each of the 26); the group "The Moon" first; search
  ("artemis", "moon", "orion", "2022").
- [ ] **Step 3:** the code and the mission, with its events. **Step 4:** run everything; pictures at each event and of the whole path. **Step 5: Commit** "Artemis I: Orion around the
  Moon, seen from Earth".

### Task 2: Chandrayaan-3, and the Moon as ground

**Files:** Create `chandrayaan3.paths`, `CHANDRAYAAN3-CREDITS.md`, `chandrayaan3-reference.json`, `ChandrayaanThreeTests.cs`. Modify `GroundFacts.cs` (the Moon: a solar day of
29.53 days, no air, a near-ground height), `LandingSite.cs` (`LandingSites.Vikram`, kept out of `LandingSites.All`, which is Mars's), `LandingView.cs` (a body with no air: the
way down begins at the descent's first event), `MissionPace.cs` (the clock stops a day after a landing on the Moon), `MissionFacts.cs` (the wording "one lunar day, 29.5 Earth
days"), the catalog, the tool, the list tests.

| From | Source | Center | Label |
|---|---|---|---|
| 2023-07-14 09:25 TDB | Horizons -158 (Vikram) and -169 (module), chained | 399, then 301 within 66,000 km | Tracked |
| 2023-08-23 12:32 | Vikram on the ground at LRO's place | 301 | (landed) |
| to 2023-11-10 07:00 | Horizons -169 | 301, then 399 | Tracked |

- [ ] **Step 1:** build the data. Check the events marked unchecked against ISRO's pages. Find LRO's measured place of Vikram (LROC); use it if found, else Horizons' 69.373°S,
  32.319°E, and say which.
- [ ] **Step 2: Failing tests:** `ChandrayaanThreeMatchesItsSource`; `VikramLandsWithinAKilometerOfItsSite`; `VikramStaysOnTheGroundForTwoWeeks` (within 1 km in the Moon's frame,
  stepped by an hour, seen from Earth); `TheHopMovesItLessThanAMeter` (if the data shows the hop; else the message alone tells it); `TheClockStopsADayAfterTheLanding`;
  `TheModuleGoesBackToEarth`; both buttons; search ("chandrayaan", "vikram", "india", "2023").
- [ ] **Step 3:** the code and the mission. **Step 4:** run everything; pictures at each event, of the landing from the side and of the whole path. **Step 5: Commit**
  "Chandrayaan-3: India lands near the south pole of the Moon".

### Task 3: Artemis II

**Files:** Create `artemis2.paths`, `ARTEMIS2-CREDITS.md`, `artemis2-reference.json`, `ArtemisTwoTests.cs`. Modify the catalog, the tool, the list tests.

| From | Source | Center | Label |
|---|---|---|---|
| 2026-04-02 01:59 TDB | Horizons -1024: 15 solutions, joined where they meet (as Akatsuki's, `Sliced`) | 399, 301 near the Moon | Tracked; joins over 1 km Calculated |
| the file's end to the splashdown | as Task 1 | 399 | Calculated |

- [ ] **Step 1:** build the data. Measure every seam between solutions; read the notes of "NoBurn_Orion_OEM_20260404_2046" (a forecast without a burn is dashed).
- [ ] **Step 2: Failing tests:** `ArtemisTwoMatchesItsSource`; `GoesRoundTheFarSideAsPublished` (8,282 km, 1%); `FarthestFromEarthAsPublished` (413,146 km, 1%); the crew named
  in the first message; search ("artemis", "integrity", "crew", "2026").
- [ ] **Step 3:** the mission. **Step 4:** run everything; pictures. **Step 5: Commit** "Artemis II: four people around the far side of the Moon".

### Task 4: GRAIL, and the time lapse at the Moon

**Files:** Create `grail.paths`, `GRAIL-CREDITS.md`, `grail-reference.json`, `GrailTests.cs`. Modify `MissionPace.cs` (`Planets` gains "301": long stays, tight stays, the cap on
speed in orbit, the time lapse, every n-th orbit), `MissionFacts.cs` ("circles the Moon"), the catalog, the tool, the list tests; `ThousandsOfOrbitsTests`, `TimeLapseTests`.

| From | Source | Center | Label |
|---|---|---|---|
| 2011-09-10 | Horizons -177 (Ebb) and -181 (Flow); Flow rides with Ebb until both files begin | 399 (through the Sun-Earth L1 point), 301 near the Moon | Tracked |
| to 2012-12-17 22:28:48 / 22:29:17 UTC | the impact sites of Horizons' notes | 301 | Tracked |

- [ ] **Step 1:** build the data; measure its size (expected 2 to 3 MB; if over 4 MB, stop and ask).
- [ ] **Step 2: Failing tests:** `GrailMatchesItsSource`; `TheyStrikeWhereJplSays` (each within 1 km of its site); `NothingGoesRoundFasterThanOnceInFourSecondsAroundTheMoon` (on
  Auto and at each speed by hand, 30 and 60 pictures a second, GRAIL and a made-up 2-hour orbit); `TheWholePathDrawsEveryNthOrbit` (the note, within 0.5 s); the 26 missions'
  stays as they were; both buttons; search ("grail", "ebb", "flow", "gravity").
- [ ] **Step 3:** the code and the mission. **Step 4:** run everything; pictures. **Step 5: Commit** "GRAIL: Ebb and Flow map the Moon's gravity".

### Task 5: The gravity tool, and its error

**Files:** Create `tools/missions/moon_gravity.py` and `tools/missions/moon-method.json` (the measurements); `docs/superpowers/plans/2026-12-21-moon-method-results.md` (for the
owner). Modify `tools/missions/README.md`.

**Interfaces — Produces:** `moon_gravity.follow(t0, state, t1, center)` moves a position and speed (km, km/s, J2000, from 399 or 301) to another time, forward or back. Forces: Earth
with J2 to J4; the Moon with a GRAIL gravity field to degree and order 50 (from the PDS Geosciences node; the task names the file) in NAIF's `MOON_PA` frame; the Sun. Places of
Earth, Moon and Sun from DE440. Steps of fourth-order Runge-Kutta as in `build_mars_paths.fall`, small enough that halving them moves the end less than 10 m. Used by parts 2 and 3.
`moon_gravity.from_table(row, body, landing_radius_km)` turns a report row (time, latitude, longitude, height in nautical miles, speed in ft/s, angle to the horizon, heading) into a
state, using the body's frame of the date (`IAU_EARTH`, `MOON_ME`); its assumptions are written in its notes.

- [ ] **Step 1: Failing tests** (`tools/missions/test_moon_gravity.py`, run with the venv's python): a circular orbit about a lone point mass closes on itself within 10 m after ten
  turns; `follow` there and back returns within 10 m; `from_table` gives Apollo 11's trans-lunar injection row the published speed and height exactly.
- [ ] **Step 2:** the tool. **Step 3: measure,** each written to `moon-method.json`:
  - **A. From a tracked state:** start at a tracked place and speed and follow for 1 hour, 6 hours, 1 day and 2 days, without a burn in between: Artemis II out to the Moon and back,
    Chandrayaan-3 at 100 km, GRAIL at 50 km, and Apollo 15's command module at 110 km (NAIF's two days). The distance from the tracked path at each time.
  - **B. The rounding of the tables:** move each number of an Apollo row by its last printed digit and follow; the spread at the next row.
  - **C. Apollo from row to row:** for every pair of rows of Apollo 11's and Apollo 13's tables with no burn between them, follow from each to the other: the gap where they meet,
    and the time. This is the real case of part 2.
  - **D. Chang'e's way, tried on a tracked mission:** build Chandrayaan-3's time around the Moon from what ISRO published (times and orbit sizes only), as part 3 would, and compare
    with the tracked path.
- [ ] **Step 4:** write the results page: for each of A to D, the error after an hour, a day and two days, in km, in plain words, and the limits I propose for Apollo (around the
  Moon, and between Earth and Moon) and for Chang'e. **Step 5: Commit** "A gravity tool for the Moon missions, and its error".

### Task 6: Part 1, documents and last checks

- [ ] **Step 1:** README (thirty missions, the Moon paragraph, the data table, the accuracy paragraph, credits, the snapshot ids); `tools/missions/README.md`; the research page's
  "Found while building"; inconsistencies; the spec's status line.
- [ ] **Step 2:** all suites; the timed tests; the play-through of every mission, one process each, Release; the size of the data. **Step 3:** one fresh reviewer of the whole part;
  fix the Critical and Important in one pass. **Step 4:** results page `docs/superpowers/plans/<date>-missions-stage3d1-results.md`, opened for the owner. **Step 5: Commit**
  "Stage 3D part 1 results". **STOP:** the owner tries part 1 and decides the limits of Task 5.

---

# Part 2: Apollo (only after the owner's yes)

### Task 7: Lifting off and docking

**Files:** Modify `MissionCraft.cs` (`StartsOn`: a craft that begins on the ground at a site and time; `DocksWith`: a craft whose path ends at another craft, after which the
view follows that one), `MissionSession.cs`, `Spacecraft.cs`, `LandingView.cs` (two craft at one site: the one that stays and the one that leaves; no `Single` on the site),
`MissionController.cs`. Tests: a made-up mission with a lander, an ascent stage and an orbiter in `MissionSceneTests.cs`, `MissionWindowTests.cs`.

- [ ] **Step 1: Failing tests:** `AnAscentStageLiftsOffFromTheLandersPlace`; `FollowingTheAscentStageTheViewPassesToTheOrbiterAtDocking` (no jump of over 1 km of the camera's
  aim, 30 and 60 pictures a second); `FollowingTheOrbiterNothingChangesAtDocking`; `TheDescentStageStays`; every mission of parts 1 and before unchanged.
- [ ] **Step 2:** the code. **Step 3:** run everything. **Step 4: Commit** "Craft that lift off and dock".

### Task 8: The Apollo tool, and Apollo 8

**Files:** Create `tools/missions/build_apollo_paths.py` and `tools/missions/apollo/apollo08.json` (each table row as printed, with its page and how it was read; an entry checked
by eye against the page image is marked so), `apollo8.paths`, `APOLLO8-CREDITS.md`, `ApolloEightTests.cs`. Modify the catalog, the list tests.

**Interfaces — Produces:** `build_apollo_paths.py` builds a mission from its json: coasts by `moon_gravity.follow` from each row and back from the next, met in the middle; burns as
smooth joins from ignition row to cutoff row; Earth orbit from insertion to the injection; the launch and the way down at Earth as smooth dashed curves to the published
splashdown place; every meeting gap written to the credits. A gap over the approved limit stops the build with the row named, so that a misread digit is found, not hidden.

- [ ] **Step 1:** transcribe the rows (Table 5-II of the report); check each against the page image; build. **Step 2: Failing tests:** the gaps within the approved limits; the ten
  orbits and their sizes (168.5 × 60.0, then 60.7 × 59.7 nautical miles, 1%); the events; "Earthrise" on December 24 in the messages (its time checked against NASA's page); search. **Step 3:** the mission. **Step 4:**
  run everything; pictures. **Step 5: Commit** "Apollo 8: the first people around the Moon".

### Tasks 9 to 13: the other Apollo missions

Each as Task 8, with its own json, paths, credits and tests (`MatchesItsTable` within the approved limits, its orbit sizes and revolutions from SP-4029 within 1%, its landing within
1 km of LRO's place, its events, search), one commit each:

- **Task 9: Apollo 10** — Snoopy down to about 15 km and back; its upper part sent round the Sun (Horizons -399101: if its notes say how it was made, use it as they say).
- **Task 10: Apollo 11** — the first landing. The descent from PDI (102:33:05) to the site, the 21 hours on the ground, the lift-off and docking; the upper part left in orbit
  (the path ends where the report stops following it, and the message says so).
- **Task 11: Apollo 12 and 14** — landings, the upper parts crashed into the Moon (Apollo 12's at 3.94°S, 21.20°W, from its table; Apollo 14's from the report or LRO).
- **Task 12: Apollo 13** — one craft; the free return, the burn two hours past the Moon, the course corrections, and the lunar module cast off before entry.
- **Task 13: Apollo 15, 16 and 17** — the long stays. Apollo 15's command module solid for NAIF's two days (its joins within 1 km); ESA's `apollo_gray_cowell.bsp` used only as a
  check, as its notes do not say how it was made.

### Task 14: Part 2, documents and last checks

As Task 6, with the results page `<date>-missions-stage3d2-results.md`. **STOP:** the owner tries part 2.

---

# Part 3: Chang'e (only after the owner's yes)

### Task 15: China's own figures, and Chang'e 3 and 4

**Files:** Create `tools/missions/build_change_paths.py`, `tools/missions/change/change3.json` and `change4.json` (each figure with its page; Chinese text with English beside),
`change3.paths`, `change4.paths`, their credits and tests.

- [ ] **Step 1:** check every figure of the Chang'e notes against CNSA's, Xinhua's or the mission papers' own pages; where they disagree, the primary page wins and the disagreement
  goes to the inconsistencies list. **Step 2:** build each path by `moon_gravity`: from launch to the published orbit sizes and times, the tilt chosen to pass over the landing site
  where it is not published, the descent to LRO's place. **Step 3: Failing tests:** orbit sizes within 1%, landing within 1 km, events, search ("chang'e", "change", "china",
  "far side"). **Step 4:** run everything; pictures. **Step 5: Commit** "Chang'e 3 and 4: China on the Moon, and the first landing on the far side".

### Task 16: Chang'e 5 and 6

As Task 15, with the lift-off, the docking in lunar orbit, the return and the skip into Earth's air, using Task 7. One commit each.

### Task 17: Part 3, documents and last checks

As Task 6, with the results page `<date>-missions-stage3d3-results.md`. **STOP:** the owner tries part 3.
