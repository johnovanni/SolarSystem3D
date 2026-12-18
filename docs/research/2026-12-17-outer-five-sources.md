# Outer-five missions: data sources and facts (researched 2026-12-17)

**Corrected on 2026-12-18, after building:** section 8 at the end replaces what the rest says about the points it lists.

Rule used throughout: SOLID only where the source says the path was fitted to real tracking
(reconstructed); everything else DASHED.

"Horizons computed" means I asked the Horizons API for vectors and took the minimum range
(1-second sampling unless noted): https://ssd.jpl.nasa.gov/api/horizons.api . Altitudes from Horizons
are range minus the body radius that Horizons prints (mean or equatorial, stated each time).
Horizons notes quoted below come back with any query of that object (fetched 2026-12-17).

Abbreviations: CA = closest approach; SCET = time at the spacecraft; ERT = time received on Earth.

---------------------------------------------------------------------------------------------------

## 1. Pioneer 10 (-23) and Pioneer 11 (-24)

### Trajectory sources

| Source | What it is | Pedigree statement | URL |
|---|---|---|---|
| Horizons -23 | Merge of PN10A..PN10G + DE118 | "circumstances pertaining to the regeneration ... are not well known"; "suitable for general historical purposes" | https://ssd.jpl.nasa.gov/api/horizons.api (COMMAND='-23') |
| Horizons -24 | Merge of PN11A, PN11AB, PN11C, PN11D, PN11E, PN11FE, PN11G + DE118 | same wording | same (COMMAND='-24') |
| Horizons coverage | Both run to 2050-01-01 ("No ephemeris ... after A.D. 2050-JAN-01"), i.e. far past any tracking | — | same API |
| NAIF p10-a.bsp (1.3 MB) | 1972-03 to 1990-01, merge of several SPKs | "The circumstances pertaining to the generation of the P10 spacecraft trajectory data are unknown." | https://naif.jpl.nasa.gov/pub/naif/PIONEER10/kernels/aareadme.txt |
| NAIF p11-a.bsp (1.3 MB) | 1973-04-06 to 1990-01-02, DE-118 frame, made Oct 1994 | "a series of Pioneer 11 orbit solutions of unknown pedigree ... presumably not as good as p11_sat336.bsp" | https://naif.jpl.nasa.gov/pub/naif/PIONEER11/kernels/spk/aareadme.txt |
| NAIF p11_sat336.bsp (80 KB) | R. Jacobson, ~summer 2010, J2000, Saturn only, 1979-08-20 12:00 to 1979-09-05 00:00 ET | The readme does NOT say "reconstructed" or "fitted". | https://naif.jpl.nasa.gov/pub/naif/PIONEER11/kernels/spk/aareadme.txt |
| Jacobson et al. 2006 AJ 132, 2520 | Saturn-system gravity solution that used "Doppler tracking from Pioneer 11" together with Voyager and Cassini data | Supports (does not prove) that Jacobson's Pioneer 11 Saturn arc is a tracking fit. sat336 is a later solution; its own notes were not read (they are inside the binary .bsp). | https://iopscience.iop.org/article/10.1086/508812 (citation found via search; abstract summary only) |
| NSSDC/Ames archive (ASCII, 72-012A-00H, 73-019A) | Pioneer Project trajectory archive, 1972/73 to 2000 | "generated using JPL's DPTRAJ ... Initial conditions for the DPTRAJ runs were obtained from various Orbit Determination (OD) solutions". P10: seven initial states, launch to 1990-01-01 (one is "Jupiter encounter OD"). P11: eleven initial states (incl. "Jupiter encounter OD" and "Saturn encounter OD"). Force model: N-body, J2/J4, "simple solar pressure model". 1990-2000 is an extension. | https://spdf.gsfc.nasa.gov/pub/data/pioneer/pioneer10/traj/mission/voldesc1.sfdu ; https://spdf.gsfc.nasa.gov/pub/data/pioneer/pioneer10/traj/mission/voldesc2.sfdu ; https://spdf.gsfc.nasa.gov/pub/data/pioneer/pioneer11/traj/mission/voldesc1.sfdu |
| NSSDC "IP_SSC" / COHOWeb / HelioWeb | Daily coordinates from Goddard "orbital prediction software" (SSC); HelioWeb now says its data are taken from Horizons | Predicted / derived, not a tracking fit | https://spdf.gsfc.nasa.gov/pub/data/pioneer/pioneer10/traj/p10trj_dir.txt ; https://omniweb.gsfc.nasa.gov/coho/helios/heli.html |
| Raw Doppler tracking (not a trajectory) | ~30 yr (P10) / ~20 yr (P11) of 60-s Doppler, ASCII from NAVIO, Turyshev/Anderson/Watkins | Raw tracking data exists; I found no published fitted trajectory made from it | https://spdf.gsfc.nasa.gov/pub/data/pioneer/pioneer10/radio/pioneer10_doppler_tracking_SC_23_00readme.txt |

What I tried and did not find: a published Pioneer 10 or 11 trajectory file stated to be a
reconstruction fitted to tracking over its whole arc (NAIF PIONEER10/11 directories, NAIF PDS
directory list https://naif.jpl.nasa.gov/pub/naif/pds/data/ — no Pioneer archive, SPDF traj/
folders, HelioWeb, web search on the Pioneer-anomaly Doppler work). No Pioneer 10 Jupiter-only
encounter file exists at NAIF (only p10-a.bsp).

Probable origin of Horizons' PN10A..PN10G (my inference, not stated by JPL): seven pieces, the same
count as the seven DPTRAJ/OD initial states in the Ames archive. Each piece would then be a
propagation from an OD-fitted starting state, not a fit across the arc.

### Pioneer events

| Event | Value | Source |
|---|---|---|
| P10 launch | 1972-03-03 01:49:00 UTC | Horizons -23 notes |
| P10 launch (2nd source) | "March 2, 1972 / 01:49:04 UT" (**date conflict**: 01:49 UT was on March 3; March 2 is the US local date) | https://science.nasa.gov/mission/pioneer-10/ |
| P10 Jupiter CA | 02:26 UT 1973-12-04, 130,354 km (page does not say from cloud tops or center) | https://science.nasa.gov/mission/pioneer-10/ |
| P10 Jupiter CA (Horizons computed) | 1973-12-04 02:25:24 UTC, 203,122 km from center = 2.84 Rj; minus 71,492 km = 131,630 km above 1-bar equator (**differs from 130,354 km by 1,276 km**) | Horizons API, -23 wrt @599 |
| P10 Jupiter CA (3rd) | "approximately 2.8 Jovian radii (about 200,000 km)" | https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1972-012A ; Horizons -23 notes |
| P10 crosses Neptune's orbit | 1983-06-13 | https://science.nasa.gov/mission/pioneer-10/ |
| ...checked | Horizons: P10 Sun distance passed Neptune's (30.268 AU) between 1983-06-13 and 06-14 00:00 UT | Horizons API, -23 and 899 wrt @sun |
| P10 last routine contact | 19:35 UT 1997-03-31 | https://science.nasa.gov/mission/pioneer-10/ |
| P10 last telemetry | 2002-04-27 | https://nssdc.gsfc.nasa.gov/planetary/text/pion10_pr_20030225.txt |
| P10 last signal | **2003-01-23** (NASA mission page; NSSDCA) **vs 2003-01-22** (NASA press release 03-082, 2003-02-25). One day apart. | https://science.nasa.gov/mission/pioneer-10/ ; https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1972-012A ; https://nssdc.gsfc.nasa.gov/planetary/text/pion10_pr_20030225.txt |
| P10 final attempt | 2006-03-04, failed | https://science.nasa.gov/mission/pioneer-10/ |
| P11 launch | 1973-04-06 02:11:00 UTC | Horizons -24 notes; https://science.nasa.gov/mission/pioneer-11/ ("02:11 UT") |
| P11 Jupiter CA | 05:22 UT 1974-12-03, 42,500 km from cloud tops | https://science.nasa.gov/mission/pioneer-11/ |
| ...2nd | 43,000 km from cloud tops | https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1973-019A |
| ...3rd | 42,000 km cloud tops | Horizons -24 notes |
| ...NAIF | 1974-12-03 05:21:29.8 UTC (p11-a.bsp via WebGeocalc) | https://naif.jpl.nasa.gov/pub/naif/PIONEER11/kernels/spk/aareadme.txt |
| ...Horizons computed | 05:21:30 UTC, 113,513 km from center; minus 71,492 = 42,021 km | Horizons API, -24 wrt @599 |
| P11 Saturn CA | 16:31 UT 1979-09-01, "about 20,900 km" (no reference point given) | https://science.nasa.gov/mission/pioneer-11/ |
| ...2nd | 21,000 km from cloud tops | NSSDCA 1973-019A page; Horizons -24 notes |
| ...NAIF, two files | **p11-a.bsp: 16:29:33.6 UTC; p11_sat336.bsp (Jacobson): 16:30:33.4 UTC** — the two NAIF files disagree by 60 s | https://naif.jpl.nasa.gov/pub/naif/PIONEER11/kernels/spk/aareadme.txt |
| ...Horizons computed | 16:29:34 UTC (matches p11-a), 80,859 km from center; minus 60,268 = 20,591 km | Horizons API, -24 wrt @699 |
| P11 last contact | 1995-09-30 (science ops and daily telemetry ceased) | https://science.nasa.gov/mission/pioneer-11/ ; NSSDCA 1973-019A; Horizons -24 notes |
| ...oddity | the same NASA page also lists "Last engineering data: Nov. 24, 1995" — later than "last contact". Not resolved. | https://science.nasa.gov/mission/pioneer-11/ |

Solid/dashed verdict, Pioneer:
- Pioneer 10, all of it: DASHED (no source says fitted; origin "unknown"/"not well known").
- Pioneer 11, all except Saturn: DASHED.
- Pioneer 11 Saturn 1979-08-20 to 09-05 using p11_sat336.bsp: the strongest candidate for SOLID,
  but NAIF's readme does not use the word "reconstructed". Strict rule: DASHED unless the file's
  comment area (inside the .bsp, not read) says it was fitted. Horizons does NOT use sat336 (its
  CA time matches p11-a), so a Horizons-drawn Saturn pass is DASHED regardless.

---------------------------------------------------------------------------------------------------

## 2. Galileo orbiter (-77) and probe (-344)

### NAIF SPK files (https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/, listing and aareadme.txt read 2026-12-17)

| File | Size | Coverage | Notes (from its .lbl / aareadme) |
|---|---|---|---|
| s970311a.bsp | 1.4 MB | 1989-10-19 to 1995-07-02 (interplanetary) | GLL NAV team. Every segment labelled "Reconstruction", each with its OD solution (e.g. OD33 Venus, OD37A Earth 1, OD54 Gaspra, OD68 Earth 2, OD82 Ida). "based on orbit determination observables (Doppler and/or OPNAVS)". First segment "based on long-arc data fits from injection to Venus". Does not contain SL9 fragments. https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/s970311a.bsp.lbl |
| s960730a.bsp | 234 KB | probe -344, 1995-07-13 05:30 to 1995-12-07 22:05:58.8 | "final reconstruction for the probe exo-atmospheric trajectory (probe release to probe entry)", OD126, "includes the probe entry time as determined by the Probe Engineering Team as an observational data point". Ends shortly after entry; the descent itself is NOT in the file. https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/s960730a.bsp.lbl |
| s980326a.bsp | 6.8 MB | 1995-07-01 to 1998-01-01 (primary tour) | All segments "Reconstruction" (OD126 ... ). https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/s980326a.bsp.lbl |
| s000131a.bsp | 4.6 MB | 1997-12-01 to 2000-02-01 (GEM) | All segments "Reconstruction for Orbit N". https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/s000131a.bsp.lbl |
| s030916a.bsp | 12 MB | 2000-02-01 to 2003-09-30 (GMM) | Reconstruction through **2003-09-13 13:58:55.8 UTC** (OD333); then "Predict reference trajectory T-030916 to Jupiter impact" 2003-09-13 to 09-30 (i.e. continues past impact). https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/s030916a.bsp.lbl |
| gll_951120_021126_raj2007.bsp | 20 MB | 1995-11-21 to 2002-11-26, **with many large gaps** after 1998-01 | "reconstructed Galileo trajectory determined by Robert A. Jacobson ... in 2007"; DE405, JUP230. https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/gll_951120_021126_raj2007.bsp.lbl |
| gll_951120_021126_raj2021.bsp | 43 MB | 1995-11-21 00:00 to 2002-11-26 08:00 ET, **continuous** | "reconstructed Galileo trajectory determined by Robert A. Jacobson ... in 2021"; memo "The Reconstruction of the Galileo Tour", IOM 392R-21-002, 11 Jan 2021; 35 orbit arcs (pfile.Io ... pfile.Amalthea34) merged with DE440, JUP365, MAR097. Position jumps at the 32 arc boundaries, largest about 5 (units not stated; almost certainly km). https://naif.jpl.nasa.gov/pub/naif/GLL/kernels/spk/gll_951120_021126_raj2021.bsp.lbl |

Is the 2021 file a refit of tracking? Its label says "reconstructed Galileo trajectory determined by"
Jacobson and names his reconstruction memo. That is a reconstruction (a fit), and is newer
than NAV's operational fits. The label does not list the data types used. It covers only the Jupiter
tour to 2002-11-26: no cruise, none of 2002-11-26 to the impact.

PDS: no Galileo SPICE archive at NAIF's PDS area (checked https://naif.jpl.nasa.gov/pub/naif/pds/data/
and https://naif.jpl.nasa.gov/pub/naif/pds/pds4/). Not found. (The raj2021 label says it is
"intended ... for archiving with the PDS".) NAIF also has a 452 MB Cosmographia package
(GLL/misc/cosmo/gll_flyby_package.tar.gz, not opened).

Horizons -77 says: "Data fit: 1989 to Aug 12, 2002, baseline predicts thereafter", merging S970311A,
**S980326B**, S000131A, S030916A. **Conflict:** S030916A's own label says reconstruction runs to
2003-09-13; Horizons says fitted only to 2002-08-12. (Also Horizons names S980326B; NAIF serves
S980326A, and S030916A's label calls the primary-tour file S980326B.)

Horizons -344: "Reconstructed trajectory provided by the Navigation Team (JPL): Probe S960730A".
Horizons has no probe data after 1995-12-07 22:05:58.8 UT (checked by query).

### Probe

| Item | Value | Source |
|---|---|---|
| Release | 1995-07-13 05:30 UTC (file start; NASA pages say July 12 or 13: US date vs UTC) | s960730a.bsp.lbl; https://science.nasa.gov/mission/galileo/ (Quick Facts "July 12", narrative "July 13") |
| Entry (450 km above 1 bar) | 1995-12-07 22:04:43.8 UTC (22:05:45.0 ET), 1-sigma 3 s | s960730a.bsp.lbl |
| ...NSSDCA | 5:04 p.m. EST = 22:04 UTC, spacecraft time | https://nssdc.gsfc.nasa.gov/planetary/galileo_probe_time.html |
| Entry site, NAV | 6.53 N planetocentric (±0.01), **4.94 W** (±0.07), "Jupiter True Equator of Date" (NOT labelled System III) | s960730a.bsp.lbl |
| Entry site, PDS mission catalog | 6.54 N, **4.46 W** (system not stated) | https://pds-ppi.igpp.ucla.edu/volume/GOMW_5002/EXTRAS/CATALOG_FILES/GALILEO_MISSION_DESC_MSN.TXT |
| Entry site, other | 6.5 N 4.4 W (quick-look summary); search summary of a Berkeley thesis (Wong) says 6.53 N, **4.88 W System III** (Orton et al. 1998; Young 2000) and that Young (1998) stated it wrongly. **Not verified**: the thesis PDF is 5.7 MB, over my size limit, not read. | https://astro.sci.muni.cz/pub/galileo/first_science_summary.html (403 to me); https://w.astro.berkeley.edu/~mikewong/papers/wong-diss-paperbck.pdf |
| Parachute / transmission start | 5:05:52 p.m. EST pilot chute; 5:06:15 p.m. EST radio to orbiter begins (22:06:15 UTC) | NSSDCA timeline above (a planning timeline, written in future tense) |
| End of signal | "Fifty-eight minutes into its descent" (≈ 23:02 UTC if counted from entry). Exact time not found; searches for 57.6 / 61.4 min returned only secondary pages. | https://science.nasa.gov/mission/galileo/ |
| Path reconstructed? | Yes to entry (s960730a "final reconstruction"); descent not in any SPK | s960730a.bsp.lbl |

### Galileo end

| Item | Value | Source |
|---|---|---|
| NAV entry | "Jupiter Entry Site 21-SEP-2003 18:56:59.88 UTC" — from the PREDICT segment (OD333) | s030916a.bsp.lbl |
| JPL | "disintegrated ... at 11:57 a.m. Pacific Daylight Time" (18:57 UTC); "received the last signal at 12:43:14 PDT" (19:43:14 UTC ERT) | https://www.jpl.nasa.gov/news/galileo-end-of-mission-status/ |
| PDS mission catalog | "Jupiter impact occurred on September 21, 2003 at approximately **19:07 UTC**"; last science packets 14:31:54 UTC; orbit table J35 "03-264 18:57 ... 19:07:00" | GALILEO_MISSION_DESC_MSN.TXT (URL above) — **disagrees with NAV/JPL by 10 min** |
| Light time that day | 3,139 s = 52.3 min (Horizons computed); NASA "about 52 minutes" | Horizons API -77 wrt @399; https://science.nasa.gov/mission/galileo/ |
| Why the last signal came 6 min early | 18:57 + 52.3 min = 19:49 ERT, but the last signal arrived 19:43:14 (JPL says the craft first "passed into Jupiter's shadow"). Pre-event JPL figure 12:49:36 PDT = predicted ERT of impact. | JPL page above; search summary of a 2003-09-19 JPL release |
| Horizons after impact | Horizons keeps giving positions past 18:57 (range 61,215 km at 19:10, inside Jupiter): the app must cut the path at 18:57 UTC itself. | Horizons API |
| Orbits | 34 Jupiter orbits; 4,631,778,000 km travelled | Horizons -77 notes; https://science.nasa.gov/mission/galileo/ |

### Galileo flybys (NAV label values are SCET UTC, from the reconstructed segments)

| # | Event | Time UTC | Distance | Sources / conflicts |
|---|---|---|---|---|
| 1 | Venus | 1990-02-10 05:58:48.00 | 16,123.20 km altitude | s970311a.bsp.lbl; Horizons computed 05:58:48, 22,175 km center = 16,123 km (r 6051.8). NASA "16,000 km" https://science.nasa.gov/mission/galileo/ |
| 2 | Earth 1 | 1990-12-08 20:34:35.41 | 959.95 km altitude (lat 25.23) | s970311a; NASA 960 km. Horizons 20:34:34, 7,334 km center (956 km above equatorial radius) |
| 3 | Gaspra | 1991-10-29 22:36:46.07 | 1,600.79 km range | s970311a; NASA "1,601 km" of center. **Horizons computed 22:36:32, 1,652 km** (Horizons uses a modern Gaspra orbit; differs by 51 km and 14 s) |
| 4 | Earth 2 | 1992-12-08 15:09:24.87 | 303.10 km altitude (lat -33.76) | s970311a; NASA 303 km. Horizons 15:09:25, 6,675 km center |
| 5 | Ida (Dactyl) | 1993-08-28 16:52:04.66 | 2,391.94 km range | s970311a; NASA "2,400 km". **Horizons computed 16:52:05, 2,596 km** (204 km more). Dactyl found 1994-02-17 by Ann Harch: https://science.nasa.gov/solar-system/asteroids/243-ida (a 1994 NASA release reportedly says March 1994; not read) |
| 6 | Shoemaker-Levy 9 seen | 1994-07-16 to 07-22 | Galileo ~238 million km from Jupiter (Horizons computed 1994-07-22) | Horizons -77 notes; NASA: fragment W images taken 1994-07-22 https://science.nasa.gov/mission/galileo/ |
| 7 | Arrival day: Io 0 + probe + JOI | Europa 13:08:52 (32,994 km alt); Io 17:45:58.37 (897.33 km alt); periapsis 21:53:43.6 (286,030 km = 4.00 Rj); probe entry 22:04:44; JOI burn start 1995-12-08 00:27:25.9 | as listed | s980326a.bsp.lbl; Horizons Io check 17:45:58, 2,718.6 km center = 897 km. PDS table 896 km. NASA "about 900 km". NSSDCA timeline engine ignition 7:27 p.m. EST |
| 8 | G1 Ganymede (internal magnetic field found) | 1996-06-27 06:29:06.7 | 835.022 km alt (NAV) **vs 838 km** (PDS table; Kivelson et al. 1996 Nature 384, 537) | s980326a.bsp.lbl; GALILEO_MISSION_DESC_MSN.TXT; https://www.nature.com/nature/journal/v384/n6609/abs/384537a0.html |
| 9 | E26 Europa (ocean evidence: field flip test) | 2000-01-03 17:59:42.59 | 351.077 ±0.015 km alt (NAV) **vs 360 km** (PDS table); JPL "351 kilometers". Horizons 17:59:43, 1,916 km center = 355 km | s000131a.bsp.lbl; https://www.jpl.nasa.gov/news/galileo-evidence-points-to-possible-water-world-under-europas-icy-crust |
| 10 | I33 Io, lowest pass | 2002-01-17 14:08:28.11 | 101.510 km alt (NAV); PDS 100 km | s030916a.bsp.lbl |
| 11 | A34 Amalthea | 2002-11-05 06:18:40.87 | 163.0 ±11.7 km alt (NAV) **vs 914 km** (PDS table; looks like an error) | s030916a.bsp.lbl; GALILEO_MISSION_DESC_MSN.TXT |
| 12 | Impact | 2003-09-21 18:56:59.88 (NAV predict) / 18:57 (JPL) / 19:07 (PDS) | — | see above |

Other moon passes (NAV altitudes) for reference: E12 1997-12-16 12:03:19.87, 201.0 km (closest
Europa); I24 1999-10-11 611.3 km; I25 1999-11-26 300.5 km; I27 2000-02-22 198.0 km; C30 2001-05-25
137.9 km (closest Callisto); I31 2001-08-06 193.4 km; I32 2001-10-16 184.4 km. G28: NAV 808.7 km vs
PDS 900 km. Sources: s000131a / s030916a labels; PDS table.

Launch: 1989-10-18 (STS-34) https://science.nasa.gov/mission/galileo/; injection 1989-10-19 01:28:37.08
UTC (s970311a.bsp.lbl).

Solid/dashed verdict, Galileo:
- 1989-10-19 to 2003-09-13 13:59 UTC: SOLID (NAV labels say reconstruction for every segment). For
  1995-11-21 to 2002-11-26 the Jacobson 2021 file is a newer reconstruction (also SOLID).
- 2003-09-13 13:59 to impact 18:57 UTC: DASHED (NAV "Predict reference trajectory").
- If drawing from Horizons instead: Horizons' own note says fitted only to 2002-08-12 and
  "baseline predicts thereafter", so by Horizons' word 2002-08-12 onward is DASHED. The two
  disagree (see above).
- Probe: SOLID from release to entry; the 58-minute descent is not in any file.

---------------------------------------------------------------------------------------------------

## 3. New Horizons (-98)

### What Horizons uses (notes revised 2026-09-01)

| Horizons piece | Start-stop (TDB) | What it is |
|---|---|---|
| nh_pred_20060119_20070101_od021 | 2006-01-19 19:52 to 2006-12-31 | Early operational predict (OD021) |
| nh_ref_20060119_20150925_v04 | printed as "2007-Dec-31 23:58 to 2007-Mar-19" (**start is after stop: typo, surely 2006-Dec-31**). Covers the Jupiter flyby | "ref" = reference trajectory; not stated as fitted |
| 98_pred_20070319_20150101_od070 | 2007-03-19 to 2012-05-01 | Operational OD070 |
| 98_pred_20120501_20160913_od117 | 2012-05-01 to 2014-12-08 | Operational OD117 |
| nh_recon_pluto_od122_v01 | 2014-12-08 to 2015-09-27 | Reconstructed |
| nh_recon_arrokoth_od147_v01 | 2015-09-27 to 2019-02-07 | Reconstructed |
| nh_pred_alleph_od151 | 2019-02-07 to 2021-10-01 | OD solution "ca. December, 2019" (so after ~Dec 2019 this is a true prediction) |
| 98_pred_20211001_20500101_od165_v2 | 2021-10-01 to 2024-06-05 | Operational OD165 |
| 98_pred_20240605_20500101_od166 | 2024-06-05 to 2050 | Operational OD166 |
| Overall | "Concatenated spacecraft trajectory (from NH navigation, KinetX, tracking data cut-off July 20, 2026 19:11:55 TDB)" | |
Source: Horizons API COMMAND='-98'.

### NAIF / PDS SPK files (https://naif.jpl.nasa.gov/pub/naif/pds/data/nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/spk/ ; descriptions from spkinfo.txt there, dated 2024-08-06, and the .lbl files)

| File | Size | Coverage | Status |
|---|---|---|---|
| nh_recon_e2j_v1.bsp | 2.4 MB | 2006-01-19 19:50 to 2007-03-19 19:58 | Reconstructed (launch through Jupiter) |
| nh_recon_j2sep07_prelimv1.bsp | 351 KB | 2007-03-19 to 2007-09-07 | "Preliminary reconstructed" |
| nh_recon_od077_v01.bsp | 14 MB | 2007-09-07 to 2012-05-01 13:46 | Reconstructed; "extracted from the pre-DCO (Data CutOff) portion of reconstructed + predicted ephemeris solutions" |
| (gap) | — | **2012-05-01 to 2012-12-31: no reconstructed file in the archive** | not found |
| nh_recon_od117_v01.bsp | 2.3 MB | 2012-12-31 to 2014-12-08 05:12 | Reconstructed (same wording) |
| nh_recon_pluto_od122_v01.bsp | 1.6 MB | 2014-12-08 to 2015-09-27 | Reconstructed, P+90 delivery (superseded for Pluto bodies by nh_plu047_od122.bsp) |
| nh_recon_arrokoth_od147_v01.bsp | 4.5 MB | 2015-09-27 to 2019-02-14 21:52 | Reconstructed |
| nh_pred_alleph_od151.bsp | 3.7 MB | 2019-02-07 to 2026-01-01 | Predicted, OD ca. Dec 2019 |
| nh_pred_alleph_od157.bsp | 5.1 MB | 2019-02-07 to 2028-02-01 | "Reconstructed and predicted"; predicted from 2022-06-01 |
| nh_pred_alleph_od161.bsp | 9.4 MB | 2019-01-01 to 2030-01-08 | "Reconstructed and predicted"; predicted from 2024-01-25 |
| nh_pred_alleph_od164.bsp | 12 MB | 1993 to 2050 (label) | "Predicted NH trajectory kernel", made 2026-06-10; not yet described in spkinfo.txt, so its fitted span is unknown |
| nh_pred_od077.bsp (superseded) | 5.4 MB | 2007-03-19 to 2015-09-01 | "While not a formal reconstruction product, it is based on tracking data through August, 2013" |

NAIF's own NEWHORIZONS/kernels/spk listing did not load (my script got no rows); not checked further.

What the "pred" pieces are: operational orbit-determination solutions. Each is fitted to tracking up
to its data cut-off and predicted after it (spkinfo.txt: od157/od161 "Reconstructed and predicted
... OD #161 is used prior to January 25, 2024"; od077 "based on tracking data through August, 2013").
The name says "pred" because the file runs on into the future. Their cut-off dates are not given in
the Horizons notes, except the overall 2026-07-20 cut-off.

### New Horizons events

| # | Event | Value | Source |
|---|---|---|---|
| 1 | Launch | 2006-01-19 19:00:00 UT | https://science.nasa.gov/mission/new-horizons/ |
| 2 | Asteroid 2002 JF56 (132524 APL) | 2006-06-13, 102,000 km, "04:06 CT" | Horizons -98 notes |
| 3 | Jupiter CA | 2007-02-28 05:43:40 UTC (NASA and Horizons computed agree); 2,304,505 km from center (Horizons computed; notes "2.3045(10)^6 km") | https://science.nasa.gov/mission/new-horizons/ ; Horizons |
| 4 | Pluto CA | **Horizons computed 11:48:29 UTC, 13,676 km from center (12,488 km above r = 1188.3)** vs **NASA/Horizons notes 11:49:57 UTC** (≈1.5 min later) and Stern et al. 2015 Science 350 aad1815 "13,691 km from Pluto's center" (via AAAS/search summary; paper not read) | Horizons API -98 wrt @999; Horizons -98 notes; https://www.aaas.org/news/pluto-flyby |
| ...conflict | NASA mission page says "about 4,800 miles (7,800 kilometers) above the surface" — **wrong by ~4,700 km** (12,500 km / 7,750 miles is the usual figure: AAAS) | https://science.nasa.gov/mission/new-horizons/ |
| 5 | Charon CA | 2015-07-14 12:02:22 UTC, 29,432 km from center (Horizons computed) | Horizons API -98 wrt @901 |
| 6 | Arrokoth CA | 2019-01-01 05:33:22 UTC, 3,536.9 km from center (Horizons computed); notes "05:33 UTC, 3500 km from center"; NASA "3,500 kilometers" | Horizons API -98 wrt @2486958; https://science.nasa.gov/mission/new-horizons/ |
| 7 | Last tracking in Horizons | 2026-07-20 19:11:55 TDB | Horizons -98 notes |
| 8 | Status | NASA page: "Active Mission"; "As of 2025 ... gathering heliophysics data" | https://science.nasa.gov/mission/new-horizons/ |

Light time at Pluto CA: 15,919 s = 4 h 25 min (Horizons computed).

Does Horizons give Arrokoth in 2019? Yes: target or center 2486958 works ("Arrokoth (2486958) {source:
NH_merged}"; post-flyby solution "NavSBE_2014MU69_od159"). (The small-body lookup "2486958;" fails;
use the plain ID.) Charon in 2015? Yes: 901 {source: plu060_merged} (Brozovic & Jacobson 2024
plu060 per Horizons notes).

Solid/dashed verdict, New Horizons (when drawn from Horizons):
- 2014-12-08 to 2019-02-07: SOLID (recon files).
- 2006-01-19 to 2014-12-08: DASHED by the rule (Horizons uses "pred"/"ref" pieces), although NAIF/PDS
  has reconstructed files for almost all of this span (gap 2012-05-01 to 2012-12-31). If the app
  ever reads the NAIF recon files, those spans become SOLID.
- 2019-02-07 to 2021-10-01 (od151, OD ca. Dec 2019): DASHED (mostly prediction).
- 2021-10-01 to 2026-07-20: fitted by Horizons' stated tracking cut-off, but the pieces are named
  pred and their individual cut-offs are not stated. Strict rule: DASHED; a defensible exception
  is 2024-06-05 to 2026-07-20 (od166 is the newest solution and the cut-off is stated).
- After 2026-07-20: DASHED.

---------------------------------------------------------------------------------------------------

## 4. Juno (-61)

### Files

| Source | Content | URL |
|---|---|---|
| Horizons -61 (notes revised 2026-12-08) | spk_rec_110805_*_261208 2011-08-05 17:19 to **2026-11-30 23:05 TDB**; juno_pred_orbit to 2027-02-22; spk_ref_260808_280902_260926 to 2028-09-02. Header says "The trajectory after **2026-Nov-23** is a planning prediction" (**7-day conflict with the rec file end**). | Horizons API |
| NAIF spk_rec_*.bsp | One reconstructed file per orbit (apojove-10 d to next apojove-10 d); latest spk_rec_261029_261130_261208.bsp (2.9 MB, released 2026-12-08) | https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/ ; naming in https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/aareadme.txt |
| juno_rec_orbit.bsp (149 MB, merged reconstructed) + .orb (12 KB text) | Orbit table through orbit 90 | https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/juno_rec_orbit.orb |
| juno_pred_orbit.bsp (32 MB) + .orb | Predicted, released 2026-11-23 | https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/juno_pred_orbit.orb |
| spk_ref_260808_280902_260926.bsp (3.2 MB) | NAV reference, released 2026-09-29, "Juno extended mission trajectory based on OD794", 2026-08-19 to 2028-09-02, PRODUCT_VERSION_TYPE "Test" | https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/spk_ref_260808_280902_260926.bsp.lbl |
| Reference CK comment | "reference attitude profile for the **Extended Mission 2** 260129 reference trajectory (spk_ref_251119_281001_260129.bsp)", "extends until days after PJ110", stop 2028-09-30 | https://naif.jpl.nasa.gov/pub/naif/JUNO/misc/refck/refck260609/juno_sc_nom_251119_281001_ref_260609_v01.cmt |
| PDS | jno-j_e_ss-spice-6-v1.0 (updated 2026-11-12) | https://naif.jpl.nasa.gov/pub/naif/pds/data/ |

### What happened after September 2025

- Juno did not end. NAV kept making reconstructed SPKs every orbit through 2026-11-30 (released
  2026-12-08) and planned an "Extended Mission 2" to about PJ110 / 2028-09 (sources above).
- The old plan (impact at PJ76 in Sep 2025) is still in the Horizons notes: "End of mission: Sep, 2025
  (PJ76) Jupiter impact, 700 km below 1-bar" — out of date.
- NASA/JPL's mission page still says "will continue through September 2025, or until the
  spacecraft's end of life" and status "Current": https://www.jpl.nasa.gov/missions/juno/
- I found no NASA press release announcing the second extension. Secondary sites say it began in
  October 2025 and that the FY2026 budget request zeroed Juno; not verified.
  (e.g. https://bigthink.com/starts-with-a-bang/nasa-needlessly-kill-juno-mission/ ,
  https://www.planetary.org/space-missions/juno)
- Still flying in December 2026? Tracked to 2026-11-30 (reconstructed file). Whether PJ90 on
  2026-12-16 went normally: not verified.

Orbits so far: perijove 89 on 2026-11-13 14:51:17 UTC is the last in the reconstructed orbit file;
PJ90 predicted 2026-12-16 07:13:25 UTC (pred .orb) / 07:13:33 (ref label). So 89 tracked science
perijoves (90 if PJ90 happened), plus JOI (PJ0).
https://naif.jpl.nasa.gov/pub/naif/JUNO/kernels/spk/juno_rec_orbit.orb

Conflict: EPSC 2026 abstract (Orton, Rogers, Brueshaber, Bolton, Fletcher) lists "approx. spacecraft
event time" PJ87 05:16, PJ88 21:25, PJ89 12:43, PJ90 04:11 — 1 to 3 hours earlier than NAV's files
(06:22:47, 23:02:47, 14:51:17, 07:13). The abstract warns "the exact times may change".
https://meetingorganizer.copernicus.org/EPSC2026/EPSC2026-852.html

### Juno events

| # | Event | Value | Source |
|---|---|---|---|
| 1 | Launch | 2011-08-05 16:25 UTC (separation 17:24:56.12 UTC) | Horizons -61 notes |
| 2 | Earth flyby | 2013-10-09 19:21:25 UTC, alt 558.848 km (lat -34.170) | Horizons notes; Horizons computed 19:21:25, 6,932 km center |
| 3 | JOI | burn start 2016-07-05 02:30 UTC at spacecraft (Horizons notes). NASA: began 8:18 p.m. PDT July 4 = 03:18 UTC, 35-minute burn, confirmed 8:53 p.m. PDT = 03:53 UTC. Light time 2,899 s = 48.3 min (Horizons computed), so NASA's times are Earth-received; they agree. | Horizons; https://www.jpl.nasa.gov/news/nasas-juno-spacecraft-in-orbit-around-mighty-jupiter/ |
| ...conflict | JPL mission page says "arrived at Jupiter on July 4, 2016" (US date) | https://www.jpl.nasa.gov/missions/juno/ |
| 4 | PJ1 (first science perijove) | 2016-08-27 12:50:44 UTC | juno_rec_orbit.orb |
| 5 | Ganymede (PJ34) | Horizons computed 16:56:09 UTC, 3,677 km center = 1,046 km above r 2631.2; NASA "1,038 kilometers", "1:35 p.m. EDT" (17:35 UTC). Light time 39.0 min, so NASA's 1:35 p.m. is ERT. Period 53 -> 43 d. | Horizons; Horizons notes; search summary of https://www.jpl.nasa.gov/news/nasas-juno-to-get-a-close-look-at-jupiters-moon-ganymede/ |
| 6 | Europa (PJ45) | 2022-09-29 09:36:29 UTC (Horizons computed), 1,915 km center = ~354 km; NASA after: 352 km; NASA before: "2:36 a.m. PDT" (09:36 UTC, so SCET here) and 358 km. Period 43 -> 38 d. | Horizons; https://www.jpl.nasa.gov/news/nasas-juno-will-perform-close-flyby-of-jupiters-icy-moon-europa/ ; https://www.jpl.nasa.gov/news/nasas-juno-shares-first-image-from-flyby-of-jupiters-moon-europa |
| 7 | Io (PJ57) | 2023-12-30 08:36:01 UTC, 3,317 km center = ~1,496 km (Horizons computed); NASA "about 1,500 km" | Horizons; https://science.nasa.gov/image-detail/io-from-juno-close-flyby-p57-15850-2/ (from search) |
| 8 | Io (PJ58) | 2024-02-03 17:48:35 UTC, 3,329 km center = ~1,508 km (Horizons computed); ~1,500 km | Horizons; secondary (Phys.org/Universe Today via search) |
| 9 | Start of Extended Mission 2 | after PJ76 (2025-09-14 23:52 UTC per pred .orb) / Oct 2025 (secondary). Exact date not found in a primary source. | juno_pred_orbit.orb; refck .cmt |
| 10 | Thebe pass (planned) | 2026-12-16 05:32:06 UTC, 9,317 km, inbound to PJ90 (prediction) | spk_ref_260808_280902_260926.bsp.lbl |

Note: perijove altitude is now ~12,000-13,300 km above the ellipsoid at ~72-74 N (ref label table),
not the 5,000 km of the prime mission.

Solid/dashed verdict, Juno:
- 2011-08-05 17:19 to 2026-11-30 23:05 TDB: SOLID (NAV "spk_rec" reconstructed files; Horizons
  says rec). If you follow Horizons' header text instead, stop SOLID at 2026-11-23.
- After 2026-11-30: DASHED (juno_pred_orbit, then the reference trajectory to 2028-09-02).

---------------------------------------------------------------------------------------------------

## 5. Two-source conflicts (more than a minute or a km)

| Item | Source A | Source B |
|---|---|---|
| P10 launch date | 1972-03-03 01:49:00 UTC (Horizons) | "March 2, 1972 / 01:49:04 UT" (science.nasa.gov) |
| P10 last signal | 2003-01-23 (science.nasa.gov, NSSDCA) | 2003-01-22 (NASA release 03-082) |
| P10 Jupiter CA distance | 130,354 km (science.nasa.gov) | 131,630 km above 71,492 km / 203,122 km center (Horizons) |
| P11 Jupiter CA | 42,500 km (science.nasa.gov) | 43,000 km (NSSDCA); 42,021 km (Horizons) |
| P11 Saturn CA time | 16:29:33.6 (NAIF p11-a), 16:29:34 (Horizons) | 16:30:33.4 (NAIF p11_sat336); 16:31 UT (science.nasa.gov) |
| P11 Saturn distance | 20,900 km (science.nasa.gov) | 21,000 km (NSSDCA); 20,591 km above 60,268 km (Horizons) |
| Galileo fitted span | Reconstruction to 2003-09-13 (S030916A label) | "Data fit: 1989 to Aug 12, 2002" (Horizons) |
| Galileo impact | 18:56:59.88 UTC (NAV predict), 18:57 (JPL) | ~19:07 UTC (PDS mission catalog) |
| Probe entry longitude | 4.94 W "True Equator of Date" (NAV) | 4.46 W (PDS); 4.4 W (quick-look); 4.88 W System III (Wong thesis, unverified) |
| Gaspra | 1,600.79 km, 22:36:46 (NAV) | 1,652 km, 22:36:32 (Horizons) |
| Ida | 2,391.94 km (NAV) | 2,596 km (Horizons) |
| G1 Ganymede | 835.0 km (NAV) | 838 km (PDS, Kivelson 1996) |
| E26 Europa | 351.1 km (NAV, JPL) | 360 km (PDS table); 355 km (Horizons, mean radius) |
| G28 Ganymede | 808.7 km (NAV) | 900 km (PDS) |
| A34 Amalthea | 163.0 km (NAV) | 914 km (PDS) |
| NH Pluto CA time | 11:48:29 (Horizons computed) | 11:49:57 (NASA, Horizons notes) |
| NH Pluto distance | 13,676 km center (Horizons) / 13,691 km (Stern 2015) / 12,500 km surface (AAAS) | 7,800 km surface (science.nasa.gov — error) |
| NH Horizons table | "nh_ref ... 2007-Dec-31 to 2007-Mar-19" | start after stop; must be 2006-Dec-31 |
| Juno rec end | 2026-11-30 23:05 TDB (rec file) | "after 2026-Nov-23 is a planning prediction" (same Horizons note) |
| Juno JOI | 02:30 UTC (Horizons, SCET) | 03:18 UTC (NASA ERT); July 4 (JPL page, US date) |
| Juno Ganymede | 16:56:09 UTC SCET (Horizons) | 17:35 UTC (NASA, ERT) |
| Juno Ganymede distance | 1,038 km (NASA) | 1,046 km (Horizons minus mean radius) |
| Juno Europa distance | 352 km (NASA after) | 358 km (NASA before) |
| Juno PJ87-90 times | NAV files | EPSC 2026 abstract, 1-3 h earlier |
| Juno end | Sep 2025 PJ76 impact (Horizons notes; JPL page) | EM2 to ~2028-09, recon through 2026-11-30 (NAIF) |

## 6. Not verified / not read

- Comment areas inside any .bsp (p11_sat336, raj2021, NH recon, od164): binary, not downloaded by rule.
- Exact Galileo probe end-of-signal time (only "58 minutes").
- System III entry longitude 4.88 W (thesis PDF 5.7 MB, over the 2 MB limit).
- Stern et al. 2015 Pluto paper (only quoted via AAAS/search); Stern et al. 2019 Arrokoth paper not read.
- Official NASA announcement of Juno's second extended mission; whether PJ90 happened normally.
- NAIF NEWHORIZONS/kernels/spk listing (did not load in my script).
- Dactyl discovery date conflict (Feb 17 vs a 1994 release saying March) — release not read.

---------------------------------------------------------------------------------------------------

## 7. Added while planning B2 (2026-12-17): these replace what is said above

**Pioneer 11 at Saturn is fitted to tracking: SOLID, 1979-08-20 12:00 to 1979-09-05 00:00 ET.** The notes inside `p11_sat336.bsp` were read with
spiceypy. In the file's own words: "Smoothed Pioneer 11 trajectory for the Saturn encounter", "created from a fit to Doppler data" (R. A. Jacobson,
2010-07-21). The old file (`p11-a.bsp`, which Horizons uses) is 900 to 1,700 km from it on the six dates compared, August 21 to September 4.

**The other Pioneer files.** NAIF's own labels inside `p10-a.bsp` and `p11-a.bsp`: "Reconstruction for archival purposes, but with uncertain pedigree."
Still DASHED.

**The Galileo probe's entry and descent were measured: SOLID to its last data.** (Corrected in section 8: the table `probetrj.tab` is a calculation.) PDS Atmospheres volume
https://atmos.nmsu.edu/PDS/data/gp_0001/data/ :

| File | What it holds |
|---|---|
| `dwe/probetrj.tab` | Position and velocity every second from the entry (450.3 km) for 90 minutes. Label: "trajectory data for the Galileo Probe during its descent", "OD126 with 53 sec late parachute", made 1996-11-08. It runs on past the last data. Axes: Jupiter-centered EME50 (B1950), not J2000. |
| `asi/upperatm.tab` | Entry, from the accelerometers: time, height, speed, flight path angle, latitude, longitude; 1,029 km down to 23 km |
| `asi/descent.tab` | Descent: time, height, pressure, temperature; 17 km above the 1-bar level down to 132.5 km below it, 22 bar. Its label: "not a list of measured points", but a profile that fits the data (Seiff et al. 1998) |

- The two `asi` tables count from "minor frame 0". The entry table passes 450 km 166 s before it, so minor frame 0 is 166 s after the entry of
  22:04:43.8 UTC. (The label's START_TIME, 22:01:44Z, does not fit that: it would put the entry a minute and 46 seconds earlier.)
- The last row is then 3,690 s after the entry, about 23:06:14 UTC. There `probetrj` is at -139.9 km and `asi` at -132.5 km, 7 km apart.

**The app's own asteroid orbits are far off on the flyby dates,** because they carry one 2026 orbit back with no pull from the planets: Gaspra 1.7 million km, Ida
11.4 million km, Arrokoth 3.3 million km (against Horizons).

**New Horizons, 2012-05-01 to 2012-12-31 and 2019 to 2024.** PDS `spkinfo.txt`: `nh_pred_od077.bsp` is "based on tracking data through August,
2013", which covers the gap of 2012 (not needed there, see section 8). `nh_pred_alleph_od161.bsp` is "reconstructed" before 2024-01-25. Horizons' tracking cut-off is 2026-07-20.

**Juno, checked again today:** Horizons still has tracking to 2026-11-30 23:05 TDB, then JPL's forecast to 2027-02-22 and its plan to 2028-09-02 01:37 TDB.

---------------------------------------------------------------------------------------------------

## 8. Corrections after building (2026-12-18): these replace what is said above

- **The Galileo probe's table is calculated, not measured.** The label of `dwe/probetrj.tab` says so: a program worked it out from the tracked entry, with a model of
  Jupiter's air made before the flight. At the last data it is 7.3 km too low, and it leaves out the wind. The app has the height from the probe's own sensors
  (`asi/upperatm.tab`, `asi/descent.tab`) and the place from `probetrj.tab`, carried east by the wind measured from the probe's signal (`dwe/wind.tab`, about 575 km
  in all). Still solid. The end of its data, not found before, is 23:06:09 UTC (PDS, `DWEDS.CAT`).
- **New Horizons, March 19 to September 7, 2007,** comes from `nh_pred_od077.bsp`: its notes say it was fitted to tracking to August 20, 2013. Those of
  `nh_recon_j2sep07_prelimv1.bsp` say "preliminary reconstructed" and do not speak of tracking, so it is not used. For 2012 `nh_pred_od077.bsp` is not needed:
  `nh_recon_od117_v01.bsp` has the craft from 2012-05-01, not only from 2012-12-31.
- **`nh_plu047_od122.bsp` does not hold the craft,** only Pluto and its moons. `nh_recon_pluto_od122_v01.bsp`, the same solution, has it.
- **The old Pioneer files jump.** They are 7 and 10 pieces that do not meet: by up to 126,512 km for Pioneer 10 (1983-06-12) and 458,951 km for Pioneer 11
  (1976-05-26). The app moves the end of the earlier piece onto the later one; most likely that end is what has drifted. The old files end on 1990-01-02, and from there the
  path is Predicted. At Saturn the old path is 562 to 1,516 km from the fitted one, with the Saturn the app has; the 900 to 1,700 km in section 7 were measured with the old
  file's own Saturn.
- **Juno's moons.** Horizons gives Juno from Ganymede with the navigation team's Ganymede, but Ganymede itself from JPL's usual set of moons, 11 to 12 km away. So the app has the
  team's moons: Juno from Jupiter less Juno from the moon. With the usual moon the pass of 2021 would be at 1,037 km and not 1,046.
- **Juno's forecast was made on November 23, 2026** (`spk_pre_261012_270222_261123_jm0910.bsp`), a week before the solid part ends. It does not rest on the tracking of that week. Only its
  start is moved, by 2.29 km, onto the end of the solid part.
