using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using SolarSystem3D.App.Views;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using MissionMessage = SolarSystem3D.App.Views.MissionMessage;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The whole list, and Galileo with its probe, New Horizons and Juno, used with the mouse and the keyboard in the app's own window, which is never shown: the buttons, the marks on the bar,
/// the keys, the slider, and the app's own way to load the catalogs again.
/// </summary>
public class OuterFiveWindowTests(ITestOutputHelper output)
{
    private static readonly Mission Galileo = Get("galileo"), NewHorizons = Get("new-horizons"), Juno = Get("juno");
    private static readonly MissionCraft Orbiter = Galileo.CraftFor("galileo"), Probe = Galileo.CraftFor("galileo-probe");

    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static MissionEvent Named(Mission m, string name) => m.Events.Single(e => e.Name == name);
    private static DateTime Utc(int year, int month = 1, int day = 1) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    private static TestWindow Open(int width = 1536, int height = 816, bool maximized = true)
    {
        var w = new TestWindow(width, height, maximized).Load();
        w.Named<TabControl>("Tabs").SelectedIndex = 1;
        w.Layout();
        return w;
    }

    /// <summary>The button of a mission in the list.</summary>
    private static Button InList(TestWindow w, Mission m) => TestWindow.Visible<Button>(w.Find<MissionsPanel>()).Single(b => ReferenceEquals(b.CommandParameter, m));

    /// <summary>The mark of an event on the bar, as the mouse finds it.</summary>
    private static Button Mark(TestWindow w, Mission m, string name) =>
        TestWindow.Visible<Button>(w.Find<MissionBar>()).Single(b => b.DataContext is ViewModels.MissionEventItem item && item.Event == Named(m, name));

    private static Button With(TestWindow w, ICommand command) => TestWindow.Visible<Button>(w.Root).Single(b => ReferenceEquals(b.Command, command));

    private static (Point3D, Vector3D, Vector3D) View(TestWindow w) => ((PerspectiveCamera)w.Viewport.Camera!) is var c ? (c.Position, c.LookDirection, c.UpDirection) : default;

    private static double FromMiddle(TestWindow w, CelestialBody body)
    {
        var at = body.Position - w.Controller.Center!.Position;
        return Vector3D.AngleBetween(new Point3D(at.X, at.Y, at.Z) - w.Viewport.Camera!.Position, w.Viewport.Camera!.LookDirection);
    }

    private static string Row(TestWindow w, string label) => w.Vm.InfoRows.Single(r => r.Label == label).Value;

    // ------------------------------------------------------------------ the list

    /// <summary>
    /// Each of them, in the smallest window, reached with the Tab key from the search box and started with Enter or Space, and started again with the mouse. Each time its path, marker and message
    /// are there, and leaving it puts everything back as it was.
    /// </summary>
    [Fact]
    public void EveryMissionStartsWithTheKeyboardAndWithTheMouse() => TestWindow.Run(() =>
    {
        using var w = Open(1000, 640, false);
        var (missions, panel) = (w.Vm.Missions, w.Find<MissionsPanel>());
        var (view, utc) = (View(w), w.Vm.Clock.Utc);
        var listed = missions.Groups.SelectMany(g => g.Missions).Select(i => i.Mission).ToList();
        Assert.Equal((MissionCatalog.All.Count, 5), (listed.Count, missions.Groups.Count)); // the Moon, Mars, the outer planets, asteroids and comets, Mercury and Venus

        void IsOn(Mission m, string how)
        {
            Assert.True(missions.Current == m && w.Vm.Clock.IsRunning && missions.IsAuto && missions.IsRideAlong, $"{m.Name}, {how}");
            Assert.Equal(m.Events[0].Message, missions.Message!.Text);
            w.Seconds(2);
            Assert.True(w.Controller.CraftMarker is not null && w.Controller.MissionLines.FuturePoints.Count > 0, $"{m.Name}, {how}: nothing is drawn");
            Assert.Same(missions.Craft, w.Controller.Center);
            Assert.Contains("✓ Showing now", TestWindow.Texts(InList(w, m)));
            Assert.Equal(1, TestWindow.Texts(panel).Count(t => t == "✓ Showing now"));
        }
        void IsLeft(Mission m)
        {
            w.Seconds(2);
            Assert.True(!missions.IsOn && w.Controller.System!.Craft is null && w.Controller.System.OtherCraft.Count == 0, m.Name);
            Assert.Empty(TestWindow.Visible<MissionBar>(w.Root));
            Assert.Empty(TestWindow.Visible<MissionMessage>(w.Root));
            Assert.Equal((view, utc), (View(w), w.Vm.Clock.Utc));
            Assert.DoesNotContain("✓ Showing now", TestWindow.Texts(panel));
        }

        for (int k = 0; k < listed.Count; k++)
        {
            var m = listed[k];
            ((TextBox)panel.FindName("FindBox")).Focus();
            for (int tab = 0; tab <= k; tab++) ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            Assert.Same(InList(w, m), Keyboard.FocusedElement);
            w.Press(k % 2 == 0 ? Key.Enter : Key.Space);
            IsOn(m, "with the keyboard");
            w.Button("Leave mission").Focus();
            w.Press(k % 2 == 0 ? Key.Space : Key.Enter);
            IsLeft(m);

            w.Click(InList(w, m));
            IsOn(m, "with the mouse");
            w.Click(w.Button("Leave mission"));
            IsLeft(m);
        }
    });

    // ------------------------------------------------------------------ Galileo and its probe

    /// <summary>
    /// The probe followed by a click on its event's mark, Galileo by its button with the mouse, and the probe again with the keyboard; the slider "Body size" at 50 in the fall; and the button that runs the
    /// clock backwards, over the entry and over the release, where the view goes to Galileo.
    /// </summary>
    [Fact]
    public void GalileoAndItsProbeWithTheMouseAndTheKeyboard() => TestWindow.Run(() =>
    {
        using var w = Open();
        var missions = w.Vm.Missions;
        w.Click(InList(w, Galileo));
        w.Press(Key.Space);
        Assert.False(w.Vm.Clock.IsRunning);
        Assert.False(w.Button("Galileo probe, rides on Galileo until July 13, 1995").IsEnabled);

        w.Click(Mark(w, Galileo, "Release"));
        w.Seconds(2);
        Assert.Equal((Probe, MissionState.Flying), (missions.Session.Following, missions.State));
        Assert.Same(missions.Craft, w.Controller.Center);
        w.Click(w.Button("Galileo"));
        w.Seconds(2);
        Assert.Equal(Orbiter, missions.Session.Following);
        Assert.Same(missions.Craft, w.Controller.Center);
        Assert.Single(w.Controller.OtherCraftMarkers);
        w.Button("Galileo probe").Focus();
        w.Press(Key.Space);
        w.Seconds(2);
        Assert.Equal(Probe, missions.Session.Following);
        Assert.Equal("Galileo probe, followed", TestWindow.NameOf((UIElement)Keyboard.FocusedElement));

        // The fall, with the planets 50 times too large and back.
        w.Click(Mark(w, Galileo, "Entering the atmosphere"));
        w.Vm.Clock.Utc = Named(Galileo, "Parachute").Utc.AddMinutes(20);
        w.Seconds(2);
        Assert.Contains("The probe is below the cloud tops", TestWindow.Texts(w.Root));
        Assert.DoesNotContain(TestWindow.Texts(w.Root), t => t.StartsWith("Close-up", StringComparison.Ordinal));
        var slider = TestWindow.Logical<Slider>(w.Root).Single(s => s.Maximum == 3 && s.Minimum == 0);
        slider.Value = Math.Log10(50);
        w.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 90; k++)
        {
            w.Controller.Frame(w.Now(1 / 30.0));
            var (position, look, up) = View(w);
            Assert.True(double.IsFinite(position.X + position.Y + position.Z + look.X + look.Y + look.Z + up.X + up.Y + up.Z), $"frame {k}");
        }
        w.Vm.Clock.IsRunning = false;
        w.Layout();
        Assert.Contains("Planets and moons are drawn 50 times too large, so the spacecraft can look inside them", TestWindow.Texts(w.Root));
        Assert.Contains("The probe is below the cloud tops", TestWindow.Texts(w.Root)); // which is as true as before: it is about the real planet
        slider.Value = 0;
        w.Seconds(2);
        Assert.NotNull(w.Controller.CraftMarker);

        // Backwards with the button: over the entry, and over the release.
        foreach (var (name, minutes) in new[] { ("Entering the atmosphere", 4), ("Release", 30) })
        {
            var at = Named(Galileo, name).Utc;
            w.Click(Mark(w, Galileo, name));
            w.Vm.Clock.Utc = at.AddMinutes(minutes);
            w.Seconds(2);
            Assert.Equal(Probe, missions.Session.Following);
            w.Click(With(w, w.Vm.PlayBackwardCommand));
            Assert.True(w.Vm.Clock is { IsRunning: true, IsReversed: true });
            var look = View(w).Item2;
            double seconds = 0, fastest = 0;
            for (; seconds < 60 && w.Vm.Clock.Utc > at.AddMinutes(-minutes); seconds += 1 / 30.0)
            {
                w.Controller.Frame(w.Now(1 / 30.0));
                fastest = Math.Max(fastest, 30 * Vector3D.AngleBetween(look, View(w).Item2));
                look = View(w).Item2;
                Assert.True(w.Controller.CraftMarker is not null || w.Controller.OtherCraftMarkers.Count > 0, $"no craft in view at {w.Vm.Clock.Utc:HH:mm:ss}");
            }
            w.Click(With(w, w.Vm.PlayForwardCommand));
            w.Press(Key.Space);
            Assert.False(w.Vm.Clock.IsRunning);
            w.Seconds(2);
            output.WriteLine($"{name}: {seconds:F0} s backwards, the view turns at most {fastest:F1} degrees a second");
            Assert.True(fastest < 40.01);
            Assert.Equal(name == "Release" ? Orbiter : Probe, missions.Session.Following);
        }
    });

    /// <summary>Galileo and its probe left from each state there is, with the mouse and with the keyboard: everything is as it was before the mission.</summary>
    [Fact]
    public void LeavingGalileoFromEveryState() => TestWindow.Run(() =>
    {
        using var w = Open();
        var missions = w.Vm.Missions;
        var (view, utc, center) = (View(w), w.Vm.Clock.Utc, w.Controller.Center);
        void To(DateTime date, MissionCraft craft)
        {
            w.Vm.Clock.Utc = date;
            if (missions.Session.Following != craft) missions.FollowCraftCommand.Execute(craft);
        }
        DateTime entry = Named(Galileo, "Entering the atmosphere").Utc, last = Named(Galileo, "Last data").Utc, release = Named(Galileo, "Release").Utc;
        var states = new (string What, MissionState State, Action Set)[]
        {
            ("before the launch", MissionState.BeforeLaunch, () => To(Utc(1980), Orbiter)),
            ("the cruise", MissionState.Flying, () => To(Utc(1991, 4), Orbiter)),
            ("the camera on its way", MissionState.Flying, () => missions.GoToEventCommand.Execute(Named(Galileo, "Gaspra"))),
            ("the probe coasting", MissionState.Flying, () => To(Utc(1995, 10), Probe)),
            ("the probe falling", MissionState.Flying, () => To(entry.AddMinutes(30), Probe)),
            ("the probe silent", MissionState.AfterEnd, () => To(last.AddMinutes(20), Probe)),
            ("backwards over the release", MissionState.Flying, () => { To(release.AddMinutes(1), Probe); w.Vm.PlayBackwardCommand.Execute(null); w.Seconds(4); }),
            ("in orbit", MissionState.Flying, () => To(Utc(1999, 3), Orbiter)),
            ("in orbit, the whole path", MissionState.Flying, () => { To(Utc(1999, 3), Orbiter); missions.WholePathCommand.Execute(null); }),
            ("a close-up of Io", MissionState.Flying, () => { To(Named(Galileo, "Io").Utc, Orbiter); w.Seconds(2); missions.CloseUpCommand.Execute(null); }),
            ("after the end", MissionState.AfterEnd, () => To(Utc(2010), Orbiter)),
            ("at body size 50", MissionState.Flying, () => { To(entry.AddMinutes(30), Probe); w.Vm.Display.BodyScale = 50; }),
        };
        int number = 0;
        foreach (var (what, state, set) in states)
        {
            w.Click(InList(w, Galileo));
            w.Vm.Clock.IsRunning = false;
            set();
            w.Seconds(what == "the camera on its way" ? 0.3 : 2);
            Assert.True(missions.State == state, $"{what}: {missions.State}");
            var leave = w.Vm.SelectedBody is Spacecraft ? w.Button("Leave mission") : null;
            if (leave is null)
            {
                w.Click(w.Button(missions.BackText));
                leave = w.Button("Leave mission");
            }
            if (number++ % 2 == 0) w.Click(leave);
            else
            {
                leave.Focus();
                w.Press(Key.Enter);
            }
            w.Seconds(2);
            w.Vm.Display.BodyScale = 1;
            Assert.False(missions.IsOn, what);
            Assert.True((view, utc, center) == (View(w), w.Vm.Clock.Utc, w.Controller.Center), $"{what}: the view is not as it was");
            Assert.True(w.Vm.SelectedBody is null && w.Vm.Clock is { IsRunning: false, IsReversed: false, AutoSecondsPerSecond: null, PauseAt: null }, what);
            Assert.True(w.Controller.System!.Craft is null && w.Controller.System.OtherCraft.Count == 0 && w.Controller.MissionLines.PastPoints.Count == 0, what);
            Assert.Empty(TestWindow.Visible<CraftPanel>(w.Root));
            Assert.Empty(TestWindow.Visible<MissionBar>(w.Root));
            Assert.Empty(TestWindow.Visible<MissionMessage>(w.Root));
            Assert.DoesNotContain(TestWindow.Texts(w.Root), t => t.Contains("too large") || t.Contains("Path shown"));
        }
    });

    // ------------------------------------------------------------------ today

    /// <summary>The button Now with the two that still fly: where the craft is today by the forecast, with its planet or the Sun behind it, and the clock runs on from there.</summary>
    [Fact]
    public void NowWithJunoAndNewHorizons() => TestWindow.Run(() =>
    {
        using var w = Open();
        var missions = w.Vm.Missions;
        foreach (var m in new[] { Juno, NewHorizons })
        {
            w.Click(InList(w, m));
            w.Seconds(2);
            w.Click(With(w, w.Vm.NowCommand));
            var now = w.Vm.Clock.Utc;
            Assert.True((DateTime.UtcNow - now).Duration() < TimeSpan.FromMinutes(5));
            w.Seconds(2);
            if (m == Juno && now >= Juno.EndUtc) // from September 2028 on, until the app has a newer path
            {
                Assert.Equal((MissionState.AfterEnd, Juno.Main.EndNote), (missions.State, missions.Message!.Text));
                continue;
            }
            Assert.Equal((MissionState.Flying, "Predicted"), (missions.State, Row(w, "Path")));
            Assert.StartsWith(m.Main.AccuracyOf![PathLabel.Predicted], Row(w, "Accuracy"));
            Assert.NotNull(w.Controller.CraftMarker);
            Assert.Same(missions.Craft, w.Controller.Center);
            var behind = w.Controller.System!.Find(m == Juno ? "Jupiter" : "Sun")!;
            Assert.InRange(FromMiddle(w, behind), 0, 20);
            Assert.Equal(behind.Id, w.Controller.PathSeenFrom);
            Assert.True(w.Vm.Clock.IsRunning && w.Vm.Clock.Utc > now);
            output.WriteLine($"{m.Name} on {w.Vm.Clock.Utc:u}: {string.Join("; ", w.Vm.InfoRows.Take(4).Select(r => $"{r.Label} {r.Value}"))}; {missions.SpeedText}");
        }
    });

    // ------------------------------------------------------------------ the catalogs loaded again

    /// <summary>
    /// The catalogs loaded again in the app's own way, as after a download, while the clock runs past the asteroid: the craft and the asteroid stay in the view, which does not jump, and the new asteroid
    /// is the one shown from then on.
    /// </summary>
    [Theory]
    [InlineData("new-horizons", "Arrokoth")]
    [InlineData("galileo", "Gaspra")]
    public void TheCatalogsLoadedAgainDuringAFlyby(string id, string name) => TestWindow.Run(() =>
    {
        using var w = Open();
        var m = Get(id);
        var e = Named(m, name);
        w.Click(InList(w, m));
        w.Click(Mark(w, m, name));
        w.Vm.Clock.Utc = e.Utc.AddMinutes(-10);
        w.Seconds(3);
        w.Vm.Clock.IsRunning = true;
        w.Seconds(0.5);
        var before = w.Controller.System!.Body(e.LookAtBodyId!);
        int had = w.Controller.System.SmallBodies.Count;

        bool loaded = false;
        w.Vm.PropertyChanged += (_, p) => loaded |= p.PropertyName == nameof(w.Vm.CatalogStatus) && w.Vm.CatalogStatus.Contains("built-in snapshot)");
        // In the dispatcher, as the click of a button is in the app: what comes after the loading then runs on this thread.
        Dispatcher.CurrentDispatcher.Invoke(() => w.Vm.UseBuiltInCatalogsCommand.Execute(null));
        var last = View(w).Item2;
        double angle = FromMiddle(w, before), most = 0, fastest = 0;
        for (int k = 0; k < 3000 && w.Vm.Clock.Utc < e.Utc.AddMinutes(10); k++)
        {
            if (!loaded && w.Vm.Clock.Utc > e.Utc.AddMinutes(-5)) // the reading takes about a second on another thread: the flight waits for it here
            {
                Thread.Sleep(10);
                TestWindow.Pump(DispatcherPriority.Background);
                continue;
            }
            w.Controller.Frame(w.Now(1 / 30.0));
            TestWindow.Pump(DispatcherPriority.Background);
            var asteroid = w.Controller.System.Body(e.LookAtBodyId!);
            Assert.True(w.Controller.CraftMarker is not null, $"no craft at {w.Vm.Clock.Utc:HH:mm:ss}");
            var shown = w.Controller.AsteroidShown(asteroid);
            Assert.True(shown.Ball != shown.Dot, $"{shown} at {w.Vm.Clock.Utc:HH:mm:ss}");
            most = Math.Max(most, Math.Abs(FromMiddle(w, asteroid) - angle));
            angle = FromMiddle(w, asteroid);
            fastest = Math.Max(fastest, 30 * Vector3D.AngleBetween(last, View(w).Item2));
            last = View(w).Item2;
        }
        Assert.True(loaded && w.Vm.Clock.Utc >= e.Utc.AddMinutes(10), $"loaded {loaded}, {w.Vm.Clock.Utc:u}");
        Assert.NotSame(before, w.Controller.System.Body(e.LookAtBodyId!));
        Assert.True(w.Controller.System.SmallBodies.Count > had + 1000);
        output.WriteLine($"{name}: {had:N0} small bodies before, {w.Controller.System.SmallBodies.Count:N0} after; the asteroid moves at most {most:F2} degrees in a frame, the view turns at most {fastest:F1} degrees a second");
        Assert.True(most < 2 && fastest < 40.01);
        Assert.Contains(TestWindow.Texts(w.Named<Canvas>("Overlay")), t => t.Contains(name));
        w.Click(w.Button("Leave mission"));
        w.Seconds(2);
        Assert.Same(w.Controller.System.Sun, w.Controller.Center);
    });
}
