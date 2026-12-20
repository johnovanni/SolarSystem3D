# Missions Stage 3B2: Pioneer 10 and 11, Galileo, New Horizons and Juno Implementation Plan

**Status:** approved by the owner on 2026-12-17 ("Build as planned"). Built, tried by the owner, and merged into main on 2026-12-19 ("push it").

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Finish the outer planets: the first craft to Jupiter and Saturn, Galileo's eight years at Jupiter with the probe that fell into it, the flight past Pluto and Arrokoth, and Juno, which is still flying.

**Architecture:** Four new path files, one per mission family, each made by its own small tool from NASA's files. Core learns three things: a long stay in orbit can end in a dashed part, an asteroid can be where JPL has it, and a craft can go down into a planet with no ground. The rest reuses what the Voyagers, Mars and Cassini–Huygens built.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tools only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5, §6.2 to §6.5, stage 3 of §7)
**Facts behind this plan:** `docs/research/2026-12-17-outer-five-sources.md`. Its section 7, added today, replaces parts of the rest.
**What Cassini–Huygens left for this one:** `private/build-records/2026-12-17-missions-stage3b-cassini-huygens/rulings-and-minors.md`

---

# For the owner: what you would get

**Five missions, built one at a time.** Each is finished and checked before the next one starts, so you can stop after any of them, or have one sooner.

- **Pioneer 10 (1972).** The first craft through the asteroid belt and past Jupiter. Its last faint signal came in 2003.
- **Pioneer 11 (1973).** Past Jupiter, back across the solar system, and the first to Saturn, in 1979.
- **New Horizons (2006).** Jupiter, then Pluto and its big moon Charon in 2015, then little Arrokoth in 2019, the farthest world ever visited. It is still flying.
- **Galileo (1989).** Venus, Earth twice, and the first two asteroids ever seen close up. Then eight years around Jupiter, with Io, Europa, Ganymede and Callisto.
- **The Galileo probe.** It lets go in July 1995, hits Jupiter's air in December, opens its parachute and sinks into the clouds for an hour.
- **Juno (2011).** Over Jupiter's poles again and again, past Ganymede, Europa and Io. Press **Now** and you see where it is today (by JPL's forecast from the latest tracking, 17 days ago).

## What is solid and what is dashed

Solid means the path was fitted to real tracking, or to what the craft itself measured.

| Mission | Solid | Dashed |
|---|---|---|
| Pioneer 10 | Nothing | All of it. NASA says the origin of its old files is "not well known" |
| Pioneer 11 | Saturn, August 20 to September 4, 1979 | The rest, as Pioneer 10 |
| New Horizons | Launch to July 20, 2026 | After that: JPL's forecast |
| Galileo | Launch to September 13, 2003 | The last 8 days |
| Galileo probe | Release to its last data | Nothing |
| Juno | Launch to November 30, 2026 | After that: JPL's forecast and plan, to September 2, 2028 |

**Two things I found today that are better than we thought:**
- **Pioneer 11's Saturn pass can be solid.** A note hidden inside NASA's file says it was "created from a fit to Doppler data". The old path is about 1,700 km off there.
- **The probe's fall was measured.** I had thought there was nothing after its entry. NASA's archive has it second by second, down to about 130 to 140 km below the level where Jupiter's air is as thick as ours.

## Choices I made (change any)

1. **A new label for the Pioneers: "Approximate (old NASA files)",** dashed. "JPL design path" would be a guess about them. The panel says that NASA itself doesn't know how the files were made.
2. **From 1990 on the Pioneers are "Predicted".** Their files were carried on from there. The missions show their last signals, and the paths go on to 2050 as the Voyagers' do.
3. **Galileo at Jupiter uses the newest reconstruction** (JPL, 2021), which fits the moons as we know them now.
4. **Gaspra, Ida and Arrokoth are put where JPL has them.** The app's own simple orbits miss them by 2 to 11 million km on those dates, so Galileo would pass empty space.
5. **Those three are small plain balls for now.** Their real shapes are the work we set aside for group C. The messages say what they really look like. Ida's tiny moon Dactyl is named in the message but not drawn.
6. **The probe has no landing,** because Jupiter has no ground. You watch it from the side as on Mars and Titan, and its marker stays visible as it sinks below the cloud tops. At its last data the marker goes, and the panel says what happened.
7. **Juno's path ends on September 2, 2028,** where JPL's plan ends. The app can't learn new tracking by itself, so each new release can move the end of the solid line.
8. **The list goes by launch date:** Pioneer 10, Pioneer 11, Voyager 1, Voyager 2, Galileo, Cassini–Huygens, New Horizons, Juno.
9. **In orbit the clock runs at most 5 days per second,** as for Cassini. I expect very roughly 15 to 20 minutes on Auto for Galileo's years at Jupiter, and the same for Juno's. I will measure both, since my Cassini guess was wrong. **Next event** skips ahead.
10. **Left out:** the asteroid New Horizons passed at 102,000 km in 2006 (a dot), and the other passes of Jupiter and its moons, which have no event of their own. You still see them if you let the clock run.

## Events

Times are at the spacecraft, UTC. Every row is checked against a NASA, JPL or ESA page in its task. Rows marked * are from memory or a secondary page until then.

| Pioneer 10 | |
|---|---|
| 1972-03-03 | Launch (01:49) |
| 1972-07 to 1973-02 * | Through the asteroid belt, the first craft to do it |
| 1973-12-04 02:25 | Jupiter, about 131,600 km above the cloud tops, the first ever |
| 1983-06-13 | Farther out than Neptune, then the outermost planet |
| 2003-01-23 | The last signal (a NASA release says January 22) |

| Pioneer 11 | |
|---|---|
| 1973-04-06 | Launch (02:11) |
| 1974-12-03 05:21 | Jupiter, about 42,000 km above the cloud tops |
| 1979-09-01 16:30 | Saturn, about 21,000 km above the cloud tops, the first ever |
| 1995-09-30 | The last contact |

| New Horizons | |
|---|---|
| 2006-01-19 | Launch (19:00) |
| 2007-02-28 05:43 | Jupiter, 2.3 million km |
| 2015-07-14 11:48 | Pluto, about 12,500 km above the surface |
| 2015-07-14 12:02 | Charon |
| 2019-01-01 05:33 | Arrokoth, about 3,500 km |
| 2026-07-20 | The last tracking in this path |

| Galileo | Craft | |
|---|---|---|
| 1989-10-19 | Galileo | Launch, from the Space Shuttle the evening before |
| 1990-02-10 05:59 | Galileo | Venus, 16,100 km |
| 1990-12-08 20:35 | Galileo | Earth, 960 km |
| 1991-10-29 22:37 | Galileo | Gaspra, 1,600 km: the first asteroid seen close up |
| 1992-12-08 15:09 | Galileo | Earth again, 303 km |
| 1993-08-28 16:52 | Galileo | Ida, 2,390 km, and its moon Dactyl |
| 1994-07-22 | Galileo | Watches the last pieces of Comet Shoemaker–Levy 9 hit Jupiter, from 238 million km |
| 1995-07-13 05:30 | Probe | Release |
| 1995-12-07 22:04:44 | Probe | Entry, 450 km up, at about 47 km/s |
| 1995-12-07 22:07 * | Probe | Parachute |
| 1995-12-07 23:06 | Probe | Last data |
| 1995-12-08 00:27 | Galileo | Arrival: the engine burn into orbit, 7 hours after passing Io |
| 1996-06-27 06:29 | Galileo | Ganymede, 835 km: it has its own magnetic field |
| 2000-01-03 18:00 | Galileo | Europa, 351 km: strong evidence of an ocean |
| 2001-05-25 | Galileo | Callisto, 138 km, its closest |
| 2002-01-17 14:08 | Galileo | Io, 102 km, its closest |
| 2002-11-05 06:19 | Galileo | Amalthea, 163 km |
| 2003-09-21 18:57 | Galileo | The end, in Jupiter, to keep Europa clean |

| Juno | |
|---|---|
| 2011-08-05 | Launch (16:25) |
| 2013-10-09 19:21 | Earth, 559 km |
| 2016-07-05 02:30 | Arrival: the engine burn into orbit over the poles |
| 2016-08-27 12:51 | The first close pass with its instruments on |
| 2021-06-07 16:56 | Ganymede, 1,040 km |
| 2022-09-29 09:36 | Europa, 352 km |
| 2023-12-30 08:36 | Io, 1,500 km |
| 2024-02-03 17:49 | Io again, 1,500 km |
| 2026-11-13 14:51 | Pass 89, the latest one in the tracking |

**Downloads:** about 110 MB from NASA into the tools' cache, which git ignores. About 4 MB is added to the app.

---

## Global Constraints

- Work on a local branch `missions-outer-five` in `C:\repos\SolarSystem3D`, from main 3891196. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore.**
- **Solid line = fitted to real tracking or to the craft's own measurements. Dashed = anything else.** Labels, word for word: "Tracked", "Approximate (JPL design path)", "Approximate (old NASA files)", "Predicted", "Calculated", "Tracked by volunteers, unofficial".
- Accuracy against the source: 100 km within 1 million km of a planet, moon or asteroid that the craft passes; 10,000 km in cruise; 1 km for the probe from entry to its last data.
- Every distance stated in a message is the path's own, to three figures at most, and within 1% of the published one in the events table. Where it is not, the message uses the path's value, and the disagreement goes to `docs/research/scientific-inconsistencies.md`.
- The eleven missions in the app keep working exactly as now: positions, labels, camera, pace, texts, whole path. Every existing test passes; a test may change only where this plan names the change. The list's order is such a change.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline.
- **Nothing flickers:** in orbit, Auto is at most 5 days per real second. No frame speeds up more than 3 times.
- **Speed, in every phase of every mission, launch to end:** the app's own work for a frame while riding along is at most 1.5 times Voyager 2's cruise in the same harness, and never over 13 ms in a Release build. Nothing after the first second of a mission stalls the window for over 0.1 s.
- Each new `.paths` file is at most 2 MB, all four together at most 5 MB.
- Pictures only from the app's own `--snapshot`. No screen capture. At most 10 launches in a row, a few seconds apart. Tests stay off the screen and take no focus.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details.
- Any command given to the owner to start the app uses `explorer.exe`.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Live catalog updates.** The owner can download 20,000 to 200,000 asteroids, which may leave out faint Arrokoth. The flybys still have their asteroid, in the right place. Pinned in Task 1.
2. **"Asteroids" switched off on the Explore tab.** Gaspra, Ida and Arrokoth still show, with their names, around their own event. Pinned in Task 3.
3. **Today's date with Juno and New Horizons.** Pressing Now shows the craft, its orbit and the right label. A date after September 2, 2028 says why Juno is not shown. Pinned in Task 5.
4. **Choosing the probe in 1994, or after its last data.** The panel says where it is, and the view stays on something visible. Running backwards over the release and the entry jumps nowhere. Pinned in Task 4.
5. **Body size 50 at Jupiter.** The probe is then deep inside the enlarged planet. A note says so, as for the other missions. Pinned in Task 4.

---

### Task 1: The groundwork (Core)

**Files:** Modify `src/SolarSystem3D.Core/Missions/PathLabel.cs`, `MissionCraft.cs`, `Mission.cs`, `MissionFacts.cs`, `MissionMessages.cs`, `MissionLine.cs`, `StayLine.cs`, `PathLines.cs`, `MissionPace.cs`, `FlybyMoonOrbit.cs`, `Data/CatalogReader.cs`, `Data/SolarSystemFactory.cs`. Test: `MissionGeometryTests.cs`, `MissionPathTests.cs`, `MissionFactsTests.cs`, `CatalogTests.cs` (or the existing catalog test file).

**Interfaces — Produces:**

```csharp
// PathLabel gains:  OldArchive = 5     "Approximate (old NASA files)", not solid.
// MissionCraft and Mission gain:
//     IReadOnlyDictionary<PathLabel, string>? AccuracyOf { get; init; }   // a craft's own sentence for a label; null: the usual one
//     (The usual sentence for Predicted says "in 1992", which is true for the Voyagers only.)

// FlybyMoonOrbit: the constructor gains  double easeDays = 1.

/// Asteroids that a craft passes: in JPL's place from 1950 to 2050, gliding to the app's own orbit over the year outside, as the planets do.
public static class MissionSmallBodies
{
    public static readonly IReadOnlyList<MissionSmallBody> All;    // 20000951 Gaspra, 20000243 Ida, 20486958 Arrokoth
}
public sealed record MissionSmallBody(string Id, int TrackId, double RadiusKm, string RadiusSource);
```

- **Small bodies:** `ReadAsteroids` wraps these three when `PathData` has their track. Their radii are those of a ball of the same volume, from a published shape. A downloaded catalog that lacks one gets the built-in row. Tracks have positive ids, as moons do, centered on "10".
- **Long stays that end dashed** (Galileo's last 8 days, Juno after November 2026): the kept pieces (`StayLine`) cover the solid part of the stay. The dashed part must not be worked out again at every frame in the cruise either. Seen from so far that a whole orbit is under a few pixels, it needs no more points than the solid part does.
- `MissionFacts` finds the nearest body among the mission's small bodies too, within 1 million km.
- `MissionPace.LongStays` counts planets only, as the B1 ruling says.

- [ ] **Step 1: Failing tests,** on tracks made in the test:
  - `AStayThatEndsDashedIsNotWorkedOutAgain`: 12 years of orbits, the last 600 days Predicted, seen from the Sun in the cruise: at most 300 position calls and 20,000 points a step. These are the limits of `RidingAlongInCruiseTheOrbitsAtSaturnAreNotWorkedOutAgain`.
  - `TheDashedEndLooksAsBefore`: against a line built from nothing, under 1 pixel, and every gap still at least 4 pixels.
  - `OldArchiveIsDashedAndSaysSo`, `ACraftsOwnSentenceReplacesTheUsualOne`, `VoyagerAndMarsSentencesAreUnchanged`.
  - `ASmallBodyIsWhereItsTrackHasIt`, `ItGlidesToItsOwnOrbitOutside1950To2050`, `ADownloadedCatalogWithoutItStillHasIt`.
  - `TheNearestBodyCanBeAnAsteroid`.
  - `ElevenMissionsUnchanged`: the test that held ten missions to saved values, extended with 40 dates each of Cassini and Huygens, stored from main 3891196.
- [ ] **Step 2:** run them, see them fail. **Step 3:** implement. **Step 4:** run everything.
- [ ] **Step 5: Commit** "Groundwork for the outer five: dashed ends of long stays, asteroids in JPL's place, a craft's own words".

### Task 2: Pioneer 10 and 11

**Files:** Create `tools/missions/build_pioneer_paths.py`, `Data/Embedded/Missions/pioneer.paths`, `PIONEER-CREDITS.md`, `tests/SolarSystem3D.Tests/Data/Missions/pioneer-reference.json`. Modify `tools/missions/README.md`, `MissionCatalog.cs`. Test: `MissionPathTests.cs`, `MissionCatalogTests.cs`, `MissionPaceTests.cs`.

**Sources**

| Track | From | Source | Label |
|---|---|---|---|
| -23 | file start, 1972-03-03 ~02:04 | JPL Horizons -23 | 5 |
| -23 | 1990-01-01 to 2050-01-01 | Horizons -23 | 2 |
| -24 | file start, 1973-04-06 ~02:25 | Horizons -24 | 5 |
| -24 | 1979-08-20 12:00 ET | NAIF `p11_sat336.bsp` | 0 |
| -24 | 1979-09-05 00:00 ET | Horizons -24 | 5 |
| -24 | 1990-01-01 to 2050-01-01 | Horizons -24 | 2 |

- The old path is 900 to 1,700 km from the fitted one at Saturn. The **dashed** sides are eased onto the solid part, never the other way round, as for the Voyagers.
- `p11_sat336.bsp` is centered on Saturn's system with DE421 and SAT336. Place it from Saturn's center with that file's own epoch, not from Sun-centered differences.
- Moon tracks (label 3, Horizons): 501 to 505 for both Jupiter passes, 601 to 609 for 1979-08-30 to 09-03. They must not overlap `voyager.paths` (1979 and later) or `cassini.paths`.
- Sentences for the labels. OldArchive: "NASA rebuilt this path from old files for its archive, and says how they were made is not well known." Predicted: "Carried on from 1990 by calculation. The craft was heard until 2003" (1995 for Pioneer 11).
- Read what NASA or JPL says about the "Pioneer anomaly", the tiny extra slowing that was later traced to the craft's own heat. If a page gives how far it moved Pioneer 10, its accuracy note says so.

- [ ] **Step 1:** build the data; print every correction and join. Stop if Pioneer 11's solid part needs any correction at all, or if its closest point to Saturn is not 1979-09-01 16:30:33 UTC within 5 s.
- [ ] **Step 2: Failing tests:** `PioneerPathsMatchTheirSources`; `OnlySaturnIsSolid`; `ClosestApproachesMatchThePublished` (Jupiter, Jupiter, Saturn); events and search ("belt", "saturn", "first"); Auto takes 1 to 6 minutes from launch to the last event.
- [ ] **Step 3:** the missions. **Step 4:** `build_paths.py`, `build_mars_paths.py` and `build_cassini_paths.py` still give the files in git, byte for byte.
- [ ] **Step 5: Commit** "Pioneer 10 and 11".

### Task 3: New Horizons, Pluto and Arrokoth

**Files:** Create `tools/missions/build_newhorizons_paths.py`, `newhorizons.paths`, `NEWHORIZONS-CREDITS.md`, `newhorizons-reference.json`. Modify `MissionCatalog.cs`, `App/Controllers/MissionController.cs`, `App/Rendering/LabelOverlay.cs`, `SceneRenderer.cs`. Test: as Task 2, with `MissionSceneTests.cs`.

**Sources** (NASA PDS `nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/spk/`)

| From | File | Label |
|---|---|---|
| 2006-01-19 | `nh_recon_e2j_v1.bsp`, then `nh_recon_j2sep07_prelimv1.bsp`, `nh_recon_od077_v01.bsp` | 0 |
| 2012-05-01 | `nh_pred_od077.bsp` (tracking through August 2013) | 0 |
| 2012-12-31 | `nh_recon_od117_v01.bsp`, then `nh_plu047_od122.bsp`, `nh_recon_arrokoth_od147_v01.bsp` | 0 |
| 2019-02-07 | `nh_pred_alleph_od161.bsp` ("reconstructed" before 2024-01-25) | 0 |
| 2024-01-25 | Horizons -98, to its tracking cut-off, 2026-07-20 19:11 TDB | 0 |
| 2026-07-20 | Horizons -98, to 2050-01-01 | 2 |

- Read every file's own notes first. A piece whose notes do not say it was fitted to tracking on its dates is label 2. Report any change from this table.
- Centers: 599 at Jupiter, **999 at Pluto** (not the system's center of mass, 2,100 km away), 20486958 at Arrokoth, 10 otherwise.
- Pluto's moons 901 to 905 from Horizons, centered on 999, for 2015-07-01 to 2015-07-28. Jupiter's 501 to 504 for 2007-02-20 to 2007-03-08.
- Arrokoth's track for 1950 to 2050 from Horizons (2486958), so that the craft passes it at the published 3,500 km.
- **Arrokoth, Gaspra and Ida show with their names within a day of their event,** also with "Asteroids" switched off.
- The messages at Pluto say what the pictures showed (the heart-shaped plain of nitrogen ice). Pluto's map is New Horizons' own; the message may say so.

- [ ] **Step 1:** build the data. Stop if the closest point to Pluto is not within 1% of 13,691 km from its center, or to Arrokoth of 3,537 km.
- [ ] **Step 2: Failing tests:** paths, labels and closest approaches as in Task 2; `PlutoAndCharonAreInPlaceIn2015` (against Horizons, 100 km); `ArrokothShowsWithAsteroidsSwitchedOff`; `TheCameraSeesPlutoAndThenCharon`; `ArrokothIsInViewAtItsEvent`; launch to Arrokoth takes 2 to 6 minutes on Auto.
- [ ] **Step 3:** the mission. **Step 4:** everything passes; the other path files are unchanged.
- [ ] **Step 5: Commit** "New Horizons, with Pluto's moons and Arrokoth".

### Task 4: Galileo and its probe

**Files:** Create `tools/missions/build_galileo_paths.py`, `galileo.paths`, `GALILEO-CREDITS.md`, `galileo-reference.json`. Modify `MissionCatalog.cs`, `LandingSite.cs`, `GroundFacts.cs`, `LandingView.cs`, `MissionFacts.cs`, `MissionMessages.cs`, `App/Rendering/SceneRenderer.cs`, `MissionRenderer.cs`, `App/ViewModels/MissionsViewModel.cs`. Test: as before, with `LandingTests.cs`, `MissionWindowTests.cs`.

**Sources**

| Track | From | Source | Label |
|---|---|---|---|
| -77 | 1989-10-19 01:28:37 UTC | NAIF `s970311a.bsp` (cruise) | 0 |
| -77 | 1995-07-01 | `s980326a.bsp` | 0 |
| -77 | 1995-11-21 | `gll_951120_021126_raj2021.bsp` (43 MB) | 0 |
| -77 | 2002-11-26 | `s030916a.bsp` | 0 |
| -77 | 2003-09-13 13:58:56 to 2003-09-21 18:57:00 UTC | the same file, its "Predict" part | 2 |
| -344 | 1995-07-13 05:30 UTC | `s960730a.bsp` | 0 |
| -344 | 1995-12-07 22:04:43.8 UTC, entry | PDS `gp_0001/data/dwe/probetrj.tab`, Jupiter-centered **EME50 (B1950) axes** | 0 |

- **The last data** is 3,690 s after the entry, the last row of `asi/descent.tab`, whose clock starts 166 s after the entry. Look for a published time of the last signal. If it differs by over 10 s, use the published one.
- **Check the fall twice:** `probetrj` against `asi/upperatm.tab` (height, latitude, longitude) and against `descent.tab` (height). They are known to be about 7 km apart at the end. The accuracy note says so.
- **Gaspra and Ida:** if the cruise file carries the asteroid that the navigators solved for, the craft's path within a day of the pass is taken from it and laid around JPL's asteroid. The distance is then the measured 1,601 km and 2,392 km, not the 1,650 and 2,600 that Horizons gives. If it does not, the same is done with the label's distance and time. The shift is printed, fades over 5 days, and is in the credits. Stop if it is over 500 km.
- **Moons** 501 to 505 from Horizons for every pass of Galileo within 300,000 km of the four large ones and 10,000 km of Amalthea.
- Galileo's file jumps by up to 5 km where its 32 parts meet. Each jump is eased over a day.

**Going down into Jupiter**

```csharp
// LandingSite gains:  bool HasGround { get; init; } = true;   // false: the probe's last known place, in Jupiter's air
// GroundFacts.For("599"): "Jupiter", day 9.925 h from AstroCore's rotation (System III), AtmosphereTopKm 450.5, NearGroundKm 1,500
```

- Without ground there is no pin, no "Landing place", no stop a day later and no local time. `AfterEnd` comes right after the last data, with the end note "The Galileo probe sent data for about an hour as it sank into Jupiter. Heat and pressure then destroyed it."
- **The path is drawn over the turning planet,** as at Titan. Jupiter turns 37 degrees during the fall, so drawn among the stars it would be a 45,000 km streak.
- Height is above the 1-bar level. Below it the facts say "80 km below the cloud tops (the 1-bar level)", and a note in the view says "The probe is below the cloud tops". The marker stays visible there, although it is just inside the drawn globe.
- The greyed button's reason shows only from the launch on (a leftover from Cassini–Huygens, now for both): "The probe rides on Galileo until July 13, 1995."

- [ ] **Step 1:** build the data; print the corrections, joins and the probe's checks.
- [ ] **Step 2: Failing tests:**
  - Paths, labels, closest approaches and events, as in Task 2.
  - `TheProbeIsWhereItsSensorsHadIt`: every 10 s of the fall, within 1 km of the table.
  - `TheProbeDoesNotJumpAtReleaseOrEntry`; `RunningBackwardsOverBoth`.
  - `TheProbesMarkerShowsBelowTheCloudTops`; with Body size 50 the note shows.
  - `NoStopAndNoPinWithoutGround`; `TheProbesPathTurnsWithJupiter`.
  - `TheGalileoButtonsInEveryState`: 1994, coasting, falling, after the last data.
  - `GalileosCruiseIsAsQuickAsVoyagers`, at five dates from 1990 to 1995, with the limits of Task 1.
  - `EveryMoonEventHasItsMoonInView`.
- [ ] **Step 3:** implement. **Step 4:** everything passes; the other path files are unchanged.
- [ ] **Step 5: Commit** "Galileo, and its probe's fall into Jupiter".

### Task 5: Juno

**Files:** Create `tools/missions/build_juno_paths.py`, `juno.paths`, `JUNO-CREDITS.md`, `juno-reference.json`. Modify `MissionCatalog.cs`, `MissionMessages.cs`. Test: as Task 2, with `MissionSceneTests.cs`.

**Sources:** Horizons -61: 2011-08-05 17:19 TDB to 2026-11-30 23:05 TDB, label 0. Then to 2028-09-02 01:37 TDB, label 2, in two parts (`juno_pred_orbit` to 2027-02-22, then the reference plan). Centers 10, 399 around 2013-10-09, 599 from the arrival. Moons 501 to 505 and 514 for passes within 100,000 km.

- **Ask Horizons again on the day of building.** If the tracked part reaches further, take it, and change the texts, the events and the research file with it.
- `EndUtc` is the end of the file, with the end note "JPL's plan for Juno ends here." The sentence for Predicted: "JPL's forecast from the last tracking, November 30, 2026, and after February 2027 its plan for the mission."
- The event "Latest pass in the tracking" says that Juno was still flying when this version of the app was made, with the month.
- Whole path at Jupiter: about 110 orbits, the dashed ones too.

- [ ] **Step 1:** build the data. Stop if any of the 89 passes is off `juno_rec_orbit.orb` by over 10 s or 10 km.
- [ ] **Step 2: Failing tests:** paths, labels, closest approaches and events as in Task 2; `NowShowsJunoInItsOrbit` at 2026-12-17, 2027-06-01 and 2028-09-01, with the right label; `AfterSeptember2028TheMessageSaysWhy`; `JunosCruiseIsAsQuickAsVoyagers`; `WholePathAtJupiterDoesNotStall`; `TheLongOrbitLineShowsTwoOrbits` with the craft in the dashed part.
- [ ] **Step 3:** implement. **Step 4:** everything passes; the other path files are unchanged.
- [ ] **Step 5: Commit** "Juno, still flying".

### Task 6: The list, the real app, and the report

**Files:** `MissionCatalog.cs` (order), `App/Views/MissionsPanel.xaml` if needed, README, `docs/research/scientific-inconsistencies.md`, the survey's group B table, the design's status line; create `docs/superpowers/plans/2026-12-17-missions-stage3b2-results.md`.

- [ ] **Step 1: The list by launch date,** with tests: 16 missions in two groups; every one reached with the keyboard; the search finds "pluto", "jupiter", "asteroid", "charon", "comet", "ganymede"; at 1000×640 nothing is cut off.
- [ ] **Step 2: Play every mission from launch to end on Auto** in the hidden window with the dispatcher pumped, logging the longest frame per phase: no error, and the speed limits of the Global Constraints hold. (Cassini's slow cruise was missed because only three chosen moments were timed.) Record the real minutes each takes.
- [ ] **Step 3: Snapshots,** and look at each: every flyby in the events table; the probe at entry, at the parachute, 30 minutes down and at its last data; Galileo's and Juno's whole path at Jupiter; Pioneer 11's dashed and solid line at Saturn; Juno today; one with Body size 50; one at 1000×640.
- [ ] **Step 4: Real input** through the window harness: start each by mouse and by keyboard, switch Galileo and its probe, Now with Juno, run backwards over the release and the entry, download-like catalog swap during New Horizons, leave.
- [ ] **Step 5: One review of the whole branch** by a fresh reviewer, with the Review Focus list and the ledger's open items. Fix what is Important, with a test for each.
- [ ] **Step 6: Results** in plain language: what to try, measured numbers (with the minutes on Auto), choices to check, everything not checked. The disagreements between sources go to the inconsistencies list.
- [ ] **Step 7: Commit** "Stage 3B2 results", then stop. The owner tries it before anything is pushed.
