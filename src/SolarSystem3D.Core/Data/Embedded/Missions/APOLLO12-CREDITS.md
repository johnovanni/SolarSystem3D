# Paths of Apollo 12: sources and credits

`apollo12.paths` is made by `tools/missions/build_apollo_paths.py apollo12` from `tools/missions/apollo/apollo12.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 12 Mission Report, MSC-01855, March 1970 (https://apollojournals.org/alsj/a12/A12_MissionReport.pdf).

**Yankee Clipper** (here -912), the command and service module, with Dick Gordon: from the launch on
November 14, 1969, to the splashdown on November 24. **Intrepid** (-912500), the lunar module, with Pete Conrad and Alan Bean, from its undocking to its landing in
the Ocean of Storms, where its descent stage stays. **Intrepid's ascent stage** (-912510), from its lift-off to its docking with Yankee Clipper, and from its jettison
to its impact on the Moon, sent down so that the seismometers left there would record it.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Yankee Clipper | S-IC/S-II separation | Earth | 0:02:42.40 | 28.871 N | 79.677 W | 37.1 | 9,054.1 | 20.43 | 75.228 | NASA's Saturn V flight evaluation report AS-507 (MPR-SAT-FE-70-1), Table 4-3, PDF page 61 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| Yankee Clipper | S-II/S-IVB separation | Earth | 0:09:13.20 | 31.925 N | 63.934 W | 102.8 | 22,840.9 | 0.432 | 82.533 | NASA's Saturn V flight evaluation report AS-507 (MPR-SAT-FE-70-1), Table 4-3, PDF page 61 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| Yankee Clipper | Earth parking orbit insertion | Earth | 0:11:43.91 | 32.682 N | 53.131 W | 103.1 | 25,565.9 | -0.014 | 88.58 | NASA's Saturn V flight evaluation report AS-507 (MPR-SAT-FE-70-1), Table 4-5, PDF page 63 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | no: the same moment is used along the guidance axes, to the meter |
| Yankee Clipper | Earth parking orbit insertion (guidance axes) | Earth | 0:11:43.91 | | | | | | | NASA's Saturn V flight evaluation report AS-507 (MPR-SAT-FE-70-1), Table 10-3, PDF page 149 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| Yankee Clipper | S-IVB second ignition | Earth | 2:47:22.70 | | | | | | | NASA's Saturn V flight evaluation report AS-507 (MPR-SAT-FE-70-1), Table 10-3, PDF page 149 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| Yankee Clipper | S-IVB second cutoff | Earth | 2:53:03.9 | 15.83 N | 154.98 W | 192.1 | 35,427 | 8.21 | 63.69 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Translunar injection | Earth | 2:53:14 | 15.83 N | 154.98 W | 192.1 | 35,427 | 8.21 | 63.69 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | no: printed with the same numbers as the cutoff ten seconds before; NASA's SP-4029 has 35,389.9 ft/s at the injection: a copy of the cutoff's row |
| Yankee Clipper | Command and service module/S-IVB separation | Earth | 3:18:04.9 | 28.82 N | 79.57 W | 3,820.0 | 24,861 | 45.09 | 100.18 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Docking (with Intrepid, on the S-IVB) | Earth | 3:26:53.3 | 26.60 N | 70.82 W | 5,337.4 | 22,534 | 49.89 | 105.29 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Spacecraft/S-IVB separation (ejection) | Earth | 4:13:00.9 | 18.50 N | 58.63 W | 12,504.5 | 16,447 | 60.93 | 114.52 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | First midcourse correction, ignition | Earth | 30:52:44.4 | 1.10 S | 63.02 W | 116,929.1 | 4,317 | 75.83 | 120.8 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | First midcourse correction, cutoff | Earth | 30:52:53.6 | 1.10 S | 63.06 W | 116,935.2 | 4,298 | 76.6 | 120.05 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Lunar orbit insertion, ignition | Moon | 83:25:23.4 | 5.74 N | 175.61 E | 82.5 | 8,175 | -8.44 | 229.35 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Lunar orbit insertion, cutoff | Moon | 83:31:15.7 | 1.63 S | 154.04 E | 61.7 | 5,470 | -0.63 | 239.3 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Lunar orbit circularization, ignition | Moon | 87:48:48.1 | 1.67 S | 151.67 E | 61.6 | 5,471 | -0.66 | 239.28 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Lunar orbit circularization, cutoff | Moon | 87:49:05 | 1.89 S | 150.85 E | 61.7 | 5,331 | 0.3 | 239.51 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper, Intrepid | Undocking | Moon | 107:54:02.3 | 13.52 S | 86.96 E | 63.0 | 5,329 | -0.03 | 267.25 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Separation, ignition | Moon | 108:24:36.8 | 6.61 S | 7.44 W | 59.2 | 5,350 | -0.18 | 305.17 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Separation, cutoff | Moon | 108:24:51.2 | 6.45 S | 8.14 W | 59.2 | 5,350 | -0.2 | 305.15 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid | Descent orbit insertion, ignition | Moon | 109:23:39.9 | 6.64 N | 172.21 E | 60.5 | 5,343 | 0.17 | 234.81 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid | Descent orbit insertion, cutoff | Moon | 109:24:08.9 | 6.29 N | 170.76 E | 61.5 | 5,268 | -0.02 | 234.85 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid | Powered descent initiation | Moon | 110:20:38.1 | 6.76 S | 7.82 W | 8.0 | 5,566 | -0.02 | 305.14 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Command and service module plane change, ignition | Moon | 119:47:13.2 | 14.01 S | 77.68 E | 62.2 | 5,334 | -0.07 | 269.27 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Command and service module plane change, end of the burn | Moon | 119:47:31.4 | | | | | | | Table 5-VI, PDF page 91: firing time 18.2 s, velocity change 349.9 ft/s | page image; no row: the ignition coasted 18.2 s, with 349.9 ft/s added across the orbit, to the side nearer the docking row | yes |
| Intrepid's ascent stage | Ascent stage in orbit | Moon | 142:10:59.9 | | | | | | | Table 5-VI, PDF page 91: 'Lunar orbit insertion, ascent propulsion, 142:10:59.9' | page image; no row: the place and speed followed back from the coelliptic sequence initiation, under gravity | yes |
| Intrepid's ascent stage | Coelliptic sequence initiation, ignition | Moon | 143:01:51 | 5.16 N | 164.68 E | 51.5 | 5,310 | 0.06 | 234.43 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid's ascent stage | Coelliptic sequence initiation, cutoff | Moon | 143:02:32.1 | 4.65 N | 162.64 E | 51.5 | 5,355 | 0.02 | 234.29 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid's ascent stage | Terminal phase initiation | Moon | 144:36:26 | 14.57 N | 128.99 W | 44.5 | 5,382 | 0.05 | 257.93 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper, Intrepid's ascent stage | Docking | Moon | 145:36:20.2 | 14.53 S | 46.98 E | 58.1 | 5,357 | -0.04 | 284.29 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid's ascent stage | Ascent stage jettison | Moon | 147:59:32 | | | | | | | Table 5-I, PDF page 60 | text layer, checked against the page; the place and speed are Yankee Clipper's then, from its path | yes |
| Yankee Clipper | Command and service module/ascent stage separation | Moon | 148:04:30.9 | 1.40 N | 43.34 W | 59.9 | 5,347 | 0.15 | 304.19 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid's ascent stage | Ascent stage deorbit, ignition | Moon | 149:28:14.8 | 14.32 S | 62.86 E | 57.6 | 5,362 | -0.12 | 272.27 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Intrepid's ascent stage | Ascent stage deorbit, cutoff | Moon | 149:29:36.9 | 14.47 S | 58.62 E | 57.4 | 5,177 | -0.27 | 275.9 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Plane change, ignition | Moon | 159:04:45.5 | 6.65 S | 110.34 E | 58.7 | 5,353 | -0.2 | 241.32 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Plane change, cutoff | Moon | 159:05:04.8 | 6.82 S | 109.40 E | 58.9 | 5,353 | -0.2 | 245.82 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Transearth injection, ignition | Moon | 172:27:16.8 | 8.74 N | 170.25 W | 63.3 | 5,323 | -0.21 | 244.28 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Transearth injection, cutoff | Moon | 172:29:27.1 | 7.77 N | 178.56 W | 64.6 | 8,351 | 2.69 | 243.56 | Table 5-III, PDF page 87 (report page 5-5) | page image at 5x; the heading's middle digit is smudged ('2?3.56'): 4, from the ignition's 244.28 | yes |
| Yankee Clipper | Second midcourse correction, ignition | Earth | 188:27:15.8 | 15.88 N | 137.80 E | 180,031.1 | 3,036 | -78.44 | 91.35 | Table 5-III, PDF page 87 (report page 5-5) | page image at 5x; the hemisphere letter under a line, N as the cutoff's | yes |
| Yankee Clipper | Second midcourse correction, cutoff | Earth | 188:27:20.2 | 15.88 N | 137.78 E | 180,028.9 | 3,036 | -78.4 | 91.36 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Third midcourse correction, ignition | Earth | 241:21:59.7 | 14.78 N | 92.40 E | 25,059.0 | 12,083 | -68.54 | 96.0 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Third midcourse correction, cutoff | Earth | 241:22:05.4 | 14.78 N | 92.38 E | 25,048.3 | 12,085 | -68.55 | 96.01 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Command module/service module separation | Earth | 244:07:20.1 | 0.32 N | 117.25 E | 1,949.5 | 29,029 | -36.45 | 105.92 | Table 5-III, PDF page 87 (report page 5-5) | page image, every digit checked by eye at 5x, 2026-12-21 | yes |
| Yankee Clipper | Entry interface (400,000 feet) | Earth | 244:22:19.1 | 13.80 S | 173.52 E | 65.8 | 36,116 | -6.48 | 98.16 | Table 5-IX, PDF page 96 (report page 5-14) | page image, checked by eye, 2026-12-21 | yes |

The rows along the rocket's guidance axes (PACSS-13), from Earth's center: x up at the launch pad, z level toward 72.029 degrees east of north, y = z cross x, held still in space from -16.97 s (AS-507: the flight azimuth and the guidance reference release). Places in m, speeds in m/s:

| Event | x | y | z | Speed x | Speed y | Speed z |
|---|---|---|---|---|---|---|
| Earth parking orbit insertion (guidance axes) (0:11:43.91) | 5,876,007 | 92,730 | 2,921,533 | -3,471.73 | 78.28 | 6,975.96 |
| S-IVB second ignition (2:47:22.70) | 3,468,449 | -107,758 | -5,584,270 | 6,619.21 | 115.03 | 4,104.56 |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Yankee Clipper | Lift-off | S-IC/S-II separation | the launch: from the pad, smooth and over the turning Earth | | | |
| Yankee Clipper | S-IC/S-II separation (0:02:42.40) | S-II/S-IVB separation (0:09:13.20) | a burn: smooth from one row to the next | | | |
| Yankee Clipper | S-II/S-IVB separation (0:09:13.20) | Earth parking orbit insertion (guidance axes) (0:11:43.91) | a burn: smooth from one row to the next | | | |
| Yankee Clipper | Earth parking orbit insertion (guidance axes) (0:11:43.91) | S-IVB second ignition (2:47:22.70) | in the parking orbit, 1.8 times round: gravity and a steady push of 0.87 mm/s2 from the vent, arriving 1.3 km and 2.8 m/s from the row (113 km under gravity alone); two halves eased together |  |  | 12.3 km apart |
| Yankee Clipper | S-IVB second ignition (2:47:22.70) | S-IVB second cutoff (2:53:03.9) | a burn: smooth from one row to the next | | | |
| Yankee Clipper | S-IVB second cutoff (2:53:03.9) | Command and service module/S-IVB separation (3:18:04.9) | through both places | 8.4 m/s | 19.4 m/s | 19.0 km apart |
| Yankee Clipper | Command and service module/S-IVB separation (3:18:04.9) | Docking (with Intrepid, on the S-IVB) (3:26:53.3) | through both places | 16.2 m/s | 13.7 m/s | 7.9 km apart |
| Yankee Clipper | Docking (with Intrepid, on the S-IVB) (3:26:53.3) | Spacecraft/S-IVB separation (ejection) (4:13:00.9) | through both places | 15.0 m/s | 6.6 m/s | 29.4 km apart |
| Yankee Clipper | Spacecraft/S-IVB separation (ejection) (4:13:00.9) | First midcourse correction, ignition (30:52:44.4) | through both places | 7.3 m/s | 0.5 m/s | 299.3 km apart |
| Yankee Clipper | First midcourse correction, ignition (30:52:44.4) | First midcourse correction, cutoff (30:52:53.6) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 8.7 km apart, less the way flown) | | | |
| Yankee Clipper | First midcourse correction, cutoff (30:52:53.6) | Lunar orbit insertion, ignition (83:25:23.4) | through both places | 0.3 m/s | 3.4 m/s | 284.8 km apart |
| Yankee Clipper | Lunar orbit insertion, ignition (83:25:23.4) | Lunar orbit insertion, cutoff (83:31:15.7) | a burn: smooth from one row to the next | | | |
| Yankee Clipper | Lunar orbit insertion, cutoff (83:31:15.7) | Lunar orbit circularization, ignition (87:48:48.1) | in orbit, 2.0 times round: two halves eased together | not tried (in orbit) |  | 80.5 km apart |
| Yankee Clipper | Lunar orbit circularization, ignition (87:48:48.1) | Lunar orbit circularization, cutoff (87:49:05) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.6 km apart, less the way flown) | | | |
| Yankee Clipper | Lunar orbit circularization, cutoff (87:49:05) | Undocking (107:54:02.3) | in orbit, 10.2 times round: two halves eased together | not tried (in orbit) |  | 13.5 km apart |
| Yankee Clipper | Undocking (107:54:02.3) | Separation, ignition (108:24:36.8) | through both places | 6.0 m/s | 0.9 m/s | 4.3 km apart |
| Yankee Clipper | Separation, ignition (108:24:36.8) | Separation, cutoff (108:24:51.2) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.7 km apart, less the way flown) | | | |
| Yankee Clipper | Separation, cutoff (108:24:51.2) | Command and service module plane change, ignition (119:47:13.2) | in orbit, 5.7 times round: two halves eased together | not tried (in orbit) |  | 7.3 km apart |
| Yankee Clipper | Command and service module plane change, ignition (119:47:13.2) | Command and service module plane change, end of the burn (119:47:31.4) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 1.0 km apart, less the way flown) | | | |
| Yankee Clipper | Command and service module plane change, end of the burn (119:47:31.4) | Docking (145:36:20.2) | in orbit, 13.0 times round: two halves eased together | not tried (in orbit) |  | 82.3 km apart |
| Yankee Clipper | Docking (145:36:20.2) | Command and service module/ascent stage separation (148:04:30.9) | in orbit, 1.2 times round: two halves eased together | not tried (in orbit) |  | 5.7 km apart |
| Yankee Clipper | Command and service module/ascent stage separation (148:04:30.9) | Plane change, ignition (159:04:45.5) | in orbit, 5.6 times round: two halves eased together | not tried (in orbit) |  | 18.0 km apart |
| Yankee Clipper | Plane change, ignition (159:04:45.5) | Plane change, cutoff (159:05:04.8) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 1.2 km apart, less the way flown) | | | |
| Yankee Clipper | Plane change, cutoff (159:05:04.8) | Transearth injection, ignition (172:27:16.8) | in orbit, 6.8 times round: two halves eased together | not tried (in orbit) |  | 26.2 km apart |
| Yankee Clipper | Transearth injection, ignition (172:27:16.8) | Transearth injection, cutoff (172:29:27.1) | a burn: smooth from one row to the next | | | |
| Yankee Clipper | Transearth injection, cutoff (172:29:27.1) | Second midcourse correction, ignition (188:27:15.8) | through both places | 5.1 m/s | 0.4 m/s | 112.6 km apart |
| Yankee Clipper | Second midcourse correction, ignition (188:27:15.8) | Second midcourse correction, cutoff (188:27:20.2) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 10.0 km apart, less the way flown) | | | |
| Yankee Clipper | Second midcourse correction, cutoff (188:27:20.2) | Third midcourse correction, ignition (241:21:59.7) | through both places | 0.3 m/s | 4.1 m/s | 329.2 km apart |
| Yankee Clipper | Third midcourse correction, ignition (241:21:59.7) | Third midcourse correction, cutoff (241:22:05.4) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 4.3 km apart, less the way flown) | | | |
| Yankee Clipper | Third midcourse correction, cutoff (241:22:05.4) | Command module/service module separation (244:07:20.1) | through both places | 5.6 m/s | 26.2 m/s | 135.4 km apart |
| Yankee Clipper | Command module/service module separation (244:07:20.1) | Entry interface (400,000 feet) (244:22:19.1) | two halves eased together | 23.9 m/s | 30.5 m/s | 25.9 km apart |
| Yankee Clipper | Entry interface (400,000 feet) | Drogue parachutes | falling through the air, steered over its splashdown place: down to 55 km after 90 s, up again to 59 km, and the drogues at 7.3 km; slowed by up to 6.57 g | | | |
| Yankee Clipper | Drogue parachutes | Main parachutes | straight down on the two drogue parachutes, opened 24,000 feet up | | | |
| Yankee Clipper | Main parachutes | Splashdown | straight down on the main parachutes, opened 11,000 feet up, to the splashdown: 10.0 m/s at the sea | | | |
| Intrepid | Undocking (107:54:02.3) | Descent orbit insertion, ignition (109:23:39.9) | through both places | 6.1 m/s | 2.0 m/s | 11.4 km apart |
| Intrepid | Descent orbit insertion, ignition (109:23:39.9) | Descent orbit insertion, cutoff (109:24:08.9) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.0 km apart, less the way flown) | | | |
| Intrepid | Descent orbit insertion, cutoff (109:24:08.9) | Powered descent initiation (110:20:38.1) | through both places | 9.2 m/s | 9.8 m/s | 0.7 km apart |
| Intrepid | Powered descent initiation | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |
| Intrepid's ascent stage | Lift-off | Ascent stage in orbit | the lift-off: from its landing place, smooth and over the turning Moon | | | |
| Intrepid's ascent stage | Ascent stage in orbit (142:10:59.9) | Coelliptic sequence initiation, ignition (143:01:51) | through both places | 1.3 m/s | 1.2 m/s | 0.1 km apart |
| Intrepid's ascent stage | Coelliptic sequence initiation, ignition (143:01:51) | Coelliptic sequence initiation, cutoff (143:02:32.1) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.5 km apart, less the way flown) | | | |
| Intrepid's ascent stage | Coelliptic sequence initiation, cutoff (143:02:32.1) | Terminal phase initiation (144:36:26) | through both places | 5.8 m/s | 11.6 m/s | 5.9 km apart |
| Intrepid's ascent stage | Terminal phase initiation (144:36:26) | Docking (145:36:20.2) | through both places | 11.5 m/s | 11.8 m/s | 37.7 km apart |
| Intrepid's ascent stage | Ascent stage jettison (147:59:32) | Ascent stage deorbit, ignition (149:28:14.8) | through both places | 0.7 m/s | 2.4 m/s | 7.8 km apart |
| Intrepid's ascent stage | Ascent stage deorbit, ignition (149:28:14.8) | Ascent stage deorbit, cutoff (149:29:36.9) | a burn: smooth from one row to the next | | | |
| Intrepid's ascent stage | Ascent stage deorbit, cutoff | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |

The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at 244:30:39.7, slowed by at most 6.57 g, as printed. The main parachutes open at 244:31:30.2, 11,000 feet up; there it sinks straight down. Its weight, 12,275.5 pounds, and its lift over drag, 0.309, are as printed. Sources: the drogues and the main parachutes: NASA SP-4029, Apollo 12 timeline; the weight at the entry, the lift over drag and the most g: NASA SP-4029 (Selected Mission Weights; Entry, Splashdown, and Recovery); the heights, 24,000 and 11,000 feet: NASA, 60 Years Ago: Apollo Parachute Development and Testing.

Rows not used, and how far the path passes from them:

- Earth parking orbit insertion (0:11:43.91), Yankee Clipper: 0.0 km
- Translunar injection (2:53:14), Yankee Clipper: 104.7 km

**The launch and the parking orbit are not in the mission report's table.** They are from NASA's Saturn V flight evaluation report AS-507 (MPR-SAT-FE-70-1): https://www.ibiblio.org/apollo/Documents/lvfea-AS507-Apollo12.pdf . From the pad to the first stage's separation, and between the separations and the insertion, the path is a smooth curve; the second stage's center engine cutoff, which it does not use, was printed 3 to 5 km lower than the curve.
**In the parking orbit** the third stage's hydrogen tank was vented backward all the time, to keep the fuel settled for the restart. That small push is in the path: without it the stage arrives at the next printed place about a hundred km too early.
**The first plane change** has an ignition row only: its end is the ignition coasted for the burn's 18.2 s, with the report's 349.9 ft/s added across the orbit.

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Report" is the Apollo 12 Mission Report (MSC-01855), whose times are from range zero, 16:22:00 G.m.t.
on November 14, 1969 (Table 5-I, PDF page 59); "SP-4029" is NASA's Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_12a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1969-11-14 16:22:01 | Range zero 16:22:00, lift-off 00:00:00.7: Table 5-I; "lightning striking the space vehicle at 36.5 seconds and 52 seconds": report, section 2; "the first Saturn vehicle launched in the rain": AS-507, PDF page 194. The path starts at lift-off, at Launch Complex 39A. |
| Toward the Moon | 1969-11-14 19:09:23 | S-IVB second ignition 10,042.7 s (2:47:22.7): AS-507, Table 10-3, PDF page 149; over 2.1 N, 177.1 W (the Pacific); cutoff 2:53:03.9. AS-507 is NASA's Saturn V flight evaluation report, https://www.ibiblio.org/apollo/Documents/lvfea-AS507-Apollo12.pdf . |
| Into orbit | 1969-11-18 03:47:23 | Lunar orbit insertion ignition 83:25:23.4 at 175.61 E on the Moon (its far side): Table 5-III; 352.3 s: Table 5-VI. |
| Intrepid undocks | 1969-11-19 04:16:03 | Undocking 107:54:02.3: Table 5-III; the event is at the start of Intrepid's path, 0.7 s later. |
| The way down | 1969-11-19 06:42:38 | Powered descent initiation 110:20:38.1: Tables 5-III and 5-VI; "achieve a precision landing near the Surveyor III spacecraft": report, section 2. |
| Landing | 1969-11-19 06:54:36.2 | Landing 110:32:36.2: Table 5-III; "The Apollo 12 landing point was 535 feet from the Surveyor III", "which had landed on April 20, 1967": report, section 2. Intrepid's place is LRO's: 3.01280 S, 23.42190 W (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A12_LM). |
| First step | 1969-11-19 11:44:22 | "He was on the lunar surface at 115:22:22": SP-4029. |
| Lift-off | 1969-11-20 14:25:48 | Lunar lift-off 142:03:47.8 ("142:03:47.78": SP-4029). 31.5 hours after the landing. |
| Docking | 1969-11-20 17:58:20 | Docking 145:36:20.2: Table 5-III. |
| Impact on the Moon | 1969-11-20 22:17:15 | Ascent stage impact 149:55:16.4 at 3.94 S, 21.20 W: Table 5-III; 73 km from LRO's place of Intrepid. SP-4029 gives 149:55:17.7 at 3.42 S, 19.67 W, Apollo 14's impact point (scientific-inconsistencies.md, 100). The event is a second before the path ends. |
| Toward home | 1969-11-21 20:49:17 | Transearth injection ignition 172:27:16.8 at 170.25 W (the far side), cutoff 172:29:27.1: Table 5-III; "45 lunar orbits lasting 88 hours 58 minutes 11.52 seconds": SP-4029. Yankee Clipper's path goes 44.85 times round the Moon from the insertion's ignition to this burn's end. |
| Into the air | 1969-11-24 20:44:19 | Entry interface 244:22:19.1 at 36,116 ft/s (11.0 km/s): Table 5-IX; landing 244:36:25 (Table 5-I), "20:58:25 GMT" (SP-4029), at "15 degrees 52 minutes south latitude and 165 degrees 10 minutes west longitude" by the onboard computer: report, section 2 (SP-4029: 15.78 S, 165.15 W, 10 km away). "U.S.S. Hornet": SP-4029. |
| Home | 1969-11-24 20:58:25 | The landing given in the row above, where the path ends. The clock stops a day later. |
