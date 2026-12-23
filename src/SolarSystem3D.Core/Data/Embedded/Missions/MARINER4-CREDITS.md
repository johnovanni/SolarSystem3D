# Path of Mariner 4: sources and credits

`mariner4.paths` is made by `tools/missions/build_early_paths.py mariner4`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech. Worked out for this app from the numbers in "Mariner Mars 1964 Project Report: Mission Operations", JPL Technical Report 32-881, June 15, 1966:
https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf . No file of the path was kept by NASA's archives.

**Solid** from July 11 to 19, 1965: the orbit past Mars that JPL fitted to the tracking (Table 4: 13,201 km from the center at 01:00:58.1 UTC on July 15). The table's decimal
points have slipped in two places: it prints a = -22,092 km and e = 0.69753, which would be no flyby at all. With -2,209.2 km and 6.9753 it gives the closest distance of the
same table, and the orbits around the Sun of Table 3.

**Dashed** (Calculated) before and after. The path starts from JPL's place and speed at injection, and from those after the course correction of December 5, 1964 (Table 2). JPL's
numbers hold together: followed for seven months with nothing changed, the second passes Mars within 4,000 km and two and a half hours of the real pass. To make the ends meet, the
speed was changed by 6.3 m/s at the injection and 0.9 m/s at the correction, which then comes out as 17.4 m/s (published: 16.70); where the solid line begins the two
differ by 16 m/s. On the way the path may be off by some ten thousand km. After Mars the same orbit is followed on to the last day that NASA heard Mariner 4.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -64077 | 1964-11-28 15:05 | Calculated | worked out from the state at injection (TR 32-881, Table 2) | Earth |
| -64077 | 1964-12-01 00:00 | Calculated | worked out from the state at injection (TR 32-881, Table 2) | Sun |
| -64077 | 1964-12-05 16:10 | Calculated | worked out from the state after the correction (Table 2) to the orbit past Mars (Table 4) | Sun |
| -64077 | 1965-07-11 00:00 | Tracked | the orbit past Mars, fitted to the tracking (TR 32-881, Table 4) | Mars |
| -64077 | 1965-07-19 00:00 | Calculated | the orbit past Mars, followed on | Sun |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1964-12-01 00:00 | worked out from the state at injection (TR 32-881, Table 2), from Sun | worked out from the state at injection (TR 32-881, Table 2), from Earth | 1.6 km | 2.3 days after |
| 1964-12-05 16:10 | worked out from the state at injection (TR 32-881, Table 2), from Sun | worked out from the state after the correction (Table 2) to the orbit past Mars (Table 4), from Sun | 10 m | 2.3 days before |
| 1965-07-11 00:00 | worked out from the state after the correction (Table 2) to the orbit past Mars (Table 4), from Sun | the orbit past Mars, fitted to the tracking (TR 32-881, Table 4), from Mars | 61 m | 30.0 days before |
| 1965-07-19 00:00 | the orbit past Mars, followed on, from Sun | the orbit past Mars, fitted to the tracking (TR 32-881, Table 4), from Mars | 523 m | 30.0 days after |

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Mars | 1965-07-15 01:00:58.1 | 13,201 km from the center | 13,201 km | -0.00% | JPL TR 32-881, Table 4 |
| Mars | 1965-07-15 01:00:58.1 | 9,811 km from the surface | 9,846 km | -0.35% | NASA: 6,118 miles |

## Around the Sun

The path against Table 3 of the report, which was not used to make it.

| | a, km | e | tilt to the ecliptic |
|---|---|---|---|
| before Mars, the path | 190,936,071 | 0.22733 | 0.127° |
| before Mars, Table 3 | 190,929,830 | 0.22750 | 0.126° |
| after Mars, the path | 200,794,075 | 0.17216 | 2.539° |
| after Mars, Table 3 | 200,588,100 | 0.17322 | 2.544° |

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:


## Event sources

Read on 2026-12-23. Times are UTC, at the spacecraft. This part is kept by hand. "TR 32-881" is the report above; "TR 32-882" is its second part, on performance
(https://ntrs.nasa.gov/citations/19670009296); "TM 33-265" is JPL's booklet of facts on the mission (https://ntrs.nasa.gov/citations/19670005554); "NSSDC" is NASA's catalog of
spacecraft, https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1964-077A ; "NASA" is
https://www.nasa.gov/history/55-years-ago-mariner-4-first-to-explore-mars/ .

| Event | In the app | Page |
|---|---|---|
| Launch | 1964-11-28 15:05 | Lift-off at 14:22:01.309 from Launch Complex 12: TR 32-881. The Agena stage's second burn ended at 15:04:27.7, about 200 km up; the path starts two seconds later. The Cape was named Cape Kennedy then. |
| Course correction | 1964-12-05 16:09:25 | The time of the first state after the burn, 16.70 m/s: TR 32-881, Table 2. Without it "a closest approach distance of 253,800 km", on July 17: TR 32-881, page 6. |
| Mars | 1965-07-15 01:00:58 | 01:00:58.1, 13,201 km from the center: TR 32-881, Table 4. 6,118 miles, 9,846 km, above the ground: NASA and NSSDC. The app has 9,811 km above a ball of 3,389.5 km and 9,821 km above Mars's flattened shape below the craft. "21 pictures plus 21 lines of a 22nd": NSSDC. |
| The pictures are in | 1965-07-24 19:26:33 | The end of the first whole transmission of the pictures, which began on July 15 at 13:01:58. They were all sent a second time, until August 3: TR 32-882 and TM 33-265. |
| Last contact | 1967-12-21 12:00 | "On 21 December 1967 communications with Mariner 4 were terminated"; the gas of its attitude control was used up on December 7, and 83 hits by micrometeoroids were recorded on December 10 and 11: NSSDC. The hour is not given, so the app has noon. NASA's "Beyond Earth" has December 31. "Around the Sun twice": 1.99 times, by the path. |

### The quote

"The pictures are in" quotes one sentence of **NOVA: The Red Planet** (1977), WGBH Boston with the BBC, spoken by the narrator 14 min 8 s into the program:
https://www.youtube.com/watch?v=6yTsNwmrMOY&t=857s and https://archive.org/details/TheRedPlanet . The owner of this app remembered it from the broadcast, and it is the reason why
Mariner 4 is in this app. The end of the message, on the craters and the canals, is the app's own.

### A check that was not used to make the path

TM 33-265 has Mariner 4 307,415,414 km from Earth and 233,262,008 km from the Sun at the end of the mission, on October 1, 1965. The path, worked out from the pass of Mars eleven
weeks before, has 307,501,079 km and 233,419,422 km: 0.03% and 0.07% off. NSSDC's 309.2 million km for the same moment agrees with neither.
