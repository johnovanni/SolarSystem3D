# Paths of Vega 2, its lander and its balloon: sources and credits

`vega2.paths` is made by `tools/missions/build_early_paths.py vega2`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

The solid parts are the 16 days around Venus and the drift of the balloon. Both were fitted to the tracking. The rest is **worked out** (dashed).

"42-93" is **J. Ellis and T. McElrath, JPL TDA Progress Report 42-93 (1988)**, https://ipnpr.jpl.nasa.gov/progress_report/42-93/93Y.html : the orbits of both craft past Venus, from Soviet range and Doppler
measurements and NASA's radio telescopes. "42-87" is **the same team's "VEGA Pathfinder Navigation for Giotto Halley Encounter" (1986)**, https://ntrs.nasa.gov/citations/19870005923 . "The Soviet report" is **NASA
TM-88516**, a translation of Pis'ma v Astronomicheskii Zhurnal 12, no. 1 (1986), https://ntrs.nasa.gov/citations/19870009888 ; its times are Moscow time, three hours ahead of UTC, at the arrival of the signal on Earth.
"The archive" is **R. D. Lorenz, D. Crisp and L. Huber (2020), VEGA1/VEGA2-V-2/3-VENUS-V1.0, NASA Planetary Data System**, https://atmos.nmsu.edu/PDS/data/vega_5001/ .

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -67 | 1984-12-21 10:44 | Calculated | worked out: from Earth to the first course correction | Earth |
| -67 | 1984-12-24 10:44 | Calculated | worked out: from Earth to the first course correction | Sun |
| -67 | 1985-01-21 12:00 | Calculated | worked out: to the second course correction | Sun |
| -67 | 1985-06-09 12:00 | Calculated | worked out: to where the lander is let go | Sun |
| -67 | 1985-06-12 02:00 | Calculated | worked out: to where the lander is let go | Venus |
| -67 | 1985-06-13 02:00 | Tracked | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity | Venus |
| -67 | 1985-06-20 02:00 | Tracked | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity | Sun |
| -67 | 1985-06-29 12:00 | Calculated | worked out: from Venus to the comet | Sun |
| -67 | 1986-03-01 12:01 | Calculated | NAIF's file, moved with the comet | Sun |
| -67 | 1986-03-08 07:20 | Calculated | NAIF's file, moved with the comet | Halley's Comet |
| -67 | 1986-03-10 07:20 | Calculated | NAIF's file, moved with the comet | Sun |
| -67 | 1986-03-16 12:00 | Calculated | worked out: from the end of that file | Sun |
| -6701 | 1985-06-13 02:00 | Calculated | worked out: the last two days before the landing | Venus |
| -6701 | 1985-06-15 02:00 | Calculated | worked out: the fall through the air | Venus |
| -6702 | 1985-06-15 02:13 | Tracked | `vg2bl_rdr.dat`: tracked by radio telescopes | Venus |
| -6702 | 1985-06-16 19:57 | Calculated | worked out: on at its mean speed to the last signal | Venus |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://naif.jpl.nasa.gov/pub/naif/VEGA/kernels/spk/vega.1-17.04.1984.bsp | `08eea588b29bea247b0005d4b0f22d9c70d2fecb5605f674943a59769de0c3e2` | Both craft, Halley's Comet and the planets, March 1 to 17, 1986. Integrated by Don Yeomans (JPL) from starting places that Mike A'Hearn gave; made in 1994 |
| https://atmos.nmsu.edu/PDS/data/vega_5001/data/vg1bl_rdr.dat | `1fdfe4320e802ed63d9b24ee27ebecbee41a5b1cc16b9446c98e985751b44001` | Vega 1's balloon: places by radio telescopes on Earth, and its own readings |
| https://atmos.nmsu.edu/PDS/data/vega_5001/data/vg2bl_rdr.dat | `a933a0e510857b8db09c0ede90be1a4ce556c0dde463a93b895e353dbbbf48b6` | Vega 2's balloon, likewise |
| https://atmos.nmsu.edu/PDS/data/vega_5001/data/vg2lr.dat | `f838b875b915f6cc8a6e00507795033efc4d4fc5182dec5a9855752c3ca976cd` | Vega 2's lander: pressure, temperature and the height worked out from them |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1984-12-24 10:44 | worked out: from Earth to the first course correction, from Sun | worked out: from Earth to the first course correction, from Earth | 1.0 km | 14.0 days after |
| 1985-06-09 12:00 | worked out: to the second course correction, from Sun | worked out: to where the lander is let go, from Sun | 4 m | 30.0 days before |
| 1985-06-12 02:00 | worked out: to where the lander is let go, from Sun | worked out: to where the lander is let go, from Venus | 2.8 km | 1.3 days before |
| 1985-06-20 02:00 | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity, from Sun | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity, from Venus | 1.9 km | 4.7 days after |
| 1986-03-01 12:01 | worked out: from Venus to the comet, from Sun | NAIF's file, moved with the comet, from Sun | 0 m | 30.0 days before |

Beside a world, 1 more joins were moved by 10 m at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Halley's Comet | 1986-03-09 07:19:59.8 | 8,065 km from the center | 8,030 km | +0.43% | Beyond Earth, 2018 |

## Past Venus

42-93 prints the orbit past Venus to seven figures, good to 6 km and 32 cm/s. It holds from two days before Venus to 14 days after, when no engine fired. Followed under gravity it passes **24,484 km above Venus at
1985-06-15 02:37:41 UTC**.

The paper gives its angles on the plane of the sky and does not say from which north they are counted. It was found by trying: counted from the north of Earth's equator, little is left for the last correction, as JPL wrote.
The angle at which the lander meets the air played no part in that, and agrees:

| | Here | Published |
|---|---|---|
| 1985-06-29, toward the comet | 298 m/s | the day only |
| None: what is left over on March 1, 1986 | 1.4 m/s | none was needed (42-87) |
| The angle at which the lander meets the air | 19.7 degrees | 19.08 degrees |

Counted from the north of the ecliptic, the second row would be 100 m/s, and Vega 1's lander would meet the air at 21.8 degrees. That it is the equator of 1950, and not of 2000, is taken from the age of the paper: it changes the burns by less than 3 m/s.

## From Earth to Venus

The path starts 90 minutes after the launch, an estimate for when the craft left its orbit around Earth. The plane in which it leaves then passes 0.6 degrees from Baikonur at the moment of the launch, which was not
put in. Two course corrections were made on the way. Their dates and sizes were not found. Here they are on 1985-01-21 and 1985-06-09, days chosen because small ones are enough there: 2 and 14 m/s.
Two days before Venus the lander is let go, and the craft turns away from it by 179 m/s.

## The lander

| | Here | Published |
|---|---|---|
| Speed at the top of the air | 10.80 km/s | 10.8 km/s |
| Below level | 19.7 degrees | 19.08 degrees |
| Greatest braking | 153 g | 139 g |
| Slow, and on the parachute | 64 km up, after 39 s | 64 km, after 38 s |

The angles and the braking are from NTRS 20120006657. The times are the Soviet report's, less the time that the signal took: 359 s. The entry is taken 38 s before the parachute opened, as in its Figure 2; the archive's text has 15 s.
From there on the heights are measured ones. This lander measured them by the pressure of the air (the archive). They are stretched by -0.2% in time after the parachute was let go, to end at the published time.

The wind carries the lander **98 km** west on the way down. From 53 km up it is the wind that its own balloon met, and below it is what Venera 9 and 10 measured (NASA TM-75726). This lander's own was measured, but its figures were not found.

**The landing place** is the archive's, 7.14 S, 177.67 E. NASA's history has 7.2 S, 179.4 E and the Soviet report 7.5 S, 179.8 E. The archive's lies nearest to the first tracked place of the balloon.

## The balloon

Twenty radio telescopes around the world tracked it. The archive has its place 57 times, first at 6.18 S, 177.95 E and last at 3.22 S, 83.99 E: **9,987 km in 41.7 hours**, 66 m/s, 52 to 55 km up.
Between them the path is a smooth curve; the longest time without a place is 5.0 hours. The archive says of the landers' times that they are those of the reception on Earth (dataset.cat, vega_host.cat). Of the balloons' it does not say so,
and they are taken for that too. The heights come partly from a model of the balloon (dataset.cat). After the last place it goes on (dashed), eased into its mean speed within about half an hour, to its last signal, 1,099 km farther. The path begins at the first place and not at the lander: it is 107 km north of the landing place, more than any wind could have blown the balloon in the 11 and a half minutes since it was let go. The published landing places are up to 230 km apart.

## To the comet, and past it

After the burn it is one fall under gravity to the first day of NAIF's file. In that file the comet is 8,700 to 9,100 km from where JPL has it today, and the planets are not 20 km off (Jupiter 400). So the starting places
of the comet and the craft were off together, and the craft is kept as far from the comet as the file has it, with the comet where JPL has it today. It passes the comet's center as below. After the file it falls on under gravity
to the day of the last contact, 1987-03-24. The hour of that is not published: noon is an estimate.

## Checked against Russian files, which were not used

NAIF keeps two old files from the Space Research Institute in Moscow with places of the craft around the Sun (https://naif.jpl.nasa.gov/pub/naif/VEGA/misc/ducma/ , vega1_tr.res and ducma.res), in the plane of their own orbits, so the distance from
the Sun can be compared. This path is at most 19,000 km off from July to November 1985 (5 dates), and at most 5,000 km from April to June 1986, after the comet (3 dates). (Checked by VegaTests.)

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 1P/Halley {source: JPL#75}

## Event sources

Read on 2026-12-24. Times are UTC, at Venus and at the comet, not at the arrival of the signal on Earth. This part is kept by hand. "Beyond Earth" is A. A. Siddiqi, "Beyond Earth: A Chronicle of Deep Space
Exploration, 1958-2016" (NASA SP-2018-4041), https://www.nasa.gov/wp-content/uploads/2018/09/beyond-earth-tagged.pdf , pages 161 to 163. "Wikipedia" is https://en.wikipedia.org/wiki/Vega_2 . The other names are explained above.

| Event | In the app | Page |
|---|---|---|
| Launch | 1984-12-21 10:43:53 | Lift-off at 09:13:52: Beyond Earth. When it left its orbit around Earth was not found: 90 minutes later is an estimate. |
| The lander separates | 1985-06-13 01:59:43 | Two days before Venus: the Soviet report; the hour is that of the entry. JPL's orbit (42-93) is that after the turn. |
| Entering the atmosphere | 1985-06-15 01:59:42 | The parachute opened 38 seconds later: the Soviet report. "Feature names" is the app's own: the radar map of Magellan (NASA/JPL, USGS). |
| The balloon drifts | 1985-06-15 02:12:24 | The first tracked place: the archive. The height, 53 to 54 km: the Soviet report. |
| Venus | 1985-06-15 02:37:41 | The nearest point of JPL's orbit (42-93), 24,484 km up. Beyond Earth gives no distance. |
| Landing | 1985-06-15 03:00:47 | The Soviet report, less the 359 seconds of the signal; Beyond Earth has 03:00:50. In the north of Aphrodite; the sample, anorthosite-troctolite, rare on Earth but known from the Moon's highlands: Beyond Earth. |
| Last signal | 1985-06-15 03:57:47 | 57 minutes after the landing, 462 °C, 87.11 atmospheres: Beyond Earth. The lander's own last readings, in the archive, are 734 K (461 °C) and 89.1 bar (87.9 atmospheres). The Soviet report has 734 K and 91 atmospheres. |
| The balloon's last signal | 1985-06-17 00:32:01 | The archive's last reading, less the signal's 359 seconds. 46.5 hours: Beyond Earth. 11,100 km, from night into day on June 16, and a last place at 7.5 S, 76.3 E: Wikipedia. This path ends at 3.2 S, 73.7 E. |
| Toward the comet | 1985-06-29 12:00 | The day: Russian accounts (http://galspace.spb.ru/index87-1.html). Beyond Earth does not name it; 42-93 has 14 days after Venus. The hour is an estimate; the size, 300 m/s, is what the two published orbits need. |
| Halley's Comet | 1986-03-09 07:20:00 | 07:20, 8,030 km, 76.8 km/s: Beyond Earth. The path has 8,065 km. Giotto's pass on March 14, helped by the Vegas: 42-87, which has "between 580 and 605 km". |
| Last contact | 1987-03-24 12:00 | The day: Beyond Earth. The hour is an estimate. |
