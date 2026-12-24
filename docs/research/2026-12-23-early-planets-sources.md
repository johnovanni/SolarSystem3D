# Where the paths of Mariner 4, Viking, Venera and Vega can come from

**Date:** 2026-12-23. For stage 4 of the missions. The owner suggested looking in the Russian archives as well as NASA's. The test scripts and downloads are in
`tools/missions/.cache/stage4-planning/` (git ignores that folder).

## What was found

| Craft | Source | What it gives | Made from tracking? |
|---|---|---|---|
| Mariner 4 | JPL Technical Report 32-881 (1966), pages 6, 8 and 9, [NTRS 19660026657](https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf) | Table 2: place and speed at injection and after the course correction, to 7 or 8 figures. Table 4: the "actual Mars-encounter orbit". Table 3: its orbits around the Sun before and after Mars | Table 4: yes. Table 3: its orbit around the Sun, from the same work |
| Viking 1 and 2, the cruise | JPL Publication 78-38, "Viking Navigation" (1979), pages 31 and 32, [NTRS 19800012912](https://ntrs.nasa.gov/api/citations/19800012912/downloads/19800012912.pdf) | Table 3: the orbit leaving Earth. Table 4: the orbit around the Sun before and after the first course correction | Yes, printed to 4 to 6 figures |
| Viking orbiters | NAIF `VIKING/kernels/spk/vo1_rcon.bsp`, `vo2_rcon.bsp` | Alex Konopliv's reconstruction (JPL, 1995). Orbiter 1: 1976-06-21 to 1978-12-25, 913 of 917 days. Orbiter 2: 1976-08-07 to 1978-07-25, every day | Yes |
| Viking landers, on the way down | JPL 78-38, Tables 9, 16 and 17 (pages 239, 255, 256) | JPL's reconstruction: the place and speed when each was let go, the burn, and times, heights and places down to the ground | Yes |
| Viking landers | NAIF `vl1.bsp`, `vl2.bsp` | The landing places, to about 10 m | Yes |
| Vega 1 and 2 at Venus | J. Ellis and T. McElrath, JPL TDA Progress Report 42-93 (1988), Table 3, [page](https://ipnpr.jpl.nasa.gov/progress_report/42-93/93Y.html) | The orbit past Venus, to 7 figures; stated error 4 to 6 km | Yes: **Soviet range and Doppler (IKI)** with NASA's radio telescopes |
| Vega 1 and 2 at Halley | NAIF `VEGA/kernels/spk/vega.1-17.04.1984.bsp` | Both craft and the comet, 1986-03-01 to 03-17, by Don Yeomans (JPL) | The file does not say, so dashed |
| Vega 1 between | NAIF `VEGA/misc/ducma/vega1_tr.res` | Hourly places, July to November 1985, in the plane of its orbit only | Not stated. Used as a check |
| Venera 7, 9, 10, 13, 14 | [Beyond Earth](https://www.nasa.gov/wp-content/uploads/2018/09/beyond-earth-tagged.pdf) (NASA, 2018) | Launch, course corrections, landing times and places | No path was found. For Venera 9 and 10 the flight controllers' own paper has the times and the first orbits: see "Found while building part 2" |
| Entry angles | [NTRS 20120006657](https://ntrs.nasa.gov/api/citations/20120006657/downloads/20120006657.pdf) | Angle and speed of entry of all seven Soviet landers | A check |

Not found: a path of any Venera, in JPL Horizons, NAIF or SPDF, or in searches in Russian. Not reached from here: the Keldysh Institute (keldysh.ru) and Lavochkin
(laspace.ru), whose security certificates are not trusted by this computer; epizodsspace.airbase.ru and epizodyspace.ru did not answer. A
[Russian page](https://sovams.narod.ru/Venera/9-10/intro.html) and search results give the sizes and tilts of the orbits of Venera 9 and 10, but not which way they point.

## A misprint in JPL's report on Mariner 4

Table 4 prints the actual orbit past Mars with a = -22,092 km and e = 0.69753. That would be an arrival at 1.4 km/s, and an e under 1 is not a flyby at all. In both columns the
decimal points have slipped: **a = -2,209.2 km and e = 6.9753**. Then 1 + 13,201/2,209.2 = 6.9755, as it must be. The proof is the orbit around the Sun that follows from it:

| | a, million km | e | tilt | node |
|---|---|---|---|---|
| before Mars, from the corrected table | 191.107 | 0.22646 | 0.127° | 68.9° |
| before Mars, JPL's Table 3 | 190.930 | 0.22750 | 0.126° | 68.7° |
| after Mars, from the corrected table | 200.801 | 0.17215 | 2.539° | 226.5° |
| after Mars, JPL's Table 3 | 200.588 | 0.17322 | 2.544° | 226.8° |

Two smaller slips in the same report: the text calls 12,322 km the distance "to the surface", but Table 4 has it as the distance from the center; and February 28, 1965 was day
92 of the flight, not 61.

## How well it holds together

Paths followed under the pull of the Sun, the planets and the Moon. Nothing was adjusted.

| Test | Result |
|---|---|
| Viking 1's printed orbit of August 1975, followed 10 months | passes 14,800 km from the center of Mars on 1976-06-19 at 16:45; JPL's own orbit before the late corrections (Table 5) passes at 16:31, 5,171 km from it |
| Viking 2's, 11 months | passes 16,700 km from the center of Mars on 1976-08-07 at 12:32; JPL's own forecast after the same correction was 12:18 and 10,600 km (two broken digits in the scan read as 0.24818 and 150.584: inconsistency 133) |
| Mariner 4's orbit past Mars, followed back 7½ months | 525,000 km from Earth on launch day: 0.1% of the way |
| Mariner 4's place and speed after its correction (Table 2, 1964-12-05), followed 7 months | passes 9,494 km from the center of Mars at 03:22 on 1965-07-15; it passed at 13,201 km at 01:01 |
| Vega 2's path at Halley, followed back 9 months | 388,000 km from Venus on 1985-06-14; it passed on June 15 |
| Vega 1's, followed back the same way | 381,000 km from Venus on 1985-06-07; it passed on June 11, and corrected its course on June 25 and in February |
| Vega 1 on the way | its distance from the Sun agrees with the Russian file to 0.001 AU on all five dates compared |
| Vega 1 and 2 pass Halley in JPL's file | 8,886 and 8,065 km (published: 8,889 and 8,030) |

The table of Vega at Venus does not say how its frame is turned. Of 16 ways tried, the same one led both craft nearest to Earth on launch day: seen from Venus toward Earth, with
the node counted from ecliptic north. **That was wrong, and was corrected on 2026-12-24:** the node is counted from the north of the Earth's equator of 1950. See "Found while building part 3".

## Paths from the dates alone

For the Veneras: the ellipse from Earth on launch day to Venus on landing day. Measured on eight craft with known paths, center to center; the design's limit is 0.3%.

| Craft | Worst error | Of the path's length |
|---|---|---|
| Phoenix, Opportunity, Perseverance, InSight | 70,000 to 213,000 km | 0.01 to 0.04% |
| Curiosity | 765,000 km | 0.14% |
| Venus Express, Akatsuki | 191,000 and 292,000 km | 0.04 and 0.06% |
| Mariner 2 | 381,000 km | 0.13% |

With the landing place, that ellipse also fixes how the capsule met the air of Venus. None of these published figures was used:

| Lander | Speed, worked out | Published | Angle, worked out | Published |
|---|---|---|---|---|
| Venera 7 | 11.5 km/s | 11.2 or 11.5 | **49°** | **60 to 70°** |
| Venera 9 | 10.7 | 10.7 | 19° | 20.5° |
| Venera 10 | 10.7 | 10.7 | 20° | 23° |
| Venera 13 | 11.2 | 11.2 | 18° | 18 to 21° |
| Venera 14 | 11.0 | 11.2 | 18° | 18 to 21° |
| Vega 1 | 10.7 | 10.7 | 18° | 18.2° |
| Vega 2 | 10.8 | 10.8 | 19° | 19.1° |

Venera 7 does not fit. Its landing place (5° S, 351° E) may be some degrees off: it is the oldest, and it fell with a torn parachute.

## Where the sources disagree

To be entered in `scientific-inconsistencies.md` when each mission is built.

- **Venera 14's landing:** March 3, 1982 in Beyond Earth, March 5 elsewhere. It let its lander go on March 3, and the others took two days to fall, so March 5.
- **Venera 14's pass of Venus:** 36,000 km in Beyond Earth, 26,050 km in Wikipedia. Its engine gave 56 m/s too little.
- **Venera 9 and 10 into orbit:** October 20 and 23, 1975 in Western lists, October 22 and 25 in Russian ones. The landers were let go on the 20th and 23rd, so the Russian dates.
- **Venera 7's landing:** 05:34:10 in Beyond Earth, 05:37:10 in Wikipedia.
- **Venera 10's landing:** 05:17 UT, and 02:17 in one list.
- **Landing places:** Vega 1 at 8.1° N, 176.7° E or 7.5° N, 177.7° E; Vega 2 at 7.2° S, 179.4° E, or 8.5° S, 164.5° E, or 7.1° S, 177.7° E.
- **Mariner 4's nearest point:** 01:00:57 and 9,846 km up in Beyond Earth; 01:00:58 and 13,201 km from the center in JPL's report, about 9,810 km up.

## Found while building part 2

**The orbits of Venera 9 and 10 are printed after all:** S. K. Abramovich and others, "Trajectory and Guidance Parameters in Flight Control of the Venera 9 and Venera 10 Spacecraft", NASA TM-75120 (1977),
[page](https://ntrs.nasa.gov/citations/19770020229), translated from Kosmicheskiye Issledovaniya 14 (1976), 667-673. It has the times of the way to Venus, of the entries and landings, and each orbit in full, with which way it
points. So both orbits are drawn, dashed, and the choice "in orbit, orbit not drawn" is not needed.

What was checked, and not put in (the first row also speaks for the choice of the pole, which is from memory):

| | Venera 9 | Venera 10 |
|---|---|---|
| Angle between the way in and the plane of the printed orbit | 0.0 degrees | 0.2 degrees |
| The turn away from the lander, here and in the paper | 248.3 and 247.3 m/s | 243.0 and 242.2 m/s |
| The burn into orbit, here and in the paper | 1,000 and 922.7 m/s | 951 and 976.5 m/s |
| Below level at the top of the air, here and published | 20.3 and 20.5 degrees | 21.9 and 22.2 degrees |
| Baikonur's distance from the plane of departure at the launch | 0.4 degrees | 0.4 degrees |

The way to Venus is one fall from Earth to the top of the air, without the small course corrections. The same method, on three craft whose paths are known, started and ended at their known places, was off by at most 55,100 km (Akatsuki),
282,600 km (Mariner 2) and 22,300 km (Venus Express) (`tools/missions/sun-method.json`, "oneFall").

**The wind that the landers fell through is published too:** V. V. Kerzhanovich and others, "Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus", NASA TM-75726 (1979),
[page](https://ntrs.nasa.gov/citations/19800014751), a translation. They measured it from the shift of the landers' radio signals. Its Figure 4 has the wind of Venera 9 and 10 (one curve) and of Venera 12, and its Figure 6 a small
one of Venera 7: read off by eye, to about 2 m/s, and 5 for Venera 7. The fall was straight down at first, until the owner saw on 2026-12-23 that this looks odd. The wind carried Venera 9 and 10 some 130 km west. With it both meet the air
half a degree nearer to the published angles (above; without it 19.7 and 21.3 degrees), though nothing was fitted to them. The wind of Venera 13 and 14 was measured as well (Kerzhanovich and Marov, in "Venus", 1983), but the
figures were not found, so they have Venera 12's.

Still not found: a tracked path of any Venera, the paths of the mother ships of Venera 13 and 14, the second at which those two met the air, and a page that prints the pole of Venus of 1970.

## Found while building part 3

**The balloons' places are published after all:** R. D. Lorenz, D. Crisp and L. Huber, "VEGA1/VEGA2-V-2/3-VENUS-V1.0" (2020), NASA Planetary Data System, https://atmos.nmsu.edu/PDS/data/vega_5001/ : 61 and 57 places by
radio telescopes, and the heights of Vega 2's lander as it fell. So the balloons are drawn, each with a button.

**The Soviet report on the balloons** (R. Z. Sagdeev and others, NASA TM-88516, https://ntrs.nasa.gov/citations/19870009888) has the times of the entries, parachutes and landings, at the arrival of the signal on Earth.

**Which north JPL's "plane of sky" has.** Counted from the north of the Earth's equator of 1950, these fit, and none was put in:

| | From the equator of 1950 | From the ecliptic | Published |
|---|---|---|---|
| Vega 2's correction left over on March 1, 1986 | 1.4 m/s | 100 m/s | none was needed |
| Vega 1's on February 10, 1986 | 28 m/s | 80 m/s | about 18 m/s |

**A check of both craft on the way:** NAIF's `VEGA/misc/ducma/ducma.res` has places of both craft every hour, in the plane of their orbits: Vega 2 from July to November 1985, and both from April to June 1986, after the comet.
Vega 2's distance from the Sun agrees within 19,000 km on all 8 dates compared, and Vega 1's within 4,000 km on 3 after the comet. Before the comet Vega 1 has only `vega1_tr.res`: there it is 55,000 to 212,000 km off. Why it is ten
times farther off than Vega 2 was not found; the file does not say what it was made from.

**Halley's Comet:** JPL's file of 1994 and JPL Horizons of today differ by 8,700 to 9,100 km in March 1986. The craft are moved with the comet.
