# Path of Akatsuki: sources and credits

`akatsuki.paths` is made by `tools/missions/build_inner_paths.py akatsuki`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: JAXA/ISAS; the ISAS, JAXA and JPL navigation team, by way of JPL Horizons.

One path from Horizons' object -5: the team's final reconstruction, fitted to the tracking up to 2024-04-26, when contact was lost (**solid**); then JAXA's
preliminary solution to 2025-07-23 and its prediction to 2025-08-24 (**dashed**, Predicted). Horizons' notes: "Final reconstruction fit to tracking data
up to 2024-Apr-26. Preliminary solution 2024-Apr-26 to 2025-Jul-23, prediction thereafter."

Horizons' last file runs to 2025-08-24, but from 22:40 UTC on 2025-07-30 it puts the craft 456 million km from Venus, so the path ends at 21:00 TDB that day.

Horizons' path is a chain of the team's solutions, and where one ends the next can begin up to 118 km away (the largest at Venus, on 2015-12-07 at 02:00, as the
approach gives way to the orbit). The samples are cut at every jump over 1 km (5 km around the Sun), so that no
interpolation runs across one, and the pieces are joined below. On the night of the insertion three solutions meet within three hours, one of them 615 km above
Venus, so from 23:00 to 03:00 TDB the joined path matches none of them: it is drawn **dashed** (Calculated).

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -5 | 2010-05-21 00:53 | Tracked | JPL Horizons: the navigation team's reconstruction | Earth |
| -5 | 2010-05-23 00:00 | Tracked | JPL Horizons: the navigation team's reconstruction | Sun |
| -5 | 2010-12-03 00:00 | Tracked | JPL Horizons: the navigation team's reconstruction | Venus |
| -5 | 2010-12-11 00:00 | Tracked | JPL Horizons: the navigation team's reconstruction | Sun |
| -5 | 2015-11-29 00:00 | Tracked | JPL Horizons: the navigation team's reconstruction | Venus |
| -5 | 2015-12-06 23:00 | Calculated | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet | Venus |
| -5 | 2015-12-07 03:00 | Tracked | JPL Horizons: the navigation team's reconstruction | Venus |
| -5 | 2024-04-26 00:00 | Predicted | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost | Venus |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2010-05-23 00:00 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Earth | 117 km | 18.2 days after |
| 2010-06-28 10:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 20.9 km | 18.2 days before |
| 2010-12-03 00:00 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Venus | 485 m | 30.0 days before |
| 2010-12-06 23:53 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.7 km | 1.0 days before |
| 2010-12-11 00:00 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Venus | 603 m | 1.8 days after |
| 2010-12-14 12:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 30.6 km | 1.8 days before |
| 2010-12-22 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 27.2 km | 3.8 days before |
| 2010-12-28 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 77.2 km | 3.0 days before |
| 2011-01-06 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 12.0 km | 4.5 days before |
| 2011-01-13 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 101 km | 3.5 days before |
| 2011-01-19 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.3 km | 3.0 days before |
| 2011-01-27 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 77.3 km | 4.0 days before |
| 2011-02-02 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 54.6 km | 3.0 days before |
| 2011-02-09 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 56.7 km | 3.5 days before |
| 2011-02-14 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 21.1 km | 2.5 days before |
| 2011-02-23 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 88.2 km | 4.5 days before |
| 2011-03-03 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 49.6 km | 4.0 days before |
| 2011-03-10 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 27.5 km | 3.5 days before |
| 2011-03-17 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 168 km | 3.5 days before |
| 2011-03-24 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 8.0 km | 3.5 days before |
| 2011-03-30 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 16.2 km | 3.0 days before |
| 2011-04-06 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.4 km | 3.5 days before |
| 2011-04-12 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 48.0 km | 3.0 days before |
| 2011-04-20 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 46.0 km | 4.0 days before |
| 2011-04-27 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 52.8 km | 3.5 days before |
| 2011-05-02 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 35.2 km | 2.5 days before |
| 2011-05-11 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 97.5 km | 4.5 days before |
| 2011-05-18 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 81.3 km | 3.5 days before |
| 2011-05-31 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 105 km | 6.5 days before |
| 2011-06-07 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.9 km | 3.5 days before |
| 2011-06-15 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 212 km | 4.0 days before |
| 2011-06-22 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 22.5 km | 3.5 days before |
| 2011-07-05 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 521 km | 6.5 days before |
| 2011-07-13 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 180 km | 4.0 days before |
| 2011-07-19 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 154 km | 3.0 days before |
| 2011-07-26 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 131 km | 3.5 days before |
| 2011-08-01 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 128 km | 3.0 days before |
| 2011-08-08 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 46.4 km | 3.5 days before |
| 2011-08-15 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 317 km | 3.5 days before |
| 2011-08-23 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 45.5 km | 4.0 days before |
| 2011-09-01 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 74.0 km | 4.5 days before |
| 2011-09-21 03:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 31.0 km | 9.9 days before |
| 2011-09-28 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 576 km | 3.6 days before |
| 2011-10-05 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 283 km | 3.5 days before |
| 2011-10-06 02:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 9.7 km | 0.4 days before |
| 2011-10-13 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 10.7 km | 3.5 days before |
| 2011-10-19 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.1 km | 3.1 days before |
| 2011-10-26 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.7 km | 3.5 days before |
| 2011-11-01 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 21.0 km | 2.9 days before |
| 2011-11-05 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 35.3 km | 2.1 days before |
| 2011-11-10 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 64.7 km | 2.4 days before |
| 2011-11-16 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 42.5 km | 3.1 days before |
| 2011-11-21 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 95.0 km | 2.4 days before |
| 2011-11-26 00:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 9.1 km | 2.4 days before |
| 2011-11-30 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 9.3 km | 2.2 days before |
| 2011-12-12 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.5 km | 6.0 days before |
| 2011-12-19 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.7 km | 3.5 days before |
| 2011-12-26 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.1 km | 3.5 days before |
| 2012-01-04 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.0 km | 4.5 days before |
| 2012-01-16 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.1 km | 6.0 days before |
| 2012-01-23 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.0 km | 3.5 days before |
| 2012-01-30 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.2 km | 3.5 days before |
| 2012-03-19 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.3 km | 24.5 days before |
| 2012-04-02 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.3 km | 7.0 days before |
| 2012-04-09 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 20.2 km | 3.5 days before |
| 2012-04-16 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 25.2 km | 3.5 days before |
| 2012-04-23 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.5 km | 3.5 days before |
| 2012-05-01 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 11.9 km | 4.0 days before |
| 2012-05-07 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 26.2 km | 3.0 days before |
| 2012-05-14 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.1 km | 3.5 days before |
| 2012-05-21 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 75.8 km | 3.5 days before |
| 2012-05-29 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 92.9 km | 4.0 days before |
| 2012-06-04 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 9.1 km | 3.0 days before |
| 2012-06-11 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.1 km | 3.5 days before |
| 2012-06-18 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 65.4 km | 3.5 days before |
| 2012-06-25 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.9 km | 3.5 days before |
| 2012-07-02 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 79.8 km | 3.5 days before |
| 2012-07-09 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 39.4 km | 3.5 days before |
| 2012-07-16 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 42.0 km | 3.5 days before |
| 2012-07-23 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 69.4 km | 3.5 days before |
| 2012-07-30 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 33.2 km | 3.5 days before |
| 2012-08-06 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 19.6 km | 3.5 days before |
| 2012-08-13 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 10.4 km | 3.5 days before |
| 2012-08-20 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 66.8 km | 3.5 days before |
| 2012-08-27 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 36.9 km | 3.5 days before |
| 2012-09-03 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 75.3 km | 3.5 days before |
| 2012-09-10 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 55.9 km | 3.5 days before |
| 2012-09-14 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 34.7 km | 2.0 days before |
| 2012-10-15 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 53.0 km | 15.5 days before |
| 2012-10-22 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 45.0 km | 3.5 days before |
| 2012-10-29 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 20.6 km | 3.5 days before |
| 2012-11-07 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.5 km | 4.5 days before |
| 2012-11-12 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 53.4 km | 2.5 days before |
| 2012-11-20 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 8.5 km | 4.0 days before |
| 2012-11-26 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 26.4 km | 3.0 days before |
| 2012-12-05 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 37.8 km | 4.5 days before |
| 2012-12-10 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.4 km | 2.5 days before |
| 2012-12-19 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 26.4 km | 4.5 days before |
| 2012-12-24 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 24.4 km | 2.5 days before |
| 2012-12-28 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 19.4 km | 2.0 days before |
| 2013-01-07 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 10.7 km | 5.0 days before |
| 2013-01-14 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.5 km | 3.5 days before |
| 2013-01-28 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.8 km | 7.0 days before |
| 2013-02-06 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.4 km | 4.5 days before |
| 2013-02-11 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.0 km | 2.5 days before |
| 2013-02-15 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.7 km | 2.0 days before |
| 2013-02-25 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.1 km | 5.0 days before |
| 2013-03-13 09:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.7 km | 8.0 days before |
| 2013-04-08 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.9 km | 13.0 days before |
| 2013-05-27 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.2 km | 24.5 days before |
| 2013-07-08 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.5 km | 21.0 days before |
| 2013-07-15 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 25.2 km | 3.5 days before |
| 2013-07-22 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.1 km | 3.5 days before |
| 2013-07-29 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.5 km | 3.5 days before |
| 2013-08-05 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 10.8 km | 3.5 days before |
| 2013-08-12 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 11.9 km | 3.5 days before |
| 2013-08-19 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.3 km | 3.5 days before |
| 2013-08-26 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 19.6 km | 3.5 days before |
| 2013-09-02 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.3 km | 3.5 days before |
| 2013-09-09 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 40.6 km | 3.5 days before |
| 2013-09-13 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 22.3 km | 2.0 days before |
| 2013-09-23 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.5 km | 5.0 days before |
| 2013-09-30 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 16.5 km | 3.5 days before |
| 2013-10-07 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 39.4 km | 3.5 days before |
| 2013-10-14 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 86.9 km | 3.5 days before |
| 2013-10-23 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 179 km | 4.5 days before |
| 2013-11-04 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 49.7 km | 6.0 days before |
| 2013-11-11 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 108 km | 3.5 days before |
| 2013-11-18 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 79.5 km | 3.5 days before |
| 2013-11-27 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 74.8 km | 4.5 days before |
| 2013-12-02 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 111 km | 2.5 days before |
| 2013-12-17 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 45.5 km | 7.5 days before |
| 2013-12-25 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 327 km | 4.0 days before |
| 2014-01-06 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 73.1 km | 6.0 days before |
| 2014-01-13 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 102 km | 3.5 days before |
| 2014-01-18 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 63.3 km | 2.5 days before |
| 2014-01-24 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 49.5 km | 3.0 days before |
| 2014-02-01 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 39.0 km | 4.0 days before |
| 2014-02-07 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 64.5 km | 3.0 days before |
| 2014-02-18 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 74.3 km | 5.5 days before |
| 2014-03-03 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.6 km | 6.5 days before |
| 2014-03-08 03:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 17.9 km | 2.4 days before |
| 2014-03-24 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 10.2 km | 8.1 days before |
| 2014-03-31 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 11.8 km | 3.5 days before |
| 2014-04-07 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.3 km | 3.5 days before |
| 2014-04-14 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.8 km | 3.5 days before |
| 2014-04-28 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 13.3 km | 7.0 days before |
| 2014-05-19 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.1 km | 10.5 days before |
| 2014-06-02 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 11.7 km | 7.0 days before |
| 2014-06-16 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.1 km | 7.0 days before |
| 2014-06-23 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.0 km | 3.5 days before |
| 2014-06-30 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 7.1 km | 3.5 days before |
| 2014-08-18 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.8 km | 24.5 days before |
| 2014-08-25 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.4 km | 3.5 days before |
| 2014-09-08 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.6 km | 7.0 days before |
| 2014-09-15 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.2 km | 3.5 days before |
| 2014-09-22 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.1 km | 3.5 days before |
| 2014-09-29 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 20.1 km | 3.5 days before |
| 2014-10-06 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 17.0 km | 3.5 days before |
| 2014-10-13 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 27.3 km | 3.5 days before |
| 2014-10-20 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 39.0 km | 3.5 days before |
| 2014-10-27 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 104 km | 3.5 days before |
| 2014-11-03 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 22.6 km | 3.5 days before |
| 2014-11-10 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 27.3 km | 3.5 days before |
| 2014-11-17 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 56.2 km | 3.5 days before |
| 2014-11-24 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 31.7 km | 3.5 days before |
| 2014-12-01 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 39.4 km | 3.5 days before |
| 2014-12-08 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 104 km | 3.5 days before |
| 2014-12-15 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 60.4 km | 3.5 days before |
| 2014-12-22 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 37.9 km | 3.5 days before |
| 2015-01-05 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 131 km | 7.0 days before |
| 2015-01-12 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 35.7 km | 3.5 days before |
| 2015-01-19 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 161 km | 3.5 days before |
| 2015-01-26 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 66.5 km | 3.5 days before |
| 2015-02-06 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 94.9 km | 5.5 days before |
| 2015-02-16 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 99.2 km | 5.0 days before |
| 2015-02-23 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 92.2 km | 3.5 days before |
| 2015-02-27 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 129 km | 2.0 days before |
| 2015-03-11 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 118 km | 6.0 days before |
| 2015-03-18 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 150 km | 3.5 days before |
| 2015-03-24 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 75.6 km | 3.0 days before |
| 2015-04-01 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 67.0 km | 4.0 days before |
| 2015-04-08 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 31.5 km | 3.5 days before |
| 2015-04-15 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 33.3 km | 3.5 days before |
| 2015-04-22 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 38.4 km | 3.5 days before |
| 2015-04-29 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.8 km | 3.5 days before |
| 2015-05-01 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 18.7 km | 1.0 days before |
| 2015-05-11 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 23.8 km | 5.0 days before |
| 2015-05-20 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 8.7 km | 4.5 days before |
| 2015-05-27 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.0 km | 3.5 days before |
| 2015-06-03 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 19.5 km | 3.5 days before |
| 2015-06-10 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 11.1 km | 3.5 days before |
| 2015-06-17 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 24.4 km | 3.5 days before |
| 2015-06-24 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 11.9 km | 3.5 days before |
| 2015-06-30 23:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 640 m | 3.4 days before |
| 2015-07-01 10:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 16.2 km | 0.2 days before |
| 2015-07-08 07:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.1 km | 3.4 days before |
| 2015-07-17 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 29.6 km | 4.4 days before |
| 2015-07-24 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 88.9 km | 3.5 days before |
| 2015-07-31 04:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 22.9 km | 3.5 days before |
| 2015-08-12 08:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 15.5 km | 6.1 days before |
| 2015-09-30 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 6.0 km | 24.5 days before |
| 2015-10-07 06:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 9.9 km | 3.5 days before |
| 2015-10-14 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 14.5 km | 3.5 days before |
| 2015-10-28 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 5.4 km | 7.0 days before |
| 2015-11-02 05:30 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Sun | 8.4 km | 2.5 days before |
| 2015-11-29 00:00 | JPL Horizons: the navigation team's reconstruction, from Sun | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 13.4 days before |
| 2015-12-04 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2015-12-06 23:02 | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet, from Venus | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet, from Venus | 3.7 km | 0.0 days before |
| 2015-12-07 00:02 | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet, from Venus | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet, from Venus | 25.3 km | 0.0 days before |
| 2015-12-07 02:02 | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet, from Venus | JPL Horizons: the navigation team's reconstruction, joined where its solutions meet, from Venus | 118 km | 0.0 days before |
| 2015-12-10 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.8 km | 1.0 days before |
| 2015-12-17 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2015-12-20 14:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.5 km | 1.0 days before |
| 2015-12-31 00:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 1.0 days before |
| 2016-01-14 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2016-01-20 17:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.4 km | 1.0 days before |
| 2016-02-03 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.2 km | 1.0 days before |
| 2016-02-09 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 14.9 km | 1.0 days before |
| 2016-02-17 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.1 km | 1.0 days before |
| 2016-02-24 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.6 km | 1.0 days before |
| 2016-03-02 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.2 km | 1.0 days before |
| 2016-03-09 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.1 km | 1.0 days before |
| 2016-03-14 10:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 915 m | 1.0 days before |
| 2016-03-16 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.6 km | 0.9 days before |
| 2016-03-23 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.8 km | 1.0 days before |
| 2016-03-24 21:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.0 km | 0.8 days before |
| 2016-03-30 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.5 km | 1.0 days before |
| 2016-04-04 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 22.4 km | 1.0 days before |
| 2016-04-06 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 1.0 days before |
| 2016-04-13 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.6 km | 1.0 days before |
| 2016-04-15 03:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.1 km | 0.9 days before |
| 2016-04-20 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.9 km | 1.0 days before |
| 2016-04-26 00:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 412 m | 1.0 days before |
| 2016-05-11 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.4 km | 1.0 days before |
| 2016-05-25 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.1 km | 1.0 days before |
| 2016-05-28 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2016-06-22 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.4 km | 1.0 days before |
| 2016-07-05 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.5 km | 1.0 days before |
| 2016-07-12 07:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.5 km | 1.0 days before |
| 2016-07-20 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.3 km | 1.0 days before |
| 2016-07-23 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.9 km | 1.0 days before |
| 2016-07-27 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 34.0 km | 1.0 days before |
| 2016-08-02 22:37 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.7 km | 1.0 days before |
| 2016-08-04 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.8 km | 0.7 days before |
| 2016-08-10 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.9 km | 1.0 days before |
| 2016-08-17 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.8 km | 1.0 days before |
| 2016-08-24 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.1 km | 1.0 days before |
| 2016-08-31 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2016-09-07 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.9 km | 1.0 days before |
| 2016-09-14 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.2 km | 1.0 days before |
| 2016-09-20 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.6 km | 1.0 days before |
| 2016-09-28 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.9 km | 1.0 days before |
| 2016-10-05 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.7 km | 1.0 days before |
| 2016-10-12 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2016-10-27 05:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2016-10-30 03:07 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.9 km | 1.0 days before |
| 2016-11-09 22:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.2 km | 1.0 days before |
| 2016-11-15 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.9 km | 1.0 days before |
| 2016-11-20 18:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2016-11-23 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2016-12-07 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.0 km | 1.0 days before |
| 2016-12-21 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.1 km | 1.0 days before |
| 2016-12-26 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 14.1 km | 1.0 days before |
| 2017-01-04 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.3 km | 1.0 days before |
| 2017-01-18 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.8 km | 1.0 days before |
| 2017-01-25 08:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2017-02-01 10:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2017-02-08 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.7 km | 1.0 days before |
| 2017-02-16 22:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.1 km | 1.0 days before |
| 2017-02-27 18:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.7 km | 1.0 days before |
| 2017-02-28 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.9 km | 0.2 days before |
| 2017-03-10 14:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2017-03-14 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2017-03-28 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.4 km | 1.0 days before |
| 2017-04-05 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.2 km | 1.0 days before |
| 2017-04-18 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2017-04-25 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2017-05-01 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2017-05-08 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.2 km | 1.0 days before |
| 2017-05-17 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.2 km | 1.0 days before |
| 2017-05-24 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2017-06-06 18:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 1.0 days before |
| 2017-06-14 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2017-06-17 14:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.4 km | 1.0 days before |
| 2017-06-21 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.0 km | 1.0 days before |
| 2017-06-28 01:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.1 km | 1.0 days before |
| 2017-06-28 09:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.9 km | 0.2 days before |
| 2017-07-12 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.4 km | 1.0 days before |
| 2017-07-19 01:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.7 km | 1.0 days before |
| 2017-07-27 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2017-08-02 05:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2017-08-09 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2017-08-16 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.2 km | 1.0 days before |
| 2017-08-22 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.1 km | 1.0 days before |
| 2017-08-30 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.5 km | 1.0 days before |
| 2017-09-06 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.2 km | 1.0 days before |
| 2017-09-20 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 26.8 km | 1.0 days before |
| 2017-09-24 14:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.3 km | 1.0 days before |
| 2017-09-27 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.4 km | 1.0 days before |
| 2017-10-04 01:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.1 km | 1.0 days before |
| 2017-10-05 09:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.2 km | 0.7 days before |
| 2017-10-11 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.8 km | 1.0 days before |
| 2017-10-16 05:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.1 km | 1.0 days before |
| 2017-10-18 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2017-10-23 05:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 17.6 km | 1.0 days before |
| 2017-11-20 05:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.1 km | 1.0 days before |
| 2017-11-30 01:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.2 km | 1.0 days before |
| 2017-12-06 05:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.9 km | 1.0 days before |
| 2017-12-12 05:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.6 km | 1.0 days before |
| 2017-12-20 05:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2017-12-28 04:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.2 km | 1.0 days before |
| 2018-01-12 09:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2018-01-22 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.7 km | 1.0 days before |
| 2018-01-23 05:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.7 km | 0.5 days before |
| 2018-01-31 04:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.1 km | 1.0 days before |
| 2018-02-03 00:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.6 km | 1.0 days before |
| 2018-02-07 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.3 km | 1.0 days before |
| 2018-02-13 21:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 131 m | 1.0 days before |
| 2018-02-22 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.3 km | 1.0 days before |
| 2018-03-01 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.0 km | 1.0 days before |
| 2018-03-07 02:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2018-03-12 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.2 km | 1.0 days before |
| 2018-03-21 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.9 km | 1.0 days before |
| 2018-04-04 09:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 1.0 days before |
| 2018-04-11 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2018-04-18 10:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.9 km | 1.0 days before |
| 2018-04-30 10:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.6 km | 1.0 days before |
| 2018-05-02 04:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.6 km | 0.9 days before |
| 2018-05-09 10:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2018-05-13 00:37 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.9 km | 1.0 days before |
| 2018-05-23 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.7 km | 1.0 days before |
| 2018-05-23 20:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.3 km | 0.3 days before |
| 2018-05-30 11:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.2 km | 1.0 days before |
| 2018-06-03 16:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.3 km | 1.0 days before |
| 2018-06-06 11:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.8 km | 1.0 days before |
| 2018-06-18 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 33.0 km | 1.0 days before |
| 2018-06-27 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.4 km | 1.0 days before |
| 2018-07-03 11:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.0 km | 1.0 days before |
| 2018-07-11 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.2 km | 1.0 days before |
| 2018-07-18 11:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 1.0 days before |
| 2018-07-25 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.0 km | 1.0 days before |
| 2018-08-15 09:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.9 km | 1.0 days before |
| 2018-08-20 00:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.1 km | 1.0 days before |
| 2018-08-22 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.7 km | 1.0 days before |
| 2018-08-28 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.9 km | 1.0 days before |
| 2018-08-30 20:07 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 26.3 km | 1.0 days before |
| 2018-09-05 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2018-09-10 15:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.0 km | 1.0 days before |
| 2018-09-21 11:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2018-09-25 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.0 km | 1.0 days before |
| 2018-10-03 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.0 km | 1.0 days before |
| 2018-10-17 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.8 km | 1.0 days before |
| 2018-11-07 05:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2018-11-14 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.5 km | 1.0 days before |
| 2018-11-20 04:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2018-11-28 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.8 km | 1.0 days before |
| 2018-12-04 22:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2018-12-07 19:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.0 km | 1.0 days before |
| 2018-12-12 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2018-12-18 15:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 22.4 km | 1.0 days before |
| 2018-12-29 10:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.7 km | 1.0 days before |
| 2019-01-09 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2019-01-09 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 0.1 days before |
| 2019-01-16 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.9 km | 1.0 days before |
| 2019-01-21 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2019-01-28 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 35.7 km | 1.0 days before |
| 2019-02-12 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.4 km | 1.0 days before |
| 2019-02-19 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.8 km | 1.0 days before |
| 2019-02-26 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.9 km | 1.0 days before |
| 2019-03-04 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.8 km | 1.0 days before |
| 2019-03-11 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.4 km | 1.0 days before |
| 2019-03-19 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.8 km | 1.0 days before |
| 2019-03-27 14:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2019-04-03 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.2 km | 1.0 days before |
| 2019-04-07 10:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.0 km | 1.0 days before |
| 2019-04-10 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.1 km | 1.0 days before |
| 2019-04-17 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.3 km | 1.0 days before |
| 2019-04-18 06:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 16.9 km | 0.6 days before |
| 2019-04-24 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.0 km | 1.0 days before |
| 2019-04-29 02:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.4 km | 1.0 days before |
| 2019-05-06 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.2 km | 1.0 days before |
| 2019-05-15 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.3 km | 1.0 days before |
| 2019-05-22 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2019-06-19 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.2 km | 1.0 days before |
| 2019-07-03 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.0 km | 1.0 days before |
| 2019-07-10 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 14.1 km | 1.0 days before |
| 2019-07-15 10:07 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 458 m | 1.0 days before |
| 2019-07-17 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 31.5 km | 1.0 days before |
| 2019-07-24 08:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 33.4 km | 1.0 days before |
| 2019-07-26 06:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.5 km | 1.0 days before |
| 2019-07-31 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.8 km | 1.0 days before |
| 2019-08-06 01:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.1 km | 1.0 days before |
| 2019-08-16 21:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.0 km | 1.0 days before |
| 2019-09-11 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.2 km | 1.0 days before |
| 2019-09-17 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2019-10-09 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.8 km | 1.0 days before |
| 2019-10-15 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2019-10-23 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.3 km | 1.0 days before |
| 2019-10-30 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.9 km | 1.0 days before |
| 2019-11-02 05:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 404 m | 1.0 days before |
| 2019-11-06 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2019-11-12 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.8 km | 1.0 days before |
| 2019-11-13 01:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.2 km | 0.5 days before |
| 2019-11-20 07:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.9 km | 1.0 days before |
| 2019-11-23 21:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.5 km | 1.0 days before |
| 2019-11-27 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.9 km | 1.0 days before |
| 2019-12-03 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.9 km | 1.0 days before |
| 2019-12-04 17:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 526 m | 0.8 days before |
| 2019-12-11 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2020-01-07 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.2 km | 1.0 days before |
| 2020-01-15 09:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.7 km | 1.0 days before |
| 2020-01-22 09:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.5 km | 1.0 days before |
| 2020-01-29 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.5 km | 1.0 days before |
| 2020-02-03 10:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 20.2 km | 1.0 days before |
| 2020-02-11 10:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.8 km | 1.0 days before |
| 2020-02-25 10:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.9 km | 1.0 days before |
| 2020-03-01 21:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2020-03-03 06:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.0 km | 0.7 days before |
| 2020-03-11 06:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.7 km | 1.0 days before |
| 2020-03-12 16:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.1 km | 0.7 days before |
| 2020-03-17 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2020-03-23 12:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 628 m | 1.0 days before |
| 2020-04-01 09:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.2 km | 1.0 days before |
| 2020-04-07 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 34.4 km | 1.0 days before |
| 2020-04-21 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.6 km | 1.0 days before |
| 2020-05-05 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.2 km | 1.0 days before |
| 2020-05-19 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.6 km | 1.0 days before |
| 2020-06-03 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2020-06-17 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2020-06-19 16:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 1.0 days before |
| 2020-06-23 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.6 km | 1.0 days before |
| 2020-06-30 12:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.8 km | 1.0 days before |
| 2020-07-08 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.9 km | 1.0 days before |
| 2020-07-11 08:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.0 km | 1.0 days before |
| 2020-07-15 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.9 km | 1.0 days before |
| 2020-07-21 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.2 km | 1.0 days before |
| 2020-07-29 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2020-08-05 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 18.9 km | 1.0 days before |
| 2020-08-12 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.5 km | 1.0 days before |
| 2020-08-19 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.4 km | 1.0 days before |
| 2020-08-26 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.4 km | 1.0 days before |
| 2020-09-01 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 75.1 km | 1.0 days before |
| 2020-09-09 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.0 km | 1.0 days before |
| 2020-09-16 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2020-09-25 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.5 km | 1.0 days before |
| 2020-10-01 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.5 km | 1.0 days before |
| 2020-10-07 12:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.6 km | 1.0 days before |
| 2020-10-18 09:57 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.4 km | 1.0 days before |
| 2020-10-28 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2020-10-29 07:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 0.6 days before |
| 2020-11-04 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.2 km | 1.0 days before |
| 2020-11-18 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.2 km | 1.0 days before |
| 2020-11-25 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.7 km | 1.0 days before |
| 2020-12-02 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.1 km | 1.0 days before |
| 2020-12-09 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2020-12-16 00:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.2 km | 1.0 days before |
| 2020-12-23 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.8 km | 1.0 days before |
| 2020-12-25 03:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.1 km | 1.0 days before |
| 2021-01-06 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 26.3 km | 1.0 days before |
| 2021-01-12 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 20.9 km | 1.0 days before |
| 2021-01-15 06:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 818 m | 1.0 days before |
| 2021-01-19 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 38.5 km | 1.0 days before |
| 2021-01-26 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.7 km | 1.0 days before |
| 2021-01-28 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 41.9 km | 1.0 days before |
| 2021-02-03 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.3 km | 1.0 days before |
| 2021-02-06 03:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 19.2 km | 1.0 days before |
| 2021-02-08 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.2 km | 1.0 days before |
| 2021-02-16 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.8 km | 1.0 days before |
| 2021-02-17 01:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.3 km | 0.4 days before |
| 2021-03-03 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.3 km | 1.0 days before |
| 2021-03-10 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.9 km | 1.0 days before |
| 2021-03-17 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.5 km | 1.0 days before |
| 2021-04-07 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.0 km | 1.0 days before |
| 2021-04-14 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.4 km | 1.0 days before |
| 2021-05-06 00:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 842 m | 1.0 days before |
| 2021-05-12 02:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.3 km | 1.0 days before |
| 2021-05-16 22:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 19.5 km | 1.0 days before |
| 2021-05-26 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2021-05-27 20:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 23.3 km | 0.9 days before |
| 2021-06-02 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 40.8 km | 1.0 days before |
| 2021-06-07 18:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.4 km | 1.0 days before |
| 2021-06-10 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.9 km | 1.0 days before |
| 2021-06-16 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.0 km | 1.0 days before |
| 2021-06-23 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 69.5 km | 1.0 days before |
| 2021-06-30 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.6 km | 1.0 days before |
| 2021-07-07 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 20.7 km | 1.0 days before |
| 2021-07-13 06:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.1 km | 1.0 days before |
| 2021-07-19 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.9 km | 1.0 days before |
| 2021-07-26 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.4 km | 1.0 days before |
| 2021-08-03 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 23.9 km | 1.0 days before |
| 2021-08-10 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.9 km | 1.0 days before |
| 2021-08-17 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.4 km | 1.0 days before |
| 2021-08-24 17:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2021-08-25 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 0.3 days before |
| 2021-09-04 15:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.9 km | 1.0 days before |
| 2021-09-06 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 0.8 days before |
| 2021-09-14 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.2 km | 1.0 days before |
| 2021-09-15 13:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 24.9 km | 0.7 days before |
| 2021-09-20 07:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 24.9 km | 1.0 days before |
| 2021-09-26 11:27 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.2 km | 1.0 days before |
| 2021-09-29 08:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 44.3 km | 1.0 days before |
| 2021-10-06 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 17.7 km | 1.0 days before |
| 2021-10-13 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 18.0 km | 1.0 days before |
| 2021-10-20 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 35.8 km | 1.0 days before |
| 2021-10-27 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 14.0 km | 1.0 days before |
| 2021-11-03 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.1 km | 1.0 days before |
| 2021-11-17 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.8 km | 1.0 days before |
| 2021-11-24 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.2 km | 1.0 days before |
| 2021-12-01 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2021-12-07 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.5 km | 1.0 days before |
| 2021-12-13 10:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.2 km | 1.0 days before |
| 2021-12-15 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 1.0 days before |
| 2021-12-24 09:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 18.8 km | 1.0 days before |
| 2021-12-27 04:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.8 km | 1.0 days before |
| 2022-01-04 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 22.2 km | 1.0 days before |
| 2022-01-05 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 0.5 days before |
| 2022-01-12 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.7 km | 1.0 days before |
| 2022-01-15 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.1 km | 1.0 days before |
| 2022-01-19 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2022-01-25 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.4 km | 1.0 days before |
| 2022-02-01 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.6 km | 1.0 days before |
| 2022-02-09 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.0 km | 1.0 days before |
| 2022-02-16 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2022-03-02 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.4 km | 1.0 days before |
| 2022-03-09 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.6 km | 1.0 days before |
| 2022-03-16 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.9 km | 1.0 days before |
| 2022-03-22 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.2 km | 1.0 days before |
| 2022-03-30 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 38.0 km | 1.0 days before |
| 2022-04-03 03:37 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 510 m | 1.0 days before |
| 2022-04-06 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 38.2 km | 1.0 days before |
| 2022-04-13 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.3 km | 1.0 days before |
| 2022-04-14 02:07 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.8 km | 0.5 days before |
| 2022-04-19 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 42.6 km | 1.0 days before |
| 2022-04-24 23:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 14.7 km | 1.0 days before |
| 2022-04-27 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.8 km | 1.0 days before |
| 2022-05-05 21:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.6 km | 1.0 days before |
| 2022-05-06 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.1 km | 0.1 days before |
| 2022-05-24 01:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.0 km | 1.0 days before |
| 2022-06-01 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 1.0 days before |
| 2022-06-15 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2022-06-22 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.0 km | 1.0 days before |
| 2022-06-29 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 22.8 km | 1.0 days before |
| 2022-07-06 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2022-07-13 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.2 km | 1.0 days before |
| 2022-07-19 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 24.5 km | 1.0 days before |
| 2022-07-22 20:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 387 m | 1.0 days before |
| 2022-07-27 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.6 km | 1.0 days before |
| 2022-08-02 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 1.0 days before |
| 2022-08-02 19:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.9 km | 0.3 days before |
| 2022-08-09 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.3 km | 1.0 days before |
| 2022-08-13 16:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.6 km | 1.0 days before |
| 2022-08-17 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.7 km | 1.0 days before |
| 2022-08-24 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.8 km | 1.0 days before |
| 2022-08-24 14:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 914 m | 0.2 days before |
| 2022-08-30 02:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.7 km | 1.0 days before |
| 2022-09-06 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.6 km | 1.0 days before |
| 2022-09-14 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.0 km | 1.0 days before |
| 2022-09-19 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 34.4 km | 1.0 days before |
| 2022-09-28 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 27.7 km | 1.0 days before |
| 2022-10-04 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.1 km | 1.0 days before |
| 2022-10-10 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.5 km | 1.0 days before |
| 2022-10-14 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 22.0 km | 1.0 days before |
| 2022-11-09 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 21.9 km | 1.0 days before |
| 2022-11-10 13:57 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 545 m | 0.7 days before |
| 2022-11-21 12:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.8 km | 1.0 days before |
| 2022-11-23 08:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.4 km | 0.9 days before |
| 2022-11-30 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 14.5 km | 1.0 days before |
| 2022-12-02 09:57 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.7 km | 1.0 days before |
| 2022-12-07 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 33.6 km | 1.0 days before |
| 2022-12-13 08:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 628 m | 1.0 days before |
| 2022-12-19 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.8 km | 1.0 days before |
| 2022-12-26 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 28.0 km | 1.0 days before |
| 2023-01-11 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.1 km | 1.0 days before |
| 2023-01-18 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.1 km | 1.0 days before |
| 2023-02-01 08:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.3 km | 1.0 days before |
| 2023-02-08 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.3 km | 1.0 days before |
| 2023-02-21 09:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.3 km | 1.0 days before |
| 2023-02-28 09:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.4 km | 1.0 days before |
| 2023-03-01 07:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 346 m | 0.5 days before |
| 2023-03-08 09:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.2 km | 1.0 days before |
| 2023-03-12 05:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.8 km | 1.0 days before |
| 2023-03-22 08:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.7 km | 1.0 days before |
| 2023-03-23 03:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.9 km | 0.4 days before |
| 2023-03-29 08:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.6 km | 1.0 days before |
| 2023-04-03 01:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 49 m | 1.0 days before |
| 2023-04-05 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 1.0 days before |
| 2023-04-11 11:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.9 km | 1.0 days before |
| 2023-04-19 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 6.6 km | 1.0 days before |
| 2023-04-26 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.8 km | 1.0 days before |
| 2023-05-01 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.0 km | 1.0 days before |
| 2023-05-09 11:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 1.0 days before |
| 2023-05-16 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.9 km | 1.0 days before |
| 2023-05-23 11:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.4 km | 1.0 days before |
| 2023-06-07 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2023-06-14 07:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.3 km | 1.0 days before |
| 2023-06-20 00:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 318 m | 1.0 days before |
| 2023-06-21 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.5 km | 0.6 days before |
| 2023-06-30 23:07 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.0 km | 1.0 days before |
| 2023-07-04 06:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2023-07-11 20:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.4 km | 1.0 days before |
| 2023-07-13 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 0.7 days before |
| 2023-07-19 08:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 8.0 km | 1.0 days before |
| 2023-07-22 18:57 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 804 m | 1.0 days before |
| 2023-08-01 05:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2023-08-15 07:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 5.7 km | 1.0 days before |
| 2023-08-30 04:42 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 11.7 km | 1.0 days before |
| 2023-09-06 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.6 km | 1.0 days before |
| 2023-09-10 05:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.7 km | 1.0 days before |
| 2023-09-18 02:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 43.6 km | 1.0 days before |
| 2023-09-27 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.7 km | 1.0 days before |
| 2023-10-02 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.3 km | 1.0 days before |
| 2023-10-08 18:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 718 m | 1.0 days before |
| 2023-10-11 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.3 km | 1.0 days before |
| 2023-10-18 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.9 km | 1.0 days before |
| 2023-10-19 16:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 12.2 km | 0.8 days before |
| 2023-10-24 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.5 km | 1.0 days before |
| 2023-10-30 13:52 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 13.0 km | 1.0 days before |
| 2023-10-31 03:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.8 km | 0.3 days before |
| 2023-11-06 22:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.6 km | 1.0 days before |
| 2023-11-10 12:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.9 km | 1.0 days before |
| 2023-11-14 01:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 15.6 km | 1.0 days before |
| 2023-11-20 01:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 9.9 km | 1.0 days before |
| 2023-11-29 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.3 km | 1.0 days before |
| 2023-12-05 22:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.3 km | 1.0 days before |
| 2023-12-12 22:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.7 km | 1.0 days before |
| 2023-12-18 01:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 10.1 km | 1.0 days before |
| 2023-12-27 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.6 km | 1.0 days before |
| 2024-01-03 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 45.1 km | 1.0 days before |
| 2024-01-17 01:22 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2024-01-23 03:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.6 km | 1.0 days before |
| 2024-01-27 11:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2024-01-31 03:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.5 km | 1.0 days before |
| 2024-02-06 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.8 km | 1.0 days before |
| 2024-02-07 09:17 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 20.4 km | 0.6 days before |
| 2024-02-14 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.4 km | 1.0 days before |
| 2024-02-18 06:47 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 17.7 km | 1.0 days before |
| 2024-02-19 03:12 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.2 km | 0.4 days before |
| 2024-02-28 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.4 km | 1.0 days before |
| 2024-02-29 05:07 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.5 km | 0.5 days before |
| 2024-03-05 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.7 km | 1.0 days before |
| 2024-03-12 04:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.5 km | 1.0 days before |
| 2024-03-18 05:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 2.6 km | 1.0 days before |
| 2024-03-27 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 1.7 km | 1.0 days before |
| 2024-04-03 02:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 4.1 km | 1.0 days before |
| 2024-04-10 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.0 km | 1.0 days before |
| 2024-04-17 06:02 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 3.5 km | 1.0 days before |
| 2024-04-24 04:32 | JPL Horizons: the navigation team's reconstruction, from Venus | JPL Horizons: the navigation team's reconstruction, from Venus | 7.1 km | 1.0 days before |
| 2024-04-26 07:02 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 1.3 km | 0.1 days before |
| 2024-05-09 00:02 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 11.4 km | 1.0 days before |
| 2024-05-17 03:37 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 4.3 km | 1.0 days before |
| 2024-05-28 01:52 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 22.1 km | 1.0 days before |
| 2024-06-07 23:17 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 21.8 km | 1.0 days before |
| 2024-06-18 21:27 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 4.3 km | 1.0 days before |
| 2024-09-04 20:02 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 5.3 km | 1.0 days before |
| 2024-09-15 18:12 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 25.2 km | 1.0 days before |
| 2024-09-26 15:37 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 21.3 km | 1.0 days before |
| 2024-10-07 14:02 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 3.1 km | 1.0 days before |
| 2024-12-24 12:27 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 2.9 km | 1.0 days before |
| 2025-01-04 10:37 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 19.5 km | 1.0 days before |
| 2025-01-15 08:02 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 16.8 km | 1.0 days before |
| 2025-01-26 06:17 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 1.6 km | 1.0 days before |
| 2025-04-14 04:52 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 1.8 km | 1.0 days before |
| 2025-04-25 02:57 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 11.4 km | 1.0 days before |
| 2025-05-06 00:27 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 9.2 km | 1.0 days before |
| 2025-05-16 22:52 | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost, from Venus | 380 m | 1.0 days before |

Beside a world, 460 more joins were moved by 118 km at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Venus | 2010-12-07 00:00:11.1 | 551 km from the surface | 550 km | +0.10% | Wikipedia, Akatsuki (spacecraft), its infobox |

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- Planet-C (spacecraft) (-5) {source: planet-c_merged}

## Event sources

Read on 2026-12-20. Times are UTC. This part is kept by hand. "Horizons" is JPL Horizons' notes on -5 (revised August 6, 2025); "Wikipedia" is
https://en.wikipedia.org/wiki/Akatsuki_(spacecraft) ; "Wikipedia (Japanese)" is https://ja.wikipedia.org/wiki/あかつき_(探査機) (Japanese Wikipedia), whose times are Japan's (UTC+9).

| Event | In the app | Page |
|---|---|---|
| Launch | 2010-05-21 00:52:30 | "Launched 2010-May-20 21:58:22 UTC from Tanegashima Space Center on an H-IIA F17", with the solar sail Ikaros: Horizons; the same in Wikipedia's text (its infobox has "21 May 2010, 21:58:22 UTC": see the scientific-inconsistencies list). The path starts at 00:53 TDB, 00:51:54 UTC; the event is 36 seconds later. |
| The first try | 2010-12-07 00:00:11 | "Orbit insertion failed at Venus on Dec 6, 2010 23:49 UTC": Horizons; the burn was to start at 23:49:00 UTC and fired "for less than three minutes", and the probe passed 550 km from Venus: Wikipedia. The event is at the second of the path's least distance; the path passes 550.5 km above a ball of 6,051.8 km. |
| Into orbit | 2015-12-06 23:51 | The burn of the attitude control thrusters began at 8:51 on December 7, 2015 in Japan, 23:51 UTC on December 6, and lasted about 20 minutes: Wikipedia (Japanese). "The first Japanese satellite to orbit Venus"; a first orbit of 13 days and 14 hours, 400 km above the surface at the nearest: Wikipedia. The path's first orbit takes 13.59 days and comes within 450 km. |
| Contact is lost | 2024-04-26 12:00 | "Contact was lost in April 2024 due to attitude control issues. JAXA declared mission end on September 18, 2025", and the reconstruction is "fit to tracking data up to 2024-Apr-26": Horizons. "JAXA lost contact with the probe in late April 2024": Wikipedia. Only the day of the last tracking is known, so the event is at noon. |

- The path's orbits take 10.4 to 11.2 days from December 20, 2015; Wikipedia and Horizons' notes put the trim that shortened them on March 26, 2016 (see the scientific-inconsistencies list).
