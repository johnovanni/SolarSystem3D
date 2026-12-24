# The Rings of the Four Outer Planets: Implementation Plan

**Status:** approved 2026-12-24, with the picks in "Four choices for you". Nothing is built yet.

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended here) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Jupiter, Saturn, Uranus and Neptune each get their real rings, in the right place and size, with a note on screen wherever they are drawn brighter than they are.

**Architecture:** One table in Core holds every ring; one new class in the app draws them, in place of the single plain band that Saturn has today. Wide rings are flat disks with a
picture that runs from the inner edge to the outer; narrow rings are thin lines. How bright a ring looks is worked out from its measured opacity and from where the Sun and the camera are.

**Tech Stack:** C# / .NET 10, WPF, HelixToolkit, xUnit. Python 3.13 with numpy for the one data tool.

**Spec:** the owner's part below is the design. `docs/superpowers/specs/2026-12-08-globes-design.md` (rings stay in the planet's equatorial plane and grow with the planet) still holds.

---

# For the owner: what you would get

| Planet | Today | After |
|---|---|---|
| **Saturn** | One plain tan band | The C, B and A rings, the Cassini Division, the Encke and Keeler gaps and the thin F ring, from a star that Cassini watched blink through the rings in 2008 |
| **Uranus** | Nothing | Its ten narrow rings as thin, dark gray lines, no brighter than they are. The widest, Epsilon, is off center and wider on one side, and slowly turns, as the real one does |
| **Jupiter** | Nothing | The main ring, the halo inside it and the two gossamer rings outside, made brighter than they are. Brighter still when you look back toward the Sun |
| **Neptune** | Nothing | Five rings, made brighter than they are, with the bright arcs in the Adams ring in their true places when Voyager 2 passed |

**Both sides of Saturn's rings.** The side away from the Sun looks quite different: the thick B ring turns dark there, while the thin C ring and the Cassini Division stay about as they were. The app will show
that, because it follows from the measured opacity. Cassini's 2009 equinox, when the rings almost vanish, will then happen by itself.

**On screen.** Near Jupiter: "Jupiter's rings are drawn far brighter than they are. The real ones are almost invisible, except when you look back toward the Sun." Neptune gets
one like it. Near Uranus: "Uranus's rings are as dark as coal. The thinnest are drawn wider than they are, so that they can be seen."

## What I found

- **"Very hard to see" was too strong for Uranus.** From where Voyager 2 passed, Epsilon is about 1.4 dots wide in the app's picture, so it can be seen. The other nine are 1 to 11 km wide,
  far less than one dot. Without a smallest width of one dot, you would see one ring.
- **Jupiter brightens later than I told you.** The ring stays about equally faint until you look well back toward the Sun, and most of the glow comes in the last few degrees. So it will light up
  near the Sun, and not slowly on the way round.
- **Neptune's arcs can be placed exactly.** Two papers, 27 years apart, seem to disagree by 137°. That is how far the arcs travel while light takes four hours to reach
  Earth: one paper counts time at Neptune, the other on Earth. With that put right, they agree to about 0.3°.
- **Two of the four arcs are gone.** Courage and Liberté had faded away by 2009. The app will show them until then, and leave them out after that.

## What is solid and what is not

| | Measured | My choice |
|---|---|---|
| Sizes and places | All of them, from the Ring-Moon Systems Node (NASA's ring archive) and the papers below | |
| Saturn's opacity | Every 10 km, from Cassini | |
| Saturn's color and overall brightness | Only as ranges | One pale tan, deeper in the C ring |
| Uranus's gray | NASA's figure: reflects about 1.5% of the light | |
| How much brighter Jupiter and Neptune are drawn | | Yes; the note says so |
| How much Jupiter gains against the Sun | That it does, and near which angle | The amount, unless one more paper gives it |
| Lengths of Neptune's arcs | Fraternité 9.6° | The others, unless found: together they span about 40° |

**Left out:** Saturn's D, E and G rings, and Uranus's Zeta, Mu and Nu. All are about as thin as Jupiter's. The info text for each planet says so.

## Four choices for you

1. **When?** I'd push the Vegas and make the release first, then build the rings as their own piece. Or the rings can go into the same release.
2. **Saturn's shadow across its rings?** I'd say yes. Without it, the rings behind Saturn stay lit where they should be black. It is the last task, so it can be dropped. The rings' own thin
   shadow on Saturn's clouds is not planned.
3. **Thin rings of Uranus at least one dot wide?** I'd say yes, with the note. Otherwise only Epsilon shows.
4. **Halley's real shape too?** You asked about maps. There is no photographic map, but NASA's archive has a **shape** of the nucleus, worked out from Vega's and Giotto's pictures by
   Philip Stooke and Alain Abergel. The app draws a plain ball today. The authors call the shape "extremely uncertain", and Halley tumbles, so which way it faced as each craft passed would be
   approximate. I'd do it as a small separate piece after the rings, with a note on screen.

## Files I would download

Approving the plan approves these. All are public, from NASA's archives or the authors' institute.

| File | From | Size |
|---|---|---|
| `UVIS_HSP_2008_188_BETCEN_I_TAU10KM.TAB` and `.LBL`: Saturn's opacity, 72,426 to 144,447 km | pds-rings.seti.org | 0.9 MB |
| `UVIS_HSP_2008_092_ALPARA_E_TAU10KM.TAB` and `.LBL`: a second star, to check the first | pds-rings.seti.org | 0.8 MB |
| Throop and others 2004, on Jupiter's ring against the Sun | boulder.swri.edu | a few MB at most |
| `1682q1halley.tab` and `.lbl`, only with choice 4 | sbnarchive.psi.edu | 0.1 MB |

The raw files stay out of git, as before. The app gets a small table made from them, and a page says where each came from.

---

# For the builder

## Global Constraints

- US spelling. Text on screen is size 14 or larger. Nothing depends on sound.
- Offline: everything ships with the app. Nothing flickers.
- 95% of frames under 13 ms, and no more than 1.5 times Voyager 2's time before this work. Timed alone on a quiet computer.
- Rings lie in the plane of the pole in `MajorBodyCatalog.Poles` and are scaled by `BodyScale`.
- No change to existing AstroCore or GlobeCore members.
- Every number in the ring table carries its source. Disagreements between sources go in `docs/research/scientific-inconsistencies.md` (from row 164).
- Branch `planet-rings`, from `missions-vega` or from main once that is pushed. Local commits only.

## Review Focus

1. The camera inside or very near the ring plane (Cassini's crossing in 2004, its dives in 2017): no holes, no flashing, no dark sheet over the picture.
2. Things behind a ring: moons, stars, orbit lines, a craft and its path must show through thin rings and not vanish. WPF lets a transparent surface hide what is drawn after it.
3. Rings from far away: fine gaps must blend, not shimmer, while the camera moves.
4. `BodyScale` above 1: the rings grow with the planet, and moons that then stand inside the rings still show.
5. The date far from today: Epsilon's turning and the arcs' places stay finite and smooth for every date the app allows.

## Facts to build in

Radii in km from the planet's center; τ is the opacity seen straight down.

**Jupiter** (Ring-Moon Systems Node; de Pater and others, arXiv 1707.00806): halo 100,000 to 122,400, τ 1e-6; main 122,400 to 129,100, τ up to 8e-6, its outermost 800 km the brightest;
Amalthea ring to 181,350, τ 5e-7; Thebe ring to 221,900, τ 1e-7. Reddish. About equally bright from 1° to 130° of phase, then a peak a few degrees wide near 180°.

**Saturn** (Ring-Moon Systems Node): C 74,491 to 91,975; B to 117,570; Cassini Division 117,500 to 122,050; A to 136,770; Encke gap 133,423 to 133,745; Keeler gap 136,487 to 136,522;
F at 139,826 to 140,612, τ 0.01 to 0.2. Particle reflectivity (NSSDC): C 0.12 to 0.30, B 0.4 to 0.6, Division 0.2 to 0.4, A 0.4 to 0.6.

**Uranus** (French and others 2024, arXiv 2401.04634, for the orbits; Ring-Moon Systems Node for the rest). Particle reflectivity about 0.015, Epsilon 0.018 (NSSDC).

| Ring | a (km) | e | Width (km) | τ |
|---|---|---|---|---|
| 6 | 41,837.09 | 0.00102 | 1.5 | 0.3 |
| 5 | 42,234.89 | 0.0019 | 2.3 | 0.5 |
| 4 | 42,571.12 | 0.00107 | 2.3 | 0.3 |
| Alpha | 44,718.47 | 0.00076 | 4 to 10 | 0.4 |
| Beta | 45,661.06 | 0.00044 | 5 to 11 | 0.3 |
| Eta | 47,176.01 | 0 | 1.6 | 0.4 |
| Gamma | 47,626.17 | 0.00011 | 1 to 4 | 0.3 |
| Delta | 48,300.23 | 0 | 3 to 7 | 0.5 |
| Lambda | 50,026.56 | 0 | 2.3 | 0.1 |
| Epsilon | 51,149.279 | 0.00794 | 20 at its nearest point, 96 at its farthest | 0.5 to 2.3 |

Epsilon's nearest point: 307.076° at 1986-01-19 12:00 TDB, moving 1.3632575° a day, counted from the ascending node of Uranus's equator on Earth's equator of J2000, around the pole
(77.311, 15.173), which is the app's pole to 0.002°. The Node gives Gamma an eccentricity ten times larger (0.00109); the paper is newer. That goes in the list of disagreements.

**Neptune** (Ring-Moon Systems Node; review arXiv 1906.11728): Galle 42,000, 2,000 wide, τ 1e-4; Le Verrier 53,200, under 100 wide, τ 0.003; Lassell 55,200, 4,000 wide, τ 1e-4; Arago 57,200,
under 100 wide; Adams 62,933, 15 wide, τ 0.003, and 0.1 in the arcs. Before building, settle Lassell's edges and radius: NSSDC has about 53,200.

Arcs: middle of Fraternité at 251.88° at JD 2447757.0, time at Neptune, counted from the J2000 ascending node of Neptune's equatorial plane; 820.11178° a day (Souami and others 2022, arXiv 2110.12669,
quoting Porco and others 1995). Égalité 2 is 10.7° ahead of Fraternité, Courage 7.3° ahead of Liberté, Liberté 12° ahead of Égalité 1. Check: by 2016-08-23 05:33:52 UT, less the light time, it
must be at 217.43° ± 0.6°.

## Files

| File | What it does |
|---|---|
| `tools/rings/build_rings.py` (new) | Reads the two Cassini tables, checks one against the other, writes `rings.bin` |
| `src/SolarSystem3D.Core/Rings/RingCatalog.cs` (new) | Every ring of the four planets, with sources |
| `src/SolarSystem3D.Core/Rings/RingLight.cs` (new) | How opaque and how bright a ring looks |
| `src/SolarSystem3D.Core/Data/Embedded/Rings/rings.bin`, `RINGS-CREDITS.md` (new) | Saturn's opacity, and where all numbers come from |
| `src/SolarSystem3D.App/Rendering/RingRenderer.cs` (new) | Draws all rings; takes over from `SceneRenderer`'s `_rings` |
| `src/SolarSystem3D.App/Rendering/MeshFactory.cs` | `Ring` gets picture coordinates |
| `src/SolarSystem3D.Core/Bodies/BodyTypes.cs`, `Data/MajorBodyCatalog.cs` | `Planet.Rings` goes; the catalog replaces it |
| `MissionsViewModel.cs`, `MainWindow.xaml` | The note, in the notes box that exists |

### Task 1: The ring table and Saturn's profile

**Interfaces, produces:**
`RingSystem? RingCatalog.For(string planetId)`; `record RingSystem(string PlanetId, IReadOnlyList<RingBand> Bands, IReadOnlyList<NarrowRing> Narrow, IReadOnlyList<RingArc> Arcs, string Note, string Source)`;
`record RingBand(string Name, double InnerKm, double OuterKm, double Tau, double Reflectivity)`;
`record NarrowRing(string Name, double SemiMajorKm, double Eccentricity, double MinWidthKm, double MaxWidthKm, double Tau, double PeriapsisDeg, double DegPerDay)` with `(double RadiusKm, double WidthKm) At(double longitudeDeg, double jdTdb)`;
`record RingArc(string Name, double AheadDeg, double LengthDeg, DateTime? GoneUtc)` with `double MiddleDeg(double jdTdb)`; `float[] RingCatalog.SaturnTau` with `SaturnInnerKm`, `SaturnStepKm`.

- [ ] Settle the open facts: Lassell's edges, the arcs' lengths, how much Jupiter's ring gains against the Sun (Throop 2004). Write what is not found into the credits page as "chosen".
- [ ] Download the two Cassini tables. `build_rings.py` compares them (after each is turned into opacity straight down) and prints the average difference for C, B, Division and A. Where the B ring lets no light through, keep the largest value the table can tell, and say so in the credits.
- [ ] Tests first, in `tests/SolarSystem3D.Tests/RingCatalogTests.cs`: only 599, 699, 799 and 899 have rings; Saturn's profile has its least value inside Encke's edges below 0.05 and rises above 0.3 on both sides; the mean over B is greater than over A, C and the Division; Epsilon is 50,743 ± 1 km and 20 km wide at its nearest point, 51,555 ± 1 km and 96 km at its farthest; Fraternité is at 217.43° ± 0.6° on the check date; Courage and Liberté are shown on 1989-08-25 and not in 2010; a date in 1600 and one in 2500 give finite angles from 0° to 360°.
- [ ] Run them, see them fail, build, see them pass, commit: "Rings: the table of the four planets, and Saturn's profile from Cassini".

### Task 2: How a ring looks

**Interfaces, produces:** `static double RingLight.Opacity(double tau, double sinView)` = 1 - exp(-τ / sinView); `static double RingLight.Bright(double tau, double sinSun, double sinView, bool lit)`:
light scattered once, lit side sinSun / (sinSun + sinView) × (1 - exp(-τ (1/sinSun + 1/sinView))), unlit side sinSun / (sinSun - sinView) × (exp(-τ/sinSun) - exp(-τ/sinView)), and its limit where the two sines are equal;
`static double RingLight.AgainstSun(double phaseDeg)`, 1 up to 130° and rising near 180°.

- [ ] Tests first, `RingLightTests.cs`: with the Sun and the camera 25° up, B is brighter than C and the Division on the lit side, and darker than A on the unlit side; the unlit formula has no jump where the sines meet; with the Sun in the plane everything is 0; opacity never leaves 0 to 1, also edge-on; `AgainstSun` never falls as the angle grows, and is 1 at 90°.
- [ ] Fail, build, pass, commit: "Rings: how bright they look from each side".

### Task 3: Saturn drawn from the profile

**Interfaces, produces:** `RingRenderer(Model3DGroup scene)` with `Attach(SolarSystem)`, `UpdateWorld(...)`, `UpdateCamera(Projector)`, `string Note`.

The ring's material is a black surface with the ring's opacity plus a glow of the ring's brightness, so that WPF's own light plays no part (Venus's night side works the same way). The picture is one line of 4,096 dots
from 74,000 to 141,000 km (16 km each), with copies of 1,024 and 256 for smaller sizes on screen. It is made again only when the height of the Sun or camera above the plane has changed by 1%.

- [ ] Tests first, `RingRendererTests.cs`: the ring's plane agrees with the globe's pole within 0.001°; the outer edge is at 140,612 km times `BodyScale`; the picture shown is the 256 one when Saturn is 100 dots wide; crossing the plane changes the lit side to the unlit one; a camera in the plane draws nothing and throws nothing; a moon behind the C ring still shows.
- [ ] Remove `_rings`, `_ringedPlanet` and `Planet.Rings`. Fail, build, pass.
- [ ] Look at pictures the app draws of itself: Saturn in Voyager 2's, Cassini's and Pioneer 11's missions, from the lit side, the unlit side, at the 2009 equinox and from far away. Commit.

### Task 4: Uranus

- [ ] Tests first: ten rings; Epsilon is off center by 406 km toward the side the table gives for the date; no line is under one dot wide, and Epsilon grows wider than that when it is nearer; all fade out while Uranus is under 60 dots wide; the lines' gray is no brighter than the reflectivity gives.
- [ ] Lines pass in front of and behind Uranus rightly. Build, pass, look at Voyager 2 at Uranus, commit.

### Task 5: Jupiter and Neptune, and the note

- [ ] Tests first: the brightened level of the main ring is the same constant for both planets; looking back within 5° of the Sun, Jupiter's ring is at least twice as bright as from the front; the arcs are where `MiddleDeg` says, and stand out from the Adams ring; the note shows when the planet is at least 150 dots wide and its rings are in view, and goes when it is not; Uranus and Neptune have their own notes and Saturn has none.
- [ ] Build, pass, look at Voyager 1 and 2, Galileo, Juno and New Horizons at Jupiter and Voyager 2 at Neptune, commit.

### Task 6: Saturn's shadow on the rings (only with choice 2)

- [ ] Tests first: with the Sun 26° above the plane the shadow is behind Saturn and does not reach the ring's outer edge on the lit side; at the equinox it is a straight band across all rings, as wide as Saturn; the shadow turns with the Sun over 29 years.
- [ ] The ring surface is cut along the shadow's edge; the part inside keeps its opacity and gets no glow. It is made again when the Sun has moved 0.1° as seen from Saturn. Build, pass, look, commit.

### Task 7: Finish

- [ ] Info text for the four planets: which rings are drawn, which are left out.
- [ ] The whole suite, on several cores. Then, alone on the quiet computer, the timed play-throughs of Voyager 2, Cassini and Galileo against today's times.
- [ ] A fresh reviewer reads the branch. Results page, issues list, notes. Release build for the owner, with the `explorer.exe` command. Stop there: pushing waits for the owner.

## Sources

- https://pds-rings.seti.org/jupiter/jupiter_rings_table.html, and the same for `saturn`, `uranus` and `neptune`
- https://nssdc.gsfc.nasa.gov/planetary/factsheet/satringfact.html, and `jupringfact`, `uranringfact` and `nepringfact`
- https://pds-rings.seti.org/cassini/uvis/ (method: Colwell and others 2010)
- https://arxiv.org/abs/1707.00806, https://arxiv.org/abs/2401.04634, https://arxiv.org/abs/1906.11728, https://arxiv.org/abs/2110.12669
- Halley: https://sbn.psi.edu/pds/resource/stkshape.html (credit both Abergel and Stooke) and https://solarviews.com/cap/comet/halmap.htm

Not read in full: the Jupiter, Uranus and Neptune papers (parts came as a summary; the numbers above were given as printed, except Uranus's a and small e, which are to be checked against the
paper's Table 5 in Task 1, and the length of Fraternité, 9.6°, which also came as a summary). Not opened yet: the Cassini tables themselves, only their labels. No terms-of-use page was found at the Planetary Data System; as before, the source is credited.
