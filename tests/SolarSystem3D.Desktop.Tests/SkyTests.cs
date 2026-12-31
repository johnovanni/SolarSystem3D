using System.Globalization;
using AstroCore.Astronomy;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>The lists of eclipses and of planets before the Sun, what "Show it" shows, and the telescope.</summary>
public class SkyTests
{
    private const double AuKm = 149_597_870.7;
    private static DateTime Utc(string date) => DateTime.SpecifyKind(DateTime.Parse(date, CultureInfo.InvariantCulture), DateTimeKind.Utc);

    private static (MainViewModel Vm, SceneContent Scene, SceneController To) Load(string date, string select, int width = 1200, int height = 800)
    {
        var vm = new MainViewModel(SceneContentTests.BuiltIn);
        vm.Clock.Utc = Utc(date);
        vm.Clock.IsRunning = false;
        var scene = new SceneContent(vm.Display);
        scene.Camera.Resize(width, height);
        var to = new SceneController(vm, scene);
        to.Attach(new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out var report), report);
        vm.SelectedBody = scene.System!.Find(select);
        Wait(to, 1);
        return (vm, scene, to);
    }

    private static void Wait(SceneController to, double seconds) { for (double t = 0; t < seconds; t += 0.05) to.Frame(TimeSpan.FromSeconds(0.05)); }
    private static (double X, double Y) Of(SceneContent scene, string name) => scene.Camera.Project(scene.At(scene.System!.Find(name)!))!.Value;
    private static void SetClock(MainViewModel vm, SceneController to, string date)
    {
        (vm.Clock.IsRunning, vm.Clock.Utc) = (false, Utc(date));
        Wait(to, 0.1);
    }

    // ------------------------------------------------------------------ the lists

    /// <summary>The words of the design that the owner approved.</summary>
    [Fact]
    public void TheEarthAndTheMoonHaveTheEclipsesOfBoth()
    {
        foreach (string name in new[] { "Earth", "Moon" })
        {
            var (vm, _, _) = Load("2026-12-30 12:00", name);
            Assert.Equal(["Eclipses of the Sun", "Eclipses of the Moon"], vm.Sky.Eclipses.Select(g => g.Title));
            Assert.Equal("February 6, 2027, 15:59 UTC, ring-shaped", vm.Sky.Eclipses[0].Next.Text);
            Assert.Equal("August 12, 2026, 17:45 UTC, total", vm.Sky.Eclipses[0].Previous.Text);
            Assert.Equal("January 12, 2028, 04:13 UTC, partial", vm.Sky.Eclipses[1].Next.Text);
            Assert.Equal("Show the eclipse of the Sun, February 6, 2027, 15:59 UTC, ring-shaped", vm.Sky.Eclipses[0].Next.ButtonName);
            Assert.All(vm.Sky.Eclipses, g => Assert.False(g.Now.IsVisible));
            Assert.Equal(name == "Earth", vm.Sky.HasCrossings);
        }
    }

    [Fact]
    public void MarsHasTheThreePlanetsInsideOfIt()
    {
        var (vm, scene, _) = Load("2026-12-30 12:00", "Mars");
        Assert.Equal("In front of the Sun, seen from Mars", vm.Sky.CrossingsTitle);
        Assert.False(vm.Sky.HasEclipses);
        Assert.Equal([("Mercury", "January 26, 2034, 10:37 UTC"), ("Venus", "August 19, 2030, 23:52 UTC"), ("Earth", "about November 10, 2084")], vm.Sky.Crossings.Select(g => (g.Title, g.Next.Text)));
        Assert.Equal("Show Venus in front of the Sun, August 19, 2030, 23:52 UTC", vm.Sky.Crossings[1].Next.ButtonName);
        foreach (var (name, count) in new[] { ("Mercury", 0), ("Venus", 1), ("Neptune", 7), ("Sun", 0), ("Io", 0) })
        {
            vm.SelectedBody = scene.System!.Find(name);
            Assert.Equal(count, vm.Sky.Crossings.Count);
            Assert.Equal(count > 0, vm.Sky.HasCrossings);
            Assert.False(vm.Sky.HasEclipses);
        }
        vm.SelectedBody = null;
        Assert.False(vm.Sky.HasCrossings);
    }

    /// <summary>The rows stay the same objects while the clock runs, or a button would vanish under the mouse.</summary>
    [Fact]
    public void WhileItGoesOnItIsNowAndNextIsTheOneAfter()
    {
        var (vm, _, to) = Load("2027-02-06 15:30", "Earth");
        var sun = vm.Sky.Eclipses[0];
        Assert.True(sun.Now.IsVisible);
        Assert.StartsWith("February 6, 2027", sun.Now.Text);
        Assert.StartsWith("August 2, 2027", sun.Next.Text);
        Assert.StartsWith("August 12, 2026", sun.Previous.Text);
        SetClock(vm, to, "2027-02-06 16:30"); // after its middle
        Assert.Same(sun, vm.Sky.Eclipses[0]);
        Assert.StartsWith("February 6, 2027", sun.Now.Text);
        Assert.StartsWith("August 2, 2027", sun.Next.Text);
        Assert.StartsWith("August 12, 2026", sun.Previous.Text);
        SetClock(vm, to, "2027-02-07 16:30");
        Assert.False(sun.Now.IsVisible);
        Assert.StartsWith("August 2, 2027", sun.Next.Text);
        Assert.StartsWith("February 6, 2027", sun.Previous.Text);
    }

    [Fact]
    public void AtTheEndsOfTheAppsYearsThereIsNoneAndNoButton()
    {
        var (vm, _, to) = Load("2149-12-31 12:00", "Neptune");
        foreach (var group in vm.Sky.Crossings)
        {
            Assert.Equal("none until 2150", group.Next.Text);
            Assert.False(group.Next.CanShow);
            Assert.False(group.Next.ShowCommand.CanExecute(null));
        }
        SetClock(vm, to, "1800-01-01 12:00");
        Assert.All(vm.Sky.Crossings, g => Assert.Equal("none since 1800", g.Previous.Text));
    }

    [Fact]
    public void TheTimesAreLocalWhenTheClockIs()
    {
        var (vm, _, _) = Load("2026-12-30 12:00", "Earth");
        vm.UseLocalTime = true;
        Assert.EndsWith(" local time, ring-shaped", vm.Sky.Eclipses[0].Next.Text);
        vm.UseLocalTime = false;
        Assert.EndsWith(" UTC, ring-shaped", vm.Sky.Eclipses[0].Next.Text);
    }

    // ------------------------------------------------------------------ eclipses

    [Theory]
    [InlineData("2027-07-01 00:00")] // near the middle of the Earth
    [InlineData("2026-08-01 00:00")] // far in the north
    [InlineData("2029-01-01 00:00")] // partial: the shadow goes past the Earth
    public void AnEclipseOfTheSunIsSeenFromTheSideWhereTheShadowFalls(string date)
    {
        var (vm, scene, to) = Load(date, "Earth");
        vm.Display.BodyScale = 50;
        var e = (Eclipse)vm.Sky.Eclipses[0].Next.Event!;
        vm.Sky.Eclipses[0].Next.ShowCommand.Execute(null);
        Assert.Equal(-1, (vm.Clock.Utc - TerrestrialTime.ToUtc(e.Jd)).TotalHours, 0.001);
        Assert.Equal((true, 600, false), (vm.Clock.IsRunning, vm.Clock.Rate.SecondsPerSecond, vm.Clock.IsReversed));
        Assert.True(vm.Sky.Eclipses[0].Now.IsVisible);
        vm.Clock.IsRunning = false;
        Wait(to, 1.5);
        vm.Clock.Utc = TerrestrialTime.ToUtc(e.Jd);
        Wait(to, 0.1);
        Assert.Equal((1, "Earth"), (vm.Display.BodyScale, scene.Origin!.Name));
        Assert.InRange(scene.PixelsAcross(2 * 6378, scene.At(scene.Origin)), 400, 560);
        // Both the most covered place and most of the lit side face the camera
        var axis = ShadowCasters.AxisOf(scene.System!.Find("Moon")!, scene.Origin, e.Jd);
        var aside = (axis.Km + axis.Way * axis.AlongKm) * (1 / 6378.0);
        var place = aside.Length >= 1 ? aside.Normalized() : aside - axis.Way * Math.Sqrt(1 - aside.Length * aside.Length);
        var toEye = scene.Camera.EyeKm.Normalized();
        Assert.InRange(Vector3d.Dot(toEye, -axis.Way), 0.7, 1.000001);
        Assert.InRange(Vector3d.Dot(toEye, place), 0.7, 1.000001);
        Assert.NotNull(scene.Globes.Single(g => g.Body.Name == "Earth").Globe.Shading);
    }

    [Fact]
    public void AnEclipseOfTheMoonIsSeenFromTheEarthsSide()
    {
        var (vm, scene, to) = Load("2028-12-01 00:00", "Earth");
        vm.Sky.Eclipses[1].Next.ShowCommand.Execute(null);
        vm.Clock.IsRunning = false;
        Wait(to, 1.5);
        vm.Clock.Utc = Utc("2028-12-31 16:52");
        Wait(to, 0.1);
        Assert.Equal("Moon", scene.Origin!.Name);
        var toEarth = scene.At(scene.System!.Find("Earth")!) - scene.At(scene.Origin);
        Assert.InRange(Vector3d.Dot(scene.Camera.EyeKm.Normalized(), toEarth.Normalized()), 0.999, 1);
        Assert.StartsWith("The Moon is in the Earth's shadow.", scene.ShadowNote);
    }

    // ------------------------------------------------------------------ planets before the Sun

    /// <summary>From every planet each planet inside of it: it stands on the Sun, at the place where its light comes from, in a picture that the Sun nearly fills.</summary>
    [Theory]
    [InlineData("Venus"), InlineData("Earth"), InlineData("Mars"), InlineData("Jupiter"), InlineData("Saturn"), InlineData("Uranus"), InlineData("Neptune")]
    public void ThePlanetIsBeforeTheSunInThePicture(string from)
    {
        foreach (var (width, height) in new[] { (1200, 800), (700, 1000) })
        {
            var (vm, scene, to) = Load("2001-01-01 00:00", from, width, height);
            foreach (var group in vm.Sky.Crossings.ToList())
            {
                if (group.Next.Event is not Crossing c) continue;
                group.Next.ShowCommand.Execute(null);
                vm.Clock.IsRunning = false;
                double seconds = (c.UntilJd - c.FromJd) * 86400 / vm.Clock.Rate.SecondsPerSecond;
                Assert.InRange(seconds, 10, 160);
                Assert.True(vm.Clock.Utc < TerrestrialTime.ToUtc(c.FromJd));
                double Apart(double jd)
                {
                    vm.Clock.Utc = TerrestrialTime.ToUtc(jd);
                    Wait(to, 0.1);
                    Assert.Equal(from, scene.Origin!.Name);
                    var sun = Of(scene, "Sun");
                    Assert.Equal((width / 2.0, height / 2.0), sun, new Near(1));
                    double across = scene.PixelsAcross(2 * ShadowCasters.SunKm, scene.At(scene.System!.Sun));
                    Assert.InRange(across / Math.Min(width, height), 0.65, 0.75);
                    var planet = Of(scene, group.Title);
                    return Math.Sqrt(Math.Pow(planet.X - sun.X, 2) + Math.Pow(planet.Y - sun.Y, 2)) / (across / 2);
                }
                double middle = Apart(c.Jd), first = Apart(c.FromJd), last = Apart(c.UntilJd);
                double itself = scene.PixelsAcross(2 * scene.System!.Find(group.Title)!.RadiusKm, scene.At(scene.System.Find(group.Title)!)) / scene.PixelsAcross(2 * ShadowCasters.SunKm, scene.At(scene.System.Sun));
                Assert.True(middle < 1 + itself, $"{group.Title} from {from}: {middle}");
                Assert.InRange(first, 0.98, 1.1); // it touches the edge
                Assert.InRange(last, 0.98, 1.1);
                var ball = scene.Balls.First(b => b.Body.Name == group.Title).Ball;
                Assert.True(ball.LeastDots <= 1);
            }
        }
    }
    private sealed class Near(double dots) : IEqualityComparer<(double X, double Y)>
    {
        public bool Equals((double X, double Y) a, (double X, double Y) b) => Math.Abs(a.X - b.X) < dots && Math.Abs(a.Y - b.Y) < dots;
        public int GetHashCode((double X, double Y) v) => 0;
    }

    [Fact]
    public void TheWheelMakesTheTelescopeStrongerAndItGoesToThePlanet()
    {
        var (vm, scene, to) = Load("2012-06-01 00:00", "Earth");
        vm.Sky.Crossings.Single(g => g.Title == "Venus").Next.ShowCommand.Execute(null);
        SetClock(vm, to, "2012-06-06 01:29");
        double before = vm.Display.Telescope, away = scene.Camera.DistanceKm;
        to.Wheel(1);
        Wait(to, 0.5);
        Assert.Equal(before / 0.88, vm.Display.Telescope, 0.01);
        for (int k = 0; k < 15; k++) to.Wheel(1);
        Wait(to, 0.5);
        Assert.Equal(away, scene.Camera.DistanceKm, 1);
        var (x, y) = Of(scene, "Venus");
        Assert.InRange(x, 590, 610);
        Assert.InRange(y, 390, 410);
        for (int k = 0; k < 100; k++) to.Wheel(1);
        Assert.Equal(DisplayOptions.StrongestTelescope, vm.Display.Telescope);
        for (int k = 0; k < 100; k++) to.Wheel(-1);
        Assert.Equal(1, vm.Display.Telescope);
        to.Pinch(0.5); // as it brings the camera to half the distance elsewhere
        Assert.Equal(2, vm.Display.Telescope, 0.001);
    }

    /// <summary>Only what is there is on the Sun: no lines, no dots of asteroids, and bodies of their true size.</summary>
    [Fact]
    public void NothingElseIsBeforeTheSun()
    {
        var (vm, scene, to) = Load("2012-06-01 00:00", "Earth");
        vm.Display.BodyScale = 200;
        vm.Display.ShowAsteroidOrbits = true;
        Wait(to, 0.2);
        int lines = scene.Layers.Lines.Count, dots = scene.Layers.Dots.Count;
        Assert.True(lines > 0 && dots > 0);
        vm.Sky.Crossings.Single(g => g.Title == "Venus").Next.ShowCommand.Execute(null);
        SetClock(vm, to, "2012-06-06 01:29");
        Assert.Equal((1, 0, 0), (vm.Display.BodyScale, scene.Layers.Lines.Count, scene.Layers.Dots.Count));
        vm.Sky.LeaveCommand.Execute(null);
        SetClock(vm, to, "2012-06-01 00:00"); // the comets that have a line go with the date
        Assert.Equal((200, lines, dots), (vm.Display.BodyScale, scene.Layers.Lines.Count, scene.Layers.Dots.Count));
    }

    /// <summary>Its name is dark on the Sun and light beside it, and not over the planet's own disk. The Sun has none.</summary>
    [Fact]
    public void TheNamesCanBeReadOnTheSun()
    {
        var (vm, scene, to) = Load("2084-01-01 00:00", "Mars");
        vm.Sky.Crossings.Single(g => g.Title == "Earth").Next.ShowCommand.Execute(null);
        SetClock(vm, to, "2084-11-10 05:00");
        var names = NameLayer.Place(scene, (text, size) => new(text.Length * size * 0.6, size * 1.2)).ToDictionary(n => n.Text);
        Assert.False(names.ContainsKey("Sun"));
        Assert.Equal((Palette.OnTheSun, Palette.MoonLabel), (names["Earth"].Color, names["Moon"].Color)); // the Moon comes after the Earth
        Assert.True(names["Earth"].Place.Left > Of(scene, "Earth").X + scene.PixelsAcross(6378, scene.At(scene.System!.Find("Earth")!)));
        vm.Sky.LeaveCommand.Execute(null);
        Wait(to, 0.1);
        Assert.Contains(NameLayer.Place(scene, (text, size) => new(text.Length * size * 0.6, size * 1.2)), n => n.Text == "Sun" && n.Color == Palette.PlanetLabel);
    }

    // ------------------------------------------------------------------ and back

    [Fact]
    public void BackGoesToTheViewFromBefore()
    {
        var (vm, scene, to) = Load("2012-06-01 00:00", "Earth");
        vm.CenterOnSelectedCommand.Execute(null);
        Wait(to, 2);
        (vm.Display.BodyScale, vm.Display.Telescope, vm.Display.ShowMoons) = (3, 2, false);
        vm.Clock.Rate = TimeRate.All.Single(r => r.SecondsPerSecond == 3600);
        Wait(to, 1);
        var (pose, wide) = (scene.Camera.Pose, scene.Camera.FieldOfView);
        Assert.False(vm.Sky.LeaveCommand.CanExecute(null));
        vm.Sky.Crossings[1].Next.ShowCommand.Execute(null);
        Wait(to, 1);
        vm.Sky.Eclipses[0].Next.ShowCommand.Execute(null); // one after the other: "before" is still the first
        Wait(to, 1);
        Assert.True(vm.Sky.IsShowing && vm.Display.ShowMoons);
        vm.Sky.LeaveCommand.Execute(null);
        vm.Clock.IsRunning = false;
        Wait(to, 0.1);
        Assert.False(vm.Sky.IsShowing);
        Assert.Equal((3, 2, false, 3600), (vm.Display.BodyScale, vm.Display.Telescope, vm.Display.ShowMoons, vm.Clock.Rate.SecondsPerSecond));
        Assert.Equal("Earth", scene.Origin!.Name);
        Assert.Equal(pose.DistanceKm, scene.Camera.DistanceKm, 1);
        Assert.Equal(pose.Longitude, scene.Camera.Pose.Longitude, 0.001);
        Assert.Equal(wide, scene.Camera.FieldOfView, 1e-9);
    }

    [Fact]
    public void AnotherBodyEndsItToo()
    {
        var (vm, scene, to) = Load("2012-06-01 00:00", "Earth");
        vm.Display.BodyScale = 20;
        vm.Sky.Crossings[1].Next.ShowCommand.Execute(null);
        Wait(to, 0.5);
        vm.SelectedBody = scene.System!.Find("Saturn");
        vm.CenterOnSelectedCommand.Execute(null);
        Wait(to, 2);
        Assert.False(vm.Sky.IsShowing || scene.Watched is not null);
        Assert.Equal((1, 20, 45, "Saturn"), (vm.Display.Telescope, vm.Display.BodyScale, scene.Camera.FieldOfView, scene.Origin!.Name));
        vm.SelectedBody = scene.System.Find("Earth");
        vm.Sky.Crossings[1].Next.ShowCommand.Execute(null);
        vm.Display.BodyScale = 5; // the user's own wish stays
        to.ResetView();
        Wait(to, 1);
        Assert.False(vm.Sky.IsShowing);
        Assert.Equal((1, 5, "Sun"), (vm.Display.Telescope, vm.Display.BodyScale, scene.Origin!.Name));
    }

    [Fact]
    public void AMissionEndsItAndItLeavesAMission()
    {
        var (vm, scene, to) = Load("2012-06-01 00:00", "Earth");
        vm.Sky.Crossings[1].Next.ShowCommand.Execute(null);
        Wait(to, 0.5);
        vm.Missions.StartCommand.Execute(MissionCatalog.All.Single(m => m.Id == "cassini-huygens"));
        Wait(to, 1);
        Assert.False(vm.Sky.IsShowing || scene.Watched is not null);
        Assert.Equal(1, vm.Display.Telescope);
        vm.Clock.Utc = Utc("2005-01-01 00:00");
        Wait(to, 1);
        vm.SelectedBody = scene.System!.Find("Earth");
        vm.Sky.Eclipses[0].Next.ShowCommand.Execute(null);
        vm.Clock.IsRunning = false;
        Wait(to, 2);
        Assert.Equal("Earth", scene.Origin!.Name);
        Assert.InRange(scene.PixelsAcross(2 * 6378, scene.At(scene.Origin)), 400, 560); // the mission's camera does not pull it away
        vm.Sky.LeaveCommand.Execute(null);
        Wait(to, 1);
        Assert.False(vm.Sky.IsShowing);
    }

    // ------------------------------------------------------------------ the panels

    [Fact]
    public void ThePanelHasTheRowsAndTheirButtons() => Screen.Run(async () =>
    {
        var window = await MainWindowTests.Show(1500, 900);
        var (vm, panel) = (window.Vm, window.Facts);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Utc("2026-12-30 12:00");
        vm.SelectedBody = vm.System!.Find("Earth");
        await MainWindowTests.Settled(window);
        List<Button> Shown(string list) => [.. panel.Find<ItemsControl>(list).GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible)];
        Assert.Equal(4, Shown("Eclipses").Count); // the next and the previous of both
        Assert.Equal(4, Shown("Crossings").Count);
        Assert.All(Shown("Eclipses").Concat(Shown("Crossings")), b => Assert.StartsWith("Show ", AutomationProperties.GetName(b)));
        Assert.Equal("In front of the Sun, seen from Earth", panel.Find<TextBlock>("CrossingsTitle").Text);
        var back = panel.Find<Button>("LeaveSky");
        Assert.False(back.IsVisible);
        var next = Shown("Crossings")[0];
        next.BringIntoView();
        await MainWindowTests.Settled(window);
        next.Command!.Execute(null);
        vm.Clock.IsRunning = false;
        await MainWindowTests.Settled(window);
        Assert.True(back.IsEffectivelyVisible && vm.Sky.IsShowing);
        back.Command!.Execute(null);
        await MainWindowTests.Settled(window);
        Assert.False(back.IsVisible);
        vm.SelectedBody = vm.System.Find("Neptune");
        await MainWindowTests.Settled(window);
        panel.Find<ScrollViewer>("Scroll").Offset = new(0, 500);
        await MainWindowTests.Settled(window);
        vm.SelectedBody = vm.System.Find("Vesta");
        await MainWindowTests.Settled(window);
        Assert.Empty(Shown("Eclipses").Concat(Shown("Crossings")));
        window.Close();
    });

    [Fact]
    public void TheSliderOfTheTelescopeGoesByPowersOfTen() => Screen.Run(async () =>
    {
        var window = await MainWindowTests.Show(1500, 900);
        var slider = window.Explore.Find<Slider>("Telescope");
        Assert.Equal("Telescope", AutomationProperties.GetName(slider));
        slider.Value = 2;
        await MainWindowTests.Settled(window);
        Assert.Equal((100, "100"), (Math.Round(window.Vm.Display.Telescope, 6), window.Vm.TelescopeText));
        slider.Value = slider.Maximum;
        Assert.InRange(window.Vm.Display.Telescope, 2499, DisplayOptions.StrongestTelescope);
        window.Vm.Display.Telescope = 1;
        Assert.Equal(0, slider.Value);
        window.Close();
    });

    // ------------------------------------------------------------------ the telescope

    [Fact]
    public void TheTelescopeEnlargesWhereOneStands()
    {
        var (vm, scene, to) = Load("2026-12-30 12:00", "Mars");
        vm.CenterOnSelectedCommand.Execute(null);
        Wait(to, 2);
        var mars = scene.Origin!;
        double away = scene.Camera.DistanceKm, size = scene.PixelsAcross(2 * 3390, scene.At(mars));
        Assert.DoesNotContain("telescope", vm.StatusText);
        vm.Display.Telescope = 4;
        Wait(to, 0.2);
        Assert.Equal((away, 4 * size), (scene.Camera.DistanceKm, scene.PixelsAcross(2 * 3390, scene.At(mars))), new Almost(1e-6));
        Assert.Contains("telescope ×4", vm.StatusText);
        // The mouse turns it as much slower
        double Turned()
        {
            double from = scene.Camera.Pose.Longitude;
            to.TurnOn(20, 0);
            Wait(to, 1);
            return Math.Abs(Math.IEEERemainder(scene.Camera.Pose.Longitude - from, 360));
        }
        double slow = Turned();
        vm.Display.Telescope = 1;
        Assert.Equal(4 * slow, Turned(), 0.01);
    }
    private sealed class Almost(double part) : IEqualityComparer<(double, double)>
    {
        public bool Equals((double, double) a, (double, double) b) => Math.Abs(a.Item1 / b.Item1 - 1) < part && Math.Abs(a.Item2 / b.Item2 - 1) < part;
        public int GetHashCode((double, double) v) => 0;
    }
}
