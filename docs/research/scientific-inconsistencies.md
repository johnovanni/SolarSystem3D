# Scientific inconsistencies: SolarSystem3D

A running list of places where published sources disagree with each other, or the app disagrees with them. They are worth looking into
later, not only faults to fix. Started on 2026-12-15 with the Voyager missions (stage 2).

Status: **open** (not resolved), **explained** (we know why), **disclosed** (the app or its credits say so), **fixed**.

Sources and links for items 1 to 9 are in `src/SolarSystem3D.Core/Data/Embedded/Missions/CREDITS.md`.

## The Voyagers

| # | What disagrees | Why it is interesting | Status |
|---|---|---|---|
| 1 | **How high the Voyagers passed over Saturn.** NASA's fact sheet has 64,200 km (Voyager 1) and 41,000 km (Voyager 2) above the cloud tops. NASA's own mission pages have 126,000 and 101,000 km. The app has 126,295 and 101,155 km. | The fact sheet's numbers look as if Saturn's radius was taken off twice: 184,300 - 2 x 60,330 = 63,640, and 161,000 - 2 x 60,330 = 40,340. That is our guess; nobody at NASA has confirmed it. | Open; disclosed in the credits |
| 2 | **How high Voyager 2 passed over Neptune.** NASA pages have 4,800, 4,950, 5,000 and 5,485 km. The app has 4,881 km. | 5,485 km does not fit the published distance from the center (29,240 km), which leaves at most 4,900 km above the pole. Some of the spread may come from using the radius at the equator for a pass near the pole. | Open; disclosed in the credits |
| 3 | **Voyager 2's distance from Jupiter.** A NASA history article has 350,000 miles (563,000 km) from the cloud tops; the fact sheet has 650,180 km. The app has 650,292 km. | The article's number does not fit the published distance from the center. | Open; disclosed in the credits |
| 4 | **Voyager 2's distance from Miranda.** NASA's planetary archive (PDS) has 29,000 km; NASA's Voyager 2 page has 28,260 km. The app has 28,242 km. | The archive's number looks rounded. | Explained; disclosed in the credits |
| 5 | **The day Voyager 2 reached interstellar space.** NASA announced November 5, 2018. JPL Horizons has November 15, and the list of dates on NASA's Voyager 2 page has November 25. | One event with three dates from one agency. The app uses the announcement. | Open; disclosed in the credits |
| 6 | **How big Earth is in the Pale Blue Dot photo, and from how far.** One NASA page has about one pixel; JPL's caption has 0.12 pixel. JPL's caption also has 6.4 billion km from Earth; the app has 6.055 billion. | The distance may be rounded up from miles ("more than 4 billion miles"). The other NASA page has 6 billion km from the Sun, which fits the app. | Open; disclosed in the credits |
| 7 | **Flyby times that look one minute late.** A NASA table calls its times UTC, but they are Ephemeris Time, which was 50 to 56 seconds ahead. NASA's Voyager 2 page also has 01:21 for Saturn, where the archive and the app have 03:24. | The first is easy to copy without noticing. Read the right way, the times agree with the app within about 5 seconds. The 01:21 is not explained. | First part explained, second part open |
| 8 | **Where Triton was.** The app uses JPL's newer solution for Neptune's moons (NEP098). Voyager 2's path was made with the older one (NEP097). From July to October 1989 they put Triton 39 to 159 km apart, and 63 km at the closest pass. | The app's closest distance from Triton's center is 39,734 km, NASA's file by itself gives 39,783, and the archive has 39,790. | Explained; disclosed in the credits |
| 9 | **Two tracked paths of Voyager 2 that don't meet.** On 1989-10-01 JPL's Neptune file and its file for the years after are 280 km apart. Elsewhere JPL's rough design path and the tracked files are 500 to 65,000 km apart. | Both files on that day are fitted to tracking. 280 km out of 4.5 billion is very little, but much more than either claims near a planet. | Open; disclosed in the results and the README |

## The Mars landers

Sources are in `src/SolarSystem3D.Core/Data/Embedded/Missions/MARS-CREDITS.md`.

| # | What disagrees | Why it is interesting | Status |
|---|---|---|---|
| 16 | **Where Perseverance landed.** JPL Horizons' path ends about 15 km from the published landing place. NASA's archive (NAIF) has the real landing. | Horizons seems to hold a planned landing, not the flown one, though its notes say "fit to tracking data". Both are from JPL. | Explained in part; the app uses the archive |
| 17 | **Where Pathfinder stands.** JPL's path has it at 326.48 degrees east, today's maps at 326.75, 15 km apart on the ground. | The zero meridian of Mars was moved by 0.27 degrees between two editions of the map grid. The lander has not moved. | Explained; disclosed in the credits |
| 18 | **When Phoenix touched down.** NASA's mission page has 23:38:38 UTC. The time of its signal on Earth, less the travel time, and NASA's descent file both give 23:38:24. | Fourteen seconds between two NASA sources. The app uses 23:38:24. | Open; disclosed in the credits |
| 19 | **Where Tianwen-1 was on the way to Mars.** JPL Horizons' copy of the volunteers' path is 516 km from the position that the probe itself radioed home on February 7, 2021. | The copy was last revised in November 2020, so its end is a forecast, and it misses a course correction. | Explained; drawn dashed, and disclosed |
| 20 | **How long Zhurong's lander took to come down.** Huang and others (2021) have 537 seconds from entry to touchdown; Wei and others (2022) have 510. | Two papers about one flight. 537 seconds fits the announced time, 7:18 a.m. in Beijing; 510 would be 7:17. | Open; the app uses 537, disclosed in the credits |
| 21 | **Ingenuity's first flight.** JPL has 07:34 UTC on April 19, 2021. Wikipedia's page on Perseverance has 07:15, which is the time that was planned. | A planned time that stayed on a page after the event. | Explained; disclosed in the credits |
| 22 | **Curiosity's short climb during its descent.** It rose 0.5 km in NASA's file and rises 1.3 km in the app. | The app's Mars is smooth, and the real ground at Gale Crater is 5 km lower. The path is lifted to end on the app's ground, and that adds to the climb. | Explained; disclosed in the credits |

## Moons

| # | What disagrees | Why it is interesting | Status |
|---|---|---|---|
| 10 | **S/2023 S 38, a small moon of Saturn.** JPL's table of mean elements has a period of 546 days and a very stretched orbit (eccentricity 0.909). JPL Horizons has 1,212 days and 0.36. | Two of JPL's own products. The table is probably wrong for this moon. | Open (SS-010) |
| 11 | **Setebos, a moon of Uranus.** JPL's table says that its orbit turns once in 48 years, both ways of turning. Horizons shows about 1,100 and 2,100 years. | The same kind of mismatch; it makes the app's Setebos drift. | Open (SS-010) |
| 12 | **S/2023 S 28, a small moon of Saturn.** JPL's table has 1,047 days, Horizons 1,164. | Perhaps the same cause as item 10. | Open (SS-010) |
| 13 | **Outer moons that go round backward.** The app turns the long axis of these orbits the wrong way, so many drift from JPL's places (Carme by about 7 degrees a year). In all 36 that were sampled, Horizons has the axis turning the other way. | This one is the app's fault, not the sources'. | Open (SS-009) |

## The planets' pictures

| # | What disagrees | Why it is interesting | Status |
|---|---|---|---|
| 14 | **How bright Uranus is, Voyager 2 in 1986 against Hubble in 2015.** From 22 to 32 degrees south, Voyager's green is 7% and its blue 10% fainter than Hubble's nearest filters. After one factor for each color the two agree within 0.7% at every latitude. | The filters, the angle to the Sun (14 degrees against about 1) and the calibrations all differ, so 7 to 10% is no surprise. That the shape over latitude agrees so well after 29 years is. | Explained in part; disclosed in the map credits |
| 15 | **Uranus's two poles.** In Voyager's photos the south pole, in summer in 1986, is 10% brighter in green than the middle latitudes. In Hubble's 2026 map the north pole, near its summer, is 12% brighter in green and 75% in red. | The bright hood seems to form in summer at whichever pole faces the Sun. Voyager had no filter for the same red, so the two cannot be compared there. The app's one map shows poles from 40 years apart. | Open; disclosed in the map credits |
