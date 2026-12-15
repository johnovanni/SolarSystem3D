# Missions Stage 1: Precise Planets Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The eight planets, Pluto and the Moon sit where JPL says they were, 1950 to 2050, so later stages can draw real spacecraft paths.

**Architecture:** A Python tool fetches positions from JPL Horizons and fits them with short polynomial pieces (Chebyshev). A new library in the AstroCore repo, `AstroCore.Ephemeris`, carries the fitted data and offers it through the existing `IOrbitModel` interface, blending to today's formulas outside 1950 to 2050. SolarSystem3D wraps its ten existing orbit models with it.

**Tech Stack:** C# / .NET 10, xUnit, WPF (app only). Python 3.13 with numpy 2.5.5 for the data tool only.

**Spec:** `C:\repos\SolarSystem3D\docs\superpowers\specs\2026-12-15-spacecraft-missions-design.md` (this plan covers §6.1 and stage 1 of §7)

## Global Constraints

- Repos: `C:\repos\AstroCore` (tasks 1 and 2) and `C:\repos\SolarSystem3D` (tasks 3 and 4). Work on a local branch `precise-planets` in each. Commit locally; **never push, merge or tag** without the owner's OK.
- **Nothing that exists in AstroCore changes**: no edits under `src/AstroCore/`. Every existing AstroCore test passes unedited. If a change there seems needed, stop and tell the owner.
- GlobeCore, EarthWatch3D and EarthRelief3D are not touched.
- Positions are centers of the bodies, not of planet-and-moon systems: AU, J2000 ecliptic, TT Julian dates (used as TDB), Sun-centered; the Moon is Earth-centered.
- Accuracy against Horizons, on at least 20 dates per body not used to make the data: within 100 km (Pluto 1,000 km). The measured fit is under 10 km, so the tests use **20 km for every body**.
- The whole missions project may add at most 20 MB to the installer. This stage measured about 3.1 MB of data.
- The app works offline. The data tool is the only thing that uses the network.
- US spelling in all visible text. No screen-capture scripts: pictures come from the app's own `--snapshot`.
- Commit messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Measured before planning (2026-12-15)

Fitted to Horizons data for 1949-01-01 to 2051-01-01 (TDB). Use these piece lengths and degrees.

| Body | Horizons target / center | Sample step | Piece, days | Degree | Max error |
|---|---|---|---|---|---|
| Mercury | 199 / 10 | 6 h | 32 | 15 | 5.1 km |
| Venus | 299 / 10 | 12 h | 64 | 8 | 6.2 km |
| Earth | 399 / 10 | 12 h | 32 | 12 | 7.2 km |
| Moon | 301 / 399 | 6 h | 16 | 13 | 0.6 km |
| Mars | 499 / 10 | 12 h | 64 | 6 | 8.1 km |
| Jupiter | 599 / 10 | 3 h | 8 | 16 | 8.1 km |
| Saturn | 699 / 10 | 12 h | 64 | 18 | 8.9 km |
| Uranus | 799 / 10 | 12 h | 32 | 14 | 8.7 km |
| Neptune | 899 / 10 | 12 h | 16 | 12 | 6.2 km |
| Pluto | 999 / 10 | 3 h | 32 | 23 | 4.4 km |

Jupiter and Pluto need 3-hour samples because their moons swing them around within days.

Today's formulas, same period, about every 100 days. These go in the README:

| Body | Typical error | Worst error |
|---|---|---|
| Mercury | 1,500 km | 6,400 km |
| Venus | 5,700 km | 14,600 km |
| Mars | 26,000 km | 95,000 km |
| Jupiter | 666,000 km | 1,861,000 km |
| Saturn | 2,661,000 km | 3,963,000 km |
| Uranus | 956,000 km | 1,663,000 km |
| Neptune | 828,000 km | 1,606,000 km |
| Pluto | 837,000 km | 1,394,000 km |

## Review Focus

1. **Crossing the ends of the data** (late 1949, 2050, 2051): planets must glide to the old formulas, with no jump. Pinned in Task 2.
2. **Dates far outside** (1000 AD, 3000 AD): exactly today's behavior, no exception. Pinned in Task 2.
3. **Orbit lines of Uranus, Neptune and Pluto**: one trip around takes longer than the data covers, so the line runs through both models. It must have no visible kink. Pinned in Task 3.
4. **Moons staying with their planets**: Galilean moons, Titan and the Moon must keep the same distance from their planet as before. Pinned in Task 3.
5. **Damaged or missing data**: a clear error naming the file, never silently wrong positions. Pinned in Task 2.

---

### Task 1: The data tool and its files (AstroCore)

**Files:**
- Create: `tools/ephemeris/build_ephemeris.py`, `tools/ephemeris/requirements.txt` (`numpy==2.5.5`), `tools/ephemeris/README.md`
- Create (written by the tool): `src/AstroCore.Ephemeris/Data/planets-1949-2051.eph`
- Create (written by the tool): `tests/AstroCore.Tests/Data/horizons-positions.json`
- Modify: `.gitignore` (add `tools/ephemeris/.cache/`)

**Interfaces:**
- Produces the binary format Task 2 reads, little-endian:
  - header: 8 ASCII bytes `ACEPH001`; int32 body count (10)
  - per body, in the table's order: int32 id (199, 299, 399, 301, 499, 599, 699, 799, 899, 999); int32 center id (10 or 399); float64 start JD (2432917.5); float64 piece length in days; int32 piece count; int32 degree
  - then per body, per piece, per axis x, y, z: one float64 (coefficient 0) and `degree` float32 (coefficients 1 to degree), all in km
  - last 32 bytes: SHA-256 of everything before them
- Within a piece, time runs from −1 at its start to +1 at its end. The last piece may reach past 2051-01-01 only if real samples cover it; fetch up to 2051-04-01 so that every piece is complete.
- Produces `horizons-positions.json`: `{ "source", "fetchedUtc", "rows": [ { "id", "center", "jdTdb", "xKm", "yKm", "zKm" } ] }`

- [ ] **Step 1: Write the tool.** Commands: `fetch`, `fit`, `reference`, `check`. Horizons API `https://ssd.jpl.nasa.gov/api/horizons.api`, `EPHEM_TYPE=VECTORS`, `VEC_TABLE=1`, `REF_PLANE=ECLIPTIC`, `OUT_UNITS=KM-S`, `CSV_FORMAT=YES`. At most 60,000 rows per request, one at a time, 1 s apart, cached in `tools/ephemeris/.cache/`. User agent `AstroCore-tools`, no personal details. Fit by least squares on every second sample; measure the error on all samples, after rounding to float32.
- [ ] **Step 2: Write the reference dates.** 24 dates per body from a fixed random seed across 1950 to 2050, each at an odd minute so none is a fitted sample, plus these encounter days at 12:07 TDB: 1962-12-14, 1965-07-15, 1974-03-29, 1979-03-05, 1980-11-12, 1986-01-24, 1989-08-25, 2005-01-14, 2015-07-14. Fetch exact dates with `TLIST`.
- [ ] **Step 3: Run** `fetch`, `fit`, `reference`, `check` in a venv under `.cache/`. Expected: `fit` prints each body's max error, all under 10 km; `check` evaluates the written file at the reference dates, all under 20 km; the data file is under 3.5 MB.
- [ ] **Step 4: Write the README**: how to run it, what Horizons calls each source (copy the `Target body name ... {source: ...}` text), and the table above with the tool's own results.
- [ ] **Step 5: Commit** "Add JPL planet positions for 1949-2051 and the tool that makes them".

### Task 2: The `AstroCore.Ephemeris` library (AstroCore)

**Files:**
- Create: `src/AstroCore.Ephemeris/AstroCore.Ephemeris.csproj` (net10.0, nullable, references `..\AstroCore\AstroCore.csproj`, embeds `Data\planets-1949-2051.eph`)
- Create: `src/AstroCore.Ephemeris/PlanetEphemeris.cs`, `src/AstroCore.Ephemeris/PreciseOrbit.cs`
- Modify: `AstroCore.sln`, `README.md`, `tests/AstroCore.Tests/AstroCore.Tests.csproj` (reference the library, copy the new JSON)
- Test: `tests/AstroCore.Tests/PlanetEphemerisTests.cs`, `tests/AstroCore.Tests/PreciseOrbitTests.cs`

**Interfaces:**
- Consumes: Task 1's file format; `IOrbitModel`, `Vector3d`, `OrbitSummary` from AstroCore.
- Produces, in namespace `AstroCore.Ephemeris`:

```csharp
public sealed class PlanetEphemeris
{
    public const double DataStartJd = 2432917.5;   // 1949-01-01
    public const double FullStartJd = 2433282.5;   // 1950-01-01
    public const double FullEndJd   = 2469807.5;   // 2050-01-01
    public const double DataEndJd   = 2470172.5;   // 2051-01-01
    public static PlanetEphemeris Default { get; }                 // loaded once, on first use, thread-safe
    public static PlanetEphemeris Load(Stream stream, string name); // InvalidDataException naming `name` if damaged
    public bool Contains(string bodyId);
    /// Position in AU relative to the Sun (the Moon: relative to Earth). ArgumentOutOfRangeException outside the data.
    public Vector3d PositionAt(string bodyId, double jdTT);
    /// 0 outside the data, 1 from FullStartJd to FullEndJd, a smooth step between.
    public static double Weight(double jdTT);
}

public sealed class PreciseOrbit : IOrbitModel
{
    public PreciseOrbit(string bodyId, IOrbitModel outside);       // ArgumentException for an unknown body
}
```

- `PreciseOrbit`: position = `outside` + `Weight` × (precise − `outside`), skipping whichever model has no weight. The smooth step is `3t² − 2t³`. `PeriodDays` comes from `outside`. `SamplePath` samples `PositionAt` evenly over one period centered on the date, `segments + 1` points. `Describe` is `outside.Describe` with the source replaced: weight 1, `"Position: JPL Horizons, within 10 km. Orbit figures: "` + the old source; weight between 0 and 1, `"Position: changing between JPL Horizons and the approximate model. Orbit figures: "` + the old source; weight 0, unchanged. Do not write "DE441": Horizons names other files for some centers (Jupiter `jup365_merged`, Pluto `plu060_merged`).

- [ ] **Step 1: Write the failing tests**

```csharp
// PlanetEphemerisTests
[Fact] public void EveryReferencePositionIsWithin20Km();      // all rows of horizons-positions.json; output the worst per body
[Fact] public void ReferenceHasAtLeast20DatesPerBody();
[Fact] public void PiecesJoinWithoutAJump();                  // at every piece boundary, 1 ms either side: < 25 km after removing motion
[Fact] public void DamagedDataIsRefusedByName();              // flip one byte, and cut the file short: InvalidDataException, message contains the name
[Fact] public void OutsideTheDataThrows();                    // DataStartJd - 1, DataEndJd + 1, NaN
[Fact] public void ManyThreadsGetTheSameAnswer();             // Parallel.For over Default, compared with one thread

// PreciseOrbitTests (Saturn over PlanetOrbit, and the Moon over LunarOrbit)
[Fact] public void FarOutsideEqualsTheOldModelExactly();      // years 1000, 1800, 2100, 3000
[Fact] public void InsideEqualsThePreciseModelExactly();      // 1950-01-01, 1980-11-12, 2050-01-01
[Fact] public void NoJumpAtTheFourEdges();                    // 1 s either side of each edge: step within 1 km of the speed × time
[Fact] public void BlendStaysBetweenTheTwoModels();           // mid-1949 and mid-2050: distance to each < distance between them
[Fact] public void SamplePathHasSegmentsPlusOnePoints();
[Fact] public void DescribeNamesTheSourceInUse();             // three dates: weight 1, between, 0
[Fact] public void UnknownBodyIsRefused();                    // "606"
```

- [ ] **Step 2: Run** `dotnet test` in AstroCore. Expected: fails to compile, since the types don't exist.
- [ ] **Step 3: Implement both classes.** Evaluate with Clenshaw's recurrence. Check the SHA-256 and the exact length before using any number.
- [ ] **Step 4: Run** `dotnet test`. Expected: the 93 existing tests and all new ones pass, 0 warnings. `git diff main --stat -- src/AstroCore` prints nothing.
- [ ] **Step 5: README**: add the library to Contents, with its accuracy and the fact that it is optional.
- [ ] **Step 6: Commit** "Add AstroCore.Ephemeris: JPL planet and Moon positions, 1950-2050".

### Task 3: SolarSystem3D uses them

**Files:**
- Modify: `external/AstroCore` (submodule, to Task 2's commit, fetched from the local repo)
- Modify: `src/SolarSystem3D.Core/SolarSystem3D.Core.csproj`, `SolarSystem3D.sln`, `src/SolarSystem3D.Core/Data/MajorBodyCatalog.cs`
- Modify: `.github/workflows/release.yml` (sign and verify `AstroCore.Ephemeris.dll` beside `AstroCore.dll`)
- Modify: `src/SolarSystem3D.App/MainWindow.xaml:191` (the sources note), `README.md`
- Test: `tests/SolarSystem3D.Tests/PrecisePlanetTests.cs`, `tests/SolarSystem3D.Tests/EphemerisAccuracyTests.cs`

**Interfaces:**
- Consumes: `new PreciseOrbit(string bodyId, IOrbitModel outside)`.
- Produces: `MajorBodyCatalog.CreateSkeleton()` unchanged in signature; the ten bodies' `Orbit` is a `PreciseOrbit`.

- [ ] **Step 1: Write the failing tests**

```csharp
// PrecisePlanetTests; reference vectors (km, Sun-centered) are copied from AstroCore's horizons-positions.json
[Theory] // Jupiter 1979-03-05, Saturn 1980-11-12 and 2005-01-14, Uranus 1986-01-24, Neptune 1989-08-25, Pluto 2015-07-14, Mars 1965-07-15, Venus 1962-12-14
public void PlanetIsWithin100KmOnEncounterDays(string name, double jdTT, double xKm, double yKm, double zKm);

[Theory] // Io, Callisto, Titan, Triton, Charon, Moon at 1980-11-12 and 2026-11-10
public void MoonsKeepTheirPlaceBesideTheirPlanet(string name);
    // moon.Position - parent.Position equals moon.Orbit.PositionAt(jd) within 1 km

[Theory] // Uranus, Neptune, Pluto, seen from 1990 and 2049
public void LongOrbitLineHasNoKink(string name);
    // 720 points spaced as SceneRenderer.DensePath spaces them: no corner sharper than 2° more than the old model's at the same point

[Fact] public void YearThousandAndThreeThousandStillWork();   // finite, and equal to the old formulas
```

- [ ] **Step 2: Run** `dotnet test --filter Category!=Network`. Expected: the encounter-day test fails by the amounts in the table above.
- [ ] **Step 3: Wrap the ten orbits** in `CreateSkeleton`. Earth's outside model stays `EarthOrbit(emb, lunar)` with the plain `LunarOrbit`; the Moon is `new PreciseOrbit("301", lunar)`.
- [ ] **Step 4: Check code that looks at orbit types.** `OrbitCache.Tolerance` treats `LunarOrbit` specially; confirm the Moon never reaches it (`DensePath` handles every body with a period) and record the evidence. `SunGlobe` keeps `EarthMoonSystem.Earth`: its pictures were checked against that model.
- [ ] **Step 5: Tighten** `EphemerisAccuracyTests`: planets 0.1° to 0.001°, the Moon 0.05° to 0.001°. Leave the moons and small bodies as they are.
- [ ] **Step 6: Update the words.** In the sources note, replace "Planets: JPL approximate elements. Moon: ELP-2000/82 (Meeus)." with "Planets, Pluto and the Moon: JPL Horizons positions for 1950–2050, approximate formulas outside that." In the README, replace the Planets, Earth and Moon rows with the new accuracy and the "today's formulas" table, labeled as the accuracy outside 1950 to 2050 at best; add the library to the project layout; credit JPL Horizons.
- [ ] **Step 7: Run** the full `dotnet test`. Expected: all pass, 0 warnings, including every globe, day/night and Sun test unedited.
- [ ] **Step 8: Commit** "Use JPL planet positions for 1950-2050".

### Task 4: Check the real app and report

**Files:**
- Create: `docs/superpowers/plans/2026-12-15-missions-stage1-results.md`
- Create (git-excluded): `private/snapshots/missions-stage1/*.png`

- [ ] **Step 1: Snapshots**, few launches: Saturn 1980-11-12 `--select`, Jupiter 1979-03-05, Earth now `--select`, the Moon now `--from-earth`, and Neptune 2050-07-01 `--select` (the changeover). Look at every picture. The info panel must name the right source.
- [ ] **Step 2: Speed.** `--bench` on Earth before and after, at least 3 runs each, alternating. Limit: the mean at most 10% slower.
- [ ] **Step 3: Start-up and size.** Time to the first picture, before and after. Build the installer folder both ways and compare compressed sizes. Expected growth: about 3 MB.
- [ ] **Step 4: Write the results** in plain language: what changed, the measured numbers, decisions for the owner, and everything not checked. Include a "Try it" list of three things to look at.
- [ ] **Step 5: Commit** "Stage 1 results", then stop. The owner tries it before stage 2 is planned. Pushing needs their OK, and AstroCore must be pushed before SolarSystem3D.
