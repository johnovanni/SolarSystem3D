# Path of Europa Clipper: sources and credits

`clipper.paths` is made by `tools/missions/build_clipper_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech; the mission's navigation team, by way of JPL Horizons.

One path, Horizons' object -159: the team's solutions, fitted to tracking to 2026-12-09 (**solid**), then its prediction of that day to April 2027, and from there the plan made
before the launch, `21F31_MEGA_L241014_A300411_LP05_V7`, to 2034-09-03 (**dashed**, Predicted). That plan ends just before Clipper is to hit Ganymede.

Horizons has the 55 minutes from 16:13 to 17:08 TDB on the launch day only as a prediction from before the launch. The path here begins after them.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -159 | 2024-10-14 17:09 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Earth |
| -159 | 2024-10-16 17:09 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Sun |
| -159 | 2025-02-27 17:58 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Mars |
| -159 | 2025-03-03 17:58 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Sun |
| -159 | 2026-12-01 20:15 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Earth |
| -159 | 2026-12-05 20:15 | Tracked | JPL Horizons: the navigation team's path, fitted to tracking | Sun |
| -159 | 2026-12-09 00:00 | Predicted | JPL Horizons: the navigation team's prediction | Sun |
| -159 | 2030-04-01 00:00 | Predicted | JPL Horizons: the navigation team's prediction | Jupiter |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2024-10-16 17:09 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Earth | 603 m | 0.6 days after |
| 2024-10-18 07:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 48.4 km | 0.2 days before |
| 2024-11-03 17:31 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 1.1 km | 0.2 days before |
| 2024-11-23 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 163 km | 0.2 days before |
| 2025-01-30 20:04 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 815 m | 0.2 days before |
| 2025-02-27 17:58 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Mars | 700 m | 13.8 days before |
| 2025-03-03 17:58 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Mars | 901 m | 6.9 days after |
| 2025-03-17 20:35 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 968 m | 0.2 days before |
| 2025-03-18 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 826 m | 0.1 days before |
| 2025-08-07 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 1.5 km | 0.2 days before |
| 2025-10-30 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 1.3 km | 0.2 days before |
| 2025-12-11 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 8.8 km | 0.2 days before |
| 2026-01-22 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 9.5 km | 0.2 days before |
| 2026-03-05 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 3.1 km | 0.2 days before |
| 2026-10-01 00:01 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | 1.1 km | 0.2 days before |
| 2026-12-01 20:15 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Earth | 666 m | 3.8 days before |
| 2026-12-05 20:15 | JPL Horizons: the navigation team's path, fitted to tracking, from Sun | JPL Horizons: the navigation team's path, fitted to tracking, from Earth | 249 m | 1.6 days after |
| 2027-04-17 00:01 | JPL Horizons: the navigation team's prediction, from Sun | JPL Horizons: the navigation team's prediction, from Sun | 8,503 km | 0.3 days after |
| 2029-03-28 16:01 | JPL Horizons: the navigation team's prediction, from Sun | JPL Horizons: the navigation team's prediction, from Sun | 192 m | 0.2 days after |
| 2030-04-01 00:00 | JPL Horizons: the navigation team's prediction, from Sun | JPL Horizons: the navigation team's prediction, from Jupiter | 1.2 km | 30.0 days before |
| 2030-07-23 17:25 | JPL Horizons: the navigation team's prediction, from Jupiter | JPL Horizons: the navigation team's prediction, from Jupiter | 253 m | 0.0 days after |
| 2031-06-21 03:19 | JPL Horizons: the navigation team's prediction, from Jupiter | JPL Horizons: the navigation team's prediction, from Jupiter | 104 m | 0.0 days after |
| 2031-08-02 10:50 | JPL Horizons: the navigation team's prediction, from Jupiter | JPL Horizons: the navigation team's prediction, from Jupiter | 90 m | 0.0 days after |
| 2032-03-17 22:43 | JPL Horizons: the navigation team's prediction, from Jupiter | JPL Horizons: the navigation team's prediction, from Jupiter | 82 m | 0.0 days after |
| 2032-08-06 13:06 | JPL Horizons: the navigation team's prediction, from Jupiter | JPL Horizons: the navigation team's prediction, from Jupiter | 157 m | 0.0 days after |

Beside a world, 5 more joins were moved by 253 m at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Mars | 2025-03-01 17:56:54.0 | 885 km from the surface | 884 km | +0.10% | NASA/JPL, after the flyby |
| Earth | 2026-12-03 20:14:11.7 | 3,225 km from the surface | 3,228 km | -0.11% | NASA, after the flyby |

280 more joins, of under 50 m, are not in the table: most are where samples 10 minutes or an hour apart go over to samples every 20 seconds.

## Moons

Europa, Ganymede and Callisto have a track for every pass within 100,000 km of Clipper, and a day to each side, over which the app glides between it and its own orbit
of the moon. They are where the plan has them: Clipper's place from Jupiter less its place from the moon, both by Horizons.

Passes in the path within 12,000 km of the ground: Europa 53, Ganymede 8, Callisto 9.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- Callisto (504) {source: jup365_merged}
- Europa (502) {source: jup365_merged}
- Europa Clipper (spacecraft) (-159) {source: Europa_Clipper_merged}
- Ganymede (503) {source: jup365_merged}
- Io (501) {source: jup365_merged}

## Event sources

Read on 2026-12-31 and 2027-01-01. Times are UTC. This part is kept by hand. A flyby is at the second of the path's least distance; its height is the path's, above the app's
surface of the planet or moon.

| Event | In the app | Page |
|---|---|---|
| Launch | 2024-10-14 17:08 | 16:06, Falcon Heavy, Cape Canaveral: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . The path starts at 17:09 TDB. |
| Mars | 2025-03-01 17:56:54 | 17:57, 884 km: https://www.nasa.gov/missions/europa-clipper/nasas-europa-clipper-uses-mars-to-go-the-distance/ . The radar: https://www.nasa.gov/missions/europa-clipper/nasas-europa-clipper-radar-instrument-proves-itself-at-mars/ . The path: 885 km. |
| Earth | 2026-12-03 20:14:11 | 20:14, 3,228 km: https://science.nasa.gov/blogs/europa-clipper/2026/12/03/nasas-europa-clipper-successfully-completes-earth-gravity-assist/ . The path: 3,225 km above a ball of 6,378.14 km. |
| Last tracking | 2026-12-09 00:00 | JPL Horizons' notes on -159: the day on which its file goes over from tracking to prediction. |
| Ganymede | 2030-04-10 17:11:13 | About 12 hours before the arrival, some 200 km: https://www.jpl.nasa.gov/press-kits/europa-clipper/mission/ . The minute is that of the plan's path, which has 203 km. |
| Arrival at Jupiter | 2030-04-11 06:00 | April 11, 2030: https://www.jpl.nasa.gov/press-kits/europa-clipper/mission/ . About six hours of braking: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . No hour was found; the app has 06:00. |
| First pass of Europa | 2031-03-07 02:39:52 | Spring 2031, and that it shapes the orbit most of all: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . The minute is the path's; the path has 631 km. |
| Europa from near | 2031-05-27 13:02:34 | May 2031: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . 49 passes for science: https://www.jpl.nasa.gov/press-kits/europa-clipper/mission/ . The path has 53 within 12,000 km in all, with those that shape the orbit. |
| Lowest over Europa | 2031-10-23 21:46:27 | As low as 25 km: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . The path has four passes between 23.9 and 24.4 km above a ball of 1,560.8 km, of which this is the lowest and the first. |
| The other side of Europa | 2033-05-27 16:03:49 | May 2033, the side that faces Jupiter: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . The minute is the path's. |
| The end | 2034-09-03 04:42 | September 2034, into Ganymede: https://science.nasa.gov/mission/europa-clipper/mission-timeline/ . The path ends at 04:45 TDB, just above the ice. |
