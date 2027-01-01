# Path of Hera: sources and credits

`hera.paths` is made by `tools/missions/build_onway_paths.py hera`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: ESA; ESA's flight dynamics team, by way of JPL Horizons.

One path, Horizons' object -91, ESA's file `hera_fsp_000106_241007_270113_v01`: fitted to tracking to 2026-11-01 (**solid**), then ESA's prediction to 2027-01-13
(**dashed**, Predicted), ten weeks into the stay at Didymos.

Deimos has a track from Horizons for five days around the flyby of Mars.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -91 | 2024-10-07 16:10 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Earth |
| -91 | 2024-10-09 16:10 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Sun |
| -91 | 2025-03-10 12:52 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Mars |
| -91 | 2025-03-14 12:52 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Sun |
| -91 | 2026-10-20 00:00 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Didymos |
| -91 | 2026-11-01 00:00 | Predicted | JPL Horizons: the navigation team's prediction | Didymos |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2024-10-09 16:10 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Earth | 704 m | 6.6 days after |
| 2024-10-23 09:47 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 3.6 km | 0.2 days before |
| 2025-01-07 12:31 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 1.4 km | 0.2 days before |
| 2025-03-10 12:52 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Mars | 1.2 km | 30.0 days before |
| 2025-03-14 00:08 | JPL Horizons: the navigation team's path, fitted to tracking, from Mars | JPL Horizons: the navigation team's path, fitted to tracking, from Mars | 4.1 km | 1.0 days before |
| 2025-03-14 12:52 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Mars | 1.4 km | 30.0 days after |
| 2025-08-01 00:15 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 22.2 km | 0.2 days before |
| 2025-11-09 10:29 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 27.7 km | 0.2 days before |
| 2026-02-12 01:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 1.6 km | 0.2 days before |
| 2026-02-14 01:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 3.3 km | 0.2 days before |
| 2026-02-28 01:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 532 m | 0.2 days before |
| 2026-05-09 15:16 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 9.4 km | 0.2 days before |
| 2026-09-08 17:16 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 13.3 km | 0.2 days before |
| 2026-10-06 00:00 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 2.7 km | 0.2 days before |
| 2026-10-15 00:47 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 672 m | 0.2 days before |
| 2026-10-15 11:06 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 507 m | 0.2 days before |
| 2026-10-21 21:42 | JPL Horizons: the navigation team's path, fitted to tracking, from Didymos | JPL Horizons: the navigation team's path, fitted to tracking, from Didymos | 385 m | 0.0 days before |
| 2026-10-22 11:02 | JPL Horizons: the navigation team's path, fitted to tracking, from Didymos | JPL Horizons: the navigation team's path, fitted to tracking, from Didymos | 197 m | 0.0 days before |
| 2026-10-28 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Didymos | JPL Horizons: the navigation team's path, fitted to tracking, from Didymos | 408 m | 0.0 days before |

Beside a world, 4 more joins were moved by 4.1 km at most; those of 10 m or less are not in the table.

32 more joins, of under 50 m, are not in the table: most are where samples an hour apart go over to samples a minute apart, in burns and where one
of the navigation team's solutions gives way to the next.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 65803 Didymos (1996 GT) {source: JPL#240}
- Deimos (402) {source: mar099}
- Hera (spacecraft) (-91) {source: Hera_latest}

## Event sources

Read on 2026-12-31 and 2027-01-01. Times are UTC. This part is kept by hand. A flyby is at the second of the path's least distance; its height is the path's, above the app's
surface of the planet. 

| Event | In the app | Page |
|---|---|---|
| Launch | 2024-10-07 16:09 | 14:52, Falcon 9, Cape Canaveral: https://www.esa.int/Space_Safety/Hera/Hera_takes_flight_Didymos_here_we_come . The path starts at 16:10 TDB. |
| Deimos | 2025-03-12 12:10:21 | Its far side in the pictures: https://www.esa.int/Space_Safety/Hera/Watch_live_Images_from_Hera_s_Mars_flyby . ESA's simulations have 12:07 and 12:10, and some 300 km. The time and the distance here are the path's, with JPL's Deimos: 296 km. |
| Mars | 2025-03-12 12:50:47 | 12:50: https://www.esa.int/ESA_Multimedia/Videos/2025/03/Real-time_simulation_of_Hera_s_Mars_flyby and https://hera.isas.jaxa.jp/wp-hera/en/4662/ ; "about 5,000 km" there. The path: 5,677 km. |
| Two points of light | 2026-10-18 18:00 | October 18, 2026, in the evening, 1,280 km: https://www.esa.int/articles/about-us/directorates/operations/first-light-hera-resolves-two-asteroids-instead-of-one . |
| At Didymos | 2026-11-04 12:00 | "Has arrived", 25 to 30 km, on November 11, 2026: https://www.esa.int/articles/about-us/directorates/operations/space-safety/hera/hera-spacecraft-in-rectangular-orbit-around-target-asteroids . November 4 is the day in the plan of JAXA: https://hera.isas.jaxa.jp/wp-hera/en/4827/ . No hour; the app has noon. |
| The crater | 2026-11-25 18:45 | November 25, 2026, shown from 18:45; the crater as large as a stadium, the flattened side, the tumbling: https://www.esa.int/articles/about-us/directorates/operations/space-safety/hera/hera-reveals-stadium-sized-asteroid-crater-left-after-spacecraft-impact . |
