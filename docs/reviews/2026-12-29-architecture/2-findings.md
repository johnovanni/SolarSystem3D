# Architecture review of version 2.0.0: the findings

This is the evidence behind [the summary](1-summary.md). Read that one first. What it all means for new features is in [the options](3-options.md).

The review read the code of version 2.0.0 (commit de3ea5b) on December 29, 2026, and changed none of it. Each finding says what it costs to leave it as it is.

**Size of a change:** *small* touches a few files and one group of tests. *Medium* needs a written plan and a try on both computers. *Large* is a project in several stages.

## 1. What is there

```
   SolarSystem3D.Desktop       the window, the mouse and keys, the panels, and what is in the picture
      |          |        \
      |          |         SolarSystem3D.Drawing        paints on the graphics card, through our bridge to Dawn
      |          |                 |
      |   SolarSystem3D.Presentation   what the panels say; the clock; the camera of the missions
      |          |                 |
      +----------+-----------------+
                 |
          SolarSystem3D.Core      the bodies, the 53 missions, the maps' facts, rings, shapes, the Sun
                 |
             AstroCore            time, directions in space, JPL's positions of the planets (shared library)
```

| Part | Files | Lines | What it knows |
|---|---|---|---|
| Core | 76 | 11,396 | No window, no graphics card |
| Desktop | 51 | 4,910 | Avalonia, the library that makes the window |
| Drawing | 36 | 4,042 | No window |
| Presentation | 14 | 3,063 | No window, no graphics card |
| **The app** | **177** | **23,411** | |
| Tests | 162 | 36,108 | 3,848 tests |

Every arrow points down, and no part knows one above it. That is the most important thing to get right, and it is right.

## 2. What is good and should stay as it is

- **The place of everything follows from the date alone.** Nothing is carried from one moment to the next, so any date can be shown at once, forward or backward.
- **A spacecraft's path never changes once it is loaded** (`PathTrack`), its file is protected by a checksum, and each piece says how it was made: tracked, worked out or predicted.
- **The tests compare the paths with separate reference data**, and many go through all 53 missions.
- **The bridge to Dawn.** Each command, structure and number is compared with Dawn's own description by a test.
- **A lost graphics card** is replaced by a new one, and everything is drawn again.
- **Distances from 10 cm to the edge of the Solar System** in one picture, without trembling or flicker.
- **Moving things and drawing things are separate steps.**
- **The test runner's own rules**: a new test always runs, and a part without tests counts as a failure.
- **The installer test**, which also tries a deliberately damaged copy.
- **Comments that say why**, not only what.

Loading all 53 missions (88 craft, 438 events) takes about 0.2 seconds and 30 MB of memory here, so there is room for many more.

## 3. Faults that the review found

### 3.1 Comets: the date of the closest approach to the Sun is wrong or too exact

*Where:* `src/SolarSystem3D.Core/Bodies/BodyTypes.cs:145`, the line "Perihelion date" in the panel.

- **Halley's Comet is almost a day early.** The panel says 1986-02-08 11:16 UTC. NASA's archive has February 9.459, about 11:00 ([orbit no. 61 of the International Halley Watch](https://pds.nasa.gov/data/ihw-c-spec-3-didr-halley-v1.0/hal_0022/ephem/ephem.txt); [a table from JPL Horizons](https://pdssbn.astro.umd.edu/holdings/iue-c-lwp-3-edr-iuecdb-v1.0/document/ephem/1682_q1_1986.asc) agrees). JPL's catalog, which the app uses, describes the orbit as it was in 1968, and the pull of the planets has shifted it since. At that time the comet is drawn about 4.7 million km (0.03 AU) from its true place. The missions that fly to Halley are not affected: they use JPL's own path of the comet.
- **All 4,088 comets:** the built-in catalog keeps this date to 0.01 day, which is 14 minutes, but the panel gives it to the minute.
- **All comets:** the time is labeled UTC, but it is on the astronomers' clock (TT), which is 69 seconds ahead today.

*Cost of leaving it:* the app says something exact that is not true. *Change:* give the day only, and give Halley the elements of 1986. Small.

### 3.2 A failed or empty answer from JPL

*Where:* `CatalogDownloader.cs:30-55`, `CatalogStore.cs:53`.

If JPL answers with an empty list, the app saves it as the new catalog. All asteroids or comets are then gone until one goes back to the built-in catalog. If reading the new catalog fails, the panel goes on saying "Loading…". This was found by reading; it was not tried.

*Cost:* rare, but puzzling when it happens. *Change:* refuse an answer that is far too short, keep the old file, and say what went wrong. Small.

### 3.3 The rings throw no shadow on their planet

*Where:* `src/SolarSystem3D.Drawing/Shaders/globe.wgsl` has nothing about rings. `rings.wgsl:160` does draw the planet's shadow on the rings.

Saturn's rings throw a clear dark band on the planet. The app does not show it, and the list of scientific inconsistencies does not mention it. *Change:* do it together with the eclipse shadows, as it is the same kind of work. Medium for both.

### 3.4 Two of our apps give different distances

Found while comparing the apps; it is a matter for EarthWatch3D. That app works out the distances of the Sun and Moon by an approximate method (`SunMoonViewModel.cs:39,45`), and SolarSystem3D has JPL's positions. For the years 2026 to 2030 I compared them every six hours:

| | Largest difference | Average |
|---|---|---|
| Moon | 37 km | 9 km |
| Sun | 7,282 km | 2,358 km |

EarthWatch3D gives the Moon's distance to 1 km. *Change:* a new function in AstroCore, and EarthWatch3D uses it. Small. (Also seen: EMFieldVisualizer can write "1E+03 V/m" where it should say "1 kV/m". GravityCylinders had the same fault and it was mended there.)

## 4. Checks that are missing

### 4.1 GitHub does not test changes

*Where:* `.github/workflows/release.yml:21-26`.

GitHub builds the app only for a release, by hand, or when the packaging changes. The 3,848 tests run on one computer only, and **never on a Mac**. A fault that shows only on the Mac is first seen when a release is made, or by a person.

*Change, in steps:*

1. The tests of Core and Presentation, on Windows and on a Mac, for each change: 2,470 of the 3,848 tests. They took less than 3 minutes here and need no window and no graphics card. Small. A few tests may need a little more tolerance on the Mac.
2. The 781 mission tests without timings, divided over several of GitHub's computers. Small.
3. The drawing tests on Windows. To be tried, as GitHub's computers have no real graphics card.

### 4.2 The upgrade from 1.8.1 will no longer be tested

*Where:* `release.yml:159`.

The installer test installs the *latest* release and upgrades it. For 2.0.0 that was 1.8.1. For the next version it will be 2.0.0, and the rules that clear away the files of version 1 (`old-files.iss`) will never be tried again, while people can still upgrade from 1.8.1. *Change:* test both. Small.

### 4.3 A new part of the app could be released unsigned

*Where:* `release.yml:90-97` and `:106`.

The eight files to be signed are listed by hand, and the check afterward uses a second list by hand. A file that is missing from both is released unsigned without a warning. *Change:* let the check look at every file of ours. Small, and **necessary before any new project is added** to the app.

### 4.4 GitHub's building blocks are a few versions behind

`checkout`, `setup-dotnet`, `upload-artifact` and `download-artifact` are at version 4; the newest are 7, 6, 7 and 8. It still works. *Change:* take the new ones and make a trial run. Small.

## 5. Time: the 22 minutes of the tests

Eight of the tests take nearly half of all the computing time of the mission, window and drawing tests. One of them, "each mission played to its end", takes 16 minutes by itself, and the runner cannot divide it. As long as it is one piece, nothing else can make the whole run shorter.

*Changes, in this order:*

1. Divide that one by missions.
2. Try the tests with the faster build that users get ("Release" instead of "Debug").
3. Add a quick run without the eight for daily work. The full run stays for every merge and release.

Small to medium. How much it saves has not been measured. The speed test of the scene, which sometimes comes close to its limit, measures the slower build against a fixed number of milliseconds; in the faster build it would say more.

## 6. Structure: what gets in the way later

None of these is a fault today. Each one matters when a certain feature comes, so I would do each one then, and not before.

### 6.1 The missions are one long file of program text

*Where:* `MissionCatalog.cs`, 1,681 lines.

It is a list of data: the 53 entries contain no logic. But it is less of a burden than it looks. For Mariner 4 the change was 1,157 lines, and only 28 of them were in this file. The work is in the path, its sources and its tests.

- For **more missions by us**, one file for each group (the Moon, Mars, outer planets …) is enough. Small.
- For **missions made by users**, data files are needed, since users cannot change the program. Medium.

### 6.2 Rules hidden in the data

| Rule | Where |
|---|---|
| An event at exactly 12:00 means "the time is not known" | `MissionMessages.cs:53` |
| A landing event must have exactly the time of the landing place, or there is an error | `LandingView.cs:102` |
| An id with seven figures is a comet, one with eight is an asteroid | `MissionSmallBodies.cs:19` |
| Which sentence says how good a path is depends on comparing the text of its source | `MissionFacts.cs:392-396, 415, 420` |

*Cost:* each is a trap for whoever adds the next mission. Tests catch some of them. *Change:* say each of these openly in the data. Small; do it with the next group of missions.

### 6.3 All paths come from one fixed store

*Where:* `PathData.Default`, used directly in nine files, among them `Mission`, `MissionSession`, `MissionPace` and `MissionMessages`.

A path that a user has just planned is in no store, so it cannot be flown. *Change:* a craft brings its path with it. Medium; the first step of missions made by users.

### 6.4 Craft in orbit around the Earth are a new kind of mission

*Where:* `PathTrack.cs:34`, `PathExtent.cs:185`.

A whole path is shown as seen from Earth only if the craft also goes to the Moon. Sputnik's would be shown as seen from the Sun, as one thin line along Earth's own orbit. Also, a path as exact as MESSENGER's needs about 1 MB for 1,000 orbits; Hubble has made about 200,000. *Change:* a trial with Sputnik. Medium. For space telescopes one has to choose first: worked-out orbits, or chosen weeks only.

### 6.5 `MissionsViewModel` does seven things

*Where:* 880 lines; it was changed in 42 of the 361 commits.

It has the list, the start and end of a mission, the messages, the automatic speed, the choice of craft, the buttons and ten kinds of notes. *Change:* take out the notes and the automatic speed (both small and safe), and later the messages (medium). Worth doing before the next large group of missions, since each one touches this file.

### 6.6 Two camera drivers

*Where:* `SceneController.cs:35-38` and `MissionCamera.cs:44-46, 463, 653, 726, 763`.

One drives the camera when you explore, the other during a mission. The second finds out that you took over by noticing that the camera is not exactly where it left it. It works, and it is well tested. **With a headset it would not work**, as a head moves in every picture. *Change:* one owner of the camera, who knows who is driving. Medium to large, with a real risk of new faults, so only for a headset or a game.

### 6.7 The drawing engine cannot be used by another app yet

You asked that it stay free of what only SolarSystem3D needs. It nearly is. It knows no window and no mission. What is missing:

| | Where | Size |
|---|---|---|
| It needs all of Core (27 MB with the missions) for one color type, one orbit type and the description of the rings | `DotPainter.cs:14`, `RingPainter.cs:15`, `Rgb` in eight files | Medium |
| Another app cannot add its own kind of thing (a ship, an explosion): the tools for it are closed to others, and the six painters are listed by hand | `Layers.cs:25`, `Frame.cs:50,76`, `Making.cs:8` | Small, then medium |
| A picture has exactly one camera, and that one goes round a body | `Frame.cs:32` | Medium |
| Each object with a measured shape gets its own shadow picture of 16 MB, also when it needs none. A hundred ships would need 1.6 GB | `ShapePainter.cs:57,135` | Small now, medium for ships |
| Names and markers are painted by the window, not by the engine | `NameLayer.cs` | Medium |

### 6.8 About 1,650 lines that need no window are in the window's part

`SceneContent`, `SceneController`, `Picker`, `Sight` and others decide what is in the picture. They use Avalonia only for a point or a size. A headset version or a second app would need them. *Change:* a part of its own, between Presentation and Desktop. Medium; when there is a second app.

## 7. Tidying

Small things, best done together in one go:

- **Three ways to turn the astronomers' time into UTC** (`LandingSite.cs:107`, `SceneContent.cs:391`, `MissionMessages.cs:107,117`), and one place where it was forgotten (3.1). There should be one, in AstroCore. It would be an addition; nothing that exists there changes.
- **Earth's air is prepared while the picture is already being painted** (`GlobePainter.cs:110`). It works only because globes are painted first. Stars painted before them would cause an error whenever Earth's air shows.
- **If the graphics card fails while it is being opened**, what was made until then is not given back (`Layers.cs:141`). Rare and small.
- **The kilometers in an AU** are written in twelve places of the app besides the shared one. All are the same number.
- **Program parts that nothing uses any more**, left from the time when two apps shared the code: `ZoomWholePath`, `Redraw`, `CardName`, `ClearFrom`, one switch that is always on, and a few others.
- **Old names:** Presentation still calls itself `SolarSystem3D.App`, about a dozen comments speak of "the app for Windows", and some 20 test files use imitation names of the old drawing library. Only a matter of looks.
- **The comparison of every view with 1.8.1** was the safety net of the rebuild. It has 14 exceptions by now, and each improvement adds more. It should compare with 2.0 from now on.

**Do not change:** the program's name `SolarSystem3D.App.exe` and the old names in the installer. Upgrades depend on them.

## 8. The shared libraries

| App | AstroCore | GlobeCore |
|---|---|---|
| SolarSystem3D 2.0.0 | current | not used |
| EarthWatch3D 1.2.0 | 5 changes behind | current |
| EarthRelief3D 1.0.2 | 5 changes behind | 2 changes behind |
| GlobeCore itself | 8 changes behind | – |

- One of those five changes mended the time conversion for years before 2005. The two Earth apps show recent dates, so it does no visible harm there. It did change functions that already existed, so I will tell you before either app moves to it.
- **Nothing tests AstroCore and GlobeCore on GitHub.**
- **Nobody notices when an app falls behind.** A small script that lists it before each release would do.
- **Licenses:** AstroCore and GlobeCore may be used by anyone (MIT). SolarSystem3D has no license, as you decided. Program text moved from SolarSystem3D into one of the shared libraries would get that library's license. Your decision stands; it only has to be thought of before something is moved.

## 9. What I did not check

- Nothing was built or changed in the app, and I started neither the app nor its tests. The numbers of the tests are from the full run of the same evening, in which all passed.
- I measured two things with small programs outside the project: the loading of the paths, and the Sun and Moon distances. The other sizes and savings are estimates, and are called so.
- Four parts were read by helpers of mine. I checked the main claims in the code myself, but not every line number.
- Read only in part: the texts and layout of the panels, the Python tools that make the paths, most of the tests, the installer's own program, and the inside of the other apps.
- No scientific number was compared with its source again, except the comets and the Sun and Moon in section 3.
- What is said about headsets comes from reasoning, not from a trial.
- Nothing was tried on the Mac.
