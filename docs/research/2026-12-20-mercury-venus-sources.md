# Mercury and Venus: where the paths come from

Read on 2026-12-20 for the plan of stage 3C2. Requests used the user agent `SolarSystem3D-tools`. "Horizons" is JPL Horizons, read through its API; "NAIF" is NASA's archive of
SPICE files, https://naif.jpl.nasa.gov/pub/naif/ ; "ESA" is ESA's SPICE service, https://spiftp.esac.esa.int/data/SPICE/ .

## Mariner 2 (NASA, 1962)

- Horizons, object -2: one file, `m2_620827_621231_ja_v1`, 1962-08-27 07:20 to 1963-01-01 00:00. "Trajectory was provided by John D. Anderson (JPL, Retired), based on a fit to the encounter
  data", with the planets of DE405 and solar-radiation pressure. It is "intended for general historical purposes".
- Launched 1962-08-27 06:53:14 UTC. One course correction, on September 4, 1962, which the file has as a "constrained reconstruction" at 1962-09-05 00:00.
- Venus: 1962-12-14 19:55:19 at Venus ("data-fit"); 19:57:57 UTC at Earth.
- **So:** solid near Venus, where it is fitted to the tracking. Before that it is worked backward from the fit with one burn: dashed.

## MESSENGER (NASA, 2004 to 2015)

- Horizons, object -236 (revised April 3, 2015): one file from Johns Hopkins APL, `msgr_20040803_20150501_od423sc_0`, 2004-08-03 to 2015-05-01.
- NAIF, `pds/data/mess-e_v_h-spice-6-v1.0/messsp_1000/data/spk/`: the navigation team's files to `msgr_040803_150430_150430_od431sc_2.bsp`, and **reconstructions of the orbit by NASA
  Goddard** for each year at Mercury: `msgr_110318_110714_recon_gsfc_1.bsp` to `msgr_140501_150429_recon_gsfc_1.bsp`. Their labels are still to be read; "recon" and "od" suggest fits to
  tracking.
- Survey of 2026-12-16 (Horizons): Earth 2005-08-02; Venus twice; Mercury three times; orbit from 2011-03-18. About 3.8 MB for the four years at Mercury.

## BepiColombo (Europe and Japan, 2018, still flying)

- Horizons, object -121 (revised December 15, 2026) is **MPO**, ESA's Mercury Planetary Orbiter: `bc_mpo_fcp_00253_20181020_20270411_v02`, 2018-10-20 02:14 to 2027-04-10 23:59. "Data fit
  through 2026-Dec-14, prediction thereafter."
- Launched 2018-10-20 01:45 UTC. Earth 2020-04-10 04:24:58 UTC at 19,066 km. Venus 2020-10-15 and 2021-08-11 (Horizons' dates). Mercury 2021-10-01, 2022-06-23, 2023-06-20, 2024-09-04, 2024-12-01,
  2025-01-08. Orbit insertion "2026-Nov".
- Horizons, the note of 2026-12-15: "Mio (MMO) successfully separated from the BepiColombo stack on December 9, 2026 at 22:47 UTC, detaching from MPO at an altitude of 8,847 km above Mercury.
  MMO will be added if/when ESA trajectory data becomes available."
- **Mio** (MMO, NAIF id -68) is at ESA: `kernels/spk/bc_mmo_separation_20261209_20261209_v01.bsp` (46 KB) and `bc_mmo_jlp_20261209_20271210_v01.bsp` (29.5 MB, kept in
  `tools/missions/.cache/bepi-kernels/`). Its own notes: "the ephemeris of the MMO spacecraft as delivered by the Flight Dynamics team on May 27, 2026", from
  `OEM_MMO__260520_PREDICT__0001`, relative to Mercury, 2026-12-09 22:50 to 2027-12-10. **A forecast made before the separation: dashed.** The separation file is still to be read.
- ESA's readme on the file names: "p: Predicted data; r: Reconstructed data". The `bc_mpo_fcp_...` files "contain both reconstructed and predicted data".

## Magellan (NASA, 1989 to 1994)

- Not in Horizons (object -18 there is LCROSS).
- NAIF, `MGN/kernels/spk/nav/`: "trajectory determined by the MGN NAV team during mission operations", made into SPICE files in 1996. `PRECYCL1.BSP` (a little before 1990-09-15), `CYCLE1.BSP` to
  `CYCLE6.BSP`, and `AEROBRAK.BSP` (1993-05-25 to 1993-08-16). "There are both large and small gaps in the spacecraft data", for example 1990-10-26 to 11-10 in cycle 1, where the tapes were
  unreadable. Sizes 0.1 to 353 MB, 1.1 GB in all.
- NAIF, `MGN/kernels/spk/jplgrav_2006/`: orbits worked out again from the gravity data, one file for each cycle, 1.7 GB in all. Still to be read.
- **No path of the cruise** from Earth (launch May 1989) to Venus (August 1990) was found.

## Akatsuki (Japan, 2010 to 2025)

- Horizons, object -5 (revised August 6, 2025): "Final reconstruction fit to tracking data up to 2024-Apr-26. Preliminary solution 2024-Apr-26 to 2025-Jul-23, prediction thereafter." Files
  `vco_2010_v01` to `vc_2024_v01` (2010-05-21 00:53 to 2024-04-26), then an ISAS OEM to 2025-08-24.
- Launched 2010-05-20 21:58:22 UTC. "Orbit insertion failed at Venus on Dec 6, 2010 23:49 UTC." The second attempt, a 20-minute burn on 2015-12-07, worked: 400 x 44,000 km at first. "Contact was
  lost in April 2024 due to attitude control issues. JAXA declared mission end on September 18, 2025."
- NAIF also has the archive `pds/data/vco-v-spice-6-v1.0/`.

## Found while building (2026-12-20 and 21)

- **Magellan.** The navigation team's files are a string of orbits, each carried on as a forecast until the next. Most meet within 0.5 km; in the aerobraking and the last two days some
  forecasts drifted, up to 12,765 km (1993-08-03). JPL's rework of 2006 (`jplgrav_2006`) agrees with the team's first cycle within 3.9 km and fills its tape holes; it does not cover the
  aerobraking. Its file for the last weeks (522 MB) was not fetched. The first orbit takes 3.26 hours, and the aerobraking brings it from 3.22 to 1.58 hours, by the path.
- **Akatsuki.** Horizons' path is a chain of solutions up to 118 km apart where they meet. From 22:40 UTC on 2025-07-30 Horizons puts the craft 456 million km from Venus. The path's first orbit
  takes 13.59 days and the others 10.4 to 11.2 from 2015-12-20, though the pages date that trim March 26, 2016. Japanese Wikipedia gives the second try's burn as 8:51 Japan time on December 7,
  2015 (23:51 UTC on December 6).
- **BepiColombo.** Wikipedia's table (from ESA) has all nine flybys; the path agrees within 0.6%. The insertion was at 18:24 UTC on 2026-11-21, 635 km up; the burn stopped early, and the stack
  went into a 75-hour orbit instead of 58. **Mio:** ESA's newest forecast (`bc_mmo_jlp`, May 2026) has Mio on the orbit MPO was on at the separation, but 93 minutes off along it, 5,387 km
  from MPO. The `mlt` files in ESA's archive are older (2024).
- New entries in the scientific-inconsistencies list: 80 to 86.

## Also there, not chosen

- Venus Express (ESA): Horizons -248, "Reconstructed trajectory based on tracking data to 2014-Nov-28", and NAIF `VEX/`.
- Parker Solar Probe (Horizons -96) passes Venus seven times. Mariner 10 (Venus and Mercury, 1974) is not in Horizons.
- The Soviet Venera and Vega probes: no tracked path; stage 4 of the design, as calculated paths.
