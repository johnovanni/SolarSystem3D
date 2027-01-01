# Paths to Mars: sources and credits

`mars.paths` is made by `tools/missions/build_mars_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC. Heights are above Mars's smooth shape (the IAU ellipsoid,
3,396.19 km at the equator and 3,376.20 km at the poles), which is also the app's Mars.

Credit: NASA/JPL-Caltech. Paths from NASA's Navigation and Ancillary Information Facility (NAIF) and JPL Horizons.
Tianwen-1: volunteers received the positions that the probe radioed, and calculated its path from them: Daniel Estévez
(https://destevez.net/tag/tianwen/), AMSAT-DL with the 20 m dish at Bochum, Germany, Paul Marsh, r00t.cz and others.
The path of the first nine days is by Bill Gray (https://www.projectpluto.com/pluto/mpecs/tianwea.htm).

**A solid line was fitted to real tracking. Everything else is dashed.** In seven descents the solid line goes on near Mars with
measurements on board, joined to the tracked path.

**Tianwen-1 is an exception.** No official path from China was found for its flight to Mars (its descent was published). Only the first nine days, to August 1, 2020, are a fit to what volunteers
measured: where they saw the probe in their telescopes. After that, the solid line rests on positions and speeds that the probe itself radioed to
Earth. Volunteers received them and calculated the path from there. Those numbers come from China's own tracking, or from its plan for a burn.
See "Where Tianwen-1's path comes from" below.

## NASA's path files

From https://naif.jpl.nasa.gov/pub/naif/

| File | Used for | What its own notes say |
|---|---|---|
| `mer2_cruise.bsp` | Spirit, Tracked | "the final reconstructed cruise trajectory", merged from 6 "OD solutions" (orbit determination). Planets: DE410. |
| `mer2_edl_rcb_v1.bsp` | Spirit, Tracked | The descent "determined by Robert C. Blanchard" in a "Trajectory and Atmosphere Reconstruction", changed "to match the altimetry and other data" of the descent. About 1.5 km from the cruise file and 100 m from the landing place. |
| `mer1_cruise.bsp` | Opportunity, Tracked | As mer2_cruise.bsp, from 7 solutions. |
| `mer1_edl_rcb_v1.bsp` | Opportunity, Tracked | As mer2_edl_rcb_v1.bsp. |
| `phx_cruise.bsp` | Phoenix, Tracked | Made "by merging reconstructed SPK files produced during Cruise phase". Planets: DE421. |
| `phx_edl_rec_traj.bsp` | Phoenix, Tracked | "Reconstructed Solution": a "200-Hz blended trajectory" of one path from the last orbit fit downward and one from the ground upward. The downward one misses the touchdown point by 710 m. |
| `msl_cruise_v1.bsp` | Curiosity, Tracked | "obtained by fitting DSN tracking data": distance, speed ("Doppler") and direction ("DDOR"). Planets: DE425. |
| `msl_edl_v01.bsp` | Curiosity, Tracked | "the final reconstructed Entry Descent Landing (EDL) trajectory", from the motion sensor on board, worked back from the touchdown point. About 950 m from the cruise file at its start. |
| `insight_cru_ops_v1.bsp` | InSight, Tracked | "the reconstructed cruise trajectory", merged from six made "during the cruise orbit determination process". Planets: DE430. |
| `insight_edl_rec_v1.bsp` | InSight, Tracked | "the reconstructed trajectory" of the descent, worked back from "the observed landing location" with data from the motion sensor on board. |
| `m2020_cruise_od138_v1.bsp` | Perseverance, Tracked | "the final reconstructed cruise trajectory"; od138 is the number of the orbit determination. Planets: DE438. |
| `m2020_edl_v01.bsp` | Perseverance, Tracked | As msl_edl_v01.bsp. About 200 m from the cruise file at its start. |

Curiosity's and Perseverance's descents follow the motion sensor on board, about a meter from the middle of the rover.

SHA-256 of each file, with the planets, leap seconds and the rotation of Mars that go with them:

- `generic_kernels/lsk/naif0012.tls` `678e32bdb5a744117a467cd9601cd6b373f0e9bc9bbde1371d5eee39600a039b`
- `generic_kernels/pck/pck00011.tpc` `3dff7b1dbeceaa01f25467767d3fa25816051c85d162d1edf04acb310ee28bb1`
- `generic_kernels/spk/planets/de440s.bsp` `c1c7feeab882263fc493a9d5a5b2ddd71b54826cdf65d8d17a76126b260a49f2`
- `https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/edl_ddr/edl_ddr.tab` `9e150ded3cdde2acde1858723fd6b6eed0b5154fd2c470b7e5d19fee77154275`
- `MSL/kernels/spk/de425s.bsp` `afe71e1a93392fd73d2abaab5410892705ffaedab3addc9f0f05ce635fcdb4fd`
- `INSIGHT/kernels/spk/de430s.bsp` `488970e63ddc0537964431da007336005be0a79ad36b041471b8a043f6457787`
- `MARS2020/kernels/spk/de438s.bsp` `b8e8ecfccdb180a739af71216e417cc80c54d30a44caf324972f6128478d77ad`
- `MER/kernels/spk/mer2_cruise.bsp` `2a72f2d159fd4c7f57cc4ea5029f40daac0a70ca055ec0cb41e352de71998e93`
- `MER/kernels/spk/mer2_edl_rcb_v1.bsp` `a2ab44f81318b644de18c249d7f17097e6ff080cc055cf6b68afa8a2cc0cd822`
- `MER/kernels/spk/mer1_cruise.bsp` `bd3f16e19939db58d7485f75dee56a5fddc496c1a2459746fefbd3cb7cc15b77`
- `MER/kernels/spk/mer1_edl_rcb_v1.bsp` `1f2632351fddf716cb8feecee290b28724155e6b883c149943a447b8742a7c13`
- `PHOENIX/kernels/spk/phx_cruise.bsp` `86f57104b0e19ce3a1fde526beb60d70f9b74817f7617bc486709d37a1afe95d`
- `PHOENIX/kernels/spk/phx_edl_rec_traj.bsp` `4e67f5bb7e1bed539404785313c0384fbd6fdb05ab70d8c2c2399cd61b1f3584`
- `MSL/kernels/spk/msl_cruise_v1.bsp` `8c54f48c6cc7d6b5aeb34ab58eaf71c47cef341c48797eb2361b74d9da8ed810`
- `MSL/kernels/spk/msl_edl_v01.bsp` `9c501eac6dffd1d1527d0061071549115cc9d0069f0668db6e314e3b3331ff27`
- `INSIGHT/kernels/spk/insight_cru_ops_v1.bsp` `d60e41b516fa56da57f070eb69b9a9abcea83a176017b04983ff6a9cb483a450`
- `INSIGHT/kernels/spk/insight_edl_rec_v1.bsp` `66ab891a47edb327af90489fe7cd42232e64b8e6707fc651d254c85b36349f32`
- `MARS2020/kernels/spk/m2020_cruise_od138_v1.bsp` `f425717d997524ad703e94ce7ccc3328a20c3bddf142b1fba989d1653f78ab88`
- `MARS2020/kernels/spk/m2020_edl_v01.bsp` `4082f5d2fc2c2c9e71db08ce0882e0ece07895b0f99c8429537505f57517f013`

## Labels

| Craft | From | Label | From the center of | Source |
|---|---|---|---|---|
| Pathfinder | 1996-12-04 06:59 | Calculated | Earth | calculated from the launch |
| Pathfinder | 1996-12-07 06:59 | Calculated | Sun | calculated from the launch |
| Pathfinder | 1997-02-04 02:31 | Tracked | Sun | JPL Horizons |
| Pathfinder | 1997-06-29 16:51 | Tracked | Mars | JPL Horizons |
| Pathfinder | 1997-07-04 16:51 | Calculated | Mars | coasting |
| Pathfinder | 1997-07-04 16:52 | Tracked | Mars | edl_ddr.tab |
| Pathfinder | 1997-07-04 16:55 | Calculated | Mars | straight line |
| Spirit | 2003-06-10 18:31 | Tracked | Earth | mer2_cruise.bsp |
| Spirit | 2003-06-13 18:31 | Tracked | Sun | mer2_cruise.bsp |
| Spirit | 2003-12-30 04:26 | Tracked | Mars | mer2_cruise.bsp |
| Spirit | 2004-01-04 04:20 | Tracked | Mars | mer2_edl_rcb_v1.bsp |
| Opportunity | 2003-07-08 04:37 | Tracked | Earth | mer1_cruise.bsp |
| Opportunity | 2003-07-11 04:37 | Tracked | Sun | mer1_cruise.bsp |
| Opportunity | 2004-01-20 04:55 | Tracked | Mars | mer1_cruise.bsp |
| Opportunity | 2004-01-25 04:49 | Tracked | Mars | mer1_edl_rcb_v1.bsp |
| Phoenix | 2007-08-04 10:47 | Tracked | Earth | phx_cruise.bsp |
| Phoenix | 2007-08-04 15:05 | Tracked | Earth | phx_cruise.bsp |
| Phoenix | 2007-08-07 10:47 | Tracked | Sun | phx_cruise.bsp |
| Phoenix | 2008-05-20 23:39 | Tracked | Mars | phx_cruise.bsp |
| Phoenix | 2008-05-25 23:32 | Tracked | Mars | phx_edl_rec_traj.bsp |
| Curiosity | 2011-11-26 15:52 | Tracked | Earth | msl_cruise_v1.bsp |
| Curiosity | 2011-11-29 15:52 | Tracked | Sun | msl_cruise_v1.bsp |
| Curiosity | 2012-08-01 05:19 | Tracked | Mars | msl_cruise_v1.bsp |
| Curiosity | 2012-08-06 05:02 | Tracked | Mars | msl_edl_v01.bsp |
| InSight | 2018-05-05 12:39 | Tracked | Earth | insight_cru_ops_v1.bsp |
| InSight | 2018-05-05 21:00 | Tracked | Earth | insight_cru_ops_v1.bsp |
| InSight | 2018-05-08 12:39 | Tracked | Sun | insight_cru_ops_v1.bsp |
| InSight | 2018-11-21 19:46 | Tracked | Mars | insight_cru_ops_v1.bsp |
| InSight | 2018-11-26 19:40 | Tracked | Mars | insight_edl_rec_v1.bsp |
| Perseverance | 2020-07-30 12:52 | Tracked | Earth | m2020_cruise_od138_v1.bsp |
| Perseverance | 2020-08-02 12:52 | Tracked | Sun | m2020_cruise_od138_v1.bsp |
| Perseverance | 2021-02-13 20:44 | Tracked | Mars | m2020_cruise_od138_v1.bsp |
| Perseverance | 2021-02-18 20:28 | Tracked | Mars | m2020_edl_v01.bsp |
| Tianwen-1 | 2020-07-23 06:00 | Tracked by volunteers, unofficial | Earth | JPL Horizons |
| Tianwen-1 | 2020-07-26 06:00 | Tracked by volunteers, unofficial | Sun | JPL Horizons |
| Tianwen-1 | 2020-08-01 23:01 | Tracked by volunteers, unofficial | Sun | JPL Horizons |
| Tianwen-1 | 2020-09-20 15:00 | Tracked by volunteers, unofficial | Sun | JPL Horizons |
| Tianwen-1 | 2020-10-09 15:03 | Tracked by volunteers, unofficial | Sun | JPL Horizons |
| Tianwen-1 | 2020-10-28 13:58 | Tracked by volunteers, unofficial | Sun | JPL Horizons |
| Tianwen-1 | 2020-11-05 00:00 | Predicted | Sun | JPL Horizons |
| Tianwen-1 | 2021-02-05 00:00 | Calculated | Mars | coasting |
| Tianwen-1 | 2021-05-14 22:19 | Calculated | Mars | coasting |
| Tianwen-1 | 2021-05-14 23:10 | Calculated | Mars | figures of Zhurong's descent |

Each path ends at touchdown. The six from NASA's files start when the files do, 32 to 93 minutes after launch.
Tianwen-1 has no path from 2021-02-10 to 2021-05-14, when it was in orbit around Mars.

JPL Horizons says of its Pathfinder path: "Final trajectory reconstruction from nav team up to landing". (It stops before the descent.)

## Where Tianwen-1's path comes from

JPL Horizons has it from the volunteers, and calls it "UNOFFICIAL".

- **July 23 to August 1, 2020.** Bill Gray's fit to positions that volunteers measured with telescopes.
- **August 1 to November 5, 2020.** The probe radioed its own position and speed every 32 seconds. The volunteers took those numbers and calculated onward.
  Daniel Estévez says they are "estimated on ground by the Chinese DSN using ranging measurements" (DSN: its network of ground stations;
  https://destevez.net/2020/07/tracking-tianwen-1s-orbit-to-mars/). Just after a burn they may come from the plan and not from the result, as
  he says of the one of August 1 (https://destevez.net/2020/08/tianwen-1-tcm-1/). After those of October 9 and 28 the numbers changed some days
  later, once China had measured the new path, and his final paths use the changed ones (https://destevez.net/2020/10/tianwen-1-dsm-final-trajectory/,
  https://destevez.net/2020/11/tianwen-1-tcm3-final-trajectory/).
- **From November 5, 2020 on** the line is dashed. The next section says what it is.

**License.** The data in Daniel Estévez's repository https://github.com/daniestevez/jupyter_notebooks, where his calculations for Tianwen-1 are,
are under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/), "to the extent where this is possible". The positions used here were copied from
his blog posts. The pages of his blog that were read state no license. What was changed: the positions were turned to other axes; the path was
calculated onward from them, joined, moved by the corrections below, and stored as polynomials.

## What is calculated

**Pathfinder's first two months.** JPL Horizons has Pathfinder only from 1997-02-04. The path before that goes from the launch pad
(1996-12-04 06:58 UTC) to JPL's first position, under the Sun's gravity alone. It leaves out Earth's pull and the course
corrections. The same calculation, made for the six missions whose real start is known, was wrong by at most:

| Spirit | Opportunity | Phoenix | Curiosity | InSight | Perseverance |
|---|---|---|---|---|---|
| 118,571 km, 0.071% | 66,564 km, 0.041% | 31,320 km, 0.017% | 105,756 km, 0.063% | 132,488 km, 0.080% | 77,927 km, 0.046% |

The percentage is of the path's length. So Pathfinder's dashed start is probably about as close, within about 0.1%. It is not measured.

**Pathfinder's last kilometers.** The measured descent (next section) ends 9.0 km up, 135 seconds before touchdown. From there the
path is a straight line to the landing place, seen from the ground of Mars. It starts at the craft's own speed and slows down to
55 m/s. **The slowing-down is a simple curve, not measured.** The real craft came down by parachute, at 68 m/s when its radar found the
ground 1.6 km down, and at 61 m/s when its rockets fired 98 m up
(https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/document/edler_ds.htm). The curve is a little slower because the app's smooth
ground is higher than the real one, which leaves less way to fall. 28.7 seconds before landing the craft was 1.6 km up; here it is 1.3 km.

Also calculated: the 49 seconds between JPL's last position, 239 km up, and the start of the measured descent.

**Tianwen-1's last days before Mars.** JPL's copy of the volunteers' path is a forecast after November 5, 2020: it has no course
corrections after that. From 2021-02-05 the path is coasted, both ways, from the position the probe radioed home on
2021-02-07 23:23:03.7441 UTC (https://destevez.net/2021/02/tianwen-1-mars-centric-state-vectors/), to 2021-02-10 12:00 UTC.
It leaves out the course correction of 2021-02-05 12:00 UTC, about 0.64 m/s (https://destevez.net/?p=9609), and the burn that put the
probe in orbit, from 11:52 UTC on February 10 (https://www.chinadaily.com.cn/a/202102/10/WS6023d925a31024ad0baa8a92.html).

**Tianwen-1's landing.** The last hour is coasted from the position radioed on 2021-05-14 18:05:05.3488 UTC. That position was probably
planned, not measured: the page says it "most likely corresponds to a pre-programmed expected trajectory rather than the actual results of the
burn" (https://destevez.net/2021/05/tianwen-1-landing/). But it fits the real flight. China's engineers published that the lander entered the
atmosphere at 23:08:54 UTC; this path passes 125 km at 23:08:54.9.

From there the shape of the descent is real, but the line stays dashed, because the positions themselves were not found published. They are put together here:

- **Height.** Read from the line of the flight data in figure 9a of Huang and others (2021). The line jumps up by 1.3 km 298 seconds after the entry,
  where the radar corrected the height; here the craft goes smoothly between the two. So the height is within 1.5 km of the published one. The last
  32 seconds follow the text of Huang and others (2022): waiting 100 m up, and 1.5 m/s at the end.
- **Distance along the ground.** From the speeds in figure 5a of Wei and others (2022), which were read from a picture. They lead to 755 km; the
  landing place is 745 km from where the descent starts. Moving the heights in that figure by 0.3 km makes the two agree. It is probably good to about 10 km.
  After the parachute opens, the speed along the ground is not read from a figure. It is assumed to fade, by a factor of 2.7 every 12 seconds,
  which takes it from Mach 1.8 to about 0.5 in the 20 seconds that the papers give. The 2.7 km that the craft drifted sideways in the last 10 km are left out.
- **Direction.** The shortest way to the landing place. The real craft turned a little to both sides.
- **Time.** Touchdown is 537 seconds after the entry: 279 to the parachute, 168 under it and 90 on the engine. Wei and others (2022) say 510 seconds. The app
  uses 537, because Huang and others (2021) have it in their text and in both figures of the height, and Rao and others (2022) have it too. And 510 seconds
  would be 7:17 a.m. in Beijing, where 7:18 was announced.

The papers:

- Huang and others (2021), "The Tianwen-1 Guidance, Navigation, and Control for Mars Entry, Descent, and Landing",
  https://www.sciopen.com/article/10.34133/2021/9846185 . CC BY 4.0.
- Wei and others (2022), "Tianwen-1 Mars entry vehicle trajectory and atmosphere reconstruction preliminary analysis",
  https://link.springer.com/article/10.1007/s42064-021-0116-y . CC BY 4.0.
- Huang and others (2022), "Powered-descent landing GNC system design and flight results for Tianwen-1 mission",
  https://link.springer.com/article/10.1007/s42064-021-0118-9 . CC BY 4.0.
- Wang and others (2022), "Landing site positioning and descent trajectory reconstruction of Tianwen-1 on Mars",
  https://link.springer.com/article/10.1007/s42064-021-0121-1 . CC BY 4.0. Read to check the landing place and the last 10 km; nothing in the path is from it.
- Rao and others (2022), "Design and implementation of the Mars entry, descent, and landing system for the Tianwen-1 mission" (in Chinese),
  https://doi.org/10.1360/SST-2021-0548 . Read to check the times, which agree; nothing in the path is from it. No license was seen in it.

What was changed: curves were read from the figures, made smooth, and turned into positions. The license is at https://creativecommons.org/licenses/by/4.0/ .

The probe gives its radioed positions on axes of its own, which are not documented. With Mars's equator of the day
as the axes (IAU 2000 numbers), the one of 2021-02-08 22:14:25.0493 UTC is 21 km from the coasted path. With the equator of 2000,
which the volunteers used, it is 146 km off. So the app uses the equator of the day.

## Pathfinder's measured descent

From 141 km to 9 km above the landing place the path is NASA's own reconstruction, in the Planetary Data System:
`https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/edl_ddr/edl_ddr.tab`. It was worked out from the push measured by the sensors on
board, starting from a position and speed that the navigation team had fitted to tracking. So it is of the same kind as the other six descents.
What its description (https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/document/edlddrds.htm) says, and how it is used:

- **Time.** The times in its label are 1.5 seconds late: the description gives a better setting of the probe's clock, which "has not been
  incorporated" in the file. It is used here.
- **Place.** Latitude from Mars's center. Longitude to the east on the map grid of 1997, as its landing place (326.48°) shows. On today's grid the
  craft would have been past the landing place already, and still moving away.
- **Height** above the landing place, which it puts 3389.72 km from Mars's center.
- **Accuracy.** It gives none for the path. For the starting position it gives (1 sigma) 1.7 km in height and 0.04° and 0.01° in place, about 2.5
  and 0.6 km. The place printed there (23° N, 343.67° E) is 83 km from JPL's path at that moment. The table itself fits JPL's path.
- **Check.** Read this way, it starts 4.8 km from JPL's path, coasted to the same moment. The other ways to read it:
  15.5 km with the label's times, 11.1 km with today's grid, and 4.2 km with both. The last is slightly closer, but the distance alone
  does not decide it. The grid follows from the landing place, and the time from the note about the clock.
  Neither solid path is moved for this. The dashed 49 seconds between them bend to meet the measured descent.

## Landing places

Latitude from Mars's center, longitude to the east, on today's map grid (IAU 2000 and later).

| Craft | Place | Latitude | Longitude | Touchdown, UTC | Passes 125 km, UTC | Moved at touchdown |
|---|---|---|---|---|---|---|
| Pathfinder | Ares Vallis | 19.095° | 326.747° | 1997-07-04 16:56:55 | 1997-07-04 16:51:52 | 4.3 km |
| Spirit | Gusev Crater | -14.5692° | 175.4729° | 2004-01-04 04:25:32 | 2004-01-04 04:19:55 | 2.5 km |
| Opportunity | Eagle Crater, Meridiani Planum | -1.9462° | 354.4734° | 2004-01-25 04:54:21 | 2004-01-25 04:48:43 | 2.1 km |
| Phoenix | Green Valley, Vastitas Borealis | 68.2184° | 234.2487° | 2008-05-25 23:38:24 | 2008-05-25 23:31:13 | 2.6 km |
| Curiosity | Gale Crater | -4.5895° | 137.4417° | 2012-08-06 05:17:57 | 2012-08-06 05:10:46 | 4.9 km |
| InSight | Elysium Planitia | 4.5024° | 135.6234° | 2018-11-26 19:44:52 | 2018-11-26 19:39:04 | 3.0 km |
| Perseverance | Jezero Crater | 18.4446° | 77.4509° | 2021-02-18 20:43:49 | 2021-02-18 20:36:52 | 2.2 km |
| Tianwen-1 | Utopia Planitia | 25.066° | 109.925° | 2021-05-14 23:17:51 | 2021-05-14 23:08:55 | made to end there |

**Moved at touchdown.** The app's Mars is smooth, and the real ground where the solid descents end is 2.1 to 4.9 km lower. So the end of each solid descent
is moved onto the app's ground, nothing at 125 km up and all of it at touchdown. Nearly all of the move is upward: along the ground
NASA's files end within 0.26 km of the places in the table. Pathfinder's is moved by the height of the app's ground above the real one, and
its last kilometers then go from there to the place.
The move also makes two of them climb more on the way: Curiosity rises by 1.3 km in the app, where it really rose by 0.5 km,
and Perseverance by 0.25 km, really 0.02 km.

Sources:

- **Pathfinder.** Place: https://ode.rsl.wustl.edu/mars/pagehelp/Content/Missions_Instruments/Landing_Sites.htm . Time: https://pds.nasa.gov/data/mpfl-m-imp-2-edr-v1.0/mpim_0002/document/mission.htm . JPL Horizons has 326.476 degrees, on the older grid. Today's grid is turned by 0.271 degrees (176.630 in place of 176.901 for Mars's prime meridian in NAIF's files pck00008.tpc and pck00007.tpc).
- **Spirit.** Place: https://ode.rsl.wustl.edu/mars/pagehelp/Content/Missions_Instruments/Landing_Sites.htm . Time: https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='-254'&OBJ_DATA='YES'&MAKE_EPHEM='NO' . From pictures. The place found by radio is 0.4 km away.
- **Opportunity.** Place: https://ode.rsl.wustl.edu/mars/pagehelp/Content/Missions_Instruments/Landing_Sites.htm . Time: https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='-253'&OBJ_DATA='YES'&MAKE_EPHEM='NO' . From pictures. The place found by radio is 0.1 km away.
- **Phoenix.** Place: https://naif.jpl.nasa.gov/pub/naif/PHOENIX/kernels/spk/phx_ls_ops080526_iau2000_v1.bsp . Time: https://www.planetary.org/articles/1452 . 23:53:44 as received on Earth, 15 minutes 20 seconds later. In NAIF's descent file it also stops at 23:38:24. NASA's mission page has 23:38:38.
- **Curiosity.** Place: https://naif.jpl.nasa.gov/pub/naif/MSL/kernels/spk/msl_ls_ops120808_iau2000_v1.bsp . Time: https://naif.jpl.nasa.gov/pub/naif/MSL/kernels/spk/msl_edl_v01.bsp . The official touchdown in NAIF's file is 05:17:57.3. JPL Horizons' page has 05:17:56.
- **InSight.** Place: https://naif.jpl.nasa.gov/pub/naif/INSIGHT/kernels/spk/insight_ls_ops181206_iau2000_v1.bsp . Time: https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='-189'&OBJ_DATA='YES'&MAKE_EPHEM='NO' . Golombek and others (2020) have the same place: https://pmc.ncbi.nlm.nih.gov/articles/PMC7583488
- **Perseverance.** Place: https://naif.jpl.nasa.gov/pub/naif/MARS2020/kernels/spk/m2020_ls_ops210303_iau2000_v1.bsp . Time: https://naif.jpl.nasa.gov/pub/naif/MARS2020/kernels/spk/m2020_edl_v01.bsp . The official touchdown in NAIF's file is 20:43:48.8.
- **Tianwen-1.** Place: https://link.springer.com/article/10.1038/s41550-021-01519-5 . Time: https://www.sciopen.com/article/10.34133/2021/9846185 . The place was measured in a picture from orbit; Wang and others (2022) found the same place within 50 m. Touchdown is 537 seconds after the entry at 23:08:54 UTC, both from Huang and others (2021). China's announcement has 7:18 a.m. in Beijing.

The place and time for Phoenix, Curiosity, InSight and Perseverance come from the notes and numbers inside NAIF's files where a file is named.
The places are from grids a little older than the one the app turns Mars with (IAU 2015). The two differ by up to 0.15 km on the ground.

## Corrections

The pieces come from different files, made with different planet positions, so they don't quite meet. Each correction
below moves the end of one piece onto its neighbor, or onto the landing place, and fades to nothing over the time given.

| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|---|
| Pathfinder | 1997-06-29 16:51 | Tracked (JPL Horizons) | Tracked (JPL Horizons), from Mars | 1.69 km | 30.0 days before |
| Pathfinder | 1997-07-04 16:52 | Calculated (coasting) | Tracked (edl_ddr.tab), from Mars | 4.84 km | 0.4 minutes before |
| Pathfinder | 1997-07-04 16:57 | Tracked (edl_ddr.tab) | landing place | 4.31 km | 5.1 minutes before |
| Spirit | 2003-06-13 18:31 | Tracked (mer2_cruise.bsp) | Tracked (mer2_cruise.bsp), from Earth | 0.05 km | 30.0 days after |
| Spirit | 2003-12-30 04:26 | Tracked (mer2_cruise.bsp) | Tracked (mer2_cruise.bsp), from Mars | 0.40 km | 30.0 days before |
| Spirit | 2004-01-04 04:20 | Tracked (mer2_cruise.bsp) | Tracked (mer2_edl_rcb_v1.bsp), from Mars | 1.54 km | 2.5 days before |
| Spirit | 2004-01-04 04:26 | Tracked (mer2_edl_rcb_v1.bsp) | landing place | 2.53 km | 5.6 minutes before |
| Opportunity | 2003-07-11 04:37 | Tracked (mer1_cruise.bsp) | Tracked (mer1_cruise.bsp), from Earth | 0.21 km | 30.0 days after |
| Opportunity | 2004-01-20 04:55 | Tracked (mer1_cruise.bsp) | Tracked (mer1_cruise.bsp), from Mars | 0.27 km | 30.0 days before |
| Opportunity | 2004-01-25 04:49 | Tracked (mer1_cruise.bsp) | Tracked (mer1_edl_rcb_v1.bsp), from Mars | 2.51 km | 2.5 days before |
| Opportunity | 2004-01-25 04:55 | Tracked (mer1_edl_rcb_v1.bsp) | landing place | 2.07 km | 5.6 minutes before |
| Phoenix | 2007-08-04 15:05 | Tracked (phx_cruise.bsp) | Tracked (phx_cruise.bsp), from Earth | 4.74 km | 128.9 minutes before |
| Phoenix | 2007-08-07 10:47 | Tracked (phx_cruise.bsp) | Tracked (phx_cruise.bsp), from Earth | 0.17 km | 30.0 days after |
| Phoenix | 2008-05-20 23:39 | Tracked (phx_cruise.bsp) | Tracked (phx_cruise.bsp), from Mars | 0.36 km | 30.0 days before |
| Phoenix | 2008-05-25 23:32 | Tracked (phx_cruise.bsp) | Tracked (phx_edl_rec_traj.bsp), from Mars | 1.05 km | 2.5 days before |
| Phoenix | 2008-05-25 23:39 | Tracked (phx_edl_rec_traj.bsp) | landing place | 2.64 km | 7.2 minutes before |
| Curiosity | 2011-11-29 15:52 | Tracked (msl_cruise_v1.bsp) | Tracked (msl_cruise_v1.bsp), from Earth | 0.14 km | 30.0 days after |
| Curiosity | 2012-08-01 05:19 | Tracked (msl_cruise_v1.bsp) | Tracked (msl_cruise_v1.bsp), from Mars | 0.21 km | 30.0 days before |
| Curiosity | 2012-08-06 05:02 | Tracked (msl_cruise_v1.bsp) | Tracked (msl_edl_v01.bsp), from Mars | 0.99 km | 2.5 days before |
| Curiosity | 2012-08-06 05:19 | Tracked (msl_edl_v01.bsp) | landing place | 4.92 km | 7.2 minutes before |
| InSight | 2018-05-05 21:00 | Tracked (insight_cru_ops_v1.bsp) | Tracked (insight_cru_ops_v1.bsp), from Earth | 2.52 km | 250.3 minutes before |
| InSight | 2018-05-08 12:39 | Tracked (insight_cru_ops_v1.bsp) | Tracked (insight_cru_ops_v1.bsp), from Earth | 0.18 km | 30.0 days after |
| InSight | 2018-11-21 19:46 | Tracked (insight_cru_ops_v1.bsp) | Tracked (insight_cru_ops_v1.bsp), from Mars | 0.11 km | 30.0 days before |
| InSight | 2018-11-26 19:40 | Tracked (insight_cru_ops_v1.bsp) | Tracked (insight_edl_rec_v1.bsp), from Mars | 1.03 km | 2.5 days before |
| InSight | 2018-11-26 19:46 | Tracked (insight_edl_rec_v1.bsp) | landing place | 2.99 km | 5.8 minutes before |
| Perseverance | 2020-08-02 12:52 | Tracked (m2020_cruise_od138_v1.bsp) | Tracked (m2020_cruise_od138_v1.bsp), from Earth | 0.13 km | 30.0 days after |
| Perseverance | 2021-02-13 20:44 | Tracked (m2020_cruise_od138_v1.bsp) | Tracked (m2020_cruise_od138_v1.bsp), from Mars | 0.10 km | 30.0 days before |
| Perseverance | 2021-02-18 20:28 | Tracked (m2020_cruise_od138_v1.bsp) | Tracked (m2020_edl_v01.bsp), from Mars | 0.20 km | 2.5 days before |
| Perseverance | 2021-02-18 20:44 | Tracked (m2020_edl_v01.bsp) | landing place | 2.23 km | 6.9 minutes before |
| Tianwen-1 | 2020-08-01 23:01 | Tracked by volunteers, unofficial (JPL Horizons) | Tracked by volunteers, unofficial (JPL Horizons), from Sun | 198 km | 3.4 days before |
| Tianwen-1 | 2020-09-20 15:00 | Tracked by volunteers, unofficial (JPL Horizons) | Tracked by volunteers, unofficial (JPL Horizons), from Sun | 103 km | 24.8 days before |
| Tianwen-1 | 2020-10-09 15:03 | Tracked by volunteers, unofficial (JPL Horizons) | Tracked by volunteers, unofficial (JPL Horizons), from Sun | 122 km | 9.5 days before |
| Tianwen-1 | 2020-10-28 13:58 | Tracked by volunteers, unofficial (JPL Horizons) | Tracked by volunteers, unofficial (JPL Horizons), from Sun | 185 km | 9.5 days before |
| Tianwen-1 | 2021-02-05 00:00 | Predicted (JPL Horizons) | Calculated (coasting), from Mars | 362 km | 30.0 days before |

A solid piece is moved only to meet another solid piece or the ground. Tianwen-1's solid pieces meet at its course corrections, where
the volunteers started a new solution; the earlier one is moved, because it rests on older positions.

Storing the path as polynomials moves it by up to 10 km in cruise, 1 km near planets, and 0.1 km below 1,000 km from Mars.

## Planets

JPL's DE440, the same planets as JPL Horizons (https://ssd.jpl.nasa.gov/horizons/). Pathfinder's and Tianwen-1's positions were
asked from Horizons on 2026-12-16.

## Event sources

This part is written by hand; the tool keeps it. Each date, time and fact in a mission's messages (its file in Descriptions) was read on 2026-12-16 on a page
named here. "Read" means the page was opened and the wording is quoted; "search result only" means that a search gave the wording but the page itself was
not opened, or could not be (HTTP 403); such an item is marked. Times are UTC. Where only a day is given, the clock goes to 12:00 and only the day shows.
NSSDCA is NASA's National Space Science Data Center, https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=<COSPAR id>.

### Launch

The first event of each mission is the first whole minute inside its path (Pathfinder's path starts at the launch, so half a minute in). The message says
the real launch time.

| Mission | Time used | Page and wording | Other sources |
|---|---|---|---|
| Pathfinder | 1996-12-04 06:58 | https://pds.nasa.gov/data/mpfl-m-imp-2-edr-v1.0/mpim_0002/document/mission.htm (read): "launched December 4, 1996, at 6:58 am UTC (1:58 am EST)". NSSDCA 1996-068A (read): "at 6:58:00 UT". | Wikipedia (read): 06:58:07 UTC. |
| Spirit | 2003-06-10 17:58 | NSSDCA 2003-027A (read): "10 June 2003 at 17:58:46.773 UT". | Wikipedia (read): 17:58:47. |
| Opportunity | 2003-07-08 03:18 | NASA, https://science.nasa.gov/mission/mer-opportunity/ (read): "July 7, 2003 / 20:18:15 PDT", which is 03:18:15 UTC on July 8. | Wikipedia (read): "July 8, 2003, 03:18 UTC". NSSDCA 2003-032A (read) gives no time. |
| Phoenix | 2007-08-04 09:26:34 | NSSDCA 2007-034A (read): "04 August 2007 at 09:26:34 UT (5:26 a.m. EDT)". | Wikipedia (read): the same. |
| Curiosity | 2011-11-26 15:02 | NSSDCA 2011-070A (read): "26 November 2011 at 15:02 UT (10:52 a.m. EST)". | Wikipedia (read): 15:02:00. |
| InSight | 2018-05-05 11:05 | NSSDCA 2018-042A (read): "5 May 2018 at 11:05 UT". NASA, https://blogs.nasa.gov/kennedy/2018/05/05/insight-headed-for-mars-following-launch-on-atlas-v/ (search result only): 4:05 a.m. PDT. | Wikipedia (read): 11:05:01. |
| Perseverance | 2020-07-30 11:50 | NSSDCA 2020-052A (read): "30 July 2020 at 11:50 UT". NASA, https://www.nasa.gov/news-release/nasa-ula-launch-mars-2020-perseverance-rover-mission-to-red-planet/ (search result only): 7:50 a.m. EDT. | Wikipedia (read): 11:50:00. |
| Tianwen-1 | 2020-07-23 04:41 | JPL Horizons' notes for -9901491 (read, https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='-9901491'&OBJ_DATA='YES'&MAKE_EPHEM='NO'): "Jul 23, 2020 04:41 UTC", "Long March 5 from Wenchang (Hainan Island)". | Wikipedia, Tianwen-1 (read): "04:41:15 UTC". Space.com (search result only): "0441 GMT". |

### Entering the atmosphere, and the landing

Entry is where the path is 125 km above Mars's smooth shape, going down, to a tenth of a second (a test checks the height at each event is within 1 km).
NASA defines entry the same way: NSSDCA 2007-034A (read) says "atmospheric entry (defined as reaching an altitude of 125 km)". The landing events are the
touchdown times in "Landing places" above. The descriptions in the messages: Pathfinder, NSSDCA 1996-068A (read): heat shield, parachute, "four air bags",
"three solid rockets"; Spirit, NSSDCA 2003-027A (read): parachute, retrorockets, airbags; Phoenix, NSSDCA 2007-034A (read): parachute, "8 thrusters", three
legs; Curiosity, NSSDCA 2011-070A (read): "lowered to the surface from the descent stage on a tether"; InSight, NSSDCA 2018-042A (read): three legs;
Perseverance, NSSDCA 2020-052A (read): "heat shield, parachute, retrorockets, and a sky crane"; Tianwen-1, Wikipedia (read): parachute, then retro-propulsion.
Opportunity's landing in Eagle Crater, on Meridiani Planum, is the place in "Landing places" above. The rovers' later drives are not drawn, which the
messages say.

**Tianwen-1's entry and landing are calculated, and its messages do not say they were measured.** The shape of the descent comes from flight data that
China's engineers published, but the positions are put together here; "Tianwen-1's landing" above says how, and names the papers (read on
2026-12-16). Its entry moment in the app, 23:08:54.9, is where the calculated path passes 125 km. The published one is 07:08:54 a.m. Beijing time, 23:08:54 UTC,
and the landing is the published 537 seconds after that, 23:17:51 UTC (Huang and others 2021, https://www.sciopen.com/article/10.34133/2021/9846185, read). China's
announcement has 7:18 a.m. in Beijing (https://www.globalsecurity.org/space/library/news/2021/space-210515-pdo01.htm, read). The landing place was measured in
a picture from orbit (Springer, https://link.springer.com/article/10.1038/s41550-021-01519-5).

### Events after the launch

| Mission | Event, time used | Page and wording | Other sources, and where they disagree |
|---|---|---|---|
| Pathfinder | Last message, 1997-09-27 12:00 (only the day) | NASA, https://science.nasa.gov/mission/mars-pathfinder/ (read): "From landing until the final data transmission on Sept. 27, 1997, Mars Pathfinder returned 2.3 billion bits of information." | Wikipedia (read): the final transmission was received at 10:23 UTC on that day. That time was not found on a NASA page, so the day only is used. |
| Spirit | Last message, 2010-03-22 12:00 (only the day) | JPL, https://www.jpl.nasa.gov/news/nasa-concludes-attempts-to-contact-mars-rover-spirit/ (read): "Spirit's last communication was on March 22, 2010", and the attempts ended on May 25, 2011. NSSDCA 2003-027A (read): "The last transmission from Spirit occurred on 22 March 2010"; stuck in sand since 23 April 2009 and "the solar panels could not be oriented in a direction to produce enough power to make it through the winter". | The same day everywhere. |
| Opportunity | Last message, 2018-06-10 12:00 (only the day) | NASA, https://science.nasa.gov/mission/mars-exploration-rovers-spirit-and-opportunity/ (read): "last communicated with Earth on June 10, 2018, as a planet-wide dust storm blanketed the solar-powered rover's location on Mars". NSSDCA 2003-032A (read): "The final communication from the rover was received on 10 June 2018." | NASA declared the mission complete on February 13, 2019 (Wikipedia, read), which is not the event. |
| Phoenix | Last message, 2008-11-02 12:00 (only the day) | JPL, https://www.jpl.nasa.gov/news/mars-phoenix-lander-finishes-successful-work-on-red-planet/ (read, release of Nov. 10, 2008): "last received a signal from the lander on Nov. 2"; the seasonal decline in sunshine at its arctic landing site is not providing enough sunlight to charge the batteries. NSSDCA 2007-034A (read): "last transmission on 02 November 2008". | Wikipedia (read) also says the mission was "declared concluded on November 10, 2008", and its infobox has May 24, 2010 as the end; those are not the last message. |
| InSight | End of mission, 2022-12-21 12:00 (only the day) | JPL, https://www.jpl.nasa.gov/news/nasa-retires-insight-mars-lander-mission-after-years-of-science/ (read): announced December 21, 2022; "last communicated" on December 15; the mission was to be declared over if the lander missed two communication attempts; batteries out of power ("dead bus"). NSSDCA 2018-042A (read): the same dates. | NASA Science lists the end of mission as Dec. 15, 2022 (search result only). The event is the declaration, and the message gives the last message. |
| Perseverance | First flight of Ingenuity, 2021-04-19 07:34 | JPL, https://www.jpl.nasa.gov/news/nasas-ingenuity-mars-helicopter-succeeds-in-historic-first-flight/ (read): "first became airborne at 3:34 a.m. EDT (12:34 a.m. PDT) - 12:33 Local Mean Solar Time (Mars time)". NSSDCA 2020-052A (read): "19 April at 07:34 UT. The flight lasted 39.1 seconds". | Wikipedia, Perseverance (read): 07:15 UTC, which is the planned time. Guinness World Records (search result only): 07:46, not supported by any other page. |
| Tianwen-1 | Orbit around Mars, 2021-02-10 11:52 | Spaceflight Now, https://spaceflightnow.com/2021/02/10/chinas-first-mars-mission-enters-orbit-around-red-planet/ (read): "ignited its main engine at around 1152 GMT", a "successful 15-minute burn". Wikipedia (read): 11:52 UTC. | EarthSky (search result only) has the burn starting at 12:03:30 UTC. NPR (search result only): "just before 8:00 p.m. Beijing time", which is 11:52. |
| Tianwen-1 | Zhurong rover's last activity, 2022-05-18 12:00 (only the day) | China News Service, https://www.chinanews.com.cn/gn/2022/05-20/9759045.shtml (read, Chinese): "祝融号火星车5月18日转入休眠模式" (the rover went into hibernation mode on May 18); CNSA's Lunar Exploration and Space Engineering Center (探月与航天工程中心) announced it on May 20. Universe Today, https://www.universetoday.com/articles/china-finally-tells-us-whats-going-on-with-its-mars-rover (read): chief designer Zhang Rongqiao said "We have not had any communication from the rover since it entered hibernation", likely because dust covers its solar panels. | Universe Today and Wikipedia (read) say May 20, which is the day of the announcement, not of the hibernation. |

**Tianwen-1's orbit event is at 11:52 UTC on purpose, and that moment is Flying, not InOrbit.** The path has a gap from 12:00:00.001 UTC on February 10, 2021
(the calculated line ends there) to 22:18 UTC on May 14, so 11:52 is eight minutes before the gap and the marker is on the calculated path then. A moment
inside the gap has no marker, and the burn itself is the event. The clock does not slow for it (its slow window is zero): the craft is hidden for the next
three months, so there is nothing to watch, and a window would put the run from launch to landing over two minutes.

### Local time at the landing places

"Local time there" is local **mean** solar time, in hours: a Mars day divided in 24, counted from the mean Sun at the prime meridian (Allison and McEwen's
Mars Sol Date, as in the Mars24 clock), and an hour later for every 15 degrees east. It is the time NASA's landing pages give, and true solar time (what
a sundial shows) differs from it by up to about 50 minutes over a Mars year. The computation is checked against three published local mean solar times
(a test holds each within 5 minutes):

| Event | Published | This app | Page |
|---|---|---|---|
| Curiosity lands | 15:03 | 15:03 | https://an.rsl.wustl.edu/help/Content/About%20the%20mission/MSL/MSL%20mission.htm (read): "15:03 Local Mean Solar Time on Mars" |
| Perseverance lands | 15:53 (expected) | 15:53 | JPL press kit, http://www.jpl.nasa.gov/news/press_kits/mars_2020/landing/mission/ (read): "touch down at 3:53 p.m. local mean solar time" |
| Ingenuity's first flight | 12:33 | 12:33 | the JPL page above (read) |

Two published true local times show the difference between true and mean: Pathfinder, "the true local time at the landing site on Mars was 2:58 am"
(https://pds.nasa.gov/data/mpfl-m-imp-2-edr-v1.0/mpim_0002/document/mission.htm, read), where this app's mean time is 02:28; and Spirit, "Local True Solar Time
14:25:09" (NSSDCA 2003-027A, read), where it is 15:07. Phoenix is 16:23 here, and Wikipedia's infobox (read) has "16:35 LMST", which is 12 minutes more and
probably true time under that name; no NASA page for it was read.

