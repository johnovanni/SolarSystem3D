# Paths of Venera 10's orbiter and lander: sources and credits

`venera10.paths` is made by `tools/missions/build_early_paths.py venera10`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Everything here is **worked out** (dashed). The Soviet Union never published the tracking of Venera 10, and neither NAIF nor JPL Horizons has its path.

"The paper" is **S. K. Abramovich and others, "Trajectory and Guidance Parameters in Flight Control of the Venera 9 and Venera 10 Spacecraft", NASA TM-75120 (1977)**, a translation from
Kosmicheskiye Issledovaniya 14 (1976), 667-673, by the people who steered both craft: https://ntrs.nasa.gov/citations/19770020229 . Its times are Moscow time, three hours ahead of UTC.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -1910 | 1975-06-14 04:30 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Earth |
| -1910 | 1975-06-17 04:30 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Sun |
| -1910 | 1975-10-22 03:56 | Calculated | worked out: one fall from Earth to the top of the air of Venus | Venus |
| -1910 | 1975-10-23 03:56 | Calculated | worked out: turned away from the lander, past the other side of Venus | Venus |
| -1910 | 1975-10-25 03:07 | Calculated | worked out: the burn into orbit | Venus |
| -1910 | 1975-10-25 03:10 | Calculated | the orbit that the flight controllers printed (TM-75120), followed on | Venus |
| -191001 | 1975-10-23 03:56 | Calculated | worked out: the last two days of that fall | Venus |
| -191001 | 1975-10-25 03:56 | Calculated | worked out: the fall through the air | Venus |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1975-06-17 04:30 | worked out: one fall from Earth to the top of the air of Venus, from Sun | worked out: one fall from Earth to the top of the air of Venus, from Earth | 2.0 km | 30.0 days after |
| 1975-10-22 03:56 | worked out: one fall from Earth to the top of the air of Venus, from Sun | worked out: one fall from Earth to the top of the air of Venus, from Venus | 2.4 km | 30.0 days before |
| 1975-10-23 03:56 | worked out: one fall from Earth to the top of the air of Venus, from Venus | worked out: turned away from the lander, past the other side of Venus, from Venus | 22 m | 0.5 days before |

Beside a world, 2 more joins were moved by 22 m at most; those of 10 m or less are not in the table.

## The way to Venus

One fall from an orbit around Earth to the top of the air of Venus, under the pull of the Sun, the planets and the Moon (`sun_gravity.py`). It leaves Earth 200 km up at 1975-06-14 04:30:06 UTC and
meets the air at 1975-10-25 03:55:33 UTC, where it must be to come down at the landing place. Both times are from the paper.
Nothing else is put in. Two things then come out by themselves: the plane in which it leaves Earth, tilted by 51.5 degrees, passes 0.4 degrees from Baikonur at the moment of the launch
(the other plane that could lead there: 56), and it meets the air as below.

The craft corrected its course twice on the way, by some m/s. Those are left out. **How far off it may be:** the same method, on three craft whose paths to Venus are known, started and ended at their known places, was off by at most
55,100 km (Akatsuki), 282,600 km (Mariner 2), 22,300 km (Venus Express). The ends of a Venera's own path are known less well, so this is no proven limit.

## The entry and the fall

| | Here | Published |
|---|---|---|
| Speed at the top of the air | 10.67 km/s | 10.7 km/s |
| Below level | 21.9 degrees | 22.2 degrees |
| Greatest braking | 167 g | 150 to 170 g |
| Slowed to 250 m/s | 65 km up, after 35 s | 65 km up |

The braking is worked out from the drag of a ball of 367 kg for each square meter (NTRS 20120006657, which also has the published figures) in the air of Venus. After it the lander comes down as fast
as the thickness of the air allows: on its parachutes to 50 km, and then without them for 55 minutes, as published.
At the ground this fall has 7.7 m/s.

All the way down the wind carries it west, the way Venus turns: by **135 km**, with 57 m/s at most. It is the wind that Venera 9 and 10 measured themselves, by the shift of their radio signals (Figure 4, curve 2, to about 2 m/s).
From V. V. Kerzhanovich and others, "Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus", NASA TM-75726 (1979), a translation:
https://ntrs.nasa.gov/citations/19800014751 . The figures are read off its graph by eye, and only the wind along the lines of latitude is in it.

## The landing place

NASA's history of 2018: 15.42 N, 291.51 E. It is known to about 150 km. The paper has 16.03 N, 291.0 E, on the map of Venus of 1975, whose pole and count of longitude are not today's. Its times are the times at Venus. NASA's are later by exactly the time that the signal took to Earth, and its history says that the Soviet Union announced only when the signal came.

## The orbit around Venus

The paper prints the orbit as it was at the first passage of its ascending node. It is followed from there under the pull of Venus and the Sun. Checks that were not put in:

| | Here | The paper |
|---|---|---|
| Where the way in would pass the center of Venus without its pull | 19,079 and 8,257 km | 19,300 and 8,250 km (planned) |
| Angle between the way in and the plane of the orbit (it also speaks for the choice of the pole, below) | 0.2 degrees | none, by plan |
| The turn away from the lander, two days before | 243.0 m/s | 242.2 m/s |
| The burn into orbit | 951 m/s | 976.5 m/s |

The burn begins 4 minutes after the lowest point of the later orbit, where the engine points 25 degrees below the horizon: the paper has 20 to 30. How long it burned was not found; 160 s
is worked out from the push of the engine and the mass of the craft. Over its 107 turns the tilt, the node, the direction and the height of the lowest point change as in the paper's Figure 5.

The paper counts its angles from the equator of Venus and does not say which pole it used. Here it is the one in use from 1970 on, 273.0 degrees right ascension and 66.0 declination (1950). No page
with those two figures was found: they are from memory, and the checks above are what speaks for them. With today's pole, 1.1 degrees away, the way in would be 11 to 15 degrees off the plane.

It sent data until at least June 1976 (NASA's history). The last contact was not found, so the path ends on June 1.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world.

## Event sources

Read on 2026-12-23. Times are UTC. This part is kept by hand. "Beyond Earth" is A. A. Siddiqi, "Beyond Earth: A Chronicle of Deep Space Exploration, 1958-2016" (NASA SP-2018-4041),
https://www.nasa.gov/wp-content/uploads/2018/09/beyond-earth-tagged.pdf . "NTRS 20120006657" is a NASA study with a table of the entries at Venus, https://ntrs.nasa.gov/citations/20120006657 .
"The paper" is NASA TM-75120, above; its times are at Venus. "Hamilton" is https://astro.if.ufrgs.br/solar/eng/venera10.htm , a copy of NASA's catalog of spacecraft.

| Event | In the app | Page |
|---|---|---|
| Launch | 1975-06-14 04:30:07 | Into the way to Venus at 04:30:06: the paper. Lift-off at 03:00:31: Beyond Earth. |
| The lander separates | 1975-10-23 03:55:34 | The day, and two days before the entry: Beyond Earth and the paper. The hour is not published; exactly two days before the entry is an estimate. |
| Into orbit | 1975-10-25 03:08:07 | The middle of the burn, as worked out here, about 6 minutes after the lowest point of the orbit, which the paper has at 03:02:19. |
| Entering the atmosphere | 1975-10-25 03:55:33 | The paper. Beyond Earth prints 01:02. "Feature names" is the app's own: the radar map of Magellan (NASA/JPL, USGS). |
| Landing | 1975-10-25 05:12:11 | The paper. Beyond Earth has 05:17:06, when the signal came to Earth. The rocks like pancakes: Hamilton. |
| Last signal | 1975-10-25 06:17:11 | 65 minutes after the landing; 465 °C and 92 atmospheres: Hamilton. |
| The orbiter's last months | 1976-06-01 | Data until at least June 1976: Beyond Earth. But Drew Ex Machina (https://www.drewexmachina.com/2015/10/22/venera-9-and-10-to-venus/) has the transmitters of both orbiters fail about three months after they went into orbit, so in January. The app ends on June 1, at noon. |
