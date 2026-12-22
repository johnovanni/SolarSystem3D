# Paths of Chang'e 3: sources and credits

`change3.paths` is made by `tools/missions/build_change_paths.py change3` from `tools/missions/change/change3.json`, and the tool also writes this page down to the event sources.
Dates are UTC; China's own pages give Beijing time, eight hours ahead.

**All of it is worked out (dashed).** No tracked path of it was published. What was published are times, places and orbit sizes, below. The path is followed under gravity alone
(the Moon as GRAIL measured it, Earth and the Sun) from one published moment to the next, backward from the descent, with the speeds that were not published solved for so that it
meets them. **Where along its orbit round the Moon it was between those moments is not known.**

**Chang'e 3** (here -33000), the lander with the rover Yutu (Jade Rabbit) on it, from the lift-off at Xichang on December 1, 2013, UTC, to its landing on December 14. Yutu's drive is not drawn.

## What was published, and what was used

| Figure | Value | Used | Source |
|---|---|---|---|
| Launch | 2013-12-02 01:30 Beijing time | yes | Zhang 2014, p. 382 |
| Launch pad | Xichang, pad 2: 28.2455 N, 102.0267 E | yes | Wikipedia |
| On the way to the Moon | 19 minutes after the launch, on an orbit from 210 km to about 368,000 km | the time and 210 km | China Space log |
| Its tilt to Earth's equator | 28.5 degrees | yes | eoPortal (which gives 210.3 x 389,109 km) |
| Course corrections | December 2, 15:50 and December 3, 16:20 Beijing time | no: their sizes are not published | Zhang 2014, p. 382 |
| Braking at the Moon | December 6, 17:47 Beijing time; engine off at 17:53, after 361 seconds | yes | Zhang 2014, p. 382; Xinhua 2013-12-06 and China Space log for the end |
| First orbit | about 100 km up, round | yes, the height | Zhang 2014, p. 382 |
| Orbit lowered | December 10, 21:20 Beijing time, to 100 x 15 km | the time | Zhang 2014, p. 382 |
| Descent's start | December 14, 20:59:52 Beijing time, at 28.9989 N, 19.0464 W, 14.8 km up, 1,695.7 m/s | yes, the height counted from the landing site's ground | Zhang 2014, p. 382 |
| Landing | 21:11:17 Beijing time | yes | Zhang 2014, p. 382 |
| Landing place | 44.1214 N, 19.5117 W, 2,630 m below the mean radius, within 9 m | yes | LRO |

Sources:

- **Zhang 2014**: Zhang Honghua and others, Guidance, navigation and control for Chang'E-3 powered descent (in Chinese), Scientia Sinica Technologica 44 (2014), 377-384, https://www.sciengine.com/parse/pdf/1674-7259/ooaRPAnHkimja7JAF.pdf
- **China Space log**: China Aerospace Science and Technology Corporation's log of the flight (in Chinese), http://zhuanti.spacechina.com/n561816/n562380/n563524/c604407/content.html
- **Xinhua 2013-12-06**: Xinhua, Chang'e-3 enters lunar orbit, https://web.archive.org/web/20131207030850/http://news.xinhuanet.com/english/china/2013-12/06/c_132947629.htm
- **eoPortal**: ESA's eoPortal, Chang'e-3, https://www.eoportal.org/satellite-missions/chang-e-3
- **LRO**: NASA's Lunar Reconnaissance Orbiter Camera: table ANTHROPOGENIC_OBJECTS, https://pds.lroc.im-ldi.com/data/LRO-L-LROC-5-RDR-V1.0/LROLRC_2001/EXTRAS/SHAPEFILE/ANTHROPOGENIC_OBJECTS/ANTHROPOGENIC_OBJECTS_180.ZIP ; pictures at https://lroc.im-ldi.com/images/811
- **Wikipedia**: Chang'e 3 and Xichang Satellite Launch Center, for the launch pad's place only, https://en.wikipedia.org/wiki/Chang%27e_3

The whole files are kept outside git, as they are not free to copy: `docs/research/change-sources.md` lists each one's address, size, date and SHA-256.

## The path beside the published figures

"Fed in" figures were used to make the path, and only show that it does as asked. The others are checks.

| Craft | When, UTC | What | Published | The path's | Fed in | Source |
|---|---|---|---|---|---|---|
| Chang'e 3 | 2013-12-06 09:56:00 | The first orbit | 100 x 100 km, by design | 87.6 x 109.0 km, tilt 89.7, 118 min | yes | Zhang 2014, p. 382 |
| Chang'e 3 | 2013-12-10 13:25:00 | The orbit after it was lowered | 15 x 100 km | 15.5 x 99.3 km, tilt 90.6, 114 min | its low end, as the height where the descent began | Zhang 2014, p. 382 |
| Chang'e 3 | | The launch pad's distance from the plane of the way out | 0 degrees | 0.1 degrees | no | where the pad is |
| Chang'e 3 | | How far out of the orbit's plane it came in | about 0 degrees (the braking was nearly all along the orbit) | 0.3 degrees | no | reasoned |

Heights are above a ball of 1,737.4 km, the Moon's mean radius, as the app draws it.

## How each part was made

| Craft | From | To | How |
|---|---|---|---|
| Chang'e 3 | Lift-off | On the way to the Moon | the launch: from the pad, smooth and over the turning Earth |
| Chang'e 3 | On the way to the Moon | The braking begins | solved: under gravity alone from the published departure to the published arrival |
| Chang'e 3 | The braking begins | In orbit round the Moon | the braking: smooth from the way out to the orbit |
| Chang'e 3 | In orbit round the Moon | The orbit lowered | followed back from the next burn, under gravity alone; its speed there solved |
| Chang'e 3 | The orbit lowered | The descent begins | followed back from the descent's start, under gravity alone |
| Chang'e 3 | The descent begins | Landing | the way down: smooth and over the turning Moon, to the landing place |

**The speed at the descent's start** is taken against the stars: followed back so for four days, the craft comes to the 15 x 100 km published for the orbit before; taken over the ground, to nearly the same.
**Two ways out** from Earth meet the published height, tilt and time. In one the launch pad is 35 degrees from the way out's plane, which cannot be; in the one used it is in it.
**The first orbit** has the craft where it was caught and where it was lowered at the published times. A round orbit at exactly 100 km would not: the path is within 13 km of it in height.

## Event sources

Read on 2026-12-22. Times are UTC. This part is kept by hand. The names are those of the sources above.

| Event | In the app | Page |
|---|---|---|
| Launch | 2013-12-01 17:30:01 | 01:30 Beijing time on December 2: Zhang 2014, p. 382, and Xinhua. The event is a second after the start of the path. The Long March 3B and the goddess: eoPortal. |
| Into orbit | 2013-12-06 09:47 | Braking begins 17:47 Beijing time, for 361 seconds, into an orbit about 100 km high: Zhang 2014, p. 382; Xinhua 2013-12-06; the China Space log. |
| A lower orbit | 2013-12-10 13:20 | 21:20 Beijing time, to a lowest height of about 15 km: Zhang 2014, p. 382. Behind the Moon as seen from Earth: Baidu Baike's page on Chang'e 3 (in Chinese), and the path. |
| The way down | 2013-12-14 12:59:52 | 20:59:52 Beijing time, 14.8 km up: Zhang 2014, p. 382. Eleven minutes: from there to the landing. Finding a clear spot by itself from a hover: eoPortal. |
| Landing | 2013-12-14 13:11:17 | 21:11:17 Beijing time: Zhang 2014, p. 382. The first soft landing since Luna 24 in 1976: eoPortal. The place is LRO's. |
| Yutu drives off | 2013-12-14 20:35 | 04:35 Beijing time on December 15: the China Space log. |
