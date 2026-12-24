# The early planetary missions' report pages

The pages of JPL's reports that the paths of Mariner 4 and Viking 1 and 2 were read from (tools/missions/build_early_paths.py), kept so that every number can be
checked against its page. The digits were read from these pages by eye, enlarged. What disagrees is in docs/research/scientific-inconsistencies.md. The reports were
made for NASA by the Jet Propulsion Laboratory and are given out by NASA's technical reports server; the pages here are from a report without a copyright notice. Written by tools/missions/keep_early_report_pages.py.

## Mariner 4

Mariner Mars 1964 Project Report: Mission Operations, JPL Technical Report 32-881, June 15, 1966: https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf
Copyright 1966, Jet Propulsion Laboratory, California Institute of Technology: its pages are not in the repository, only what was read from each. The whole report can be downloaded from the address above.

- PDF page 15: the launch, 1964-11-28 14:22:01.309 GMT, and the climb
- PDF page 17: Table 2, the state at injection and after the course correction, from Earth: where the cruise starts
- PDF page 19: Table 3, the orbits around the Sun before and after the correction: the check on the cruise
- PDF page 20: Table 4, the orbit past Mars fitted to the tracking (two decimal points misprinted: a is -2,209.2 km, not -22,092, and e 6.9753, not 0.69753)

## Viking 1 and 2

Viking Navigation, JPL Publication 78-38, W. J. O'Neil and others, November 15, 1979: https://ntrs.nasa.gov/api/citations/19800012912/downloads/19800012912.pdf

- [PDF page 58](viking/page-058.png): Table 3, the orbits away from Earth, after the Centaur let go
- [PDF page 59](viking/page-059.png): Table 4, the orbits around the Sun, before and after the first course correction
- [PDF page 64](viking/page-064.png): Table 5, the orbits past Mars before the burn, and when the corrections and the burns were
- [PDF page 65](viking/page-065.png): Table 6, orbiter 1's orbits, from the first
- [PDF page 71](viking/page-071.png): Table 7, orbiter 2's orbits, from the first
- [PDF page 74](viking/page-074.png): Table 8, when the engines fired to trim the orbits: the check on where the tracked orbits are joined
- [PDF page 183](viking/page-183.png): Table 2 of its chapter, the corrections, their size, and where each led
- [PDF page 194](viking/page-194.png): Tables 6 and 7 of its chapter, the burns into orbit: start, length and size
- [PDF page 261](viking/page-261.png): the landers let go: the time for Viking 2, 247/19:19:29
- [PDF page 266](viking/page-266.png): Table 9, the landers' way down, reconstructed: separation, burn, entry
- [PDF page 282](viking/page-282.png): Table 16, lander 1 through the air: times, heights and places
- [PDF page 283](viking/page-283.png): Table 17, lander 2 through the air: times, heights and places

## Venera 9 and 10

Trajectory and Guidance Parameters in Flight Control of the Venera 9 and Venera 10 Spacecraft, NASA TM-75120, S. K. Abramovich and others, June 1977: https://ntrs.nasa.gov/api/citations/19770020229/downloads/19770020229.pdf
A translation of a paper in the Soviet journal Kosmicheskiye Issledovaniya 14 (1976), 667-673. NASA marks it "Unclassified - Unlimited", but the journal's own rights are not stated: its pages are not in the
repository, only what was read from them. The whole report can be downloaded from the address above.

- The times of the way to Venus, of the entries and the landings, the points aimed at, the four burns, the first orbit of each craft, and Figure 5, how the orbits changed over 110 turns. The page after the first
  correction has only two figures in the scan: the numbers that should be there are missing.

Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus, NASA TM-75726, V. V. Kerzhanovich and others, August 1979: https://ntrs.nasa.gov/api/citations/19800014751/downloads/19800014751.pdf
A translation of a report of the Academy of Sciences of the USSR of 1979, by the people who measured the winds. NASA marks it "Unclassified"; the rights in the report itself are not stated, so its pages are not in the repository either.

- Figure 4, the wind against the height for Venera 9 and 10 (curve 2) and Venera 12 (dots), and Figure 6, a small graph for Venera 7: read off by eye.

## The whole files

Each whole report or document is kept outside git, in private/early-planet-reports/ on the owner's computer, under the name below. To find it again,
download it from its address; its SHA-256 fingerprint (`Get-FileHash` in PowerShell, `sha256sum` elsewhere) shows whether the copy is the same file.
The date is when it was downloaded.

| File | Size | Downloaded | Address | What it is | SHA-256 |
|---|---|---|---|---|---|
| mariner4-jpl-tr-32-881.pdf | 13,622,920 bytes | 2026-12-23 | https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf | Mariner Mars 1964 Project Report: Mission Operations, JPL Technical Report 32-881, June 15, 1966 | `865066503ecb86c533adc13986f2c99b59da31060f3d0fb9a59b9d53c09cadb1` |
| viking-jpl-78-38.pdf | 15,391,047 bytes | 2026-12-23 | https://ntrs.nasa.gov/api/citations/19800012912/downloads/19800012912.pdf | Viking Navigation, JPL Publication 78-38, W. J. O'Neil and others, November 15, 1979 | `397357d87618e0d998b0e56439f2e288059806a305640f400ae62f3d9bb85f65` |
| venera-nasa-tm-75120.pdf | 716,780 bytes | 2026-12-23 | https://ntrs.nasa.gov/api/citations/19770020229/downloads/19770020229.pdf | Trajectory and Guidance Parameters in Flight Control of the Venera 9 and Venera 10 Spacecraft, NASA TM-75120, June 1977 | `85cbcf44a51f7a63e9dcabe79c8f96d498d1fc0976c096254bf41bae1d3f5a45` |
| venera-winds-nasa-tm-75726.pdf | 1,165,877 bytes | 2026-12-23 | https://ntrs.nasa.gov/api/citations/19800014751/downloads/19800014751.pdf | Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus, NASA TM-75726, August 1979 | `3e4a84a39cee6d7aacc2885bb4735efafc1ee1700fbd4abaeac9d15979e572ed` |
