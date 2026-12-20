# Paths of Rosetta and Philae: sources and credits

`rosetta.paths` is made by `tools/missions/build_rosetta_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: ESA, its flight dynamics team at ESOC, and the ESA SPICE Service; Philae: CNES (SONC), DLR, and B. Grieger and the 7Dwarfs group. The files are from ESA's SPICE archive, at NAIF.

**Solid** near Earth in 2005, near Mars in 2007, and from 2014 to the end, as ESA says that those files are reconstructed. The rest of the cruise file is "predicted and reconstructed", and it does not say
which part is which, so it is dashed. It was made on February 28, 2011: from then on it is a forecast, through the years in which Rosetta slept. Philae's fall is dashed, as it is worked out from the release. Its
bounces are solid: they are held to pictures of the lander and its shadow, to a print on the ground, and to the times that the lander felt.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -226 | 2004-03-02 09:26 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Earth |
| -226 | 2004-03-05 09:26 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2005-03-02 09:37 | Tracked | `ORER_______________00031.BSP` | Sun |
| -226 | 2005-03-02 22:10 | Tracked | `ORER_______________00031.BSP` | Earth |
| -226 | 2005-03-06 22:10 | Tracked | `ORER_______________00031.BSP` | Sun |
| -226 | 2005-03-07 11:00 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2007-01-23 22:56 | Tracked | `ORMR_______________00052.BSP` | Sun |
| -226 | 2007-02-22 01:59 | Tracked | `ORMR_______________00052.BSP` | Mars |
| -226 | 2007-02-28 01:59 | Tracked | `ORMR_______________00052.BSP` | Sun |
| -226 | 2007-03-01 16:00 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2007-10-10 12:05 | Approximate (ESA's mission file) | `ORFR_______________00067.BSP` | Sun |
| -226 | 2007-11-10 20:58 | Approximate (ESA's mission file) | `ORFR_______________00067.BSP` | Earth |
| -226 | 2007-11-16 20:58 | Approximate (ESA's mission file) | `ORFR_______________00067.BSP` | Sun |
| -226 | 2007-12-12 09:52 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2008-09-03 18:39 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` and `ORHO_______________00077.BSP` | Steins |
| -226 | 2008-09-07 18:39 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2009-10-15 17:01 | Approximate (ESA's mission file) | `ORGR_______________00096.BSP` | Sun |
| -226 | 2009-11-10 07:46 | Approximate (ESA's mission file) | `ORGR_______________00096.BSP` | Earth |
| -226 | 2009-11-16 07:46 | Approximate (ESA's mission file) | `ORGR_______________00096.BSP` | Sun |
| -226 | 2010-01-21 00:00 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2010-07-07 15:46 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` and `ORHS_______________00109.BSP` | Lutetia |
| -226 | 2010-07-13 15:46 | Approximate (ESA's mission file) | `ORHR_______________00122.BSP` | Sun |
| -226 | 2011-03-01 00:00 | Predicted | `ORHR_______________00122.BSP`, its forecast | Sun |
| -226 | 2014-01-01 00:00 | Tracked | `RORB_DV_257_03___T19_00345.BSP` | Sun |
| -226 | 2014-07-20 00:00 | Tracked | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP` | comet 67P |
| -226800 | 2014-11-12 08:36 | Calculated | `LORB_SUN_J2000_SDL_V1_1.BSP` and `CORB_DV_257_03___T19_00345.BSP` | comet 67P |
| -226800 | 2014-11-12 15:35 | Tracked | `LORB_C_G_FIXED_RBD_7_V2_0.BSP` | comet 67P |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORHR_______________00122.BSP | `0d9673ba5458da8c0e22fc474e95972218a6cd04d7f3c86cced51336e4f75376` | From launch to the comet: "predicted and reconstructed cruise ephemeris". It does not say which part is which. Made on 2011-02-28. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORER_______________00031.BSP | `5951829f2674edb97b5d9c67afbee6cc44f2cc69ec535b214a4aa03dcc1f90b6` | "Reconstructed ephemeris of 1st Earth flyby." |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORMR_______________00052.BSP | `cf47d9c4aa8cbfebac2b60086e2b47361dd491a350935f99d8790ed63d4a50f3` | "Reconstructed ephemeris of Mars flyby." Made on 2007-03-01, four days after it; what it has after that day is not used. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORFR_______________00067.BSP | `0f3d2dca70017f130380d46568486d338a355c801387469e401528da93864476` | "Predicted ephemeris of 2nd Earth flyby." It was made on 2008-02-19, three months after it. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORGR_______________00096.BSP | `0aa95e3a2015e646589b67dee1b27ee259167050b242447a98a656e3652246b8` | "Predicted ephemeris of 3rd Earth flyby." It was made on 2010-02-01, three months after it. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORHO_______________00077.BSP | `b6a8efa018b1eb22c9a7e96b0d908a5120aeb70c262eb627f0af0d8fab03bcd4` | Where the flight team had Steins. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/ORHS_______________00109.BSP | `ff748caacf44fa1829ce5e415deb1e0115e7711c5b44b875cd0feae4aab4fce3` | Where the flight team had Lutetia. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/RORB_DV_257_03___T19_00345.BSP | `db44973cd562eed33830092466c4c2b5bde785dfd12985ab2e34bc5803c77524` | At the comet: see below. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/CORB_DV_257_03___T19_00345.BSP | `245ef0d7142e7d9b8466e6ae37eb9a6dc5ba8521f4b9877ebf93deef4e1afda3` | Where the flight team had the comet, made with it. |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/LORB_SUN_J2000_SDL_V1_1.BSP | `33209e5d4d293cd36f4207728270049d6f7089b2c87a88ba4a0cf762fe72c868` | Philae from its release to the first touch: "reconstructs the descent trajectory". |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/LORB_C_G_FIXED_RBD_7_V2_0.BSP | `17e399207c8f3b1008e57e9de556ec277e131c2a5d288f84f049376a0cbbfcdc` | Philae from touch to touch: "to date most reliable reconstruction". |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/spk/SPICE_PHILAE_CFF_SONC_V2_0.BSP | `d08e65b0c53b4cc63ab2bf17d799bd5582100c53ab024e36ef6bcf436c7c3b5b` | Where Philae rests: "The position that this file provides is final." |
| https://naif.jpl.nasa.gov/pub/naif/ROSETTA/kernels/ck/CATT_DV_257_03_______00344.BC | `b4fab9936f22927da942b6ad953c0f038c38e495e0f238d1133013534e1467ea` | How the comet turned, by the flight team. |

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2004-03-05 02:54 | `ORHR_______________00122.BSP`, from Earth | `ORHR_______________00122.BSP`, from Earth | 7.2 km | 1.0 days before |
| 2004-03-27 19:21 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 16.9 km | 11.2 days before |
| 2004-04-15 09:06 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 67.0 km | 9.3 days before |
| 2004-05-10 21:28 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 54.2 km | 12.8 days before |
| 2004-05-16 21:19 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 16.2 km | 3.0 days before |
| 2004-05-16 21:36 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 36.4 km | 0.0 days before |
| 2004-07-03 20:10 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 4.8 km | 24.0 days before |
| 2004-07-31 06:19 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 5.7 km | 13.7 days before |
| 2004-09-05 06:02 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 1.6 km | 18.0 days before |
| 2004-09-30 16:16 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 4.3 km | 12.7 days before |
| 2004-10-25 04:12 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 2.3 km | 12.2 days before |
| 2004-12-02 04:00 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 4.2 km | 19.0 days before |
| 2005-01-03 03:07 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 1.9 km | 16.0 days before |
| 2005-02-17 14:02 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 4.7 km | 22.7 days before |
| 2005-03-02 09:37 | `ORHR_______________00122.BSP`, from Sun | `ORER_______________00031.BSP`, from Sun | 774 m | 6.4 days before |
| 2005-03-07 11:00 | `ORHR_______________00122.BSP`, from Sun | `ORER_______________00031.BSP`, from Sun | 851 m | 17.6 days after |
| 2005-04-11 13:26 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 3.4 km | 17.6 days before |
| 2005-05-17 01:03 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 8.3 km | 17.7 days before |
| 2005-07-15 01:03 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 10.6 km | 29.5 days before |
| 2005-09-01 07:03 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 4.8 km | 24.1 days before |
| 2005-12-08 05:07 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 29.7 km | 30.0 days before |
| 2006-05-24 00:07 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 46.7 km | 30.0 days before |
| 2006-08-01 00:00 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 114 km | 30.0 days before |
| 2006-08-24 01:07 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 18.8 km | 11.5 days before |
| 2006-09-29 02:53 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 74.8 km | 18.0 days before |
| 2006-10-18 23:37 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 1.4 km | 9.9 days before |
| 2006-11-13 23:16 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 1.4 km | 13.0 days before |
| 2006-11-26 00:16 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 2.5 km | 6.0 days before |
| 2007-01-23 22:56 | `ORHR_______________00122.BSP`, from Sun | `ORMR_______________00052.BSP`, from Sun | 1.7 km | 29.5 days before |
| 2007-02-22 05:04 | `ORMR_______________00052.BSP`, from Mars | `ORMR_______________00052.BSP`, from Mars | 2.2 km | 0.1 days before |
| 2007-03-01 16:00 | `ORHR_______________00122.BSP`, from Sun | `ORMR_______________00052.BSP`, from Sun | 32.7 km | 28.1 days after |
| 2007-04-26 22:25 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 3.1 km | 28.1 days before |
| 2007-06-05 18:56 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 199 km | 19.9 days before |
| 2007-09-04 17:14 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 108 km | 30.0 days before |
| 2007-10-10 12:05 | `ORHR_______________00122.BSP`, from Sun | `ORFR_______________00067.BSP`, from Sun | 1.5 km | 17.9 days before |
| 2007-11-14 17:16 | `ORFR_______________00067.BSP`, from Earth | `ORFR_______________00067.BSP`, from Earth | 435 m | 1.0 days before |
| 2007-12-04 23:04 | `ORFR_______________00067.BSP`, from Sun | `ORFR_______________00067.BSP`, from Sun | 2.3 km | 9.0 days before |
| 2007-12-12 09:52 | `ORFR_______________00067.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 1.6 km | 3.7 days before |
| 2008-03-24 08:47 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 11.6 km | 30.0 days before |
| 2008-07-06 22:12 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 18.5 km | 30.0 days before |
| 2008-09-03 18:39 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP` and `ORHO_______________00077.BSP`, from Steins | 38.4 km | 29.4 days before |
| 2008-09-07 18:39 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP` and `ORHO_______________00077.BSP`, from Steins | 39.3 km | 1.8 days after |
| 2008-09-11 10:02 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 10.6 km | 1.8 days before |
| 2009-01-27 21:01 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 80.9 km | 30.0 days before |
| 2009-09-08 15:50 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 27.9 km | 30.0 days before |
| 2009-09-25 20:43 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 7.6 km | 8.6 days before |
| 2009-10-15 17:01 | `ORHR_______________00122.BSP`, from Sun | `ORGR_______________00096.BSP`, from Sun | 1.8 km | 9.9 days before |
| 2009-11-08 23:06 | `ORGR_______________00096.BSP`, from Sun | `ORGR_______________00096.BSP`, from Sun | 397 m | 12.1 days before |
| 2010-01-21 00:00 | `ORGR_______________00096.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 43.2 km | 30.0 days before |
| 2010-02-11 17:14 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 4.9 km | 10.9 days before |
| 2010-07-07 15:46 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP` and `ORHS_______________00109.BSP`, from Lutetia | 28.4 km | 30.0 days before |
| 2010-07-13 15:46 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP` and `ORHS_______________00109.BSP`, from Lutetia | 28.8 km | 0.9 days after |
| 2010-07-15 10:18 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 145 km | 0.9 days before |
| 2010-09-16 04:07 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 573 km | 30.0 days before |
| 2010-11-13 01:12 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 104 km | 28.9 days before |
| 2010-11-24 19:15 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 20.5 km | 5.9 days before |
| 2010-12-21 23:06 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 19.0 km | 13.6 days before |
| 2011-01-25 21:06 | `ORHR_______________00122.BSP`, from Sun | `ORHR_______________00122.BSP`, from Sun | 2.7 km | 17.5 days before |
| 2014-01-01 00:00 | `ORHR_______________00122.BSP`, its forecast, from Sun | `RORB_DV_257_03___T19_00345.BSP`, from Sun | 902 km | 30.0 days before |
| 2014-01-27 01:01 | `RORB_DV_257_03___T19_00345.BSP`, from Sun | `RORB_DV_257_03___T19_00345.BSP`, from Sun | 13.7 km | 13.0 days before |
| 2014-03-20 18:36 | `RORB_DV_257_03___T19_00345.BSP`, from Sun | `RORB_DV_257_03___T19_00345.BSP`, from Sun | 6.3 km | 26.4 days before |
| 2014-05-21 19:50 | `RORB_DV_257_03___T19_00345.BSP`, from Sun | `RORB_DV_257_03___T19_00345.BSP`, from Sun | 14.4 km | 30.0 days before |
| 2014-07-04 08:31 | `RORB_DV_257_03___T19_00345.BSP`, from Sun | `RORB_DV_257_03___T19_00345.BSP`, from Sun | 1.3 km | 21.8 days before |
| 2014-07-13 00:00 | `RORB_DV_257_03___T19_00345.BSP`, from Sun | `RORB_DV_257_03___T19_00345.BSP`, from Sun | 2.8 km | 4.3 days before |
| 2014-07-20 00:00 | `RORB_DV_257_03___T19_00345.BSP`, from Sun | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 1,280 km | 3.5 days before |
| 2014-08-02 22:26 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 217 m | 1.0 days before |
| 2014-11-16 07:41 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 20 m | 1.0 days before |
| 2015-02-07 02:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 23 m | 1.0 days before |
| 2015-02-17 01:05 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 14 m | 1.0 days before |
| 2015-02-28 01:03 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 27 m | 1.0 days before |
| 2015-03-04 01:03 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 38 m | 1.0 days before |
| 2015-04-01 13:05 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 464 m | 1.0 days before |
| 2015-04-04 01:05 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 64 m | 1.0 days before |
| 2015-04-08 13:04 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 89 m | 1.0 days before |
| 2015-04-11 01:12 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 89 m | 1.0 days before |
| 2015-04-15 01:04 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 88 m | 1.0 days before |
| 2015-04-29 01:04 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 100 m | 1.0 days before |
| 2015-05-13 01:44 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 11 m | 1.0 days before |
| 2015-05-20 01:44 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 60 m | 1.0 days before |
| 2015-05-27 13:55 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 41 m | 1.0 days before |
| 2015-06-03 01:44 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 15 m | 1.0 days before |
| 2015-06-10 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 138 m | 1.0 days before |
| 2015-06-24 03:55 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 296 m | 1.0 days before |
| 2015-07-01 01:52 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 101 m | 1.0 days before |
| 2015-07-08 01:51 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 57 m | 1.0 days before |
| 2015-07-15 01:52 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 118 m | 1.0 days before |
| 2015-07-22 01:51 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 903 m | 1.0 days before |
| 2015-08-05 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 793 m | 1.0 days before |
| 2015-08-19 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 145 m | 1.0 days before |
| 2015-08-26 01:45 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 98 m | 1.0 days before |
| 2015-09-02 10:14 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 122 m | 1.0 days before |
| 2015-09-09 01:44 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 589 m | 1.0 days before |
| 2015-09-16 01:45 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 1.1 km | 1.0 days before |
| 2015-10-07 01:45 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 1.7 km | 1.0 days before |
| 2015-10-14 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 1.1 km | 1.0 days before |
| 2015-10-21 01:45 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 789 m | 1.0 days before |
| 2015-10-24 01:56 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 15 m | 1.0 days before |
| 2015-11-04 01:44 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 34 m | 1.0 days before |
| 2015-11-11 01:54 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 41 m | 1.0 days before |
| 2015-11-18 01:53 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 40 m | 1.0 days before |
| 2015-11-25 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 24 m | 1.0 days before |
| 2015-12-09 01:53 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 11 m | 1.0 days before |
| 2015-12-16 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 25 m | 1.0 days before |
| 2015-12-23 01:42 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 11 m | 1.0 days before |
| 2016-01-06 01:43 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 14 m | 1.0 days before |
| 2016-02-20 01:41 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 13 m | 1.0 days before |
| 2016-04-11 13:56 | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | `RORB_DV_257_03___T19_00345.BSP` and `CORB_DV_257_03___T19_00345.BSP`, from comet 67P | 51 m | 1.0 days before |

Beside a world, 82 more joins were moved by 7.2 km at most; those of 10 m or less are not in the table.

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Earth | 2005-03-04 22:09:14.1 | 1,954 km from the surface | 1,954.74 km | -0.06% | ESA: https://www.esa.int/Newsroom/Press_Releases/Rosetta_performs_ESA_s_closest-ever_Earth_fly-by |
| Mars | 2007-02-25 01:57:59.3 | 252 km from the surface | 250.6 km | +0.52% | https://sci.esa.int/web/rosetta/-/40724-rosetta-status-report-no-76 |
| Earth | 2007-11-13 20:57:23.0 | 5,295 km from the surface | 5,301 km | -0.12% | planned: https://sci.esa.int/web/rosetta/-/41758-rosetta-second-earth-swing-by |
| Steins | 2008-09-05 18:38:20.1 | 803 km from the center | 800 km | +0.32% | https://sci.esa.int/web/rosetta/-/43369-rosetta-status-report-no-104 |
| Earth | 2009-11-13 07:45:40.0 | 2,480 km from the surface | 2,480 km | -0.02% | https://sci.esa.int/web/rosetta/-/46261-preliminary-science-results-from-the-3rd-earth-swingby |
| Lutetia | 2010-07-10 15:44:54.7 | 3,168 km from the center | 3,162 km | +0.19% | navigation of July 5: https://sci.esa.int/web/rosetta/-/47449-lutetia-flyby-navigation-campaign-up-to-7-july-2010 |

## The jumps in ESA's files

ESA explains them in the file: orbits are fitted to one batch of observations after another, and where two batches join, "the orbital data are different within the uncertainty with which the
orbit can be determined". The cruise file has 45 of more than 0.5 km, the largest of 573 km. From the comet's center there are 83 of more than 1 m since 2014. All are in the table
of joins below 10 m or above: the earlier part is eased onto the later one.

## On the comet

The app's shape is the one by Gaskell and others (SHAPES-CREDITS.md). ESA's place for the end of Rosetta is 11 m below it, and that of Philae 2 m below. Both rest on the shape, at the
nearest point: the last hour of Rosetta and the last five minutes of Philae are moved to end there. Between its touches Philae's path goes at most 5 m into the shape, at 16:19:59, where it hit
a cliff, and at most 127 m above the ground below it. The fall, worked out from the release, ends 10 seconds late and 9 m from the first touch. It is eased onto that.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- 21 Lutetia (A852 VA) {source: JPL#146}
- 2867 Steins (1969 VC) {source: JPL#97}
- 67P/Churyumov-Gerasimenko {source: JPL#K284/1}

## Event sources

Pages read on 2026-12-20. Times are UTC, at the spacecraft unless marked "heard". This part is kept by hand. `sci` is https://sci.esa.int/web/rosetta/-/ and `esa`
https://www.esa.int/Science_Exploration/Space_Science/Rosetta/ .

| Event | In the app | Page |
|---|---|---|
| Launch | 2004-03-02 09:26 | Liftoff at 07:17:51 from Kourou: `sci`34797-rosetta-status-report-no-1 . The file starts two hours later. |
| Earth | 2005-03-04 22:09:14 | 22:09:14, 1,954.74 km: https://www.esa.int/Newsroom/Press_Releases/Rosetta_performs_ESA_s_closest-ever_Earth_fly-by . The path is closest at 22:09:14.1. |
| Mars | 2007-02-25 01:57:59 | 01:57:59, 250.6 km above the radius of the equator: `sci`40724-rosetta-status-report-no-76 . The path has 251.9 km there, and 261 km above the ground of Mars below, which is flattened: that is what the app says. |
| Earth again | 2007-11-13 20:57:23 | 20:57, 5,301 km, as planned: `sci`41758-rosetta-second-earth-swing-by . No page with the figures after it was found. The path has 5,295 km above the radius of the equator. |
| Steins | 2008-09-05 18:38:20 | 18:38, 800 km: `sci`43369-rosetta-status-report-no-104 . Like a diamond: `esa`Steins_A_diamond_in_the_sky |
| Earth, the third time | 2009-11-13 07:45:40 | 07:45:40: `sci`45907-rosetta-status-report-no-124 . About 2,480 km: `sci`46261-preliminary-science-results-from-the-3rd-earth-swingby |
| Lutetia | 2010-07-10 15:44:55 | 15:44:57: `sci`47448-rosetta-status-report-no-141 . 3,162 km, and its longest side of about 130 km: `esa`Rosetta_triumphs_at_asteroid_Lutetia . The path has 3,168 km from the center. |
| Rosetta wakes up | 2014-01-20 18:18 | Heard at 18:18, after 31 months, 9 million km from the comet: https://www.esa.int/Newsroom/Press_Releases/Rosetta_ESA_s_sleeping_beauty_wakes_up_from_deep_space_hibernation |
| At the comet | 2014-08-06 12:00 | August 6, 100 km from the surface, after three flybys of Earth and one of Mars: https://www.esa.int/Newsroom/Press_Releases/Rosetta_arrives_at_comet_destination . No time was found, so noon is the app's choice. |
| Philae is released | 2014-11-12 08:35:01 | 08:35, 22.5 km from the center: `esa`Rosetta_and_Philae_separation_confirmed . 08:35:00: the file. |
| First touch | 2014-11-12 15:34:04 | 15:34, and the harpoons did not fire: `esa`Three_touchdowns_for_Rosetta_s_lander . 15:34:03.98: the file of the bounces. |
| Against a cliff | 2014-11-12 16:20 | It "collided with a cliff edge and tumbled": https://www.esa.int/About_Us/ESAC/Philae_s_second_touchdown_site_discovered_at_skull-top_ridge . The time is that of the file, where the first hop ends. |
| Philae comes to rest | 2014-11-12 17:31:17 | 17:32: `esa`Three_touchdowns_for_Rosetta_s_lander . 17:31:17: the file. In the shadow of a cliff: `esa`Pioneering_Philae_completes_main_mission_before_hibernation |
| Philae falls silent | 2014-11-15 00:36 | 00:36: `esa`Rosetta_s_lander_Philae_wakes_up_from_hibernation . Nearly 57 hours of work: `esa`Pioneering_Philae_completes_main_mission_before_hibernation |
| Closest to the Sun | 2015-08-13 02:03 | 02:03, 186 million km: `esa`Rosetta_s_big_day_in_the_Sun . The path is 327 km from the comet then. |
| Philae is found | 2016-09-02 20:00 | Pictures of September 2 from 2.7 km, with the body and two legs, in a dark crack: `esa`Philae_found . No time is given; the path is as near as that about 20:00. |
| Rosetta comes down | 2016-09-30 10:39:34 | 10:39:34 by the reconstruction, at Sais: https://blogs.esa.int/rosetta/2016/12/15/rosettas-last-words-science-descending-to-a-comet/ . About 0.9 m/s was forecast: `esa`Rosetta_s_grand_finale_frequently_asked_questions . The path has 0.88 m/s. |

- The second touch is at 17:25:26 in the file of the bounces, made in 2019. In 2020 ESA found marks on another ridge and puts it at 17:23:48 (the page of the cliff, above). No newer path was found, so the app
  shows the older one, and its message gives no time.
- Philae's signals of June and July 2015 are not among the events.
