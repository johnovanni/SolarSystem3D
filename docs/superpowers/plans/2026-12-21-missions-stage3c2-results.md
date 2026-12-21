# Missions stage 3C2 results: Mercury and Venus

**Date:** 2026-12-21. **Branch:** `missions-mercury-venus`, merged into `main` and pushed to GitHub on 2026-12-21, after you tried it ("It works, push it"). Released as **v1.4.0** the same day (signed installer).

The Missions tab now has twenty-six missions. The five new ones are under "Mercury and Venus".

## What's new

- **Mariner 2** (1962). The first craft to reach another planet.
- **Magellan** (1989). Mapped Venus by radar through its clouds. Turn on **Feature names** to see its map. It braked in the air of Venus to shrink its orbit, and at the end it was sent down into that air.
- **MESSENGER** (2004). Past Earth, Venus twice and Mercury three times, then four years around Mercury. It fell onto Mercury in 2015.
- **Akatsuki** (Japan, 2010). Its engine failed at Venus in 2010, so it flew past. Five years later its small thrusters put it into orbit.
- **BepiColombo** (Europe and Japan, 2018). Past Earth, Venus twice and Mercury six times, into orbit in November 2026. Its two orbiters parted on December 9: Europe's **MPO** and Japan's **Mio**. Two buttons choose which one you follow.
- **A time lapse at planets.** Magellan went round Venus every 3¼ hours. Where an orbit would take under 4 seconds on screen, the marker rests on its orbit and a note says so, instead of flickering. The planet itself is not held.
- **Thousands of orbits** in the view of the whole path: when there are too many to draw, every n-th one is drawn, and the note says which ("Every 20th of 4,106 orbits is drawn").
- Everything is on the screen. Nothing uses sound.

## Try it

1. **Magellan:** go to **The radar map begins** and switch on **Feature names**. Venus shows Magellan's radar map.
2. **Magellan:** choose **1 hour / s** by hand. The marker rests and the note says why. Choose **10 minutes / s** and it goes round again.
3. **Magellan:** go to **Aerobraking**, then **Whole path**. Step across the holes with **+1d** and **+1h**: the panel says "In orbit around Venus (orbit not drawn)", and the view stays at Venus.
4. **MESSENGER:** go to **The end** and watch it come down on Mercury.
5. **MESSENGER:** in 2013 press **Whole path**. The note says how many of its 4,106 orbits are drawn.
6. **Akatsuki:** go to **The first try**, then **Into orbit**, five years later.
7. **BepiColombo:** press **Now**. Both craft are dashed. Press **MPO** and **Mio** at the top.
8. Try **Cassini–Huygens**, **Juno** and **Dawn**: they should work as before.

## What is solid, and what is dashed

| Mission | Solid | Dashed |
|---|---|---|
| Mariner 2 | The eight days of its flyby, the only tracking that is left | The rest, worked back and on from it |
| Magellan | Around Venus where the tapes could be read: the first cycle of mapping, the aerobraking and the last weeks | The cruise (no tracked path exists), and its last day. In the holes it is "in orbit", and not drawn |
| MESSENGER | Launch to the last tracking, 2015-04-30 19:24 UTC | The last two minutes, to the impact |
| Akatsuki | Launch to April 26, 2024, when contact was lost | The night it went into orbit (see below), and JAXA's forecast to July 30, 2025 |
| MPO | Launch to December 14, 2026 | ESA's forecast to April 10, 2027 |
| Mio | Nothing | ESA's forecast to December 9, 2027 |

## Where the app moved a path, or a source fell short

1. **Magellan's cruise** is worked out: an ellipse round the Sun from Earth to Venus, 1.5 times round, as NASA published. It stops 20,000 km from Venus, 75 minutes before the arrival.
2. **Magellan's holes.** The navigation team's files are a string of orbits, each carried on as a forecast until the next. Some forecasts drifted, by up to 12,765 km. Where one ends more than 50 km from the next, it is kept only until its drift, taken to grow evenly, reaches 50 km. The rest is a hole: 10 minutes, 13 hours and **5 days** in the aerobraking, and 1 to 5 hours in the last two days. That is longer than the "about one orbit" I first told you. The even growth is an assumption, and the credits say so.
3. **Mio.** ESA's newest forecast of Mio was made in May 2026, before the arrival was planned again. It has Mio on the right orbit, the one MPO was on when they parted, but 93 minutes off along it, 5,400 km from MPO. So the app reads it 93 minutes later. That puts Mio where it left MPO, within 14 km, and that is eased over an hour. **You decided on 2026-12-21: keep Mio shown** this way until ESA publishes a new forecast.
4. **Akatsuki's insertion night.** Three of the team's solutions meet within three hours, up to 118 km apart, one of them 615 km above Venus. The path is bent to join them, so those hours are dashed.
5. **Akatsuki's end.** JPL Horizons' file runs to August 24, 2025, but from July 30 it puts the craft 456 million km from Venus. The path ends before that.
6. **Joins** between solutions move Magellan by at most 45 km, Akatsuki 118 km and BepiColombo 58 km, faded over hours to days.

## Choices to check

Tell me if you want any of these another way.

1. **The speed limit. You decided on 2026-12-21: keep 2.0.** The plan said every mission's cruise costs at most 1.5 times Voyager 2's per picture. MESSENGER's and BepiColombo's lines loop round the Sun many times close in, and measure 1.1 to 1.7 times, about 5 to 6 ms a picture. That is still some 170 pictures a second here, and 95 in 100 pictures stay under the 13 ms limit, but only just: 12.4 to 12.5 ms, and one run of BepiColombo took 13.1. I let their cruises run at up to 2.0 times. A slower PC would feel it first. The other choice is to make the line near the craft cheaper first, which is more work.
2. **Akatsuki's first view** of Earth is a crescent: its path starts three hours after liftoff, over Earth's night side. Every other mission starts with Earth about half lit.
3. **Seen from the Sun, Akatsuki's orbits at Venus are drawn smooth along Venus's path**, not as loops. They reach 370,000 km out, a few pixels from afar. In the last days before it reaches Venus in 2015 the loops would be bigger than that.
4. **Magellan's arrival** is in a hole: the clock does not slow for it, and the message says its first days of orbits are not drawn.

## Measured

| | Result | Limit |
|---|---|---|
| Tests | all pass: 1,286 core and 480 app | |
| The flybys against published heights | within 0.6% (Mariner 2 within 0.4%) | 1% |
| MESSENGER's impact | 54.44° N, 149.98° W; NASA has 54.4° N, 149.9° W | |
| Paths against their sources, near the planets | within 1 km where no join moves them | 1 km |
| Mission data added | 7.8 MB | 8 MB |

**Speed.** All 26 missions were played from launch to end, one at a time, with every frame timed (the app's own work, in the release build):

- The usual frame takes 1.8 to 5.8 ms. All are within 1.5 times Voyager 2's cost except BepiColombo's cruise, at 1.57, which is under the 2.0 I allowed it (choice 1 above).
- **Akatsuki's cruise** measured 5.8 ms a frame in two runs, but 1.66 times Voyager 2 in the first and 1.32 in the second: Voyager 2 is timed in the same run, and its own cost moves. The first run failed the 1.5 limit.
- 95 of 100 frames take under 12.1 ms. The limit was 13.
- Single frames now and then take longer, up to 84 ms (Cassini, as before).
- Nothing stops the window for over a tenth of a second after a mission's first second.

## Sources that disagree

Nine new entries are in `docs/research/scientific-inconsistencies.md` (80 to 88). Some you may like:

- **When Mariner 2 passed Venus:** 19:59:28 UT by NASA in 1962, 19:54:37 UTC by the path fitted to its tracking.
- **When MESSENGER went into orbit:** March 18, 2011 by NASA's catalog, March 11 by NASA's mission page.
- **When Akatsuki's orbit was shortened:** the pages say March 26, 2016; its own path shows it in December 2015.
- **Where Horizons has Akatsuki after July 30, 2025:** 456 million km from Venus.

## Not checked

- **You haven't seen any of the five in the app yet.** My pictures are in `C:\repos\SolarSystem3D\private\snapshots\inner\`.
- **The fixes after the final review** were tested, but not reviewed a second time.
- **Magellan's last weeks** come from the 1996 file; JPL's 2006 rework of them (522 MB) was not downloaded.
- **Akatsuki's path** against NAIF's archive: it only reaches 2020, so it was not compared.
- **Mio's place along its orbit** after the separation is a reasoned shift of ESA's forecast, not ESA's own.
- **Mariner 2's real change of speed** at its course correction: Horizons' 467.5 m/s is a fitted stand-in, and the real figure was not found.
- **BepiColombo's events after June 2026** are from Wikipedia and Horizons' notes, which quote ESA.
- **A real mouse and keyboard on a real screen,** and speed in the real window.
- **The installer.** There is no new version yet.

## Pictures and records

- Pictures: `C:\repos\SolarSystem3D\private\snapshots\inner\` (folders `messenger`, `magellan`, `akatsuki` and `bepicolombo`; the app drew them itself).
- Every decision made while building: `C:\repos\SolarSystem3D\private\build-records\2026-12-20-missions-stage3c2-mercury-venus\progress.md`.
