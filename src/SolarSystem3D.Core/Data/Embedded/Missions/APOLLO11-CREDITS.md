# Paths of Apollo 11: sources and credits

`apollo11.paths` is made by `tools/missions/build_apollo_paths.py apollo11` from `tools/missions/apollo/apollo11.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 11 Mission Report, MSC-00171, November 1969 (1971 edition) (https://apollojournals.org/alsj/a11/a11MIssionReport_1971015566.pdf).

**Columbia** (here -911), the command and service module, with Michael Collins: from the launch on July 16, 1969, to the splashdown on July 24. **Eagle**
(-911500), the lunar module, with Neil Armstrong and Buzz Aldrin, from its undocking to its landing at Tranquility Base, where its descent stage stays. **Eagle's
ascent stage** (-911510), from its lift-off to its docking with Columbia; it was cast off at 130:09:31.2 and left in lunar orbit, and the report does not follow it.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Columbia | Earth parking orbit insertion | Earth | 0:11:49.3 | | | | | | | Table 3-I, PDF page 16 (report page 4): S-IVB engine cut-off 00:11:39.3 | page image; insertion is cut-off + 10 s; the place and speed followed back from the S-IVB second ignition, under gravity | yes |
| Columbia | S-IVB second ignition | Earth | 2:44:16.2 | 5.03 S | 172.55 E | 105.8 | 25,562 | 0.02 | 57.78 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | S-IVB second cut-off | Earth | 2:50:03.2 | 9.52 N | 165.61 W | 173.3 | 35,567 | 6.91 | 59.93 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Translunar injection | Earth | 2:50:13.2 | 9.98 N | 164.84 W | 180.6 | 35,546 | 7.37 | 60.07 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Command module/S-IVB separation | Earth | 3:17:04.6 | 31.16 N | 88.76 W | 4,110.9 | 24,456.8 | 46.24 | 95.1 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Docking (with Eagle, on the S-IVB) | Earth | 3:24:03.1 | 30.18 N | 81.71 W | 5,317.6 | 22,662.5 | 49.94 | 99.57 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription; the path angle is printed 44.94, read as 49.94: followed on from the separation 7 minutes before the craft's angle is 49.94 there, and followed back from the separation maneuver 49.95, with every other figure the same (found by the final review's stricter check of 2026-12-22) | yes |
| Columbia | Spacecraft/S-IVB separation (ejection) | Earth | 4:16:59.1 | 23.18 N | 67.70 W | 3,506.5 | 16,060.8 | 62.01 | 110.9 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | no: printed 3,506.5 n mi up, while the craft climbed from 5,317.6 n mi at the docking 53 minutes before to 16,620.8 n mi at 4:40:01.8; its speed, 16,060.8 ft/s, fits about 13,500 n mi: a digit seems lost in print |
| Columbia | Separation maneuver, ignition | Earth | 4:40:01.8 | 21.16 N | 68.46 W | 16,620.8 | 14,680.0 | 64.3 | 113.73 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Separation maneuver, cut-off | Earth | 4:40:04.7 | 21.16 N | 68.46 W | 16,627.3 | 14,663.0 | 64.25 | 113.74 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | First midcourse correction, ignition | Earth | 26:44:58.7 | 5.99 N | 11.16 W | 109,475.3 | 5,025.0 | 77.05 | 120.88 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | First midcourse correction, cut-off | Earth | 26:45:01.8 | 6.00 N | 11.17 W | 109,477.2 | 5,010.0 | 76.88 | 120.87 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Lunar orbit insertion, ignition | Moon | 75:49:50.4 | 1.57 S | 169.58 W | 86.7 | 8,250.0 | -9.99 | -62.8 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Lunar orbit insertion, cut-off | Moon | 75:55:48.0 | 0.16 N | 167.13 E | 60.1 | 5,479.0 | -0.2 | -66.89 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Lunar orbit circularization, ignition | Moon | 80:11:36.8 | 0.02 S | 170.09 E | 61.8 | 5,477.3 | -0.49 | -66.55 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Lunar orbit circularization, cut-off | Moon | 80:11:53.5 | 0.02 S | 169.16 E | 61.6 | 5,338.3 | 0.32 | -66.77 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia, Eagle | Undocking | Moon | 100:12:00.0 | 1.11 N | 116.21 E | 62.9 | 5,333.8 | 0.16 | -89.13 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | no: its heading is printed -89.13; followed on from the circularization the craft's heading there is -74.21, and followed back from the separation -74.56, with the other figures agreeing (within 0.3 degree, 1 n mi, 2.5 ft/s): two halves through it are 467 km apart where eased (found by the final review's stricter check of 2026-12-22) |
| Eagle | Undocking (from Columbia) | Moon | 100:12:00.0 | | | | | | | Table 7-II, PDF page 86 (report page 74) | the printed row is not used: Eagle starts where Columbia's path is then | yes |
| Columbia | Separation, ignition | Moon | 100:39:52.9 | 0.99 N | 31.86 E | 62.7 | 5,332.7 | -0.13 | -106.89 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Separation, cut-off | Moon | 100:40:01.9 | 1.05 N | 31.41 E | 62.5 | 5,332.2 | -0.16 | -106.9 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle | Descent orbit insertion, ignition | Moon | 101:36:14.0 | 1.12 S | 140.20 W | 56.4 | 5,364.9 | 0.1 | -75.7 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle | Descent orbit insertion, cut-off | Moon | 101:36:44 | 1.16 S | 141.88 W | 57.8 | 5,284.9 | -0.06 | -75.19 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle | Powered descent initiation | Moon | 102:33:05 | 1.02 N | 39.39 E | 6.4 | 5,564.9 | 0.03 | -104.23 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle's ascent stage | Lunar orbit engine cut-off | Moon | 124:29:15.7 | 0.73 N | 12.99 E | 10.0 | 5,537.9 | 0.28 | -108.15 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle's ascent stage | Coelliptic sequence initiation, ignition | Moon | 125:19:35.0 | 0.98 S | 147.12 W | 47.4 | 5,328.1 | 0.11 | -77.98 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle's ascent stage | Coelliptic sequence initiation, cut-off | Moon | 125:20:22.0 | 0.91 S | 149.57 W | 48.4 | 5,376.6 | 0.09 | -76.98 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle's ascent stage | Terminal phase initiation, ignition | Moon | 127:03:51.8 | 1.17 S | 110.28 W | 44.1 | 5,391.5 | -0.16 | -93.16 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle's ascent stage | Terminal phase initiation, cut-off | Moon | 127:04:14.5 | 1.17 S | 111.46 W | 44.0 | 5,413.2 | -0.03 | -92.65 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Eagle's ascent stage | Terminal phase finalization | Moon | 127:46:09.8 | 0.80 N | 118.61 E | 7.6 | 5,339.7 | 0.42 | -70.45 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | no: printed 7.6 n mi up, between 44.0 n mi at terminal phase initiation and 60.6 n mi at the docking 17 minutes later; finalization is the last braking, beside Columbia; the path through it would dip to 14 km above the Moon, and the coasts each side meet only about 92 km apart: a misprint, perhaps for 57.6 |
| Columbia, Eagle's ascent stage | Docking | Moon | 128:03:00.0 | 1.18 N | 67.31 E | 60.6 | 5,341.5 | 0.16 | -87.63 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Ascent stage jettison | Moon | 130:09:31.2 | 1.10 N | 41.85 E | 61.6 | 5,335.9 | 0.15 | -97.81 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Final separation, ignition | Moon | 130:30:01.0 | 0.08 N | 20.19 W | 62.7 | 5,330.1 | -0.05 | -52.86 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | no: its heading is printed -52.86; followed on from the jettison Columbia's heading there is -112.89, and followed back from the transearth ignition -117.56, with the other figures agreeing (within 0.2 degree, 0.1 n mi, 0.2 ft/s): through it the craft would arrive 1,623 m/s off (found by the final review's stricter check of 2026-12-22). The burn, a small separation from the ascent stage, is left out with it |
| Columbia | Final separation, cut-off | Moon | 130:30:08.1 | 0.19 N | 20.58 W | 62.7 | 5,326.9 | -0.02 | -52.73 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | no: its heading is printed -52.73; followed on from the jettison Columbia's heading there is -112.89, and followed back from the transearth ignition -117.56, with the other figures agreeing (within 0.2 degree, 0.1 n mi, 0.2 ft/s): through it the craft would arrive 1,623 m/s off (found by the final review's stricter check of 2026-12-22). The burn, a small separation from the ascent stage, is left out with it |
| Columbia | Transearth injection, ignition | Moon | 135:23:42.3 | 0.16 S | 164.02 E | 52.4 | 5,376.0 | -0.03 | -62.77 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Transearth injection, cut-off | Moon | 135:26:13.7 | 0.50 N | 154.02 E | 58.1 | 8,589.0 | 5.13 | -62.6 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Second midcourse correction, ignition | Earth | 150:29:57.4 | 13.16 S | 37.79 W | 169,087.2 | 4,075.0 | -80.34 | 129.3 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Second midcourse correction, cut-off | Earth | 150:30:07.4 | 13.16 S | 37.83 W | 169,080.6 | 4,074.0 | -80.41 | 129.3 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Command module/service module separation | Earth | 194:49:12.7 | 35.09 S | 122.54 E | 1,778.3 | 29,615.5 | -35.26 | 69.27 | Table 7-II, PDF page 86 (report page 74) | page image, every digit checked by eye at 4.2x, 2026-12-21; the same as the research notes' transcription | yes |
| Columbia | Entry interface (400,000 feet) | Earth | 195:03:05.7 | 3.19 S | 171.96 E | 65.8 | 36,194.4 | -6.48 | 50.18 | Table 7-VII, PDF page 91 (report page 79) | page image, checked by eye, 2026-12-21 | yes |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Columbia | Lift-off | Earth parking orbit insertion | the launch: from the pad, smooth and over the turning Earth | | | |
| Columbia | Earth parking orbit insertion (0:11:49.3) | S-IVB second ignition (2:44:16.2) | in orbit, 1.7 times round: two halves eased together | not tried (in orbit) |  | 0.0 km apart |
| Columbia | S-IVB second ignition (2:44:16.2) | S-IVB second cut-off (2:50:03.2) | a burn: smooth from one row to the next | | | |
| Columbia | S-IVB second cut-off (2:50:03.2) | Translunar injection (2:50:13.2) | a burn: smooth from one row to the next | | | |
| Columbia | Translunar injection (2:50:13.2) | Command module/S-IVB separation (3:17:04.6) | two halves eased together | 41.7 m/s | 19.0 m/s | 64.6 km apart |
| Columbia | Command module/S-IVB separation (3:17:04.6) | Docking (with Eagle, on the S-IVB) (3:24:03.1) | through both places | 15.0 m/s | 13.3 m/s | 5.9 km apart |
| Columbia | Docking (with Eagle, on the S-IVB) (3:24:03.1) | Separation maneuver, ignition (4:40:01.8) | two halves eased together | 41.4 m/s | 19.4 m/s | 122.7 km apart |
| Columbia | Separation maneuver, ignition (4:40:01.8) | Separation maneuver, cut-off (4:40:04.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 3.2 km apart, less the way flown) | | | |
| Columbia | Separation maneuver, cut-off (4:40:04.7) | First midcourse correction, ignition (26:44:58.7) | through both places | 3.6 m/s | 0.1 m/s | 115.0 km apart |
| Columbia | First midcourse correction, ignition (26:44:58.7) | First midcourse correction, cut-off (26:45:01.8) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 38.3 km apart, less the way flown) | | | |
| Columbia | First midcourse correction, cut-off (26:45:01.8) | Lunar orbit insertion, ignition (75:49:50.4) | through both places | 0.4 m/s | 1.9 m/s | 350.7 km apart |
| Columbia | Lunar orbit insertion, ignition (75:49:50.4) | Lunar orbit insertion, cut-off (75:55:48.0) | a burn: smooth from one row to the next | | | |
| Columbia | Lunar orbit insertion, cut-off (75:55:48.0) | Lunar orbit circularization, ignition (80:11:36.8) | in orbit, 2.0 times round: two halves eased together | not tried (in orbit) |  | 23.2 km apart |
| Columbia | Lunar orbit circularization, ignition (80:11:36.8) | Lunar orbit circularization, cut-off (80:11:53.5) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.6 km apart, less the way flown) | | | |
| Columbia | Lunar orbit circularization, cut-off (80:11:53.5) | Separation, ignition (100:39:52.9) | in orbit, 10.3 times round: two halves eased together | not tried (in orbit) |  | 18.5 km apart |
| Columbia | Separation, ignition (100:39:52.9) | Separation, cut-off (100:40:01.9) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.2 km apart, less the way flown) | | | |
| Columbia | Separation, cut-off (100:40:01.9) | Docking (128:03:00.0) | in orbit, 13.9 times round: two halves eased together | not tried (in orbit) |  | 12.2 km apart |
| Columbia | Docking (128:03:00.0) | Ascent stage jettison (130:09:31.2) | in orbit, 1.1 times round: two halves eased together | not tried (in orbit) |  | 4.7 km apart |
| Columbia | Ascent stage jettison (130:09:31.2) | Transearth injection, ignition (135:23:42.3) | in orbit, 2.6 times round: two halves eased together | not tried (in orbit) |  | 159.9 km apart |
| Columbia | Transearth injection, ignition (135:23:42.3) | Transearth injection, cut-off (135:26:13.7) | a burn: smooth from one row to the next | | | |
| Columbia | Transearth injection, cut-off (135:26:13.7) | Second midcourse correction, ignition (150:29:57.4) | through both places | 2.2 m/s | 0.5 m/s | 61.2 km apart |
| Columbia | Second midcourse correction, ignition (150:29:57.4) | Second midcourse correction, cut-off (150:30:07.4) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 8.2 km apart, less the way flown) | | | |
| Columbia | Second midcourse correction, cut-off (150:30:07.4) | Command module/service module separation (194:49:12.7) | through both places | 0.4 m/s | 16.9 m/s | 689.4 km apart |
| Columbia | Command module/service module separation (194:49:12.7) | Entry interface (400,000 feet) (195:03:05.7) | two halves eased together | 25.8 m/s | 36.9 m/s | 29.4 km apart |
| Columbia | Entry interface (400,000 feet) | Drogue parachutes | falling through the air, steered over its splashdown place: down to 56 km after 88 s, up again to 66 km, and the drogues at 7.3 km; slowed by up to 6.56 g | | | |
| Columbia | Drogue parachutes | Main parachutes | straight down on the two drogue parachutes, opened 24,000 feet up | | | |
| Columbia | Main parachutes | Splashdown | straight down on the main parachutes, opened 11,000 feet up, to the splashdown: 8.7 m/s at the sea | | | |
| Eagle | Undocking (from Columbia) (100:12:00.0) | Descent orbit insertion, ignition (101:36:14.0) | through both places | 1.9 m/s | 4.2 m/s | 2.4 km apart |
| Eagle | Descent orbit insertion, ignition (101:36:14.0) | Descent orbit insertion, cut-off (101:36:44) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 6.1 km apart, less the way flown) | | | |
| Eagle | Descent orbit insertion, cut-off (101:36:44) | Powered descent initiation (102:33:05) | two halves eased together | 149.2 m/s | 157.3 m/s | 13.2 km apart |
| Eagle | Powered descent initiation | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |
| Eagle's ascent stage | Lift-off | Lunar orbit engine cut-off | the lift-off: from its landing place, smooth and over the turning Moon | | | |
| Eagle's ascent stage | Lunar orbit engine cut-off (124:29:15.7) | Coelliptic sequence initiation, ignition (125:19:35.0) | through both places | 6.5 m/s | 7.7 m/s | 5.0 km apart |
| Eagle's ascent stage | Coelliptic sequence initiation, ignition (125:19:35.0) | Coelliptic sequence initiation, cut-off (125:20:22.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.3 km apart, less the way flown) | | | |
| Eagle's ascent stage | Coelliptic sequence initiation, cut-off (125:20:22.0) | Terminal phase initiation, ignition (127:03:51.8) | through both places | 9.5 m/s | 14.5 m/s | 3.7 km apart |
| Eagle's ascent stage | Terminal phase initiation, ignition (127:03:51.8) | Terminal phase initiation, cut-off (127:04:14.5) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 0.2 km apart, less the way flown) | | | |
| Eagle's ascent stage | Terminal phase initiation, cut-off (127:04:14.5) | Docking (128:03:00.0) | two halves eased together | does not converge |  | 31.1 km apart |

The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at 195:12:06.9, slowed by at most 6.56 g, as printed. The main parachutes open at 195:12:56.9, 11,000 feet up; there it sinks straight down. Its weight, 12,095.5 pounds, and its lift over drag, 0.3, are as printed. Sources: the drogues: Table 7-VII; no time printed for the main parachutes: 50 s after the drogues, the average of Apollo 8, 10, 12, 15, 16 and 17; the weight at the entry, the lift over drag and the most g: NASA SP-4029 (Selected Mission Weights; Entry, Splashdown, and Recovery); the heights, 24,000 and 11,000 feet: NASA, 60 Years Ago: Apollo Parachute Development and Testing.

Rows not used, and how far the path passes from them:

- Spacecraft/S-IVB separation (ejection) (4:16:59.1), Columbia: 18,520.3 km
- Undocking (100:12:00.0), Columbia: 5.0 km
- Undocking (100:12:00.0), Eagle: 5.0 km
- Terminal phase finalization (127:46:09.8), Eagle's ascent stage: 93.0 km
- Final separation, ignition (130:30:01.0), Columbia: 5.1 km
- Final separation, cut-off (130:30:08.1), Columbia: 9.0 km

**A misprint in the report:** the spacecraft's ejection from the S-IVB (4:16:59.1) is printed 3,506.5 n mi up, between 5,317.6 and 16,620.8 n mi on a climbing path; not used.
**And:** terminal phase finalization (127:46:09.8) is printed 7.6 n mi up, between 44.0 and 60.6 n mi; not used.
**The undocking row** (100:12:00.0) is not used: its heading is printed -89.13, where both its neighbours put the craft at -74.2 to -74.6; Eagle starts where Columbia's path is then.
**The final separation** (130:30:01.0 and 130:30:08.1) is not used: its headings are printed -52.86 and -52.73, where both neighbours put Columbia near -113 to -118 degrees.

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Report" is the Apollo 11 Mission Report (MSC-00171, 1971 edition), whose times are from range zero,
13:32:00 G.m.t. on July 16, 1969 (Table 3-I, PDF page 16); "SP-4029" is NASA's Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_11a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1969-07-16 13:32:01 | Range zero 13:32:00, lift-off 00:00:00.6: Table 3-I. The path starts at lift-off, at Launch Complex 39A. |
| Toward the Moon | 1969-07-16 16:16:16 | S-IVB second ignition 2:44:16.2 at 5.03 S, 172.55 E (over the Pacific), cut-off 2:50:03.2: Table 7-II. |
| Into orbit | 1969-07-19 17:21:50 | Lunar orbit insertion ignition 75:49:50.4 at 169.58 W on the Moon (its far side), cut-off 75:55:48.0: Table 7-II. |
| Eagle undocks | 1969-07-20 17:44:00 | Undocking 100:12:00: Table 3-I. |
| The way down | 1969-07-20 20:05:05 | Powered descent initiation 102:33:05: Tables 3-I and 7-II; landing 12.6 minutes later. |
| Landing | 1969-07-20 20:17:39.9 | Lunar landing 102:45:39.9: Table 3-I; "The LM landed on the Moon at 20:17:39 GMT": SP-4029. Eagle's place is LRO's: 0.67416 N, 23.47314 E (Wagner et al. 2017, Icarus 283; LROC's ANTHROPOGENIC_OBJECTS, A11_LM). "The Eagle has landed" are Armstrong's words in the mission's transcript. |
| First step | 1969-07-21 02:56:15 | "made first contact with the lunar surface at 02:56:15 GMT on 21 July", 109:24:15; "That's one small step for man, one giant leap for mankind": SP-4029. |
| Lift-off | 1969-07-21 17:54:01 | Lunar lift-off 124:22:00.8: Table 3-I; "17:54:00 GMT on 21 July": SP-4029. 21 hours 36 minutes after the landing. |
| Docking | 1969-07-21 21:35:00 | Docking 128:03:00: Tables 3-I and 7-II. Ascent stage jettison 130:09:31.2; "The ascent stage would remain in lunar orbit for an indefinite period": SP-4029. |
| Toward home | 1969-07-22 04:55:42 | Transearth injection ignition 135:23:42.3 at 164.02 E (the far side), cut-off 135:26:13.7 (151.4 s): Table 7-II; "after 30 lunar orbits lasting 59 hours 30 minutes 25.79 seconds": SP-4029. Columbia's path goes 30.04 times round the Moon from insertion to this burn's end. |
| Into the air | 1969-07-24 16:35:06 | Entry interface 195:03:05.7 at 36,194.4 ft/s (11.0 km/s): Table 7-VII; landing 195:18:35 "in the Pacific Ocean at longitude 169.15 W and latitude 13.30 N": report, p. 79; SP-4029 "16:50:35 GMT". "U.S.S. Hornet": report, section 3. The path ends there, on the sea. |
| Home | 1969-07-24 16:50:35 | The landing given in the row above, where the path ends. The clock stops a day later. |
