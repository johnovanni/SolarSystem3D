# Paths of Apollo 14: sources and credits

`apollo14.paths` is made by `tools/missions/build_apollo_paths.py apollo14` from `tools/missions/apollo/apollo14.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 14 Mission Report, MSC-04112, March 1971, chapter 6 (Trajectory), in the Apollo Lunar Surface Journal's web edition (https://apollojournals.org/alsj/a14/a14mr06.htm).

**Kitty Hawk** (here -914), the command and service module, with Stuart Roosa: from the launch on January 31, 1971,
to the splashdown on February 9. **Antares** (-914500), the lunar module, with Alan Shepard and Edgar Mitchell, from its separation to its landing at Fra Mauro,
where its descent stage stays. **Antares's ascent stage** (-914510), from its lift-off to its docking with Kitty Hawk, and from its jettison to its impact on the Moon.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Kitty Hawk | S-IC/S-II separation | Earth | 0:02:44.80 | 28.815 N | 79.649 W | 36.7 | 9,004.6 | 19.494 | 78.467 | NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1), Table 4-3, PDF page 53 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| Kitty Hawk | S-II/S-IVB separation | Earth | 0:09:20.00 | 31.03 N | 63.681 W | 101.6 | 22,917.3 | 0.612 | 85.818 | NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1), Table 4-3, PDF page 53 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| Kitty Hawk | Earth parking orbit insertion | Earth | 0:11:50.56 | 31.246 N | 52.983 W | 103.1 | 25,565.9 | -0.003 | 91.656 | NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1), Table 4-4, PDF page 54 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | no: the same moment is used along the guidance axes, to the meter |
| Kitty Hawk | Earth parking orbit insertion (guidance axes) | Earth | 0:11:50.56 | | | | | | | NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1), Table 9-2, PDF page 131 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| Kitty Hawk | S-IVB restart preparation (Time Base 6) | Earth | 2:18:54.20 | | | | | | | NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1), Table 9-2, PDF page 131 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| Kitty Hawk | S-IVB second ignition | Earth | 2:28:32.40 | | | | | | | NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1), Table 2-2, PDF page 36 | the time (second ignition, STDV open) read from the page image; the place followed on from the row before under gravity alone | yes |
| Kitty Hawk | S-IVB second cutoff | Earth | 2:34:21.90 | | | | | | | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | ten seconds before the translunar injection, which the reports count from the cutoff so; the place followed back from it under gravity alone | yes |
| Kitty Hawk | Translunar injection | Earth | 2:34:31.9 | 19.53 S | 141.72 E | 179.1 | 35,514.1 | 7.48 | 65.59 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command and service module/S-IVB separation | Earth | 3:02:29.4 | 19.23 N | 153.41 W | 4,297.0 | 24,089.2 | 46.84 | 65.41 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Docking (with Antares, on the S-IVB) | Earth | 4:56:56 | 30.43 N | 137.99 W | 20,603.4 | 13,204.1 | 66.31 | 84.71 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command and service module/lunar module ejection from S-IVB | Earth | 5:47:14.4 | 30.91 N | 144.74 W | 26,299.6 | 11,723.5 | 68.54 | 87.76 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | First midcourse correction, ignition | Earth | 30:36:07.9 | 28.87 N | 130.33 W | 118,515.0 | 4,437.9 | 76.47 | 101.98 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | First midcourse correction, cutoff | Earth | 30:36:18.1 | 28.87 N | 130.37 W | 118,522.1 | 4,367.2 | 76.95 | 102.23 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Second midcourse correction, ignition | Moon | 76:58:12.0 | 0.56 N | 61.40 W | 11,900.3 | 3,711.4 | -80.1 | 295.57 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Second midcourse correction, cutoff | Moon | 76:58:12.6 | 0.56 N | 61.40 W | 11,899.7 | 3,713.1 | -80.1 | 295.65 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Lunar orbit insertion, ignition | Moon | 81:56:40.7 | 2.83 N | 174.81 W | 87.4 | 8,061.4 | -9.97 | 257.31 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Lunar orbit insertion, cutoff | Moon | 82:02:51.5 | 0.10 N | 161.58 E | 64.2 | 5,458.5 | 1.3 | 238.18 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); the heading is printed 338.18, read as 238.18: followed back from the descent orbit insertion the craft's heading is 238.19 at that place, with the other figures within 0.04 degree, 0.1 n mi and 0.8 ft/s (found by the final review's stricter check of 2026-12-22) | yes |
| Kitty Hawk | Descent orbit insertion, ignition | Moon | 86:10:53.0 | 6.58 N | 173.60 W | 59.2 | 5,484.8 | -0.08 | 247.44 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Descent orbit insertion, cutoff | Moon | 86:11:13.8 | 6.29 N | 174.65 W | 59.0 | 5,279.5 | -0.03 | 246.94 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk, Antares | Command and service module/lunar module separation | Moon | 103:47:41.6 | 12.65 S | 87.76 E | 30.5 | 5,435.8 | -1.52 | 241.64 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command and service module circularization, ignition | Moon | 105:11:46.1 | 7.05 N | 178.56 E | 60.5 | 5,271.3 | -0.1 | 248.58 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command and service module circularization, cutoff | Moon | 105:11:50.1 | 7.04 N | 178.35 E | 60.3 | 5,342.1 | 0.22 | 248.36 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Antares | Powered descent initiation | Moon | 108:02:26.5 | 7.38 S | 1.57 W | 7.8 | 5,565.6 | 0.08 | 290.84 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command and service module plane change, ignition | Moon | 117:29:33.1 | 10.63 S | 96.31 E | 62.1 | 5,333.1 | -0.04 | 237.61 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command and service module plane change, cutoff | Moon | 117:29:51.6 | 10.78 S | 95.40 E | 62.1 | 5,333.3 | 0.01 | 241.79 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Antares's ascent stage | Ascent stage in orbit | Moon | 141:52:52.1 | | | | | | | Table 6-I: lunar lift-off 141:45:40, firing time 432.1 s | text of the web page; no row: the place and speed followed back from terminal phase initiation, under gravity | yes |
| Antares's ascent stage | Vernier adjustment | Moon | 141:56:49.4 | 0.5 N | 37.1 W | 11.1 | 5,548.5 | 0.52 | 282.1 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); its heading counts from the Moon's own north, unlike the command module's rows: with Earth's north these three rows disagree with each other by 377 to 409 m/s, with the Moon's by 45 to 58 m/s, about the terminal phase burns (found 2026-12-22) | no: 34 minutes before terminal phase initiation, even with the Moon's north (the ascent stage's rows count from it) the craft would need 45.5 m/s at the start and arrive 47.2 m/s off, over the limits; printed to a decimal less than the other rows |
| Antares's ascent stage | Terminal phase initiation | Moon | 142:30:51.1 | 11.1 N | 149.6 W | 44.8 | 5,396.6 | 0.73 | 265.0 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); its heading counts from the Moon's own north, unlike the command module's rows: with Earth's north these three rows disagree with each other by 377 to 409 m/s, with the Moon's by 45 to 58 m/s, about the terminal phase burns (found 2026-12-22) | yes |
| Antares's ascent stage | Terminal phase finalization | Moon | 143:13:29.1 | 11.3 S | 76.7 E | 58.8 | 5,365.5 | -0.002 | 265.5 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); its heading counts from the Moon's own north, unlike the command module's rows: with Earth's north these three rows disagree with each other by 377 to 409 m/s, with the Moon's by 45 to 58 m/s, about the terminal phase burns (found 2026-12-22) | yes |
| Kitty Hawk | Docking | Moon | 143:32:50.5 | 10.18 S | 161.87 W | 58.6 | 5,353.5 | 0.11 | 268.06 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | no: printed at 161.87 W, though terminal phase finalization 19 minutes before was at 76.7 E, going west at some 3 degrees a minute; Kitty Hawk's coast from its plane change never comes within 3,630 km of it |
| Antares's ascent stage | Docking (at Kitty Hawk) | Moon | 143:32:50.5 | | | | | | | Table 6-I: docking 143:32:51; SP-4029: 143:32:50.5 | the printed row is not used: the ascent stage docks where Kitty Hawk's path is then | yes |
| Kitty Hawk, Antares's ascent stage | Lunar module jettison | Moon | 145:44:58.0 | 3.21 S | 21.80 W | 59.9 | 5,344.6 | 0.133 | 281.9 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | no: its heading is printed 281.9; followed on from the plane change Kitty Hawk's heading there is 290.0, with the other figures agreeing (within 0.4 degree, 0.2 n mi, 0.4 ft/s): two halves through it are 257 km apart where eased (found by the final review's stricter check of 2026-12-22) |
| Antares's ascent stage | Lunar module jettison (from Kitty Hawk) | Moon | 145:44:58.0 | | | | | | | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | the printed row is not used: the ascent stage is cast off where Kitty Hawk's path is then | yes |
| Kitty Hawk | Command and service module separation | Moon | 145:49:42.5 | 0.62 N | 39.58 W | 60.6 | 5,341.7 | 0.119 | 282.3 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | no: 145 km from where the craft is, followed on from the lunar module jettison 4.7 minutes before it, which itself agrees with the coast before it within 14 km |
| Antares's ascent stage | Ascent stage deorbit, ignition | Moon | 147:14:16.9 | 11.92 S | 67.43 E | 57.2 | 5,358.7 | 0.018 | 267.3 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); its heading counts from the Moon's own north, as the ascent stage's other rows (found 2026-12-22) | yes |
| Antares's ascent stage | Ascent stage deorbit, cutoff | Moon | 147:15:33.1 | 12.12 S | 63.53 E | 57.2 | 5,177.0 | 0.019 | 267.7 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); its heading counts from the Moon's own north, as the ascent stage's other rows (found 2026-12-22) | yes |
| Antares's ascent stage | Ascent stage impact | Moon | 147:42:23.4 | 3.42 S | 19.67 W | 0.0 | 5,504.9 | -3.685 | 281.7 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report); its heading counts from the Moon's own north, as the ascent stage's other rows (found 2026-12-22) | yes |
| Kitty Hawk | Transearth injection, ignition | Moon | 148:36:02.3 | 7.41 N | 81.55 W | 60.9 | 5,340.6 | -0.17 | 260.81 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | no: printed at 81.55 W, 110 degrees of longitude from the cutoff 149 seconds later (168.85 E): an orbit at 60 miles goes some 2 degrees in that time |
| Kitty Hawk | Transearth injection, ignition (followed) | Moon | 148:36:02.3 | | | | | | | Table 6-I: transearth injection 148:36:02, firing time 149.2 s | text of the web page; the printed row is not used: the place and speed followed on from the plane change's cutoff, under gravity (the jettison row is not used) | yes |
| Kitty Hawk | Transearth injection, cutoff | Moon | 148:38:31.5 | 6.64 S | 168.85 E | 66.5 | 8,505.0 | 5.29 | 266.89 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | no: followed on to the third midcourse correction it misses by 7,743 km (1,143 km read as 6.64 N); the burn is taken from the maneuver summary instead |
| Kitty Hawk | Transearth injection, end of the burn | Moon | 148:38:31.5 | | | | | | | the maneuver summary, transearth: 148:36:02.3, firing time 149.2 s, velocity change 3460.6 ft/s | text of the web page; the printed cutoff row is not used: the ignition coasted for the burn, moved by half the burn's 3,460.6 ft/s times its length, with the speed that takes the craft to the third midcourse correction's place at its time | yes |
| Kitty Hawk | Third midcourse correction | Earth | 165:34:56.7 | 25.77 N | 46.43 E | 176,713.8 | 3,593.2 | -79.61 | 124.88 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Command module/service module separation | Earth | 215:32:42.2 | 31.42 S | 94.38 E | 1,965.0 | 29,050.8 | -36.62 | 117.11 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |
| Kitty Hawk | Entry interface | Earth | 215:47:45.3 | 36.36 S | 165.80 E | 66.8 | 36,170.2 | -6.37 | 70.84 | Table 6-III, ALSJ's web edition of the report's chapter 6 (a14mr06.htm) | text of the web page (typed by the Apollo Lunar Surface Journal from the report) | yes |

The rows along the rocket's guidance axes (PACSS-13), from Earth's center: x up at the launch pad, z level toward 75.558 degrees east of north, y = z cross x, held still in space from -16.96 s (AS-509: the flight azimuth and the guidance reference release). Places in m, speeds in m/s:

| Event | x | y | z | Speed x | Speed y | Speed z |
|---|---|---|---|---|---|---|
| Earth parking orbit insertion (guidance axes) (0:11:50.56) | 5,867,349.8 | 76,367.4 | 2,940,424.6 | -3,492.16 | 54.35 | 6,965.95 |
| S-IVB restart preparation (Time Base 6) (2:18:54.20) | -6,534,469.5 | -42,353.0 | -615,946.3 | 733.02 | -127.23 | -7,761.75 |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Kitty Hawk | Lift-off | S-IC/S-II separation | the launch: from the pad, smooth and over the turning Earth | | | |
| Kitty Hawk | S-IC/S-II separation (0:02:44.80) | S-II/S-IVB separation (0:09:20.00) | a burn: smooth from one row to the next | | | |
| Kitty Hawk | S-II/S-IVB separation (0:09:20.00) | Earth parking orbit insertion (guidance axes) (0:11:50.56) | a burn: smooth from one row to the next | | | |
| Kitty Hawk | Earth parking orbit insertion (guidance axes) (0:11:50.56) | S-IVB restart preparation (Time Base 6) (2:18:54.20) | in the parking orbit, 1.4 times round: gravity and a steady push of 0.84 mm/s2 from the vent, arriving 1.1 km and 1.1 m/s from the row (69 km under gravity alone); two halves eased together |  |  | 25.9 km apart |
| Kitty Hawk | S-IVB restart preparation (Time Base 6) (2:18:54.20) | S-IVB second ignition (2:28:32.40) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| Kitty Hawk | S-IVB second ignition (2:28:32.40) | S-IVB second cutoff (2:34:21.90) | a burn: smooth from one row to the next | | | |
| Kitty Hawk | S-IVB second cutoff (2:34:21.90) | Translunar injection (2:34:31.9) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| Kitty Hawk | Translunar injection (2:34:31.9) | Command and service module/S-IVB separation (3:02:29.4) | two halves eased together | 31.8 m/s | 8.9 m/s | 42.1 km apart |
| Kitty Hawk | Command and service module/S-IVB separation (3:02:29.4) | Docking (with Antares, on the S-IVB) (4:56:56) | through both places | 5.8 m/s | 4.8 m/s | 13.5 km apart |
| Kitty Hawk | Docking (with Antares, on the S-IVB) (4:56:56) | Command and service module/lunar module ejection from S-IVB (5:47:14.4) | two halves eased together | 45.7 m/s | 37.9 m/s | 128.1 km apart |
| Kitty Hawk | Command and service module/lunar module ejection from S-IVB (5:47:14.4) | First midcourse correction, ignition (30:36:07.9) | through both places | 1.9 m/s | 0.9 m/s | 106.3 km apart |
| Kitty Hawk | First midcourse correction, ignition (30:36:07.9) | First midcourse correction, cutoff (30:36:18.1) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 6.0 km apart, less the way flown) | | | |
| Kitty Hawk | First midcourse correction, cutoff (30:36:18.1) | Second midcourse correction, ignition (76:58:12.0) | through both places | 12.0 m/s | 4.2 m/s | 1,254.8 km apart |
| Kitty Hawk | Second midcourse correction, ignition (76:58:12.0) | Second midcourse correction, cutoff (76:58:12.6) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.5 km apart, less the way flown) | | | |
| Kitty Hawk | Second midcourse correction, cutoff (76:58:12.6) | Lunar orbit insertion, ignition (81:56:40.7) | through both places | 1.1 m/s | 7.1 m/s | 30.1 km apart |
| Kitty Hawk | Lunar orbit insertion, ignition (81:56:40.7) | Lunar orbit insertion, cutoff (82:02:51.5) | a burn: smooth from one row to the next | | | |
| Kitty Hawk | Lunar orbit insertion, cutoff (82:02:51.5) | Descent orbit insertion, ignition (86:10:53.0) | in orbit, 1.9 times round: two halves eased together | not tried (in orbit) |  | 7.5 km apart |
| Kitty Hawk | Descent orbit insertion, ignition (86:10:53.0) | Descent orbit insertion, cutoff (86:11:13.8) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 1.9 km apart, less the way flown) | | | |
| Kitty Hawk | Descent orbit insertion, cutoff (86:11:13.8) | Command and service module/lunar module separation (103:47:41.6) | in orbit, 9.2 times round: two halves eased together | not tried (in orbit) |  | 8.2 km apart |
| Kitty Hawk | Command and service module/lunar module separation (103:47:41.6) | Command and service module circularization, ignition (105:11:46.1) | through both places | 3.1 m/s | 4.9 m/s | 35.5 km apart |
| Kitty Hawk | Command and service module circularization, ignition (105:11:46.1) | Command and service module circularization, cutoff (105:11:50.1) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 1.2 km apart, less the way flown) | | | |
| Kitty Hawk | Command and service module circularization, cutoff (105:11:50.1) | Command and service module plane change, ignition (117:29:33.1) | in orbit, 6.2 times round: two halves eased together | not tried (in orbit) |  | 6.7 km apart |
| Kitty Hawk | Command and service module plane change, ignition (117:29:33.1) | Command and service module plane change, cutoff (117:29:51.6) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 1.3 km apart, less the way flown) | | | |
| Kitty Hawk | Command and service module plane change, cutoff (117:29:51.6) | Transearth injection, ignition (followed) (148:36:02.3) | in orbit, 15.7 times round: two halves eased together | not tried (in orbit) |  | 0.0 km apart |
| Kitty Hawk | Transearth injection, ignition (followed) (148:36:02.3) | Transearth injection, end of the burn (148:38:31.5) | a burn: smooth from one row to the next | | | |
| Kitty Hawk | Transearth injection, end of the burn (148:38:31.5) | Third midcourse correction (165:34:56.7) | through both places | 0.0 m/s | 17.4 m/s | 529.3 km apart |
| Kitty Hawk | Third midcourse correction (165:34:56.7) | Command module/service module separation (215:32:42.2) | through both places | 1.4 m/s | 20.4 m/s | 1,005.0 km apart |
| Kitty Hawk | Command module/service module separation (215:32:42.2) | Entry interface (215:47:45.3) | two halves eased together | 19.8 m/s | 86.7 m/s | 69.7 km apart |
| Kitty Hawk | Entry interface | Splashdown | the way down: smooth and over the turning Earth, to the splashdown | | | |
| Antares | Command and service module/lunar module separation (103:47:41.6) | Powered descent initiation (108:02:26.5) | in orbit, 2.2 times round: two halves eased together | not tried (in orbit) |  | 30.4 km apart |
| Antares | Powered descent initiation | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |
| Antares's ascent stage | Lift-off | Ascent stage in orbit | the lift-off: from its landing place, smooth and over the turning Moon | | | |
| Antares's ascent stage | Ascent stage in orbit (141:52:52.1) | Terminal phase initiation (142:30:51.1) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| Antares's ascent stage | Terminal phase initiation (142:30:51.1) | Terminal phase finalization (143:13:29.1) | two halves eased together | 56.3 m/s | 44.3 m/s | 180.2 km apart |
| Antares's ascent stage | Terminal phase finalization (143:13:29.1) | Docking (at Kitty Hawk) (143:32:50.5) | two halves eased together | 88.7 m/s | 88.3 m/s | 95.3 km apart |
| Antares's ascent stage | Lunar module jettison (from Kitty Hawk) (145:44:58.0) | Ascent stage deorbit, ignition (147:14:16.9) | through both places | 2.5 m/s | 11.5 m/s | 18.5 km apart |
| Antares's ascent stage | Ascent stage deorbit, ignition (147:14:16.9) | Ascent stage deorbit, cutoff (147:15:33.1) | a burn: smooth from one row to the next | | | |
| Antares's ascent stage | Ascent stage deorbit, cutoff (147:15:33.1) | Ascent stage impact (147:42:23.4) | through both places | 11.5 m/s | 3.3 m/s | 10.6 km apart |

Rows not used, and how far the path passes from them:

- Earth parking orbit insertion (0:11:50.56), Kitty Hawk: 0.0 km
- Vernier adjustment (141:56:49.4), Antares's ascent stage: 143.7 km
- Docking (143:32:50.5), Kitty Hawk: 3,631.5 km
- Lunar module jettison (145:44:58.0), Kitty Hawk: 13.8 km
- Lunar module jettison (145:44:58.0), Antares's ascent stage: 13.8 km
- Command and service module separation (145:49:42.5), Kitty Hawk: 108.1 km
- Transearth injection, ignition (148:36:02.3), Kitty Hawk: 2,824.4 km
- Transearth injection, cutoff (148:38:31.5), Kitty Hawk: 366.5 km

**The launch and the parking orbit are not in the mission report's table.** They are from NASA's Saturn V flight evaluation report AS-509 (MPR-SAT-FE-71-1): https://www.ibiblio.org/apollo/Documents/lvfea-AS509-Apollo14.pdf . From the pad to the first stage's separation, and between the separations and the insertion, the path is a smooth curve; the second stage's center engine cutoff, which it does not use, was printed 3 to 5 km lower than the curve.
**In the parking orbit** the third stage's hydrogen tank was vented backward all the time, to keep the fuel settled for the restart. That small push is in the path: without it the stage arrives at the next printed place about a hundred km too early.
**Apollo 14 lowered its orbit with the lunar module still docked:** the descent orbit insertion is a row of both.
**The docking row** (143:32:50.5) is not used: it is printed at 161.87 W, about 120 degrees from where the craft was; the ascent stage docks where Kitty Hawk's path is then.
**The way out of lunar orbit:** the separation row and both transearth injection rows are not used. The burn's ignition is followed on from the lunar module jettison; its end is moved along the way the craft goes as the maneuver summary's 3,460.6 ft/s over 149.2 s would, with the speed that takes it to the third midcourse correction: the burn's result read from where the craft went next.
**The vernier adjustment** (141:56:49.4) is not used: from it to terminal phase initiation 34 minutes later the craft would need 45.5 m/s at the start, over the limits; the ascent stage reaches orbit as followed back from that.
**The lunar module jettison row** (145:44:58.0) is not used: its heading is printed 281.9 where the plane change puts Kitty Hawk at 290.0; the ascent stage is cast off where Kitty Hawk's path is, and the transearth burn's ignition is followed on from the plane change.
**The ascent stage's rows** (from the vernier adjustment to the impact) count headings from the Moon's own north, as Apollo 16's and 17's do, while the command module's rows count from Earth's: with Earth's north the three disagree with each other by 377 to 409 m/s.

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Report" is chapter 6 of the Apollo 14 Mission Report (MSC-04112) in the Apollo Lunar Surface Journal's web
edition, https://apollojournals.org/alsj/a14/a14mr06.htm , whose times are from range zero, 21:03:02 G.m.t. on January 31, 1971 (Table 6-I); "SP-4029" is NASA's Apollo by
the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_14a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1971-01-31 21:03:03 | Range zero 21:03:02, lift-off 21:03:02.6: Table 6-I; "the threat of lightning, necessitated a 40-minute 2-second hold": SP-4029. The path starts at lift-off, at Launch Complex 39A. |
| Toward the Moon | 1971-01-31 23:31:34 | S-IVB second ignition 8,912.4 s (2:28:32.4): AS-509, Table 2-2, PDF page 36; over 28.9 S, 113.5 E, at Australia's west coast, and on across it to 19.9 S, 140.9 E at the cutoff. AS-509 is NASA's Saturn V flight evaluation report, https://www.ibiblio.org/apollo/Documents/lvfea-AS509-Apollo14.pdf . |
| Into orbit | 1971-02-04 06:59:43 | Lunar orbit insertion ignition 81:56:40.7 at 174.81 W on the Moon (its far side), 370.8 s: Tables 6-I and 6-III. |
| A lower orbit | 1971-02-04 11:13:55 | Descent orbit insertion, service propulsion, 86:10:53.0, to 58.8 by 9.1 miles: the lunar orbit maneuver summary; both craft docked, the descent orbit insertion row is of the command module's path. |
| Antares separates | 1971-02-05 04:50:44 | Command and service module/lunar module separation 103:47:41.6: Table 6-III; the event is at the start of Antares's path. |
| The way down | 1971-02-05 09:05:29 | Powered descent initiation 108:02:26.5, firing time 764.6 s: Tables 6-I and 6-III. |
| Landing | 1971-02-05 09:18:11.3 | Landing 108:15:09.3 (first pad contact): Table 6-III; SP-4029: "09:18:13 GMT ... at 108:15:11.4" for the other pads. Antares's place is LRO's: 3.64589 S, 17.47194 W (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A14_LM). Apollo 13 had been sent to Fra Mauro: its report, section 1. |
| Lift-off | 1971-02-06 18:48:42 | Lunar lift-off 141:45:40, firing time 432.1 s: Table 6-I; "18:48:42 GMT": SP-4029. 33.5 hours after the landing. |
| Docking | 1971-02-06 20:35:53 | Docking 143:32:50.5: Table 6-III, SP-4029 (the row's place is not used: APOLLO14-CREDITS.md). 1 hour 47 minutes after the lift-off. |
| Impact on the Moon | 1971-02-07 00:45:24 | Lunar module ascent stage impact 147:42:23.4 at 3.42 S, 19.67 W: Table 6-III; "36 n mi west of the Apollo 14 landing site": SP-4029; 67 km from LRO's place of Antares. The event is a second before the path ends. |
| Toward home | 1971-02-07 01:39:04 | Transearth injection 148:36:02.3, firing time 149.2 s, 3,460.6 ft/s: the transearth maneuver summary; "34 lunar orbits lasting 66 hours 35 minutes 39.99 seconds": SP-4029. Kitty Hawk's path goes 33.96 times round the Moon from the insertion's ignition to this burn's end. |
| Into the air | 1971-02-09 20:50:47 | Entry 215:47:45.3 at 36,170.2 ft/s (11.0 km/s): Table 6-III; landing 216:01:58: Table 6-I; "21:05:00 GMT", "latitude 27.02 S, longitude 172.67 W", "U.S.S. New Orleans": SP-4029. The path ends there, on the sea. |
| Home | 1971-02-09 21:05:00 | The landing given in the row above, where the path ends. The clock stops a day later. |
