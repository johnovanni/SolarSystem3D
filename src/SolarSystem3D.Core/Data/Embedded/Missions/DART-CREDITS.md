# Paths of DART and LICIACube: sources and credits

`dart.paths` is made by `tools/missions/build_onway_paths.py dart`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/Johns Hopkins APL; JPL's navigation team, and for LICIACube ASI and JPL, by way of JPL Horizons.

**DART** (-135): the final reconstruction, from the separation from the rocket to the impact on Dimorphos at 23:14:24.183 UTC on 2022-09-26. **LICIACube** (-210): its
reconstruction, from 2022-09-11 23:15 TDB, when it left DART, to 2023-04-01. Both **solid** all the way.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -135 | 2021-11-24 07:18 | Tracked | JPL Horizons: the final reconstruction of DART's path | Earth |
| -135 | 2021-11-26 07:18 | Tracked | JPL Horizons: the final reconstruction of DART's path | Sun |
| -135 | 2022-09-25 23:15 | Tracked | JPL Horizons: the final reconstruction of DART's path | Didymos |
| -210 | 2022-09-11 23:16 | Tracked | JPL Horizons: LICIACube's reconstructed path | Sun |
| -210 | 2022-09-25 23:18 | Tracked | JPL Horizons: LICIACube's reconstructed path | Didymos |
| -210 | 2022-09-27 23:18 | Tracked | JPL Horizons: LICIACube's reconstructed path | Sun |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2021-11-26 07:18 | JPL Horizons: the final reconstruction of DART's path, from Sun | JPL Horizons: the final reconstruction of DART's path, from Earth | 660 m | 30.0 days after |
| 2022-08-19 00:01 | JPL Horizons: the final reconstruction of DART's path, from Sun | JPL Horizons: the final reconstruction of DART's path, from Sun | 1.3 km | 0.2 days before |
| 2022-09-26 21:59 | JPL Horizons: the final reconstruction of DART's path, from Didymos | JPL Horizons: the final reconstruction of DART's path, from Didymos | 746 m | 0.5 days before |
| 2022-09-26 23:05 | JPL Horizons: the final reconstruction of DART's path, from Didymos | JPL Horizons: the final reconstruction of DART's path, from Didymos | 2.0 km | 0.0 days before |

Beside a world, 2 more joins were moved by 2.0 km at most; those of 10 m or less are not in the table.

11 more joins, of under 50 m, are not in the table: most are where samples an hour apart go over to samples a minute apart, in burns and where one
of the navigation team's solutions gives way to the next.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 65803 Didymos (1996 GT) {source: JPL#240}
- DART (spacecraft) (-135) {source: dart_v04_hrzn}
- Dimorphos (120065803) {source: Hera_latest}
- LICIACube (spacecraft) (-210) {source: dart_v04_hrzn}

## Event sources

Read on 2026-12-31 and 2027-01-01. Times are UTC. This part is kept by hand. A flyby is at the second of the path's least distance; its height is the path's, above the app's
surface of the planet. 

| Event | In the app | Page |
|---|---|---|
| Launch | 2021-11-24 07:17 | 06:21, Falcon 9, Vandenberg: https://www.nasa.gov/news-release/nasa-spacex-launch-dart-first-test-mission-to-defend-planet-earth/ . The path starts at 07:18 TDB, where the craft let go of its rocket. |
| LICIACube is released | 2022-09-11 23:16 | September 11, 2022: https://www.nasa.gov/solar-system/darts-small-satellite-companion-tests-camera-prior-to-dimorphos-impact/ . No hour was found; its path in JPL Horizons begins at 23:16 TDB. |
| DART steers itself | 2022-09-26 19:09:24 | 19:09:24: Daly et al. 2023, https://www.nature.com/articles/s41586-023-05810-5 . |
| Dimorphos in sight | 2022-09-26 22:01 | 73 minutes before the impact, and the turn toward it 50 minutes before: the same. |
| Impact | 2022-09-26 23:14:24 | 23:14:24.183 ± 0.004 s at Dimorphos, 6.1449 km/s: the same, table 1. Here the path meets the app's Dimorphos within a second of it. Seen from Earth 38 seconds later. |
| LICIACube flies past | 2022-09-26 23:17:12 | 58 ± 2 km, about 167 s after the impact: Dotto et al. 2024, https://www.nature.com/articles/s41586-023-06998-2 . The path: 58.3 km from the center of Didymos at 23:17:12. |
| It worked | 2022-10-11 12:00 | October 11, 2022: 11 h 55 min before, 11 h 23 min after, 32 ± 2 min; 73 seconds would have been a success: https://www.nasa.gov/news-release/nasa-confirms-dart-mission-impact-changed-asteroids-motion-in-space/ . No hour; the app has noon. Later work has 33.25 min: Naidu et al. 2024, doi:10.3847/PSJ/ad26e7. |
