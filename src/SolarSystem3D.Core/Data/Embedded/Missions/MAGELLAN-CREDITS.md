# Path of Magellan: sources and credits

`magellan.paths` is made by `tools/missions/build_inner_paths.py magellan`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL; the Magellan navigation team, by way of NASA's Navigation and Ancillary Information Facility (NAIF), which made the team's files of 1990 to
1994 into SPICE files in 1996; and JPL, which worked out the first cycle again from the gravity data in 2006.

No tracked path of the cruise was found: it is **worked out** (dashed), an ellipse round the Sun alone from Earth, where the booster fired, to Venus at the
insertion. Around Venus the path is tracked (solid), where the tapes could be read: the first cycle of mapping (JPL's work of 2006, which fills the holes in
the tapes of late 1990), the aerobraking, and the last weeks. In the holes Magellan is in orbit, and its orbit is not drawn.

The navigation team's files are a string of orbits, each worked out from the tracking and then carried on as a forecast until the next. Where one ends more than
50 km from the next, its forecast had drifted: it is kept only until its drift, taken to grow evenly from nothing at its start, reaches 50 km,
and the rest is a hole. That the drift grows evenly is an assumption: the files cannot show how a forecast drifted, and where it grew more slowly at first, more
of each forecast could have been kept. So the aerobraking has holes of 10 minutes, 13 hours and 5 days, and the last two days holes of 1 to 5 hours. The last forecast,
from 1994-10-12 10:46 to the loss of contact, is drawn **predicted** (dashed), as a path cannot end in a hole: the next orbit in the file begins ten hours
after the loss of contact, 8,680 km from it, so where Magellan was in its orbit at the end is uncertain by thousands of km.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -18 | 1989-05-05 01:06 | Calculated | worked out: an ellipse round the Sun from Earth to Venus | Earth |
| -18 | 1989-05-08 01:06 | Calculated | worked out: an ellipse round the Sun from Earth to Venus | Sun |
| -18 | 1990-08-07 17:00 | Calculated | worked out: an ellipse round the Sun from Earth to Venus | Venus |
| -18 | 1990-08-16 21:59 | Tracked | `PRECYCL1.BSP`: the navigation team's orbit | Venus |
| -18 | 1990-09-15 06:00 | Tracked | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data | Venus |
| -18 | 1991-05-01 20:17 | Tracked | `CYCLE1.BSP`: the navigation team's orbit | Venus |
| -18 | 1993-05-25 23:00 | Tracked | `AEROBRAK.BSP`: the navigation team's orbit | Venus |
| -18 | 1994-08-30 12:00 | Tracked | `CYCLE6.BSP`: the navigation team's orbit | Venus |
| -18 | 1994-10-12 10:46 | Predicted | `CYCLE6.BSP`: the navigation team's orbit, where its forecast had drifted | Venus |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://naif.jpl.nasa.gov/pub/naif/MGN/kernels/spk/nav/PRECYCL1.BSP | `297f2aa7188268528bfdc80aaa3da3086234c5de77a9bc77561f1ed555f99670` | The only tracked path before the first cycle of mapping: 1990-08-16 to 17. |
| https://naif.jpl.nasa.gov/pub/naif/MGN/kernels/spk/nav/CYCLE1.BSP | `a1840ac7addf002e0bcb659d6e2f5972247be269361e5534810fd90e4c117e6b` | The first cycle of mapping, 1990-09-15 to 1991-05-16, with holes where the tapes could not be read: used from 1991-05-01. |
| https://naif.jpl.nasa.gov/pub/naif/MGN/kernels/spk/nav/AEROBRAK.BSP | `b9e555bba7e136ba15d1b4ef5bc9f4a5c07b4bfcf67a839580ca6fd0ca557982` | The aerobraking, 1993-05-25 to 1993-08-16. |
| https://naif.jpl.nasa.gov/pub/naif/MGN/kernels/spk/nav/CYCLE6.BSP | `b232fb313f9161876929640aa0d4e3f0827a6c328737032cf9161341c354ef14` | The sixth cycle, 1994-04-15 to the end: its last weeks. |
| https://naif.jpl.nasa.gov/pub/naif/MGN/kernels/spk/jplgrav_2006/mgn_cycle1_grav.bsp | `9fbb3444d6b65ab1065575f7a81e2e99e9876784898ec22bdfb2ce6fea95cc4e` | The first cycle worked out again from the gravity data by JPL in 2006, 1990-09-15 to 1991-05-01: used in place of the navigation team's. |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1990-09-18 12:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 221 m | 1.0 days before |
| 1990-09-21 18:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 39 m | 1.0 days before |
| 1990-09-25 00:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 22 m | 1.0 days before |
| 1990-09-28 06:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 11 m | 1.0 days before |
| 1990-10-01 12:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 26 m | 1.0 days before |
| 1990-10-04 02:24 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 388 m | 1.0 days before |
| 1990-10-08 01:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 403 m | 1.0 days before |
| 1990-10-11 07:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 141 m | 1.0 days before |
| 1990-10-14 13:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 134 m | 1.0 days before |
| 1990-10-17 19:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 200 m | 1.0 days before |
| 1990-10-21 01:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 516 m | 1.0 days before |
| 1990-10-24 07:50 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 46 m | 1.0 days before |
| 1990-10-27 14:20 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 219 m | 1.0 days before |
| 1990-10-30 20:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 883 m | 1.0 days before |
| 1990-11-02 00:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 590 m | 1.0 days before |
| 1990-11-05 06:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 288 m | 1.0 days before |
| 1990-11-08 13:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 214 m | 1.0 days before |
| 1990-11-11 19:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 186 m | 1.0 days before |
| 1990-11-15 01:10 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 198 m | 1.0 days before |
| 1990-11-18 07:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 96 m | 1.0 days before |
| 1990-11-21 13:40 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 17 m | 1.0 days before |
| 1990-11-28 02:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 28 m | 1.0 days before |
| 1990-12-01 08:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 325 m | 1.0 days before |
| 1990-12-04 14:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 93 m | 1.0 days before |
| 1990-12-07 21:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 267 m | 1.0 days before |
| 1990-12-11 03:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 42 m | 1.0 days before |
| 1990-12-17 15:40 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 168 m | 1.0 days before |
| 1990-12-20 22:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 133 m | 1.0 days before |
| 1990-12-24 04:20 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 163 m | 1.0 days before |
| 1990-12-27 10:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 121 m | 1.0 days before |
| 1990-12-30 17:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 104 m | 1.0 days before |
| 1991-01-01 02:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 158 m | 0.7 days before |
| 1991-01-04 08:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 261 m | 1.0 days before |
| 1991-01-07 14:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 108 m | 1.0 days before |
| 1991-01-10 20:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 32 m | 1.0 days before |
| 1991-01-14 02:10 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 190 m | 1.0 days before |
| 1991-01-17 08:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 257 m | 1.0 days before |
| 1991-01-20 14:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 89 m | 1.0 days before |
| 1991-01-23 20:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 223 m | 1.0 days before |
| 1991-01-27 03:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 454 m | 1.0 days before |
| 1991-01-30 09:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 332 m | 1.0 days before |
| 1991-02-02 15:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 170 m | 1.0 days before |
| 1991-02-05 21:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 196 m | 1.0 days before |
| 1991-02-09 03:40 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 491 m | 1.0 days before |
| 1991-02-12 10:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 283 m | 1.0 days before |
| 1991-02-15 16:10 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 179 m | 1.0 days before |
| 1991-02-18 22:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 740 m | 1.0 days before |
| 1991-02-22 04:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 126 m | 1.0 days before |
| 1991-02-25 11:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 398 m | 1.0 days before |
| 1991-02-28 17:20 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 180 m | 1.0 days before |
| 1991-03-03 23:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 287 m | 1.0 days before |
| 1991-03-07 05:50 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 145 m | 1.0 days before |
| 1991-03-10 12:10 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 160 m | 1.0 days before |
| 1991-03-13 18:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 95 m | 1.0 days before |
| 1991-03-17 00:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 435 m | 1.0 days before |
| 1991-03-20 06:50 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 126 m | 1.0 days before |
| 1991-03-23 13:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 171 m | 1.0 days before |
| 1991-03-26 19:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 272 m | 1.0 days before |
| 1991-04-02 07:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 17 m | 1.0 days before |
| 1991-04-05 13:50 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 41 m | 1.0 days before |
| 1991-04-08 20:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 189 m | 1.0 days before |
| 1991-04-12 02:10 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 33 m | 1.0 days before |
| 1991-04-14 09:45 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 17 m | 1.0 days before |
| 1991-04-17 10:36 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 92 m | 1.0 days before |
| 1991-04-21 21:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 151 m | 1.0 days before |
| 1991-04-25 03:00 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 100 m | 1.0 days before |
| 1991-04-28 09:30 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | 104 m | 1.0 days before |
| 1991-05-01 20:17 | `mgn_cycle1_grav.bsp`: JPL's orbit of 2006, from the gravity data, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 1.2 km | 1.0 days before |
| 1991-05-02 02:31 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 605 m | 0.1 days before |
| 1991-05-03 04:36 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 210 m | 0.1 days before |
| 1991-05-04 03:25 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 842 m | 0.1 days before |
| 1991-05-05 02:14 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 1.1 km | 0.1 days before |
| 1991-05-06 01:03 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 725 m | 0.1 days before |
| 1991-05-06 23:52 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 380 m | 0.1 days before |
| 1991-05-08 01:56 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 508 m | 0.1 days before |
| 1991-05-09 03:51 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 1.2 km | 0.1 days before |
| 1991-05-10 02:40 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 567 m | 0.1 days before |
| 1991-05-10 22:13 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 1.2 km | 0.1 days before |
| 1991-05-12 00:18 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 147 m | 0.1 days before |
| 1991-05-12 23:07 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 523 m | 0.1 days before |
| 1991-05-14 00:32 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 162 m | 0.1 days before |
| 1991-05-15 00:00 | `CYCLE1.BSP`: the navigation team's orbit, from Venus | `CYCLE1.BSP`: the navigation team's orbit, from Venus | 680 m | 0.1 days before |
| 1993-05-26 13:02 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.8 km | 0.3 days before |
| 1993-05-27 01:48 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 3.2 km | 0.3 days before |
| 1993-05-27 21:13 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 308 m | 0.4 days before |
| 1993-05-29 17:55 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.9 km | 0.9 days before |
| 1993-05-29 18:09 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 938 m | 0.0 days before |
| 1993-05-30 09:52 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 960 m | 0.3 days before |
| 1993-05-31 04:51 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 838 m | 0.4 days before |
| 1993-05-31 20:36 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.0 km | 0.3 days before |
| 1993-06-01 04:00 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.3 km | 0.2 days before |
| 1993-06-01 09:08 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 3.8 km | 0.1 days before |
| 1993-06-02 11:30 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 563 m | 0.5 days before |
| 1993-06-02 13:10 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.7 km | 0.0 days before |
| 1993-06-02 22:26 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 828 m | 0.2 days before |
| 1993-06-03 23:06 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.7 km | 0.5 days before |
| 1993-06-04 05:14 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.4 km | 0.1 days before |
| 1993-06-04 23:35 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.5 km | 0.4 days before |
| 1993-06-05 11:40 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 6.3 km | 0.1 days before |
| 1993-06-05 23:48 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.5 km | 0.3 days before |
| 1993-06-06 20:52 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.9 km | 0.4 days before |
| 1993-06-07 20:46 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.1 km | 0.5 days before |
| 1993-06-07 23:45 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.2 km | 0.1 days before |
| 1993-06-08 17:32 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 3.3 km | 0.4 days before |
| 1993-06-08 23:26 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 3.8 km | 0.1 days before |
| 1993-06-09 11:12 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.3 km | 0.2 days before |
| 1993-06-10 22:14 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.4 km | 0.7 days before |
| 1993-06-11 01:07 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.1 km | 0.1 days before |
| 1993-06-12 03:02 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 570 m | 0.5 days before |
| 1993-06-13 04:42 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.4 km | 0.5 days before |
| 1993-06-13 10:23 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 592 m | 0.1 days before |
| 1993-06-14 00:29 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 968 m | 0.3 days before |
| 1993-06-14 11:44 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.6 km | 0.2 days before |
| 1993-06-15 04:30 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.5 km | 0.3 days before |
| 1993-06-16 13:45 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.9 km | 0.1 days before |
| 1993-06-17 03:19 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 225 m | 0.3 days before |
| 1993-06-17 08:49 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.4 km | 0.1 days before |
| 1993-06-18 09:12 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 989 m | 0.5 days before |
| 1993-06-19 04:00 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 493 m | 0.4 days before |
| 1993-06-20 03:59 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.5 km | 0.5 days before |
| 1993-06-20 14:38 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.4 km | 0.2 days before |
| 1993-06-21 03:42 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 880 m | 0.3 days before |
| 1993-06-22 03:12 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 598 m | 0.5 days before |
| 1993-06-22 13:33 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 613 m | 0.2 days before |
| 1993-06-23 15:20 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 148 m | 0.5 days before |
| 1993-06-24 06:33 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 55 m | 0.3 days before |
| 1993-06-24 14:09 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.5 km | 0.2 days before |
| 1993-06-25 00:16 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 274 m | 0.2 days before |
| 1993-06-26 03:48 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 904 m | 0.6 days before |
| 1993-06-26 13:48 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.9 km | 0.2 days before |
| 1993-06-27 04:33 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 721 m | 0.3 days before |
| 1993-06-27 14:23 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.8 km | 0.2 days before |
| 1993-06-28 05:02 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 438 m | 0.3 days before |
| 1993-06-28 14:44 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 363 m | 0.2 days before |
| 1993-06-29 05:14 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 4.5 km | 0.3 days before |
| 1993-06-29 14:50 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 5.9 km | 0.2 days before |
| 1993-06-30 14:38 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.3 km | 0.5 days before |
| 1993-07-01 00:07 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 764 m | 0.2 days before |
| 1993-07-01 09:28 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.2 km | 0.0 days before |
| 1993-07-02 06:30 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 568 m | 0.4 days before |
| 1993-07-02 21:00 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 691 m | 0.3 days before |
| 1993-07-03 07:52 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 24.5 km | 0.2 days before |
| 1993-07-04 11:00 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.1 km | 0.6 days before |
| 1993-07-05 10:02 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 560 m | 0.0 days before |
| 1993-07-05 23:34 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 801 m | 0.3 days before |
| 1993-07-06 12:58 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.2 km | 0.3 days before |
| 1993-07-06 21:52 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 335 m | 0.2 days before |
| 1993-07-07 13:21 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 541 m | 0.3 days before |
| 1993-07-07 22:08 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 383 m | 0.2 days before |
| 1993-07-08 11:16 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 334 m | 0.3 days before |
| 1993-07-09 13:18 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.8 km | 0.1 days before |
| 1993-07-10 10:44 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 144 m | 0.0 days before |
| 1993-07-11 10:02 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.8 km | 0.0 days before |
| 1993-07-12 15:19 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.4 km | 0.1 days before |
| 1993-07-12 17:23 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 301 m | 0.0 days before |
| 1993-07-13 09:54 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 374 m | 0.3 days before |
| 1993-07-14 00:13 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 113 m | 0.3 days before |
| 1993-07-14 18:29 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 116 m | 0.4 days before |
| 1993-07-15 12:40 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 985 m | 0.4 days before |
| 1993-07-16 16:17 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 16.9 km | 0.1 days before |
| 1993-07-17 00:08 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 134 m | 0.2 days before |
| 1993-07-17 11:50 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.3 km | 0.2 days before |
| 1993-07-18 10:57 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 480 m | 0.0 days before |
| 1993-07-19 02:11 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 204 m | 0.3 days before |
| 1993-07-19 18:29 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 231 m | 0.3 days before |
| 1993-07-20 17:37 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 34 m | 0.5 days before |
| 1993-07-20 23:11 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 90 m | 0.1 days before |
| 1993-07-21 17:34 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 83 m | 0.4 days before |
| 1993-07-22 00:52 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 40 m | 0.2 days before |
| 1993-07-23 16:30 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 93 m | 0.3 days before |
| 1993-07-24 03:08 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 67 m | 0.2 days before |
| 1993-07-25 02:03 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 45.1 km | 0.2 days before |
| 1993-07-26 05:55 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 36.0 km | 0.3 days before |
| 1993-07-27 00:52 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 2.3 km | 0.1 days before |
| 1993-07-27 14:38 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 30 m | 0.3 days before |
| 1993-07-27 19:42 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 265 m | 0.1 days before |
| 1993-07-28 05:54 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 82 m | 0.2 days before |
| 1993-07-28 19:25 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 206 m | 0.0 days before |
| 1993-08-03 19:34 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 7.1 km | 0.2 days before |
| 1993-08-04 06:33 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 46 m | 0.2 days before |
| 1993-08-04 20:40 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 57 m | 0.3 days before |
| 1993-08-05 01:22 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 13 m | 0.0 days before |
| 1993-08-07 08:26 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 20 m | 0.5 days before |
| 1993-08-08 08:03 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 1.0 km | 0.5 days before |
| 1993-08-09 04:32 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 228 m | 0.1 days before |
| 1993-08-10 08:53 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 966 m | 0.6 days before |
| 1993-08-11 05:21 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 63 m | 0.4 days before |
| 1993-08-12 08:08 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 293 m | 0.6 days before |
| 1993-08-13 23:30 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 18 m | 0.8 days before |
| 1993-08-14 16:50 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 28 m | 0.4 days before |
| 1993-08-15 11:44 | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | `AEROBRAK.BSP`: the navigation team's orbit, from Venus | 46 m | 0.4 days before |
| 1994-08-31 02:00 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 277 m | 0.3 days before |
| 1994-08-31 11:10 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 597 m | 0.2 days before |
| 1994-09-01 05:42 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 758 m | 0.4 days before |
| 1994-09-02 06:25 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 486 m | 0.5 days before |
| 1994-09-03 07:08 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 677 m | 0.5 days before |
| 1994-09-04 07:51 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 547 m | 0.5 days before |
| 1994-09-05 08:33 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 127 m | 0.5 days before |
| 1994-09-06 04:38 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 464 m | 0.4 days before |
| 1994-09-06 09:16 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 113 m | 0.1 days before |
| 1994-09-07 00:43 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 643 m | 0.3 days before |
| 1994-09-07 17:42 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 556 m | 0.4 days before |
| 1994-09-08 16:52 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 725 m | 0.5 days before |
| 1994-09-09 16:01 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 373 m | 0.5 days before |
| 1994-09-10 16:44 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 108 m | 0.5 days before |
| 1994-09-11 17:26 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 931 m | 0.5 days before |
| 1994-09-12 18:09 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 1.2 km | 0.5 days before |
| 1994-09-13 17:18 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 946 m | 0.5 days before |
| 1994-09-14 18:00 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 3.2 km | 0.5 days before |
| 1994-09-15 12:31 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 1.4 km | 0.4 days before |
| 1994-09-16 11:40 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 653 m | 0.5 days before |
| 1994-09-17 12:22 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 15 m | 0.5 days before |
| 1994-09-18 13:04 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 1.2 km | 0.5 days before |
| 1994-09-19 12:13 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 799 m | 0.5 days before |
| 1994-09-20 12:55 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 494 m | 0.0 days before |
| 1994-09-21 12:04 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 40 m | 0.5 days before |
| 1994-09-22 11:13 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 17 m | 0.5 days before |
| 1994-09-23 05:44 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 107 m | 0.4 days before |
| 1994-09-24 06:26 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 110 m | 0.5 days before |
| 1994-09-25 07:08 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 115 m | 0.0 days before |
| 1994-09-26 07:49 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 304 m | 0.5 days before |
| 1994-09-27 08:31 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 814 m | 0.5 days before |
| 1994-09-27 13:08 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 493 m | 0.1 days before |
| 1994-09-27 17:46 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 1.2 km | 0.1 days before |
| 1994-09-28 20:00 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 272 m | 0.5 days before |
| 1994-09-29 05:15 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 437 m | 0.2 days before |
| 1994-09-30 05:53 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 333 m | 0.5 days before |
| 1994-10-01 06:31 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 105 m | 0.5 days before |
| 1994-10-02 07:10 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 60 m | 0.5 days before |
| 1994-10-03 07:48 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 514 m | 0.5 days before |
| 1994-10-04 08:27 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 297 m | 0.5 days before |
| 1994-10-05 07:33 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 1.2 km | 0.5 days before |
| 1994-10-06 08:11 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 144 m | 0.5 days before |
| 1994-10-07 08:49 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 475 m | 0.5 days before |
| 1994-10-08 09:27 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 111 m | 0.5 days before |
| 1994-10-09 10:06 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 130 m | 0.5 days before |
| 1994-10-10 10:44 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 444 m | 0.5 days before |
| 1994-10-11 05:13 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 82 m | 0.4 days before |
| 1994-10-11 17:30 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 1.5 km | 0.3 days before |
| 1994-10-12 05:47 | `CYCLE6.BSP`: the navigation team's orbit, from Venus | `CYCLE6.BSP`: the navigation team's orbit, from Venus | 3.1 km | 0.2 days before |

Beside a world, 243 more joins were moved by 45.1 km at most; those of 10 m or less are not in the table.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:


## Event sources

Read on 2026-12-20. Times are UTC. This part is kept by hand. "Wikipedia" is https://en.wikipedia.org/wiki/Magellan_(spacecraft) , which quotes NASA's and JPL's status
reports of 1994 and the mission's pages in NASA's archive of planetary data.

| Event | In the app | Page |
|---|---|---|
| Launch | 1989-05-05 01:06:30 | Atlantis "launched at 18:46:59 UTC" on May 4 (its infobox has 18:47:00); Magellan "deployed from Atlantis at 01:06:00 UTC" on May 5, "sending the spacecraft into a Type IV heliocentric orbit where it would circle the Sun 1.5 times": Wikipedia. The path starts at 01:06:00 UTC; the event is 30 seconds later, on the path. |
| Into orbit | 1990-08-10 17:00 | Arrival "August 10, 1990, 17:00:00 UTC"; an orbit of 3.26 hours: Wikipedia. The path of the cruise stops 75 minutes before, 20,000 km from Venus, and the first tracked orbit is on August 16, so the event is in a hole, as Tianwen-1's orbit is. The path's first orbit takes 3.26 hours. |
| The radar map begins | 1990-09-15 12:00 | "The primary mission began on September 15, 1990": Wikipedia. Only the day is known, so it is at noon. |
| Aerobraking | 1993-05-26 12:00 | "1993-05-26, Begin testing aerobraking", in Wikipedia's timeline; its section on the aerobraking has "May 24, 1993 – August 2, 1993" (see the scientific-inconsistencies list). The orbit went from a far point 8,467 km up to 540 km, with the near point at 180 km. "The first spacecraft to test aerobraking as a method for circularizing its orbit": Wikipedia. The path's orbit takes 3.22 hours on May 27 and 1.58 hours on August 10. |
| The end | 1994-10-13 10:05:00 | "Communication was lost when the spacecraft entered radio occultation behind Venus" at 10:05:00 UTC, after the last trims of October 11 to 139.7 km; "much of Magellan was expected to vaporize", and some wreckage is thought to have reached the ground: Wikipedia, quoting the status report of October 13, 1994. The path ends a second later, 150 km above a ball of 6,051.8 km. |

- The app's map of Venus, shown with **Feature names** on, is from Magellan's radar (GlobeCatalog).
