using AstroCore.Astronomy;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Desktop.Scene;
using Xunit.Abstractions;
using static SolarSystem3D.Desktop.Tests.MainWindowTests;
using static SolarSystem3D.Desktop.Tests.MissionPanelsTests;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>What the tests of the app for Windows wanted up to version 1.8.1 and no other test of this app does.</summary>
public class AsIn181Tests(ITestOutputHelper output)
{
    private static readonly Mission Spirit = Named("spirit"), CassiniHuygens = Named("cassini-huygens");

    private static void Pictures(MainWindow window, int count, double seconds = 1 / 30.0)
    {
        for (int k = 0; k < count; k++) window.Controller.Frame(TimeSpan.FromSeconds(seconds));
    }

    // ------------------------------------------------------------------ the keyboard

    /// <summary>When a button has nothing more to do, the keyboard goes to its neighbor and is not lost.</summary>
    [Fact]
    public void AtTheLastEventTheKeyboardGoesToPrevious() => Screen.Run(async () =>
    {
        var window = await Started(Voyager2);
        var next = Button(window.MissionBar, "Next event");
        next.Focus(NavigationMethod.Tab);
        for (int k = 1; k < Voyager2.Events.Count; k++)
        {
            Assert.True(next.IsFocused);
            Press(window, Key.Enter, PhysicalKey.Enter);
            Assert.Equal(k, window.Vm.Missions.EventIndex);
        }
        Assert.False(next.IsEffectivelyEnabled);
        Assert.True(Button(window.MissionBar, "Previous event").IsFocused);
        window.Close();
    });

    [Fact]
    public void SpacePlaysFromTheClosedSpeedBox() => Screen.Run(async () =>
    {
        var window = await Started(Voyager1);
        var box = window.Bar.Find<ComboBox>("SpeedBox");
        Assert.True(box.Focus());
        foreach (bool runs in new[] { true, false })
        {
            Press(window, Key.Space, PhysicalKey.Space);
            Assert.Equal(runs, window.Vm.Clock.IsRunning);
            Assert.False(box.IsDropDownOpen);
            Assert.True(box.IsFocused);
        }
        window.Close();
    });

    /// <summary>
    /// When the clock stops by itself the picture takes the keyboard from a mission button, which would press itself on Space; then Space plays. A box that is typed in keeps it: the rest of the typing
    /// would be shortcuts.
    /// </summary>
    [Fact]
    public void WhenTheClockStopsByItselfSpacePlaysAndABoxKeepsTheKeyboard() => Screen.Run(async () =>
    {
        var window = await Started(Spirit);
        var clock = window.Vm.Clock;
        void Stop(Control with)
        {
            clock.Utc = Spirit.Landing!.TouchdownUtc.AddMinutes(-30);
            window.Vm.Missions.SpeedChoice = TimeRate.Auto;
            Screen.Tick();
            Assert.True((with is CalendarDatePicker ? Visible<TextBox>(with).Single() : with).Focus(), "cannot have the keyboard: " + with.Name);
            clock.IsRunning = true;
            for (int k = 0; k < 4800 && clock.IsRunning; k++) clock.Advance(TimeSpan.FromSeconds(0.25));
            Screen.Tick();
            Assert.False(clock.IsRunning);
        }
        Stop(Button(window.MissionBar, "Next event"));
        Assert.True(window.View.IsFocused);
        Press(window, Key.Space, PhysicalKey.Space);
        Assert.True(clock.IsRunning);
        foreach (bool missions in new[] { true, false })
        {
            window.Explore.ShowsMissions = missions;
            Screen.Tick();
            Control search = missions ? window.Explore.Find<Views.MissionsPanel>("Missions").Find<TextBox>("FindBox") : window.Explore.Find<TextBox>("SearchBox");
            foreach (var box in new[] { search, window.Bar.Find<TextBox>("TimeBox"), window.Bar.Find<CalendarDatePicker>("DateBox"), window.Bar.Find<ComboBox>("SpeedBox") })
            {
                Stop(box);
                Assert.True(box.IsKeyboardFocusWithin, $"{box.Name} lost the keyboard");
            }
        }
        window.Close();
    });

    /// <summary>Page Down reaches the facts below the edge, with the keyboard on a button of the panel.</summary>
    [Fact]
    public void ThePanelScrollsFromTheKeyboard() => Screen.Run(async () =>
    {
        var window = await Started(Voyager1, 1500, 500);
        var scroll = window.Facts.Find<ScrollViewer>("Scroll");
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        Assert.True(Button(window.Facts, "Leave mission").Focus(NavigationMethod.Tab));
        Press(window, Key.PageDown, PhysicalKey.PageDown);
        Screen.Tick();
        Assert.True(scroll.Offset.Y > 0);
        window.Close();
    });

    /// <summary>
    /// The buttons "Cassini" and "Huygens": pressed with Space and Enter, the followed one with a check mark, spoken names, and Huygens gray while Cassini carries it, with the reason in words. When the
    /// clock goes back to that time, the keyboard goes from Huygens' button to Cassini's.
    /// </summary>
    [Fact]
    public void TheButtonsOfTwoCraftWorkFromTheKeyboard() => Screen.Run(async () =>
    {
        var window = await Started(CassiniHuygens);
        var missions = window.Vm.Missions;
        const string rides = "Huygens, rides on Cassini until December 25, 2004";
        Assert.False(Button(window.Facts, rides).IsEffectivelyEnabled);
        Assert.Contains("✓ Cassini", Texts(window.Facts));
        Assert.NotEqual("", missions.CraftNote);
        Assert.Contains(missions.CraftNote, Texts(window.Facts));

        window.Vm.Clock.Utc = new(2005, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Screen.Tick();
        foreach (var (key, physical, name) in new[] { (Key.Space, PhysicalKey.Space, "Huygens"), (Key.Enter, PhysicalKey.Enter, "Cassini"), (Key.Space, PhysicalKey.Space, "Huygens") })
        {
            Assert.True(Button(window.Facts, name).Focus(NavigationMethod.Tab));
            Press(window, key, physical);
            await Settled(window);
            Assert.Equal((name, name), (missions.Craft!.Name, window.Vm.SelectedTitle));
            Assert.Contains("✓ " + name, Texts(window.Facts));
            Assert.True(Button(window.Facts, name + ", followed").IsFocused);
            Assert.Same(missions.Craft, window.Content3D.Origin);
        }
        window.Vm.Clock.Utc = new(2004, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        Screen.Tick();
        Assert.Equal("Cassini", missions.Craft!.Name);
        Assert.False(Button(window.Facts, rides).IsEffectivelyEnabled);
        Assert.True(Button(window.Facts, "Cassini, followed").IsFocused);
        window.Close();
    });

    /// <summary>For whoever works with the keyboard: a frame is drawn round the button of a mission that has it.</summary>
    [Fact]
    public void WhichButtonHasTheKeyboardCanBeSeen() => Screen.Run(async () =>
    {
        var window = await Started(CassiniHuygens);
        var unseen = new List<string>();
        int buttons = 0;
        foreach (var button in Visible<Button>(window).Where(b => b.IsEffectivelyEnabled && b.Focusable && (b.Classes.Contains("mission") || b.Classes.Contains("event"))).ToList())
        {
            Assert.True(button.Focus(NavigationMethod.Tab));
            Screen.Tick();
            buttons++;
            if (AdornerLayer.GetAdornerLayer(button)?.Children.Any(c => c.IsVisible && AdornerLayer.GetAdornedElement(c) == button) != true) unseen.Add(AutomationProperties.GetName(button) ?? $"{button.Content}");
        }
        window.Close();
        Assert.True(buttons > MissionCatalog.All.Count + 10 && unseen.Count == 0, $"{buttons} buttons, no frame on: {string.Join("; ", unseen.Take(12))}");
    });

    // ------------------------------------------------------------------ the panels

    /// <summary>Going to the missions and back leaves the other tab as it was: how far it was scrolled, what was open, and what was typed.</summary>
    [Fact]
    public void ExploreIsAsItWasAfterSwitchingTabs() => Screen.Run(async () =>
    {
        var window = await Show(1500, 700);
        var scroll = window.Explore.Find<ScrollViewer>("Scroll");
        var parts = Visible<Expander>(window.Explore).ToList();
        Assert.Equal(6, parts.Count);
        parts[1].IsExpanded = false;
        parts[5].IsExpanded = true;
        window.Vm.SearchText = "Titan";
        Screen.Tick();
        scroll.Offset = new(0, 150);
        Screen.Tick();
        var (texts, open) = (Texts(scroll), parts.Select(p => p.IsExpanded).ToList());
        Assert.Equal(150, scroll.Offset.Y);
        for (int k = 0; k < 2; k++)
        {
            window.Explore.ShowsMissions = true;
            Screen.Tick();
            Assert.DoesNotContain(scroll, Visible<ScrollViewer>(window.Explore));
            window.Vm.Missions.StartCommand.Execute(Voyager1);
            Screen.Tick();
            window.Explore.ShowsMissions = false;
            Screen.Tick();
            Assert.Equal(150, scroll.Offset.Y);
            Assert.Equal(open, parts.Select(p => p.IsExpanded));
            Assert.Equal(texts, Texts(scroll));
        }
        window.Close();
    });

    /// <summary>In a window of the size of the owner's laptop, the buttons and the first two facts of each craft are in view without scrolling, on the way, at the end, and on the ground.</summary>
    [Fact]
    public void TheButtonsAndTheFirstFactsAreInViewWithoutScrolling() => Screen.Run(async () =>
    {
        var window = await Show(1000, 640);
        var facts = window.Find<ToggleButton>("FactsButton");
        if (facts.IsChecked != true) Click(window, facts);
        var missions = window.Vm.Missions;
        var wrong = new List<string>();
        foreach (var m in MissionCatalog.All)
        {
            missions.StartCommand.Execute(m);
            window.Vm.Clock.IsRunning = false;
            foreach (var e in m.Events)
            {
                missions.GoToEventCommand.Execute(e);
                Pictures(window, 1);
                Screen.Tick();
                var view = Of(window, window.Facts.Find<ScrollViewer>("Scroll"));
                var panel = Visible<Views.CraftPanel>(window).Single();
                var must = Visible<Button>(panel).Cast<Visual>().Concat(Visible<TextBlock>(panel.Find<ItemsControl>("Rows")).Take(4));
                foreach (var part in must)
                    if (!view.Contains(Of(window, part))) wrong.Add($"{m.Name}, {e.Name}: {(part as TextBlock)?.Text ?? AutomationProperties.GetName((Control)part)} at {Of(window, part)}, the panel {view}");
                wrong.AddRange(Visible<TextBlock>(panel).Where(t => !string.IsNullOrEmpty(t.Text) && IsCut(t)).Select(t => $"{m.Name}, {e.Name}: cut off: {t.Text}"));
            }
        }
        window.Close();
        Assert.True(wrong.Count == 0, $"{wrong.Count} times\n{string.Join("\n", wrong.Take(8))}");
    });

    // ------------------------------------------------------------------ the view

    [Fact]
    public void OneMoonIsNotCalledMoons() => Screen.Run(async () =>
    {
        var window = await Started(Named("apollo11"));
        GoTo(window, Named("apollo11").Events.Single(e => e.Name == "The way down"));
        await Settled(window);
        Assert.EndsWith("·   1 moon in view", window.Vm.StatusText);
        window.Vm.Missions.StartCommand.Execute(Voyager1);
        window.Vm.Clock.IsRunning = false;
        GoTo(window, Voyager1.Events.Single(e => e.Name == "Saturn"));
        await Settled(window);
        Assert.Matches(@"·   ([2-9]|\d\d+) moons in view$", window.Vm.StatusText);
        window.Close();
    });

    /// <summary>On the way to Neptune its north comes into view, of which the map has no picture. The note comes once and does not flicker.</summary>
    [Fact]
    public void TheNoteComesWhenTheMissingPartShowsAndDoesNotFlicker() => Screen.Run(async () =>
    {
        var window = await Started(Voyager2);
        var neptune = Voyager2.Events.Single(e => e.Name == "Neptune");
        GoTo(window, neptune);
        await Settled(window);
        await Screen.Until(() => window.Vm.Missions.MapNote != "", "the map of Neptune and its note", 60);
        window.Vm.Clock.Utc = neptune.Utc.AddHours(-8);
        for (int k = 0; k < 90; k++) { Pictures(window, 1); Screen.Tick(); }
        Assert.Equal("", window.Vm.Missions.MapNote);
        window.Vm.Clock.IsRunning = true;
        int changes = 0;
        bool shows = false;
        for (int k = 0; k < 20_000 && window.Vm.Clock.Utc < neptune.Utc; k++)
        {
            Pictures(window, 1);
            window.Content3D.Update();
            Screen.Tick();
            if (window.Vm.Missions.MapNote != "" == shows) continue;
            shows = !shows;
            changes++;
        }
        Assert.True(window.Vm.Clock.Utc >= neptune.Utc, $"only came to {window.Vm.Clock.Utc:O}");
        Assert.Equal((1, true), (changes, shows));
        window.Close();
    });

    /// <summary>In the whole path of every mission the wheel goes out, and in and back again, up to the end of the calendar.</summary>
    [Fact]
    public void InTheWholePathTheWheelGoesOutAndComesBack() => Screen.Run(async () =>
    {
        var window = await Show(1000, 640);
        var camera = window.Content3D.Camera;
        var wrong = new List<string>();
        foreach (var m in MissionCatalog.All)
        {
            window.Vm.Missions.StartCommand.Execute(m);
            window.Vm.Clock.IsRunning = false;
            foreach (int year in new[] { 2026, 2049 })
            {
                window.Vm.Clock.Utc = new(year, 12, 1, 0, 0, 0, DateTimeKind.Utc);
                window.Vm.Missions.WholePathCommand.Execute(null);
                Screen.Tick();
                void Rest() { for (int n = 0; n < 200 && (n < 3 || window.Controller.IsMoving); n++) Pictures(window, 1, 0.25); }
                Rest();
                double start = camera.DistanceKm;
                void Turn(int notches, int times) { for (int k = 0; k < times; k++) window.Controller.Wheel(notches); Rest(); }
                Turn(-1, 1);
                double farther = camera.DistanceKm / start;
                Turn(1, 7);
                double nearer = camera.DistanceKm / start;
                Turn(-1, 6);
                if (farther < 1.05 || nearer > 0.95 || Math.Abs(camera.DistanceKm / start - 1) > 0.001)
                    wrong.Add($"{m.Name}, {year}, from {start:N0} km: out {farther:0.000}, in {nearer:0.000}, back {camera.DistanceKm / start:0.0000}");
            }
        }
        window.Close();
        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Take(12)));
    });

    /// <summary>After Cassini's end its button goes back to it from Huygens on Titan: its last words show, and the view is at Saturn, where its path ended.</summary>
    [Fact]
    public void AfterTheEndTheViewOfCassiniIsAtSaturn() => Screen.Run(async () =>
    {
        var window = await Started(CassiniHuygens);
        var missions = window.Vm.Missions;
        window.Vm.Clock.Utc = new(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Screen.Tick();
        Click(window, Button(window.Facts, "Huygens"));
        await Settled(window);
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        Click(window, Button(window.Facts, "Cassini"));
        await Settled(window);
        Assert.Equal((MissionState.AfterEnd, CassiniHuygens.Craft[0].EndNote), (missions.State, missions.Message!.Text));
        var scene = window.Content3D;
        var place = scene.Camera.Project(scene.At(scene.System!.Find("Saturn")!));
        Assert.True(place is { } p && scene.Camera.IsInPicture(p), $"Saturn at {place}");
        window.Close();
    });

    /// <summary>All the way through a landing: whenever the names of places have been on for a while there is a name or a sentence, never neither and never both.</summary>
    [Theory]
    [InlineData("vega-1", "Venus", "venus.tsv"), InlineData("venera-13", "Venus", "venus.tsv"), InlineData("viking-1", "Mars", "mars.tsv"), InlineData("apollo11", "the Moon", "moon.tsv")]
    public void NearTheGroundThereIsANameOrASentence(string id, string world, string file) => Screen.Run(async () =>
    {
        var m = Named(id);
        var window = await Started(m);
        var missions = window.Vm.Missions;
        GoTo(window, m.Events.Single(e => e.Name is "Entering the atmosphere" or "The way down"));
        await Settled(window);
        window.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 80; k++) { Pictures(window, 1, 0.1); Screen.Tick(); }
        Assert.True(window.Vm.Display.LabelFeatures); // as in every mission (SS-096)
        Assert.Equal("", missions.NamesNote); // but not asked for, so nothing says that there are none
        window.Vm.Display.LabelFeatures = false;
        window.Vm.Display.LabelFeatures = true;
        var known = FeatureNames.Load(file).Select(f => f.Name).ToHashSet();
        // The clock also goes on by the time that a picture really takes, so how far down the craft is after so many of them depends on the computer. Therefore no single moment is looked at, but the whole way.
        var notes = new HashSet<string>();
        int changes = 0, neither = 0, longest = 0;
        for (int k = 0; k < 600; k++)
        {
            string before = missions.NamesNote;
            Pictures(window, 1, 0.1);
            Screen.Tick();
            if (missions.NamesNote != before) changes++;
            if (missions.NamesNote != "") notes.Add(missions.NamesNote);
            bool named = Visible<NameLayer>(window).Single().Names.Any(n => known.Contains(n.Text));
            Assert.False(named && missions.NamesNote != "", $"a name and \"{missions.NamesNote}\"");
            neither = named || missions.NamesNote != "" ? 0 : neither + 1;
            longest = Math.Max(longest, neither);
        }
        output.WriteLine($"{changes} changes in a minute, neither for at most {longest / 10.0} s");
        Assert.True(longest <= 14, $"for {longest / 10.0} s neither a name nor a word");
        Assert.InRange(changes, 0, 12);
        Assert.NotEmpty(notes);
        Assert.All(notes, note =>
        {
            Assert.StartsWith($"None of the names on {world} is in view. The nearest is ", note);
            Assert.Contains(note[(note.LastIndexOf(" is ", StringComparison.Ordinal) + 4)..^1], known);
        });
        window.Close();
    });

    // ------------------------------------------------------------------ into a mission and out of it

    /// <summary>Every mission starts from its button in the list, and when it is left everything is as it was before: the view, what is in its middle, the date and the clock.</summary>
    [Fact]
    public void EveryMissionStartsFromTheListAndLeavesAllAsItWas() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var missions = window.Vm.Missions;
        window.Explore.ShowsMissions = true;
        Screen.Tick();
        var before = AsItIs(window);
        var wrong = new List<string>();
        int number = 0;
        foreach (var m in missions.Groups.SelectMany(g => g.Missions).Select(i => i.Mission).ToList())
        {
            var button = Visible<Button>(window.Explore).Single(b => (b.DataContext as SolarSystem3D.App.ViewModels.MissionItem)?.Mission == m);
            var (key, physical) = number++ % 2 == 0 ? (Key.Enter, PhysicalKey.Enter) : (Key.Space, PhysicalKey.Space);
            Assert.True(button.Focus(NavigationMethod.Tab), m.Name);
            Press(window, key, physical);
            bool starts = missions.Current == m && window.Vm.Clock.IsRunning && missions.IsAuto && missions.IsRideAlong && missions.Message?.Text == m.Events[0].Message;
            Pictures(window, 8, 0.25);
            Screen.Tick();
            if (!starts || window.Content3D.Origin != missions.Craft || Texts(window.Explore).Count(t => t == "✓ Showing now") != 1) wrong.Add($"{m.Name} does not start as it should");
            Assert.True(Button(window.Facts, "Leave mission").Focus(NavigationMethod.Tab), m.Name);
            Press(window, key, physical);
            Pictures(window, 8, 0.25);
            Screen.Tick();
            if (AsItIs(window) != before) wrong.Add($"after {m.Name}: {AsItIs(window)} and not {before}");
        }
        window.Close();
        Assert.True(number == MissionCatalog.All.Count && wrong.Count == 0, $"{number} missions\n{string.Join("\n", wrong.Take(8))}");
    });

    private static Vector3d Direction(SceneContent scene) => scene.Camera.EyeKm * (1 / scene.Camera.EyeKm.Length);

    private static string AsItIs(MainWindow window)
    {
        var (vm, scene) = (window.Vm, window.Content3D);
        return FormattableString.Invariant($"{scene.Origin?.Name}, from {scene.Camera.DistanceKm:N0} km, eye {Direction(scene).X:F4} {Direction(scene).Y:F4} {Direction(scene).Z:F4}, ")
            + FormattableString.Invariant($"{vm.Clock.Utc:O}, runs {vm.Clock.IsRunning}, back {vm.Clock.IsReversed}, auto {vm.Clock.AutoSecondsPerSecond}, pause {vm.Clock.PauseAt}, selected {vm.SelectedBody?.Name}, ")
            + $"mission {vm.Missions.IsOn} {scene.System!.Craft?.Name} {scene.System.OtherCraft.Count}, bar {window.MissionBar.IsVisible}, message {window.MissionMessage.IsVisible}, craft {Visible<Views.CraftPanel>(window).Any()}";
    }

    /// <summary>Galileo and its probe left from each state there is: everything is as it was before the mission.</summary>
    [Fact]
    public void LeavingGalileoFromEveryState() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var (vm, missions, galileo) = (window.Vm, window.Vm.Missions, Named("galileo"));
        MissionCraft orbiter = galileo.Craft[0], probe = galileo.Craft[1];
        DateTime On(string name) => galileo.Events.Single(e => e.Name == name).Utc;
        static DateTime Utc(int year, int month = 1) => new(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        void To(DateTime date, MissionCraft craft)
        {
            vm.Clock.Utc = date;
            if (missions.Session.Following != craft) missions.FollowCraftCommand.Execute(craft);
        }
        var states = new (string What, MissionState State, Action Set)[]
        {
            ("before the launch", MissionState.BeforeLaunch, () => To(Utc(1980), orbiter)),
            ("the cruise", MissionState.Flying, () => To(Utc(1991, 4), orbiter)),
            ("the camera on its way", MissionState.Flying, () => missions.GoToEventCommand.Execute(galileo.Events.Single(e => e.Name == "Gaspra"))),
            ("the probe coasting", MissionState.Flying, () => To(Utc(1995, 10), probe)),
            ("the probe falling", MissionState.Flying, () => To(On("Entering the atmosphere").AddMinutes(30), probe)),
            ("the probe silent", MissionState.AfterEnd, () => To(On("Last data").AddMinutes(20), probe)),
            ("backwards over the release", MissionState.Flying, () => { To(On("Release").AddMinutes(1), probe); vm.PlayBackwardCommand.Execute(null); Pictures(window, 16, 0.25); }),
            ("in orbit", MissionState.Flying, () => To(Utc(1999, 3), orbiter)),
            ("in orbit, the whole path", MissionState.Flying, () => { To(Utc(1999, 3), orbiter); missions.WholePathCommand.Execute(null); }),
            ("a close-up of Io", MissionState.Flying, () => { To(On("Io"), orbiter); Pictures(window, 8, 0.25); missions.CloseUpCommand.Execute(null); }),
            ("after the end", MissionState.AfterEnd, () => To(Utc(2010), orbiter)),
            ("with large bodies", MissionState.Flying, () => { To(On("Entering the atmosphere").AddMinutes(30), probe); vm.Display.BodyScale = 50; }),
        };
        string before = AsItIs(window);
        foreach (var (what, state, set) in states)
        {
            missions.StartCommand.Execute(galileo);
            vm.Clock.IsRunning = false;
            set();
            Pictures(window, what == "the camera on its way" ? 2 : 8, what == "the camera on its way" ? 0.15 : 0.25);
            Screen.Tick();
            Assert.True(missions.State == state, $"{what}: {missions.State}");
            if (!vm.IsCraftSelected) Click(window, Button(window.Facts, missions.BackText));
            Click(window, Button(window.Facts, "Leave mission"));
            Pictures(window, 8, 0.25);
            vm.Display.BodyScale = 1;
            Pictures(window, 2);
            Screen.Tick();
            Assert.True(AsItIs(window) == before, $"{what}: {AsItIs(window)} and not {before}");
            Assert.DoesNotContain(Texts(window), t => t.Contains("too large") || t.Contains("Path shown"));
        }
        window.Close();
    });

    /// <summary>The button Now with the two that still fly: where the craft is today by the forecast, and the clock runs on from there.</summary>
    [Fact]
    public void NowWithJunoAndNewHorizons() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var missions = window.Vm.Missions;
        foreach (var m in new[] { Named("juno"), Named("new-horizons") })
        {
            missions.StartCommand.Execute(m);
            Pictures(window, 8, 0.25);
            window.Vm.Clock.IsRunning = false; // or it runs on for days while the click is drawn
            Click(window, window.Bar.Find<Button>("NowButton"));
            var now = window.Vm.Clock.Utc;
            Assert.True((DateTime.UtcNow - now).Duration() < TimeSpan.FromMinutes(5));
            window.Vm.Clock.IsRunning = true;
            Pictures(window, 8, 0.25);
            if (now >= m.EndUtc) // Juno from September 2028 on, until the app has a newer path
            {
                Assert.Equal((MissionState.AfterEnd, m.Main.EndNote), (missions.State, missions.Message!.Text));
                continue;
            }
            Assert.Equal((MissionState.Flying, "Predicted"), (missions.State, window.Vm.InfoRows.Single(r => r.Label == "Path").Value));
            Assert.Same(missions.Craft, window.Content3D.Origin);
            Assert.True(window.Vm.Clock.IsRunning && window.Vm.Clock.Utc > now);
        }
        window.Close();
    });

    // ------------------------------------------------------------------ maps and orbits

    /// <summary>The maps that are said to have black areas are the ones that do: more than one part in a hundred of the globe.</summary>
    [Fact]
    public void TheCatalogKnowsWhichMapsHaveBlackAreas() => Screen.Run(() =>
    {
        foreach (var spec in GlobeCatalog.All.Where(g => g.MapFile is not null))
        {
            var pixels = GlobeMaps.Read(spec.MapFile!, 1024).Levels[0];
            double black = 0, all = 0;
            for (int y = 0; y < 512; y++)
            {
                double area = Math.Sin(Math.PI * (y + 0.5) / 512);
                for (int x = 0; x < 1024; x++)
                {
                    int at = 4 * (y * 1024 + x);
                    all += area;
                    if (Math.Max(pixels[at], Math.Max(pixels[at + 1], pixels[at + 2])) <= 8) black += area;
                }
            }
            Assert.True((spec.HasBlackAreas && spec.FilledNorthOf is null && spec.PlainColor is null) == black / all > 0.01, $"{spec.Name}: {black / all:P2} is black");
            if (spec.BodyId is "599" or "699" or "799" or "899" or "801") Assert.Equal(0, black);
            if (spec.PlainColor is null) continue;
            // The plain color in the catalog is the one in the picture: a third of Triton, all of it in the north.
            var filled = new BlackAreas(pixels, 1024, 512, plainColor: spec.PlainColor);
            Assert.Equal(1, filled.PartOfDisk(new Vector3d(0, 0, 1.2), 1), 0.02);
            Assert.Equal(0, filled.PartOfDisk(new Vector3d(0, 0, -100), 1), 0.01);
        }
    });

    /// <summary>
    /// The lines of the orbits have no corners. A comet hurries round the Sun in months and then takes decades for the rest: a line through places evenly apart in time cuts straight across beside the Sun.
    /// </summary>
    [Fact]
    public void TheOrbitsAreRound()
    {
        var (system, _, _) = SceneContentTests.Load();
        static double SharpestCorner(IReadOnlyList<Vector3d> line)
        {
            double most = 0;
            for (int k = 2; k < line.Count; k++)
            {
                Vector3d before = line[k - 1] - line[k - 2], after = line[k] - line[k - 1];
                if (before.Length > 0 && after.Length > 0) most = Math.Max(most, Math.Acos(Math.Clamp(Vector3d.Dot(before, after) / (before.Length * after.Length), -1, 1)) * 180 / Math.PI);
            }
            return most;
        }
        var lines = new OrbitLines();
        var bodies = new List<CelestialBody> { system.Comets.Single(c => c.Id == "1000036") };
        foreach (string name in new[] { "Mercury", "Pluto", "Eris", "Sedna", "Nereid" }) bodies.Add(system.Find(name)!);
        bodies.AddRange(system.Asteroids.Where(a => a.Orbit!.PeriodDays > 0).OrderByDescending(a => a.Orbit!.Describe(system.JulianDateTT).Eccentricity).Take(3));
        bodies.AddRange(system.Comets.Where(c => c.Orbit!.PeriodDays is > 0 and < 5e6).OrderByDescending(c => c.Orbit!.Describe(system.JulianDateTT).Eccentricity).Take(3));
        var wrong = new List<string>();
        foreach (var body in bodies)
            foreach (var date in new[] { new DateTime(1986, 2, 9), new DateTime(2005, 1, 1), new DateTime(2026, 12, 25, 1, 38, 8) })
            {
                double jd = AstroTime.ToJulianDayTT(DateTime.SpecifyKind(date, DateTimeKind.Utc));
                var line = lines.Around(body, jd, 720);
                var at = body.Orbit!.PositionAt(jd);
                double corner = SharpestCorner(line), perihelion = body.Orbit.Describe(jd).PeriapsisAu, nearest = line.Min(p => p.Length), off = line.Min(p => (p - at).Length) * 149_597_870.7;
                if (corner > 3 || Math.Abs(nearest / perihelion - 1) > 0.05 || off > 0.1) wrong.Add($"{body.Name}, {date:yyyy-MM-dd}: corner {corner:F1} degrees, nearest {nearest:G5} AU (its orbit {perihelion:G5}), the body {off:F3} km off");
            }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        double most = system.Comets.Where(c => c.IsNumberedPeriodic).Max(c => SharpestCorner(lines.Kept(c, system.JulianDateTT, 96, 60)));
        Assert.InRange(most, 0, 8);
    }

    // ------------------------------------------------------------------ memory

    /// <summary>
    /// Through every mission in one window, again and again: each one started, played at some of its events, with the whole path on and off, and left. The first round loads what is kept on purpose
    /// (paths, maps, shapes); the ones after it add nothing. The app runs for hours with one window, so what each mission left behind would add up.
    /// </summary>
    [Fact]
    public void GoingFromMissionToMissionKeepsNothing() => Screen.Run(async () =>
    {
        var window = await Show(700, 500);
        var missions = window.Vm.Missions;
        double Held()
        {
            for (int k = 0; k < 3; k++) { Screen.Tick(); GC.Collect(); GC.WaitForPendingFinalizers(); }
            return GC.GetTotalMemory(true) / 1048576.0;
        }
        var held = new List<double>();
        // One count is up to 15 MB off another with the same code (measured 2026-12-28), as what is kept for the next time differs. What leaks grows in every round, so if three rounds seem to grow, three
        // more are made, and the middle values of the two halves compared.
        for (int round = 0; round < 3 || round < 6 && (held[2] - held[0]) / 2 >= 2; round++)
        {
            foreach (var m in MissionCatalog.All)
            {
                missions.StartCommand.Execute(m);
                foreach (var e in new[] { m.Events[0], m.Events[m.Events.Count / 2], m.Events[^1] })
                {
                    missions.GoToEventCommand.Execute(e);
                    window.Vm.Clock.IsRunning = true;
                    Pictures(window, 3, 0.2);
                }
                missions.WholePathCommand.Execute(null);
                Pictures(window, 3, 0.5);
                missions.RideAlongCommand.Execute(null);
                Pictures(window, 2, 0.5);
                missions.LeaveCommand.Execute(null);
                Screen.Tick();
            }
            await window.Controller.Missions.OrbitsFound;
            held.Add(Held());
            output.WriteLine($"after round {round + 1}: {held[^1]:F1} MB");
        }
        window.Close();
        double each = held.Count == 3 ? (held[2] - held[0]) / 2 : (held.Skip(3).Order().ElementAt(1) - held.Take(3).Order().ElementAt(1)) / 3;
        Assert.True(each < 2, $"each round through the missions keeps {each:F1} MB more");
    });
}
