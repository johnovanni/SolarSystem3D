# Architecture review of version 2.0.0: summary and decisions

December 29, 2026. For the owner. Nothing in the app was changed.

## The answer in short

**The design is sound. It needs no rebuild.** The parts are cleanly separated, the science sits apart from the drawing and the window, and the paths of the missions are well protected and well tested. There is room for many more missions.

The review found three things to do something about:

1. **Three faults and one gap** in what the app shows or does. The most important one for you: **Halley's Comet is given the wrong day.**
2. **Checks that are missing around the app.** GitHub tests nothing when the app changes, and the tests have never run on a Mac.
3. **Places that will get in the way of certain plans**, such as a headset or missions that users make. They cost nothing today. I advise changing each one when its plan starts, not before.

## The faults and the gap

| | What | Size |
|---|---|---|
| 1 | The panel says that Halley's Comet was nearest to the Sun on **February 8, 1986, at 11:16**. NASA's archive says **February 9, at about 11:00**. The catalog describes its orbit of 1968, and the planets have shifted it since. The missions to Halley are not affected. | Small |
| 2 | For all comets that time is given to the minute, though the catalog is only good to about a quarter of an hour. | Small |
| 3 | If JPL answers a download with an empty list, the app saves it and all asteroids or comets are gone, until one goes back to the built-in catalog. (Found by reading, not tried.) | Small |
| 4 | The rings' shadow on Saturn is not drawn. The planet's shadow on the rings is. | Medium, with the eclipse shadows |

## What I recommend

1. **First a round of repairs and checks**, all small: faults 1 to 3; tests on GitHub for Windows and the Mac; a quick test run for daily work (the full one takes 22 minutes); three gaps in the release checks; tidying.
2. **Then what you have already chosen**: orbit lines for the visited asteroids, maps for Charon and other moons, shadows, stars.
3. **Then new missions**, and a trial with Sputnik.
4. **Then one large project** of your choice.

The full table is at the end of [the options](3-options.md).

## Decisions for you

| | Question | My pick | Why |
|---|---|---|---|
| **A** | Start with the round of repairs and checks? | **Yes** | It is all small, it mends a wrong date, and it makes everything after it safer |
| **B** | Should GitHub test each change, on Windows and on a Mac? | **Yes** | A fault on the Mac now shows only at a release or to you. The results would be public, as the project is |
| **C** | Missions as data files instead of one long program file? | **Not yet.** One file for each group is enough for now | The long file is not what makes a mission much work: for Mariner 4 it was 28 of 1,157 lines. Data files are needed when *users* make missions |
| **D** | A SpaceNavigationCore? | **Not yet.** Grow AstroCore, with additions only | Nobody but SolarSystem3D would use it now |
| **E** | The drawing engine as a library for your other apps? | **When the second app starts** | That app will show what is needed; today we would be guessing |
| **F** | Which large project comes first, later on: missions that users make, the headset, a game, or EarthWatch3D for the Mac? | **Missions that users make** | It builds on what is there, and we have most of the calculations already. The headset needs a trial first, and a headset |

**Answers so far** (December 30, 2026): A: yes. It is built on the branch `repairs-after-2.0`, with a first version of B, the tests on GitHub, which run only after a push. D: the owner agrees that the space flight code belongs in AstroCore; nothing has been moved yet.

A, B and C matter now. D and E are a "not yet" that needs no work. F can wait until the smaller things are done.

## The other documents

- [2-findings.md](2-findings.md): everything found, with the place in the program, what it costs to leave it, what is good and should stay, and **what I did not check** (section 9).
- [4-class-diagrams.html](4-class-diagrams.html): the class diagrams, and what it would take to replace Dawn or the window library.
- [3-options.md](3-options.md): each of your plans, what is ready and what is missing, and the options with their pros and cons.
