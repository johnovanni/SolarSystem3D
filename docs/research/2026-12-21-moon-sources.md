# The Moon: where the paths come from

Read on 2026-12-21 for the plan of stage 3D. Requests used the user agent `SolarSystem3D-tools`. "Horizons" is JPL Horizons, read through its API; "NAIF" is NASA's archive of
SPICE files, https://naif.jpl.nasa.gov/pub/naif/ . The full notes behind the Apollo and Chang'e sections are in `2026-12-21-apollo-trajectory-notes.md` and
`2026-12-21-change-trajectory-notes.md`, where every figure is tagged by how it was read.

## What Horizons has at the Moon

Horizons' list of bodies (`COMMAND='MB'`) has these craft at the Moon: Artemis I (-1023), Artemis II (-1024), Chandrayaan-1 (-86), Chandrayaan-2 orbiter and lander (-152, -153),
Chandrayaan-3 lander and propulsion module (-158, -169), Danuri (-155), GRAIL-A and -B (-177, -181), LRO (-85), LADEE (-12), Lunar Prospector (-25), Clementine (-40), SLIM (-240),
CAPSTONE (-1176), Lunar Trailblazer (-242), THEMIS-B and -C (ARTEMIS P1 and P2), EQUULEUS and OMOTENASHI. For Apollo it has only the third stages (S-IVB of Apollo 8 to 12) and
Apollo 10's lunar module ascent stage "Snoopy" (-399101). **No Chang'e craft** (only the boosters of Chang'e 3, 4 and 5-T1), and none of the private landers.

## Artemis I (NASA, 2022)

- Horizons -1023 (revised April 7, 2026): one file, `Post_TLI_Orion_AsFlown_20221213_EPH_OEM`, "Post-launch Orion trajectory data from NASA/JSC navigation", 2022-11-16 08:46 to
  12-11 17:20 TDB. **"As flown": solid.**
- Launched 2022-11-16 06:47:44 UTC. Trans-lunar injection at launch + 1 h 29 min 27 s (18-minute burn). Closest to the Moon "~97 km" in the notes; the survey of 2026-12-16 measured
  1,868 km from the Moon's center on 2022-11-21 12:58 and 1,867 km on 12-05 16:45. Distant retrograde orbit days 10 to 15. Splashdown off Baja California 2022-12-11 17:40:30 UTC.
- The path begins about two hours after launch, after the trans-lunar injection.

## Artemis II (NASA, 2026, with crew)

- Horizons -1024 (revised April 20, 2026): 15 files from NASA/JSC and JPL navigation, chained, from 2026-04-02 01:59 (Orion's separation from its upper stage, 3 h 24 min after
  launch) to 04-10 23:51 TDB. Names such as `Orion_OEM_20260402_1414.V0.1`, `traj_em2_260404-260406_260405_od011v1`, `JPL_od014v1_260406_07_dco096_0515` and
  `NoBurn_Orion_OEM_20260404_2046.V0.1`. **A chain of navigation solutions, each carried on to the next: solid, with joins measured like Akatsuki's.** Whether the "NoBurn" piece is a
  forecast is to be checked.
- Events from Horizons' notes: launch 2026-04-01 22:35:12 UTC; trans-lunar injection 04-02 23:49 to 23:54 (388 m/s); course correction OTC-3 04-06 03:03; closest to the Moon's
  center 04-06 23:01, 8,282 km; farthest from Earth's center 04-06 23:05, 413,146.2 km; entry interface 04-10 23:53 (122 km up); splashdown off Baja California 04-11 00:07.

## Chandrayaan-3 (India, 2023)

- Horizons -158 (lander Vikram) and -169 (propulsion module): "Post-launch trajectories from ISRO/JPLNAV", 19 files for the lander from 2023-07-14 09:25 to 09-06 12:31 TDB, and for
  the module to 2023-11-10 07:00 TDB, when it left the Moon for Earth orbit. File names carry the burns (`EBN-4`, `LBN-4`, `LBN-5`, `DEOR-1`, `DEOR-2`). **Solid.**
- Launched 2023-07-14 09:05 UTC into an Earth orbit of 170 × 36,500 km. Planned lunar orbit 100 km, polar. Landing 2023-08-23 12:32 UTC at 69.373°S, 32.319°E, "Shiv Shakti Point".
  The propulsion module "was moved from lunar sphere of influence to Earth orbit on November 10, 2023".

## GRAIL (NASA, 2011 to 2012)

- Horizons -177 (GRAIL-A, "Ebb") and -181 (GRAIL-B, "Flow"): JPL Navigation, five files each, 2011-09-10 to 2012-12-17. **Solid.**
- Both launched on one Delta II. A 3.5-month low-energy transfer by way of the Sun-Earth L1 point; insertions a day apart; then near-circular polar orbits about 50 km up, 113 minutes
  round; a 90-day science phase and an extended one.
- Impact sites, from Horizons' notes (MOON_ME_DE421): GRAIL-A 75.609°N, 333.413°E at 2012-12-17 22:29:54.4 TDB; GRAIL-B 75.654°N, 333.157°E at 22:30:23.1 TDB. That is 22:28:48 and
  22:29:17 UTC.
- About 4,400 orbits each. Size not yet measured; by Magellan's file (1.8 MB for its orbits) I expect 2 to 3 MB for both.

## Apollo 8 and 10 to 17 (NASA, 1968 to 1972)

- **No tracked path for most of it.** The mission reports give a table of "Trajectory Parameters" at each burn and event: time, latitude, longitude, height, speed, the angle of the
  path to the horizon and its heading. That is a full position and speed at each of those moments. Lunar heights are measured above a sphere through the landing site, not the mean
  radius; heights are in nautical miles and speeds in ft/s. All nine reports have the table; the rows for the trans-lunar injection, lunar orbit insertion, trans-Earth injection
  and entry interface agree with NASA's "Apollo by the Numbers" (SP-4029), except a few ft/s at the injection for Apollo 14 and 15. Apollo 13's agrees exactly with Boeing's AS-508
  report.
- Reports and tables now at `https://apollojournals.org/alsj/...` and `/afj/...` (the old nasa.gov addresses give 404).
- **Tracked pieces:** NAIF `APOLLO/kernels/spk/apollo15-1.bsp`, Apollo 15's command module (-915) around the Moon from 1971-07-30 01:00 to 08-01 14:30 (gap 07-30 20:00 to 20:30),
  "new Apollo 15 Lunar Command Module orbits created by Alex Konopliv (JPL)". NAIF `a16_subsat_ssd_lp150q.bsp`, Apollo 16's subsatellite. ESA's GitHub `esaSPICEservice/Apollo15`
  has `apollo_gray_cowell.bsp`, Apollo 15's command module from just after orbit insertion to after leaving the Moon, with no notes on how it was made; it is 3 to 11 km from NAIF's.
- **Landing sites:** LRO's measured places (Wagner and others, 2017, LROC product ANTHROPOGENIC_OBJECTS), for example Apollo 11 0.67416°N, 23.47314°E.
- Launch, landing, lift-off and splashdown times are in the notes, each checked against SP-4029.

## Chang'e 3 to 6 (China, 2013 to 2024)

- **Nothing tracked.** No state vectors or path files are published. Volunteers tracked the Chang'e 5 orbiter for a day in December 2020 (a poor fit), and found the Chang'e 6
  orbiter at the Sun-Earth L2 point in September 2024; neither is enough to draw.
- Landing sites measured by LRO: Chang'e 4 45.457°S, 177.589°E (±20 m); Chang'e 5 43.0576°N, 308.0839°E (±20 m); Chang'e 6 41.6385°S, 206.0148°E (±30 m); Chang'e 3 44.12°N,
  340.49°E.
- Published: launch, arrival, orbit sizes (100 km round, then 15 × 100 km for Chang'e 3 and 4; about 200 km and 15 × 200 km for 5 and 6), landing, and for 5 and 6 the ascent,
  docking and return times. **Most of these are so far from Wikipedia and search summaries,** with conflicts of minutes to two hours. Inclinations are mostly unknown.

## Found while planning

- The design's limit of 20 MB for all the planet and mission data was nearly reached: 19.1 MB compressed (paths 17.3 MB, planets 3.0 MB, shapes 1.6 MB). The owner raised it to
  30 MB on 2026-12-21.
- The app draws a path as seen from the center of the piece the craft is in, or from the Sun. The design's "Moon missions are always drawn as seen from Earth or the Moon" was never
  built: an 8-day trip would be drawn around the Sun, smeared along Earth's orbit.

## Found while building part 1 (2026-12-21)

- The app's Moon (AstroCore's file, which holds it from Earth) is within 0.2 km of JPL Horizons on ten dates from 1968 to 2026. The app turns it as NAIF's `IAU_MOON` (pck00011)
  does at the TDB time, to the meter.
- Artemis I's wide orbit stays beyond 66,000 km of the Moon, so it is stored from Earth. NASA gives no coordinates of its splashdown.
- Chandrayaan-3's burns, its parting (07:10 UTC on 2023-08-17, 161 km up) and Vikram's touchdown (12:33:16 UTC) were found in the path itself (CHANDRAYAAN3-CREDITS.md).
  The module's solutions meet up to 2,213 km apart in September and October 2023: forecasts carried long between trackings.
- Artemis II's solutions meet up to 818 km apart, on 2026-04-05, 300,000 km out.
- GRAIL's launch, insertions and impacts agree between NASA's catalog (NSSDC) and Horizons' notes.
- The Apollo reports' headings at the Moon are from Earth's north (scientific-inconsistencies list, 90).
