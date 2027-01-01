# Path of Giotto: sources and credits

`giotto.paths` is made by `tools/missions/build_giotto_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: ESA (ESOC, flight dynamics: T. Morley); NASA/JPL-Caltech (NAIF, and the comets' orbits). The rest is worked out for this app.

**Solid**: twelve days around Halley's Comet and six around Comet Grigg-Skjellerup, from ESOC's tracking. **Dashed** (Calculated): everything else. ESA's files of those years were not found.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -78 | 1985-07-03 19:25 | Calculated | worked out: from Earth to the comet | Earth |
| -78 | 1985-07-06 19:25 | Calculated | worked out: from Earth to the comet | Sun |
| -78 | 1986-03-05 01:00 | Tracked | `giotto_19860305_19860317.bsp`, moved with the comet | Sun |
| -78 | 1986-03-13 00:03 | Tracked | `giotto_19860305_19860317.bsp`, moved with the comet | Halley's Comet |
| -78 | 1986-03-15 00:03 | Tracked | `giotto_19860305_19860317.bsp`, moved with the comet | Sun |
| -78 | 1986-03-16 22:00 | Calculated | worked out: from the comet back to Earth | Sun |
| -78 | 1990-06-29 10:02 | Calculated | worked out: from the comet back to Earth | Earth |
| -78 | 1990-07-02 10:02 | Calculated | worked out: from Earth to the second comet | Earth |
| -78 | 1990-07-05 10:02 | Calculated | worked out: from Earth to the second comet | Sun |
| -78 | 1992-07-08 16:41 | Tracked | ESOC's state at the comet, followed under gravity | Sun |
| -78 | 1992-07-09 15:19 | Tracked | ESOC's state at the comet, followed under gravity | Grigg-Skjellerup |
| -78 | 1992-07-11 15:19 | Tracked | ESOC's state at the comet, followed under gravity | Sun |
| -78 | 1992-07-14 00:00 | Calculated | worked out: to the last burns | Sun |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://naif.jpl.nasa.gov/pub/naif/GIOTTO/kernels/spk/giotto_19860305_19860317.bsp | `6275c7c08c09835ea97ed4157874a7fccf44798e5fc12d58b76ba960666fe4ce` | Giotto, Halley's Comet and Earth, March 5 to 16, 1986, from ESOC's tracking |
| https://naif.jpl.nasa.gov/pub/naif/GIOTTO/kernels/spk/giotto_19860305_19860317.cmt | `d09d24bf4c0235fe33d066ef4507939bf7d54391d297ca4da7539c2a6f589203` | How it was made, and ESOC's note on it |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1985-07-06 19:25 | worked out: from Earth to the comet, from Sun | worked out: from Earth to the comet, from Earth | 830 m | 30.0 days after |
| 1990-06-29 10:02 | worked out: from the comet back to Earth, from Sun | worked out: from the comet back to Earth, from Earth | 997 m | 30.0 days before |
| 1990-07-05 10:02 | worked out: from Earth to the second comet, from Sun | worked out: from Earth to the second comet, from Earth | 656 m | 30.0 days after |

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Halley's Comet | 1986-03-14 00:03:01.8 | 596 km from the center | 596.0 km | -0.00% | the camera's figure, Curdt et al. 1988 |
| Earth | 1990-07-02 10:01:18.0 | 22,730 km from the surface | 22,730.0 km | +0.00% | ESA |
| Grigg-Skjellerup | 1992-07-10 15:18:43.6 | 200 km from the center | 200.0 km | +0.00% | ESA: about 200 km |

## At Halley's Comet

NAIF's file was made from positions that ESOC worked out in March 1986. It passes the comet 629 km off at 1986-03-14 00:02:59.5 UTC. ESOC's own note, kept with the file, gives a better
figure from the pictures of Giotto's camera (Curdt et al. 1988, Astronomy and Astrophysics 191, L1): **596 km, give or take 2, at 00:03:01.84 UTC**. The path is moved beside the comet by
163 km, the same all through, so that it passes as the camera found. The comet is where JPL has it today, some 200 km from where ESOC had it then; the craft keeps its place beside it.

## From Earth to the comet

Giotto left its orbit around Earth on July 3, 1985, at 19:24 UTC (JPL TDA Progress Report 42-87, https://ipnpr.jpl.nasa.gov/progress_report/42-87/87Y.PDF ). Followed back from the file, it leaves at
3.35 km/s, and the plane in which it leaves passes 0.1 degrees from Kourou at the launch, which was not put in. One course correction is taken, on August 26, 1985, of 63.7 m/s. That there was one
that day is known (The Space Review, https://www.thespacereview.com/article/1798/2 ), its size is not.

## Back to Earth, and on to Grigg-Skjellerup

ESA gives the flyby of July 2, 1990, as 22,730 km above Earth (https://www.esa.int/Science_Exploration/Space_Science/Giotto_overview ), and Gunter's Space Page the time, 10:01:18 UTC. The path goes
through that point. The burns that lead there and on are the smallest that do (their squares together). The days of the first two were not found; those here are guesses.

| | Here | Published |
|---|---|---|
| March 1986, toward Earth | 107 m/s | about 110 m/s, as planned before (ESA SP-1066) |
| Spring 1990, before the flyby | 20.7 m/s | not found |
| May 22, 1992 | 1.4 m/s | not found |

Some pages have 16,300 km for the height of 1990. That is 22,730 km less Earth's radius: a slip. From 16,300 km Earth would have bent the path by 72 degrees, and the two orbits need 64.

## At Comet Grigg-Skjellerup

ESOC's file of July 1992 is in the archive of the magnetometer (T. Morley; NASA Planetary Data System, GIO-C-MAG-4-RDR-GRIGG-SKJELL-V1.0, document/ephemris). Only the place and speed at the closest
approach were taken from it. From JPL's comet of today they pass 350 km off. How near Giotto really came is not well known: ESOC's file has 15 km, ESA gives about 200 km or 100 to 200, by the brightness
that it met. Here it is **200 km at 15:18:43.6 UTC**, for which the path was moved by 522 km. On which side it passed is not agreed either. The signal reached Earth 12 minutes later.

The last burns, of July 21 and 23, are from ESOC's log in the same archive, against the axis that it lists. That gives a year of 411.5 days; ESOC's Working Paper 468 has 411.3. The path ends with the last of
them, on July 23, 1992, when ESA ended the mission; the hour is an estimate. ESA worked out that Giotto passed Earth once more on July 1, 1999, some 220,000 km off. Nobody saw it.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 1P/Halley {source: JPL#75}
- 26P/Grigg-Skjellerup {source: DASTCOM}

## Event sources

Read on 2027-01-01. Times are UTC, and those at the comets by the clock on board: the news reached Earth 8 minutes later from Halley's Comet and 12 from Grigg-Skjellerup. This part is kept by hand.
A flyby is at the second of the path's least distance. "GEM" is the archive of the magnetometer: https://pds-smallbodies.astro.umd.edu/holdings/gio-c-mag-4-rdr-grigg-skjell-v1.0/

| Event | In the app | Page |
|---|---|---|
| Launch | 1985-07-03 19:25 | July 2, 11:23:16, Ariane 1, Kourou: GEM, document/gem/introdoc.txt, and ESA, https://www.esa.int/Science_Exploration/Space_Science/Giotto_overview . Three rounds of Earth, then the engine at 19:24 on July 3: https://ipnpr.jpl.nasa.gov/progress_report/42-87/87Y.PDF . The path starts after that burn. |
| Showing the way | 1986-03-12 01:18 | The correction lasted from 01:09:24 to 01:42:46 by the clock on Earth; here its middle, less the 8 minutes that the signal took: ESOC's log in the archive of the camera, gio-c-hmc-3-rdr-halley-v1.0, geometry/attcpgio.doc. Where the Vegas saw the comet was used for it: https://ipnpr.jpl.nasa.gov/progress_report/42-87/87BB.PDF . |
| Halley's Comet | 1986-03-14 00:03:01.84 | 596 ± 2 km, 68.37 km/s, ± 0.2 s: the same archive, geometry/epgiotto.doc. 2,112 pictures, the camera stopped 9 seconds before: https://pds.nasa.gov/data/pds3/backup/202005-romagGio/gionms_1001-version_1/zzold/mission.cat . |
| Giotto is heard again | 1986-03-14 00:35 | A grain of about a gram 7.6 seconds before the closest point; only bits of data for 32 minutes: https://pds.nasa.gov/data/pds3/backup/202005-romagGio/gionms_1001-version_1/zzold/mission.cat and https://sci.esa.int/web/giotto/-/38922-giotto-20-years-on . |
| Asleep | 1986-04-02 12:00 | April 2, 1986, for 1,419 days: https://pds.nasa.gov/data/pds3/backup/202005-romagGio/gionms_1001-version_1/zzold/mission.cat . No hour was found; noon is ours. |
| Awake | 1990-02-19 12:00 | February 19, 1990, by way of NASA's station at Madrid, the answer about two hours later: GEM, catalog/giotto_extended_mission.cat. ESA's page https://sci.esa.int/web/giotto/-/38922-giotto-20-years-on has February 24. The blind camera: the same file. No hour was found; noon is ours. |
| Earth | 1990-07-02 10:01:18 | 22,730 km, the first craft from deep space to use Earth's pull: https://www.esa.int/Science_Exploration/Space_Science/Giotto_overview . The second: https://space.skyrocket.de/doc_sdat/giotto.htm ; GEM has 10:00. |
| Comet Grigg-Skjellerup | 1992-07-10 15:18:43.6 | 15:18:43.6 ± 14 s: GEM, document/ephemris/epgiotto.txt. 100 to 200 km: https://sci.esa.int/web/giotto/-/31880-grigg-skjellerup ; about 200 km: GEM, introdoc.txt. |
| The end | 1992-07-23 14:20 | The last burn began at 14:13 by the clock on Earth, and operations ended that day: GEM, document/ephemris/attepgio.txt. The pass of Earth in 1999, about 220,000 km, as worked out before it: https://sci.esa.int/web/giotto/-/11980-giotto-second-homecoming-set-for-1-july . |
