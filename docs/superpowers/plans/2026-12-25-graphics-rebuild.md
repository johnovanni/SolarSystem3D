# One SolarSystem3D for Windows and Mac: the Graphics Rebuild

**Status:** written 2026-12-25 for the owner to read. Decided by the owner on 2026-12-25: our own bridge to Dawn, no WebGPUSharp; the four choices as picked below; no city lights; stage 1 is to be built ("Yes, build stage 1"). Stage 1 was built on 2026-12-25 and stage 2 on 2026-12-26 (see their results). Stages 3 to 6 each need their own plan and yes.

The first part is for the owner. The second part is for whoever builds it.

---

# Part 1: for the owner

## What you would get

- **One app for Windows and Mac**, with the same science, missions and controls on both. It would be version **2.0**.
- **Everything 1.8.1 does.** All 53 missions, the maps, the rings, the measured shapes, the search, the information panel. Nothing is dropped without asking you.
- **Better pictures in 2.0:** Earth's air as in the trial, Halley's haze with its shadow, shadows on the small worlds, and lines without gaps. The globe you are centered on keeps its exact shape wherever you slide it. Another globe near the edge can still look a little stretched, as in any flat picture.
- **More speed.** In the trial, the Solar System view ran at 74 pictures a second where 1.8.1 has 36 to 43. The full app draws more than the trial did, so expect less than that.
- **Room for what you want next:** more missions, your own missions, and space combat games.

## What happens to the app you have now

It keeps working and looking as it does. The new app is built beside it, in the same project. A little of the old app's inner code moves to a place both can use, and its tests check that nothing changes on the screen. Version 1.8.1 remains the one people download until the new one does everything it does and you say so.

New missions don't have to wait. They live in the science part, which both apps share: you would see them in today's app at once, and in the new one from stage 5.

## The six stages

You try each stage on both computers before the next one starts. Each gets its own detailed plan first, as with the missions.

| Stage | What you can try at the end |
|---|---|
| **1. The Solar System** | A new window with the clock and calendar, the Sun, planets, moons, asteroids and comets, their orbits and names. Zoom, turn, slide, click and double-click |
| **2. The worlds** | The real maps, the day/night line, feature names, Earth's air, Venus's two maps, and the Sun's picture of the day |
| **3. Rings and small worlds** | The rings of all four planets with their shadows, and the fourteen measured shapes, now with shadows on them. Halley's haze |
| **4. The panels** | Search, the Go to buttons, all the switches, the information panel, the catalogs from NASA/JPL, the keyboard keys |
| **5. The missions** | All 53, with paths, messages, the event bar, landings, time lapse and close-ups |
| **6. Version 2.0** | The installer for Windows, the Mac version, and a last comparison with 1.8.1, item by item |

Stage 5 is the largest, because the mission camera has had the most careful work. Stage 2 comes next. I can't give you an honest number of days yet; after stage 1 I'll have something to base one on.

## Is the new foundation safe to build on?

I said I would check this first.

| Part | What it does | What I found |
|---|---|---|
| **Avalonia** | The window, panels and buttons | Widely used (36.7 million downloads), free, last updated this month |
| **Dawn** | Draws on the graphics card | The part of Chrome that does this work. Google's engineers write it, and its source is free for everyone. Google doesn't promise to support it for others |
| **Our own bridge** | Lets our C# code talk to Dawn | Ours, so it can't be abandoned. It replaces WebGPUSharp, which is nearly all the work of one person |

**Could a new version of Chrome break the app? No.** The app carries its own copy of Dawn in its own folder. It never uses the one in Chrome, and that copy changes only when we change it.

**The risk comes when we want a newer Dawn**, for example because a new Windows, macOS or graphics card needs one. Dawn changes almost every day, so its commands and our bridge could stop fitting together. This is how the plan handles that:

1. **A small bridge of our own.** The trial needed about 30 of Dawn's main commands and nine special ones that put the picture into the window. The main ones are now declared stable by the group that defines them. The nine are Dawn's own and can change.
2. **A test that compares the two.** Dawn comes with a file that describes every command. A test reads that file and checks our bridge against it, number by number. If a newer Dawn doesn't fit, the test says exactly where, before anyone gets the app.
3. **Our own Dawn files.** The ones in the trial were built by the same person who writes WebGPUSharp. We would have GitHub's computers build ours directly from Dawn's source, for Windows and Mac, at no cost.
4. **A safe copy** of the finished files and of the source they came from. If Dawn disappeared one day, we could still build it.
5. **We change Dawn only for a reason**, and only after all the picture tests pass on both computers.

If Dawn ever had to go completely, only the drawing part of the app would be rewritten. The missions, the panels and the astronomy don't know that it exists.

**One thing needs your word first:** building Dawn on GitHub means pushing a small separate branch there. I'll ask you when we get to it.

## What the trial did not show

- **About 3,000 comets were left out.** The trial drew only the 1,088 with ordinary closed orbits. The others, on very long or open orbits, need another way of drawing. That is in stage 1.
- **Only your two computers were tried.** Other graphics cards may bring surprises. If a computer can't run the new graphics at all, the app must say so in plain words. The 2.0 installer must also check this first, and leave a working 1.8.1 alone if the new one can't run.
- **Hours of running, battery and heat** were not measured. Stage 1 includes an hour's run on Windows, and I'll ask you to do the same on the Mac.

## Four choices for you

1. **What should right-drag do?** Today it moves the camera sideways, which also stretches globes near the edge. I'd use the trial's way: the picture slides under your mouse and the globe keeps its shape; close to the ground, you look around instead. To make that possible, you could come closer than today: the app now stops at half a planet's radius above the ground.
2. **Older Macs with Intel chips?** I'd leave them out. The owner has a MacBook that is 8 to 10 years old, but a Mac of that age can't run macOS 26, so it could not test this version. The Mac version would need an Apple chip (M1 or later) and macOS 26, as you chose for the trial.
3. **Air on the other planets?** I'd give only Earth its air in 2.0. Venus, Mars and Titan each need their own research to be right, so I'd add them afterward, one at a time.
4. **Improvements after 2.0, or in it?** I'd first make the new app equal to 1.8.1 and release it. Then these could come one by one, each only if the owner wants it, and each with a switch: the shadows of eclipses (the Moon's on Earth, the moons' on Jupiter), the real stars behind everything, and mountains and craters in relief. City lights are left out (owner, 2026-12-25). Doing everything at once would make it hard to see what caused a problem.

## Small things I would leave out

Today's 3D view came with a few hidden extras that we never put there: **Ctrl+U** (look from above), a **double-click of the right or middle button**, and the mouse's **back button**. I'd leave these out unless you use one of them. Dragging with the middle button, the arrow keys, touch, and the globe spinning on a little after a quick drag all stay.

## One cost, for later

On your own Mac the app opens without paying anything. For **other** people it's different: a Mac warns that it "can't verify" an app that Apple hasn't checked, and they must allow it in System Settings. To avoid that, Apple's developer membership costs **$99 a year**. You don't have to decide before stage 6.

---

# Part 2: for the builder

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended here) or superpowers:subagent-driven-development to implement stage 1 task-by-task. Steps use checkbox (`- [ ]`) syntax. Stages 2 to 6 are outlines: each needs its own plan before it is built.

**Goal:** SolarSystem3D 2.0: one app for Windows and macOS that does everything 1.8.1 does, drawn by the graphics card.

**Architecture:** `SolarSystem3D.Core` stays as it is. What the WPF app has that is not tied to WPF (view models, clock, display options) moves to a project both apps use. A new drawing library talks to the graphics card and knows nothing of windows. A new Avalonia app puts the two together. The WPF app stays in the repo, and its tests stay green, until 2.0 replaces it.

**Tech Stack:** C# / .NET 10, Avalonia 12.2.2, Dawn (built by us from one fixed commit) through our own P/Invoke bridge, WGSL shaders, CommunityToolkit.Mvvm 8.3.2, xUnit, Avalonia.Headless.

**Spec:** Part 1, with the sections below. `2026-12-08-globes-design.md` and `2026-12-15-spacecraft-missions-design.md` in `docs/superpowers/specs` still say what the globes and the missions must do. The trial in `C:\repos\GraphicsTrial` shows how the drawing can be done. It is throwaway: write the code anew, with tests, and use the trial as the reference for what works.

## Approaches considered

| Approach | For | Against |
|---|---|---|
| **A. New app beside the old one, stage by stage** (recommended) | 1.8.1 is always releasable; the two can be compared on the same date; every stage can be tried | Two apps in the repo for a while |
| B. Exchange WPF's 3D view for the new drawing inside today's app first, then the window | Users get the new graphics earlier | WPF cannot run on a Mac, so the window is done twice; sharing pictures with WPF needs Direct3D 9 surfaces, which the trial did not try |
| C. Keep WPF for Windows and write a separate Mac app | The Windows app is not touched | Two apps to keep the same for ever |

And for the way to the graphics card:

| Approach | For | Against |
|---|---|---|
| **Our own bridge to Dawn** (chosen by the owner, 2026-12-25) | One set of shaders for both systems; nothing depends on one person's package; the trial already calls nine of Dawn's functions this way on both computers | We write and check the declarations; Dawn must be built by us |
| WebGPUSharp | Works in the trial | One contributor; about eight changes of Dawn in 2026, one with renamed and removed members (0.5.0); leaves out the shared pictures |
| Direct3D 11 and Metal, without Dawn | Rests only on Microsoft and Apple | Every painter and shader written and checked twice |
| wgpu-native in place of Dawn | The engine of Firefox, with the same kind of header | Its header's README says that it does not yet implement the stable version; its way of sharing pictures was not looked at |

## Global Constraints

- US spelling in all text the user sees. Nothing depends on sound. No text smaller than in 1.8.1.
- Positions, orientations and dates come from Core and AstroCore only. Shaders may repeat a calculation, but a test must compare it with Core.
- Accuracy on the screen: a dot, a line or a place on a globe is at most **0.5 dot** from where Core puts it.
- A globe in the middle of attention is a circle wherever it is slid: width and height differ by at most 1 dot.
- Speed on the owner's Windows laptop, full window, built-in catalog: at least **60** pictures a second in every stage 1 view. With 200,000 asteroids: at least 30.
- `net10.0` for every new project; `net10.0-windows` only in the old app. Windows x64 and macOS arm64. macOS 26 or newer.
- No change to existing members of AstroCore or GlobeCore without telling the owner first. Additions are fine. The new projects do not use `GlobeCore.Wpf`.
- `AVALONIA_TELEMETRY_OPTOUT=1` for every restore and build. Exact package versions, no ranges.
- No screen capture for checks: the app and the tests draw into a picture of their own.
- Windows uses `Win32PlatformOptions.CompositionMode = [LowLatencyDxgiSwapChain, RedirectionSurface]`. In the trial this was the difference between 39–48 and 60–70 pictures a second at full size.
- Tables and pictures that a shader makes for itself are made by a **compute** shader. In the trial, the air table made by a pixel shader had random wrong blocks on the Intel graphics.
- **Dawn:** one fixed commit, taken from the `chromium/<number>` branch of the stable Chrome of the day, because fixes are carried back to such branches. The app loads `webgpu_dawn` by its full path from its own folder, never by searching the computer. Nothing outside `src/SolarSystem3D.Drawing/Dawn` names a `wgpu` function, type or number. WebGPUSharp is not used, and its code is not copied: the declarations are written from Dawn's header.
- Dawn is changed only for a stated reason, on a branch of its own, with `DawnBridgeTests` and every picture test green on Windows, and the owner's check on the Mac.
- New packages are downloads: tell the owner the name, source and size, and wait for a yes. The same holds for the Dawn files that GitHub built.
- Commits stay local until the owner says "push it".

## The projects

| Project | Holds | May use |
|---|---|---|
| `src/SolarSystem3D.Core` | The science, as today, and one new type, `Rgb` | AstroCore |
| `src/SolarSystem3D.Presentation` (new) | `MainViewModel`, `MissionsViewModel`, `MissionItems`, `SimulationClock`, `DisplayOptions`, `Palette`. Namespaces stay as they are, so that the XAML and tests of the old app hardly change | Core, CommunityToolkit.Mvvm |
| `src/SolarSystem3D.Drawing` (new) | The graphics card, the shaders, the camera, dots, lines, balls; later globes, air, rings, shapes | Core, and `native/dawn`. All of its Dawn types are `internal`, so no other project can use them |
| `native/dawn` (new folder) | `win-x64/webgpu_dawn.dll`, `osx-arm64/webgpu_dawn.dylib`, `webgpu.h` made by the same build, `LICENSE` and the notices of the libraries inside Dawn, `SOURCE.md` (commit, branch, date, build options, SHA-256 of each file, where the copy of the source is) | |
| `src/SolarSystem3D.Desktop` (new) | The Avalonia window, the panels, the controllers, `--snapshot` | All of the above, Avalonia |
| `src/SolarSystem3D.App` | The WPF app, until 2.0 | As today, and Presentation |
| `tests/SolarSystem3D.Drawing.Tests`, `tests/SolarSystem3D.Desktop.Tests` (new) | Pictures drawn and measured without a window; the window without a screen (Avalonia.Headless) | |

`SolarSystem3D.Drawing` must not depend on the app's view models, so that another app (EarthWatch3D, StarMap3D, a game) can use it one day: the owner has plans of their own for the cores and engines built here (2026-12-25). Do not build anything for those apps now.

## How the drawing works

- **Units:** km. The CPU works in doubles, relative to the body in the middle (the origin, as today). What changes every picture goes to the card relative to the eye. What rarely changes (orbit lines) goes as two floats per number, high and low, and the shader takes the eye off, as in the trial's `lines.wgsl`.
- **Depth:** 32-bit float, reversed, no far plane. This replaces the tricks in `ThinLines` and `RingRenderer` for WPF's coarse depth, and with them SS-015.
- **Camera:** the picture's plane stays square to the way to the body in the middle; sliding moves the picture in its plane (`World.Plane` and `World.Drag` in the trial). From 1.25 down to 1.08 body radii from its middle this goes over into turning the eye.
- **Small bodies:** closed orbits with an eccentricity below 0.97 are moved by the shader. All others (3,000 of the 4,088 comets, and 16 asteroids), among them `SolarSystem.PassedSmallBodies`, get their place from Core on the CPU. The rule for which comets have a dot (`SceneRenderer.HasDot`: within 100 AU, and sungrazers and lost comets only within 60 days of perihelion) holds for both ways. Picking and names always use Core's places.
- **Pictures reach the window without a copy:** Direct3D 11 shared texture on Windows, IOSurface with a Metal event on the Mac (`Shared.cs` and `Dawn.cs` in the trial). These nine functions and their numbers are Dawn's own and are not part of the stable header: `DawnBridgeTests` compares them with `native/dawn/webgpu.h` like all the others.

## Stages 2 to 6: outlines

**Stage 2, the worlds.** `GlobeCatalog` maps with `MapLoadPolicy`; Venus's clouds or radar map; `BlackAreas`; terminator line; feature names; map notes; "Body size". The Sun with `LimbDarkening` and `SunPictureService`. Earth's air from the trial's `air.wgsl` and `airtable.wgsl`, with a switch in the Scene group. *Gate:* feature places within 0.5 dot of `GlobeGeometry`; the same view from both apps for every mapped body, looked at side by side; quick air within 2 of 255 of the 300-step one except on edge dots.

**Stage 3, rings and small worlds.** `RingCatalog` and `RingLight` in a shader in place of `RingSheet`; narrow rings at least one dot wide; Neptune's arcs; planet's shadow on the rings and the rings' on the planet if `RingRenderer` has it; notes. Shapes with shadows on themselves; Vesta and Ceres with maps. The time lapse at a small world without a mission (`SceneController.AdvanceLapse`) belongs here. `MainViewModel`'s Shape row says that there are no shadows and no haze: make it depend on what the app draws, and test the text in both apps. Halley's haze from `rock.wgsl`, shown only while the comet is active, with a note that its brightness is chosen. *Gate:* ring edges within 0.5 dot; brightness within 2 of 255 of `RingLight`.

**Stage 4, the panels.** All of `MainWindow.xaml`: Explore tab, information panel, catalogs, legend, view cube, notes, narrow window (this settles SS-013), keyboard (`KeyboardShortcuts`, with Command in place of Ctrl on the Mac where Mac users expect it, and a way to the overview without the Home key, which a MacBook lacks: SS-051), tab order, names for screen readers. The small issues SS-007, SS-014 and SS-018 are in this code: ask the owner whether to fix them here. *Gate:* every control of 1.8.1 is on a list and ticked.

**Stage 5, the missions.** `MissionController` (camera), `MissionRenderer`, the Missions tab, `MissionBar`, `MissionMessage`, `CraftPanel`, landings, pins, time lapse, close-ups, occlusion, dashes. The rules for the camera are in Core (`RideCamera`, `RideGuide`, `LandingView`) and stay. Likely two or three parts: deep space, orbits and landings, the Moon. *Gate:* the cases of the old app's mission scene tests, which are built on WPF's camera and view, are ported to a scene that both apps implement, and pass in both; each of the 53 missions plays through without a stall.

**Stage 6, version 2.0.** Installer and signing for the new files on Windows (it upgrades 1.8.1 in place, but first asks the new app whether it can draw on this computer, and if not, says so and changes nothing), a Mac job in `release.yml`, notarization if the owner has the membership, notices for Avalonia, Skia, HarfBuzz, Dawn and the libraries inside Dawn, our signature on `webgpu_dawn.dll`, README, qapow.com's pictures, a last list of 1.8.1 against 2.0, then the WPF app and its tests leave the repo. *Open:* whether GitHub's Windows computers, which have no graphics card, can run the app for the installer test. Stage 1, task 4 finds out how the software way of drawing does.

## Review Focus (stage 1)

- The laptop sleeps, or a USB screen is unplugged, and the graphics card is "lost": the picture comes back by itself, without a crash.
- The window is made very small, minimized, or moved to a screen with another scale: no crash, no blurred or stretched picture.
- A computer without usable graphics: one plain message that names 1.8.1, not an empty window.
- `webgpu_dawn` is missing or damaged, for example removed by an antivirus program: a plain message that says so, not a crash.
- A date far from today (1000 or 3000 AD), also played backward at 10 years a second: dots stay on their orbits.
- 200,000 downloaded asteroids: loading them does not freeze the window for more than a second.

---

## Stage 1 tasks: the Solar System

### Task 1: What both apps share

**Files:** Create `src/SolarSystem3D.Core/Viewing/Rgb.cs` and `src/SolarSystem3D.Presentation/SolarSystem3D.Presentation.csproj` (with `InternalsVisibleTo` for the old app, the new app and their tests); move `ViewModels/{MainViewModel,MissionsViewModel,MissionItems}.cs`, `Simulation/SimulationClock.cs`, `Rendering/{DisplayOptions,Palette}.cs` there. Modify `ViewModels/Converters.cs`, the places that use `Palette`, and `App.xaml`, whose `x:Static` of `Palette.Mission` is used as a WPF color: set that brush in code. Test: `tests/SolarSystem3D.App.Tests/PaletteTests.cs`.

**Interfaces:** Produces `public readonly record struct Rgb(byte R, byte G, byte B)`; all of `Palette` and `LegendItem` use it in place of `System.Windows.Media.Color`. `Rgb` is in Core because Drawing uses it too, and Drawing must not know the view models. The old app gets one extension, `Color ToWpf(this Rgb c)`.

- [ ] Test first: `Palette.Background == new Rgb(4, 6, 14)`, `Palette.Mission == new Rgb(30, 240, 195)`. Run: fails to build.
- [ ] Move the files; exchange `Color` for `Rgb`.
- [ ] Run `pwsh tools/Run-Tests.ps1`. Expected: everything passes, with the same number of tests as before, plus the new ones.
- [ ] `--snapshot` of Earth, Saturn and Voyager 1 before and after: in the 3D view no dot differs. (The status bar shows timings, so it is left out.) Commit.

### Task 2: Our own Dawn files

**Files:** Create `.github/workflows/dawn.yml`, `native/dawn/*` as listed under "The projects", `docs/dawn.md` (how to change Dawn, step by step).

What is known (looked up 2026-12-25): Dawn builds with CMake and `DAWN_FETCH_DEPENDENCIES=ON`. `DAWN_BUILD_MONOLITHIC_LIBRARY` is `STATIC` unless set, and the recipe for Dawn's own nightly files does not set it, so those files are probably of no use to C#; they were not opened. The owner's laptop has Visual Studio but no C++ tools were found, and it cannot build for the Mac. GitHub's computers can do both and are free for a public repository.

Options: `CMAKE_BUILD_TYPE=Release`, `DAWN_FETCH_DEPENDENCIES=ON`, `DAWN_BUILD_MONOLITHIC_LIBRARY=SHARED`, `BUILD_SHARED_LIBS=OFF`, samples, tests, GLFW, null, OpenGL and OpenGL ES off. Windows: D3D11 on, D3D12 on (for `CardChoice.Software`, if D3D11 can't serve it; otherwise off), Vulkan off, `CMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded` with `ABSL_MSVC_STATIC_RUNTIME=ON`, so that users need no extra Microsoft files. Mac: Metal on, Vulkan off, `CMAKE_OSX_ARCHITECTURES=arm64`. Target `webgpu_dawn`.

- [ ] Write the workflow. It runs when the branch `build-dawn` is pushed (a manual start would need the file on `main`), has `contents: read` only, uses no secrets, names its actions by commit, and must not start `release.yml`. It gives four things: the Windows file, the Mac file, the generated `webgpu.h`, and an archive of the source with the dependencies it fetched.
- [ ] **Ask the owner** before pushing the branch `build-dawn`. Then ask again before downloading the results, with their sizes.
- [ ] Put the files in `native/dawn` and write `SOURCE.md`. Tell the owner the size of the source archive and ask where to keep it: the repo is not the place for it.
- [ ] Test `DawnFilesTests`: the SHA-256 of every file is the one in `SOURCE.md`; the Windows file needs no Microsoft C++ runtime.
- [ ] If the build fails and cannot be mended in reasonable time: go on with the two files of the trial (WebGPUSharp 0.5.8, built from the "chrome 155" version of Dawn, exact commit not known) with the header that fits them, record it as a ruling, and come back to this task before stage 1 ends.
- [ ] Commit.

### Task 3: The bridge

**Files:** Create `src/SolarSystem3D.Drawing/Dawn/{DawnLibrary,DawnFunctions,DawnTypes,DawnNumbers,DawnHandles}.cs`; `tests/SolarSystem3D.Drawing.Tests/{DawnHeader,DawnBridgeTests}.cs`.

**Interfaces:** Consumes `native/dawn/webgpu.h` and the two libraries. Produces, all `internal`: the `wgpu…` functions that the painters need, as `[DllImport]`; their structs and enums under the header's names without the prefix `WGPU`; one handle type per object, released once; `DawnLibrary.Load()`, which throws `NoGraphicsException`. That type is made here; Task 4 gives it its other sentences.

What the trial used, as the first list: instance (create, wait), adapter (request, info, feature), device (request, queue, lost and error callbacks), buffer (create, write, map, read, unmap), texture and view (create, write, copy to a buffer), sampler, shader module, render and compute pipeline with the automatic layout, bind group, command encoder, render and compute pass, draw, dispatch, submit, work done; and the nine for shared pictures and fences. Add a function only when a painter needs it.

- [ ] Write `DawnHeader`, a small reader of `webgpu.h` for functions, structs, enums and flags (the header is generated and regular), with its own tests on a short piece of header.
- [ ] Tests, each seen to fail first with one wrong number, one field in the wrong order and one missing function:
  - every function of the bridge is in the header with the same number and kinds of parameters, and is exported by the library of this computer;
  - every struct has the header's fields in the header's order, with the size and offsets that follow from C's rules on 64-bit;
  - every enum and flag value is the header's.
- [ ] A test reads the other system's library as a file and finds the name of every function in it, so that the Mac's file is checked on Windows too.
- [ ] A test with a small WGSL error: the message of Dawn arrives as readable text in the exception. Callbacks are `[UnmanagedCallersOnly]`, and an exception in one never crosses into Dawn.
- [ ] Open and close 200 cards, textures and buffers: the memory of the process ends within 20 MB of that after the first 20.
- [ ] A missing and a damaged library file each give `NoGraphicsException` with a plain sentence.
- [ ] Commit.

### Task 4: The graphics card, without a window

**Files:** Create `src/SolarSystem3D.Drawing/{GraphicsCard,PictureTarget}.cs`; `tests/SolarSystem3D.Drawing.Tests/GraphicsCardTests.cs`.

**Interfaces:** Consumes the bridge. Produces
`GraphicsCard.Open(CardChoice choice = CardChoice.Best)` with `enum CardChoice { Best, Software }`, which throws `NoGraphicsException` (Task 3) with a sentence for the user; `string Name`; `event EventHandler? Lost`;
`PictureTarget(GraphicsCard card, int width, int height)` with `byte[] Read()` (RGBA, rows from the top).

- [ ] Tests: a picture cleared to (10, 20, 30) reads back so in every dot, at 1 × 1, 333 × 77 and 2200 × 1500.
- [ ] Try `CardChoice.Software` on Windows. Write in the results file whether it works and how fast. If it does not work, that is a finding for stage 6, not a failure of this task.
- [ ] Commit.

### Task 5: The camera

**Files:** Create `src/SolarSystem3D.Drawing/ViewCamera.cs`; `tests/SolarSystem3D.Drawing.Tests/ViewCameraTests.cs`.

**Interfaces:** Produces `ViewCamera` with `double RadiusKm`, `Vector3d EyeKm` (from the origin), `double DistanceKm`, `void Turn(double leftDeg, double upDeg)`, `void Slide(double dx, double dy)`, `void Resize(int width, int height)`, `(double X, double Y)? Project(Vector3d km)` (dots; null behind the eye), `double DotsAcross(double km, Vector3d at)`, `ViewNumbers ForTheCard()`. View 45° wide, as in 1.8.1.

- [ ] Tests, all in space from 6 radii: slide by (300, 0), (760, 0), (0, −300), (700, 330) in 1920 × 1009: the middle moves by exactly that (0.01 dot), and the ball's outline is as wide as high (0.01 dot).
- [ ] Five circles of 10°, 25° and 40°: the ball leans at most 1.5° on the way and 0.1° at the end.
- [ ] From 1.05 radii, once round on the horizon: the horizon stays level within 0.1°.
- [ ] Turning after sliding keeps the ball where it was slid to. Commit.

### Task 6: Dots and lines

**Files:** Create `src/SolarSystem3D.Drawing/{Frame,DotPainter,LinePainter}.cs`, `Shaders/{common,dots,lines}.wgsl`; `tests/.../{DotTests,LineTests}.cs`.

**Interfaces:** Produces `Frame(GraphicsCard card, PictureTarget target, ViewCamera camera, double jdTT)`, one picture being made, and for every painter `void Draw(Frame frame)`;
`DotPainter.SetOrbits(int id, IReadOnlyList<OrbitDot> orbits, Rgb color, double size)` with `readonly record struct OrbitDot(KeplerOrbit Orbit, double ShownFromJd, double ShownUntilJd, double FarthestAu)`, `DotPainter.SetPlaces(int id, IReadOnlyList<Vector3d> km, Rgb color, double size)`, `DotPainter.Remove(int id)`; `LinePainter.Set(int id, IReadOnlyList<Vector3d> km, Rgb color, double width, double opacity)`, `LinePainter.Remove(int id)`.

- [ ] Tests: 60 asteroids and comets, drawn one by one from above the Sun and from near Earth, today, 390 days on, and in 1000 and 3000 AD: the middle of the dot within 0.5 dot of `ViewCamera.Project` of Core's place.
- [ ] Every asteroid and comet of the built-in catalog is given to one of the two ways, and none to both; on five dates the comets with a dot are those for which `HasDot` is true, among them one lost comet ("D/") and one that goes beyond 100 AU.
- [ ] A line that passes 6,400 km from the eye stays its own width; Earth's orbit passes within 1 dot of Earth's middle from 6,400 km to 1 million km; a line that begins behind the eye has no wide band.
- [ ] Commit.

### Task 7: Balls

**Files:** Create `src/SolarSystem3D.Drawing/BallPainter.cs`, `Shaders/ball.wgsl`; `tests/.../BallTests.cs`.

**Interfaces:** Produces `BallPainter.Set(IReadOnlyList<Ball> balls)`, `readonly record struct Ball(Vector3d Km, double RadiusKm, Rgb Color, bool Glows, double LeastDots)`.

- [ ] Tests: the outline is where `Project` puts it (0.5 dot); the lit side faces the Sun; a moon behind its planet is hidden and one in front is not, also with the two 100 km apart as seen from 10 million km; a ball smaller than `LeastDots` is drawn as a dot of that size.
- [ ] The Sun glows and is drawn at most 10 times too large, as `GlobeRenderer.DrawScale` has it. Commit.

### Task 8: The window

**Files:** Create `src/SolarSystem3D.Desktop/{Program,App,MainWindow}` and `Views/SceneView.cs`; `src/SolarSystem3D.Drawing/{SharedPicture,WindowsPicture,MacPicture}.cs`; `tools/pack-mac.py` (the trial's is the reference); `tests/SolarSystem3D.Desktop.Tests/WindowTests.cs`.

**Interfaces:** Consumes `GraphicsCard.Lost`. Produces `SceneView : Control` with `event Action<TimeSpan>? BeforePicture`, `double PicturesASecond`.

- [ ] The same picture drawn 100 times is the same 100 times.
- [ ] After `Lost`, the next picture is right again (test by destroying the device).
- [ ] Sizes 1 × 1 and minimized: no exception. Other scale: the picture has as many dots as the screen.
- [ ] The two messages of the old app: the catalogs cannot be loaded, and an unexpected error.
- [ ] `NoGraphicsException` at the start: a window with its sentence and the address of the 1.8.1 download.
- [ ] Commit. Pack it for the Mac and ask the owner to open it there: the first proof of the real app's window on the Mac.

### Task 9: What is in the picture

**Files:** Create `src/SolarSystem3D.Desktop/Scene/{SceneContent,OrbitLines}.cs`; `tests/SolarSystem3D.Desktop.Tests/SceneContentTests.cs`.

**Interfaces:** Consumes `SolarSystem`, `DisplayOptions`, and the painters. Produces `SceneContent.Attach(SolarSystem)`, `SetOrigin(CelestialBody)`, `Update(DateTime utc, ViewCamera camera)`.

The rules for what is shown come from `SceneRenderer` and `OrbitCache`: moons and their orbits when zoomed in, orbit lines of comets within a year of perihelion, dots of comets by `HasDot`, orbit lines of the N brightest asteroids, colors by group, the ecliptic grid, marker size, body size.

- [ ] Tests: for each switch of `DisplayOptions` that stage 1 has, on and off change what is given to the painters, and nothing else. The set of moons shown at Jupiter, Saturn and Earth is the same as in the old app at three distances.
- [ ] Commit.

### Task 10: Names, picking, the selection

**Files:** Create `src/SolarSystem3D.Desktop/Scene/{NameLayer,Picker}.cs`; tests beside.

**Interfaces:** Produces `Picker.At(Point screen) : CelestialBody?`, `NameLayer.Place(...)`.

- [ ] Tests, written new from what `LabelOverlay` and `SceneRenderer.Pick` do, as the old tests cover them only inside missions: names do not overlap; the name of a body behind another is not shown; clicking the middle of a slid globe picks it. Commit.

### Task 11: The clock, the mouse and the bars

**Files:** Create `src/SolarSystem3D.Desktop/Controllers/{SceneController,Gestures}.cs`, `Views/{ClockBar,StatusBar}.axaml`; tests beside.

**Interfaces:** Consumes `MainViewModel` as it is, `WheelZoom`, `WindowFit` and `CameraFlight` from Core. The new app has its own closest approach, 1.05 radii from the middle for a ball, so that one can look around near the ground; the 1.5 in `WheelZoom` stays for the old app (pass it in; do not change the constant). The help text "Right-drag: pan" becomes what choice 1 decides, in the new app only.

- [ ] Tests, written new from what `SceneController` does (it has no tests of its own): after a stall of 5 seconds the clock moves on by a quarter of a second; the wheel stops at the closest approach. Double-click centers; the wheel zooms toward the selected body; Home shows the overview; Space plays and pauses; editing the date pauses the clock.
- [ ] The arrow keys, touch, a drag with the middle button, and turning on a little after a quick drag work as in the old app. Not rebuilt, unless the owner says otherwise: Ctrl+U, a double-click of the right or middle button, the mouse's back button.
- [ ] The names of every button and box in the clock bar are the same as in `MainWindow.xaml`. Commit.

### Task 12: Comparing, measuring, packing

**Files:** Create `src/SolarSystem3D.Desktop/Snapshot.cs`; modify `SnapshotOptions.cs` (Core), the old app's `MainWindow.xaml.cs`, `tools/Run-Tests.ps1`, `README.md`.

- [ ] Give `SnapshotOptions` `--distance <km>`, `--field-of-view <degrees>` and `--catalog <folder>`, in both apps, with tests. Today it can only frame one body at 70% of the height, 5° wide.
- [ ] `--snapshot` with the options of `SnapshotOptions` that stage 1 can serve; a wrong option gives a sentence and exit code 1 (this is SS-038's trouble in the old app).
- [ ] The same ten views from both apps, side by side on one sheet: the overview, Earth and the Moon, Jupiter and Saturn with moons, Pluto, a comet near the Sun, 1000 AD, 3000 AD, 200,000 asteroids, "Body size" 1000. The old app draws with `--no-globes`, since stage 1 has plain balls. The 200,000 asteroids go into a folder for the test, never into the owner's own; ask before downloading them.
- [ ] Alone on a quiet computer: pictures a second in the ten views, on the laptop's screen and a USB screen. One hour of play at 1 month a second: memory at the end within 50 MB of that after five minutes.
- [ ] The new tests run in `Run-Tests.ps1` beside the old ones, on several cores.
- [ ] Results file `docs/superpowers/plans/2026-12-25-graphics-rebuild-stage1-results.md`, with everything not checked. One fresh review of the whole branch. Then the owner tries it on both computers.
