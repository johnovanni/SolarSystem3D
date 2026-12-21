using System.Windows;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The missions to the Moon with the app's own scene and camera: Vikram's landing, seen from the side, as the Mars landings are (MissionSceneLandingTests); the whole path at the
/// Moon with two craft in orbit; and Chandrayaan-3's weeks around Earth seen from Earth.
/// </summary>
public class MoonSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static readonly Mission Chandrayaan = MissionCatalog.All.Single(m => m.Id == "chandrayaan3"), Grail = MissionCatalog.All.Single(m => m.Id == "grail");
    private static DateTime Utc(string text) => DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
    private static DateTime WayDown => Chandrayaan.Events.Single(e => e.Name == "The way down").Utc;
    private static DateTime Touchdown => LandingSites.Vikram.TouchdownUtc;

    private static TestScene At(Mission m, DateTime utc)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        GoTo(s, utc);
        return s;
    }

    private static void GoTo(TestScene s, DateTime utc)
    {
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = utc;
        s.Seconds(2);
    }

    private static CelestialBody Moon(TestScene s) => s.System.Find("Moon")!;
    private static Vector3d V(Point3D p) => new(p.X, p.Y, p.Z);
    private static Vector3d V(Vector3D p) => new(p.X, p.Y, p.Z);
    private static double DrawnJd(TestScene s) => s.System.JulianDateTT;

    private static Point3D Site(TestScene s)
    {
        var (moon, site) = (s.ScenePoint(Moon(s)), LandingSites.Vikram.FromCenterAt(DrawnJd(s)));
        return new Point3D(moon.X + site.X, moon.Y + site.Y, moon.Z + site.Z);
    }

    private static Point OnScreen(TestScene s, Point3D p, double width = 1150, double height = 760)
    {
        Assert.True(new Projector(s.Camera, width, height).TryProject(p, out var at));
        return at;
    }

    private static double AboveGround(TestScene s)
    {
        var moon = Moon(s);
        var eye = (V(s.Camera.Position) - V(s.ScenePoint(moon))) * AuKm;
        return SurfaceHeight.Km(moon, moon.Position + eye * (1 / AuKm), s.Vm.Clock.Utc);
    }

    // ------------------------------------------------------------------ Vikram's landing

    /// <summary>On the way down and at the touchdown the craft is in the middle, its landing place in the view and not above it, down on the screen is down to the Moon, and the camera well above the ground.</summary>
    [Fact]
    public void VikramAndItsLandingPlaceAreInTheView() => TestApp.OnUiThread(() =>
    {
        var s = At(Chandrayaan, WayDown.AddMinutes(-10));
        foreach (var (name, utc) in new[] { ("10 min before", WayDown.AddMinutes(-10)), ("the way down", WayDown), ("halfway", WayDown + (Touchdown - WayDown) / 2),
                     ("a minute before", Touchdown.AddMinutes(-1)), ("touchdown", Touchdown) })
        {
            GoTo(s, utc);
            Assert.Same(s.Missions.Craft, s.Controller.Center);
            var (craft, site) = (OnScreen(s, new Point3D()), OnScreen(s, Site(s)));
            var down = OnScreen(s, (Point3D)(0.01 * (Vector3D)s.ScenePoint(Moon(s)))) - craft;
            double away = ((Vector3D)s.Camera.Position).Length * AuKm, above = AboveGround(s);
            output.WriteLine($"{name}: {away:N0} km away, {above:N0} km above the ground, the landing place at {site.X - craft.X:F0},{site.Y - craft.Y:F0} from the middle");
            Assert.True((craft - new Point(575, 380)).Length < 0.01);
            Assert.True(down.Y > 0 && Math.Abs(down.X) < 0.05 * down.Y, $"down is {down} at {name}");
            Assert.True(site.Y >= craft.Y - 0.5, name);
            Assert.True(site.X > 0.04 * 1150 && site.X < 0.96 * 1150 && site.Y < 0.97 * 760, $"{name}: the landing place is at {site}");
            Assert.True(above >= 250, $"{above:F0} km above the ground at {name}");
            Assert.Equal("301", s.Controller.PathSeenFrom);
        }
    });

    /// <summary>Back from the ground Vikram goes up the path it came down, at each date where it was then, and its marker never goes.</summary>
    [Fact]
    public void RunningBackwardsFromVikramsLandingFollowsTheSamePath() => TestApp.OnUiThread(() =>
    {
        var s = At(Chandrayaan, Touchdown.AddMinutes(20));
        s.Vm.PlayBackwardCommand.Execute(null);
        var states = new List<MissionState>();
        var craft = s.Missions.Craft!;
        while (s.Vm.Clock.Utc > WayDown.AddMinutes(-5))
        {
            s.Frame();
            double jd = DrawnJd(s);
            if (states.Count == 0 || states[^1] != s.Missions.State) states.Add(s.Missions.State);
            var expected = craft.IsLandedAt(jd) ? craft.Landing!.FromCenterAt(jd) : craft.Track.RelativeAt(jd);
            Assert.True(((craft.Position - Moon(s).Position) - expected).Length * AuKm < 0.1);
            Assert.NotNull(s.Controller.CraftMarker);
        }
        Assert.Equal([MissionState.Landed, MissionState.Flying], states);
    });

    /// <summary>Seen from Earth, a day after the landing, Vikram's line ends at its marker on the Moon, which has moved 13 degrees round Earth since (final review, I2).</summary>
    [Fact]
    public void SeenFromEarthVikramsLineEndsAtItsMarker() => TestApp.OnUiThread(() =>
    {
        var s = At(Chandrayaan, Touchdown.AddDays(1));
        s.Controller.CenterOn(s.System.Find("Earth")!);
        s.Seconds(1);
        Assert.Equal("399", s.Controller.MissionLines.FrameBodyId);
        var past = s.Controller.MissionLines.PastPoints;
        double km = (V(past[^1]) - V(s.ScenePoint(s.Missions.Craft!))).Length * AuKm;
        output.WriteLine($"the line ends {km:F1} km from the marker");
        Assert.True(km < 10, $"{km:F0} km");
    });

    // ------------------------------------------------------------------ the whole path at the Moon, and around Earth

    /// <summary>
    /// The whole path during GRAIL's year draws both craft's current orbits, not all of Flow's 4,400 (final review, C1), and comes with its first picture within half a second;
    /// so does Chandrayaan-3's while the module is followed. Timed in Release, alone.
    /// </summary>
    [Theory]
    [InlineData("grail", "2012-06-01", null)]
    [InlineData("chandrayaan3", "2023-09-10", "module")]
    public void TheWholePathAtTheMoonDoesNotStall(string id, string date, string? craft) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.Utc = Utc(date);
        if (craft is not null) s.Missions.FollowCraftCommand.Execute(m.CraftFor(craft));
        s.Seconds(1);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        s.Missions.WholePathCommand.Execute(null);
        s.Frame();
        double first = watch.Elapsed.TotalMilliseconds;
        int others = s.Controller.MissionLines.OtherPoints.Count;
        double most = 0;
        for (int k = 0; k < 10; k++) // the user turns the view
        {
            var turn = new Matrix3D();
            turn.Rotate(new Quaternion(s.Camera.UpDirection, 3));
            (s.Camera.Position, s.Camera.LookDirection) = (turn.Transform(s.Camera.Position), turn.Transform(s.Camera.LookDirection));
            watch.Restart();
            s.Frame();
            most = Math.Max(most, watch.Elapsed.TotalMilliseconds);
        }
        output.WriteLine($"{m.Name}: {first:F0} ms with its first picture, then at most {most:F0} ms a frame; the other craft {others:N0} points; {s.Missions.OrbitsNote}");
        Assert.Same(s.System.Find("Moon"), s.Controller.Center);
        Assert.True(others < 20_000, $"{others:N0} points for the other craft");
        Assert.True(first < 500, $"{first:F0} ms");
        Assert.True(most < 100, $"{most:F0} ms");
    });

    /// <summary>The whole path in Chandrayaan-3's three weeks around Earth draws the orbit it is on brightly, as at any planet (final review, I1).</summary>
    [Fact]
    public void TheWholePathAroundEarthHasItsBrightOrbit() => TestApp.OnUiThread(() =>
    {
        var s = At(Chandrayaan, Utc("2023-07-22"));
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        Assert.Same(s.System.Find("Earth"), s.Controller.Center);
        Assert.NotEmpty(s.Controller.MissionLines.PastPoints);
    });
}
