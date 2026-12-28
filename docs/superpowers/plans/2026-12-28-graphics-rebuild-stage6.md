# Version 2.0 (graphics rebuild, stage 6)

Part 1 is for the owner. Part 2 is for the builder.

# Part 1: what happens in this stage

The new app shows all that 1.8.1 shows. This stage turns it into a version that people can install: **Qapow Solar System 3D 2.0** for Windows and for the Mac. It has two parts. Part A makes everything ready, and you try it. Part B is the release itself, and each step of it waits for your word.

## What you will see

**An About window.** A small **About** button in the app opens it. On the Mac it is also the first line of the app's menu. Roughly:

```
Qapow Solar System 3D
Version 2.0.0 (build 1a2b3c4)
© 2026 John M. Apolloni
Built with Claude, an AI made by Anthropic

An interactive 3D map of the solar system.

Data and pictures     NASA/JPL Horizons and Small-Body Database, map makers, ...
Software libraries    Avalonia, SkiaSharp, HarfBuzz, Dawn, .NET, ...

[License texts]  [Project page]  [Data folder]                    [Close]
```

**The new name** in the window title, the Start menu, Windows' list of apps, the Mac's app and the installer.

**The installer on Windows** updates 1.8.1 in its place. Before it changes anything it lets the new app draw for a few seconds, so a window opens and closes by itself. If your graphics card can't do it, the installer says so in plain words, and 1.8.1 stays as it was. Downloaded catalogs are kept.

**On the Mac** you open one file and drag the app to Applications. It gets our own icon.

## What goes away

- **The old app's code leaves the project.** Version 1.8.1 stays on GitHub, and its code stays in the history, so we can always go back to it or mend it. The tests that belong to both apps move over first. Those that only test the old way of drawing go with it.
- **The three small hidden mouse and keyboard extras** that the rebuild plan already leaves out.
- **A full test run should become much shorter**, as the old app's tests no longer run. I'll measure it.

## What I will check before you try it

- Every button and switch of 1.8.1, once more, against a list.
- The app running for hours on Windows. The one unexplained crash of December 26 (SS-058) has not come back, but its cause was never found. I can't promise that it is gone.
- Install, update and uninstall, on GitHub's computers.

What I can't check myself: how the Mac version looks and feels, other people's graphics cards, and how long a battery lasts.

## Your choices

1. **Should other people get the Mac version too?** Your own Mac needs nothing more. For everybody else, a Mac blocks an app that Apple hasn't checked, and they would have to go to System Settings and choose "Open Anyway". Apple itself advises people against doing that. Apple's check needs its developer membership, $99 a year when I looked this up for the rebuild plan; please look at the price on Apple's page before you pay.
   - **My pick:** release 2.0 for Windows, keep the Mac version for yourself, and add it for everybody when and if you join. Nothing is lost by waiting: the Mac part will be built either way.
   - Or join now, and both come out together. You would sign up and pay yourself.
   - Or offer it unchecked, with a clear note.
2. **A license for the project?** The code is public on GitHub, but it has no license file, so by the usual rules nobody else may reuse it. That is a fair choice, only it should be yours. **My pick:** the MIT License, which EarthWatch3D, AstroCore and GlobeCore already have. It lets anybody use, change and even sell the code, as long as they keep your copyright line.
3. **Which small issues should go in?** **My pick:** only the two orbit lines that don't close properly (SS-016 Hyperion and Titan, SS-062 the Moon). The outer moons that drift (SS-009, SS-010) and Pluto's small moons (SS-061) are real science work, and I'd do them well after 2.0.

If you just say "build it", I'll go with my three picks.

---

# Part 2: for the builder

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans, task by task. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Release 2.0.0 of SolarSystem3D from `src/SolarSystem3D.Desktop`, for Windows x64 and macOS arm64, in place of the WPF app.

**Architecture:** The WPF app and its test project leave the repo after the shared tests have moved. One version number in `Directory.Build.props` feeds the app, the installer and the Mac bundle. The installer runs the app's own `--check` before it changes anything. `release.yml` gets a Mac job beside the Windows one, and publishes only when all wanted jobs are green.

**Tech Stack:** .NET 10, Avalonia 12.2.2, Inno Setup 6, GitHub Actions (`windows-latest`, `macos-26`), Azure Artifact Signing, Apple `codesign` / `notarytool` (only with the membership).

**Spec:** Part 1, and Part 1 and "Stage 6" of `2026-12-25-graphics-rebuild.md`.

## Global Constraints

- All of the global constraints of `2026-12-25-graphics-rebuild.md` stay in force.
- Name shown: `Qapow Solar System 3D`. Copyright: `© 2026 John M. Apolloni`. Credit: `Built with Claude, an AI made by Anthropic`. The copyright line is the only place in the repo's texts with the owner's name, besides what the installer already has.
- `AppId` of the installer, the install folder `Qapow\SolarSystem3D`, the data folder `%LOCALAPPDATA%\SolarSystem3D` and the file names `SolarSystem3D-Setup.exe` and `SolarSystem3D-win-x64.zip` do not change: qapow.com links to them.
- The Windows program file stays `SolarSystem3D.App.exe`, so taskbar pins, desktop shortcuts and firewall rules of 1.8.1 go on working.
- US spelling. Nothing depends on sound.
- No push, pull request, merge, tag, release or deleted branch without the owner's word. No account, payment, certificate or password is handled by the builder: the owner puts Apple's keys into GitHub's secrets.
- New downloads (packages, tools) are named with source and size, and wait for a yes.

## Review Focus

- An update from 1.8.1 while the app is running, or with a desktop shortcut or taskbar pin: one working shortcut, no leftover WPF files.
- The check in the installer hangs or crashes (bad driver, Remote Desktop, no screen): the installer ends or asks within 90 seconds, and 1.8.1 is untouched.
- Installing to a folder that the user picked and that holds other files: only our own old files are deleted.
- `webgpu_dawn.dll` removed by an antivirus program after the installation: the plain message from stage 1 with the new name.
- A Mac opens the app from the Downloads folder or from the archive: it starts, and its data goes to Application Support.

## What moves and what goes

| Tests of `SolarSystem3D.App.Tests` | What happens |
|---|---|
| The 18 linked scene test files, and `BesideVoyager` | Move to `SolarSystem3D.Desktop.MissionTests`; the links go |
| `MissionsViewModelTests` (56), `MissionTextTests` (19), `MissionClockTests` (6), `PaletteTests` (5) | Move to a new `tests/SolarSystem3D.Presentation.Tests`, which needs no window |
| `MissionWindowTests` (43), `OuterFiveWindowTests` (5), `ShapeSceneTests` (8), `PlayThroughTests` (2), `PathGapTests` (2), `AsteroidDotTests`, `OrbitLineTests`, `NamesNoteTests`, `MoonsInViewTests`, `StraightDownTests`, `ArrowKeyTests`, `SnapshotWindowTests`, `MemoryTests` | One line each in a table: which test of the new app covers it, or port it, or why it means nothing there |
| `ThinLinesTests`, `RingRendererTests`, `ProjectorTests`, `WindowWatch`, `TestApp`, `TestWindow` | Test only WPF's drawing or serve it; go with it, after the same look |

The numbers are test methods, counted 2026-12-28; many have a case for each mission.

---

## Part A: ready to release

### Task 1: The table of tests

- [ ] Write the table above out in full into `2026-12-28-graphics-rebuild-stage6-results.md`: every test method that is not linked, with the test of the new app that covers it, "port", or the reason why it goes. A method with no line fails this task.
- [ ] Port those marked "port", into `Desktop.Tests` or `Desktop.MissionTests`. Each must fail once when the behavior it guards is broken on purpose.
- [ ] Commit. Both apps' tests are green.

### Task 2: The tests move, the old app goes

**Files:** Create `tests/SolarSystem3D.Presentation.Tests`. Move the files as in the table, `tests/SolarSystem3D.App.Tests/Data`, and `src/SolarSystem3D.App/Assets` to `src/SolarSystem3D.Desktop/Assets`. Delete `src/SolarSystem3D.App`, `tests/SolarSystem3D.App.Tests`, and the submodule `external/GlobeCore` (only `GlobeCore.Wpf` was used, and only by the old app; GlobeCore itself is not touched). Modify the solution, `tools/Run-Tests.ps1`, `tools/test-times.csv`, `tools/README.md` and every path that names the old folders (`git grep "SolarSystem3D.App[/\\\\]"`).

- [ ] Note the number of cases of each moved class before the move.
- [ ] Move with `git mv`; take out the `NEW_APP` conditions and `WpfNames.cs` where a plain name does.
- [ ] Run all tests. Expected: all green, and the same number of cases for each moved class. Write down the new time of the whole run; save the times with `-SaveTimes`.
- [ ] `git grep -i -E "wpf|helix"` over `src`, `tests`, `tools`: every line left is a record or is mended. Commit.

### Task 3: One version, one name

**Files:** Create `Directory.Build.props` (`<Version>2.0.0</Version>`, `Product`, `Company`, `Copyright`), `src/SolarSystem3D.Presentation/AppInfo.cs`; test `AppInfoTests.cs` in `Presentation.Tests`. Modify `SolarSystem3D.Desktop.csproj` (`<AssemblyName>SolarSystem3D.App</AssemblyName>`), `App.axaml`, `App.axaml.cs`, `MainWindow.axaml`, `NoGraphicsView.axaml.cs`, `Steps/StepLog.cs`, `tools/pack-mac.py`, and all `InternalsVisibleTo`, `avares://` and test paths that use the assembly's name.

**Interfaces:** Produces `AppInfo.DisplayName`, `.Copyright`, `.BuiltWith`, `.ProjectPage`, `.Version` ("2.0.0"), `.Build` (the first 7 characters of the commit from `AssemblyInformationalVersion`, or "" when there is none).

- [ ] Tests first: `Assert.Equal("Qapow Solar System 3D", AppInfo.DisplayName)`; `Version` equals `Directory.Build.props`; `Build` matches `^([0-9a-f]{7})?$`; the main window's title is `DisplayName`; the first line of the steps file has name, version and build.
- [ ] `git grep "Solar System 3D" -- src` afterward finds the name only in `AppInfo.cs` and in XAML that can't use it.
- [ ] The file properties of the published `.exe` say 2.0.0 and the name. Commit.

### Task 4: The About window

**Files:** Create `src/SolarSystem3D.Presentation/ViewModels/AboutViewModel.cs`, `src/SolarSystem3D.Desktop/Views/AboutWindow.axaml(.cs)`, `THIRD-PARTY-NOTICES.txt`. Modify `MainWindow.axaml` (button "About", last in the tab order of its row), `App.axaml` (`NativeMenu` with "About Qapow Solar System 3D"), `Snapshot.cs` (`--about`). Test: `AboutTests.cs`.

**Interfaces:** Consumes `AppInfo`. Produces `AboutViewModel.Credits` and `.Licenses` as `IReadOnlyList<AboutLine>(string Name, string Url, string Text)`, `OpenNoticesCommand`, `OpenDataFolderCommand`, `string Message`.

The model is EarthWatch3D's `AboutWindow.xaml`; write it anew for Avalonia, in US spelling ("License"). The credits come from the sources that the app really uses: take them from `docs/research`, `tools/maps`, `tools/shapes`, `tools/rings` and the notes in the app, and give each the credit line that its maker asks for. `THIRD-PARTY-NOTICES.txt` has the full texts for Avalonia, SkiaSharp and Skia, HarfBuzzSharp and HarfBuzz, CommunityToolkit.Mvvm, MicroCom, Tmds.DBus, the .NET runtime, AstroCore, and Dawn with those parts in `native/dawn/licenses` that are in the libraries.

- [ ] Tests first: every package in the published `.deps.json` and `webgpu_dawn` has a line in the notices, and so has every map, shape and ring source; Escape and Close close the window; every link is `https`; each control has a name for screen readers; the window fits a 1366 × 768 screen and scrolls; on opening, the keyboard is in the window.
- [ ] A link that can't be opened puts a sentence into `Message`, never an exception.
- [ ] Look at the picture from `--about` at 100% and 150%. Commit.

### Task 5: The check that an installer can trust

**Files:** Modify `SelfCheck.cs`, `Program.cs`. Test: `SelfCheckTests.cs`.

- [ ] Exit codes: 0 can draw, 1 cannot draw (with the reason in the report), 2 no answer. A timer on a thread of its own ends the process with 2 after 60 seconds, also when the window's thread hangs.
- [ ] Tests first: a view that fails gives 1 and a report that starts with `Cannot draw:`; a view that never draws and a blocked window thread both give 2 within the limit (use a short limit in the test).
- [ ] Also: a software card counts as "can draw", and the report says `software` and the pictures per second. Commit.

### Task 6: The installer

**Files:** Modify `packaging/installer/SolarSystem3D.iss`, `Test-Installer.ps1`. Create `packaging/installer/old-files.iss`: the names of the files of 1.8.1 that 2.0 does not have, as `[InstallDelete]` lines, each by its full name and never with a wildcard (made from the list of files of 1.8.1 as installed on the owner's computer, read only).

- [ ] `AppName` becomes `Qapow Solar System 3D`; the old shortcuts named `Solar System 3D.lnk` are deleted as in EarthWatch3D's script. A desktop shortcut of 1.8.1 is replaced by the new one also if the box is not ticked (`FileExists` in a `Check`).
- [ ] `PrepareToInstall` extracts the program to `{tmp}`, shows "Checking whether this computer can draw the new version. A window opens for a few seconds.", and runs `--check`. 0: go on. 1: return the report's reason, that nothing was changed, and that 1.8.1 goes on working or can be found on GitHub. 2 or no start: ask "The check gave no answer. Install anyway?" with No as the default, so that a silent installation stops too. `/NOCHECK` leaves the check out, for administrators.
- [ ] `Test-Installer.ps1`: install 1.8.1, put a file of our own into the folder, update, and expect: exactly the published files, the uninstaller's and our own file; one Start menu entry with the new name; the two pictures of today; the About picture; uninstall leaves only our own file. A second round with a damaged `webgpu_dawn.dll` in a test build: the installer stops, and every file of 1.8.1 has the same SHA-256 as before.
- [ ] The test runs only on GitHub, so here only the script's compiling is checked, if Inno Setup is on the computer; if not, say so in the results. Commit.

### Task 7: The Mac's application

**Files:** Modify `tools/pack-mac.py`. Create `tools/make-icns.py`, `src/SolarSystem3D.Desktop/Assets/SolarSystem3D.icns`, `packaging/mac/entitlements.plist` (only `com.apple.security.cs.allow-jit`), `packaging/mac/sign.sh`. Test: `tools/test_pack_mac.py`.

- [ ] `Info.plist` gets `CFBundleIconFile`, `NSHumanReadableCopyright` and the new name. Version and name are read from `Directory.Build.props`. The archive becomes a `.zip` made on the Mac with `ditto`; `pack-mac.py` still makes the `.tar.gz` for tries from Windows.
- [ ] The icon: the largest picture that we have is 256 × 256, so it will look soft at the Dock's largest sizes. If the drawing it was made from can be found in the repo's history, make it from that. Otherwise tell the owner.
- [ ] `sign.sh`: signs the files in `Contents/MacOS` first and the bundle last, with the hardened runtime and a timestamp, sends it to `notarytool`, waits, staples, and ends with `codesign --verify --strict` and `spctl --assess`. Without a certificate it signs for the computer only ("ad hoc") and says so.
- [ ] Test: the archive has the icon, the notices, the right version, and `x` rights on the program and the libraries. Commit.

### Task 8: `release.yml`

**Files:** Modify `.github/workflows/release.yml`.

- [ ] Windows job: publish `SolarSystem3D.Desktop`; sign `SolarSystem3D.App.exe`, `SolarSystem3D.App.dll`, `.Core`, `.Presentation`, `.Drawing`, `AstroCore`, `AstroCore.Ephemeris` and `webgpu_dawn.dll` (built by us; everything else keeps its publisher's signature); fail if the tag is not the version in `Directory.Build.props`.
- [ ] Mac job on `macos-26`: publish for `osx-arm64`, pack, `sign.sh`, run `--check` and `--snapshot` and keep the pictures. If that computer has no graphics for Metal, the step reports it and does not fail; the results say so.
- [ ] A last job publishes, and needs the others. A repository variable `RELEASE_MAC` (`true` or not set) says whether the Mac's file is attached. Release notes come from `docs/releases/v2.0.0.md`, not from GitHub's list.
- [ ] The two builds must not publish from a pull request, and a pull request must not see any secret. Commit.

### Task 9: The words

**Files:** Modify `README.md`, `docs/dawn.md`, `tools/README.md`. Create `docs/releases/v2.0.0.md`, `LICENSE` (the owner's choice 2).

- [ ] README: Windows and Mac, what a computer needs, how to build on both, no WPF. Release notes in plain words: what is new, what was left out, what is known to be wrong (the open issues), what a computer needs, and where 1.8.1 is.
- [ ] Every number in both is counted from the app, not copied. Commit.

### Task 10: Small issues of choice 3

- [ ] SS-016: a test that the orbit lines of Hyperion and Titan have no step larger than their usual one at the two Saturn flybys; then draw each from one source only.
- [ ] SS-062: a test that the Moon's line closes within 0.1% of its distance on 12 dates of one year; then mend it.
- [ ] SS-015 and SS-048 are about WPF's drawing: check that neither is seen in the new app, then close them with that note. Commit.

### Task 11: The gate of part A

- [ ] The list of every control of 1.8.1 (stages 4 and 5) is ticked once more against the packed app.
- [ ] Three hours in the real window, placed beyond the edge of the screen: random missions, comets with names, dates, screens, in three processes one after the other. No crash, and at most 200 MB more memory at the end than after the first ten minutes of each. SS-058 stays open with this result noted.
- [ ] Speed, alone on a quiet computer: not below stage 5's numbers.
- [ ] All tests green. A fresh reviewer reads the whole branch since `main`, with the Review Focus above. One round of fixes.
- [ ] Copies for Windows and the Mac, the results written down. **The owner tries it on both.** While they do, only collect issues.

---

## Part B: the release (each step on the owner's word)

### Task 12: The trial on GitHub

- [ ] Push `graphics-rebuild` and open a pull request into `main`. It builds the unsigned installer and the Mac application and runs the installer's test. This is the first time that a computer without a graphics card runs the new app: if it can't, the installer's test uses `/NOCHECK` for one round and still tests the refusal, and the pictures are left out there. Write down which.
- [ ] Mend, until green.

### Task 13: Merge and release

- [ ] Merge into `main`. All tests once more on `main`.
- [ ] A manual run of `release.yml`: the signed installer. The owner updates their own 1.8.1 with it, and tries the About window and one mission.
- [ ] Tag `v2.0.0`. Check the release page, the checksums and the download links of qapow.com.
- [ ] New pictures and words for qapow.com: a list of what must change for the website's own project.

### Task 14: Clean up

- [ ] Ask, and then do: the old local branches and worktrees, the branch `build-dawn` on GitHub, and a safe place for the archive of Dawn's source (155 MB; GitHub deletes its copy on 2027-03-26).
- [ ] The issue sheet, the ledger and the notes are up to date.

## After 2.0, not here

The outer moons (SS-009, SS-010, SS-061), maps for Charon and the mid-sized moons, eclipse shadows, real stars, a better path for Halley's Comet, more missions.
