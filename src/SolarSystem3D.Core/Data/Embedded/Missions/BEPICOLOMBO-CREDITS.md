# Paths of BepiColombo: MPO and Mio: sources and credits

`bepicolombo.paths` is made by `tools/missions/build_inner_paths.py bepicolombo`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: ESA, JAXA; ESA's flight dynamics team, by way of JPL Horizons (MPO) and ESA's SPICE archive (Mio).

**MPO** (-121), ESA's Mercury Planetary Orbiter, carried Mio and the transfer module until it reached Mercury: Horizons' object -121, "data fit through
2026-Dec-14, prediction thereafter": **solid** to 2026-12-14, **dashed** (Predicted) to 2027-04-10, where Horizons' file ends.

**Mio** (-68), JAXA's Mercury Magnetospheric Orbiter, rode on MPO until the separation at 22:47 UTC on 2026-12-09. Its own path is ESA's forecast, made
in May 2026, before the insertion burn of November 21 stopped early and the arrival was planned again. Its orbit is the one MPO was on at the separation
(590 by 11,638 km up, 9.30 hours, in the same plane to 0.1 degrees), but it places Mio 93 minutes off along it, 5,400 km from MPO. So the app reads the
forecast 93.03 minutes later, which puts Mio where MPO was, and eases the last km over an hour (see the joins). **Dashed** (Predicted)
to 2027-12-09, less those minutes.

Horizons' path is a chain of ESA's solutions; where one ends and the next begins elsewhere the samples are cut and the pieces joined, as for Akatsuki.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -121 | 2018-10-20 02:14 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Earth |
| -121 | 2018-10-22 00:00 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2020-04-07 04:25 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Earth |
| -121 | 2020-04-13 04:25 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2020-10-12 03:58 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Venus |
| -121 | 2020-10-18 03:58 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2021-08-07 13:52 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Venus |
| -121 | 2021-08-13 13:52 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2021-09-28 23:35 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2021-10-04 23:35 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2022-06-20 09:44 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2022-06-26 09:44 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2023-06-16 19:34 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2023-06-22 19:34 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2024-09-01 21:48 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2024-09-07 21:48 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2024-11-28 14:23 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2024-12-04 14:23 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2025-01-05 05:59 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2025-01-11 05:59 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Sun |
| -121 | 2026-10-15 00:00 | Tracked | JPL Horizons: ESA's reconstruction of MPO | Mercury |
| -121 | 2026-12-14 00:00 | Predicted | JPL Horizons: ESA's prediction for MPO | Mercury |
| -68 | 2026-12-09 22:50 | Predicted | `bc_mmo_jlp_20261209_20271210_v01.bsp`: ESA's forecast of May 2026, read 93 minutes later | Mercury |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://spiftp.esac.esa.int/data/SPICE/BEPICOLOMBO/kernels/spk/bc_mmo_jlp_20261209_20271210_v01.bsp | `b0c0d05db594617ba0643ccd4cfdd4f0746b7657cb929580663a764155f4b556` | Mio's forecast "as delivered by the Flight Dynamics team on May 27, 2026", from Mercury, 2026-12-09 22:48:51 UTC to 2027-12-09. |
| https://spiftp.esac.esa.int/data/SPICE/BEPICOLOMBO/kernels/spk/bc_mmo_separation_20261209_20261209_v01.bsp | `44c0f3ff754c496c9c4ef3595bd4d77cff9a9b18ffeb3f3598029961c87856ad` | Mio from MPO for the 54 seconds before the forecast begins, 22:47:57 to 22:48:51 UTC: read for the distance only. |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2018-10-22 00:00 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Earth | 726 m | 30.0 days after |
| 2020-04-07 04:25 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Earth | 2.0 km | 30.0 days before |
| 2020-04-13 04:25 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Earth | 1.6 km | 30.0 days after |
| 2020-10-12 03:58 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Venus | 1.2 km | 30.0 days before |
| 2020-10-18 03:58 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Venus | 1.1 km | 3.2 days after |
| 2020-10-24 11:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 17.0 km | 3.2 days before |
| 2021-04-12 15:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 11.2 km | 30.0 days before |
| 2021-06-08 16:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 5.6 km | 28.5 days before |
| 2021-08-07 13:52 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Venus | 443 m | 29.9 days before |
| 2021-08-13 13:52 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Venus | 787 m | 23.2 days after |
| 2021-09-28 23:35 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 943 m | 23.2 days before |
| 2021-10-04 23:35 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 1.0 km | 13.5 days after |
| 2021-10-31 23:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 6.8 km | 13.5 days before |
| 2021-12-11 12:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 37.5 km | 20.3 days before |
| 2022-02-15 02:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 7.9 km | 30.0 days before |
| 2022-06-20 09:44 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 530 m | 30.0 days before |
| 2022-06-26 09:44 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 705 m | 18.5 days after |
| 2022-08-02 10:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 13.7 km | 18.5 days before |
| 2022-09-01 11:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 9.6 km | 15.0 days before |
| 2022-12-01 01:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 13.9 km | 30.0 days before |
| 2023-02-17 07:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 8.3 km | 30.0 days before |
| 2023-05-03 21:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 57.6 km | 30.0 days before |
| 2023-06-16 19:34 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 110 m | 22.0 days before |
| 2023-06-22 19:34 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 1.6 km | 30.0 days after |
| 2024-07-21 20:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 5.8 km | 30.0 days before |
| 2024-07-31 21:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 34.2 km | 5.0 days before |
| 2024-09-01 21:48 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 339 m | 16.0 days before |
| 2024-09-07 21:48 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 542 m | 30.0 days after |
| 2024-11-28 14:23 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 309 m | 30.0 days before |
| 2024-12-04 14:23 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 1.3 km | 15.8 days after |
| 2025-01-05 05:59 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 306 m | 15.8 days before |
| 2025-01-11 05:59 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 456 m | 30.0 days after |
| 2026-06-30 16:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 8.4 km | 30.0 days before |
| 2026-09-03 17:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 4.4 km | 30.0 days before |
| 2026-09-24 13:30 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Sun | 16.0 km | 10.4 days before |
| 2026-10-15 00:00 | JPL Horizons: ESA's reconstruction of MPO, from Sun | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 134 m | 10.2 days before |
| 2026-11-21 19:03 | JPL Horizons: ESA's reconstruction of MPO, from Mercury | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 1.3 km | 1.0 days before |
| 2026-11-27 23:29 | JPL Horizons: ESA's reconstruction of MPO, from Mercury | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 2.2 km | 1.0 days before |
| 2026-12-01 13:35 | JPL Horizons: ESA's reconstruction of MPO, from Mercury | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 2.2 km | 1.0 days before |
| 2026-12-04 15:29 | JPL Horizons: ESA's reconstruction of MPO, from Mercury | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 1.5 km | 1.0 days before |
| 2026-12-07 08:09 | JPL Horizons: ESA's reconstruction of MPO, from Mercury | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 2.6 km | 1.0 days before |
| 2026-12-13 12:37 | JPL Horizons: ESA's reconstruction of MPO, from Mercury | JPL Horizons: ESA's reconstruction of MPO, from Mercury | 1.7 km | 1.0 days before |
| 2026-12-09 22:50 | `bc_mmo_jlp_20261209_20271210_v01.bsp`: ESA's forecast of May 2026, read 93 minutes later, from Mercury | JPL Horizons: MPO, from Mercury | 14.1 km | 0.0 days after |

Beside a world, 7 more joins were moved by 14.1 km at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Earth | 2020-04-10 04:24:57.2 | 12,686 km from the surface | 12,700 km | -0.11% | Wikipedia, BepiColombo, its table of the mission |
| Venus | 2020-10-15 03:58:31.6 | 10,722 km from the surface | 10,720 km | +0.02% | Wikipedia, BepiColombo, its table of the mission |
| Venus | 2021-08-10 13:51:53.7 | 553 km from the surface | 552 km | +0.10% | Wikipedia, BepiColombo, its table of the mission |
| Mercury | 2021-10-01 23:34:41.6 | 200 km from the surface | 199 km | +0.30% | Wikipedia, BepiColombo, its table of the mission |
| Mercury | 2022-06-23 09:44:22.0 | 199 km from the surface | 200 km | -0.56% | Wikipedia, BepiColombo, its table of the mission |
| Mercury | 2023-06-19 19:34:24.9 | 236 km from the surface | 236 km | -0.16% | Wikipedia, BepiColombo, its table of the mission |
| Mercury | 2024-09-04 21:48:48.8 | 164 km from the surface | 165 km | -0.51% | Wikipedia, BepiColombo, its table of the mission |
| Mercury | 2024-12-01 14:23:41.4 | 37,626 km from the surface | 37,626 km | +0.00% | Wikipedia, BepiColombo, its table of the mission |
| Mercury | 2025-01-08 05:58:51.7 | 296 km from the surface | 295 km | +0.28% | Wikipedia, BepiColombo, its table of the mission |

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- MPO-BepiColombo (Spacecraft) (-121) {source: MPO-BepiColombo}

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Wikipedia" is https://en.wikipedia.org/wiki/BepiColombo , its table of the mission and its sections on the
orbit insertion and the separation, which quote ESA; "Horizons" is JPL Horizons' notes on -121 (revised December 15, 2026). A flyby is at the second of the path's least
distance; its height is the path's, above the app's surface of the planet.

| Event | In the app | Page |
|---|---|---|
| Launch | 2018-10-20 02:13:30 | "20 October 2018, 01:45 UTC", from the Guiana Space Centre on an Ariane 5: Wikipedia. The path starts at 02:14 TDB, 02:12:51 UTC. |
| Earth | 2020-04-10 04:24:57 | 04:25 UTC, 12,700 km: Wikipedia. The path: 12,686 km above a ball of 6,378.14 km. |
| Venus | 2020-10-15 03:58:32 | 03:58 UTC, 10,720 km: Wikipedia. The path: 10,722 km. |
| Venus again | 2021-08-10 13:51:54 | 13:52 UTC, 552 km: Wikipedia. The path: 553 km. |
| Mercury | 2021-10-01 23:34:42 | 23:35 UTC, 199 km: Wikipedia. The path: 200 km. |
| Mercury again | 2022-06-23 09:44:22 | 09:44 UTC, 200 km: Wikipedia. The path: 199 km. |
| Mercury, the third time | 2023-06-19 19:34:25 | 19:34 UTC, 236 km: Wikipedia. The path: 235.6 km above a ball of 2,439.7 km, 235 km above the app's Mercury: "about 235 km". |
| Mercury, the fourth time | 2024-09-04 21:48:49 | 21:48 UTC, 165 km, "Closest flyby of a planet ever performed": Wikipedia. The path: 164 km. |
| Mercury, the fifth time | 2024-12-01 14:23:41 | 14:23 UTC, 37,626 km: Wikipedia. The path: 37,626 km. |
| Mercury, the sixth time | 2025-01-08 05:58:52 | 05:59 UTC, 295 km, the camera imaging the north pole: Wikipedia. The path: 296 km. |
| Into orbit | 2026-11-21 18:24 | "On 21 November 2026, at 18:24 UTC, while the stack was passing 635 km above Mercury's surface", MPO's thrusters started firing; the burn stopped early, "the first ever interplanetary orbit insertion performed using weak stability capture": Wikipedia. |
| Mio separates | 2026-12-09 22:47 | "The two BepiColombo orbiters successfully separated on 9 December at 22:47 UTC, 8,847 km above Mercury's surface"; "the first ever two-orbiter mission at Mercury": Wikipedia; the same time and height: Horizons. |

- Mio's own path: ESA's forecast `bc_mmo_jlp_20261209_20271210_v01.bsp`, "as delivered by the Flight Dynamics team on May 27, 2026". Its orbit is MPO's at the separation (590 by
  11,638 km up, 9.30 hours, the same plane to 0.1 degrees), but it places Mio 5,387 km away along it. Read 93.03 minutes later it is 14.1 km from MPO, and that is eased over an
  hour. A newer forecast of Mio was not found in ESA's archive on 2026-12-21 (the `mlt` files there are older).
