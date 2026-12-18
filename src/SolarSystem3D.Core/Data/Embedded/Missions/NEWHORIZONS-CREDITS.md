# Path of New Horizons: sources and credits

`newhorizons.paths` is made by `tools/missions/build_newhorizons_paths.py`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech, Johns Hopkins University Applied Physics Laboratory, Southwest Research Institute, and the navigation team at KinetX.
The files are from NASA's Planetary Data System, at NAIF; planets, moons and Arrokoth are from JPL Horizons.

**Solid from launch to 2026-07-20 19:11, when the tracking in this path ends. After that the path is JPL's forecast, and dashed.**

## Sources

| From | Label | Source | From the center of |
|---|---|---|---|
| 2006-01-19 19:51 | Tracked | `nh_recon_e2j_v1.bsp` | Earth |
| 2006-01-22 02:40 | Tracked | `nh_recon_e2j_v1.bsp` | Sun |
| 2007-01-28 13:12 | Tracked | `nh_recon_e2j_v1.bsp` | Sun |
| 2007-02-21 00:00 | Tracked | `nh_recon_e2j_v1.bsp` | Jupiter |
| 2007-03-07 00:00 | Tracked | `nh_recon_e2j_v1.bsp` | Sun |
| 2007-03-19 00:00 | Tracked | `nh_pred_od077.bsp` | Sun |
| 2007-03-30 22:19 | Tracked | `nh_pred_od077.bsp` | Sun |
| 2007-09-07 05:00 | Tracked | `nh_recon_od077_v01.bsp` | Sun |
| 2012-05-01 13:47 | Tracked | `nh_recon_od117_v01.bsp` | Sun |
| 2014-12-08 05:13 | Tracked | `nh_recon_pluto_od122_v01.bsp` | Sun |
| 2015-07-02 00:00 | Tracked | `nh_recon_pluto_od122_v01.bsp` | Pluto |
| 2015-07-27 00:00 | Tracked | `nh_recon_pluto_od122_v01.bsp` | Sun |
| 2015-09-27 06:13 | Tracked | `nh_recon_arrokoth_od147_v01.bsp` | Sun |
| 2018-12-25 00:00 | Tracked | `nh_recon_arrokoth_od147_v01.bsp` | Arrokoth |
| 2019-01-08 00:00 | Tracked | `nh_recon_arrokoth_od147_v01.bsp` | Sun |
| 2019-02-07 00:00 | Tracked | `nh_pred_alleph_od161.bsp`, solution 157 | Sun |
| 2021-10-01 00:01 | Tracked | `nh_pred_alleph_od161.bsp`, solution 161 | Sun |
| 2024-01-25 00:00 | Tracked | JPL Horizons, solution 165 | Sun |
| 2024-06-05 06:00 | Tracked | JPL Horizons, solution 166 | Sun |
| 2026-07-20 19:11 | Predicted | JPL Horizons, solution 166 | Sun |

The path starts at 2006-01-19 19:50:13 UTC, where NASA's file does, and ends on 2050-01-01.

## NASA's path files

From https://naif.jpl.nasa.gov/pub/naif/pds/data/nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/spk/

| File | What its own notes say |
|---|---|
| `nh_recon_e2j_v1.bsp` | "generated from a navigation solution using radio metric tracking data over the span of the trajectory". Uncertainty, 3-D and 1 sigma: 200 km for "Cruise 1", from Earth to Jupiter, and 10,000 km for "Cruise 2", from Jupiter on. See the note below the table. |
| `nh_pred_od077.bsp` | Navigation solution 77: "reconstructed before DCO; predict after DCO", with "a tracking DCO of August 20, 2013 15:26 UTC". See the note below the table. |
| `nh_recon_od077_v01.bsp` | Cut from navigation solution 77 before the end of its tracking, August 20, 2013: "a de facto reconstructed SPK". |
| `nh_recon_od117_v01.bsp` | Cut from navigation solution 117 before the end of its tracking, July 19, 2015: "a de facto reconstructed SPK". |
| `nh_recon_pluto_od122_v01.bsp` | Navigation solution 122, with tracking to September 27, 2015, where the file ends. Its pass of Pluto is uncertain by 3 to 4 km across and 0.6 seconds along (1 sigma). |
| `nh_recon_arrokoth_od147_v01.bsp` | Navigation solution 147, "Pluto to Ulitma Thule Reconstruction" (their spelling), with tracking to February 14, 2019, where the file ends. Its pass of Arrokoth is uncertain by 0.1 to 0.2 km across and 0.02 seconds along (1 sigma). |
| `nh_pred_alleph_od161.bsp` | To 2021-10-01 navigation solution 157, with tracking to June 1, 2022; then solution 161, with tracking to January 25, 2024, 02:47:53. |

**`nh_recon_e2j_v1.bsp`** is used to 2007-03-19, so 10,000 km is its own figure for the last 19 days. But where the next file takes over, with six more
years of tracking behind it, the two have the craft 11 km apart.

**`nh_pred_od077.bsp`** has "pred" in its name because it runs on past its tracking, to 2015. It is used for 2007-03-19 to 2007-09-07 only, long before
that ended. `nh_recon_od077_v01.bsp` is the same solution without the part after its tracking, and starts where this ends. NASA's folder also has
`nh_recon_j2sep07_prelimv1.bsp` for these months, a "preliminary reconstructed trajectory" good to 150 km (1 sigma). Its notes do not say that it is fitted to
tracking, so it is not used. It has the craft 0.2 to 15 km from where this file does, on the five dates compared (2026-12-18).

**`nh_pred_alleph_od161.bsp`** has "pred" in its name because it runs on past its tracking. Only the part before that is used.

**JPL Horizons** (https://ssd.jpl.nasa.gov/horizons/, notes on -98 revised 2026-09-01) joins navigation solutions too, with "tracking data cut-off
July 20, 2026 19:11:55 TDB". It goes over from solution 165 to 166 on 2024-06-05. Its notes do not say when the tracking of 165 ended. Solution 164
(`nh_pred_alleph_od164.bsp`, in the same folder) has tracking to April 18, 2025, so the later 165 should have all of the months used here behind it.

SHA-256 of each file:

- `nh_recon_e2j_v1.bsp` `cf8e3713785f04f62380eda1c44c706420c6d39314d86e9e709451b9c458b4ab`
- `nh_pred_od077.bsp` `28a68c63c443d4b6d285aa2465326624e08cc389f81aacdd3af3fdbc02ffad0c`
- `nh_recon_od077_v01.bsp` `a7304b7c7e6f6e5179cf3fb834b9390cca1934f5274db7761c8d23b7e9fe3da5`
- `nh_recon_od117_v01.bsp` `add442ff6bb4b043b518e0ef1249aab65f70a10f91cd33994e241190b8dbcd4e`
- `nh_recon_pluto_od122_v01.bsp` `9c4186d6e444a55ebad769569ebe3640fc8bf5e1eb3f1766c249ae0379ecc434`
- `nh_recon_arrokoth_od147_v01.bsp` `3595162b808bfd7e98c9871c538de98b660b905d5ec341191e09c16e59e12ce0`
- `nh_pred_alleph_od161.bsp` `02c39b765987ac5332d09c3aa5abdeb162d48241d301b21f3aa818e77025b63a`

## Corrections

The pieces come from different solutions, made with different planet positions, so they don't quite meet. Where the center changes, the Sun-centered
piece is moved to meet the other, which stays as its file has it. Otherwise the earlier one is moved to meet the later one. Each move fades to nothing
over the days given. From 2007-01-28 to 2007-03-30 the first two files count from Jupiter and its moons together and hold no planets; Horizons
has Jupiter's place there.

| Join | Piece that was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2006-01-22 02:40 | nh_recon_e2j_v1.bsp | nh_recon_e2j_v1.bsp, from Earth | 1.8 km | 30.0 days after |
| 2007-01-28 13:12 | nh_recon_e2j_v1.bsp | nh_recon_e2j_v1.bsp | 53.7 km | 30.0 days before |
| 2007-02-21 00:00 | nh_recon_e2j_v1.bsp | nh_recon_e2j_v1.bsp, from Jupiter | 1.2 km | 11.7 days before |
| 2007-03-07 00:00 | nh_recon_e2j_v1.bsp | nh_recon_e2j_v1.bsp, from Jupiter | 0.6 km | 6.0 days after |
| 2007-03-19 00:00 | nh_recon_e2j_v1.bsp | nh_pred_od077.bsp | 10.6 km | 6.0 days before |
| 2007-03-30 22:19 | nh_pred_od077.bsp | nh_pred_od077.bsp | 49.6 km | 6.0 days before |
| 2012-05-01 13:47 | nh_recon_od077_v01.bsp | nh_recon_od117_v01.bsp | 16.0 km | 30.0 days before |
| 2014-12-08 05:13 | nh_recon_od117_v01.bsp | nh_recon_pluto_od122_v01.bsp | 8.5 km | 30.0 days before |
| 2015-07-02 00:00 | nh_recon_pluto_od122_v01.bsp | nh_recon_pluto_od122_v01.bsp, from Pluto | 322 km | 30.0 days before |
| 2015-07-27 00:00 | nh_recon_pluto_od122_v01.bsp | nh_recon_pluto_od122_v01.bsp, from Pluto | 324 km | 30.0 days after |
| 2015-09-27 06:13 | nh_recon_pluto_od122_v01.bsp | nh_recon_arrokoth_od147_v01.bsp | 100 km | 30.0 days before |
| 2019-02-07 00:00 | nh_recon_arrokoth_od147_v01.bsp | nh_pred_alleph_od161.bsp (solution 157) | 37.1 km | 15.0 days before |
| 2021-10-01 00:01 | nh_pred_alleph_od161.bsp (solution 157) | nh_pred_alleph_od161.bsp (solution 161) | 80.9 km | 30.0 days before |
| 2024-01-25 00:00 | nh_pred_alleph_od161.bsp (solution 161) | JPL Horizons (solution 165) | 162 km | 30.0 days before |
| 2024-06-05 06:00 | JPL Horizons (solution 165) | JPL Horizons (solution 166) | 36.0 km | 30.0 days before |

The moves at Pluto, up to 324 km, come from Pluto itself: the team's Pluto of 2015 is about that far from JPL's newer one, which the app has.
Storing the path as polynomials moves it by up to 10 km in cruise, 1 km at Earth and Jupiter, and 0.1 km at Pluto and Arrokoth.

## Closest approaches

By the files, before any correction. Radii: Jupiter 71,492 km at the equator, Pluto 1188.3 km, Charon 606 km (NAIF's `pck00011.tpc`).

| Body | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Jupiter | 2007-02-28 05:43:40.3 | 2,304,505 km from the center | 2,304,500 km | +0.00% | JPL Horizons, notes on -98 |
| Jupiter | 2007-02-28 05:43:40.3 | 2,304,505 km from the center | 2,300,000 km | +0.20% | https://pluto.jhuapl.edu/Mission/The-Path-to-Pluto-and-Beyond.php (does not say from where) |
| Jupiter | 2007-02-28 05:43:40.3 | 2,304,505 km from the center | 2,287,744 km | +0.73% | "32 Jupiter radii": Mission overview in NASA's Planetary Data System, https://pdssbn.astro.umd.edu/holdings/pds4-nh_documents-v1.0/mission/documents/nh_mission_overview.pdf |
| Pluto | 2015-07-14 11:48:28.8 | 13,674 km from the center | 13,691 km | -0.13% | Stern et al. (2015), Science 350, aad1815, https://arxiv.org/abs/1510.07704 |
| Pluto | 2015-07-14 11:48:28.8 | 13,674 km from the center | 13,674 km | +0.00% | Mission overview in NASA's Planetary Data System, https://pdssbn.astro.umd.edu/holdings/pds4-nh_documents-v1.0/mission/documents/nh_mission_overview.pdf |
| Pluto | 2015-07-14 11:48:28.8 | 12,485 km from the surface | 12,500 km | -0.12% | https://pluto.jhuapl.edu/Mission/The-Path-to-Pluto-and-Beyond.php |
| Pluto | 2015-07-14 11:48:28.8 | 12,485 km from the surface | 7,800 km | **+60.07%** | https://science.nasa.gov/mission/new-horizons/ |
| Charon | 2015-07-14 12:02:21.9 | 29,429 km from the center | 29,428 km | +0.01% | Mission overview in NASA's Planetary Data System, https://pdssbn.astro.umd.edu/holdings/pds4-nh_documents-v1.0/mission/documents/nh_mission_overview.pdf |
| Charon | 2015-07-14 12:02:21.9 | 28,823 km from the surface | 28,800 km | +0.08% | https://science.nasa.gov/mission/new-horizons/ and https://pluto.jhuapl.edu/Mission/The-Path-to-Pluto-and-Beyond.php |
| Arrokoth | 2019-01-01 05:33:22.4 | 3,537 km from the center | 3,537.7 km | -0.02% | JPL Horizons, notes on 2486958 |
| Arrokoth | 2019-01-01 05:33:22.4 | 3,537 km from the center | 3,500 km | **+1.05%** | https://science.nasa.gov/mission/new-horizons/ (does not say from where) |
| Arrokoth | 2019-01-01 05:33:22.4 | 3,537 km from the center | 3,500 km | **+1.05%** | Horizons, notes on -98; "~3500 km", https://arxiv.org/abs/1901.02578 |

## Arrokoth

From 1994-01-01 to 2034-01-01 its path is the New Horizons team's ("NavSBE_2014MU69_od159", in Horizons as 2486958): the one the craft's path
goes with. Outside those years it is JPL's orbit from telescopes (486958), moved to meet the team's: by 51,053 km in 1994 and 68,910 km in 2034. The
moves fade over all the years to 1949-01-01 and 2051-01-01. Over the first and last year the app glides between this path and its own orbit of Arrokoth.

## Planets and moons

From JPL Horizons, every 15 minutes, from the planet's center: Io, Europa, Ganymede, Callisto from 2007-02-20 to 2007-03-08; Charon, Nix, Hydra, Kerberos, Styx from 2015-07-01 to 2015-07-28. Over the first and last day of each span the app glides between them and its own orbit of the moon.

Horizons named these sources:

- 486958 Arrokoth (2014 MU69) {source: JPL#3}
- Arrokoth (2486958) {source: NH_merged}
- Callisto (504) {source: jup365_merged}
- Charon (901) {source: plu060_merged}
- Europa (502) {source: jup365_merged}
- Ganymede (503) {source: jup365_merged}
- Hydra (903) {source: plu060_merged}
- Io (501) {source: jup365_merged}
- Jupiter (599) {source: jup365_merged}
- Jupiter Barycenter (5) {source: DE441}
- Kerberos (904) {source: plu060_merged}
- New Horizons (spacecraft) (-98) {source: NH_merged}
- Nix (902) {source: plu060_merged}
- Styx (905) {source: plu060_merged}

## Event sources

Pages read on 2026-12-18. Times are UTC. This part is kept by hand.

| Event | In the app | Page |
|---|---|---|
| Launch | 2006-01-19 19:00 | 19:00:00, and "the highest launch velocity attained by a human-made object relative to Earth": https://science.nasa.gov/mission/new-horizons/ |
| Jupiter | 2007-02-28 05:44 | 05:43:40, the trip to Pluto three years shorter: the same NASA page. The path is closest at 05:43:40.3. 2.3 million km: https://pluto.jhuapl.edu/Mission/The-Path-to-Pluto-and-Beyond.php |
| Pluto | 2015-07-14 11:48 | **The published times differ.** 11:48:28.771 (+/- 0.6 s): the team's mission overview in NASA's Planetary Data System, https://pdssbn.astro.umd.edu/holdings/pds4-nh_documents-v1.0/mission/documents/nh_mission_overview.pdf , and the notes in `nh_plu047_od122.bsp`; the path is closest at 11:48:28.8. 11:49: NASA's page. 11:49:57: JPL Horizons' notes on -98. The first spacecraft at Pluto: NASA's page. |
| Pluto's heart | in the message | Sputnik Planum, "the western half of Pluto's 'heart'", "vast nitrogen ice plains": https://www.nasa.gov/image-article/intricate-surface-patterns-revealed-plutos-sputnik-planum . Stern et al. (2015) call the whole bright region heart-shaped. |
| Charon | 2015-07-14 12:02 | 12:02:22.072: the same mission overview. The path is closest at 12:02:21.9. "At half the size of Pluto": https://science.nasa.gov/dwarf-planets/pluto/moons/charon/ . "a reddish stain" at the pole: https://www.nasa.gov/missions/pluto-paints-its-largest-moon-red/ |
| Arrokoth | 2019-01-01 05:33 | 05:33:22: JPL Horizons' notes on 2486958. 05:33:19, "~3500 km": Stern et al. (2019), https://arxiv.org/abs/1901.02578 , from the first days after the flyby. "the most distant object explored by a spacecraft", "a double-lobed object": https://science.nasa.gov/solar-system/kuiper-belt/arrokoth-2014-mu69/ |
| Forecast begins | 2026-07-20 19:11 | 19:11:55 TDB, which is 19:10:46 UTC: JPL Horizons' notes on -98. The spacecraft woke from 321 days of hibernation on June 23, 2026, 9.5 billion km from Earth: https://science.nasa.gov/missions/new-horizons/nasas-new-horizons-spacecraft-wakes-from-hibernation-in-good-health/ |

- The app's path starts 50 minutes after the launch, so the clock goes to the first whole minute inside it.
- NASA's mission page has the pass of Pluto "about 4,800 miles (7,800 kilometers) above the surface". That does not fit the team's own figures, nor the same page's
  "7,800 miles (12,500 kilometers)" beside a picture: 7,800 is the number of miles, not of kilometers.
- The message about Arrokoth has 3,540 km and not NASA's round 3,500 km, which is 1% less than the path's distance.
- Arrokoth is drawn as a ball of the same volume as the real one, 9.95 km in radius: Porter et al. (2026), table 2, a preprint, https://arxiv.org/abs/2605.30069 . Spencer et al. (2020),
  https://arxiv.org/abs/2004.00727 , had 18.3 km across, give or take 1.2, which is 9.15 km in radius.
- Not in the app: asteroid 132524 APL (2002 JF56), passed at 102,000 km on 2006-06-13 (Horizons' notes).
