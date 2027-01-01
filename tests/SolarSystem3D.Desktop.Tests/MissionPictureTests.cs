using System.Globalization;
using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.App.Missions;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>A spacecraft in the picture: its mark, its name, its path, and what it passes.</summary>
public class MissionPictureTests
{
    private const double AuKm = 149_597_870.7;
    private static readonly Func<string, double, Size> Measure = (text, size) => new(text.Length * size * 0.55, size * 1.3);

    private static double Jd(string utc) => AstroTime.ToJulianDayTT(DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal));

    /// <summary>A mission on a date, with its craft in the middle, seen from so many km away.</summary>
    private static (SceneContent Scene, Spacecraft Craft, List<Name> Names) Show(string mission, string utc, double km, Vector3d? way = null, PathFrame frame = PathFrame.Flyby)
    {
        var (system, scene, _) = SceneContentTests.Load(1200, 800);
        var all = MissionCatalog.All.Single(m => m.Id == mission).Craft.Select(c => Spacecraft.For(c, system)).ToList();
        scene.MoveBodies(Jd(utc));
        scene.Mission.Show(all[0], frame, null, all[1..]);
        scene.SetOrigin(all[0]);
        LookAlong(scene, way ?? (system.Sun.Position - all[0].Position).Normalized(), km);
        return (scene, all[0], NameLayer.Place(scene, Measure));
    }

    private static void LookAlong(SceneContent scene, Vector3d way, double km)
    {
        scene.Camera.Place(way * -km, way, RideUp(way));
        scene.Update(scene.JdTT);
    }

    private static Vector3d RideUp(Vector3d way) => Vector3d.Cross(Vector3d.Cross(way, new(0, 0, 1)), way).Normalized();

    private static IReadOnlyList<Vector3d> Line(SceneContent scene, PathPart part) =>
        scene.Layers.Lines.Where(l => SceneContent.PartOf(l.Key) == Part.Mission && (l.Key & 0xFF) == (int)part).Select(l => l.Value.Km).SingleOrDefault() ?? [];

    [Fact]
    public void ACraftHasItsMarkItsNameAndItsPath()
    {
        var (scene, craft, names) = Show("voyager-2", "1989-08-25T10:00:00Z", 5000);
        var at = scene.Mission.Marks().Craft!.Value;
        Assert.Equal(600, at.X, 0.5);
        Assert.Equal(400, at.Y, 0.5);
        var name = Assert.Single(names, n => n.Text == "Voyager 2");
        Assert.True(name.IsBacked);
        Assert.InRange(name.Place.X, 608, 620);
        var (past, future) = (Line(scene, PathPart.Past), Line(scene, PathPart.Future));
        Assert.True(past.Count > 10 && future.Count > 10, $"{past.Count} and {future.Count} points");
        Assert.Equal(0, past.Count % 2);
        Assert.InRange(past.Min(p => p.Length), 0, 0.01); // km: it runs through the craft
        Assert.InRange(future.Min(p => p.Length), 0, 0.01);
        Assert.Contains(names, n => n.Text == "Neptune" || n.Text == "Triton"); // others still have theirs
        Assert.NotNull(craft);
    }

    [Fact]
    public void AfterTheMissionNothingOfItIsLeft()
    {
        var (scene, _, _) = Show("bepicolombo", "2021-10-01T23:00:00Z", 5000);
        Assert.NotEmpty(scene.Layers.Lines.Keys.Where(k => SceneContent.PartOf(k) == Part.Mission));
        scene.SetOrigin(scene.System!.Sun);
        scene.Mission.Hide();
        scene.Update(scene.JdTT);
        Assert.Empty(scene.Layers.Lines.Keys.Where(k => SceneContent.PartOf(k) == Part.Mission));
        Assert.Null(scene.System.Craft);
        Assert.Null(scene.Mission.Marks().Craft);
        Assert.DoesNotContain(NameLayer.Place(scene, Measure), n => n.IsBacked);
    }

    /// <summary>Before its path, and while it is out of view, there is no mark.</summary>
    [Fact]
    public void ACraftThatIsNotThereHasNoMark()
    {
        var (scene, craft, _) = Show("voyager-2", "1989-08-25T10:00:00Z", 5000);
        LookAlong(scene, new(0, 1, 0), 5000);
        scene.Camera.Place(new(5000, 0, 0), new(1, 0, 0), new(0, 0, 1)); // it is behind the eye
        Assert.Null(scene.Mission.Marks().Craft);
        scene.Update(Jd("1970-01-01"));
        Assert.False(craft.HasPosition);
        LookAlong(scene, new(0, 1, 0), 5000);
        Assert.Null(scene.Mission.Marks().Craft);
        Assert.DoesNotContain(NameLayer.Place(scene, Measure), n => n.Text == "Voyager 2");
    }

    /// <summary>Where a craft struck the ground its mark stays, with its name and a pin, and turns with the ground: its path is gone by then (the owner, 2026-12-28).</summary>
    [Fact]
    public void ACraftThatStruckTheGroundLeavesItsMarkThere()
    {
        var (scene, craft, _) = Show("messenger", "2015-04-30T18:00:00Z", 5000);
        var mercury = scene.System!.Body("199");
        foreach (double days in new[] { 0.01, 5, 40 })
        {
            scene.Update(craft.Track.EndJd + days);
            scene.SetOrigin(mercury);
            scene.Update(scene.JdTT);
            LookAlong(scene, craft.StruckAt!.FromCenterAt(scene.JdTT).Normalized() * -1, 20_000);
            var marks = scene.Mission.Marks();
            Assert.NotNull(marks.Craft);
            Assert.True(marks.IsLanded);
            Assert.Equal(600, marks.Craft!.Value.X, 1.0);
            Assert.Equal(400, marks.Craft.Value.Y, 1.0);
            Assert.Contains(NameLayer.Place(scene, Measure), n => n.Text == "MESSENGER");
            LookAlong(scene, craft.StruckAt!.FromCenterAt(scene.JdTT).Normalized(), 20_000);
            Assert.Null(scene.Mission.Marks().Craft); // round the edge
        }
    }

    /// <summary>With the planet between: hidden as soon as it is round the edge, and in view again on this side.</summary>
    [Theory]
    [InlineData("voyager-2", "1989-08-25T04:30:00Z", "899"), InlineData("juno", "2026-05-01T00:00:00Z", "599"), InlineData("dawn", "2016-01-01T00:00:00Z", "ceres"), InlineData("magellan", "1991-01-15T00:00:00Z", "299")]
    public void ACraftBehindItsPlanetIsHidden(string mission, string utc, string planet)
    {
        var (scene, craft, _) = Show(mission, utc, 1000);
        var body = scene.System!.AllBodies.First(b => b.Id == planet || b.Name.Equals(planet, StringComparison.OrdinalIgnoreCase));
        Assert.True(craft.HasPosition);
        scene.SetOrigin(body);
        var out_ = (craft.Position - body.Position).Normalized();
        double far = (craft.Position - body.Position).Length * AuKm;
        LookAlong(scene, out_, 20 * body.RadiusKm + far); // from the other side
        Assert.Null(scene.Mission.Marks().Craft);
        LookAlong(scene, out_ * -1, 20 * body.RadiusKm + far);
        Assert.NotNull(scene.Mission.Marks().Craft);
    }

    [Fact]
    public void TheOtherCraftHasARingOfItsOwn()
    {
        // After the arrival at Mercury the two go round it each on its own way.
        var (scene, craft, _) = Show("bepicolombo", "2026-11-01T00:00:00Z", 20_000);
        for (int day = 0; day < 400 && !scene.System!.OtherCraft.Single().HasPosition; day++) scene.MoveBodies(scene.JdTT + 1);
        LookAlong(scene, (scene.System!.Sun.Position - craft.Position).Normalized(), 20_000);
        for (int step = 0; step < 48 && scene.Mission.Marks().Others.Count == 0; step++) scene.Update(scene.JdTT + 0.02); // it can be behind Mercury
        var marks = scene.Mission.Marks();
        var names = NameLayer.Place(scene, Measure);
        var other = scene.System!.OtherCraft.Single();
        Assert.Single(marks.Others);
        Assert.Contains(names, n => n.Text == other.Name && n.IsBacked);
        Assert.NotEmpty(Line(scene, PathPart.Others));
        Assert.All(names.SelectMany((a, i) => names.Skip(i + 1).Select(b => (a, b))), p => Assert.False(p.a.Place.Intersects(p.b.Place), $"{p.a.Text} over {p.b.Text}"));
    }

    [Fact]
    public void AClickOnTheMarkMeansTheCraftAlsoInFrontOfAPlanet()
    {
        var (scene, craft, _) = Show("voyager-2", "1989-08-25T04:30:00Z", 5000);
        LookAlong(scene, (scene.System!.Find("Neptune")!.Position - craft.Position).Normalized(), 5000);
        Assert.Same(craft, Picker.At(scene, new(600, 400)));
        Assert.Same(craft, Picker.At(scene, new(609, 400)));
        Assert.Equal("Neptune", Picker.At(scene, new(612, 400))?.Name);
    }

    /// <summary>What a mission passes shows with its name, whatever the switches for asteroids say, and once only.</summary>
    [Theory]
    [InlineData("new-horizons", "2019-01-01T05:00:00Z", "Arrokoth"), InlineData("dawn", "2011-07-20T00:00:00Z", "Vesta")]
    public void AnAsteroidThatIsPassedShows(string mission, string utc, string name)
    {
        var (scene, craft, _) = Show(mission, utc, 5000);
        var asteroid = scene.System!.PassedSmallBodies.Single(b => b.Name.Contains(name));
        scene.Options.ShowAsteroids = false;
        LookAlong(scene, (asteroid.Position - craft.Position).Normalized(), 5000);
        Assert.DoesNotContain(scene.Balls, b => b.Body == asteroid);
        scene.PassedAsteroids = [asteroid.Id];
        scene.Update(scene.JdTT);
        Assert.Single(scene.Balls, b => b.Body == asteroid);
        Assert.Contains(NameLayer.Place(scene, Measure), n => n.Text == asteroid.Name);
        // With all of them on, it is not among the others too.
        scene.Options.ShowAsteroids = true;
        scene.Update(scene.JdTT);
        Assert.Single(scene.Balls, b => b.Body == asteroid);
        Assert.DoesNotContain(scene.Layers.Dots, d => SceneContent.PartOf(d.Key) == Part.Asteroids && d.Value.Orbits?.Any(o => ReferenceEquals(o.Orbit, asteroid.Orbit)) == true);
        scene.PassedAsteroids = [];
        scene.Update(scene.JdTT);
        Assert.DoesNotContain(scene.Balls, b => b.Body == asteroid);
    }

    /// <summary>From nearby a comet or an asteroid is a ball of rock, also if its shape is not known. Bright blue is only for a comet's dot.</summary>
    [Theory]
    [InlineData("giotto", "1992-07-10T15:18:00Z", "Grigg-Skjellerup"), InlineData("giotto", "1986-03-14T00:03:00Z", "Halley"), InlineData("lucy", "2027-08-12T12:00:00Z", "Eurybates")]
    public void AWorldThatIsPassedIsOfRock(string mission, string utc, string name)
    {
        var (scene, _, _) = Show(mission, utc, 5000);
        var world = scene.System!.PassedSmallBodies.Single(b => b.Name.Contains(name));
        scene.PassedAsteroids = [world.Id];
        scene.SetOrigin(world);
        LookAlong(scene, new(1, 0, 0), world.RadiusKm * 10);
        scene.Update(scene.JdTT);
        Assert.Equal(Palette.RockBall, scene.Balls.Single(b => b.Body == world).Ball.Color);
    }

    /// <summary>During a mission every asteroid, comet and dwarf planet that it goes to has its orbit in the picture, whatever the switches say, and the line goes through it (SS-078).</summary>
    [Theory]
    [InlineData("near", "1997-06-27T12:00:00Z", "20000253", "20000433"), InlineData("dawn", "2009-01-01T00:00:00Z", "20000004", "2000001"), InlineData("rosetta", "2014-08-06T09:00:00Z", "20002867", "20000021", "1000012")]
    public void TheWorldsOfAMissionHaveTheirOrbits(string mission, string utc, params string[] ids)
    {
        var (scene, _, _) = Show(mission, utc, 5000);
        scene.Options.ShowAsteroids = scene.Options.ShowComets = scene.Options.ShowDwarfPlanets = false;
        ids = [.. ids.Select(id => scene.System!.DwarfPlanets.FirstOrDefault(d => d.Name == "Ceres") is { } ceres && id == "2000001" ? ceres.Id : id)];
        Assert.Empty(Orbits());
        scene.MissionWorlds = ids;
        scene.Update(scene.JdTT);
        Assert.Equal(ids.Length, Orbits().Count);
        foreach (string id in ids)
        {
            var world = scene.WorldOf(id)!;
            world.UpdatePosition(scene.JdTT);
            var at = world.Position * 149_597_870.7;
            double off = Orbits().Min(l => Enumerable.Range(0, l.Km.Count - 1).Min(k => Off(at, l.Km[k], l.Km[k + 1])));
            Assert.True(off < 1000, $"{world.Name} is {off:#,0} km from its line");
        }
        // The one that is picked has the bright line of any body that is picked, and not this one too.
        scene.Selected = scene.WorldOf(ids[0]);
        scene.Options.ShowSelectedOrbit = true;
        scene.Update(scene.JdTT);
        Assert.Equal(ids.Length - 1, Orbits().Count);
        scene.Mission.Hide();
        Assert.Empty(scene.MissionWorlds);

        List<LineLayer> Orbits() => [.. scene.Layers.Lines.Where(l => SceneContent.PartOf(l.Key) == Part.Worlds).Select(l => l.Value)];
    }

    /// <summary>
    /// The orbit of a world that is far away is not worked out for every picture: in Galileo's cruise that took more time than all the rest. Meanwhile the world stays on its line, and near the craft it is made for each date.
    /// </summary>
    [Fact]
    public void TheOrbitOfAWorldFarAwayIsKeptForAWhile()
    {
        var (scene, _, _) = Show("galileo", "1990-06-01T00:00:00Z", 5000);
        scene.MissionWorlds = ["20000951"]; // Gaspra
        var gaspra = scene.WorldOf("20000951")!;
        IReadOnlyList<Vector3d> At(double jd) { scene.Update(jd); return scene.Layers.Lines.Single(l => SceneContent.PartOf(l.Key) == Part.Worlds).Value.Km; }
        double start = scene.JdTT;
        var line = At(start);
        Assert.Same(line, At(start + 1.0 / 24));
        for (double days = 0; days < 30; days += 0.7)
        {
            line = At(start + days);
            gaspra.UpdatePosition(scene.JdTT);
            var at = gaspra.Position * 149_597_870.7;
            double off = Enumerable.Range(0, line.Count - 1).Min(k => Off(at, line[k], line[k + 1])), far = (scene.At(gaspra) - scene.Camera.EyeKm).Length;
            Assert.True(off < 1e-5 * far, $"after {days:F1} days {off:#,0} km from its line, seen from {far:#,0} km");
        }
        var (near, _, _) = Show("galileo", "1991-10-29T20:00:00Z", 5000);
        (scene, start) = (near, near.JdTT);
        scene.MissionWorlds = ["20000951"];
        line = At(start);
        Assert.NotSame(line, At(start + 1.0 / 1440));
    }

    private static double Off(Vector3d p, Vector3d a, Vector3d b)
    {
        var way = b - a;
        return (p - (a + way * Math.Clamp(Vector3d.Dot(p - a, way) / Vector3d.Dot(way, way), 0, 1))).Length;
    }

    /// <summary>Near a moon only the path near it is drawn, and its ends fade with the distance from the moon. While the view changes to the planet's the line is faint.</summary>
    [Fact]
    public void ThePathPastAMoonFadesAway()
    {
        var (scene, _, _) = Show("galileo", "2000-01-03T18:55:13Z", 9300);
        LineLayer Layer(PathPart part) => scene.Layers.Lines.Single(l => SceneContent.PartOf(l.Key) == Part.Mission && (l.Key & 0xFF) == (int)part).Value;
        var europa = scene.System!.Body("502");
        foreach (var part in new[] { PathPart.Past, PathPart.Future })
        {
            var (fade, opacity) = (Layer(part).Fade!.Value, Layer(part).Opacity);
            Assert.Equal(1, opacity);
            Assert.InRange((fade.Center - scene.At(europa)).Length, 0, 1);
            Assert.Equal((117_500, 188_000), (Math.Round(fade.WholeKm), Math.Round(fade.GoneKm)));
            Assert.InRange(Layer(part).Km.Max(p => (p - scene.At(europa)).Length), 187_000, 192_000);
        }
        double faintest = 1;
        for (int k = 0; k < 120; k++)
        {
            scene.Update(scene.JdTT + 2.0 / 1440);
            faintest = Math.Min(faintest, Layer(PathPart.Past).Opacity);
        }
        Assert.InRange(faintest, 0.25, 0.35);
        Assert.Equal((1.0, null), (Layer(PathPart.Past).Opacity, Layer(PathPart.Past).Fade));
    }

    /// <summary>As the graphics card gets it, 30 AU from the Sun: the path does not tremble about the craft while time goes by.</summary>
    [Fact]
    public void ThePathStaysAtTheCraft()
    {
        var (scene, craft, _) = Show("voyager-2", "1989-08-24T00:00:00Z", 3000);
        double worst = 0;
        for (int k = 0; k < 300; k++)
        {
            scene.Update(scene.JdTT + 1.0 / 1440);
            worst = Math.Max(worst, Line(scene, PathPart.Past).Min(p => p.Length));
        }
        Assert.True(worst < 0.01, $"{worst} km off");
        Assert.Same(craft, scene.Origin);
    }
}
