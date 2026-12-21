# Path of MESSENGER: sources and credits

`messenger.paths` is made by `tools/missions/build_inner_paths.py messenger`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/Johns Hopkins University Applied Physics Laboratory/Carnegie Institution of Washington; the MESSENGER navigation team at KinetX Aerospace, by way of NASA's
Navigation and Ancillary Information Facility (NAIF).

One file, the navigation team's final reconstruction of the whole mission. **Solid** to the last tracking, 19:24 UTC on April 30, 2015; **dashed** for the two minutes
after it, to the impact that the team estimated, 19:26:01 UTC.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -236 | 2004-08-03 07:14 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Earth |
| -236 | 2004-08-06 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2005-07-31 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Earth |
| -236 | 2005-08-05 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2006-10-22 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Venus |
| -236 | 2006-10-27 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2007-06-03 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Venus |
| -236 | 2007-06-08 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2008-01-12 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Mercury |
| -236 | 2008-01-17 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2008-10-04 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Mercury |
| -236 | 2008-10-09 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2009-09-27 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Mercury |
| -236 | 2009-10-02 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Sun |
| -236 | 2011-03-10 00:00 | Tracked | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking | Mercury |
| -236 | 2015-04-30 19:25 | Predicted | `msgr_040803_150430_150430_od431sc_2.bsp`: after the last tracking, to the impact | Mercury |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://naif.jpl.nasa.gov/pub/naif/pds/data/mess-e_v_h-spice-6-v1.0/messsp_1000/data/spk/msgr_040803_150430_150430_od431sc_2.bsp | `2f0b08f3d45ec21f11ccc2286d538d714367c04710bdf391d5c48909d5f22125` | The whole mission: "full-mission final reconstructed spacecraft trajectory", by the KinetX navigation team. |
| https://naif.jpl.nasa.gov/pub/naif/pds/data/mess-e_v_h-spice-6-v1.0/messsp_1000/data/spk/msgr_140501_150429_recon_gsfc_1.bsp | `2f22130c9d6be44c920df8c088f80f775fb8115ad7bfbcce546bf3d7ba9458ae` | The last year in orbit, reconstructed again by the laser altimeter's team at NASA Goddard: compared only. |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2004-08-10 04:06 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 645 m | 2.1 days before |
| 2005-07-26 22:39 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 2.9 km | 30.0 days before |
| 2005-08-09 16:04 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 1.7 km | 2.3 days before |
| 2005-09-03 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 8.9 km | 12.2 days before |
| 2006-10-16 19:26 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 2.7 km | 30.0 days before |
| 2006-10-31 22:15 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 2.8 km | 2.5 days before |
| 2006-11-25 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 10.0 km | 12.0 days before |
| 2007-05-29 09:28 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 4.3 km | 30.0 days before |
| 2007-06-13 15:30 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 5.4 km | 2.8 days before |
| 2007-07-05 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 8.2 km | 10.7 days before |
| 2007-09-30 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 4.4 km | 30.0 days before |
| 2008-01-13 19:18 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.0 km | 0.9 days before |
| 2008-01-15 18:52 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 893 m | 1.0 days before |
| 2008-02-15 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 7.7 km | 14.5 days before |
| 2008-09-06 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 5.3 km | 30.0 days before |
| 2008-10-05 06:12 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.3 km | 0.6 days before |
| 2008-10-07 11:08 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.5 km | 1.0 days before |
| 2008-11-06 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 3.8 km | 14.0 days before |
| 2009-08-28 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 912 m | 30.0 days before |
| 2009-09-28 05:25 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.8 km | 0.6 days before |
| 2009-10-01 14:07 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.3 km | 1.0 days before |
| 2009-10-30 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 13.7 km | 14.0 days before |
| 2010-06-25 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 4.6 km | 30.0 days before |
| 2011-01-01 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Sun | 11.6 km | 30.0 days before |
| 2011-03-15 11:20 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.8 km | 1.0 days before |
| 2011-03-18 18:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 514 m | 1.0 days before |
| 2011-03-23 19:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 28 m | 1.0 days before |
| 2011-03-30 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 19 m | 1.0 days before |
| 2011-04-06 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 109 m | 1.0 days before |
| 2011-04-13 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 11 m | 1.0 days before |
| 2011-04-20 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 62 m | 1.0 days before |
| 2011-05-05 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 96 m | 1.0 days before |
| 2011-05-12 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 44 m | 1.0 days before |
| 2011-05-19 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 689 m | 1.0 days before |
| 2011-05-26 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 62 m | 1.0 days before |
| 2011-06-02 05:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 615 m | 1.0 days before |
| 2011-06-08 18:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 124 m | 1.0 days before |
| 2011-06-15 19:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.3 km | 1.0 days before |
| 2011-06-23 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.7 km | 1.0 days before |
| 2011-06-30 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.2 km | 1.0 days before |
| 2011-07-06 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 82 m | 1.0 days before |
| 2011-07-13 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 55 m | 1.0 days before |
| 2011-07-21 05:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 226 m | 1.0 days before |
| 2011-07-28 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 13 m | 1.0 days before |
| 2011-08-04 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 24 m | 1.0 days before |
| 2011-08-18 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 63 m | 1.0 days before |
| 2011-08-25 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 81 m | 1.0 days before |
| 2011-09-01 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 606 m | 1.0 days before |
| 2011-09-08 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.8 km | 1.0 days before |
| 2011-09-14 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 162 m | 1.0 days before |
| 2011-09-21 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 94 m | 1.0 days before |
| 2011-09-29 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 154 m | 1.0 days before |
| 2011-10-06 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 957 m | 1.0 days before |
| 2011-10-12 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 258 m | 1.0 days before |
| 2011-10-19 18:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 282 m | 1.0 days before |
| 2011-10-27 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 118 m | 1.0 days before |
| 2011-11-03 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 60 m | 1.0 days before |
| 2011-11-10 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 201 m | 1.0 days before |
| 2011-11-17 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 14 m | 1.0 days before |
| 2011-11-24 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.5 km | 1.0 days before |
| 2011-12-01 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 649 m | 1.0 days before |
| 2011-12-08 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 197 m | 1.0 days before |
| 2011-12-15 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 382 m | 1.0 days before |
| 2011-12-21 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 197 m | 1.0 days before |
| 2011-12-28 18:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 27 m | 1.0 days before |
| 2012-01-05 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 347 m | 1.0 days before |
| 2012-01-11 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 143 m | 1.0 days before |
| 2012-01-18 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 103 m | 1.0 days before |
| 2012-01-26 05:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 438 m | 1.0 days before |
| 2012-02-02 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 95 m | 1.0 days before |
| 2012-02-08 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 59 m | 1.0 days before |
| 2012-02-15 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.5 km | 1.0 days before |
| 2012-02-23 05:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 877 m | 1.0 days before |
| 2012-03-01 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 160 m | 1.0 days before |
| 2012-03-07 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 53 m | 1.0 days before |
| 2012-03-15 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 214 m | 1.0 days before |
| 2012-03-21 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 286 m | 1.0 days before |
| 2012-03-29 04:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 48 m | 1.0 days before |
| 2012-04-04 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 332 m | 1.0 days before |
| 2012-04-12 05:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 96 m | 1.0 days before |
| 2012-04-18 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 53 m | 1.0 days before |
| 2012-05-03 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 130 m | 1.0 days before |
| 2012-05-10 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 58 m | 1.0 days before |
| 2012-05-17 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 20 m | 1.0 days before |
| 2012-05-24 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 137 m | 1.0 days before |
| 2012-05-31 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.3 km | 1.0 days before |
| 2012-06-07 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 106 m | 1.0 days before |
| 2012-06-14 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 441 m | 1.0 days before |
| 2012-06-21 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 249 m | 1.0 days before |
| 2012-06-28 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 317 m | 1.0 days before |
| 2012-07-05 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 72 m | 1.0 days before |
| 2012-07-12 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 24 m | 1.0 days before |
| 2012-07-19 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 44 m | 1.0 days before |
| 2012-07-26 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 51 m | 1.0 days before |
| 2012-08-02 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 19 m | 1.0 days before |
| 2012-08-09 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 136 m | 1.0 days before |
| 2012-08-16 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.6 km | 1.0 days before |
| 2012-08-23 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 325 m | 1.0 days before |
| 2012-08-30 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 285 m | 1.0 days before |
| 2012-09-06 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 4.3 km | 1.0 days before |
| 2012-09-13 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 378 m | 1.0 days before |
| 2012-09-20 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 118 m | 1.0 days before |
| 2012-09-27 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 194 m | 1.0 days before |
| 2012-10-04 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 136 m | 1.0 days before |
| 2012-10-18 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 87 m | 1.0 days before |
| 2012-10-25 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 25 m | 1.0 days before |
| 2012-11-01 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 27 m | 1.0 days before |
| 2012-11-08 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 345 m | 1.0 days before |
| 2012-11-15 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 3.3 km | 1.0 days before |
| 2012-11-22 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 177 m | 1.0 days before |
| 2012-11-29 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 104 m | 1.0 days before |
| 2012-12-06 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 145 m | 1.0 days before |
| 2012-12-13 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 273 m | 1.0 days before |
| 2012-12-27 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 884 m | 1.0 days before |
| 2013-01-02 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 118 m | 1.0 days before |
| 2013-01-09 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 33 m | 1.0 days before |
| 2013-01-16 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 59 m | 1.0 days before |
| 2013-01-23 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 16 m | 1.0 days before |
| 2013-01-30 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 625 m | 1.0 days before |
| 2013-02-06 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.3 km | 1.0 days before |
| 2013-02-13 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 232 m | 1.0 days before |
| 2013-02-20 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 24 m | 1.0 days before |
| 2013-02-27 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 158 m | 1.0 days before |
| 2013-03-06 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 82 m | 1.0 days before |
| 2013-03-13 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 22 m | 1.0 days before |
| 2013-03-20 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 69 m | 1.0 days before |
| 2013-03-27 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 207 m | 1.0 days before |
| 2013-04-03 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 150 m | 1.0 days before |
| 2013-04-10 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 37 m | 1.0 days before |
| 2013-04-17 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 106 m | 1.0 days before |
| 2013-04-24 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 87 m | 1.0 days before |
| 2013-05-01 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 60 m | 1.0 days before |
| 2013-05-08 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 189 m | 1.0 days before |
| 2013-05-15 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 604 m | 1.0 days before |
| 2013-05-22 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 367 m | 1.0 days before |
| 2013-05-29 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 19 m | 1.0 days before |
| 2013-06-05 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 800 m | 1.0 days before |
| 2013-06-12 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 178 m | 1.0 days before |
| 2013-06-19 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 47 m | 1.0 days before |
| 2013-06-26 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 14 m | 1.0 days before |
| 2013-07-03 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 28 m | 1.0 days before |
| 2013-07-10 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 147 m | 1.0 days before |
| 2013-07-17 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 144 m | 1.0 days before |
| 2013-07-24 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.8 km | 1.0 days before |
| 2013-07-31 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.7 km | 1.0 days before |
| 2013-08-07 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.4 km | 1.0 days before |
| 2013-08-14 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 37 m | 1.0 days before |
| 2013-08-21 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.6 km | 1.0 days before |
| 2013-08-28 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 140 m | 1.0 days before |
| 2013-09-04 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 512 m | 1.0 days before |
| 2013-09-11 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 259 m | 1.0 days before |
| 2013-09-18 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 72 m | 1.0 days before |
| 2013-09-25 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 96 m | 1.0 days before |
| 2013-10-02 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 51 m | 1.0 days before |
| 2013-10-09 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 115 m | 1.0 days before |
| 2013-10-16 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 39 m | 1.0 days before |
| 2013-10-23 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 344 m | 1.0 days before |
| 2013-10-30 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 131 m | 1.0 days before |
| 2013-11-06 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 82 m | 1.0 days before |
| 2013-11-13 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 137 m | 1.0 days before |
| 2013-11-20 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 487 m | 1.0 days before |
| 2013-11-27 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 252 m | 1.0 days before |
| 2013-12-04 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 416 m | 1.0 days before |
| 2013-12-11 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 847 m | 1.0 days before |
| 2013-12-18 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 106 m | 1.0 days before |
| 2013-12-25 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.9 km | 1.0 days before |
| 2014-01-01 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 98 m | 1.0 days before |
| 2014-01-08 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 365 m | 1.0 days before |
| 2014-01-15 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 350 m | 1.0 days before |
| 2014-01-22 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 119 m | 1.0 days before |
| 2014-01-29 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 433 m | 1.0 days before |
| 2014-02-05 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 225 m | 1.0 days before |
| 2014-02-12 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 592 m | 1.0 days before |
| 2014-02-19 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 78 m | 1.0 days before |
| 2014-02-26 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 380 m | 1.0 days before |
| 2014-03-05 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 47 m | 1.0 days before |
| 2014-03-12 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 154 m | 1.0 days before |
| 2014-03-19 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 118 m | 1.0 days before |
| 2014-03-26 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 53 m | 1.0 days before |
| 2014-04-02 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 116 m | 1.0 days before |
| 2014-04-09 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 215 m | 1.0 days before |
| 2014-04-16 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 161 m | 1.0 days before |
| 2014-04-23 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 274 m | 1.0 days before |
| 2014-04-30 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 605 m | 1.0 days before |
| 2014-05-07 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 327 m | 1.0 days before |
| 2014-05-14 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 397 m | 1.0 days before |
| 2014-05-21 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 244 m | 1.0 days before |
| 2014-05-28 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 471 m | 1.0 days before |
| 2014-06-04 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 6.1 km | 1.0 days before |
| 2014-06-11 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 712 m | 1.0 days before |
| 2014-06-18 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 488 m | 1.0 days before |
| 2014-06-25 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.9 km | 1.0 days before |
| 2014-07-03 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.2 km | 1.0 days before |
| 2014-07-10 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 541 m | 1.0 days before |
| 2014-07-17 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 317 m | 1.0 days before |
| 2014-07-24 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 760 m | 1.0 days before |
| 2014-07-31 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 169 m | 1.0 days before |
| 2014-08-06 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 326 m | 1.0 days before |
| 2014-08-13 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 3.6 km | 1.0 days before |
| 2014-08-20 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 410 m | 1.0 days before |
| 2014-08-27 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 506 m | 1.0 days before |
| 2014-09-03 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 993 m | 1.0 days before |
| 2014-09-10 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 737 m | 1.0 days before |
| 2014-09-18 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 162 m | 1.0 days before |
| 2014-09-25 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 240 m | 1.0 days before |
| 2014-10-01 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 166 m | 1.0 days before |
| 2014-10-08 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 251 m | 1.0 days before |
| 2014-10-16 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 405 m | 1.0 days before |
| 2014-10-23 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 454 m | 1.0 days before |
| 2014-10-29 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 595 m | 1.0 days before |
| 2014-11-06 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 68 m | 1.0 days before |
| 2014-11-12 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 58 m | 1.0 days before |
| 2014-11-20 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 106 m | 1.0 days before |
| 2014-11-26 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 35 m | 1.0 days before |
| 2014-12-03 19:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 445 m | 1.0 days before |
| 2014-12-11 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 3.7 km | 1.0 days before |
| 2014-12-17 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 820 m | 1.0 days before |
| 2014-12-25 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 147 m | 1.0 days before |
| 2014-12-31 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 70 m | 1.0 days before |
| 2015-01-08 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 140 m | 1.0 days before |
| 2015-01-14 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 786 m | 1.0 days before |
| 2015-01-22 02:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.9 km | 1.0 days before |
| 2015-01-29 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 323 m | 1.0 days before |
| 2015-02-04 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 198 m | 1.0 days before |
| 2015-02-12 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.5 km | 1.0 days before |
| 2015-02-19 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.0 km | 1.0 days before |
| 2015-02-25 22:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 5.1 km | 1.0 days before |
| 2015-03-04 20:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.0 km | 1.0 days before |
| 2015-03-12 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 2.0 km | 1.0 days before |
| 2015-03-18 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 667 m | 1.0 days before |
| 2015-03-25 21:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 946 m | 1.0 days before |
| 2015-04-02 03:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 782 m | 1.0 days before |
| 2015-04-09 01:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.9 km | 1.0 days before |
| 2015-04-16 00:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.6 km | 1.0 days before |
| 2015-04-22 23:00 | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | `msgr_040803_150430_150430_od431sc_2.bsp`: fitted to tracking, from Mercury | 1.7 km | 1.0 days before |

Beside a world, 222 more joins were moved by 6.1 km at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Earth | 2005-08-02 19:13:08.3 | 2,336 km from the surface | 2,347 km | -0.47% | NASA's catalog of spacecraft (NSSDC), 2004-030A |
| Venus | 2006-10-24 08:33:59.9 | 2,987 km from the surface | 2,990 km | -0.09% | NASA's catalog of spacecraft (NSSDC), 2004-030A |
| Venus | 2007-06-05 23:08:18.7 | 338 km from the surface | 337 km | +0.39% | NASA's catalog of spacecraft (NSSDC), 2004-030A, "approximately" |
| Venus | 2007-06-05 23:08:18.7 | 338 km from the surface | 338 km | +0.09% | Wikipedia, MESSENGER |
| Mercury | 2008-01-14 19:04:39.4 | 201 km from the surface | 200.6 km | +0.40% | Horizons' notes on -236 |
| Mercury | 2008-10-06 08:40:22.2 | 199 km from the surface | 200 km | -0.38% | NASA's catalog of spacecraft (NSSDC), 2004-030A, "roughly" |
| Mercury | 2009-09-29 21:54:55.7 | 227 km from the surface | 228 km | -0.22% | NASA's catalog of spacecraft (NSSDC), 2004-030A |

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:


## Event sources

To be added with the mission events.

## Event sources

Read on 2026-12-20. Times are UTC. This part is kept by hand. "NSSDC" is NASA's catalog of spacecraft, https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=2004-030A ;
"Horizons" is JPL Horizons' notes on -236; "NASA" is https://science.nasa.gov/mission/messenger/ ; "Wikipedia" is https://en.wikipedia.org/wiki/MESSENGER , which quotes NASA for the impact.
A flyby is at the second of the path's least distance; its height is the path's, above the app's surface of the planet.

| Event | In the app | Page |
|---|---|---|
| Launch | 2004-08-03 07:14 | 06:15:56 UT from Cape Canaveral: NSSDC. The path starts at 07:14 TDB. |
| Earth | 2005-08-02 19:13:08 | 2,347 km: NSSDC. The path: 2,336 km above a ball of 6,378.1 km, 2,347 km above the app's Earth. |
| Venus | 2006-10-24 08:34:00 | 2,990 km: NSSDC. The path: 2,987 km. |
| Venus again | 2007-06-05 23:08:19 | 23:08 UT, "approximately 337 km": NSSDC; 338 km: Wikipedia. The path: 338 km. |
| Mercury | 2008-01-14 19:04:39 | 19:04:39 UT: NSSDC; 200.6 km: Horizons. The path: 201 km. |
| Mercury again | 2008-10-06 08:40:22 | 08:40:22 UT, "roughly 200 km": NSSDC. The path: 199 km. |
| Mercury, the third time | 2009-09-29 21:54:56 | 21:54:58 UT, 228 km: NSSDC. The path: 227.5 km above a ball of 2,439.7 km, 226 km above the app's Mercury: "about 230 km". |
| Into orbit | 2011-03-18 00:45 | Orbit insertion on 18 March 2011 at 00:45 UT: NSSDC. NASA's page has "Mar. 11, 2011" (see the scientific-inconsistencies list). |
| The end | 2015-04-30 19:26:01 | Impact on 30 April 2015 at 19:26 UT: NSSDC. 54.4° N, 149.9° W, at about 14,080 km/h, near the crater Janáček in Suisei Planitia: Wikipedia, quoting NASA. The path ends at 54.44° N, 149.98° W, 0.9 km under a ball of 2,439.7 km. |

- "The first craft to orbit Mercury" and "the first there since Mariner 10": widely published; not checked against one of these pages.
- The laser altimeter team's own path of the last year (`msgr_140501_150429_recon_gsfc_1.bsp`) is within 2.95 km of the final file; it is only compared.
