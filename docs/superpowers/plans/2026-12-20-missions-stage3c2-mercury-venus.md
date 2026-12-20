# Missions Stage 3C2: Mercury and Venus Implementation Plan

**Status:** approved by the owner on 2026-12-20 ("Build as planned").

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended here) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ride with five missions to the two inner planets: the first craft to reach another planet, the first to orbit Mercury, the newest one there with its two orbiters, the radar mapper of Venus, and the Japanese orbiter that got a second chance.

**Architecture:** No new kind of body this time. The groundwork is for craft that go round a planet every few hours, thousands of times: the time lapse of the small worlds is extended to them, and the whole path draws a choice of their orbits. Then each mission is its own path file and its own entry in the catalog, as before.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tools only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5, §6.3 to §6.6, stage 3 of §7: "Venus and Mercury: Mariner 2, MESSENGER, BepiColombo")
**Facts behind this plan:** `docs/research/2026-12-20-mercury-venus-sources.md`

---

# For the owner: what you would get

**Five missions,** under a new heading "Mercury and Venus", by launch date. You can stop after any of them.

- **Mariner 2 (1962).** The first craft to reach another planet. It passed Venus and found it far too hot for life.
- **Magellan (1989).** Four years around Venus, mapping it by radar through the clouds. The app's map of Venus, shown with **Feature names** on, is Magellan's. It was also the first craft to brake in a planet's air to lower its orbit, and at the end it was sent down into the air of Venus.
- **MESSENGER (2004).** Past Earth, Venus twice and Mercury three times, then four years around Mercury, the first craft to orbit it. At the end it struck Mercury.
- **Akatsuki (2010).** Japan's Venus orbiter. Its engine failed at Venus in 2010, and it went round the Sun for five years. In 2015 it got a second chance, and studied the clouds of Venus until 2024.
- **BepiColombo (2018).** Europe and Japan. Nine flybys of Earth, Venus and Mercury, then orbit around Mercury this November. On December 9 the Japanese orbiter, Mio, separated from the European one, MPO. Two buttons choose which one you follow.

## What is solid and what is dashed

Solid means the path was fitted to real tracking.

| Craft | Solid | Dashed |
|---|---|---|
| Mariner 2 | Near Venus, where it is fitted to the tracking | The cruise: worked backward from Venus with one course correction |
| Magellan | Its time around Venus, as far as the tapes could be read | The cruise from Earth: calculated, as no tracked path was found. The holes in the tapes: "in orbit, orbit not drawn" |
| MESSENGER | All of it, if the notes of its files say so; I expect that | |
| Akatsuki | To April 26, 2024 | After that, to August 2025: a preliminary solution and a forecast. Contact was lost in April 2024 |
| MPO | To December 14, 2026 | After that: the forecast, to April 2027 |
| Mio | Nothing yet | From the separation: ESA's forecast, made in May 2026, to December 2027 |

## Choices I made (change any)

1. **A time lapse at planets too.** Magellan went round Venus every 3¼ hours. At the speed that suits Cassini that is 37 times a second. So, as at the small worlds, when a trip round would take less than 4 seconds, the marker rests on its orbit and a note says so. Venus and Mercury turn slowly and are not held. **This also touches Cassini:** at the end of its mission its orbits took a week, and on Auto those now rest too, instead of passing in 1.4 seconds. Juno's do not change.
2. **Magellan's thousands of orbits.** Four years of 3¼-hour orbits would be about 14 MB by my estimate, more than all the other missions together (9.5 MB). I would keep the first cycle of mapping (eight months), the aerobraking, and the last weeks. In between the panel says that Magellan is in orbit, as for Dawn after 2018.
3. **The whole path of a long stay** draws every orbit up to 300 of them, and then only every second, fifth or tenth one, with a note saying which. MESSENGER's 4,000 orbits would otherwise take seconds to draw.
4. **Magellan's cruise is calculated:** an ellipse from Earth to its first tracked place at Venus, dashed, labeled "Calculated".
5. **The two ends.** MESSENGER struck Mercury, and Magellan burned up in the air of Venus. Their paths end there, as Cassini's ends in Saturn. MESSENGER's message says where it struck.
6. **Mio is a second craft,** carried by MPO until December 9, as Huygens rode on Cassini. Its path is dashed all the way.
7. **Venus's map:** during Magellan's mission, the first message says to turn on **Feature names** to see its radar map. Venus stays a plain ball without them, as now.
8. **Left out:** the transfer module that took BepiColombo to Mercury, and Venus Express, Parker Solar Probe and the Soviet landers (stage 4).

## Events

Times are at the spacecraft, UTC. Those marked ✓ are from a file or page read today. **All the others are from memory, and are checked against a page of the space agency in their task.**

| Mariner 2 | |
|---|---|
| 1962-08-27 06:53 ✓ | Launch |
| 1962-09-04 ✓ | Course correction |
| 1962-12-14 19:55 ✓ | Venus, about 35,000 km |
| 1963-01-03 | Last contact |

| Magellan | |
|---|---|
| 1989-05-04 | Launch from the Space Shuttle |
| 1990-08-10 | Into orbit around Venus |
| 1990-09-15 ✓ | The radar map begins |
| 1993-05-25 ✓ | Aerobraking begins, the first ever |
| 1994-10-12 | Down into the air of Venus |

| MESSENGER | |
|---|---|
| 2004-08-03 | Launch |
| 2005-08-02 ✓ | Earth |
| 2006-10-24 | Venus |
| 2007-06-05 | Venus again |
| 2008-01-14 | Mercury, the first flyby |
| 2008-10-06 | Mercury again |
| 2009-09-29 | Mercury, the third time |
| 2011-03-18 ✓ | Into orbit around Mercury |
| 2015-04-30 | Strikes Mercury |

| Akatsuki | |
|---|---|
| 2010-05-20 21:58 ✓ | Launch, with the solar sail IKAROS |
| 2010-12-06 23:49 ✓ | The engine fails at Venus: no orbit |
| 2015-12-07 ✓ | The second chance: into orbit |
| 2024-04 ✓ | Contact lost |

| BepiColombo | Craft | |
|---|---|---|
| 2018-10-20 01:45 ✓ | MPO, with Mio | Launch |
| 2020-04-10 04:25 ✓ | | Earth, 19,066 km |
| 2020-10-15 ✓ | | Venus |
| 2021-08-11 ✓ | | Venus again |
| 2021-10-01 ✓ | | Mercury, the first of six flybys |
| 2022-06-23 ✓, 2023-06-20 ✓, 2024-09-04 ✓, 2024-12-01 ✓ | | Mercury |
| 2025-01-08 ✓ | | Mercury, the sixth |
| 2026-11 ✓ | | Into orbit around Mercury |
| 2026-12-09 22:47 ✓ | Mio | Separates, 8,847 km above Mercury |

**Downloads:** about 1.5 GB from NASA's and ESA's archives into the tools' cache, which git ignores. Most of it is Magellan's tapes. At most 8 MB is added to the app.

## What could go wrong

- **Magellan's files** were made from tapes in 1996 against an old model of the planets. If Magellan's orbit sits off Venus by more than a few km, I will show you before moving anything.
- **MESSENGER's last orbits** dipped to a few km above the ground. Mercury in the app is a smooth ball; if the path goes under it, the end is lifted, as for the Mars landers, and the message says so.
- **The groundwork touches Cassini.** If you would rather keep Cassini's last orbits as they are, the time lapse can be limited to the new missions.

**How I would build it:** by myself, one task after another, with one fresh reviewer after the groundwork and one at the end, as for the asteroids and the comet.

---

## Global Constraints

- Work on the local branch `missions-mercury-venus` in `C:\repos\SolarSystem3D`, from main 619c017. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore.**
- **Solid line = fitted to real tracking. Dashed = anything else.** A file whose notes do not say how it was made is dashed.
- Accuracy against the source: 1 km within 100,000 km of a planet, 10,000 km in cruise. A calculated path meets its tracked neighbor within 1 km, eased over at most a day.
- Every distance in a message is the path's own, to three figures at most, and within 1% of the published one. Where it is not, the message uses the path's and the disagreement goes to `docs/research/scientific-inconsistencies.md`.
- The twenty-one missions in the app keep working exactly as now, except where this plan names it: the list of missions, and Cassini's shortest orbits resting in the time lapse. Every existing test passes; a test changes only where this plan names it.
- **Nothing flickers:** no marker or line of any mission goes round faster than once in 4 real seconds, on Auto or at any speed chosen by hand. No frame speeds up the clock more than 3 times.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline.
- **Speed:** the app's own work for a frame while riding along is at most 1.5 times Voyager 2's cruise in the same harness in a Release build, 95% of frames under 13 ms; the whole path of a stay of thousands of orbits appears within 0.5 s. Nothing after the first second of a mission stalls the window for over 0.1 s.
- Size: the new `.paths` files together at most 8 MB.
- Pictures only from the app's own `--snapshot`. No screen capture. At most 10 launches in a row. Tests stay off the screen and take no focus; any test of motion runs at 60 pictures a second as well as 30.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details. Any command given to the owner to start the app uses `explorer.exe`.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **A speed chosen by hand around a planet.** At "1 hour / s" Magellan goes round Venus once in 3.3 real seconds: the time lapse must hold there, and let go cleanly at "10 minutes / s". Pinned in Task 2.
2. **Akatsuki's five years around the Sun** after the failed burn: Venus is passed, not orbited, so no stay, no lapse and no Venus frame must catch that stretch. Pinned in Task 6.
3. **"Now" during BepiColombo,** after December 14: both craft are dashed, the button for each still works, and after the ends of the forecasts (April 2027 for MPO, December 2027 for Mio) each says why it is not shown. Pinned in Task 7.
4. **The whole path at Mercury** with MESSENGER's 4,000 orbits, and at Venus with Magellan's: no stall, and the note on which orbits are drawn. Pinned in Task 3.
5. **The holes in Magellan's tapes,** stepped across by an hour and by a day, forward and backward: "in orbit, orbit not drawn", and no jump of the camera. Pinned in Task 5.

---

### Task 1: Mariner 2

**Files:** Create `tools/missions/build_inner_paths.py` (one tool for the five missions, a step for each), `Data/Embedded/Missions/mariner2.paths`, `MARINER2-CREDITS.md`, `tests/SolarSystem3D.Tests/Data/Missions/mariner2-reference.json`, `tests/SolarSystem3D.Tests/MarinerTwoTests.cs`. Modify `MissionCatalog.cs`, `PathData.cs`, `tools/missions/README.md`, the list tests (`MissionCatalogTests`, `MissionWindowTests`, `MissionTextTests`).

| From | Source | Center | Label |
|---|---|---|---|
| 1962-08-27 07:20 | Horizons -2 | 399, then 10 | Calculated |
| about 1962-12-10 to 12-18 (where the fit is, by the file's notes) | Horizons -2 | 299 | Tracked |
| to 1963-01-01 | Horizons -2 | 10 | Calculated |

- [ ] **Step 1:** build the data. Find in Horizons' notes where the fit to the encounter data begins and ends; if they do not say, the window is the flyby's 8 days and the ledger says so.
- [ ] **Step 2: Failing tests:** `MarinerTwoMatchesItsSource`; `VenusIsPassedAsPublished` (distance from NASA's page, within 1%); its events, the group "Mercury and Venus", and search ("mariner", "venus", "1962").
- [ ] **Step 3:** the mission. **Step 4:** run everything; pictures at each event. **Step 5: Commit** "Mariner 2: the first craft to reach another planet".

### Task 2: A time lapse around a planet

**Files:** Modify `Missions/TimeLapse.cs`, `PathTrack.cs` (trips in a long stay, as in a small stay), `MissionPace.cs`, `Spacecraft.cs`; App: `SceneController.cs`. Tests: `TimeLapseTests.cs`, `MissionSceneTests.cs`, `SmallWorldSceneTests.cs`.

**Interfaces — Produces:** `PathTrack.TripAt(jd)` answers in a long stay around a planet too (`MissionPace.LongStays`); `TimeLapse.Advance` holds the craft there with `world: null`, so the planet itself is never held; the note says "Magellan circles Venus about every 3.3 hours: too fast to show".

- [ ] **Step 1: Failing tests,** on Cassini's last orbits (2017-06) and on a made-up planet with a 3-hour orbit:
  - `NothingGoesRoundFasterThanOnceInFourSecondsAroundAPlanet`: on Auto and at each speed by hand, 30 and 60 pictures a second.
  - `ThePlanetIsNotHeld`; `TheNoteNamesThePlanet`; `JunoIsAsBefore` (no lapse at any speed on Auto).
  - `TheViewDoesNotShakeInATimeLapse` with Cassini.
- [ ] **Step 2:** see them fail. **Step 3:** implement; the small worlds keep their behavior (their tests pass unchanged). **Step 4:** run everything.
- [ ] **Step 5: Commit** "A time lapse in short orbits around a planet".

### Task 3: Thousands of orbits

**Files:** Modify `Missions/LongStays.cs`, `StayLine.cs`, `PathExtent.cs`, `MissionLine.cs`; App: `MissionRenderer.cs`, `MissionsViewModel.cs` (the note). Tests: `MissionGeometryTests.cs`, `MissionSceneTests.cs`.

- **The whole path of a stay** draws every orbit if there are at most 300, else every n-th one with n in 2, 5, 10, 20 so that at most 300 are drawn, always with the one the craft is on. A note: "Every 10th of 4,012 orbits is drawn".
- **Riding along** draws the orbit the craft is on and the one before, as for Cassini now.

- [ ] **Step 1: Failing tests** on a made-up path of 4,000 orbits of 12 hours: `AtMostThreeHundredOrbitsAreDrawn`; `TheOneTheCraftIsOnIsAlwaysThere`; `TheNoteSaysWhichAreDrawn`; `TheWholePathAppearsWithinHalfASecond` (Release); Cassini's whole path exactly as now.
- [ ] **Step 2:** see them fail. **Step 3:** implement. **Step 4:** run everything. **Step 5:** one fresh review of Tasks 2 and 3; fix what matters, each with a test that failed first.
- [ ] **Step 6: Commit** "The whole path of thousands of orbits".

### Task 4: MESSENGER

**Files:** Create `messenger.paths`, `MESSENGER-CREDITS.md`, `messenger-reference.json`, `MessengerTests.cs`. Modify the catalog, the tool, README, list tests.

| From | Source | Center | Label |
|---|---|---|---|
| 2004-08-03 | NAIF `msgr_040803_150430_150430_od431sc_2.bsp` | 399, 10, 299 at Venus, 199 at the flybys | Tracked, if its label says so |
| 2011-03-18 | NAIF `msgr_*_recon_gsfc_1.bsp`, a year each | 199 | Tracked, if their labels say so |
| to the impact, 2015-04-30 | the last of them | 199 | as above |

- [ ] **Step 1:** build the data; read every label and comment and write in the credits what each says about how it was made. Find the size; if over 4 MB, store the orbit at 100 m instead of 10 m and say so.
- [ ] **Step 2: Failing tests:** `MessengerMatchesItsSource`; the flybys at their published distances; `ItEndsOnMercury` (the end within 1 km of the published place, the message names it); its events and search ("messenger", "mercury").
- [ ] **Step 3:** the mission. **Step 4:** run everything; pictures; the play-through of MESSENGER in Release, alone.
- [ ] **Step 5: Commit** "MESSENGER: four years around Mercury".

### Task 5: Magellan

**Files:** Create `magellan.paths`, `MAGELLAN-CREDITS.md`, `magellan-reference.json`, `MagellanTests.cs`. Modify the catalog, the tool, README, list tests.

| From | Source | Center | Label |
|---|---|---|---|
| 1989-05-05 (after the release from the Shuttle) | an ellipse from Earth to the first tracked place, worked out by the tool | 399, 10, 299 | Calculated |
| the first place in `PRECYCL1.BSP` | NAIF `MGN/kernels/spk/nav/` | 299 | Tracked |
| from the end of mapping cycle 1, 1991-05-16 | none: "in orbit, orbit not drawn" | 299 | gap |
| 1993-05-25 to 1993-08-16 | `AEROBRAK.BSP` | 299 | Tracked |
| the last weeks to the end | `CYCLE6.BSP` | 299 | Tracked |

- [ ] **Step 1:** build the data; print every hole in the tapes over 6 hours. Compare the orbit with `jplgrav_2006` on 10 dates; if they differ by over 1 km, the newer one is used and the ledger says why.
- [ ] **Step 2: Failing tests:** `MagellanMatchesItsSource`; `TheCruiseMeetsTheFirstTrackedPlace`; `AerobrakingLowersTheOrbit` (the period falls from about 3.2 h to about 1.6 h, by the path); `HolesSayInOrbit`, stepped by an hour and a day both ways; its events and search ("magellan", "radar", "aerobraking").
- [ ] **Step 3:** the mission; its first message names Feature names and the radar map. **Step 4:** run everything; pictures with and without Feature names; play-through alone.
- [ ] **Step 5: Commit** "Magellan: radar through the clouds of Venus".

### Task 6: Akatsuki

**Files:** Create `akatsuki.paths`, `AKATSUKI-CREDITS.md`, `akatsuki-reference.json`, `AkatsukiTests.cs`. Modify the catalog, the tool, README, list tests.

| From | Source | Center | Label |
|---|---|---|---|
| 2010-05-21 00:53 | Horizons -5 | 399, 10, 299 near Venus in 2010 and from 2015 | Tracked |
| 2024-04-26 | Horizons -5 | 299 | Predicted |
| to 2025-08-24 | Horizons -5 | 299 | Predicted |

- [ ] **Step 1:** build the data; check NAIF's `vco-v-spice-6-v1.0` against Horizons on 10 dates in orbit.
- [ ] **Step 2: Failing tests:** `AkatsukiMatchesItsSource`; `TheFirstTryOnlyPassesVenus` (no stay in 2010, no lapse, the frame back to the Sun within a few days); `TheSecondTryStays`; the facts after April 2024 say contact was lost; its events and search ("akatsuki", "japan", "planet-c").
- [ ] **Step 3:** the mission. **Step 4:** run everything; pictures; play-through alone. **Step 5: Commit** "Akatsuki: a second chance at Venus".

### Task 7: BepiColombo, with MPO and Mio

**Files:** Create `bepicolombo.paths`, `BEPICOLOMBO-CREDITS.md`, `bepicolombo-reference.json`, `BepiColomboTests.cs`. Modify the catalog, the tool, README, list tests.

| Craft | From | Source | Center | Label |
|---|---|---|---|---|
| MPO (-121) | 2018-10-20 02:14 | Horizons -121 | 399, 10, 299, 199 | Tracked |
| MPO | 2026-12-14 | Horizons -121 | 199 | Predicted, to 2027-04-10 |
| Mio (-68) | 2026-12-09 22:50 | ESA `bc_mmo_separation_...` and `bc_mmo_jlp_...` | 199 | Predicted, to 2027-12-10 |

- Mio rides on MPO until 22:47, as Huygens on Cassini. ESA's forecast was made in May: where it starts, it may be some km from MPO. The join is eased over at most an hour and printed.

- [ ] **Step 1:** build the data; read the separation file's notes; print how far Mio's forecast starts from MPO.
- [ ] **Step 2: Failing tests:** `BepiColomboMatchesItsSource`; the nine flybys at their published distances; `MioStartsAtMpo`; `NowBothAreDashed`; after each forecast's end the panel says why the craft is not shown; its events and search ("bepicolombo", "mio", "mpo", "esa", "japan").
- [ ] **Step 3:** the mission. **Step 4:** run everything; pictures; play-through alone. **Step 5: Commit** "BepiColombo: MPO and Mio at Mercury".

### Task 8: Documents and last checks

- [ ] README (the list of missions, the credits), the research page, the disagreements found, the spec's status. A results page like that of the asteroids and comet, with what was not checked.
- [ ] All tests. The play-through of all 26 missions in Release, one process each, with nothing else running.
- [ ] One fresh review of the whole branch on the most capable model, with this plan, the spec and the Review Focus. Fix what matters, each with a test that failed first.
- [ ] The Release build for the owner to try. Nothing pushed.
