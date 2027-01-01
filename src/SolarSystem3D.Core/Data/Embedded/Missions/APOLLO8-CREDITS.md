# Paths of Apollo 8: sources and credits

`apollo8.paths` is made by `tools/missions/build_apollo_paths.py apollo8` from `tools/missions/apollo/apollo8.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 8 Mission Report, MSC-PA-R-69-1, February 1969 (https://apollojournals.org/alsj/a410/A08_MissionReport.pdf).

**Apollo 8** (NAIF id -908), the command and service module, with Frank Borman, Jim Lovell and Bill Anders: from the launch on December 21, 1968, to the splashdown on
December 27, with ten orbits of the Moon.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Apollo 8 | S-IC center engine cutoff | Earth | 0:02:05.9 | 28.72 N | 80.19 W | 22.4 | 6,214 | 24.53 | 76.57 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | S-IC outboard engine cutoff | Earth | 0:02:33.8 | 28.85 N | 79.73 W | 35.5 | 8,900 | 20.7 | 75.39 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | S-II engine cutoff | Earth | 0:08:44.0 | 31.72 N | 65.39 W | 103.4 | 22,379 | 0.65 | 81.78 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | S-IVB engine cutoff | Earth | 0:11:25.0 | 32.63 N | 54.06 W | 103.3 | 25,562 | 0.0 | 88.1 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Parking orbit insertion | Earth | 0:11:35.0 | 32.65 N | 53.20 W | 103.3 | 25,567 | 0.0 | 88.53 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | S-IVB restart preparation | Earth | 2:40:59.5 | 11.67 S | 162.41 E | 105.3 | 25,562 | 0.04 | 59.38 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | S-IVB ignition | Earth | 2:50:37.1 | 9.25 N | 166.55 W | 106.4 | 25,558 | 0.02 | 58.64 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | S-IVB cutoff | Earth | 2:55:55.5 | 21.12 N | 144.79 W | 179.3 | 35,532 | 7.44 | 67.16 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Translunar injection | Earth | 2:56:05.5 | 21.48 N | 143.92 W | 187.1 | 35,505 | 7.9 | 67.49 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21; the longitude is printed 143.02 W, read as 143.92 W: NASA's Apollo by the Numbers (SP-4029), Translunar Injection, has 143.9242 W with the same latitude, height, speed, path angle and heading; at 143.02 W the craft would have gone 190 km in the 10 seconds from the cutoff's row, at 10.8 km/s | yes |
| Apollo 8 | Spacecraft/S-IVB separation | Earth | 3:20:59 | 25.86 N | 66.23 W | 3,797.8 | 24,975 | 45.11 | 107.12 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | First midcourse correction, ignition | Earth | 10:59:59.5 | 1.70 S | 123.74 W | 52,768.4 | 8,187 | 73.82 | 120.65 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | First midcourse correction, cutoff | Earth | 11:00:01.9 | 1.71 S | 123.75 W | 52,771.7 | 8,172 | 73.75 | 120.54 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Second midcourse correction, ignition | Moon | 60:59:55 | 14.09 N | 44.96 W | 21,064.5 | 4,101 | -84.41 | -86.9 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Second midcourse correction, cutoff | Moon | 61:00:07.8 | 14.09 N | 44.97 W | 21,059.2 | 4,103 | -84.41 | -87.01 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Lunar orbit insertion, ignition | Moon | 69:08:20.4 | 7.46 S | 163.98 W | 76.6 | 8,391 | -6.43 | -123.79 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Lunar orbit insertion, cutoff | Moon | 69:12:27.3 | 9.89 S | 179.56 E | 62.0 | 5,458 | -0.79 | -117.13 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Lunar orbit circularization, ignition | Moon | 73:35:07 | 11.61 S | 160.29 E | 59.3 | 5,479 | -0.03 | -110.18 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Lunar orbit circularization, cutoff | Moon | 73:35:16 | 11.66 S | 159.79 E | 60.7 | 5,345 | -0.02 | -110.18 | Table 5-II, PDF page 50 (report page 5-7) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Transearth injection, ignition | Moon | 89:19:16.6 | 9.27 S | 174.78 E | 60.2 | 5,342 | -0.16 | -118.59 | Table 5-II, PDF page 51 (report page 5-8) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Transearth injection, cutoff | Moon | 89:22:40.3 | 11.17 S | 160.19 E | 66.1 | 8,842 | 5.1 | -115.0 | Table 5-II, PDF page 51 (report page 5-8) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Third midcourse correction, ignition | Earth | 103:59:54 | 5.67 S | 57.27 W | 165,561.5 | 4,299 | -80.59 | 52.65 | Table 5-II, PDF page 51 (report page 5-8) | page image, every digit checked by eye at 3x, 2026-12-21 | no: its height is 1,990.5 n mi below the cutoff's 14 seconds later, while the craft fell toward Earth at 4,299 ft/s: a misprint; followed from the Moon, the craft passes 3,787 km (about 2,000 n mi) from this row and close to the cutoff's place. The burn, 4.8 ft/s, is left in the coast |
| Apollo 8 | Third midcourse correction, cutoff | Earth | 104:00:08 | 5.67 S | 57.33 W | 167,552.0 | 4,298 | -80.6 | 52.65 | Table 5-II, PDF page 51 (report page 5-8) | page image, every digit checked by eye at 3x, 2026-12-21 | yes |
| Apollo 8 | Entry interface (400,000 feet) | Earth | 146:46:12.8 | 20.83 N | 176.89 E | 65.9 | 36,221 | -6.5 | 121.57 | Table 5-V, PDF page 53 (report page 5-10) | the longitude is printed 179.89 W, a misprint: the flight computer's own place and speed at that moment (Table 6.9-IV, best estimate, PDF page 106) are at 20.84 N, 176.89 E, with the speed, angle and heading printed here, and so is the craft as it comes from the Moon; page image, every digit checked by eye at 3x, 2026-12-21 | yes |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Apollo 8 | Lift-off | S-IC center engine cutoff | the launch: from the pad, smooth and over the turning Earth | | | |
| Apollo 8 | S-IC center engine cutoff (0:02:05.9) | S-IC outboard engine cutoff (0:02:33.8) | a burn: smooth from one row to the next | | | |
| Apollo 8 | S-IC outboard engine cutoff (0:02:33.8) | S-II engine cutoff (0:08:44.0) | a burn: smooth from one row to the next | | | |
| Apollo 8 | S-II engine cutoff (0:08:44.0) | S-IVB engine cutoff (0:11:25.0) | a burn: smooth from one row to the next | | | |
| Apollo 8 | S-IVB engine cutoff (0:11:25.0) | Parking orbit insertion (0:11:35.0) | a burn: smooth from one row to the next | | | |
| Apollo 8 | Parking orbit insertion (0:11:35.0) | S-IVB restart preparation (2:40:59.5) | in orbit, 1.7 times round: two halves eased together | not tried (in orbit) |  | 44.8 km apart |
| Apollo 8 | S-IVB restart preparation (2:40:59.5) | S-IVB ignition (2:50:37.1) | through both places | 20.6 m/s | 10.0 m/s | 8.7 km apart |
| Apollo 8 | S-IVB ignition (2:50:37.1) | S-IVB cutoff (2:55:55.5) | a burn: smooth from one row to the next | | | |
| Apollo 8 | S-IVB cutoff (2:55:55.5) | Translunar injection (2:56:05.5) | a burn: smooth from one row to the next | | | |
| Apollo 8 | Translunar injection (2:56:05.5) | Spacecraft/S-IVB separation (3:20:59) | through both places | 1.9 m/s | 17.4 m/s | 13.3 km apart |
| Apollo 8 | Spacecraft/S-IVB separation (3:20:59) | First midcourse correction, ignition (10:59:59.5) | through both places | 17.9 m/s | 3.4 m/s | 251.7 km apart |
| Apollo 8 | First midcourse correction, ignition (10:59:59.5) | First midcourse correction, cutoff (11:00:01.9) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 17.4 km apart, less the way flown) | | | |
| Apollo 8 | First midcourse correction, cutoff (11:00:01.9) | Second midcourse correction, ignition (60:59:55) | through both places | 1.5 m/s | 1.4 m/s | 221.3 km apart |
| Apollo 8 | Second midcourse correction, ignition (60:59:55) | Second midcourse correction, cutoff (61:00:07.8) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 7.3 km apart, less the way flown) | | | |
| Apollo 8 | Second midcourse correction, cutoff (61:00:07.8) | Lunar orbit insertion, ignition (69:08:20.4) | through both places | 0.5 m/s | 0.9 m/s | 2.4 km apart |
| Apollo 8 | Lunar orbit insertion, ignition (69:08:20.4) | Lunar orbit insertion, cutoff (69:12:27.3) | a burn: smooth from one row to the next | | | |
| Apollo 8 | Lunar orbit insertion, cutoff (69:12:27.3) | Lunar orbit circularization, ignition (73:35:07) | in orbit, 2.1 times round: two halves eased together | not tried (in orbit) |  | 62.0 km apart |
| Apollo 8 | Lunar orbit circularization, ignition (73:35:07) | Lunar orbit circularization, cutoff (73:35:16) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 2.8 km apart, less the way flown) | | | |
| Apollo 8 | Lunar orbit circularization, cutoff (73:35:16) | Transearth injection, ignition (89:19:16.6) | in orbit, 7.9 times round: two halves eased together | not tried (in orbit) |  | 84.0 km apart |
| Apollo 8 | Transearth injection, ignition (89:19:16.6) | Transearth injection, cutoff (89:22:40.3) | a burn: smooth from one row to the next | | | |
| Apollo 8 | Transearth injection, cutoff (89:22:40.3) | Third midcourse correction, cutoff (104:00:08) | through both places | 5.0 m/s | 1.3 m/s | 75.6 km apart |
| Apollo 8 | Third midcourse correction, cutoff (104:00:08) | Entry interface (400,000 feet) (146:46:12.8) | through both places | 0.2 m/s | 14.5 m/s | 132.7 km apart |
| Apollo 8 | Entry interface (400,000 feet) | Drogue parachutes | falling through the air, steered over its splashdown place: down to 55 km after 87 s, up again to 61 km, and the drogues at 7.3 km; slowed by up to 6.84 g | | | |
| Apollo 8 | Drogue parachutes | Main parachutes | straight down on the two drogue parachutes, opened 24,000 feet up | | | |
| Apollo 8 | Main parachutes | Splashdown | straight down on the main parachutes, opened 11,000 feet up, to the splashdown: 9.7 m/s at the sea | | | |

The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at 146:54:47.8, slowed by at most 6.84 g, as printed. The main parachutes open at 146:55:38.9, 11,000 feet up; there it sinks straight down. Its weight, 12,171 pounds, and its lift over drag, 0.3, are as printed. Sources: the drogues and the main parachutes: Table 3-I; the weight at the entry, the lift over drag and the most g: NASA SP-4029 (Selected Mission Weights; Entry, Splashdown, and Recovery); the heights, 24,000 and 11,000 feet: NASA, 60 Years Ago: Apollo Parachute Development and Testing.

Rows not used, and how far the path passes from them:

- Third midcourse correction, ignition (103:59:54), Apollo 8: 3,704.5 km

**A misprint in the report:** the third midcourse correction's ignition (103:59:54) is printed 165,561.5 n mi up, 1,990.5 n mi below its cutoff 14 seconds later
(167,552.0 n mi), while the craft fell toward Earth at 4,299 ft/s. Followed from the Moon's rows, the craft passes about 2,000 n mi from the ignition's place, so
the ignition is not used; the cutoff is, and the burn of 4.8 ft/s is left in the coast before it.

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Report" is the Apollo 8 Mission Report (MSC-PA-R-69-1), whose times are from range zero,
12:51:00 G.m.t. on December 21, 1968; "SP-4029" is NASA's Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_08a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1968-12-21 12:51:01 | Range zero 12:51:00 G.m.t., lift-off 00:00:00.7: report, section 3 and Table 3-I. The path starts at lift-off, at Launch Complex 39A. Crew: SP-4029. |
| Toward the Moon | 1968-12-21 15:41:37 | S-IVB ignition 2:50:37.1, cutoff 2:55:55.5 (five minutes), 9.25 N, 166.55 W: report, Table 5-II. |
| Into orbit | 1968-12-24 09:59:20 | Lunar orbit insertion ignition 69:08:20.4 at 163.98 W on the Moon, its far side; cutoff 69:12:27.3 (four minutes): Table 5-II. SP-4029: "an orbit of 168.5 by 60.0 n mi". The path's first orbit, from the report's rows: 165.1 by 59.8 n mi, 306 by 111 km above the Moon's mean radius (scientific-inconsistencies.md, 93). |
| Earthrise | 1968-12-24 16:37:19 | "On December 24, 1968, Apollo 8 astronauts Frank Borman, Jim Lovell, and Bill Anders became the first humans to witness the Earth rising above the moon's barren surface"; NASA's reconstruction of the moment begins at "16:37:19.0 Universal Time, and 75:46:19.0 Mission Elapsed Time": https://science.nasa.gov/svs/earthrise-in-4k (NASA SVS 4593). No page read gives the second of the photograph itself. "Earthrise", AS08-14-2383: SP-4029. |
| Toward home | 1968-12-25 06:10:17 | Transearth injection ignition 89:19:16.6 at 174.78 E on the Moon, cutoff 89:22:40.3 (203.7 s): Table 5-II and SP-4029, "after ten revolutions and 20 hours 10 minutes 13.0 seconds in lunar orbit". The path goes 10.07 times round the Moon from insertion to this burn's end. |
| Into the air | 1968-12-27 15:37:13 | Entry interface (400,000 feet) 146:46:12.8 at 36,221 ft/s (11.0 km/s): report, Table 5-V. Landing 147:00:42 (Table 3-I), 15:51:42 GMT (SP-4029), at 8.125 N, 165.020 W by the recovery ship (Table 5-V); "the primary recovery ship USS Yorktown": report, section 1. The path ends there, on the sea. |
| Home | 1968-12-27 15:51:42 | The landing given in the row above, where the path ends. The clock stops a day later. |
