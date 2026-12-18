# Path of Juno: sources and credits

`juno.paths` is made by `tools/missions/build_juno_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech. The path, Jupiter's moons and the planets are from JPL Horizons; the lists of passes and the notes on each solution are from NASA's
Navigation and Ancillary Information Facility (NAIF).

**Solid from launch to 2026-11-30 23:03:51 UTC, the end of the tracking that JPL had used on 2026-12-18. After that it is dashed: JPL's forecast of November 23, 2026, then its plan.**

Juno still flies. Each new version of the app can carry the solid part further.

## Sources

| From | Label | Part of JPL Horizons' path | From the center of |
|---|---|---|---|
| 2011-08-05 17:19 | Tracked | solutions of the navigation team, one after the other | Earth |
| 2011-08-08 17:19 | Tracked | solutions of the navigation team, one after the other | Sun |
| 2013-10-07 00:00 | Tracked | solutions of the navigation team, one after the other | Earth |
| 2013-10-12 00:00 | Tracked | solutions of the navigation team, one after the other | Sun |
| 2016-06-04 00:00 | Tracked | solutions of the navigation team, one after the other | Jupiter |
| 2026-11-30 23:05 | Predicted | `juno_pred_orbit`, JPL's forecast | Jupiter |
| 2027-02-22 15:15 | Predicted | `spk_ref_260808_280902_260926`, JPL's plan | Jupiter |

The path starts at 2011-08-05 17:18:06 UTC, where JPL's does: seven minutes before Juno left the rocket's upper stage. It ends at 2028-09-02 01:35:51 UTC, where
JPL's plan does.

## What JPL's notes say

- Horizons' notes on Juno (https://ssd.jpl.nasa.gov/horizons/, -61, revised Dec 08, 2026, asked on 2026-12-18) list three parts, with start and stop:

  - `spk_rec_110805_*_261208 2011-Aug-05 17:19 2026-Nov-30 23:05`
  - `juno_pred_orbit 2026-Nov-30 23:05 2027-Feb-22 15:15`
  - `spk_ref_260808_280902_260926 2027-Feb-22 15:15 2028-Sep-02 01:37`

- The same notes say: "The trajectory after 2026-Nov-23 is a planning prediction." That does not fit their own list, where the files called "rec" run to November 30. The
  label of the last of these, `spk_rec_261029_261130_261208.bsp.lbl`, says that it was made on December 8, 2026, in the navigation team's folder "reconstruction", as
  `RECON_OD101`. November 23 is the day the forecast was made. So the label is followed here, and the path is solid to November 30.
- All 101 files before the forecast are from that folder, "reconstruction". NAIF calls them "reconstructed" and, at Jupiter, made for one orbit at a time, after it was
  flown (https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/aareadme.txt). Their labels do not say what they were fitted to. The first 7.7 hours of the path are from a solution of August 9,
  2011, which is part of the first of these files.
- The forecast, `spk_pre_261012_270222_261123_jm0910.bsp`, was made on November 23, 2026. So it does not rest on the tracking after that day: only its start is
  moved here, by 2.29 km, onto the end of the tracked part. The plan is the "Juno extended mission trajectory" of September 2026, by its label.

## Every pass of Jupiter

The path, before it is stored as polynomials, against NASA's own times for the closest point of every orbit:

| Passes | NASA's list | Time off, at most | Height of the farthest point before, off at most |
|---|---|---|---|
| 1 to 89 | `juno_rec_orbit.orb`, 2026-12-08 | 0.5 s | 0.30 km |
| 90 to 92 | `juno_pred_orbit.orb`, 2026-11-23 | 0.4 s | 0.86 km |
| 93 to 109 | label of `spk_ref_260808_280902_260926.bsp` | 1.0 s | |

NASA's times are to the second. It writes its lists anew after every pass, so these are the hashes of the copies used. All are from
https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/ :

- `juno_rec_orbit.orb` `86e7dc7fa7a708909b9996379a3af09d1f22eaeec6e09ad7303b9252987db8bd`
- `juno_pred_orbit.orb` `6d5d4e42c19c1471aadce7ccff2dadd548975f7875face008f1b6a2c033f5129`
- `spk_pre_261012_270222_261123_jm0910.bsp.lbl` `bce85d972c58bcc29aea3f07cc40f25aae2ff830786f331cb9709edc436bbe02`
- `spk_ref_260808_280902_260926.bsp.lbl` `d73886a4573ec556f302da81711e0d0d9b4950f8f3daba340dee1df5825f4824`
- the 101 labels of the solutions, one after the other `34af25f3c8a38f9b32afc0b428ded49a69f047410aaa94d7256be9fbd11cb436`

## Corrections

Where one solution ends and the next begins, they do not quite meet. The end of the earlier one is moved onto the later one. Where the center changes, the
Sun-centered piece is moved to meet the other one, using the planets the app uses. The forecast is moved onto the tracking, and the plan onto the forecast,
which is newer. Each move fades to nothing over the days given.

| Join | Piece that was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2011-08-06 01:00 | OD007 of 2011 | OD001, from Earth | 0.04 km | 0.2 days before |
| 2011-08-08 17:19 | OD001 | OD001, from Earth | 0.58 km | 30.0 days after |
| 2011-10-26 00:00 | OD001 | OD002 | 0.40 km | 30.0 days before |
| 2012-03-08 12:00 | OD002 | OD003 | 1.07 km | 30.0 days before |
| 2012-08-25 00:00 | OD003 | OD004 | 5.45 km | 30.0 days before |
| 2013-05-15 00:00 | OD004 | OD005 | 0.25 km | 30.0 days before |
| 2013-10-05 12:00 | OD005 | OD006 | 0.21 km | 30.0 days before |
| 2013-10-07 00:00 | OD006 | OD006, from Earth | 0.87 km | 0.8 days before |
| 2013-10-12 00:00 | OD006 | OD006, from Earth | 0.25 km | 1.0 days after |
| 2013-10-14 00:01 | OD006 | OD007 | 0.04 km | 1.0 days before |
| 2013-11-14 06:00 | OD007 | OD008 | 0.17 km | 15.6 days before |
| 2014-09-03 12:00 | OD008 | OD009 | 40.17 km | 30.0 days before |
| 2015-10-03 12:00 | OD009 | OD010 | 10.50 km | 30.0 days before |
| 2016-03-12 04:30 | OD010 | OD011 | 0.61 km | 30.0 days before |
| 2016-05-22 12:00 | OD011 | OD012 | 0.49 km | 30.0 days before |
| 2016-06-04 00:00 | OD012 | OD012, from Jupiter | 6.21 km | 6.2 days before |
| 2026-11-30 23:05 | forecast | OD101, from Jupiter | 2.29 km | 1.0 days after |
| 2027-02-22 15:15 | plan | forecast, from Jupiter | 5.29 km | 1.0 days after |

At Jupiter the solutions meet 89 times, each time far from the planet. The steps there are 0.02 to 33.4 km (the largest on
2017-06-08), and each is eased over the last day before it. `juno-reference.json` lists them.

Storing the path as polynomials moves it by up to 10 km in cruise, 1 km at Jupiter, and 0.1 km near Earth and within 2,000 km of a big moon.

## Closest approaches

By the path here, joined. Heights are above the shapes the app has (AstroCore, from the IAU's report of 2015): for Jupiter the level where the
pressure is 1 bar.

| Body | Time, UTC | Path | Over latitude | Published | Difference | Where |
|---|---|---|---|---|---|---|
| Earth | 2013-10-09 19:21:24.9 | 561.1 km up | -34.1° | 558.848 km | +0.41% | JPL Horizons, notes on -61 |
| Jupiter | 2016-07-05 02:47:31.9 | 4,493.8 km up | 2.7° | 4,667 km | **-3.71%** | https://www.jpl.nasa.gov/news/nasas-juno-spacecraft-to-risk-jupiters-fireworks-for-science/ (written before the arrival) |
| Jupiter | 2016-08-27 12:50:44.1 | 4,162.8 km up | 3.8° | 4,200 km | -0.89% | https://www.jpl.nasa.gov/news/nasas-juno-successfully-completes-jupiter-flyby/ |
| Ganymede | 2021-06-07 16:56:08.7 | 1,046.0 km up | 23.6° | 1,038 km | +0.77% | JPL Horizons, notes on -61; https://science.nasa.gov/mission/juno/ (a caption) |
| Ganymede | 2021-06-07 16:56:08.7 | 1,046.0 km up | 23.6° | 1,049 km | -0.29% | https://science.nasa.gov/mission/juno/ (652 miles) |
| Ganymede | 2021-06-07 16:56:08.7 | 1,046.0 km up | 23.6° | 1,046 km | +0.00% | Duling et al. (2022), https://kups.ub.uni-koeln.de/75594/ |
| Europa | 2022-09-29 09:36:28.9 | 353.8 km up | -0.8° | 352 km | +0.52% | https://www.jpl.nasa.gov/news/nasas-juno-shares-first-image-from-flyby-of-jupiters-moon-europa |
| Io | 2023-12-30 08:36:00.8 | 1,499.7 km up | 63.7° | 1,500 km | -0.02% | https://www.jpl.nasa.gov/news/nasas-juno-gives-aerial-views-of-mountain-lava-lake-on-io |
| Io | 2024-02-03 17:48:35.1 | 1,507.3 km up | -31.5° | 1,500 km | +0.49% | https://www.jpl.nasa.gov/news/nasas-juno-gives-aerial-views-of-mountain-lava-lake-on-io |
| Jupiter | 2026-11-13 14:51:17.3 | 12,900.7 km up | 73.3° | 12,900.97 km | +0.00% | label of `spk_ref_260808_280902_260926.bsp` |
| Jupiter | 2026-11-13 14:51:17.3 | 80,110.2 km from the center | 73.3° | 80,110.47 km | +0.00% | label of `spk_ref_260808_280902_260926.bsp` |
| Thebe | 2026-12-16 05:32:00.5 | 9,207.2 km from the center |  | 9,317.4 km | **-1.18%** | label of `spk_ref_260808_280902_260926.bsp` |

## Moons

From JPL Horizons, every hour (Amalthea and Thebe every half hour), for every pass of Juno within 100,000 km, and a day to each side, over which the app glides
between them and its own orbit of the moon.

The moons are where the navigation team had them when it worked out Juno's path, so that the distance of a pass is the measured one. Asked for Juno from a moon, Horizons takes
the moon from the team's own files. Asked for the moon itself, it has JPL's usual one, a little way off. With that one Juno would pass Ganymede at 1,037 km and not 1,046 km.

| Moon | From JPL's usual one, during the passes |
|---|---|
| Io | 0.0 to 11.7 km |
| Europa | 0.0 to 1.9 km |
| Ganymede | 11.3 to 12.0 km |
| Amalthea | 0.0 to 54.1 km |
| Thebe | under 0.1 km |

Juno never comes nearer to Callisto than about 460,000 km.

Horizons named these sources:

- Amalthea (505) {source: jup365_merged}
- Callisto (504) {source: jup365_merged}
- Europa (502) {source: jup365_merged}
- Ganymede (503) {source: jup365_merged}
- Io (501) {source: jup365_merged}
- Juno (spacecraft) (-61) {source: Juno_merged}
- Thebe (514) {source: jup365_merged}

## Event sources

Pages read on 2026-12-18. Times are UTC, at the spacecraft. This part is kept by hand.

| Event | In the app | Page |
|---|---|---|
| Launch | 2011-08-05 17:19 | Liftoff at 16:25: JPL Horizons' notes on -61, and "12:25 p.m. EDT" from Cape Canaveral: https://science.nasa.gov/mission/juno/ (whose "26:25:00 UT" is a slip). The app's path starts 53 minutes later, so the clock goes to the first whole minute inside it. |
| Earth | 2013-10-09 19:21:25 | 19:21:25, 558.848 km above 34.170° S, 34.008° E, in the sea off South Africa: Horizons' notes. 19:21: https://swri.org/node/9119 (written the day before). The boost that set it on course for Jupiter: https://www.jpl.nasa.gov/news/nasas-juno-gives-starship-like-view-of-earth-flyby/ . The path is closest at 19:21:24.9. |
| Arrival at Jupiter | 2016-07-05 02:30 | 02:30, at the spacecraft: Horizons' notes. A 35-minute burn, 03:18 to 03:53 as heard on Earth: https://www.jpl.nasa.gov/news/nasas-juno-spacecraft-in-orbit-around-mighty-jupiter/ . Signals took 48 minutes: https://science.nasa.gov/mission/juno/ . Into a polar orbit: https://www.jpl.nasa.gov/news/nasas-juno-spacecraft-to-risk-jupiters-fireworks-for-science/ |
| First science pass | 2016-08-27 12:50:44 | 12:50:44: `juno_rec_orbit.orb`. Heard on Earth at 13:44, about 4,200 km above the clouds, "the first time Juno had its entire suite of science instruments activated": https://www.jpl.nasa.gov/news/nasas-juno-successfully-completes-jupiter-flyby/ |
| Ganymede | 2021-06-07 16:56:09 | June 7, 2021, orbit 34, within 1,038 km, nearer than any other craft in over 20 years: https://science.nasa.gov/mission/juno/ . 1:35 p.m. EDT (17:35), as heard on Earth 39 minutes later; Galileo in 2000: https://www.nasa.gov/missions/juno/nasas-juno-to-get-a-close-look-at-jupiters-moon-ganymede/ . 1,046 km: Duling et al. (2022), https://kups.ub.uni-koeln.de/75594/ . The path is closest at 16:56:08.7. |
| Europa | 2022-09-29 09:36:29 | 2:36 a.m. PDT (09:36), 352 km, "the closest look any spacecraft has provided at Europa since Jan. 3, 2000" (Galileo's): https://www.jpl.nasa.gov/news/nasas-juno-shares-first-image-from-flyby-of-jupiters-moon-europa . The path is closest at 09:36:28.9. |
| Io | 2023-12-30 08:36:01 | December 30, about 1,500 km, the closest "in over 20 years": https://www.jpl.nasa.gov/news/nasas-juno-to-get-close-look-at-jupiters-volcanic-moon-io-on-dec-30/ (written before it), and within 1,500 km: https://www.jpl.nasa.gov/news/nasas-juno-gives-aerial-views-of-mountain-lava-lake-on-io . "The most volcanically active world in the solar system": https://www.nasa.gov/missions/juno/nasas-juno-takes-temperature-of-jupiters-fiery-moon-io/ . A list of passes made in March 2022, so a forecast, has 08:36:01 (below). The path is closest at 08:36:00.8. |
| Io again | 2024-02-03 17:48:35 | February 3, about 1,500 km: the same pages. The orbit goes from 38 to 35 days after the first pass and to 33 after the second: the first of them. The February pass "has reduced the spacecraft's orbit around Jupiter to 33 days": https://science.nasa.gov/mission/juno/ . `juno_rec_orbit.orb` has 35.4 days from pass 57 to 58, and 32.7 to 59. The list of March 2022 has 17:48:36. The path is closest at 17:48:35.1. |
| Latest pass in the tracking | 2026-11-13 14:51:17 | Pass 89, at 14:51:17: `juno_rec_orbit.orb` of 2026-12-08. Still flying in December 2026: on December 8 JPL's navigation team made a new reconstruction of the path to November 30 (`spk_rec_261029_261130_261208.bsp.lbl`). NASA calls it an "Active Mission": https://science.nasa.gov/mission/juno/ (updated 2026-11-03). News of the year: a picture of Thebe of May 1, 2026, https://www.jpl.nasa.gov/images/pia26751-nasas-juno-misson-captures-jupiter-moon-thebe/ ; and https://www.eurekalert.org/news-releases/1149431 (Southwest Research Institute, October 27, 2026: it "is now passing through the region very close to Jupiter"). |

- NASA's and JPL's mission pages still say that the mission runs "through September 2025". No NASA page was found that announces the years after that. JPL's plan, a navigation file of
  September 2026, runs to September 2, 2028, and calls it the "Juno extended mission trajectory". Horizons' notes still have the old end, an impact on Jupiter in September 2025.
- The times of the moons are also in "Satellite close passes", a list in NASA's Planetary Data System (Atmospheres node):
  https://atmos.nmsu.edu/data_and_services/atmospheres_data/JUNO/logs/Satellite_close_passes.pdf . It has Ganymede at 16:56:08, Europa at 9:36:29, and Io at 8:36:01 and 17:48:36. It was made on
  March 23, 2022, so only Ganymede had been passed by then: the other three were forecasts. For Io no page was found that gives the times after the passes.
- Not checked: whether pass 90, on December 16, 2026, went as forecast. It is after the last tracking here.
- 558.848 km at Earth is Horizons' figure. Above Earth's flattened shape the path is 561 km up.
- 4,667 km above the clouds at the arrival was written before it. The path is 4,490 km above the 1-bar level at its closest, 02:47:32, so the message gives no distance.
- 652 miles (1,049 km) at Ganymede is in the text of NASA's mission page, and 645 miles (1,038 km) in a caption there.
- JPL's plan of September 2026 has Juno pass Thebe at 9,317 km on December 16, 2026. The newer forecast, used here, has 9,207 km.
