using System.Windows;
#if !NEW_APP
using System.Windows.Controls;
#endif
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Vega 1 and 2 on the screen: three craft each, and a comet that is moved to where they pass it.</summary>
public class VegaSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private const string Halley = "1000036";

    private static TestScene Start(Mission m)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        return s;
    }

    /// <summary>
    /// Each craft's button at every stage: before the lander is let go, with the balloon still in the lander, at Venus, after the last signals, at the comet and after the last contact, riding along
    /// and with the whole path on. There is always something in the middle, and a sentence says why where the craft is not drawn.
    /// </summary>
    [Theory]
    [InlineData("vega-1", false)]
    [InlineData("vega-1", true)]
    [InlineData("vega-2", false)]
    [InlineData("vega-2", true)]
    public void EachButtonShowsSomethingAtEveryStage(string id, bool whole) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        MissionCraft lander = m.CraftFor("lander"), balloon = m.CraftFor("balloon");
        var s = Start(m);
        DateTime At(string name) => m.Events.Single(e => e.Name == name).Utc;
        DateTime parts = At("The lander separates"), down = At("Landing"), quiet = At("The balloon's last signal"), comet = At("Halley's Comet"), ends = m.Main.EndUtc;
        var wrong = new List<string>();
        foreach (var (craft, utc, state, words) in new (MissionCraft, DateTime, MissionState, string?)[]
        {
            (balloon, parts.AddDays(-1), MissionState.Flying, null), (lander, parts.AddDays(-1), MissionState.Flying, null), (m.Main, parts.AddDays(-1), MissionState.Flying, null),
            (balloon, parts.AddDays(1), MissionState.Flying, null), (lander, parts.AddDays(1), MissionState.Flying, null), (m.Main, parts.AddDays(1), MissionState.Flying, null),
            (balloon, down.AddHours(20), MissionState.Flying, null), (lander, down.AddHours(20), MissionState.Landed, null), (m.Main, down.AddHours(20), MissionState.Flying, null),
            (balloon, quiet.AddDays(5), MissionState.AfterEnd, "battery lasted 46 hours"), (lander, quiet.AddDays(5), MissionState.Landed, null), (m.Main, quiet.AddDays(5), MissionState.Flying, null),
            (m.Main, comet, MissionState.Flying, null), (lander, comet, MissionState.Landed, null), (balloon, comet, MissionState.AfterEnd, "battery lasted 46 hours"),
            (m.Main, ends.AddDays(2), MissionState.AfterEnd, "last contact"),
        })
        {
            s.Vm.Clock.Utc = utc;
            s.Missions.FollowCraftCommand.Execute(craft);
            if (whole) s.Missions.WholePathCommand.Execute(null); else s.Missions.RideAlongCommand.Execute(null);
            s.Seconds(4);
            string at = $"{s.Vm.Clock.Utc:u}, asked for {craft.Name}, has {s.Missions.Craft!.Name}, {(whole ? "whole path" : "ride along")}: {s.Missions.State}, {s.Controller.Center?.Name} in the middle, " +
                $"{s.Camera.LookDirection.Length * AuKm:N0} km away, marker {s.Controller.CraftMarker}, \"{s.Missions.Message?.Title}: {s.Missions.Message?.Text}\"";
            output.WriteLine(at);
            bool shown = s.Missions.State is MissionState.Flying or MissionState.Landed;
            // The one asked for. While it rides inside another its button is off, with a sentence, and the view stays with the craft that it was with.
            string? inside = craft == m.Main || utc > down ? null : craft == balloon ? "The balloon rides on the lander" : utc < parts ? $"The lander rides on {m.Name}" : null;
            var expected = inside is null ? craft : m.Main;
            var choice = s.Missions.CraftChoices.Single(c => c.Craft == craft);
            if (choice.CanFollow != (inside is null) || !choice.Reason.Contains(inside ?? "")) wrong.Add($"{at} button {choice.CanFollow}: {choice.Reason}");
            if (s.Missions.State != state || s.Missions.Craft.Name != expected.Name || words is not null && s.Missions.Message?.Text.Contains(words) != true || !shown && s.Controller.CraftMarker is not null
                || !shown && !SomethingInView(s) || !whole && shown && s.Controller.Center != s.Missions.Craft) wrong.Add(at);
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    });

    /// <summary>Whether the body in the middle, or the Sun, is in front of the camera and within the picture.</summary>
    private static bool SomethingInView(TestScene s) => new[] { s.Controller.Center!, s.System.Sun }.Any(b => Vector3D.AngleBetween(s.ScenePoint(b) - s.Camera.Position, s.Camera.LookDirection) < 20);

    /// <summary>Weeks after Venus the planet is only a dot. The lander still stands there, and its ring and name would lie on the dot and take the place of its name: Venus is what there is to see.</summary>
    [Theory]
    [InlineData("vega-1", "1985-06-26 13:06:56")] // the owner's picture
    [InlineData("vega-2", "1985-07-01 00:00:00")]
    public void FromFarOffVenusIsNamedAndNotTheLanderOnIt(string id, string utc) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)));
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = DateTime.SpecifyKind(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
        s.Missions.FollowCraftCommand.Execute(m.Main);
        s.Seconds(5);
        output.WriteLine(string.Join(", ", s.Names));
        Assert.Contains("Venus", s.Names);
        Assert.DoesNotContain("Lander", s.Names);
        Assert.Empty(s.Controller.OtherCraftMarkers);
    });

    /// <summary>Near the end of its drift the balloon is round the edge of Venus, seen from above the lander: 53 km up, it must not shine through the planet.</summary>
    [Theory]
    [InlineData("vega-1", "1985-06-12 22:55:23")] // the owner's picture
    [InlineData("vega-2", "1985-06-16 22:00:00")]
    public void TheBalloonDoesNotShineThroughVenus(string id, string utc) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = Start(m);
        s.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == "Last signal"));
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = DateTime.SpecifyKind(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
        s.Seconds(12);
        Assert.Equal("Lander", s.Missions.Craft!.Name);
        var balloon = s.System.OtherCraft.Single(c => c.Name == "Balloon");
        Assert.True(balloon.HasPosition);
        Vector3d eye = s.Controller.Center!.Position + new Vector3d(s.Camera.Position.X, s.Camera.Position.Y, s.Camera.Position.Z), venus = s.System.Find("Venus")!.Position;
        double angle = Math.Acos(Vector3d.Dot((eye - venus).Normalized(), (balloon.Position - venus).Normalized())) * 180 / Math.PI;
        output.WriteLine($"{angle:F0} degrees round Venus from the camera; markers {string.Join("; ", s.Controller.OtherCraftMarkers)}");
        Assert.InRange(angle, 90, 180);
        Assert.Empty(s.Controller.OtherCraftMarkers);
    });

    /// <summary>
    /// Stepping a day at a time over the balloon's end, over the last contact, and back again: the same day looks the same both ways, there is always something in view, and past an end words say why the
    /// craft is not drawn.
    /// </summary>
    [Theory]
    [InlineData("vega-1", "balloon", "The balloon's last signal")]
    [InlineData("vega-2", "balloon", "The balloon's last signal")]
    [InlineData("vega-1", null, "Last contact")]
    [InlineData("vega-2", null, "Last contact")]
    public void ADayAtATimeBothWaysOverAnEnd(string id, string? craft, string last) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var followed = craft is null ? m.Main : m.CraftFor(craft);
        var s = Start(m);
        var start = m.Events.Single(e => e.Name == last).Utc.AddHours(-30);
        s.Vm.Clock.Utc = start;
        s.Missions.FollowCraftCommand.Execute(followed);
        s.Seconds(4);
        var seen = new Dictionary<DateTime, string>();
        foreach (int day in new[] { 0, 1, 2, 3, 4, 3, 2, 1, 0 })
        {
            s.Vm.Clock.Utc = start.AddDays(day);
            s.Seconds(4);
            bool shown = s.Missions.State == MissionState.Flying;
            string now = $"{s.Missions.Craft!.Name} {s.Missions.State}, {s.Controller.Center!.Name} in the middle, marker {(s.Controller.CraftMarker is null ? "off" : "on")}";
            output.WriteLine($"{s.Vm.Clock.Utc:u} {now}: {s.Missions.Message?.Text}");
            Assert.Equal(day < 2, shown);
            Assert.Equal(shown, s.Controller.CraftMarker is not null);
            Assert.True(shown || SomethingInView(s), "nothing in view");
            Assert.True(shown || s.Missions.Message is { Text.Length: > 20 }, "no words say why");
            Assert.True(seen.TryAdd(s.Vm.Clock.Utc, now) || seen[s.Vm.Clock.Utc] == now, $"{now}, and before {seen[s.Vm.Clock.Utc]}");
        }
    });

    /// <summary>
    /// At the comet: it is in view beside the craft, where Vega passes it and with its name, and its orbit goes through it, also if the line was made before the mission. Back in Explore on the same date the
    /// comet and its line are the app's own again.
    /// </summary>
    [Theory]
    [InlineData("vega-1")]
    [InlineData("vega-2")]
    public void HalleysCometIsWhereVegaPassesIt(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var pass = m.Events.Single(e => e.Name == "Halley's Comet");
        double jd = AstroTime.ToJulianDayTT(pass.Utc);
        var s = new TestScene();
        var comet = s.System.Find("1P/Halley")!;
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = pass.Utc;
        s.Seconds(1);
        var (own, cache) = (comet.Position, new OrbitCache());
        var line = cache.GetPath(comet, jd, 360);
        s.Missions.StartCommand.Execute(m);
        s.Missions.GoToEventCommand.Execute(pass);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = pass.Utc;
        s.Seconds(4);
        double km = (s.Missions.Craft!.Position - comet.Position).Length * AuKm;
        double aside = Vector3D.AngleBetween(s.ScenePoint(comet) - s.Camera.Position, s.Camera.LookDirection);
        output.WriteLine($"{km:N0} km from the craft, {aside:F1} degrees from the middle; {(comet.Position - own).Length * AuKm:N0} km from its place in Explore");
        Assert.InRange(km, 7_900, 9_000);
        Assert.InRange(aside, 0, 40);
        Assert.NotSame(line, cache.GetPath(comet, jd, 360));
        s.Missions.LeaveCommand.Execute(null);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = pass.Utc;
        s.Seconds(1);
        Assert.Equal(own, comet.Position);
        Assert.Equal(line, cache.GetPath(comet, jd, 360));
    });

    /// <summary>With the orbits of all numbered comets on, Halley's line goes with it too when the mission ends while the same planet stays selected: nothing else would have the lines drawn anew then.</summary>
    [Fact]
    public void TheDrawnLineGoesBackWithTheComet() => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == "vega-1");
        var s = new TestScene();
        var comet = s.System.Find("1P/Halley")!;
        s.Vm.Display.ShowPeriodicCometOrbits = true;
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = m.Events.Single(e => e.Name == "Halley's Comet").Utc;
        s.Vm.SelectedBody = s.System.Find("Venus");
        s.Seconds(1);
        // The point of its own orbit nearest to the Sun, passed in February 1986: JPL's line is millions of km off there.
        var end = comet.Orbit!.SamplePath(s.System.JulianDateTT, 96, 60).MinBy(p => p.Length);
        bool HasOwn() => s.Controller.CometOrbitLines.Any(p => (new Vector3d(p.X, p.Y, p.Z) - end).Length < 1e-6);
        Assert.True(HasOwn());
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = m.Events.Single(e => e.Name == "Halley's Comet").Utc;
        s.Vm.SelectedBody = s.System.Find("Venus");
        s.Seconds(1);
        Assert.False(HasOwn());
        s.Missions.LeaveCommand.Execute(null);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = m.Events.Single(e => e.Name == "Halley's Comet").Utc;
        s.Seconds(1);
        Assert.Equal("Venus", s.Vm.SelectedBody!.Name);
        Assert.True(HasOwn());
    });

    private const string Near = "Halley's shape is known to about 1 km, and which way it faced to about 10°";
    private const string Later = "Halley's shape is known to about 1 km. Which way it faces on this date is not known";

    /// <summary>The panel says where the comet's shape is from, how well it is known, and that nothing is known of how it is turned today.</summary>
    [Fact]
    public void ThePanelSaysHowWellTheShapeIsKnown() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        string Row(string label) => TestApp.Rows(s.Vm).Single(r => r.Label == label).Value;
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);
        s.Vm.SelectedBody = s.System.Find("1P/Halley");
        output.WriteLine(Row("Shape") + " | " + Row("Shape credit") + " | " + Row("Mean radius"));
        Assert.Contains("Vega 1, Vega 2 and Giotto", Row("Shape"));
        Assert.Contains(Later, Row("Shape"));
        Assert.Contains("haze", Row("Shape"));
        Assert.Contains("Stooke and Abergel", Row("Shape credit")); // the label of the file asks for both
        Assert.Equal("4.6 km", Row("Mean radius"));
        s.Missions.StartCommand.Execute(MissionCatalog.All.Single(x => x.Id == "vega-1"));
        s.Missions.GoToEventCommand.Execute(s.Missions.Events.Single(e => e.Name == "Halley's Comet"));
        s.Vm.SelectedBody = s.System.Find("1P/Halley");
        Assert.Contains(Near, Row("Shape"));
    });

#if !NEW_APP // LandingsHereTests has it for the new app.
    /// <summary>In the app's own window: the words are there while the comet shows its shape, at the flyby and in Explore, and large enough to read. They are not there when it is a dot, or behind the camera.</summary>
    [Fact]
    public void TheScreenSaysHowWellTheShapeIsKnown() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.Clock.IsRunning = false;
        w.Seconds(1.5);
        Assert.Equal("", w.Vm.Missions.ShapeNote);
        var comet = w.Controller.System!.AllBodies.Single(b => b.Id == Halley);
        void Closer()
        {
            w.Vm.SelectedBody = comet;
            w.Vm.CenterOnSelectedCommand.Execute(null);
            w.StopAnimations();
            for (int k = 0; k < 80 && comet.RadiusKm * 2 / AuKm / w.Camera().LookDirection.Length < 0.15; k++)
            {
                w.Controller.Wheel(120);
                w.StopAnimations();
            }
            w.Seconds(3);
        }
        Closer();
        Assert.True(w.Controller.IsDrawnAsShape(comet));
        Assert.Equal(Later, w.Vm.Missions.ShapeNote);

        w.Vm.Missions.StartCommand.Execute(MissionCatalog.All.Single(x => x.Id == "vega-2"));
        w.Vm.Missions.GoToEventCommand.Execute(w.Vm.Missions.Events.Single(e => e.Name == "Halley's Comet"));
        comet = w.Controller.System!.AllBodies.Single(b => b.Id == Halley);
        Closer();
        Assert.True(w.Controller.IsDrawnAsShape(comet));
        Assert.Equal(Near, w.Vm.Missions.ShapeNote);
        w.Layout();
        var note = TestWindow.Visible<TextBlock>(w.Root).Single(t => t.Text == Near);
        Assert.True(note.FontSize >= 14 && note.TextWrapping == TextWrapping.Wrap);

        w.Camera().LookDirection = w.Camera().LookDirection * -1; // away from it
        w.Seconds(3);
        Assert.Equal("", w.Vm.Missions.ShapeNote);
        w.Vm.ResetViewCommand.Execute(null);
        w.StopAnimations();
        w.Seconds(3);
        Assert.Equal("", w.Vm.Missions.ShapeNote);
    });
#endif

    /// <summary>After its last event Auto stops, with words, although the lander still stands on Venus.</summary>
    [Theory]
    [InlineData("vega-1")]
    [InlineData("vega-2")]
    public void AfterTheLastContactTheClockStops(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Missions.GoToEventCommand.Execute(s.Missions.Events[^1]);
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 900 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal((m.Main.EndUtc, false), (s.Vm.Clock.Utc, s.Vm.Clock.IsRunning));
        Assert.Equal(m.Main.EndNote, s.Missions.Message!.Text);
    });

#if !NEW_APP // LandingsHereTests has it for the new app, for each of its missions with more than one craft.
    /// <summary>Two craft that are not followed can be side by side: the lander and the balloon, seen from the craft that flies on. Each name can still be read, also at the edges of the view.</summary>
    [Theory]
    [InlineData(100, 200, 500, 300, 512, 302)]   // the followed craft far off, as when Vega passes Venus
    [InlineData(500, 300, 505, 301, 512, 302)]   // all three together
    [InlineData(500, 300, 505, 322, 512, 324)]   // the second already just below the first
    [InlineData(100, 200, 500, 595, 512, 597)]   // at the bottom
    [InlineData(500, 598, 505, 597, 512, 596)]
    [InlineData(500, 2, 505, 3, 512, 1)]         // at the top
    public void NoCraftsNameCoversAnother(double x0, double y0, double x1, double y1, double x2, double y2) => TestApp.OnUiThread(() =>
    {
        var canvas = new Canvas();
        canvas.Measure(new Size(800, 600));
        canvas.Arrange(new Rect(0, 0, 800, 600));
        var labels = new LabelOverlay(canvas);
        labels.Begin();
        labels.ShowCraft("Vega 2", new Point(x0, y0));
        labels.ShowOtherCraft("Lander", new Point(x1, y1));
        labels.ShowOtherCraft("Balloon", new Point(x2, y2));
        var names = labels.CraftNames;
        output.WriteLine(string.Join("; ", names));
        Assert.Equal(3, names.Count);
        Assert.All(names, n => Assert.True(n.Top >= 0 && n.Bottom <= 600, $"{n} is cut off"));
        Assert.False(names[0].IntersectsWith(names[1]) || names[0].IntersectsWith(names[2]) || names[1].IntersectsWith(names[2]), "two names cover each other");
        Assert.All(names.Skip(1), n => Assert.True(Math.Abs(n.Top + n.Height / 2 - y1) < 50, $"{n} is far from its marker"));
    });
#endif
}
