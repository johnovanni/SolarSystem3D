using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Desktop.Scene;

namespace SolarSystem3D.Desktop.Tests;

public class NamesAndPickingTests
{
    private const double AuKm = 149_597_870.7;
    private static readonly double Date = SceneContentTests.Date;

    /// <summary>The places of names do not depend on a font here: each letter is as wide as in the old app's reckoning.</summary>
    private static Size Measure(string text, double size) => new(text.Length * size * 0.55, size + 4);

    private static List<Name> Names(SceneContent scene) => NameLayer.Place(scene, Measure);


    private static Point On(SceneContent scene, CelestialBody body) { var p = scene.Camera.Project(scene.At(body))!.Value; return new(p.X / scene.DotsPerPixel, p.Y / scene.DotsPerPixel); }

    [Theory]
    [InlineData("Sun", 13, 1), InlineData("Sun", 60, 1.5), InlineData("Jupiter", 0.02, 1), InlineData("Saturn", 0.1, 2), InlineData("Earth", 0.01, 1)]
    public void NamesDoNotOverlapAndAreInTheWindow(string at, double au, double dotsPerPixel)
    {
        var (system, scene, options) = SceneContentTests.Load(1500, 900);
        scene.DotsPerPixel = dotsPerPixel;
        options.LabelAsteroids = options.LabelComets = options.LabelIrregularMoons = true;
        SceneContentTests.LookAt(scene, system.Find(at)!, au);
        scene.Selected = system.Find("Mars");
        scene.Update(Date);
        var names = Names(scene);
        Assert.True(names.Count > 5, $"{names.Count} names");
        var window = new Rect(0, 0, 1500 / dotsPerPixel, 900 / dotsPerPixel);
        foreach (var (name, k) in names.Select((n, k) => (n, k)))
        {
            Assert.True(name.Place.Intersects(window), name.Text);
            Assert.All(names.Skip(k + 1), other => Assert.False(name.Place.Intersects(other.Place), $"{name.Text} and {other.Text}"));
        }
        Assert.Equal(names.Count, names.Select(n => n.Text).Distinct().Count());
    }

    [Theory]
    [InlineData("1P/Halley"), InlineData("2 Pallas"), InlineData("433 Eros")]
    public void ASmallBodyInTheMiddleHasItsName(string name)
    {
        var (system, scene, options) = SceneContentTests.Load(1500, 900);
        options.LabelAsteroids = options.LabelComets = true;
        SceneContentTests.LookAt(scene, system.Find(name)!, 0.5);
        scene.Update(Date);
        Assert.Equal(14, Names(scene).Single(n => n.Text == name).Size); // once, and larger than the others
        scene.Selected = scene.Origin;
        Assert.Equal(13, Names(scene).Single(n => n.Text == name).Size);
    }

    [Fact]
    public void ANameIsBesideItsBody()
    {
        var (system, scene, _) = SceneContentTests.Load(1500, 900);
        scene.DotsPerPixel = 1.5;
        SceneContentTests.LookAt(scene, system.Find("Earth")!, 0.01);
        scene.Update(Date);
        var (earth, name) = (On(scene, system.Find("Earth")!), Names(scene).Single(n => n.Text == "Earth"));
        Assert.Equal(500, earth.X, 6);
        Assert.Equal(300, earth.Y, 6);
        Assert.Equal((506, 300), (name.Place.X, name.Place.Center.Y));
    }

    [Fact]
    public void TheNameOfABodyBehindAnotherIsNotShown()
    {
        var (system, scene, _) = SceneContentTests.Load(1500, 900);
        var (earth, moon) = (system.Find("Earth")!, system.Find("Moon")!);
        scene.SetOrigin(earth);
        scene.Update(Date);
        void Stand(double side) // 30,000 km from Earth, the Moon straight behind it or a little aside
        {
            var way = -scene.At(moon).Normalized();
            scene.Camera.Pose = Drawing.ViewPose.At(Math.Atan2(way.Y, way.X) * 180 / Math.PI + side, Math.Asin(way.Z) * 180 / Math.PI, 30000);
            scene.Update(Date);
        }
        Stand(0);
        Assert.DoesNotContain(Names(scene), n => n.Text == "Moon");
        Assert.Contains(Names(scene), n => n.Text == "Earth");
        scene.Selected = moon;
        Assert.DoesNotContain(Names(scene), n => n.Text == "Moon");
        Assert.Null(NameLayer.SelectionPlace(scene));
        Stand(16);
        Assert.Contains(Names(scene), n => n.Text == "Moon");
        Assert.NotNull(NameLayer.SelectionPlace(scene));
    }

    public static TheoryData<string, string> NameSwitches() => new()
    {
        { "LabelPlanets", "Saturn" }, { "LabelDwarfPlanets", "Pluto" }, { "ShowDwarfPlanets", "Pluto" }, { "ShowEclipticGrid", "20 AU" },
    };

    [Theory, MemberData(nameof(NameSwitches))]
    public void ASwitchTakesNamesAway(string name, string without)
    {
        var (system, scene, options) = SceneContentTests.Load(1500, 900);
        SceneContentTests.LookAt(scene, system.Sun, 100);
        scene.Update(Date);
        Assert.Contains(Names(scene), n => n.Text == without);
        options.GetType().GetProperty(name)!.SetValue(options, false);
        scene.Update(Date);
        Assert.DoesNotContain(Names(scene), n => n.Text == without);
    }

    [Fact]
    public void MoonsAsteroidsAndCometsAreNamedWhenAskedFor()
    {
        var (system, scene, options) = SceneContentTests.Load(1500, 900);
        SceneContentTests.LookAt(scene, system.Find("Jupiter")!, 0.3);
        List<string> Now() { scene.Update(Date); return [.. Names(scene).Select(n => n.Text)]; }
        var irregular = system.Moons.Where(m => m.IsIrregular).Select(m => m.Name).ToHashSet();
        Assert.Contains("Callisto", Now());
        Assert.DoesNotContain(Now(), irregular.Contains);
        options.LabelIrregularMoons = true;
        Assert.Contains(Now(), irregular.Contains);
        options.LabelMoons = false;
        Assert.DoesNotContain("Callisto", Now());
        SceneContentTests.LookAt(scene, system.Sun, 6);
        var (asteroids, comets) = (system.Asteroids.Select(a => a.Name).ToHashSet(), system.Comets.Select(c => c.Name).ToHashSet());
        Assert.DoesNotContain(Now(), n => asteroids.Contains(n) || comets.Contains(n));
        options.LabelAsteroids = true;
        Assert.InRange(Now().Count(asteroids.Contains), 10, 40);
        options.LabelComets = true;
        Assert.InRange(Now().Count(comets.Contains), 3, 30);
    }

    // ------------------------------------------------------------------ clicks

    /// <summary>The picture is slid, so that the globe is far from the middle.</summary>
    [Theory]
    [InlineData(1.0), InlineData(1.5)]
    public void AClickOnASlidGlobePicksIt(double dotsPerPixel)
    {
        var (system, scene, _) = SceneContentTests.Load(1500, 900);
        scene.DotsPerPixel = dotsPerPixel;
        var earth = system.Find("Earth")!;
        SceneContentTests.LookAt(scene, earth, 0.0004);
        scene.Camera.Slide(560, -200);
        scene.Update(Date);
        var at = On(scene, earth);
        Assert.Equal((1310, 250), (Math.Round(at.X * dotsPerPixel, 1), Math.Round(at.Y * dotsPerPixel, 1)));
        double radius = scene.PixelsAcross(earth.RadiusKm, default);
        Assert.InRange(radius * dotsPerPixel, 100, 400);
        Assert.Equal(earth, Picker.At(scene, at));
        Assert.Equal(earth, Picker.At(scene, at + new Vector(-0.95 * radius, 0)));
        Assert.Null(Picker.At(scene, at + new Vector(-radius - 30, 0)));
        Assert.Null(Picker.At(scene, new(750 / dotsPerPixel, 800 / dotsPerPixel)));
    }

    [Fact]
    public void AClickNearADotPicksItsBody()
    {
        var (system, scene, options) = SceneContentTests.Load(1500, 900);
        SceneContentTests.LookAt(scene, system.Sun, 100);
        scene.Update(Date);
        var pluto = system.Find("Pluto")!;
        Assert.Equal(pluto, Picker.At(scene, On(scene, pluto) + new Vector(1, 1)));
        options.ShowDwarfPlanets = false;
        scene.Update(Date);
        Assert.NotEqual(pluto, Picker.At(scene, On(scene, pluto)));
        SceneContentTests.LookAt(scene, system.Sun, 3);
        options.ShowComets = false;
        scene.Update(Date + 200); // the card moves the asteroids: Core's places are still those of another date
        var vesta = system.Search("4 Vesta", 1).Single();
        vesta.UpdatePosition(Date + 200);
        var at = On(scene, vesta);
        vesta.UpdatePosition(Date);
        Assert.Equal(vesta, Picker.At(scene, at));
        options.ShowAsteroids = false;
        scene.Update(Date + 200);
        Assert.NotEqual(vesta, Picker.At(scene, at));
    }

    [Fact]
    public void AClickOnAGlobeDoesNotPickWhatIsBehindIt()
    {
        var (system, scene, _) = SceneContentTests.Load(1500, 900);
        var (earth, moon) = (system.Find("Earth")!, system.Find("Moon")!);
        scene.SetOrigin(earth);
        scene.Update(Date);
        var way = -scene.At(moon).Normalized();
        scene.Camera.Pose = Drawing.ViewPose.At(Math.Atan2(way.Y, way.X) * 180 / Math.PI + 2, Math.Asin(way.Z) * 180 / Math.PI, 30000);
        scene.Update(Date);
        Assert.Contains(moon, scene.VisibleMoons);
        Assert.Equal(earth, Picker.At(scene, On(scene, moon)));
        scene.Camera.Longitude += 180; // now the Moon is behind the eye, and then in front of Earth
        scene.Camera.DistanceKm = 900_000;
        scene.Update(Date);
        Assert.Equal(moon, Picker.At(scene, On(scene, moon)));
    }
}
