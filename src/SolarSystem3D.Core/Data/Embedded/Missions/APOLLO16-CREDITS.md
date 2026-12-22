# Paths of Apollo 16: sources and credits

`apollo16.paths` is made by `tools/missions/build_apollo_paths.py apollo16` from `tools/missions/apollo/apollo16.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 16 Mission Report, MSC-07230, August 1972, chapter 3 (Trajectory) (https://apollojournals.org/alsj/a16/A16_MissionReport.pdf).

**Casper** (here -916), the command and service module, with Ken Mattingly: from the burn toward the Moon, 2:39:28 after the launch on April 16, 1972,
to the splashdown on April 27. **Orion** (-916500), the lunar module, with John Young and Charles Duke, from its separation to its landing in the Descartes
highlands, where its descent stage stays. **Orion's ascent stage** (-916510), from its lift-off to its docking with Casper; it was cast off in lunar orbit,
and the report does not follow it further.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Casper | Translunar injection | Earth | 2:39:28 | 11:59 S | 162:29 E | 171.0 | 35,565.7 | 7.47 | 59.5 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Command and service module/lunar module ejection from S-IVB | Earth | 3:59:15 | 32:38 N | 111:13 W | 12,492.7 | 16,533.5 | 61.07 | 88.39 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | First midcourse correction, ignition | Earth | 30:39:01 | 25:13 N | 106:29 W | 119,343.8 | 4,514.8 | 76.86 | 111.56 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | First midcourse correction, cutoff | Earth | 30:39:03 | 25:13 N | 106:30 W | 119,345.3 | 4,508.1 | 76.72 | 111.5 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Scientific instrument module door jettison | Moon | 69:59:01 | 02:45 S | 54:56 W | 11,135.4 | 3,896.5 | -79.85 | -82.39 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Lunar orbit insertion, ignition | Moon | 74:28:28 | 08:09 N | 166:38 W | 93.9 | 8,105.4 | -9.51 | -89.95 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Lunar orbit insertion, cutoff | Moon | 74:34:43 | 07:07 N | 169:19 E | 75.3 | 5,399.2 | 2.22 | -95.5 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Descent orbit insertion, ignition | Moon | 78:33:45 | 08:35 N | 136:01 W | 58.5 | 5,486.3 | -0.4 | -87.16 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check); printed "136:01 E", taken as W: 24 seconds before the cutoff at 137:16 W, 38 km back along the orbit at its speed, and followed on from the orbit insertion the craft is at 138:14 W then; at 136:01 E it would be 87 degrees away | yes |
| Casper | Descent orbit insertion, cutoff | Moon | 78:34:09 | 08:37 N | 137:16 W | 58.4 | 5,281.9 | 0.1 | -87.31 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper, Orion | Command and service module/lunar module separation | Moon | 96:13:31 | 02:22 N | 121:55 E | 33.8 | 5,417.2 | -1.43 | -98.83 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Command and service module circularization, ignition | Moon | 103:21:43 | 08:53 N | 151:59 W | 59.2 | 5,277.8 | -0.06 | -87.75 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Command and service module circularization, cutoff | Moon | 103:21:48 | 08:54 N | 151:57 W | 59.1 | 5,348.7 | 0.42 | -87.75 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Orion | Powered descent initiation | Moon | 104:17:25 | 08:40 S | 32:44 E | 10.5 | 5,548.8 | -0.07 | -93.04 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Command and service module plane change, ignition | Moon | 169:05:52 | 05:36 N | 108:50 E | 58.6 | 5,349.8 | 0.26 | -97.57 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Command and service module plane change, cutoff | Moon | 169:05:59 | 05:34 N | 108:30 E | 58.6 | 5,349.9 | 0.28 | -98.93 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Orion's ascent stage | Ascent insertion | Moon | 175:38:56 | 09:46 S | 05:26 E | 9.9 | 5,523.3 | 0.34 | -93.88 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Orion's ascent stage | Vernier adjustment | Moon | 175:42:18 | 10:20 S | 05:50 W | 11.2 | 5,515.2 | 0.59 | -91.89 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Orion's ascent stage | Terminal phase initiation | Moon | 176:26:05 | 06:53 N | 147:22 W | 40.2 | 5,351.6 | -0.0 | -82.07 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Docking | Moon | 177:41:18 | 10:32 S | 55:39 W | 65.6 | 5,313.7 | -0.04 | -90.33 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | no: printed at 55:39 W; followed on from the plane change Casper is at 14.9 W then, and followed back from the jettison at 16.9 W, with the row's other figures agreeing (latitude within 0.01 degree, height within 0.3 n mi, speed within 2.3 ft/s): perhaps 15:39 W, mistyped |
| Orion's ascent stage | Docking (at Casper) | Moon | 177:41:18 | | | | | | | Table 3-III: docking 177:41:18 | the ascent stage docks where Casper's path is then | yes |
| Casper | Lunar module jettison | Moon | 195:00:12 | 01:08 N | 70:28 E | 59.2 | 5,347.9 | 0.39 | -100.5 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Subsatellite launch | Moon | 196:02:09 | 00:01 S | 115:59 W | 58.4 | 5,349.4 | -0.41 | -79.43 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Transearth injection, ignition | Moon | 200:21:33 | 09:43 N | 175:16 E | 52.2 | 5,383.6 | -0.15 | -85.8 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Transearth injection, cutoff | Moon | 200:24:15 | 10:58 N | 164:21 E | 59.7 | 8,663.0 | 5.12 | -82.37 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Second midcourse correction, ignition | Earth | 214:35:03 | 03:46 S | 74:32 E | 183,668.0 | 3,806.8 | -75.08 | 165.08 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Second midcourse correction, cutoff | Earth | 214:35:25 | 03:46 S | 74:30 E | 183,664.8 | 3,807.9 | -80.35 | 164.99 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Third midcourse correction, ignition | Earth | 262:37:21 | 29:38 S | 82:11 E | 25,312.9 | 12,256.5 | -69.02 | 157.11 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Third midcourse correction, cutoff | Earth | 262:37:27 | 29:38 S | 82:10 E | 25,305.2 | 12,258.3 | -69.02 | 157.1 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |
| Casper | Entry interface | Earth | 265:37:31 | 19:52 S | 162:08 W | 65.8 | 36,196.1 | -6.55 | 21.08 | Table 3-III, PDF page 17 (report page 3-4) | page image at 3 times, read by eye (the text layer, made by optical reading, only as a check) | yes |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Casper | Translunar injection (2:39:28) | Command and service module/lunar module ejection from S-IVB (3:59:15) | two halves eased together | 41.8 m/s | 8.9 m/s | 54.4 km apart |
| Casper | Command and service module/lunar module ejection from S-IVB (3:59:15) | First midcourse correction, ignition (30:39:01) | through both places | 4.6 m/s | 1.2 m/s | 220.3 km apart |
| Casper | First midcourse correction, ignition (30:39:01) | First midcourse correction, cutoff (30:39:03) | a burn: smooth from one row to the next | | | |
| Casper | First midcourse correction, cutoff (30:39:03) | Scientific instrument module door jettison (69:59:01) | through both places | 8.2 m/s | 4.9 m/s | 911.2 km apart |
| Casper | Scientific instrument module door jettison (69:59:01) | Lunar orbit insertion, ignition (74:28:28) | through both places | 0.1 m/s | 0.4 m/s | 5.1 km apart |
| Casper | Lunar orbit insertion, ignition (74:28:28) | Lunar orbit insertion, cutoff (74:34:43) | a burn: smooth from one row to the next | | | |
| Casper | Lunar orbit insertion, cutoff (74:34:43) | Descent orbit insertion, ignition (78:33:45) | in orbit, 1.8 times round: two halves eased together | not tried (in orbit) |  | 18.7 km apart |
| Casper | Descent orbit insertion, ignition (78:33:45) | Descent orbit insertion, cutoff (78:34:09) | a burn: smooth from one row to the next | | | |
| Casper | Descent orbit insertion, cutoff (78:34:09) | Command and service module/lunar module separation (96:13:31) | in orbit, 9.2 times round: two halves eased together | not tried (in orbit) |  | 43.0 km apart |
| Casper | Command and service module/lunar module separation (96:13:31) | Command and service module circularization, ignition (103:21:43) | in orbit, 3.7 times round: two halves eased together | not tried (in orbit) |  | 17.5 km apart |
| Casper | Command and service module circularization, ignition (103:21:43) | Command and service module circularization, cutoff (103:21:48) | a burn: smooth from one row to the next | | | |
| Casper | Command and service module circularization, cutoff (103:21:48) | Command and service module plane change, ignition (169:05:52) | in orbit, 33.2 times round: two halves eased together | not tried (in orbit) |  | 115.9 km apart |
| Casper | Command and service module plane change, ignition (169:05:52) | Command and service module plane change, cutoff (169:05:59) | a burn: smooth from one row to the next | | | |
| Casper | Command and service module plane change, cutoff (169:05:59) | Lunar module jettison (195:00:12) | in orbit, 13.1 times round: two halves eased together | not tried (in orbit) |  | 23.5 km apart |
| Casper | Lunar module jettison (195:00:12) | Subsatellite launch (196:02:09) | through both places | 4.7 m/s | 4.3 m/s | 4.5 km apart |
| Casper | Subsatellite launch (196:02:09) | Transearth injection, ignition (200:21:33) | in orbit, 2.2 times round: two halves eased together | not tried (in orbit) |  | 5.8 km apart |
| Casper | Transearth injection, ignition (200:21:33) | Transearth injection, cutoff (200:24:15) | a burn: smooth from one row to the next | | | |
| Casper | Transearth injection, cutoff (200:24:15) | Second midcourse correction, ignition (214:35:03) | two halves eased together | 11.4 m/s | 106.1 m/s | 338.7 km apart |
| Casper | Second midcourse correction, ignition (214:35:03) | Second midcourse correction, cutoff (214:35:25) | a burn: smooth from one row to the next | | | |
| Casper | Second midcourse correction, cutoff (214:35:25) | Third midcourse correction, ignition (262:37:21) | through both places | 1.2 m/s | 7.5 m/s | 618.5 km apart |
| Casper | Third midcourse correction, ignition (262:37:21) | Third midcourse correction, cutoff (262:37:27) | a burn: smooth from one row to the next | | | |
| Casper | Third midcourse correction, cutoff (262:37:27) | Entry interface (265:37:31) | through both places | 2.1 m/s | 29.3 m/s | 104.5 km apart |
| Casper | Entry interface | Splashdown | the way down: smooth and over the turning Earth, to the splashdown | | | |
| Orion | Command and service module/lunar module separation (96:13:31) | Powered descent initiation (104:17:25) | in orbit, 4.2 times round: two halves eased together | not tried (in orbit) |  | 18.8 km apart |
| Orion | Powered descent initiation | Landing | the way down: smooth and over the turning Moon, to the landing place | | | |
| Orion's ascent stage | Lift-off | Ascent insertion | the lift-off: from its landing place, smooth and over the turning Moon | | | |
| Orion's ascent stage | Ascent insertion (175:38:56) | Vernier adjustment (175:42:18) | through both places | 0.9 m/s | 3.4 m/s | 0.4 km apart |
| Orion's ascent stage | Vernier adjustment (175:42:18) | Terminal phase initiation (176:26:05) | through both places | 28.1 m/s | 28.2 m/s | 79.9 km apart |
| Orion's ascent stage | Terminal phase initiation (176:26:05) | Docking (at Casper) (177:41:18) | through both places | 28.7 m/s | 23.7 m/s | 184.7 km apart |

Rows not used, and how far the path passes from them:

- Docking (177:41:18), Casper: 1,272.3 km

**The report's table has no row for the launch and the parking orbit,** so the path starts at the translunar injection.
**Latitudes and longitudes** are printed in degrees and minutes.
**Orion's ascent stage** is followed to its docking with Casper; it was cast off at 195:00:12 and lost its control of attitude, and the report does not follow it further.
**The descent orbit insertion's ignition** is printed at 136:01 E; it is read as 136:01 W (its cutoff 24 seconds later is at 137:16 W).
**The docking row** (177:41:18) is not used: it is printed at 55:39 W, but the rows either side put Casper near 15 to 17 W then; the ascent stage docks where Casper's path is.

## Event sources

Read on 2026-12-21 and 22. Times are UTC. This part is kept by hand. "Report" is chapter 3 of the Apollo 16 Mission Report, MSC-07230 (August 1972),
https://apollojournals.org/alsj/a16/A16_MissionReport.pdf , PDF pages 15 to 21, with times from range zero, 17:54:00 G.m.t. on April 16, 1972 (Table 3-I); "SP-4029" is NASA's
Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_16a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1972-04-16 20:33:28.1 | Range zero 17:54:00, lift-off 00:00:00.6: Table 3-I. The path starts at the translunar injection, 2:39:28, the table's first row; the event is a tenth of a second later. |
| Into orbit | 1972-04-19 20:22:28 | Lunar orbit insertion ignition 74:28:28 at 166:38 W on the Moon (its far side), 374.9 s: Tables 3-III and 3-V. |
| A lower orbit | 1972-04-20 00:27:45 | Descent orbit insertion 78:33:45, service propulsion, to 58.5 by 10.9 miles (20 km): Table 3-V; both craft docked. |
| Orion separates | 1972-04-20 18:07:31.5 | Command and service module/lunar module separation 96:13:31: Table 3-III; the event is half a second after the start of Orion's path. |
| A late burn | 1972-04-21 01:15:43 | Circularization 103:21:43, 4.7 s, 81.6 ft/s: Table 3-V; "a service propulsion system control problem was detected ... which caused a 5 3/4-hour delay": the report, section 3.2 (PDF page 19). |
| The way down | 1972-04-21 02:11:25 | Powered descent initiation 104:17:25, firing time 734.0 s: Tables 3-III and 3-V. |
| Landing | 1972-04-21 02:23:35 | Lunar landing 104:29:35: Table 3-I. Orion's place is LRO's: 8.97340 S, 15.50110 E (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A16_LM). Nearly six hours late: the delay above. |
| Lift-off | 1972-04-24 01:25:48.1 | Lunar ascent 175:31:48, firing time 427.7 s: Tables 3-I and 3-V; "01:25:47 GMT on 24 April": SP-4029. 71 hours after the landing. The event is a tenth of a second after the start of the ascent stage's path. |
| Docking | 1972-04-24 03:35:18 | Docking 177:41:18: Table 3-I; SP-4029 (the row's place is not used: APOLLO16-CREDITS.md). The ascent stage's path ends there; it was jettisoned at 195:00:12, 20:54:12 UTC: Table 3-I; "No deorbit burn maneuver was possible, and the ascent stage remained in lunar orbit for approximately one year": SP-4029. |
| A small satellite | 1972-04-24 21:56:09 | Subsatellite launch 196:02:09: Tables 3-I and 3-III; "a particles and fields subsatellite similar to that deployed from Apollo 15 was deployed at 196:02:09 during the 62nd revolution": SP-4029. |
| Toward home | 1972-04-25 02:15:33 | Transearth injection 200:21:33, firing time 162.3 s: Table 3-V; "64 lunar orbits lasting 125 hours 49 minutes 32.59 seconds": SP-4029. Casper's path goes 63.9 times round the Moon from the insertion's ignition to this burn's end. |
| Home | 1972-04-27 19:31:31 | Entry interface 265:37:31 at 36,196.1 ft/s (11.0 km/s): Table 3-III; landing 265:51:05 at 00:42 S, 156:13 W: Tables 3-I and 3-III, 19:45:05 UTC; the recovery ship U.S.S. Ticonderoga: SP-4029. |
