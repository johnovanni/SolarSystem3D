# Missions stage 3D part 1 results: the first missions to the Moon

**Date:** 2026-12-21. **Branch:** `missions-moon`, tried by you ("It works, push it") and merged into `main` on GitHub on 2026-12-22; released as v1.5.0 the same day. Part 1 of the plan for the Moon
(`2026-12-21-missions-stage3d-moon.md`), built after you said "Build part 1".

The Missions tab now has thirty missions. The four new ones are under **"The Moon"**, the first group in the list. All four have real tracked paths. They are seen
from Earth, with the Moon in its place, and close up at the Moon.

**Two things wait for you:** try part 1, and decide the limits for Apollo and Chang'e (below, and in `2026-12-21-moon-method-results.md`). Parts 2 and 3 are not
started.

## What's new

- **GRAIL** (NASA, 2011–12). The twins **Ebb** and **Flow** went to the Moon the long way, past a point 1.5 million km out, and spent a year mapping its gravity, one behind
  the other, about 50 km up and later lower. On 2012-12-17 both were flown into a mountain near the north pole. Two buttons choose which one you follow.
- **Artemis I** (NASA, 2022). Orion, with no crew: past the Moon about 130 km up, out to about 432,000 km from Earth's surface, past the Moon again and home.
- **Chandrayaan-3** (India, 2023). Five burns raise its orbit around Earth, then it goes to the Moon. The lander **Vikram** touched down near the south pole on
  2023-08-23 at 12:33:16 UTC, at Shiv Shakti Point. The **propulsion module** stayed in orbit and in November left the Moon for an orbit around Earth.
  The **Module** button follows it.
- **Artemis II** (NASA, April 2026). Four people around the far side of the Moon, 8,280 km above it and about 413,000 km from Earth, and home. Its crew is named in the message
  at the launch.
- **The Moon is shown** during a Moon mission, also with **Moons** switched off. Leaving the mission puts the switch back.
- **Seen from Earth.** The view of the whole path of a Moon mission is centered on Earth, not the Sun. Chandrayaan-3's weeks of orbits around Earth are drawn as orbits.
- **Vikram's landing** is seen from the side, as the Mars landings are, and its line ends at its marker on the ground.
- **GRAIL's 4,277 orbits:** in the whole path every 20th is drawn, and the note says so.
- Everything is on the screen. Nothing uses sound.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Artemis I:** press **Start**, then go to **Past the Moon**. Then press **Whole path**: Earth in the middle, the Moon's orbit and Orion's loop beyond it.
2. **Chandrayaan-3:** go to **The way down** and watch Vikram land. Then press **Whole path**: its orbits around Earth, the way to the Moon, and Vikram's place.
3. **Chandrayaan-3:** after the landing, press **Module** and follow it. Go to **Leaves the Moon**.
4. **GRAIL:** press **Start**. It should start at once (see "Fixed after the play-through" below). Go to **Both in orbit**, then press **Whole path**. Press **Flow**.
5. **GRAIL:** go to **The end** and watch both craft come down on the mountain.
6. **Artemis II:** go to **Around the far side**.
7. Switch **Moons** off first, then start a Moon mission: the Moon is shown. **Leave** the mission: Moons is off again.
8. Try **MESSENGER**, **Cassini–Huygens** and **Curiosity**: they should work as before.

## What is solid, and what is dashed

| Mission | Solid | Dashed |
|---|---|---|
| GRAIL | JPL's navigation, launch to impact | The hour before each place where two of JPL's solutions meet more than 1 km apart (up to 25 km) |
| Artemis I | All of it: NASA's path as flown, from two hours after launch to 23 minutes before splashdown | Nothing |
| Chandrayaan-3 | ISRO's and JPL's navigation | The hour before each join (up to 159 km). The module has holes in September and October around the Moon: "in orbit, orbit not drawn" |
| Artemis II | NASA's and JPL's navigation | The hour of a join of 818 km on the way out; April 3 and 4, a forecast made without a burn, as two course corrections were canceled |

## Where the app moved a path, or a source fell short

1. **Vikram's last two minutes** are eased by 0.64 km onto its landing place, so that it stands on the app's Moon where JPL's path stops.
2. **GRAIL's ends** are the exact times of impact in Horizons' notes: Ebb at 22:28:48 UTC, Flow at 22:29:16 UTC.
3. **Joins.** Horizons' paths are chains of the teams' solutions. Where one ends more than 1 km from the next, the hour before is dashed and eased onto the next.
   Over 200 km apart near the Moon, the one before had drifted: it is kept while its drift, taken to grow evenly, is under 200 km, and the rest is a hole. Only the module
   has holes.
4. **The pieces stored from the Moon** are those within 66,000 km of it. Everything else is stored from Earth.

## Fixed after the play-through

**GRAIL took 1.5 seconds to start.** The other 29 missions take 5 to 34 ms. The cause: seen from Earth, GRAIL's line asked on the screen's thread whether its year at
the Moon stays close to the Moon. To answer, it found the farthest point of every one of its 4,277 orbits, on both craft: 0.84 s. A stay at the Moon is always close,
since its paths are stored from the Moon only within 66,000 km, so the answer no longer needs those points. Every Moon craft gives the same answer as before.

That moved the cost, at first: until the second thread had found the orbits, the line seen from Earth was drawn a finer, costlier way, and GRAIL's first 6 seconds took
10 ms a frame instead of 4. 95 in 100 of its launch frames took 13.0 ms, over the 13 ms limit. Now the line knows at once that a stay at the Moon is close, and is cut
the same before and after: 1,102 points either way.

Three new tests pin it: the answer takes under a millisecond instead of 400, every piece stored from the Moon really is within 66,000 km of it, and GRAIL's line from
Earth is the same before its orbits are found as after. **GRAIL now starts in 53 to 75 ms.**

## For you to decide: the limits for Apollo and Chang'e

No tracked path of Apollo or Chang'e was published. The app would work them out with a new tool that follows a craft under the pull of Earth, the Moon (with GRAIL's map
of its gravity) and the Sun. The measurement and my proposal are in **`docs/superpowers/plans/2026-12-21-moon-method-results.md`**. In short:

- **Apollo:** each piece passes through every place in the report's table, with a start speed at most 30 m/s from the printed one. It is drawn dashed. The panel would
  say it may be off by up to about 200 km around the Moon and 800 km on the way.
- **Chang'e:** fitted to the published times and orbit sizes, drawn dashed. Tens of km near the Moon, hundreds on the way.
- **Apollo 15's two tracked days** stay solid.

Two results in that page are not explained yet: GRAIL at 23 km drifts 52 km in a day, and Apollo 15's tracked file 39 km in a day.

## Choices to check

Tell me if you want any of these another way.

1. **The module's name** on its button and in the timeline is **Module**. "Propulsion module" was cut off in its button. Sentences say "the propulsion module".
2. **GRAIL's "Into orbit"** is Flow's arrival, but it belongs to Ebb, the craft followed. Made as Flow's own event, the view swung half a turn to Flow by itself. The
   **Flow** button still follows Flow.
3. **"Descending"** is shown from 20 km over the Moon. Vikram's landing view starts at 31.5 km.
4. **The Moons switch:** if you change it during a Moon mission, leaving the mission puts it back to what it was before.

## Measured

| | Result | Limit |
|---|---|---|
| Tests | all pass: 1,341 core and 491 app | |
| Vikram's landing place against JPL's path | the same to the meter, after the 0.64 km ease | 1 km |
| GRAIL's impacts against Horizons' notes | within 1 km | 1 km |
| Artemis I's two passes of the Moon | 81 and 80.6 miles up; NASA gives 81 | 1% |
| GRAIL's first orbit | 11.43 hours | |
| Mission data added | 2.24 MB compressed; all data 21.4 MB | 30 MB |

**Speed.** All 30 missions were played from launch to end in the release build, one at a time, with every frame timed, and nothing else running. The 9 timed tests passed.

- The four Moon missions take 1.4 to 5.5 ms for the usual frame, at most 0.66 times Voyager 2's cost. 95 of 100 frames take under 7.8 ms.
- GRAIL's whole path with both craft's year of orbits: 39 ms for the first picture, then at most 4 ms a frame. Before the final review's fix it took 3.6 s.
- The 26 older missions are as before.
- After the start fix, the four Moon missions and MESSENGER were played again, and the timed tests run again (9 pass). **Artemis I failed once:** 95 in 100 frames from
  the launch to the Moon took 13.5 ms, over the 13 ms limit, though only 0.62 times Voyager 2's cost, timed in the same run. My change does not reach Artemis I's path,
  and Voyager 2 itself cost 5.8 ms a frame in that run, against 4.2 ms in the first. The computer had been running tests for half an hour, and Intel's thermal
  manager slows the processor when it is hot. Run again alone a little later, both passed: Artemis I at 6.8 ms on its way to the Moon, GRAIL at 11.1 ms in its launch and 6.9 ms on its way. The limit is close for the
  first minute of a Moon mission on a warm computer.

## Sources that disagree

Four new entries are in `docs/research/scientific-inconsistencies.md` (89 to 92):

- **When Vikram touched down:** 12:32 UTC by Horizons' notes, 12:33:16 by Horizons' own path.
- **Which way is north at the Moon** in the Apollo reports: Earth's, not the Moon's. Read the other way, a path misses by 25,207 km instead of 538.
- **Artemis I's 268,563 miles** from Earth are from its surface, not its center.
- **GRAIL's first orbits:** "eight-hour" by NASA's catalog, 11.43 hours by JPL's path.

## Not checked

- **You haven't seen any of the four in the app yet.** My pictures are in `C:\repos\SolarSystem3D\private\snapshots\moon\`.
- **The fixes after the final review**, and the start fix above, were tested but not reviewed a second time. After the start fix only the four Moon missions and
  MESSENGER were played through again, not all thirty.
- **Seven small points from the review** were left: listed in the build record. Two of them: Artemis I's times in and out of its far orbit, and GRAIL's start of mapping,
  were not found on a NASA page, so they are not events.
- **India's own time of the landing** (18:04 in India) was not read on an ISRO page.
- **The Apollo tables** used for the measurement were read from scans by a research helper. Part 2 checks every row against the page image.
- **Frames without the marker:** in GRAIL's last 45 minutes, 120 frames have no marker, as in most missions where the craft passes behind its planet. I did not look
  at those frames.
- **A real mouse and keyboard on a real screen,** and speed in the real window.
- **The installer.** There is no new version yet.

## Pictures and records

- Pictures: `C:\repos\SolarSystem3D\private\snapshots\moon\` (Artemis I past the Moon and its whole path; Vikram's landing and Chandrayaan-3's orbits of Earth; the module's
  whole path; GRAIL riding along and its whole path; Artemis II's whole path; the app drew them itself).
- Every decision made while building: `C:\repos\SolarSystem3D\private\build-records\2026-12-21-missions-stage3d-moon\progress.md`.
