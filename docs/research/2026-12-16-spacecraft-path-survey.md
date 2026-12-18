# Where the stage 3 spacecraft paths come from

**Date:** 2026-12-16. Read from JPL Horizons' own notes and NASA's NAIF archive, and measured with JPL Horizons.
Dates are TDB (about a minute ahead of UTC) unless marked UTC. Distances are from the **center** of the body.

**The rule:** a line is solid only if its source says it was fitted to tracking.

**"Open" means I have not settled it.** Each is settled when its group is planned, before anything is built on it.

## Group A: Mars

| Mission | Horizons | Path starts | What JPL says | What I found |
|---|---|---|---|---|
| Pathfinder | -530 | 1997-02-04 | "Final trajectory reconstruction from nav team up to landing" | **The first two months are missing** (launched 1996-12-04). **The descent is missing too**: the file goes from 394 km up straight to the ground at 16:52. NASA has the landing at 16:56:55 UTC. Its place is 0.27° of longitude (15 km) from the one in use today; I think it is on the older Mars map grid |
| Spirit | -254 | 2003-06-10 18:31 | "Final reconstructed trajectory", with descent | Landing place within 0.4 km of the published one |
| Opportunity | -253 | 2003-07-08 04:37 | As Spirit | 0.1 km |
| Phoenix | -84 | 2007-08-04 10:47 | "Post-mission reconstruction", with descent | 0.1 km |
| Curiosity | -76 | 2011-11-26 15:52 | "Final mission reconstruction", with descent | Same place |
| InSight | -189 | 2018-05-05 12:39 | "A fit to tracking data through landing" | Same place |
| Perseverance | -168 | 2020-07-30 12:52 | "Post-launch fit to tracking data" | **Horizons' landing is 15 km from the real place.** NASA's archive has better files: `m2020_cruise_od138_v1.bsp` ("final reconstructed cruise trajectory") and `m2020_edl_v01.bsp` ("final reconstructed Entry Descent Landing"). The landing site in NASA's archive is at the published place |
| Tianwen-1 (China) | -9901491 | 2020-07-23 06:00 | "UNOFFICIAL", from volunteers; "likely accurate only for days or weeks" past November 5, 2020; ends 2021-02-10 13:06, an hour after it reaches Mars | See below |

The published places I compared with were from memory. Group A's plan has a step that reads each one from a named page.

**Tianwen-1.** The probe radioed its own position every 32 seconds, and volunteers received it, mostly with the 20 m dish at Bochum, Germany
(Daniel Estévez and AMSAT-DL, https://destevez.net/tag/tianwen/, data under CC BY 4.0). I compared JPL's copy with two of those positions:

| UTC | JPL's copy is off by |
|---|---|
| 2020-07-26 10:52 | 39 km |
| 2021-02-07 23:23 | 516 km |

So JPL's last three months are a forecast. It misses a course correction of early February. Coasting on from the radioed
position of February 7 brings the probe to 3,776 km from Mars's center (about 380 km up) on 2021-02-10 at 12:00 UTC. JPL's copy has 4,011 km at about the
same time. The pieces of JPL's copy jump by about 50 to 100 km where they meet.

**Filling Pathfinder's missing start.** I calculated the first 62 days of six other Mars missions from only Earth at launch, the craft's later position and the Sun's
gravity, and compared them with the real paths:

| Spirit | Opportunity | Phoenix | Curiosity | InSight | Perseverance |
|---|---|---|---|---|---|
| 0.070% | 0.042% | 0.018% | 0.062% | 0.080% | 0.049% |

That is the largest error as a part of the path's length: 33,000 to 133,000 km. The limit in the design is 0.3%.

## Group B: the outer planets

**Settled on 2026-12-17.** The open questions below are answered, each with its source, in `2026-12-17-cassini-huygens-sources.md` and
`2026-12-17-outer-five-sources.md`. In short: Cassini and Huygens can be solid throughout, from NASA's reconstructed files and the European descent
reconstruction (Horizons has forecasts for both). Pioneer 10 and 11 stay dashed, but for Pioneer 11 at Saturn. Galileo is solid until eight days before its end. New Horizons is
mostly solid from NASA's files. Juno is still flying, tracked to 2026-11-30.

**Group B is split in two (owner, 2026-12-17).** B1, Cassini and Huygens, is **built** and on GitHub
(2026-12-17): both craft solid from launch to the end, as the "Built" column says. B2 (Pioneer 10 and 11, Galileo with its probe, New Horizons, Juno)
is **built** on a local branch (2026-12-18), not yet tried by the owner and not pushed.

| Mission | Horizons | Dates | What JPL says | Open | Built |
|---|---|---|---|---|---|
| Pioneer 10 | -23 | 1972-03-03 to 2050 | Made from old files whose origin is "not well known". "Suitable for general historical purposes" | Not stated to be tracked, so dashed unless a better source turns up. Needs a label of its own, because "JPL design path" would be a guess | **B2, built 2026-12-18.** All dashed: "Approximate (old NASA files)", and Predicted from 1990-01-02. New: the old files are pieces that do not meet, by up to 126,512 km; the joins are eased |
| Pioneer 11 | -24 | 1973-04-06 to 2050 | As Pioneer 10. NAIF also has `p11_sat336.bsp` (R. Jacobson, 2010) for Saturn, 1979-08-20 to 09-05 | Settled: yes, "created from a fit to Doppler data" | **B2, built 2026-12-18.** Solid at Saturn, 1979-08-20 to 09-05; the rest as Pioneer 10, with jumps of up to 458,951 km |
| Galileo | -77, probe -344 | 1989-10-19 to 2003-09-30 | "Data fit: 1989 to Aug 12, 2002, baseline predicts thereafter". The probe's path is "reconstructed" | Settled: the file of 2021 is used at Jupiter, as it fits the moons as known now. The navigation team's last file is a reconstruction to 2003-09-13 | **B2, built 2026-12-18.** Galileo solid to 2003-09-13 13:58:56 UTC, then dashed to its end on 2003-09-21. The probe solid to its last data: in the fall, the height from its own sensors, the place worked out from its tracked entry and the measured wind |
| Cassini | -82 | 1997-10-15 to 2017-09-15 | Final reconstruction from 2004-07-01 | Settled: the pieces from 2001-03-07 to Saturn are forecasts in Horizons; NASA's archive has reconstructions for all of them | **B1, built 2026-12-17.** Solid from launch to its last signal, 10:32 UTC on 2017-09-15: NAIF's reconstructed files to 2004-07-01 14:00, then Horizons |
| Huygens | -150 | 2004-12-25 to 2005-01-14 | "Currently still the PREDICTED descent trajectory, not the actual descent" | Settled: the coast is reconstructed in NAIF's `050214R` file, and the descent is published by the Huygens team (NASA's Planetary Data System, 2007) | **B1, built 2026-12-17.** Solid from the separation to the ground; lands at 10.573° S, 167.665° E (2011) |
| New Horizons | -98 | 2006-01-19 to 2050 | Tracking up to 2026-07-20 | Settled: a "pred" file is fitted to tracking up to a date in its notes. NASA's archive has reconstructions for most years | **B2, built 2026-12-18.** Solid from launch to 2026-07-20: NASA's files to January 2024, then Horizons. Dashed after that |
| Juno | -61 | 2011-08-05 to 2028-09 | Reconstructed to 2026-11-23, "planning prediction" after | Settled: the last reconstructed file runs to 2026-11-30 | **B2, built 2026-12-18.** Solid to 2026-11-30. Then dashed: JPL's forecast of November 23, 2026, then its plan to 2028-09-02 |

## Group C: Venus, Mercury, comets and asteroids

| Mission | Horizons | Dates | What JPL says | Open |
|---|---|---|---|---|
| Mariner 2 | -2 | 1962-08-27 to 1963-01-01 | Fitted to the tracking at Venus, then worked backward to Earth with one assumed burn | Solid near Venus; before that it is calculated |
| MESSENGER | -236 | 2004-08-03 to 2015-04-30 | Provided by Johns Hopkins APL | Nothing about tracking; read the archive's notes |
| BepiColombo | -121 | 2018-10-20 to 2027-04-11 | Fit through 2026-12-14, prediction after | It reached Mercury in November 2026. Newest mission of all |
| NEAR Shoemaker | -93 | 1996-02-19 to 2010 | JPL navigation solutions with "maneuver reconstruction" | Two days after launch are missing |
| Rosetta | -226 | 2004-03-02 to 2016-10-05 | Merged ESA files, several named "PREDICT" | Which are fits? Philae's path is not at JPL |
| Hayabusa2 | -37 | 2014-12-03 to 2027-03-05 | Fit to tracking through 2026-12-01 | Horizons does not give positions from asteroid Ryugu |
| OSIRIS-REx | -64 | 2016-09-08 to 2030-03 | Chain of navigation solutions | Horizons has no data from March to July 2018 in its list; check |
| Dawn | -203 | 2007-09-27 to 2043 | "Final reconstruction from tracking data" to 2018-10-31, prediction after | |

## Group D: the Moon

| Mission | Horizons | Dates | What JPL says | Open |
|---|---|---|---|---|
| Artemis I | -1023 | 2022-11-16 to 12-11 | "As flown", NASA Johnson navigation | |
| Artemis II | -1024 | 2026-04-02 to 04-10 | Chain of NASA and JPL navigation solutions, from 3 h 24 min after launch | |
| Chandrayaan-3 | -158 lander, -169 orbiter | 2023-07-14 to 09-06 | Chain of ISRO and JPL navigation solutions | |

## Closest approaches measured in JPL's data

| Craft | Body | When | From center |
|---|---|---|---|
| Pioneer 10 | Jupiter | 1973-12-04 02:26 | 203,122 km |
| Pioneer 11 | Jupiter; Saturn | 1974-12-03 05:21; 1979-09-01 16:30 | 113,514 km; 80,861 km |
| Galileo | Venus; Earth; Earth; Jupiter | 1990-02-10 06:00; 1990-12-08 20:35; 1992-12-08 15:09; 1995-12-07 21:54 | 22,175; 7,342; 6,681; 286,030 km |
| Cassini | Venus; Venus; Earth; Jupiter; Saturn | 1998-04-26; 1999-06-24; 1999-08-18; 2000-12-30; 2004-07-01 02:39 | 6,337; 6,654; 7,568; 9,794,457; 80,230 km |
| New Horizons | Jupiter; Pluto; Arrokoth | 2007-02-28 05:44; 2015-07-14 11:50; 2019-01-01 05:35 | 2,304,505; 13,680; 3,561 km |
| Juno | Earth; Jupiter; Ganymede; Europa; Io | 2013-10-09 19:23; 2016-07-05 02:48; 2021-06-07 16:56; 2022-09-29 09:38; 2023-12-30 08:37 | 6,942; 75,979; 3,692; 1,984; 3,331 km |
| Mariner 2 | Venus | 1962-12-14 19:54 | 40,949 km |
| MESSENGER | Earth; Venus twice; Mercury three times; arrival | 2005-08-02 to 2011-03-18 | 8,715; 9,039; 6,396; 2,643; 2,644; 2,667; 2,719 km |
| BepiColombo | Earth; Venus twice; Mercury six times | 2020-04-10 to 2025-01-08 | 19,064; 16,775; 6,604; 2,640; 2,646; 2,678; 2,604; 40,066; 2,736 km |
| NEAR | Mathilde; Earth | 1997-06-27; 1998-01-23 | 1,211; 6,911 km |
| Rosetta | Earth; Mars; Steins | 2005-03-04; 2007-02-25; 2008-09-05 | 8,334; 3,656; 588 km |
| Hayabusa2 | Earth; Earth (capsule) | 2015-12-03; 2020-12-05 | 9,521; 6,712 km |
| OSIRIS-REx | Earth; Earth (capsule) | 2017-09-22; 2023-09-24 | 23,592; 7,152 km |
| Dawn | Mars | 2009-02-18 | 3,939 km |
| Artemis I | Moon, twice | 2022-11-21 12:58; 2022-12-05 16:45 | 1,868; 1,867 km |
| Artemis II | Moon | 2026-04-06 23:01 | 8,282 km |

Cassini's and Huygens' events are compared with published distances in `CASSINI-CREDITS.md` ("Event sources"); the disagreements are items 23 to 37 of
`scientific-inconsistencies.md`. Those of the B2 missions are in their own credits pages, and the disagreements are items 38 to 66.

## Size

Measured by fitting a stretch of each mission's orbits and scaling it up. Every orbit of every mission fits, so none has to be left out for size.

| Mission | Estimate |
|---|---|
| MESSENGER, 4 years around Mercury | 3.8 MB |
| Cassini, 13 years around Saturn | 0.7 MB (built: all of `cassini.paths`, both craft and Saturn's moons during the close passes, is 1.5 MB) |
| Juno and Galileo | 0.5 MB each (built: 0.9 MB and 0.6 MB, with the moons and asteroids they passed) |
| Pioneer 10 and 11; New Horizons | (not estimated; built: 0.4 MB and 0.1 MB) |
| OSIRIS-REx, Rosetta | 0.2, 0.1 MB |
| Artemis I, Artemis II, Chandrayaan-3 | 0.1 MB or less each |

The moons and asteroids they visit are not included. The limit in the design is 20 MB for everything.
