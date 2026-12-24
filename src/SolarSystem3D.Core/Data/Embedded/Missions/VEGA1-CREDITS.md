# Paths of Vega 1, its lander and its balloon: sources and credits

`vega1.paths` is made by `tools/missions/build_early_paths.py vega1`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

The solid parts are the 16 days around Venus and the drift of the balloon. Both were fitted to the tracking. The rest is **worked out** (dashed).

"42-93" is **J. Ellis and T. McElrath, JPL TDA Progress Report 42-93 (1988)**, https://ipnpr.jpl.nasa.gov/progress_report/42-93/93Y.html : the orbits of both craft past Venus, from Soviet range and Doppler
measurements and NASA's radio telescopes. "42-87" is **the same team's "VEGA Pathfinder Navigation for Giotto Halley Encounter" (1986)**, https://ntrs.nasa.gov/citations/19870005923 . "The Soviet report" is **NASA
TM-88516**, a translation of Pis'ma v Astronomicheskii Zhurnal 12, no. 1 (1986), https://ntrs.nasa.gov/citations/19870009888 ; its times are Moscow time, three hours ahead of UTC, at the arrival of the signal on Earth.
"The archive" is **R. D. Lorenz, D. Crisp and L. Huber (2020), VEGA1/VEGA2-V-2/3-VENUS-V1.0, NASA Planetary Data System**, https://atmos.nmsu.edu/PDS/data/vega_5001/ .

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -66 | 1984-12-15 10:47 | Calculated | worked out: from Earth to the first course correction | Earth |
| -66 | 1984-12-18 10:47 | Calculated | worked out: from Earth to the first course correction | Sun |
| -66 | 1985-03-10 12:00 | Calculated | worked out: to the second course correction | Sun |
| -66 | 1985-05-28 12:00 | Calculated | worked out: to where the lander is let go | Sun |
| -66 | 1985-06-08 02:00 | Calculated | worked out: to where the lander is let go | Venus |
| -66 | 1985-06-09 02:00 | Tracked | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity | Venus |
| -66 | 1985-06-16 02:00 | Tracked | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity | Sun |
| -66 | 1985-06-25 12:00 | Calculated | worked out: from Venus to the comet | Sun |
| -66 | 1986-03-01 12:01 | Calculated | NAIF's file, moved with the comet | Sun |
| -66 | 1986-03-05 07:21 | Calculated | NAIF's file, moved with the comet | Halley's Comet |
| -66 | 1986-03-07 07:21 | Calculated | NAIF's file, moved with the comet | Sun |
| -66 | 1986-03-16 12:00 | Calculated | worked out: from the end of that file | Sun |
| -6601 | 1985-06-09 02:00 | Calculated | worked out: the last two days before the landing | Venus |
| -6601 | 1985-06-11 02:00 | Calculated | worked out: the fall through the air | Venus |
| -6602 | 1985-06-11 02:13 | Tracked | `vg1bl_rdr.dat`: tracked by radio telescopes | Venus |
| -6602 | 1985-06-12 19:58 | Calculated | worked out: on at its mean speed to the last signal | Venus |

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
| 1984-12-18 10:47 | worked out: from Earth to the first course correction, from Sun | worked out: from Earth to the first course correction, from Earth | 501 m | 30.0 days after |
| 1985-05-28 12:00 | worked out: to the second course correction, from Sun | worked out: to where the lander is let go, from Sun | 38 m | 30.0 days before |
| 1985-06-08 02:00 | worked out: to where the lander is let go, from Sun | worked out: to where the lander is let go, from Venus | 2.3 km | 5.3 days before |
| 1985-06-16 02:00 | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity, from Sun | JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity, from Venus | 2.2 km | 4.7 days after |

Beside a world, 1 more joins were moved by 5 m at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Halley's Comet | 1986-03-06 07:20:05.7 | 8,886 km from the center | 8,889 km | -0.04% | Beyond Earth, 2018 |

## Past Venus

42-93 prints the orbit past Venus to seven figures, good to 4 km and 5 cm/s. It holds from two days before Venus to 14 days after, when no engine fired. Followed under gravity it passes **39,117 km above Venus at
1985-06-11 02:27:42 UTC**.

The paper gives its angles on the plane of the sky and does not say from which north they are counted. It was found by trying: counted from the north of Earth's equator, little is left for the last correction, as JPL wrote.
The angle at which the lander meets the air played no part in that, and agrees:

| | Here | Published |
|---|---|---|
| 1985-06-25, toward the comet | 190 m/s | the day only |
| February 10, 1986 | 28 m/s | about 18 m/s (42-87) |
| The angle at which the lander meets the air | 18.4 degrees | 18.23 degrees |

Counted from the north of the ecliptic, the second row would be 80 m/s, and Vega 1's lander would meet the air at 21.8 degrees. That it is the equator of 1950, and not of 2000, is taken from the age of the paper: it changes the burns by less than 3 m/s.

## From Earth to Venus

The path starts 90 minutes after the launch, an estimate for when the craft left its orbit around Earth. The plane in which it leaves then passes 0.5 degrees from Baikonur at the moment of the launch, which was not
put in. Two course corrections were made on the way. Their dates and sizes were not found. Here they are on 1985-03-10 and 1985-05-28, days chosen because small ones are enough there: 32 and 11 m/s.
Two days before Venus the lander is let go, and the craft turns away from it by 273 m/s.

## The lander

| | Here | Published |
|---|---|---|
| Speed at the top of the air | 10.75 km/s | 10.7 km/s |
| Below level | 18.4 degrees | 18.23 degrees |
| Greatest braking | 142 g | 130 g |
| Slow, and on the parachute | 65 km up, after 42 s | 64 km, after 38 s |

The angles and the braking are from NTRS 20120006657. The times are the Soviet report's, less the time that the signal took: 343 s. The entry is taken 38 s before the parachute opened, as in its Figure 2; the archive's text has 15 s.
From there on the heights are measured ones. They are those of Vega 2's lander, the same craft four days later, by the pressure of the air (the archive); Vega 1's own were not found. They are stretched by +3.4% in time after the parachute was let go, to end at the published time.

The wind carries the lander **101 km** west on the way down. From 53 km up it is the wind that its own balloon met, and below it is what Venera 9 and 10 measured (NASA TM-75726). This lander's own was measured, but its figures were not found.

**The landing place** is the archive's, 8.10 N, 175.85 E. NASA's history has 8.1 N, 176.7 E and the Soviet report 8.1 N, 176.9 E. The archive's fits the first tracked place of the balloon.

## The balloon

Twenty radio telescopes around the world tracked it. The archive has its place 61 times, first at 8.32 N, 176.16 E and last at 9.08 N, 77.41 E: **10,418 km in 41.7 hours**, 69 m/s, 52 to 55 km up.
Between them the path is a smooth curve; the longest time without a place is 2.5 hours. The archive says of the landers' times that they are those of the reception on Earth (dataset.cat, vega_host.cat). Of the balloons' it does not say so,
and they are taken for that too. The heights come partly from a model of the balloon (dataset.cat). After the last place it goes on (dashed), eased into its mean speed within about half an hour, to its last signal, 1,143 km farther. The path begins at the first place and not at the lander: the Soviet report has the balloon let go 11 and a half minutes earlier, 61 km up. The archive has the last signal come from 8.1 N, 68.8 E, some 270 km from where this path ends.

## To the comet, and past it

After the burn it is one fall under gravity to the first day of NAIF's file, with the last correction on the way. In that file the comet is 8,700 to 9,100 km from where JPL has it today, and the planets are not 20 km off (Jupiter 400). So the starting places
of the comet and the craft were off together, and the craft is kept as far from the comet as the file has it, with the comet where JPL has it today. It passes the comet's center as below. After the file it falls on under gravity
to the day of the last contact, 1987-01-30. The hour of that is not published: noon is an estimate.

## Checked against Russian files, which were not used

NAIF keeps two old files from the Space Research Institute in Moscow with places of the craft around the Sun (https://naif.jpl.nasa.gov/pub/naif/VEGA/misc/ducma/ , vega1_tr.res and ducma.res), in the plane of their own orbits, so the distance from
the Sun can be compared. From July to November 1985 this path is 55,000 to 212,000 km off (10 dates), and from April to May 1986, after the comet, at most 4,000 km (3 dates). Why it is so much farther off before the comet than Vega 2's was not found. (Checked by VegaTests.)

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 1P/Halley {source: JPL#75}

## Event sources

Read on 2026-12-24. Times are UTC, at Venus and at the comet, not at the arrival of the signal on Earth. This part is kept by hand. "Beyond Earth" is A. A. Siddiqi, "Beyond Earth: A Chronicle of Deep Space
Exploration, 1958-2016" (NASA SP-2018-4041), https://www.nasa.gov/wp-content/uploads/2018/09/beyond-earth-tagged.pdf , pages 161 to 163. "Wikipedia" is https://en.wikipedia.org/wiki/Vega_1 . The other names are explained above.

| Event | In the app | Page |
|---|---|---|
| Launch | 1984-12-15 10:46:25 | Lift-off at 09:16:24, and the name from the Russian words for Venus and Halley: Beyond Earth, which spells the second "Galley"; the spelling "Gallei" is Wikipedia's (https://en.wikipedia.org/wiki/Vega_program). When it left its orbit around Earth was not found: 90 minutes later is an estimate. |
| The lander separates | 1985-06-09 02:00:05 | Two days before Venus: the Soviet report and Beyond Earth; the hour is that of the entry. JPL's orbit (42-93) is that after the turn. |
| Entering the atmosphere | 1985-06-11 02:00:04 | The parachute opened 38 seconds later: the Soviet report. "Feature names" is the app's own: the radar map of Magellan (NASA/JPL, USGS). |
| The balloon drifts | 1985-06-11 02:12:45 | The first tracked place: the archive. Let go 61 km up, drifting at 53 to 54 km, twenty radio telescopes: the Soviet report. The first balloon on another planet: Beyond Earth. |
| Venus | 1985-06-11 02:27:42 | The nearest point of JPL's orbit (42-93), 39,117 km up; Beyond Earth has 39,000 km. |
| Landing | 1985-06-11 03:02:59 | The Soviet report, less the 343 seconds of the signal; Beyond Earth has 03:02:54. The drill, set off about 15 minutes early: Beyond Earth. A Russian page (http://galspace.spb.ru/index87-1.html) says that it drilled air, and that other instruments still sent valuable data. |
| Last signal | 1985-06-11 03:58:59 | 56 minutes after the landing, 467 °C, 93.88 atmospheres: Beyond Earth. The archive has it work for 20 minutes. By the Soviet report the temperature comes from a model, and was not measured (Table 1, note 3). |
| The balloon's last signal | 1985-06-13 00:32:17 | The archive's last reading, less the signal's 343 seconds. The battery, 46.5 hours and about 11,600 km: Beyond Earth. From night into day on June 12, and a last place at 8.1 N, 68.8 E: the archive (vega_host.cat). This path ends at 9.2 N, 66.5 E. |
| Toward the comet | 1985-06-25 12:00 | The day: Beyond Earth, and Russian accounts (http://galspace.spb.ru/index87-1.html). The hour is an estimate; the size, 190 m/s, is what the two published orbits need. |
| Halley's Comet | 1986-03-06 07:20:06 | 8,889 km, 79.2 km/s, more than 500 pictures: Beyond Earth. The path has 8,886 km. |
| Last contact | 1987-01-30 12:00 | The day: Beyond Earth. The hour is an estimate. |
