# Paths of Chang'e 4: sources and credits

`change4.paths` is made by `tools/missions/build_change_paths.py change4` from `tools/missions/change/change4.json`, and the tool also writes this page down to the event sources.
Dates are UTC; China's own pages give Beijing time, eight hours ahead.

**All of it is worked out (dashed).** No tracked path of it was published. What was published are times, places and orbit sizes, below. The path is followed under gravity alone
(the Moon as GRAIL measured it, Earth and the Sun) from one published moment to the next, backward from the descent, with the speeds that were not published solved for so that it
meets them. **Where along its orbit round the Moon it was between those moments is not known.**

**Chang'e 4** (here -34000), the lander with the rover Yutu-2 on it, from the lift-off at Xichang on December 7, 2018, UTC, to its landing on January 3, 2019. Yutu-2's drive and the relay craft Queqiao are not drawn.

## What was published, and what was used

| Figure | Value | Used | Source |
|---|---|---|---|
| Launch | 2018-12-08 02:23 Beijing time | yes | Zhang 2019, p. 1424 |
| Launch pad | Xichang, pad 2: 28.2455 N, 102.0267 E | yes | Wikipedia |
| Let go by the rocket | 02:42:38 Beijing time, on an orbit from about 205 km to about 400,000 km, tilted 28.5 degrees | the time, 205 km and the tilt | Sun 2019; CNSA 2018-12-08 |
| Course correction | December 9, 16:42 Beijing time | no: its size is not published | Zhang 2019, p. 1424 |
| Braking at the Moon | December 12, 16:39 to 16:45 Beijing time | yes | Zhang 2019, p. 1424; Xinhua 2018-12-12 |
| Height at the braking's start | 129 km | no: a check | Xinhua 2018-12-12 |
| First orbit | an ellipse, lowest about 100 km | yes, the height | Xinhua 2018-12-12 |
| The orbit in which it was tested with the relay craft | 100 x 100 km | yes, on average | Sun 2019 |
| Orbit corrections | December 15, 20:20 and December 26, 05:12 Beijing time | the times; each orbit is taken to be 100 km up on average | Zhang 2019, p. 1424 |
| Orbit lowered | December 30, 08:53 Beijing time, to 90 x 15.6 km | the time | Zhang 2019, p. 1424; Sun 2019 for the size |
| Descent's start | January 3, 10:14:35 Beijing time, at 30.73 S, 175.98 E, 20.8 km above the landing place, 1,690.6 m/s | yes | Zhang 2019, p. 1424; Sun 2019 for the seconds, worked out beforehand |
| Landing | January 3, 10:26 Beijing time | yes | Sun 2019 |
| Landing place | 45.4562 S, 177.5886 E, 5,928 m below the mean radius, within 10 m | yes | LRO |

Sources:

- **Zhang 2019**: Zhang Honghua and others, Guidance, navigation and control for the Chang'E-4 lander (in Chinese), Scientia Sinica Technologica 49 (2019), 1418-1428, https://www.sciengine.com/parse/pdf/1674-7259/3673825F498741E4A439EA04CF9E2289.pdf
- **Sun 2019**: Sun Zezhou and others, Chang'E-4's landing on the far side: design and results (in Chinese), Scientia Sinica Technologica 49 (2019), 1397-1407, https://www.sciengine.com/parse/pdf/1674-7259/73ADEAF121BD435C9188866CCC31DFE2.pdf
- **CNSA 2018-12-08**: China National Space Administration, on the launch (in Chinese), https://web.archive.org/web/20181210092044/http://www.cnsa.gov.cn/n6758823/n6758838/c6804676/content.html
- **Xinhua 2018-12-12**: Xinhua for CNSA, on the braking, https://web.archive.org/web/20181212181210/http://www.xinhuanet.com/english/2018-12/12/c_137668994.htm
- **Xinhua 2018-12-30**: Xinhua for CNSA, on the lowered orbit, https://web.archive.org/web/20190101051417/http://www.xinhuanet.com/english/2018-12/30/c_137708555.htm
- **LRO**: NASA's Lunar Reconnaissance Orbiter Camera: table ANTHROPOGENIC_OBJECTS, https://pds.lroc.im-ldi.com/data/LRO-L-LROC-5-RDR-V1.0/LROLRC_2001/EXTRAS/SHAPEFILE/ANTHROPOGENIC_OBJECTS/ANTHROPOGENIC_OBJECTS_180.ZIP ; pictures at https://lroc.im-ldi.com/posts/1087
- **Wikipedia**: Xichang Satellite Launch Center, for the launch pad's place only, https://en.wikipedia.org/wiki/Chang%27e_4

The whole files are kept outside git, as they are not free to copy: `docs/research/change-sources.md` lists each one's address, size, date and SHA-256.

## The path beside the published figures

"Fed in" figures were used to make the path, and only show that it does as asked. The others are checks.

| Craft | When, UTC | What | Published | The path's | Fed in | Source |
|---|---|---|---|---|---|---|
| Chang'e 4 | 2018-12-12 08:48:00 | The first orbit | lowest 100 km | 99.5 x 120.5 km, tilt 85.2, 119 min | yes | Xinhua 2018-12-12 |
| Chang'e 4 | 2018-12-15 12:22:00 | The orbit after its first correction | 100 x 100 km, by design | 79.3 x 121.8 km, tilt 85.3, 118 min | yes | Sun 2019 |
| Chang'e 4 | 2018-12-30 00:58:00 | The orbit after it was lowered | 15.6 x 90 km | 15.2 x 91.7 km, tilt 85.6, 113 min | its low end, as the height where the descent began | Sun 2019 |
| Chang'e 4 | 2018-12-12 08:39:00 | Where the braking began | 129 km up | 128.6 km up | no | Xinhua 2018-12-12 |
| Chang'e 4 | | The launch pad's distance from the plane of the way out | 0 degrees | 0.1 degrees | no | where the pad is |
| Chang'e 4 | | How far out of the orbit's plane it came in | about 0 degrees (the braking was nearly all along the orbit) | 0.3 degrees | no | reasoned |

Heights are above a ball of 1,737.4 km, the Moon's mean radius, as the app draws it.

## How each part was made

| Craft | From | To | How |
|---|---|---|---|
| Chang'e 4 | Lift-off | On the way to the Moon | the launch: from the pad, smooth and over the turning Earth |
| Chang'e 4 | On the way to the Moon | The braking begins | solved: under gravity alone from the published departure to the published arrival |
| Chang'e 4 | The braking begins | In orbit round the Moon | the braking: smooth from the way out to the orbit |
| Chang'e 4 | In orbit round the Moon | First orbit correction | followed back from the next burn, under gravity alone; its speed there solved |
| Chang'e 4 | First orbit correction | Second orbit correction | followed back from the next burn, under gravity alone |
| Chang'e 4 | Second orbit correction | The orbit lowered | followed back from the next burn, under gravity alone |
| Chang'e 4 | The orbit lowered | The descent begins | followed back from the descent's start, under gravity alone |
| Chang'e 4 | The descent begins | Landing | the way down: smooth and over the turning Moon, to the landing place |

**The two orbit corrections** are published by their times only. Each orbit before, between and after them is taken to be 100 km up on average, so where along it the craft was in those 18 days is a guess. The 100 x 100 km published is the orbit's design: followed under the Moon's uneven gravity, an orbit 100 km up on average wanders between about 78 and 123 km in those days, whatever its climb at the burn.
**The landing's second** is not published; 10:26 is used.

## Event sources

Read on 2026-12-22. Times are UTC. This part is kept by hand. The names are those of the sources above.

| Event | In the app | Page |
|---|---|---|
| Launch | 2018-12-07 18:23:01 | 02:23 Beijing time on December 8: Zhang 2019, p. 1424. The event is a second after the start of the path. The Long March 3B: Xinhua 2018-12-12. |
| Into orbit | 2018-12-12 08:39 | Braking begins 16:39 Beijing time, 129 km up, and ends at 16:45; the lowest point about 100 km up: Zhang 2019, p. 1424; Xinhua 2018-12-12. |
| A lower orbit | 2018-12-30 00:53 | 08:53 Beijing time, to a lowest height of 15.6 km: Zhang 2019, p. 1424; Sun 2019, p. 1400; Xinhua 2018-12-30 says about 15 km. The low point over the far side: the path, and the place where the descent began. |
| The way down | 2019-01-03 02:14:35 | 10:14:35 Beijing time: Sun 2019, p. 1400, worked out beforehand; Zhang 2019, p. 1424 has the descent begin at 10:14. The relay craft Queqiao: Sun 2019. |
| Landing | 2019-01-03 02:26 | 10:26 Beijing time: Sun 2019. The first landing on the far side: Xinhua 2018-12-30, beforehand, "first-ever". The place is LRO's. |
| Yutu-2 drives off | 2019-01-03 14:22 | 22:22 Beijing time, lander and rover separated: Sun 2019. |
