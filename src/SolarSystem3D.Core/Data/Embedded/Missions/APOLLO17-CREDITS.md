# Paths of Apollo 17: sources and credits

`apollo17.paths` is made by `tools/missions/build_apollo_paths.py apollo17` from `tools/missions/apollo/apollo17.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 17 Mission Report, JSC-07904, chapter 3 (Trajectory) (https://apollojournals.org/alsj/a17/A17_MissionReport.pdf).

**America** (here -917), the command and service module, with Ronald Evans: from the launch on December 7,
1972, to the splashdown on December 19. **Challenger** (-917500), the lunar module, with Eugene Cernan and Harrison Schmitt, from its separation to its landing
in the valley of Taurus-Littrow, where its descent stage stays. **Challenger's ascent stage** (-917510), from its lift-off to its docking with America, and from
its jettison to its impact on the Moon.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| America | S-IC/S-II separation | Earth | 0:02:42.90 | 28.58 N | 79.637 W | 36.8 | 9,036.1 | 20.151 | 91.741 | NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1), Table 4-3, PDF page 62 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| America | S-II/S-IVB separation | Earth | 0:09:20.60 | 26.865 N | 63.831 W | 93.2 | 22,942.3 | 0.244 | 100.424 | NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1), Table 4-3, PDF page 62 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| America | Earth parking orbit insertion | Earth | 0:11:52.66 | 24.68 N | 53.81 W | 92.1 | 25,604.0 | 0.003 | 105.021 | NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1), Table 4-4, PDF page 64 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | no: the same moment is used along the guidance axes, to the meter |
| America | Earth parking orbit insertion (guidance axes) | Earth | 0:11:52.66 | | | | | | | NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1), Table 9-2, PDF page 146 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| America | S-IVB restart preparation (Time Base 6) | Earth | 3:02:58.60 | | | | | | | NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1), Table 9-2, PDF page 146 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| America | S-IVB second ignition | Earth | 3:12:36.60 | | | | | | | NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1), Table 2-2, PDF page 41 | the time (second ignition, STDV open) read from the page image; the place followed on from the row before under gravity alone | yes |
| America | Translunar injection cutoff | Earth | 3:18:28 | 5.14 N | 53.86 W | 162.4 | 35,589.6 | 6.947 | 118.04 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Command and service module/lunar module ejection from S-IVB | Earth | 4:45:00 | 27.91 S | 37.68 E | 13,393.6 | 16,012.8 | 61.8 | 83.485 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | First midcourse correction, ignition | Earth | 35:30:00 | 17.04 S | 22.82 W | 128,217.7 | 4,058.1 | 76.4 | 66.71 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here); the height's third figure is damaged (3 or 8): 128 thousand, where the craft is when followed on from the ejection (128,219.5 n mi), not 123 thousand | yes |
| America | First midcourse correction, cutoff | Earth | 35:30:02 | 17.04 S | 22.82 W | 128,246.9 | 4,066.8 | 76.48 | 66.84 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here); the height's third figure is damaged (3 or 8): 128 thousand, where the craft is when followed on from the ejection (128,219.5 n mi), not 123 thousand | yes |
| America | Scientific instrument module door jettison | Moon | 81:32:40 | 0.49 N | 69.50 W | 11,370.6 | 3,774.6 | -79.9 | 258.16 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Lunar orbit insertion, ignition | Moon | 86:14:23 | 11.33 S | 177.38 E | 76.8 | 8,110.2 | -9.9 | 273.7 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Lunar orbit insertion, cutoff | Moon | 86:20:56 | 6.81 S | 151.84 E | 51.2 | 5,512.1 | 0.43 | 288.89 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | First descent orbit insertion, ignition | Moon | 90:31:37 | 11.40 S | 164.16 E | 51.1 | 5,512.7 | -0.39 | 286.5 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | First descent orbit insertion, cutoff | Moon | 90:31:59 | 11.06 S | 163.04 E | 50.9 | 5,322.1 | -0.89 | 286.8 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America, Challenger | Command and service module/lunar module separation | Moon | 107:47:56 | 5.02 S | 135.91 E | 47.2 | 5,342.8 | -1.26 | 289.41 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Command and service module circularization, ignition | Moon | 109:17:29 | 20.03 S | 149.17 W | 58.6 | 5,279.9 | 0.45 | 270.13 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Command and service module circularization, cutoff | Moon | 109:17:33 | 20.02 S | 149.30 W | 58.8 | 5,349.9 | 0.47 | 270.17 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger | Second descent orbit insertion, ignition | Moon | 109:22:42 | 19.22 S | 165.78 W | 59.6 | 5,274.5 | 0.04 | 275.74 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger | Second descent orbit insertion, cutoff | Moon | 109:23:04 | 19.12 S | 166.77 W | 59.6 | 5,267.0 | 0.02 | 276.06 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger | Powered descent initiation | Moon | 110:09:53 | 19.13 N | 48.75 E | 8.7 | 5,550.3 | -0.9 | 276.07 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Orbital trim maneuver ignition | Moon | 178:54:05 | 12.37 S | 124.36 E | 64.9 | 5,315.1 | 0.08 | 285.74 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Plane change, ignition | Moon | 179:53:54 | | | | | | | Table 3-V: lunar orbital plane change 179:53:54, firing time 20.1 s, 366 ft/s | no row: the place and speed followed on from the orbital trim's ignition under gravity, without the trim's 9.2 ft/s (Table 3-V) | yes |
| America | Command and service module plane change (cutoff) | Moon | 179:54:14 | 12.01 N | 57.38 W | 60.5 | 5,341.1 | -0.001 | 250.09 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger's ascent stage | Ascent (insertion) | Moon | 185:28:56 | 21.91 N | 19.60 E | 8.0 | 5,542.3 | 0.34 | 277.58 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger's ascent stage | Vernier adjustment maneuver | Moon | 185:32:12 | 22.90 N | 8.22 E | 9.4 | 5,534.7 | 0.54 | 273.24 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger's ascent stage | Terminal phase initiation | Moon | 186:15:58 | 15.12 S | 129.53 W | 44.6 | 5,333.3 | 0.29 | 252.31 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Docking | Moon | 187:37:15 | 21.81 N | 21.40 W | 60.6 | 5,341.7 | 0.03 | 262.14 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger's ascent stage | Docking (at America) | Moon | 187:37:15 | | | | | | | Table 3-III: docking 187:37:15 | the ascent stage docks where America's path is then | yes |
| America, Challenger's ascent stage | Lunar module jettison | Moon | 191:18:31 | 19.47 N | 31.23 E | 60.6 | 5,343.4 | 0.03 | 282.69 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger's ascent stage | Lunar module ascent stage deorbit, ignition | Moon | 192:58:14 | 0.24 S | 86.97 E | 60.5 | 5,343.7 | -0.03 | 293.11 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| Challenger's ascent stage | Lunar module ascent stage deorbit, cutoff | Moon | 193:00:10 | 2.02 N | 81.68 E | 58.9 | 5,130.1 | -2.14 | 293.67 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Transearth injection, ignition | Moon | 234:02:09 | 19.65 S | 170.02 W | 62.1 | 5,337.1 | -0.18 | 257.32 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here); printed under the heading "Translunar injection", a slip for transearth | yes |
| America | Transearth injection, cutoff | Moon | 234:04:33 | 21.52 S | 179.69 W | 63.1 | 8,374.3 | 2.46 | 259.47 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Second midcourse correction, ignition | Earth | 298:38:01 | 45.67 N | 78.49 E | 25,016.3 | 12,021.1 | -68.43 | 34.63 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Second midcourse correction, cutoff | Earth | 298:38:10 | 45.68 N | 78.46 E | 24,999.7 | 12,025.8 | -68.42 | 34.63 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |
| America | Entry | Earth | 301:38:38 | 0.71 N | 173.34 W | 65.8 | 36,090.3 | -6.49 | 156.53 | Table 3-III, PDF page 22 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, is unusable here) | yes |

The rows along the rocket's guidance axes (PACSS-13), from Earth's center: x up at the launch pad, z level toward 91.504 degrees east of north, y = z cross x, held still in space from -16.97 s (AS-512: the flight azimuth and the guidance reference release). Places in m, speeds in m/s:

| Event | x | y | z | Speed x | Speed y | Speed z |
|---|---|---|---|---|---|---|
| Earth parking orbit insertion (guidance axes) (0:11:52.66) | 5,835,333.7 | 8,755.1 | 2,963,983.8 | -3,533.85 | -14.23 | 6,958.09 |
| S-IVB restart preparation (Time Base 6) (3:02:58.60) | 6,482,477.8 | 23,195.8 | 971,916.3 | -1,155.23 | 48.78 | 7,711.14 |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| America | Lift-off | S-IC/S-II separation | the launch: from the pad, smooth and over the turning Earth | | | |
| America | S-IC/S-II separation (0:02:42.90) | S-II/S-IVB separation (0:09:20.60) | a burn: smooth from one row to the next | | | |
| America | S-II/S-IVB separation (0:09:20.60) | Earth parking orbit insertion (guidance axes) (0:11:52.66) | a burn: smooth from one row to the next | | | |
| America | Earth parking orbit insertion (guidance axes) (0:11:52.66) | S-IVB restart preparation (Time Base 6) (3:02:58.60) | in the parking orbit, 2.0 times round: gravity and a steady push of 0.71 mm/s2 from the vent, arriving 2.3 km and 1.7 m/s from the row (113 km under gravity alone); two halves eased together |  |  | 31.6 km apart |
| America | S-IVB restart preparation (Time Base 6) (3:02:58.60) | S-IVB second ignition (3:12:36.60) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| America | S-IVB second ignition (3:12:36.60) | Translunar injection cutoff (3:18:28) | a burn: smooth from one row to the next | | | |
| America | Translunar injection cutoff (3:18:28) | Command and service module/lunar module ejection from S-IVB (4:45:00) | two halves eased together | 36.2 m/s | 8.9 m/s | 45.8 km apart |
| America | Command and service module/lunar module ejection from S-IVB (4:45:00) | First midcourse correction, ignition (35:30:00) | through both places | 6.8 m/s | 1.1 m/s | 327.0 km apart |
| America | First midcourse correction, ignition (35:30:00) | First midcourse correction, cutoff (35:30:02) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 61.6 km apart, less the way flown) | | | |
| America | First midcourse correction, cutoff (35:30:02) | Scientific instrument module door jettison (81:32:40) | through both places | 4.8 m/s | 2.7 m/s | 604.2 km apart |
| America | Scientific instrument module door jettison (81:32:40) | Lunar orbit insertion, ignition (86:14:23) | through both places | 0.0 m/s | 0.2 m/s | 1.8 km apart |
| America | Lunar orbit insertion, ignition (86:14:23) | Lunar orbit insertion, cutoff (86:20:56) | a burn: smooth from one row to the next | | | |
| America | Lunar orbit insertion, cutoff (86:20:56) | First descent orbit insertion, ignition (90:31:37) | in orbit, 2.0 times round: two halves eased together | not tried (in orbit) |  | 5.1 km apart |
| America | First descent orbit insertion, ignition (90:31:37) | First descent orbit insertion, cutoff (90:31:59) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.5 km apart, less the way flown) | | | |
| America | First descent orbit insertion, cutoff (90:31:59) | Command and service module/lunar module separation (107:47:56) | in orbit, 9.1 times round: two halves eased together | not tried (in orbit) |  | 47.5 km apart |
| America | Command and service module/lunar module separation (107:47:56) | Command and service module circularization, ignition (109:17:29) | through both places | 0.4 m/s | 1.6 m/s | 3.7 km apart |
| America | Command and service module circularization, ignition (109:17:29) | Command and service module circularization, cutoff (109:17:33) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.6 km apart, less the way flown) | | | |
| America | Command and service module circularization, cutoff (109:17:33) | Orbital trim maneuver ignition (178:54:05) | in orbit, 35.1 times round: two halves eased together | not tried (in orbit) |  | 128.0 km apart |
| America | Orbital trim maneuver ignition (178:54:05) | Plane change, ignition (179:53:54) | through both places | 3.8 m/s | 24.4 m/s | 77.0 km apart |
| America | Plane change, ignition (179:53:54) | Command and service module plane change (cutoff) (179:54:14) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 27.5 km apart, less the way flown) | | | |
| America | Command and service module plane change (cutoff) (179:54:14) | Docking (187:37:15) | in orbit, 3.9 times round: two halves eased together | not tried (in orbit) |  | 9.4 km apart |
| America | Docking (187:37:15) | Lunar module jettison (191:18:31) | in orbit, 1.9 times round: two halves eased together | not tried (in orbit) |  | 7.3 km apart |
| America | Lunar module jettison (191:18:31) | Transearth injection, ignition (234:02:09) | in orbit, 21.5 times round: two halves eased together | not tried (in orbit) |  | 1.7 km apart |
| America | Transearth injection, ignition (234:02:09) | Transearth injection, cutoff (234:04:33) | a burn: smooth from one row to the next | | | |
| America | Transearth injection, cutoff (234:04:33) | Second midcourse correction, ignition (298:38:01) | through both places | 2.1 m/s | 5.9 m/s | 618.3 km apart |
| America | Second midcourse correction, ignition (298:38:01) | Second midcourse correction, cutoff (298:38:10) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.1 km apart, less the way flown) | | | |
| America | Second midcourse correction, cutoff (298:38:10) | Entry (301:38:38) | through both places | 2.5 m/s | 18.1 m/s | 87.4 km apart |
| America | Entry | Drogue parachutes | falling through the air, steered over its splashdown place: down to 55 km after 89 s, up again to 57 km, and the drogues at 7.3 km; slowed by up to 6.49 g | | | |
| America | Drogue parachutes | Main parachutes | straight down on the two drogue parachutes, opened 24,000 feet up | | | |
| America | Main parachutes | Splashdown | straight down on the main parachutes, opened 11,000 feet up, to the splashdown: 10.3 m/s at the sea | | | |
| Challenger | Command and service module/lunar module separation (107:47:56) | Second descent orbit insertion, ignition (109:22:42) | through both places | 0.7 m/s | 4.1 m/s | 8.9 km apart |
| Challenger | Second descent orbit insertion, ignition (109:22:42) | Second descent orbit insertion, cutoff (109:23:04) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 5.1 km apart, less the way flown) | | | |
| Challenger | Second descent orbit insertion, cutoff (109:23:04) | Powered descent initiation (110:09:53) | through both places | 0.4 m/s | 0.9 m/s | 1.1 km apart |
| Challenger | Powered descent initiation | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |
| Challenger's ascent stage | Lift-off | Ascent (insertion) | the lift-off: from its landing place, smooth and over the turning Moon | | | |
| Challenger's ascent stage | Ascent (insertion) (185:28:56) | Vernier adjustment maneuver (185:32:12) | two halves eased together | 42.6 m/s | 42.8 m/s | 8.3 km apart |
| Challenger's ascent stage | Vernier adjustment maneuver (185:32:12) | Terminal phase initiation (186:15:58) | through both places | 2.9 m/s | 0.6 m/s | 4.2 km apart |
| Challenger's ascent stage | Terminal phase initiation (186:15:58) | Docking (at America) (187:37:15) | through both places | 26.8 m/s | 15.9 m/s | 114.8 km apart |
| Challenger's ascent stage | Lunar module jettison (191:18:31) | Lunar module ascent stage deorbit, ignition (192:58:14) | through both places | 0.2 m/s | 0.2 m/s | 1.5 km apart |
| Challenger's ascent stage | Lunar module ascent stage deorbit, ignition (192:58:14) | Lunar module ascent stage deorbit, cutoff (193:00:10) | a burn: smooth from one row to the next | | | |
| Challenger's ascent stage | Lunar module ascent stage deorbit, cutoff | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |

The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at 301:46:22, slowed by at most 6.49 g, as printed. The main parachutes open at 301:47:13, 11,000 feet up; there it sinks straight down. Its weight, 13,140 pounds, and its lift over drag, 0.29, are as printed. Sources: the drogues and the main parachutes: Table 3-I; the weight at the entry, the lift over drag and the most g: NASA SP-4029 (Selected Mission Weights; Entry, Splashdown, and Recovery); the heights, 24,000 and 11,000 feet: NASA, 60 Years Ago: Apollo Parachute Development and Testing.

Rows not used, and how far the path passes from them:

- Earth parking orbit insertion (0:11:52.66), America: 0.1 km

**The launch and the parking orbit are not in the mission report's table.** They are from NASA's Saturn V flight evaluation report AS-512 (MPR-SAT-FE-73-1): https://www.ibiblio.org/apollo/Documents/lvfea-AS512-Apollo17.pdf . From the pad to the first stage's separation, and between the separations and the insertion, the path is a smooth curve; the second stage's center engine cutoff, which it does not use, was printed 3 to 5 km lower than the curve.
**In the parking orbit** the third stage's hydrogen tank was vented backward all the time, to keep the fuel settled for the restart. That small push is in the path: without it the stage arrives at the next printed place about a hundred km too early.
**The orbital trim** (178:54:05, 9.2 ft/s) has only its ignition printed, and the plane change (179:53:54) only its cutoff: the plane change's ignition is followed on from the trim's ignition under gravity, without the trim.
**The ascent stage's way down** after its deorbit burn has no row; it is drawn smooth to where the report says it struck, at 193:17:21.

## Event sources

Read on 2026-12-21 and 22. Times are UTC. This part is kept by hand. "Report" is chapter 3 of the Apollo 17 Mission Report, JSC-07904,
https://apollojournals.org/alsj/a17/A17_MissionReport.pdf , PDF pages 20 to 27, with times from range zero, 342:05:33:00 G.m.t., that is 05:33:00 on December 7, 1972
(Table 3-I); "SP-4029" is NASA's Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_17a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1972-12-07 05:33:01 | Range zero 05:33:00, lift-off 00:00:00.6: Table 3-I; night: 00:33 at Cape Kennedy, five hours behind UTC. The path starts at lift-off, at Launch Complex 39A. |
| Toward the Moon | 1972-12-07 08:45:37 | S-IVB second ignition 11,556.6 s (3:12:36.6): AS-512, Table 2-2, PDF page 41; over 17.4 N, 78.0 W (the Caribbean Sea); cutoff 3:18:28 over 5.1 N, 53.9 W. AS-512 is NASA's Saturn V flight evaluation report, https://www.ibiblio.org/apollo/Documents/lvfea-AS512-Apollo17.pdf . |
| Into orbit | 1972-12-10 19:47:23 | Lunar orbit insertion ignition 86:14:23 at 177.38 E on the Moon (its far side), 393.2 s: Tables 3-III and 3-V. |
| A lower orbit | 1972-12-11 00:04:37 | First descent orbit insertion 90:31:37, service propulsion, to 59 by 14.5 miles (27 km): Table 3-V; both craft docked. |
| Challenger separates | 1972-12-11 17:20:56.5 | Lunar module undocking and separation 107:47:56: Tables 3-I and 3-III; the event is half a second after the start of Challenger's path. |
| The way down | 1972-12-11 19:42:53 | Powered descent initiation 110:09:53, firing time 725 s: Tables 3-III and 3-V. |
| Landing | 1972-12-11 19:54:57 | Lunar landing 110:21:57: Table 3-I. Challenger's place is LRO's: 20.19110 N, 30.77230 E (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A17_LM). Harrison Schmitt was a geologist (NASA's crew biographies; not from the report). |
| Lift-off | 1972-12-14 22:54:37.1 | Lunar ascent 185:21:37, firing time 441 s: Tables 3-I and 3-V. 75 hours after the landing. The event is a tenth of a second after the start of the ascent stage's path. |
| Docking | 1972-12-15 01:10:15 | Docking 187:37:15: Tables 3-I and 3-III; SP-4029. |
| Impact on the Moon | 1972-12-15 06:50:20 | Lunar module impact 193:17:21: Table 3-I; "impact occurred at 19 degrees 57 minutes 58 seconds north latitude, and 30 degrees 29 minutes 23 seconds east longitude, about 9.9 kilometers from the Apollo 17 landing site": the report, section 3.3.4 (10.6 km from LRO's place of Challenger). "maneuvered by remote control to strike the lunar surface": SP-4029. The event is a second before the path ends. |
| Toward home | 1972-12-16 23:35:09 | Transearth injection 234:02:09, firing time 143.7 s: Table 3-V; "75 lunar orbits lasting 147 hours 43 minutes 37.11 seconds": SP-4029. America's path goes 74.8 times round the Moon from the insertion's ignition to this burn's end. |
| Into the air | 1972-12-19 19:11:38 | Entry 301:38:38 at 36,090.3 ft/s (11.0 km/s): Table 3-III; landing 301:51:59 at 17.88 S, 166.11 W: Tables 3-I and 3-III, 19:24:59 UTC; the recovery ship U.S.S. Ticonderoga: SP-4029. |
| Home | 1972-12-19 19:24:59 | The landing given in the row above, where the path ends. The clock stops a day later. |
