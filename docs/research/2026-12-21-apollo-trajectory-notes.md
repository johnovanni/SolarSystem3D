> **Research notes for the Moon plan (Apollo 8 and 10 to 17), 2026-12-21.** Written by a research helper working for Claude; kept whole. Every figure carries a tag saying how it was read (opened page, page image, OCR, search summary, Wikipedia). Re-check each digit against its page before it goes into the app. Download folders named here were temporary and are gone; the tools download again into `tools/missions/.cache`.

# Apollo 8, 10, 11, 12, 13, 14, 15, 16, 17 — published trajectory data (research notes)

Prepared 2026-12-21. Nothing under C:\repos was edited. Downloads are under
a temporary download folder (not kept).

## 0. Read this first

**Provenance legend.** Every figure below carries one of these tags:

- **[TXT]** read from machine text I extracted (HTML or PDF text layer). Apollo 14 is clean HTML. The Apollo 11 1971-edition PDF has a usable text layer (digits come out spaced, e.g. "1 72 . 55 E" = 172.55 E).
- **[IMG]** read by me from a rendered page image (browser PDF viewer, or a downloaded .gif/.jpg). The image was legible, but I transcribed by eye, so a one-digit slip is possible.
- **[OCR?]** the PDF's OCR text layer, partly garbled. I cross-checked it only where stated.
- **[X-CHK]** agrees with a second, independent source (named).

**Source locations.**

- The "known starting point" URLs `https://nasa.gov/wp-content/uploads/static/history/alsj/a14/a14mr06.htm` and `.../a11/a11mr06.htm` now return **HTTP 404**. The old `history.nasa.gov/alsj/...` and `nasa.gov/history/alsj/...` URLs redirect to a landing page.
- The ALSJ/AFJ files now live at **`https://apollojournals.org/alsj/...`** and **`https://apollojournals.org/afj/...`**. Every URL below that starts with apollojournals.org returned 200 and was opened.
- The two postflight-trajectory URLs from the brief (`nasa.gov/.../afj/ap08fj/pdf/as503-postflight_traj.pdf` and `.../ap13fj/pdf/as-508-...pdf`) also 404 on nasa.gov. The same paths on apollojournals.org work.
- NASA SP-4029 "Apollo by the Numbers" (an official NASA History book) is at `https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_<NN>a_Summary.htm`. Those pages worked. NN is 08a, 10, 11, …, 17, written as `Apollo_08a_`, `Apollo_10a_`, and so on.

**Only the HTML mission-report chapter exists for Apollo 14.** The other missions have the report only as PDF. Apollo 15's tables are GIF/JPG images, and its PDF has no text for them.

**What this research did NOT find (important for the app).**

1. **No numeric Cartesian state-vector tables for the CSM/LM are published in any mission report.** The reports give only geodetic/selenographic lat, long, altitude, speed, flight-path angle and heading, at maneuver ignition and cutoff and at a few other events. That is enough to build a position and velocity vector, but you must supply the rotation and shape of the Earth and Moon (see §2).
2. **Apollo 11 only:** the TRW "Trajectory Reconstruction and Postflight Analysis" Vol. 1 explicitly says the full "45-day best estimated trajectory" listing is in Volume II. Volume II is "not generally distributed … available from NASA/MSC upon request". See §3 Apollo 11 and `a11traj/a11traj.txt`.
3. **Boeing/MSFC Saturn V postflight trajectory books** (AS-503, AS-508, and for A11/A12/A17 their siblings) do contain true time histories of position, velocity and acceleration components (launch-site, "launch-vehicle navigation" inertial, geographic polar) up to CSM separation. For AS-508 these are Tables B-V…B-VII (metric) and C-V…C-VII (English), but the pages are scanned images with garbage OCR. These are the best source for a TLI state; they would have to be transcribed by eye or with a better OCR.
4. **The Moon-fixed frame is not defined in the report tables.** Only "prime meridian" and "selenographic latitude" are used. I did not find which lunar orientation model was used for these tables. Lunar gravity models named in the reports: the Boeing "R2" model (A8/A10/A11), and the Langley "L1" (A11 postflight and A12 onward). The Earth model is named as the 1960 Fischer ellipsoid (A11 TRW Appendix B, Table B.7). **Not found:** the lunar rotation/libration model.
5. The report tables are mostly **mission-report "BET" (best estimated trajectory) values at events**, not a fitted continuous orbit. Fitted continuous lunar-orbit ephemerides exist only for **Apollo 15 CSM** (NAIF and ESA) and **Apollo 16 subsatellite** (NAIF) — see §4.

---

## 1. Units and definitions (from the reports' own definition tables)

| Item | What the report says | Source |
|---|---|---|
| Distance units | "All references to mileage distance are in **nautical miles**" (A10, A12, A13, A15; A11 says the same; A17 says "i n nautical miles"). The table headers say "miles" (A11, A13, A14, A15), "n. mi." (A8, A16) or "mile". | A13 report line "references to mileage distance are in nautical miles" (`a13/a13mr.txt`); A12 `a12/a12mr.txt`; A10 `a10/a10mr.txt`; A11 `a11/a11mr.txt`; A15 `a15/a15mr.txt`; A17 `a17/a17mr.txt`. **A14 and A16: statement not located in text.** SP-4029 uses n mi for the same numbers. |
| Velocity | **ft/s** (feet per second). | all table headers |
| Space-fixed velocity | "Magnitude of the inertial velocity vector referenced to the body-centered, inertial reference coordinate system, ft/sec". It is the **inertial** speed, body-centered (Earth-centered before the Moon's sphere of influence, Moon-centered after). The "Ref. body" column tells which. | A14 Table 6-IV `https://apollojournals.org/alsj/a14/a14mr06.htm`; A17 Table 3-IV [IMG] `https://apollojournals.org/alsj/a17/A17_MissionReport.pdf` PDF p.23 |
| Space-fixed flight-path angle | "measured positive upward from the body-centered local horizontal plane to the inertial velocity vector, deg" | same |
| Space-fixed heading angle | "Angle of the projection of the inertial velocity vector onto the body-centered local horizontal plane, measured positive eastward from north, deg". **Earth-fixed velocity is not given anywhere.** | same |
| Heading sign convention (not stated) | Some reports print 0–360° (A12, A14), others signed ±180° (A8, A10, A11, A15, A16, A17 in lunar orbit; e.g. A11 "-62.80" = 297.20°). | tables below |
| Latitude (Earth) | "Geodetic latitude: The spherical coordinate measured along a meridian on the earth from the equator to the point directly beneath the spacecraft" (A14). A13 and A11 say "measured north or south from the earth's equator to the local vertical vector". | A14 Table 6-IV; A13 Table 4-I `a13/a13mr.txt`; A11 Table 7-I |
| Latitude (Moon) | "Selenographic latitude … same as the geodetic latitude except that the reference body is the moon" (A14, A17). A13/A11: "measured north or south from the true lunar equatorial plane to the local vertical vector". | same |
| Longitude | "measured in the equatorial plane, between the plane of the reference body's prime meridian and the plane of the spacecraft meridian, deg" (A14, A17). A13/A11: "measured east or west from the body's prime meridian to the local vertical vector". Printed with an E/W suffix, 0–180°. | same |
| Altitude | Earth: "distance … along a vector from the center of the earth to the spacecraft", i.e. above a reference radius. **A13's table header says "Altitude above launch pad, miles"** (so +~0 vs surface). Moon: "distance measured from the radius of the landing site to the spacecraft along a vector from the center of the moon" (A14), or "along the local vertical to the surface of a sphere having a radius equal to the distance from the center of the moon to the landing site" (A16/A17). A13: "altitude above the lunar surface is referenced to the altitude of the landing site with respect to mean lunar radius". So lunar altitudes are **relative to a sphere through the landing site, not to the mean lunar radius**. | A14 Table 6-IV; A16 Table 3-IV; A17 Table 3-IV [IMG]; A13 Table 4-I |
| Landing-site radius used (A11) | The TRW A11 report Table 7.11 lists landing-site radius 936.59–937.93 n mi depending on solution (e.g. ONBOARD/MSFN H-S 937.04 n mi). That is ≈1734.7–1737.1 km. | `a11traj/a11traj.txt` Table 7.11 [OCR?] |
| Lat/long format | **A16 prints lat and long as deg:min** (e.g. TLI "11:59 S, 162:29 E"). **A17's header says "deg:min", but the values are clearly decimal degrees** (e.g. "53.86 W", "151.84 E", with minutes >59), so treat A17 as decimal [IMG]. All the others are decimal degrees. | A16 PDF p.17; A17 PDF p.22 |
| Earth/Moon models behind the tables | Earth: Fischer ellipsoid (A11 TRW Appendix B Table B.7 "Fischer Ellipsoid of 1960"; A12 report p.5-1 "geodetic earth model is a Fischer ellipsoid … fourth-order expansion"; A11 report p.7-1 "modified seventh-order expansion"). Moon: R2 potential (A8, A10, A11); L1 (A11 postflight and A12 on). A8 Supplement 1 uses **mean B1950 ECI** for its entry state vector (§3 Apollo 8). | `a11traj/a11traj.txt`, `a12/a12mr.txt` p.5-1, `a08s/a08supp.txt` |

---

## 2. Event times, UTC (computed from each report's "range zero" + GET, cross-checked against SP-4029)

"Range zero" = the integral second before lift-off. GET zero is range zero. Lift-off is at GET 00:00:00.6–0.7 (the A14 report lists range zero 21:03:02 and lift-off 21:03:02.6).

| Mission | Range zero (UTC) | Source of range zero | Lunar landing (UTC) | Lunar lift-off (UTC) | Splashdown (UTC) | SP-4029 cross-check |
|---|---|---|---|---|---|---|
| Apollo 8 | 1968-12-21 12:51:00 | A8 report p.3-1 / Table 3-I [TXT] | — | — | 1968-12-27 15:51:42 (GET 147:00:42) | SP-4029 A8: splashdown 15:51:42 GMT, 27 Dec ✓ |
| Apollo 10 | 1969-05-18 16:49:00 | A10 Table 3-I [TXT] | — (LM descended to ~47,000 ft only) | — | 1969-05-26 16:52:23 (GET 192:03:23) | SP-4029 A10 ✓ |
| Apollo 11 | 1969-07-16 13:32:00 | A11 Table 3-I [TXT] | **1969-07-20 20:17:39.9** (GET 102:45:39.9) | **1969-07-21 17:54:00.8** (GET 124:22:00.8) | 1969-07-24 16:50:35 (GET 195:18:35) | SP-4029 A11: landing 20:17:39, liftoff 17:54:00, splash 16:50:35 ✓ |
| Apollo 12 | 1969-11-14 16:22:00 | A12 Table 5-I [TXT] | **1969-11-19 06:54:36.2** (GET 110:32:36.2) | **1969-11-20 14:25:47.8** (GET 142:03:47.8) | 1969-11-24 20:58:25 (GET 244:36:25) | SP-4029 A12: landing 06:54:36, splash 20:58:25 ✓ |
| Apollo 13 | 1970-04-11 19:13:00 (lift-off 19:13:00.65) | A13 Table 3-I [TXT] | — | — | 1970-04-17 18:07:41 (GET 142:54:41) | SP-4029 A13 ✓ |
| Apollo 14 | 1971-01-31 21:03:02 (lift-off 21:03:02.6) | A14 Table 6-I (HTML) | **1971-02-05 09:18:11.3** (GET 108:15:09.3, first pad contact; all pads down 09:18:13 = GET 108:15:11.4) | **1971-02-06 18:48:42.0** (GET 141:45:40.0) | 1971-02-09 21:05:00 (GET 216:01:58.1) | SP-4029 A14: pads down 09:18:13, liftoff 18:48:42, splash 21:05:00 ✓ |
| Apollo 15 | 1971-07-26 13:34:00 (lift-off 13:34:00.6) | A15 Table 3-I [IMG] `a15/a15mr001.jpg` | **1971-07-30 22:16:29** (GET 104:42:29) | **1971-08-02 17:11:23.2** (GET 171:37:23.2) | 1971-08-07 20:45:53 (GET 295:11:53) | SP-4029 A15: landing 22:16:29, liftoff 17:11:23, splash 20:45:53 ✓ |
| Apollo 16 | 1972-04-16 17:54:00 | A16 Table 3-I [TXT] | **1972-04-21 02:23:35** (GET 104:29:35) | **1972-04-24 01:25:47.9** (GET 175:31:47.9) | 1972-04-27 19:45:05 (GET 265:51:05) | SP-4029 A16: landing 02:23:35, liftoff 01:25:47, splash 19:45:05 ✓ |
| Apollo 17 | 1972-12-07 05:33:00 | A17 Table 3-I [TXT]: "Range zero = 342:05:33:00 G.m.t." (day-of-year 342 = 7 Dec) | **1972-12-11 19:54:58** (GET 110:21:58) | **1972-12-14 22:54:37** (GET 185:21:37) | 1972-12-19 19:24:59 (GET 301:51:59) | SP-4029 A17: landing 19:54:58, splash 19:24:59 ✓. SP-4029's liftoff sentence prints "05:54:37 GMT (22:54:37 p.m. EST) [sic …actually occurred at 22:54:37 GMT]"; my arithmetic from range zero gives 22:54:37 UTC on 14 Dec, which agrees with the correction. |

Sources: SP-4029 `https://www.nasa.gov/wp-content/uploads/static/history/SP-4029/Apollo_<NN>a_Summary.htm` (NN = 08a, 10, 11, …, 17). The mission-report URLs are in §3.

Lunar-landing time caveat: the report GETs are for first LM pad contact (A14 shows both). I did not compute the Moon-arrival times to better than the printed precision.

---

## 3. Per mission

For each mission the best state source is the **mission report "Trajectory" chapter, Table "Trajectory Parameters"**. Columns: event, reference body, time (GET), latitude, longitude, altitude, space-fixed velocity (ft/s), space-fixed flight-path angle, space-fixed heading angle. All 9 missions have the same columns. (Apollo 15's and Apollo 16's tables are labeled the same way.)

Table tags: *S-IVB cutoff* and *TLI* are separate rows in A8, A10, A11, A13 (TLI = cutoff + 10 s by definition: "Translunar injection (S-IVB cutoff + 10 sec)" in A10 Table 3-I). A12 prints both rows with identical numbers. A14, A15, A16 print a single "Translunar injection" row. A17 prints only "Translunar injection cutoff".

**Speed discrepancies between sources.** SP-4029's TLI velocities differ from the mission-report table by a few ft/s for A14 (35,511.6 vs table 35 514.1), A15 (35,579.1 vs 35 582.6), and A17 (35,555.3 at TLI vs table 35 589.6 at cutoff), and by ~38 ft/s for A12 (35,389.9 vs 35 427). The A17 and A12 gaps are what you'd expect from the 10-s cutoff→TLI gravity deceleration. The A14 and A15 gaps are only a few ft/s, which suggests they come from different best-estimate trajectories. **I did not resolve which is "right"; the propagation check against the next state should tell.** A13 agrees exactly across three sources (35 538.4 ft/s).

### 3.1 Apollo 8

- **Best state table:** Mission report MSC-PA-R-69-1, Table 5-II "Trajectory Parameters" (PDF p.50–51), plus Table 5-III pericynthion conditions, Table 5-IV entry conditions, Table 5-V entry trajectory. `https://apollojournals.org/alsj/a410/A08_MissionReport.pdf` (4.3 MB; PDF page 50 viewed as image, page 51 OCR only).
- **Events covered:** S-IC/S-II/S-IVB cutoffs, parking-orbit insertion, TLI (S-IVB ignition, cutoff, TLI), spacecraft/S-IVB separation, MCC-1, MCC-2, LOI, lunar orbit circularization, TEI, MCC-3 (and the pericynthion/entry-interface summaries). No landing events.
- **Rows (altitude n. mi., velocity ft/s, FPA deg, heading deg E of N):**
  - TLI: S-IVB cutoff `2:55:55.5 | 21.12 N | 144.79 W | 179.3 | 35 532 | 7.44 | 67.16` [OCR?]. TLI `2:56:05.5 | 21.48 N | 143.02 W | 187.1 | 35 505 | 7.90 | 67.49`. [IMG for the first five columns and velocity/FPA, heading by OCR]. [X-CHK] SP-4029 A8: "35,505.41 ft/sec".
  - LOI ignition `69:08:20.4 | 7.46 S | 163.98 W | 76.6 | 8 391 | -6.43 | -123.79`; cutoff `69:12:27.3 | 9.89 S | 179.56 E | 62.0 | 5 458 | -0.79 | -117.13` [IMG, heading OCR]. [X-CHK] SP-4029: LOI at 069:08:20.4, 75.6 n mi above Moon, 246.9 s, orbit 168.5×60.0 n mi, 5,458 ft/s (alt differs: 75.6 vs 76.6 — different altitude reference).
  - TEI ignition `89:19:16.6 | 9.27 S | 174.78 E | 60.2 | 5 342 | -0.16 | -118.59`; cutoff `89:22:40.3 | 11.17 S | 160.19 E | 66.1 | 8 842 | 5.10 | -115.00` [OCR?, hemisphere letters inferred: OCR prints "8" for "S"; the LOI rows of the same table, read as an image, confirm that pattern]. [X-CHK] SP-4029: TEI at 089:19:16.6, 60.2 n mi, 8,842 ft/s.
  - Entry interface (400,000 ft): `146:46:12.8`, velocity 36 221.1 ft/s (Table 5-IV [OCR?] and SP-4029 36,221.1 ✓). Table 5-V (entry parameters) not transcribed.
- **Definitions table:** Table 5-I (`a08/a08mr.txt`).
- **Fitted/tracked data beyond the report table:**
  - **Supplement 1 "Trajectory Reconstruction and Postflight Analysis"** (TRW, MSC-PA-R-69-1 Supp 1): `https://www.ibiblio.org/apollo/Documents/19740072902.pdf` (also listed at `https://apollojournals.org/afj/ap08fj/a08-documents.html`). It reconstructs the **entry** from IMU acceleration data starting at 146:45:52.10 GET and prints the initial inertial state vector in **ECI mean B1950**: position (ft) 11 270 585.0, 7 948 921.5, …; velocity (ft/s) …−19 430.25, −23 956.43, −18 830.78 (the OCR scrambles the layout, so **the sign and assignment of components need checking on the scan**). Also has RTCC-vs-BET comparisons per lunar revolution (Table 3-5). Whether the 5-rev lunar BET is tabulated in numbers: not found in the text I read.
  - Boeing **AS-503 Apollo/Saturn V Postflight Trajectory** (launch → CSM separation, with TLI conditions): `https://apollojournals.org/afj/ap08fj/pdf/as503-postflight_traj.pdf` (downloaded to `as503\as503.pdf`; I did not read its tables).
- **Launch / TLI / splashdown:** see §2.
- **Lunar orbits published:** LOI → **168.5 × 60.0 n mi** (SP-4029 A8; the A8 report says "103- by …" for Earth orbit in the snippet I saw; I did not read its lunar-orbit paragraph). Circularization at 073:35:06.6 → **60.7 × 59.7 n mi** (SP-4029 A8). **10 lunar revolutions** ("after ten revolutions and 20 hours 10 minutes 13.0 seconds in lunar orbit", SP-4029 A8). The A8 Table 5-II gives LOC cutoff `73:35:16 | 11.66 S | 159.79 E | 60.7 | 5 345 | -0.02`.
- **Other tracked orbit:** none found beyond the above. NAIF has only the ID mapping (-908 APOLLO8) for this mission (§4).

### 3.2 Apollo 10

- **Best state table:** mission report MSC-00126, Table 6-II "Trajectory Parameters" (PDF p.50). `https://www.ibiblio.org/apollo/Documents/A10_MissionReport.pdf` [IMG, page 50 viewed at 100%]. (The nasa.gov copy named in the search, `.../afj/ap10fj/pdf/a10-mission-report.pdf`, returned 404.) Tables 6-III…6-VI give maneuver summaries, free-return conditions, and transearth conditions; Table 6-VII is entry.
- **Events covered:** launch phase cutoffs, parking-orbit insertion, TLI, CSM/S-IVB separation, separation maneuver, MCC-1, LOI, LOC, undocking/separation, DOI, phasing maneuver, staging, ascent orbit insertion, CSI, CDH, TPI, docking, final separation, ascent-engine burn to depletion, TEI, MCC-2. LM "Snoopy" events are in the same table (Moon rows).
- **Rows [IMG]:**
  - S-IVB cutoff `2:39:10.5 | 14.07 S | 159.13 E | 172.7 | 35 586 | 6.92 | 61.26`; TLI `2:39:20.5 | 13.63 S | 159.92 E | 179.9 | 35 563 | 7.38 | 61.06`. [X-CHK] SP-4029 A10: 35,562.96 ft/s at TLI.
  - LOI ign `75:55:54.0 | 1.76 S | 162.68 W | 95.1 | 8 232.3 | -11.70 | -65.71`; cutoff `76:01:50.1 | 0.19 N | 174.60 E | 61.2 | 5 471.9 | -0.90 | -77.75`. [X-CHK] SP-4029: LOI at 075:55:54.0, 95.1 n mi, 356.1 s, orbit 170.0 × 60.2 n mi ✓.
  - LOC ign `80:25:08.1 | 0.55 N | 153.46 E | 60.4 | 5 484.7 | -0.01 | -84.79`; cutoff `80:25:22.0 | 0.57 N | 152.70 E | 59.3 | 5 348.9 | 0.01 | -85.09`.
  - TEI ign `137:36:28.9 | 0.34 N | 155.72 E | 56.0 | 5 362.7 | -0.44 | -73.60`; cutoff `137:39:13.7 | 0.42 N | 144.62 E | 56.5 | 8 987.2 | 2.53 | -76.68`.
  - Entry interface (400,000 ft) `191:48:54.5`; velocity 36 314 ft/s ([X-CHK] SP-4029 A10 "191:48:54.5 … 36,314 ft/sec"). The Table 6-V line for MCC-2 (OCR) reads FPA -6.54°, velocity 36 314.0 ft/s, lat 23.605 N, long 174.39 E, arrival 191:48:54.4 [OCR?]. Table 6-VII (full entry-interface parameters) not transcribed.
- **Definitions:** Table 6-I. Altitude column header "miles" (nautical per the report's own note).
- **Lunar orbits published:** LOI → **170.0 × 60.2 n mi** (SP-4029 A10; report Table 6-IV OCR "170.0 / 60.2"); circularization at 080:25:08.1 to about 60 n mi (the resulting orbit size is not stated in the text I read; Table 6-IV OCR shows 61.0 / 59.2); the CSM orbit at 098:47:17 was **62.9 × 57.7 n mi** (SP-4029). LM: DOI at 099:46:01.6 → **60.9 × 8.5 n mi**; phasing burn → 190.1 × 12.1 n mi; ascent engine/insertion burn → 46.5 × 11.0; CSI → 48.7 × 40.7; CDH raises perigee to 42.1; TPI; docking 106:22:02; final separation burn → 64.0 × 56.3. **31 lunar revolutions**, 61 h 37 min 23.6 s in lunar orbit (SP-4029 A10). Closest approach of LM to the surface: "31.4 n mi" at staging (the report says the descent was to 47,000 ft; this specific number I did not read).
- **Other tracked orbit:** Supplement 10 "Entry Postflight Analysis" `https://www.nasa.gov/wp-content/uploads/static/history/afj/ap10fj/pdf/19730064165_a10mr-supp10-entry-postflight-analysis.pdf` (found by search, not opened). "Lunar landmark locations – Apollo 8, 10, 11, and 12 missions" (NTRS, listed on the AFJ pages; not opened). No A10 trajectory-reconstruction supplement was found.

### 3.3 Apollo 11

- **Best state table:** mission report MSC-00171, Table 7-II "Trajectory Parameters". The **1971 re-edition** PDF has a usable text layer: `https://apollojournals.org/alsj/a11/a11MIssionReport_1971015566.pdf` (PDF page 86; extracted with `pdftotext -raw`, kept in `a11b\a11mr71.pdf`). The "NoMissingPages" 1970 scan (`a11mr_NoMissingPages_19700008096.pdf`, page 117) is a poorer rotated scan.
- **Events covered:** S-IVB 2nd ignition/cutoff, TLI, CSM/S-IVB separation, docking, ejection, separation maneuver, MCC-1, LOI (ign/cut), LOC (ign/cut), undocking, separation (ign/cut), DOI (ign/cut), PDI, **LM "lunar orbit engine cut-off"**, CSI, TPI, TPF, docking, ascent-stage jettison, final separation, TEI (ign/cut), MCC-2, CM/SM separation. Entry interface is in Table 7-VII.
- **Full table, verbatim as extracted [TXT, OCR digits de-spaced by me]:** columns are `time GET | lat | long | altitude (mi) | space-fixed velocity (ft/s) | space-fixed FPA (deg) | space-fixed heading (deg E of N)`. OCR substitutions: the letter "s" in the latitude column means **S** (south); the lowercase "w" means **W**. I resolved these against the row context, but I did not verify every hemisphere letter on the scan.

| Event (ref. body) | GET | Lat | Long | Alt mi | Vel ft/s | FPA ° | Hdg ° |
|---|---|---|---|---|---|---|---|
| S-IVB 2nd ignition (Earth) | 2:44:16.2 | 5.03 S | 172.55 E | 105.8 | 25 562 | 0.02 | 57.78 |
| S-IVB 2nd cutoff (Earth) | 2:50:03.2 | 9.52 N | 165.61 W | 173.3 | 35 567 | 6.91 | 59.93 |
| **Translunar injection (Earth)** | 2:50:13.2 | 9.98 N | 164.84 W | 180.6 | **35 546** | 7.37 | 60.07 |
| CM/S-IVB separation | 3:17:04.6 | 31.16 N | 88.76 W | 4 110.9 | 24 456.8 | 46.24 | 95.10 |
| Docking | 3:24:03.1 | 30.18 N | 81.71 W | 5 317.6 | 22 662.5 | 44.94 | 99.57 |
| S/C–S-IVB separation (ejection) | 4:16:59.1 | 23.18 N | 67.70 W | 3 506.5 | 16 060.8 | 62.01 | 110.90 |
| Separation maneuver ign | 4:40:01.8 | 21.16 N | 68.46 W | 16 620.8 | 14 680.0 | 64.30 | 113.73 |
| Separation maneuver cut | 4:40:04.7 | 21.16 N | 68.46 W | 16 627.3 | 14 663.0 | 64.25 | 113.74 |
| MCC-1 ign (Earth) | 26:44:58.7 | 5.99 N | 11.16 W | 109 475.3 | 5 025.0 | 77.05 | 120.88 |
| MCC-1 cut (Earth) | 26:45:01.8 | 6.00 N | 11.17 W | 109 477.2 | 5 010.0 | 76.88 | 120.87 |
| **LOI ign (Moon)** | 75:49:50.4 | 1.57 S | 169.58 W | 86.7 | 8 250.0 | -9.99 | -62.80 |
| **LOI cut (Moon)** | 75:55:48.0 | 0.16 N | 167.13 E | 60.1 | 5 479.0 | -0.20 | -66.89 |
| LOC ign | 80:11:36.8 | 0.02 S | 170.09 E | 61.8 | 5 477.3 | -0.49 | -66.55 |
| LOC cut | 80:11:53.5 | 0.02 S | 169.16 E | 61.6 | 5 338.3 | 0.32 | -66.77 |
| Undocking | 100:12:00.0 | 1.11 N | 116.21 E | 62.9 | 5 333.8 | 0.16 | -89.13 |
| Separation ign | 100:39:52.9 | 0.99 N | 31.86 E | 62.7 | 5 332.7 | -0.13 | -106.89 |
| Separation cut | 100:40:01.9 | 1.05 N | 31.41 E | 62.5 | 5 332.2 | -0.16 | -106.90 |
| DOI ign | 101:36:14.0 | 1.12 S | 140.20 W | 56.4 | 5 364.9 | 0.10 | -75.70 |
| DOI cut | 101:36:44 | 1.16 S | 141.88 W | 57.8 | 5 284.9 | -0.06 | -75.19 |
| **PDI** | 102:33:05 | 1.02 N | 39.39 E | 6.4 | 5 564.9 | 0.03 | -104.23 |
| LM engine cut-off (ascent insertion) | 124:29:15.7 | 0.73 N | 12.99 E | 10.0 | 5 537.9 | 0.28 | -108.15 |
| CSI ign | 125:19:35.0 | 0.98 S | 147.12 W | 47.4 | 5 328.1 | 0.11 | -77.98 |
| CSI cut | 125:20:22.0 | 0.91 S | 149.57 W | 48.4 | 5 376.6 | 0.09 | -76.98 |
| TPI ign | 127:03:51.8 | 1.17 S | 110.28 W | 44.1 | 5 391.5 | -0.16 | -93.16 |
| TPI cut | 127:04:14.5 | 1.17 S | 111.46 W | 44.0 | 5 413.2 | -0.03 | -92.65 |
| TPF | 127:46:09.8 | 0.80 N | 118.61 E | 7.6 | 5 339.7 | 0.42 | -70.45 |
| Docking | 128:03:00.0 | 1.18 N | 67.31 E | 60.6 | 5 341.5 | 0.16 | -87.63 |
| Ascent stage jettison | 130:09:31.2 | 1.10 N | 41.85 E | 61.6 | 5 335.9 | 0.15 | -97.81 |
| Final separation ign | 130:30:01.0 | 0.08 N | 20.19 W | 62.7 | 5 330.1 | -0.05 | -52.86 |
| Final separation cut | 130:30:08.1 | 0.19 N | 20.58 W | 62.7 | 5 326.9 | -0.02 | -52.73 |
| **TEI ign (Moon)** | 135:23:42.3 | 0.16 S | 164.02 E | 52.4 | 5 376.0 | -0.03 | -62.77 |
| **TEI cut (Moon)** | 135:26:13.7 | 0.50 N | 154.02 E | 58.1 | 8 589.0 | 5.13 | -62.60 |
| MCC-2 ign (Earth) | 150:29:57.4 | 13.16 S | 37.79 W | 169 087.2 | 4 075.0 | -80.34 | 129.30 |
| MCC-2 cut (Earth) | 150:30:07.4 | 13.16 S | 37.83 W | 169 080.6 | 4 074.0 | -80.41 | 129.30 |
| CM/SM separation (Earth) | 194:49:12.7 | 35.09 S | 122.54 E | 1 778.3 | 29 615.5 | -35.26 | 69.27 |
| **Entry interface (400 000 ft)** (Table 7-VII) | 195:03:05.7 | 3.19 S | 171.96 E | 65.8 | 36 194.4 | -6.48 | 50.18 |

  The TLI, LOI, TEI and entry-interface rows are cross-checked [X-CHK] against SP-4029 A11 (`.../Apollo_11a_Summary.htm`): TLI at 35,545.6 ft/s; LOI at 075:49:50.37, 86.7 n mi, 357.53 s, orbit 169.7 × 60.0; TEI at 135:23:42.28, 52.4 n mi, injection at 135:26:13.69 at 8,589.0 ft/s; EI 195:03:05.7 at 36,194.4 ft/s. (SP-4029's 35,545.6 vs the table's 35 546; LOI orbit 169.7×60.0 vs table cutoff altitude 60.1.) The whole transcription still needs a one-time visual check of the lunar rows (CSI … final separation) against the scan if they are used. The Apollo 11 table's EI row in the maneuver table (Table 7-VI/7-VII) has FPA −6.48 and heading 50.18 in the text; the report text says "flight-path angle −6.51°" was the prediction at MCC-2.
- **Maneuver/other tables in the same chapter:** 7-III translunar maneuver summary, 7-IV, 7-V lunar-orbit maneuver summary, 7-VI transearth maneuver summary, 7-VIII latitude targeting, 7-IX circularization altitude targeting.
- **Landing site:** coordinates in §5. The A11 report's own landing coordinates are "0 degree 41 minutes 15 seconds north latitude and 23 degrees 26 min…" (A11 report p.3-2 [OCR?], pre-LRO). The TRW postflight document Table 7.11 gives 0.620–0.777 N, 23.461–23.538 E depending on the tracking solution (`a11traj/a11traj.txt`).
- **Lunar orbits published:** LOI → **169.7 × 60.0 n mi** (SP-4029). The report says circularization was targeted for a non-circular **65.7 × 53.7 n mi** orbit (A11 p.7-3 [OCR?]); SP-4029 gives the LM DOI orbit 58.5 × 7.8 n mi and the post-docking CSM orbit 62.7 × 54.0 n mi. (The table's LOC cutoff altitude, 61.6 mi, is the altitude at that instant, not the orbit size.) **30 lunar orbits, 59 h 30 min 25.79 s** (SP-4029 A11).
- **Fitted/tracked (not a plan):** **TRW Note 70-FMT-819, "Apollo Mission 11 Trajectory Reconstruction and Postflight Analysis", Vol. 1** (16 March 1970), `https://apollojournals.org/alsj/a11/A11TrajectoryAnalysis.pdf` (12.9 MB, downloaded to `a11traj\`). It contains: CSM best-estimate trajectories for **lunar revolutions 13, 14, 25, 26** (MSFN fits; Table 7.4 lists fit types, data intervals, and position/velocity match-point differences, e.g. rev 13 ΔR 1555 ft, ΔV 2.5 ft/s); LM BET for undock→DOI, DOI→PDI, powered descent, ascent, insertion→CSI, CSI→post-TPI; LM landing site candidates (Table 7.11); Appendix A lists the RTCC vectors used to make the preliminary NAT trajectory, with vector IDs, times and propagation intervals but **no numeric vector components**. **Volume II (the actual BET listing in NASA Apollo Trajectory format) is not in the public document**; it says to request it from NASA/MSC Computations & Analysis Division (Central Metric Data File, Code ED-5). Also listed on the AFJ documents page: "Apollo Mission 11, trajectory reconstruction and postflight analysis, volume 1" (AFJ file name `19700014995_as11-trajectory-reconstruction-vol1.pdf`) and "Apollo/Saturn 5 Postflight Trajectory: AS-506" (archive.org link, not opened). `https://apollojournals.org/afj/ap11fj/a11-documents.html`.

### 3.4 Apollo 12

- **Best state table:** mission report Table 5-III "Trajectory Parameters" (PDF page 87), **[IMG]** viewed at 100%. `https://apollojournals.org/alsj/a12/A12_MissionReport.pdf`. Table 5-IV maneuver summary, Table 5-IX entry parameters (PDF p.96, not transcribed).
- **Events covered:** S-IVB ignition/cutoff, TLI, CSM/S-IVB separation, docking, ejection, MCC-1, LOI, LOC, undocking, separation, DOI, PDI, **Landing (no state row; only lat/long: `110:32:36.2 | 3.04 S | 23.42 W`)**, CSM plane change, CSI, TPI, docking, ascent-stage separation, ascent stage deorbit, ascent-stage impact (3.94 S, 21.20 W), plane change (CSM), TEI, MCC-2 (non-free-return recovery), MCC-3, CM/SM separation.
- **Rows [IMG]** (time GET | lat | long | alt mi | vel ft/s | FPA | heading):
  - S-IVB 2nd ignition `2:47:22.7` (no state printed in my image); S-IVB cutoff `2:53:03.9 | 15.83 N? | 154.98 W | 192.1 | 35 427 | 8.21 | 63.69`; TLI `2:53:14 | 15.83 N? | 154.98 W | 192.1 | 35 427 | 8.21 | 63.69`. The two rows print the **same numbers**, and SP-4029 gives 35,389.9 ft/s at TLI, so the table's TLI row is probably the cutoff state. The latitude hemisphere letter is smudged in the image ("15.83N"); **treat as unverified**.
  - LOI ign `83:25:23.4 | 5.74 N | 175.61 E | 82.5 | 8 175 | -8.44 | 229.35`; cut `83:31:15.7 | 1.63 S | 154.04 E | 61.7 | 5 470 | -0.63 | 239.30`. [X-CHK] SP-4029: LOI at 083:25:23.36, 83.91 n mi (the table says 82.5), 352.25 s, orbit **170.20 × 61.66 n mi**.
  - LOC ign `87:48:48.1 | 1.67 S | 151.67 E | 61.6 | 5 471 | -0.66 | 239.28`; cut `87:49:05 | 1.89 S | 150.85 E | 61.7 | 5 331 | 0.30 | 239.51`. [X-CHK] SP-4029: LOC at 087:48:48.08 → **66.10 × 54.59 n mi**.
  - PDI `110:20:38.1 | 6.76 S | 7.82 W | 8.0 | 5 566 | -0.02 | 305.14`. Landing `110:32:36.2 | 3.04 S | 23.42 W`.
  - TEI ign `172:27:16.8 | 8.74 N | 170.25 W | 63.3 | 5 323 | -0.21 | 244.28`; cut `172:29:27.1 | 7.77 N | 178.56 W | 64.6 | 8 351 | 2.69 | 2?3.5?` — the **heading digits at TEI cutoff are smudged** in the scan. [X-CHK] SP-4029: TEI "after 45 lunar orbits lasting 88 h 58 min 11.52 s".
  - MCC-2 ign `188:27:15.8 | 15.88 S | 137.80 E | 180 031.1 | 3 036 | -78.44 | 91.35`; MCC-3 ign `241:21:59.7 | 14.78 N | 92.40 E | 25 059.0 | 12 083 | -68.54 | 96.00`; cut `241:22:05.4 | 14.78 N | 92.38 E | 25 048.3 | 12 085 | -68.55 | 96.01`. CM/SM sep `244:07:20.1 | 0.32 S | 117.25 E | 1 949.5 | 29 029 | -36.45 | 105.92`. Entry interface from the sequence table: GET `244:22:19`.
- **Definitions:** Table 5-II "defines the trajectory and maneuver parameters" (OCR in `a12/a12mr.txt` lines ~3703).
- **Lunar orbits:** LOI **170.20 × 61.66**, LOC **66.10 × 54.59 n mi**, LM DOI orbit **61.53 × 8.70 n mi**, after CSI 44.4×40.4, docking orbit 62.3 × 58.3 (SP-4029 A12). **45 lunar orbits**, 88 h 58 min 11.52 s.
- **Fitted/tracked:** **"Apollo 12 Mission Report: Trajectory Reconstruction and Postflight Analysis, Volume 1"** (TRW; NTRS 1974 report, file `a12-mr-traj-recon-19740077273.pdf`), `https://apollojournals.org/afj/ap12fj/pdf/a12-mr-traj-recon-19740077273.pdf` (downloaded to `a12recon\`). It describes the CSM BET in segments: "CSM Segment 1" TLI cutoff → lunar SOI (5 RTCC vectors propagated at 10-min intervals, Table 5.3), "CSM Segment 2" lunar SOI → LOPC-1 (19 vectors, Table 5.4), further segments to LOPC-2/TEI/entry. It names the lunar potential (L1) and gives selenographic orbit inclinations (−14.568°, −14.531°…). I did not find numeric state vectors in its text layer. Also Boeing "AS-507" postflight trajectory (not opened).

### 3.5 Apollo 13

- **Best state table:** mission report (MSC-02680) **Table 4-II "Trajectory Parameters"** (PDF p.18). `https://apollojournals.org/alsj/a13/A13_MissionReport.pdf` **[IMG at 130% zoom, fully legible]**. Table 4-III maneuver summary (PDF p.19–20, OCR only).
- **Full table [IMG]** (altitude in the Earth rows is "above launch pad", n mi; Moon-phase rows are labeled "Transearth phase"):

| Event (ref. body) | GET | Lat | Long | Alt mi | Vel ft/s | FPA ° | Hdg ° |
|---|---|---|---|---|---|---|---|
| S-IVB second ignition (Earth) | 2:35:46.4 | 22.48 S | 142.45 E | 105.39 | 25 573.1 | .032 | 65.708 |
| S-IVB second cutoff | 2:41:37.2 | 9.39 S | 166.45 E | 175.71 | 35 562.6 | 7.182 | 59.443 |
| **Translunar injection** | 2:41:47.2 | 8.92 S | 167.21 E | 182.45 | **35 538.4** | 7.635 | 59.318 |
| CSM/S-IVB separation | 3:06:38.9 | 27.03 N | 129.67 W | 3 778.54 | 25 027.8 | 45.034 | 72.297 |
| Docking | 3:19:08.8 | 30.21 N | 118.10 W | 5 934.90 | 21 881.4 | 51.507 | 79.351 |
| Spacecraft/S-IVB separation | 4:01:00.8 | 31.95 N | 105.30 W | 12 455.83 | 16 619.0 | 61.092 | 91.491 |
| **MCC-1 ign** (SPS; to non-free-return) | 30:40:49.6 | 22.93 N | 101.85 W | 121 381.93 | 4 682.5 | 77.464 | 112.843 |
| MCC-1 cut | 30:40:53.1 | 22.80 N | 101.86 W | 121 385.43 | 4 685.6 | 77.743 | 112.751 |
| **MCC-2 ign** (DPS, back to free return, after the O2 tank incident) | 61:29:43.5 | 20.85 N | 159.70 E | 188 371.38 | 3 065.8 | 79.364 | 115.464 |
| MCC-2 cut | 61:30:17.7 | 20.74 N | 159.56 E | 188 393.19 | 3 093.2 | 79.934 | 116.54 |
| **Transearth injection ign ("PC+2", DPS), ref. body Moon** | 79:27:39.0 | 3.73 N | 65.46 E | 5 465.26 | 4 547.7 | 72.645 | -116.308 |
| **TEI cut** | 79:32:02.8 | 3.62 N | 64.77 E | 5 658.68 | 5 020.2 | 64.784 | -117.886 |
| MCC-3 ign (DPS, 10% throttle) | 105:18:28.0 | 19.63 N | 136.84 W | 152 224.32 | 4 457.8 | -79.673 | 114.134 |
| MCC-3 cut | 105:18:42.0 | 19.50 N | 136.90 W | 152 215.52 | 4 456.6 | -79.765 | 114.242 |
| MCC-4 ign (LM RCS) | 137:39:51.5 | 11.35 N | 113.39 E | 37 808.58 | 10 109.1 | -72.369 | 118.663 |
| MCC-4 cut | 137:40:13.0 | 11.34 N | 113.32 E | 37 776.05 | 10 114.6 | -72.373 | 118.660 |
| Service module separation | 138:01:48.0 | 10.88 N | 108.77 E | 35 694.93 | 10 405.9 | -71.941 | 118.824 |
| Undocking | 141:30:00.2 | 1.23 S | 77.55 E | 11 257.48 | 17 465.9 | -60.548 | 120.621 |
| **Entry interface** | 142:40:45.7 | 28.23 S | 173.44 E | 65.83 | 36 210.6 | -6.269 | 77.210 |

  The TLI row [X-CHK] equals the Boeing AS-508 postflight trajectory Table 4-IV exactly: range time 9 707.15 s, altitude 337.9 km (182.5 n mi), velocity 10 832.1 m/s (35 538.4 ft/s), flight-path angle 7.635°, heading 59.318°, latitude −8.919°, longitude 167.207°E, C3 −1 376 274 m²/s² (`as508/as508.txt`, Table 4-IV; file `https://apollojournals.org/afj/ap13fj/pdf/as-508-postflight-traj-19700610-1992075313.pdf`). The EI speed 36 210.6 and time 142:40:45.7 agree with SP-4029 A13 (EI at 142:40:45.7, 36,210.6 ft/s). TEI and MCC-3 times agree with SP-4029 (079:27:38.95; 105:18:42.0 for the burn, per its text). Table 4-III (transearth maneuver summary) reports EI conditions of **-6.52° after MCC-3** (text on p.4-4: "raise the entry flight-path angle to minus 6.52 degrees").
  **Note the table's moon-phase altitudes are large: at PC+2 the spacecraft was 5 465 n mi from the Moon**, i.e. 2 hours after pericynthion, v = 4 547.7 ft/s.
- **Free return / PC+2:** the report text says: S-IVB targeted for a "free-return translunar profile, with the first major spacecraft maneuver intended to lower the pericynthion to the planned orbital altitude of 60 miles"; at TLI the pericynthion altitude was **415.8 mi**; **MCC-1** (30:40:49.6, 3.5 s, SPS) lowered it; **MCC-2** at 61:29:43.5 (DPS, 34.2/37.8 ft/s per the OCR) "returned the spacecraft to a free-return trajectory… would have landed in the Indian Ocean… at approximately 152 hours"; **PC+2** = "transearth injection maneuver ... 2 hours beyond pericynthion", DPS, 263.8 s (SP-4029 "263.82-second"), Δv **860.5 ft/s** (report text and SP-4029), predicted landing then 142:53:00; **MCC-3** 105:18:28 (7.8 ft/s) and **MCC-4** 137:39:51.5 (3.0 ft/s, LM RCS) (`a13/a13mr.txt` p.4-4). Pericynthion arrival time after MCC-2 appears to be about **77:28:39** in Table 4-III(a) [OCR?, digits garbled: "77;28;39"], consistent with PC+2 at 79:27:39. **I did not verify the pericynthion altitude (~137 n mi is a common figure) from a page.**
- **S-IVB lunar impact:** 77:56:40, 2.4°S, 27.9°W (A13 report p.4-4 [OCR?]).
- **Definitions:** Table 4-I (PDF p.17).
- **Lunar orbit:** none (flyby). Closest approach, see above.
- **Fitted/tracked:** Boeing **AS-508 postflight trajectory** `D5-15560-8` (Boeing, 10 June 1970; `https://apollojournals.org/afj/ap13fj/pdf/as-508-postflight-traj-19700610-1992075313.pdf`, downloaded to `as508\`) — gives parking-orbit insertion conditions (Table 4-III, rt 759.83 s, alt 191.6 km, v 7 792.5 m/s, lat 32.525°N, lon −50.490°), TLI conditions (Table 4-IV), CSM separation (Table 4-V, rt 11 198.9 s, alt 6 997.9 km?, v 7 628.9 m/s; ft/s 25 029.2 — the table in OCR is partly scrambled), and **time histories of position/velocity/acceleration in earth-fixed, launch-vehicle-navigation (inertial) and geographic-polar coordinates through CSM separation (Tables B-I…B-VII metric, C-I…C-VII English), as scanned images**. A copy of **"Apollo 13 Lunar trajectory notes"** is also listed (`pdf-hr/50-a13-lunar-trajectory-notes.pdf`, 58.7 MB; not opened). Nothing fitted for the Apollo 13 CSM/LM after separation was found. Entry: A13 report p.4-3…4-5.
- **Orbits:** none.

### 3.6 Apollo 14

- **Best state table:** mission report Chapter 6 **Table 6-III "Trajectory Parameters"** in HTML, `https://apollojournals.org/alsj/a14/a14mr06.htm` (downloaded; text copy `a14/a14mr06.txt`). Table 6-V-A/B/C maneuver summaries, 6-VI rendezvous solutions. Whole report listing: `https://apollojournals.org/alsj/a14/a14mr.html` (PDF "A14MRntrs.pdf" 33 MB also linked).
- **Events covered:** TLI, CSM/S-IVB separation, docking, ejection, MCC-1, MCC-2, LOI, S-IVB impact, DOI, CSM/LM separation, CSM circularization, PDI, Landing, plane change, ascent, vernier adjustment, TPI, TPF, docking, LM jettison, CSM separation, LM deorbit, LM impact, TEI, MCC-3, CM/SM separation, Entry, Landing.
- **Rows [TXT, HTML]** (altitude "mile", velocity ft/s, FPA deg, heading deg; heading is 0–360° here):
  - **TLI** `02:34:31.9 | 19.53 S | 141.72 E | 179.1 | 35 514.1 | 7.48 | 65.59` (Earth). [X-CHK] SP-4029 A14 "35,511.6 ft/sec" (see note above).
  - CSM/S-IVB separation `03:02:29.4 | 19.23 N | 153.41 W | 4 297.0 | 24 089.2 | 46.84 | 65.41`.
  - Docking `04:56:56 | 30.43 N | 137.99 W | 20 603.4 | 13 204.1 | 66.31 | 84.71`; ejection `05:47:14.4 | 30.91 N | 144.74 W | 26 299.6 | 11 723.5 | 68.54 | 87.76`.
  - MCC-1 ign/cut `30:36:07.9 / 30:36:18.1 | 28.87 N | 130.33 W / 130.37 W | 118 515.0 / 118 522.1 | 4 437.9 / 4 367.2 | 76.47 / 76.95 | 101.98 / 102.23`.
  - MCC-2 ign/cut (Moon) `76:58:12.0 / 76:58:12.6 | 0.56 N | 61.40 W | 11 900.3 / 11 899.7 | 3 711.4 / 3 713.1 | -80.1 / -80.1 | 295.57 / 295.65`.
  - **LOI ign** `81:56:40.7 | 2.83 N | 174.81 W | 87.4 | 8 061.4 | -9.97 | 257.31`; **LOI cut** `82:02:51.5 | 0.10 N | 161.58 E | 64.2 | 5 458.5 | 1.3 | 338.18`. (The cutoff heading 338.18° is inconsistent with the 257.31° ignition heading for a 371 s burn; likely a typo in either the original table or the ALSJ HTML transcription. Check against the PDF `https://apollojournals.org/alsj/a14/A14MRntrs.pdf`.) [X-CHK] SP-4029: LOI at 081:56:40.70, 87.4 n mi, 370.84 s, orbit 169.0 × 58.1 n mi.
  - DOI ign/cut `86:10:53.0 / 86:11:13.8 | 6.58 N / 6.29 N | 173.60 W / 174.65 W | 59.2 / 59.0 | 5 484.8 / 5 279.5 | -0.08 / -0.03 | 247.44 / 246.94`.
  - CSM/LM separation `103:47:41.6 | 12.65 S | 87.76 E | 30.5 | 5 435.8 | -1.52 | 241.64`.
  - CSM circularization ign/cut `105:11:46.1 / 105:11:50.1 | 7.05 N / 7.04 N | 178.56 E / 178.35 E | 60.5 / 60.3 | 5 271.3 / 5 342.1 | -0.1 / 0.22 | 248.58 / 248.36`.
  - **PDI** `108:02:26.5 | 7.38 S | 1.57 W | 7.8 | 5 565.6 | 0.08 | 290.84`. **Landing** `108:15:09.3` (the row shown in the HTML text I extracted has no state).
  - CSM plane change ign/cut `117:29:33.1 / 117:29:51.6 | 10.63 S / 10.78 S | 96.31 E / 95.40 E | 62.1 | 5 333.1 / 5 333.3 | -0.04 / 0.01 | 237.61 / 241.79`.
  - Ascent `141:45:40.0` (no state); vernier adjustment `141:56:49.4 | 0.5 N | 37.1 W | 11.1 | 5 548.5 | 0.52 | 282.1`; TPI `142:30:51.1 | 11.1 N | 149.6 W | 44.8 | 5 396.6 | 0.73 | 265.0`; TPF `143:13:29.1 | 11.3 S | 76.7 E | 58.8 | 5 365.5 | -0.002 | 265.5`; docking `143:32:50.5 | 10.18 S | 161.87 W | 58.6 | 5 353.5 | 0.11 | 268.06`; LM jettison `145:44:58.0`; CSM separation `145:49:42.5`; LM ascent stage deorbit ign/cut `147:14:16.9 / 147:15:33.1`; LM impact `147:42:23.4 | 3.42 S | 19.67 W | 0.0 | 5 504.9 | -3.685 | 281.7`.
  - **TEI ign** `148:36:02.3 | 7.41 N | 81.55 W | 60.9 | 5 340.6 | -0.17 | 260.81`; **TEI cut** `148:38:31.5 | 6.64 S | 168.85 E | 66.5 | 8 505.0 | 5.29 | 266.89`. **The TEI ignition longitude 81.55 W looks inconsistent with cutoff 168.85 E for a 149 s burn (it would be 110° of arc); probable typo in the source table or in its HTML — check the PDF.** [X-CHK] SP-4029: TEI at 148:36:02.3, 60.9 n mi (SP gives injection at 8,505 ft/s after 34 lunar orbits lasting 66 h 35 min 39.99 s).
  - MCC-3 `165:34:56.7 | 25.77 N | 46.43 E | 176 713.8 | 3 593.2 | -79.61 | 124.88`; CM/SM separation `215:32:42.2 | 31.42 S | 94.38 E | 1 965.0 | 29 050.8 | -36.62 | 117.11`; **Entry** `215:47:45.3 | 36.36 S | 165.80 E | 66.8 | 36 170.2 | -6.37 | 70.84` [X-CHK] SP-4029 A14 (EI 215:47:45.3, 36,170.2 ft/s ✓); Landing `216:01:58.1`.
- **Definitions:** Table 6-IV (HTML, above).
- **Lunar orbits:** LOI **169.0 × 58.1 n mi** (SP-4029 A14), after CSM/LM separation the LM was in a **60.2 × 7.8 n mi** descent orbit (SP-4029), CSM circularized at 105:11:46 → **63.9 × 56.0 n mi**; LM ascent orbit 51.2 × 8.4, TPF 61.5 × 58.2; **34 lunar orbits**.
- **Fitted/tracked:** none found beyond the mission-report table. The AFJ A14 documents page (`https://apollojournals.org/afj/ap14fj/a14-documents.html`) has no trajectory-reconstruction supplement that I could identify.

### 3.7 Apollo 15

- **Best state table:** mission report Table 3-III "Trajectory Parameters". The text layer of the PDF has **no** table text (the tables are images). The HTML edition includes the table as an image: `https://apollojournals.org/alsj/a15/a15mr-3.htm` → table image `https://apollojournals.org/alsj/a15/a15mr003.gif` (downloaded to `a15\a15mr003.gif`) **[IMG]**. Table 3-I (events) is `a15mr001.jpg`, 3-II `a15mr002.jpg`, 3-IV `a15mr004.jpg`, 3-V maneuver summary `a15mr005.jpg`, Fig. 3-1 `a15mr006.jpg`.
- **Events covered:** TLI, CSM/S-IVB separation, docking, ejection, MCC-1, MCC-2, SIM door jettison, LOI, DOI, DOI trim, CSM/LM separation, circularization, PDI, CSM plane change, ascent, TPI, docking, LM jettison, LM deorbit, LM impact, **shaping maneuver and subsatellite launch**, TEI, MCC-3, CM/SM separation, entry, landing.
- **Rows [IMG]** (time GET | lat | long | alt mi | vel | FPA | hdg; headings are signed):
  - **TLI** `02:56:03.6 | 24.97 N | 142.13 W | 173.0 | 35 582.6 | 7.48 | 73.19`. [X-CHK vs SP-4029 35,579.1 ft/s; see note.]
  - CSM/S-IVB sep `03:22:27.2 | 19.96 N | 62.50 W | 4 028.0 | 24 587.0 | 46.01 | 112.49`; docking `03:33:49.5 | 12.22 N | 54.22 W | 5 985.4 | 21 811.0 | 51.66 | 115.86`; ejection `04:18:01.2 | 5.61 N | 46.87 W | 12 826.9 | 16 402.2 | 61.45 | 119.20`.
  - MCC-1 ign/cut `28:40:21.9 / 28:40:22.7 | 13.36 S | 19.17 W / 19.18 W | 114 783.2 / 114 784.0 | 4 849.8 / 4 845.6 | 77.22 / 77.18 | 116.83 / 116.76`. MCC-2 `73:31:14.8 / 73:31:15.7 | 0.94 S / 0.95 S | 55.4 W | 12 618.4 / 12 617.7 | 3 963.1 / 3 966.8 | -81.08 / -81.10 | -139.68 / -140.00`. SIM door `74:06:47.1 | 1.46 S | 56.65 W | 11 235.3 | 4 026.3 | -80.20 | -139.94`.
  - **LOI ign** `78:31:46.7 | 27.79 S | 172.05 W | 86.7 | 8 188.6 | -8.93 | -54.45`; **LOI cut** `78:38:25.1 | 21.03 S | 160.08 E | 74.1 | 5 407.5 | 2.17 | -50.45`. [X-CHK] SP-4029: LOI at 078:31:46.70, 86.7 n mi, 398.36 s, orbit **170.1 × 57.7 n mi**.
  - DOI `82:39:49.1 / 82:40:13.6 | 25.26 S / 25.37 S | 149.77 W / 151.07 W | 55.3 / 54.9 | 5 491.7 / 5 285.0 | 0.00 / 0.02 | -81.54 / -80.95`; DOI trim `95:56:44.7 / 95:57:15.1 | 25.10 S / 19.58 S | 155.32 W / 143.20 E | 56.4 / 50.1 | 5 276.9 / 5 314.8 | 0.23 / -1.08 | -83.23 / -48.85`; CSM/LM separation `100:39:16.2 | 23.49 N | 33.58 E | 7.4 | 5 553.6 | -0.53 | -86.48`; circularization `101:38:59.0 / 101:39:02.7 | 25.03 S / 24.56 N | 157.78 W / 26.56 E | 57.1 / 55.8 | 5 276.5 / 5 352.3 | 0.32 / -0.36 | -83.60 / -92.95`. (The circularization cutoff lat/long pair "24.56 N, 26.56 E" is inconsistent with ignition "25.03 S, 157.78 W" for a 4-second burn; likely a transcription/print error in the GIF or in my reading. **Check on the original.**)
  - **PDI** `104:30:09.4 | 24.83 N | 22.50 E | 5.8 | 5 560.2 | -0.40 | -94.80`.
  - CSM plane change `165:11:32.7 / 165:11:51.0`, ascent `171:37:23.2 | 28.68 N | 16.04 W | 54.8 | 5 357.1 | 0.32 | -100.33`, TPI `172:29:40.0`, docking `173:36:25.5`, LM jettison `179:30:01.4`, LM deorbit ign/cut `181:04:19.8 / 181:05:42.8`, LM impact `181:29:37.0 | 26.20 N | 0.28 E`, shaping `221:20:48.0 / 221:20:51.4 | 23.21 N / 23.15 N | 87.71 W / 87.90 W | 53.6 / 53.7 | 5 362.9 / 5 379.2 | -0.34 / 1.34 | -131.63 / -131.71`, **subsatellite launch** `222:39:39.1 | 0.08 N | 40.23 W | 62.6 | 5 331.9 | -0.60 | -41.78`.
  - **TEI ign** `223:48:45.8 | 14.34 S | 167.97 W | 67.6 | 5 305.9 | 0.52 | -128.90`; **TEI cut** `223:51:06.8 | 18.30 S | 176.32 W | 71.8 | 8 272.4 | 4.43 | -129.08`. [X-CHK] SP-4029 A15: after 74 lunar orbits lasting 145 h 12 min 41.68 s.
  - MCC-3 ign/cut `291:56:49.9 / 291:57:12.2 | 38.43 N / 38.44 N | 102.64 W / 102.58 W | 25 190.3 / 25 149.3 | 11 994.6 / 12 002.4 | -68.47 / -68.49 | 103.11 / 103.09`; CM/SM separation `294:43:55.2 | 23.85 N | 139.91 E | 1 951.8 | 29 001.7 | -36.44 | 56.65`; **Entry** `294:58:54.7 | 14.23 N | 175.02 W | 65.9 | 36 096.4 | -6.51 | 92.06?` (heading smudged); Landing `295:11:53.0 | 26.13 N | 158.14 W`. [X-CHK] SP-4029 EI 294:58:54.7 at 36,096.4 ft/s ✓.
  - The values in the TEI/shaping/subsatellite rows are my reading of a 750×1036 GIF; **treat the last digit as ±1** until re-verified.
- **Lunar orbits:** LOI **170.1 × 57.7**, DOI **58.5 × 9.6**, after trim **60.3 × 8.8**, CSM circularized **65.2 × 54.8 n mi** (A15 report p.3-?: "placing the command and service module in a 65.2-by-54.8-mile orbit"), plane change → **64.5 × 53.6** (SP-4029), LM ascent insertion **42.5 × 9.0 mi** (A15 report); **74 lunar orbits**. Subsatellite orbit: launched into **76.3 × 55.1 mi** at inclination −28.7° (A15 report p.3-? text; SP-4029 gives 76.3 × 55.1 per the mission report).
- **Fitted/tracked:** NAIF `apollo15-1.bsp` and ESA `apollo_gray_cowell.bsp` (§4). **Apollo 15 subsatellite** (PFS-1): NSSDC pages `https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1971-063D` list "Orbit Characteristics and Spin Periods as Functions of Time" (found by search; **not opened**). I found no SPICE kernel for it.

### 3.8 Apollo 16

- **Best state table:** mission report Table 3-III "Trajectory Parameters" (PDF page 17). `https://apollojournals.org/alsj/a16/A16_MissionReport.pdf` **[IMG at 100%, fully legible]**. **Latitude and longitude are printed as deg:min** (e.g. 162:29 E means 162°29′).
- **Rows [IMG]** (time GET | lat deg:min | long deg:min | alt n. mi. | vel ft/s | FPA | hdg):
  - **TLI** `02:39:28 | 11:59 S | 162:29 E | 171.0 | 35 565.7 | 7.47 | 59.5` [X-CHK SP-4029 A16: "translunar injection occurred … at a velocity of 35,566.1 ft/sec"].
  - CSM/LM ejection from S-IVB `03:59:15 | 32:38 N | 111:13 W | 12 492.7 | 16 533.5 | 61.07 | 88.39`.
  - MCC-1 ign/cut `30:39:01 / 30:39:03 | 25:13 N | 106:29 W / 106:30 W | 119 343.8 / 119 345.3 | 4 514.8 / 4 508.1 | 76.86 / 76.72 | 111.56 / 111.50`.
  - SIM door `69:59:01 | 02:45 S | 54:56 W | 11 135.4 | 3 896.5 | -79.85 | -82.39`.
  - **LOI ign** `74:28:28 | 08:09 N | 166:38 W | 93.9 | 8 105.4 | -9.51 | -89.95`; **LOI cut** `74:34:43 | 07:07 N | 169:19 E | 75.3 | 5 399.2 | 2.22 | -95.5`. [X-CHK] SP-4029 A16: LOI 074:28:27.87, 92.9 n mi (table: 93.9), 374.90 s, orbit **170.3 × 58.1 n mi**.
  - DOI ign/cut `78:33:45 / 78:34:09 | 08:35 N / 08:37 N | 136:01 E / 137:16 W?` (see image) | 58.5 / 58.4 | 5 486.3 / 5 281.9 | -0.40 / 0.10 | -87.16 / -87.31`.
  - CSM/LM separation `96:13:31 | 02:22 N | 121:55 E | 33.8 | 5 417.2 | -1.43 | -98.83`. Circularization ign/cut `103:21:43 / 103:21:48 | 08:53 N / 08:54 N | 151:59 W / 151:57 W | 59.2 / 59.1 | 5 277.8 / 5 348.7 | -0.06 / 0.42 | -87.75 / -87.75`. **PDI** `104:17:25 | 08:40 S | 32:44 E | 10.5 | 5 548.8 | -0.07 | -93.04`.
  - CSM plane change ign/cut `169:05:52 / 169:05:59 | 05:36 N / 05:34 N | 108:50 E / 108:30 E | 58.6 | 5 349.8 / 5 349.9 | 0.26 / 0.28 | -97.57 / -98.93`. Ascent insertion `175:38:56 | 09:46 S | 05:26 E | 9.9 | 5 523.3 | 0.34 | -93.88`; vernier `175:42:18 | 10:20 S | 05:50 W | 11.2 | 5 515.2 | 0.59 | -91.89`; TPI `176:26:05 | 06:53 N | 147:22 W | 40.2 | 5 351.6 | -0.00 | -82.07`; docking `177:41:18 | 10:32 S | 55:39 W | 65.6 | 5 313.7 | -0.04 | -90.33`; LM jettison `195:00:12 | 01:08 N | 70:28 E | 59.2 | 5 347.9 | 0.39 | -100.50`; **subsatellite launch** `196:02:09 | 00:01 S | 115:59 W | 58.4 | 5 349.4 | -0.41 | -79.43`.
  - **TEI ign** `200:21:33 | 09:43 N | 175:16 E | 52.2 | 5 383.6 | -0.15 | -85.80`; **TEI cut** `200:24:15 | 10:58 N | 164:21 E | 59.7 | 8 663.0 | 5.12 | -82.37`.
  - MCC-2 `214:35:03 / 214:35:25 | 03:46 S | 74:32 E / 74:30 E | 183 668.0 / 183 664.8 | 3 806.8 / 3 807.9 | -75.08 / -80.35 | 165.08 / 164.99`; MCC-3 `262:37:21 / 262:37:27 | 29:38 S | 82:11 E / 82:10 E | 25 312.9 / 25 305.2 | 12 256.5 / 12 258.3 | -69.02 / -69.02 | 157.11 / 157.10`; **Entry interface** `265:37:31 | 19:52 S | 162:08 W | 65.8 | 36 196.1 | -6.55 | 21.08`; Landing `265:51:05 | 00:42 S | 156:13 W`. [X-CHK] SP-4029 A16: EI at 265:37:31, 36,196.1 ft/s ✓. (Some DOI/circularization entries in this list are transcribed from a single 100% screenshot; I did not re-zoom them.)
- **Definitions:** Table 3-IV.
- **Lunar orbits:** LOI **170.3 × 58.1**, DOI (CSM) 78:33:45, LM undock 96:13:31, CSM circularization at 103:21:43 → **68.0 × 53.1 n mi** (the planned 097:41:44 burn was cancelled for the SPS problem), plane change → **64.6 × 55.0**, LM ascent orbit etc. **64 lunar orbits**, 125 h 49 min 32.59 s (SP-4029). Subsatellite released at 196:02:09 in the 62nd rev into **66 × 52 n mi, inclination −110°**; it was supposed to go to 170 × 58 n mi but the burn was cancelled (SP-4029 A16).
- **Fitted/tracked:** **NAIF `a16_subsat_ssd_lp150q.bsp`** (Apollo 16 subsatellite, §4). Nothing for the A16 CSM/LM.

### 3.9 Apollo 17

- **Best state table:** mission report Table 3-III "Trajectory Parameters" (PDF page 22). `https://apollojournals.org/alsj/a17/A17_MissionReport.pdf` **[IMG at 100% and 220%]**; headings printed as "deg E of N", signed in lunar orbit. Table 3-IV definitions (page 23, **[IMG]**).
- **Rows [IMG]** (decimal degrees; the "deg:min" header is wrong or means something else, because minutes would exceed 59):
  - **Translunar injection cutoff** `03:18:28 | 5.14 N | 53.86 W | 162.4 | 35 589.6 | 6.947 | 118.040`. (SP-4029's TLI velocity 35,555.3 ft/s is 10 s later.)
  - CSM/LM ejection `04:45:00 | 27.91 S | 37.68 E | 13 393.6 | 16 012.8 | 61.80 | 83.485`. MCC-1 ign/cut `35:30:00 / 35:30:02 | 17.04 S | 22.82 W | 123 217.7 / 123 246.9 | 4 058.1 / 4 066.8 | 76.40 / 76.48 | 66.71 / 66.84`. SIM door jettison `81:32:40 | 0.49 N | 69.50 W | 11 370.6 | 3 774.6 | -79.90 | 258.16`.
  - **LOI ign** `86:14:23 | 11.33 S | 177.38 E | 76.8 | 8 110.2 | -9.90 | 273.70`; **LOI cut** `86:20:56 | 6.81 S | 151.84 E | 51.2 | 5 512.1 | 0.43 | 288.89`. [X-CHK] SP-4029 A17: LOI 086:14:22.60, 76.8 n mi ✓, 393.16 s, orbit **170.0 × 52.6 n mi**.
  - First DOI ign/cut `90:31:37 / 90:31:59 | 11.40 S / 11.06 S | 164.16 E / 163.04 E | 51.1 / 50.9 | 5 512.7 / 5 322.1 | -0.39 / -0.89 | 286.50 / 286.80`. CSM/LM separation `107:47:56 | 5.02 S | 135.91 E | 47.2 | 5 342.8 | -1.26 | 289.42?`. CSM circularization ign/cut `109:17:29 / 109:17:33 | 20.03 S / 20.02 S | 149.17 W / 149.30 W | 58.6 / 58.8 | 5 279.9 / 5 349.9 | 0.45 / 0.47 | 270.13 / 270.17`. Second DOI `109:22:42 / 109:23:04 | 19.22 S / 19.13 S | 165.78 W / 166.77 W | 59.6 / 59.6 | 5 274.5 / 5 267.0 | 0.04 / 0.02 | 275.74 / 276.06`. **PDI** `110:09:53 | 19.13 N | 48.75 E | 8.7 | 5 550.3 | -0.90 | 276.07`.
  - Orbital trim maneuver `178:54:05 | 12.37 N | 124.36 E | 64.9 | 5 315.1 | 0.08 | 285.74`; CSM plane change (cutoff) `179:54:14 | 12.01 N | 57.38 W | 60.5 | 5 341.1 | -0.001 | 250.09`. **Ascent (insertion)** `185:28:56 | 21.91 N | 19.60 E | 8.0 | 5 542.3 | 0.34 | 277.58`; vernier `185:32:12 | 22.90 N | 8.22 E | 9.4 | 5 534.7 | 0.54 | 273.24`; TPI `186:15:58 | 15.12 S | 129.53 W | 44.6 | 5 333.3 | 0.29 | 252.31`; docking `187:37:15 | 21.81 N | 21.40 W | 60.6 | 5 341.7 | 0.03 | 262.14`; LM jettison `191:18:31 | 19.47 N | 31.23 E | 60.6 | 5 343.4 | 0.03 | 282.69`; LM deorbit ign/cut `192:58:14 / 193:00:10 | 0.24 S / 2.02 N | 86.97 E / 81.68 E | 60.5 / 58.9 | 5 343.7 / 5 130.1 | -0.03 / -2.14 | 293.11 / 293.67`.
  - **TEI ign** `234:02:09 | 19.65 S | 170.02 W | 62.1 | 5 337.1 | -0.18 | 257.32`; **TEI cut** `234:04:33 | 21.52 S | 179.69 W | 63.1 | 8 374.3 | 2.46 | 259.47`. [X-CHK] SP-4029 A17: TEI after 75 lunar orbits lasting 147 h 43 min 37.11 s; velocity 8,374.3 ft/s ✓.
  - MCC-2 `298:38:01 / 298:38:10 | 45.67 N / 45.68 N | 78.49 W / 78.46 E?` (I read "78.49 E / 78.46 E"; the sign of the E/W letters is hard to read), `25 016.3 / 24 999.7 | 12 021.1 / 12 025.8 | -68.43 / -68.42 | 34.63 / 34.63`. **Entry** `301:38:38 | 0.71 N | 173.34 W | 65.8 | 36 090.3 | -6.49 | 156.53`; Landing `301:51:59 | 17.88 S | 166.11 W`. [X-CHK] SP-4029 EI 301:38:38 at 36,090.3 ft/s ✓.
- **Lunar orbits:** LOI **170.0 × 52.6 n mi**, DOI **59 × 8**-ish (report: "lowered to one having a 59-mile …" text p.3-8 [OCR?]), CSM circularized **70 × 54 n mi** (SP-4029), second DOI → **59.6 × 6.2 n mi**, plane change → **62.8 × 62.5**, LM ascent orbit 48.5 × 9.1; **75 lunar orbits**.
- **Fitted/tracked:** none found for the A17 CSM/LM. Boeing **AS-512 postflight trajectory** (NTRS) not opened.

---

## 4. NAIF / PDS / other tracked ("fitted") orbits

I opened the NAIF directory listings.

| Item | What it is | Source |
|---|---|---|
| `apollo15-1.bsp` (1.6 MB, dated 2000-05-26 in the listing) | **Apollo 15 CSM**, NAIF ID **-915** (the comment says NIOSPK `BODY_MAP -15 -915`), center 301 (Moon), frame J2000 (type 1 segments, 7 segments). Coverage UTC 1971-07-30 01:00:00.5 → 1971-08-01 14:30:00.5 **with one gap, 1971-07-30 20:00 → 20:30**. Made for Mert Davies (RAND) from Konopliv's updated Apollo 15 lunar-orbit fits (lunar gravity model update). | `https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/spk/apollo15-1.bsp`, `.cmt`; I downloaded both and read segment boundaries with SPICE (`naif\`) |
| `a16_subsat_ssd_lp150q.bsp` (27 MB) | **Apollo 16 subsatellite**, NAIF ID **-916300**, relative to the Moon, J2000. Coverage 1972-04-27 23:45:42 → 1972-05-29 04:10:42 ET. JPL SSD (Konopliv), LP150Q gravity field; segment-boundary discontinuities of 0.01–0.19 km listed in its comments. The subsatellite impacted the Moon ~35 days after release. | `https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/spk/a16_subsat_ssd_lp150q.bsp`, `.cmt` (comments read; the 27 MB kernel itself not downloaded) |
| `apollo_naif_ids.tf` (FK) | Name/ID mapping only: **-908 APOLLO8, -910 APOLLO10, -911 APOLLO11 … -917 APOLLO17**; module IDs = mission×1000 − instrument number (CM 100, SM 200, LM ascent/descent 500/…). | `https://naif.jpl.nasa.gov/pub/naif/APOLLO/kernels/fk/apollo_naif_ids.tf` |
| `aareadme.txt` | "only a very short piece of Apollo 15 trajectory data". | `https://naif.jpl.nasa.gov/pub/naif/APOLLO/aareadme.txt` |
| **ESA SPICE `apollo_gray_cowell.bsp`** (**new finding**; 32.8 MB, Git LFS) | **Apollo 15 CSM, ID -915, center Moon (301), SPK type 13 (Hermite), single segment, frame code 2** (SPICE built-in B1950). Coverage UTC **1971-07-29 22:08:36 → 1971-08-04 20:36:09**, i.e. from just after LOI-1 (LOI at 078:31:46 GET = 1971-07-29 20:05 UTC) to a few hours after TEI. Comment area empty; provenance (who fitted it) **not stated**. Compared with NAIF's file at three epochs inside both coverages: |Δr| 3.1 km (07-30 12:00), 10.8 km (07-31 12:00), 9.7 km (08-01 06:00); |Δv| 0.002–0.011 km/s. So it is a similar but independent-or-reprocessed Apollo 15 lunar-orbit trajectory. A sibling `apollo_xray_cowell.bsp` (2.9 MB LFS pointer) exists; I could not fetch it (404 on the LFS media URL). The repo is for the Apollo 15 X-ray fluorescence experiment; its meta-kernel also lists a `test.bsp` that is not in the repo. | `https://github.com/esaSPICEservice/Apollo15` (README, tree), kernel via `https://media.githubusercontent.com/media/esaSPICEservice/Apollo15/master/kernels/spk/apollo_gray_cowell.bsp` (downloaded to `esa15\`) |

NAIF has **nothing else for Apollo** (the `kernels` folder has only `spk/` and `fk/`). I found no PDS SPICE archive for Apollo 15/16/17 metric/pan camera or laser altimeter in the searches I ran (a search result list did not show one). **Not verified:** the PDS Imaging/Geosciences nodes may carry Apollo metric-camera ephemeris tables; I did not browse them.

**JPL Horizons** was not queried in this task. S-IVB stages are listed in the brief; I did not verify the IDs.

**Other documents with fitted or reconstructed trajectory content** (all found on AFJ "Mission Documents" pages; the first four were downloaded):

- A8 Supp. 1 TRW (above), `https://www.ibiblio.org/apollo/Documents/19740072902.pdf`.
- A11 TRW 70-FMT-819 Vol. 1, `https://apollojournals.org/alsj/a11/A11TrajectoryAnalysis.pdf`.
- A12 TRW Trajectory Reconstruction Vol. 1, `https://apollojournals.org/afj/ap12fj/pdf/a12-mr-traj-recon-19740077273.pdf`.
- A8 / A13 Boeing postflight trajectories AS-503 / AS-508 (also AS-506 for A11, AS-507 for A12 — "planned" trajectory and flight evaluation; AS-512 for A17 via NTRS).
- "Lunar landmark locations – Apollo 8, 10, 11, and 12 missions" (NTRS), "Apollo 8, 10, 11, 12 landmark tracking" (NASA TN D-6082).
- Apollo 8 "C-prime lunar tracking data … description" (AFJ `pdf/c-prime_lunar_tracking.pdf`).

---

## 5. Landing sites (LRO-measured)

Source: Wagner, Nelson, Plescia, Robinson, Speyerer & Mazarico (2017), "Coordinates of anthropogenic features on the Moon", *Icarus* 283, 92–103, doi:10.1016/j.icarus.2016.05.011, as distributed in the LROC product **ANTHROPOGENIC_OBJECTS** (IAU Moon 2000 geographic coordinates, planetocentric, longitude −180…180).
Downloaded: `https://pds.lroc.im-ldi.com/data/LRO-L-LROC-5-RDR-V1.0/LROLRC_2001/EXTRAS/SHAPEFILE/ANTHROPOGENIC_OBJECTS/ANTHROPOGENIC_OBJECTS_180.ZIP` → read the `.DBF` records `A11_LM … A17_LM`. Product page (last updated 2026-08-14): `https://data.lroc.im-ldi.com/lroc/view_rdr/SHAPEFILE_ANTHROPOGENIC_OBJECTS`. The paper itself (ScienceDirect) blocked me, so the numbers below are the product's.

| Mission | LM name | Lat °N | Lon °E | Stated uncertainty (m) | COORD_SRC |
|---|---|---|---|---|---|
| Apollo 11 | Eagle | 0.67416 | 23.47314 | 0.3 | Averaged Mapping Orbit NACs + Laser Ranging |
| Apollo 12 | Intrepid | −3.01280 | −23.42190 | 2.2 | Averaged Mapping Orbit NACs |
| Apollo 14 | Antares | −3.64589 | −17.47194 | 0.4 | Averaged Mapping Orbit NACs + Laser Ranging |
| Apollo 15 | Falcon | 26.13239 | 3.63330 | 1.0 | Averaged Mapping Orbit NACs + Laser Ranging |
| Apollo 16 | Orion | −8.97340 | 15.50110 | 3.0 | Averaged Mapping Orbit NACs |
| Apollo 17 | Challenger | 20.19110 | 30.77230 | 3.5 | Averaged Mapping Orbit NACs |

The earlier (Davies et al. 1987, IAU mean-Earth/polar-axis system) values are on the ALSJ page `https://apollojournals.org/alsj/alsjcoords.html` (e.g. A11 LM 0.67409 N, 23.47298 E; A17 LM 20.18809 N, 30.77475 E) and differ by up to a few hundred metres. The SP-4029 A17 text gives 20.19080 N, 30.77168 E; the A14 text gives 3.64530 S, 17.47136 W; the A16 text gives 8.97301 S, 15.50019 E (all as printed in SP-4029, "reconstructed" values). The mission-report values (A15: 26°06′04″ N, 3°39′10″ E, relative to the Hadley photomap) are older.

Pre-LRO: A13, A8 and A10 have no landing site. For A8 the "landing" row in the mission report is a splashdown only.

---

## 6. Lunar orbit summary (all from SP-4029 unless noted)

| Mission | LOI orbit (n mi) | Circularization orbit | Lunar revolutions (CSM) | Time in lunar orbit |
|---|---|---|---|---|
| A8 | 168.5 × 60.0 | 60.7 × 59.7 | 10 | 20 h 10 m 13.0 s |
| A10 | 170.0 × 60.2 | 60.9 (planned 60-nmi circle) | 31 | 61 h 37 m 23.6 s |
| A11 | 169.7 × 60.0 | targeted 65.7 × 53.7 (report p.7-3) | 30 | 59 h 30 m 25.79 s |
| A12 | 170.20 × 61.66 | 66.10 × 54.59 | 45 | 88 h 58 m 11.52 s |
| A13 | (no lunar orbit; free-return, then PC+2) | — | 0 | — |
| A14 | 169.0 × 58.1 | 63.9 × 56.0 (after CSM/LM sep.) | 34 | 66 h 35 m 39.99 s |
| A15 | 170.1 × 57.7 | 65.2 × 54.8 (A15 report) | 74 | 145 h 12 m 41.68 s |
| A16 | 170.3 × 58.1 | 68.0 × 53.1 | 64 | 125 h 49 m 32.59 s |
| A17 | 170.0 × 52.6 | 70 × 54 | 75 | 147 h 43 m 37.11 s |

Descent-orbit (LM DOI) sizes: A10 60.9 × 8.5; A11 58.5 × 7.8; A12 61.53 × 8.70; A14 60.2 × 7.8; A15 58.5 × 9.6; A16 not extracted; A17 59.6 × 6.2 (second DOI).

---

## 7. Not found / not verified (checklist)

- Cartesian state-vector listings for any CSM/LM trajectory in the mission reports (none exist there).
- A11 TRW Vol. II (BET listing): not public per the document.
- Table values in A8 (TEI cutoff hemisphere letters), A12 (hemisphere letter at TLI/cutoff; TEI cutoff heading), A14 (the LOI-cutoff heading 338.18 and TEI-ignition longitude 81.55 W look wrong), A15 (circularization cutoff position; EI heading), A17 (MCC-2 E/W letters; CSM/LM separation heading): flagged inline.
- A15 and A11 were also checked for "mileage … nautical miles"; A14 and A16 report text for that sentence was not located.
- Pericynthion altitude/time of Apollo 13 from a page: only partially read.
- LRO landing-site values: from the LROC product's shapefile, not from the Icarus paper itself.
- Apollo 15 subsatellite orbit data (NSSDC): not opened. Apollo 16 subsatellite kernel: comments only.
- Horizons S-IVB IDs: not checked in this task.

## 8. Found while building (2026-12-21 and 22)

- **The heights at the Moon** count from the landing site's radius, which no report prints. The reports' own coasts in orbit agree best at Apollo 12 1,736.1 km, Apollo 13 and 14
  1,736.3, Apollo 15 1,740.8, Apollo 16 1,738.2, Apollo 17 1,738.0. For Apollo 15, NAIF's tracked path less the printed heights gives 1,740.8 to 1,742.1 (inconsistency 105).
- **The headings at the Moon** count from Earth's north up to Apollo 15 and from the Moon's own north in Apollo 16 and 17 (inconsistency 106).
- **NAIF's Apollo 15 file** has no circularization burn (inconsistency 104); the report's rows are within 2.0 to 5.1 km of it.
- **Misprints**, each found because a coast went over the limits: inconsistencies 93 to 103 (Apollo 8 to 14) and 107 (Apollo 15 to 17).
- In §3.7 above, some Apollo 15 rows were first read with N/S and E/W wrong (the third midcourse correction, the command module/service module separation); the build reads the
  picture again: 38.43 S 102.64 E and 23.85 S 139.91 E.
- **Apollo 10** (built 2026-12-22, inconsistencies 96, 97, 109 and 110). Its table counts three ways: headings from Earth's north up to the circularization and for the
  transearth injection, from the Moon's from the undocking to the final separation; heights from landing site 2's radius (1,735.4 km, as Apollo 11's) up to the docking, and from
  the Moon's mean radius as then used (938.49 n mi, 1,738.09 km) for the final separation and the injection. The rows' own two-body orbits against the report's Table 6-IV point the
  same way. Its three misprinted launch rows are set right from Boeing's Apollo/Saturn V Postflight Trajectory AS-505 (D5-15560-5, ibiblio), from which the launch rows were
  copied; its pages 52 and 54 are kept with the report's. No errata sheet for any Apollo mission report was found (searched 2026-12-22); "Apollo by the Numbers" is said to
  have copying errors (The Oikofuge, "Finding Apollo Trajectory Data", 2022), and the sources differ because each was made for its own use: the mission reports summarize,
  Boeing's postflight trajectories reconstruct the launch vehicle, SP-4029 compiles. Better sources for the lunar phases would be MSC's postflight trajectory memos, not found.
- Apollo 16 and 17's time updates (+00:11:48, +24:46:00; +2:40:00) do not touch the reports' tables, whose times are from range zero: the splashdowns land at 19:45:05 and 19:24:59 UTC.

