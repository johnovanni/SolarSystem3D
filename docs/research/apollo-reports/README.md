# The Apollo mission reports' pages

The pages of NASA's Apollo mission reports that the app's Apollo paths were read from (tools/missions/apollo/*.json), kept so that every number
can be checked against its page. Each table row's digits were read from these images by eye, at 3x to 5x; where a row is not used, its
mission's credits page (src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO*-CREDITS.md) says why, and docs/research/scientific-inconsistencies.md
lists what disagrees. The reports are works of the US government (NASA), in the public domain. The whole reports are kept outside git, in
private/apollo-reports/. Written by tools/missions/keep_report_pages.py.

## Apollo 8

Apollo 8 Mission Report, MSC-PA-R-69-1, February 1969: https://apollojournals.org/alsj/a410/A08_MissionReport.pdf

- [PDF page 13](apollo8/page-013.png): Table 3-I, sequence of events: range zero 12:51:00 G.m.t., lift-off, entry, landing 147:00:42
- [PDF page 50](apollo8/page-050.png): Table 5-II, trajectory parameters: launch to lunar orbit circularization
- [PDF page 51](apollo8/page-051.png): Table 5-II, concluded: transearth injection and the third midcourse correction (its ignition height misprinted)
- [PDF page 53](apollo8/page-053.png): Table 5-V, entry trajectory parameters: the entry interface and the landing point

## Apollo 10

Apollo 10 Mission Report, MSC-00126, August 1969: https://www.ibiblio.org/apollo/Documents/A10_MissionReport.pdf

- [PDF page 15](apollo10/page-015.png): Table 3-I, sequence of events, concluded: docking, ascent stage jettison 108:24:36, entry, landing 192:03:23
- [PDF page 50](apollo10/page-050.png): Table 6-II, trajectory parameters, all rows (three launch rows misprinted)
- [PDF page 54](apollo10/page-054.png): Table 6-VII, entry trajectory parameters: the entry interface and the landing point

Apollo/Saturn V Postflight Trajectory AS-505, D5-15560-5, The Boeing Company, July 17, 1969, for NASA: https://www.ibiblio.org/apollo/Documents/as-505-postflight-trajectory.pdf

- [PDF page 52](apollo10/as505-page-052.png): Table 3-I, times of significant events: S-IC center engine cutoff 135.16 s, outboard 161.63 s, S-IVB restart preparations 8,629.26 s
- [PDF page 54](apollo10/as505-page-054.png): Table 3-III, engine cutoff conditions (printed sideways): heights, speeds, path angles, headings and ranges at each cutoff

## Apollo 11

Apollo 11 Mission Report, MSC-00171, November 1969 (1971 edition): https://apollojournals.org/alsj/a11/a11MIssionReport_1971015566.pdf

- [PDF page 16](apollo11/page-016.png): Table 3-I, sequence of events: range zero 13:32:00 G.m.t., landing 102:45:39.9, lift-off 124:22:00.8, landing 195:18:35
- [PDF page 86](apollo11/page-086.png): Table 7-II, trajectory parameters, all rows (the ejection's and terminal phase finalization's heights misprinted)
- [PDF page 91](apollo11/page-091.png): Table 7-VII, entry trajectory parameters, and 'landed ... at longitude 169.15 W and latitude 13.30 N'

## Apollo 12

Apollo 12 Mission Report, MSC-01855, March 1970: https://apollojournals.org/alsj/a12/A12_MissionReport.pdf

- [PDF page 59](apollo12/page-059.png): Table 5-I, sequence of events: range zero 16:22:00 G.m.t.
- [PDF page 60](apollo12/page-060.png): Table 5-I, concluded: lunar landing, lift-off, ascent stage jettison 147:59:32, entry, landing 244:36:25
- [PDF page 87](apollo12/page-087.png): Table 5-III, trajectory parameters, all rows
- [PDF page 91](apollo12/page-091.png): Table 5-VI, lunar orbit maneuver summary: the ascent stage in orbit at 142:10:59.9, firing times
- [PDF page 96](apollo12/page-096.png): Table 5-IX, entry trajectory parameters: the entry interface

## Apollo 13

Apollo 13 Mission Report, MSC-02680, September 1970: https://apollojournals.org/alsj/a13/A13_MissionReport.pdf

- [PDF page 13](apollo13/page-013.png): Table 3-I, sequence of events: range zero 19:13:00 G.m.t., April 11, 1970; S-IVB cutoff 00:12:30; landing 142:54:41
- [PDF page 18](apollo13/page-018.png): Table 4-II, trajectory parameters, all rows (heights near Earth above the launch pad)

## Apollo 14

Apollo 14 Mission Report, MSC-04112, March 1971, chapter 6 (Trajectory), in the Apollo Lunar Surface Journal's web edition: https://apollojournals.org/alsj/a14/a14mr06.htm

- [a14mr06.htm](apollo14/a14mr06.htm): Table 6-I, sequence of events (range zero 21:03:02 G.m.t., January 31, 1971; firing times), and Table 6-III, trajectory parameters, all rows

## Apollo 15

Apollo 15 Mission Report, chapter 3 (Trajectory), in the Apollo Lunar Surface Journal's web edition: https://apollojournals.org/alsj/a15/a15mr-3.htm

- [a15mr001.jpg](apollo15/a15mr001.jpg): Table 3-I, sequence of events (range zero 13:34:00 G.m.t., July 26, 1971)
- [a15mr003.gif](apollo15/a15mr003.gif): Table 3-III, trajectory parameters, all rows
- [a15mr004.jpg](apollo15/a15mr004.jpg): Table 3-IV, definitions (the height at the Moon above a ball through the landing site)
- [a15mr005.jpg](apollo15/a15mr005.jpg): Table 3-V, maneuver summary (firing times and changes of speed)

## Apollo 16

Apollo 16 Mission Report, MSC-07230, August 1972, chapter 3 (Trajectory): https://apollojournals.org/alsj/a16/A16_MissionReport.pdf

- [PDF page 15](apollo16/page-015.png): Table 3-I, sequence of events (range zero 17:54:00 G.m.t., April 16, 1972)
- [PDF page 17](apollo16/page-017.png): Table 3-III, trajectory parameters, all rows
- [PDF page 18](apollo16/page-018.png): Table 3-IV, definitions (the height at the Moon above a ball through the landing site)
- [PDF page 19](apollo16/page-019.png): Table 3-V, maneuver summary (firing times and changes of speed)

## Apollo 17

Apollo 17 Mission Report, JSC-07904, chapter 3 (Trajectory): https://apollojournals.org/alsj/a17/A17_MissionReport.pdf

- [PDF page 20](apollo17/page-020.png): Table 3-I, sequence of events (range zero 342:05:33:00 G.m.t., that is December 7, 1972, 05:33:00)
- [PDF page 22](apollo17/page-022.png): Table 3-III, trajectory parameters, all rows
- [PDF page 24](apollo17/page-024.png): Table 3-V, maneuver summary (firing times and changes of speed)
- [PDF page 27](apollo17/page-027.png): Section 3.3.4, where the ascent stage struck the Moon; section 3.4, the landing place
