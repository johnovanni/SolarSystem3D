using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>What is given to the painters. No card is needed for that.</summary>
public class SceneContentTests
{
    private const double AuKm = 149_597_870.7;
    internal static readonly double Date = AstroTime.ToJulianDayTT(new DateTime(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc));

    /// <summary>The catalogs that come with the app, whatever has been downloaded on this computer.</summary>
    internal static readonly CatalogStore BuiltIn = new(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"));

    internal static (SolarSystem System, SceneContent Scene, DisplayOptions Options) Load(int width = 926, int height = 712)
    {
        var system = new SolarSystemFactory(BuiltIn).Create(out _);
        system.Update(Date);
        var options = new DisplayOptions();
        var scene = new SceneContent(options);
        scene.Camera.Resize(width, height);
        scene.Attach(system);
        return (system, scene, options);
    }

    /// <summary>Looks at a body from where the overview does.</summary>
    internal static void LookAt(SceneContent scene, CelestialBody body, double au)
    {
        scene.SetOrigin(body);
        scene.Camera.Pose = ViewPose.At(-90, Math.Atan2(7.5, 11) * 180 / Math.PI, au * AuKm);
    }

    // ------------------------------------------------------------------ the switches

    /// <summary>What is in the picture, part by part, in words that change when it does.</summary>
    private static Dictionary<string, string> Parts(SceneContent scene)
    {
        var parts = new Dictionary<string, string>();
        void Add(string part, string what) => parts[part] = parts.GetValueOrDefault(part, "") + what + "|";
        foreach (var (body, ball) in scene.Balls) Add($"{body.Kind} balls", $"{body.Id} {ball.RadiusKm:G6} {ball.LeastDots:G4} {ball.Color}");
        foreach (var (body, _, globe) in scene.Globes) Add($"{body.Kind} globes", $"{body.Id} {globe.RadiusKm:G6} {globe.Map} {globe.Air} {globe.Color}");
        foreach (var (id, line) in scene.Layers.Lines) Add($"{SceneContent.PartOf(id)} lines", $"{id} {line.Km.Count} {line.Width} {line.Color}");
        foreach (var (id, dots) in scene.Layers.Dots) Add($"{SceneContent.PartOf(id)} dots", $"{id} {dots.Count} {dots.Size} {dots.Color}");
        if (scene.Layers.Sky is { } sky)
        {
            Add("Sky stars", $"{sky.Stars.Count} {sky.StarSize} {sky.StarStrength} {sky.Strength}");
            Add("Sky lines", $"{string.Join(" ", sky.Lines.Select(l => $"{l.Pairs.Count} {l.Color}"))}");
        }
        return parts;
    }

    public static TheoryData<string, bool, string> Switches() => new()
    {
        { nameof(DisplayOptions.ShowDwarfPlanets), false, "DwarfPlanet balls, Dwarfs lines" },
        { nameof(DisplayOptions.ShowMoons), false, "Moon balls, Moons lines" },
        { nameof(DisplayOptions.ShowAsteroids), false, "Asteroids dots, Asteroids lines" },
        { nameof(DisplayOptions.ShowComets), false, "Comets dots, Comets lines" },
        { nameof(DisplayOptions.ShowPlanetOrbits), false, "Planets lines" },
        { nameof(DisplayOptions.ShowDwarfPlanetOrbits), false, "Dwarfs lines" },
        { nameof(DisplayOptions.ShowMoonOrbits), false, "Moons lines" },
        { nameof(DisplayOptions.ShowIrregularMoonOrbits), true, "Moons lines" },
        { nameof(DisplayOptions.ShowAsteroidOrbits), false, "Asteroids lines" }, // on in this test
        { nameof(DisplayOptions.ShowCometOrbits), false, "Comets lines" },
        { nameof(DisplayOptions.ShowPeriodicCometOrbits), true, "Comets lines" },
        { nameof(DisplayOptions.ShowSelectedOrbit), false, "Selected lines, Planets lines" }, // then the selected planet has its usual line again
        { nameof(DisplayOptions.ShowEclipticGrid), false, "Grid lines" },
        { nameof(DisplayOptions.ShowEarthAir), false, "Planet globes" }, // seen from near the Earth
        { nameof(DisplayOptions.ShowStars), true, "Sky stars, Sky lines" },
        { nameof(DisplayOptions.ShowConstellations), true, "Sky lines" }, // with stars, in this test
        { nameof(DisplayOptions.LabelStars), true, "" },
        { nameof(DisplayOptions.LabelPlanets), false, "" }, { nameof(DisplayOptions.LabelDwarfPlanets), false, "" }, { nameof(DisplayOptions.LabelMoons), false, "" },
        { nameof(DisplayOptions.LabelIrregularMoons), true, "" }, { nameof(DisplayOptions.LabelAsteroids), true, "" }, { nameof(DisplayOptions.LabelComets), true, "" }, { nameof(DisplayOptions.LabelFeatures), true, "" },
    };

    [Theory, MemberData(nameof(Switches))]
    public void ASwitchChangesItsOwnPartAndNoOther(string name, bool to, string changes)
    {
        var (system, scene, options) = Load();
        options.ShowAsteroidOrbits = true;
        options.ShowStars = name != nameof(DisplayOptions.ShowStars);
        bool earth = name == nameof(DisplayOptions.ShowEarthAir);
        scene.Selected = system.Find("Jupiter");
        LookAt(scene, system.Find(earth ? "Earth" : "Jupiter")!, earth ? 0.001 : 0.2);
        scene.Update(Date);
        var before = Parts(scene);
        var property = typeof(DisplayOptions).GetProperty(name)!;
        Assert.NotEqual(to, property.GetValue(options));
        property.SetValue(options, to);
        scene.Update(Date);
        var after = Parts(scene);
        Assert.Equal(changes.Split(", ", StringSplitOptions.RemoveEmptyEntries).Order(), before.Keys.Union(after.Keys).Where(k => before.GetValueOrDefault(k) != after.GetValueOrDefault(k)).Order());
        property.SetValue(options, !to);
        scene.Update(Date);
        Assert.Equal(before, Parts(scene));
    }

    [Fact]
    public void EverySwitchIsTested() => Assert.Equal(typeof(DisplayOptions).GetProperties().Where(p => p.PropertyType == typeof(bool)).Select(p => p.Name).Order(), Switches().Select(s => (string)s[0]).Order());

    [Fact]
    public void TheSizesOfBodiesAndMarkersAreFollowed()
    {
        var (system, scene, options) = Load();
        LookAt(scene, system.Find("Earth")!, 0.02);
        scene.Update(Date);
        (double Radius, double Least) Of(string name) { var b = scene.Balls.Single(b => b.Body.Name == name).Ball; return (b.RadiusKm, b.LeastDots); }
        double sun = Of("Sun").Radius, earth = Of("Earth").Radius;
        Assert.Equal((9, 6, 3.5), (Of("Sun").Least, Of("Earth").Least, Of("Moon").Least));
        (options.BodyScale, options.MarkerSize) = (100, 2);
        scene.Update(Date);
        Assert.Equal((10 * sun, 18), Of("Sun")); // the Sun grows ten times at most
        Assert.Equal((100 * earth, 12), Of("Earth"));
        Assert.Equal(100 * earth, scene.Camera.RadiusKm);
        Assert.All(scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == Part.Asteroids), d => Assert.Equal(4, d.Value.Size));
        scene.DotsPerPixel = 1.5; // a screen on which everything is drawn larger
        scene.Update(Date);
        Assert.Equal((100 * earth, 18), Of("Earth"));
        Assert.Equal(1.1 * 1.5, scene.Layers.Lines.First(l => SceneContent.PartOf(l.Key) == Part.Planets).Value.Width, 9);
    }

    [Fact]
    public void AsManyBrightAsteroidsHaveAnOrbitAsAskedFor()
    {
        var (system, scene, options) = Load();
        (options.ShowAsteroidOrbits, options.AsteroidOrbitCount) = (true, 10);
        int Count() { scene.Update(Date); return scene.Layers.Lines.Keys.Count(k => SceneContent.PartOf(k) == Part.Asteroids); }
        Assert.Equal(10, Count());
        options.AsteroidOrbitCount = 250;
        Assert.Equal(250, Count());
        options.AsteroidOrbitCount = 20;
        Assert.Equal(20, Count());
    }

    // ------------------------------------------------------------------ the same as in the app for Windows

    /// <summary>The lists are those of version 1.8.1, except for the outer moons: since SS-010 those are where JPL has them, and others of them are in view.</summary>
    [Fact]
    public void TheMoonsInViewAreThoseOfTheOldApp()
    {
        var (system, scene, _) = Load();
        foreach (string line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "moons-in-view.txt")))
        {
            var parts = line.Split(';');
            LookAt(scene, system.Find(parts[0])!, double.Parse(parts[1], CultureInfo.InvariantCulture));
            scene.Update(Date);
            Assert.Equal($"{parts[0]} {parts[1]}: {parts[4]}", $"{parts[0]} {parts[1]}: {string.Join(',', scene.VisibleMoons.Select(m => m.Id).Order(StringComparer.Ordinal))}");
        }
    }

    [Fact]
    public void EverySmallBodyHasOneDotAtMost()
    {
        var (system, scene, _) = Load();
        foreach (var date in new[] { new DateTime(1000, 6, 1), new DateTime(1994, 7, 10), new DateTime(2020, 9, 15), new DateTime(2026, 12, 15), new DateTime(3000, 1, 1) })
        {
            double jd = AstroTime.ToJulianDayTT(DateTime.SpecifyKind(date, DateTimeKind.Utc));
            scene.Update(jd);
            system.Update(jd);
            foreach (var part in new[] { Part.Asteroids, Part.Comets })
            {
                var sun = -scene.Origin!.Position;
                var shown = new List<Vector3d>();
                foreach (var (_, dots) in scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == part))
                {
                    if (dots.Orbits is { } orbits) shown.AddRange(orbits.Where(o => jd > o.ShownFromJd && jd < o.ShownUntilJd).Select(o => o.Orbit.PositionAt(jd)).Where((p, k) => p.Length < orbits[0].FarthestAu));
                    else shown.AddRange(dots.Places!.Select(p => p / AuKm));
                    Assert.Equal(0, (dots.Zero / AuKm - sun).Length, 12);
                }
                var wanted = part == Part.Asteroids ? system.Asteroids.Select(a => a.Position).ToList() : system.Comets.Where(c => c.HasDot(jd)).Select(c => c.Position).ToList();
                static string Key(Vector3d p) => $"{p.X:F6} {p.Y:F6} {p.Z:F6}";
                Assert.Equal(wanted.Select(Key).Order(StringComparer.Ordinal), shown.Select(Key).Order(StringComparer.Ordinal));
            }
        }
        Assert.Contains(system.Comets, c => c.IsDefunct);
        Assert.Contains(system.Comets, c => c.Position.Length > 100);
    }

    // ------------------------------------------------------------------ where things are

    [Theory]
    [InlineData("Earth"), InlineData("Moon"), InlineData("Pluto"), InlineData("Triton"), InlineData("Sedna"), InlineData("433 Eros"), InlineData("1P/Halley")]
    public void TheSelectedOrbitGoesThroughItsBodyAlsoWhenItMoves(string name)
    {
        var (system, scene, _) = Load();
        var body = system.Search(name, 1).Single();
        scene.Selected = body;
        scene.SetOrigin(body);
        foreach (double jd in new[] { Date, Date + 0.001, Date + 5, Date + 400 })
        {
            scene.Update(jd);
            var line = scene.Layers.Lines.Single(l => SceneContent.PartOf(l.Key) == Part.Selected).Value;
            Assert.True(line.Km.Min(p => (p + line.Zero).Length) < 1, $"{name} is {line.Km.Min(p => (p + line.Zero).Length):0.0} km from its line");
        }
    }

    [Fact]
    public void OrbitsStayWithTheirPlanetsWhileTheClockRuns()
    {
        var (system, scene, _) = Load();
        LookAt(scene, system.Find("Jupiter")!, 0.02);
        for (int k = 0; k < 40; k++)
        {
            scene.Update(Date + 0.05 * k);
            foreach (var moon in scene.VisibleMoons.Where(m => !m.IsIrregular))
            {
                var at = (moon.Position - scene.Origin!.Position) * AuKm;
                double off = scene.Layers.Lines.Where(l => SceneContent.PartOf(l.Key) == Part.Moons).Min(l => Enumerable.Range(0, l.Value.Km.Count - 1).Min(i => Off(at - l.Value.Zero, l.Value.Km[i], l.Value.Km[i + 1])));
                Assert.True(off < 0.0005 * (moon.Position - moon.Parent!.Position).Length * AuKm, $"{moon.Name} is {off:0} km from the nearest line");
            }
        }
    }

    /// <summary>Over the first and last day of JPL's places a moon glides between them and the app's own orbit. For Phoebe those are 70% of its distance apart, so it leaves a line that was made some hours before.</summary>
    [Fact]
    public void AMoonStaysOnItsLineWhileItGlidesToJplsPlaces()
    {
        var (system, scene, _) = Load();
        var phoebe = system.Find("Phoebe")!;
        double start = PathData.Default.Track(609).Stretches[^1].Start;
        LookAt(scene, system.Find("Saturn")!, 0.3);
        for (int k = 0; k <= 24; k++)
        {
            scene.Update(start - 0.1 + 0.05 * k);
            Assert.Contains(phoebe, scene.VisibleMoons);
            var at = (phoebe.Position - scene.Origin!.Position) * AuKm;
            double off = scene.Layers.Lines.Where(l => SceneContent.PartOf(l.Key) == Part.Moons).Min(l => Enumerable.Range(0, l.Value.Km.Count - 1).Min(i => Off(at - l.Value.Zero, l.Value.Km[i], l.Value.Km[i + 1])));
            Assert.True(off < 0.0005 * (phoebe.Position - phoebe.Parent!.Position).Length * AuKm, $"{0.05 * k - 0.1:0.00} days: Phoebe is {off:0} km from the nearest line");
        }
    }

    /// <summary>Its dot is drawn from Core's exact place: the card's is some km off, which would be seen from nearby.</summary>
    [Theory]
    [InlineData("2 Pallas", false), InlineData("433 Eros", true)]
    public void AnAsteroidInTheMiddleIsExactlyThere(string name, bool hasAShape)
    {
        var (system, scene, _) = Load();
        var body = (Asteroid)system.Search(name, 1).Single();
        scene.Update(Date);
        int before = scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == Part.Asteroids).Sum(d => d.Value.Count);
        scene.SetOrigin(body);
        for (int k = 0; k < 3; k++) scene.Update(Date + 100); // also in the pictures after the first
        Assert.Equal(before - 1, scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == Part.Asteroids).Sum(d => d.Value.Count));
        var middle = scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == Part.Middle).ToList();
        if (hasAShape) Assert.Equal(Vector3d.Zero, scene.Balls.Single(b => b.Body == body).Ball.Km);
        else Assert.Equal(Vector3d.Zero, middle.Single().Value.Places!.Single() + middle.Single().Value.Zero);
        scene.SetOrigin(system.Sun);
        scene.Update(Date + 100);
        Assert.Equal(before, scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == Part.Asteroids).Sum(d => d.Value.Count));
        Assert.DoesNotContain(scene.Layers.Dots.Keys, k => SceneContent.PartOf(k) == Part.Middle);
    }

    [Fact]
    public void NothingJumpsWhenAnotherBodyComesToTheMiddle()
    {
        var (system, scene, _) = Load();
        LookAt(scene, system.Find("Earth")!, 0.01);
        scene.Update(Date);
        var moon = system.Find("Moon")!;
        (double X, double Y) Of(string name) => scene.Camera.Project(scene.At(system.Find(name)!))!.Value;
        var (earth, before) = (Of("Earth"), Of("Moon"));
        scene.SetOrigin(moon);
        scene.Update(Date);
        Assert.Equal(before.X, Of("Moon").X, 3);
        Assert.Equal(before.Y, Of("Moon").Y, 3);
        Assert.Equal(earth.X, Of("Earth").X, 3);
    }

    /// <summary>New catalogs: nothing of the old ones stays.</summary>
    [Fact]
    public void OtherAsteroidsTakeThePlaceOfThoseBefore()
    {
        var (system, scene, _) = Load();
        scene.Update(Date);
        system.ReplaceSmallBodies(system.SmallBodies.Where((b, k) => k % 7 == 0).ToList());
        scene.Attach(system);
        scene.Update(Date);
        Assert.Equal(system.Asteroids.Count(), scene.Layers.Dots.Where(d => SceneContent.PartOf(d.Key) == Part.Asteroids).Sum(d => d.Value.Count));
    }

    private static double Off(Vector3d p, Vector3d a, Vector3d b) => (a + (b - a) * Math.Clamp(Vector3d.Dot(p - a, b - a) / (b - a).LengthSquared, 0, 1) - p).Length;

    /// <summary>Pluto swings 2,100 km about the point that it and Charon go round, and the Earth 4,700 km: a line made some days before misses them.</summary>
    [Theory]
    [InlineData("Pluto", "Pluto", 0.001), InlineData("Charon", "Pluto", 0.001), InlineData("Earth", "Earth", 0.001), InlineData("Moon", "Earth", 0.001), InlineData("Moon", "Moon", 0.01)]
    public void TheOrbitOfTheBodyInTheMiddleGoesThroughItOnEveryDate(string middle, string of, double au)
    {
        var (system, scene, _) = Load();
        var body = system.Find(of)!;
        LookAt(scene, system.Find(middle)!, au);
        for (int day = 0; day < 8; day++)
        {
            scene.Update(Date + day * 0.7);
            var at = scene.At(body);
            double off = scene.Layers.Lines.Values.Where(l => l.Km.Count > 2).Min(l => Enumerable.Range(0, l.Km.Count - 1).Min(i => Off(at - l.Zero, l.Km[i], l.Km[i + 1])));
            Assert.InRange(off, 0, 1);
        }
    }
}
