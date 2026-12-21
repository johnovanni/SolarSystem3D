# Path of Artemis I: sources and credits

`artemis1.paths` is made by `tools/missions/build_moon_paths.py artemis1`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA; NASA/JSC navigation, by way of JPL Horizons (object -1023).

One path, Post_TLI_Orion_AsFlown_20221213_EPH_OEM: "Post-launch Orion trajectory data from NASA/JSC navigation", as flown. It begins about two hours after
the launch, after the burn toward the Moon, and ends a little before the splashdown.

It is stored from Earth's center, and from the Moon's within 66,000 km of it. **Solid** all the way.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -1023 | 2022-11-16 08:47 | Tracked | JPL Horizons: NASA/JSC navigation, as flown | Earth |
| -1023 | 2022-11-20 19:12 | Tracked | JPL Horizons: NASA/JSC navigation, as flown | Moon |
| -1023 | 2022-11-23 03:44 | Tracked | JPL Horizons: NASA/JSC navigation, as flown | Earth |
| -1023 | 2022-12-03 22:58 | Tracked | JPL Horizons: NASA/JSC navigation, as flown | Moon |
| -1023 | 2022-12-06 07:29 | Tracked | JPL Horizons: NASA/JSC navigation, as flown | Earth |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2022-11-23 03:44 | JPL Horizons: NASA/JSC navigation, as flown, from Moon | JPL Horizons: NASA/JSC navigation, as flown, from Earth | 13 m | 1.0 days before |
| 2022-12-03 22:58 | JPL Horizons: NASA/JSC navigation, as flown, from Earth | JPL Horizons: NASA/JSC navigation, as flown, from Moon | 10 m | 1.0 days before |
| 2022-12-06 07:29 | JPL Horizons: NASA/JSC navigation, as flown, from Moon | JPL Horizons: NASA/JSC navigation, as flown, from Earth | 132 m | 1.0 days before |

Beside a world, 4 more joins were moved by 132 m at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Moon | 2022-11-21 12:57:37.0 | 130 km from the surface | 130.4 km | -0.00% | NASA, Artemis I mission timeline: about 81 miles above the surface |
| Moon | 2022-12-05 16:43:56.6 | 130 km from the surface | 129.7 km | -0.15% | NASA, Artemis I mission timeline: 80.6 miles above the surface |

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- Artemis 1 (spacecraft) (-1023) {source: Artemis-I_ASF}

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Horizons" is JPL Horizons' notes on -1023 (revised April 7, 2026); "NASA" is NASA's Artemis I mission
timeline, https://www.nasa.gov/reference/artemis-i-mission-timeline/ , whose times are US Central (UTC-6).

| Event | In the app | Page |
|---|---|---|
| Launch | 2022-11-16 08:46 | "Launched November 16 @ 06:47:44 UTC from pad 39B at the Kennedy Space Center"; trans-lunar injection burn at launch + 1 h 29 min 27 s: Horizons. The event is where the path starts, 08:47 TDB. |
| Past the Moon | 2022-11-21 12:57:37 | "Orion completed the outbound powered flyby at 6:44 a.m.", "passing about 81 miles above the surface at 6:57 a.m." CST: NASA. The event is at the path's least distance from the Moon, 1,867.8 km from its center, 130.4 km above the app's Moon (81 miles is 130.4 km). |
| Farthest from Earth | 2022-11-28 21:06:21 | "268,563 miles from our home planet — just after 3 p.m." CST, and in the distant retrograde orbit "since Nov. 25"; "Orion surpassed the distance record for a mission with a spacecraft designed to carry humans to deep space and back to Earth": NASA. The path is 438,586 km from Earth's center at its farthest, 432,208 km from Earth's equatorial radius: NASA's figure (432,210 km) is from the surface. |
| Past the Moon again | 2022-12-05 16:43:57 | "passing 80.6 miles above the lunar surface" just before the return powered flyby burn: NASA. The path: 1,866.9 km from the Moon's center, 129.5 km above the app's Moon (80.6 miles is 129.7 km). |
| Home | 2022-12-11 17:17:50 | "Splashdown off Baja California on Dec 11 at 17:40:30 UTC": Horizons; "off the Baja Coast near Guadalupe Island": NASA. NASA's pages give no coordinates of the splashdown, so the path ends where Horizons' file does, 360 km up, and no place is drawn. |
