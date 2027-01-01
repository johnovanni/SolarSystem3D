# Shapes and spins of the small worlds: sources and credits

`shapes.bin` is made by `tools/shapes/build_shapes.py`, which describes the format and holds the address and SHA-256 of every file it reads.

Credit: NASA/JPL's NAIF, NASA's Planetary Data System (Small Bodies Node), ESA's Planetary Science Archive, JAXA, and the authors below. The Planetary Data System and NAIF
offer their files to everyone and ask to be cited. None of the files used here carries any other condition in its label or its notes.

## Shapes

Each is reduced to at most 12,000 triangles (25,000 for the comet and Eros). "Off" is the greatest distance between the source and the app's shape, and the average.

| World | Source | Triangles there, here | Off |
|---|---|---|---|
| Comet 67P | R. Gaskell, L. Jorda, C. Capanna, S. Hviid and P. Gutierrez, SPC SHAP5 Cartesian plate model for comet 67P/C-G 24K plates, RO-C-MULTI-5-67P-SHAPE-V2.0, NASA PDS and ESA PSA, 2017. NAIF's `ROS_CG_K024_OSPCLPS_N_V2.BDS` | 24,134, 24,134 | 0.1 m |
| Eros | R. Gaskell, Gaskell Eros shape model bundle V1.1, NASA PDS, 2021, from NEAR's pictures. `ver64q.tab` | 49,152, 25,000 | 18 m, 2 m |
| Ryugu | Hayabusa2 Shape Model team (N. Hirata, University of Aizu), SfM model of 2020-08-15. NAIF's `ryugu_shape_sfm_50k_v20200815.bds` | 49,998, 12,000 | 4.5 m, 0.5 m |
| Bennu | O. Barnouin (JHUAPL), M. Daly and J. Seabrook (York University), OSIRIS-REx laser altimeter, version 21. NAIF's `bennu_g_06370mm_alt_obj_0000n00000_v021.bds` | 49,152, 12,000 | 1.9 m, 0.3 m |
| Vesta | R. Park and the Dawn gravity team, JPL, 2022. NAIF's `dawn_vesta_grv_icq0128_v1.bds` | 196,608, 12,000 | 1.9 km, 0.2 km |
| Lutetia | T. Farnham, Shape model of asteroid 21 Lutetia, RO-A-OSINAC/OSIWAC-5-LUTETIA-SHAPE-V1.0, NASA PDS, 2013. NAIF's `ROS_LU_K012_OSPCLAM_N_V1.BDS` | 11,954, 11,954 | 1.5 m |
| Steins | T. Farnham and L. Jorda, Shape model of asteroid 2867 Steins, RO-A-OSINAC/OSIWAC-5-STEINS-SHAPE-V1.0, NASA PDS, 2013. NAIF's `ROS_ST_K020_OSPCLAM_N_V1.BDS` | 20,480, 12,000 | 1.6 m, 0.2 m |
| Mathilde, Gaspra, Ida, Deimos | P. Thomas, Small body shape models V1.0 (ast-sat.thomas.shape-models), NASA PDS, 2021 | 14,160, 32,040, 32,040, 5,040; 12,000 each but Deimos, 5,040 | 32 m, 7 m, 27 m, 0.2 m |
| Phobos | R. Gaskell, Gaskell Phobos shape model bundle V1.0, NASA PDS, 2020, from pictures by Viking Orbiter 1 and Phobos 2. `phobos_ver64q.tab` | 49,152, 12,000 | 28 m, 4 m |
| Arrokoth | S. Porter and others, New Horizons Arrokoth shape model collection V1.0, NASA PDS, 2024, doi:10.26007/97r3-1e19. `arrokoth_porter_2024_v01.obj` | 40,960, 12,000 | 12 m, 3 m |
| Halley's Comet | P. Stooke, with the craft's pointing by A. Abergel, Stooke small bodies shape models V1.0 (small_bodies.stooke.shape-models), NASA PDS, 2025, doi:10.26033/yt84-5y91. The label asks that both be credited. `1682q1halley.tab` | 5,040, 5,040 | 0.2 m |
| Didymos, Dimorphos | R. Daly, O. Barnouin, C. Ernst, H. Nair, R. Espiritu and D. Waller, DART Shapemodel Archive Bundle V1.0 (urn:nasa:pds:dart_shapemodel::1.0), NASA PDS, 2023: free of any condition (CC0). Papers: Daly et al. 2023, doi:10.1038/s41586-023-05810-5; Daly et al. 2024, doi:10.3847/PSJ/ad0b07. NAIF's `didymos_g_09309mm_spc_0000n00000_v003.bds` and `dimorphos_g_01940mm_spc_0000n00000_v004.bds` | 49,152 each, 12,000 each | 0.3 m, 0.1 m |
| Donaldjohanson | S. Marchi et al. 2026, doi:10.1126/science.aec0503; the model was made at DLR. NAIF's `lcy_donj_k548_iso20m_v10.bds` | 547,996, 12,000 | 5.4 m, 0.6 m |
| Psyche | M. Shepard et al. 2021, doi:10.3847/PSJ/abfdba: from radar and telescopes, before any craft was there. NAIF's `psyche_shepard2021_k003_v1.bds` | 3,300, 3,300 | 3.4 m |

Mathilde's table has the radius 26.5 km in every cell that NEAR did not see, also in single ones among seen ground, where it would stand up as a spike. Those cells are filled in here, so
that the ground runs smoothly between the measured ones and goes back to 26.5 km far from them.

Halley's was worked out from some ten blurred pictures by the Vegas and one view by Giotto. By its label, any point may be 500 to 1,000 m off, the edge in the pictures 1 km or more in places, and the
model is "extremely uncertain". The app says so on the screen.

Mathilde, Arrokoth, Lutetia, Steins, Dimorphos and Donaldjohanson were seen from one side only. The far side of each is a guess by the authors of its shape.

Gaspra's and Mathilde's tables count longitude westward, Ida's, Deimos's and Halley's eastward, as their labels say. Read the wrong way, a shape is a mirror image. The archive also
lists over which place of the asteroid the craft stood for every picture: the orientations used here agree with those lists within 0.2 degrees for Gaspra and Ida.

## Volumes

| World | This shape | Published | Where |
|---|---|---|---|
| Comet 67P | 18.73 km³ | 18.8 ± 0.3 | Jorda et al. 2016, doi:10.1016/j.icarus.2016.05.002. A later model has 18.56 ± 0.02: Preusker et al. 2017, doi:10.1051/0004-6361/201731798 |
| Ryugu | 0.3793 km³ | 0.377 ± 0.005 | Watanabe et al. 2019, as given at https://en.wikipedia.org/wiki/162173_Ryugu |
| Bennu | 0.0613 km³ | 0.0615 ± 0.0001 | Barnouin et al. 2019, doi:10.1038/s41561-019-0330-x |
| Vesta | 7.486 × 10⁷ km³ | 7.49 ± 0.01 × 10⁷ | Park et al., as given at https://en.wikipedia.org/wiki/4_Vesta |
| Lutetia | 4.98 × 10⁵ km³ | 5.0 ± 0.4 × 10⁵ | Pätzold et al. 2011, as given at https://en.wikipedia.org/wiki/21_Lutetia |
| Steins | 76.3 km³ | a ball 5.26 km across, 76.2 | Jorda et al. 2012, as given at https://en.wikipedia.org/wiki/2867_Šteins |
| Eros | 2,506 km³ | a ball 16.84 ± 0.06 km across, 2,501 | Yeomans et al. 2000, as given at https://en.wikipedia.org/wiki/433_Eros |
| Phobos | 5,757 km³ | 5,740 ± 30 | Chen et al. 2024, as given at https://en.wikipedia.org/wiki/Phobos_(moon) |
| Deimos | 1,014 km³ | 1,033 ± 19 | Ernst et al. 2023, as given at https://en.wikipedia.org/wiki/Deimos_(moon). This shape is thirty years older |
| Mathilde | 66,050 km³ (70,280 in the archive's table) | 78,000 +12,000 −11,000 | Veverka et al. 1999, as given at https://en.wikipedia.org/wiki/253_Mathilde. In the app the big craters at the edge of the part that was seen run on a little into the rest |
| Arrokoth | 4,123 km³ | a ball 19.896 km across, 4,124 | Porter et al. 2026, https://arxiv.org/abs/2605.30069 |
| Halley's Comet | 402 km³ | 365 | Merényi et al. 1990, Icarus 86, 9, from the same pictures. JPL's Small-Body Database has 11 km across, which is nearer to the average of its length and widths than to a ball of this volume, 9.2 km |
| Gaspra, Ida | 953, 16,087 km³ | balls 12.2 and 31.4 km across | Thomas et al. 1994 and 1996 (from memory of their abstracts: ± 0.8 and ± 1.2 km) |
| Didymos, Dimorphos | 0.2033, 0.00176 km³ | balls 730 and 151 m across, 0.2037 and 0.00180 | ESA, 2026-11-25, https://www.esa.int/articles/about-us/directorates/operations/space-safety/hera/hera-reveals-stadium-sized-asteroid-crater-left-after-spacecraft-impact |
| Donaldjohanson | 58.3 km³ | an egg of 8.8 × 4.4 × 3.1 km, 62.9 | Marchi et al. 2026, its abstract. The shape has a waist, which an egg has not |
| Psyche | 5.762 × 10⁶ km³ | a ball 222 km across, 5.73 × 10⁶ | Shepard et al. 2021, https://arxiv.org/abs/2110.03635 |

## Spins

Right ascension and declination of the pole, and the angle W of the prime meridian, as the IAU defines them, at J2000 and per day. `SmallWorldCatalog.cs` has the figures.

| World | Source |
|---|---|
| Comet 67P | ESA's flight team: `CATT_DV_145_02_______00216.BC`, then `CATT_DV_223_02_______00302.BC` from 2015-02-28, then `CATT_DV_257_03_______00344.BC` from 2015-12-30. Cut down to 1,800 dates, between which the comet turns evenly; never more than 0.01 degrees off. The flight team's weekly solutions do not quite join, so there are steps of up to 0.5 degrees, each spread over 15 minutes. Before 2014 and after October 5, 2016 the comet goes on at its first and last rate |
| Eros | Fitted to the table that NEAR's navigation team made, `erosatt_1999304_2001151.bpc`, within 0.007 degrees from January 2000 to February 2001 |
| Ryugu, Bennu, Vesta, Ceres | NAIF's `ryugu_v10.tpc`, `bennu_v17.tpc`, `dawn_vesta_grv221108_v1.tpc` (without its wobbles of under 0.001 degrees), `dawn_ceres_v06.tpc` |
| Lutetia, Steins | `ROS_LUTETIA_RSOC_V03.TPC` with the turn of 164.7 degrees in `ROS_LUTETIA_RSOC_V03.TF`, and `ROS_STEINS_V05.TPC` |
| Gaspra, Phobos, Deimos | IAU 2015: NAIF's `pck00011.tpc` |
| Ida | The same, seen from the other pole, which is north in its shape's file |
| Arrokoth | The New Horizons team's `nh_arrokoth_002.tpc`, made with the shape |
| Mathilde | Worked out here. The archive's table (`253mathimg.tab`) says over which place of Mathilde the craft and the Sun stood for each of 25 pictures, and NEAR's path says where they were. Pole: right ascension 91.2, declination 89.7 degrees. One turn takes 17.406 days (Mottola et al. 1995, as given at https://en.wikipedia.org/wiki/253_Mathilde) |
| Halley's Comet | It tumbles: see below |
| Torifune, Apophis | Not used: they are balls. Apophis tumbles |
| Didymos, Dimorphos | The DART team's figures in NAIF's DART files, made with the shapes. Dimorphos turns as JPL's path has it go round since the impact, 11.37 hours, with one face toward Didymos: in truth it tumbles since, and the app says so |
| Donaldjohanson | NAIF's `donaldjohanson_v12.tpc`: the turn about one axis only. Its wobble is not shown, and the app says so |
| Psyche | Shepard et al. 2021, as in NAIF's files for the craft Psyche |

## How Halley's Comet is turned

Its long axis goes round a fixed direction and it rolls about that axis. `build_shapes.py halley` works out the two starting angles.

| What | Figure | Source |
|---|---|---|
| The fixed direction | Right ascension 6.2, declination -60.7 for the equinox of 1950 | Belton, Julian, Anderson and Mueller 1991, Icarus 93, 183 (its abstract) |
| From it to the long axis | 66° | The same |
| Once round it | 3.69 days | The same |
| Once about the long axis | 7.1 days | The same. Of its two senses only one gives the published 2.84 days and 21.4° for the two together |
| The long axis on 1986-03-09 07:20:38 | Right ascension 314, declination -7 | NASA PDS, Rotation of Comet Nuclei, EAR-C-COMPIL-5-COMET-NUC-ROTATION-V1.0, from Samarasinha et al. 2004. It does not say which end: the big one, by the next row |
| Which end is which that day | The big end toward ecliptic longitude 310, latitude 9 | Sagdeev et al. 1989, AJ 97, 546, page 548 |
| The roll | Vega 2 over 270° east in its picture 2:00:30 | The label of the shape. The picture was taken 1.5 seconds before Vega 2 was nearest: Stooke and Abergel 1991, A&A 248, 656, table 1 |

Checks with what is not put in: on March 6 the long axis is 1.3°, and on March 14 1.8°, from where Sagdeev et al. have it (page 548, but for the other end, as Belton found in 1990, Icarus 86, 30; and page 549, the
second of two answers). Their own error is about 5°, and others say 10°. And seen from Giotto the shape has the outline of Keller et al. 1987, A&A 187, 807, figure 7. Measured
there with its scale: about 15 km from end to end, 10.7 km from top to bottom, and the right end 4 km above the lowest place. The app's shape has 14.9, 10.4 and 4.0 km.

One weakness stays: Stooke and Abergel made the shape with the older idea of the spin, in which Vega 1 saw the other end. They write (page 667) that if it was the small end, what they placed from Vega 1's pictures moves by about
180°. So details that only Vega 1 saw may lie on the wrong side. The app draws the file as it is.

The periods are given to a hundredth and a tenth of a day. After a year the long axis could be a quarter of a turn off, so on other dates the app says that it does not know which way the comet faces.

## Ceres

Ceres is nearly round, and has no measured shape in the app: it is a smooth flattened ball, 482.10 km at the equator and 445.94 km to the poles, made when the app starts. The figures are the Dawn team's ("Ceres Coordinate System Description", 2018), as given in NAIF's `dawn_ceres_v06.tpc`.
It has the volume of a ball of 469.7 km.
