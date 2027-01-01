# Mission path tools

All these tools write the spacecraft paths in one format. `build_paths.py`, which comes first here, makes those of the Voyagers; each of the others has its own section below. What the tools of the
missions to small worlds share is in `small_worlds.py`.

`build_paths.py` makes `src/SolarSystem3D.Core/Data/Embedded/Missions/voyager.paths`: the paths of Voyager 1 and 2, and the 19 moons of the
planets they passed during the flybys. The app never runs it; only this tool uses the network.

```
python -m venv tools/missions/.cache/venv
tools/missions/.cache/venv/Scripts/python -m pip install -r tools/missions/requirements.txt
tools/missions/.cache/venv/Scripts/python tools/missions/build_paths.py fetch      # then build, reference, check
```

- **fetch** downloads NASA's Voyager files (SPK) and, from the [JPL Horizons API](https://ssd-api.jpl.nasa.gov/doc/horizons.html), the planets and
  moons every 30 minutes in the flyby windows. They are kept in `.cache/` (git-ignored). It stops if a NASA file has changed.
- **build** cuts each path at every change of file, label or center, joins the pieces, and fits them with polynomials of degree 10: within 1 km
  near planets and 10 km in cruise. It prints every correction, and stops if one is over 1,000 km in a tracked or predicted piece, or over
  70,000 km in an approximate one. It also writes `CREDITS.md` beside the data, down to the "Event sources" heading; that part is kept.
- **reference** writes `voyager-reference.json` for the tests: random dates straight from NASA's files (20 in cruise and 20 near planets for each
  label and craft), 20 per moon, and the flybys.
- **check** reads the written file back and compares it with those, with the table of flybys, and with the planets the app uses.

The file format is described at the top of the script. A spacecraft's track has no gaps. A moon's track may have gaps between flyby windows.

## How the pieces are joined

Near a planet, the path is stored from the planet's own center. NASA's files give it from the center of the planet and its moons together, so
Horizons' position of the planet from that point is taken off. Where the center changes to the Sun, the Sun-centered side is moved to meet the planet
side, using the planet positions the app uses. An approximate piece is moved to meet a tracked one, never the other way round. Each move fades out
over 30 days, or half the piece if that is shorter. Only the position is matched, so the speed changes by up to 15 m/s at a join.

The two Saturn files hold no planets. In the last hours before the Saturn window, where they already count from Saturn, the Sun-centered path goes by
way of Horizons' Saturn.

## Result (2026-12-15)

| | Worst error |
|---|---|
| Tracked, near planets | 0.79 km on the reference dates (limit 2) |
| Tracked, in cruise | 7.31 km on the reference dates (limit 1,000); 279.8 km where two tracked files meet on 1989-10-01, fading out over the next 30 days |
| Moons | 0.89 km on the reference dates (limit 2) |
| Flybys | all 11 within 0.1% in distance and 40 seconds in time of the table in the script |
| Step between pieces, with the app's planets | 5.79 km (limit 50) |

The file is 587,132 bytes; about 420,000 of them are the moons. The corrections are listed in `CREDITS.md`.

## The Mars missions: `build_mars_paths.py`

It makes `mars.paths`: Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance and Tianwen-1, from launch to the ground.
It has the same four commands and uses the same venv, and shares the fitting and the file format with `build_paths.py`.

```
tools/missions/.cache/venv/Scripts/python tools/missions/build_mars_paths.py fetch      # then build, reference, check
```

- **fetch** downloads 19 files from NASA (about 220 MB) and eight series of positions from JPL Horizons, into `.cache/mars-kernels` and
  `.cache/mars-horizons`. It stops if a file has changed.
- **build** first tries the calculated start of Pathfinder's path on the six missions whose real start is known, and tests the axes of the
  positions Tianwen-1 radioed. Then it joins, fits and writes the file, and `MARS-CREDITS.md` down to "Event sources". It stops at a calculated
  start over 0.3% off, axes over 200 km off, a correction over 1,000 km in a solid piece or 10 km at a landing, a touchdown more than 60
  seconds from the source's own, or a measured descent of Pathfinder over 30 km from JPL's path.
- **reference** writes `mars-reference.json` for the tests: the landing places and times, every minute of each descent, the corrections, and 20
  random dates for each label and craft in cruise and near planets.
- **check** compares the written file with those, with the landing places, with NAIF's rotation of Mars, and with the planets the app uses.

**Landings.** Each path ends at the published touchdown, on the landing place on Mars's smooth ellipsoid. The last piece is moved there, nothing at
125 km up and all of it at touchdown. The tool reads Mars's rotation from AstroCore's source, so the landing place turns as it does in the app.
Tianwen-1 has a gap, its three months in orbit before the landing. Its solid path is not fitted to tracking in the way the others are: after
August 1, 2020 it rests on positions the probe radioed, from China's own tracking or plans. `MARS-CREDITS.md` says more.

Pathfinder's descent is a table in NASA's Planetary Data System, with an older map grid and a clock that its own description corrects by 1.5 seconds.
It covers 141 to 9 km. The 49 seconds before it and the 135 seconds after it are calculated.

**Tianwen-1's descent** is put together from curves in papers by China's engineers: the height from the flight data in one figure, the distance along
the ground from the speeds in another. It is dashed, because nobody has published the positions. The numbers read from the figures are in the script.

**A straight line.** Pathfinder's last kilometers follow a straight line to the landing place. It starts at the craft's own
speed and slows down to 55 m/s, about what a parachute gives there. After the part `u` of the time the craft has
done `e u + (1 - e) (1 - (1 - u)^n)` of the way, where `e` is what the end speed alone would cover. Pathfinder can't end at 65 m/s: in its 135 seconds
that is 8.8 km, and its line is 8.4 km. The tool stops if no curve fits, or if it brakes harder than the 16 g that was the most on Pathfinder's way in.

**Joins.** A dashed piece is moved to meet a solid one. Otherwise the Sun-centered one meets the planet-centered one, and the earlier one meets the
later one. The fit is within 10 km in cruise, 1 km near planets, and 0.1 km below 1,000 km from Mars.

### Result (2026-12-16)

| | |
|---|---|
| Solid pieces, on the reference dates where no correction reaches | worst 3.24 km in cruise, 0.68 km near planets |
| Corrections of NASA's files | 4.74 km at most between pieces, 4.92 km at most at a landing |
| Corrections between the volunteers' solutions for Tianwen-1 | 103 to 198 km |
| Landing places | under 1 m from the published ones; before the move, NASA's files were within 0.26 km along the ground |
| Pathfinder's measured descent | starts 4.84 km from JPL's path |
| n of Pathfinder's straight line | 45.69 |
| Tianwen-1's descent | within 1.00 km of the published height; 755 km along the ground by the speeds as read, 745 km needed |
| Calculated start, tried on six missions | 0.017% to 0.080% of the path |
| Step between pieces, with the app's planets | 2.00 km at most |

The file is 73,692 bytes.

## Cassini and Huygens: `build_cassini_paths.py`

It makes `cassini.paths`: Cassini (-82) from launch to its last signal at Saturn, 2017-09-15 10:32:00 UTC, and Huygens (-150) from its
separation, 2004-12-25 02:00 UTC, to the ground of Titan. Both are solid all the way. It also holds the moons of Saturn during Cassini's close
passes. It has the same four commands, uses the same venv, and shares the fitting and the file format with `build_paths.py`.

```
tools/missions/.cache/venv/Scripts/python tools/missions/build_cassini_paths.py fetch      # then build, reference, check
```

- **fetch** downloads NASA's three merged cruise files and two reconstructions from NAIF, and the Huygens tables of the DTWG from NASA's
  Planetary Data System (about 66 MB, into `.cache/cassini-kernels`; the PDS Atmospheres server drops connections, so it tries again). It stops
  if a file has changed. From JPL Horizons it asks for Cassini from Saturn every 10 minutes for the 13 years, every 20 seconds around the
  506 places where 10 minutes are not enough (close passes of Titan, and burns: found from Horizons' own speeds), and the nine moons every
  hour (about 700,000 rows, into `.cache/cassini-horizons`).
- **Steps taken out** (`take_out_steps`): around Saturn Horizons' path steps aside at 151 places, by up to 118.5 km within 20 seconds, where one solution gives way to
  the next. Interpolated as it was, Cassini darted aside there (SS-036). The samples before each step are moved onto the solution after it, at most 2 m/s, and listed in the credits.
- **build** checks Huygens' landing place on today's Titan and Cassini's last minutes, then joins, fits and writes the file, and
  `CASSINI-CREDITS.md` down to "Event sources". It stops if the table's touchdown is over 1 km from the published place on today's Titan, the
  move onto the ground is over 2 km, Cassini's speed falls before 10:32, or a correction is over 1,000 km.
- **reference** writes `cassini-reference.json` for the tests: 20 random dates for each source, craft, and cruise or near a planet or moon,
  straight from the original files (for Horizons, asked again; for the Huygens tables, their own rows); every minute of Huygens' tables and its
  touchdown; the twelve closest approaches of the plan's events table, from the original source, as heights above the body's shape, with the published figures; and 20 dates
  for each moon.
- **check** compares the written file with those, with the landing place, and with the app's planets.

**Sources.** Cassini: `co_1997288_97318_launch_v1.bsp`, `co_1997319_99311_i_cru_v1.bsp` and `co_1999312_01066_o_cru_v1.bsp` (NAIF's merges of the
navigation team's final reconstructions, the "R" files their logs name) to 2001-03-07 12:00 TDB; `041014R_SCPSE_01066_04199.bsp` (the
reconstruction of the approach and the orbit insertion) to 2004-07-01 14:00 TDB; then JPL Horizons, which has the uniform reconstruction of
the tour. Huygens: `050214R_SCPSE_04336_05015.bsp` to the top of the atmosphere, then the DTWG's two tables of 2006 (data set
HP-SSA-DTWG-6-TRAJECTORY-V1.0): positions from Titan's center to 09:28:05 UTC, then height, longitude and latitude to touchdown, turned into
space with the rotation of Titan they were made with.

**Centers.** As for the Voyagers: Earth for the first three days, Venus for four days around each pass, Earth from 1999-08-16 to the change of
file on 08-19, Jupiter from 2000-12-01 to 2001-01-31, Saturn from 2004-06-01 to the end. Huygens is stored from Titan's center.

**Joins.** A Sun-centered piece bends to a planet-centered one, using the app's own planets; otherwise the earlier piece bends to the later
one. Huygens' coast is also moved onto Cassini at the separation, so that it leaves Cassini as stored (they come from different
reconstructions, and the app has Titan from Horizons). The fit is within 10 km in cruise, 1 km near planets and moons, and 0.1 km within
1,500 km of Titan's ground (Huygens, and Cassini's 81 close passes of Titan).

**Closest approaches.** Each is the least height above the body's IAU shape (NAIF's `pck00011.tpc`, with the body's IAU rotation), at the
point below the craft, and is compared as a height with the published one: within 1% where the events table states it. The shapes:
Venus a sphere of 6,051.8 km; Earth 6,378.1366 and 6,356.7519 km; Jupiter 71,492 and 66,854 km and Saturn 60,268 and 54,364 km (the 1-bar
level); Phoebe 109.4 x 108.5 x 101.8 km; Titan 2,575.15 x 2,574.78 x 2,574.47 km; Enceladus 256.6 x 251.4 x 248.3 km. The plume pass of
2015-10-28 (E21) is 49.0 km above the point at 83.4° S. Published figures the events table does not state are printed but not judged: the
19,980 km of Saturn's arrival is 2.8% below the height over the 1-bar ellipsoid at 16° N (it fits the equatorial radius), the first Grand
Finale dive's "about 3,000 km" 1.7% above, and Enceladus E2's 175 km 5.3% above the 166 km of the source.

**Landing.** On today's Titan (AstroCore's rotation, IAU 2009/2015) Huygens lands at 10.573° S, 167.665° E (Atkinson, Kazeminejad and
Lebreton, 2011). The table's last row, turned into space with the old rotation and back onto today's, is 0.78 km from there. The end of the
descent is moved onto that place on Titan's ellipsoid, nothing at 150 km up and all of it at touchdown.

### Result (2026-12-17)

| | |
|---|---|
| Jumps where one reconstruction meets the next | 0 to 32.2 km (Cassini), 24.4 and 1.1 km (Huygens) |
| Corrections | 32.2 km at most; Huygens 0.78 km onto the landing place, 7.0 km onto Cassini at the separation |
| Reference dates where no correction reaches | worst 6.5 km in cruise, 0.51 km near planets and moons; Huygens' tables 0.016 km |
| Huygens' touchdown | on the published place (under 1 m), at 11:38:10.770 UTC; passes 150 km at 09:10:48 UTC |
| Closest approaches, as heights (see above) | within 0.41% of the original source's height (the most: E21 and Phoebe, whose moon comes from Horizons); the six whose height the events table states: Venus 0.08% and 0.07%, Earth 0.36%, Jupiter 0.24%, Titan (Ta) 0.03%, Enceladus (E21) 0.48% |
| Moons | 1 km at most from Horizons |
| Cassini at 10:32:00 UTC | 1,328 km above Saturn's 1-bar level, 34.46 km/s and still speeding up |

The file is 1,398,520 bytes, most of them Cassini.

## Pioneer 10 and 11: `build_pioneer_paths.py`

It makes `pioneer.paths`: Pioneer 10 (-23) and Pioneer 11 (-24) from about 15 minutes after launch to 2050-01-01, and the moons of Jupiter and Saturn
around the three passes. Only Pioneer 11 at Saturn is solid. It has the same four commands and uses the same venv, and parts of `build_paths.py` and
`build_cassini_paths.py`.

```
tools/missions/.cache/venv/Scripts/python tools/missions/build_pioneer_paths.py fetch      # then build, reference, check
```

- **fetch** downloads `p11_sat336.bsp` from NAIF (80 KB, into `.cache/pioneer-kernels`; it stops if the file has changed), and NAIF's leap seconds and
  planet shapes into Cassini's folder if they are not there. From JPL Horizons it asks for each piece of the paths by itself (every 12 hours in cruise, 30
  minutes near Jupiter and Saturn, and 20 seconds to an hour near Earth and the closest approaches) and the moons every 15 minutes, into `.cache/pioneer-horizons`. It
  stops if the samples miss Horizons' own speed by over 0.02 m/s.
- **build** first checks that the solid part passes Saturn within 5 seconds of NAIF's time. Then it joins, fits and writes the file, and
  `PIONEER-CREDITS.md` down to "Event sources". It stops if the solid part would have to move at all, or a dashed one by over 500,000 km.
- **reference** writes `pioneer-reference.json` for the tests: 20 random dates for each craft, label, and cruise or near a planet, and 20 for each moon, from the
  original file or asked from Horizons again; the corrections; and the three closest approaches.
- **check** compares the written file with those and with the app's planets, and makes sure that no moon has the same dates in `voyager.paths` or
  `cassini.paths`.

**The old pieces do not meet.** Horizons' paths are merges of 7 and 10 pieces from old files, and an extension from 1990-01-02 on. Where one piece ends and the
next begins there is a jump: 15 of them are over 1,000 km, with the two at the ends of the solid part, and three over 100,000 km. The end of the earlier piece is moved onto the later one, as it
is most likely the end that has drifted. One join can be checked, that of 1979-11-01: where the solid part ends, its difference from the old piece, carried on to the join, comes
to about 25,000 km, 26 degrees from the direction of the 32,277 km jump. So moving the earlier piece is right there. `build` works that out again. The move fades over 30 days, or
longer if it would change the speed by over 50 m/s, but over half the piece at most, and it stays 1.5 days away from a closest approach. The list is in `PIONEER-CREDITS.md`.

### Result (2026-12-17)

| | |
|---|---|
| Pioneer 11 at Saturn | not moved; closest at 1979-09-01 16:30:33.9 UTC, 80,930 km from the center (NAIF: 16:30:33.4) |
| Old path at Saturn | 562 to 1,516 km from the solid one |
| Largest moves | Pioneer 10: 126,512 km (1983-06-12). Pioneer 11: 458,951 km (1976-05-26) and 376,083 km (1984-12-31) |
| Reference dates where no correction reaches | worst 8.0 km in cruise, 0.75 km near planets |
| Moons | 0.90 km at most from Horizons |
| Closest approaches, as heights | 131,633 and 42,256 km at Jupiter, 20,745 km at Saturn: within 1% of NASA's pages on the craft. Other NASA figures are up to 1.7% more at Jupiter and 3.2% more at Saturn |

The file is 418,608 bytes; about 290,000 of them are the moons.

## New Horizons: `build_newhorizons_paths.py`

It makes `newhorizons.paths`: New Horizons (-98) from 50 minutes after launch to 2050-01-01, the four big moons of Jupiter and the five moons of Pluto around
the two passes, and Arrokoth (20486958) from 1949 to 2051. The path is solid to 2026-07-20, where the tracking ends that JPL used, and JPL's forecast after that.
It has the same four commands and uses the same venv, and parts of `build_paths.py`, `build_cassini_paths.py` and `build_pioneer_paths.py`.

```
tools/missions/.cache/venv/Scripts/python tools/missions/build_newhorizons_paths.py fetch      # then build, reference, check
```

- **fetch** downloads seven path files from NASA's Planetary Data System (about 42 MB, into `.cache/newhorizons-kernels`; it stops if a file has changed), and
  NAIF's leap seconds and planet shapes into Cassini's folder if they are not there. From JPL Horizons it asks for the craft after 2024-01-25 every 12 hours,
  the moons every 15 minutes, Jupiter every 30 minutes in early 2007, and Arrokoth every 5 days, into `.cache/newhorizons-horizons`.
- **build** first checks the passes of Pluto and Arrokoth, and stops if one is over 1% from the published distance. Then it joins, fits and writes the file, and
  `NEWHORIZONS-CREDITS.md` down to "Event sources". It stops if a piece would have to move by over 1,000 km.
- **reference** writes `newhorizons-reference.json` for the tests: 20 random dates for each label and center, and one more in every piece in cruise; 20 for each
  moon and for Arrokoth, from the original files or asked from Horizons again; five places of Pluto; the corrections; and the four closest approaches.
- **check** compares the written file with those and with the app's planets, and makes sure that no moon has the same dates in another `.paths` file.

**Sources.** NASA's reconstructions, one after the other, then Horizons. Every file's own notes were read. The notes changed the plan in three places:
`nh_plu047_od122.bsp` holds Pluto and its moons but not the craft, so `nh_recon_pluto_od122_v01.bsp` is used. `nh_recon_od117_v01.bsp` has the craft from
2012-05-01 and not only from 2013, so `nh_pred_od077.bsp` is not needed in 2012. It is used from March 19 to September 7, 2007 instead, as the notes of
`nh_recon_j2sep07_prelimv1.bsp` do not say that it is fitted to tracking, and those of `nh_pred_od077.bsp` do.

**Centers.** Earth for as long as NASA's file counts from there (two days), Jupiter for two weeks, Pluto itself (999, not the center of mass of Pluto and Charon,
which is 2,100 km away) for 25 days, and Arrokoth for two weeks. In the first months of 2007 NASA's files count from Jupiter and its moons together and hold no
planets, so Horizons has Jupiter's place.

**Arrokoth.** The New Horizons team's solution, which the craft's path goes with, lasts from the end of 1993 to the start of 2034. Outside that it is JPL's orbit
from telescopes, moved to meet it. An asteroid's track must run from 1949-01-01 to 2051-01-01, as the app glides over a year at each end to its own orbit.

### Result (2026-12-18)

| | |
|---|---|
| Closest to Pluto's center | 13,674 km at 2015-07-14 11:48:28.8 UTC (the team: 13,674 km at 11:48:28.771; Stern et al. 2015: 13,691 km) |
| Closest to Arrokoth | 3,537 km at 2019-01-01 05:33:22.4 UTC (Horizons' notes: 3,537.7 km) |
| Corrections | 324 km at most, at Pluto; 162 km at most elsewhere |
| Reference dates where no correction reaches | worst 5.2 km in cruise, 0.13 km near Earth, Jupiter, Pluto and Arrokoth |
| Moons and Arrokoth | 0.93 km and 3.4 km at most from Horizons |
| The app's own Pluto in July 2015 | 1.2 km at most from Horizons |
| Step between pieces, with the app's planets and Arrokoth | 0.20 km at most |

The file is 114,012 bytes; about 46,000 of them are Arrokoth.

## Galileo and its probe: `build_galileo_paths.py`

It makes `galileo.paths`: Galileo (-77) from the end of its upper stage's burns, 1989-10-19 01:28:37 UTC, to its end in Jupiter, 2003-09-21 18:57:00 UTC; its probe (-344) from the
release, 1995-07-13 05:30:01 UTC, to its last data in Jupiter's air, 1995-12-07 23:06:14 UTC; the four big moons of Jupiter and Amalthea during the passes; and the asteroids Gaspra
(20000951) and Ida (20000243) from 1949 to 2051. All of it is solid but Galileo's last eight days. It has the same four commands and uses the same venv, and parts of `build_paths.py`,
`build_cassini_paths.py` and `build_pioneer_paths.py`.

```
tools/missions/.cache/venv/Scripts/python tools/missions/build_galileo_paths.py fetch      # then build, reference, check
```

- **fetch** downloads five path files from NAIF and four tables of the probe from NASA's Planetary Data System, with their labels (about 66 MB, into `.cache/galileo-kernels`; it stops if a
  file has changed), and NAIF's leap seconds and planet shapes into Cassini's folder if they are not there. From JPL Horizons it asks for the moons every hour (Amalthea every half hour) from
  1995 to 2003 and the two asteroids every 5 days, into `.cache/galileo-horizons`.
- **build** first checks the passes of Gaspra and Ida against the file's own label, the probe's fall against its tables, and every closest approach against the published figures. Then it
  joins, fits and writes the file, and `GALILEO-CREDITS.md` down to "Event sources". It stops if a piece would have to move by over 1,000 km, or an asteroid by over 500 km.
- **reference** writes `galileo-reference.json` for the tests: 20 random dates for each file, label and center, and one more in every piece in cruise; the probe's fall every 10 seconds, from
  its tables; 20 for each moon and asteroid; the corrections; and the eleven closest approaches.
- **check** compares the written file with those and with the app's planets, and makes sure that no moon has the same dates in another `.paths` file.

To try something out, set the environment variable `GALILEO_OUT` to a folder: the three files are then written there.

**Sources.** The navigation team's reconstruction of the cruise (29 solutions, one after the other) to 1995-07-01, of the approach to 1995-11-21, then JPL's reconstruction of 2021 to
2002-11-26, which goes with the moons as known now, and the navigation team's last file: reconstruction to 2003-09-13 13:58:56 UTC, then forecast.

**Gaspra and Ida.** For a day to each side of a pass the path is stored from the asteroid, as the navigation team measured it, and laid around JPL's asteroid of today. That shift fades over 5
days. The file's own asteroids are not quite those of its solutions: that is found from the jumps where it changes to them and back, and taken off.

**The probe's fall.** The place over Jupiter is from `probetrj.tab`, a calculation from the tracked entry, carried east by the wind that was measured from the probe's signal. The height is from
its own sensors, two tables with 19 seconds between them that a smooth curve bridges. `GALILEO-CREDITS.md` has the details, with the two compared.

**Centers.** Earth for three days, Venus for four, Earth for five and for six around its two passes, Gaspra and Ida for two, and Jupiter from 1995-11-21 to the end. The fit is within 10 km in
cruise, 1 km at Jupiter, and 0.1 km near Earth, Venus and the asteroids, within 1,500 km of a moon, and in the probe's fall.

### Result (2026-12-18)

| | |
|---|---|
| Moves between solutions | 659 km at most (1992-10-20), in cruise; 407 km in Jupiter orbit (2003-01-28); 5.8 km at most between the 33 parts of the reconstruction of 2021 |
| Shift at Gaspra and Ida | 126 and 281 km; the passes 1,600.8 and 2,391.2 km from the center, as measured |
| Reference dates where no correction reaches | worst 4.9 km in cruise, 0.94 km at Jupiter, 0.03 km near Earth, Venus and the asteroids |
| The probe's fall | within 0.07 km of its sensors' height and 0.19 km of its place; 132.5 km below the 1-bar level at the last data; the wind carried it 575 km |
| Closest approaches of the moons, from their centers | within 0.1 km of the navigation team's, Amalthea 3.4 km (they give 11.7 km as its uncertainty) |
| Moons and asteroids | 0.86 km and 8.4 km at most from Horizons |
| Step between pieces, with the app's planets and asteroids | 3.2 km at most |

The file is 620,324 bytes: 484,000 of them are Galileo, 90,000 the two asteroids.

## Juno: `build_juno_paths.py`

It makes `juno.paths`: Juno (-61) from 53 minutes after launch, 2011-08-05 17:18:06 UTC, to the end of JPL's plan for it, 2028-09-02 01:35:51 UTC, and Io, Europa, Ganymede, Amalthea and
Thebe during its passes. The path is solid to 2026-11-30, where the tracking ends that JPL had used on 2026-12-18, then dashed. It has the same four commands and uses the same venv, and
parts of `build_paths.py`, `build_cassini_paths.py`, `build_pioneer_paths.py` and `build_galileo_paths.py`.

```
tools/missions/.cache/venv/Scripts/python tools/missions/build_juno_paths.py fetch      # then build, reference, check
```

**Juno still flies,** and JPL adds an orbit to its path about every 33 days. `fetch` asks Horizons how far the tracking reaches, and stops when that has changed: the top of the script lists
everything to change then, in the tool, in the mission's file (`src/SolarSystem3D.Core/Data/Embedded/Missions/Descriptions`) and in the documents.

- **fetch** also downloads NASA's two lists of Juno's passes and the labels of the solutions (105 small text files, into `.cache/juno-kernels`; it stops if one is not the one this tool was written
  for). From JPL Horizons it asks for each solution by itself: every hour in cruise, 5 minutes near Earth, 10 minutes at Jupiter, and 20 seconds where that is not enough. The moons come every
  hour, Amalthea and Thebe every half hour. All go into `.cache/juno-horizons`.
- **build** first checks all 89 tracked passes of Jupiter against NASA's list, and stops if one is off by over 10 seconds, or the farthest point before it by over 10 km. Then it joins, fits and
  writes the file, and `JUNO-CREDITS.md` down to "Event sources". It stops if a piece would have to move by over 1,000 km.
- **reference** writes `juno-reference.json` for the tests, from new Horizons requests: 20 random dates for each label and center, and one more in every solution; 20 for each moon; every pass in
  NASA's lists; the corrections; and nine closest approaches.
- **check** compares the written file with those and with the app's planets, and makes sure that no moon has the same dates in another `.paths` file.

To try something out, set the environment variable `JUNO_OUT` to a folder: the three files are then written there.

**Solutions.** Horizons' path is made of 101 reconstructions by the navigation team, at Jupiter one for each orbit, then a forecast and a plan. Where one ends and the next begins there is a small
step. The times are in the labels of NAIF's files. The earlier solution is eased onto the later one, over a day at Jupiter, where they meet far from the planet. The forecast is moved onto the
tracking, never the other way round. It was made on November 23, 2026, a week before the tracked part ends, so it does not rest on the tracking of that week.

**Moons.** Asked for Juno from Ganymede, Horizons has Ganymede where the navigation team had it, 11 km from where it has Ganymede itself. The team's moons are used, as the distance of a pass is
measured from them: each is Juno from Jupiter less Juno from the moon.

**Centers.** Earth for the first three days and for five around the pass of 2013, Jupiter from 2016-06-04 to the end. The fit is within 10 km in cruise, 1 km at Jupiter, and 0.1 km near Earth and
within 2,000 km of a big moon.

### Result (2026-12-18)

| | |
|---|---|
| The 89 tracked passes of Jupiter | within 0.5 s of NASA's times; the farthest points before them within 0.4 km in height |
| The 20 passes of the forecast and the plan | within 1 s |
| Moves between solutions | 40 km at most in cruise (2014-09-03), 33 km at Jupiter (2017-06-08); the forecast 2.3 km, the plan 5.3 km |
| Reference dates where no correction reaches | worst 1.6 km in cruise, 0.77 km at Jupiter, 0.09 km near Earth |
| Moons | 0.85 km at most from the navigation team's |
| Closest approaches as heights | Ganymede 1,046 km, Europa 354 km, Io 1,500 and 1,507 km: within 1% of the published |

The file is 933,908 bytes: 844,000 of them are Juno.

## Missions to small worlds: `small_worlds.py`

`build_near_paths.py` and the tools after it share this module. It is not run by itself. Each tool has the same four commands, uses the same venv, and keeps its downloads in
`.cache/<mission>-kernels` and `.cache/<mission>-horizons`. The heights above the ground are measured on the app's own shapes, so `tools/shapes` comes first.

- **Near a small world** the path is stored from that world's center, as the craft's own navigation had it. The world itself is where JPL Horizons has it today, every 5 days from 1949 to 2051,
  and the path from the Sun is moved to meet that, over up to 30 days. Beside a world an earlier solution is eased onto a later one over up to a day, and a dashed part onto a solid one.
- **The fit** is within 10 km in cruise, 1 km near a planet, and near a small world a ten-thousandth of the distance, or 5 m where that is less.
- **check** also refuses a step of more than 20 m beside a small world.

## NEAR Shoemaker: `build_near_paths.py`

It makes `near.paths`: NEAR (-93) from 1996-02-19 03:00, 30 hours after the launch, to its landing on Eros, 2001-02-12 19:44:15.8 UTC, and where Mathilde and Eros are. All of it is solid.

- NASA's file runs on for 13 hours as if the burn of July 3, 1997 had not been. The tool runs the next solution back to the burn by the Sun's gravity, and stops if the two do not meet within 150 km.
- The landing place of the navigation team must be within 100 m of the app's shape. The last hour of the flight is moved to end on the shape. Both are in `NEAR-CREDITS.md`.

### Result (2026-12-20)

| | |
|---|---|
| Closest approaches | Mathilde 1,211 km, Eros 3,828 km: within 0.1% of the published; Earth 533 km above its equator's radius (540 km published) |
| Moves | 417 km at most in cruise, 20 km beside Eros before the arrival, 76 m in orbit |
| The landing place | 75 m below the app's shape, so the craft stands above it, on the shape; the last hour is moved by 299 m at most |

The file is 572,388 bytes.

## Rosetta and Philae: `build_rosetta_paths.py`

It makes `rosetta.paths`: Rosetta (-226) from two hours after the launch, 2004-03-02, to its end on comet 67P, 2016-09-30 10:39:34 UTC; Philae (-226800) from its release to its resting place, 2014-11-12; and
where Steins, Lutetia and the comet are, the comet from 2012 to 2018.

- ESA's files are made of thousands of parts, and of batches inside them. `build` looks at every place where one ends, and cuts the path only where the next begins somewhere else (0.5 km in cruise, 1 m from the
  comet's center). The earlier part is eased onto the later one.
- **What is solid** is what ESA calls reconstructed: Earth in 2005, Mars in 2007 as far as the day the file was made, and all from 2014 on. After February 2011 the cruise file is a forecast.
- Philae's bounces come in the axes that turn with the comet, and are turned with ESA's own attitude of it. `build` stops if a bounce goes more than 5 m into the app's shape, or if a resting place is more than 20 m from it.

### Result (2026-12-20)

| | |
|---|---|
| Closest approaches | six, within 0.6% of the published |
| The touches, from the app's shape | 2 m above, 4 m under, 2 m above, 2 m under |
| The resting places, from the app's shape | Philae 1.7 m under, Rosetta 11 m under; both stand on it |
| The forecast of 2011, in 2014 | 902 km off |
| Moves from the comet's center | 1.1 km at most, in September 2015 at 338 km; mostly a few meters |

The file is 509,040 bytes.

## Hayabusa2 and MASCOT: `build_hayabusa2_paths.py`

It makes `hayabusa2.paths`: Hayabusa2 (-37) from 2 hours 37 minutes after the launch, 2014-12-03, to the end of the forecast, 2027-03-03; MASCOT (-37700) from its release to its resting place, 2018-10-03; and where
Ryugu and Torifune are. The path is solid to 2026-12-01, but for some holes at Ryugu.

**Hayabusa2 still flies.** Horizons adds its tracking, and its last day is in the notes on -37. To go on from there, change `TRACKED_TO` and `HORIZONS_TO`, remove `craft-after-2023` from the cache, and change the
event "Last tracking", the end and the sentences in `Descriptions/hayabusa2.json`.

- **At Ryugu** JAXA has five kinds of files, and none covers all of it. `stay` puts them together: the home file; the laser's, which is better near the ground and covers the descents; the optical navigation's; where
  the craft was when it took its pictures, for the two touches; and the approach. Where the laser and the home file differ by 10 km and more, on a few days, the laser counts. Short parts are left out, and the steps
  between files are spread out so that they add no more than 0.5 m/s. The holes that are left are closed by a curve with the place and the velocity of both sides, and drawn dashed.
- **Torifune:** JAXA measured the pass. Horizons has it 4.2 km away, so the path is moved by 5.8 km there.

### Result (2026-12-20)

| | |
|---|---|
| Earth, 2015 | 3,090 km, as published |
| The touches | the pictures of the climb, run back, start 0.9 m above and 3.4 m below the app's shape; the path touches it |
| MASCOT | 39 m up at the release; its resting place is 0.65 m below the shape |
| Moves at Ryugu | 3.3 km at most (2018-08-28), between two parts of the home file |
| Moves from the Sun | 145 km at the departure, 387 km where JAXA's last final file ends in 2023 |

The file is 873,156 bytes.

## OSIRIS-REx, its capsule and OSIRIS-APEX: `build_osirisrex_paths.py`

It makes `osirisrex.paths`: the craft (-64) from eight hours after the launch, 2016-09-09, to the end of its plan at Apophis, 2030-03-20; its capsule (-64090) from the release to Utah, 2023-09-24; and where Bennu
and Apophis are. `fetch` downloads 1.1 GB. The files' checksums are in `osirisrex-files.sha256`.

- **A chain of 37 solutions** of the navigation team to 2023, each used until the next begins, and never after its own last tracking, which is in its name. After that seven newer ones, by the spans of tracking in
  their labels. Between the last tracking of one and the first of the next, and after October 19, 2026, the path is a forecast and dashed.
- **The craft still flies.** When a newer solution appears in NAIF's `ORX/kernels/spk`, add it to `NEWER`, and change the event "Last tracking" and the sentences in `Descriptions/osiris-rex.json`.
- **The capsule** is the first craft in the app that lands on Earth. Its fall is NASA's simulation. The app's Earth is smooth, at sea level, so the last 5.5 minutes are moved down by 1.3 km.
- **Apophis** comes in three series, with steps of 10 minutes around its pass of Earth in 2029, which bends its way within hours.

### Result (2026-12-20)

| | |
|---|---|
| Earth | 23,592 km from the center in 2017, 3,435 km up in 2025: within 0.1% of the published |
| The touch | the craft's middle is 4.0 m above the app's shape at the touch and 3.3 m at the lowest; the arm is 3.4 m long |
| Moves beside Bennu | 1.4 km at most (2021-01-01), between two solutions; mostly some meters |
| Forecasts | up to 962 km off when the next tracking began |

The file is 772,708 bytes.

## Dawn: `build_dawn_paths.py`

It makes `dawn.paths`: Dawn (-203) from an hour after the launch, 2007-09-27, with every orbit of Vesta and Ceres, to the end of JPL's prediction, 2043-10-28; and where the two are. `fetch` asks Horizons for half a
million positions, every 2 minutes to 6 hours.

- **JPL's path is a chain of solutions,** and where one ends and the next begins somewhere else, samples on both sides must not be mixed. `slices` finds those places by Horizons' own speeds: a step that misses what the
  speeds at its ends make of it, though its neighbors do not. There the path is cut, and the earlier side eased onto the later one.
  Two steps of 2012-09-13 are too close together for that: they are spread over the days before them (`take_out_steps`, SS-036). From April 24, 2018, the samples are every 2 minutes.
- **After the last signal** JPL has a prediction for 25 years, 8,000 orbits of 27 hours. Two months of it are kept, and its last four weeks. In between the app says that Dawn is in orbit, and draws none.

### Result (2026-12-20)

| | |
|---|---|
| Mars | 542 km, as published |
| The lowest orbit of Vesta | 4.41 hours (published 4.35), 173 to 254 km above a ball of 261 km (published about 210) |
| The lowest of Ceres | 5.47 hours (5.4), 365 to 393 km up (385); in the last orbits about 30 km at the lowest (35), 27.4 hours (27) |
| Moves | 541 km at most from the Sun, in years of ion drive; 243 km from Vesta, a week after leaving; 39 km from Ceres, before the arrival |

The file is 2,519,444 bytes, the largest of all.

## The Moon: `build_moon_paths.py`, `moon_gravity.py`

One tool for the missions to the Moon, as for Mercury and Venus: `build_moon_paths.py artemis1 fetch|inspect|build|reference|check`, with `artemis1`, `chandrayaan3`, `artemis2`
and `grail`. A path is stored from Earth's center, and from the Moon's within 66,000 km of it; the app draws such a mission as seen from Earth. The Moon is where the app has
it (AstroCore's file holds it from Earth; within 0.2 km of Horizons from 1968 to 2026).

Horizons' paths of these craft are chains of the navigation teams' solutions (`Chain`, on Akatsuki's machinery): the samples are cut where one gives way to the next. A seam
under 1 km is eased within the solid path; 1 to 200 km, the hour before it is Calculated (dashed) and eased onto the next; over 200 km in a low orbit (within 10,000 km of the
center), the solution before is a drifted forecast, kept while its drift, taken to grow evenly, is under 200 km, and the rest is a hole.

| Mission | What the tool found |
|---|---|
| Artemis I | One "as flown" file; 1,868 and 1,867 km from the Moon's center at the two passes (NASA: about 81 and 80.6 miles up); 24 swings between its solutions taken out (`steady.py`); the file is 31 KB |
| Chandrayaan-3 | Vikram's burns by the path: July 15, 16, 18, 20, 25 and 31, August 5, 18, 19 and the descent from 12:13:51 UTC, 29.9 km up; touchdown 12:33:16 UTC. The two parted at about 07:10 UTC on August 17, 161 km up. The module's solutions meet up to 2,213 km apart in September and October: three holes. Seams of 30 to 160 km are crossed under gravity (`steady.py`, `mends`; `met_early` before the burn of October 9), and Vikram's landing is sampled every 10 seconds (SS-037). Vikram's last 120 s eased 0.65 km onto its site. 207 KB |
| Artemis II | 15 solutions; 12 swings, and one solution that leaves out the hand flying of April 5, taken out (`steady.py`); 8,281.9 km from the Moon's center at the far side (Horizons 8,282); 13 KB |
| GRAIL | Both craft from 1.5 hours after launch to the impacts; seams up to 1.9 km; 2.3 MB. Sampled every minute: at 5 minutes the burns looked like seams of up to 24.8 km (SS-037) |

`moon_gravity.py` follows a craft under the pull of Earth (J2 to J4), the Moon (GRAIL's field GRGM1200A from NASA's PDS, the first 1.5 MB of `gggrx_1200a_sha.tab`, to degree 50, in the
principal axes of NAIF's `moon_pa_de440_200625.bpc` with `moon_de440_250416.tf`) and the Sun, by fourth-order Runge-Kutta. `from_table` reads a row of an Apollo mission report;
the heading at the Moon is from Earth's north (see the scientific-inconsistencies list, 90), or the Moon's with `moon_north` (106). `test_moon_gravity.py` tests it; `measure_moon_method.py` writes `moon-method.json`,
summed up for the owner in `docs/superpowers/plans/2026-12-21-moon-method-results.md`.

## Apollo: `build_apollo_paths.py`

`build_apollo_paths.py MISSION build|check` (MISSION apollo8, apollo10 to apollo17) makes the Apollo paths from the table "Trajectory Parameters" of each mission report, read into
`apollo/MISSION.json` with the page and how each row was read. Between two rows a coast follows `moon_gravity` through both places (the start speed changed by at most 30 m/s, and the
arrival at most 30 m/s off the printed speed), or two halves eased together (at most 200 km apart where they are eased together near the Moon, 800 km on the way; and no coast under the Moon's lowest ground): the owner's limits of 2026-12-21. Burns are smooth
curves; the launch, the entry, the landings and the lift-offs are curves over the turning Earth or Moon, to LRO's places. A row may be shared by docked craft, taken from another
craft's path (`stateOf`), followed from another row (`followedFrom`), or be the end of a burn with no row (`burnFrom`). A misread or misprinted row is left out (`use: false`, with
`why`) or read as the evidence says (`read`); the tool prints how far the path passes from each row not used. Per mission: `siteRadiusKm`, the radius the heights at the Moon count
from (the reports do not print it; found where the report's own coasts in orbit agree best: Apollo 10 1,735.4 as Apollo 11's, Apollo 12 1,736.1, Apollo 13 and 14 1,736.3, Apollo 15 1,740.8, Apollo 16 1,738.2,
Apollo 17 1,738.0 km); `moonNorth: "moon"` where the headings at the Moon count from the Moon's own north (Apollo 16 and 17; Earth's before, inconsistency 106), or a row's own `north` (Apollo 14's lunar module rows; Apollo 10's from the undocking to the final separation); a row's own `heightsFromKm` where its heights count from elsewhere (Apollo 10's last rows at the Moon, from the mean radius then used, 1,738.09 km);
`earthHeightsFrom: "launchPad"` (Apollo 13). A burn 1,000 nautical miles out or more, or of up to 60 seconds in orbit around the Moon, has one place for its start and end, the row's at its end, or at its start with
`burnPlace: "start"` (Apollo 16's second midcourse correction, whose `fpaUsed` stands in for a misprinted angle); inconsistencies 124 and 125. A craft's `tracked` takes a stretch from a file for NASA's toolkit as Tracked (Apollo 15: NAIF's `apollo15-1.bsp`, cut at the
circularization the file does not have), with the coasts either side aimed at its ends. Earth is turned as the app turns it
(`moon_gravity.earth_turn`: precession and sidereal time, with the app's own count of UTC before 1972), not by SPICE's `IAU_EARTH`, which is 0.07 to 0.08 degrees behind: 7 to 9 km on the
ground and up to 440 km for a row on the way to the Moon (put right on 2026-12-22, SS-023). `check` compares the written file with every row (within 1 km).

| Mission | Rows used | Size | Worst row |
|---|---|---|---|
| Apollo 8 | all but one of 23 printed | 12,316 B | 0.000 km |
| Apollo 10 | all of 45 printed (three launch rows set right from Boeing's AS-505 postflight trajectory) | 26,348 B | 0.444 km |
| Apollo 11 | all but five of 36 printed | 20,800 B | 0.000 km |
| Apollo 12 | all but one of 35 printed, and the launch (4) | 26,640 B | 0.000 km |
| Apollo 13 | all of 19 printed | 9,988 B | 0.000 km |
| Apollo 14 | all but six of 32 printed, and the launch (4) | 22,844 B | 0.000 km |
| Apollo 15 | all but seven of 37 printed (five inside the tracked days), and the launch (4) | 34,524 B | 0.002 km |
| Apollo 16 | all but one of 28 printed, and the launch (4) | 30,144 B | 0.006 km |
| Apollo 17 | all of 29 printed, and the launch (4) | 32,772 B | 0.002 km |

**The way down** (`apollo_entry.py`, 2026-12-31, SS-095). Before, the capsule was followed without air, came to the sea 5 to 7 minutes too early at full speed, and slid on to its place. Now it is followed from the
entry interface through the US Standard Atmosphere of 1976 (the table agrees with the standard's own formulas to 86 km within 0.01%), with its printed weight and lift over drag. The lift turns it: upward in three parts and a little sideways,
found so that it is over the splashdown place, 24,000 feet up, when the drogues open, and is slowed by the most g printed. Then it sinks straight down on the drogues and, from 11,000 feet, the main parachutes, in the times printed.
`wayDown` in each `apollo/MISSION.json` has the numbers and where they come from. What was not printed: how the capsule rolled; the heights at which the parachutes opened, which are those they were made for; when the main parachutes of
Apollo 11, 13 and 14 opened (50 seconds after the drogues, as on the others); and when Apollo 13's drogues did (354 seconds before the splashdown, as on the others). Against the best estimate of Apollo 8's own way (its report's Table 6.9-IV) the
path is 9 km off at the most g, 3 km off at the start of the last phase, and 67 km off 50 seconds before the drogues, when the real capsule was nearly over its place already.

Apollo 12 and 14 to 17: the mission reports have no launch, so it comes from NASA's Saturn V flight evaluation reports (`otherDocuments`; the two stage separations and the insertion, 2026-12-22). A row with
`guidance` is a place and speed along the rocket's guidance axes, PACSS-13 (`guidanceAxes`, `guidance_state`): the insertion turned so is within 0.001 degrees of the place the same report prints as latitude and
longitude, for all five. `next: "vented"` is the parking orbit: gravity and one steady push from the third stage's hydrogen vent, fitted so that the stage arrives as printed (`Vented`; inconsistency 121).

Apollo 10's table counts three ways (inconsistencies 97, 109): built on the owner's "Try the Moon's north" (2026-12-22); its ascent stage's way out is JPL Horizons' from after its last burn (111). A mission's `otherDocuments` keep pages of another source that set a figure right. `keep_report_pages.py` (system Python with pypdfium2) keeps the
pages that were read in `docs/research/apollo-reports/`, and the whole reports in `private/apollo-reports/` (not in git).

## Chang'e: `build_change_paths.py`, `change_sampler.py`, `moon_orbits.py`

No tracked path of China's landers was published; times, places and orbit sizes were. `build_change_paths.py change3|change4|change5|change6 build|solve|write|check` works a path out from them
(`change/MISSION.json`: every figure, whether it was used, and its source), all of it Calculated (dashed), to the owner's limits of 2026-12-21. It goes backward: from the published
place, height and speed where the descent began, under gravity to the burn that lowered the orbit, through the orbits before it (their average height as published) to the braking. The
way out is then solved by Newton's method: the place round the orbit, the speed and the angle out of the orbit's plane that lead back to the published height, tilt and time of the
departure from Earth. Launch, braking and descent are smooth curves. Figures that were not used are checks, and are in the credits beside the path's. `solve` keeps its answer in
`.cache/`, so that `write` can make the files again without it. What stays unknown is where along its orbit the craft was between the published moments.

`change_sampler.py` has the steps that only Chang'e 5 and 6 took, with three craft each: the parting, the orbits before the landing, the ascent stage's lift-off and four burns, the
orbiter's way to the docking, the wait, the two burns for home, and the capsule's skip through the air. Its slow steps are kept in `.cache/MISSION-steps.pickle`, each until one of its own
inputs changes. What Chang'e 6 did not publish is Chang'e 5's, or is set so that what it did publish comes out: the table in `CHANGE6-CREDITS.md` says which.

Earth is turned as for Apollo, by `moon_gravity.earth_turn`.

Where every page and paper came from, with its SHA-256, is in `docs/research/change-sources.md`; the files themselves belong to their publishers and are not in git.

`moon_orbits.py` follows several craft at once with the forces of `moon_gravity.py`, about 20 times faster (Adams' method, one sum of the field per step); `test_moon_orbits.py`
holds it to within 20 m of the original.

## Mercury and Venus: `build_inner_paths.py`

One tool for the five missions to the inner planets, with the mission as its first word: `build_inner_paths.py mariner2 fetch` and so on. It writes `MISSION.paths` and `MISSION-CREDITS.md`
for each, and uses the helpers of `small_worlds.py`; Venus and Mercury are where the app has them.

### Mariner 2

JPL Horizons, object -2: one path, John D. Anderson's fit to the Doppler tracking of the Venus encounter, integrated back to the course correction and on to Earth. The course correction is an
instantaneous burn of 467.5 m/s at 1962-09-05 00:00 TDB, so no series is sampled across it. Solid over the eight days of the flyby, dashed (Calculated) before and after.

| | |
|---|---|
| Venus | 34,897 km above a ball of 6,051.8 km at 19:54:37 UTC; NASA has 34,773 and 34,854 km at 19:59:28 UT |
| The file | 5,308 bytes; within 0.2 km of Horizons near Venus and 5 km in the cruise |

### MESSENGER

NAIF's MESSENGER archive: the navigation team's (KinetX) final reconstruction of the whole mission, `msgr_040803_150430_150430_od431sc_2.bsp`, read from the center of Earth, Venus or
Mercury in each window and from the Sun between them. The laser altimeter team's own path of the last year (`msgr_140501_150429_recon_gsfc_1.bsp`) is only compared: 2.95 km at most.
Solid to the last tracking, 19:24 UTC on 2015-04-30; dashed (Predicted) for the two minutes to the impact the team worked out.

Four years of orbits of 12 hours, then 8, came to 5.9 MB fitted by halving. This tool fits each piece as long as it can go instead (`longest`): 3.8 MB, at the same 1 km near the
planets (a looser fit would not help: at 2 km the file is only 5% smaller, as a piece's error grows as about the 11th power of its length). The pieces are of degree 10, as everywhere.

| | |
|---|---|
| Earth, 2005-08-02 | 2,336 km above a ball of 6,378.1 km at 19:13:08 UTC; NASA has 2,347 km |
| Venus, 2006-10-24 and 2007-06-05 | 2,987 and 338 km; NASA has 2,990 and about 337 km |
| Mercury, 2008-01-14, 2008-10-06 and 2009-09-29 | 201.4, 199.2 and 227.5 km; Horizons' notes have 200.6 km, NASA about 200 and 228 km |
| The impact | 54.44° N, 149.98° W, 0.9 km under a ball of 2,439.7 km; NASA has 54.4° N, 149.9° W |
| The file | 3,832,552 bytes, 13,125 pieces; within 0.81 km of the source near the planets and 3.7 km in the cruise |

### Magellan

NAIF's Magellan archive has no path of the cruise and is not in Horizons (-18 there is LCROSS). The cruise is **worked out**: an ellipse round the Sun alone from Earth at 01:06 UTC on
1989-05-05, when Atlantis set Magellan free, to the center of Venus at the insertion, 17:00 UTC on 1990-08-10, going round 580 degrees (NASA: 1.5 times round the Sun). It leaves Earth at
2.70 km/s and reaches Venus at 4.45 km/s, and it stops 20,000 km from Venus, 75 minutes before the insertion. From there to the first tracked orbit, six days later, Magellan is in orbit, orbit
not drawn.

Around Venus: the navigation team's files of 1990 to 1994 (`MGN/kernels/spk/nav/`, made into SPICE files in 1996), with JPL's work of 2006 on the gravity data for the first cycle
(`jplgrav_2006/mgn_cycle1_grav.bsp`), which is within 3.9 km of the team's and fills the holes in its tapes of late 1990. Kept: the days before the first cycle (`PRECYCL1.BSP`), the first
cycle (to 1991-05-16), the aerobraking (`AEROBRAK.BSP`) and the last weeks (`CYCLE6.BSP` from 1994-08-30); the years between are holes. `magellan inspect` prints each file's parts and holes.

The files are a string of orbits, each worked out from the tracking and then carried on as a forecast until the next. Most meet within 0.5 km, but in the aerobraking and the last two days
some forecasts had drifted, by up to 12,765 km. Where a part ends more than 50 km from the next, it is kept only until its drift, taken to grow evenly from nothing at its start, reaches 50 km,
and the rest is a hole: 10 minutes, 13 hours and 5 days in the aerobraking, 1 to 5 hours in the last two days. Smaller seams are joined (at most 45 km, faded over at least two hours). The
last forecast, from 1994-10-12 10:46 to the loss of contact, is dashed (Predicted), as a path cannot end in a hole.

| | |
|---|---|
| The first orbit | 3.26 hours on 1990-08-17; Wikipedia has 3.26 hours |
| The aerobraking | from 3.22 hours on 1993-05-27 to 1.58 hours on 1993-08-10 (a far point of 8,467 km brought down to 540 km) |
| The end | 150 km above a ball of 6,051.8 km at 10:05:01 UTC on 1994-10-13, a second after the loss of contact |
| The file | 1,794,684 bytes, 6,146 pieces; within 2.3 km of the source around Venus and 4.4 km in the cruise |

### Akatsuki

JPL Horizons, object -5: the ISAS, JAXA and JPL navigation team's reconstruction to 2024-04-26 (solid), then JAXA's preliminary solution and prediction (dashed). Sampled every 2
minutes near Earth and at the pass of 2010, every hour around the Sun, and every 5 minutes around Venus from 2015, with speeds. Horizons' path is a chain of the team's solutions:
where one ends and the next begins elsewhere (up to 118 km apart around Venus, 576 km around the Sun) the samples are cut (`Sliced`, as in the Dawn tool) and the pieces
joined. From 22:40 UTC on 2025-07-30 Horizons puts the craft 456 million km from Venus, so the path ends at 21:00 TDB that day.

| | |
|---|---|
| Venus, 2010-12-07 | 550.5 km above a ball of 6,051.8 km at 00:00:11 UTC; Wikipedia has 550 km |
| The first orbit | 13.59 days from 2015-12-07; Wikipedia has 13 days 14 hours. Then 10.4 to 11.2 days from 2015-12-20 |
| The file | 777,940 bytes, 2,664 pieces; within 0.55 km of Horizons around Venus where no join reaches, 8.6 km where one does |

### BepiColombo: MPO and Mio

**MPO**: JPL Horizons, object -121 (ESA's `bc_mpo_fcp_00253_20181020_20270411_v02`), "data fit through 2026-Dec-14, prediction thereafter": solid to then, dashed to 2027-04-10.
Sampled every 2 minutes near Earth at the start and for four days either side of each of the nine flybys, every hour around the Sun, and every 2 minutes at Mercury from 2026-10-10;
cut where ESA's solutions meet and joined, as Akatsuki's. **Mio**: ESA's forecast `bc_mmo_jlp_20261209_20271210_v01.bsp`, made in May 2026; it has Mio on the orbit MPO
was on at the separation, but 93 minutes off along it, so it is read 93.03 minutes later (`BepiColombo.shift`), and the last 14 km are eased over an hour. Mio rides on MPO until then.

The step of each cut piece is taken over its whole span (`Slice`): taken from its first two samples it was off by 1e-8, which over 13,000 hourly samples put MPO 33 km off.

| | |
|---|---|
| The nine flybys | Earth 12,686 km (Wikipedia 12,700); Venus 10,722 and 553 km (10,720 and 552); Mercury 200, 199, 236, 164, 37,626 and 296 km (199, 200, 236, 165, 37,626 and 295) |
| Mio | 5,387 km from MPO where ESA's forecast begins; 14.1 km read 93.03 minutes later |
| The file | 1,397,864 bytes: MPO 1,822 pieces, Mio 2,965; within 0.35 km of Horizons at Mercury, 0.96 km at Venus, 3.0 km around the Sun where no join reaches |

## Mariner 4, Viking, Venera and Vega: `build_early_paths.py`, `sun_gravity.py`

`build_early_paths.py MISSION fetch|build|reference|check` (several may follow each other in one run), for `mariner4`, `viking1`, `viking2`, `venera7`, `venera9`, `venera10`, `venera13`, `venera14`, `vega1` and `vega2`. `sun_gravity.py` follows a craft under the pull of the Sun, the planets
and the Moon; `test_sun_gravity.py` tests it, and `measure_sun_method.py` measures it on eight craft with known paths (`sun-method.json`). The sources, and why these: `docs/research/2026-12-23-early-planets-sources.md`.

**Mariner 4**: from the states and orbits printed in JPL TR 32-881, joined at the course correction. Solid from July 11 to 19, 1965, dashed elsewhere.

**Viking**: the orbits are NAIF's `vo1_rcon.bsp` and `vo2_rcon.bsp`. The cruise, the burn into orbit and the landers' way down are worked out from JPL Publication 78-38. A file is a string of orbits, and most were
carried on past a trim, or begun before it, by hours. Where two are over 15 km apart (`Viking.seams`), the tool looks for the place where they cross and changes over there. A build with its references takes about 4 minutes.

**Vega**: past Venus from Table 3 of TDA 42-93, its "plane of sky" counted from the north of the Earth's equator of 1950; at the comet NAIF's file, moved with the comet to where Horizons has it; between them and after them
followed under gravity, with the burns on their published days. The two course corrections before Venus are on days on which small ones are enough. The balloons go through the places in NASA's archive. Halley's track is in `vega1.paths`
only, and serves both. A build takes about half a minute, and `vega2 check` needs `vega1.paths`.

### Result (2026-12-24, Vega)

| | |
|---|---|
| Venus | 39,117 and 24,484 km up, at 02:27:42 and 02:37:41 (aimed at, by the report's text: 45,200 and 30,500 km from the center; here 45,169 and 30,536) |
| Halley's Comet | 8,886 km at 79.2 km/s and 8,065 km at 76.8 km/s ("Beyond Earth": 8,889, 79.2, 8,030 and 76.8) |
| The burns after Venus | 190 and 28 m/s; 298 and 1.4 (TDA 42-87: the second about 18, and none) |
| Distance from the Sun by two Russian files | Vega 2 within 19,000 km (8 dates, July 1985 to June 1986); Vega 1 within 215,000 km on 10 dates before the comet, and 4,000 on 3 after it; not used |
| The balloons | 61 and 57 places; 10,418 and 9,987 km in 41.7 hours, 69.3 and 66.5 m/s (published means 69 and 66) |

### Result (2026-12-23)

| | |
|---|---|
| Mariner 4 at Mars | 13,201.0 km from the center at 01:00:58.1 (the report: 13,201); around the Sun within 0.11% of the report's Table 3, which was not used |
| Mariner 4 on 1965-10-01 | 307,501,079 km from Earth (JPL TM 33-265: 307,415,414), 233,419,422 from the Sun (233,262,008); not used |
| The burns into orbit | Viking 2: 1,102.1 m/s (published 1,100.8), not put in; Viking 1: 1,096.2 (1,097.3), which helped to choose the orbit after it |
| The printed orbits of Table 4, followed to Mars | Viking 1 passes at 14,800 km at 16:45 (JPL's forecast: 5,200 at 16:28), Viking 2 at 16,700 km at 12:32 (10,600 at 12:18) |
| Where the tracked orbits are joined | 8 of the 12 times at which the report has an engine firing, July to September 1976, within 5 minutes; not used |
| The burns that let the landers fall | 159.3 m/s (156.3) and 165.9 (156.1) |
| The orbits on NSSDC's dates | 24.66 h and 1,511 km (24.66, 1,513); 298 km on 1977-03-13 (300); Viking 2: 27.32 h, 1,497 km, 55.2 degrees (27.3, 1,499, 55.2), then 74.9 degrees (75), 775 km and 80.1 (778, 80), 23.98 h and 297 km (24, 300) |
| The landers' places | within 60 and 40 m of NAIF's, counted from today's zero of longitude, which is laid by Viking 1's lander: its longitude is no check |
| The files | 5,600 bytes, 1,435,532 and 1,092,432 |

## On their way: `build_onway_paths.py`, `build_clipper_paths.py`

`build_onway_paths.py MISSION fetch|build|reference|check` for `juice`, `lucy`, `psyche`, `dart` (with LICIACube) and `hera` (after `dart`, whose Didymos it uses); `build_clipper_paths.py fetch|build|passes|reference|check` for
Europa Clipper. All from JPL Horizons, which takes one request at a time: two at once are refused.

- **Solid to the last tracking, dashed after it.** Horizons' notes say how far the tracking goes. `fetch` stops when the notes have changed. **So before each release, run it for Clipper, JUICE, Lucy, Psyche and Hera**; the top of
  `build_onway_paths.py` says what to change then, and that the old files in `.cache/` go first.
- **Near a world the path is counted from that world**, and the world has a track of its own where the craft's navigators have it. So a pass is as high as they say.
- **Europa Clipper at Jupiter** is the plan made before the launch. Europa, Ganymede and Callisto have a track for every pass within 100,000 km.
- **DART's last five minutes.** JPL's last solution covers only the last 48 seconds. It comes in 1.3 degrees beside the one before it and begins 7.6 km off it, which would have taken a push of 140 m/s. LICIACube's path, 15 days
  after they parted, agrees with the earlier one to 0.01 degrees. So the earlier one is flown straight on (`Dart.straight_on`), and of the last only the place and the second of the impact are used.

### Result (2027-01-01)

| | |
|---|---|
| Europa Clipper | Mars 885 km up (published 884), Earth 3,225 (3,228); 53 passes of Europa by the plan, the lowest at 23.9 km, 8 of Ganymede and 9 of Callisto |
| DART | the earlier solution ends 1.95 km from the impact, 0.17 km of it sideways; after the change no place of the last 10 minutes is over 4 m off a straight line |
| The files | Clipper 426,396 bytes, JUICE 43,852, Lucy 328,032, Psyche 116,860, DART 147,536, Hera 76,272, with Deimos for five days |

## Giotto: `build_giotto_paths.py`

`build_giotto_paths.py fetch|build|reference|check`. Two parts of ESA's tracking are public, and solid here: NAIF's file of twelve days around Halley's Comet, and one state at Comet Grigg-Skjellerup. The years between are worked
out with `sun_gravity.py`, as for the early missions: the published passes are its fixed points, and at each course correction the speed changes by the least that makes the ends meet.

- **The comets** are where Horizons has them, and the tracked parts are moved with them, so that the distances of the passes are the published ones.
- **The days of two burns are guesses**: the one in the spring of 1990, and the one that sends Giotto back to Earth, which was really three burns between March 17 and April 2, 1986.

### Result (2027-01-01)

| | |
|---|---|
| Halley's Comet | 596 km (ESA's camera team); NAIF's file alone has 629, and was moved by 163 km |
| Comet Grigg-Skjellerup | 200 km ("100 to 200"); ESOC's state was 350 km from where Horizons has the comet, and was moved by 522 km |
| Earth, 1990 | 22,730 km up, as published; the year after it has 411.5 days (ESA: 411.3) |
| Burns, not put in | 64 m/s on August 26, 1985; 107 m/s in March 1986 (planned: about 110); 21 m/s in the spring of 1990; 1.4 m/s in May 1992 |
| The departure | 3.35 km/s, in a plane 0.1 degrees from Kourou |
| The file | 20,792 bytes |
