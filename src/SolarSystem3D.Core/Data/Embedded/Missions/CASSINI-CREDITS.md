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

Storing the path as polynomials moves it by up to 10 km in cruise, 1 km near planets and moons, and
0.1 km within 1,500 km of Titan's ground.

## Planets and moons

Each of NASA's files brings its own planets and moons, and Cassini's path near a planet is taken from them. Where a path changes
between the Sun and a planet, the app's own planets (AstroCore's, fitted to JPL Horizons within about 9 km) are used to join the two.

The app's moons come from Horizons (above). Near Phoebe, Cassini's path is `041014R_SCPSE_01066_04199.bsp`, whose own Phoebe is 20 km from
Horizons' at the closest approach. So the app's distance from Phoebe differs from that file's by a few km; `build_cassini_paths.py check`
prints both.

## Event sources

To be added with the mission events.
