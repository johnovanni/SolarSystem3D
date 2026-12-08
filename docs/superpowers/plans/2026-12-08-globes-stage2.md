# Globes, Stage 2 (Mercury, Venus, Jupiter, Saturn, Uranus, Neptune, Pluto, the Sun) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The remaining planets and Pluto become textured, correctly turned globes. Venus switches between its ultraviolet clouds and its radar surface. The Sun shows the real white-light picture for the date on the clock, and a plain edge-darkened Sun when there is none.

**Architecture:**
- **Rotation:** AstroCore gains the IAU 2015 elements and radii for the seven new bodies. These are additive, except one flagged point (Task 1).
- **Planets:** Stage 1's machinery (`GlobeCatalog`, `GlobeGeometry`, `GlobeRenderer`, `tools/maps`) takes the new maps as data. Venus adds a second layer, a cloud shell.
- **The Sun:** a new `SolarSystem3D.Core/Sun` namespace holds the pure parts: which source serves a date, disk geometry, flattening, map building, download policy and captions. A `SunPictureService` fetches and caches pictures from Helioviewer. The App draws the result as an emissive globe, with a camera-facing limb-darkening disk.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit.Wpf 3.1.2, CommunityToolkit.Mvvm, xUnit; AstroCore and GlobeCore as git submodules; `HttpClient` for Helioviewer; Python 3 (rasterio, Pillow, numpy, pyshp, netCDF4 or astropy as needed) for map preparation.

**Spec:** `docs/superpowers/specs/2026-12-08-globes-design.md` (approved 2026-12-08, amended the same day to add the Sun). Read §5.1–5.9, §5.12 and **§5.13 (the Sun)**. The Stage 1 plan (`2026-12-08-globes-stage1.md`) shows the interfaces this plan extends.

## Global Constraints

**Work and git**
- Build on a new branch `globes-stage2` of `C:\repos\SolarSystem3D`, made from the tip of `globes-stage1` (`a34ac1c` or later). Stage 1 is not merged yet.
- Make AstroCore changes in `C:\repos\AstroCore` on a new branch `stage2-elements`, made from `body-orientation` (`07b7565`).
- Push nothing, and merge nothing into main, without the owner's OK.

**Shared libraries (owner's rule, 2026-12-08)**
- The owner said: "I need to be alerted to any change to AstroCore or GlobeCore that alters their existing methods in a way that may affect other apps that use them as dependencies."
- Dependents today:
  - AstroCore: GlobeCore, EarthWatch3D, EarthRelief3D, SolarSystem3D.
  - GlobeCore: EarthWatch3D, EarthRelief3D, SolarSystem3D.
- **An altering change** is any change to an existing public or protected member: a changed signature, a rename or removal, different results or behavior (numeric results included), a new abstract member, or a changed default or exception. When a task needs one, the controller stops before committing it and alerts the owner. The alert says what changes, which apps could be affected and how, what was checked, and a recommendation.
- Purely additive changes need no stop. They are listed in the stage report.
- GlobeCore is used as it is. Its only AstroCore-dependent point is the alert in Task 1.

**Bodies, maps and orientation**
- Ids: Sun `10`, Mercury `199`, Venus `299`, Jupiter `599`, Saturn `699`, Uranus `799`, Neptune `899`, Pluto `999`.
- Map format, as Stage 1:
  - JPEG, equirectangular, 4096×2048;
  - east-positive longitude, left edge −180°, top edge +90°, planetocentric latitude;
  - quality about 85;
  - files at `src/SolarSystem3D.App/Assets/Maps/<name>.jpg`.
  - The Sun is the exception: its map is built at run time (§5.13), 2048×1024.
- **Never use an artistic map.** If a real map can't be sourced or licensed, the body stays a plain ball and the owner is told at the end of the stage. Venus's clouds are the exception: stop and ask the owner (spec §5.7).
- Orientation uses the IAU WGCCRE 2015 models only (Archinal et al. 2018), through AstroCore. Uranus's IAU "north" is opposite to `MajorBodyCatalog.Poles`' spin pole; Venus and Pluto turn backwards. Never use `MajorBodyCatalog.Poles` for a globe.
- Light-time is not applied to globes.

**Shared rules**
- Thresholds are unchanged (`GlobeThresholds`): load 24 px, full width 400, day/night line 60, names 150.
- Feature names use `FeatureNames.MinCosForCamera` (the horizon rule) and `Occlusion`, as now.
- "Body size ×" (`BodyScale`) scales the planets exactly as it does today. The Sun uses `Math.Min(BodyScale, 10)`, as today.
- **US spelling in every user-visible string, caption and document** (owner, 2026-12-08): color, center, gray, license.
- No sound anywhere. No screen-capture scripts: visual checks use the app's `--snapshot` only.
- Installer budget: Stage 2 adds at most 15 MB. The Sun adds nothing to the installer.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

**Venus**
- Cloud shell radius = surface radius × 1.0116 (70 km / 6051.8 km).
- Clouds show when "Feature names" is off. With it on, the radar surface and its names show instead, and the shell is hidden.
- Cloud super-rotation is retrograde, with a period of about 4 days. The builder must cite the figure used.

**The Sun (spec §5.13)**
- **Helioviewer:**
  - Base `https://api.helioviewer.org/v2/`.
  - Source ids: MDI continuum `7`, 1996-05-19 to 2011-01-11; HMI continuum `18`, 2010-12-06 onward.
  - `getClosestImage/?date=<iso>Z&sourceId=<id>` returns JSON.
  - `takeScreenshot/?date=<iso>Z&imageScale=2.4&layers=[<id>,1,100]&x0=0&y0=0&width=1024&height=1024&display=true&watermark=false` returns a PNG.
  - Run the two requests at the same time.
  - User-Agent `SolarSystem3D`. Requests carry only a date and image settings.
- **Which picture:** one is used only if it was taken within ±1 day of the clock. The request time is the clock rounded to the nearest hour.
- **Map:**
  - Use the picture up to 75° from the Earth-facing point, blending to plain over the last 10° (65°–75°).
  - The far side is plain. The map is 2048×1024.
- **Downloads:**
  - Only when the Sun is at least 24 px across.
  - Only after the request time has been unchanged for 1 s.
  - One at a time.
  - Retry a failed request time after 60 s at the earliest.
  - Time out after 20 s.
- **Cache:** `%LOCALAPPDATA%\SolarSystem3D\SunPictures\`, at most 100 MB, least recently used removed first.
- **While downloading:** the plain disk, with **no loading message** (owner).
- **Note,** always shown as the Sun's "Surface map" row: "Shows only the side of the Sun that faced Earth; the far side is plain."
- **Credit:** SDO: "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams." The SOHO and Helioviewer credit lines are found and quoted in Task 8.

## Review Focus

1. **Time-lapse or rapid date changes while zoomed on the Sun:** no burst of downloads. At most one runs, and the picture shown is never for a date the clock has left. Test in Task 6 (`SunDownloadPolicy`).
2. **Dates with no picture** (before 1996-05-19, the mid-1998 gap, after today): the plain Sun, with the right reason, and never an exception. Test in Tasks 5 and 6.
3. **Offline, an HTTP error, a slow server, or a corrupt PNG or JSON:** the plain Sun with an "offline" or "download failed" reason. No message box, and no retry every frame. Test in Task 6.
4. **Toggling "Feature names" quickly with Venus on screen:** the right layer shows each time. The radar map is decoded only once names are on, and the clouds only while they're off. Test in Task 2 (`GlobeLayers`).
5. **Pluto with "Dwarf planets" unchecked:** its globe, day/night line and names disappear with its ball, and it hides no labels. Test in Task 2 (`GlobeLayers.IsShown`); used in Task 7.

---

### Task 1: AstroCore elements and radii for the Stage 2 bodies

**Files:**
- Modify: `C:\repos\AstroCore\src\AstroCore\Bodies\IauRotationElements.cs`, `BodyRotations.cs`, `BodyConstants.cs`
- Test: `C:\repos\AstroCore\tests\AstroCore.Tests\BodyRotationTests.cs`, `HorizonsSubPointTests.cs`

**Interfaces:**
- Produces `IauRotationElements.Mercury`, `.Venus`, `.Jupiter`, `.Saturn`, `.Uranus`, `.Neptune` and `.Pluto`. Their values come from Archinal et al. 2018 Table 1, as carried by NAIF `pck00011.tpc`. Each gets an XML doc in the style of the existing Mars entry, quoting the formulas.
  - **Mercury:** with its W periodic terms (the M1–M5 angles).
  - **Jupiter:** System III, with the pole's Ja–Je terms. **Verify the δ0 cosine pairing** against `pck00011.tpc`'s comments or the paper (spec §7).
  - **Neptune:** with its N-angle terms. Note the paper's form, where the δ0 term is a cosine and α0 and W are sines.
- Produces `BodyRotations.Mercury`, `.Venus`, `.Jupiter`, `.Saturn`, `.Uranus`, `.Neptune` and `.Pluto` (`IauRotationModel`).
- Produces `BodyConstants.Radii` cases "mercury", "venus", "jupiter", "saturn", "uranus", "neptune" and "pluto". These are equatorial and polar radii from Archinal et al. 2018 Table 4 (Mercury, Venus and Pluto are spheres; Jupiter and Saturn use the 1-bar values).

- [ ] **Step 1: Write the failing tests.**
  - `Stage2Models_AreProperRotations`: for each new model, at 2026-12-08, 1000-01-01 and 3000-12-31, Mᵀ·M = I and det M = +1, both to within 1e-12.
  - `Stage2Models_SpinSense`:
    - Over 1 hour, W increases for Mercury, Jupiter, Saturn and Neptune.
    - W decreases for Venus, Uranus and Pluto, because their IAU north is on the retrograde side.
    - Check against the signs of the W rates in Table 1.
  - In `HorizonsSubPointTests`, add each new body at two dates (2026-12-08T00:00Z and 2030-06-01T00:00Z):
    - `BodySubPoints.SubObserverPoint` from Earth with light-time, against JPL Horizons "ObsSub-LON/LAT", to within 0.5°.
    - Fetch the Horizons values once (quantity 14, observer 500@399), and store them in the test with the query used in a comment.
    - If Horizons uses a different longitude system for a body, for example a gas giant, record it and compare like with like. Note it in the report.
  - `Radii_Stage2`: each new id returns the Table 4 values.
- [ ] **Step 2: Run the tests.** Run `dotnet test C:\repos\AstroCore`. Expected: they fail to compile.
- [ ] **Step 3: Implement** the elements, rotations and radii.
- [ ] **Step 4: Run the full AstroCore suite.** Expected: all tests pass, with the existing tests unchanged.
- [ ] **Step 5: Shared-library check.** Run `git -C C:\repos\AstroCore diff --stat`.
  - Expected: only the three files and the tests.
  - `Radii` used to throw `ArgumentException` for the seven new ids and now returns values, which strictly is a changed exception. Search every dependent (`C:\repos\{GlobeCore,EarthWatch3D,EarthRelief3D,SolarSystem3D}`) for `Radii(`, and list each call and its argument.
  - **Stop and alert the owner** with that list and the recommendation (expected: no dependent passes these ids, so nothing changes for them). Commit after the owner's OK.
- [ ] **Step 6: Commit in AstroCore** on `stage2-elements`, with the message "Add IAU rotation elements and radii for Mercury through Pluto".
- [ ] **Step 7: Point SolarSystem3D at it.** Fetch it into `external/AstroCore`, then check it out. Build with 0 warnings and run all tests. Commit on `globes-stage2` with the message "Update AstroCore (Stage 2 rotation elements)", including this plan.

### Task 2: Stage 2 catalog, Venus cloud rotation, and the Saturn ring check (Core)

**Files:**
- Modify: `src/SolarSystem3D.Core/Globes/GlobeSpec.cs`, `GlobeCatalog.cs`
- Create: `src/SolarSystem3D.Core/Globes/GlobeCloudLayer.cs`, `GlobeLayers.cs`
- Test: `tests/SolarSystem3D.Tests/GlobeGeometryTests.cs`, new `GlobeLayersTests.cs`

**Interfaces:**
- Consumes: Task 1's `BodyRotations.*` and `BodyConstants.Radii`.
- Produces:
  - `GlobeSpec` changes:
    - `MapFile` becomes `string?`. It is null for the Sun, whose map is built at run time.
    - New optional trailing parameters: `GlobeCloudLayer? Clouds = null` and `bool Emissive = false`.
    - Stage 1 call sites must still compile. `GlobeRenderer` must treat a null `MapFile` as "no map file".
  - `public sealed record GlobeCloudLayer(string MapFile, IBodyRotation Rotation, double RadiusFactor, string Caption, string Credit)`.
  - `public static class VenusClouds`:
    - `const double RadiusFactor = 1.0116`;
    - `double PeriodDays`, cited;
    - `IBodyRotation Rotation(DateTime mapEpochUtc)`. This is a `new IauRotationModel(new IauRotationElements(Venus.Alpha0, Venus.Delta0, new Polynomial(W_Venus(d_map) − ω·d_map, ω, 0), []))` with ω = −360 / PeriodDays, so that at the map's epoch the cloud map sits where it was observed.
  - `public static class GlobeLayers`:
    - `bool ShowClouds(GlobeSpec s, bool labelFeatures)` is `s.Clouds != null && !labelFeatures`;
    - `bool ShowSurfaceMap(GlobeSpec s, bool labelFeatures)` is `s.Clouds == null || labelFeatures`;
    - `bool IsShown(CelestialBody body, bool showMoons, bool showDwarfPlanets)` is false for a `NaturalSatellite` when moons are off, and for a `DwarfPlanet` when dwarf planets are off. It moves the Stage 1 `GlobeRenderer.IsShown` rule into Core.
  - Catalog entries, with captions from spec §5.8 in US spelling. The builder confirms the wording against each source in Task 3 or 4.

| Id | Name | MapFile | FeatureFile | Notes |
|---|---|---|---|---|
| 199 | Mercury | mercury.jpg | mercury.tsv | "MESSENGER enhanced color: differences exaggerated." |
| 299 | Venus | venus-radar.jpg | venus.tsv | Surface: "Surface by radar (Magellan), seen through the clouds." Clouds layer: `venus-clouds.jpg`, with "Clouds in ultraviolet light (Akatsuki). To the eye Venus looks nearly plain pale yellow. Cloud pattern is a sample, not this date's." |
| 599 | Jupiter | jupiter.jpg | — | "Cloud map from <year>. Bands and spots drift, so features will not match this date." |
| 699 | Saturn | saturn.jpg | — | as Jupiter |
| 799 | Uranus | uranus.jpg | — | "Low-resolution Hubble map: real detail is faint." |
| 899 | Neptune | neptune.jpg | — | as Uranus |
| 999 | Pluto | pluto.jpg | pluto.tsv | "South of about 30°S was in darkness during the New Horizons flyby and is unmapped." |
| 10 | Sun | null | — | `Emissive = true`. Caption: the Sun note (Global Constraints). Credit "" (set at run time). |

- [ ] **Step 1: Write the failing tests.**
  - `Catalog_Stage2Bodies`: `All` contains the eight new ids. Every non-Sun entry has a non-null `MapFile` and a mean diameter ≥ 2,000 km, and its radii match `BodyConstants.Radii`.
  - `Saturn_RingPlaneMatchesGlobePole`: the angle between the IAU Saturn pole (`BodyFixedToEcliptic(t)·(0,0,1)` at 2026-12-08) and the ring normal from `MajorBodyCatalog.Poles["Saturn"]`, using the same pole-to-vector helper `SceneRenderer` uses for the rings, is ≤ 0.1° or ≥ 179.9°.
  - `Uranus_IauNorthOpposesSpinPole`: the same comparison for Uranus is ≥ 179.9° (documents the convention).
  - `VenusClouds_MapEpochMatchesSurfaceFrame`: at `mapEpochUtc`, `Rotation(epoch).BodyFixedToEcliptic` equals `BodyRotations.Venus.BodyFixedToEcliptic` to within 1e-9. One day later, the cloud W differs from the epoch by ω × 1 day.
  - `GlobeLayers_VenusSwap`: for Venus, names off shows clouds and not the surface map; names on shows the surface map and not the clouds. For Mars, the surface map shows and the clouds don't, either way.
  - `GlobeLayers_IsShown`: Pluto with dwarf planets off is false, and with them on is true. The Moon with moons off is false. Mars is always true.
  - The Stage 1 test `Catalog_Stage1Bodies` becomes "contains", not "exactly".
- [ ] **Step 2: Run them.** Expected: they fail to compile.
- [ ] **Step 3: Implement.** Use a temporary `PeriodDays` with a `// cite in Task 4` marker. Task 4 replaces it with the cited value.
- [ ] **Step 4: Run the full suite.** Expected: all pass.
- [ ] **Step 5: Commit** with the message "Add Stage 2 globe catalog, Venus cloud rotation and layer rules".

### Task 3: Maps and names: Mercury, Venus radar and Pluto

**Files:**
- Modify: `tools/maps/prepare_maps.py`, `check_maps.py`, `prepare_features.py`, `tools/maps/README.md`
- Create: `src/SolarSystem3D.App/Assets/Maps/mercury.jpg`, `venus-radar.jpg`, `pluto.jpg`
- Create: `src/SolarSystem3D.Core/Data/Embedded/Features/mercury.tsv`, `venus.tsv`, `pluto.tsv`
- Modify: `src/SolarSystem3D.App/Assets/Maps/CREDITS.md`

**Sources** (spec §5.9). Open each product page itself, not a search summary, and record the same fields as Stage 1 in `CREDITS.md`:

| Map | Source |
|---|---|
| Mercury | USGS MESSENGER MDIS enhanced-color global mosaic |
| Venus radar | USGS Magellan C3-MDIR global mosaic |
| Pluto | USGS New Horizons global mosaic (PIA21862 or the USGS product it is published as) |

- Read large products with rasterio `/vsicurl/` at an overview level, as Stage 1 did for Mars.
- Use the source's documented longitude direction and center, and its latitude type, never guesswork. Mercury's and Venus's products may be west-positive or 0–360; convert them.
- **Pluto:** its unmapped south stays as the product delivers it (no fill). The caption says so.

**Orientation checks:**
- Add at least two luminance pairs per body to `check_maps.py`, using features at Gazetteer coordinates. For example: Mercury's Caloris Planitia and a bright rayed crater; Venus's Maxwell Montes (radar-bright) against a plains region; Pluto's Sputnik Planitia (bright) against Cthulhu Macula (dark).
- The existing self-test must reject the mirrored, 180°-shifted and north–south flipped versions of each new map. If a pair can't, add pairs until it can.

**Names** (spec §5.6):
- Gazetteer, status "Adopted by IAU" only. The 30 largest, plus `key=1` features:
  - **Mercury:** Caloris Planitia, Rachmaninoff, Rembrandt, Beethoven.
  - **Venus:** Maxwell Montes, Ishtar Terra, Aphrodite Terra, Beta Regio, Lakshmi Planum.
  - **Pluto:** Sputnik Planitia, Tombaugh Regio, Cthulhu Macula (if adopted; otherwise drop it and note why), Wright Mons.
- Convert each body's longitudes to east-positive planetocentric, from the Gazetteer's own field notes.

- [ ] **Step 1:** Add the check pairs. Run `check_maps.py`. Expected: it fails, because the maps are missing.
- [ ] **Step 2:** Extend `prepare_maps.py` and run it. Then run `check_maps.py`. Expected: all pairs and self-tests pass.
- [ ] **Step 3:** Extend `prepare_features.py` and run it. Expected: three TSVs, each with ≥ 12 rows and every key feature present (or its absence noted).
- [ ] **Step 4:** Add a test `Load_ReadsEmbeddedStage2` with one key feature per body at its Gazetteer coordinates, ± 0.5°.
- [ ] **Step 5: Commit** with the message "Add Mercury, Venus radar and Pluto maps and names".

### Task 4: Maps: Jupiter, Saturn, Uranus, Neptune, and Venus clouds

**Files:**
- Modify: `tools/maps/*.py`, `CREDITS.md`
- Create: `jupiter.jpg`, `saturn.jpg`, `uranus.jpg`, `neptune.jpg`, `venus-clouds.jpg` under `Assets/Maps`
- Modify: `src/SolarSystem3D.Core/Globes/GlobeCatalog.cs`: caption years, and `VenusClouds.PeriodDays` with its citation

**Sources:**
- **Jupiter, Uranus, Neptune:** Hubble OPAL (`archive.stsci.edu/hlsp/opal`), CC BY 4.0. Use the most recent complete year for each.
- **Saturn:** the Cassini ISS global map (spec §5.9) if its page confirms the projection and license; otherwise OPAL Saturn.
- **Venus clouds:** an Akatsuki UVI 365 nm longitude-latitude product from JAXA DARTS. Confirm CC BY 4.0 on the page. **If no usable, licensed product exists, stop and ask the owner** (spec §5.7). Do not substitute.

**Orientation:**
- **Longitude:** quote, in `CREDITS.md`, the product's own statement of its longitude system and direction. For example, OPAL maps are in System III; check whether west- or east-positive. Convert it to the app's format.
- **Luminance pairs** can't detect an east–west mirror on a banded planet. So the north–south check uses a known asymmetric feature: for example, Jupiter's Great Red Spot in the south, or a polar hood or bright band documented for that year. Record why the east–west direction is right in `CREDITS.md`, from the source's documentation.
- **Venus clouds:** record the observation epoch (UTC). It becomes `mapEpochUtc` for `VenusClouds.Rotation`. Also record the cited super-rotation period used, with its source.

- [ ] **Step 1:** Add the north–south checks. Run them. Expected: they fail, because the maps are missing.
- [ ] **Step 2:** Prepare the maps. Run `check_maps.py`. Expected: all pass.
- [ ] **Step 3:** Update the captions with the map years, and `VenusClouds` with the period and epoch. Run all tests: they pass.
- [ ] **Step 4: Measure the installer growth.** Publish, as in Stage 1 Task 9 Step 6, and compare against `globes-stage1`. Expected: Stage 2 maps add ≤ 15 MB. If more, stop and tell the owner.
- [ ] **Step 5: Commit** with the message "Add Jupiter, Saturn, Uranus, Neptune and Venus cloud maps".

### Task 5: The Sun: picture sources, disk geometry, limb darkening and captions (Core)

**Files:**
- Create: `src/SolarSystem3D.Core/Sun/SunPictureSources.cs`, `SunPictureInfo.cs`, `SunDisk.cs`, `LimbDarkening.cs`, `SunCaption.cs`
- Test: `tests/SolarSystem3D.Tests/SunGeometryTests.cs`, `SunCaptionTests.cs`

**Interfaces:**
- `public enum SunSource { None, SohoMdi, SdoHmi }`.
- `public static class SunPictureSources`, with:
  - `MdiSourceId = 7`, `HmiSourceId = 18`;
  - `MdiFirst = 1996-05-19T00:00Z`, `MdiLast = 2011-01-11T23:59:59Z`, `HmiFirst = 2010-12-06T00:00Z`;
  - `SunSource For(DateTime clockUtc, DateTime nowUtc)`: HMI from `HmiFirst`; MDI from `MdiFirst` up to `HmiFirst`; `None` before `MdiFirst` or after `nowUtc`;
  - `DateTime RequestTime(DateTime clockUtc)`: rounds to the nearest hour;
  - `bool IsUsable(DateTime clockUtc, DateTime takenUtc)`: |Δ| ≤ 1 day.
- `public sealed record SunPictureInfo(long Id, DateTime TakenUtc, SunSource Source, double NativeScale, double NativeRsunPx)`, with:
  - `static SunPictureInfo Parse(string getClosestImageJson)`: fields `id`, `date` ("yyyy-MM-dd HH:mm:ss", UTC), `name` ("MDI Int" or "HMI Int"), `scale` and `rsun`;
  - `double RadiusPx(double imageScale)`, which is `NativeRsunPx * NativeScale / imageScale`.
- `public static class SunDisk`. Pictures are solar north up, with solar west to the right as seen from Earth (image x right, y down). The center of a 1024 screenshot is (511.5, 511.5); verify this in Task 9's north-up check.
  - `(double LatDeg, double LonDeg)? ToHeliographic(double x, double y, double cx, double cy, double radiusPx, double b0Deg, double l0Deg)`: an orthographic inverse, giving Carrington latitude and longitude (east-positive, the IAU Sun body frame), or null off the disk.
  - `(double X, double Y)? ToPixel(double latDeg, double lonDeg, double cx, double cy, double radiusPx, double b0Deg, double l0Deg)`: null on the far side.
  - `(double B0Deg, double L0Deg) EarthView(DateTime takenUtc, Vector3d earthHelio)`: from `BodySubPoints.SubObserverPoint` with `BodyRotations.Sun`, observer Earth, with light-time.
- `public static class LimbDarkening`:
  - `double Relative(double mu)`: I(μ)/I(1) by a cited visible-light law. The builder picks the law, for example Neckel & Labs 1994 or a cited linear or quadratic fit near 550 nm, and quotes it in the XML doc.
- `public static class SunCaption` (US spelling):
  - `const string Note = "Shows only the side of the Sun that faced Earth; the far side is plain."`
  - `string? Status(SunPictureStatus status, SunSource source, DateTime clockUtc, SunPictureInfo? info)`. It returns:
    - `null` while a download is running (no loading message);
    - with a picture: "SOHO/MDI white-light picture, 2003-10-28 11:12 UTC. Color is for display." (or "SDO/HMI ...");
    - before `MdiFirst`: "None: no spacecraft pictures before 19 May 1996";
    - for other dates with no picture: "None for this date";
    - offline: "None: offline";
    - failed: "None: the download failed".
  - `string Credit(SunSource source)`: the SDO line is given. SOHO's line is "" until Task 8 fills it in.
  - `SunPictureStatus` is defined in Task 6. Declare the enum here, `{ Downloading, Picture, NoPictureForDate, Offline, Failed }`, and let Task 6 use it.

- [ ] **Step 1: Write the failing tests.**
  - `Sources_ByDate`:
    - 1996-05-18 gives None; 1996-05-19 gives MDI; 2005-06-01 gives MDI; 2010-12-06 gives HMI; 2024-05-10 gives HMI.
    - Tomorrow, against `now`, gives None.
    - `RequestTime(10:29)` is 10:00 and `RequestTime(10:31)` is 11:00.
    - `IsUsable` at exactly ±24 h is true, and at 24 h 1 min is false.
  - `Info_Parse`: the two JSON strings measured on 2026-12-08, stored verbatim in the test:
    - MDI 2000-01-01: id 99398031, date 2000-01-01 11:11:32, scale 1.9808334, rsun 497.19502;
    - HMI 2024-05-10: id 156614210, scale 0.6059792067733836, rsun 1583.625294850877.
    - `RadiusPx(2.4)` is 410.36 ± 0.01 for MDI and 399.85 ± 0.01 for HMI. (The HMI JSON also carries `scaleCorrection` 0.990; whether it applies is settled in Task 9 Step 1 by measuring the disk edge.)
  - `Disk_RoundTripAndLimbs`, with r = 400, center (511.5, 511.5), B0 = 5°, L0 = 120°:
    - The center maps to (5, 120).
    - `ToPixel(ToHeliographic(p)) = p` to within 1e-6 px, for 50 pixels inside 0.99 r.
    - For B0 = 0, the point (cx − r·0.999, cy) on the east limb (left) has longitude within 0.1° of L0 + 87.4°. The point (cx, cy − r·0.999) at the top is near latitude +87.4°.
    - `ToPixel` of (B0, L0 + 180) is null.
  - `EarthView_B0Range`: over 2026, B0 stays within ±7.3°. It is near 0 around 2026-06-06 and 2026-12-08 (± 1 day), with extremes near early March (−7.25) and early September (+7.25), within 0.1°.
  - `LimbDarkening_Law`: `Relative(1) = 1`; it is strictly decreasing on [0, 1]; `Relative(0)` equals the cited law's value.
  - `Caption_Status`: one assertion per case above. Downloading returns null.
- [ ] **Step 2: Run them.** Expected: they fail to compile.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the full suite.** Expected: all pass.
- [ ] **Step 5: Commit** with the message "Add Sun picture sources, disk geometry, limb darkening and captions".

### Task 6: The Sun: flattening, map building, the download service and its policy (Core)

**Files:**
- Create: `src/SolarSystem3D.Core/Sun/SunFlattening.cs`, `SunMapBuilder.cs`, `SunPictureService.cs`, `SunDownloadPolicy.cs`
- Test: `tests/SolarSystem3D.Tests/SunMapTests.cs`, `SunPictureServiceTests.cs`, `SunDownloadPolicyTests.cs`

**Interfaces:**
- `public static class SunFlattening`:
  - `float[] Flatten(byte[] gray, int width, int height, double cx, double cy, double radiusPx)`. Each on-disk pixel is divided by the median of the pixels in its 1-px radius bin; off-disk pixels are NaN.
  - The PNG is RGBA. The service converts it to gray: take R, since the picture is grayscale.
- `public static class SunMapBuilder`:
  - `CapDeg = 75`, `BlendDeg = 10`, `MapWidth = 2048`.
  - `float[] Build(float[] flat, int width, int height, double cx, double cy, double radiusPx, double b0Deg, double l0Deg)`: returns `MapWidth × MapWidth/2` values in the app's map layout (left −180, top +90, east-positive).
    - Up to 65° from the Earth-facing point, use the flattened value (bilinear).
    - From 65° to 75°, blend linearly to 1.0.
    - Beyond 75°, 1.0.
- `public sealed record SunPictureResult(SunPictureStatus Status, SunPictureInfo? Info, byte[]? Png)`.
- `public sealed class SunPictureService(HttpClient http, string cacheDirectory, Func<DateTime> utcNow, long cacheLimitBytes = 100 * 1024 * 1024)`:
  - `Task<SunPictureResult> GetAsync(DateTime requestUtc, CancellationToken ct)`.
  - Steps:
    1. `SunPictureSources.For`. If `None`, return `NoPictureForDate` with no HTTP.
    2. Cache hit (`<requestUtc:yyyyMMddHH>_<sourceId>.png` with its `.json`): return it, and update the file times for least-recently-used tracking.
    3. Otherwise, run the two requests at the same time, with a 20 s timeout.
    4. If `TakenUtc` isn't usable, return `NoPictureForDate`.
    5. Validate the PNG signature and its 1024×1024 size; save both files; trim the cache to the limit, oldest access first.
  - Errors: `HttpRequestException` without a status (DNS or connection) gives `Offline`. A non-2xx status, a timeout, bad JSON or a bad PNG gives `Failed`. The service never throws to the caller, except `OperationCanceledException` for the caller's own token.
- `public sealed class SunDownloadPolicy`:
  - `DateTime? NextRequest(double sunDiameterPx, DateTime clockUtc, DateTime nowUtc)`. It returns the request time to start now, or null.
  - It keeps the last request-time key, when that key last changed, whether a request is in flight, the key shown, and failed keys with their time.
  - `void Started(DateTime key)`, `void Finished(DateTime key, SunPictureStatus status, DateTime nowUtc)`.
  - Rules:
    - Below 24 px, null.
    - In flight, null.
    - Key unchanged for less than 1 s, null.
    - The key already shown or already found to have no picture, null.
    - The key failed or was offline less than 60 s ago, null.

- [ ] **Step 1: Write the failing tests.**
  - `Flatten_SyntheticDisk`: a 512×512 disk, r = 200, built with `LimbDarkening.Relative` × 200, plus a 6-px spot at 0.3 of the intensity. After flattening, pixels within 0.97 r are 1 ± 0.02 apart from the spot; spot pixels are < 0.5; off-disk pixels are NaN.
  - `Build_PlacesSpotAndBlends`: a flat disk (all 1.0) with B0 = 3° and L0 = 200°. Draw a dark spot (0.2) at `ToPixel(10°N, L0 + 30°)`. Draw a second, larger spot (0.2) at a point 70° from the Earth-facing point. In the map:
    - the pixel at (10°N, 230°E, wrapped to −130°) is < 0.5, so east of center lands at a larger longitude;
    - the second spot's center is between 0.2 and 1, blended (expected 0.2 + 0.8 × 0.5 = 0.6 ± 0.05 at 70°);
    - a point 80° away is exactly 1.0;
    - the far side is 1.0.
  - `Service_*`, with a fake `HttpMessageHandler` and a temporary cache directory:
    - success writes the cache and a second call makes no HTTP request;
    - before 1996 makes no HTTP request and returns `NoPictureForDate`;
    - a picture 30 h away returns `NoPictureForDate`;
    - a socket failure returns `Offline`;
    - a 500 returns `Failed`;
    - a timeout returns `Failed`;
    - a corrupt PNG returns `Failed`;
    - trimming the cache removes the least recently used first;
    - the request URLs equal the Global Constraints strings and the User-Agent is `SolarSystem3D`.
  - `Policy_*`:
    - 23 px gives null;
    - the first call at a new key gives null, and the same key 1.0 s later returns it;
    - while in flight, null;
    - after `Finished(Picture)`, the same key gives null;
    - after `Finished(Failed)`, null for 59 s, then the key;
    - simulated time-lapse (the key changes every 100 ms for 10 s) never returns a key, and does once the clock stops for 1 s.
- [ ] **Step 2: Run them.** Expected: they fail to compile.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the full suite.** Expected: all pass, with no network used.
- [ ] **Step 5: Commit** with the message "Add Sun picture flattening, map building, download service and policy".

### Task 7: Rendering the Stage 2 planets and Venus's two layers (App)

**Files:**
- Modify: `src/SolarSystem3D.App/Rendering/GlobeRenderer.cs`, `SceneRenderer.cs`

**Interfaces:**
- Consumes: Tasks 2–4 (`GlobeSpec.Clouds`, `GlobeLayers`, the maps), and the existing `MapLoadPolicy`.
- Produces: `GlobeRenderer.UpdateView(Projector proj, bool showMoons, bool showDwarfPlanets, bool labelFeatures)`. Callers are updated to match. Use `GlobeLayers.IsShown` everywhere `GlobeRenderer` asked `IsShown`, including `PlaceFeatureLabels`.

**Behavior:**
- The new planets and Pluto work through the existing path, as data. A hidden Pluto (`GlobeLayers.IsShown` false) gets no map load, no day/night line and no names.
- **Venus:**
  - A second `GeometryModel3D` for the cloud shell, on the shared mesh, scaled by `RadiusFactor` through `GlobeGeometry.ModelMatrix`, and turned by `VenusClouds.Rotation(epoch)`.
  - The shell has its own `MapLoadPolicy`. Clouds and radar each load only while their layer is shown (`GlobeLayers`).
  - While the clouds show, the surface model stays a plain ball underneath, hidden by the shell. The day/night line uses a lift of `RadiusFactor × 1.003` on the shell. Feature names are off, by definition.
  - The shell is added to and removed from the scene, not made transparent.
- `Occluders` (`SceneRenderer`) uses the shell radius for Venus while the clouds show.

- [ ] **Step 1: Implement.**
- [ ] **Step 2: Build.** Expected: 0 warnings, and all tests pass.
- [ ] **Step 3: Snapshots** into `private\snapshots\stage2\`. Run them one after another, not in a loop:
  - each new planet and Pluto at 2026-12-08T00:00Z, with and without `--names`;
  - Venus with and without `--names`, to show the swap.
- [ ] **Step 4: Check each against a reference:**
  - The day/night line lies within 2° of the shaded edge.
  - Mercury's and Pluto's named features sit on the right terrain.
  - Jupiter's Great Red Spot is in the southern hemisphere.
  - Saturn's rings lie in its equatorial plane.
  - Uranus is lit on the side its IAU frame predicts. Compare with Horizons' sub-solar point.
- [ ] **Step 5: Commit** with the message "Draw the Stage 2 planets and Pluto as globes; Venus clouds and radar".

### Task 8: Rendering the Sun (App)

**Files:**
- Modify: `src/SolarSystem3D.App/Rendering/GlobeRenderer.cs`, `SceneRenderer.cs`, `Controllers/SceneController.cs`, `ViewModels/MainViewModel.cs`, `App.xaml.cs`
- Create: `src/SolarSystem3D.App/Rendering/SunGlobe.cs`
- Modify: `CREDITS.md`, `README.md` (Sun credits)

**Interfaces:**
- Consumes: Tasks 5–6.
- Produces:
  - `SceneRenderer.SunStatusText` (`string?`) and `SunCredit` (`string`), and `event EventHandler? SunPictureChanged`. `SceneController` forwards these to `MainViewModel.SetSunPicture(string? status, string credit)`.
  - `Task WhenSunIdle()`, for the snapshot option.

**Behavior:**
- `Rebuild` attaches the Sun (id `10`). Remove the `body is not Star` exclusion for it only. It scales with `Math.Min(BodyScale, 10)`.
- **Plain Sun (plan C):** today's emissive ball, plus the limb-darkening disk.
  - The disk is a camera-facing disk mesh placed between the camera and the Sun, just in front of its near surface. It is sized so its edge covers the Sun's visible limb, and uses a `RadialGradientBrush` that is black with alpha 1 − `LimbDarkening.Relative(μ)` (μ = √(1 − ρ²), with ρ the fraction of the visible radius). Use 16 gradient stops.
  - The disk is rebuilt when the view changes. It shows whenever the Sun is at least 24 px across.
- **With a picture:**
  - `SunDownloadPolicy` asks; `SunPictureService` fetches.
  - Flattening and map building run off the UI thread. The result is tinted to the Sun's color (value × color, clamped), frozen, and shown as `EmissiveMaterial(ImageBrush)` over `DiffuseMaterial(Black)` on the shared mesh (polar ratio 1).
  - A picture finishing for a key the clock has already left is dropped.
  - B0 and L0 come from `SunDisk.EarthView` at the picture's `TakenUtc`.
- **Info rows** for the selected Sun:
  - "Surface map" is `SunCaption.Note`.
  - "Sun picture" is `SunStatusText`, left out while it is null.
  - "Map credit" is `SunCredit`, left out when empty.
- **Credits:**
  - Find and quote the SOHO and Helioviewer credit lines and usage terms from their own pages. Fill them into `SunCaption.Credit` and `CREDITS.md`.
  - **If Helioviewer's terms forbid this use, or ask for an API key or limits we can't meet, stop and tell the owner.** The backups are in spec §5.13.
- The snapshot option waits for `WhenSunIdle()` as well as the globes.
- `HttpClient`: one instance for the app, created in `App.xaml.cs`, and disposed on exit.

- [ ] **Step 1: Implement.**
- [ ] **Step 2: Build.** Expected: 0 warnings, and all tests pass.
- [ ] **Step 3: Commit** with the message "Show the Sun's white-light picture for the date, with a plain fallback".

### Task 9: Checks: north up, snapshots, offline, size and speed

**Files:**
- Create: `tests/SolarSystem3D.Tests/Data/Sun/` with two 512×512 reference pictures and their `getClosestImage` JSON:
  - one MDI: 2003-10-28 12:00Z, during the period when SOHO flipped its images, so the flip handling is tested;
  - one HMI: 2024-05-10 12:00Z.
  - Fetch them once with `imageScale` 4.8. They are about 130 KB each.
- Test: `tests/SolarSystem3D.Tests/SunNorthUpTests.cs`

- [ ] **Step 1: North-up test.**
  - For each reference date, take the largest sunspot group from NOAA SWPC's Solar Region Summary for that date. Store its region number, latitude and Carrington longitude ("Lo") in the test, citing the SRS file URL.
  - The test finds the centroid of that group's dark pixels in the flattened picture. It converts it with `SunDisk.ToHeliographic` and `EarthView`, and asserts latitude and Carrington longitude within 2°.
  - It also measures the disk edge (where brightness drops below half the center's) along 8 directions. It asserts the center is within 1 px of (255.5, 255.5) and the radius within 1 px of `RadiusPx(4.8)`. If the radius only matches with `scaleCorrection` applied, apply it in `RadiusPx` and record why.
  - **If it fails, stop and tell the owner.** It may mean the pictures aren't north-up, the 2003 flip isn't corrected, or the disk center is wrong.
- [ ] **Step 2: Snapshots of the Sun:**
  - 2024-05-10T12:00Z, `--from-earth`. Compare side by side with the source picture.
  - 1990-01-01 (before 1996): the plain Sun, and the "Sun picture" row reads "None: no spacecraft pictures before 19 May 1996".
  - 1998-08-01 (the gap): "None for this date".
- [ ] **Step 3: Offline check.** Point the service at an unreachable base URL through a test-only setting.
  - Expected: the plain Sun, "None: offline", no message box, and no repeated requests: one per 60 s at most, counted in the debug log.
- [ ] **Step 4: Benchmark.** Earth, then the Sun, at full screen, with and without `--no-globes`, as in Stage 1.
  - Acceptance: the mean is ≤ 1.2× the baseline. Report the maximum against the Stage 1 numbers.
- [ ] **Step 5: Size.** Publish and compare with `globes-stage1`: ≤ 15 MB more.
- [ ] **Step 6: Commit** with the message "Add Sun north-up check and Stage 2 verification". Snapshots stay in `private/`.

---

## Execution notes for the controller

- **Before Task 1:**
  - `C:\repos\AstroCore` must be on `body-orientation` at `07b7565`, with no local changes.
  - `C:\repos\SolarSystem3D` must be on `globes-stage1`, clean.
  - Otherwise stop and report.
- **Stops that wait for the owner:**
  - Task 1 Step 5: the `Radii` exception alert.
  - Venus clouds unavailable (Task 4).
  - Helioviewer terms (Task 8).
  - The north-up check failing (Task 9).
  - Installer growth over 15 MB.
- **Each visual check** uses the app's own `--snapshot`. Also check zoom with real wheel input once, through a temporary harness that raises `PreviewMouseWheel` on the viewport, for the Sun and one planet. Stage 1's wheel bug was missed because the snapshots placed the camera directly.
- **The Sun needs the network** in Tasks 8–9 only. All unit tests run offline.
- **Ending Stage 2:**
  - The full test suite passes.
  - The snapshots are sent to the owner.
  - The owner gets the size and benchmark numbers, and a list of every unverified item or substitution.
  - Merging and pushing wait for the owner's OK. AstroCore's `body-orientation` and `stage2-elements` branches are pushed before SolarSystem3D.
