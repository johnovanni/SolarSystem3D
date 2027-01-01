using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Stars;
using Avalonia;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Sky;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>The sky behind the bodies: what is in it, the names, a click on a star, and other star sets.</summary>
public class StarSkyTests
{
    private static DateTime Utc(string date) => DateTime.SpecifyKind(DateTime.Parse(date, CultureInfo.InvariantCulture), DateTimeKind.Utc);

    internal static (MainViewModel Vm, SceneContent Scene, SceneController To) Load(string date = "2026-12-31", string? folder = null)
    {
        var vm = new MainViewModel(SceneContentTests.BuiltIn);
        vm.Clock.Utc = Utc(date);
        vm.Clock.IsRunning = false;
        var scene = new SceneContent(vm.Display, starFolder: folder);
        scene.Camera.Resize(1200, 800);
        var to = new SceneController(vm, scene) { NotesAtOnce = true };
        to.Attach(new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out var report), report);
        while (to.IsMoving) Picture(to); // the view flies to where the app starts
        vm.Display.ShowStars = true;
        Picture(to);
        return (vm, scene, to);
    }

    private static void Picture(SceneController to) => to.Frame(TimeSpan.FromSeconds(0.02));

    /// <summary>Looks past Neptune at a star, which is six degrees to its side.</summary>
    internal static void LookAt(SceneContent scene, Vector3d way)
    {
        scene.SetOrigin(scene.System!.Find("Neptune")!);
        scene.Camera.Pose = ViewPose.At(Math.Atan2(-way.Y, -way.X) * 180 / Math.PI + 6, Math.Asin(-way.Z) * 180 / Math.PI, 40 * 149_597_870.7);
    }

    private static Vector3d Way(SceneContent scene, string star) => scene.Stars.WayTo(scene.Stars.Set!.Stars.Single(s => s.Name == star));
    private static Point? Place(SceneContent scene, Vector3d way) => new Sight(scene).Visible(scene.Camera.EyeKm + way * 1e15);
    private static List<Name> Names(SceneContent scene) => NameLayer.Place(scene, (t, s) => new(t.Length * s * 0.55, s * 1.3));

    // ------------------------------------------------------------------ what is there

    [Fact]
    public void TheSkyIsThereOnlyWhenAskedFor()
    {
        var (vm, scene, to) = Load();
        Assert.Equal((2849, 2), (scene.Layers.Sky!.Stars.Count, scene.Layers.Sky.Lines.Count));
        Assert.Equal(1, scene.Layers.Sky.Strength);
        vm.Display.ShowConstellations = true;
        Picture(to);
        Assert.Equal(3, scene.Layers.Sky.Lines.Count); // the constellations, the way the Sun goes, and the ecliptic
        Assert.Equal(743 * 2, scene.Layers.Sky.Lines[0].Pairs.Count);
        vm.Display.ShowStars = false;
        Picture(to);
        Assert.Null(scene.Layers.Sky);
        Assert.Equal("", vm.Missions.StarNote);
    }

    /// <summary>With the backdrop off no file is even read.</summary>
    [Fact]
    public void NothingIsReadUntilItIsAskedFor()
    {
        var scene = SceneContentTests.Load().Scene;
        scene.Update(SceneContentTests.Date);
        Assert.Null(scene.Stars.Set);
        Assert.Null(scene.Layers.Sky);
    }

    /// <summary>The lists stay the same ones, so that the card gets them once: they change with the year, and with what is asked for.</summary>
    [Fact]
    public void TheListsAreMadeAgainOnlyWithTheYear()
    {
        var (vm, scene, to) = Load("2026-10-02");
        var sky = scene.Layers.Sky!;
        vm.Clock.Utc = Utc("2027-03-01");
        LookAt(scene, new(0, 1, 0));
        vm.Display.StarBrightness = 1.4;
        Picture(to);
        Assert.Same(sky.Stars, scene.Layers.Sky!.Stars);
        Assert.Same(sky.Lines, scene.Layers.Sky.Lines);
        Assert.Equal(1.4, scene.Layers.Sky.StarStrength);
        vm.Clock.Utc = Utc("2040-03-01");
        Picture(to);
        Assert.NotSame(sky.Stars, scene.Layers.Sky.Stars);
        Assert.Same(sky.Lines, scene.Layers.Sky.Lines); // the ecliptic stays
        int k = scene.Stars.Set!.Stars.ToList().FindIndex(s => s.Name == "Arcturus");
        Assert.InRange((sky.Stars[k].Direction - scene.Layers.Sky.Stars[k].Direction).Length * 206265, 26, 33); // 2.28 seconds of arc a year, for 13 years
    }

    /// <summary>Published places (J2000) turned to the ecliptic: longitude and latitude in degrees, from the same places by hand, for the year 2000.</summary>
    [Theory]
    [InlineData("Sirius", 104.08, -39.61)] [InlineData("Regulus", 149.83, 0.46)] [InlineData("Spica", 203.84, -2.05)] [InlineData("Antares", 249.76, -4.57)] [InlineData("Aldebaran", 69.79, -5.47)]
    [InlineData("Vega", 285.32, 61.73)] [InlineData("Polaris", 88.57, 66.10)] [InlineData("Canopus", 104.96, -75.82)] [InlineData("Pollux", 113.22, 6.68)] [InlineData("Fomalhaut", 333.86, -21.13)]
    public void BrightStarsAreWhereTheyArePublished(string name, double longitude, double latitude)
    {
        var (_, scene, _) = Load("2000-01-01 12:00");
        var seen = new SeenFromEarth(Way(scene, name));
        Assert.InRange(seen.LongitudeDeg - longitude, -0.02, 0.02);
        Assert.InRange(seen.LatitudeDeg - latitude, -0.02, 0.02);
    }

    [Fact]
    public void NoStarIsLikeTheDotOfAMoon()
    {
        var (vm, scene, to) = Load();
        foreach (double marker in new[] { 0.5, 1, 3 })
        {
            (vm.Display.MarkerSize, vm.Display.StarBrightness) = (marker, 2);
            scene.DotsPerPixel = 1.5;
            Picture(to);
            var sky = scene.Layers.Sky!;
            Assert.InRange(sky.Stars.Max(s => s.Size) * sky.StarSize, 0, 3.5 * marker * 1.5 - 0.01);
            Assert.All(sky.Stars, s => Assert.InRange(Math.Max(s.Color.R, Math.Max(s.Color.G, s.Color.B)) - Math.Min(s.Color.R, Math.Min(s.Color.G, s.Color.B)), 0, 95)); // nearly white: Aldebaran in its full color looks like an asteroid of the main belt
            Assert.All(sky.Stars, s => Assert.InRange(s.Strength, 0.5, 0.95));
        }
    }

    [Fact]
    public void TheEclipticGoesRoundWithAMarkEvery30Degrees()
    {
        var (_, scene, _) = Load();
        var pairs = scene.Layers.Sky!.Lines[^1].Pairs;
        var flat = Enumerable.Range(0, pairs.Count / 2).Where(k => pairs[2 * k].Z == 0).ToList();
        var marks = Enumerable.Range(0, pairs.Count / 2).Except(flat).ToList();
        Assert.Equal(12, marks.Count);
        Assert.Equal(Enumerable.Range(0, 12).Select(k => 30.0 * k), marks.Select(k => Math.Round(new SeenFromEarth(((pairs[2 * k] + pairs[2 * k + 1]) * 0.5).Normalized()).LongitudeDeg, 6) % 360).Order());
        Assert.InRange(flat.Sum(k => (pairs[2 * k] - pairs[2 * k + 1]).Length) * 180 / Math.PI, 150, 250); // dashed
        Assert.All(pairs, p => Assert.Equal(1, p.Length, 9));
    }

    // ------------------------------------------------------------------ names

    [Fact]
    public void StarsAndConstellationsHaveNamesWhenAskedFor()
    {
        var (vm, scene, to) = Load();
        LookAt(scene, Way(scene, "Bellatrix"));
        Picture(to);
        List<string> Now() { Picture(to); return [.. Names(scene).Select(n => n.Text)]; }
        Assert.DoesNotContain("Orion", Now());
        Assert.DoesNotContain("Rigel", Now());
        vm.Display.ShowConstellations = true;
        Assert.Contains("Orion", Now());
        Assert.DoesNotContain("Rigel", Now());
        vm.Display.LabelStars = true;
        foreach (string name in new[] { "Orion", "Rigel", "Betelgeuse", "Aldebaran" }) Assert.Contains(name, Now());
        vm.Display.ShowStars = false;
        Assert.DoesNotContain("Orion", Now());
        Assert.DoesNotContain("Rigel", Now());
    }

    [Fact]
    public void TheMarksOfTheEclipticSayTheirDegrees()
    {
        var (_, scene, to) = Load();
        LookAt(scene, new(Math.Cos(Math.PI / 6), Math.Sin(Math.PI / 6), 0));
        Picture(to);
        Assert.Contains("Ecliptic 30°", Names(scene).Select(n => n.Text));
    }

    /// <summary>The name of a body goes before that of a star behind it.</summary>
    [Fact]
    public void BodiesHaveTheirNamesBeforeStars()
    {
        var (vm, scene, to) = Load();
        (vm.Display.LabelStars, vm.Display.ShowConstellations) = (true, true);
        Picture(to);
        var with = Names(scene);
        vm.Display.ShowStars = false;
        Picture(to);
        var without = Names(scene);
        Assert.Equal(without, with.Take(without.Count));
        Assert.True(with.Count > without.Count + 5);
    }

    /// <summary>Every constellation has its name near its own lines, also Serpens, which is in two parts.</summary>
    [Fact]
    public void EveryConstellationHasItsNameNearItsLines()
    {
        var (_, scene, _) = Load();
        var places = scene.Stars.FigureNames.ToDictionary(f => f.Name, f => f.Way);
        Assert.Equal(88, places.Count);
        foreach (var figure in scene.Stars.Set!.Figures)
        {
            var ends = figure.Lines.SelectMany(l => new[] { l.From, l.To }).Select(id => scene.Stars.WayTo(scene.Stars.Set.Find(id)!));
            Assert.InRange(ends.Min(e => (e - places[figure.Name]).Length) * 180 / Math.PI, 0, 12);
        }
    }

    // ------------------------------------------------------------------ a click

    [Fact]
    public void AClickOnAStarSaysWhatItIs()
    {
        var (vm, scene, to) = Load();
        vm.SelectedBody = scene.System!.Find("Mars");
        LookAt(scene, Way(scene, "Aldebaran"));
        Picture(to);
        var at = Place(scene, Way(scene, "Aldebaran"))!.Value;
        to.Click(new(at.X + 3, at.Y - 2));
        Assert.Null(vm.SelectedBody);
        Assert.Equal(("Aldebaran", "Star, not in the Solar System"), (vm.SelectedTitle, vm.SelectedType));
        string Fact(string label) => vm.InfoRows.Single(r => r.Label == label).Value;
        Assert.Equal("In Taurus, 5.5° south of the ecliptic", Fact("Seen from Earth"));
        Assert.Equal("0.9", Fact("Magnitude")[..3]);
        Assert.Matches(@"^6[567]\.\d light-years$", Fact("Distance"));
        Picture(to);
        var ring = NameLayer.SelectionPlace(scene)!.Value;
        Assert.InRange(Point.Distance(ring, at), 0, 0.5);
        Assert.Contains(Names(scene), n => n.Text == "Aldebaran" && n.Color == Palette.Selection);

        // A body takes its place, and a star with no stars shown has no ring.
        to.Click(new(5, 5));
        Assert.Equal("Aldebaran", vm.SelectedTitle);
        vm.Display.ShowStars = false;
        Picture(to);
        Assert.Null(NameLayer.SelectionPlace(scene));
        vm.SelectedBody = scene.System.Find("Mars");
        Assert.Null(vm.SelectedPlace);
        Assert.Null(scene.Stars.Selected);
        Assert.Equal("Mars", vm.SelectedTitle);
    }

    [Fact]
    public void ABodyIsMeantBeforeAStarAndNoStarBehindAPlanet()
    {
        var (vm, scene, to) = Load();
        var neptune = scene.System!.Find("Neptune")!;
        scene.SetOrigin(neptune);
        var way = Way(scene, "Aldebaran");
        scene.Camera.Pose = ViewPose.At(Math.Atan2(-way.Y, -way.X) * 180 / Math.PI, Math.Asin(-way.Z) * 180 / Math.PI, 3 * neptune.RadiusKm); // the star is behind the middle of the planet
        Picture(to);
        to.Click(new(600, 400));
        Assert.Equal((neptune, null), (vm.SelectedBody, vm.SelectedPlace));
        Assert.Null(scene.Stars.At(new(600, 400)));
    }

    // ------------------------------------------------------------------ air

    [Fact]
    public void ThereAreNoStarsByDayOnTheGround()
    {
        var (vm, scene, to) = Load("2026-12-31 17:00");
        var earth = scene.System!.Find("Earth")!;
        scene.SetOrigin(earth);
        var sun = (scene.System.Sun.Position - earth.Position).Normalized();
        double Shown(Vector3d side, double radii)
        {
            scene.Camera.Place(side * (earth.RadiusKm * radii), scene.Camera.LookKm, scene.Camera.UpKm);
            scene.Update();
            return scene.Layers.Sky?.Strength ?? 0;
        }
        Assert.Equal((0, 1, 1), (Shown(sun, 1.0035), Shown(sun * -1, 1.0035), Shown(sun, 1.05)));
        vm.Display.ShowEarthAir = false; // then there is nothing that hides them
        Assert.Equal(1, Shown(sun, 1.0035));
    }

    /// <summary>A planet before the Sun is looked at with stars, but without lines and names, which are only signs.</summary>
    [Fact]
    public void BesideTheSunThereAreOnlyStars()
    {
        var (vm, scene, to) = Load("2032-11-13 08:54");
        (vm.Display.ShowConstellations, vm.Display.LabelStars) = (true, true);
        var earth = scene.System!.Find("Earth")!;
        vm.SelectedBody = earth;
        vm.Sky.Show(Core.Eclipses.EclipseFinder.Crossing(earth, scene.System.Find("Mercury")!, AstroTime.ToJulianDayTT(Utc("2032-11-10")), true)!);
        for (int k = 0; k < 40; k++) to.Frame(TimeSpan.FromSeconds(0.05));
        Assert.NotNull(scene.Watched);
        Assert.Empty(scene.Layers.Sky!.Lines);
        Assert.NotEmpty(scene.Layers.Sky.Stars);
        Assert.DoesNotContain(Names(scene), n => n.Text.StartsWith("Ecliptic") || n.Text == "Libra");
    }

    // ------------------------------------------------------------------ the promises to the games

    private static readonly StarSet Made = new("Another sky", [new(1, "Aa", "", 10, 20, 12, 0, 0, 1, null), new(2, "", "2 Bb", 30, -20, null, 0, 0, 3, 0.6)], [new("Xx", "The Kite", [(1, 2)])]);

    [Fact]
    public void AnotherSkyCanTakeThePlaceOfThisOneWhileItRuns()
    {
        var (vm, scene, to) = Load();
        (vm.Display.ShowConstellations, vm.Display.LabelStars) = (true, true);
        scene.Stars.Use(Made);
        Picture(to);
        Assert.Equal((2, 2, null), (scene.Layers.Sky!.Stars.Count, scene.Layers.Sky.Lines[0].Pairs.Count, scene.Layers.Sky.Picture));
        LookAt(scene, scene.Stars.WayTo(Made.Stars[0]));
        Picture(to);
        Assert.Contains(Names(scene), n => n.Text == "Aa");
        scene.Stars.Use(new("Bare", [Made.Stars[1]])); // no figures and no picture
        Picture(to);
        Assert.Equal((1, 1), (scene.Layers.Sky.Stars.Count, scene.Layers.Sky.Lines.Count));
        scene.Stars.Use(null); // the app's own again
        Picture(to);
        Assert.Equal(2849, scene.Layers.Sky.Stars.Count);
    }

    [Fact]
    public void ASetWithAMistakeIsSaidOnScreenAndTheAppGoesOn()
    {
        string folder = Directory.CreateTempSubdirectory("SolarSystem3D-stars-").FullName;
        try
        {
            Made.Save(folder);
            string file = Path.Combine(folder, "stars.tsv");
            File.WriteAllText(file, File.ReadAllText(file).Replace("\t12\t", "\tfar\t"));
            var (vm, scene, to) = Load(folder: folder);
            Assert.StartsWith("The stars cannot be shown: stars.tsv, line 2: ", vm.Missions.StarNote);
            Assert.True(vm.Missions.HasNotes);
            Assert.Null(scene.Layers.Sky);
            Assert.NotEmpty(scene.Balls);
            vm.Display.ShowStars = false;
            Picture(to);
            Assert.Equal("", vm.Missions.StarNote);
        }
        finally { Directory.Delete(folder, true); }
        var gone = Load(folder: folder);
        Assert.StartsWith("The stars cannot be shown: ", gone.Vm.Missions.StarNote);
    }

    /// <summary>The Milky Way is read when there is a card to draw it.</summary>
    [Fact]
    public void TheMilkyWayComesWithTheCard() => Screen.Run(async () =>
    {
        var window = await MainWindowTests.Show(1200, 800);
        window.Vm.Display.ShowStars = true;
        await Screen.Until(() => window.Content3D.Layers.Sky?.Picture is not null && window.Content3D.Stars.IsIdle, "the Milky Way");
        Assert.Equal((2048, 1024), (window.Content3D.Layers.Sky!.Picture!.Width, window.Content3D.Layers.Sky.Picture.Height));
        window.Close();
    });
}
