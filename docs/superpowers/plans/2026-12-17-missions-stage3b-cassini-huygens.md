# Missions Stage 3B: Cassini and Huygens Implementation Plan

**Status:** approved by the owner on 2026-12-17 ("Build it as planned").

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fly with Cassini from Earth to Saturn and through its 13 years there, and ride with Huygens down to the ground of Titan.

**Architecture:** A third path file, `cassini.paths`, made by a new tool from NASA's reconstructed files and the published reconstruction of Huygens' descent. Core learns that a mission can have two craft, that a craft can land on a moon, and that one can stay in orbit for years. The app draws both craft, the orbits around Saturn, and the landing on Titan from the side, as for Mars.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tool only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5, §6.2 to §6.5, stage 3 of §7)
**Facts behind this plan:** `docs/research/2026-12-17-cassini-huygens-sources.md` (each fact with its source), `docs/research/2026-12-16-spacecraft-path-survey.md`
**What the Mars group left for this one:** `private/build-records/2026-12-16-missions-stage3a-mars/progress.md`, the line "traps for Huygens"

---

# For the owner: what you would get

**Group B is split in two (your choice, 2026-12-17).** This plan is **B1, Cassini and Huygens**. B2 (Pioneer 10 and 11, Galileo with its probe, New Horizons, Juno) comes after you have tried this one, and reuses what it builds. Its facts are already gathered in `docs/research/2026-12-17-outer-five-sources.md`.

**On the screen:**
- **Launch in 1997.** Cassini swings past Venus twice and Earth once, then Jupiter, and arrives at Saturn in 2004.
- **Huygens.** It separates on Christmas Day 2004, and the view follows it for 20 days to Titan. It enters the haze, and from the side you watch it float down for two and a half hours on its parachutes to the ground. The marker stays at the landing place as Titan turns.
- **Thirteen years around Saturn.** The view goes back to Cassini. It passes Titan, Enceladus and its geysers, the rings edge-on at equinox, and the day it photographed Earth.
- **The end, in 2017.** The last Titan pass bends the orbit inside the rings for the Grand Finale, and Cassini dives into Saturn. Every event is one click away on the timeline.

**What is solid and what is dashed:** all of it is solid, both craft, from launch to the end.
- **The 3.3 years before Saturn:** JPL Horizons has only a forecast here, off by up to 6,200 km. NASA's archive has the reconstruction, fitted to tracking, so I use that.
- **Huygens:** JPL Horizons has the forecast made before the landing, which touches down 14 minutes early. Its real path is published: NASA's archive for the 20 days of coasting, and a 2007 reconstruction by the European team for the descent, second by second.

## Choices I made (change any)

1. **NASA's reconstructed files instead of JPL Horizons, for the cruise from March 2001 to Saturn and for Huygens**, so that every part is fitted to real tracking.
2. **Huygens lands at 10.573° S, 167.665° E, on today's map of Titan**, the place published in 2011 after Titan's pole was measured again. The 2007 descent data uses the older map, on which the same spot was 14 km north. The published uncertainty is about 10 km. The descent data's own notes say its heights do not quite match Huygens' radar; the credits and the Accuracy line say so.
3. **Cassini's path ends at its last signal, 10:32 UTC on September 15, 2017, at Saturn.** JPL's file goes on through Saturn and out again, which never happened.
4. **In orbit the clock runs at most 5 days per real second,** so each orbit can be seen (the shortest take a second or two). From arrival to the end takes about 17 minutes on Auto; Next event skips ahead.
5. **While riding along around Saturn, the line shows the orbit Cassini is on and the one before.** Thirteen years of orbits at once would hide Saturn. **Whole path** at Saturn shows all 294 orbits around it. Before Saturn, Whole path shows the trip from the Sun, as now.
6. **Both craft are shown.** The view follows one. Two buttons switch between them, and an event belongs to one: choosing it, or the clock reaching it, follows that craft. So the view rides with Huygens from its release to the landing, and back with Cassini at the next Cassini event.
7. **After Huygens lands, the clock stops one Titan day later.** A Titan day is 16 Earth days; it passes in about 25 seconds, as a Mars day does. Press Next event to go back to Cassini.
8. **Titan looks as it does now:** orange haze with "Feature names" off, the radar map of the ground with it on. The landing message says so.
9. **Left out:** asteroid Masursky, passed at 1.5 million km in 2000. It would be a dot.

## Events

| Date (UTC) | Craft | Event |
|---|---|---|
| 1997-10-15 | Cassini | Launch (08:43; the path starts 44 minutes later) |
| 1998-04-26, 1999-06-24 | Cassini | Venus, 284 km and 603 km up |
| 1999-08-18 | Cassini | Earth, 1,171 km up |
| 2000-12-30 | Cassini | Jupiter, 9.7 million km |
| 2004-06-11 | Cassini | Phoebe, Saturn's dark outer moon |
| 2004-07-01 | Cassini | Arrival: through the rings and into orbit |
| 2004-10-26 | Cassini | First close look at Titan, 1,174 km |
| 2004-12-25 | Huygens | Separation |
| 2005-01-14 | Huygens | Entry, parachute, landing at 11:38:11, last data relayed by Cassini |
| 2005-07-14 | Cassini | Enceladus: the geysers |
| 2006-07-22 | Cassini | Titan: lakes found |
| 2009-08-11 | Cassini | Equinox: the rings edge-on to the Sun |
| 2013-07-19 | Cassini | The day it photographed Earth from Saturn |
| 2015-10-28 | Cassini | Through Enceladus's plume, 49 km up |
| 2017-04-22 | Cassini | Last Titan pass, bends the orbit for the Grand Finale |
| 2017-04-26 | Cassini | First dive between Saturn and its rings |
| 2017-09-15 | Cassini | The end |

The dates of Phoebe, the Earth photo and the plume dive, and the 49 km, are from memory. Task 3 checks every row against a NASA, JPL or ESA page.

---

## Global Constraints

- Work on a local branch `missions-cassini` in `C:\repos\SolarSystem3D`, from main cac4e1d. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore** (Titan's rotation and shape are already there, 7166a83).
- **Solid line = fitted to real tracking. Dashed = anything else.** Labels, word for word: "Tracked", "Approximate (JPL design path)", "Predicted", "Calculated", "Tracked by volunteers, unofficial".
- Accuracy against the source: 100 km within 1 million km of a planet or moon; 10,000 km in cruise; 0.1 km for every row of Huygens' descent.
- Huygens' landing marker is within 1 km of 10.573° S, 167.665° E (planetocentric, on AstroCore's Titan rotation, IAU 2009/2015) at touchdown, a day later and ten years later.
- Every published closest distance in the events table is matched within 1% (the research file lists the source of each, and the disagreements).
- The Voyagers and the eight Mars missions keep working exactly as now: positions, labels, camera, pace, texts. Every existing test passes; a test may change only where this plan names the change.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline.
- **Nothing flickers:** on the ground, a local day takes at least 24 real seconds on Auto. In orbit, Auto is at most 5 days per real second.
- A mission slows the view by at most 10%. `cassini.paths` is at most 3 MB.
- Pictures only from the app's own `--snapshot`. No screen capture. Few launches. Tests stay off the screen and take no focus.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Switching craft when the other has no marker** (Huygens before separation, Cassini after its end): the panel says where it is ("Huygens rides on Cassini until December 25, 2004") and the view stays on something visible. Pinned in Tasks 2 and 5.
2. **Running backwards over the separation:** Huygens goes back into Cassini, nothing jumps, and the view, if on Huygens, moves to Cassini. Pinned in Tasks 2 and 4.
3. **A date typed in the middle of the 13 years** (2012-03-15): Ride along shows Saturn and Cassini on its orbit at once, with no pause while lines are built. Pinned in Task 4.
4. **Leaving from Huygens on the ground**, or choosing a Mars lander or a Voyager from there: the remembered state comes back, and the other mission starts on its own craft. Pinned in Task 5.
5. **Titan's position changing model at the edge of a flyby window** while Huygens is on the ground: the marker stays on Titan's ground, whichever model places Titan. Pinned in Task 2.

---

### Task 1: The Cassini and Huygens path data

**Files:**
- Create: `tools/missions/build_cassini_paths.py` (imports the shared helpers of `build_paths.py`, as `build_mars_paths.py` does); modify `tools/missions/README.md`
- Create (written by the tool): `src/SolarSystem3D.Core/Data/Embedded/Missions/cassini.paths`, `CASSINI-CREDITS.md` beside it, `tests/SolarSystem3D.Tests/Data/Missions/cassini-reference.json`

**Interfaces — Produces:** tracks -82 (Cassini) and -150 (Huygens) in format `SS3DPTH1`, all label 0. Centers: 10; 299, 399 and 599 near those planets as the Voyager tool decides; 699 from 2004-06-01 to the end; 606 for Huygens from separation to touchdown. Moon tracks (label 3, JPL Horizons): 606 Titan for every pass of Cassini within 100,000 km and for 2004-12-24 to 2005-01-16; 601 to 605, 607 to 609 for every pass within 50,000 km. -150 ends **at touchdown, on the landing site**. -82 ends at 2017-09-15 10:32:00 UTC.

**Sources** (each file's label is quoted in the research file)

| Track | From | Source | Label |
|---|---|---|---|
| -82 | file start, 1997-10-15 ~09:27 UTC | NAIF PDS `co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/`: `co_1997288_97318_launch_v1.bsp`, `co_1997319_99311_i_cru_v1.bsp`, `co_1999312_01066_o_cru_v1.bsp` | 0 |
| -82 | 2001-03-07 12:00 TDB | `041014R_SCPSE_01066_04199.bsp` (37 MB; "Post-Jupiter Through Saturn Approach Reconstruction", models the orbit insertion burn) | 0 |
| -82 | 2004-07-01 14:00 TDB | JPL Horizons -82 (NAV's uniform reconstruction `180628RU`) | 0 |
| -150 | 2004-12-25 02:00 UTC | NAIF `CASSINI/kernels/spk/050214R_SCPSE_04336_05015.bsp` (16 MB, reconstructed coast) | 0 |
| -150 | 2005-01-14 09:05:52.5 UTC | NASA PDS Atmospheres `hpdtwg_0001/DATA/HUY_DTWG_ENTRY_EME2000_POS.TAB` (Titan-centered, J2000 axes) | 0 |
| -150 | the end of that table, 09:28:15.8 | `HUY_DTWG_DESCENT_POS.TAB` (height above a 2,575 km sphere, west longitude, latitude), turned into space with the IAU 2000 Titan model it was made with (`GEOMETRY/050214_PCK.TXT`), to touchdown at 11:38:10.769 UTC | 0 |

The downloads come to about 66 MB, into the tool's git-ignored cache.

- [ ] **Step 1: Read the label** of every file used and record its own words, date and SHA-256, as in `CREDITS.md`. If the three PDS cruise files do not say they are made from the "R" files, use those R files instead (`000331R_SK_LP0_V1P32`, `000331RB_SK_V1P32_V2P12`, `000331R_SK_V2P12_EP15`, `010420R_SCPSE_EP1_JP83`), and record why.
- [ ] **Step 2: Huygens on today's Titan.** Turn the descent's last row into space with the old model, then onto AstroCore's Titan rotation. It must come within 1 km of 10.573° S, 167.665° E; the research file's check gave 10.571° S, 192.318° W. If it does not, stop and report.
- [ ] **Step 3: Meet the ground.** The end of the descent is moved onto the site on Titan's ellipsoid with the existing correction method, fading from nothing at 150 km up to all of it at touchdown. Stop if it is over 2 km. Print and record it.
- [ ] **Step 4: The end of Cassini.** Print its height above Saturn's 1-bar level and its speed for the last 10 minutes. Stop if the speed falls before 10:32:00, which would mean the file is already unreal there.
- [ ] **Step 5: Join and fit** as before: 1 km near planets and moons, 10 km in cruise, 0.1 km within 1,500 km of Titan's ground. Print every correction, and the jump where each source meets the next (the research file measured 2 to 32 km between Cassini's reconstructed files). Stop if a tracked piece needs more than 1,000 km.
- [ ] **Step 6: Reference and check.** Use 20 random dates per source per craft, from the original files. Add every minute of Huygens' descent and the touchdown. Add every closest approach in the events table, by time and distance, against both the file and the published figure. Then add each moon's track at 20 dates. The size limit is 3 MB.
- [ ] **Step 7: Prove the other files did not change:** `build_paths.py build` and `build_mars_paths.py build` give the same SHA-256 as the files in git.
- [ ] **Step 8: Commit** "Paths of Cassini and Huygens, and the tool that makes them".

### Task 2: Two craft, a landing on a moon (Core)

**Files:** Create `src/SolarSystem3D.Core/Missions/MissionCraft.cs`, `GroundFacts.cs`; modify `Mission.cs`, `MissionSession.cs`, `Spacecraft.cs`, `SolarSystem.cs`, `PathData.cs`, `LandingSite.cs` (add `LandingSites.Huygens`), `MissionPace.cs`, `MissionFacts.cs`, `MissionMessages.cs`. Test: `LandingTests.cs`, `MissionPathTests.cs`, `MissionSessionTests.cs`, `MissionPaceTests.cs`, `MissionFactsTests.cs`.

**Interfaces — Produces:**

```csharp
/// One spacecraft of a mission. Most missions have one; Cassini-Huygens has two.
public sealed record MissionCraft(string Id, string Name, int NaifId)
{
    public LandingSite? Landing { get; init; }
    public string Source { get; init; } = "";
    public string? AccuracyNote { get; init; }
    public DateTime EndUtc { get; init; } = MissionPace.PathEnd;
    /// What is said once its path has ended without a landing, such as "Cassini burned up in Saturn's atmosphere." Null: the usual words.
    public string? EndNote { get; init; }
    /// The craft it is carried by before its own path starts, such as "cassini" for Huygens. Null for none.
    public string? CarriedById { get; init; }
}

// Mission gains:   IReadOnlyList<MissionCraft> Craft { get; init; }  — the first is the main one. By default one craft made from
//                  Id, Name, NaifId, Landing, Source, AccuracyNote and EndUtc, so the ten missions need no change.
//                  MissionCraft Main => Craft[0];
// MissionEvent gains:  string? CraftId (null: the main craft).
// MissionState gains:  Carried — before its own path starts, while carried by another craft.
// MissionSession gains:
//     MissionCraft? Following { get; }                 // Main after Start
//     void Follow(string craftId);
//     MissionState StateAt(MissionCraft craft, DateTime utc);   // StateAt(utc) keeps meaning the followed craft
// Spacecraft.For(MissionCraft craft, SolarSystem system)
// SolarSystem gains:  IReadOnlyList<Spacecraft> OtherCraft — shown and moved, not followed. Craft stays the followed one.

/// What differs between the bodies a craft can land on.
public sealed record GroundFacts(string BodyId, string Name, double SolarDaySeconds, double AtmosphereTopKm, double NearGroundKm)
{
    public static GroundFacts For(string bodyId);   // "499": "Mars", 88,775.244, 125.5, 1,000.  "606": "Titan", from AstroCore's rotation and
                                                    // Saturn's year (15.969 days, 1,379,7xx s), 1,270, 1,500.  Others: throws.
    /// Simulated seconds per real second on this ground: a local day in 88,775.244 / 3,600 real seconds. Mars: exactly 3,600.
    public double GroundRate { get; }
}
```

- `PathData.Join` lets a **moon's** track come from several files, as long as their stretches do not overlap: Titan is in `voyager.paths` for 1980 and in `cassini.paths` for 2004 to 2017. Two files with the same **craft** track are still refused.
- `MissionPace.At(Mission m, MissionCraft following, DateTime utc)` and `StopAfter(Mission m, MissionCraft following, DateTime utc)`. The ground limit and the stop use the followed craft's landing and `GroundFacts`. **In orbit**, while the followed craft's path is centered on one planet for more than 60 days, the rate is at most 5 days per real second (432,000).
- `MissionFacts.At` finds the nearest body among the planets **and the moons of the planet the craft is near**. When the nearest is a moon, the planet is given too. When landed or coming down, the local time and the descent wording come from `GroundFacts` and the craft. For Titan the local time is the Sun's place in Titan's sky, in 24 hours of a Titan day. Mars keeps the Mars24 formula. The tracked-descent source sentence names the body. The Voyager and Mars sentences stay as they are.
- `MissionMessages` uses `GroundFacts.Name` in place of "Mars" and "the planet". The stop message names the body and the length of its day.
- Where this task changes the code that finds a planet by id, the gap, or rounding, it uses one helper for each (deferred from the Mars review).

- [ ] **Step 1: Failing tests:**
  - `CassiniPathsMatchTheirSources`: every reference row is within 100 km near a planet or moon, 10,000 km in cruise, and 0.1 km in Huygens' descent.
  - `HuygensLandsAtThePublishedPlace`: within 1 km at touchdown, 24 hours later and ten years later. Also `TouchdownIsWithinASecondOf113810`.
  - `HuygensStaysOnTitanAcrossTheWindowEdge`: every hour from 2005-01-15 to 2005-01-18, its distance from Titan's drawn center equals Titan's radius at the site, within 1 km.
  - `HuygensIsCarriedUntilSeparation`: `Carried` at 2004-12-24, `Flying` at 2004-12-25 03:00, `Landed` at 2005-01-14 12:00. Running backwards, the same in reverse.
  - `TheCraftDoesNotJumpAtSeparation`: Huygens' first position is within 1 km of Cassini's.
  - `CassiniEndsAtSaturn`: `AfterEnd` from 10:32:01 UTC on 2017-09-15, with its end note.
  - `ClosestApproachesMatchThePublished`: every event in the table, within 1% in distance and 1 minute in time.
  - `TitanTracksFromTwoFilesJoin`: Titan comes from Voyager's file in 1980 and from Cassini's in 2005. A second craft track with the same id is still refused.
  - `TitanDayIs15Point969Days`: within 0.001 day. `MarsGroundRateIsStill3600`.
  - `OrbitRateIsAtMostFiveDaysASecond`: every hour from 2004-08-01 to 2017-09-01, the rate never changes by more than 3× in 0.5 real seconds.
  - `NearestBodyIsTitanAtTa`: at 2004-10-26 15:30 the nearest body is Titan at 1,174 km ± 12, and the planet is Saturn.
  - `FollowingAnEventsCraft`: choosing "Separation" follows Huygens, and choosing "Enceladus" follows Cassini.
  - `TenMissionsUnchanged`: positions, labels, states, pace and facts rows of the Voyagers and the Mars missions on 40 dates each, equal to values stored from main cac4e1d.
- [ ] **Step 2:** run them, see them fail. **Step 3:** implement. **Step 4:** run everything.
- [ ] **Step 5: Commit** "Two craft in a mission, and a landing on a moon".

### Task 3: The Cassini–Huygens mission

**Files:** Modify `MissionCatalog.cs`, `PathExtent.cs`, `LandingSite.cs` if needed; create the hand-kept part of `CASSINI-CREDITS.md` ("Event sources"). Test: `MissionCatalogTests.cs`, `MissionPaceTests.cs`, `MissionMessageTests.cs`.

**Mission:** id `cassini-huygens`, name "Cassini–Huygens", group "Outer planets", after the Voyagers. Operator "NASA, ESA and Italy (ASI)". Craft `cassini` (-82, the main one) and `huygens` (-150, carried by `cassini`, landing `LandingSites.Huygens`, place "Adiri region, Titan"). Search words: "titan probe lander saturn enceladus rings esa europe italy". Cassini's end note: "Cassini burned up in Saturn's atmosphere on September 15, 2017, so that it could never land on a moon that might have life."

**Events:** the table above, each with its craft and the body to look at. Huygens' four on January 14: Entry (where the path first is in the atmosphere, about 1,250 km up: use the path's own height, rounded to 10 km), Parachute (09:10:21), Landing (11:38:11) and Last data (the time Cassini stopped listening, about 72 minutes later; find it on an ESA page). The launch event is the first whole minute inside the path, as for Mars, and its message gives the real launch time. **Check each date, distance and place name** ("Adiri" included) against the page named in the research file, or a NASA, JPL or ESA page for the rows it lacks, and record it. Where sources disagree, use the reconstruction or the navigation team, and put the other in the credits. Each message is one or two plain sentences under 160 characters. For the Huygens landing, say that "Feature names" shows Titan's radar map.

**Pace:** slow half widths: planets 1.5 days, moons 3 hours, as now. Separation 1 hour. Entry 5 minutes, Parachute 5 minutes, Landing 10 minutes. Equinox and the Earth photo 1 day. The end 1 hour.

**Whole path** before arrival is fitted as now. From arrival on it is fitted to all of Cassini's orbits around Saturn (Task 4 draws them).

- [ ] **Step 1: Failing tests:**
  - On Auto, launch to Saturn takes 3 to 8 real minutes, and arrival to the end 12 to 25 minutes.
  - Separation to touchdown, following Huygens, takes 60 to 200 real seconds.
  - Auto stops one Titan day after landing, and Next event from the stop follows Cassini to Enceladus.
  - Every event is at a moment that has a position for its craft.
  - Message heights, distances and dates agree with the path, within 1%.
  - `CassiniWholePathAtSaturnFitsItsOrbits`, and the Voyagers' and Mars's Whole path are unchanged.
  - Search finds "titan", "huygens", "esa", "enceladus", "probe" and "saturn".
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass. **Step 5: Commit** "The Cassini–Huygens mission".

### Task 4: Seeing two craft, years of orbits, and Titan

**Files:** Modify `PathLines.cs`, `PathExtent.cs`, `RideCamera.cs`, `RideGuide.cs`, `LandingView.cs`, `MissionController.cs`, `Rendering/MissionRenderer.cs`, `SceneRenderer.cs`, `LabelOverlay.cs`. Test: `RideCameraTests.cs`, `MissionSceneTests.cs` (create if missing), `MissionGeometryTests.cs`.

**Interfaces — Produces:**

```csharp
/// The farthest points of a craft's orbits around a body, found once per track: the dates where its distance from the center is
/// greatest, in a run centered on that body longer than 60 days. Empty for any other run.
public static IReadOnlyList<double> PathTrack.ApoapsesIn((double Start, double End) run);   // TT Julian dates, in order
```

- **The line in a long orbit:** seen from the planet, from the second apoapsis behind to the next one ahead (the orbit it is on and the one before), past bright and future thin as now. **Whole path** while at Saturn: every orbit, seen from Saturn, thin, with the one it is on bright. Lines for Whole path are built once and kept; only the bright part moves.
- **The other craft:** its marker and name, and its path thin and plain. Nothing is drawn for a craft that is `Carried`.
- **Landing on Titan:** `LandingView` and `LandingAim` take the heights from `GroundFacts`. The side view starts 10 minutes before Entry. The camera comes to 500 km above the ground for the last part of the descent, at least 50 km above it as now, and Titan's globe hides the marker when it is behind. The note says "Path shown as seen from Titan". On the ground, the view turns with Titan.
- **The end:** at 10:32 UTC the marker goes, and the view stays on Saturn.
- **Switching craft:** the camera moves to the other craft in at most 1.5 real seconds, without turning faster than 40° per real second. Switching to a `Carried` craft is not offered (Task 5).

- [ ] **Step 1: Failing tests:**
  - At Entry, Parachute, 60 minutes later and touchdown, Huygens and its site are in view, and the camera is at least 50 km above Titan's ground.
  - `TheGroundStaysInFrontForOneTitanDay`.
  - `MarkerIsHiddenBehindTitan`, and `MarkerIsOnTheEnlargedTitan` with Body size 50.
  - `RunningBackwardsOverTheSeparation`: following Huygens, the view moves to Cassini with no frame where neither is in view.
  - `ADateIn2012`: Cassini and Saturn are in view on the first frame. Building the lines takes under 50 ms.
  - `LongOrbitLineShowsTwoOrbits`: the line runs from the second apoapsis behind to the next one ahead.
  - `WholePathAtSaturnHasEveryOrbit`.
  - `TheEndLeavesSaturnInView`.
  - `VoyagerAndMarsViewsAreUnchanged`: the camera at six Voyager events and at Entry and touchdown of every Mars landing equals main cac4e1d.
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass. **Step 5: Commit** "See Cassini at Saturn and Huygens on Titan".

### Task 5: The panels

**Files:** Modify `MissionsViewModel.cs`, `Views/MissionsPanel.xaml`, `CraftPanel.xaml(.cs)`, `MissionBar.xaml(.cs)`, `MissionMessage.xaml`, `MainWindow.xaml`. Test: `MissionsViewModelTests.cs`, `MissionTextTests.cs`, `MissionWindowTests.cs`.

- **Two buttons** at the top of the facts panel for a mission with two craft: "Cassini" and "Huygens", the followed one pressed. They have names for screen readers, take the keyboard in order, and are not told apart by color alone. A craft that is `Carried` has its button greyed, with the reason beside it: "Huygens rides on Cassini until December 25, 2004."
- The timeline shows which craft each event belongs to, in words ("Huygens: Landing").
- When following Huygens, the facts say "Landed on Titan", "Local time there (a Titan day is 16 Earth days)" and the place. When near a moon, the facts give the moon and its planet.
- The stop says "Stopped one Titan day (16 Earth days) after landing. Press Next event or Play (space bar) to go on."
- After Cassini's end, its end note replaces "After the path ends".
- The key and the list keep their layout. "Outer planets" lists Voyager 1, Voyager 2, Cassini–Huygens.

- [ ] **Step 1: Failing tests:**
  - The texts and buttons in each state of both craft.
  - Start the mission and leave it from each event.
  - Leave from Huygens on the ground. Go from there straight to Perseverance and to Voyager 2: each starts on its own craft, and the remembered state is the first one.
  - The buttons by keyboard, with tab order and spoken names.
  - At 1000×640 nothing is cut off.
- [ ] **Step 2:** fail. **Step 3:** build. **Step 4:** pass. **Step 5: Commit** "Cassini and Huygens in the panels".

### Task 6: Check the real app and report

**Files:** README (missions, credits); create `docs/superpowers/plans/2026-12-17-missions-stage3b-results.md`; add disagreements between sources to `docs/research/scientific-inconsistencies.md` (the research file lists twelve); update the survey's group B table and the design's status line.

- [ ] **Step 1: Snapshots**, and look at each:
  - Huygens at Entry, at Parachute, 1 hour down, at touchdown, and on the ground, each with Feature names off and on.
  - Cassini at Venus, at arrival, at Ta, at Enceladus E2, at equinox, on the first Grand Finale dive, and at the end.
  - Whole path before arrival, and at Saturn.
  - Huygens on the ground with Body size 50.
  - One picture at 1536×816 and one at 1000×640.

  Compare the landing place with Titan's map: it should be on the bright–dark boundary of Adiri and Shangri-La.
- [ ] **Step 2: Real input** through the tests' window harness: start by mouse and by keyboard, switch craft by button and by event, drag during the descent, wheel to the closest distance, type 2012-03-15, run backwards over the separation, and leave.
- [ ] **Step 3: Speed.** Run `--bench` with and without the mission, 3 runs each, alternating, on a quiet computer: Huygens at Entry, Cassini in orbit in 2012, and Whole path at Saturn. The limit is 10%.
- [ ] **Step 4: One review of the whole branch** by a fresh reviewer, with the Review Focus list. Fix what is Important, with a test for each.
- [ ] **Step 5: Results** in plain language: what to try, measured numbers, choices to check, and everything not checked.
- [ ] **Step 6: Commit** "Stage 3B results", then stop. The owner tries it before anything is pushed.
