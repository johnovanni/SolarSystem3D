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

Saturn V Launch Vehicle Flight Evaluation Report, AS-507, Apollo 12 Mission, MPR-SAT-FE-70-1, NASA George C. Marshall Space Flight Center, January 30, 1970: https://www.ibiblio.org/apollo/Documents/lvfea-AS507-Apollo12.pdf

- [PDF page 42](apollo12/as507-page-042.png): Table 2-2, times: guidance reference release, separations, parking orbit insertion, the restart (second ignition, STDV open)
- [PDF page 53](apollo12/as507-page-053.png): Section 4, the flight azimuth, 72.029 degrees
- [PDF page 60](apollo12/as507-page-060.png): Table 4-2, cutoffs: the second stage's center engine, the check on the middle of the climb
- [PDF page 61](apollo12/as507-page-061.png): Table 4-3, separations: the places used
- [PDF page 63](apollo12/as507-page-063.png): Table 4-5, parking orbit insertion
- [PDF page 149](apollo12/as507-page-149.png): Table 10-3, guidance: insertion and second ignition along the guidance axes
- [PDF page 153](apollo12/as507-page-153.png): Figure 10-4, the hydrogen vent's thrust in the parking orbit

## Apollo 13

Apollo 13 Mission Report, MSC-02680, September 1970: https://apollojournals.org/alsj/a13/A13_MissionReport.pdf

- [PDF page 13](apollo13/page-013.png): Table 3-I, sequence of events: range zero 19:13:00 G.m.t., April 11, 1970; S-IVB cutoff 00:12:30; landing 142:54:41
- [PDF page 18](apollo13/page-018.png): Table 4-II, trajectory parameters, all rows (heights near Earth above the launch pad)

## Apollo 14

Apollo 14 Mission Report, MSC-04112, March 1971, chapter 6 (Trajectory), in the Apollo Lunar Surface Journal's web edition: https://apollojournals.org/alsj/a14/a14mr06.htm

- [a14mr06.htm](apollo14/a14mr06.htm): Table 6-I, sequence of events (range zero 21:03:02 G.m.t., January 31, 1971; firing times), and Table 6-III, trajectory parameters, all rows

Saturn V Launch Vehicle Flight Evaluation Report, AS-509, Apollo 14 Mission, MPR-SAT-FE-71-1, NASA George C. Marshall Space Flight Center, April 1, 1971: https://www.ibiblio.org/apollo/Documents/lvfea-AS509-Apollo14.pdf

- [PDF page 35](apollo14/as509-page-035.png): Table 2-2, times: guidance reference release, separations, parking orbit insertion
- [PDF page 36](apollo14/as509-page-036.png): Table 2-2, continued: Time Base 6 (restart preparation) and the second ignition (STDV open)
- [PDF page 52](apollo14/as509-page-052.png): Table 4-2, cutoffs: the second stage's center engine, the check on the middle of the climb
- [PDF page 53](apollo14/as509-page-053.png): Table 4-3, separations: the places used
- [PDF page 54](apollo14/as509-page-054.png): Table 4-4, parking orbit insertion
- [PDF page 131](apollo14/as509-page-131.png): Table 9-2, guidance: insertion, Time Base 6 and translunar injection along the guidance axes
- [PDF page 132](apollo14/as509-page-132.png): Figure 9-3, the hydrogen vent's thrust in the parking orbit

## Apollo 15

Apollo 15 Mission Report, chapter 3 (Trajectory), in the Apollo Lunar Surface Journal's web edition: https://apollojournals.org/alsj/a15/a15mr-3.htm

- [a15mr001.jpg](apollo15/a15mr001.jpg): Table 3-I, sequence of events (range zero 13:34:00 G.m.t., July 26, 1971)
- [a15mr003.gif](apollo15/a15mr003.gif): Table 3-III, trajectory parameters, all rows
- [a15mr004.jpg](apollo15/a15mr004.jpg): Table 3-IV, definitions (the height at the Moon above a ball through the landing site)
- [a15mr005.jpg](apollo15/a15mr005.jpg): Table 3-V, maneuver summary (firing times and changes of speed)

Saturn V Launch Vehicle Flight Evaluation Report, AS-510, Apollo 15 Mission, MPR-SAT-FE-71-2, NASA George C. Marshall Space Flight Center, October 28, 1971: https://www.ibiblio.org/apollo/Documents/lvfea-AS510-Apollo15.pdf

- [PDF page 36](apollo15/as510-page-036.png): Table 2-2, times: guidance reference release, separations, parking orbit insertion
- [PDF page 37](apollo15/as510-page-037.png): Table 2-2, continued: Time Base 6 (restart preparation) and the second ignition (STDV open)
- [PDF page 52](apollo15/as510-page-052.png): Table 4-2, cutoffs: the second stage's center engine, the check on the middle of the climb
- [PDF page 53](apollo15/as510-page-053.png): Table 4-3, separations: the places used
- [PDF page 54](apollo15/as510-page-054.png): Table 4-4, parking orbit insertion
- [PDF page 136](apollo15/as510-page-136.png): Table 9-2, guidance: insertion, Time Base 6 and translunar injection along the guidance axes
- [PDF page 141](apollo15/as510-page-141.png): Figure 9-6, the hydrogen vent's thrust in the parking orbit

## Apollo 16

Apollo 16 Mission Report, MSC-07230, August 1972, chapter 3 (Trajectory): https://apollojournals.org/alsj/a16/A16_MissionReport.pdf

- [PDF page 15](apollo16/page-015.png): Table 3-I, sequence of events (range zero 17:54:00 G.m.t., April 16, 1972)
- [PDF page 17](apollo16/page-017.png): Table 3-III, trajectory parameters, all rows
- [PDF page 18](apollo16/page-018.png): Table 3-IV, definitions (the height at the Moon above a ball through the landing site)
- [PDF page 19](apollo16/page-019.png): Table 3-V, maneuver summary (firing times and changes of speed)

Saturn V Launch Vehicle Flight Evaluation Report, AS-511, Apollo 16 Mission, MPR-SAT-FE-72-1, NASA George C. Marshall Space Flight Center, June 19, 1972: https://www.ibiblio.org/apollo/Documents/lvfea-AS511-Apollo16.pdf

- [PDF page 40](apollo16/as511-page-040.png): Table 2-2, times: guidance reference release, separations, parking orbit insertion
- [PDF page 41](apollo16/as511-page-041.png): Table 2-2, continued: Time Base 6 (restart preparation) and the second ignition (STDV open)
- [PDF page 57](apollo16/as511-page-057.png): Table 4-2, cutoffs: the second stage's center engine, the check on the middle of the climb
- [PDF page 58](apollo16/as511-page-058.png): Table 4-3, separations: the places used
- [PDF page 60](apollo16/as511-page-060.png): Table 4-4, parking orbit insertion
- [PDF page 153](apollo16/as511-page-153.png): Table 9-2, guidance: insertion, Time Base 6 and translunar injection along the guidance axes
- [PDF page 158](apollo16/as511-page-158.png): Figure 9-11, the hydrogen vent's thrust in the parking orbit

## Apollo 17

Apollo 17 Mission Report, JSC-07904, chapter 3 (Trajectory): https://apollojournals.org/alsj/a17/A17_MissionReport.pdf

- [PDF page 20](apollo17/page-020.png): Table 3-I, sequence of events (range zero 342:05:33:00 G.m.t., that is December 7, 1972, 05:33:00)
- [PDF page 22](apollo17/page-022.png): Table 3-III, trajectory parameters, all rows
- [PDF page 24](apollo17/page-024.png): Table 3-V, maneuver summary (firing times and changes of speed)
- [PDF page 27](apollo17/page-027.png): Section 3.3.4, where the ascent stage struck the Moon; section 3.4, the landing place

Saturn V Launch Vehicle Flight Evaluation Report, AS-512, Apollo 17 Mission, MPR-SAT-FE-73-1, NASA George C. Marshall Space Flight Center, February 28, 1973: https://www.ibiblio.org/apollo/Documents/lvfea-AS512-Apollo17.pdf

- [PDF page 40](apollo17/as512-page-040.png): Table 2-2, times: guidance reference release, separations, parking orbit insertion
- [PDF page 41](apollo17/as512-page-041.png): Table 2-2, continued: Time Base 6 (restart preparation) and the second ignition (STDV open)
- [PDF page 61](apollo17/as512-page-061.png): Table 4-2, cutoffs: the second stage's center engine, the check on the middle of the climb
- [PDF page 62](apollo17/as512-page-062.png): Table 4-3, separations: the places used
- [PDF page 64](apollo17/as512-page-064.png): Table 4-4, parking orbit insertion
- [PDF page 146](apollo17/as512-page-146.png): Table 9-2, guidance: insertion, Time Base 6 and translunar injection along the guidance axes
- [PDF page 149](apollo17/as512-page-149.png): Figure 9-4, the hydrogen vent's thrust in the parking orbit

## The whole files

Each whole report or document is kept outside git, in private/apollo-reports/ on the owner's computer, under the name below. To find it again,
download it from its address; its SHA-256 fingerprint (`Get-FileHash` in PowerShell, `sha256sum` elsewhere) shows whether the copy is the same file.
The date is when it was downloaded.

| File | Size | Downloaded | Address | What it is | SHA-256 |
|---|---|---|---|---|---|
| apollo8-A08_MissionReport.pdf | 4,326,428 bytes | 2026-12-21 | https://apollojournals.org/alsj/a410/A08_MissionReport.pdf | Apollo 8 Mission Report, MSC-PA-R-69-1, February 1969 | `355d0aedc55edc5b1549b67fd055f6e70604ffbbc341b4357a6d8791f3feb7f3` |
| apollo10-A10_MissionReport.pdf | 5,984,457 bytes | 2026-12-21 | https://www.ibiblio.org/apollo/Documents/A10_MissionReport.pdf | Apollo 10 Mission Report, MSC-00126, August 1969 | `cfcaacc764b0bcc87e5b6c8e483a18161b4a120f00bb2bc56b5011e00ec8b644` |
| apollo10-as-505-postflight-trajectory.pdf | 7,802,857 bytes | 2026-12-22 | https://www.ibiblio.org/apollo/Documents/as-505-postflight-trajectory.pdf | Apollo/Saturn V Postflight Trajectory AS-505, D5-15560-5, The Boeing Company, July 17, 1969, for NASA | `c2493b4a56eb380f06763f4fbb0d1d9fe891fa4dc0872756c13d1f3d2b02d2ae` |
| apollo11-a11mr71.pdf | 5,675,547 bytes | 2026-12-21 | https://apollojournals.org/alsj/a11/a11MIssionReport_1971015566.pdf | Apollo 11 Mission Report, MSC-00171, November 1969 (1971 edition) | `ad1a4cf43e5435716374b5eb5218307b1f1885bfce15b6cdd65e32d22af6012e` |
| apollo12-A12_MissionReport.pdf | 8,898,073 bytes | 2026-12-21 | https://apollojournals.org/alsj/a12/A12_MissionReport.pdf | Apollo 12 Mission Report, MSC-01855, March 1970 | `8e532702a383f61db463072d50c3c3ed6f92a3988e8aedf555d80c7d0f135934` |
| apollo12-lvfea-AS507-Apollo12.pdf | 13,727,869 bytes | 2026-12-22 | https://www.ibiblio.org/apollo/Documents/lvfea-AS507-Apollo12.pdf | Saturn V Launch Vehicle Flight Evaluation Report, AS-507, Apollo 12 Mission, MPR-SAT-FE-70-1, NASA George C. Marshall Space Flight Center, January 30, 1970 | `145357c51314badd72dc8a0a6f8b70527e617891abeb45e015edde47f5235d6c` |
| apollo13-A13_MissionReport.pdf | 4,612,746 bytes | 2026-12-21 | https://apollojournals.org/alsj/a13/A13_MissionReport.pdf | Apollo 13 Mission Report, MSC-02680, September 1970 | `d97872e1a281bdc93435818b3be3b59edbbd67063c916a7b196fee82908b5778` |
| apollo14-a14mr06.htm | 44,494 bytes | 2026-12-21 | https://apollojournals.org/alsj/a14/a14mr06.htm | Apollo 14 Mission Report, MSC-04112, March 1971, chapter 6 (Trajectory), in the Apollo Lunar Surface Journal's web edition | `64646e76b3ad9a4140500abbaac6890c7eb5c2eb38870e49cb726f2247344cdf` |
| apollo14-lvfea-AS509-Apollo14.pdf | 31,121,201 bytes | 2026-12-22 | https://www.ibiblio.org/apollo/Documents/lvfea-AS509-Apollo14.pdf | Saturn V Launch Vehicle Flight Evaluation Report, AS-509, Apollo 14 Mission, MPR-SAT-FE-71-1, NASA George C. Marshall Space Flight Center, April 1, 1971 | `dbb125b6aee1ab2c2a6a81a63c9aed87fcf65f3fec6325014b2bc5d59c64afe3` |
| apollo15-a15mr-3.htm | 7,257 bytes | 2026-12-21 | https://apollojournals.org/alsj/a15/a15mr-3.htm | Apollo 15 Mission Report, chapter 3 (Trajectory), in the Apollo Lunar Surface Journal's web edition | `036b2059fc1a824c565268032b9875211649a65814be4c0a0f11f287115fe5a2` |
| apollo15-lvfea-AS510-Apollo15.pdf | 15,385,184 bytes | 2026-12-22 | https://www.ibiblio.org/apollo/Documents/lvfea-AS510-Apollo15.pdf | Saturn V Launch Vehicle Flight Evaluation Report, AS-510, Apollo 15 Mission, MPR-SAT-FE-71-2, NASA George C. Marshall Space Flight Center, October 28, 1971 | `bd04c1960a5683d0e1a6258832400ddca7e27685f7b7447b9acc61ceaf2912dd` |
| apollo16-A16_MissionReport.pdf | 8,603,793 bytes | 2026-12-21 | https://apollojournals.org/alsj/a16/A16_MissionReport.pdf | Apollo 16 Mission Report, MSC-07230, August 1972, chapter 3 (Trajectory) | `0c4ed56d991061e44088c1cef472531e74f646947808829fad10336e0052b19c` |
| apollo16-lvfea-AS511-Apollo16.pdf | 16,012,851 bytes | 2026-12-22 | https://www.ibiblio.org/apollo/Documents/lvfea-AS511-Apollo16.pdf | Saturn V Launch Vehicle Flight Evaluation Report, AS-511, Apollo 16 Mission, MPR-SAT-FE-72-1, NASA George C. Marshall Space Flight Center, June 19, 1972 | `32671533224a3f9a105e0bdff0681d26ddee90e5c6c1d47acf87218b8ec851ee` |
| apollo17-A17_MissionReport.pdf | 25,571,538 bytes | 2026-12-21 | https://apollojournals.org/alsj/a17/A17_MissionReport.pdf | Apollo 17 Mission Report, JSC-07904, chapter 3 (Trajectory) | `f22280fdcce520e36a709d51cdbe4b1c052f435e0d7dbba4d4957d3894f58abb` |
| apollo17-lvfea-AS512-Apollo17.pdf | 6,117,527 bytes | 2026-12-22 | https://www.ibiblio.org/apollo/Documents/lvfea-AS512-Apollo17.pdf | Saturn V Launch Vehicle Flight Evaluation Report, AS-512, Apollo 17 Mission, MPR-SAT-FE-73-1, NASA George C. Marshall Space Flight Center, February 28, 1973 | `d5e132e19f930c0c14e57542f1f6034b05dfbf69e7c2e639fb6b1293ba2c53bc` |
