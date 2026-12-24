# Path of Venera 7: sources and credits

`venera7.paths` is made by `tools/missions/build_early_paths.py venera7`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Everything here is **worked out** (dashed). The Soviet Union never published the tracking of Venera 7, and neither NAIF nor JPL Horizons has its path.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -1907 | 1970-08-17 07:03 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Earth |
| -1907 | 1970-08-20 07:03 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Sun |
| -1907 | 1970-12-12 04:59 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Venus |
| -1907 | 1970-12-13 04:59 | Calculated | worked out: the last two days of that fall | Venus |
| -1907 | 1970-12-15 04:59 | Calculated | worked out: the fall through the air | Venus |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1970-08-20 07:03 | worked out: one fall from Earth to the top of the air of Venus, from Sun | worked out: one fall from Earth to the top of the air of Venus, from Earth | 1.1 km | 30.0 days after |
| 1970-12-12 04:59 | worked out: one fall from Earth to the top of the air of Venus, from Sun | worked out: one fall from Earth to the top of the air of Venus, from Venus | 751 m | 30.0 days before |
| 1970-12-13 04:59 | worked out: one fall from Earth to the top of the air of Venus, from Venus | worked out: the last two days of that fall, from Venus | 596 m | 0.5 days before |

Beside a world, 1 more joins were moved by 596 m at most; those of 10 m or less are not in the table.

## The way to Venus

One fall from an orbit around Earth to the top of the air of Venus, under the pull of the Sun, the planets and the Moon (`sun_gravity.py`). It leaves Earth 200 km up at 1970-08-17 07:03:00 UTC and
meets the air at 1970-12-15 04:58:38 UTC, where it must be to come down at the landing place. The entry is NASA's, 135 km up, and the fourth stage fired from 06:59 to 07:03 UTC (RussianSpaceWeb). The landing is NASA's 05:34:10; Wikipedia has 05:37:10. The parachute opened at 04:59:10 and the fall on it took 35 minutes, which gives the first.
Nothing else is put in. Two things then come out by themselves: the plane in which it leaves Earth, tilted by 51.5 degrees, passes 0.8 degrees from Baikonur at the moment of the launch
(the other plane that could lead there: 66), and it meets the air as below.

The craft corrected its course twice on the way, by some m/s. Those are left out. **How far off it may be:** the same method, on three craft whose paths to Venus are known, started and ended at their known places, was off by at most
55,100 km (Akatsuki), 282,600 km (Mariner 2), 22,300 km (Venus Express). The ends of a Venera's own path are known less well, so this is no proven limit.

## The entry and the fall

| | Here | Published |
|---|---|---|
| Speed at the top of the air | 11.52 km/s | 11.5 km/s (11.2 in the engineers' list) |
| Below level | 49.6 degrees | 60 to 70 degrees |
| Greatest braking | 371 g | 422 to 452 g |
| Slowed to 250 m/s | 57 km up, after 20 s | about 60 km up |

The braking is worked out from the drag of a ball of 677 kg for each square meter (NTRS 20120006657, which also has the published figures) in the air of Venus. After it the lander comes down as fast
as the thickness of the air allows: on its parachute, which possibly tore: the lander struck the ground at 16.5 m/s. When it tore is not known, so that is left out.
At the ground this fall has 12.5 m/s.

All the way down the wind carries it west, the way Venus turns: by **1 km**, with 35 m/s at most. It is the wind that Venera 7 measured itself, by the shift of its radio signal: almost none below 50 km (Figure 6, a small graph, to about 5 m/s).
From V. V. Kerzhanovich and others, "Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus", NASA TM-75726 (1979), a translation:
https://ntrs.nasa.gov/citations/19800014751 . The figures are read off its graph by eye, and only the wind along the lines of latitude is in it.

## The landing place

NASA's history of 2018: 5 S, 351 E. It was found from the lander's signal alone, on the night side, and is uncertain: from there the angle of the entry comes out at 50 degrees. For the published 60 the place would have to be at least 1,500 km away. The angle may be what is wrong: Russian Wikipedia has a greatest braking of 350 g, which goes with about 50 degrees.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world.

## Event sources

Read on 2026-12-23. Times are UTC. This part is kept by hand. "Beyond Earth" is A. A. Siddiqi, "Beyond Earth: A Chronicle of Deep Space Exploration, 1958-2016" (NASA SP-2018-4041),
https://www.nasa.gov/wp-content/uploads/2018/09/beyond-earth-tagged.pdf . "NTRS 20120006657" is a NASA study with a table of the entries at Venus, https://ntrs.nasa.gov/citations/20120006657 .
"RussianSpaceWeb" is https://www.russianspaceweb.com/venera7.html , "Wikipedia" https://en.wikipedia.org/wiki/Venera_7 .

| Event | In the app | Page |
|---|---|---|
| Launch | 1970-08-17 07:03:01 | Lift-off at 05:38:22: Beyond Earth. The fourth stage fired from 06:59 for 244 s: RussianSpaceWeb. |
| Entering the atmosphere | 1970-12-15 04:58:38 | 135 km up, at 11.5 km/s: Beyond Earth. "Feature names" is the app's own: the radar map of Magellan (NASA/JPL, USGS). |
| Landing | 1970-12-15 05:34:10 | At 17 m/s, the parachute possibly torn, on the night side, about 2,000 km from the morning: Beyond Earth. Wikipedia has 05:37:10. |
| Last signal | 1970-12-15 05:57:08 | 22 minutes and 58 seconds of weak signals after the landing, found later on the tapes; 475 °C, within 20: Beyond Earth and Wikipedia. |
