# Graphics rebuild, stage 5: the missions. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** All 53 missions of 1.8.1 (88 craft, 429 events) play in the new app as they do in 1.8.1: riding along, the whole path, the bar with the events, the messages, the landings, the close-ups and the time lapse. After this stage the new app can do everything that 1.8.1 can.

**Architecture:** What a mission is, where its craft are, how fast the clock runs, what the messages say and where the camera should be is already in code that both apps share. Only the part that carries the camera there, `MissionController` (818 lines), is tied to WPF. It moves into the shared code, behind a small interface that each app fills in, so that there is one camera and not two. The old app goes on using it, and its tests prove that nothing changed. The new app then gets the lines, the markers, the panels and the time lapse, drawn its own way.

**Tech Stack:** as in stages 1 to 4. No new package and no download.

**Spec:** [the plan of the rebuild](2026-12-25-graphics-rebuild.md), "Stage 5, the missions", with its Global Constraints; [the design of the missions](../specs/2026-12-15-spacecraft-missions-design.md). Reference: `MissionController.cs`, `MissionRenderer.cs`, `SceneRenderer.cs`, `LabelOverlay.cs`, and the views `MissionsPanel`, `MissionBar`, `MissionMessage`, `CraftPanel` of the old app.

Asked for by the owner on 2026-12-26: "Plan Stage 5". Nothing is built before their go-ahead. Commits stay on this computer until the owner says push.

## The three parts

Each part ends with copies for Windows and the Mac, and the owner tries them before the next part begins.

| Part | Missions | What is new in it |
|---|---|---|
| 1. Deep space | 13 that never land: Pioneer 10 and 11, Voyager 1 and 2, New Horizons, Juno, Mariner 2 and 4, Magellan, MESSENGER, Akatsuki, BepiColombo, Dawn | The shared camera, the lines, the markers and names, the Missions tab, the bar, the messages, the panel of the craft, the time lapse in long orbits, the keys |
| 2. Landings and small worlds | 23: Cassini and Huygens, the ten that landed on Mars, five Veneras (7, 9, 10, 13, 14), Galileo and its probe, NEAR, Rosetta, Hayabusa2, OSIRIS-REx, Vega 1 and 2 | Landing places with pins, the ground that turns under the craft, paths over the ground, several craft at once, close-ups of moons |
| 3. The Moon | 17: Apollo 8 and 10 to 17, GRAIL, Chang'e 3 to 6, Chandrayaan-3, Artemis I and II | Launches from Earth and splashdowns, orbits round the Moon seen from Earth, and the check of all 53 |

In the copies of parts 1 and 2, the list shows all 53, and those that are not ready are gray with the line "Comes in part 2" or "Comes in part 3".

## Decisions

| Question | Decision | Why |
|---|---|---|
| Copy the camera or share it? | Share it. The old app's own tests must pass unchanged in what they expect | Two copies of 818 lines would drift apart, and every rule in them comes from something the owner reported |
| Which goes first? | First the tests are made independent of WPF, with the old camera still in place. Then the camera moves. Then the new app joins | So each step is checked by something that has just been seen to work |
| How do both apps run the same tests? | The files are in `tests/Shared` and are compiled into both test projects. Each project supplies its own scene | One text, two apps, no copy that can fall behind |
| Is version 1.8.1 on the owner's computer touched? | No. The old app in the repo changes inside but is not released again | It leaves the repo in stage 6 |
| The path | Behind a planet it is hidden by true depth. Past 3 dots wide, future and other craft 1.2, long orbits dashed, colors as in 1.8.1 | The trick of 1.8.1 (hidden only when near) was needed for WPF alone. The breaks of SS-015 should not occur |
| Markers, pins and names of craft | Drawn by Avalonia over the picture like the other names: the ring with a dot, the thin ring for other craft, the pin for a landing place | Sharp at every scale, and as 1.8.1 looks |
| Where are the missions? | A second tab, "Missions", in the panel on the left. The bar with the events under the picture, the message at the top of the picture, the panel of the craft in place of the facts | As 1.8.1 |
| A narrow window | Starting a mission closes the panel on the left. The bar shows only the marks, and names the last and the next event | The picture and the message matter most |
| Previous and next event on the Mac | Command+Left and Command+Right; on Windows Ctrl+Left and Ctrl+Right. The panel names the right ones | On a Mac, Ctrl with an arrow key changes the desktop |
| Space on a button of the missions | Presses it, as in 1.8.1. Elsewhere Space plays and pauses | |
| The two sentences about comet 67P that are untrue in the new app ("The app draws no shadows", "Its haze and tail are not shown") | The first goes, the second becomes "Its tail is not shown." What each app draws is in the Shape row of the facts already | The texts are shared by both apps |
| Small open issues in this code | SS-017 (arrow keys stop a long flight) and SS-024 (on the Moon, say what the height is counted from) are fixed. SS-038 cannot occur: a wrong name gets a plain message. SS-020 and SS-021 stay as they are | The first two are small. The other two only concern how it feels, and the owner did not object to SS-020 |
| SS-026, Chang'e 6 pauses once | Measured in part 3. Fixed there if a picture takes longer than 100 ms | It may be gone with the new drawing |
| Sound | None. Everything is said on the screen | |
| The file of the last steps | Also: a mission started or left, the view, the craft followed, each event reached | It tells more about SS-058 if it comes again |

## Review Focus

- A drag, a wheel turn, a pinch, an arrow key or a click on the cube in the middle of a flight of the camera: it stops there, the picture does not jump, and the clock goes on if it waited.
- The date is changed by hand by years, before the launch or after the end, or time runs backward: the right message, the craft not at a place where it never was, the camera not left alone in empty space.
- A mission is changed for another while the camera flies, while the time lapse goes on, or while the long orbits are still being worked out on another thread.
- "Body size" above 1 near a landing or a flyby: the camera never ends up inside a planet.
- The graphics card is lost, or the window is minimized, in the middle of a mission: afterwards lines and markers are all there.
- The camera inside the air of Earth (it is 100 km thick) at a launch or a splashdown: no wrong colors, no missing horizon.

---

# Part 1: Deep space

### Task 1: The tests no longer need WPF

**Files:** create `tests/Shared/IMissionTestScene.cs` and move, one by one, `MissionSceneTests`, `JunoSceneTests`, `PlanetLapseTests`, `PathGapTests`, `AsteroidDotTests`, `WholePathDashesTests`, `NamesNoteTests`, `CraftBehindTests` to `tests/Shared/`; modify `tests/SolarSystem3D.App.Tests/TestApp.cs` and the project file.

**Produces:**

```csharp
public interface IMissionTestScene : IDisposable
{
    MainViewModel Vm { get; }
    SolarSystem System { get; }
    MissionCamera Camera { get; }              // from task 2; until then the old controller under the same names
    CelestialBody Center { get; }
    CameraPose Pose { get; set; }              // AU, from the middle of the scene
    void Frame(double seconds = 1 / 30.0);
    void Seconds(double seconds);
    (double X, double Y)? CraftMarker { get; }
    IReadOnlyList<(double X, double Y)> OtherCraftMarkers { get; }
    (double X, double Y)? LandingPlaceMarker { get; }
    IReadOnlyList<string> Names { get; }
    LinesShown Lines { get; }                  // the points of the past, the future, the others, the orbits, the dashes, in AU
    void Drag(double dx, double dy); void Wheel(int notches); void Press(TestKey key); void Resize(double width, double height);
}
public sealed record LinesShown(IReadOnlyList<Vector3d> Past, IReadOnlyList<Vector3d> Future, IReadOnlyList<Vector3d> Others, IReadOnlyList<Vector3d> Orbits, IReadOnlyList<Vector3d> Dashes); // pairs of ends
public enum TestKey { Left, Right, Up, Down, Escape, Space }
public static class Scenes { public static void Run(Action test); public static IMissionTestScene New(bool names = false); } // one in each test project
```

- [ ] Convert file by file. What a test expects does not change: only `Point3D` and `Vector3D` become `Vector3d`, and the WPF camera becomes `Pose`. After each file: the same number of tests as before, all green in the old app.
- [ ] Some of these files also have cases with landers or with the Moon (`PlanetLapseTests` with GRAIL, for example). Such a case is marked with its part, and joins the new app's tests when that part is built.
- [ ] A test that can only be about WPF stays where it is, and is listed in the ledger with the reason. Commit.

### Task 2: One camera for both apps

**Files:** create `src/SolarSystem3D.Presentation/Missions/MissionCamera.cs`, `IMissionStage.cs`; reduce `src/SolarSystem3D.App/Controllers/MissionController.cs` to the WPF side (`WpfMissionStage`).

**Produces:**

```csharp
public interface IMissionStage
{
    SolarSystem System { get; }
    CelestialBody Center { get; }
    CelestialBody? ZoomToward { get; set; }
    CameraPose Pose { get; set; }        // as shown now
    CameraPose Goal { get; }             // where a move of the app's own ends; Pose if there is none
    bool IsMoving { get; }
    void Freeze();                       // ends such a move, and a spin
    double Width { get; }  double Height { get; }  double TanHalfWidth { get; }
    double DrawnKm(CelestialBody body);  // greatest radius as drawn
    double DrawScale(CelestialBody body);
    void CenterOn(CelestialBody body, bool update = true);
    void UpdateBodies();  void Redraw();  void ResetLapse();  void ResetView();
    void Show(Spacecraft craft, PathFrame frame, LandingView? landing, IReadOnlyList<Spacecraft> others);  void Hide();
    PathFrame Frame { get; set; }  IReadOnlyList<string> Asteroids { get; set; }
    (Spacecraft Craft, OrbitFrame Frame, PathExtent Extent)? Orbits { get; set; }
}
public sealed class MissionCamera(IMissionStage stage, MainViewModel vm) : IMissionScene // Ride, WholePath, CloseUp, DateSet, EventReached, Leave, Press, Drag, Release, ZoomFlight, ZoomWholePath, FollowClock, Move, KeepAboveGround
```

- [ ] A new test with a stage that only counts: every member of `IMissionScene` works without a window. Seen to fail first.
- [ ] Move the code as it is. No rule and no number changes. The whole old app's suite is green: that is the proof.
- [ ] SS-017: a test that an arrow key ends the long flight at the end of a path, seen to fail; then `Freeze` on the arrow keys, in both apps. Commit.

### Task 3: Lines made of pieces

**Files:** modify `src/SolarSystem3D.Drawing/LinePainter.cs`, `Layers.cs`; test `tests/SolarSystem3D.Drawing.Tests/LineTests.cs`.

**Produces:** `Layers.SetPieces(int id, IReadOnlyList<Vector3d> pairs, Rgb color, double width, double opacity = 1)`: pairs of ends, in km. Pieces that meet end to end are joined.

- [ ] Tests, seen to fail first: a gap between two pieces stays dark, and pieces that meet leave no notch; a line that grows by one piece in each of 1,000 pictures has the store of all lines laid out anew at most 12 times, not 1,000; a path 40 AU long, seen from 5,000 km beside the craft, is within 0.5 dot of where it should be, and does not tremble while the craft moves. An odd number of points is refused. Commit.

### Task 4: The craft and its path in the new scene

**Files:** create `src/SolarSystem3D.Desktop/Scene/MissionPicture.cs` (the five lines, their colors and widths, the dates of the others); modify `Scene/SceneContent.cs`, `Scene/NameLayer.cs`, `Scene/Picker.cs`.

**Produces:** `MissionPicture.Show/Hide/Frame/Orbits/Asteroids/Update(jdTT, origin, PathView)`; `SceneContent.Mission`; `NameLayer.CraftMarker`, `OtherCraftMarkers`.

- [ ] Tests: the lines of `MissionLine` arrive at the card, in km, around the right body; the path ends in the ring of the marker within 0.5 dot, also at Neptune and also at 10 years a second; the craft is hidden behind a planet and at the same moment not in the list of names; a click within 10 dots picks it, also in front of a planet; an asteroid that is passed shows with its name though the switches say no; its name keeps clear of the cube and the edge.
- [ ] One craft does not hide a planet that looks smaller than 24 dots (the rule `CoversItsWorld`). Commit.

### Task 5: The camera in the new app

**Files:** create `src/SolarSystem3D.Desktop/Controllers/MissionStage.cs`, `tests/SolarSystem3D.Desktop.Tests/Scenes.cs`; modify `Controllers/SceneController.cs`, `Gestures.cs`.

**Order of a picture**, as in 1.8.1: clock (it waits while a flight says so) → time lapse → places of all bodies → `FollowClock` → scene → `Move` → `KeepAboveGround` → lines and names → notes.

- [ ] The moved files of task 1 are compiled into the new app's tests. All that belong to part 1 are green there. A case that must differ is listed in the ledger with its reason.
- [ ] The whole path: with this app's lens (the plane of the picture is square to the way to the middle, not to the way one looks), every point of the path and the marker is in the picture and none under the message, for all 13 missions, at 1,400 x 800, 1,000 x 700 and 640 x 400.
- [ ] The craft is the middle: zooming, sliding with the right button, touch and the cube work. Double-click on the craft or "Back to craft" comes back. Commit.

### Task 6: The time lapse of the craft

**Files:** modify `Controllers/SceneController.cs`, `Scene/SceneContent.cs`.

- [ ] Tests, of the shared ones: Juno, MESSENGER, Magellan and Dawn at a month a second do not flicker; the note says what is shown; the turned planet and the craft belong to the same moment; a date set by hand ends it at once. The lapse for small worlds without a mission (stage 3) works as before. Commit.

### Task 7: The tab, the bar and the message

**Files:** create `src/SolarSystem3D.Desktop/Views/MissionsPanel.axaml(.cs)`, `MissionBar.axaml(.cs)`, `MissionMessage.axaml(.cs)`; modify `ExplorePanel.axaml`, `MainWindow.axaml(.cs)`, `App.axaml` (styles), `Controllers/Keys.cs`; test `tests/SolarSystem3D.Desktop.Tests/MissionPanelsTests.cs`.

- [ ] Tests: the list finds a mission by its name and by who flew it, and says when nothing is found; the groups are in the order of 1.8.1; a click starts it, and "Showing now" is on it alone; the marks of the events are filled when reached, and the present one is large; with less than 102 for each event only the marks show, and the last and the next event are named; the bar does not change its height from event to event; the speed has its own line below 620; the message closes by its button and by Escape; `RideCamera.MessageHeight` covers the tallest message of all 53 at every width from 360 to 1,400 with this app's letters.
- [ ] Letters of the messages 18, of the panels 14 to 16, as in 1.8.1. A screen reader is told each message once.
- [ ] Keys: previous and next event with Ctrl or Command; held down they go only one event; Space presses a button of the missions; after a click with the mouse the picture has the keyboard again. Commit.

### Task 8: The panel of the craft, the notes and the clock bar

**Files:** create `Views/CraftPanel.axaml(.cs)`; modify `FactsPanel.axaml`, `Notes.axaml`, `ClockBar.axaml`; test `MissionPanelsTests.cs`.

- [ ] Tests: "Ride along" and "Whole path" show which one is on; "Leave mission" brings back the view from before; a button for each craft, gray while it cannot be followed, with the reason under it; the close-up button only while there is one; the facts change without a jump of the place one has scrolled to; the keys named are those of the system the app runs on.
- [ ] The five notes that are missing (path, orbits, depth, size, close-up); "Auto" and its text in the box of the speeds; "Back to craft" in the top bar during a mission; switches that mean nothing for a craft are off for it. Commit.

### Task 9: Pictures from the command line, the last steps, and part 1 as a whole

**Files:** modify `Snapshot.cs`, `Steps/StepLog.cs`; create `tests/SolarSystem3D.Desktop.Tests/PlayThroughTests.cs`; results in `docs/superpowers/plans/2026-12-26-graphics-rebuild-stage5-results.md`.

- [ ] `--mission`, `--craft` and `--whole-path`, with a date, as in 1.8.1. A name that the app does not know gets a line that says so, and code 1.
- [ ] The play-through: each mission from the launch to its end on Auto. Every event is reached, no error, the marker is there whenever the craft is not behind something, no picture takes longer than 100 ms after the first second, and 95 of 100 take at most 13 ms of the app's own work. The errors are looked for in eight processes at once; the times are taken alone, on a quiet computer.
- [ ] **Both apps against each other:** at every event of the 13 missions, riding along and with the whole path, both write down the pose of the camera, the body in the middle and the notes. The poses agree to one part in a million.
- [ ] Four pairs of pictures, 1.8.1 beside the new app, looked at: Voyager 2 at Neptune, Juno's orbits, Dawn at Ceres, the whole path of BepiColombo.
- [ ] All tests of both apps; one fresh reviewer; copies for Windows and the Mac; **the owner tries part 1** (done 2026-12-27: "It works").

---

# Part 2: Landings and small worlds

### Task 10: Landing places

**Files:** modify `Scene/MissionPicture.cs`, `Scene/NameLayer.cs`, `Scene/SceneContent.cs`; move `MissionSceneLandingTests`, `VikingSceneTests`, `VeneraSceneTests`, `MapNearTheGroundTests` to `tests/Shared/`.

- [ ] Tests, besides the shared ones: the pin stands on the ground as it is drawn, within 0.5 dot, also with Body size 3 and while the time lapse holds the planet turned; it is gone round the edge of the planet; the path over the ground ends at the foot of the pin and does not sink into the globe between two corners of its net; "Landing place" shows only while the craft comes down.
- [ ] A lander that stands on the ground stays in the picture for a whole day of Mars, and a drag round it does not go below the ground. Commit.

### Task 11: Small worlds, comets, and craft that part

**Files:** modify `Scene/SmallWorlds.cs`, `Scene/SceneContent.cs`, `src/SolarSystem3D.Core/Missions/MissionCatalog.cs` (the two sentences about 67P); move `SmallWorldSceneTests`, `VegaSceneTests`, `GalileoSceneTests` to `tests/Shared/`.

- [ ] Tests, besides the shared ones: on Eros, Bennu, Ryugu and 67P the craft is hidden by a hill of the real shape, and stands on the ground and not in it; the camera never comes inside; Halley's haze round the Vega craft has no edge; Galileo's probe is seen as long as the clouds above it are; the texts about 67P are true in both apps.
- [ ] The buttons for the craft: from Cassini to Huygens and back, on the ground of Titan too, without a jump. Commit.

### Task 12: Part 2 as a whole

- [ ] As task 9, with the 23 missions of part 2. Pictures side by side: Huygens on Titan, Curiosity's landing, Venera 9 on the ground, Philae on 67P, Vega 1 at Halley. All tests; fresh reviewer; copies; **the owner tries part 2.**

---

# Part 3: The Moon, and all 53

### Task 13: Launches, the way to the Moon, splashdowns

**Files:** modify `Scene/MissionPicture.cs`, `Core/Missions/MissionFacts.cs` (SS-024); move `MoonSceneTests`, `MissionEndSceneTests`, `ApolloSceneTests`, `ChangeSceneTests`, `WayToTheMoonSceneTests` to `tests/Shared/`.

- [ ] Tests, besides the shared ones: a launch is over the right place on the ground of Earth, with its air, from inside the air too; the orbits round the Moon are only there while the Moon is in the picture (reported by the owner on 2026-12-22); by the splashdown only one path is left; the ascent stage ends where it struck.
- [ ] SS-024: the row for a lander on the Moon is called "Height above the Moon's average surface". Seen to fail first. Commit.

### Task 14: The gate of stage 5

- [ ] **The gate:** all shared tests pass in both apps. The number of cases is the same as before task 1, but for those listed as WPF's own. Both apps agree at all 429 events, in both views. All 53 play through without a stall (SS-026 measured here).
- [ ] Memory: after all 53 in one run of the app, no more than 200 MB above what it had after the first.
- [ ] An hour of missions chosen at random, in the real window placed beyond the edge of the screen, with Windows' memory checks as they were used for SS-058: no crash.
- [ ] A list of every control of 1.8.1 in the missions, ticked.
- [ ] All tests of both apps; fresh reviewer; copies for Windows and the Mac; the results written down; **the owner tries part 3.** Then stage 6 can be planned.

## For stage 6

- The tests of the shared code that still live in the old app's test project (`MissionsViewModelTests`, `MissionTextTests`, `MissionClockTests` and others) must move before the old app leaves the repo.
- An About window (SS-069, the owner on 2026-12-28: with 2.0): name, version and build code, copyright, "Built with Claude, an AI made by Anthropic", credits, libraries and licenses, links; also in the app menu of the Mac, in place of any "About Avalonia". The right version in the file properties, which say 1.0.0 now. The name shown is "Qapow Solar System 3D" (the owner, 2026-12-28), also in the window title.

## Not in this stage

New missions, missions of one's own, the better path of Halley's Comet, a new map of the Moon, eclipse shadows and real stars. They are on the list for after 2.0.
