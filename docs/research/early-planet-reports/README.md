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

## Vega 1 and 2

Determination of the Venus Flyby Orbits of the Soviet Vega Probes Using VLBI Techniques, J. Ellis and T. P. McElrath, JPL TDA Progress Report 42-93, May 15, 1988: https://ipnpr.jpl.nasa.gov/progress_report/42-93/93Y.html

- [PDF page 2](vega/page-002.png): how near each was aimed to pass, 45,200 and 30,500 km from the center of Venus, and when the engines fired: two days before, and 14 after
- [PDF page 7](vega/page-007.png): Table 1, the tracking, and Table 3, the orbits past Venus. The frame, "plane of sky", is not explained: see VEGA1-CREDITS.md

VEGA Pathfinder Navigation for Giotto Halley Encounter, JPL TDA Progress Report 42-87, 1986 (https://ntrs.nasa.gov/citations/19870005923), was used as a check only: Vega 1's last correction, and that Vega 2 needed none.

An Overview of the Soviet Vega Balloon Experiment and Studies of the Atmosphere of Venus, R. Z. Sagdeev and others, NASA TM-88516, May 1986 (https://ntrs.nasa.gov/citations/19870009888), is a translation from the Soviet journal Pis'ma v Astronomicheskii Zhurnal 12 (1986). The journal's own rights are not stated: its pages are not
in the repository, only what was read from them, which is the times of the entries, the parachutes and the landings, by the arrival of the signal on Earth, and the heights of the balloons.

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
| vega-jpl-tda-42-93.pdf | 517,720 bytes | 2026-12-24 | https://ipnpr.jpl.nasa.gov/progress_report/42-93/93Y.PDF | Determination of the Venus Flyby Orbits of the Soviet Vega Probes Using VLBI Techniques, JPL TDA Progress Report 42-93, May 15, 1988 | `ce4aaa38f5aee9cdceadad77b20381ca138a0eeb1039745eb71b38c482d5a90e` |
| vega-jpl-tda-42-87.pdf | 686,113 bytes | 2026-12-24 | https://ntrs.nasa.gov/citations/19870005923 | VEGA Pathfinder Navigation for Giotto Halley Encounter, JPL TDA Progress Report 42-87, November 15, 1986 | `111f9e715c19249ba8e053711ec611cea3d5458d46b2cb34bc267318ab11bc04` |
| vega-jpl-tda-42-85.pdf | 390,320 bytes | 2026-12-24 | https://ntrs.nasa.gov/citations/19860018820 | The Venus Balloon Project, C. T. Stelzried and others, JPL TDA Progress Report 42-85, January-March 1986 | `e676f858cc0ebc68f84827291e61c026f69c470a45b918e0ec158379aced13ec` |
| vega-nasa-tm-88516.pdf | 6,150,684 bytes | 2026-12-24 | https://ntrs.nasa.gov/citations/19870009888 | An Overview of the Soviet Vega Balloon Experiment and Studies of the Atmosphere of Venus, NASA TM-88516, May 1986, a translation of Pis'ma v Astronomicheskii Zhurnal 12, no. 1 (1986) | `e8f1a5c8ce325f443d93ab0269a63dad92a5dfd0859ba23c5f749f8c0a909417` |
| vega1-balloon-vg1bl_rdr.dat | 265,200 bytes | 2026-12-24 | https://atmos.nmsu.edu/PDS/data/vega_5001/data/vg1bl_rdr.dat | Vega 1's balloon, NASA Planetary Data System, vega_5001 | `1fdfe4320e802ed63d9b24ee27ebecbee41a5b1cc16b9446c98e985751b44001` |
| vega2-balloon-vg2bl_rdr.dat | 265,200 bytes | 2026-12-24 | https://atmos.nmsu.edu/PDS/data/vega_5001/data/vg2bl_rdr.dat | Vega 2's balloon, likewise | `a933a0e510857b8db09c0ede90be1a4ce556c0dde463a93b895e353dbbbf48b6` |
| vega2-lander-vg2lr.dat | 21,119 bytes | 2026-12-24 | https://atmos.nmsu.edu/PDS/data/vega_5001/data/vg2lr.dat | Vega 2's lander, likewise | `f838b875b915f6cc8a6e00507795033efc4d4fc5182dec5a9855752c3ca976cd` |
| vega-halley-vega.1-17.04.1984.bsp | 22,528 bytes | 2026-12-24 | https://naif.jpl.nasa.gov/pub/naif/VEGA/kernels/spk/vega.1-17.04.1984.bsp | Both craft and Halley's Comet, March 1 to 17, 1986, NAIF | `08eea588b29bea247b0005d4b0f22d9c70d2fecb5605f674943a59769de0c3e2` |
| vega1-russian-vega1_tr.res | 144,124 bytes | 2026-12-23 | https://naif.jpl.nasa.gov/pub/naif/VEGA/misc/ducma/vega1_tr.res | Vega 1's places, July to November 1985: a check only | `cbe1b468f23c106391775c6d5eef3115b03f9d09b7e6d0dbdc99037ddd22ef03` |
| vega-russian-ducma.res | 848,646 bytes | 2026-12-23 | https://naif.jpl.nasa.gov/pub/naif/VEGA/misc/ducma/ducma.res | Both craft, 1985 and after the comet in 1986: a check only | `a37bd47eb59703052c16252afdec9bd77512232d91642c7fb8694ea4acab3c7a` |
