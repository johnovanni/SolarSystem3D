# Paths of Pioneer 10 and 11: sources and credits

`pioneer.paths` is made by `tools/missions/build_pioneer_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech. The paths, planets and moons from JPL Horizons; Pioneer 11 at Saturn from NASA's Navigation and Ancillary
Information Facility (NAIF).

**Only Pioneer 11's pass of Saturn is solid: it is fitted to radio tracking. All the rest is dashed.**

## Sources

| Craft | From | Label | Piece | From the center of |
|---|---|---|---|---|
| Pioneer 10 | 1972-03-03 02:04 | Approximate (old NASA files) | PN10A | Earth |
| Pioneer 10 | 1972-03-06 05:04 | Approximate (old NASA files) | PN10A | Sun |
| Pioneer 10 | 1972-03-24 11:30 | Approximate (old NASA files) | PN10B | Sun |
| Pioneer 10 | 1972-09-19 22:00 | Approximate (old NASA files) | PN10C | Sun |
| Pioneer 10 | 1973-04-24 15:00 | Approximate (old NASA files) | PN10D | Sun |
| Pioneer 10 | 1973-11-08 00:00 | Approximate (old NASA files) | PN10D | Jupiter |
| Pioneer 10 | 1973-11-24 02:00 | Approximate (old NASA files) | PN10E | Jupiter |
| Pioneer 10 | 1973-12-24 00:00 | Approximate (old NASA files) | PN10F | Jupiter |
| Pioneer 10 | 1973-12-30 00:00 | Approximate (old NASA files) | PN10F | Sun |
| Pioneer 10 | 1983-06-12 00:00 | Approximate (old NASA files) | PN10G | Sun |
| Pioneer 10 | 1990-01-02 00:00 | Predicted | extension to 2050 | Sun |
| Pioneer 11 | 1973-04-06 02:25 | Approximate (old NASA files) | PN11A | Earth |
| Pioneer 11 | 1973-04-09 03:55 | Approximate (old NASA files) | PN11A | Sun |
| Pioneer 11 | 1973-04-11 15:00 | Approximate (old NASA files) | PN11AB | Sun |
| Pioneer 11 | 1974-04-19 17:00 | Approximate (old NASA files) | PN11C | Sun |
| Pioneer 11 | 1974-11-06 00:00 | Approximate (old NASA files) | PN11C | Jupiter |
| Pioneer 11 | 1974-11-23 05:00 | Approximate (old NASA files) | PN11D | Jupiter |
| Pioneer 11 | 1974-12-09 05:00 | Approximate (old NASA files) | PN11E | Jupiter |
| Pioneer 11 | 1974-12-30 00:00 | Approximate (old NASA files) | PN11E | Sun |
| Pioneer 11 | 1976-05-26 07:19 | Approximate (old NASA files) | PN11FE | Sun |
| Pioneer 11 | 1978-07-13 00:00 | Approximate (old NASA files) | PN11G | Sun |
| Pioneer 11 | 1979-08-03 00:00 | Approximate (old NASA files) | PN11G | Saturn |
| Pioneer 11 | 1979-08-20 12:00 | Tracked | p11_sat336.bsp | Saturn |
| Pioneer 11 | 1979-09-05 00:00 | Approximate (old NASA files) | PN11H | Saturn |
| Pioneer 11 | 1979-09-29 00:00 | Approximate (old NASA files) | PN11H | Sun |
| Pioneer 11 | 1979-11-01 00:00 | Approximate (old NASA files) | PN11I | Sun |
| Pioneer 11 | 1984-12-31 00:00 | Approximate (old NASA files) | PN11J | Sun |
| Pioneer 11 | 1990-01-02 00:00 | Predicted | extension to 2050 | Sun |

Both paths end on 2050-01-01. They start 15 and 14 minutes after the launch, where NASA's files do.

**NASA's old files ("PN10...", "PN11...").** The positions are JPL Horizons' (https://ssd.jpl.nasa.gov/horizons/), geometric, J2000 ecliptic.
Horizons' notes on both craft say that the circumstances of the regeneration of these files "are not well known", and that the path "is suitable
for general historical purposes". NAIF has the same merges to 1990 (`p10-a.bsp`, `p11-a.bsp`), with the note "Reconstruction for archival
purposes, but with uncertain pedigree". They name the pieces and the times where one ends and the next begins. On every date tried the
two agree within 2 cm.

**After 1990-01-02** the old files end, and Horizons goes on to 2050 with an extension that its notes do not describe. It is labeled Predicted.

**Pioneer 11 at Saturn:** `p11_sat336.bsp`, https://naif.jpl.nasa.gov/pub/naif/PIONEER11/kernels/spk/p11_sat336.bsp
SHA-256 `e7687cfd0bf04088cfd2e692cfe6330535e922555d6de9733cb1723ab55ed9d5`.
Its own notes (R. A. Jacobson, JPL, 2010-07-21): "Smoothed Pioneer 11 trajectory for the Saturn encounter", "created from a fit to Doppler data".
It is used as it is, moved by nothing. Closest to Saturn's center at 1979-09-01 16:30:33.9 UTC, 80,930 km; NAIF's notes have
1979-09-01 16:30:33.4 UTC. The old path is 562 to 1,516 km from it there, and passes 60 seconds earlier.

## The old pieces do not meet

Each piece starts anew, often at a course correction or near a planet, and the one before it ends somewhere else. The largest gap is
Pioneer 11's on 1976-05-26, 458,951 km. NASA says it changed course then (https://science.nasa.gov/mission/pioneer-11/), and also in 1975:
"Additional maneuvers were executed in 1975 and 1976" (Pioneer Saturn Encounter, https://www.gutenberg.org/files/55695/55695-0.txt). The old piece has
no change of speed in 1975, so it seems to leave that correction out. JPL does not say so; that is worked out here from the file.

Most likely it is the end of the earlier piece that has drifted. Nobody says so, but one join can be checked: the one of 1979-11-01, eight weeks after
the solid part ends. At that end the solid path and the old piece differ, in place and in speed. Carried on in a straight line to the join, that
difference comes to about 25,000 km, 26 degrees from the direction of the jump, which is 32,277 km. So there it is the earlier piece that is off.

So the end of the earlier piece is moved onto the start of the later one, and the move fades to nothing going back in time. The other moves are of
a Sun-centered piece onto a planet-centered one, using the planets the app has, and of the dashed pieces onto the solid one. A move fades over 30
days, or longer if it would change the speed by more than 50 m/s, but over half the piece at most. It leaves 1.5 days on each side of a closest
approach as the source has it.

| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|---|
| Pioneer 10 | 1972-03-06 05:04 | PN10A | PN10A, from Earth | 11.8 km | 9.1 days after |
| Pioneer 10 | 1972-03-24 11:30 | PN10A | PN10B | 6,478 km | 9.1 days before |
| Pioneer 10 | 1972-09-19 22:00 | PN10B | PN10C | 743 km | 30.0 days before |
| Pioneer 10 | 1973-04-24 15:00 | PN10C | PN10D | 754 km | 30.0 days before |
| Pioneer 10 | 1973-11-08 00:00 | PN10D | PN10D, from Jupiter | 338 km | 30.0 days before |
| Pioneer 10 | 1973-11-24 02:00 | PN10D | PN10E, from Jupiter | 2,531 km | 8.0 days before |
| Pioneer 10 | 1973-12-24 00:00 | PN10E | PN10F, from Jupiter | 19,362 km | 15.0 days before |
| Pioneer 10 | 1973-12-30 00:00 | PN10F | PN10F, from Jupiter | 339 km | 30.0 days after |
| Pioneer 10 | 1983-06-12 00:00 | PN10F | PN10G | 126,512 km | 43.9 days before |
| Pioneer 10 | 1990-01-02 00:00 | PN10G | extension to 2050 | 31,025 km | 30.0 days before |
| Pioneer 11 | 1973-04-09 03:55 | PN11A | PN11A, from Earth | 11.0 km | 1.2 days after |
| Pioneer 11 | 1973-04-11 15:00 | PN11A | PN11AB | 750 km | 1.2 days before |
| Pioneer 11 | 1974-04-19 17:00 | PN11AB | PN11C | 64,189 km | 30.0 days before |
| Pioneer 11 | 1974-11-06 00:00 | PN11C | PN11C, from Jupiter | 346 km | 30.0 days before |
| Pioneer 11 | 1974-11-23 05:00 | PN11C | PN11D, from Jupiter | 2,218 km | 8.6 days before |
| Pioneer 11 | 1974-12-09 05:00 | PN11D | PN11E, from Jupiter | 3,385 km | 4.5 days before |
| Pioneer 11 | 1974-12-30 00:00 | PN11E | PN11E, from Jupiter | 347 km | 30.0 days after |
| Pioneer 11 | 1976-05-26 07:19 | PN11E | PN11FE | 458,951 km | 159.4 days before |
| Pioneer 11 | 1978-07-13 00:00 | PN11FE | PN11G | 12,122 km | 30.0 days before |
| Pioneer 11 | 1979-08-03 00:00 | PN11G | PN11G, from Saturn | 1,190 km | 30.0 days before |
| Pioneer 11 | 1979-08-20 12:00 | PN11G | p11_sat336.bsp, from Saturn | 1,193 km | 8.8 days before |
| Pioneer 11 | 1979-09-05 00:00 | PN11H | p11_sat336.bsp, from Saturn | 1,610 km | 12.0 days after |
| Pioneer 11 | 1979-09-29 00:00 | PN11H | PN11H, from Saturn | 1,211 km | 16.5 days after |
| Pioneer 11 | 1979-11-01 00:00 | PN11H | PN11I | 32,277 km | 16.5 days before |
| Pioneer 11 | 1984-12-31 00:00 | PN11I | PN11J | 376,083 km | 130.6 days before |
| Pioneer 11 | 1990-01-02 00:00 | PN11J | extension to 2050 | 9,469 km | 30.0 days before |

The sizes also show how good the old files are. Where one piece meets the next, they differ by up to 126,512 km for Pioneer 10 and 458,951 km for
Pioneer 11. In between, the error is not known. Storing the path as polynomials moves it by up to 1 km near planets and 10 km in cruise.

## Moons

From JPL Horizons, every 15 minutes, from the planet's center: Io, Europa, Ganymede, Callisto, Amalthea from 1973-11-07 to 1973-12-31 and 1974-11-05 to 1974-12-31; Mimas, Enceladus, Tethys, Dione, Rhea, Titan, Hyperion, Iapetus, Phoebe from 1979-08-02 to 1979-09-30. Over the first and last day of each span the app glides between them and its own orbit of the moon.

Horizons named these sources:

- Amalthea (505) {source: jup365_merged}
- Callisto (504) {source: jup365_merged}
- Dione (604) {source: sat441l}
- Enceladus (602) {source: sat441l}
- Europa (502) {source: jup365_merged}
- Ganymede (503) {source: jup365_merged}
- Hyperion (607) {source: sat441l}
- Iapetus (608) {source: sat441l}
- Io (501) {source: jup365_merged}
- Mimas (601) {source: sat441l}
- Phoebe (609) {source: sat441l}
- Pioneer 10 (spacecraft) (-23) {source: pioneer_10_merged}
- Pioneer 11 (spacecraft) (-24) {source: pioneer_11_merged}
- Rhea (605) {source: sat441l}
- Saturn (699) {source: sat441l}
- Tethys (603) {source: sat441l}
- Titan (606) {source: sat441l}

## Event sources

Pages read on 2026-12-17. Times are UTC. This part is kept by hand.

| Event | In the app | Page |
|---|---|---|
| Pioneer 10, launch | 1972-03-03 01:49 | JPL Horizons' notes on -23: 1972-03-03 at 01:49:00 UTC. NSSDCA has March 3 too (https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1972-012A). NASA's page has "March 2, 1972 / 01:49:04 UT" (https://science.nasa.gov/mission/pioneer-10/): March 2 was the date in Florida. |
| Through the asteroid belt | 1973-02-15 | In on July 15, 1972, out on February 15, 1973, "After seven months", "unscathed": https://www.nasa.gov/history/50-years-ago-pioneer-10-launches-to-explore-jupiter/ . The first to do it: https://www.nasa.gov/image-article/45-years-ago-pioneer-10-became-first-spacecraft-pass-through-asteroid-belt/ |
| Pioneer 10 at Jupiter | 1973-12-04 02:25 | 02:26, "First spacecraft to fly past Jupiter": https://science.nasa.gov/mission/pioneer-10/ . The path is closest at 02:25:24, as NAIF's notes in `p10-a.bsp` say. |
| Beyond Neptune | 1983-06-13 | June 13, 1983, "(then the outermost planet)", "the first human-made object to go beyond the furthest planet": https://science.nasa.gov/mission/pioneer-10/ . The path gets farther from the Sun than Neptune on that day. |
| Last signal | 2003-01-23 | January 23, 2003, 12.23 billion km, 11 hours and 20 minutes, designed for 21 months: https://science.nasa.gov/mission/pioneer-10/ and https://www.nasa.gov/history/50-years-ago-pioneer-10-launches-to-explore-jupiter/ . NASA's release 03-082 of 2003 has January 22: https://nssdc.gsfc.nasa.gov/planetary/text/pion10_pr_20030225.txt |
| Pioneer 11, launch | 1973-04-06 02:11 | https://science.nasa.gov/mission/pioneer-11/ and Horizons' notes on -24 |
| Pioneer 11 at Jupiter | 1974-12-03 05:21 | 05:22: https://science.nasa.gov/mission/pioneer-11/ . The path is closest at 05:21:29.8, as NAIF's notes say (https://naif.jpl.nasa.gov/pub/naif/PIONEER11/kernels/spk/aareadme.txt). Jupiter's gravity swinging it "back across the solar system" to Saturn: the same NASA page. |
| Pioneer 11 at Saturn | 1979-09-01 16:31 | 16:31, "First spacecraft to fly by Saturn", and "a narrow ring outside the A ring named the F ring": https://science.nasa.gov/mission/pioneer-11/ . The path is closest at 16:30:34; NAIF has 16:30:33.4. |
| Last contact | 1995-09-30 | September 30, 1995, 44.1 AU from Earth, then "a few minutes of good engineering data on Nov. 24, 1995", then lost: https://science.nasa.gov/mission/pioneer-11/ . NSSDCA: "Science operations and daily telemetry ceased on 30 September 1995" (https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1973-019A). |

- The app's paths start 15 and 14 minutes after the launches, so the clock goes to the first whole minute inside them.
- Where a page gives only the day, the clock goes to 12:00.
- By the path, Pioneer 10's last signal came from 12.18 billion km and took 11 hours and 17 minutes. NASA's figures are 0.4% larger. The message says
  12.2 billion km and "more than 11 hours", which fits both.

### Closest approaches compared with published ones

Heights are the least above the planet's flattened shape at 1 bar of pressure, which is close to the cloud tops but not the same thing.

| Pass | App | Published | Difference |
|---|---|---|---|
| Pioneer 10, Jupiter | 131,633 km; 203,122 km from the center | 130,354 km (NASA's Pioneer 10 page, which does not say from where); 82,178 miles, 132,253 km ( https://www.nasa.gov/history/45-years-ago-pioneer-10-first-to-explore-jupiter/ ); "about 200,000 km", 2.8 Jupiter radii (NSSDCA) | +1.0%; -0.5%; +1.6% |
| Pioneer 11, Jupiter | 42,256 km; 113,513 km from the center | 42,500 km (NASA's Pioneer 11 page); 42,000 km (Horizons); **43,000 km** (NSSDCA); **42,760 km** (Pioneer Saturn Encounter, NASA 1979, https://www.gutenberg.org/files/55695/55695-0.txt) | -0.6%; +0.6%; **-1.7%; -1.2%** |
| Pioneer 11, Saturn | 20,745 km; 80,930 km from the center | 20,900 km (NASA's Pioneer 11 page, which does not say from where); **21,000 km** (Horizons, NSSDCA); **13,300 miles, 21,400 km** (Pioneer Saturn Encounter, the same page) | -0.7%; **-1.2%; -3.1%** |

### The Pioneer anomaly

Both craft slowed by about 0.9 nanometers per second squared more than gravity explains. NASA says heat from the craft itself did it
(https://science.nasa.gov/missions/pioneer/study-finds-heat-is-source-of-pioneer-anomaly/, read on 2026-12-17). That page does not say how far it moved them, and
two others disagree: about 5,000 km each year (Planetary Society, https://www.planetary.org/sci-tech/the-pioneer-anomaly) and 8,000 miles each year (Scientific
American, https://www.scientificamerican.com/article/a-force-to-reckon-with/ ); the first was seen only as quoted in a search. So the app gives no distance.
The notes on the path do not say whether the slowing is in it.
