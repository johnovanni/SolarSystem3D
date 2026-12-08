# SolarSystem3D globes: design

**Date:** 2026-12-08
**Status:** approved 2026-12-08; amended 2026-12-08 to add the Sun to Stage 2 (§5.13)
**Repo:** C:\repos\SolarSystem3D (main 1556279, AstroCore submodule at 81cdb28)

## 1. Intent

Today every body in SolarSystem3D is a plain coloured ball, lit by a point light at the Sun. When the owner zooms in
on a planet, it should look like the real body: its real surface map, turned the right way for the date and time on
the clock, lit from the right side. Accuracy matters most: each globe must be as true as the available data allows,
and the app must say on screen where a map is a sample, enhanced, or incomplete.

The app must not depend on sound (owner's standing rule). Nothing here uses sound.

## 2. Goals, non-goals, anti-goals

**Goals**
- Textured globes for bodies with a real global map and a diameter of at least 2,000 km (§5.1).
- Each globe is oriented by the official IAU rotation model for the simulation time.
- A day/night line on a globe once it is big enough on screen.
- A "Feature names" checkbox that shows the larger or key named features.
- Venus shows its ultraviolet cloud layer by default. With "Feature names" on, it shows the Magellan radar surface and
  its feature names instead.
- A short on-screen note for each map whose limits a viewer could not guess (§5.8).
- **The Sun (Stage 2):** the real white-light Sun for the date on the clock, downloaded on demand, with a plain
  edge-darkened Sun when no picture exists (§5.13).

**Non-goals (for now)**
- Maps for asteroids, comets or small moons.
- For the Sun: the far side, names or numbers of sunspot groups, the corona, other wavelengths, and the Sun's
  differential rotation (each picture turns with the official single-rate model; see §5.13).
- Large moons other than our Moon (Galilean moons, Titan, Triton). The design allows adding them later as data only.
- Atmospheres, glow, city lights, cloud animation other than Venus's cloud spin, and soft (penumbral) terminator
  shading.
- Drift of Jupiter's and Saturn's cloud features over time.
- Light-time: globes are shown as they are at the simulation instant, consistent with the positions the scene
  already draws (geometric, not as seen from Earth).

**Anti-goals (a failure even if it "works")**
- A globe turned wrongly: a map with the wrong longitude convention, mirrored, or offset in longitude.
- An artistic map presented as real without saying so.
- Startup or time-lapse made noticeably slower when no globe is large on screen.
- An installer far beyond the agreed estimate (§5.9).

## 3. Owner decisions (2026-12-08)

- "A day/night line should display when zoomed in enough that the object is above a minimum size on the screen."
- "We should also set a minimum diameter or size for objects that have maps: I don't think it's practical to carry
  maps of every asteroid in the solar system."
- "I do like the idea of seeing features and having a checkbox that allows the user to see larger or key feature
  names."
- "For Venus it should show clouds unless that checkbox is selected, and then it should show the radar map with
  larger or key feature names."
- Order: "maps for Earth, moon, mars first, then with all other planets added (including pluto if possible)."
- Venus clouds: **ultraviolet** (chosen over a true-colour plain disc), with an on-screen note that to the eye Venus
  looks nearly plain.
- Approach: **A, maps on the existing balls** (§4).
- **The Sun** (added 2026-12-08): "Add Sun to Stage 2 using plan A with C as fallback, as you recommended." Plan A is
  the real white-light picture for the date on the clock; plan C is a plain Sun with edge darkening only. (Plan B, one
  fixed built-in picture, was not chosen: it would show the wrong sunspots on every other date.)
- **The Sun's coverage** (2026-12-08). One picture covers only the side facing Earth: about 37% of the surface (to 75°
  from the Earth-facing point), never the poles. The owner said: "add a note for the sun that states it's only
  showing the side facing Earth. While the image is downloading, just show the plan C blank disk. That's sufficient."
  - Not adopted: an outline of the observed area, sharper 2048-pixel SDO pictures, and composites built from about 2
    weeks of pictures.
- The owner saw the size estimate (installer 45 MB today; about 50–55 MB after stage 1, about 60–66 MB after
  stage 2, at 4096×2048 per map; Earth may keep its 8192 map) and raised no objection.

## 4. Approaches

| | Approach | Trade-offs | Verdict |
|---|---|---|---|
| **A** | Textured meshes in the existing HelixToolkit scene. The existing point light at the Sun shades the night side. The day/night line is a separate drawn line. | Smallest change; keeps time-lapse fast; the light already does day/night. The terminator edge is hard (no twilight band). | **Chosen by the owner.** |
| B | GlobeCore's way (EarthWatch3D): night shade and terminator painted into each texture with `GlobeImageComposer`. | Nicest day/night edge, but recomposes a 4096-wide image per visible body whenever the clock moves, so time-lapse slows. It also fights the scene's Sun light, which would darken the night side twice. | Rejected. |
| C | Move to a shader-based engine (e.g. HelixToolkit.SharpDX). | Soft terminators and atmospheres possible, but a rewrite of a renderer that works. | Rejected: cost far above benefit. |

Shipping: maps ship inside the installer (works offline). Download-on-demand was not pursued; the owner accepted the
installer size. **The one exception is the Sun** (§5.13): its surface changes daily, so its pictures are downloaded
for the date on the clock and cached, and the app works offline with the plain fallback.

## 5. Design

### 5.1 Which bodies get globes

Rule: a body gets a globe when it has a real, scientifically based global map **and** a mean diameter of at least
2,000 km. Pluto (2,377 km) is the smallest body on the owner's list. *(Threshold: my call.)*

- **Stage 1:** Earth, Moon, Mars.
- **Stage 2:** Mercury, Venus (cloud layer and radar surface), Jupiter, Saturn, Uranus, Neptune, Pluto, and the Sun.
  The Sun is the exception to the "real global map" rule: it has no permanent surface, so it shows a dated picture
  of the side that faced Earth (§5.13).

All other bodies keep today's plain ball. Each globe's data lives in one table (body id, map file, rotation model,
radii, caption, names file), so adding a body later is data only.

### 5.2 Rotation (AstroCore)

AstroCore (shared library, its own repo, a submodule here at `external/AstroCore`) already has `IBodyRotation`,
`EarthRotationModel`, and `IauRotationModel` with elements for the Sun, Moon and Mars.

Changes in AstroCore:
1. **An orientation matrix.** `IBodyRotation` only converts a direction into latitude and longitude. Rendering needs
   the full rotation from the body-fixed frame (+X to 0°N 0°E, +Z to the north pole) to the J2000 ecliptic. Add one
   (exact form left to the builder) for both models, with a test that it is the inverse of `ToBodyFixed`.
2. **Stage 2 elements:** IAU WGCCRE 2015 elements (Archinal et al. 2018, CMDA 130:22, doi:10.1007/s10569-017-9805-5,
   as carried by NAIF `pck00011.tpc`) for Mercury, Venus, Jupiter (System III), Saturn (System III), Uranus, Neptune
   and Pluto, documented in the same style as the existing Mars entry, including periodic terms (Mercury, Jupiter's
   pole, Neptune). The research notes paired Jupiter's δ0 cosine terms with the α0 angles from the report's usual
   form; that pairing is **not verified** and must be checked against `pck00011.tpc`'s own comments or the paper.
3. **Radii** (equatorial and polar, same report, Table 4) for every body that gets a globe, added to
   `BodyConstants.Radii`.

AstroCore changes are committed in AstroCore's repo, then the submodule pointer here is bumped. Pushing AstroCore
needs the owner's OK, as always.

**Shared-library rule (owner, 2026-12-08).** The owner must be alerted to any change to AstroCore or GlobeCore that
alters existing methods in a way that may affect the apps using them: GlobeCore, EarthWatch3D, EarthRelief3D and
SolarSystem3D.

Changes here are therefore additive only:
- The orientation matrix is a default interface member built from `ToBodyFixed`. Existing methods are not changed.
- Elements and radii are new entries.

Any altering change stops the build until the owner has been told.

**Pole conventions.** The IAU elements use the IAU "north" pole. For Uranus that is the opposite of the right-hand
spin pole that `MajorBodyCatalog.Poles` stores for rings and satellite frames, and Venus spins backwards (W
decreases). The globe must use the IAU model only. Saturn's ring plane (built from `MajorBodyCatalog.Poles`) must
stay in Saturn's equatorial plane: a test checks that the ring normal is parallel or antiparallel to the globe's
pole, to within 0.1°.

**Validation.** For each globe body, compare the sub-observer point from Earth (via `BodySubPoints.SubObserverPoint`
with light-time) against JPL Horizons "ObsSub-LON/LAT" for at least two dates, to within 0.5°. Reference values are
fetched once and stored in the tests (no network in the test run).

### 5.3 Mesh and placement

- Use GlobeCore's `BodyMesh.Create(polarRatio, lonSegments, latSegments)`. It has texture coordinates
  (u = (lon+180)/360, v = (90−lat)/180, planetocentric latitude, east longitude) and supports flattening.
- SolarSystem3D references GlobeCore. GlobeCore is added as a second submodule (`external/GlobeCore`), built against
  SolarSystem3D's own AstroCore copy through GlobeCore's `AstroCoreRoot` MSBuild property, so the app has one
  AstroCore. If GlobeCore.Earth is referenced for the Blue Marble map, check what else it embeds and how big it is.
- Mesh resolution is the builder's call, measured. 360×180 (about 65,000 vertices) is likely too heavy for many
  bodies at once; one shared mesh per polar ratio is fine.
- A globe is scaled by its equatorial radius × `BodyScale`, with the polar ratio from §5.2. Today's balls use the
  catalog mean radius. Picking and `ViewingDistance` may keep using the mean radius (a difference of under 3%).
- Transform per frame: scale, then the §5.2 orientation matrix, then the scene translation, replacing today's
  scale-and-translate matrix.

### 5.4 Maps and loading

- **Format:** JPEG, equirectangular, east-positive longitude, left edge at −180°, top edge at +90°, 4096×2048
  (Earth may use its existing 8192×4096). Files live in `src/SolarSystem3D.App/Assets/Maps/`.
- **Normalising sources** is the main accuracy risk. Source maps differ in centre longitude (0° or 180°), in
  longitude direction (east or west positive), and in latitude type (planetographic or planetocentric). A preparation
  script in `tools/maps/` (Python) downloads each source, converts it to the format above, and writes the JPEG
  (quality about 85). Raw downloads are not committed. Each map's conversion steps go in `CREDITS.md` (below).
- **Orientation test per map:** at least two well-known features per body, at their Gazetteer coordinates, must fall
  on the right spot of the final map. Examples: the Moon's Mare Crisium; Mars's Olympus Mons; Pluto's Sputnik
  Planitia. The builder chooses the features and checks the coordinates.
- **Loading:** a map is decoded the first time its body's on-screen diameter reaches 24 px. The decode runs off the
  UI thread, and the bitmap is frozen. Until it loads, the body stays a plain ball. To keep memory in check, a map
  decodes at 1024 wide while the globe is under about 400 px, and at full width above that. *(Thresholds: my calls;
  the builder may tune them by measurement.)* A fully decoded 4096×2048 map uses about 32 MB.
- **Lighting:** a `DiffuseMaterial` with the map as an `ImageBrush`, lit by the existing Sun point light and ambient
  light. There is no extra emissive glow, so the night side is as dark as the plain balls' night side is today.

### 5.5 Day/night line

- Drawn when a globe's on-screen diameter is at least **60 px** *(my call; the owner asked for "a minimum size")*.
- It is the curve on the ellipsoid where the surface normal is perpendicular to the direction to the Sun (a geometric
  terminator for a point Sun: no refraction, no twilight band). It is drawn as a thin screen-space line (HelixToolkit
  `LinesVisual3D`), lifted slightly above the surface so it does not flicker. Its colour is a soft gold, distinct from
  the orbit and grid colours.
- On Venus, the line follows the cloud shell when clouds are shown and the surface when the radar map is shown.
- The point light is what shades the night side. The line just marks the boundary.

### 5.6 Feature names

- A new checkbox, **"Feature names (large or key features)"**, in the Labels group. It is off by default *(my call)*.
- **Source:** the USGS Gazetteer of Planetary Nomenclature, which offers per-body Shapefile or KML downloads. The
  prep script turns each into a compact embedded CSV: name, planetocentric latitude, east longitude, diameter in km,
  feature type. Its licence has **not been verified** (data.gov lists it as "public"); verify it before shipping.
- **Which names:** for each body, the largest features by diameter, plus a short hand-picked "key" list (for
  example the Apollo landing sites, Olympus Mons, Valles Marineris, Maxwell Montes, Sputnik Planitia). There are about
  30–60 per body, and the exact lists are the builder's work. *(My calls.)*
- **Bodies with names:** Moon, Mars, Mercury, Venus (radar view only) and Pluto. The Gazetteer has no Earth features,
  so Earth gets continent and ocean names from a short hand-made list with a stated source. Jupiter, Saturn, Uranus
  and Neptune get no names.
- **Display:** names appear when a globe is at least 150 px across. Only features on the hemisphere facing the camera
  are shown, not too close to the edge of the disc. Each gets a small dot at its centre and a label through the
  existing `LabelOverlay`, with larger features placed first. Features on the night side are still shown.

### 5.7 Venus

- **Default:** the ultraviolet cloud map on a shell about 70 km above the surface (cloud tops), spinning retrograde
  once in about 4 days (super-rotation; the builder confirms the period from a cited source). The surface below is
  hidden.
- **With "Feature names" on:** the cloud shell is hidden, and the Magellan radar surface (greyscale) is shown, turned
  by the IAU Venus model (243-day retrograde spin), with names.
- **Cloud map source:** an Akatsuki UVI 365 nm longitude-latitude map from JAXA's DARTS archive. Its licence is listed
  as CC BY 4.0, which still needs confirming. The data is NetCDF or FITS and needs processing in the prep script. The
  cloud pattern is a sample from one date, not the clouds on the simulation date.
- If no usable Akatsuki product can be found or licensed, stop and ask the owner. Do not substitute an artistic map.

### 5.8 On-screen map notes

Each globe can carry a short caption. It shows when that body is focused or selected, in the existing info or status
area *(placement: my call)*. Draft captions *(wording is the builder's draft, checked against the sources)*:

- **Venus clouds:** "Clouds in ultraviolet light (Akatsuki). To the eye Venus looks nearly plain pale yellow. Cloud
  pattern is a sample, not this date's."
- **Venus radar:** "Surface by radar (Magellan), seen through the clouds."
- **Mars:** "Viking mosaic, colour added from low-resolution data."
- **Mercury:** "MESSENGER enhanced colour: differences exaggerated."
- **Jupiter and Saturn:** "Cloud map from <year>. Bands and spots drift, so features will not match this date."
- **Uranus and Neptune:** "Low-resolution Hubble map: real detail is faint."
- **Pluto:** "South of about 30°S was in darkness during the New Horizons flyby and is unmapped."
- **Moon:** "Polar regions (above 70°) in monochrome."

### 5.9 Map sources (from research on 2026-12-08; see §7 for what is unverified)

| Body | Source | Licence | 4096×2048 JPEG (estimate) |
|---|---|---|---|
| Earth | NASA Blue Marble, already in GlobeCore.Earth (8192, 4.4 MB) | Public domain (NASA) | 4.4 MB as is, about 1.2 MB if downsampled |
| Moon | NASA SVS CGI Moon Kit (LROC WAC colour), svs.gsfc.nasa.gov/4720 | Credit NASA SVS; no licence text on page | 1.5–2.5 MB |
| Mars | USGS Viking Colorized MDIM 2.1 | Public domain (from search summary) | 1.5–3 MB |
| Mercury | USGS MESSENGER MDIS enhanced-colour mosaic | Public domain (from search summary) | 1.5–3 MB |
| Venus surface | USGS Magellan C3-MDIR radar mosaic | Public domain (from search summary) | 1–2 MB |
| Venus clouds | Akatsuki UVI (JAXA DARTS) | CC BY 4.0 (listed; confirm) | under 1 MB |
| Jupiter | Hubble OPAL yearly map (archive.stsci.edu/hlsp/opal; 3600×1800) or Cassini PIA07782 (2000) | OPAL CC BY 4.0; Cassini public domain | 1–2 MB |
| Saturn | Cassini ISS global map (PDS, Li et al. 2023) or OPAL | Not verified | about 1 MB |
| Uranus, Neptune | Hubble OPAL | CC BY 4.0 | under 0.5 MB each |
| Pluto | USGS New Horizons global mosaic (PIA21862) | Public domain | 1.5–2.5 MB |
| Sun | Downloaded per date, not shipped (§5.13): SOHO/MDI continuum (1996–2011) and SDO/HMI continuum (2010 on), through Helioviewer | SDO: "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams." SOHO and Helioviewer: not verified | 0 MB in the installer |

`src/SolarSystem3D.App/Assets/Maps/CREDITS.md` records, for each map: source URL, product, date, licence, credit line,
and the conversion steps. The app's About or credits text lists the credit lines. CC BY 4.0 sources require this.

**Size budget:** stage 1 adds at most 12 MB to the installer, and stage 2 at most 15 MB more. If the measured result
is bigger, tell the owner before shipping.

### 5.10 Checking visually

Following the owner's antivirus rule, there are no screen-capture scripts. The app gets a diagnostic option,
`--snapshot <body> <utc> <file.png>`, that renders the scene focused on a body to a PNG through `RenderTargetBitmap`.
GlobeCore's `SnapshotRenderer` may be reused. It is used to check each globe against a reference image, for example a
NASA picture of the same body with a known date and view.

### 5.11 Stages

- **Stage 1** (Earth, Moon, Mars):
  - the AstroCore orientation matrix;
  - the GlobeCore submodule;
  - mesh, loading and lighting;
  - the day/night line;
  - feature names for the Moon and Mars, and continents and oceans for Earth;
  - captions;
  - the snapshot option;
  - the prep script for these three maps.
- **Stage 2:** the remaining AstroCore elements and radii, the remaining maps, Venus's cloud and radar swap, the
  names for Mercury, Venus and Pluto, and the Sun (§5.13): its downloader and cache, flattening and wrapping of the
  pictures, the edge darkening, the fallback and its caption.

Each stage ends with a full test run, snapshots sent to the owner, and the owner's OK before any commit to main is
pushed.

### 5.12 Settled after the builder check

- **A map that can't be sourced or licensed** *(my call)*:
  - First choice: use another real, scientifically based global map of the same body (for example Hubble OPAL for
    Saturn), and record it in `CREDITS.md` and the caption.
  - If there is none: the body stays a plain ball, and the owner is told at the end of the stage. Never substitute an
    artistic map.
  - Venus clouds keep their stop-and-ask rule (§5.7), because the owner chose them specifically.
  - The build needs network access and Python for `tools/maps/`.
- **"Body size ×" (`BodyScale`)** applies to globes exactly as it does to today's balls *(my call; it matches the
  existing slider)*:
  - The Venus cloud shell (×1.0116 of the surface radius, from 70 / 6051.8) and the day/night line's lift are
    fractions of the body's radius, so they hold their place at any scale.
  - Overlap between an exaggerated Moon and Earth is today's behaviour and stays.
  - Saturn's rings already scale with `BodyScale`.
- **The Venus switch is tied to "Feature names"**, exactly as the owner asked (§3). Turning on names for any body
  shows Venus's radar surface.
- **Day/night line against the shading.** WPF lights each vertex, so the shaded edge follows the mesh. The mesh must
  be fine enough that the shaded edge and the drawn line differ by at most about 2° on the globe. Under the
  "no slowdown" anti-goal, the builder measures the mesh needed *(my call)*.
- **Frames:**
  - AstroCore's Moon model is the mean-Earth/polar-axis series, the same frame as the LROC maps.
  - The Earth model (precession plus GMST, no nutation, UTC used for UT1) is accurate to well under 0.1°, which is
    enough for a globe.
  - Neither needs new AstroCore work beyond the matrix.
- **Stage gates:** the build continues on a branch while the owner reviews a stage. Only merging into main and
  pushing wait for the owner's OK.

### 5.13 The Sun (Stage 2; added 2026-12-08)

**What the owner sees.** Zoomed in on the Sun, it shows the real white-light Sun (the visible surface, with that day's
sunspots) for the date and time on the clock, on the side that faced Earth then, turning with the Sun's official
rotation. When no picture exists for that time, the Sun is a plain, evenly bright ball with a correctly darkened edge.
Either way a caption says which it is. There is no day/night line, and "Feature names" shows nothing on the Sun.

**Where the pictures come from** *(research 2026-12-08; see §7 for what is unverified)*:
- **Helioviewer** (api.helioviewer.org), one interface for both spacecraft:
  - SOHO/MDI continuum, source id 7: 1996-05-19 to 2011-01-11. A few images per day.
  - SDO/HMI continuum, source id 18: 2010-12-06 onward. Many per day.
  - `getClosestImage` returns the nearest image's time and the disk geometry (center pixel, scale, solar radius,
    `rotation` 0). `takeScreenshot` with `display=true` and `watermark=false` returns a PNG, which WPF decodes. (Its
    other format, JPEG 2000, does not decode in WPF.) A test call for 1024×1024 returned about 540 KB.
- **No picture exists** before 1996-05-19, or from mid-June to early October 1998 (SOHO lost contact).
- **Backups** if Helioviewer's terms or limits rule it out:
  - SDO's own quick-look JPEGs (`sdo.gsfc.nasa.gov/assets/img/browse/YYYY/MM/DD/YYYYMMDD_HHMMSS_<size>_HMIIF.jpg`,
    every 15 min, 2016 on).
  - SOHO's reprocessed JPEGs (`soho.nascom.nasa.gov/data/REPROCESSING/Completed/YYYY/mdiigr/...`, 1996–2011; and
    `.../hmiigr/...` from 2011).
  - Both have a date stamp burned into the corner, which must be masked, and their disk size varies with the
    Earth–Sun distance, so it must be measured or computed.
- **Credit:** SDO asks for "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams." The SOHO and Helioviewer
  credit lines are still to be found.

**Which picture.**
- The app shows the picture nearest the clock's time, if one exists within **±1 day** *(my call)*.
- The Sun's surface turns with latitude at different rates (about 25 days at the equator, 35 near the poles), but
  the model turns the picture at one rate. A day's drift is under about 1° at mid-latitudes, and sunspots change
  over days, so a picture is not stretched further than that.
- Outside ±1 day, or offline, the plain Sun shows. The caption says why: "no picture for this date", or "offline".

**When to download.**
- A picture is fetched only when the Sun is at least 24 px across, as with the other maps.
- During fast time-lapse there are no downloads: one is made only after the clock has settled for about a second.
- At most one download runs at a time.
- **Measured 2026-12-08** on the owner's connection, four dates, both spacecraft:
  - `getClosestImage`: 0.5–1.0 s.
  - `takeScreenshot` (1024×1024 PNG, 436–538 KB, RGBA): 1.5–1.7 s, of which about 1.1 s is the server building the
    image. A repeat of the same date took the same time: the server does not cache.
  - The two requests do not depend on each other (with a fixed `imageScale` of 2.4″/px, the picture is centered on
    the Sun). So they run at the same time, and a new date takes about **1.7 s**, plus the flattening and wrapping
    on the PC.
  - While a picture downloads, the plain Sun (plan C) shows, with no loading message *(owner, 2026-12-08)*. A cached
    date loads from disk.
- Pictures are cached on disk, beside the app's existing JPL catalog cache. The cache is limited in size (builder's
  call), dropping the least recently used.
- Requests carry only a date and image settings, no personal data. A failed download falls back quietly, with the
  caption saying so; it never shows a message box.

**Turning a picture into a map.**
1. **Geometry:** from the image metadata (disk center, radius) and AstroCore's Sun rotation model, the Earth-facing
   point's heliographic latitude (B0) and longitude (L0) at the picture's time. SOHO sits on the Sun–Earth line, and
   SDO is within about 0.02° of it, so Earth's view is used. The disk is treated as an orthographic view (the Sun spans
   about 0.5° from Earth).
2. **Flattening:** the picture keeps the Sun's darker edge, which would be wrong when seen from another side. Divide
   each picture by its own median brightness at each distance from the disk center. Sunspots are small, so the
   median ignores them.
3. **Wrapping:** reproject onto the globe's equirectangular map, the same format as the other maps (§5.4). Only
   points up to about **75° from the Earth-facing point** are used *(my call)*: closer to the edge the picture is too
   foreshortened. A soft blend runs from there to the plain surface, and the far side is plain.
4. The map is built off the UI thread and frozen, like the other maps.

**Drawing.**
- The Sun is the light source, so its map is an emissive material, not lit by the point light at its center.
- **Edge darkening** depends on where it is viewed from, and WPF has no per-pixel shading. So a camera-facing disk
  with a radial gradient, transparent at the center and darker toward the edge, is drawn just in front of the Sun.
  It follows a standard limb-darkening law for visible light with cited coefficients (the builder picks and cites
  them).
- **Color:** the pictures are brightness only. They are tinted to the app's existing Sun color, and the caption
  says the color is for display.
- `BodyScale` caps the Sun at ×10, as today. The 1.5-radius closest approach also applies.

**Captions** *(draft wording; the builder checks it against the sources)*:
- **Always, as the Sun's map note** *(owner, 2026-12-08)*: "Shows only the side of the Sun that faced Earth; the far
  side is plain."
- With a picture, added to it: "White-light picture from SOHO/MDI (or SDO/HMI), <date time UTC>. Color is for display."
- When there is no picture (none exists, or the download failed; not while one is downloading), added to it: "Plain
  Sun with its edge darkening: no picture for this date" (or "offline", or "before May 1996").
- Map credit: the credit line of the spacecraft whose picture is shown.

**Checks.**
- **North is up:** the pictures report rotation 0, but no page states that solar north is up. The build checks a
  wrapped picture against published sunspot-group positions (NOAA's Solar Region Summary) for at least two dates,
  one per spacecraft, to within about 2° in heliographic latitude and longitude. This also checks B0, L0 and the
  wrapping. If it fails, stop and tell the owner.
- **Core tests** (no network): disk pixel ↔ heliographic latitude and longitude (the disk center maps to B0, L0; the
  limb is 90° away); flattening a synthetic edge-darkened disk gives an even disk; picking a source by date (before
  1996-05-19, the 1998 gap, MDI then HMI, the ±1-day window).
- **Snapshot:** `--snapshot Sun <utc>` for a date with a large sunspot group, compared side by side with the
  source picture.

## 6. Left to the builder

- The exact API shape of the orientation matrix.
- Mesh resolution.
- Load and decode thresholds, within the intent of §5.4.
- The terminator's line width and colour.
- Which features are named, within §5.6.
- Caption wording, within §5.8.
- Whether Earth uses GlobeCore.Earth's 8192 map or a 4096 copy.
- Which reference features and dates the tests use.
- The Sun: the image size requested, cache size and place, the blend width at the 75° edge, the limb-darkening
  coefficients (cited), and the tint.

## 7. Not verified yet (must be settled during the build)

- **USGS sources:** the Mars, Mercury and Venus-radar facts come from search summaries, because the USGS pages
  refused the research fetcher. Licences, resolutions and longitude conventions need checking on the pages
  themselves.
- **Licences:**
  - Moon map: no licence text was found on the page.
  - Gazetteer: licence not verified.
  - Akatsuki: CC BY 4.0 is listed but not confirmed.
  - Saturn map: product, projection and licence not verified.
- **Map frames:** the longitude frame of the Jupiter and Saturn maps against System III.
- **Jupiter's pole:** the pairing of the periodic terms in Jupiter's δ0.
- **Venus clouds:** the cloud-top super-rotation period (about 4 days) needs a cited figure.
- **Size:** all size figures are estimates.
- **The Sun's pictures:**
  - Helioviewer's terms of use, rate limits and credit line, and SOHO's credit line, were not found.
  - Solar north up in the pictures: no page states it (the check is in §5.13).
  - Whether SOHO's 2003 image flip is corrected in the archives.
  - Which SDO quick-look code is the flattened picture: HMIIF is likely, from the page's labels.
  - SOHO's `hmiigr` tree before 2011.
