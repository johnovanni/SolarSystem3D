# Missions Stage 2: The Missions Tab and the Voyagers Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pick Voyager 1 or Voyager 2 from a Missions tab, ride along or see the whole path, and step through its events, with every piece of path labeled tracked, approximate or predicted.

**Architecture:** A Python tool turns NASA's path files into one small data file of polynomial pieces, each with a label and a center (the Sun, a planet, or Earth). SolarSystem3D.Core reads it and holds all the rules that can be tested without a window: position, label, pace, and the session that starts and leaves a mission. The app adds a mission renderer, a ride-along camera, and the tab, timeline and messages.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, CommunityToolkit.Mvvm, xUnit. Python 3.13 with numpy 2.5.5 and spiceypy for the data tool only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (§5, §6.2 for moons, §6.3, stage 2 of §7)

## Global Constraints

- Work on a local branch `voyager-missions` in `C:\repos\SolarSystem3D`. Commit locally; **never push, merge or tag** without the owner's OK. **No change to AstroCore or GlobeCore.**
- **Solid line = fitted to real tracking. Dashed = anything else.** Labels, word for word: "Tracked", "Approximate (JPL design path)", "Predicted", "Calculated". Nothing is solid unless its source says it was fitted to tracking.
- Accuracy against the source: 100 km within 1 million km of a planet or moon; 10,000 km in cruise; closest approach within 1% in distance and 1 minute in time.
- Nothing depends on sound. Event messages stay until the next event or until closed. New mission text is at least size 14, and messages are larger. Nothing is shown by color alone. Everything works from the keyboard.
- Leaving a mission restores the date, play state, speed, selection and view from before it.
- Drawing a mission slows the view by at most 10%. Mission data for this stage: at most 1 MB.
- Works offline. US spelling. The Explore tab keeps everything it has today, unchanged.
- Pictures only from the app's own `--snapshot`. No screen capture. Few launches.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Found before planning (2026-12-15)

**Which pieces are tracked.** NASA's files: `https://naif.jpl.nasa.gov/pub/naif/VOYAGER/kernels/spk/`. All dates TDB.

| Craft | From | To | File | Label | Why |
|---|---|---|---|---|---|
| V1 | 1977-09-05 13:59:24 | 1979-02-01 | `Voyager_1.a54206u_V0.2_merged.bsp` | Approximate | its notes: "patched conic mission-design type trajectory" |
| V1 | 1979-02-01 | 1979-03-19 | `vgr1_jup230.bsp` | Tracked | notes silent; the author (Jacobson, EPSC2014-73, and AAS 02-157) describes refitting the Voyager paths to tracking |
| V1 | 1979-03-19 | 1980-08-07 | as the first | Approximate | |
| V1 | 1980-08-07 | 1980-11-20 | `vgr1_sat337.bsp` | Tracked | its notes: fit to Doppler, range, optical data |
| V1 | 1980-11-20 | 1981-01-01 | as the first | Approximate | |
| V1 | 1981-01-01 | 1992-04-24 | `vgr1.x2100.bsp` | Tracked | its notes: fitting data through April 1992 |
| V1 | 1992-04-24 | 2050-01-01 | `vgr1.x2100.bsp` | Predicted | JPL: last tracking 1992-04-24 |
| V2 | 1977-08-20 15:32:32 | 1979-06-04 17:00 | `Voyager_2.m05016u.merged.bsp` | Approximate | as Voyager 1 |
| V2 | 1979-06-04 17:00 | 1979-07-21 | `vgr2_jup230.bsp` | Tracked | as Voyager 1 |
| V2 | 1979-07-21 | 1981-06-08 | as the first | Approximate | |
| V2 | 1981-06-08 | 1981-09-22 | `vgr2_sat337.bsp` | Tracked | its notes |
| V2 | 1981-09-22 | 1985-08-22 | as the first | Approximate | |
| V2 | 1985-08-22 | 1986-02-14 | `vgr2.ura182.bsp` | Tracked | its notes: used in processing the radiometric and optical data |
| V2 | 1986-02-14 | 1988-11-13 | as the first | Approximate | |
| V2 | 1988-11-13 | 1989-10-01 | `vgr2_nep097.bsp` | Tracked | its notes, as Uranus |
| V2 | 1989-10-01 | 1992-10-30 | `vgr2.x2100.bsp` | Tracked | its notes: fitting data through October 1992 |
| V2 | 1992-10-30 | 2050-01-01 | `vgr2.x2100.bsp` | Predicted | JPL: last tracking 1992-10-30 |

**The approximate pieces are good.** Where they meet tracked ones they are 500 to 15,000 km off, except 65,000 km for Voyager 1 on 1981-01-01.

**Flybys in the tracked files**, against JPL's moons and planets. These are the test values:

| Craft | Body | UTC | From center | From surface |
|---|---|---|---|---|
| V1 | Jupiter | 1979-03-05 12:04 | 348,892 km | 277,400 km |
| V1 | Io | 1979-03-05 15:13 | 20,570 km | 18,748 km |
| V1 | Titan | 1980-11-12 05:40 | 6,503 km | 3,928 km |
| V1 | Saturn | 1980-11-12 23:46 | 184,141 km | 123,873 km |
| V2 | Jupiter | 1979-07-09 22:29 | 721,673 km | 650,181 km |
| V2 | Ganymede | 1979-07-09 07:14 | 62,127 km | 59,496 km |
| V2 | Saturn | 1981-08-26 03:24 | 161,126 km | 100,858 km |
| V2 | Uranus | 1986-01-24 17:59 | 107,153 km | 81,594 km |
| V2 | Miranda | 1986-01-24 17:03 | 28,243 km | 28,007 km |
| V2 | Neptune | 1989-08-25 03:56 | 29,246 km | 4,482 km |
| V2 | Triton | 1989-08-25 09:10 | 39,734 km | 38,381 km |

**Correction (Task 1, 2026-12-15):** the "From surface" column above subtracts the planet's equatorial radius. Planets are flattened, and
Voyager 2 passed Neptune near its pole, so the true height there is about 4,900 km. **Heights above a planet are measured from its
flattened (IAU) shape**, with the planet turned as it was; heights above moons use their mean radius. Task 2 provides this, and the
messages and facts use it. The "From center" values stand.

**Size:** about 60 KB for both paths (pieces of degree 10; 2 km near planets, 100 km in cruise).

## Choices made here (owner may change any)

1. **Joining the pieces.** Each approximate piece is eased into its tracked neighbor over the last and first 30 days (or half the piece, if shorter), so the spacecraft never jumps. The size of each correction is recorded in the credits file. Tracked pieces are not bent toward approximate ones.
2. **Moons by date, not by mission.** The 19 moons the Voyagers visited use JPL's positions whenever the clock is inside a flyby window, whether or not a mission is on. The design said "during a mission"; this is simpler and the moons are right for everyone.
3. **The camera keeps the planet in view.** During a flyby, Ride along turns the camera smoothly so the planet stays behind the spacecraft. The first drag or wheel turn hands the camera to the user until the next event or until Ride along is clicked again.
4. **The path data starts about an hour after launch.** The mission begins there, and the launch message gives the real launch time.
5. **Both missions end on 2050-01-01**, where the precise planets end. The clock pauses with a message.

## Review Focus

1. **Editing the clock during a mission** (typing a date before launch, "Now", −1y, running backwards past launch): marker hidden, message says why, nothing crashes, and coming back shows it again. Pinned in Tasks 3 and 5.
2. **Leaving after changing things** (another mission, another selection, Explore tab used, catalogs reloaded): the date, speed, selection and view from before the *first* mission return. Pinned in Tasks 3 and 5.
3. **Switching between Sun and planet frames** (entering a flyby window, jumping between events): the spacecraft and camera don't jump. Pinned in Tasks 2 and 5.
4. **Very close and very far views** (about 4,900 km above Neptune; 170 AU out): marker, name and path stay visible and steady. Pinned in Tasks 4 and 7.
5. **Laptop window, 1536×816, and the 1000×640 minimum**: timeline, message and tabs fit, no text cut off. Pinned in Tasks 6 and 7.

---

### Task 1: The path data

**Files:**
- Create: `tools/missions/build_paths.py`, `requirements.txt` (`numpy==2.5.5`, `spiceypy` pinned to the installed version), `README.md`
- Create (written by the tool): `src/SolarSystem3D.Core/Data/Embedded/Missions/voyager.paths`, `tests/SolarSystem3D.Tests/Data/Missions/voyager-reference.json`, `src/SolarSystem3D.Core/Data/Embedded/Missions/CREDITS.md`
- Modify: `.gitignore` (`tools/missions/.cache/`), `.gitattributes` (`*.paths binary`), `SolarSystem3D.Core.csproj` (embed the file)

**Interfaces — file format**, little-endian: 8 bytes `SS3DPTH1`; int32 track count; per track: int32 NAIF id (−31, −32, or a moon), int32 piece count; then per piece: float64 start JD, float64 end JD (TDB), int32 center id (10 Sun, 399 Earth, 599, 699, 799, 899), int32 label (0 Tracked, 1 Approximate, 2 Predicted, 3 Calculated), int32 degree, then x, y, z: degree+1 float64 coefficients each, km, J2000 ecliptic. Last 32 bytes: SHA-256 of the rest. Pieces of a track are in time order with no gaps. Planet centers are the planet's own center, not its system's.

- [ ] **Step 1: Write the tool**: `fetch` (NASA's files, and from Horizons the planet centers and 19 moons in the flyby windows), `build`, `reference`, `check`. Planet-centered windows: V1 Jupiter 1979-02-01 to 03-19, Saturn 1980-10-07 to 11-20; V2 Jupiter 1979-06-04 17:00 to 07-21, Saturn 1981-07-05 to 09-22, Uranus 1985-12-15 to 1986-02-14, Neptune 1989-07-01 to 10-01. Earth-centered for the first 3 days. Everything else Sun-centered. Labels from the table above; a label change always starts a new piece.
- [ ] **Step 2: Join** as in choice 1, against the same planet centers the app uses (Horizons 599, 699, 799, 899 from the Sun), so a change of center is also continuous. Print every correction. Expected: none over 70,000 km, and none inside a tracked piece over 1,000 km. If one is, stop and find out why.
- [ ] **Step 3: Moons**, planet-centered, ±1 day beyond each window: 501 to 505, 601 to 608, 701 to 705 and 801, as far as that craft's planet applies.
- [ ] **Step 4: Reference**: 20 random times per label per craft from the original files, the flybys in the table, and 20 times per moon. `check`: tracked within 2 km near planets and 1,000 km in cruise, moons within 2 km. Print the file size (limit 1 MB).
- [ ] **Step 5: CREDITS.md**: every file, its date, its own words on how it was made, the corrections, and the event sources from Task 3.
- [ ] **Step 6: Commit** "Voyager paths from NASA's files, and the tool that makes them".

### Task 2: Reading the paths (Core)

**Files:** Create `src/SolarSystem3D.Core/Missions/PathLabel.cs`, `PathData.cs`, `PathTrack.cs`, `FlybyMoonOrbit.cs`; modify `Data/CatalogReader.cs` (wrap the 19 moons). Test: `tests/SolarSystem3D.Tests/MissionPathTests.cs`.

**Interfaces — Produces** (namespace `SolarSystem3D.Core.Missions`):

```csharp
public enum PathLabel { Tracked, Approximate, Predicted, Calculated }
public static class PathLabels { public static string Text(this PathLabel l); public static bool IsSolid(this PathLabel l); }
public sealed class PathData { public static PathData Default { get; } public static PathData Load(Stream s, string name); public PathTrack Track(int naifId); }
public sealed class PathTrack
{
    public double StartJd { get; }  public double EndJd { get; }
    public bool Covers(double jdTT);
    public PathLabel LabelAt(double jdTT);
    public string CenterIdAt(double jdTT);                                   // "10", "399", "599"...
    public Vector3d RelativeAt(double jdTT);                                 // AU, from that center
    public Vector3d HeliocentricAt(double jdTT, Func<string, Vector3d> bodyPosition);
    /// Consecutive stretches with one label and one center, for drawing.
    public IReadOnlyList<(double Start, double End, PathLabel Label, string CenterId)> Stretches { get; }
}
/// JPL position inside a flyby window, the moon's own model outside, eased over the last day.
public sealed class FlybyMoonOrbit : IOrbitModel { public FlybyMoonOrbit(PathTrack track, IOrbitModel outside); }
/// Height above a body's surface in km: the flattened IAU shape, turned for the time, where AstroCore has it; else the mean radius.
public static class SurfaceHeight { public static double Km(CelestialBody body, Vector3d heliocentricAu, DateTime utc); }
```

- [ ] **Step 1: Failing tests**: `TrackedPiecesMatchNasa` (reference rows: 100 km near planets, 10,000 km cruise); `FlybyDistancesAndTimesAreRight` (every row of the flyby table, within 1% and 1 minute, using the app's own planets and moons); `TheCraftNeverJumps` (1 s either side of every piece joint: less than 50 km beyond its motion, using app planets); `LabelsMatchTheTable` (a date in each of the 17 rows); `OnlyTrackedIsSolid`; `VisitedMoonsReturnToTheirOwnModelOutsideTheWindow`; `MoonsDoNotJumpAtWindowEdges`; `DamagedFileIsRefusedByName`; `OutsideTheTrackThrows`; `HeightsUseTheFlattenedShape` (Voyager 2 at Neptune is 4,800 to 5,000 km up; over the equator and the pole of Saturn the height is the distance minus the equatorial and the polar radius).
- [ ] **Step 2:** run, see them fail. **Step 3:** implement. **Step 4:** run everything; all 177 earlier tests still pass.
- [ ] **Step 5: Commit** "Read the Voyager paths".

### Task 3: Missions, pace and session (Core)

**Files:** Create `Missions/Mission.cs`, `MissionCatalog.cs`, `MissionPace.cs`, `MissionSession.cs`. Test: `MissionPaceTests.cs`, `MissionSessionTests.cs`, `MissionCatalogTests.cs`.

**Interfaces — Produces:**

```csharp
public sealed record MissionEvent(string Name, string DateText, DateTime Utc, string Message, TimeSpan SlowHalfWidth, string? SlowedFor, string? LookAtBodyId);
public sealed record Mission(string Id, string Name, string Group, string Operator, DateTime LaunchUtc, int NaifId, IReadOnlyList<MissionEvent> Events);
public static class MissionCatalog { public static IReadOnlyList<Mission> All { get; } public static IReadOnlyList<Mission> Search(string text); }

public static class MissionPace
{
    public const double CruiseSeconds = 20, EventSeconds = 30, EaseSeconds = 1.5;
    /// Simulated seconds per real second, and the event it is slowed for (null in cruise).
    public static (double Rate, MissionEvent? SlowedFor) At(Mission m, DateTime utc);
}

/// What the app looked like before the first mission. View is opaque to Core.
public sealed record BeforeMission(DateTime Utc, bool IsRunning, bool IsReversed, string RateName, string? SelectedBodyId, object? View);
public enum MissionState { None, BeforeLaunch, Flying, AfterEnd }
public sealed class MissionSession
{
    public Mission? Current { get; }  public BeforeMission? Before { get; }
    public void Start(Mission m, Func<BeforeMission> capture);   // captures only if no mission is on
    public BeforeMission? Leave();
    public MissionState StateAt(DateTime utc);
    public int EventIndexAt(DateTime utc);                       // the latest event reached, −1 before launch
    public MissionEvent? Next(DateTime utc);  public MissionEvent? Previous(DateTime utc);
}
```

Pace: the smallest of the cruise rate (time between the events on each side ÷ 20 s) and, for each event, `2 × SlowHalfWidth ÷ 30 s + distance to its window ÷ 1.5 s`. It is the same running backwards. Where the cruise rate changes from one stretch to the next, it is eased the same way, so it never jumps.

**Events.** Planet flybys use a half width of 1.5 days, moon flybys 3 hours, others 10 days.
- **Voyager 1:** Launch (1977-09-05 12:56), Jupiter, Io, Titan, Saturn, "Pale Blue Dot" photo (1990-02-14), Interstellar space (2012-08-25), One light-day from Earth (2026-11-18, from the path itself).
- **Voyager 2:** Launch (1977-08-20 14:29), Jupiter, Saturn, Uranus, Neptune, Triton, Interstellar space (2018-11-05).
- Flyby times come from the table. Check each other date against a NASA page and record the page. JPL Horizons gives 2018-11-15 for Voyager 2's crossing; use NASA's announcement and note the difference. Messages are one or two plain sentences; flyby messages give the height above the surface from `SurfaceHeight`, rounded as NASA would. Compare every flyby distance with a published NASA or JPL figure (design §6.3) and record both, saying whether the published one is from the center or from the cloud tops.

- [ ] **Step 1: Failing tests**: pace from each event to the next takes 12 to 90 real seconds (moon events on the same day as a planet: at least 8), the whole mission under 8 minutes, no step changes the rate by more than 3× in 0.5 real seconds, rate always positive; `StartTwiceKeepsTheFirstBefore`; `LeaveReturnsItOnce`; states before launch, in flight, after the end; next and previous at, just before and just after an event (`Previous` goes back to the latest event, or to the one before it while still inside that event's slow window, so repeated presses step back even with the clock running); search finds "voy", "VOYAGER 2" and "saturn" (by event); `OneLightDayMatchesThePath` (the distance from Earth that day is 25.902 billion km within 0.2%); every message under 160 characters.
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass. **Step 5: Commit** "Mission list, events, pace and session".

### Task 4: Drawing the spacecraft and its path

**Files:** Create `src/SolarSystem3D.Core/Missions/Spacecraft.cs` (a `CelestialBody`; add `BodyKind.Spacecraft`), `src/SolarSystem3D.App/Rendering/MissionRenderer.cs`; modify `SolarSystem.cs` (`Spacecraft? Craft { get; set; }`, updated after the planets, not in `MajorBodies`), `SceneRenderer.cs`. Test: `MissionGeometryTests.cs`; put the point and dash arithmetic in Core (`Missions/PathLines.cs`).

**Interfaces — Produces:**

```csharp
public static class PathLines
{
    /// Line pieces for drawing, relative to the frame's center: pairs of points. Dashed stretches leave gaps of equal length.
    public static (IReadOnlyList<Vector3d> Past, IReadOnlyList<Vector3d> Future) Build(
        PathTrack track, string frameBodyId, double jdNow, double jdFrom, double jdTo, Func<string, double, Vector3d> bodyPositionAt);
}
```

- `frameBodyId` "10": whole path, Sun-centered. A planet: only that flyby window, planet-centered, placed at the planet's present position.
- Past: the mission color (a bright green-blue, distinct from the orbit lines) at thickness 3. Future: the same color at thickness 1.2. The line always ends exactly at the craft.
- Marker: a white dot with a ring, constant size on screen, with the craft's name at size 14, always placed first. The craft can be clicked.
- Samples lie closer together near the craft and near planets, so curves look smooth up close. Rebuild only when the craft has moved enough to show.

- [ ] **Step 1: Failing tests**: lines start and end at the craft; a planet-centered line equals the track's relative positions; dashed stretches have gaps and solid ones don't; no dash crosses a label change; at most 6,000 points; near a flyby no corner is sharper than 3°.
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass, and check every `switch` on `BodyKind`. **Step 5: Commit** "Draw a spacecraft and its path".

### Task 5: Riding along, the clock, and leaving

**Files:** Create `src/SolarSystem3D.App/Controllers/MissionController.cs`, `src/SolarSystem3D.Core/Missions/RideCamera.cs`; modify `SceneController.cs`, `SimulationClock.cs` (`public double? AutoSecondsPerSecond { get; set; }`, used instead of `Rate` when set), `MainViewModel.cs`. Test: `RideCameraTests.cs`, `MissionClockTests.cs`.

**Interfaces — Produces:**

```csharp
public static class RideCamera
{
    /// Camera direction (from camera to craft) that keeps the body behind the craft, a little to one side; unit vector.
    public static Vector3d DirectionToward(Vector3d craft, Vector3d body);
    /// Turns from one direction toward another by at most maxDegrees, the short way round.
    public static Vector3d Turn(Vector3d from, Vector3d to, double maxDegrees);
    /// Comfortable distance (AU): shows the craft with the body behind it. Never under 2,000 km.
    public static double Distance(double distanceToBodyAu, double bodyRadiusAu);
}
```

- **Ride along** makes the craft the scene's center. In a flyby window the camera turns toward the planet at up to 40° per real second (choice 3). The wheel can go no closer than 2,000 km.
- **Whole path** centers the Sun and fits the path flown so far, at least out to Jupiter's orbit.
- **Auto** sets `AutoSecondsPerSecond` every frame. Choosing any speed clears it; choosing Auto sets it again.
- **Events:** jumping sets the clock to the event, and the camera to the view of choice 3.
- **End:** at 2050-01-01 the clock pauses. Before launch or after the end the marker is hidden and Ride along shows Earth or the craft's last place.
- **Leave** restores everything, including the camera's exact position relative to its center.

- [ ] **Step 1: Failing tests** for the arithmetic, the clock (Auto forward, backward and cleared; unaffected when off), and a full start, switch, leave cycle on the view model without a window.
- [ ] **Step 2:** fail. **Step 3:** implement. **Step 4:** pass. **Step 5: Commit** "Ride along, automatic speed, and leaving a mission".

### Task 6: The tab, the timeline and the messages

**Files:** Create `src/SolarSystem3D.App/ViewModels/MissionsViewModel.cs`, `Views/MissionsPanel.xaml(.cs)`, `Views/MissionBar.xaml(.cs)`, `Views/MissionMessage.xaml(.cs)`; modify `MainWindow.xaml(.cs)`, `App.xaml` (tab style). Test: `MissionsViewModelTests.cs` if the test project can reference the app; otherwise keep the logic in Core and test it there.

- **Left panel:** tabs "Explore" (today's content, moved unchanged) and "Missions": "Find a mission", the grouped list, and the key: solid line "Tracked", dashed line "Not tracked".
- **Bar over the bottom of the 3D view**, only during a mission: evenly spaced events with name and year, the reached ones filled and the current one larger; "◀ Previous event" and "Next event ▶"; the speed in words, "Speed: auto, slowed for Saturn".
- **Message** at the top of the view, size 18, with a close button. It does not cover the bar or the view cube.
- **Right panel during a mission:** name, "NASA, launched 1977", **Ride along**, **Whole path**, **Leave mission**, then: Nearest body, Distance to it (`SurfaceHeight`), Distance from the Sun, Distance from Earth, Light time from Earth, Speed relative to the Sun, Speed relative to the nearest body, Path (the label), Accuracy (one sentence for that label), Source. Clicking a planet shows the planet's usual panel with a "Back to Voyager 1" button.
- **Speed box:** "Auto" appears only during a mission.
- **Keyboard:** Tab order left to right; Enter or Space on a focused button or list item acts on it, and Space elsewhere still plays and pauses; Ctrl+Left and Ctrl+Right for previous and next event; Esc closes the message. Accessible names on every control.

- [ ] **Step 1: Failing tests** for which rows, buttons and texts show in each state. **Step 2:** fail. **Step 3:** build the views. **Step 4:** pass. **Step 5: Commit** "Missions tab, timeline and messages".

### Task 7: Check the real app and report

**Files:** Modify `SnapshotOptions.cs` and `MainWindow.xaml.cs` (`--mission <id>`, `--whole-path`, `--size <w>x<h>`; with tests for the parsing); README (features, layout, credits); create `docs/superpowers/plans/2026-12-15-missions-stage2-results.md`.

- [ ] **Step 1: Snapshots**, and look at each: V1 at Jupiter, Titan and Saturn; V2 at Uranus and Neptune (ride along); V1 and V2 whole path; V1 today; one at 1536×816 and one at 1000×640. The right label and line style in each.
- [ ] **Step 2: Real input.** With a temporary test harness inside the app (removed afterwards), send real mouse, wheel and key events: start by clicking and by keyboard, drag, wheel, event buttons, change speed, type a date before launch, leave. Record what happened.
- [ ] **Step 3: Speed.** `--bench` with and without a mission, 3 runs each, alternating. Limit 10%.
- [ ] **Step 4: Results** in plain language: what to try, measured numbers, choices to check, everything not checked.
- [ ] **Step 5: Commit** "Stage 2 results", then stop. The owner tries it before anything is pushed.
