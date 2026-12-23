# Paths of GRAIL: Ebb and Flow: sources and credits

`grail.paths` is made by `tools/missions/build_moon_paths.py grail`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech/MIT; JPL's navigation, by way of JPL Horizons (objects -177 and -181).

**Ebb** (GRAIL-A) and **Flow** (GRAIL-B) were launched on one rocket and flew to the Moon apart, the long way, by the Sun-Earth L1 point. Around the Moon they
flew one behind the other in orbits about 50 km up and later lower, measuring the distance between them to map the Moon's gravity, until they were flown into a mountain near
the north pole on 2012-12-17. Each path ends at its impact, as Horizons' notes give it. **Solid** all the way, but for the joins below.

Each is stored from Earth's center, and from the Moon's within 66,000 km of it. Where two solutions meet more than 1 km apart, the
hour before is **dashed** (Calculated) and eased onto the next.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -177 | 2011-09-10 14:30 | Tracked | JPL Horizons: JPL navigation, Ebb (GRAIL-A) | Earth |
| -177 | 2011-12-30 09:47 | Tracked | JPL Horizons: JPL navigation, Ebb (GRAIL-A) | Moon |
| -177 | 2011-12-31 21:06 | Calculated | JPL Horizons: JPL navigation, Ebb (GRAIL-A), joined where its solutions meet | Moon |
| -177 | 2011-12-31 22:06 | Tracked | JPL Horizons: JPL navigation, Ebb (GRAIL-A) | Moon |
| -181 | 2011-09-10 14:30 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Earth |
| -181 | 2011-12-30 20:16 | Calculated | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet | Earth |
| -181 | 2011-12-30 21:16 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Earth |
| -181 | 2011-12-31 10:28 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Moon |
| -181 | 2012-01-31 13:21 | Calculated | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet | Moon |
| -181 | 2012-01-31 14:21 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Moon |
| -181 | 2012-02-01 14:21 | Calculated | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet | Moon |
| -181 | 2012-02-01 15:21 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Moon |
| -181 | 2012-02-01 16:46 | Calculated | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet | Moon |
| -181 | 2012-02-01 17:46 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Moon |
| -181 | 2012-02-02 14:21 | Calculated | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet | Moon |
| -181 | 2012-02-02 15:21 | Tracked | JPL Horizons: JPL navigation, Flow (GRAIL-B) | Moon |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2011-09-11 12:01 | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Earth | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Earth | 551 m | 0.4 days before |
| 2011-12-30 09:47 | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Earth | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Moon | 20 m | 1.0 days before |
| 2011-12-31 22:06 | JPL Horizons: JPL navigation, Ebb (GRAIL-A), joined where its solutions meet, from Moon | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Moon | 1.2 km | 0.0 days before |
| 2012-01-07 08:00 | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Moon | JPL Horizons: JPL navigation, Ebb (GRAIL-A), from Moon | 516 m | 1.0 days before |
| 2011-12-30 21:16 | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet, from Earth | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Earth | 1.9 km | 0.0 days before |
| 2012-01-13 14:31 | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 682 m | 1.0 days before |
| 2012-01-31 14:21 | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet, from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 1.2 km | 0.0 days before |
| 2012-01-31 16:43 | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 755 m | 0.0 days before |
| 2012-02-01 15:21 | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet, from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 1.6 km | 0.0 days before |
| 2012-02-01 17:46 | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet, from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 1.2 km | 0.0 days before |
| 2012-02-02 15:21 | JPL Horizons: JPL navigation, Flow (GRAIL-B), joined where its solutions meet, from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 1.4 km | 0.0 days before |
| 2012-02-02 17:15 | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 842 m | 0.0 days before |
| 2012-02-24 17:31 | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 948 m | 1.0 days before |
| 2012-03-27 04:41 | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 631 m | 1.0 days before |
| 2012-08-20 18:31 | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | JPL Horizons: JPL navigation, Flow (GRAIL-B), from Moon | 582 m | 1.0 days before |

Beside a world, 16 more joins were moved by 1.9 km at most; those of 10 m or less are not in the table.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- GRAIL-A (spacecraft) (-177) {source: GRAIL_MERGED_DE421}
- GRAIL-B (spacecraft) (-181) {source: GRAIL_MERGED_DE421}

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "NSSDC" is NASA's catalog of spacecraft, https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=2011-046A ;
"Horizons" is JPL Horizons' notes on -177 and -181 (revised June 20, 2013); "the path" is Horizons' path itself, where a burn shows as a quick change of the craft's energy
of motion around the Moon (tools/missions/build_moon_paths.py; found 2026-12-21).

| Event | In the app | Page |
|---|---|---|
| Launch | 2011-09-10 14:29 | "launched from Cape Canaveral Air Force Station on a single Delta II 2920-10 on 10 September 2011 at 13:08:52 UT ... into 3.5 month low energy trans-lunar cruises via the Sun-Earth Lagrange point 1": NSSDC. The event is where the path starts. The path's farthest from Earth on the way is 1.5 million km (GrailTests). |
| Into orbit | 2011-12-31 21:22 | "The spacecraft flew under the south pole of the Moon and executed separate 60-minute lunar orbit insertion maneuvers roughly 25 hours apart, GRAIL-A on 31 December 2011 and GRAIL-B on 01 January 2012. They went into eight-hour elliptical polar orbits": NSSDC. The minute is the path's: Ebb's burn shows from 21:21 to 22:01, and its burn ran from about 67 S to 65 N. By the path the first orbits take 11.43 hours, Flow's 11.45: the message says "about 11.4 hours" (scientific-inconsistencies list, 92). |
| Both in orbit | 2012-01-01 22:02 | The same; Flow's burn shows in the path from 22:01 to 22:41. "followed by four maneuvers to lower them into tandem 50 km, 113 minute near-circular lunar polar orbits separated by 175-225 km. From these orbits GRAIL entered a 90 day Science Phase to perform gravity mapping of the Moon": NSSDC. |
| The end | 2012-12-17 22:28:47 | Horizons' notes: "Crash-site MOON_ME_DE421 coordinate system: GRAIL-A (lat,E-long,alt): 75.60944540632815, 333.4129271225229, 0.74873630705; Time: 2012 DEC 17 22:29:54.430 CT/TDB"; GRAIL-B the same at 75.65420233410117, 333.1571429566540, 1.0344947629, 22:30:23.085, 29 seconds later. NSSDC: "lunar surface impacts on 17 December 2012. GRAIL-A impacted at 75.6088 N, 26.5940 W and GRAIL-B at 75.6508 N, 26.8341 W". "A mountain" is widely published, not read on one page. |
