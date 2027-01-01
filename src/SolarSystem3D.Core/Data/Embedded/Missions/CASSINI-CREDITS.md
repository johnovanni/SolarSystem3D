# Paths of Cassini and Huygens: sources and credits

`cassini.paths` is made by `tools/missions/build_cassini_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech, ESA. Cassini's path from NASA's Navigation and Ancillary Information Facility (NAIF) and JPL Horizons;
Huygens' entry and descent from the Huygens Descent Trajectory Working Group (DTWG; B. Kazeminejad and others), in NASA's
Planetary Data System (Atmospheres node).

**Both paths are solid: every part is fitted to real tracking.**

## Sources

| Craft | From | Source | Made from | From the center of |
|---|---|---|---|---|
| Cassini | 1997-10-15 09:27 | `co_1997288_97318_launch_v1.bsp` | 000331R_SK_LP0_V1P32 | Earth |
| Cassini | 1997-10-18 09:27 | `co_1997288_97318_launch_v1.bsp` | 000331R_SK_LP0_V1P32 | Sun |
| Cassini | 1997-11-15 00:00 | `co_1997319_99311_i_cru_v1.bsp` | 000331R_SK_LP0_V1P32 | Sun |
| Cassini | 1998-04-24 00:00 | `co_1997319_99311_i_cru_v1.bsp` | 000331R_SK_LP0_V1P32 | Venus |
| Cassini | 1998-04-28 00:00 | `co_1997319_99311_i_cru_v1.bsp` | 000331R_SK_LP0_V1P32 | Sun |
| Cassini | 1998-05-28 21:23 | `co_1997319_99311_i_cru_v1.bsp` | 000331RB_SK_V1P32_V2P12 | Sun |
| Cassini | 1999-06-22 00:00 | `co_1997319_99311_i_cru_v1.bsp` | 000331RB_SK_V1P32_V2P12 | Venus |
| Cassini | 1999-06-26 00:00 | `co_1997319_99311_i_cru_v1.bsp` | 000331RB_SK_V1P32_V2P12 | Sun |
| Cassini | 1999-07-06 16:01 | `co_1997319_99311_i_cru_v1.bsp` | 000331R_SK_V2P12_EP15 | Sun |
| Cassini | 1999-08-16 00:00 | `co_1997319_99311_i_cru_v1.bsp` | 000331R_SK_V2P12_EP15 | Earth |
| Cassini | 1999-08-19 02:00 | `co_1997319_99311_i_cru_v1.bsp` | 010420R_SCPSE_EP1_JP83 | Sun |
| Cassini | 1999-11-08 00:00 | `co_1999312_01066_o_cru_v1.bsp` | 010420R_SCPSE_EP1_JP83 | Sun |
| Cassini | 2000-12-01 00:00 | `co_1999312_01066_o_cru_v1.bsp` | 010420R_SCPSE_EP1_JP83 | Jupiter |
| Cassini | 2001-01-31 00:00 | `co_1999312_01066_o_cru_v1.bsp` | 010420R_SCPSE_EP1_JP83 | Sun |
| Cassini | 2001-03-07 12:00 | `041014R_SCPSE_01066_04199.bsp` | 041014R_SCPSE_01066_04199 | Sun |
| Cassini | 2004-06-01 00:00 | `041014R_SCPSE_01066_04199.bsp` | 041014R_SCPSE_01066_04199 | Saturn |
| Cassini | 2004-07-01 14:00 | `JPL Horizons` | 180628RU_SCPSE_04183_17258 | Saturn |
| Huygens | 2004-12-25 02:01 | `050214R_SCPSE_04336_05015.bsp` | 050214R_SCPSE_04336_05015 | Titan |
| Huygens | 2005-01-14 09:06 | `HUY_DTWG_ENTRY_EME2000_POS.TAB` |  | Titan |
| Huygens | 2005-01-14 09:29 | `HUY_DTWG_DESCENT_POS.TAB` |  | Titan |

Cassini's path ends at 2017-09-15 10:32:00 UTC, its last signal, at Saturn. Huygens' path starts at its separation from Cassini,
2004-12-25 02:00:00 UTC, and ends at touchdown, 2005-01-14 11:38:10.770 UTC. Before the separation Huygens rides on Cassini.

## NASA's and the DTWG's files

| File | Where | What its own notes say |
|---|---|---|
| `co_1997288_97318_launch_v1.bsp` | https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/ | `PRODUCT_VERSION_TYPE = ACTUAL`. Its notes: "created by merging regular reconstructed SPK files"; "contained only reconstructed trajectories". Made from 000331R_SK_LP0_V1P32, whose notes say "Final, archival trajectory reconstruction for Cassini for the period from Launch to Venus 1" (March 31, 2000). |
| `co_1997319_99311_i_cru_v1.bsp` | https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/ | `PRODUCT_VERSION_TYPE = ACTUAL`; as the launch file. Made from four reconstructions, by the merge log inside it: 000331R_SK_LP0_V1P32; 000331RB_SK_V1P32_V2P12 (Venus 1 to Venus 2); 000331R_SK_V2P12_EP15 ("Final, archival trajectory reconstruction ... Venus 2 to Earth"); and 010420R_SCPSE_EP1_JP83 ("Final, archival trajectory reconstruction for Cassini for the period from Earth flyby plus one day to Jupiter plus 83 days", April 20, 2001). |
| `co_1999312_01066_o_cru_v1.bsp` | https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/ | `PRODUCT_VERSION_TYPE = ACTUAL`. Made from 010420R_SCPSE_EP1_JP83 alone, with its reconstructed data arc "19 AUGUST 1999 02:04:30 UTC" to "23 MARCH 2001 04:10:30 UTC". |
| `041014R_SCPSE_01066_04199.bsp` | https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/ | `PRODUCT_VERSION_TYPE = "RECONSTRUCTION"` (NAV team, 2004-10-14); "Post-Jupiter Through Saturn Approach Reconstruction"; reconstructed data arc "28 February 2001 19:50 ET" to "12 August 2004 22:10 ET"; the orbit insertion burn modeled ("altered SOI model - fixed duration at AACS' value"). Planets: "Based on DE410; updated in OD solution"; moons: "Based on sat178". |
| `050214R_SCPSE_04336_05015.bsp` | https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/ | `PRODUCT_VERSION_TYPE = "RECONSTRUCTION"` (NAV team, February 14, 2005); "Ta + Apo to Tc + 2 Reconstruction Delivery". The probe (-150) from 2004-11-24 to "2005 JAN 14 09:06:56.706" ET; "2-way Doppler and Range through 16-JAN-2005 09:55"; "4 WA Probe opnavs" and "2 NA Probe opnavs"; "Separation modeled as an impulsive maneuver". |
| `HUY_DTWG_ENTRY_EME2000_POS.TAB` | https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/DATA/ | "Reconstructed probe position during entry in Inertial EME2000 cartesian coordinates", "Titan centered" (DTWG team, B. Kazeminejad, 2006-03-27). Data set HP-SSA-DTWG-6-TRAJECTORY-V1.0. |
| `HUY_DTWG_DESCENT_POS.TAB` | https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/DATA/ | "Reconstructed probe position during descent in Titan fixed spherical coordinates": altitude "with respect to the reference sphere of 2575 km from planet center", "west longitude", latitude (DTWG team, 2006-07-10). |
| `050214_PCK.TXT` | https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/GEOMETRY/ | The rotation of Titan the tables were made with: pole RA 36.41 - 0.036T + 2.66 sin S7, Dec 83.94 - 0.004T - 0.30 cos S7, W = 189.64 + 22.5769768d - 2.64 sin S7 (IAU 2000), radius 2575 km. |

The three cruise files are NAIF's merges for the Planetary Data System. Their notes name the reconstructions ("R") they were made from,
so they are used, and the four R files themselves are not needed. NAIF's spkinfo.txt names only three R files for
`co_1997319_99311_i_cru_v1.bsp`; the merge log inside the file also has 000331R_SK_V2P12_EP15, for 1999-07-06 to 1999-08-19, and its
segments change there.

SHA-256 of each file, with the labels that describe them:

- `https://naif.jpl.nasa.gov/pub/naif/generic_kernels/lsk/naif0012.tls` `678e32bdb5a744117a467cd9601cd6b373f0e9bc9bbde1371d5eee39600a039b`
- `https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc` `3dff7b1dbeceaa01f25467767d3fa25816051c85d162d1edf04acb310ee28bb1`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/co_1997288_97318_launch_v1.bsp` `b4758f013b20189a75cad7d99458bd98a31c0b2a5bf7723fc5134480500694ea`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/co_1997288_97318_launch_v1.lbl` `431ed2c97dd5e3a196679560d78e33fdb930914ece7d2fe9eb97051767dbf8b2`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/co_1997319_99311_i_cru_v1.bsp` `45fc9a410c08f607f365241d0ae2fdee6773ffe6881624079fac010766843a58`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/co_1997319_99311_i_cru_v1.lbl` `6cae3ba19185e26e7670908b0d68c31505dd6c743751291e11403a119dce5735`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/co_1999312_01066_o_cru_v1.bsp` `d7ce174e8e46732b91580ae0ba6d3a2a05bb3213e09946993044abcab66eea50`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/co_1999312_01066_o_cru_v1.lbl` `d9475f23702977c499a501c50b8ecbefad37c9a04c3ce94c2c92e3dc563d0b18`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/041014R_SCPSE_01066_04199.bsp` `2447d3ae4fb4ae19ef169b86a8515b84ce3aedf12abcb6c29c3a41a93cdf071d`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/041014R_SCPSE_01066_04199.lbl` `1423a9dfe67042cca5d1cc1b9b327c446ac9968086c786faf89323d28f9b8afc`
- `https://naif.jpl.nasa.gov/pub/naif/CASSINI/kernels/spk/041014R_SCPSE_01066_04199.bsp.lbl` `a19981abbdba300bcf15373c9ba2fd1e0bb67f7742a133eac0f131a0e8a83de7`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/050214R_SCPSE_04336_05015.bsp` `4c13a20e1efd17a38d36d036628268032181c78d0bfd72959803ff3c129ad161`
- `https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/050214R_SCPSE_04336_05015.lbl` `59f03f089b41c2b5b9d55ce86704ad2bc258f6a9799652c8c74b0c2e5053397b`
- `https://naif.jpl.nasa.gov/pub/naif/CASSINI/kernels/spk/050214R_SCPSE_04336_05015.bsp.lbl` `8b309f91206110a1ee06eae8548acf294b41369ab1b918a13747c7a320d225f4`
- `https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/DATA/HUY_DTWG_ENTRY_EME2000_POS.TAB` `5ec4dc69cce5774a8f1c4650f28ed35cfc797ff72f27037d18415794865d3d49`
- `https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/DATA/HUY_DTWG_ENTRY_EME2000_POS.LBL` `136c5485aaa46c88ee7aa8fe64edd79018ce5b1d6437059aa7d35f4fa1bcf610`
- `https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/DATA/HUY_DTWG_DESCENT_POS.TAB` `51a138950d221ce14b7cb827a95563380da67afed2bb5199b082ea89f0c9ab66`
- `https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/DATA/HUY_DTWG_DESCENT_POS.LBL` `22465cf9aeb52c63027100e9f43e26b97fca98af19a5c68f2ee8fc3c8856635f`
- `https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/GEOMETRY/050214_PCK.TXT` `bb653685c49734f38696975a4275843a8e503d6fbcd99df9869dbe232170b779`
- `https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/CATALOG/DATASET.CAT` `364603b913a0d9eef835b5fa827442304ab1292cda4bb7c631bd2727356c30ef`

## JPL Horizons

From 2004-07-01 14:00 TDB on, Cassini's path is JPL Horizons' (https://ssd.jpl.nasa.gov/horizons/), geometric, J2000 ecliptic, from Saturn's
center. There Horizons uses the navigation team's uniform reconstruction of the whole tour, 180628RU_SCPSE_04183_17258, fitted to
tracking after the mission ended. NAIF archived it but does not use it in its own lists: some science teams found it "not better than
the reconstruction done during operations" (https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/spkinfo.txt).
It was asked for every 10 minutes, and every 20 seconds in the 506 stretches, an hour to each side, where
the 10-minute samples missed Horizons' own speed by more than 0.05 m/s: close passes of Titan, and burns. Horizons named these sources:

- Cassini (spacecraft) (-82) {source: cassini_merge}
- Dione (604) {source: sat441l}
- Enceladus (602) {source: sat441l}
- Hyperion (607) {source: sat441l}
- Iapetus (608) {source: sat441l}
- Mimas (601) {source: sat441l}
- Phoebe (609) {source: sat441l}
- Rhea (605) {source: sat441l}
- Tethys (603) {source: sat441l}
- Titan (606) {source: sat441l}

The moons are Horizons' too, every hour, from Saturn's center, during every pass of Cassini within 100,000 km of Titan or 50,000 km of
another moon, a day to each side, and for Titan also from 2004-12-24 to 2005-01-16, Huygens' days. Elsewhere the app uses its own
orbit of each moon.

## Huygens

**Coast.** From the separation to the top of the atmosphere the path is the navigation team's reconstruction, `050214R_SCPSE_04336_05015.bsp`. It ends at
2005-01-14 09:05:52.523 UTC, where the DTWG's tables begin.

**Entry.** From there to 2005-01-14 09:28:05.000 UTC: the DTWG's table of positions from Titan's center on Earth's J2000 equator (`HUY_DTWG_ENTRY_EME2000_POS.TAB`).
Its label says it stops at 09:28:13.522 and the plan said 09:28:15.8; its last row is the time given here.

**Descent.** From there to touchdown: the DTWG's table of height above a sphere of 2,575 km, west longitude and latitude (`HUY_DTWG_DESCENT_POS.TAB`).
It is turned into space with the rotation of Titan it was made with (`050214_PCK.TXT`, the IAU numbers of 2000).

The data set's own description warns: the reconstruction of the descent "is not coherent with the altitude profile retrieved from the
Huygens radar altimeter" (https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/CATALOG/DATASET.CAT). Its heights may be off by more than their
stated uncertainty. The DTWG revised its reconstruction in 2010 (version 2.0, with Titan's new pole), in ESA's archive; that archive now asks
for a login, and it was not used.

**Landing place.** The app's Titan turns with today's rotation (IAU 2009 and 2015, from AstroCore). On it, Huygens' place is
10.573° S, 167.665° E (192.335° W), from Atkinson, Kazeminejad and Lebreton (2011), "Titan's new pole: Implications for the Huygens
entry and descent trajectory and landing coordinates", Adv. Space Res. 47(9):1622-1632, doi:10.1016/j.asr.2011.01.019, as given in
https://meetingorganizer.copernicus.org/EGU2015/EGU2015-162-2.pdf . The published uncertainty is about 10 km.
The table's last row, turned into space with the old rotation and back onto today's, is at 10.5709° S, 167.6824° E,
0.78 km along the ground from that place. On the older map the same spot is 10.2507° S, 192.3247° W, about 14 km north.

**Meeting the ground.** The end of the descent is moved onto the landing place on Titan's ellipsoid (2574.965 km at the equator,
2574.47 km at the poles, as in AstroCore), nothing at 150 km up (09:10:48.0 UTC) and all of it at touchdown:
0.778 km.

## Cassini's last minutes

From Horizons. Height above Saturn's 1-bar level (60,268 km at the equator, 54,364 km at the poles), and speed from Saturn's center.

| UTC | Height | Speed |
|---|---|---|
| 10:22:00 | 6,840 km | 33.117 km/s |
| 10:23:00 | 6,151 km | 33.278 km/s |
| 10:24:00 | 5,489 km | 33.433 km/s |
| 10:25:00 | 4,854 km | 33.584 km/s |
| 10:26:00 | 4,248 km | 33.730 km/s |
| 10:27:00 | 3,674 km | 33.869 km/s |
| 10:28:00 | 3,133 km | 34.003 km/s |
| 10:29:00 | 2,626 km | 34.129 km/s |
| 10:30:00 | 2,155 km | 34.247 km/s |
| 10:31:00 | 1,722 km | 34.358 km/s |
| 10:32:00 | 1,328 km | 34.460 km/s |

Horizons' path goes on after this, through Saturn and out again, which never happened. NASA: loss of signal at 10:32 UTC at Saturn
(Horizons' notes on Cassini).

## Jumps between sources

Where one source of a path meets the next, before any correction:

| Craft | Where | Before | After | Jump |
|---|---|---|---|---|
| Cassini | 1997-11-15 00:00 | `co_1997288_97318_launch_v1.bsp (000331R_SK_LP0_V1P32)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)` | 0.000 km |
| Cassini | 1998-05-28 21:23 | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)` | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)` | 32.197 km |
| Cassini | 1999-07-06 16:01 | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_V2P12_EP15)` | 8.205 km |
| Cassini | 1999-08-19 02:00 | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_V2P12_EP15)` | `co_1997319_99311_i_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | 2.837 km |
| Cassini | 1999-11-08 00:00 | `co_1997319_99311_i_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | 0.000 km |
| Cassini | 2001-03-07 12:00 | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | `041014R_SCPSE_01066_04199.bsp (041014R_SCPSE_01066_04199)` | 24.332 km |
| Cassini | 2004-07-01 14:00 | `041014R_SCPSE_01066_04199.bsp (041014R_SCPSE_01066_04199)` | `JPL Horizons (180628RU_SCPSE_04183_17258)` | 3.896 km |
| Huygens | 2005-01-14 09:06 | `050214R_SCPSE_04336_05015.bsp (050214R_SCPSE_04336_05015)` | `HUY_DTWG_ENTRY_EME2000_POS.TAB (HUY_DTWG_ENTRY_EME2000_POS.TAB)` | 24.395 km |
| Huygens | 2005-01-14 09:29 | `HUY_DTWG_ENTRY_EME2000_POS.TAB (HUY_DTWG_ENTRY_EME2000_POS.TAB)` | `HUY_DTWG_DESCENT_POS.TAB (HUY_DTWG_DESCENT_POS.TAB)` | 1.144 km |

## Corrections

The pieces come from different files, made with different planet positions, so they don't quite meet. Each correction below moves the
end of one piece onto its neighbor, or onto the landing place, and fades to nothing over the time given. A Sun-centered piece is moved to
meet a planet-centered one, using the planets the app uses; otherwise the earlier piece is moved to meet the later one.

| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|---|
| Cassini | 1997-10-18 09:27 | `co_1997288_97318_launch_v1.bsp (000331R_SK_LP0_V1P32)` | `co_1997288_97318_launch_v1.bsp (000331R_SK_LP0_V1P32)`, from Earth | 2.549 km | 13.8 days after |
| Cassini | 1998-04-24 00:00 | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)`, from Venus | 1.942 km | 30.0 days before |
| Cassini | 1998-04-28 00:00 | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)`, from Venus | 2.100 km | 15.4 days after |
| Cassini | 1998-05-28 21:23 | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_LP0_V1P32)` | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)`, from Sun | 32.197 km | 15.4 days before |
| Cassini | 1999-06-22 00:00 | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)` | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)`, from Venus | 3.865 km | 30.0 days before |
| Cassini | 1999-06-26 00:00 | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)` | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)`, from Venus | 3.640 km | 5.3 days after |
| Cassini | 1999-07-06 16:01 | `co_1997319_99311_i_cru_v1.bsp (000331RB_SK_V1P32_V2P12)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_V2P12_EP15)`, from Sun | 8.205 km | 5.3 days before |
| Cassini | 1999-08-16 00:00 | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_V2P12_EP15)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_V2P12_EP15)`, from Earth | 1.650 km | 20.2 days before |
| Cassini | 1999-08-19 02:00 | `co_1997319_99311_i_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | `co_1997319_99311_i_cru_v1.bsp (000331R_SK_V2P12_EP15)`, from Earth | 2.837 km | 30.0 days after |
| Cassini | 2000-12-01 00:00 | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)`, from Jupiter | 3.322 km | 30.0 days before |
| Cassini | 2001-01-31 00:00 | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)`, from Jupiter | 4.730 km | 17.8 days after |
| Cassini | 2001-03-07 12:00 | `co_1999312_01066_o_cru_v1.bsp (010420R_SCPSE_EP1_JP83)` | `041014R_SCPSE_01066_04199.bsp (041014R_SCPSE_01066_04199)`, from Sun | 24.332 km | 17.8 days before |
| Cassini | 2004-06-01 00:00 | `041014R_SCPSE_01066_04199.bsp (041014R_SCPSE_01066_04199)` | `041014R_SCPSE_01066_04199.bsp (041014R_SCPSE_01066_04199)`, from Saturn | 26.593 km | 30.0 days before |
| Cassini | 2004-07-01 14:00 | `041014R_SCPSE_01066_04199.bsp (041014R_SCPSE_01066_04199)` | `JPL Horizons (180628RU_SCPSE_04183_17258)`, from Saturn | 3.896 km | 15.3 days before |
| Huygens | 2005-01-14 09:06 | `050214R_SCPSE_04336_05015.bsp (050214R_SCPSE_04336_05015)` | `HUY_DTWG_ENTRY_EME2000_POS.TAB`, from Titan | 24.395 km | 10.1 days before |
| Huygens | 2005-01-14 09:29 | `HUY_DTWG_ENTRY_EME2000_POS.TAB` | `HUY_DTWG_DESCENT_POS.TAB`, from Titan | 1.144 km | 11.1 minutes before |
| Huygens | 2005-01-14 11:39 | `HUY_DTWG_ENTRY_EME2000_POS.TAB and HUY_DTWG_DESCENT_POS.TAB` | landing place | 0.778 km | 147.4 minutes before |
| Huygens | 2004-12-25 02:01 | `050214R_SCPSE_04336_05015.bsp` | `Cassini at the separation (180628RU_SCPSE_04183_17258)`, from Saturn | 6.994 km | 10.1 days after |

## Steps taken out

Around Saturn, Horizons' path is a chain of the navigation team's solutions. Where one gives way to the next, the craft steps aside within 20 seconds: at 151 places by
over 50 m. No engine did that. The path before each is moved onto the solution after it, by a move that grows smoothly from nothing and adds at most
2 m/s to the speed. Those over 1 km:

| UTC | Step | Spread over |
|---|---|---|
| 2004-07-17T11:58:46Z | 118.5 km | 24.7 hours before |
| 2004-09-03T11:58:46Z | 62.5 km | 13.0 hours before |
| 2004-12-01T11:58:46Z | 1.6 km | 0.3 hours before |
| 2005-01-15T12:58:46Z | 4.0 km | 0.8 hours before |
| 2005-02-03T11:59:06Z | 10.0 km | 2.1 hours before |
| 2005-03-01T11:59:06Z | 3.5 km | 0.7 hours before |
| 2005-03-22T00:59:06Z | 2.1 km | 0.4 hours before |
| 2005-04-07T06:58:46Z | 3.5 km | 0.7 hours before |
| 2005-09-02T00:59:06Z | 1.1 km | 0.2 hours before |
| 2005-09-14T05:59:06Z | 4.3 km | 0.9 hours before |
| 2005-10-02T11:58:46Z | 2.3 km | 0.5 hours before |
| 2005-10-20T05:59:06Z | 4.0 km | 0.8 hours before |
| 2005-11-16T05:59:06Z | 7.4 km | 1.5 hours before |
| 2005-12-14T05:58:46Z | 3.0 km | 0.6 hours before |
| 2006-02-05T05:58:45Z | 1.1 km | 0.2 hours before |
| 2006-03-09T11:58:45Z | 2.2 km | 0.5 hours before |
| 2006-05-10T11:58:45Z | 3.0 km | 0.6 hours before |
| 2006-06-11T11:59:05Z | 4.4 km | 0.9 hours before |
| 2006-09-17T11:59:05Z | 5.6 km | 1.2 hours before |
| 2007-03-18T11:58:45Z | 1.3 km | 0.3 hours before |
| 2007-04-16T11:58:45Z | 2.0 km | 0.4 hours before |
| 2007-05-05T11:58:45Z | 2.0 km | 0.4 hours before |
| 2007-05-20T11:58:45Z | 1.8 km | 0.4 hours before |
| 2007-09-19T11:58:45Z | 3.1 km | 0.6 hours before |
| 2007-11-25T05:58:45Z | 1.2 km | 0.3 hours before |
| 2008-03-07T11:58:45Z | 1.4 km | 0.3 hours before |
| 2008-03-18T11:58:45Z | 1.9 km | 0.4 hours before |
| 2008-09-28T11:58:45Z | 1.9 km | 0.4 hours before |
| 2009-10-02T19:58:44Z | 1.7 km | 0.3 hours before |
| 2009-10-23T17:58:44Z | 2.3 km | 0.5 hours before |
| 2009-11-13T22:58:44Z | 5.3 km | 1.1 hours before |
| 2009-12-05T17:58:44Z | 1.7 km | 0.4 hours before |
| 2009-12-21T17:58:44Z | 1.7 km | 0.4 hours before |
| 2010-01-21T20:58:44Z | 2.4 km | 0.5 hours before |
| 2010-02-24T21:58:44Z | 9.1 km | 1.9 hours before |
| 2010-03-26T16:59:04Z | 5.7 km | 1.2 hours before |
| 2010-04-20T05:59:04Z | 7.5 km | 1.6 hours before |
| 2010-06-13T19:58:44Z | 4.3 km | 0.9 hours before |
| 2010-06-27T11:58:44Z | 2.0 km | 0.4 hours before |
| 2010-08-04T01:58:44Z | 4.3 km | 0.9 hours before |
| 2010-09-13T04:58:44Z | 4.4 km | 0.9 hours before |
| 2010-10-29T05:59:04Z | 4.5 km | 0.9 hours before |
| 2010-11-22T05:59:04Z | 12.2 km | 2.5 hours before |
| 2011-01-03T11:59:04Z | 10.6 km | 2.2 hours before |
| 2011-02-10T05:59:04Z | 7.8 km | 1.6 hours before |
| 2011-09-03T05:59:04Z | 4.9 km | 1.0 hours before |
| 2011-10-30T05:58:44Z | 1.2 km | 0.3 hours before |
| 2012-02-11T17:58:44Z | 2.2 km | 0.5 hours before |
| 2012-04-07T02:59:04Z | 7.1 km | 1.5 hours before |
| 2012-04-25T01:58:44Z | 2.7 km | 0.6 hours before |
| 2012-05-15T01:58:44Z | 9.5 km | 2.0 hours before |
| 2012-05-30T21:58:44Z | 4.5 km | 0.9 hours before |
| 2012-07-17T15:58:43Z | 9.0 km | 1.9 hours before |
| 2012-09-13T11:58:43Z | 3.1 km | 0.6 hours before |
| 2012-10-30T07:58:43Z | 5.8 km | 1.2 hours before |
| 2012-11-23T07:58:43Z | 3.2 km | 0.7 hours before |
| 2013-02-07T20:58:43Z | 1.6 km | 0.3 hours before |
| 2013-03-04T03:59:03Z | 2.1 km | 0.4 hours before |
| 2013-03-28T04:58:43Z | 1.2 km | 0.2 hours before |
| 2013-12-18T18:59:03Z | 1.8 km | 0.4 hours before |
| 2014-09-08T17:58:43Z | 1.3 km | 0.3 hours before |
| 2014-11-23T11:58:43Z | 2.5 km | 0.5 hours before |
| 2014-12-31T09:59:03Z | 1.2 km | 0.2 hours before |
| 2015-04-26T16:58:43Z | 2.2 km | 0.5 hours before |
| 2015-06-10T05:59:03Z | 6.7 km | 1.4 hours before |
| 2015-06-29T05:59:03Z | 7.1 km | 1.5 hours before |
| 2015-08-10T17:59:02Z | 4.9 km | 1.0 hours before |
| 2015-09-18T18:58:42Z | 5.0 km | 1.0 hours before |
| 2015-10-22T01:58:42Z | 4.7 km | 1.0 hours before |
| 2015-11-06T15:58:42Z | 5.0 km | 1.0 hours before |
| 2015-12-13T13:58:42Z | 1.8 km | 0.4 hours before |
| 2016-04-24T19:58:42Z | 6.9 km | 1.4 hours before |
| 2016-05-25T09:59:02Z | 2.3 km | 0.5 hours before |
| 2016-07-19T04:58:42Z | 1.2 km | 0.3 hours before |
| 2016-08-04T04:58:42Z | 1.6 km | 0.3 hours before |
| 2017-04-14T22:58:41Z | 2.4 km | 0.5 hours before |
| 2017-04-27T19:58:41Z | 4.2 km | 0.9 hours before |
| 2017-08-12T03:59:01Z | 2.4 km | 0.5 hours before |

Storing the path as polynomials moves it by up to 10 km in cruise, 1 km near planets and moons, and
0.1 km within 1,500 km of Titan's ground.

## Planets and moons

Each of NASA's files brings its own planets and moons, and Cassini's path near a planet is taken from them. Where a path changes
between the Sun and a planet, the app's own planets (AstroCore's, fitted to JPL Horizons within about 9 km) are used to join the two.

The app's moons come from Horizons (above). Near Phoebe, Cassini's path is `041014R_SCPSE_01066_04199.bsp`, whose own Phoebe is 20 km from
Horizons' at the closest approach. So the app's distance from Phoebe differs from that file's by a few km; `build_cassini_paths.py check`
prints both.

## Event sources

This part is written by hand; the tool keeps it. Each date, time, distance and place in the mission's messages (Descriptions/cassini-huygens.json) was checked on
2026-12-17 on a page named here. "Read" means the page was opened and the wording is quoted; "search result only" means a search gave the wording but
the page itself was not opened, or could not be; such an item is marked. Times are UTC. Where sources disagree, the app uses the reconstructed path or
the navigation team's figure, and the other is listed under "Where sources disagree".

**Closest approaches.** Each flyby event is at the minute nearest the least height of Cassini's path above the body's IAU shape (pck00011; Saturn's and
Jupiter's at the 1-bar level). The height in each message is the path's own, as the app draws it, to three figures, and agrees with the published one within
1% wherever the plan's events table states a distance (a test works each one out again, `ClosestApproachesMatchThePublished`).

| Event | Time used | Height in the message (path) | Page and wording |
|---|---|---|---|
| Launch | 1997-10-15 09:27 (the first whole minute of the path, which starts at 09:26:08) | | NASA, https://science.nasa.gov/missions/cassini/remembering-cassinis-beautiful-launch-19-years-ago (read): "Launch occurred at 4:43 a.m. EDT, Oct. 15, 1997 from Launch Complex 40 on Cape Canaveral Air Station" = 08:43 UTC. |
| Venus | 1998-04-26 13:45 | 284 km (283.8) | NASA PDS, https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/CATALOG/MISSION.CAT (read): "The first Venus encounter occurred on 26 April 1998", "the altitude was 284 km". |
| Venus again | 1999-06-24 20:30 | 603 km (602.6) | NASA, https://science.nasa.gov/missions/cassini/significant-event-report-for-week-ending-6301999/ (read): "Closest Approach occurred on June 24, at 20:29:55 UTC at an altitude of 602.6 kilometers above the surface of Venus." |
| Earth | 1999-08-18 03:28 | 1,171 km (1,175.2) | JPL, https://www.jpl.nasa.gov/news/cassini-successfully-completes-flyby-of-earth/ (read): "8:28 p.m. Pacific Daylight Time (03:28 Universal Time August 18)", "about 1,171 kilometers". The plan's events table states 1,171 km, so the message keeps it; it is 0.4% from the path's height above Earth's ellipsoid (1,171 km is the height above the equatorial radius). |
| Jupiter | 2000-12-30 10:04 | 9.7 million km (9.72 million) | NASA, https://science.nasa.gov/missions/cassini/cassini-celebrates-10-years-since-jupiter-encounter/ (read): "Dec. 30, 2000, at 2:05 a.m. Pacific Time (10:05 a.m. UTC)", "within about 9.7 million kilometers (6 million miles) of Jupiter's cloud tops". The path's closest is 10:04:22. |
| Phoebe | 2004-06-11 19:34 | 2,080 km (2,079.8) | JPL, https://www.jpl.nasa.gov/news/cassini-makes-close-observations-of-phoebe/ (read): "Friday, June 11", "approximately 2,068 kilometers (about 1,285 miles)". The page gives no time; the path's closest is 19:33:37. |
| Arrival at Saturn | 2004-07-01 02:38 | 20,500 km (20,544) | NASA, https://science.nasa.gov/resource/saturn-arrival-a-guide-to-saturn-orbit-insertion/ (read): crossing the ring plane, a burn of "approximately 96 minutes", closest approach "19,980 kilometers (12,400 miles) from Saturn's cloud tops" at 9:03 p.m. PDT (Earth received time). See "Where sources disagree". |
| Titan | 2004-10-26 15:30 | 1,174 km (1,174.4) | NASA, https://science.nasa.gov/missions/cassini/titan-flyby-a-t-a-oct-26-2004/ (read): "Oct. 26, 2004 (15:30 SCET)", "730 miles (1,174 km)". |
| Separation (Huygens) | 2004-12-25 02:00:00 | | ESA, https://www.esa.int/Newsroom/Press_Releases/Huygens_begins_its_final_journey_into_the_unknown (read): "The separation occurred at 02:00 UTC (03:00 CET)", "its 20-day coast phase to Titan". Huygens' path starts there (cassini-reference.json, "separationUtc"). |
| Entering the atmosphere (Huygens) | 2005-01-14 09:05:52.5 | about 1,250 km up, at 6 km/s | The first row of the Huygens team's reconstructed entry, `HUY_DTWG_ENTRY_EME2000_POS.TAB`, where the path enters the table of the atmosphere: 1,247.7 km above the 2,575 km sphere, 6.0285 km/s (research file, from the table). The height in the message is the path's, rounded to 10 km. |
| Parachute (Huygens) | 2005-01-14 09:10:21.0 | about 155 km up (154.9) | The start of the parachute sequence, T0, in `HUY_DTWG_ENTRY.TAB`: 09:10:20.999 at 154.8 km (research file). NASA, https://science.nasa.gov/missions/cassini/cassini-significant-events-011305-011905/ (read): "The descent lasted 2 hours and 27 minutes." |
| Landing (Huygens) | 2005-01-14 11:38:10.769 | | The last row of `HUY_DTWG_DESCENT_POS.TAB`, the path's touchdown (`touchdown` in Descriptions/cassini-huygens.json). ESA, https://sci.esa.int/web/cassini-huygens/-/36396-results-from-huygens (read): "11:38:11 Landing". |
| Last data (Huygens) | 2005-01-14 12:50:24 | 72 minutes after the landing | ESA, https://sci.esa.int/web/cassini-huygens/-/36396-results-from-huygens (read): "12:50:24 Cassini signal detection ended, giving 72 minutes data on surface." Why: NASA, https://science.nasa.gov/missions/cassini/cassini-significant-events-011305-011905/ (read): "loss of signal was due to the orbiter moving outside the beamwidth of the Huygens transmitting antennas". |
| Enceladus | 2005-07-14 19:55 | 166 km (165.7) | JPL, https://www.jpl.nasa.gov/images/pia07723-enceladus-the-plot-thickens/ (read): "the flyby on July 14, 2005", "within 175 kilometers (109 miles) from the surface", "a large peak in the abundance of water vapor", "fine, powder-sized icy particles", "'tiger stripe' fractures straddling the south pole". See "Where sources disagree". |
| Lakes on Titan | 2006-07-22 00:25 | 950 km (950.4) | NASA, https://science.nasa.gov/missions/cassini/titan-flyby-t-16-july-22-2006-utc/ (read): "July 21, 2006 (July 22 UTC)", "590 miles (950 km)". JPL, https://www.jpl.nasa.gov/news/cassini-finds-lakes-on-titans-arctic-region/ (read): "Numerous well-defined dark patches resembling lakes are present in radar images of Titan's high latitudes", "the liquids in the lakes are most likely methane or a combination of methane and ethane". |
| Equinox | 2009-08-11 12:00 | | NASA, https://science.nasa.gov/missions/cassini/cassini-significant-events-080509-081109/ (read): "The solar ring plane crossing which occurred today", Tuesday, Aug. 11, "sunlight will hit Saturn's thin rings edge-on", "the rings simply vanish", out-of-plane structures "cast long shadows across the rings". It gives the day only, so the clock goes to the middle of it. |
| Photo of Earth | 2013-07-19 21:27 | 1.44 billion km (1.446 billion) | NASA, https://www.nasa.gov/home/hqnews/2013/jun/HQ_13-187_Cassini_Earth_Photo.html (read): "Cassini will start obtaining the Earth part of the mosaic at 5:27 p.m. EDT (2:27 p.m. PDT or 21:27 UTC)", "898 million (1.44 billion kilometers) away", "while Saturn is eclipsing the sun from Cassini's point of view". JPL, https://www.jpl.nasa.gov/images/pia17172-the-day-the-earth-smiled (read): "On July 19, 2013 ... Cassini spacecraft slipped into Saturn's shadow". The public was asked to wave: NASA, https://science.nasa.gov/resource/wave-at-saturn (read). |
| Through the plume | 2015-10-28 15:23 | 49 km (49.2) | JPL, https://www.jpl.nasa.gov/news/deepest-ever-dive-through-enceladus-plume-completed/ (read): "Oct. 28, 2015", "at approximately 8:22 a.m. PDT (11:22 a.m. EDT)", "30 miles (49 kilometers) above the moon's south polar region". The path's closest is 15:22:42. |
| Last Titan pass | 2017-04-22 06:08 | 980 km (980.3) | JPL, https://www.jpl.nasa.gov/news/cassini-completes-final-and-fateful-titan-flyby/ (read): "its 127th and final close approach to Titan on April 21 at 11:08 p.m. PDT", "about 608 miles (979 kilometers)", and from it "22 dives between the rings and the planet, beginning April 26". |
| First dive inside the rings | 2017-04-26 09:03 | 2,950 km (2,947.8) | JPL, https://www.jpl.nasa.gov/news/nasa-spacecraft-dives-between-saturn-and-its-rings/ (read): ring-plane crossing at "2 a.m. PDT (5 a.m. EDT) on April 26", "about 1,900 miles (3,000 kilometers) of Saturn's cloud tops". See "Where sources disagree". |
| The end | 2017-09-15 10:31 | 83 minutes for the last signal to reach Earth (path: 83.4) | JPL Horizons' notes on Cassini (-82, research file): atmospheric entry at 10:31 UTC and loss of signal at 10:32 UTC at Saturn, received on Earth at 11:55. NASA, https://www.nasa.gov/news-release/nasas-cassini-spacecraft-ends-its-historic-exploration-of-saturn/ (read): "Loss of contact with the Cassini spacecraft occurred at 7:55 a.m. EDT", the plunge was intentional, to keep Saturn's moons, Enceladus above all, clean for future study. |

### Huygens' landing place

NASA, https://science.nasa.gov/resource/huygens-landing-site-2/ (read): "The landing site is located on the boundary between the bright region called Adiri
and the dark one called Shangri-la", "a latitude of 10.3° south and a longitude of 192.32° west (or 167.7° east)". So the app calls the place "Between Adiri
and Shangri-La, Titan", not "Adiri region", which would put it inside Adiri. Shangri-La is spelled as on the IAU's map of Titan (USGS Gazetteer of
Planetary Nomenclature), from which the app's "Feature names" come. The latitude and longitude are on today's map of Titan, above (Atkinson, Kazeminejad and
Lebreton 2011); NASA's 10.3° S is on the older map.

### Where sources disagree

- **Launch time:** 08:43 UTC (NASA, above) and 08:55 UTC (NASA PDS, MISSION.CAT, read: "on 15 October 1997 at 08:55 UTC"). The app says 08:43.
- **Saturn arrival:** NASA's 19,980 km "from Saturn's cloud tops" fits a height above Saturn's equatorial radius, 60,268 km. Cassini was then at 16° N,
  where the 1-bar level is lower, and the path's height above it is 20,544 km, 2.8% more. The message gives the path's height. MISSION.CAT has the plan
  before arrival, 18,000 km.
- **First Grand Finale dive:** JPL's "about 3,000 km" is a round figure; the path's least height above the 1-bar level is 2,947.8 km, 1.7% less. The
  message gives the path's height.
- **Enceladus, July 14, 2005:** JPL's 175 km against 166 km above Enceladus's IAU shape (pck00011; 165.7 km in the app, 166.2 km in the file, 168.4 km in
  Horizons above a mean radius): 5.3% apart. The message gives the path's height.
- **Phoebe:** JPL's 2,068 km against 2,080 km in the app. Near Phoebe the path is NAIF's 041014R file, and the app places Phoebe with JPL Horizons, whose
  Phoebe is 20 km from that file's (see "Planets and moons"); the file's own height is 2,071.9 km. The message gives the app's height.
- **Earth flyby:** 1,171 km (JPL, after the flyby), 1,175 km (MISSION.CAT), 1,166 km (the target before it, search result only), and 1,175.2 km above the
  ellipsoid on the path. The message keeps the owner's 1,171 km, 0.4% from the path.
- **Jupiter:** 10:05 UTC (NASA), "2:12 a.m." in JPL's release of December 30, 2000 (search result only, time zone not seen); the path's closest is 10:04:22.
- **Titan, October 26, 2004:** ESA, https://sci.esa.int/web/cassini-huygens/-/36042-successful-titan-a-flyby (search result only), has "03:30 UT, 27 October 2004"
  and about 1,200 km; NASA and the path have 15:30 UTC on the 26th and 1,174 km.
- **Huygens' entry:** the nominal hand-off at 1,270 km (the Huygens team, ESA) and 09:05:56 (ESA, results page above), against the reconstructed table's
  first row, 1,247.7 km at 09:05:52.5. The app uses the reconstruction.
- **Parachute:** 09:10:20.999 (the reconstruction's T0), 09:10:20.828 (NASA PDS integrated timeline, research file) and 09:10:24 "Main parachute" (ESA,
  results page above). The app uses the reconstruction, to the second: 09:10:21.
- **Touchdown:** 11:38:10.77 (the reconstruction; Kazeminejad and others 2007) and 11:38:11 (ESA); "around 11:30" and 11:27 in ESA's timeline from before
  the landing; 11:24:20 in JPL Horizons' prediction for -150.
- **Last data:** 12:50:24 (ESA) and 1:12:09 of surface data (NASA, page above), which is 12:50:20. The app uses ESA's.
- **Separation date:** December 25 at 02:00 UTC (ESA) and "24 December 2004" (MISSION.CAT, the date in the United States).
- **Huygens' landing latitude:** 10.3° S (NASA, 2005; on the older map), 10.2507° S (the reconstruction's own table, older map), 10.573° S (today's map,
  2011; used by the app).
- **Equinox:** NASA gives the day. By the app's Saturn and its IAU pole the Sun crosses Saturn's equator at 00:46 UTC; the research file, from JPL Horizons
  as seen from Earth, has about 02:04 UTC at Saturn. A hundredth of a degree in Saturn's pole moves the crossing by about a day, so the app claims only the
  day and puts the event at its middle.
- **Photo of Earth:** NASA's 21:27 UTC is the start of the 15 minutes, and it is the time people on Earth were asked to wave, so it may be Earth time
  (light leaving or reaching Earth) rather than the time at Cassini, about 80 minutes later. The release does not say. The app uses 21:27 UTC as written,
  and the event's slow window is a day either way.
- **The research file** said the entry table `HUY_DTWG_ENTRY.TAB` ends at 09:28:15.815; it ends at 09:28:04.999. The research file was corrected on 2026-12-17.
