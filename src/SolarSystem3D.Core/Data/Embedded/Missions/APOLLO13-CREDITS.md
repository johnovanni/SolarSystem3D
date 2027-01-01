# Paths of Apollo 13: sources and credits

`apollo13.paths` is made by `tools/missions/build_apollo_paths.py apollo13` from `tools/missions/apollo/apollo13.json`, and the tool also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA. Apollo 13 Mission Report, MSC-02680, September 1970 (https://apollojournals.org/alsj/a13/A13_MissionReport.pdf).

**Odyssey** (here -913), the command and service module, with Jim Lovell, Jack Swigert and Fred Haise: from the launch on April 11, 1970, to the splashdown on
April 17; from 138:01:48 the command module and the lunar module, the service module cast off. **Aquarius** (-913500), the lunar module, the crew's lifeboat, from
its release an hour before the entry until it met Earth's air, followed under gravity alone.

**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table "Trajectory Parameters" a coast follows
gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most 30 m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must
be within 200 km near the Moon and 800 km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.
"Halves apart" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.

It is stored from Earth's center, and from the Moon's within 66,000 km of it.

## The rows

Each as printed; the page, and how it was read.

| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Odyssey | Earth parking orbit insertion | Earth | 0:12:40 | | | | | | | Table 3-I, PDF page 13: S-IVB engine cutoff 00:12:30 (the text layer's column is shifted: the times taken in order) | text layer, against the page; insertion is cutoff + 10 s; the place and speed followed back from the S-IVB second ignition, under gravity | yes |
| Odyssey | S-IVB second ignition | Earth | 2:35:46.4 | 22.48 S | 142.45 E | 105.39 | 25,573.1 | 0.032 | 65.708 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | S-IVB second cutoff | Earth | 2:41:37.2 | 9.39 S | 166.45 E | 175.71 | 35,562.6 | 7.182 | 59.443 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Translunar injection | Earth | 2:41:47.2 | 8.92 S | 167.21 E | 182.45 | 35,538.4 | 7.635 | 59.318 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Command and service module/S-IVB separation | Earth | 3:06:38.9 | 27.03 N | 129.67 W | 3,778.54 | 25,027.8 | 45.034 | 72.297 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Docking (with Aquarius, on the S-IVB) | Earth | 3:19:08.8 | 30.21 N | 118.10 W | 5,934.9 | 21,881.4 | 51.507 | 79.351 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Spacecraft/S-IVB separation | Earth | 4:01:00.8 | 31.95 N | 105.30 W | 12,455.83 | 16,619.0 | 61.092 | 91.491 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | First midcourse correction, ignition | Earth | 30:40:49.6 | 22.93 N | 101.85 W | 121,381.93 | 4,682.5 | 77.464 | 112.843 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | First midcourse correction, cutoff | Earth | 30:40:53.1 | 22.80 N | 101.86 W | 121,385.43 | 4,685.6 | 77.743 | 112.751 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Second midcourse correction, ignition | Earth | 61:29:43.5 | 20.85 N | 159.70 E | 188,371.38 | 3,065.8 | 79.364 | 115.464 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Second midcourse correction, cutoff | Earth | 61:30:17.7 | 20.74 N | 159.56 E | 188,393.19 | 3,093.2 | 79.934 | 116.54 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Transearth injection, ignition | Moon | 79:27:39.0 | 3.73 N | 65.46 E | 5,465.26 | 4,547.7 | 72.645 | -116.308 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Transearth injection, cutoff | Moon | 79:32:02.8 | 3.62 N | 64.77 E | 5,658.68 | 5,020.2 | 64.784 | -117.886 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Third midcourse correction, ignition | Earth | 105:18:28.0 | 19.63 N | 136.84 W | 152,224.32 | 4,457.8 | -79.673 | 114.134 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Third midcourse correction, cutoff | Earth | 105:18:42.0 | 19.50 N | 136.90 W | 152,215.52 | 4,456.6 | -79.765 | 114.242 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Fourth midcourse correction, ignition | Earth | 137:39:51.5 | 11.35 N | 113.39 E | 37,808.58 | 10,109.1 | -72.369 | 118.663 | Table 4-II, PDF page 18 (report page 4-3) | page image at 4x; the speed's second digit is a blot: 0, as the cutoff's 10 114.6 | yes |
| Odyssey | Fourth midcourse correction, cutoff | Earth | 137:40:13.0 | 11.34 N | 113.32 E | 37,776.05 | 10,114.6 | -72.373 | 118.66 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Service module separation | Earth | 138:01:48.0 | 10.88 N | 108.77 E | 35,694.93 | 10,405.9 | -71.941 | 118.824 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey, Aquarius | Undocking | Earth | 141:30:00.2 | 1.23 S | 77.55 E | 11,257.48 | 17,465.9 | -60.548 | 120.621 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |
| Odyssey | Entry interface | Earth | 142:40:45.7 | 28.23 S | 173.44 E | 65.83 | 36,210.6 | -6.269 | 77.21 | Table 4-II, PDF page 18 (report page 4-3) | page image, every digit checked by eye at 4x, 2026-12-21 | yes |

## How each part was made

| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |
|---|---|---|---|---|---|---|
| Odyssey | Lift-off | Earth parking orbit insertion | the launch: from the pad, smooth and over the turning Earth | | | |
| Odyssey | Earth parking orbit insertion (0:12:40) | S-IVB second ignition (2:35:46.4) | in orbit, 1.6 times round: two halves eased together | not tried (in orbit) |  | 0.0 km apart |
| Odyssey | S-IVB second ignition (2:35:46.4) | S-IVB second cutoff (2:41:37.2) | a burn: smooth from one row to the next | | | |
| Odyssey | S-IVB second cutoff (2:41:37.2) | Translunar injection (2:41:47.2) | a burn: smooth from one row to the next | | | |
| Odyssey | Translunar injection (2:41:47.2) | Command and service module/S-IVB separation (3:06:38.9) | through both places | 27.3 m/s | 12.7 m/s | 10.5 km apart |
| Odyssey | Command and service module/S-IVB separation (3:06:38.9) | Docking (with Aquarius, on the S-IVB) (3:19:08.8) | two halves eased together | 47.5 m/s | 39.6 m/s | 35.3 km apart |
| Odyssey | Docking (with Aquarius, on the S-IVB) (3:19:08.8) | Spacecraft/S-IVB separation (4:01:00.8) | through both places | 17.0 m/s | 9.0 m/s | 32.3 km apart |
| Odyssey | Spacecraft/S-IVB separation (4:01:00.8) | First midcourse correction, ignition (30:40:49.6) | through both places | 15.1 m/s | 5.0 m/s | 772.2 km apart |
| Odyssey | First midcourse correction, ignition (30:40:49.6) | First midcourse correction, cutoff (30:40:53.1) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 524.3 km apart, less the way flown) | | | |
| Odyssey | First midcourse correction, cutoff (30:40:53.1) | Second midcourse correction, ignition (61:29:43.5) | through both places | 0.1 m/s | 1.7 m/s | 96.6 km apart |
| Odyssey | Second midcourse correction, ignition (61:29:43.5) | Second midcourse correction, cutoff (61:30:17.7) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 679.6 km apart, less the way flown) | | | |
| Odyssey | Second midcourse correction, cutoff (61:30:17.7) | Transearth injection, ignition (79:27:39.0) | through both places | 1.2 m/s | 0.7 m/s | 31.0 km apart |
| Odyssey | Transearth injection, ignition (79:27:39.0) | Transearth injection, cutoff (79:32:02.8) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 9.9 km apart, less the way flown) | | | |
| Odyssey | Transearth injection, cutoff (79:32:02.8) | Third midcourse correction, ignition (105:18:28.0) | through both places | 0.6 m/s | 2.2 m/s | 98.0 km apart |
| Odyssey | Third midcourse correction, ignition (105:18:28.0) | Third midcourse correction, cutoff (105:18:42.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 652.7 km apart, less the way flown) | | | |
| Odyssey | Third midcourse correction, cutoff (105:18:42.0) | Fourth midcourse correction, ignition (137:39:51.5) | through both places | 0.5 m/s | 1.0 m/s | 76.0 km apart |
| Odyssey | Fourth midcourse correction, ignition (137:39:51.5) | Fourth midcourse correction, cutoff (137:40:13.0) | a burn: smooth, both ends placed by the row at its end (the two rows' places are 9.5 km apart, less the way flown) | | | |
| Odyssey | Fourth midcourse correction, cutoff (137:40:13.0) | Service module separation (138:01:48.0) | through both places | 6.2 m/s | 6.5 m/s | 8.3 km apart |
| Odyssey | Service module separation (138:01:48.0) | Undocking (141:30:00.2) | through both places | 1.8 m/s | 2.0 m/s | 23.4 km apart |
| Odyssey | Undocking (141:30:00.2) | Entry interface (142:40:45.7) | two halves eased together | 1.6 m/s | 36.7 m/s | 49.3 km apart |
| Odyssey | Entry interface | Drogue parachutes | falling through the air, steered over its splashdown place: down to 57 km after 91 s, up again to 58 km, and the drogues at 7.3 km; slowed by up to 5.56 g | | | |
| Odyssey | Drogue parachutes | Main parachutes | straight down on the two drogue parachutes, opened 24,000 feet up | | | |
| Odyssey | Main parachutes | Splashdown | straight down on the main parachutes, opened 11,000 feet up, to the splashdown: 9.7 m/s at the sea | | | |
| Aquarius | Undocking | Entry | followed on under gravity alone to Earth's air, 400,000 feet up | does not converge |  | 0.0 km apart |

The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at 142:48:47.0, slowed by at most 5.56 g, as printed. The main parachutes open at 142:49:37.0, 11,000 feet up; there it sinks straight down. Its weight, 12,361.4 pounds, and its lift over drag, 0.291, are as printed. Sources: no time printed for its parachutes: the drogues 354 s before the splashdown, the average of Apollo 8, 10, 11, 12, 14, 16 and 17; no time printed for the main parachutes: 50 s after the drogues, the average of Apollo 8, 10, 12, 15, 16 and 17; the weight at the entry, the lift over drag and the most g: NASA SP-4029 (Selected Mission Weights; Entry, Splashdown, and Recovery); the heights, 24,000 and 11,000 feet: NASA, 60 Years Ago: Apollo Parachute Development and Testing.

**Heights near Earth** are "above launch pad" in this table: from Earth's center they are the pad's distance from it, 6,373.3 km, and the height.
**Two kinds of latitude.** At the first three midcourse corrections the latitude at the ignition is 0.11 to 0.13 degrees over the one at the cutoff, seconds later: 520 to 680 km at that distance. The difference is that between the latitude of the ground below, geodetic, and the craft's own seen from Earth's center. With the cutoff's places the coasts around the second and third corrections fit gravity within 2.2 m/s; with the ignition's they are up to 12 m/s off. The cutoff's places are used.

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Report" is the Apollo 13 Mission Report (MSC-02680), whose times are from range zero, 19:13:00 G.m.t.
on April 11, 1970 (Table 3-I, PDF page 13); "SP-4029" is NASA's Apollo by the Numbers, https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_13a_Summary.htm .

| Event | In the app | Page |
|---|---|---|
| Launch | 1970-04-11 19:13:01 | Range zero 19:13:00, lift-off 19:13:00.65: Table 3-I. The path starts at lift-off, at Launch Complex 39A. "planned as a lunar landing in the Fra Mauro" highlands: report, section 1. |
| Toward the Moon | 1970-04-11 21:48:46 | S-IVB second ignition 2:35:46.4 at 22.48 S, 142.45 E (over the Pacific), cutoff 2:41:37.2: Table 4-II. |
| An oxygen tank fails | 1970-04-14 03:07:54 | "at 055:54:53.555, telemetry from the spacecraft was lost almost totally": SP-4029; "the pressure in cryogenic oxygen tank 2 began to rise at an abnormally high rate and, within about 100 seconds, the tank abruptly lost pressure", "the bay 4 panel separated": report, sections 1 and 5. |
| Back on course | 1970-04-14 08:42:44 | Second midcourse correction, descent propulsion, 61:29:43.5, 34.2 s, 37.8 ft/s: Tables 4-II and 4-III; "to place the spacecraft once again on a free-return trajectory": report, section 1. |
| Around the Moon | 1970-04-15 00:33:50 | The path's nearest point to the Moon, 268 km above its mean radius, at 77:20:50. The report's Table 4-III (PDF page 20) gives the pericynthion predicted after the second correction: 77:20:57, "136.?" miles above the landing site (about 252 km; scientific-inconsistencies.md, 102). |
| Toward home | 1970-04-15 02:40:39 | Transearth injection ignition 79:27:39.0, cutoff 79:32:02.8 (263.8 s): Tables 4-II and 4-III; "2 hours after passing pericynthion", "moved the earth landing point from the Indian Ocean to the South Pacific": report, section 1. |
| Service module cast off | 1970-04-17 13:14:48 | Service module separation 138:01:48.0: Table 4-II; "separated 4-3/4 hours before entry, affording the crew an opportunity to observe and photograph the damaged bay 4 area": report, section 3. |
| Aquarius cast off | 1970-04-17 16:43:01 | Undocking 141:30:00.2: Table 4-II; "The lunar module was jettisoned 1 hour before entry": report, section 1. Its path is followed under gravity alone until it meets Earth's air, at 17:53:43 UTC. "some pieces of the LM survived entry ... struck the open sea between Samoa and New Zealand": SP-4029. |
| Into the air | 1970-04-17 17:53:46 | Entry interface 142:40:45.7 at 36,210.6 ft/s (11.0 km/s): Table 4-II; landing 142:54:41 "reported as 21 degrees 38 minutes 24 seconds south latitude and 165 degrees 21 minutes 42 seconds west longitude": report, section 1; "18:07:41 GMT", "U.S.S. Iwo Jima": SP-4029. |
| Home | 1970-04-17 18:07:41 | The landing given in the row above, where the path ends. The clock stops a day later. |
