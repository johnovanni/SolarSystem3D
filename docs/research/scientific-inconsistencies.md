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

## Cassini and Huygens

Added 2026-12-17 (stage 3B). Sources and links are in `src/SolarSystem3D.Core/Data/Embedded/Missions/CASSINI-CREDITS.md` ("Event sources" and "Where
sources disagree") and `docs/research/2026-12-17-cassini-huygens-sources.md` (section 7). Items 23 to 25 are the app's path against a published height;
items 26 to 37 are the sources against each other. Two smaller ones are left out: Venus 284 km against 283.8 km (rounding), and the parachute's start,
09:10:20.999 against 09:10:20.828 (0.17 s).

| # | What disagrees | Why it is interesting | Status |
|---|---|---|---|
| 23 | **How high Cassini passed over Saturn on arrival.** NASA's guide to the arrival has 19,980 km "from Saturn's cloud tops". The app's path is 20,544 km above Saturn's 1-bar level there, 2.8% more. | NASA's figure fits a height above Saturn's radius at the equator, 60,268 km. Cassini was at 16° N, where flattened Saturn is lower, so the height above the cloud tops below it is larger. The plan made before arrival (MISSION.CAT) had 18,000 km. | Explained; the message gives the path's 20,500 km, disclosed in the credits |
| 24 | **How high Cassini passed on its first dive inside the rings.** JPL has "about 3,000 km" from the cloud tops; the path's least height above the 1-bar level is 2,947.8 km, 1.7% less. | A round figure in a news release. The least height (09:02:43) and the closest distance from Saturn's center (09:03:35) are almost a minute apart, because Saturn is flattened. | Explained; the message gives the path's 2,950 km, disclosed in the credits |
| 25 | **How high Cassini passed over Enceladus on July 14, 2005 (E2).** JPL has 175 km. The path is 166 km above Enceladus's IAU shape (165.7 km in the app, 166.2 km in NASA's file, 168.4 km in JPL Horizons above a mean radius), 5.3% less. | The largest gap between the app's path and a published flyby height. Enceladus is small and not round, so the shape used matters, but no shape we tried gives 175 km. Our guess, not confirmed: it was the planned height. | Open; the message gives the path's 166 km, disclosed in the credits |
| 26 | **When Cassini was launched.** NASA has 08:43 UTC (4:43 a.m. EDT); NASA's Planetary Data System (MISSION.CAT) has 08:55 UTC. | Twelve minutes between two NASA sources. | Open; the app uses 08:43, disclosed in the credits |
| 27 | **How high Cassini passed over Earth.** 1,171 km (JPL, after the flyby), 1,175 km (MISSION.CAT), 1,166 km (the target before it, a search result only). The path is 1,175.2 km above Earth's ellipsoid. | 1,171 km is the height above Earth's radius at the equator; the target and the result differ by 5 km. | Explained in part; the message keeps 1,171 km, 0.4% from the path |
| 28 | **How far Cassini passed from the asteroid Masursky.** About 1.5 million km at 09:58 UTC (NASA, quoted in a search result; Horizons has 1.495 million); 1,634,000 km "near closest approach" (MISSION.CAT); "1.6 million km" (NASA Photojournal). | The 1.6 million km is where the pictures were taken, hours before the closest pass. The MISSION.CAT figure is not explained. | Open; the app leaves Masursky out |
| 29 | **When Cassini passed Jupiter.** 10:05 UTC (NASA, 2010); "2:12 a.m." in JPL's release of December 30, 2000 (time zone not seen) and 10:12 GMT (Spaceflight Now). The path's closest is 10:04:22. | Seven minutes; the 10:12 may be the time the signal reached Earth, or a planned time. | Open; disclosed in the credits |
| 30 | **When and how high Cassini first passed Titan (Ta).** NASA has 15:30 UTC on October 26, 2004 and 1,174 km, and so does the path. ESA has "03:30 UT, 27 October 2004" and about 1,200 km. | ESA's time is exactly 12 hours off, which looks like a.m. and p.m. confused; its 1,200 km is the planned height. | Explained in part; the app uses NASA's, disclosed in the credits |
| 31 | **How high Huygens entered Titan's atmosphere.** The nominal hand-off is 1,270 km at 09:05:56 (the Huygens team, ESA). The team's reconstructed table starts at 1,247.7 km at 09:05:52.5. | 22 km apart, within the table's own 1-sigma error of 30.7 km. | Explained; the app uses the reconstruction, disclosed in the credits |
| 32 | **How high the second phase of Huygens' descent began.** ESA has about 145 km. The reconstruction has 154.8 km at T0, and its descent table starts at 146.4 km, 64 s later. | ESA's figure seems to be the height when the main parachute was fully out, not when the sequence began. | Explained in part |
| 33 | **When Huygens touched down.** 11:38:10.77 UTC (the reconstruction; Kazeminejad and others 2007) and 11:38:11 (ESA). ESA's timeline from before the landing had "around 11:30" and 11:27; JPL Horizons' prediction for Huygens touches down at about 11:24:20. | The prediction, still served by Horizons, lands 14 minutes early: the real descent took longer than planned. | Explained; the app uses the reconstruction, disclosed in the credits |
| 34 | **Where Huygens landed.** 10.2507° S, 192.3247° W in the 2007 reconstruction, and 10.3° S in JPL's 2005 caption; 10.573° S, 192.335° W in Atkinson, Kazeminejad and Lebreton (2011). | About 14 km apart on the ground, though the probe never moved: Titan's pole was measured again by Cassini's radar after 2007, which moved the map's grid 0.3° south. Our own rotation of the 2007 place onto today's pole gives 10.571° S. | Explained; the app uses 2011's, disclosed in the credits |
| 35 | **Huygens' heights during the descent.** The reconstruction's own notes say that it "is not coherent with the altitude profile retrieved from the Huygens radar altimeter". | Most likely the heights were worked out from the probe's pressure and temperature readings, while the radar measured the ground directly (our reading, not stated there). A revised version (2010) exists at ESA but now needs a login, so we could not compare it. | Open; disclosed in the credits and the Accuracy line |
| 36 | **The date Huygens separated.** December 25, 2004 at 02:00 UTC (ESA); "24 December 2004" (MISSION.CAT). | 02:00 UTC on the 25th was the evening of the 24th in the United States. | Explained |
| 37 | **How high Cassini was when it entered Saturn's atmosphere.** About 1,915 km above the "estimated cloud tops" (JPL, quoted in a search result) and about 1,900 km (JPL, October 2017). | Rounding, most likely; both are JPL's. | Explained in part |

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
