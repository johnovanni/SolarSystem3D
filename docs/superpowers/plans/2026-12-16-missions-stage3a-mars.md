# Missions Stage 3A: The Mars Landers Implementation Plan

**Status:** approved by the owner on 2026-12-16 ("Build the Mars group as planned").

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fly to Mars with eight missions, from launch to the ground, and stay at the landing place as Mars turns.

**Architecture:** The path tool gets a second data set, `mars.paths`, in the format the Voyagers use. Core gets a landing site that turns with its planet, a state for "in orbit, orbit not drawn", and mission-specific sources and scales in place of the Voyager-only ones. The app gets a side view of a landing and an automatic speed that stays calm on the ground.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy and spiceypy for the data tool only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5, §6.3 to §6.5, stage 3 of §7)
**Facts behind this plan:** `C:\repos\SolarSystem3D\docs\research\2026-12-16-spacecraft-path-survey.md`

---

# For the owner: what you would get

**Stage 3 has 25 missions. I suggest four groups,** each tried by you before the next, as with the Voyagers:

| Group | Missions | New things the app learns |
|---|---|---|
| **A. Mars** (this plan) | Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance, and China's Tianwen-1 with its Zhurong rover | Landing on a turning planet |
| B. Outer planets | Pioneer 10 and 11, Galileo, Cassini with Huygens, New Horizons, Juno | Years in orbit, two craft in one mission, landing on Titan |
| C. Venus, Mercury, comets and asteroids | Mariner 2, MESSENGER, BepiColombo, NEAR Shoemaker, Rosetta with Philae, Hayabusa2, OSIRIS-REx, Dawn | Tiny worlds |
| D. The Moon | Artemis I and II, Chandrayaan-3 | Days instead of years, seen from Earth and the Moon |

Mars comes first because you asked for the landers, and all eight need the same new piece: a landing. Huygens uses that piece again in group B.
**If you would rather have Titan first, say so.** Then B goes first and takes the landing work with it.

**A Mars mission on the screen:** launch from Earth, the curve to Mars over about seven months, then the view moves to the side. You see the craft come in, curve
down and touch the ground. The marker stays at the landing place as Mars turns through one day and night, and then the clock stops.

**What is solid and what is dashed**

| Mission | Solid | Dashed |
|---|---|---|
| Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance | All of it, to the ground | Nothing |
| Pathfinder | February 1997 to 9 km above the ground, the last part from what the probe itself measured (found on 2026-12-16) | The first two months (calculated), 49 seconds before the measurements start, and the last two minutes |
| Tianwen-1 | July to November 5, 2020 (tracked by volunteers) | November to its arrival, and the landing. Its three months in orbit are not drawn |

## Choices I made (change any)

1. **Four groups, Mars first.**
2. **Tianwen-1's last three months to Mars are dashed.** The design had them solid. JPL's notes and a position the probe itself radioed home show that they are a forecast, 516 km off near the end.
3. **The path into Mars for Tianwen-1 uses the probe's own radioed position** of February 7, 2021, because it fits the real arrival better than JPL's copy.
4. **The last part of each descent is moved up by a few km to meet the app's Mars.** The app's Mars is smooth, and the real ground at the landing places is up to 5 km lower. The credits say by how much.
5. **After a landing the clock runs one Mars day and stops.** Later events, such as a last message years later, are one click away. Running years in seconds would make day and night flicker.
6. **The rovers' drives are not drawn.** The marker stays at the landing place, and the message says so.
7. **The other paths start when JPL's files do,** up to about an hour and a half after launch, as with the Voyagers. Only Pathfinder's missing two months are filled in.

---

## Global Constraints

- Work on a local branch `missions-mars` in `C:\repos\SolarSystem3D`, from main 5470219. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore.**
- **Solid line = fitted to real tracking. Dashed = anything else.** Labels, word for word: "Tracked", "Approximate (JPL design path)", "Predicted", "Calculated", and new: "Tracked by volunteers, unofficial" (solid).
- Accuracy against the source: 100 km within 1 million km of a planet; 10,000 km in cruise; calculated interplanetary pieces within 0.3% of the path's length.
- Every landing marker is within 1 km of the published place, along the ground.
- The Voyager missions keep working exactly as now. Every existing test passes; a test may change only where this plan names the change.
- Nothing depends on sound. Nothing is shown by color alone. New text is at least size 14. Everything works from the keyboard. US spelling. Works offline.
- **Nothing flickers:** on the ground the automatic speed is never above one hour per real second.
- A mission slows the view by at most 10%. `mars.paths` is at most 1 MB.
- Pictures only from the app's own `--snapshot`. No screen capture. Few launches. Tests stay off the screen and take no focus.
- Requests to outside services use the user agent `SolarSystem3D-tools` and no personal details.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Running backwards, or typing a date, across a landing** (from the ground back into the descent, or from 2018 to 1950): the craft goes back up the same path, nothing jumps, and the view follows. Pinned in Tasks 2 and 4.
2. **Landing place on the far side or the night side of Mars:** the marker is hidden by the globe when it is behind it, and can be found when it is in the dark. Pinned in Task 4.
3. **"Body size" above 1:** the marker on the ground stays on the ground of the enlarged Mars, not inside it. Pinned in Task 4.
4. **Dates in Tianwen-1's three months in orbit:** the app says why there is no marker, and Ride along shows Mars. Pinned in Tasks 2 and 5.
5. **The mission list with ten missions in a 1000×640 window:** it scrolls, and the list, search and key still fit. Pinned in Task 5.

---

### Task 1: The Mars path data

**Files:**
- Modify: `tools/missions/build_paths.py` (choose a set: `build_paths.py <fetch|build|reference|check> [voyager|mars]`, default `voyager`), `tools/missions/README.md`
- Create (written by the tool): `src/SolarSystem3D.Core/Data/Embedded/Missions/mars.paths`, `MARS-CREDITS.md` beside it, `tests/SolarSystem3D.Tests/Data/Missions/mars-reference.json`

**Interfaces — Produces:** tracks -530, -254, -253, -84, -76, -189, -168, -9901491 in format `SS3DPTH1`. New label code `4` = Tracked by volunteers. Centers: 10, 399 (first 3 days), 499 (last 5 days before arrival). Each landed track ends **at touchdown, on the landing site**; -9901491 has a gap in orbit and a second part for its descent.

**Sources**

| Track | From | Source | Label |
|---|---|---|---|
| -530 | launch, 1996-12-04 06:58 UTC | Calculated: Earth at launch to the craft on 1997-02-04 02:31 TDB, under the Sun's gravity | 3 |
| -530 | 1997-02-04 02:31 | Horizons | 0 |
| -530 | 1997-07-04 16:51 TDB | Straight from the last Horizons position to the site at 16:56:55 UTC | 3 |
| -254, -253 | file start | NAIF `MER/kernels/spk/mer2_cruise.bsp` + `mer2_edl_rcb_v1.bsp`; `mer1_cruise.bsp` + `mer1_edl_rcb_v1.bsp` | 0 |
| -84 | file start | `PHOENIX/kernels/spk/phx_cruise.bsp` + `phx_edl_rec_traj.bsp` | 0 |
| -76 | file start | `MSL/kernels/spk/msl_cruise_v1.bsp` + `msl_edl_v01.bsp` | 0 |
| -189 | file start | `INSIGHT/kernels/spk/insight_cru_ops_v1.bsp` + `insight_edl_rec_v1.bsp` | 0 |
| -168 | file start | `MARS2020/kernels/spk/m2020_cruise_od138_v1.bsp` + `m2020_edl_v01.bsp` (use body -168031, the rover's motion sensor: about a meter off, and needs no rover attitude) | 0 |
| -9901491 | 2020-07-23 06:00 | Horizons | 4 |
| -9901491 | 2020-11-05 | Horizons | 2 |
| -9901491 | 2021-02-05 | Coasting from the radioed position of 2021-02-07 23:23:03.7441 UTC, both ways, under Mars and the Sun, to 2021-02-10 12:00 UTC | 3 |
| -9901491 | 2021-05-14, the last hour | From the radioed position of 18:05:05.3488 UTC after the burn (https://destevez.net/2021/05/tianwen-1-landing/), coasted to 125 km up, then straight to the site at 23:18 UTC | 3 |

- [ ] **Step 1: Read the notes** inside each NAIF file. If one does not say it is a reconstruction or a fit, label it 1 or 2 as its notes say, and record it. Record each file's SHA-256.
- [ ] **Step 2: Tianwen-1's frame after February 8.** Its Mars-centered positions use axes that the volunteers could match only to about 100 km (https://destevez.net/?p=9635). Try the axes with the 2021-02-08 22:14:25.0493 UTC position against the coasted path. If they agree within 200 km, use them for the descent. If not, draw only a straight dashed line from 125 km above the site, and say so in the credits.
- [ ] **Step 3: Landing places.** For each, read latitude, longitude and the time of touchdown from a named NASA page, NAIF landing-site file, or paper, in the map grid in use today (IAU 2000, planetocentric latitude, east longitude). Record the page. For Pathfinder, confirm that JPL's 326.476° E is on the older grid. For Zhurong, use a paper or a USGS or HiRISE page, not an encyclopedia.
- [ ] **Step 4: Meet the ground.** The end of each descent is moved onto the site on Mars's IAU ellipsoid with the existing correction method, fading from nothing at 125 km up to all of it at touchdown. Stop if one is over 10 km, except Pathfinder's, which is calculated. Print and record each.
- [ ] **Step 5: Join and fit** as for the Voyagers: 1 km near planets, 10 km in cruise, **0.1 km below 1,000 km up**. Solid pieces bend only toward solid ones. Print every correction. Stop if a tracked piece needs more than 1,000 km.
- [ ] **Step 6: Reference and check.** 20 random dates per label per craft from the original sources, every minute of each descent, and the touchdown. The calculated start of Pathfinder: run the same method on the other six and require at most 0.3%; write the measured errors (0.018% to 0.080% so far) in the credits. Size at most 1 MB.
- [ ] **Step 7: Prove the Voyagers did not change:** `build voyager` gives a file with the same SHA-256 as the one in git.
- [ ] **Step 8: Commit** "Paths of eight Mars missions, and the tool that makes them".

### Task 2: Landing sites, states and labels (Core)

**Files:** Create `src/SolarSystem3D.Core/Missions/LandingSite.cs`; modify `PathData.cs`, `PathLabel.cs`, `Spacecraft.cs`, `Mission.cs`, `MissionSession.cs`. Test: `tests/SolarSystem3D.Tests/LandingTests.cs`, `MissionPathTests.cs`, `MissionSessionTests.cs`.

**Interfaces — Produces:**

```csharp
public enum PathLabel { Tracked, Approximate, Predicted, Calculated, TrackedByVolunteers }

/// A place on a body's surface that turns with it.
public sealed record LandingSite(string BodyId, double LatitudeDeg, double EastLongitudeDeg, DateTime TouchdownUtc, string Place)
{
    /// From the body's center, AU, J2000 ecliptic, on its IAU ellipsoid. Latitude is planetocentric.
    public Vector3d FromCenterAt(double jdTT);
    /// The same, for a body drawn larger than life.
    public Vector3d FromCenterAt(double jdTT, double drawScale);
}

// Mission gains:
//   LandingSite? Landing;  string Source;  string? AccuracyNote;  DateTime EndUtc (Voyagers and landers: 2050-01-01)
// Spacecraft gains:
//   LandingSite? Landing;  bool IsLanded;          // true from touchdown on
public enum MissionState { None, BeforeLaunch, Flying, InOrbit, Landed, AfterEnd }
```

- `PathData.Default` joins every embedded `*.paths` file. Two files with the same track id are refused, naming both.
- From touchdown on, the craft is at its landing site until `EndUtc`. `InOrbit` is a gap inside a craft's track; `HasPosition` is false there, and `Position` is the center of the body it orbits.
- `PathTrack.LabelAt` and drawing are unchanged for the Voyagers.

- [ ] **Step 1: Failing tests:**
  - `MarsPathsMatchTheirSources`: every reference row within 100 km near Mars and Earth, 10,000 km in cruise.
  - `EveryLandingIsAtThePublishedPlace`: within 1 km, for all eight, at touchdown, 12 hours later and ten years later.
  - `TouchdownIsWithinAMinuteOfThePublishedTime`.
  - `TheCraftDoesNotJumpAtTouchdown`: 1 second either side, under 1 km beyond its motion, in both directions of time.
  - `TheLandingSiteTurnsWithMars`: after one Mars day (88,775.244 s) it is back within 5 km from Mars's center; after half of one it is on the other side.
  - `ALandedCraftStaysOnAnEnlargedMars`: with scale 50, its distance from the center is 50 times the ellipsoid's radius there.
  - `NoDescentGoesBelowTheGround`: every second of every descent, height at least -0.1 km.
  - `OnlyTheRightPiecesAreSolid`: one date in each row of the source table, with its label and `IsSolid`.
  - `TianwenHasNoPositionInOrbit`: 2021-03-15 gives `InOrbit`; 2021-05-16 gives `Landed`.
  - `VoyagersAreUnchanged`: positions and labels on 40 dates equal to those stored from main 5470219.
- [ ] **Step 2:** run them, see them fail. **Step 3:** implement. **Step 4:** run everything.
- [ ] **Step 5: Commit** "Land a spacecraft on a turning planet".

### Task 3: The eight missions and the pace

**Files:** Modify `MissionCatalog.cs`, `MissionPace.cs`, `MissionMessages.cs`, `MissionFacts.cs`, `PathExtent.cs`; hand-kept part of `MARS-CREDITS.md`. Test: `MissionCatalogTests.cs`, `MissionPaceTests.cs`, `MissionFactsTests.cs`, `MissionMessageTests.cs`.

**Missions**, group "Mars", in order of launch. Ids: `pathfinder`, `spirit`, `opportunity`, `phoenix`, `curiosity`, `insight`, `perseverance`, `tianwen-1`. Operators: "NASA"; "China (CNSA)".

**Events** for each: Launch; Entry ("Entering the atmosphere", where the height is 125 km); Landing (the place in words, and that the marker stays there). Then:
- Pathfinder: last message, 1997-09-27. Spirit: last message, 2010-03-22. Opportunity: last message, 2018-06-10. Phoenix: last message, 2008-11-02. InSight: end of mission, December 2022.
- Curiosity: none after landing. Perseverance: first flight of the Ingenuity helicopter, 2021-04-19.
- Tianwen-1: in orbit around Mars, 2021-02-10; the Zhurong rover lands, 2021-05-14 23:18 UTC; the rover's last activity, May 2022.

**These dates are from memory or one page. Check each against a NASA, CNSA or journal page, and record the page.** If only a day is known, use 12:00 and show only the day. Messages are one or two plain sentences under 160 characters. Say "NASA says" nowhere; put disagreements in the credits.

**Pace.** Slow half widths: Entry 5 minutes, Landing 10 minutes. From touchdown on, Auto runs at most one hour per real second, and `MissionPace` gives a stop one Mars day after touchdown:

```csharp
/// Where the automatic speed stops the clock: a Mars day after a landing, or null. Choosing an event, or Play, goes on from there.
public static DateTime? StopAfter(Mission m, DateTime utc);
```

**Facts.** When landed: "Landing place" with latitude and longitude, "On the surface since", "Local time there" in hours (a Mars day divided in 24), distance from Earth and light time. No speed, height or nearest planet. During the descent the height is above the landing place. "Source" comes from the mission, not the fixed Voyager text. The inferred-tracking sentence stays for the Voyagers only.

**Whole path** for a mission that stays inside Jupiter's orbit fits the orbit of the farthest planet visited, not Jupiter's.

- [ ] **Step 1: Failing tests:** every launch-to-landing run takes 45 to 120 real seconds on Auto; the rate changes by at most 3× in 0.5 real seconds; on the ground never above 3,600; `AutoStopsOneMarsDayAfterLanding`; `NextEventAfterTheStopWorks`; every event is at a moment that has a position, or is `InOrbit`; `EntryIsAt125Km` within 1 km; message heights and dates agree with the path; facts rows for cruise, descent, orbit and ground; `MarsWholePathFitsMarsOrbit` and `VoyagerWholePathIsUnchanged`; search finds "mars", "china", "zhurong", "ingenuity" and "rover".
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass. **Step 5: Commit** "Eight Mars missions".

### Task 4: Seeing a landing

**Files:** Modify `RideCamera.cs`, `RideGuide.cs`, `MissionController.cs`, `Rendering/MissionRenderer.cs`, `SceneRenderer.cs`. Test: `RideCameraTests.cs`, `MissionSceneTests.cs`.

**Interfaces — Produces:**

```csharp
/// The view of a landing from the side: the ground along the bottom, the path curving down to the craft.
/// All vectors from the body's center, AU. Returns the direction from camera to craft (unit vector) and the distance.
public static (Vector3d Direction, double Distance) LandingAim(Vector3d craft, Vector3d site, Vector3d incoming, Vector3d sun);
```

- `LandingAim`: 1,500 km from the craft, 25° above the local horizon, square to the incoming path, on whichever side has the Sun higher. It is used from 10 minutes before Entry until touchdown, and eases to the usual view (all of Mars, the craft on its near side) over the next 4 real seconds. The closest the wheel may come is 300 km within 1,000 km of the ground, and 2,000 km elsewhere, as now.
- On the ground the usual view turns with Mars, so the landing place stays in front while day and night pass over it.
- The path is drawn from Mars's center during the last 5 days. The descent is sampled finely enough that no corner is sharper than 3°.
- The landed marker is a ring with a dot and a short upright line, with the craft's name. It is drawn on the enlarged Mars when "Body size" is above 1. The globe hides it when it is behind.

- [ ] **Step 1: Failing tests:** with each of the eight landings, at Entry, 2 minutes later and at touchdown, the craft and its site are inside the view and the camera is at least 250 km above the ground; the view never turns faster than 40° per real second; `MarkerIsHiddenBehindMars`; `MarkerIsOnTheEnlargedMars`; `RunningBackwardsFromTheGroundFollowsTheSamePath`; `ChangingFromGroundToADateBeforeLaunchShowsEarth`; `TheGroundStaysInFrontForOneMarsDay`; `VoyagerViewsAreUnchanged` (camera at six Voyager events equal to main 5470219).
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass. **Step 5: Commit** "See a landing from the side".

### Task 5: The panels

**Files:** Modify `MissionsViewModel.cs`, `Views/MissionsPanel.xaml`, `CraftPanel.xaml`, `MissionBar.xaml`, `MainWindow.xaml`. Test: `MissionsViewModelTests.cs`, `MissionTextTests.cs`, `MissionWindowTests.cs`.

- List groups, in this order: "Mars", "Outer planets". The operator shows under each name, as now.
- In orbit: no marker. The panel says "In orbit around Mars (orbit not drawn)" and the view is centered on Mars. The message says what the probe did there.
- The clock's stop after a landing shows "Stopped one Mars day after landing. Press Next event or Play to go on."
- The key below the list keeps its two lines. The label "Tracked by volunteers, unofficial" has its own Accuracy sentence: the probe radioed its position, volunteers received it, and China has not published the path.
- The messages "Before the path starts" and "After the path ends" use the mission's own dates.

- [ ] **Step 1: Failing tests** for the texts and buttons in each state, for starting every one of the ten missions and leaving it again, and for going from a landed craft straight to a Voyager. At 1000×640 the list scrolls and nothing is cut off. Tab order and spoken names hold for the new list.
- [ ] **Step 2:** fail. **Step 3:** build. **Step 4:** pass. **Step 5: Commit** "Mars missions in the panels".

### Task 6: Check the real app and report

**Files:** README (missions, credits); create `docs/superpowers/plans/2026-12-16-missions-stage3a-results.md`; add disagreements between sources to `docs/research/scientific-inconsistencies.md`.

- [ ] **Step 1: Snapshots**, and look at each: every landing at Entry and at touchdown (16 pictures); Perseverance and Tianwen-1 whole path; Tianwen-1 in orbit; Curiosity on the ground with "Body size" 50; one at 1536×816 and one at 1000×640. Compare each landing place with Mars's map: Curiosity in Gale crater, Perseverance at Jezero's western edge, InSight in Elysium, Phoenix in the far north.
- [ ] **Step 2: Real input** through the tests' window harness: start by mouse and by keyboard, drag during a descent, wheel to the closest distance, step through events, run backwards over a touchdown, leave.
- [ ] **Step 3: Speed.** `--bench` with and without a mission, 3 runs each, alternating: Perseverance at Entry, on the ground, and whole path. Limit 10%.
- [ ] **Step 4: One review of the whole branch** by a fresh reviewer, with the Review Focus list. Fix what is Important, with a test for each.
- [ ] **Step 5: Results** in plain language: what to try, measured numbers, choices to check, everything not checked.
- [ ] **Step 6: Commit** "Stage 3A results", then stop. The owner tries it before anything is pushed.
