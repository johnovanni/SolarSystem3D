# Globes Stage 2: verification results (Task 9)

Date: 2026-12-08. Branch `globes-stage2`. Measured on the owner's PC: the view is 926×720 DIP and snapshots are 1920×992 px at 125% scaling.

**Summary**

| Check | Result |
|---|---|
| Sun pictures north up; 2003 SOHO flip corrected | Passes |
| Disk center and radius | Passes, without `scaleCorrection` |
| Snapshots | Done |
| Offline fallback | Passes after fix round 1 (ruling R15): at most one request per 60 s |
| Benchmark, Earth | Passes on re-measurement (1.10× pooled over 3 pairs); the first runs' 1.25× and 1.32× were launch-to-launch noise (see section 4) |
| Benchmark, Sun | Passes |
| Installer size | Passes (+5.99 MB) |
| Live toggles (Venus names, Dwarf planets) | Pass |

## Decisions for you (read before merging)

Seven choices were made during the build that you may want to change. Each says what it costs and how to undo it.

1. **A picture stays on screen while the next one downloads (ruling R12).**
   - Your words were "While the image is downloading, just show the plan C blank disk." The build reads that as applying to the first download only. While the next hour's picture downloads, the previous picture stays if it is still within 1 day of the clock. Otherwise the Sun would flash plain every hour.
   - Cost: for a second or two the Sun shows the previous hour's picture, not the plain disk.
   - To change: one branch in `SunGlobe` (show the plain disk as soon as a download starts).
2. **No hard stop on the north-up check (ruling R14).**
   - The plan said to stop if the check failed. NOAA's SRS tolerance was widened from 2° to 3°, and a 1° check against Debrecen (DPD) was added. For the 2003 picture the SRS is 2.28° off in longitude. The SRS gives preliminary, whole-degree positions. The independent DPD position agrees to 0.08° (latitude) and 0.28° (longitude), and the test still fails (23-80° off) if a picture is flipped.
   - Cost: the 2003 check rests on one observatory; 2024 has the SRS only.
   - To change: tolerances in `SunNorthUpTests`.
3. **Saturn looks amber (ruling R11).**
   - Its blue filter is violet (F395N), so the data-derived color is more orange than to the eye. The caption says so.
   - Alternative: use a different blue filter or a white balance. That would be our choice, not the source's.
   - Cost: one re-run of `tools/maps` with another filter or gain.
4. **Unmapped (black) areas grew after you accepted 42% and 12.5%.**
   - Removing the rainbow fringes at the coverage edges means masking more. Uranus is now about 51% black (south of about 1°N). Neptune is black north of about 50°N, and Saturn north of about 65°N. Every caption says so.
   - To change: loosen the edge mask (more map, but with color fringes).
5. **The Sun is drawn as a ball when zoomed out, up to ×10 size.** Before, it was only a marker. To change: turn the ball off in `SunGlobe`.
6. **Venus with Feature names off is a plain pale-yellow ball**, as you chose; names on shows the Magellan radar. Please confirm this reads well.
7. **Light-time is not applied to globes (a spec rule).** Example: Neptune's visible face is turned about 87° from Hubble's view on the observation date itself. A globe shows the planet's orientation at the clock's time. Pictures taken at one instant would need light-time to line up exactly.

## 1. The Sun is north up (test `SunNorthUpTests`)

**Reference pictures** are in `tests/SolarSystem3D.Tests/Data/Sun/`: two Helioviewer pictures, 512×512 px at 4.8″ per pixel, each with its `getClosestImage` reply.
- SOHO/MDI, 2003-10-28 11:11:33 UT. This is during the months when SOHO flew rolled by 180°.
- SDO/HMI, 2024-05-10 11:59:51 UT.

**How the test reads them.** It reads each picture the way the app does, then finds the largest sunspot group:
1. Solar north is up, the Sun is centered, and the radius is `RadiusPx`.
2. It flattens the limb darkening.
3. The largest dark patch is the seed. The group is the dark pixels within half the group's length (SRS "LL") of the seed's centroid, repeated until the group settles.
4. It converts the centroid to latitude and Carrington longitude with `SunDisk.ToHeliographic` and `SunDisk.EarthView`.

**References.**
- NOAA SWPC Solar Region Summaries:
  - https://www.ngdc.noaa.gov/stp/space-weather/swpc-products/daily_reports/solar_region_summaries/2003/10/20031028SRS.txt (AR 0486: S16E18, Lo 283, LL 19)
  - https://www.ngdc.noaa.gov/stp/space-weather/swpc-products/daily_reports/solar_region_summaries/2024/05/20240510SRS.txt (AR 3664: S19W34, Lo 348, LL 20)
- Debrecen Photoheliographic Data (DPD): http://fenyi.solarobs.epss.hun-ren.hu/ftp/pub/DPD/data/DPD2003.txt
  - AR 10486 at 2003-10-28 11:02:43 UT (Gyula observatory): S17.68, Lo 285.56.
  - DPD has no 2024 file, so the HMI date is checked against the SRS only.

| Picture | Measured group | NOAA SRS | Difference from SRS | DPD | Difference from DPD |
|---|---|---|---|---|---|
| MDI 2003-10-28 | S17.60, Lo 285.28 | S16, Lo 283 | lat −1.60°, **lon +2.28°** | S17.68, Lo 285.56 | lat +0.08°, lon −0.28° |
| HMI 2024-05-10 | S19.52, Lo 346.81 (W39.8) | S19, Lo 348 | lat −0.52°, lon −1.19° | — | — |

**The SRS discrepancy, plainly.**
- The plan asked for agreement with NOAA's SRS within 2°. For AR 10486 in 2003 the measured longitude is 2.28° from NOAA's, so the plan's check failed.
- The picture is not the cause:
  - The Debrecen catalog measured the same group independently, from the ground, 9 minutes earlier. It agrees with the picture to 0.08° and 0.28°.
  - Five other 2003 regions agree with DPD within 1°.
  - The app's B0 (4.77°) matches DPD's, and its L0 is within 0.1°.
- NOAA's SRS positions are preliminary, given in whole degrees, and rotated to 00 UT. For this group, NOAA's position is 1.7° and 2.6° from Debrecen's.
- **By controller ruling R14, the tolerance was changed:**
  - The SRS check is now 3° for both dates.
  - A Debrecen check at 1° was added for 2003.
  - Both pass.
- The test fails, as it should, if a picture is turned upside down: it is then off by 23–80°.

**The 2024 "W29 or W39?" question.** NOAA's SRS puts AR 3664 at W34 at 00 UT on May 10. At 13.2° a day, that is about W41 by noon. The picture shows W39.8.

**Disk edge.**
- The edge was measured along 8 directions, at half the height of the sharp step at the limb.
  - The plan said "where brightness drops below half the center's". With limb darkening, that point falls 2–3 px inside the real edge.
- HMI: center (255.65, 255.68), radius 199.78 px, against 199.93 px computed.
- MDI: center (255.47, 255.40), radius 202.61 px, against 203.35 px computed.
- Both are within 1 px. Helioviewer's `scaleCorrection` is not applied to its pictures, and must not be applied by us. No code change was needed.

**Test-project note:** the pictures are interlaced PNGs. The test reads them with a small PNG reader inside the test file, checked against Pillow. No package was added, and the test project stays free of WPF.

## 2. Snapshots

All are in `private\snapshots\stage2\` (not in git). They come from the app's own `--snapshot`; there are no screen captures.

- `sun-2024-05-10T12-from-earth.png` (Task 8): the SDO/HMI picture on the Sun, with the AR 3664 group at the lower right.
- `sun-2024-05-10T12-side-by-side.png` (new, made from the two files): the app's Sun next to the source picture. The same spots are in the same places.
  - The app's view has ecliptic north up, so it is turned 6.5° from the picture's solar north. Task 8 measured −6.56° against −6.54° predicted, with a 0.005 R residual.
- `fix1-sun-1990-01-01-from-earth.png` (Task 8 fix): the plain Sun with limb darkening. The "Sun picture" row reads "None: no spacecraft pictures before May 19, 1996".
- `sun-1998-08-01-from-earth.png` (new): during SOHO's 1998 outage. The plain Sun, and the row reads "None for this date".
- `sun-offline-2015-03-20T09-from-earth.png` (new): the offline check. The plain Sun, and the row reads "None: offline".
- `…-venus-1-off.png`, `…-venus-2-on.png`, `…-venus-3-off.png` (new): Venus plain, then radar with 10 names, then plain again.
- `…-pluto-1-shown.png`, `…-pluto-2-hidden.png` (new): Pluto with 15 names, then an empty view with Dwarf planets off.
- `bench-*.png`, `bench2-*.png` (new): the benchmark runs.
- `fix1\` (fix round 1): `sun-offline-2016-05-09T09-from-earth.png` (the offline re-run), the benchmark runs `bench-r1..3-earth-*.png` and `bench-sun-*.png`, and the profiling runs' timings.

## 3. Offline check

**Setup:** `SOLARSYSTEM3D_SUN_API=http://127.0.0.1:9/` (nothing listens there).
1. The snapshot was taken on 2015-03-20 09:00.
2. A temporary test harness then moved the clock one day every 5 s for 65 s.
3. It then held the clock for 65 s.
4. It logged every HTTP request. The harness has been removed.

**Results:**
- The plain Sun showed throughout, and the row said "None: offline". While a request was running, the row was left out, as designed.
- No message box, and no error: the app exited with code 0.
- Requests (each attempt is 2 requests: picture information and picture):

| Time (UTC) | Clock hour asked for | Gap since the previous attempt |
|---|---|---|
| 02:16:54.9 | 2015-03-20 09:00 | — |
| 02:17:57.7 | 2015-04-01 09:00 | 62.8 s |
| 02:17:59.9 | 2015-04-02 09:00 | **2.2 s** |
| 02:19:02.0 | 2015-04-02 09:00 | 62.1 s |

**First run: one gap was 2.2 s, not 60 s.**
- Cause:
  - Connecting to the dead address takes about 2 s on Windows. During that time the clock moved to the next day.
  - The app cancelled a download the clock had left, and a cancelled download never counted as "offline".
  - So the next date was asked for as soon as the clock had been still for 1 s.

**Fixed in fix round 1 (controller ruling R15).**
- A download the clock has left is no longer cancelled. It runs to the end, which the 20 s timeout bounds, and its real outcome goes to the download policy. An "offline" result now starts the minute's pause even when the clock has moved on.
- A stale picture is still not shown.
- Only one download runs at a time, so a stale one only delays the next date.
- New test: `Policy_StaleRequestFinishingOffline_PausesTheNewKey`.

**Re-run.** The same dead address, starting 2016-05-09 09:00 (a date not in the cache). The clock moved +1 day every 3 s for 192 s.

| Time (UTC) | Clock date asked for | Gap |
|---|---|---|
| 02:29:03.0 | 2016-05-09 09:00 | — |
| 02:30:05.7 | 2016-05-29 09:00 | 62.6 s |
| 02:31:10.1 | 2016-06-20 09:00 | 64.5 s |
| 02:32:13.5 | 2016-07-11 09:00 | 63.4 s |

- Every gap was over 60 s.
- The row read "None: offline" at 61 of the 64 samples. At the other 3 a request was running, so the row was left out, as designed.
- No message box; exit code 0.
- Snapshot: `fix1\sun-offline-2016-05-09T09-from-earth.png`, showing the plain Sun and "None: offline".

## 4. Benchmark (`--bench`: 200 steps of 0.01 day, UpdateWorld + UpdateView, maximized)

| Run | Mean | Median | 95th percentile | Maximum | Steps over 16 ms |
|---|---|---|---|---|---|
| Stage 1, Earth, globes (run 2) | 8.243 ms | 6.398 ms | 23.218 ms | 41.686 ms | 23 |
| Stage 1, Earth, no globes (run 2) | 7.835 ms | 5.904 ms | 22.690 ms | 32.077 ms | 25 |
| Stage 2, Earth, globes, run 1 | 6.265 ms | 5.185 ms | 14.491 ms | 25.864 ms | 6 |
| Stage 2, Earth, no globes, run 1 | 5.022 ms | 4.165 ms | 11.533 ms | 25.284 ms | 3 |
| Stage 2, Earth, globes, run 2 | 7.563 ms | 6.382 ms | 18.046 ms | 34.057 ms | 13 |
| Stage 2, Earth, no globes, run 2 | 5.741 ms | 4.584 ms | 15.728 ms | 23.400 ms | 9 |
| Stage 2, Sun, globes | 2.293 ms | 1.619 ms | 5.829 ms | 19.925 ms | 2 |
| Stage 2, Sun, no globes | 3.443 ms | 2.760 ms | 9.188 ms | 18.673 ms | 2 |

Earth was viewed from the Sun on 2026-06-21 12:00 with names, as in Stage 1. The Sun was viewed from Earth on 2024-05-10 12:00 with names.

**First ratios:** Earth 1.25× and 1.32× (over the limit); Sun 0.67×.

**Fix round 1: finding the cause.** A temporary stopwatch breakdown of one benchmark pair, Earth with and without globes, in ms per step:

| Part | Globes | No globes |
|---|---|---|
| Whole step | 5.13 | 7.78 |
| Plain balls and moons repositioned (same work in both) | 2.25 | 3.81 |
| Moons, view part (same work in both) | 0.93 | 1.57 |
| Globes, world update: all 12 globes | 0.126 | — |
| Globes, view update, total | 0.332 | — |
| ... Earth | 0.167 | — |
| ... Moon | 0.150 | — |
| ... each of the 9 Stage 2 globes | about 0.001 | — |
| Feature names | 0.092 | 0.003 |
| Sun disk and picture | 0.013 | 0.003 |

- The globes' own work is about 0.56 ms per step. About 0.32 ms of it is the day/night lines of Earth and the Moon, which are on screen; Stage 1 had the same.
- The 9 globes added in Stage 2 cost about 0.1 ms per step together (about 10 µs each for orientation, and 1 µs each for the view).
- The same plain-ball work, unchanged by globes, took 2.25 ms in one launch and 3.81 ms in the next. So the 1.25× and 1.32× came from the PC running at different speeds from launch to launch, not from the globes.
- There was nothing worth cutting, so **no benchmark code was changed**.

**Re-measured: 3 alternating pairs, plus the Sun:**

| Pair | Globes, mean | No globes, mean | Ratio |
|---|---|---|---|
| Earth 1 | 4.395 ms (max 15.1) | 4.110 ms (max 18.6) | 1.07× |
| Earth 2 | 5.430 ms (max 20.7) | 5.159 ms (max 23.8) | 1.05× |
| Earth 3 | 5.668 ms (max 30.2) | 4.847 ms (max 22.6) | 1.17× |
| Earth, pooled | 5.164 ms | 4.705 ms | **1.10×** |
| Sun | 1.612 ms (max 10.9) | 3.938 ms (max 14.0) | **0.41×** |

- **Verdict:** Earth passes, every pair ≤ 1.2× and 1.10× pooled; the Sun passes.
- **Maximum:** the largest single step with globes is 30.2 ms; in Stage 1 it was 41.7 ms. Both stages exceed 16 ms even without globes, as noted in Stage 1.
- Benchmark snapshots match the earlier ones pixel for pixel in the 3D view, for Earth and for the Sun. This also covers the Sun change above.

## 5. Installer size (`dotnet publish -c Release -r win-x64 --self-contained true`, zipped with Compress-Archive Optimal)

| Build | Files | Folder | Zipped |
|---|---|---|---|
| `globes-stage1` (a34ac1c, temporary worktree, AstroCore 07b7565) | 417 | 154,004,789 B | 71,073,719 B |
| `globes-stage2` (this branch) | 417 | 160,174,933 B | 77,063,651 B |

- **Stage 2 adds +5.99 MB zipped**, within the ≤ 15 MB limit.
  - Stage 1 added +4.50 MB over `main`.
- Nearly all of it is the planet maps inside `SolarSystem3D.App.dll` (4.76 MB → 10.89 MB).
- Sun pictures are downloaded when needed, not shipped.

## 6. Live checks with the real controls

These were run with a temporary harness in a real app window, and it has been removed. Task 7 had checked them by reading the code only.

**Venus, Feature names off → on → off:**

| Step | Venus material | Radar map | Map decodes | Surface map row | Map credit row | Names |
|---|---|---|---|---|---|---|
| Off | plain | not decoded | none | "Venus is covered in cloud…" | absent | none |
| On | radar map | decoded | 1 (4096 px) | "Surface by radar (Magellan)…" | Magellan credit | 10 |
| Off | plain | kept in memory | still 1 | "Venus is covered in cloud…" | absent | none |

- The radar map is decoded only once names are turned on.
- The day/night line shows in all three states.

**Pluto in view, then Dwarf planets unchecked:**

| | Pluto's globe | Day/night line | Feature names | Pluto hides labels |
|---|---|---|---|---|
| Dwarf planets on | shown | 360 points | 15 | yes |
| Dwarf planets off | removed | empty | none | no |

- Pluto's moons (Charon, Nix, Hydra) still hide labels when Dwarf planets is off, because they follow the Moons setting. They were outside the picture here, so whether they are drawn was not seen.

## 7. Not verified

- The benchmark's launch-to-launch spread (about ±25%) was not traced to a cause (CPU clock, background load or garbage collection).
- The offline fix was checked with a refused connection only, not with a connection that hangs until the 20 s timeout.
- The DPD position is one observatory's measurement. It was not checked against a third catalog.
- The 2024 picture has no DPD check, only NOAA's whole-degree positions.
- The remembered 2024 flare position "S17 W29" was not looked up. The SRS settled the question without it.
- The GPU and rendering cost of the globes; the benchmark times CPU work only, as in Stage 1.
- The timings come from one PC and two runs at most per case.
- In the 1998 and offline snapshots, the status bar at the lower left reads "Loading catalogs…". This is snapshot-mode text and was not looked into.
