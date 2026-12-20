# Path of NEAR Shoemaker: sources and credits

`near.paths` is made by `tools/missions/build_near_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech, Johns Hopkins University Applied Physics Laboratory, and the NEAR navigation team at JPL. The files are from NASA's Planetary Data System, at NAIF.

**Solid all the way:** every file is fitted to tracking, and from Eros on to pictures too. The first 30 hours after the launch are missing in all of them.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -93 | 1996-02-19 03:00 | Tracked | JPL Horizons, from NASA's own files | Sun |
| -93 | 1996-05-31 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Sun |
| -93 | 1997-06-25 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Mathilde |
| -93 | 1997-06-30 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Sun |
| -93 | 1997-07-03 10:39 | Tracked | `near_cruise_nav_v1.bsp`, run back from July 4 to the burn | Sun |
| -93 | 1997-07-04 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Sun |
| -93 | 1998-01-20 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Earth |
| -93 | 1998-01-26 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Sun |
| -93 | 1998-12-21 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Eros |
| -93 | 1998-12-26 00:00 | Tracked | `near_cruise_nav_v1.bsp` | Sun |
| -93 | 2000-01-01 00:00 | Tracked | `near_erosorbit_nav_v1.bsp` | Sun |
| -93 | 2000-02-01 00:00 | Tracked | `near_erosorbit_nav_v1.bsp` | Eros |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://naif.jpl.nasa.gov/pub/naif/pds/data/near-a-spice-6-v1.0/nearsp_1000/data/spk/near_cruise_nav_v1.bsp | `7cfa191bc20ad97c8ae4f8987ea1a845639bc4fe48607421ea8ca24b3170f05a` | The whole cruise, "created by merging final reconstructed OD solution SPK files from the NEAR NAV Team/JPL". |
| https://naif.jpl.nasa.gov/pub/naif/pds/data/near-a-spice-6-v1.0/nearsp_1000/data/spk/near_erosorbit_nav_v1.bsp | `d979c2f2a124eedab87fa0f2f2c538c836d066be12129cac6e5b2d2374e4e471` | The end of the cruise, the orbits of Eros, and "Eros descent and landing phases", made in the same way. |
| https://naif.jpl.nasa.gov/pub/naif/pds/data/near-a-spice-6-v1.0/nearsp_1000/data/spk/near_eroslanded_nav_v1.bsp | `291e81f282fe6fc562c44b8df07c3b0ec21d53d1f56495fb92d63d3510e8cb8f` | "The landed spacecraft location on Eros estimated by the NEAR NAV Team/JPL." |
| https://naif.jpl.nasa.gov/pub/naif/pds/data/near-a-spice-6-v1.0/nearsp_1000/data/pck/erosatt_1999304_2001151.bpc | `26e4bc6ae54d711955b3fb300f2865c1d202ab8bd052472803519c2b1221abd2` | How Eros turned, by the same team. |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1996-04-02 00:00 | JPL Horizons, from NASA's own files, from Sun | JPL Horizons, from NASA's own files, from Sun | 18.3 km | 21.4 days before |
| 1996-05-31 00:00 | JPL Horizons, from NASA's own files, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 84.3 km | 29.5 days before |
| 1996-09-14 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 121 km | 30.0 days before |
| 1997-02-01 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 417 km | 30.0 days before |
| 1997-06-18 05:16 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 157 km | 30.0 days before |
| 1997-06-20 00:01 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 127 km | 0.9 days before |
| 1997-07-03 10:39 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, run back from July 4 to the burn, from Sun | 113 km | 1.7 days before |
| 1997-07-04 00:00 | `near_cruise_nav_v1.bsp`, run back from July 4 to the burn, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 0 m | 0.3 days before |
| 1997-11-15 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 13.6 km | 30.0 days before |
| 1998-01-01 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 26.1 km | 23.5 days before |
| 1998-01-08 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 19.6 km | 3.5 days before |
| 1998-01-10 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 3.3 km | 1.0 days before |
| 1998-01-19 03:47 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 3.2 km | 4.6 days before |
| 1998-01-27 11:15 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 1.7 km | 0.7 days before |
| 1998-02-06 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 176 m | 4.8 days before |
| 1998-02-12 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 33.7 km | 3.0 days before |
| 1998-04-02 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 1.4 km | 24.5 days before |
| 1998-09-30 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 36.3 km | 30.0 days before |
| 1998-11-19 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 69.6 km | 25.0 days before |
| 1998-12-22 07:41 | `near_cruise_nav_v1.bsp`, from Eros | `near_cruise_nav_v1.bsp`, from Eros | 16.0 km | 0.7 days before |
| 1999-01-03 18:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 34.3 km | 4.4 days before |
| 1999-05-30 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 42.6 km | 30.0 days before |
| 1999-08-06 00:00 | `near_cruise_nav_v1.bsp`, from Sun | `near_cruise_nav_v1.bsp`, from Sun | 15.7 km | 30.0 days before |
| 2000-01-03 00:00 | `near_erosorbit_nav_v1.bsp`, from Sun | `near_erosorbit_nav_v1.bsp`, from Sun | 46.2 km | 1.0 days before |
| 2000-02-08 23:00 | `near_erosorbit_nav_v1.bsp`, from Eros | `near_erosorbit_nav_v1.bsp`, from Eros | 20.3 km | 1.0 days before |
| 2000-02-09 00:00 | `near_erosorbit_nav_v1.bsp`, from Eros | `near_erosorbit_nav_v1.bsp`, from Eros | 16.2 km | 0.0 days before |
| 2000-10-26 18:00 | `near_erosorbit_nav_v1.bsp`, from Eros | `near_erosorbit_nav_v1.bsp`, from Eros | 12 m | 1.0 days before |
| 2000-12-07 16:00 | `near_erosorbit_nav_v1.bsp`, from Eros | `near_erosorbit_nav_v1.bsp`, from Eros | 76 m | 1.0 days before |
| 2001-02-06 18:00 | `near_erosorbit_nav_v1.bsp`, from Eros | `near_erosorbit_nav_v1.bsp`, from Eros | 18 m | 1.0 days before |
| 2001-02-12 17:57 | `near_erosorbit_nav_v1.bsp`, from Eros | `near_erosorbit_nav_v1.bsp`, from Eros | 25 m | 1.0 days before |

Beside a world, 13 more joins were moved by 20.3 km at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Mathilde | 1997-06-27 12:55:55.1 | 1,211 km from the center | 1,212 km | -0.10% | Horizons, notes on -93, and Veverka et al. 1997 |
| Earth | 1998-01-23 07:22:55.6 | 533 km from the surface | 540 km | -1.37% | https://science.nasa.gov/mission/near-shoemaker/ |
| Eros | 1998-12-23 18:40:28.4 | 3,828 km from the center | 3,827 km | +0.03% | https://science.nasa.gov/mission/near-shoemaker/ |

## The burn of July 3, 1997

NASA's file runs on for 13 hours as if this burn of the engine had not been, and then jumps by 13,025 km onto the next solution. So has JPL Horizons, which
is made from it. Here the next solution is run back by the Sun's gravity alone. It meets the one before, within 132 km, at 10:38 UTC on July 3, with a change of speed of 269 m/s:
that was the burn, and the path goes over from one to the other there.

## The landing

NASA's file of the flight ends at 2001-02-12 19:44:15.815 UTC, at the craft, and the file of the landed craft begins there. The place is
(0.8020, 4.8720, -4.1470) km in the axes that turn with Eros: latitude -40.0, longitude 80.7 east. The two do not agree: the flight ends 256 m
from the landing place, and for its last minute and a half it is under the ground, at last by 180 m. The landing place itself is 75 m below the app's shape of Eros. So in the app
the craft rests on the shape, at the point nearest to the team's place, and the last hour of the flight is moved to end there: by 299 m at the end, and by less and less before.
The signal took 17.6 minutes to Earth, so the touchdown was known there at 20:01:52 UTC, the time that NASA gives.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 253 Mathilde (A885 VA) {source: JPL#250}
- 433 Eros (A898 PA) {source: JPL#659}
- NEAR Shoemaker (spacecraft) (-93) {source: NEAR_merged}

## Event sources

Pages read on 2026-12-20. Times are UTC, at the spacecraft. This part is kept by hand. "NASA" is https://science.nasa.gov/mission/near-shoemaker/ and "NSSDC" NASA's
catalog of spacecraft, https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1996-008A .

| Event | In the app | Page |
|---|---|---|
| Launch | 1996-02-19 02:59 | Liftoff on 1996-02-17 at 20:43:27: NASA. No file has the first 30 hours, so the clock goes to where the app's path starts. |
| Mathilde | 1997-06-27 12:55:55 | 12:56, 1,212 km: NASA, NSSDC. The path is closest at 12:55:55.1, 1,211 km from the center. |
| Earth | 1998-01-23 07:22:56 | 07:23, 540 km: NASA. The path is closest at 07:22:55.6. |
| Past Eros | 1998-12-23 18:40:28 | 18:41:23, 3,827 km, after the burn of December 20, 22:00, was cut short: NASA. The path is closest at 18:40:28.4, 55 seconds earlier than the page has it. |
| Into orbit | 2000-02-14 15:33 | 15:33: NASA, NSSDC. The first craft to orbit an asteroid. |
| Landing | 2001-02-12 19:44:16 | 19:44, or 20:01:52 as heard on Earth, at 1.5 to 1.8 m/s; the last picture from 120 m: NASA. 19:44:15.815: the files. |
| Last signal | 2001-02-28 12:00 | February 28, 2001, with no time given: NASA, NSSDC. Noon is the app's choice. |
