# Missions Stage 4: the Early Planet Missions Implementation Plan

**Status:** approved 2026-12-23. Part 1 is built, tried by the owner and on GitHub. Part 2 is built, tried by the owner and on GitHub (2026-12-23). Part 3 is built, tried by the owner and on GitHub (2026-12-24). All three are released as v1.7.0. The results page of each part says where it differs from this plan.

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended here) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ride with ten missions of 1964 to 1986: the first to photograph Mars, the first two to work on its ground, five Soviet landers on Venus, and two that went to Venus and then to Halley's Comet.

**Architecture:** One new data tool follows a craft under the pull of the Sun and planets, starting from orbits that JPL printed, or from dates and places alone. Each mission is its own path file and catalog entry, as before. The app itself needs two new things: Venus as ground to land on, and Halley's Comet where it really was in 1986.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tools only.

**Spec:** `docs/superpowers/specs/2026-12-15-spacecraft-missions-design.md` (§5, §6.4 to §6.6, stage 4 of §7)
**Facts behind this plan:** `docs/research/2026-12-23-early-planets-sources.md`

---

# For the owner: what you would get

**Ten missions, in three parts.** Each part stops for you to try before the next begins. That makes 53 missions.

**Part 1, Mars**
- **Mariner 4 (1964).** The first close pictures of another planet, in July 1965. Included for a line in the TV program NOVA in 1977, which the owner
  remembered and found. It gets a message of its own, below.
- **Viking 1 and Viking 2 (1975).** The first long work on the ground of Mars. Buttons choose the orbiter or the lander.

**Part 2, the Veneras at Venus**
- **Venera 7 (1970).** The first landing on another planet that sent back data.
- **Venera 9 and 10 (1975).** The first pictures from the ground of another planet.
- **Venera 13 and 14 (1981).** The first color pictures from there. Venera 13 worked for 127 minutes in the heat.

**Part 3, Vega 1 and Vega 2 (1984).** A lander and a balloon each for Venus, and then on to **Halley's Comet** in March 1986.

## What I found, which changes the old design

The design said all ten would have to be worked out from dates. The archives have much more, and you were right to point me to the Russian side:

- **Vega at Venus:** a JPL paper of 1988 prints both orbits, worked out from Soviet tracking together with NASA's radio telescopes, good to 4 to 6 km.
- **Vega at Halley:** JPL has both paths at the comet. Followed back nine months with no course correction, both come within 400,000 km of Venus, Vega 2 less than a day early and Vega 1 three and a half days early; the known corrections make up the rest. So the flight to the comet, which the design left out, can be shown.
- **The Viking orbiters:** their real orbits, from tracking, for about two years each.
- **Mariner 4 and the Viking cruises:** JPL printed their orbits. There is a **misprint in the Mariner 4 table**: two decimal points slipped by one place in both columns. With them put back, it agrees with JPL's other table.
- **The Veneras:** no path was found anywhere. They are worked out from the dates and places. I tried that on eight craft with known paths: the worst was off by 0.14% of its path; your limit is 0.3%. It also gives the angle at which Venera 9, 10, 13 and 14 hit the air, within about 3° of the published angles.

## What is solid and what is dashed

Solid means fitted to real tracking.

| Craft | Solid | Dashed |
|---|---|---|
| Mariner 4 | The days around Mars | The cruise, from JPL's printed orbit |
| Viking orbiters | In orbit: Viking 1 to December 1978, Viking 2 to its end in July 1978 | The cruise and the first two days at Mars |
| Viking landers | | From the orbiter down to the ground |
| Venera 7, 9, 10, 13, 14 | | All of it |
| Vega 1 and 2 | The two weeks around Venus | The rest, with the comet |

## Choices I made (change any)

1. **The Vegas go on to Halley's Comet.** The design had left it out for lack of data. The comet is drawn where JPL has it in 1986, as a plain ball with no tail, as comet 67P is.
2. **Venera 9 and 10 in orbit are not drawn.** They were the first craft to orbit Venus. I found the size and tilt of their orbits, but not which way they point, and the rule is that no orbit is invented. The panel gives the figures and says "In orbit, orbit not drawn". **Changed while building part 2:** their flight controllers' own paper was found (NASA TM-75120), with both orbits in full, so they are drawn, dashed.
3. **The mother ships of Venera 13 and 14** flew past Venus. On which side was not found, so you follow the lander, and a message tells of the other.
4. **Vega's two balloons** drifted 11,600 km through the clouds of Venus in two days. They get a message, not a marker.
5. **Viking 1's orbiter** worked until August 1980. After December 1978 there are only scraps of its path, so the panel says "In orbit, orbit not drawn".
6. **Venus stays a plain ball** when a lander stands on it, as now. The first landing message says that **Feature names** shows Magellan's radar map.
7. **Landing places:** where sources disagree, I use NASA's history of 2018 and list the others. The Venera places are only known to about 150 km, and the panel says so.

## Events

From NASA's "Beyond Earth" (2018) and JPL's reports, read on December 23, 2026, unless marked. **Those marked ? are from memory or not settled, and are checked in their task.** Times are UTC.

| Mariner 4 | |
|---|---|
| 1964-11-28 14:22 | Launch |
| 1964-12-05 | Course correction |
| 1965-07-15 01:01 | Mars, 13,201 km from its center, about 9,810 km up. 21 pictures and part of a 22nd |
| 1965-08-02 ? | The pictures are in: the last of them has been sent to Earth |
| 1967-12 ? | Last contact |

**Mariner 4's two main messages:**

> **Mars** – Mariner 4 passes about 9,810 km above Mars and takes 21 pictures and part of a 22nd, the first ever taken close to another planet.

> **The pictures are in** – “Three centuries of observations, overturned by a handful of fuzzy pictures” (NOVA, 1977): craters like the Moon's, and no canals.

The quote is the narrator's, from "NOVA: The Red Planet" (WGBH Boston with the BBC, 1977), 14 minutes 8 seconds in. The owner found it
([YouTube](https://www.youtube.com/watch?v=6yTsNwmrMOY&t=857s)), and the computer-made transcript of the [Internet Archive's copy](https://archive.org/details/TheRedPlanet) has the
same words. The credits file names the program, the year and both links. Only this one sentence is quoted.

The facts hold: Galileo first turned a telescope on Mars in 1610, 355 years before; JPL's report of 1965 counts more than 70 craters and says "No clear evidence of
the famous Martian canals"; and NASA says that the craft flew over places where canals had been drawn. The pictures showed under 1% of Mars. In 1971 and 1972 Mariner 9 found volcanoes
and dry riverbeds, so that first picture of a Moon-like Mars was itself overturned.

| Viking 1 | Craft | |
|---|---|---|
| 1975-08-20 21:22 | Orbiter, with the lander | Launch |
| 1976-06-19 | | Into orbit around Mars |
| 1976-07-20 08:32 ? | Lander | Separates (one source says 08:51) |
| 1976-07-20 11:53 | Lander | Lands in Chryse Planitia |
| 1980-08 ? | Orbiter | Ends its work |
| 1982-11 ? | Lander | Last contact |

| Viking 2 | Craft | |
|---|---|---|
| 1975-09-09 18:39 | Orbiter, with the lander | Launch |
| 1976-08-07 | | Into orbit around Mars |
| 1976-09-03 20:19 ? | Lander | Separates |
| 1976-09-03 22:38 | Lander | Lands in Utopia Planitia |
| 1978-07-25 | Orbiter | Ends its work |
| 1980-04 ? | Lander | Last contact |

| Venera | Launch | Lander let go | Landing | Worked for |
|---|---|---|---|---|
| 7 | 1970-08-17 05:38 | 1970-12-15 04:59 | 1970-12-15 05:34 ? (or 05:37) | 23 minutes ? |
| 9 | 1975-06-08 02:38 | 1975-10-20 | 1975-10-22 05:13 | 53 minutes |
| 10 | 1975-06-14 03:01 | 1975-10-23 | 1975-10-25 05:17 | 65 minutes |
| 13 | 1981-10-30 06:04 | 1982-02-27 | 1982-03-01 03:57 | 127 minutes |
| 14 | 1981-11-04 05:31 | 1982-03-03 | 1982-03-05 07:00 | 57 minutes |

| Vega | Launch | Lander let go | Landing | Past Venus | Past Halley |
|---|---|---|---|---|---|
| 1 | 1984-12-15 09:16 | 1985-06-09 | 1985-06-11 03:03 | 1985-06-11 02:28, 39,100 km up | 1986-03-06 07:20, 8,890 km |
| 2 | 1984-12-21 09:14 | 1985-06-13 ? | 1985-06-15 03:01 | 1985-06-15 02:38, 24,500 km up | 1986-03-09 07:20, 8,030 km |

**Size:** I expect 3 to 7 MB more in the app, nearly all of it the Viking orbiters. The limit for all mission and planet data is 30 MB; about 20 is used.

## What could go wrong

- **Venera 7's landing place** does not fit the angle at which it came in: 49° worked out, 60 to 70° published. I keep the published place, and the panel says it is uncertain.
- **The Vegas between Venus and the comet.** Each corrected its course twice on the way. I know the days but not the sizes, so the path is made to fit both ends. It is dashed, and checked against the Russian file of Vega 1.
- **Halley's Comet** had to be found by the Vegas themselves. If JPL's comet of today and the comet in the file of 1994 differ, the craft pass at the published distance and I tell you by how much they differ.
- **The Russian institutes' own sites** (Keldysh and Lavochkin) could not be reached safely from here, so papers there may exist that I have not seen. If a path of a Venera turns up later, its file can be replaced without touching the rest.

**How I would build it:** by myself, one task after another, with one fresh reviewer at the end of each part.

---

## Global Constraints

- Work on the local branch `missions-early-planets` in `C:\repos\SolarSystem3D`, from main b923a3b. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore.**
- **Parts in order, each stopped for the owner to try.**
- **Solid line = fitted to real tracking. Dashed = anything else.** A file whose notes do not say how it was made is dashed.
- **No orbit is invented:** an orbit whose direction is not known is not drawn.
- Accuracy: 1 km against a tracked source within 100,000 km of a planet. A worked-out path between planets: at most 0.3% of its length, and the measured figure goes in its credits. Pieces meet within 1 km. No swing or step: `SteadyPathTests` covers every new craft.
- Every distance in a message is the path's own, to three figures at most, and within 1% of the published one. Where it is not, the message uses the path's and the disagreement goes to `docs/research/scientific-inconsistencies.md` (next number 130).
- The forty-three missions in the app keep working exactly as now, except the list of missions. Every existing test passes; a test changes only where this plan names it.
- **Nothing flickers:** no marker or line goes round faster than once in 4 real seconds, on Auto or at any speed chosen by hand. No frame speeds up the clock more than 3 times.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline. English beside any foreign name or quoted text.
- **Speed:** the app's own work for a frame while riding along is at most 1.5 times Voyager 2's cruise in the same harness in a Release build, 95% of frames under 13 ms; a whole path appears within 0.5 s. Speed tests run alone.
- Size: the new `.paths` files at most 7 MB compressed; all planet and mission data under 30 MB compressed.
- Tests run with `pwsh tools/Run-Tests.ps1` on several cores. Pictures only from the app's own `--snapshot`. No screen capture. At most 10 launches in a row.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details. Security certificates are never skipped to reach a site. Python that reads downloads runs with `-I`.
- Pages read from NASA's and JPL's reports are kept in `docs/research/early-planet-reports/` with an index of where each came from, as for Apollo. Copyrighted papers only in `private/`.
- Any command given to the owner to start the app uses `explorer.exe`.
- Commit messages end with `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.

## Review Focus

1. **A lander on Venus, watched for a year.** Venus turns backward, once in 243 days: the marker stays on its place, and the local time and the Sun's height run the right way. Pinned in Task 5.
2. **The button for a craft whose orbit is not drawn** (Venera 9 and 10, Viking 1 after 1978), pressed while riding, with the whole path on, and when stepping by a day both ways: no jump, no empty view, and a sentence that says why. Pinned in Tasks 3 and 5.
3. **Halley's Comet outside a Vega mission,** in Explore in 1986 and in 2061: exactly as now. Its better path is used only during the mission. Pinned in Task 7.
4. **Passing the comet at 79 km/s:** on Auto the pass must be slow enough to see, and at a speed chosen by hand the craft must not skip it without its message. Pinned in Task 8.
5. **Two Vikings at the same time:** the lander of one and the orbiter of the other never appear in each other's mission, though the dates overlap. Pinned in Task 3.

---

# Part 1: Mars

### Task 1: A path under the Sun and the planets

**Files:** Create `tools/missions/sun_gravity.py`, `tools/missions/test_sun_gravity.py`, `tools/missions/measure_sun_method.py`, `docs/research/early-planet-reports/README.md` with the pages read. Start from the scripts in `tools/missions/.cache/stage4-planning/py/`.

**Interfaces — Produces:**
- `fall(t0, state, t1) -> Path`: J2000, Sun-centered, km and km/s, under the Sun, Mercury to Saturn, Earth and the Moon (DE440); `Path.at(t)`.
- `orbit_state(center, rp, e, i, node, peri, t_peri, frame, t) -> state`: from printed elements.
- `between(center1, t1, center2, t2) -> state`: the ellipse from one planet to another by their dates.
- `join(path, start, end) -> Path`: the smallest change of speed at the known days of course corrections that makes both ends meet.
- `entry(planet, place, t, arrival_velocity) -> (speed, angle, Path)`: the way in to a landing place.

- [ ] **Step 1: Failing tests:** `test_viking_reaches_mars` (Table 4 of 78-38: within 20,000 and 60,000 km of Mars on the day of arrival); `test_mariner4_table_4_gives_table_3` (corrected decimal points: a within 0.2%, e within 0.0015, tilt within 0.01° before Mars); `test_mariner4_as_printed_does_not` (so that nobody "corrects" it back); `test_dates_alone_within_limit` (eight tracked craft, each under 0.3%); `test_entry_angles` (Venera 9, 10, 13, 14, Vega 1 and 2 within 4° of the published ones).
- [ ] **Step 2:** run `python -I -m pytest tools/missions/test_sun_gravity.py`; see them fail. **Step 3:** implement. **Step 4:** all pass; `measure_sun_method.py` writes `sun-method.json` with every number of the page of sources.
- [ ] **Step 5: Commit** "A tool for paths between the planets, measured on eight known craft".

### Task 2: Mariner 4

**Files:** Create `tools/missions/build_early_paths.py` (one step per mission: fetch, build, reference, check), `Data/Embedded/Missions/mariner4.paths`, `MARINER4-CREDITS.md`, `mariner4-reference.json`, `MarinerFourTests.cs`. Modify `MissionCatalog.cs`, `PathData.cs`, `tools/missions/README.md`, and the list tests (`MissionCatalogTests`, `MissionTextTests`, `MissionWindowTests`, `OuterFiveWindowTests`).

| From | Source | Center | Label |
|---|---|---|---|
| 1964-11-28, after the last burn | JPL's orbit past Mars followed back, joined to Earth at the correction of December 5 | 399, then 10 | Calculated |
| 1965-07-11 to 07-19 | TR 32-881, Table 4, decimal points corrected | 4 | Tracked |
| to the last contact, 1967-12 | the same orbit followed on | 10 | Calculated |

- [ ] **Step 1:** build the data. Settle the last contact, and the day the last picture came in (JPL's booklet EP-39 points to August 2), from a page of NASA.
- [ ] **Step 2: Failing tests:** `MarsIsPassedAsMeasured` (13,201 km from the center within 1%, 01:00:58 within a minute); `TheCruiseMatchesTableThree`; `StartsAtEarthOnLaunchDay`; `OnlyTheDaysAtMarsAreSolid`; `ThePicturesHaveTheirOwnMessage` (the two texts above, word for word); its events, the group "Mars" with Mariner 4 first, and search ("mariner", "mars", "1965", "canals", "craters").
- [ ] **Step 3:** the mission. **Step 4:** run everything; pictures at each event and of the whole path. **Step 5: Commit** "Mariner 4: the first close pictures of Mars".

### Task 3: Viking 1 and Viking 2

**Files:** Create `viking1.paths`, `viking2.paths`, two credits files, two reference files, `VikingTests.cs`. Modify the catalog, the tool, `LandingSite.cs` (`VikingOne`, `VikingTwo`), README, the list tests.

| Craft | From | Source | Center | Label |
|---|---|---|---|---|
| Orbiter (-27, -30) | launch | 78-38, Tables 3 and 4, joined to the arrival at the known course corrections | 399, 10 | Calculated |
| Orbiter | the burn at Mars to the first tracked place | the first tracked orbits followed back | 499 | Calculated |
| Orbiter | 1976-06-21 and 1976-08-07 | `vo1_rcon.bsp`, `vo2_rcon.bsp` | 499 | Tracked |
| Orbiter 1 | from 1978-12-26 to 1980-08 | none: "in orbit, orbit not drawn" | 499 | gap |
| Lander | the separation to the ground | worked out: leaves the orbiter's path, ends at the site | 499 | Calculated |
| Lander | after the landing | `vl1.bsp`, `vl2.bsp` | the ground | on the site |

The files hold Mars's system (4), not Mars (499): use the ephemeris they were made with, and shift by no more than Phobos's pull explains (under 1 km).

- [ ] **Step 1:** build the data; print the size. If the two are over 6 MB compressed, store the orbits at 100 m instead of 10 m and say so in the credits.
- [ ] **Step 2: Failing tests:** `TheOrbitersMatchTheirSource` (1 km, 200 dates each); `TheLandersStandOnTheirSites` (within 1 km for a Mars year); `TheLanderRidesUntilItIsLetGo`; `TheTwoVikingsDoNotMix`; `AfterDecember1978TheOrbitIsNotDrawn` (stepped by a day both ways); no flicker at any speed around Mars; events and search ("viking", "lander", "1976", "chryse", "utopia").
- [ ] **Step 3:** the missions. **Step 4:** run everything; pictures; the play-through of both in Release, alone. **Step 5: Commit** "Viking 1 and 2: two orbiters and two landers at Mars".

### Task 4: Part 1, documents and last checks

- [ ] README, the disagreements found (the misprint first), the spec's status, a results page with what was not checked.
- [ ] All tests on several cores; the play-throughs of the three new missions alone. One fresh review of the part, with the Review Focus. Fix what matters, each with a test that failed first.
- [ ] The Release build for the owner to try. **Stop.**

---

# Part 2: the Veneras

### Task 5: Venus as ground, and Venera 9 and 10

**Files:** Create `venera9.paths`, `venera10.paths`, credits, references, `VeneraTests.cs`. Modify `GroundFacts.cs` (Venus: a solar day of 116.75 Earth days, turning backward; thick air; a surface temperature note), `LandingSite.cs`, `LandingView.cs`, `MissionFacts.cs` ("In orbit, orbit not drawn", with the published size and tilt), `MissionPace.cs`, the catalog, the tool, README, the list tests.

| Craft | From | Source | Center | Label |
|---|---|---|---|---|
| Lander | launch | `between` Earth and Venus, by the dates | 399, 10 | Calculated |
| Lander | the last day | `entry` to the landing place | 299 | Calculated |
| Lander | after the landing | the published place | the ground | on the site |
| Orbiter | with the lander until it is let go, then the arrival | as above | 299 | Calculated |
| Orbiter | from the arrival to 1976 | none: "in orbit, orbit not drawn" | 299 | gap |

- [ ] **Step 1:** look once more for the direction of the two orbits, in the abstracts of the radio papers of Kolosov and Yakovlev. If one gives node and direction of the near point, the orbits are drawn, dashed. If not, the gap stays. Settle the day of arrival: October 22 and 25, by the Russian sources.
- [ ] **Step 2: Failing tests:** `TheLanderStaysOnItsPlaceAsVenusTurnsBackward` (a Venus day); `TheSunIsHighAtTheLanding` (54° and 59°, within 5°: the pictures were taken by daylight); `EntersAsPublished` (10.7 km/s; 20.5° and 23°, within 4°); `AnOrbiterThatIsNotDrawnSaysSo`; `EverythingIsDashed`; `ThePlaceIsCalledApproximate`; events and search ("venera", "venus", "soviet", "ussr", "1975").
- [ ] **Step 3:** the code and the missions. **Step 4:** run everything; pictures with and without Feature names. **Step 5: Commit** "Venera 9 and 10: the first pictures from the ground of Venus".

### Task 6: Venera 7, 13 and 14, and part 2's last checks

**Files:** Create `venera7.paths`, `venera13.paths`, `venera14.paths`, credits, references. Modify `VeneraTests.cs`, the catalog, the tool, README, the list tests.

- [ ] **Step 1:** build the data, each as the landers of Task 5. Settle Venera 7's landing time and Venera 14's date (March 5) from a second source each.
- [ ] **Step 2: Failing tests:** each lands at its place and time; Venera 13 and 14 enter at 18 to 21° within 4°; Venera 7's panel calls its place uncertain; the Sun is down at Venera 7's landing; the message of Venera 13 says its mother ship flew past and is not drawn; search ("venera 13", "color", "1982", "first landing").
- [ ] **Step 3:** the missions. **Step 4:** run everything; pictures; play-throughs of all five Veneras, alone.
- [ ] **Step 5:** documents, results page, one fresh review, fixes, as in Task 4. **Commit** "Venera 7, 13 and 14". The Release build for the owner. **Stop.**

---

# Part 3: Vega

### Task 7: Halley's Comet in 1986

**Files:** Modify `tools/missions/build_early_paths.py`, `MissionSmallBodies.cs`, `PathData.cs`. Create `halley.paths` (or its place in the Vega files, as comet 67P has in Rosetta's), `HalleyTests.cs`.

- [ ] **Step 1:** fetch 1P from JPL Horizons (the solution for 1986) for 1985-06 to 1986-06, and compare with body 1000036 in the Vega file at 10 dates; print the difference.
- [ ] **Step 2: Failing tests:** `HalleyIsWhereJplHasIt` (100 km, March 1986, during a Vega mission); `ExploreIsUnchanged` (outside the mission Halley is exactly where it is now, in 1986 and 2061); `ItsNameIsShown`.
- [ ] **Step 3:** implement as for comet 67P. **Step 4:** run everything. **Step 5: Commit** "Halley's Comet where it was in 1986".

### Task 8: Vega 1 and Vega 2

**Files:** Create `vega1.paths`, `vega2.paths`, credits, references, `VegaTests.cs`. Modify `LandingSite.cs`, the catalog, the tool, README, the list tests.

| Craft | From | Source | Center | Label |
|---|---|---|---|---|
| Vega (-66, -67) | launch | from Earth, joined to the orbit past Venus at the burn after the lander is let go | 399, 10 | Calculated |
| Vega | June 9 to 25 (1); June 13 to 29 (2) | JPL 42-93, Table 3; the frame found as in the page of sources | 299 | Tracked |
| Vega | to 1986-03-01 | `join` between the two, at the corrections of June 25 and 29, 1985, and February 10, 1986 (Vega 1) and its like for Vega 2 | 10 | Calculated |
| Vega | 1986-03-01 to 03-17 | NAIF, Don Yeomans | 10, and the comet when near | Calculated |
| Lander | let go, to the ground | `entry` to the landing place | 299 | Calculated |

- [ ] **Step 1:** build the data; read the days of the corrections in JPL TDA 42-87; print the size of the burns that `join` needs. A burn over 100 m/s means something is wrong: stop and find it.
- [ ] **Step 2: Failing tests:** `VenusIsPassedAsMeasured` (39,117 and 24,484 km up, 1%; 02:27:42 and 02:37:41, one minute); `HalleyIsPassedAsPublished` (8,890 and 8,030 km, 1%); `VegaOneAgreesWithTheRussianFile` (distance from the Sun within 0.002 AU, 10 dates); `OnlyTheWeeksAtVenusAreSolid`; `ThePassOfTheCometIsSlowEnoughToSee`; `NoMessageIsSkipped` at every speed; the landers at their places, at night; events and search ("vega", "halley", "comet", "balloon", "1986").
- [ ] **Step 3:** the missions, with the messages about the balloons. **Step 4:** run everything; pictures at Venus and at the comet; play-throughs alone. **Step 5: Commit** "Vega 1 and 2: Venus, and on to Halley's Comet".

### Task 9: Documents and last checks

- [ ] README (53 missions, the credits), the disagreements found, the spec's status and §7 (the flight to Halley is in), a results page with what was not checked.
- [ ] All tests on several cores. The play-through of all 53 missions in Release, alone. One fresh review of the whole branch; fixes, each with a test that failed first.
- [ ] The Release build for the owner to try. Nothing pushed.
