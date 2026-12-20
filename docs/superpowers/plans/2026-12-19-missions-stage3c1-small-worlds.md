# Missions Stage 3C1: Asteroids and a Comet Implementation Plan

**Status:** approved by the owner on 2026-12-20 ("Build as planned").

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended here) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ride with the five missions that went to live beside an asteroid or a comet, see those worlds in their real shapes, and come down on them with Philae, MASCOT and NEAR.

**Architecture:** Core learns "small worlds": a body with a measured shape, its own spin and a place from JPL, and limits for the camera and the clock that go by its size. The app draws a shape where it drew a ball. Then each mission is its own path file and its own tool, as for the outer five.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tools only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5, §6.2 to §6.5, stage 3 of §7)
**Facts behind this plan:** `docs/research/2026-12-19-small-worlds-sources.md`

---

# For the owner: what you would get

**Five missions, built one at a time,** after the groundwork that they share. You can stop after any of them.

- **NEAR Shoemaker (1996).** Past the dark asteroid Mathilde, a year around Eros, then a landing that it was never built for.
- **Rosetta and Philae (2004).** Ten years to a comet, two years beside it. Philae falls for seven hours, bounces, flies on for nearly two hours, and comes to rest in the shade of a cliff.
- **Hayabusa2 and MASCOT (2014).** To the asteroid Ryugu and back with pieces of it. MASCOT, a lander the size of a shoebox, hops about on it. This July Hayabusa2 flew close past another asteroid, Torifune. It is still flying.
- **OSIRIS-REx and its capsule (2016).** To the asteroid Bennu, down to touch it for a few seconds, and back. The capsule with the pieces comes down in Utah. The craft is now on its way to the asteroid Apophis.
- **Dawn (2007).** Past Mars to Vesta, and on to Ceres: the first craft to orbit two worlds beyond Earth.

**Real shapes,** measured by the missions themselves: the comet with its two lobes, Ryugu and Bennu like spinning tops, Eros, Mathilde, Vesta, Lutetia and Steins. Gaspra, Ida and Mars's moons Phobos and Deimos, now plain balls, get theirs too. So does Arrokoth, if I find a shape that we may use.

**Two new maps:** Vesta and Ceres from Dawn's pictures, Ceres with its bright spots.

## What is solid and what is dashed

Solid means the path was fitted to real tracking, or to what was measured of the craft itself.

| Craft | Solid | Dashed |
|---|---|---|
| NEAR Shoemaker | All of it, from two days after launch to the ground | Nothing |
| Rosetta | Earth in 2005, Mars in 2007, and from January 2014 to the end | The rest of the cruise. ESA's file mixes forecasts and measured parts and does not say which is which |
| Philae | The bounces. They should be right within a few meters | The fall before them. It is a calculation, 11 m off at the end |
| Hayabusa2 | Launch to December 1, 2026 | After that: the forecast, to March 2027 |
| MASCOT | Its fall and its hops, if the paper on it says what I expect | |
| OSIRIS-REx | Launch to January 2025 | After that: the plan, to 2030 |
| The capsule | From its release to the top of the air | Through the air to the ground: a simulation |
| Dawn | Launch to October 31, 2018 | After that, as far as JPL has it: where it should still be circling Ceres |

## Choices I made (change any)

1. **No flicker.** In its lowest long orbit Dawn went round Ceres in about 5 hours, and Bennu turns once in 4. At the speed that suits Cassini, Dawn would go round more than 20 times a second. So when a trip round, or a turn of the world, would take less than 4 seconds on your
   screen, the app shows a time lapse: **the world holds still, the orbit stands as a ring, the marker rests, and a line on the screen says so** ("Dawn circles Ceres every 5 hours: too fast to show"). Near an event the clock slows down, and everything moves as it really did.
2. **The camera comes much closer than now:** to a few times the size of the world, and within a few hundred meters of Philae. Until now it stopped at 300 km.
3. **The shapes are plain gray, lit by the Sun.** Only Vesta and Ceres get a map. Pictures laid over the comet or Ryugu could come later.
4. **No shadows from one part of a world on another.** The app's graphics system does not draw them. So the comet's neck looks brighter than it was, and the cliff does not shade Philae. The message says it.
5. **The comet has no tail or haze.** It is shown as a bare body.
6. **Philae, MASCOT and the capsule are second craft,** chosen with a button, as Huygens is.
7. **The comet, and each asteroid visited, is where JPL has it** in the years of its mission. The app's own simple orbits are too far off, as they were for Gaspra.
8. **Left out:** Hayabusa2's little hopping robots, the capsule it dropped over Australia, and the crater it shot into Ryugu. I found no path for them. The messages name them.
9. **The list** gets a new heading, "Asteroids and comets", by launch date.

## Events

Times are at the spacecraft, UTC. Those marked ✓ are from a file or page read today. **All the others are from memory, and are checked against a page of the space agency in their task.**

| NEAR Shoemaker | |
|---|---|
| 1996-02-17 | Launch |
| 1997-06-27 | Mathilde, about 1,200 km |
| 1998-01-23 | Earth |
| 1998-12-23 | Past Eros: an engine burn had failed, and the arrival had to wait a year |
| 2000-02-14 | Into orbit around Eros, the first around an asteroid |
| 2001-02-12 ✓ | Down on Eros |

| Rosetta and Philae | Craft | |
|---|---|---|
| 2004-03-02 | Rosetta | Launch |
| 2005-03-04 | Rosetta | Earth |
| 2007-02-25 | Rosetta | Mars, about 250 km |
| 2008-09-05 | Rosetta | The asteroid Steins |
| 2010-07-10 | Rosetta | The asteroid Lutetia |
| 2014-01-20 | Rosetta | Wakes after 31 months asleep |
| 2014-08-06 | Rosetta | Arrives at the comet |
| 2014-11-12 08:35 ✓ | Philae | Lets go |
| 2014-11-12 15:34:04 ✓ | Philae | First touch, and it bounces |
| 2014-11-12 17:31:17 ✓ | Philae | Comes to rest |
| 2015-08-13 | Rosetta | The comet is nearest the Sun |
| 2016-09-30 | Rosetta | Down on the comet, the end |

| Hayabusa2 and MASCOT | Craft | |
|---|---|---|
| 2014-12-03 04:22 ✓ | Hayabusa2 | Launch |
| 2015-12-03 | Hayabusa2 | Earth |
| 2018-06-27 | Hayabusa2 | Arrives at Ryugu |
| 2018-10-03 01:57 ✓ | MASCOT | Lets go, and works for 17 hours |
| 2019-02-21 | Hayabusa2 | First touch, for pieces |
| 2019-07-11 | Hayabusa2 | Second touch, near the crater it had made |
| 2019-11-13 | Hayabusa2 | Leaves |
| 2020-12-05 | Hayabusa2 | Earth: the capsule lands in Australia, the craft flies on |
| 2026-07-05 09:30 ✓ | Hayabusa2 | Torifune |

| OSIRIS-REx | Craft | |
|---|---|---|
| 2016-09-08 | OSIRIS-REx | Launch |
| 2017-09-22 | OSIRIS-REx | Earth |
| 2018-12-03 | OSIRIS-REx | Arrives at Bennu |
| 2020-10-20 | OSIRIS-REx | Touches Bennu and takes its sample |
| 2021-05-10 | OSIRIS-REx | Leaves |
| 2023-09-24 10:42 ✓ | Capsule | Lets go |
| 2023-09-24 14:55 ✓ | Capsule | Lands in Utah, by the simulation (the published time is checked) |
| 2029-04 | OSIRIS-REx | Apophis (planned) |

| Dawn | |
|---|---|
| 2007-09-27 | Launch |
| 2009-02-18 | Mars, about 550 km |
| 2011-07-16 | Into orbit around Vesta |
| 2012-09-05 | Leaves Vesta |
| 2015-03-06 | Into orbit around Ceres |
| 2018-06 | Its lowest orbits, over the bright spots of the crater Occator |
| 2018-10-31 | No call home: out of fuel |

**Downloads:** about 800 MB from NASA's and USGS's archives into the tools' cache, which git ignores. Most of it is one Rosetta file and the two maps. At most 11 MB is added to the app.

## What could go wrong

- **The ground.** The paths, the shapes and the spins come from different teams. If Philae ends 20 m above the ground or inside it, I will show you before bending anything.
- **Torifune.** Its own place may not be known well enough to show a pass of under a kilometer. Then the message gives the published distance, and the picture does not pretend.
- **The groundwork is the hard part:** three of the nine tasks. The shapes show after the second, the first mission after the fourth.

**How I would build it:** by myself, one task after another, with one fresh reviewer after the groundwork and one at the end. That should use less of your plan than two agents for each task, as for the outer five. The price: a mistake in a single mission may be found later.

---

## Global Constraints

- Work on the local branch `missions-small-worlds` in `C:\repos\SolarSystem3D`, from main 2a4dbc8. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore:** `IBodyRotation` is public, so the spins are classes of this app.
- **Solid line = fitted to real tracking or to measurements of the craft itself. Dashed = anything else.** A file whose notes do not say how it was made is dashed.
- Accuracy against the source: 10 m within 100 km of a small world, 2 m for Philae and MASCOT from release to rest, 1 km for the capsule; otherwise as before (100 km within 1 million km of a body passed, 10,000 km in cruise).
- A craft that rests on a small world is within 5 m of the drawn shape, or the owner is asked.
- Every distance in a message is the path's own, to three figures at most, and within 1% of the published one. Where it is not, the message uses the path's and the disagreement goes to `docs/research/scientific-inconsistencies.md`.
- The sixteen missions in the app keep working exactly as now: positions, labels, camera, pace, texts, whole path. Every existing test passes; a test changes only where this plan names it (the list of missions; Gaspra, Ida, Arrokoth, Phobos and Deimos as shapes).
- **Nothing flickers:** no marker, small world or line of the new missions goes round faster than once in 4 real seconds. No frame speeds up the clock more than 3 times.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline.
- **Speed:** the app's own work for a frame while riding along is at most 1.5 times Voyager 2's cruise in the same harness in a Release build, 95% of frames under 13 ms. Nothing after the first second of a mission stalls the window for over 0.1 s.
- Sizes: the five `.paths` files together at most 6 MB, all shapes together 2 MB, the two maps 2.4 MB.
- Pictures only from the app's own `--snapshot`. No screen capture. At most 10 launches in a row. Tests stay off the screen and take no focus.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details. Any command given to the owner to start the app uses `explorer.exe`.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **A speed chosen by hand.** At "1 day / s" beside Bennu the world turns 5 times a second. The time lapse must hold there too, not only on Auto. Pinned in Task 3.
2. **Explore without a mission.** Going to Eros, Bennu, 67P or Phobos from the search shows the shape from close up, turning, and lit from the right side. Outside the years of the mission the world still has one place and no jump. Pinned in Task 2.
3. **A downloaded catalog** that leaves out Steins, Torifune or Ryugu, or replaces 67P with a newer orbit while its mission is on. Pinned in Task 1.
4. **Body size 50 with the craft 10 km from the comet.** The craft is then inside the enlarged shape. A note says so, and nothing is drawn inside out. Pinned in Task 3.
5. **Running backwards** from Philae at rest over both bounces to the release, and stepping by 1 h over them. Pinned in Task 5.

---

### Task 1: Small worlds in Core

**Files:** Create `src/SolarSystem3D.Core/SmallWorlds/SmallWorld.cs`, `SmallWorldCatalog.cs`, `SpinModel.cs`, `BodyShape.cs`, `ShapeData.cs`, `Data/Embedded/Shapes/shapes.bin`, `SHAPES-CREDITS.md`, `tools/shapes/build_shapes.py`. Modify `Missions/MissionSmallBodies.cs`, `SurfaceHeight.cs`, `LandingSite.cs`, `Data/CatalogReader.cs`, `Bodies/BodyTypes.cs`. Test: `SmallWorldTests.cs`, `ShapeTests.cs`.

**Interfaces — Produces:**

```csharp
/// The triangles of a world in its own turning axes, in km from its center. Corners are wound so that their normals point outward.
public sealed class BodyShape
{
    public IReadOnlyList<Vector3d> CornersKm { get; }
    public IReadOnlyList<int> Triangles { get; }          // three to a triangle
    public double GreatestRadiusKm { get; }
    public double HeightKm(Vector3d bodyFixedKm);         // from the nearest point of the surface; negative inside
    public Vector3d? GroundBelow(Vector3d bodyFixedKm);   // where the line to the center meets the surface, outermost
}
public sealed record SmallWorld(string Id, string Name, IBodyRotation Spin, BodyShape? Shape, int? TrackId, double MeanRadiusKm, string Source);
public static class SmallWorldCatalog
{
    public static IReadOnlyList<SmallWorld> All { get; }
    public static bool TryGet(string bodyId, out SmallWorld world);
}

public sealed class SteadySpin : IBodyRotation;  // pole, prime meridian, rate, rate of change (IAU form)
public sealed class TabledSpin : IBodyRotation;  // 67P: unit quaternions at given dates, turned evenly between them; outside its dates it goes on at the last rate

// LandingSite gains:  Vector3d? BodyFixedKm { get; init; }   // a place on a shape; latitude and longitude are then only for the text
```

- `MissionSmallBodies` takes its list from `SmallWorldCatalog` and also covers comets and the dwarf planet Ceres. 67P keeps its class `Comet`, whose `IsSungrazer` reads a `KeplerOrbit`: it must not throw with another orbit.
- The 2015 pass of 67P has its own orbit in Horizons (record 90000703). Its track covers 2013 to 2017 and glides to the app's own orbit over a year on each side.
- `shapes.bin`: one file, little-endian, corners as 16-bit parts of the greatest radius, at most 25,000 triangles for 67P and Eros and 12,000 for the others.
- `SurfaceHeight.Km` uses the shape where there is one. `HeightKm` must take under 0.05 ms with 25,000 triangles: sort the triangles into cells by direction when the shape is first used, away from the thread that draws.

- [ ] **Step 1:** `build_shapes.py`: read each source, reduce it, write `shapes.bin`; print the volume and the greatest difference from the source. Read and record each shape's terms. Leave out, and report, a shape that may not be passed on.
- [ ] **Step 2: Failing tests:**
  - `EveryShapeIsClosedAndFacesOutward`: volume positive, every edge in exactly two triangles.
  - `VolumesMatchThePublished`: within 1%, each figure from its paper.
  - `HeightAboveAShapeIsRight`: against a ball and a cube made in the test, and against NASA's toolkit at 200 stored points of 67P, within 1 m.
  - `SpinsMatchNasasToolkit`: every world, 20 dates, within 0.01°. `TheCometsSpinFollowsItsTable`.
  - `ACometInPlaceDoesNotThrow`; `ADownloadedCatalogWithoutItStillHasIt` (Steins, Torifune, Ryugu, 67P); `SixteenMissionsUnchanged`.
- [ ] **Step 3:** run them, see them fail. **Step 4:** implement. **Step 5:** run everything.
- [ ] **Step 6: Commit** "Small worlds: real shapes, their own spins, in JPL's place".

### Task 2: Drawing the shapes

**Files:** Create `src/SolarSystem3D.App/Rendering/ShapeRenderer.cs`. Modify `SceneRenderer.cs`, `GlobeRenderer.cs`, `Controllers/SceneController.cs`. Test: `ShapeSceneTests.cs`.

**Interfaces — Consumes:** Task 1. **Produces:** `internal bool IsDrawnAsShape(CelestialBody body)` on `SceneRenderer`.

- A world with a shape is drawn with it wherever it was a ball. In plain gray (`Palette.RockBall`), with smooth normals, lit from the Sun. It is in the scene only when it is at least as large as its dot (`UpdatePassedAsteroids`).
- "Body size" makes it larger, and its turning goes with the clock.
- Names and lines behind a shape are hidden by the largest ball that fits inside it, so that nothing near its edge vanishes wrongly.
- Going to such a world in Explore puts the camera at 6 times its greatest radius, not at 300 km.
- `--snapshot` takes their ids.

- [ ] **Step 1: Failing tests:** `AWorldWithAShapeIsDrawnWithIt`; `TheSunlitSideIsBright` (render it, compare the two halves); `ItTurnsWithTheClock`; `GoingToItShowsItLarge` (a quarter to two thirds of the view's height, for Eros, Bennu, 67P and Phobos); `ItIsADotUntilItIsLargeEnough`; `NoTrianglesBesideIt` (the test of December 19, with the new worlds).
- [ ] **Step 2:** see them fail. **Step 3:** implement. **Step 4:** a picture of every shape beside a published photo of it, from the same side. Look at each: a mirrored shape is the likeliest mistake.
- [ ] **Step 5: Commit** "Asteroids, a comet and Mars's moons in their real shapes".

### Task 3: Riding and landing at a small world

**Files:** Create `Missions/ViewLimits.cs`, `Missions/TimeLapse.cs`. Modify `Missions/RideCamera.cs`, `LandingView.cs`, `GroundFacts.cs`, `MissionPace.cs`, `MissionSession.cs`, `MissionFacts.cs`, `MissionMessages.cs`, `Spacecraft.cs`; App: `MissionController.cs`, `SceneController.cs`, `MissionRenderer.cs`, `LabelOverlay.cs`. Test: `SmallWorldRideTests.cs`, `TimeLapseTests.cs`, `MissionSceneTests.cs`.

**Interfaces — Produces:**

```csharp
/// How close a view may come, by the size of the world it is at. For every planet and moon in the app now: exactly today's numbers.
public readonly record struct ViewLimits(double ClosestKm, double ClosestNearGroundKm, double NearGroundKm)
{
    public static ViewLimits For(string? bodyId, double distanceKm);
}

/// When the clock runs so fast that a trip round, or a turn of the world, takes less than FastestSeconds of real time.
public static class TimeLapse
{
    public const double FastestSeconds = 4;
    public static TimeLapseState At(Spacecraft craft, SolarSystem system, double jdTT, double clockRate, TimeLapseState before);
}
public sealed record TimeLapseState(bool HoldsCraft, bool HoldsWorld, double? TripHours, string Note);
```

- **Limits at a small world of greatest radius R:** closest 4 R from the craft in orbit, 0.3 km near the ground, near the ground below 2 R. They change over gradually between 100 R and 400 R from it, so the camera never jumps.
- **Time lapse:** the ring is the orbit that the craft is on (`PathLines.OrbitAt`). The marker rests where it was when the lapse began; a craft that is not in a closed orbit keeps moving. It begins at 4 seconds a turn and ends at 5, so that it does not switch to and fro. The note is at least size 14, below the path note. The facts in the panel go on with the clock. Planets with globes keep their behavior of today.
- **On Auto** the clock slows around an event as now. Between two events at one world it runs at most 5 days per second.
- **Landing:** the side view of Mars and Titan, with `ViewLimits`. "Up" is square to the ground below the craft, averaged over 0.2 R, not away from the center: on the comet the two can differ a lot.

- [ ] **Step 1: Failing tests,** on a made-up world of 2 km with a craft in a 5-hour orbit:
  - `TheCameraComesAsCloseAsTheWorldIsSmall`; `TodaysLimitsForEveryOldBody`.
  - `NothingGoesRoundFasterThanOnceInFourSeconds`: every frame, on Auto and at each speed by hand.
  - `TheNoteSaysWhy`; `TheLapseDoesNotSwitchToAndFro`; `LeavingTheLapseDoesNotJump` (the marker glides for 1 second).
  - `ALandingOnAShapeEndsOnIt`; `BodySize50SaysWhereTheCraftIs`.
- [ ] **Step 2:** see them fail. **Step 3:** implement. **Step 4:** run everything. **Step 5:** one fresh review of Tasks 1 to 3; fix what matters, each with a test that failed first.
- [ ] **Step 6: Commit** "Riding along at a small world: close views, landings, and a time lapse instead of flicker".

### Task 4: NEAR Shoemaker

**Files:** Create `tools/missions/build_near_paths.py`, `Data/Embedded/Missions/near.paths`, `NEAR-CREDITS.md`, `tests/SolarSystem3D.Tests/Data/Missions/near-reference.json`. Modify `MissionCatalog.cs`, `tools/missions/README.md`. Test: `MissionPathTests.cs`, `MissionCatalogTests.cs`, `MissionPaceTests.cs`, `NearSceneTests.cs`.

| From | Source | Center | Label |
|---|---|---|---|
| file start, 1996-02-19 | Horizons -93 | 399, then 10 | 0 |
| 1996-05-31 | `near_cruise_nav_v1.bsp` | 10; 20000253 at Mathilde, 399 at Earth, 20000433 at Eros in 1998 | 0 |
| 2000-01-01 | `near_erosorbit_nav_v1.bsp` | 20000433 from 2000-02-01 | 0 |
| the end of that file, 2001-02-12 | `near_eroslanded_nav_v1.bsp` | on the ground | `LandingSite` with `BodyFixedKm` |

- The file's end (19:44:16 UTC) and the published touchdown may differ: the published one can be the time the signal reached Earth. The message uses the time at the craft and says which it is.

- [ ] **Step 1:** build the data; print every join. Stop if the landed place is more than 100 m from the shape.
- [ ] **Step 2: Failing tests:** `NearMatchesItsSource`; `ClosestApproachesMatchThePublished`; `ItEndsOnTheGroundOfEros`; its events and search ("eros", "asteroid", "landing"); the speed limits of the constraints, by the play-through of the outer five.
- [ ] **Step 3:** the mission. **Step 4:** the older tools still give the files in git, byte for byte. Pictures at each event.
- [ ] **Step 5: Commit** "NEAR Shoemaker: Mathilde, Eros and a landing".

### Task 5: Rosetta and Philae

**Files:** as Task 4 with `build_rosetta_paths.py`, `rosetta.paths`, `ROSETTA-CREDITS.md`, `rosetta-reference.json`, `RosettaSceneTests.cs`; also `PathLabel.cs`, `MissionCraft.cs`.

| Craft | From | Source | Label |
|---|---|---|---|
| -226 | 2004-03-02 | `ORHR…00122` | 1, or 0 where a note proves it |
| -226 | Earth 2005, Mars 2007 | `ORER…00031`, `ORMR…00052` | 0 |
| -226 | 2014-01-01 to the published end on 2016-09-30 | `RORB_DV_257_03`, center 1000012 | 0 |
| -226800 | release | `LORB_SUN_J2000_SDL_V1_1`, taken from the comet's center with the comet file that belongs to it | 3 |
| -226800 | 2014-11-12 15:34:04 UTC | `LORB_C_G_FIXED_RBD_7_V2_0`, turned with `CATT_DV_257_03` | 0 |
| -226800 | 17:31:17 UTC | `SPICE_PHILAE_CFF_SONC_V2_0` | on the ground, `BodyFixedKm` |

- Label 1 reads "Approximate (JPL design path)", which is wrong for ESA's file. A craft can now name a label itself, beside its sentence (`AccuracyOf`): `IReadOnlyDictionary<PathLabel, string>? NameOf { get; init; }`, here "Approximate (ESA's mission file)".
- The comet's own path jumps by tens to hundreds of km where ESA joined its batches. The craft's track is centered on the comet, so this does not move one from the other.
- The fall ends 11 m and 5.1 s off the start of the bounces. The **dashed** part is eased onto the solid one over its last hour.
- Steins and Lutetia are in Horizons' place, with their shapes.

- [ ] **Step 1:** build the data. Stop if Philae at rest is more than 20 m from the shape, or a bounce goes more than 5 m into it.
- [ ] **Step 2: Failing tests:** `RosettaAndPhilaeMatchTheirSources`; `TheBouncesAreSolidAndTheFallIsDashed`; `PhilaeTouchesTheGroundAndNeverGoesThroughIt`; `RunningBackwardsOverTheBouncesJumpsNowhere`; `PhilaeRidesOnRosettaUntilItsRelease`; events and search ("comet", "67p", "philae", "landing").
- [ ] **Step 3:** the mission. **Step 4:** pictures: the arrival, the release, each touch, the rest, the end.
- [ ] **Step 5: Commit** "Rosetta and Philae at comet 67P".

### Task 6: Hayabusa2 and MASCOT

**Files:** as Task 4 with `build_hayabusa2_paths.py`, `hayabusa2.paths`, `HAYABUSA2-CREDITS.md`, `hayabusa2-reference.json`, `Hayabusa2SceneTests.cs`.

- Sources in the order of the research page. Center 162173 for the stay at Ryugu, from `hyb2_hpk_20180627_20191119_v01.bsp` with the file of Ryugu that belongs to it, `2162173_ryugu_hpk_proximity_v01.bsp`. Label 0 to 2026-12-01, then 2.
- MASCOT: read Scholten et al. (2019) first. Measured from pictures: 0. Otherwise 3.
- Torifune (98943): compare the path's closest distance with JAXA's. If the asteroid's own uncertainty is larger than that distance, the message gives JAXA's figure and says that the picture cannot show it exactly.
- The two touches are events, not landings: the path goes on.

- [ ] **Step 1:** build the data; print the height above the shape at both touches and for MASCOT. Over 10 m: stop and look.
- [ ] **Step 2: Failing tests:** `Hayabusa2MatchesItsSources`; `BothTouchesReachTheGround`; `MascotRestsOnRyugu`; `TorifuneIsPassedOnJuly5`; `NowShowsHayabusa2WithTheRightLabel`; events and search ("ryugu", "sample", "japan").
- [ ] **Step 3:** the mission. **Step 4:** pictures. **Step 5: Commit** "Hayabusa2 and MASCOT at Ryugu".

### Task 7: OSIRIS-REx and its capsule

**Files:** as Task 4 with `build_osirisrex_paths.py`, `osirisrex.paths`, `OSIRISREX-CREDITS.md`, `osirisrex-reference.json`, `OsirisRexSceneTests.cs`; also `GroundFacts.cs`.

- Horizons -64, centered on 2101955 at Bennu; NAIF's `od044` file where Horizons' list has none (2018-03-01 to 08-01). Label 0 to the end of the tracking in the last solution, then 2, to 2030-03-22.
- Capsule -64090: label 0 from `…od383a_v1.bsp`, label 3 from `…edlp_v1.bsp`, the dashed part eased onto the solid one. Its `LandingSite` is the first on Earth, so `GroundFacts` gains Earth, and the place comes from NASA's page.
- Apophis gets its track. Its event is marked as planned.

- [ ] **Step 1:** build the data; print the height at the touch of 2020-10-20. Over 10 m: stop and look.
- [ ] **Step 2: Failing tests:** `OsirisRexMatchesItsSources`; `TheTouchReachesBennu`; `TheCapsuleLandsInUtah`; `AfterTheTrackingItIsDashed`; events and search ("bennu", "sample", "utah", "apophis").
- [ ] **Step 3:** the mission. **Step 4:** pictures. **Step 5: Commit** "OSIRIS-REx at Bennu, and the capsule in Utah".

### Task 8: Dawn, with Vesta and Ceres

**Files:** as Task 4 with `build_dawn_paths.py`, `dawn.paths`, `DAWN-CREDITS.md`, `dawn-reference.json`, `DawnSceneTests.cs`; also `Assets/Maps/vesta.jpg`, `ceres.jpg`, `Assets/Maps/CREDITS.md`, `tools/maps/prepare_maps.py`, `check_maps.py`, `Globes/GlobeCatalog.cs`.

- Horizons -203, centers 20000004 and 20000001. Label 0 to 2018-10-31, then 2 as far as JPL has it.
- **Every orbit is kept,** well over 1,000 at Ceres. The file is at most 3 MB. If it is more, the fit in the lowest orbits may be loosened to 100 m, but no orbit is left out.
- The map of Vesta lies on its shape, that of Ceres on its ellipsoid. `check_maps.py` gets two named craters on each, away from the zero of longitude, so that a map or a shape turned the wrong way is refused. Both in black and white, as delivered, and the caption says so.
- The names of features for both from the USGS Gazetteer, as for Mercury.

- [ ] **Step 1:** the maps and their checks. **Step 2:** build the data.
- [ ] **Step 3: Failing tests:** `DawnMatchesItsSource`; `NothingFlickersInTheLowestOrbit`; `VestaAndCeresAreWhereJplHasThem`; `TheBrightSpotsAreInOccator`; events and search ("vesta", "ceres", "ion").
- [ ] **Step 4:** the mission. **Step 5:** pictures. **Step 6: Commit** "Dawn at Vesta and Ceres, with their maps".

### Task 9: Documents and last checks

- [ ] README (the list of missions, the shapes, the credits), the research pages, the disagreements found, the spec's status. A results page like that of the outer five, with what was not checked.
- [ ] All tests. The play-through of all 21 missions in Release on a quiet computer, one process each.
- [ ] One fresh review of the whole branch on the most capable model, with this plan, the spec and the Review Focus. Fix what matters, each with a test that failed first.
- [ ] The Release build for the owner to try. Nothing pushed.
