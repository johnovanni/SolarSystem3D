> **Research notes for the Moon plan (Chang'e 3 to 6), 2026-12-21.** Written by a research helper working for Claude; kept whole. Every figure carries a tag saying how it was read (opened page, page image, OCR, search summary, Wikipedia). Re-check each digit against its page before it goes into the app. Download folders named here were temporary and are gone; the tools download again into `tools/missions/.cache`.

> **Corrected on 2026-12-22.** These first notes found only times and rough orbit sizes. Reading the engineers' papers turned up much more: Chang'e 5's tilts, the lift-off's heading, every orbit of its ascent stage and the way through the air. See `change-sources.md` and the `CHANGE3-` to `CHANGE6-CREDITS.md`.

# Chang'e 3/4/5/6 published trajectory data

Evidence labels: **[OPENED]** = I fetched that page and the fetch tool returned the figure. **[SNIPPET]** = figure only seen in a web-search summary, page not opened by me. **[WIKI]** = Wikipedia text (it cites the primary URL I list; I did NOT open the primary). Anything not labelled is "not found". Fetch tool summarises pages with a small model, so exact digits deserve a re-check before they go in the app.
Times UTC unless stated. Beijing time (BJT) = UTC+8.
Not done: no paper PDFs read (sciengine SSPMA-2021-0081 returned empty; atlantis-press/jdse PDFs only surfaced in search); CNSA/Xinhua pages not opened (timed out / not tried); Tilley's own posts and AMSAT-DL pages not opened; SpaceNews L2 article returned HTTP 429 (only search summary).

## Cross-cutting

- **JPL Horizons** [OPENED, curl `?format=text&COMMAND='MB'`, saved at `...\moon-research\change\mb.txt`]: Chang'e entries are only `-78000 Chang'e_5-T1_booster`, `-139459 Chang'e_3_booster`, `-143846 Chang'e_4_booster`. No Chang'e 3/4/5/6 spacecraft in the major-body/spacecraft list returned (grep for "chang" in that file). Confirmed.
- **Project Pluto** (Bill Gray):
  - https://projectpluto.com/sat_eph.htm [OPENED]: lists only "2013-070B = NORAD 39459 = Chang'e 3 booster"; no Chang'e 4/5/6 orbiter entries; no accuracy statement, no terms of use; says its source code is free (github.com/Bill-Gray/sat_code).
  - https://www.projectpluto.com/mpecs/chang_e.htm: 404 (my guessed URL).
  - A page for the Chang'e 6 orbiter: **not found** (searched projectpluto pseudo-MPEC/Find_Orb; nothing for Change6).
  - Chang'e 5 orbiter pseudo-MPEC: https://www.projectpluto.com/temp/ch5_geo.htm [OPENED] — see Chang'e 5.
  - Find_Orb is Bill Gray's software; the site gives no license/terms on the pages I opened.

## Chang'e 3 (lander + Yutu rover)

| Item | Value | Source |
|---|---|---|
| Launch | 1 Dec 2013 17:30 UTC (Long March 3B, Xichang) | [WIKI] Chang'e_3, cites Guardian (web.archive.org/web/20161025190202/https://www.theguardian.com/world/2013/dec/04/rocket-debris-hits-chinese-village) |
| Trajectory corrections | not found | |
| Lunar orbit insertion | 6 Dec 2013 09:53 UTC, 361 s burn, to ~100 km circular orbit | [WIKI] cites Xinhua (web.archive.org/web/20131207030850/http://news.xinhuanet.com/english/china/2013-12/06/c_132947629.htm) |
| Orbit change to descent orbit | 10 Dec 2013, engine ignition 21:20 BJT (=13:20 UTC), orbit ~21:24 BJT; 100 km circular -> 15 km x 100 km ellipse (Chinese: 近月点15公里、远月点100公里 = perilune 15 km, apolune 100 km) | [SNIPPET] bjnews.com.cn/detail/155147202314587.html (fetch timed out). Planetary Society [OPENED] confirms 15 km x 100 km and ~4 days in the circular orbit before the ellipse: https://www.planetary.org/articles/12130915-change-3-landing-tomorrow |
| Inclination | not found | |
| Descent start | not found as a stated time. Planetary Society says ~750 s from start of deceleration; Chinese snippet says ~12 min from 15 km altitude, 1.7 km/s to 0. Landing minus ~12 min ≈ 12:59 UTC is **my inference, not a published value** | planetary.org (above); SNIPPET bjnews |
| Landing | 14 Dec 2013 21:11 BJT = 13:11 UTC (Mare Imbrium, Sinus Iridum region). Note the Planetary Society page [OPENED] said 13:40 UT *scheduled*; actual 21:11 BJT comes from search snippets and Wikipedia (cites BBC https://www.bbc.co.uk/news/science-environment-25356603) | [WIKI]/[SNIPPET] |
| Landing site, LRO | 44.12°N, 340.49°E (=19.51°W), elevation -2640 m, no accuracy stated | https://lroc.im-ldi.com/images/811 [OPENED]. Search snippet quotes 44.1214°N, 340.4884°E from LROC's post-landing page (not opened by me). |

Published state vectors / ephemeris: none found. Volunteer tracking: none found for the lander (booster only, in TLE sources). Powered-descent papers: found titles only (e.g. atlantis-press.com/article/25759.pdf "A Soft Landing Trajectory Design and Control Strategy"); not read. A search summary mentions altitude 15 km -> 2.4 km and 1.7 km/s -> ~50 m/s during main braking and one model giving 676.5 s; unverified.

## Chang'e 4 (far side, with Queqiao relay not covered)

| Item | Value | Source |
|---|---|---|
| Launch | 7 Dec 2018 18:23 UTC (Long March 3B, Xichang) | [WIKI] cites CNSA (web.archive.org/web/20181210092044/http://www.cnsa.gov.cn/n6758823/n6758838/c6804676/content.html) |
| Trajectory corrections | not found | |
| Lunar orbit insertion | 12 Dec 2018 08:45 UTC | [WIKI] cites Xinhua (web.archive.org/web/20181212181210/http://www.xinhuanet.com/english/2018-12/12/c_137668994.htm); orbit size not given there |
| Orbit change to descent orbit | 30 Dec 2018 00:55 UTC (Wikipedia). Chinese snippet: from ~100 km circular to perilune ~15 km, apolune ~100 km | [WIKI] cites Xinhua web.archive.org/web/20190101051417/http://www.xinhuanet.com/english/2018-12/30/c_137708555.htm; [SNIPPET] chinadaily language.chinadaily.com.cn/a/201901/03/WS5c2dc5cfa310d91214053545.html |
| Inclination | not found | |
| Descent start | 3 Jan 2019 10:15 BJT = 02:15 UTC, from 15 km; ~690 s to landing | [SNIPPET] same chinadaily page (not opened) |
| Landing | 3 Jan 2019 02:26 UTC (10:26 BJT) | [WIKI]; consistent with snippet |
| Landing site, LRO | 45.457°S, 177.589°E, ±20 m (NAC image of 8 Dec 2018 used pre-landing) | https://lroc.im-ldi.com/posts/1087 [OPENED]. A later stereo-derived 45.4561°S, 177.5885°E, -5927 m appears in a search snippet only. |

Ephemeris / vectors / volunteer tracking: none found.

## Chang'e 5 (sample return)

| Item | Value | Source |
|---|---|---|
| Launch | 23 Nov 2020 20:30:12 UTC (Long March 5, Wenchang) | [WIKI] cites NSSDC https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=2020-087A |
| Corrections | 24 Nov 14:06; 25 Nov 14:06 UTC | [WIKI] cites CNSA http://www.cnsa.gov.cn/english/n6465652/n6465653/c6810693/content.html |
| Lunar orbit insertion | 28 Nov 2020; Wikipedia gives **14:58** in text and **12:58** in infobox (conflict, unresolved); periapsis ~200 km | [WIKI] |
| Circularisation | 29 Nov 2020 12:23 UTC (Wikipedia). Chinese snippet: 29 Nov 20:23 BJT (=12:23 UTC) ✔ | [WIKI]; [SNIPPET] nbd.com.cn/articles/2020-12-02/1561494.html |
| Lander separation | 29 Nov 20:10 or 20:40 UTC per Wikipedia (conflict); a Chinese timeline says 30 Nov | [WIKI]/[SNIPPET] — unresolved |
| Landing | 1 Dec 2020 15:11 UTC = 23:11 BJT (Wikipedia infobox also shows 15:13 in another place) | [WIKI]; 23:11 BJT confirmed in [SNIPPET] chinanews.com/gn/2020/12-02/9352103.shtml |
| Landing site, LRO | 43.0576°N, 308.0839°E (=51.9161°W), -2570 m, ±20 m; LROC NAC image 2 Dec 2020 14:53:55 UTC | https://www.lroc.im-ldi.com/images/1172 [OPENED] |
| Ascent | 3 Dec 2020 15:10 UTC | [WIKI] cites Space.com |
| Rendezvous/docking | 5 Dec 2020 21:42 UTC; sample transfer 22:12 | [WIKI] cites CNSA c6810776 |
| Ascender undock / deorbit | undock 6 or 7 Dec (Wikipedia conflict); deorbit command 7 Dec 22:59, impact ~30°S 0°E (dates conflict 6/7/8 Dec) | [WIKI] |
| Trans-Earth injection | 13 Dec 2020 01:51 UTC, four engines, ~230 km altitude | [WIKI] cites CNSA c6810775 |
| Re-entry/landing | 16 Dec 2020 ~17:59–18:00 UTC, skip re-entry, Siziwang Banner, Inner Mongolia | [WIKI] cites CNSA c6810898 |
| Orbiter afterwards | Earth flyby, then L1: captured 15 Mar 2021 05:39 UTC (~936,700 km); lunar flyby ~9 Sep 2021; to lunar distant retrograde orbit ~Jan–Feb 2022 (amateur trackers confirmed Feb 2022) | [WIKI] cites SpaceNews (spacenews.com/a-chinese-spacecraft-is-testing-out-a-new-orbit-around-the-moon/) |

**Published orbit data (the only real volunteer product found):**
- Bill Gray pseudo-MPEC https://www.projectpluto.com/temp/ch5_geo.htm [OPENED]: created 31 Dec 2020 00:55 UT with Find_Orb; geocentric heliocentric-style elements, epoch 2020 Dec 17.0 TT, perigee 2020 Dec 16.72 TT, q = 8000 km constrained, e = 0.9916 ± 0.0018, i = 43.03 ± 0.55°, node 34.95 ± 0.30°, arg. peri 27.02 ± 0.7°, a = 952,719 (units not stated) ± 202,302, period 107.11 d. Ephemeris span **26 Dec 2020 00:00 – 27 Dec 2020 23:50 UTC, 10-min steps**, geocentric RA/Dec/distance. Used 15 of 23 observations dated 19–27 Dec; mean residual 287.6″ (poor). No licence/copyright text on page. Temp page, may be overwritten.
- Earlier solution, 20 Dec 2020 21:46 UT, GMAT-format Keplerian state, epoch 17 Dec 2020 00:00, EarthMJ2000Eq: SMA ≈ 900,894, ECC ≈ 0.99072, INC ≈ 41.778°, RAAN ≈ 34.465°, AOP ≈ 27.485°, TA ≈ 148.049° — Daniel Estévez, https://destevez.net/?p=9423 [OPENED]; he calls it "far from perfect".
- Estévez ATA interferometric positions (26 Dec 15:39:56 UTC: RA 15h18m50.4206s Dec -13°31′54.1711″; 27 Dec 13:53:02 UTC: RA 15h20m22.9492s Dec -13°49′42.1772″), error ~10″ RA, ~50″ Dec: https://destevez.net/?p=9470 [OPENED]. Raw phase data in his GitHub `ata_notebooks`; IQ recordings on Zenodo (links on the 9423 page). Licences not checked.
- Chinese paper "Orbit determination for Chang'e-5 mission in rendezvous and docking" https://www.sciengine.com/SSPMA/doi/10.1360/SSPMA-2021-0081 — page content came back empty; contents unknown.
- Other: CASI article on the distant retrograde orbit (airuniversity.af.edu ... 2022-04-11 What is China Doing at the Lunar Distant Retrograde Orbit.pdf) surfaced in search, not opened. No DRO ephemeris found.

## Chang'e 6 (far-side sample return)

| Item | Value | Source |
|---|---|---|
| Launch | 3 May 2024 09:27:29 UTC (Long March 5, Wenchang) | [WIKI] cites SpaceNews/NextSpaceflight/CNN/Reuters |
| Corrections | not found | |
| Lunar orbit insertion | 8 May 2024 02:12 UTC (10:12 BJT confirmed in [SNIPPET] bjnews.com.cn/detail/1715134372129521.html). Wikipedia: 12-hour orbit, periapsis 220 km, inclination 137° (retrograde) citing chinanews.com/…/2024/05-08/10212880.shtml; I could not confirm the 12 h/137° in my own search (the snippet says only that a retrograde lunar orbit was used) | [WIKI] |
| Orbit changes | Lowered over following weeks; descent-ready orbit perilune ~15 km, apolune ~200 km after two lowering burns (Chinese, 近月点约15千米、远月点约200千米). Change times not found | [SNIPPET] people.com.cn / stdaily.com results |
| Separation | 30 May 2024 (no time) | [WIKI] |
| Descent start | 1 Jun 22:06 UTC per Wikipedia; Chinese snippet says powered descent ~15 min, landing 6:23 BJT 2 Jun, so start ≈ 22:08; the two are not identical — treat as ±2 min | [WIKI]/[SNIPPET] |
| Landing | 1 Jun 2024 22:23:16 UTC (Apollo basin, SPA) | [WIKI] cites SpaceNews/France 24 |
| Landing site, LRO | 41.6385°S, 206.0148°E (=153.9852°W), -5256 m, ±30 m; LROC image 7 Jun 2024 | https://lroc.im-ldi.com/images/1374 [OPENED] |
| Ascent | 3 Jun 2024 23:38 UTC | [WIKI] cites Reuters/Xinhua |
| Docking | 6 Jun 2024 06:48 UTC; transfer 07:24 | [WIKI] |
| Departure from lunar orbit | Wikipedia: infobox ~20 Jun 15:00 vs text "likely" 21 Jun (unreconciled) | [WIKI] |
| Re-entry/landing | 25 Jun 2024 06:07 UTC, Siziwang Banner, Inner Mongolia | [WIKI] cites CNN/SpaceNews |
| Orbiter afterwards | Steered away from Earth after capsule release; detected by amateur radio at Sun-Earth L2 region ~9 Sep 2024 (Scott Tilley); Wikipedia: "captured" 9 Sep | search summary of SpaceNews https://spacenews.com/change-6-orbiter-turns-up-at-sun-earth-lagrange-point-after-moon-sampling-mission/ (fetch 429); Jatan https://jatan.space/moon-monday-issue-193/ (snippet) |

Published vectors/ephemeris for Chang'e 6: **not found**. Volunteer: SpaceNews says Bill Gray (optical astrometry) and Tilley/AMSAT-DL (radio) provided evidence; no data file, span, format, accuracy or licence found.

## What to tell the app

- Landing sites with LRO accuracy: CE-4, CE-5, CE-6 (±20/20/30 m); CE-3 without stated accuracy.
- Landing times in UTC are good for all four to about a minute (CE-5, CE-6 conflicts of 1–2 min in Wikipedia).
- Enough published figures to fit a path: orbit sizes known only roughly (100 km circular, then 15x100 km for CE-3/4; ~200 km class and 15x200 km for CE-5/6). Inclinations mostly not found (only CE-6's 137° via Wikipedia). Fit would be calculated, not tracked.
- Only tracked product: CE-5 orbiter post-flyby (Gray, 19–27 Dec 2020) — a short, noisy fit; and CE-5/CE-6 orbiters later (L1, DRO, L2) have no published ephemeris I found.
- Gaps: trajectory correction times (all), descent start times for CE-3/CE-5, CE-5 orbit/ separation times, CE-6 orbit change times, Chinese primary sources, descent papers.
