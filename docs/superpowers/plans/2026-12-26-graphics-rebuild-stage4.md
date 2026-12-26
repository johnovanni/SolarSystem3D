# Graphics rebuild, stage 4: the panels. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The new app's window has everything around the picture that 1.8.1 has, but for the missions: the search, the "Go to" buttons, all switches, the colors of the asteroids, the catalogs, the facts about the selected object, and the cube that shows and sets the direction of the view. It can be used in a narrow window and with the keyboard alone, also on a MacBook. And it keeps a small file of its last steps, which tells more if it ever closes by itself.

**Architecture:** Two new views on both sides of the picture, `ExplorePanel` and `FactsPanel`, bound to the `MainViewModel` that both apps share; a small control of our own, `ViewCube`, drawn by Avalonia over the picture; `StepLog`, which listens to the view model, the controller and the window and writes lines to a file. The scene already follows all of `DisplayOptions`.

**Tech Stack:** as in stages 1 to 3. No new package and no download.

**Spec:** [the plan of the rebuild](2026-12-25-graphics-rebuild.md), "Stage 4, the panels", with its Global Constraints. Reference: `MainWindow.xaml`, `MainWindow.xaml.cs`, `KeyboardShortcuts.cs` of the old app.

The owner said on 2026-12-26: "Go ahead and add the next steps file on the next stage" and "just go ahead and move onto Stage 4". So this plan is written and built in one go. Nothing of stage 5 is begun. The commits stay on this computer until the owner says push.

## Decisions

| Question | Decision | Why |
|---|---|---|
| Where are the panels? | Beside the picture: Explore on the left, 290 wide; the facts on the right, 320 wide | As 1.8.1 |
| The "Missions" tab | Not there until stage 5 | An empty tab would only disappoint |
| A narrow window | Two buttons in the upper corners of the picture, "Explore" and "Facts", open and close the panels. (Changed while building: in the top bar they would have pushed its buttons onto a second line on a laptop.) In a window narrower than 1,000 only one of them is open at a time, and at the start none | The picture needs room. On a wide screen the buttons give a larger picture too |
| The search | As in 1.8.1, and more: Enter goes to the first one found or the one chosen, the arrow down goes into the list, Escape empties the box. Ctrl+F (Command+F on the Mac) goes to the box | The owner looked in vain for Halley's Comet; typing "Halley" and Enter should be all |
| Nothing is found | A line says so | An empty list looks like a fault |
| Overview without a Home key (SS-051) | H, on both systems. Home stays. The help names Home only on Windows | As suggested in the issue |
| Nearer and farther without Page Up and Page Down | + and − as well | The same keyboard lacks those keys |
| The cube | Drawn by us: it turns with the view, a click on a side looks from there, a second click on the same side looks from the opposite one. Letters as in 1.8.1, and a tip that says what they mean | Helix's cube is part of WPF |
| Space on a button | Plays and pauses, as now | As 1.8.1 outside the missions |
| SS-007, SS-014, SS-018 | All three are fixed. SS-007 and SS-018 are in what both apps share | Small, and in the code of this stage |
| What the map in the middle is | No longer said on its own: the facts say it of the selected object | As 1.8.1 |
| The file of the last steps | One for each run, in `SolarSystem3D/Steps` in the folder for the app's data (`%LOCALAPPDATA%`, or `~/Library/Application Support`). Every line is handed to the system at once, so that it is there also after a crash. The newest ten files are kept, each of 1 MB at most | |
| What is in it | The versions, the graphics card, screens and window; then with their times: what is selected and centered on, switches, the clock's date and speed, drags, wheel and touch in short, the card opened or lost, catalogs, errors, and every 30 seconds the memory used and the pictures a second | What was missing on 2026-12-26 (SS-058) |
| What is not in it | What is typed in the search, names of people or folders. It is never sent anywhere | Privacy |
| After a run that did not end well | At the next start a message says so and where the file is, with a button that shows it | Otherwise nobody would find it. It can also be the computer that was switched off: the message says that too |

## Review Focus

- A window of 640 x 400, and one that is made narrow and wide again with both panels open.
- 200,000 asteroids: typing in the search, and changing the catalog while the search shows bodies of the old one.
- The facts change four times a second: a screen reader and the place that one has scrolled to must not jump.
- Two copies of the app at the same time, a full disk, or a folder that cannot be written: the file of the steps never stops the app.
- A key that is typed in the search box ("h", "f", "+", space) must stay a letter.
- The cube at the poles, where "up" changes.

---

### Task 1: The three small faults

**Files:** modify `src/SolarSystem3D.Presentation/ViewModels/MainViewModel.cs`, `MissionsViewModel.cs`, `src/SolarSystem3D.App/MainWindow.xaml`, `src/SolarSystem3D.Desktop/Scene/NameLayer.cs`, `Controllers/SceneController.cs`; tests `tests/SolarSystem3D.Desktop.Tests/FactsTests.cs`, `NamesAndPickingTests.cs`.

**Produces:** `MainViewModel.Times(double) : string` ("1.5", "12"), `MainViewModel.BodyScaleText`; `NameLayer.MoonsInView(SceneContent) : int`.

- [ ] Tests, each seen to fail first: a latitude that rounds to nothing reads "0.000°"; the Moon's distance from Earth is there once, and its light takes "1.3 s"; at 1.5 both the slider and the note say 1.5; near Io only the moons in the picture are counted, and none behind Jupiter. Commit.

### Task 2: The Explore panel

**Files:** create `src/SolarSystem3D.Desktop/Views/ExplorePanel.axaml(.cs)`; delete `Views/ViewPanel.axaml(.cs)`; modify `App.axaml` (styles for buttons, titles, check boxes, expanders), `MainWindow.axaml(.cs)`, `SceneContent.cs` (without `MapOfTheMiddle`); test `tests/SolarSystem3D.Desktop.Tests/ExploreTests.cs`.

- [ ] Tests: every property of `DisplayOptions` has a control that changes it, by its name; the search finds "Halley", Enter goes there, down and Enter goes to the second one, Escape empties; "zzz" says that nothing is found; double-click on a result goes there; each "Go to" button finds its body; the colors are all there; the buttons of the catalogs are off while one is downloaded. Commit.

### Task 3: The facts

**Files:** create `src/SolarSystem3D.Desktop/Views/FactsPanel.axaml(.cs)`; modify `MainWindow.axaml(.cs)`; test `FactsTests.cs`.

- [ ] Tests: the title, kind and rows of the view model are shown for the Sun, Saturn, Halley and nothing selected; "Center on it" is off when nothing is selected; rows change in place while the clock runs, and the place scrolled to stays; the help names H, and Home only where there is such a key. Commit.

### Task 4: Narrow windows and the keyboard

**Files:** modify `Views/ClockBar.axaml`, `MainWindow.axaml(.cs)`, `Controllers/Keys.cs`, `Controllers/Gestures.cs`; tests `ExploreTests.cs`, `ControllerTests.cs`.

- [ ] Tests: at 640 x 400 every control of the bar is inside the window, and one panel at most is open; wide again, both are back; H, Home, +, −, Ctrl/Command+F; the same keys in the search box are letters; Tab goes through the bar, Explore, the picture and the facts in this order; every control that takes the keyboard has a name for screen readers. Commit.

### Task 5: The cube

**Files:** create `src/SolarSystem3D.Desktop/Views/ViewCube.cs`; modify `SceneController.cs` (`LookFrom(Vector3d way)`), `MainWindow.axaml`; test `tests/SolarSystem3D.Desktop.Tests/ViewCubeTests.cs`.

- [ ] Tests: the side that faces the camera is the one that `Camera.EyeKm` is on, for 26 directions; a click on each visible side flies to it with the same distance; again on it: to the opposite side; from above the picture is not mirrored; a click beside the cube reaches the picture. Commit.

### Task 6: The file of the last steps

**Files:** create `src/SolarSystem3D.Desktop/Steps/StepFile.cs` (the file), `StepLog.cs` (what is written); modify `App.axaml.cs`, `MainWindow.axaml.cs`, `SceneView.cs`, `MessageWindow.axaml(.cs)`; test `tests/SolarSystem3D.Desktop.Tests/StepTests.cs`.

- [ ] Tests, each seen to fail first: a process that is killed leaves all its lines; a run that closed well is not told of, one that did not is told of once; one that still runs is not told of; ten files are kept; it stops at 1 MB and says so; no error when the folder cannot be written; what is typed in the search is not in it; selecting a comet, a switch, a drag, a lost card each have their line. Commit.

### Task 7: The list, speed, tests, review, copies

- [ ] **Gate:** every control of 1.8.1's window is on a list in the results, and ticked, or waits for the missions.
- [ ] Look at the window at 1500 x 920, 1000 x 640 and 640 x 400, beside 1.8.1.
- [ ] Speed, alone on the computer, against the copy of stage 3: the overview and Saturn, with both panels open.
- [ ] `pwsh tools/Run-Tests.ps1`: everything, also the old app.
- [ ] Review of the whole stage by a fresh reviewer; fixes with a failing test first.
- [ ] Copies for Windows and the Mac in `artifacts/stage4/`; results in `2026-12-26-graphics-rebuild-stage4-results.md`. Then stop.
