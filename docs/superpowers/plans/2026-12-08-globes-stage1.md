# Globes, Stage 1 (Earth, Moon, Mars) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Earth, the Moon and Mars become textured globes. Each is turned by its rotation model for the simulation time, lit by the Sun, and has a day/night line, optional feature names and an on-screen map note.

**Architecture:**
- **Pure geometry** (orientation, terminator, feature filtering, load policy) lives in `SolarSystem3D.Core/Globes` and is unit-tested.
- **WPF rendering** lives in a new `GlobeRenderer` that `SceneRenderer` calls. It uses GlobeCore's `BodyMesh` (GlobeCore is added as a submodule).
- **Rotation:** AstroCore gains a body-fixed → ecliptic orientation matrix.
- **Maps:** 4096×2048 JPEGs prepared by a Python script and shipped as WPF resources.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit.Wpf 3.1.2, CommunityToolkit.Mvvm, xUnit; AstroCore and GlobeCore as git submodules; Python 3 with rasterio, Pillow and numpy for map preparation.

**Spec:** `docs/superpowers/specs/2026-12-08-globes-design.md` (approved 2026-12-08). Read it first. §5.12 settles the review questions.

**Stage 2** (Mercury, Venus, Jupiter, Saturn, Uranus, Neptune, Pluto) gets its own plan, written after Stage 1 is reviewed. It reuses the interfaces this plan produces.

## Global Constraints

**Work and git**
- Build on branch `globes-stage1` of `C:\repos\SolarSystem3D`.
- Make AstroCore changes in `C:\repos\AstroCore` on branch `body-orientation`. The submodule fetches them from that local path.
- Push nothing, and merge nothing into main, without the owner's OK.

**Shared libraries (owner's rule, 2026-12-08)**

The owner said: "I need to be alerted to any change to AstroCore or GlobeCore that alters their existing methods in a
way that may affect other apps that use them as dependencies."

The apps that depend on them today:
- AstroCore: GlobeCore, EarthWatch3D, EarthRelief3D, SolarSystem3D.
- GlobeCore: EarthWatch3D, EarthRelief3D, and SolarSystem3D after Task 2.

**An altering change is any change to an existing public or protected type or member:**
- a changed signature;
- a renamed or removed member;
- different results or behaviour, numeric results included;
- a new abstract member on an existing interface or base class;
- a changed default value or exception.

**When a task needs one,** the controller stops before committing it and alerts the owner. The alert says:
- what changes;
- which apps could be affected, and how;
- what was checked;
- a recommendation.

**Purely additive changes** (new types, new members, or new interface members with a default implementation) need no
stop. They are listed in the stage report.

This plan is designed so that it needs **no** altering change. Task 1 is additive only, and GlobeCore is used as it
is.

**Bodies, maps and orientation**
- Globes are given only to bodies with a real global map and a mean diameter ≥ 2,000 km. Stage 1 covers exactly Earth (id `399`), Moon (`301`) and Mars (`499`).
- Map format:
  - JPEG, equirectangular, 4096×2048;
  - east-positive longitude, left edge −180°, top edge +90°, planetocentric latitude;
  - quality about 85;
  - files at `src/SolarSystem3D.App/Assets/Maps/<name>.jpg`.
- Never use an artistic map. If a real map can't be sourced or licensed, the body stays a plain ball and the owner is told at the end of the stage.
- Globes are oriented with AstroCore models only:
  - Earth: `BodyRotations.Earth`;
  - Moon: `BodyRotations.Moon` (mean-Earth/polar-axis frame, the same as the LROC maps);
  - Mars: `BodyRotations.Mars`.
- Light-time is not applied: globes show the simulation instant.

**Size and scale**
- "Body size ×" (`DisplayOptions.BodyScale`) scales globes exactly as it scales today's balls.
- Radii come from `BodyConstants.Radii` (equatorial, polar):
  - Earth 6378.1366 / 6356.7519 km;
  - Moon 1737.4 / 1737.4 km;
  - Mars 3396.19 / 3376.20 km.

**Thresholds** (on-screen globe diameter in px)
- Load the map at 24.
- Decode at full width at 400; below that, decode at 1024 wide.
- Draw the day/night line at 60.
- Show feature names at 150.

**Day/night line**
- Geometric terminator on the ellipsoid.
- Colour `#E6C36A`.
- Lifted by a factor of 1.003 of the radius.
- The shaded edge must lie within about 2° of the drawn line.

**Lighting:** a `DiffuseMaterial` with an `ImageBrush`, and no emissive material. The existing ambient light (36,36,44) and the Sun point light are unchanged.

**Feature names**
- Checkbox label "Feature names (large or key features)", in the Labels group, off by default.
- At most 40 labels per globe.
- Key features first, then larger diameter first.
- Only features facing the camera with cos > 0.2.

**Map notes:** shown as info rows for the selected body: "Surface map" (the caption) and "Map credit" (the credit line).

**Other rules**
- No sound anywhere (owner's rule).
- No screen-capture scripts (owner's antivirus rule). Visual checks use the app's own `--snapshot` option only.
- Installer budget: Stage 1 adds at most 12 MB. If it adds more, stop and tell the owner.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Dates at the clock's limits** (1000-01-01 and 3000-12-31): the orientation matrices stay orthonormal and the globes don't flip or blow up. Test in Task 1.
2. **"Body size ×" at 1 and at the slider maximum:** the globe, its day/night line and its feature dots stay on the same surface. Test in Task 3, through `GlobeGeometry.ModelMatrix`.
3. **A map that fails to decode or is missing:** the body stays a plain coloured ball. Nothing crashes, and the map is not retried every frame. Test in Task 5, through `MapLoadPolicy`.
4. **Changing focus or zoom while a map is still decoding:** the finished bitmap goes to the right body, and a second decode of the same width is not started. Test in Task 5.
5. **Time-lapse running while a globe fills the screen:** frame time stays close to today's. Measured in Task 9.

---

### Task 1: AstroCore orientation matrix

**Files:**
- Modify: `C:\repos\AstroCore\src\AstroCore\Astronomy\Matrix3d.cs`, adding `Transpose()`
- Modify: `C:\repos\AstroCore\src\AstroCore\Bodies\IBodyRotation.cs`, adding one default interface member

`IauRotationModel.cs` and `EarthRotationModel.cs` are **not** modified. `ToBodyFixed` stays exactly as it is, so no
existing result can change (see Shared libraries).
- Test: `C:\repos\AstroCore\tests\...\BodyRotationTests.cs` (the existing file)

**Interfaces:**
- Produces: `Matrix3d IBodyRotation.BodyFixedToEcliptic(DateTime utc)`. This is the rotation taking body-fixed vectors (+X to 0°N 0°E, +Z to the north pole) to the J2000 mean ecliptic. `ToBodyFixed(v, utc)` must equal `GeoPosition.FromVector(BodyFixedToEcliptic(utc).Transpose() * v)`.
- Produces: `Matrix3d Matrix3d.Transpose()`.

- [ ] **Step 1: Write the failing tests.** In `BodyRotationTests`:
  - `BodyFixedToEcliptic_InvertsToBodyFixed`: for Earth, Moon and Mars, at 2026-12-08T00:00Z, 1000-01-01 and 3000-12-31, and for 20 fixed pseudo-random directions, check that `ToBodyFixed(v)` equals `FromVector(Mᵀ·v)` to within 1e-9°.
  - `BodyFixedToEcliptic_IsProperRotation`: at the same dates, Mᵀ·M = I to within 1e-12 and det M = +1 to within 1e-12.
  - `EarthPoleAtJ2000`: at 2000-01-01T11:58:56Z, M·(0,0,1) equals (0, sin ε, cos ε) with ε = `Frames.ObliquityJ2000`, to within 0.01°.
- [ ] **Step 2: Run the tests and confirm they fail to compile.**
  - Run: `dotnet test C:\repos\AstroCore --filter BodyRotationTests`
  - Expected: a compile error, because `BodyFixedToEcliptic` is not defined.
- [ ] **Step 3: Implement** `BodyFixedToEcliptic` as a default interface member on `IBodyRotation`, built from
  `ToBodyFixed` alone.
  - The columns of M_bf←ecl are `ToBodyFixed(e).ToUnitVector()` for the ecliptic axes e = (1,0,0), (0,1,0) and
    (0,0,1). Return `Matrix3d.FromColumns(...)` of those three vectors, transposed.
  - This works for every implementer, and existing ones need no change.
  - Add a one-line XML doc explaining the construction.
- [ ] **Step 3b: Check it is additive.** Run `git -C C:\repos\AstroCore diff --stat`.
  - Expected: changes only in `Matrix3d.cs`, `IBodyRotation.cs` and the tests.
  - If anything else changed, stop and alert the owner (see Shared libraries).
- [ ] **Step 4: Run the full AstroCore test suite.**
  - Run: `dotnet test C:\repos\AstroCore`
  - Expected: all tests pass, including the existing `HorizonsSubPointTests`.
- [ ] **Step 5: Commit in AstroCore** on branch `body-orientation`, with the message "Add body-fixed to ecliptic orientation matrix".
- [ ] **Step 6: Point SolarSystem3D's submodule at the new commit.**
  - Run `git -C external/AstroCore fetch C:\repos\AstroCore body-orientation`, then check out that commit.
  - Run `dotnet build` and `dotnet test` in `C:\repos\SolarSystem3D`.
  - Expected: 0 warnings, and all tests pass. The network `DownloadTests` may be skipped or fail offline; record which.
  - Commit on `globes-stage1` with the message "Update AstroCore (body orientation matrix)". This also commits the spec and this plan.

### Task 2: GlobeCore submodule and build wiring

**Files:**
- Modify: `.gitmodules`
- Create: `external/GlobeCore`, a submodule at GlobeCore commit `419912b`, with URL `../GlobeCore`
- Modify: `Directory.Build.props`
- Modify: `src/SolarSystem3D.App/SolarSystem3D.App.csproj`
- Modify: `SolarSystem3D.sln`

**Interfaces:**
- Produces: the App can use `GlobeCore.Wpf.Viewport.BodyMesh.Create(double polarRatio, int lonSegments, int latSegments)` and `GlobeCore.Wpf.SnapshotRenderer.SavePng(Window, string)`.

- [ ] **Step 1:** Add the submodule. In `Directory.Build.props`, set `<AstroCoreRoot>$(MSBuildThisFileDirectory)external\AstroCore\</AstroCoreRoot>` unconditionally, so GlobeCore builds against SolarSystem3D's AstroCore copy. GlobeCore's own `Directory.Build.props` imports the parent first; read it to confirm.
- [ ] **Step 2:** Add `<ProjectReference Include="..\..\external\GlobeCore\src\GlobeCore.Wpf\GlobeCore.Wpf.csproj" />` to the App. Do **not** reference `GlobeCore.Earth`: it embeds about 10 MB of data the app doesn't need.
- [ ] **Step 3: Verify that only one AstroCore is built.**
  - Run: `dotnet build -v:n | Select-String AstroCore.csproj`
  - Expected: every line names `external\AstroCore\src\AstroCore\AstroCore.csproj` under SolarSystem3D, never `external\GlobeCore\external\AstroCore`.
  - The build has 0 warnings and the tests pass.
- [ ] **Step 4: Commit** with the message "Add GlobeCore submodule for globe meshes".

### Task 3: Globe catalog and geometry (Core)

**Files:**
- Create: `src/SolarSystem3D.Core/Globes/GlobeSpec.cs`, `GlobeCatalog.cs`, `GlobeGeometry.cs`
- Test: `tests/SolarSystem3D.Tests/GlobeGeometryTests.cs`

**Interfaces:**
- Consumes: `IBodyRotation.BodyFixedToEcliptic` (Task 1); `BodyConstants.Radii`.
- Produces:
  - `public sealed record GlobeSpec(string BodyId, string Name, string MapFile, IBodyRotation Rotation, double EquatorialKm, double PolarKm, string Caption, string Credit, string? FeatureFile)`, with `double PolarRatio => PolarKm / EquatorialKm`.
  - `public static class GlobeCatalog`, with:
    - `const double MinDiameterKm = 2000`;
    - `IReadOnlyList<GlobeSpec> All`;
    - `bool TryGet(string bodyId, out GlobeSpec spec)`.
  - `public static class GlobeGeometry`, with:
    - `double[] ModelMatrix(GlobeSpec s, Matrix3d bodyToEcliptic, double bodyScale, Vector3d scenePosition)`: 16 values in WPF `Matrix3D` constructor order (row-vector convention, M11..M44). It applies, in order: scale (r, r, r·PolarRatio), the rotation, then the translation. Here r = EquatorialKm / AuKm × bodyScale, where `bodyScale` is `DisplayOptions.BodyScale`.
    - `Vector3d SurfacePoint(GlobeSpec s, double latDeg, double lonEastDeg)`: a unit-equatorial body-fixed point, using GlobeCore's `Ellipsoid.ModelPoint` convention (planetocentric latitude).
    - `IReadOnlyList<Vector3d> Terminator(Vector3d sunDirBodyFixed, double polarRatio, int count, double lift)`.
  - Stage 1 catalog values:

| BodyId | Name | MapFile | FeatureFile | Caption | Credit |
|---|---|---|---|---|---|
| 399 | Earth | earth.jpg | earth.tsv | "NASA Blue Marble: a cloud-free composite of one month's satellite images." | "NASA Earth Observatory (Blue Marble Next Generation)" |
| 301 | Moon | moon.jpg | moon.tsv | "LRO colour mosaic. Polar regions (above 70°) in monochrome." | "NASA's Scientific Visualization Studio (CGI Moon Kit, LROC WAC)" |
| 499 | Mars | mars.jpg | mars.tsv | "Viking mosaic, colour added from low-resolution data." | "USGS Astrogeology (Viking MDIM 2.1 colorized)" |

  If Task 4 finds a different product or credit line, update this table and `CREDITS.md` together.

**Terminator algorithm** (the spec doesn't spell it out):
- The ellipsoid is x² + y² + (z/b)² = 1, with b the polar ratio.
- Let s′ = (sₓ, s_y, s_z / b), normalised.
- Take the great circle of unit vectors u ⊥ s′, at `count` evenly spaced angles.
- Map each to p = (uₓ, u_y, b·u_z) × lift.
- The surface normal at p is ∝ (uₓ, u_y, u_z / b), which is ⊥ s.

- [ ] **Step 1: Write the failing tests.**
  - `Catalog_Stage1Bodies`: `All` has exactly 399, 301 and 499; each has 2 × mean radius ≥ `MinDiameterKm`; the radii equal `BodyConstants.Radii` of "earth", "moon" and "mars".
  - `ModelMatrix_MapsBodyFixedAxes`: with a known rotation (use `BodyRotations.Mars.BodyFixedToEcliptic` at 2026-12-08), scale 1 and 50, and position (1, 2, 3):
    - body-fixed (1,0,0) maps to position + r·M·(1,0,0);
    - (0,0,1) maps to position + r·b·M·(0,0,1);
    - tolerance 1e-12 relative.
  - `Terminator_PointsOnEllipsoidAndPerpendicularToSun`, for b = 1 and b = 0.9935, and several sun directions including ±Z:
    - each of 180 points satisfies x² + y² + (z/b)² = lift² to within 1e-9;
    - each normal · s is within 1e-9;
    - for b = 1 and s = +X, every x is within 1e-12 of 0.
  - `SurfacePoint_EquatorAndPole`: (0, 0) gives (1, 0, 0); (90, any) gives (0, 0, b); (0, 90) gives (0, 1, 0).
- [ ] **Step 2: Run the tests and confirm they fail.**
  - Run: `dotnet test --filter GlobeGeometryTests`
  - Expected: a compile error.
- [ ] **Step 3: Implement the three files.** `AuKm` is the constant the App already uses; move or reuse it, don't redefine it.
- [ ] **Step 4: Run the tests and confirm they pass.** Then run the full suite: all pass.
- [ ] **Step 5: Commit** with the message "Add globe catalog and geometry".

### Task 4: Map and feature-name preparation

**Files:**
- Create: `tools/maps/prepare_maps.py`, `tools/maps/check_maps.py`, `tools/maps/prepare_features.py`, `tools/maps/requirements.txt`, `tools/maps/README.md`
- Create: `src/SolarSystem3D.App/Assets/Maps/earth.jpg`, `moon.jpg`, `mars.jpg`, `CREDITS.md`
- Create: `src/SolarSystem3D.Core/Data/Embedded/Features/earth.tsv`, `moon.tsv`, `mars.tsv`
- Modify: `tools/README.md`

**Interfaces:**
- Produces: the map files named in the Task 3 table.
- Produces: feature files, tab-separated, UTF-8, with header `name	lat	lon_east	diameter_km	type	key`.
  - Planetocentric latitude, east longitude in (−180, 180].
  - `key` is 1 or 0.
  - Names must not contain tabs.

**Sources**

| Map | Source | How to fetch |
|---|---|---|
| Earth | `C:\repos\GlobeCore\src\GlobeCore.Earth\Assets\bluemarble-8192.jpg` | Resample to 4096×2048. |
| Moon | NASA SVS 4720, the 4096×2048 colour TIFF (`lroc_color_poles_4k.tif` or as listed) | Use the 2019 version if it is the smaller download. Confirm on the page. |
| Mars | USGS Viking MDIM 2.1 colorized global mosaic | Read it through rasterio with `/vsicurl/` at an overview level, so the 12 GB file is never downloaded whole. If no overview or cloud-optimised copy exists, find a USGS-published lower-resolution version of the same mosaic and record which. |

For every source, open its page itself (not a search summary) and record in `CREDITS.md`:
- URL and product name;
- date;
- licence or usage terms, quoted;
- credit line;
- the source's longitude centre and direction, and latitude type;
- the exact conversion steps.

If a licence forbids redistribution, or no terms can be found, stop work on that body. It stays a plain ball (Global Constraints); note it for the owner.

**Feature names**
- Moon and Mars come from the USGS Gazetteer per-body shapefile. Read it with `pyshp`.
  - Use only features with status "Adopted by IAU".
  - Convert longitudes to east-positive planetocentric. Read the Gazetteer's field notes for each body's system.
  - Take the 30 largest by diameter, plus key features with `key=1`:
    - Moon: Mare Tranquillitatis, Mare Imbrium, Tycho, Copernicus, Mare Crisium, Oceanus Procellarum, and the Apollo 11–17 landing sites. The Apollo sites come from the Gazetteer's landing-site names where they exist; otherwise from NASA's published coordinates, with the source cited.
    - Mars: Olympus Mons, Valles Marineris, Hellas Planitia, Tharsis Montes, Syrtis Major Planum, Utopia Planitia, Gale (crater), Jezero (crater).
  - Confirm and quote the Gazetteer's licence or terms in `CREDITS.md`.
- Earth: a hand-written list of the 7 continents and 5 oceans, `key=1`.
  - Coordinates come from Natural Earth 1:110m label points (public domain). Cite them in `CREDITS.md`.
  - `diameter_km` is an approximate extent, used only for ordering.

- [ ] **Step 1:** Write `check_maps.py`. It asserts each map is 4096×2048, then checks orientation by mean luminance in a 2°-radius box. A mirrored map or one offset by 180° fails every pair:
  - Earth: Sahara (23N, 13E) brighter than the Pacific (0N, −150E) by at least 1.5×. Australia (−25, 134) brighter than the Indian Ocean (−25, 80).
  - Moon: Mare Crisium (17.0N, 59.1E) darker than far-side highland (−10, 150) by at least 1.25×. Mare Imbrium (32.8N, −15.6E) darker than highland (−30, 10).
  - Mars: Syrtis Major (8.4N, 69.5E) darker than Arabia Terra (21N, 6E). Acidalia Planitia (46.7N, −22E) darker than Tharsis (0, −112E).
- [ ] **Step 2:** Run `python tools/maps/check_maps.py`. Expected: it fails, because the maps don't exist yet.
- [ ] **Step 3:** Write `prepare_maps.py`. It downloads into a git-ignored `tools/maps/.cache/`, then converts and writes the JPEGs. It must turn a source centred on 180° or running west-positive into the format above, using the source's documented convention, never guesswork.
- [ ] **Step 4:** Run the preparation script, then `check_maps.py`. Expected: all checks pass, and the three JPEGs total at most 8 MB.
- [ ] **Step 5:** Write and run `prepare_features.py`. Expected: three TSVs, each with at least 12 rows and every `key` feature present. Add `<EmbeddedResource Include="Data\Embedded\Features\*.tsv" />` to the Core csproj.
- [ ] **Step 6: Commit** with the message "Add Earth, Moon and Mars maps and feature names". Include `CREDITS.md` and the tools, but not `.cache`.

### Task 5: Feature filtering and map-load policy (Core)

**Files:**
- Create: `src/SolarSystem3D.Core/Globes/FeatureName.cs`, `FeatureNames.cs`, `MapLoadPolicy.cs`, `GlobeThresholds.cs`
- Test: `tests/SolarSystem3D.Tests/FeatureNamesTests.cs`, `MapLoadPolicyTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record FeatureName(string Name, double LatDeg, double LonEastDeg, double DiameterKm, string Type, bool Key)`.
  - `public static class FeatureNames`, with:
    - `IReadOnlyList<FeatureName> Load(string featureFile)`: reads the embedded TSV, and returns an empty list for null or missing.
    - `IReadOnlyList<FeatureName> Facing(IReadOnlyList<FeatureName> all, Vector3d cameraDirBodyFixed, int max = 40, double minCos = 0.2)`: keeps features whose surface direction · camera direction (both unit) is > `minCos`; orders key first, then `DiameterKm` descending; takes `max`.
  - `public static class GlobeThresholds`, with:
    - `LoadPx = 24`;
    - `FullResPx = 400`;
    - `TerminatorPx = 60`;
    - `NamesPx = 150`;
    - `PreviewWidth = 1024`.
  - `public sealed class MapLoadPolicy`. One instance per globe:
    - `enum State { NotLoaded, Loading, Loaded, Failed }`;
    - `int LoadedWidth`;
    - `int? NextRequest(double diameterPx, int fullWidth)`: returns the width to start decoding now, or null;
    - `void Completed(int width)`;
    - `void Failed()`.
  - Rules:
    - Below `LoadPx`, no request.
    - From `LoadPx` up to `FullResPx`, request `PreviewWidth` once.
    - At `FullResPx` and above, request `fullWidth` once.
    - Never re-request a width already loaded or loading. Never downgrade.
    - After `Failed()`, never request again.

- [ ] **Step 1: Write the failing tests.**
  - `Facing_FiltersAndOrders`:
    - A feature at the sub-camera point is included.
    - One at 84° from it (cos 0.10) is excluded.
    - One on the far side is excluded.
    - A key feature is ordered before a larger non-key one.
    - `max` is honoured.
  - `Load_ReadsEmbeddedMoon`: has Mare Crisium at lat 17.0 ± 0.5, lon 59.1 ± 0.5. Returns empty for `null`.
  - `Policy_UpgradeOnly`: 23 px gives null; 24 gives 1024; 24 again while loading gives null; after `Completed(1024)`, 399 gives null; 400 gives 4096; after `Completed(4096)`, 50 gives null.
  - `Policy_FailedNeverRetries`: after `Failed()`, 1000 px gives null.
- [ ] **Step 2: Run the tests.** Expected: they fail to compile.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the full suite.** Expected: all pass.
- [ ] **Step 5: Commit** with the message "Add feature-name filtering and map-load policy".

### Task 6: GlobeRenderer: textured, oriented globes

**Files:**
- Create: `src/SolarSystem3D.App/Rendering/GlobeRenderer.cs`
- Modify: `src/SolarSystem3D.App/Rendering/SceneRenderer.cs` (`Rebuild` at line 141 onwards; `UpdateWorld` sphere loop at lines 192–199; `UpdateView`)
- Modify: `src/SolarSystem3D.App/Controllers/SceneController.cs`, at each `_system.Update(_vm.Clock.JulianDateTT)` (lines 68, 121, 189)
- Modify: `src/SolarSystem3D.App/SolarSystem3D.App.csproj`, adding `<Resource Include="Assets\Maps\*.jpg" />`

**Interfaces:**
- Consumes: `GlobeCatalog`, `GlobeGeometry`, `MapLoadPolicy`, `GlobeThresholds` (Tasks 3 and 5); `BodyMesh.Create` (Task 2).
- Produces:
  - `SceneRenderer.SimulationUtc { get; set; }` (`DateTime`), which `SceneController` sets beside every `_system.Update(...)`.
  - `GlobeRenderer`, with:
    - `void Attach(CelestialBody body, GeometryModel3D model, GlobeSpec spec)`;
    - `void UpdateWorld(DateTime utc, double bodyScale, Func<CelestialBody, Point3D> toScene)`: sets each globe's transform;
    - `void UpdateView(Projector proj)`: starts loads by on-screen size;
    - `Task WhenIdle()`: completes when no decode is running;
    - `Matrix3d? OrientationOf(CelestialBody body)`: the last matrix used.

**Behaviour**
- In `Rebuild`, a major body with a `GlobeSpec` keeps its `_spheres` model and is attached to the `GlobeRenderer`. Its transform comes from `GlobeGeometry.ModelMatrix` (scale `BodyScale`, as Task 3), not from the plain scale matrix.
- Until a map loads, it keeps its plain geometry and material.
- When a map loads, it swaps to a shared `BodyMesh` (one mesh per polar ratio; start at `lonSegments = 180`, `latSegments = 90`) and to `DiffuseMaterial(new ImageBrush(bitmap))`, frozen.
- **Decoding:**
  - `BitmapImage` from `pack://application:,,,/Assets/Maps/<file>`, with `DecodePixelWidth` set for preview loads and `CacheOption = OnLoad`.
  - It runs on a background task and is frozen, then applied on the UI thread to the model attached at request time.
  - Any exception calls `MapLoadPolicy.Failed()` and writes a `Debug.WriteLine`. The ball stays plain.
- **Diameter in px:** `proj.PixelSize(2 × r, scenePos)`, the same helper the moons' level-of-detail code uses.
- Picking, `ViewingDistance`, labels and markers are unchanged.

- [ ] **Step 1:** Implement `GlobeRenderer` and wire it into `SceneRenderer` and `SceneController` as described.
- [ ] **Step 2: Build.**
  - Run: `dotnet build`
  - Expected: 0 warnings. The tests still pass.
- [ ] **Step 3: Commit** with the message "Draw Earth, Moon and Mars as textured, oriented globes". The visual check happens in Task 9, because it needs `--snapshot`.

### Task 7: Day/night line and feature names

**Files:**
- Modify: `src/SolarSystem3D.App/Rendering/GlobeRenderer.cs`, `SceneRenderer.cs` (the `UpdateView` label pass), `DisplayOptions.cs`, `Palette.cs`
- Modify: `src/SolarSystem3D.App/MainWindow.xaml`, adding the checkbox after "Comets (closest to the Sun)" (about line 152)

**Interfaces:**
- Consumes: `GlobeGeometry.Terminator`, `GlobeGeometry.SurfacePoint`, `FeatureNames.Facing`, `GlobeThresholds`.
- Produces:
  - `DisplayOptions.LabelFeatures` (bool, default false);
  - `Palette.Terminator = #E6C36A`;
  - `Palette.FeatureLabel = #B8C4D6` (my call: a pale grey-blue, distinct from the moon labels; the builder may adjust for contrast).

**Day/night line**
- One `LinesVisual3D` per globe, thickness 1.2, 180 points as consecutive segment pairs.
- Shown only when the globe's diameter is at least `TerminatorPx`.
- Sun direction in body-fixed coordinates = Mᵀ · (Sun.Position − body.Position).
- The points are transformed by the globe's `ModelMatrix`, so the line follows `BodyScale`.
- Recompute it when the time, origin or scale changes and the line is visible.

**Feature names**
- When `LabelFeatures` is on and a globe is at least `NamesPx` across:
  - camera direction in body-fixed coordinates = Mᵀ · (eye − bodyScenePos);
  - run `Facing(...)`;
  - each label goes at the projected surface point through `LabelOverlay.TryAdd(name, point, Palette.FeatureLabel, force: false, fontSize: 11)`;
  - a dot is drawn for each label actually placed, in one shared `PointsVisual3D` (size 3).
- Planet and moon labels are added first, so they keep priority.

- [ ] **Step 1:** Implement both.
- [ ] **Step 2: Build.** Expected: 0 warnings. The tests pass.
- [ ] **Step 3: Commit** with the message "Add day/night line and feature names on globes".

### Task 8: Map notes in the info panel, and credits

**Files:**
- Modify: `src/SolarSystem3D.App/ViewModels/MainViewModel.cs` (the info-row builder at about line 244)
- Modify: `README.md`, adding a "Map credits" section that points to `src/SolarSystem3D.App/Assets/Maps/CREDITS.md`
- Test: `tests/SolarSystem3D.Tests/GlobeGeometryTests.cs`, adding `Catalog_CaptionsAndCredits`

**What to build:** for a selected body with a `GlobeSpec`, append the info rows `("Surface map", spec.Caption)` and `("Map credit", spec.Credit)` after "Mean radius".

- [ ] **Step 1: Write the test.** Each Stage 1 spec has a non-empty `Caption` and `Credit`, and its `MapFile` matches an entry named in `CREDITS.md` (read the file from the repo path).
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Run the tests.** Expected: all pass.
- [ ] **Step 4: Commit** with the message "Show map notes and credits for globes".

### Task 9: `--snapshot`, visual check, performance and size

**Files:**
- Modify: `src/SolarSystem3D.App/App.xaml.cs`, `MainWindow.xaml.cs`, `Controllers/SceneController.cs`
- Create: `src/SolarSystem3D.Core/Diagnostics/SnapshotOptions.cs` (argument parsing; in Core so the `net10.0` tests can reach it)
- Test: `tests/SolarSystem3D.Tests/SnapshotOptionsTests.cs`

**Interfaces:**
- Produces: `SolarSystem3D.exe --snapshot <body> <utcIso> <out.png> [--from-earth | --from-sun] [--names] [--no-globes] [--bench]`.
  1. Load, set the clock to `utcIso`, and pause.
  2. Focus `body`. Place the camera so the globe is about 70% of the window height. With `--from-earth`, look along the Earth→body direction, so the Moon shows its real libration. With `--from-sun`, look along the Sun→body direction, so the day side faces the camera.
  3. Wait for `GlobeRenderer.WhenIdle()`, render two frames, and save with `SnapshotRenderer.SavePng(window, out.png)`.
  4. Exit with code 0, or 1 on any error, writing the message to `<out.png>.txt`.
  - `--names` turns on `LabelFeatures`. `--no-globes` skips `GlobeRenderer.Attach`, as a performance baseline.
  - `--bench` steps the clock 200 times by 0.01 day, times `UpdateWorld + UpdateView`, and writes the mean and maximum milliseconds to `<out.png>.txt`.

- [ ] **Step 1: Write parser tests.** These cover a valid argument set, a missing argument (an error), an unparseable date (an error), and the flags.
- [ ] **Step 2: Implement.** Run the tests: all pass.
- [ ] **Step 3: Take snapshots** with `dotnet run --project src/SolarSystem3D.App -c Release -- --snapshot ...` into `C:\repos\SolarSystem3D\private\snapshots\stage1\`. `private/` is git-excluded through `.git/info/exclude`; add that line if it is missing.
  - Earth `--from-sun`: 2026-06-21T12:00Z. Africa and Europe should face the camera.
  - Moon `--from-earth --names`: 2026-12-24T00:00Z.
  - Mars `--names`: 2026-12-08T00:00Z.
  - The Moon at full size with `--names`, for label placement.
  - Run them one after another, not in a fast loop (owner's antivirus note).
- [ ] **Step 4: Compare against references.**
  - Moon: NASA SVS "Moon Phase and Libration" for the same hour. The visible maria and the lit fraction must match.
  - Earth: the centre of the day side must match the sub-solar point from AstroCore's `SubPoints` for that instant (latitude about +23.4°).
  - Mars: check the sub-solar longitude against AstroCore's `BodySubPoints.SubSolarPoint`.
  - On each snapshot, check that the day/night line lies within about 2° of the shaded edge. If it doesn't, raise the mesh segments (Task 6) and record the value used.
- [ ] **Step 5: Benchmark** Earth at full screen, with and without `--no-globes`. Acceptance: with globes, mean ≤ 1.2× the baseline, and the maximum stays under 16 ms. Otherwise lower the mesh segments (staying within the 2° rule) or cache the terminator, then re-measure.
- [ ] **Step 6: Measure size.** Run `dotnet publish src/SolarSystem3D.App -c Release -r win-x64 --self-contained true -o <scratch>`, before (main) and after. Compare the total size of the zipped folders. Acceptance: at most 12 MB more.
- [ ] **Step 7: Commit** with the message "Add --snapshot diagnostic for globe checks". Snapshots stay in `private/` and are sent to the owner.

---

## Execution notes for the controller

- **Ending Stage 1:**
  - The full test suite passes.
  - The snapshots are sent to the owner (Moon, Earth, Mars, the names view).
  - The owner gets the size and benchmark numbers, and a list of every unverified item or substitution, as in spec §7.
  - Merging into main and pushing (AstroCore's `body-orientation` branch first, then SolarSystem3D) wait for the owner's OK.
- **If `C:\repos\AstroCore`** isn't at `81cdb28`, or has local changes, stop and report before Task 1.
