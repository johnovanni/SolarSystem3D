# Missions stage 3D part 2 results: Apollo

**Date:** 2026-12-22. **Branch:** `missions-moon`, tried by you ("It works, push it") and merged into `main` on GitHub on 2026-12-22; released as v1.5.0 the same day. Part 2 of the plan for the Moon
(`2026-12-21-missions-stage3d-moon.md`), built after you said "Yes, those limits".

The Missions tab now has thirty-nine missions. Under **"The Moon"** are nine Apollo missions: **Apollo 8, 10, 11, 12, 13, 14, 15, 16 and 17**. Apollo 10 was
added after your "Try the Moon's north" (2026-12-22, below).

The whole reports stay out of git: your "Keep only the pages", 2026-12-22.

Part 3 (Chang'e) is not started.

## What's new

- **Eight Apollo missions.** In each, the command module, the lunar module and its ascent stage are each a craft of their own, with a button each:
  - they ride docked together, and come apart and dock again;
  - the landers come down on the places where LRO has photographed them;
  - the ascent stages lift off from there.
- **Apollo 8:** ten orbits and the Earthrise.
- **Apollo 10:** the rehearsal. Snoopy comes down to 14 km above the Moon and back without landing; its ascent stage is then sent off round the Sun.
- **Apollo 11:** the first landing.
- **Apollo 12:** a landing beside Surveyor 3.
- **Apollo 13:** around the Moon and home, and Aquarius let go an hour before the entry.
- **Apollo 14:** Fra Mauro.
- **Apollo 15:** Hadley Rille, and two days that are *tracked*: drawn solid (below).
- **Apollo 16:** Descartes, nearly six hours late.
- **Apollo 17:** Taurus-Littrow, the last.
- **A docked craft** says so on its button: "Eagle's ascent stage is docked with Columbia until 23:41 UTC."
- **The pages read from the reports** are kept in the project, in `docs/research/apollo-reports/` (4.5 MB), with an index.
- Everything is on the screen. Nothing uses sound.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Apollo 11:**
   1. Press **Start**, then go to **Landing** and watch Eagle come down at Tranquility Base.
   2. Go to **Lift-off**, then **Docking**.
   3. Press **Ascent stage**: its button says it is docked with Columbia, and until when.
2. **Apollo 10:** go to **Lowest pass**, then **Staging**, **Docking** and **Snoopy leaves**; press **Ascent stage** and **Whole path** to see it head away from the Moon.
3. **Apollo 13:** go to **Around the Moon**, then **Aquarius cast off** and **Home**.
4. **Apollo 15:** go to **Tracked**. From there for most of two days Endeavour's line is solid; it is NAIF's tracked path, not worked out. Go to **Landing**.
5. **Apollo 17:**
   1. Go to **Lift-off**, then **Docking**.
   2. Go to **Impact on the Moon**, and press **Whole path**.
6. **Search:** type **rover**. It finds Apollo 15 to 17 (the Lunar Roving Vehicle) as well as Chandrayaan-3.

## What is solid, and what is dashed

- **All Apollo paths are dashed (Calculated),** but for Apollo 15's two tracked days. No tracked path of an Apollo craft was published but those.
- **How a path is worked out:** each is made from the table of places and speeds in its mission report. Between two rows a coast follows gravity (Earth, the Moon as GRAIL measured it, and the Sun), within your limits:
  - **Through both rows' places**, with the start speed changed by at most 30 m/s, and the arrival at most 30 m/s from the printed speed.
  - **Or as two halves eased together**, at most 200 km apart where they are eased near the Moon, and 800 km on the way.
  - **No coast goes under the Moon.**
- The path passes within 1 km of every row it uses (the worst is 372 m).
- **Apollo 15's tracked days** are NAIF's file (A. Konopliv's fit to the tracking), within 1 km at 31 points tested. The report's own rows are within 2.0 to 5.1 km of it, a good check on all of the method.

## Found while building

These were found while building, and are logged in `docs/research/scientific-inconsistencies.md` (104 to 111):

- **The reports measure heights at the Moon from the landing site's radius, and never print it.** The reports' own orbits fit best at a radius between 1,736.1 km
  (Apollo 12) and 1,740.8 km (Apollo 15). For Apollo 15 NAIF's tracking gives the same, 1,740.8 to 1,742.1 km, though Hadley's real radius is about 1,735.5 km.
- **Two norths.** Up to Apollo 15 the headings at the Moon count from Earth's north. From Apollo 16 they count from the Moon's own north. In Apollo 14's table both kinds sit side by side: the command module's rows use Earth's north, the lunar module's the Moon's. Read the wrong way, rows disagree by hundreds of m/s; read right, by a few.
- **NAIF's Apollo 15 file has no circularization burn.** It coasts on as if the burn never happened. The file is used up to the burn. From there a change of 21.0 m/s, against the report's 20.8 m/s, takes the craft exactly onto the file's next part.
- **Twenty-nine rows** of the eight tables are left out or read differently. Five are left out only because Apollo 15's tracking covers them. The rest are misprinted, each found because a coast went over your limits:
  - each is read as its neighbours show (a 3 for a 2, an E for a W);
  - or the row is left out;
  - the evidence is in each mission's credits page.

## Fixed after the final review

A fresh reviewer read all of part 2 and found two Critical and two Important problems. All four are fixed, each with a test that failed first.

- **The limit on two halves measured the wrong distance.**
  - It took the closest the halves ever came. In orbit two wrong halves cross somewhere, so rows thousands of km apart passed.
  - As a result, **Apollo 11's and Apollo 14's command modules were drawn through the Moon** (60 and 103 km below its surface).
  - Now the limit is measured where the halves are eased together, and the tool stops any coast under the Moon.
  - A test checks every Apollo craft's height, minute by minute, and Apollo 15's tracked days against NAIF's file.
  - The stricter check named seven more misprinted rows (Apollo 11 and 14), and showed that Apollo 14's lunar-module rows use the Moon's north.
- **Found by the app suite:**
  - At **Apollo 13's Home**, with the clock stopped, the view kept rolling for 40 seconds. Looking almost straight along the ecliptic's axis, the guide rolled slowly on purpose; now, once the view has stopped turning, it rolls at the usual pace.
  - Two event names ("The ascent stage strikes the Moon" is now **Impact on the Moon**) and three messages were long enough to wrap the bar at 1,000 pixels; they are shortened.

## Apollo 10, after your answer

You said "Try the Moon's north", and that errata might explain the misprints, and that the sources differ because each was made for its own use. All three helped.

- **No errata sheet** for any Apollo mission report turned up. But the launch rows of the reports were copied from Boeing's **postflight trajectories of the Saturn V**,
  and Boeing's for Apollo 10 (AS-505) settles all three misprinted launch rows: the center engine cutoff at 0:02:15.2, not 0:01:15.2; the outboard cutoff at 28.88 N
  (from Boeing's ranges), not 22.88 N; the restart preparation at about 2:23:38 (Boeing's event is 2:23:49), not at 2:07:09. They are used now, and Boeing's two pages are kept beside the report's.
- **The table at the Moon counts three ways,** as if joined from three solutions made for different parts of the flight (inconsistency 109):
  - headings from **Earth's north** up to the circularization, from the **Moon's north** from the undocking to the final separation, and Earth's again for the burn home;
  - heights from **landing site 2's radius** (1,735.4 km, the same as Apollo 11's) up to the docking, and from the **Moon's mean radius as used then** (1,738.09 km) after it.
  - Read so, every coast is within your limits (the largest 186 km); read one way throughout, some are hundreds of km over.
- **Two independent checks agree with that reading:**
  - Snoopy's lowest point on the path is 12.4 km above the mean radius at 100:43:00; the report's figure gives 12.3 km (40,411 feet) at 100:43:00. No row is at that moment.
  - The ascent stage's burn to depletion, followed on, meets JPL Horizons' reconstruction of its way out within 0.4 km.
- **Horizons' path of the ascent stage** starts six minutes before the burn but already at the speed after it, so its first minutes are not the real path. The app takes
  the report's two burn rows and Horizons only from after the burn (inconsistency 111).
- **SP-4029 gives the undocking at 98:29:20**; the report and its table say 98:11:57, and the row's place fits 98:11:57 (110). The app uses the report's.

## Decided

**The whole reports stay out of git** (your "Keep only the pages", 2026-12-22):
- in git: the pages that were read, now 5.0 MB with Boeing's two;
- not in git: the whole reports and Boeing's document, in `private/apollo-reports/` on this computer only.

## Measured for Apollo 10 (2026-12-22)

- **Tests:** core 1,408 of 1,408 (Apollo 10's 8 among them); app 496 of 496 (38 minutes).
- **Play-through of Apollo 10,** Release: 5.8 minutes on Auto, every phase at most 0.84 times Voyager 2's frame time (limit 1.5).
  - The first run, straight after the 38-minute app suite and a fresh Release build, failed one check: a frame at the launch took 181 ms against the 100 ms stall limit.
  - The same code passed twice right after (138 ms at worst there, inside the first second, which is not checked). I take it for a busy computer, not fixed.
  - Charlie Brown's marker is hidden for 228 frames, behind the Earth or the Moon from the camera; Apollo 11 has 337 the same way.
- **Paths:** Apollo 10's file is 25 KB; every row within 0.44 km of the path.
- **Pictures:** `private/snapshots/apollo/apollo10-lowest-pass.png` and `apollo10-ascent-leaves.png`.

## Measured

- **Tests:**
  - core: 1,400 of 1,400;
  - app: all 496, the 3 that failed after the fix pass fixed and rerun;
  - timed: 9 of 9, in Release.
- **Play-through** of all 38 missions, Release, one process each, nothing else running:
  - **37 passed.** Every Apollo mission passed, in 42 to 78 seconds each.
  - **Akatsuki** failed on the five years of its cruise (1.68 to 1.76 times Voyager 2's frame time against a limit of 1.5; 9 to 12 ms for 95 in 100 frames, under the 13 ms limit). Part 2 doesn't touch its path, and turning off my one change to the camera did not help.
  - It did this once before, in stage 3C2 (1.66, then 1.3 on a rerun). Not fixed here.
- **Paths:**
  - The eight Apollo files are 176 KB together; all mission paths are 20.1 MB, under the 30 MB limit.
  - Rows used, size and worst row per mission: `tools/missions/README.md`.
- **Pictures:** `private/snapshots/apollo/` (Apollo 8's Earthrise, Apollo 11's landing and docking, Apollo 14's whole path, Apollo 15's tracked day).

## Not checked

- **The play-through on your screen:** I played the missions in the test window, which is never shown, and looked at five pictures; I did not watch them move.
- **The NASA facts in the messages:** the recovery ships, the crew and Schmitt being a geologist. They are from NASA's *Apollo by the Numbers* or common knowledge, not re-read for each message. Each page is named in the credits.
- **Apollo 15's report number:** not found in the web edition, so it is not given.
- **The site terms of the Apollo Lunar Surface Journal** for copying its web pages of the reports into the repository. The reports themselves are NASA's, in the public domain.

## Decisions I made (from the ledger)

Each with what it costs if wrong.

- **Apollo 15's tracked file is used up to the circularization's ignition,** and the coast after it carries the burn. *Cost if wrong:* half an hour is dashed instead of solid.
- **Apollo 16 and 17 read their headings at the Moon from the Moon's north;** so do Apollo 14's lunar-module rows. *Cost if wrong:* none found; every coast is within your limits.
- **Each height radius is found where the report's own orbits agree.** *Cost if wrong:* a few km in height.
- **Misprints are read as the neighbouring rows show, or left out,** always with the evidence. *Cost if wrong:* a row's place.
- **Launch and lift-off events sit a tenth of a second after their paths start.** *Cost if wrong:* none.
- **The faster roll applies only near the poles,** so every other view stays exactly as before. *Cost if wrong:* a quicker roll there.

**Left for later** (minor): the impacts of Apollo 14's and 15's ascent stages end up to 2.9 km off the app's ground, because those reports count heights from a larger radius. The rest are in the ledger.
