# Paths of Apollo 10: sources and credits

`apollo10.paths` is made by `tools/missions/build_apollo_paths.py apollo10` from `tools/missions/apollo/apollo10.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 10 Mission Report, MSC-00126, August 1969 (https://www.ibiblio.org/apollo/Documents/A10_MissionReport.pdf).

**Charlie Brown** (here -910), the command and service module, with Tom Stafford, John Young and Gene Cernan: from the launch on May 18, 1969, to the splashdown on
May 26. **Snoopy** (-910500), the lunar module, from its undocking to its staging, where its descent stage was left in lunar orbit (not tracked; it later fell to the
Moon, by Horizons' notes). **Snoopy's ascent stage** (-910510), from the staging to its docking, and from its jettison into orbit around the Sun.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Charlie Brown | S-IC center engine cutoff | Earth | 0:02:15.2 | 28.75 N | 80.16 W | 23.4 | 6,473 | 22.81 | 76.46 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21; the time is printed 0:01:15.2, read as 0:02:15.2: Boeing's Apollo/Saturn V Postflight Trajectory AS-505 (D5-15560-5, July 1969), Table 3-I, gives the S-IC center engine cutoff at range time 135.16 s, and its Table 3-III the same height (23.43 n mi), speed (6,473.20 ft/s), path angle (22.807) and heading (76.461) as the report's row | yes |
| Charlie Brown | S-IC outboard engine cutoff | Earth | 0:02:41.6 | 28.88 N | 79.71 W | 35.2 | 9,029 | 18.95 | 75.54 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21; the latitude is printed 22.88 N, read as 28.88 N: Boeing's Apollo/Saturn V Postflight Trajectory AS-505 (D5-15560-5, July 1969), Tables 3-I and 3-III, gives this cutoff at 161.63 s with the report's height (35.25 n mi), speed (9,028.58 ft/s), path angle (18.946) and heading (75.538), and 47.06 km further downrange than the center engine cutoff, which on a ground track heading 72 to 76 degrees east of north is 0.10 to 0.13 degree north (28.85 to 28.88 N) and 0.46 to 0.47 degree east (79.69 to 79.70 W; the report prints 79.71 W): the printed 22.88 with its first 2 read as an 8. Worked out from Boeing's ranges, not read from its time history | yes |
| Charlie Brown | S-II inboard engine cutoff | Earth | 0:07:40.6 | 31.12 N | 69.49 W | 96.7 | 18,630 | 1.03 | 79.57 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | S-II outboard engine cutoff | Earth | 0:09:12.6 | 31.92 N | 64.02 W | 101.2 | 22,632 | 0.74 | 82.46 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | S-IVB engine cutoff | Earth | 0:11:43.8 | 32.68 N | 53.29 W | 103.4 | 25,563 | 0.01 | 88.5 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Parking orbit insertion | Earth | 0:11:54 | 32.70 N | 52.53 W | 103.3 | 25,568 | 0.0 | 88.93 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | S-IVB restart preparation | Earth | 2:23:38 | 32.67 S | 92.37 E | 106.3 | 25,568 | 0.03 | 91.79 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21; the time is printed 2:07:09 (7,629 s), read as 2:23:38: Boeing's Apollo/Saturn V Postflight Trajectory AS-505 (D5-15560-5, July 1969), Table 3-I, puts the beginning of the S-IVB restart preparations at range time 8,629.26 s (2:23:49.3), and the parking orbit, followed on from its insertion, passes the printed place at about 2:23:38 (12.7 km from it; 89 km at Boeing's time, 6,946 km at the printed time). The row seems to be of a moment a few seconds before Boeing's event; the second is taken from where the craft was | yes |
| Charlie Brown | S-IVB ignition | Earth | 2:33:27.6 | 25.76 S | 135.54 E | 106.9 | 25,561 | 0.05 | 69.17 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | S-IVB cutoff | Earth | 2:39:10.5 | 14.07 S | 159.13 E | 172.7 | 35,586 | 6.92 | 61.26 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Translunar injection | Earth | 2:39:20.5 | 13.63 S | 159.92 E | 179.9 | 35,563 | 7.38 | 61.06 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Command module/S-IVB separation | Earth | 3:02:42.4 | 23.00 N | 139.35 W | 3,503.3 | 25,556 | 43.93 | 67.47 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Separation maneuver, ignition | Earth | 4:39:09.8 | 31.70 N | 114.86 W | 17,938.5 | 14,220.2 | 65.15 | 91.21 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Separation maneuver, cutoff | Earth | 4:39:12.7 | 31.70 N | 114.87 W | 17,944.7 | 14,203.7 | 65.1 | 91.22 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | First midcourse correction, ignition | Earth | 26:32:56.8 | 26.34 N | 49.82 W | 110,150.2 | 5,094.4 | 77.3 | 108.36 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | First midcourse correction, cutoff | Earth | 26:33:03.9 | 26.34 N | 49.85 W | 110,155.9 | 5,111.0 | 77.8 | 108.92 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Lunar orbit insertion, ignition | Moon | 75:55:54.0 | 1.76 S | 162.68 W | 95.1 | 8,232.3 | -11.7 | -65.71 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Lunar orbit insertion, cutoff | Moon | 76:01:50.1 | 0.19 N | 174.60 E | 61.2 | 5,471.9 | -0.9 | -77.75 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Lunar orbit circularization, ignition | Moon | 80:25:08.1 | 0.55 N | 153.46 E | 60.4 | 5,484.7 | -0.01 | -84.79 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Lunar orbit circularization, cutoff | Moon | 80:25:22.0 | 0.57 N | 152.70 E | 59.3 | 5,348.9 | 0.01 | -85.09 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown, Snoopy | Undocking | Moon | 98:11:57 | 0.52 N | 146.42 E | 58.1 | 5,357.9 | -0.09 | -83.7 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Separation, ignition | Moon | 98:47:17.4 | 0.62 N | 38.37 E | 59.2 | 5,352.2 | 0.15 | -90.84 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Separation, cutoff | Moon | 98:47:25.7 | 0.61 N | 38.00 E | 59.2 | 5,352.1 | 0.15 | -90.84 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy | Descent orbit insertion, ignition | Moon | 99:46:01.6 | 0.66 S | 139.67 W | 61.6 | 5,339.6 | -0.15 | -89.19 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy | Descent orbit insertion, cutoff | Moon | 99:46:28.0 | 0.69 S | 141.12 W | 61.2 | 5,271.2 | -0.03 | -89.13 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy | Phasing maneuver, ignition | Moon | 100:58:25.9 | 0.22 S | 11.19 W | 17.7 | 5,512.4 | 1.19 | -91.09 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy | Phasing maneuver, cutoff | Moon | 100:59:05.9 | 0.34 S | 13.67 W | 19.0 | 5,672.9 | 1.88 | -91.05 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy, Snoopy's ascent stage | Staging | Moon | 102:45:16.9 | 0.82 N | 51.23 E | 31.4 | 5,605.6 | -3.06 | -90.75 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Ascent orbit insertion, ignition | Moon | 102:55:02.1 | 0.30 N | 19.58 E | 11.6 | 5,705.2 | -0.78 | -91.06 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Ascent orbit insertion, cutoff | Moon | 102:55:17.6 | 0.29 N | 18.72 E | 11.7 | 5,520.6 | 0.49 | -91.06 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Coelliptic sequence initiation, ignition | Moon | 103:45:55.3 | 0.64 S | 141.57 W | 44.7 | 5,335.5 | -0.16 | -89.1 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Coelliptic sequence initiation, cutoff | Moon | 103:46:22.6 | 0.58 S | 143.13 W | 44.6 | 5,381.7 | -0.19 | -89.08 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Constant differential height, ignition | Moon | 104:43:53.3 | 0.59 N | 36.98 E | 44.3 | 5,394.7 | 0.2 | -90.91 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Constant differential height, cutoff | Moon | 104:43:55.0 | 0.59 N | 36.89 E | 43.8 | 5,394.9 | 0.17 | -90.92 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Terminal phase initiation, ignition | Moon | 105:22:55.6 | 1.08 S | 84.16 W | 48.4 | 5,369.2 | -0.02 | -90.04 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Terminal phase initiation, cutoff | Moon | 105:23:12.1 | 1.09 S | 85.63 W | 47.0 | 5,396.7 | -0.1 | -90.34 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown, Snoopy's ascent stage | Docking | Moon | 106:22:02 | 1.12 N | 94.03 E | 54.7 | 5,365.9 | 0.03 | -89.7 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Ascent stage jettison | Moon | 108:24:36 | | | | | | | Table 3-I, PDF page 15 (report page 3-4) | page image; the place and speed are the command module's then, from its path | yes |
| Charlie Brown | Final separation, ignition | Moon | 108:43:23.3 | 0.68 N | 23.27 E | 57.3 | 5,352.3 | 0.21 | -90.95 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Final separation, cutoff | Moon | 108:43:29.9 | 0.67 N | 22.94 E | 57.6 | 5,352.1 | 0.21 | -90.95 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Ascent engine firing to depletion, ignition | Moon | 108:52:05.5 | 0.18 N | 3.23 W | 59.1 | 5,343.0 | 0.21 | -91.15 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Snoopy's ascent stage | Ascent engine firing to depletion, cutoff | Moon | 108:56:14.5 | 0.44 N | 20.22 W | 89.7 | 9,056.4 | 11.63 | -90.81 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Transearth injection, ignition | Moon | 137:36:28.9 | 0.34 N | 155.72 E | 56.0 | 5,362.7 | -0.44 | -73.6 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Transearth injection, cutoff | Moon | 137:39:13.7 | 0.42 N | 144.62 E | 56.5 | 8,987.2 | 2.53 | -76.68 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Second midcourse correction, ignition | Earth | 188:49:58 | 0.59 N | 88.84 E | 25,570.4 | 12,540.0 | -69.65 | 119.34 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Second midcourse correction, cutoff | Earth | 188:50:04.7 | 0.59 N | 88.82 E | 25,557.4 | 12,543.5 | -69.64 | 119.34 | Table 6-II, PDF page 50 (report page 6-9) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |
| Charlie Brown | Entry interface (400,000 feet) | Earth | 191:48:54.5 | 23.60 S | 174.39 E | 65.8 | 36,314 | -6.54 | 71.89 | Table 6-VII, PDF page 54 (report page 6-13) | page image, every digit checked by eye at 4.5x, 2026-12-21 | yes |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Charlie Brown | Lift-off | S-IC center engine cutoff | the launch: from the pad, smooth and over the turning Earth | | | |
| Charlie Brown | S-IC center engine cutoff (0:02:15.2) | S-IC outboard engine cutoff (0:02:41.6) | a burn: smooth from one row to the next | | | |
| Charlie Brown | S-IC outboard engine cutoff (0:02:41.6) | S-II inboard engine cutoff (0:07:40.6) | a burn: smooth from one row to the next | | | |
| Charlie Brown | S-II inboard engine cutoff (0:07:40.6) | S-II outboard engine cutoff (0:09:12.6) | a burn: smooth from one row to the next | | | |
| Charlie Brown | S-II outboard engine cutoff (0:09:12.6) | S-IVB engine cutoff (0:11:43.8) | a burn: smooth from one row to the next | | | |
| Charlie Brown | S-IVB engine cutoff (0:11:43.8) | Parking orbit insertion (0:11:54) | a burn: smooth from one row to the next | | | |
| Charlie Brown | Parking orbit insertion (0:11:54) | S-IVB restart preparation (2:23:38) | in orbit, 1.5 times round: two halves eased together | not tried (in orbit) |  | 26.4 km apart |
| Charlie Brown | S-IVB restart preparation (2:23:38) | S-IVB ignition (2:33:27.6) | two halves eased together | 51.3 m/s | 35.5 m/s | 28.0 km apart |
| Charlie Brown | S-IVB ignition (2:33:27.6) | S-IVB cutoff (2:39:10.5) | a burn: smooth from one row to the next | | | |
| Charlie Brown | S-IVB cutoff (2:39:10.5) | Translunar injection (2:39:20.5) | a burn: smooth from one row to the next | | | |
| Charlie Brown | Translunar injection (2:39:20.5) | Command module/S-IVB separation (3:02:42.4) | two halves eased together | 71.0 m/s | 46.2 m/s | 94.5 km apart |
| Charlie Brown | Command module/S-IVB separation (3:02:42.4) | Separation maneuver, ignition (4:39:09.8) | two halves eased together | 55.2 m/s | 17.1 m/s | 157.3 km apart |
| Charlie Brown | Separation maneuver, ignition (4:39:09.8) | Separation maneuver, cutoff (4:39:12.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 4.0 km apart, less the way flown) | | | |
| Charlie Brown | Separation maneuver, cutoff (4:39:12.7) | First midcourse correction, ignition (26:32:56.8) | through both places | 6.2 m/s | 0.9 m/s | 241.0 km apart |
| Charlie Brown | First midcourse correction, ignition (26:32:56.8) | First midcourse correction, cutoff (26:33:03.9) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 3.5 km apart, less the way flown) | | | |
| Charlie Brown | First midcourse correction, cutoff (26:33:03.9) | Lunar orbit insertion, ignition (75:55:54.0) | through both places | 1.0 m/s | 4.8 m/s | 339.2 km apart |
| Charlie Brown | Lunar orbit insertion, ignition (75:55:54.0) | Lunar orbit insertion, cutoff (76:01:50.1) | a burn: smooth from one row to the next | | | |
| Charlie Brown | Lunar orbit insertion, cutoff (76:01:50.1) | Lunar orbit circularization, ignition (80:25:08.1) | in orbit, 2.1 times round: two halves eased together | not tried (in orbit) |  | 68.1 km apart |
| Charlie Brown | Lunar orbit circularization, ignition (80:25:08.1) | Lunar orbit circularization, cutoff (80:25:22.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.5 km apart, less the way flown) | | | |
| Charlie Brown | Lunar orbit circularization, cutoff (80:25:22.0) | Undocking (98:11:57) | in orbit, 9.0 times round: two halves eased together | not tried (in orbit) |  | 186.0 km apart |
| Charlie Brown | Undocking (98:11:57) | Separation, ignition (98:47:17.4) | two halves eased together | 155.9 m/s | 2.9 m/s | 175.2 km apart |
| Charlie Brown | Separation, ignition (98:47:17.4) | Separation, cutoff (98:47:25.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 1.7 km apart, less the way flown) | | | |
| Charlie Brown | Separation, cutoff (98:47:25.7) | Docking (106:22:02) | in orbit, 3.8 times round: two halves eased together | not tried (in orbit) |  | 57.9 km apart |
| Charlie Brown | Docking (106:22:02) | Final separation, ignition (108:43:23.3) | in orbit, 1.2 times round: two halves eased together | not tried (in orbit) |  | 17.7 km apart |
| Charlie Brown | Final separation, ignition (108:43:23.3) | Final separation, cutoff (108:43:29.9) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.6 km apart, less the way flown) | | | |
| Charlie Brown | Final separation, cutoff (108:43:29.9) | Transearth injection, ignition (137:36:28.9) | in orbit, 14.6 times round: two halves eased together | not tried (in orbit) |  | 30.2 km apart |
| Charlie Brown | Transearth injection, ignition (137:36:28.9) | Transearth injection, cutoff (137:39:13.7) | a burn: smooth from one row to the next | | | |
| Charlie Brown | Transearth injection, cutoff (137:39:13.7) | Second midcourse correction, ignition (188:49:58) | through both places | 7.3 m/s | 0.1 m/s | 325.8 km apart |
| Charlie Brown | Second midcourse correction, ignition (188:49:58) | Second midcourse correction, cutoff (188:50:04.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 4.4 km apart, less the way flown) | | | |
| Charlie Brown | Second midcourse correction, cutoff (188:50:04.7) | Entry interface (400,000 feet) (191:48:54.5) | two halves eased together | 0.1 m/s | 31.4 m/s | 43.4 km apart |
| Charlie Brown | Entry interface (400,000 feet) | Drogue parachutes | falling through the air, steered over its splashdown place: down to 55 km after 85 s, up again to 61 km, and the drogues at 7.3 km; slowed by up to 6.78 g | | | |
| Charlie Brown | Drogue parachutes | Main parachutes | straight down on the two drogue parachutes, opened 24,000 feet up | | | |
| Charlie Brown | Main parachutes | Splashdown | straight down on the main parachutes, opened 11,000 feet up, to the splashdown: 9.2 m/s at the sea | | | |
| Snoopy | Undocking (98:11:57) | Descent orbit insertion, ignition (99:46:01.6) | two halves eased together | 154.0 m/s | 3.8 m/s | 174.0 km apart |
| Snoopy | Descent orbit insertion, ignition (99:46:01.6) | Descent orbit insertion, cutoff (99:46:28.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 4.3 km apart, less the way flown) | | | |
| Snoopy | Descent orbit insertion, cutoff (99:46:28.0) | Phasing maneuver, ignition (100:58:25.9) | through both places | 2.6 m/s | 6.3 m/s | 13.1 km apart |
| Snoopy | Phasing maneuver, ignition (100:58:25.9) | Phasing maneuver, cutoff (100:59:05.9) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 8.6 km apart, less the way flown) | | | |
| Snoopy | Phasing maneuver, cutoff (100:59:05.9) | Staging (102:45:16.9) | through both places | 2.1 m/s | 2.5 m/s | 36.0 km apart |
| Snoopy's ascent stage | Staging (102:45:16.9) | Ascent orbit insertion, ignition (102:55:02.1) | two halves eased together | 59.3 m/s | 60.7 m/s | 34.3 km apart |
| Snoopy's ascent stage | Ascent orbit insertion, ignition (102:55:02.1) | Ascent orbit insertion, cutoff (102:55:17.6) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.4 km apart, less the way flown) | | | |
| Snoopy's ascent stage | Ascent orbit insertion, cutoff (102:55:17.6) | Coelliptic sequence initiation, ignition (103:45:55.3) | through both places | 3.3 m/s | 6.8 m/s | 16.0 km apart |
| Snoopy's ascent stage | Coelliptic sequence initiation, ignition (103:45:55.3) | Coelliptic sequence initiation, cutoff (103:46:22.6) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 4.9 km apart, less the way flown) | | | |
| Snoopy's ascent stage | Coelliptic sequence initiation, cutoff (103:46:22.6) | Constant differential height, ignition (104:43:53.3) | two halves eased together | 64.9 m/s | 65.4 m/s | 16.3 km apart |
| Snoopy's ascent stage | Constant differential height, ignition (104:43:53.3) | Constant differential height, cutoff (104:43:55.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.9 km apart, less the way flown) | | | |
| Snoopy's ascent stage | Constant differential height, cutoff (104:43:55.0) | Terminal phase initiation, ignition (105:22:55.6) | through both places | 7.5 m/s | 12.2 m/s | 21.5 km apart |
| Snoopy's ascent stage | Terminal phase initiation, ignition (105:22:55.6) | Terminal phase initiation, cutoff (105:23:12.1) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 19.8 km apart, less the way flown) | | | |
| Snoopy's ascent stage | Terminal phase initiation, cutoff (105:23:12.1) | Docking (106:22:02) | two halves eased together | 416.5 m/s | 412.5 m/s | 45.2 km apart |
| Snoopy's ascent stage | Ascent stage jettison (108:24:36) | Ascent engine firing to depletion, ignition (108:52:05.5) | through both places | 0.2 m/s | 0.4 m/s | 0.5 km apart |
| Snoopy's ascent stage | Ascent engine firing to depletion, ignition (108:52:05.5) | Ascent engine firing to depletion, cutoff (108:56:14.5) | a burn: smooth from one row to the next | | | |
| Snoopy's ascent stage | Ascent engine firing to depletion, cutoff (108:56:14.5) | Horizons 1969-05-23T05:50:00 TDB | through both places | 1.3 m/s | 1.2 m/s | 0.4 km apart |
| Snoopy's ascent stage | Horizons 1969-05-23T05:50:00 TDB | 1969-05-27T23:59:00 TDB | JPL Horizons, object -399101: Daniel R. Adamo's reconstruction for NASA (2012) of the ascent stage's departure, from 1969-05-23 05:38 to 05-28 00:06 UTC (its notes) | | | |

The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at 191:57:18, slowed by at most 6.78 g, as printed. The main parachutes open at 191:58:05, 11,000 feet up; there it sinks straight down. Its weight, 12,137 pounds, and its lift over drag, 0.305, are as printed. Sources: the drogues and the main parachutes: Table 3-I; the weight at the entry, the lift over drag and the most g: NASA SP-4029 (Selected Mission Weights; Entry, Splashdown, and Recovery); the heights, 24,000 and 11,000 feet: NASA, 60 Years Ago: Apollo Parachute Development and Testing.

**Three misprints in the report's Earth rows, set right from Boeing's postflight trajectory of the Saturn V (AS-505):** the S-IC center engine cutoff printed at 0:01:15.2 (Boeing: 135.16 s, 0:02:15.2), the S-IC outboard engine cutoff at 22.88 N (28.85 to 28.88 N by Boeing's ranges: read as 28.88 N), and the S-IVB restart preparation at 2:07:09 (Boeing: 8,629.26 s, 2:23:49.3; the printed place is passed at 2:23:38, the time used). The rest of each row agrees with Boeing's to the digits printed, so the rows are used with those three figures set right.
**Three ways of counting in one table.** The rows at the Moon up to the circularization count headings from Earth's north; those from the undocking to the final separation from the Moon's own north, as Apollo 16's and 17's do; the transearth injection's from Earth's again. Heights count from landing site 2's radius, 1,735.4 km, as Apollo 11's do, up to the docking, and from the Moon's mean radius as then used, 1,738.09 km, for the final separation and the transearth injection. The table seems to join three solutions made for different parts of the flight. Read so, every coast at the Moon is within the owner's limits, the largest 186 km; read with one north and one radius throughout, some are hundreds of km over.
**The ascent stage after its jettison:** coasting from the command module's place to the report's two rows of its engine fired to depletion (Moon's north, heights from 1,738.09 km), then JPL Horizons' object -399101 (Daniel R. Adamo's reconstruction) from 05:50 TDB on May 23. Horizons' path begins at 05:40 TDB, but already at the speed after the burn (2.775 km/s from the Moon, where the orbit had 1.63), though the burn ran from 108:52:05.5 to 108:56:14.5 (05:41 to 05:45 UTC): its first minutes seem to be the departure traced back. The report's cutoff row, followed on to 05:50 TDB, is 0.4 km from it.

## Event sources

Read on 2026-12-22. Times are UTC. This part is kept by hand. "Report" is the Apollo 10 Mission Report (MSC-00126), whose times are from range zero, 16:49:00 G.m.t.
on May 18, 1969 (Table 3-I, PDF pages 13 to 15; trajectory parameters Table 6-II, PDF page 50); "SP-4029" is NASA's Apollo by the Numbers,
https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_10a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1969-05-18 16:49:01 | Range zero 16:49:00, lift-off 00:00:00.6: Table 3-I. Crew, and "Launch Complex 39, Pad B": SP-4029. "The purpose of the mission was to confirm all aspects of the lunar landing mission exactly as it would be performed, except for the actual descent, landing, lunar stay, and ascent": report, section 2 (PDF page 11). |
| Toward the Moon | 1969-05-18 19:22:27 | S-IVB ignition 2:33:27.6 at 25.76 S, 135.54 E (over Australia), cutoff 2:39:10.5: Table 6-II; "the 343.08-second translunar injection maneuver": SP-4029. |
| Into orbit | 1969-05-21 20:44:54 | Lunar orbit insertion 75:55:54.0, 356.1 s, to 170.0 by 60.2 n mi: Table 6-IV (PDF page 52) and SP-4029. Behind the Moon: the ignition is at 162.68 W on the Moon (Table 6-II), on its far side. |
| Snoopy undocks | 1969-05-22 19:00:57 | Undocking 98:11:57: Tables 3-I and 6-II. SP-4029 has 98:29:20 (scientific-inconsistencies.md, 110). The commander and lunar module pilot in Snoopy, the command module pilot staying in Charlie Brown: SP-4029. |
| Lowest pass | 1969-05-22 21:30:43 | "at 100:41:43 ... the radar indicated a slant range of 50 460 feet, equivalent to a true altitude of 47 400 feet, or less than 8 miles, above the local surface": report, section 8.12 (PDF page 141); "the lowest approach ... in the vicinity of Apollo Landing Site 2": section 6 (PDF page 45); Figure 6-6 (PDF page 61): landing site 2 "(actually 5 miles south of Site)", and the pericynthion 40,411 feet above the mean radius at 100:43:00, where the path is lowest, 12.4 km above 1,738.09 km. |
| Staging | 1969-05-22 23:34:17 | Staging 102:45:16.9: Tables 3-I and 6-II. "the LM started to wallow off slowly in yaw", "a rapid roll"; "the control mode of the LM abort guidance system was returned to AUTO", "human error": SP-4029. |
| Docking | 1969-05-23 03:11:02 | Docking 106:22:02: Tables 3-I and 6-II, and SP-4029. |
| Snoopy leaves | 1969-05-23 05:41:05 | Ascent stage jettison 108:24:36: Table 3-I; "a 249.0-second remote control firing to depletion of the ascent engine", from 108:52:05.5, "targeted to place the LM into a solar orbit": SP-4029; ignition and cutoff rows: Table 6-II. Its way out is JPL Horizons' object -399101 (scientific-inconsistencies.md, 111). |
| Toward home | 1969-05-24 10:25:28 | Transearth injection 137:36:28.9, 164.8 s: Table 6-V (PDF page 53); "31 lunar orbits lasting 61 hours 37 minutes 23.6 seconds": SP-4029. Behind the Moon: the ignition is at 155.72 E (Table 6-II). |
| Into the air | 1969-05-26 16:37:54 | Entry interface 191:48:54.5 at 36,314 ft/s (11.07 km/s): Table 6-II and SP-4029; "The Guinness Book Of World Records states that Apollo 10 holds the record for the fastest a human has ever traveled": SP-4029, its note 2. Splashdown "16:52:23 GMT", "recovery ship U.S.S. Princeton": SP-4029; landing 192:03:23: Table 3-I; "near the primary recovery vessel, USS Princeton": report, section 1. |
| Home | 1969-05-26 16:52:23 | The landing given in the row above, where the path ends. The clock stops a day later. |
