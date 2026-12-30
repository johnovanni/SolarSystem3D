# Paths of Apollo 15: sources and credits

`apollo15.paths` is made by `tools/missions/build_apollo_paths.py apollo15` from `tools/missions/apollo/apollo15.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 15 Mission Report, chapter 3 (Trajectory), in the Apollo Lunar Surface Journal's web edition (https://apollojournals.org/alsj/a15/a15mr-3.htm).

**Endeavour** (here -915), the command and service module, with Alfred Worden: from the launch on July 26, 1971,
to the splashdown on August 7. **Falcon** (-915500), the lunar module, with David Scott and James Irwin, from its separation to its landing at Hadley Rille,
where its descent stage stays. **Falcon's ascent stage** (-915510), from its lift-off to its docking with Endeavour, and from its jettison to its impact on the Moon.

**All of it is calculated (dashed),** but Endeavour where it was tracked (solid): NAIF's apollo15-1.bsp (https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/spk/), Endeavour in lunar orbit as fitted to its tracking by A. Konopliv (JPL) for M. Davies (RAND), 1971-07-30 01:00 to 08-01 14:30 UTC, but for half an hour from 20:00 on July 30. There the tracked path is taken as it is, and the coasts on either side are aimed
at its ends, through both places, so that they join it exactly. Elsewhere, between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Endeavour | S-IC/S-II separation | Earth | 0:02:41.20 | 28.748 N | 79.661 W | 37.9 | 9,062.3 | 21.021 | 82.144 | NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2), Table 4-3, PDF page 53 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| Endeavour | S-II/S-IVB separation | Earth | 0:09:10.10 | 29.843 N | 63.922 W | 95.2 | 22,962.6 | 0.047 | 89.9 | NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2), Table 4-3, PDF page 53 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | yes |
| Endeavour | Earth parking orbit insertion | Earth | 0:11:44.67 | 29.365 N | 53.081 W | 93.2 | 25,602.7 | 0.015 | 95.531 | NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2), Table 4-4, PDF page 54 | page image, read by eye 2026-12-22; km and n mi, m/s and ft/s, and actual and nominal agree | no: the same moment is used along the guidance axes, to the meter |
| Endeavour | Earth parking orbit insertion (guidance axes) | Earth | 0:11:44.67 | | | | | | | NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2), Table 9-2, PDF page 136 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| Endeavour | S-IVB restart preparation (Time Base 6) | Earth | 2:40:24.90 | | | | | | | NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2), Table 9-2, PDF page 136 | page image, read by eye 2026-12-22; m and ft, and the printed distance, speed and path angle, agree | yes |
| Endeavour | S-IVB second ignition | Earth | 2:50:02.90 | | | | | | | NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2), Table 2-2, PDF page 37 | the time (second ignition, STDV open) read from the page image; the place followed on from the row before under gravity alone | yes |
| Endeavour | S-IVB second cutoff | Earth | 2:55:53.60 | | | | | | | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | ten seconds before the translunar injection, which the reports count from the cutoff so; the place followed back from it under gravity alone | yes |
| Endeavour | Translunar injection | Earth | 2:56:03.6 | 24.97 N | 142.13 W | 173.0 | 35,582.6 | 7.48 | 73.19 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Command and service module/S-IVB separation | Earth | 3:22:27.2 | 19.96 N | 62.50 W | 4,028.0 | 24,587.0 | 46.01 | 112.49 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Docking (with Falcon, on the S-IVB) | Earth | 3:33:49.5 | 12.22 N | 54.22 W | 5,985.4 | 21,811.0 | 51.66 | 115.86 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | no: its latitude is printed 12.22 N; followed from the separation 11 minutes before, or back from the ejection, the craft is at 15.14 N then, and the row's other figures agree with that (height within 0.5 n mi, speed within 0.4 ft/s, path angle within 0.01 degree) |
| Endeavour | Command and service module/lunar module ejection from S-IVB | Earth | 4:18:01.2 | 5.61 N | 46.87 W | 12,826.9 | 16,402.2 | 61.45 | 119.2 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | First midcourse correction, ignition | Earth | 28:40:21.9 | 13.36 S | 19.17 W | 114,783.2 | 4,849.8 | 77.22 | 116.83 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | First midcourse correction, cutoff | Earth | 28:40:22.7 | 13.36 S | 19.18 W | 114,784.0 | 4,845.6 | 77.18 | 116.76 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Second midcourse correction, ignition | Moon | 73:31:14.8 | 0.94 S | 55.4 W | 12,618.4 | 3,963.1 | -81.08 | -139.68 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Second midcourse correction, cutoff | Moon | 73:31:15.7 | 0.95 S | 55.4 W | 12,617.7 | 3,966.8 | -81.1 | -140.0 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Scientific instrument module door jettison | Moon | 74:06:47.1 | 1.46 S | 56.65 W | 11,235.3 | 4,026.3 | -80.2 | -139.94 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Lunar orbit insertion, ignition | Moon | 78:31:46.7 | 27.79 S | 172.05 W | 86.7 | 8,188.6 | -8.93 | -54.45 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Lunar orbit insertion, cutoff | Moon | 78:38:25.1 | 21.03 S | 160.08 E | 74.1 | 5,407.5 | 2.17 | -50.45 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Descent orbit insertion, ignition | Moon | 82:39:49.1 | 25.26 S | 149.77 W | 55.3 | 5,491.7 | 0.0 | -81.54 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Descent orbit insertion, cutoff | Moon | 82:40:13.6 | 25.37 S | 151.07 W | 54.9 | 5,285.0 | 0.02 | -80.95 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Descent orbit insertion trim, ignition | Moon | 95:56:44.7 | 25.10 S | 155.32 W | 56.4 | 5,276.9 | 0.23 | -83.23 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | no: inside NAIF's tracked days: the tracked path is used, and the path's distance from the row is a check of the row |
| Endeavour | Descent orbit insertion trim, cutoff | Moon | 95:57:15.1 | 19.58 S | 143.20 E | 50.1 | 5,314.8 | -1.08 | -48.85 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | no: inside NAIF's tracked days: the tracked path is used, and the path's distance from the row is a check of the row; printed 61 degrees of longitude from the ignition 30 seconds before |
| Endeavour, Falcon | Command and service module/lunar module separation | Moon | 100:39:16.2 | 23.49 N | 33.58 E | 7.4 | 5,553.6 | -0.53 | -86.48 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | no: inside NAIF's tracked days: the tracked path is used, and the path's distance from the row is a check of the row; Falcon starts from where Endeavour's tracked path is then |
| Falcon | Separation (from Endeavour) | Moon | 100:39:16.2 | | | | | | | Table 3-I: lunar module undocking and separation 100:39:16 | the printed row is not used: Falcon starts where Endeavour's tracked path is then | yes |
| Endeavour | Command and service module circularization, ignition | Moon | 101:38:59.0 | 25.03 S | 157.78 W | 57.1 | 5,276.5 | 0.32 | -83.6 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | no: inside NAIF's tracked days: the tracked path is used, and the path's distance from the row is a check of the row |
| Endeavour | Command and service module circularization, cutoff | Moon | 101:39:02.7 | 24.56 N | 26.56 E | 55.8 | 5,352.3 | -0.36 | -92.95 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | no: inside NAIF's tracked days: the tracked path is used, and the path's distance from the row is a check of the row; printed half way round the Moon from the ignition 3.7 seconds before |
| Falcon | Powered descent initiation | Moon | 104:30:09.4 | 24.83 N | 22.50 E | 5.8 | 5,560.2 | -0.4 | -94.8 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Command and service module plane change, ignition | Moon | 165:11:32.7 | 14.42 S | 96.94 E | 61.8 | 5,318.1 | 0.2 | -45.52 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Command and service module plane change, cutoff | Moon | 165:11:51.0 | 14.04 S | 96.00 E | 62.0 | 5,318.8 | 0.01 | -41.83 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Ascent (Endeavour's place, it seems) | Moon | 171:37:23.2 | 28.68 N | 16.04 W | 54.8 | 5,357.1 | 0.32 | -100.33 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times; the row of the ascent, but its height (54.8 miles) and speed are of Endeavour's orbit, not of Falcon on the ground: taken as Endeavour's | no: Endeavour's orbit would have to change by 32.3 m/s to pass through it from the plane change, and arrive 51.4 m/s off its printed speed (two halves 298.5 km apart): over the limits, so neither Endeavour's place nor Falcon's |
| Falcon's ascent stage | Ascent stage in orbit | Moon | 171:44:34.2 | | | | | | | Table 3-V: ascent 171:37:23.2, firing time 431 s | no row: the place and speed followed back from terminal phase initiation, under gravity | yes |
| Falcon's ascent stage | Terminal phase initiation | Moon | 172:29:40.0 | 18.02 S | 150.83 W | 34.2 | 5,368.8 | 0.11 | -122.4 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Docking | Moon | 173:36:25.5 | 25.51 N | 5.35 E | 57.0 | 5,345.8 | -0.33 | -77.43 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Falcon's ascent stage | Docking (at Endeavour) | Moon | 173:36:25.5 | | | | | | | Table 3-III: docking 173:36:25.5 | the ascent stage docks where Endeavour's path is then | yes |
| Endeavour, Falcon's ascent stage | Lunar module jettison | Moon | 179:30:01.4 | 24.13 N | 7.89 E | 57.5 | 5,342.1 | -0.39 | -71.87 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Falcon's ascent stage | Lunar module ascent stage deorbit, ignition | Moon | 181:04:19.8 | 7.08 S | 74.19 E | 61.5 | 5,318.9 | 0.01 | -40.91 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Falcon's ascent stage | Lunar module ascent stage deorbit, cutoff | Moon | 181:05:42.8 | 5.18 S | 70.37 E | 61.8 | 5,196.0 | -1.72 | -40.53 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Falcon's ascent stage | Lunar module ascent stage impact | Moon | 181:29:37.0 | 26.20 N | 0.28 E | -0.3 | 5,561.8 | -3.26 | -78.09 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Shaping maneuver, ignition | Moon | 221:20:48.0 | 23.21 N | 87.71 W | 53.6 | 5,362.9 | -0.34 | -131.63 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Shaping maneuver, cutoff | Moon | 221:20:51.4 | 23.15 N | 87.90 W | 53.7 | 5,379.2 | 1.34 | -131.71 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Subsatellite launch | Moon | 222:39:29.1 | 0.08 N | 40.23 E | 62.6 | 5,331.9 | -0.6 | -41.78 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times; printed 40.23 W, taken as E: followed back from the transearth ignition the craft is at 40.11 E then, and followed on from the shaping maneuver at 43.27 E; at 40.23 W it would be 80 degrees away | yes |
| Endeavour | Transearth injection, ignition | Moon | 223:48:45.8 | 14.34 S | 167.97 W | 67.6 | 5,305.9 | 0.52 | -128.9 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Transearth injection, cutoff | Moon | 223:51:06.8 | 18.30 S | 176.32 W | 71.8 | 8,272.4 | 4.43 | -129.08 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Third midcourse correction, ignition | Earth | 291:56:49.9 | 38.43 S | 102.64 E | 25,190.3 | 11,994.6 | -68.47 | 103.11 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Third midcourse correction, cutoff | Earth | 291:57:12.2 | 38.44 S | 102.58 E | 25,149.3 | 12,002.4 | -68.49 | 103.09 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Command module/service module separation | Earth | 294:43:55.2 | 23.85 S | 139.91 E | 1,951.8 | 29,001.7 | -36.44 | 56.65 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times | yes |
| Endeavour | Entry | Earth | 294:58:54.7 | 14.23 N | 175.02 W | 65.9 | 36,096.4 | -6.51 | 52.06 | Table 3-III, ALSJ's web edition of the report's chapter 3 (a15mr003.gif) | the table's picture on the web page (a15mr003.gif, 750 by 1036), read by eye enlarged 2.2 times; the heading's first figure is damaged ("?2.06"): 52.06 is where the coast from the separation arrives (see the notes) | yes |

The rows along the rocket's guidance axes (PACSS-13), from Earth's center: x up at the launch pad, z level toward 80.088 degrees east of north, y = z cross x, held still in space from -16.94 s (AS-510: the flight azimuth and the guidance reference release). Places in m, speeds in m/s:

| Event | x | y | z | Speed x | Speed y | Speed z |
|---|---|---|---|---|---|---|
| Earth parking orbit insertion (guidance axes) (0:11:44.67) | 5,849,555.2 | 58,757.4 | 2,936,888.9 | -3,499.89 | 38.95 | 6,974.72 |
| S-IVB restart preparation (Time Base 6) (2:40:24.90) | 676,024.7 | -96,101.1 | -6,516,395.7 | 7,763.27 | 36.72 | 800.72 |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Endeavour | Lift-off | S-IC/S-II separation | the launch: from the pad, smooth and over the turning Earth | | | |
| Endeavour | S-IC/S-II separation (0:02:41.20) | S-II/S-IVB separation (0:09:10.10) | a burn: smooth from one row to the next | | | |
| Endeavour | S-II/S-IVB separation (0:09:10.10) | Earth parking orbit insertion (guidance axes) (0:11:44.67) | a burn: smooth from one row to the next | | | |
| Endeavour | Earth parking orbit insertion (guidance axes) (0:11:44.67) | S-IVB restart preparation (Time Base 6) (2:40:24.90) | in the parking orbit, 1.7 times round: gravity and a steady push of 0.89 mm/s2 from the vent, arriving 1.8 km and 2.3 m/s from the row (104 km under gravity alone); two halves eased together |  |  | 37.8 km apart |
| Endeavour | S-IVB restart preparation (Time Base 6) (2:40:24.90) | S-IVB second ignition (2:50:02.90) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| Endeavour | S-IVB second ignition (2:50:02.90) | S-IVB second cutoff (2:55:53.60) | a burn: smooth from one row to the next | | | |
| Endeavour | S-IVB second cutoff (2:55:53.60) | Translunar injection (2:56:03.6) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| Endeavour | Translunar injection (2:56:03.6) | Command and service module/S-IVB separation (3:22:27.2) | through both places | 27.1 m/s | 11.0 m/s | 27.9 km apart |
| Endeavour | Command and service module/S-IVB separation (3:22:27.2) | Command and service module/lunar module ejection from S-IVB (4:18:01.2) | through both places | 7.9 m/s | 1.2 m/s | 14.3 km apart |
| Endeavour | Command and service module/lunar module ejection from S-IVB (4:18:01.2) | First midcourse correction, ignition (28:40:21.9) | through both places | 9.5 m/s | 0.6 m/s | 346.2 km apart |
| Endeavour | First midcourse correction, ignition (28:40:21.9) | First midcourse correction, cutoff (28:40:22.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 25.0 km apart, less the way flown) | | | |
| Endeavour | First midcourse correction, cutoff (28:40:22.7) | Second midcourse correction, ignition (73:31:14.8) | through both places | 4.3 m/s | 2.5 m/s | 527.0 km apart |
| Endeavour | Second midcourse correction, ignition (73:31:14.8) | Second midcourse correction, cutoff (73:31:15.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 4.3 km apart, less the way flown) | | | |
| Endeavour | Second midcourse correction, cutoff (73:31:15.7) | Scientific instrument module door jettison (74:06:47.1) | through both places | 9.1 m/s | 9.2 m/s | 19.5 km apart |
| Endeavour | Scientific instrument module door jettison (74:06:47.1) | Lunar orbit insertion, ignition (78:31:46.7) | through both places | 0.2 m/s | 4.1 m/s | 22.3 km apart |
| Endeavour | Lunar orbit insertion, ignition (78:31:46.7) | Lunar orbit insertion, cutoff (78:38:25.1) | a burn: smooth from one row to the next | | | |
| Endeavour | Lunar orbit insertion, cutoff (78:38:25.1) | Descent orbit insertion, ignition (82:39:49.1) | in orbit, 1.9 times round: two halves eased together | not tried (in orbit) |  | 60.3 km apart |
| Endeavour | Descent orbit insertion, ignition (82:39:49.1) | Descent orbit insertion, cutoff (82:40:13.6) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.5 km apart, less the way flown) | | | |
| Endeavour | Descent orbit insertion, cutoff (82:40:13.6) | tracked from 1971-07-30 01:00 UTC | through both places | 1.8 m/s | 2.5 m/s | 4.9 km apart |
| Endeavour | tracked from 1971-07-30 01:00 UTC | Circularization, ignition (101:38:59.0) | tracked: NAIF's apollo15-1.bsp (https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/spk/), Endeavour in lunar orbit as fitted to its tracking by A. Konopliv (JPL) for M. Davies (RAND), 1971-07-30 01:00 to 08-01 14:30 UTC, but for half an hour from 20:00 on July 30 | | | |
| Endeavour | Circularization, ignition (101:38:59.0) | tracked from 1971-07-30 20:30 UTC | through both places | 21.0 m/s | 2.1 m/s | 92.0 km apart |
| Endeavour | tracked from 1971-07-30 20:30 UTC | to 1971-08-01 14:29 UTC | tracked: NAIF's apollo15-1.bsp (https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/spk/), Endeavour in lunar orbit as fitted to its tracking by A. Konopliv (JPL) for M. Davies (RAND), 1971-07-30 01:00 to 08-01 14:30 UTC, but for half an hour from 20:00 on July 30 | | | |
| Endeavour | to 1971-08-01 14:29 UTC | Command and service module plane change, ignition (165:11:32.7) | in orbit, 10.3 times round: two halves eased together | not tried (in orbit) |  | 24.5 km apart |
| Endeavour | Command and service module plane change, ignition (165:11:32.7) | Command and service module plane change, cutoff (165:11:51.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.3 km apart, less the way flown) | | | |
| Endeavour | Command and service module plane change, cutoff (165:11:51.0) | Docking (173:36:25.5) | in orbit, 4.3 times round: two halves eased together | not tried (in orbit) |  | 35.5 km apart |
| Endeavour | Docking (173:36:25.5) | Lunar module jettison (179:30:01.4) | in orbit, 3.0 times round: two halves eased together | not tried (in orbit) |  | 15.0 km apart |
| Endeavour | Lunar module jettison (179:30:01.4) | Shaping maneuver, ignition (221:20:48.0) | in orbit, 21.2 times round: two halves eased together | not tried (in orbit) |  | 38.5 km apart |
| Endeavour | Shaping maneuver, ignition (221:20:48.0) | Shaping maneuver, cutoff (221:20:51.4) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.4 km apart, less the way flown) | | | |
| Endeavour | Shaping maneuver, cutoff (221:20:51.4) | Subsatellite launch (222:39:29.1) | through both places | 29.0 m/s | 1.7 m/s | 102.7 km apart |
| Endeavour | Subsatellite launch (222:39:29.1) | Transearth injection, ignition (223:48:45.8) | through both places | 1.7 m/s | 3.7 m/s | 3.1 km apart |
| Endeavour | Transearth injection, ignition (223:48:45.8) | Transearth injection, cutoff (223:51:06.8) | a burn: smooth from one row to the next | | | |
| Endeavour | Transearth injection, cutoff (223:51:06.8) | Third midcourse correction, ignition (291:56:49.9) | through both places | 9.1 m/s | 2.8 m/s | 632.3 km apart |
| Endeavour | Third midcourse correction, ignition (291:56:49.9) | Third midcourse correction, cutoff (291:57:12.2) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 5.6 km apart, less the way flown) | | | |
| Endeavour | Third midcourse correction, cutoff (291:57:12.2) | Command module/service module separation (294:43:55.2) | through both places | 3.8 m/s | 9.2 m/s | 54.9 km apart |
| Endeavour | Command module/service module separation (294:43:55.2) | Entry (294:58:54.7) | through both places | 13.5 m/s | 24.9 m/s | 16.5 km apart |
| Endeavour | Entry | Splashdown | the way down: smooth and over the turning Earth, to the splashdown | | | |
| Falcon | Separation (from Endeavour) (100:39:16.2) | Powered descent initiation (104:30:09.4) | in orbit, 2.0 times round: two halves eased together | not tried (in orbit) |  | 14.5 km apart |
| Falcon | Powered descent initiation | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |
| Falcon's ascent stage | Lift-off | Ascent stage in orbit | the lift-off: from its landing place, smooth and over the turning Moon | | | |
| Falcon's ascent stage | Ascent stage in orbit (171:44:34.2) | Terminal phase initiation (172:29:40.0) | through both places | 0.0 m/s | 0.0 m/s | 0.0 km apart |
| Falcon's ascent stage | Terminal phase initiation (172:29:40.0) | Docking (at Endeavour) (173:36:25.5) | two halves eased together | 34.3 m/s | 21.0 m/s | 170.4 km apart |
| Falcon's ascent stage | Lunar module jettison (179:30:01.4) | Lunar module ascent stage deorbit, ignition (181:04:19.8) | through both places | 6.2 m/s | 1.5 m/s | 5.0 km apart |
| Falcon's ascent stage | Lunar module ascent stage deorbit, ignition (181:04:19.8) | Lunar module ascent stage deorbit, cutoff (181:05:42.8) | a burn: smooth from one row to the next | | | |
| Falcon's ascent stage | Lunar module ascent stage deorbit, cutoff (181:05:42.8) | Lunar module ascent stage impact (181:29:37.0) | through both places | 3.5 m/s | 9.4 m/s | 8.9 km apart |

Rows not used, and how far the path passes from them:

- Earth parking orbit insertion (0:11:44.67), Endeavour: 0.1 km
- Docking (with Falcon, on the S-IVB) (3:33:49.5), Endeavour: 896.1 km
- Descent orbit insertion trim, ignition (95:56:44.7), Endeavour: 2.3 km
- Descent orbit insertion trim, cutoff (95:57:15.1), Endeavour: 1,704.9 km
- Command and service module/lunar module separation (100:39:16.2), Endeavour: 5.1 km
- Command and service module/lunar module separation (100:39:16.2), Falcon: 5.1 km
- Command and service module circularization, ignition (101:38:59.0), Endeavour: 2.0 km
- Command and service module circularization, cutoff (101:39:02.7), Endeavour: 3,688.7 km
- Ascent (Endeavour's place, it seems) (171:37:23.2), Endeavour: 693.4 km

**The launch and the parking orbit are not in the mission report's table.** They are from NASA's Saturn V flight evaluation report AS-510 (MPR-SAT-FE-71-2): https://www.ibiblio.org/apollo/Documents/lvfea-AS510-Apollo15.pdf . From the pad to the first stage's separation, and between the separations and the insertion, the path is a smooth curve; the second stage's center engine cutoff, which it does not use, was printed 3 to 5 km lower than the curve.
**In the parking orbit** the third stage's hydrogen tank was vented backward all the time, to keep the fuel settled for the restart. That small push is in the path: without it the stage arrives at the next printed place about a hundred km too early.
**Two days are tracked:** NAIF's apollo15-1.bsp, the only tracked path of an Apollo craft that was published, gives Endeavour from 1971-07-30 01:00 to 08-01 14:30 UTC (but for half an hour). There it is taken as it is, solid; the rows inside those days are not used, and how far the path passes from them is a check of the report.
**The entry's heading** is printed with its first figure damaged ("?2.06"). Followed from the separation 15 minutes before, the craft arrives at the entry's place 18.5 m/s from the printed speed with 52.06; with 32.06, 72.06 or 92.06 it would be 3,813, 3,780 or 7,462 m/s off. It is read as 52.06.
**The docking on the S-IVB** (3:33:49.5) is not used: its latitude is printed 12.22 N, but the rows either side put the craft at 15.14 N then, and its other figures agree with them.
**The ascent row** (171:37:23.2) is printed 54.8 miles up at 5,357.1 ft/s, Endeavour's orbit rather than Falcon on the ground, but it does not fit Endeavour's orbit within the limits either: it is not used.
**NAIF's file and the circularization:** the file's first part (July 30, 01:00 to 20:00 UTC) coasts on through Endeavour's circularization at 19:12:59 UTC as if it had not happened; its second part (from 20:30) is where the burn took it. The file is used up to the ignition; from there a change of speed of 21.0 m/s, the report's 20.8 m/s, takes the craft to the file's second part, arriving 2.1 m/s from the file's speed.
**The report against the tracking:** the report's rows inside the tracked days are within 2.0 to 5.1 km of the file (the trim's and the circularization's ignition, and the separation; with heights from 1,740.8 km); the two cutoffs printed half way round the Moon from their ignitions are not.
**The subsatellite launch** is printed at 40.23 W; it is read as 40.23 E, where the rows either side put the craft.

## Event sources

Read on 2026-12-21 and 22. Times are UTC. This part is kept by hand. "Report" is chapter 3 of the Apollo 15 Mission Report in the Apollo Lunar Surface Journal's web edition,
https://apollojournals.org/alsj/a15/a15mr-3.htm , whose tables are pictures (a15mr001.jpg, Table 3-I; a15mr003.gif, Table 3-III; a15mr005.jpg, Table 3-V), with times from
range zero, 13:34:00 G.m.t. on July 26, 1971; "SP-4029" is NASA's Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_15a_Summary.htm ;
"NAIF" is https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/spk/apollo15-1.bsp and its notes, apollo15-1.cmt.

| Event | In the app | Page |
|---|---|---|
| Launch | 1971-07-26 13:34:01 | Range zero 13:34:00, lift-off 00:00:00.6: Table 3-I. The car is the Lunar Roving Vehicle, the first of three. The path starts at lift-off, at Launch Complex 39A. |
| Toward the Moon | 1971-07-26 16:24:03 | S-IVB second ignition 10,202.9 s (2:50:02.9): AS-510, Table 2-2, PDF page 37; over 14.1 N, 168.9 W (the Pacific). AS-510 is NASA's Saturn V flight evaluation report, https://www.ibiblio.org/apollo/Documents/lvfea-AS510-Apollo15.pdf . |
| Into orbit | 1971-07-29 20:05:47 | Lunar orbit insertion ignition 78:31:46.7 at 172.05 W on the Moon (its far side), 398.4 s: Tables 3-III and 3-V. |
| A lower orbit | 1971-07-30 00:13:49 | Descent orbit insertion 82:39:49.1, service propulsion, to 58.5 by 9.6 miles (18 km): Table 3-V and the report's text; both craft docked. |
| Tracked | 1971-07-30 01:00 | NAIF: the file begins at 1971 JUL 30 01:00:41.672 ET, 01:00 UTC; Konopliv's fit, made for M. Davies (RAND). It is used up to the circularization's ignition, 19:12:59, and again from 20:30 to August 1, 14:30 (APOLLO15-CREDITS.md, notes). |
| Falcon separates | 1971-07-30 18:13:16.5 | Command and service module/lunar module separation 100:39:16.2: Table 3-III; the event is half a second after the start of Falcon's path. |
| The way down | 1971-07-30 22:04:09 | Powered descent initiation 104:30:09.4, firing time 739.2 s: Tables 3-III and 3-V; "the angle of descent to the lunar surface was increased from 14 degrees to 25 degrees": the report, section 3.0. |
| Landing | 1971-07-30 22:16:29 | Lunar landing 104:42:29: Table 3-I. Falcon's place is LRO's: 26.13239 N, 3.63330 E (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A15_LM). The first car on the Moon: the Lunar Roving Vehicle, first carried by Apollo 15 (SP-4029). |
| Lift-off | 1971-08-02 17:11:23.3 | Ascent 171:37:23.2, firing time 431 s: Table 3-V; "17:11:23 GMT": SP-4029. 66 hours 55 minutes after the landing. The event is a tenth of a second after the start of the ascent stage's path. |
| Docking | 1971-08-02 19:10:26 | Docking 173:36:25.5: Table 3-III; SP-4029. |
| Impact on the Moon | 1971-08-03 03:03:36 | Lunar module ascent stage impact 181:29:37.0 at 26.20 N, 0.28 E: Table 3-III; "maneuvered to impact the lunar surface": SP-4029. 91 km from LRO's place of Falcon, along the ground. The event is a second before the path ends. |
| A small satellite | 1971-08-04 20:13:29 | Subsatellite launch 222:39:29.1: Tables 3-I and 3-III; "spring-ejected from the scientific instrument module bay ... during the 74th revolution": SP-4029. |
| Toward home | 1971-08-04 21:22:46 | Transearth injection 223:48:45.8, firing time 141 s: Tables 3-III and 3-V; "74 lunar orbits lasting 145 hours 12 minutes 41.68 seconds": SP-4029. Endeavour's path goes 73.8 times round the Moon from the insertion's ignition to this burn's end. |
| Into the air | 1971-08-07 20:32:55 | Entry 294:58:54.7 at 36,096.4 ft/s (11.0 km/s): Table 3-III; landing 295:11:53.0 at 26.13 N, 158.14 W: Table 3-III, north of Hawaii; "splashdown of the CM in the Pacific Ocean at 20:45:53 GMT ... 5 n mi from the recovery ship U.S.S. Okinawa": SP-4029. |
| Home | 1971-08-07 20:45:53 | The landing given in the row above, where the path ends. The clock stops a day later. |
