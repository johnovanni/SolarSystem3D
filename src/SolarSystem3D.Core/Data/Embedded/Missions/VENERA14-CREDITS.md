# Path of Venera 14: sources and credits

`venera14.paths` is made by `tools/missions/build_early_paths.py venera14`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Everything here is **worked out** (dashed). The Soviet Union never published the tracking of Venera 14, and neither NAIF nor JPL Horizons has its path.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -1914 | 1981-11-04 07:01 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Earth |
| -1914 | 1981-11-07 07:01 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Sun |
| -1914 | 1982-03-02 06:01 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Venus |
| -1914 | 1982-03-03 06:01 | Calculated | worked out: the last two days of that fall | Venus |
| -1914 | 1982-03-05 06:01 | Calculated | worked out: the fall through the air | Venus |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1981-11-07 07:01 | worked out: one fall from Earth to the top of the air of Venus, from Sun | worked out: one fall from Earth to the top of the air of Venus, from Earth | 455 m | 30.0 days after |
| 1982-03-02 06:01 | worked out: one fall from Earth to the top of the air of Venus, from Sun | worked out: one fall from Earth to the top of the air of Venus, from Venus | 1.1 km | 30.0 days before |
| 1982-03-03 06:01 | worked out: one fall from Earth to the top of the air of Venus, from Venus | worked out: the last two days of that fall, from Venus | 16 m | 0.5 days before |

Beside a world, 1 more joins were moved by 16 m at most; those of 10 m or less are not in the table.

## The way to Venus

One fall from an orbit around Earth to the top of the air of Venus, under the pull of the Sun, the planets and the Moon (`sun_gravity.py`). It leaves Earth 200 km up at 1981-11-04 07:01:00 UTC and
meets the air at 1982-03-05 06:00:11 UTC, where it must be to come down at the landing place. The landing is as published, by the arrival of the signal on Earth if it is as with Venera 9; then it came some four minutes earlier. The times 90 minutes after the launch, for leaving Earth, and an hour before the landing, for the entry, are estimates.
Nothing else is put in. Two things then come out by themselves: the plane in which it leaves Earth, tilted by 51.5 degrees, passes 0.5 degrees from Baikonur at the moment of the launch
(the other plane that could lead there: 81), and it meets the air as below.

The craft corrected its course twice on the way, by some m/s. Those are left out. **How far off it may be:** the same method, on three craft whose paths to Venus are known, started and ended at their known places, was off by at most
55,100 km (Akatsuki), 282,600 km (Mariner 2), 22,300 km (Venus Express). The ends of a Venera's own path are known less well, so this is no proven limit.

## The entry and the fall

| | Here | Published |
|---|---|---|
| Speed at the top of the air | 11.04 km/s | 11.2 km/s |
| Below level | 19.6 degrees | 18 to 21 degrees |
| Greatest braking | 160 g | 138 to 167 g |
| Slowed to 250 m/s | 65 km up, after 39 s | parachute opened 63.5 km up (Venera 14) |

The braking is worked out from the drag of a ball of 387 kg for each square meter (NTRS 20120006657, which also has the published figures) in the air of Venus. After it the lander comes down as fast
as the thickness of the air allows: on its parachute to 47 km, and then without it, so that it reaches the ground at the published 7.5 m/s.
At the ground this fall has 7.5 m/s.

All the way down the wind carries it west, the way Venus turns: by **96 km**, with 57 m/s at most. It is the wind that Venera 12 measured in December 1978, also by day and near the equator (Figure 4, dots, to about 2 m/s). This craft's own was measured too, but its figures were not found.
From V. V. Kerzhanovich and others, "Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus", NASA TM-75726 (1979), a translation:
https://ntrs.nasa.gov/citations/19800014751 . The figures are read off its graph by eye, and only the wind along the lines of latitude is in it.

## The landing place

NASA's history of 2018: 13.055 S, 310.19 E. It is known to about 150 km, as for the other landers. A Soviet review of 1982 (NASA TM-77198) has it within half a degree.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world.

## Event sources

Read on 2026-12-23. Times are UTC. This part is kept by hand. "Beyond Earth" is A. A. Siddiqi, "Beyond Earth: A Chronicle of Deep Space Exploration, 1958-2016" (NASA SP-2018-4041),
https://www.nasa.gov/wp-content/uploads/2018/09/beyond-earth-tagged.pdf . "NTRS 20120006657" is a NASA study with a table of the entries at Venus, https://ntrs.nasa.gov/citations/20120006657 .
"Wikipedia" is https://en.wikipedia.org/wiki/Venera_14 . "TM-77198" is a translation of a Soviet paper of 1982, https://ntrs.nasa.gov/citations/19830013810 .

| Event | In the app | Page |
|---|---|---|
| Launch | 1981-11-04 07:01:01 | Lift-off at 05:31: Beyond Earth. When it left its orbit around Earth was not found: 90 minutes later is an estimate, from Venera 9 and 10. |
| The lander separates | 1982-03-03 06:00:11 | The day: Beyond Earth. The hour is an estimate, two days before the entry. The mother ship passed at 36,000 km (Beyond Earth) or 26,050 km (Wikipedia). |
| Entering the atmosphere | 1982-03-05 06:00:11 | An hour before the landing, as for Venera 13: an estimate. "Feature names" is the app's own: the radar map of Magellan (NASA/JPL, USGS). |
| Landing | 1982-03-05 07:00:11 | The hour and the lens cap: Beyond Earth, which has it 1,000 km from Venera 13 (Wikipedia: 950); between the two places used here it is 891 km. It prints March 3, the day the lander was let go. March 5: TM-77198 and Wikipedia. |
| Last signal | 1982-03-05 07:57:11 | 57 minutes after the landing: Beyond Earth. The sample, like the basalt of the ocean floors: Wikipedia. |
