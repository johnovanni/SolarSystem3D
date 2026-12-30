# Graphics rebuild, stage 3: rings and small worlds. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** In the new app the four outer planets have their rings, and the small worlds their measured shapes, with shadows of one part on another. Vesta and Ceres have their maps, Halley's Comet its haze while it is near the Sun, and a fast clock holds a small world still instead of making it flicker.

**Architecture:** Two new painters in `SolarSystem3D.Drawing`: `RingPainter` reckons the rings dot by dot in their own plane from `RingSystem`; `ShapePainter` draws a mesh, with a picture of the shape from the Sun that says what lies in shadow, and the haze. The maps on the card move out of `GlobePainter` into `CardMaps`, which both use. `SceneContent` decides what is shown, `SceneController` runs the time lapse and the notes.

**Tech Stack:** as in stages 1 and 2. No new package and no download.

**Spec:** [the plan of the rebuild](2026-12-25-graphics-rebuild.md), "Stage 3, rings and small worlds", with its Global Constraints. Also `docs/superpowers/specs/` for the rings and for Halley's shape. References: `RingRenderer.cs`, `RingSheet.cs`, `RingPaint.cs`, `ShapeRenderer.cs` of the old app, `rock.wgsl` of `C:\repos\GraphicsTrial`.

The owner said on 2026-12-26: "Push it, then Stage 3." So this plan is written and built in one go. Nothing of stage 4 is begun. Its commits stay on this computer until the owner says push.

## Decisions

| Question | Decision | Why |
|---|---|---|
| How are rings drawn? | One flat piece for a planet. For each dot of the picture the shader works out where the way through it meets the plane, and how many km of the ring that dot covers. The edges of bands and narrow rings are reckoned from that | Exact edges at any distance; nothing is made anew when the camera moves |
| Saturn's fine lines | A table on the card: what the ring hides and how bright it is, for 64 heights of the eye, averaged over pieces of 20 km and of twice, four times ... that. It is made again when the Sun has moved. Nearer than that the profile itself is read, 10 km a step | Without averages the rings would glitter |
| Averages | Of the light, and only then the screen's value | That is what a camera does. 1.8.1 averaged the screen's values, so fine lines far away come out a little brighter than there |
| Numbers | Those of 1.8.1: exposure 2.7, dust at 0.35 and so on. They move from `RingPaint` into Core (`RingTone`), and the old app reads them there | One place for both apps |
| Narrow rings | Uranus and Neptune: at least one dot wide, arcs 2.5. Saturn's F ring in its true width, so that it is as faint as it really looks | As 1.8.1 |
| The planet's shadow | On the rings, with a sharp edge. The rings' shadow on the planet is not drawn, as in 1.8.1 | "if `RingRenderer` has it": it has not. It belongs to the eclipse shadows after 2.0 |
| What is behind a ring | Balls, globes and shapes shine through as much as the ring lets them. Lines and dots behind a part that hides more than half are hidden, and else not dimmed. The ring counts as a little farther away than it is, so that the orbit of a moon in it lies on it | Lines are aids, not things |
| Shadows on shapes | A picture of the shape from the Sun, 2048 dots wide, for each shape in view | As the trial, which the owner has seen |
| Light in the shadow | That of the night side, 0.2 of the screen's scale | One can still see the shape there |
| Ceres | Its smooth shape, without shadows on itself | It has no hills in our data |
| Halley's haze | As in the trial: dust that thins with the square of the distance, less what lies in Halley's shadow. At its brightest at 1 AU from the Sun or nearer, fainter with the square of the distance, and none from 3 AU on | Water ice hardly turns to gas beyond about 3 AU. How bright it is, is chosen, and a note says so |
| 67P's haze | Not drawn; its texts say so | Not in the plan |
| How near can one come? | 1.05 of the greatest radius | So one never lands inside the rock |

## Review Focus

- The eye exactly in the plane of the rings, inside a ring, and in the shadow of the planet.
- "Body size" at 1000 at Saturn: rings that go round the eye and past the nearest distance.
- Two shapes in one picture (Phobos and Deimos), and a new card while one is shown.
- The clock at a month a second and backward: rings that flicker, a world that jumps when it is let go.
- A world whose shape is still being sorted on the other thread: no wait.
- A comet's haze seen from very far and from inside.

---

### Task 1: The rings' numbers in Core

**Files:** create `src/SolarSystem3D.Core/Rings/RingTone.cs`; modify `src/SolarSystem3D.App/Rendering/RingPaint.cs`; test `tests/SolarSystem3D.Tests/RingToneTests.cs`.

**Produces:** `RingTone`: the constants `Exposure`, `Brightened`, `Evened`, `ArcLevel`, `UnlitAtLeast`, `BacklitAtLeast`; `double OnScreen(double light)`, `Level(tau, greatest)`, `Sunward(RingLook, phaseDeg)`, `(double Hides, double Value) Wide(RingSystem, radiusKm, sinSun, sinView, lit, phaseDeg)`, `Narrow(RingSystem, NarrowRing, sinSun, sinView, lit, phaseDeg)`, `Arc(RingSystem, phaseDeg)`. `RingPaint` calls them.

- [ ] Test: known values (the B ring from its lit side; dust toward the Sun; Uranus's rings from the dark side keep a quarter). The old app's ring tests still pass. Commit.

### Task 2: Rings on the card

**Files:** create `src/SolarSystem3D.Drawing/RingPainter.cs`, `Shaders/rings.wgsl`, `Shaders/ringtable.wgsl`; modify `Layers.cs`; test `tests/SolarSystem3D.Drawing.Tests/RingTests.cs`, `LayersTests.cs`.

**Produces:**
```csharp
public sealed record Rings(RingSystem System, Vector3d Km, double Scale, Matrix3d Turn, double EquatorialKm, double PolarRatio, double JdTT) { double Part = 1; double LineDots = 1; }
RingPainter(GraphicsCard).Set(IReadOnlyList<Rings>, Vector3d? lightKm)
Layers.SetRings(rings)
```

- [ ] Tests, each seen to fail first:
  - **Gate:** the edges of the A, B and C rings, of Jupiter's bands and the middles of Uranus's ten rings are within 0.5 dot of where the catalog and `NarrowRing.At` put them, from far, near and aside.
  - **Gate:** the color in the middle of 300 dots all over the rings is within 2 of 255 of the mean of `RingTone.Wide` over what the dot covers: lit and dark side, high and low, from 20 radii to 300 km over the ring.
  - The shadow's edge is where a line to the Sun touches the planet, within 0.5 dot.
  - A ring of Uranus is one dot wide from far and 96 km near by; Neptune's arcs are where `RingArc.MiddleDeg` says, and there are 3 after 2009.
  - A globe behind a thin ring shines through; one before it is not changed; a line behind the B ring is hidden, and one in the plane of the rings lies on them.
  - In the plane, inside a ring, and with the scale at 1000: no error, no wild colors.
- [ ] Commit.

### Task 3: Rings in the scene

**Files:** create `src/SolarSystem3D.Desktop/Scene/PlanetRings.cs`; modify `SceneContent.cs`, `SceneController.cs`, `Views/Notes.axaml`; test `tests/SolarSystem3D.Desktop.Tests/PlanetRingsTests.cs`.

**Produces:** `SceneContent.Rings`, `SceneContent.RingNote`; `PlanetRings.AxesAt(Planet, DateTime)`; `SceneController.NoteAfterASecond`.

- [ ] Tests: Saturn's rings show from one pixel on, the others come between 60 and 120 pixels of the planet; the plane is that of the globe's equator; the note comes after a second from 150 pixels on, only with a ring in view, also in the middle of a faint ring, and goes after a second. Commit.

### Task 4: Shapes with shadows, and haze

**Files:** create `src/SolarSystem3D.Drawing/ShapePainter.cs`, `ShapeMesh.cs`, `CardMaps.cs`, `Shaders/shape.wgsl`; modify `GlobePainter.cs`, `Frame.cs`, `Dawn/Making.cs`, `Layers.cs`; test `tests/SolarSystem3D.Drawing.Tests/ShapeTests.cs`.

**Produces:**
```csharp
public sealed class ShapeMesh(IReadOnlyList<Vector3d> corners, IReadOnlyList<Vector3d> normals, IReadOnlyList<int> triangles) { double GreatestRadius; }
public sealed record Shape(ShapeMesh Mesh, Vector3d Km, double Scale, Matrix3d Turn, Rgb Color) { int? Map; double MapPart = 1; double Night = 0.2; bool ShadesItself = true; }
public sealed record Haze(Vector3d Km, double ShapeRadiusKm, double StrengthKm, Rgb Color) { Shape? Round; }
ShapePainter.Set(IReadOnlyList<Shape>, Haze?, Vector3d? light); Layers.SetShapes(shapes, haze)
Frame.FromTheSun(TextureView, RenderPipeline, BindGroup, int corners, int first)
```

- [ ] Tests, each seen to fail first:
  - The edge of a shape is where its corners are, within 0.5 dot.
  - A ball with a post on it: the post's shadow lies on the ball where `BodyShape.IsBetween` says, for 400 places; none on the sunlit rest (no stripes), also from near.
  - For Halley, 67P and Eros: dark or lit agrees with `BodyShape.IsBetween` for at least 97 of 100 places that are not at a shadow's edge.
  - Light in the open is that of a globe, within 2 of 255.
  - A map lies on a shape as `GlobeGeometry` puts it, without a seam at 180 degrees and at the poles.
  - The haze is twice as bright at half the distance beside the rock, darker in the shadow behind it, has no edge, and comes to nothing from afar.
  - Two shapes in one picture have each its own shadows. After a new card all is there again.
- [ ] Commit.

### Task 5: Small worlds in the scene

**Files:** modify `SceneContent.cs`, `GlobeMaps.cs`, `NameLayer.cs`, `Picker.cs`, `SolarSystem3D.Desktop.csproj`, `src/SolarSystem3D.Core/SmallWorlds/SmallWorld.cs`, `SmallWorldCatalog.cs`; create `src/SolarSystem3D.Desktop/Scene/SmallWorlds.cs`; test `tests/SolarSystem3D.Desktop.Tests/SmallWorldsTests.cs`, `tests/SolarSystem3D.Tests/HalleyTests.cs`.

**Produces:** `SceneContent.Shapes : IReadOnlyList<(CelestialBody Body, SmallWorld World, Shape Shape)>`, `SceneContent.ShapeNote`, `MapNote`, `HeldWorlds`; `SmallWorld.HazeKm`, `SmallWorld.HazeAt(double sunAu)`.

- [ ] Tests: each of the 14 worlds with a shape and a spin gets it when it is 8 dots wide, turned as `Spin` says; Phobos and Deimos too, and Ceres among the dwarf planets; Vesta and Ceres have their maps and names, which lie on the ground and hide behind a hill; the note about black parts; Halley's haze at 0.9 AU, less at 2, none from 3 on and none for others; its note; a click beside the rock but inside its greatest radius does not mean it; the eye stays 1.05 greatest radii away. Commit.

### Task 6: The time lapse, and what the panels say

**Files:** modify `SceneController.cs`, `Views/Notes.axaml`, `Views/ViewPanel.axaml(.cs)`, `src/SolarSystem3D.Presentation/ViewModels/MainViewModel.cs`, `src/SolarSystem3D.Desktop/App.axaml.cs`; test `ControllerTests.cs`, `tests/SolarSystem3D.App.Tests/ShapeSceneTests.cs`, `tests/SolarSystem3D.Desktop.Tests/SmallWorldsTests.cs`.

**Produces:** `MainViewModel.DrawsShadowsAndHaze` (false in the old app, true in the new one); `SceneController.ResetLapse()`.

- [ ] Tests: at a day a second Eros holds still and the note says so; slow again it runs on forward to its true turn, also with the clock stopped; a date that is set shows it at once as it was; Phobos is never held; Halley, which tumbles, is held in both motions. The Shape row says "no shadows" in the old app and not in the new; the haze and the tail in both. Commit.

### Task 7: Side by side, speed, tests, review, copies

- [ ] The same views from 1.8.1 and from the new app: Saturn from above, from low, from the dark side, near by; Jupiter, Uranus, Neptune; all worlds with shapes. Looked at side by side.
- [ ] Speed, alone on the computer: the four planets with rings, from 3 radii and near the rings; Halley with haze; 67P. Goal 60. What takes the time at Saturn, where preparing a picture is at the test's limit of 8 ms.
- [ ] Memory while all the small worlds are visited.
- [ ] `pwsh tools/Run-Tests.ps1`: everything, also the old app.
- [ ] Review of the whole stage by a fresh reviewer; fixes with a failing test first.
- [ ] Copies for Windows and the Mac in `artifacts/stage3/`; results in `2026-12-26-graphics-rebuild-stage3-results.md`. Then stop.
