# Graphics rebuild, stage 2: the worlds. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In the new app the planets and large moons have their real maps, the day and night side with the line between them, the names of places, the Sun its picture of the day, and Earth its air.

**Architecture:** A new `GlobePainter` in `SolarSystem3D.Drawing` draws flattened globes with a map, the light of the Sun, the day/night line and, for Earth, the air. In `SolarSystem3D.Desktop`, `GlobeMaps` reads the map files in the background, `SunPicture` gets the Sun's picture, and `SceneContent` decides which body is a globe and which is still a plain ball. `NameLayer` places the names of features.

**Tech Stack:** as in stage 1: .NET 10, Avalonia 12.2.2, our Dawn, WGSL, xUnit, Avalonia.Headless. No new package and no download.

**Spec:** [the plan of the rebuild](2026-12-25-graphics-rebuild.md), "Stage 2, the worlds", with its Global Constraints, which hold here too. `docs/superpowers/specs/2026-12-08-globes-design.md` says what the globes must do. References: `GlobeRenderer.cs` and `SunGlobe.cs` of the old app, and `air.wgsl`, `airtable.wgsl`, `globe.wgsl` of `C:\repos\GraphicsTrial`.

The owner said yes on 2026-12-26 ("Yes, go ahead. After that we need to stop so I can work on CSIM."). So this plan is written and built in one go, and nothing of stage 3 is begun.

## Decisions

| Question | Decision | Why |
|---|---|---|
| How are globes flattened? | Everything is reckoned in "round" axes: the body's own axes with z divided by the polar ratio. The globe is then a ball, straight lines stay straight, and the edge as the eye sees it is a circle | The same trick as in `BlackAreas`, `Occlusion` and `GlobeGeometry.Terminator`, so that all agree |
| Mesh | Only the part that can be seen, from the point under the eye to the horizon, with as many pieces as its size asks for: at most 0.1 dot between mesh and ball | Exact edge at any distance; small globes cost little |
| Light | `night + (1 − night) · cos` in real light, then turned into the screen's values. Night is 0.2 of the screen's scale as in 1.8.1 (Venus's radar map 0.32, the owner's choice of 2026-12-24). The plain balls get the same formula | A day side that is brightest where the Sun is overhead, and a dark side as dark as the owner knows it |
| Ball or globe? | A body becomes a globe when it is twice as wide as its dot. Its map comes in softly until it is four times as wide | No jump when one comes nearer |
| Day/night line | Drawn by the shader where the Sun's height is 0, from 60 pixels on, 1.2 wide, in the color of 1.8.1. Not for the Sun | No separate line that can come loose |
| Maps on the card | Preview of 1024 first, 4096 from 400 pixels on (`MapLoadPolicy`). At most 8 large ones; the one not seen for the longest time goes. They go to the card in parts of at most 4 MB for each picture | 43 MB each; no hitch |
| After a lost card | The maps are read again from their files | Keeping 700 MB for that would be too much |
| Air | For Earth only, one table for each picture, made by a compute shader. It is reckoned at Earth's true size however large Earth is drawn | As the trial, which the owner has seen |
| Sun | Its picture of the day, or its plain color, darker toward the edge (`LimbDarkening`) | As 1.8.1 |
| Sun picture's rules | A new class without WPF; the old `SunGlobe` stays as it is | The released app is not touched for a stage of the new one; it goes with stage 6 |
| Where are the switches? | A small panel in the upper right corner until stage 4 brings the real ones: Feature names, Earth's air, Body size, and what the map in the middle is and whose it is | Otherwise the owner could not try them |

## Review Focus

- A globe at the edge of the view or behind the eye, near the ground (1.05 radii): no holes, no wrong side.
- A map file that cannot be read: the globe stays plain, and the app goes on.
- The card is lost while a map is on its way.
- "Body size" at 1000: Earth's air and names on a globe that is larger than the Moon's orbit.
- The clock runs a month a second: the Sun's picture is not asked for again and again, and nothing flickers.
- No network: the Sun stays plain and says so in its info.

---

### Task 1: Pictures and samplers on the card

**Files:** Modify `src/SolarSystem3D.Drawing/Dawn/Making.cs`, `Dawn/DawnNumbers.cs`, `Frame.cs`; create `src/SolarSystem3D.Drawing/MapPicture.cs`; test `tests/SolarSystem3D.Drawing.Tests/MapPictureTests.cs`.

**Produces:**
- `public sealed class MapPicture { static MapPicture FromBgra(byte[] pixels, int width, int height); int Width, Height; IReadOnlyList<byte[]> Levels }`: each level half as large, averaged in real light.
- `Making.MakeSampler(card, bool repeats, ushort sharpness)`, `MakeComputePipeline(card, shader, entry)`, `MakeGroup(card, pipeline, params Bound[])` with `Bound.Of(uint, Buffer | TextureView | Sampler)`, `WriteTexture(card, texture, level, y, width, rows, bytesPerPixel, data)`.
- `Frame.Compute(ComputePipeline, BindGroup, int x, int y)`, only before the first `Paint`; `Frame.Paint(..., int first = 0)`.

- [ ] Tests: a picture of black and white squares becomes `188` (half of the light), not `128`; sizes go down to 1 × 1; a wrong length throws. See them fail, build, see them pass, commit.

### Task 2: The globe

**Files:** Create `src/SolarSystem3D.Drawing/GlobePainter.cs`, `Shaders/globe.wgsl`; modify `Shaders/common.wgsl`, `Shaders/ball.wgsl`, `BallPainter.cs`, `Layers.cs`; test `tests/SolarSystem3D.Drawing.Tests/GlobeTests.cs`, `BallTests.cs`, `LayersTests.cs`.

**Produces:**
```csharp
public sealed record Globe(Vector3d Km, double RadiusKm, double PolarRatio, Matrix3d Turn, Rgb Color)
{ int? Map; double MapPart = 1; double Night = 0.2; bool Glows; Rgb LineColor; double LineWidth; bool HasAir; }
GlobePainter.Set(IReadOnlyList<Globe>, Vector3d? lightKm); SetMap(int id, MapPicture); RemoveMap(int id); WidthOf(int id); bool IsLoading
Layers.SetGlobes(globes, lightKm); SetBalls(balls, lightKm = null); SetMap; RemoveMap; MapWidth(id); bool MapsAreLoading
```

- [ ] Tests, each seen to fail first:
  - The edge of a globe is where the ellipsoid's is, within 0.5 dot, from 6 radii and slid far aside, for polar ratios 1 and 0.9 (Saturn), seen from the side and from a pole.
  - **Gate:** a map with a few bright spots at known latitudes and longitudes: the middle of each spot in the picture is within 0.5 dot of `Project(Km + Turn · GlobeGeometry.SurfacePoint · RadiusKm)`, for Earth at a real date, Mars and Saturn's ratio, at 4 radii and at 1.05.
  - The map's left and right edges meet without a seam.
  - Light: at places with the Sun's height known, the color is `Srgb.Encode(light · ground)` within 2 of 255; the night side is 0.2.
  - The day/night line lies on `GlobeGeometry.Terminator` within 0.5 dot and is 1.2 wide.
  - The Sun's brightness from the middle to the edge is `LimbDarkening.Relative` within 2 of 255.
  - A globe hides what is behind it and not what is before it; near the ground it fills the lower half.
  - `Layers`: a new card gets the globes again and says that the maps are gone.
- [ ] Commit.

### Task 3: Earth's air

**Files:** Create `Shaders/air.wgsl`, `src/SolarSystem3D.Drawing/EarthAir.cs`; modify `GlobePainter.cs`, `globe.wgsl`, `Layers.cs`; test `tests/SolarSystem3D.Drawing.Tests/AirTests.cs`.

**Produces:** `GlobePainter.DrawAir(Frame)` (beside the ground, after balls and globes, before dots and lines); `internal int ExactSteps` for the tests.

- [ ] Tests, each seen to fail first:
  - **Gate:** the quick air is within 2 of 255 of the one reckoned in 300 steps for each dot, except on dots of the edge, from 6 radii (day, sunset, night) and from 1.05.
  - Beside the day side there is blue light outside the ground's edge, up to about 100 km and none from 110 km on; on the night side none.
  - The Moon behind the air is seen through it; the Moon before it is not changed.
  - Without the switch, the picture is that of Task 2. With "Body size" 100, the ring of air is as thick, in radii, as at 1.
- [ ] Commit.

### Task 4: Bodies become globes

**Files:** Create `src/SolarSystem3D.Desktop/Scene/GlobeMaps.cs`; modify `SceneContent.cs`, `SolarSystem3D.Desktop.csproj` (the 17 maps as resources), `DisplayOptions.cs` (`ShowEarthAir = true`); test `tests/SolarSystem3D.Desktop.Tests/GlobeMapsTests.cs`, `SceneContentTests.cs`.

**Produces:** `SceneContent.Globes : IReadOnlyList<(CelestialBody Body, GlobeSpec Spec, Globe Globe)>`, `SceneContent.Maps`, `GlobeMaps.IsIdle`, `GlobeSpec? SceneContent.BlackAreasInView`, `DateTime SceneContent.Utc`.

- [ ] Tests: each of the 17 files can be read, at both widths; a file that is missing leaves the globe plain; a globe asks for its map at 24 pixels and for the large one at 400; Venus and Titan have a map only with feature names; the ninth large map takes the place of the longest unseen one; `Turn` is `BodyFixedToEcliptic` of the date; the switch for the air; after a lost card the maps come again; `EverySwitchIsTested` has the new one.
- [ ] Commit.

### Task 5: The Sun's picture

**Files:** Create `src/SolarSystem3D.Desktop/Scene/SunPicture.cs`; modify `App.axaml.cs`, `MainWindow.axaml.cs`, `SceneController.cs`, `SceneContent.cs`; test `tests/SolarSystem3D.Desktop.Tests/SunPictureTests.cs`.

**Produces:** `SunPicture(SunPictureService?, Func<DateTime> now)` with `Update(double diameterPx, DateTime clockUtc)`, `MapPicture? TakeNew()`, `bool IsShown`, `string? Status`, `string Credit`, `bool IsIdle`; the rules of `SunGlobe` (rulings R12 and R15 of the globes' design).

- [ ] Tests with a service that answers from memory: a picture is asked for once the clock has settled; it stays while it is usable; it goes when the clock is a day away and comes back; offline is said and not asked for again within a minute; an answer that comes too late is not shown. No test uses the network.
- [ ] Commit.

### Task 6: Names of places, notes, the small panel, `--names`

**Files:** Modify `NameLayer.cs`, `SceneController.cs`, `Snapshot.cs`, `MainWindow.axaml(.cs)`; create `src/SolarSystem3D.Desktop/Views/ViewPanel.axaml(.cs)`, `Views/Notes.axaml(.cs)`; test `NamesAndPickingTests.cs`, `MainWindowTests.cs`, `ControllerTests.cs`, `SnapshotTests.cs`.

- [ ] Tests: with feature names on, the names of the Moon's side in view come, 40 at most, none behind the horizon or behind another ball, each beside its dot; the dot is where the place is (within 0.5 dot); planets' names go first; "None of the names on … is in view. The nearest is …" after a second; the note about black areas; the panel's switches and the slider (0 to 3, tenth powers) change `DisplayOptions` and the other way round; the panel keeps the mouse; `--names` works and the picture waits for the maps and the Sun.
- [ ] Commit.

### Task 7: Side by side, speed, tests, review, copies

- [ ] The same view from 1.8.1 and from the new app for all 17 bodies: looked at side by side. The new one with and without names for Venus and Titan.
- [ ] Speed, alone on the computer: the ten views of stage 1, and Earth from 6, 2 and 1.05 radii with air. Goal 60 (30 with 200,000 asteroids).
- [ ] Memory while all 17 globes are visited one after another.
- [ ] `pwsh tools/Run-Tests.ps1`: everything, also the old app.
- [ ] Review of the whole stage by a fresh reviewer; fixes with a failing test first.
- [ ] Copies for Windows and the Mac in `artifacts/stage2/`; results in `2026-12-26-graphics-rebuild-stage2-results.md`. Then stop.
