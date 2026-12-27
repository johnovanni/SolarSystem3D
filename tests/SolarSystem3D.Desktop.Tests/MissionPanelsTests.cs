using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Views;
using static SolarSystem3D.Desktop.Tests.MainWindowTests;
using MissionMessage = SolarSystem3D.Desktop.Views.MissionMessage;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>What the window shows of a mission: the list, the bar with the events, the message, the panel of the craft and the notes, with the mouse and with the keyboard.</summary>
public class MissionPanelsTests
{
    private static Mission Named(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static readonly Mission Voyager1 = Named("voyager-1"), Voyager2 = Named("voyager-2");

    private static void Press(Window window, Key key, PhysicalKey physical, RawInputModifiers with = RawInputModifiers.None) { window.KeyPress(key, with, physical, null); window.KeyRelease(key, with, physical, null); Screen.Tick(); }

    private static void Click(Window window, Control c)
    {
        c.BringIntoView();
        Screen.Tick();
        var at = c.TranslatePoint(new(c.Bounds.Width / 2, c.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Screen.Tick();
    }

    private static IEnumerable<T> Visible<T>(Visual root) where T : Visual => root.GetVisualDescendants().OfType<T>().Where(v => v.IsEffectivelyVisible);
    /// <summary>Not one of those that only keep room.</summary>
    private static bool IsSeen(TextBlock text) => !string.IsNullOrEmpty(text.Text) && text.GetSelfAndVisualAncestors().All(v => v.Opacity > 0);
    private static List<string> Texts(Visual root) => [.. Visible<TextBlock>(root).Where(IsSeen).Select(t => t.Text!)];
    private static Button Button(Visual root, string name) => Visible<Button>(root).Single(b => (AutomationProperties.GetName(b) ?? b.Content as string) == name);
    private static Rect Of(Window window, Visual v) => new Rect(v.Bounds.Size).TransformToAABB(v.TransformToVisual(window)!.Value);

    private static async Task<MainWindow> Started(Mission mission, double width = 1500, double height = 900)
    {
        var window = await Show(width, height);
        window.Explore.ShowsMissions = true;
        window.Vm.Missions.StartCommand.Execute(mission);
        window.Vm.Clock.IsRunning = false;
        Screen.Tick();
        return window;
    }

    private static void GoTo(MainWindow window, MissionEvent e) { window.Vm.Missions.GoToEventCommand.Execute(e); Screen.Tick(); }

    // ------------------------------------------------------------------ the list

    [Fact]
    public void TheListHasAllMissionsAndFindsThem() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var panel = window.Explore.Find<MissionsPanel>("Missions");
        Assert.Empty(Visible<MissionBar>(window));
        Assert.Empty(Visible<MissionMessage>(window));
        Assert.Empty(Visible<CraftPanel>(window));
        window.Explore.ShowsMissions = true;
        Screen.Tick();
        string[] groups = ["The Moon", "Mars", "Outer planets", "Asteroids and comets", "Mercury and Venus"];
        Assert.Equal(["Find a mission", "Type a name or a place, such as Saturn.",
            .. groups.SelectMany(g => MissionCatalog.All.Where(m => m.Group == g).SelectMany(m => new[] { m.Name, m.FlownBy, ReadyMissions.Comes(m) }).Where(t => t != "").Prepend(g)),
            "The spacecraft's path", "Tracked", "Not tracked"], Texts(panel));

        var find = panel.Find<TextBox>("FindBox");
        find.Focus();
        window.KeyTextInput("saturn");
        Screen.Tick();
        Assert.Contains("Voyager 1", Texts(panel));
        Assert.DoesNotContain("Juno", Texts(panel));
        window.Vm.Missions.FindText = "Sputnik";
        Screen.Tick();
        Assert.Contains("No mission found for \"Sputnik\".", Texts(panel));
        window.Close();
    });

    [Fact]
    public void AClickStartsTheMissionAndOnlyItSaysSo() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        window.Explore.ShowsMissions = true;
        Screen.Tick();
        Click(window, Button(window.Explore, "Voyager 1, NASA, launched 1977"));
        Assert.Same(Voyager1, window.Vm.Missions.Current);
        Assert.True(window.Vm.Clock.IsRunning);
        Assert.True(window.View.IsFocused);
        Press(window, Key.Space, PhysicalKey.Space); // it pauses, and does not start the mission again
        Assert.False(window.Vm.Clock.IsRunning);
        Assert.Single(Texts(window.Explore), t => t == "✓ Showing now");
        Assert.Contains("✓ Showing now", Texts(Button(window.Explore, "Voyager 1, NASA, launched 1977, showing now")));
        window.Close();
    });

    /// <summary>The app moves here in three parts. What is not here yet is in the list, is gray, and says when it comes.</summary>
    [Fact]
    public void AMissionThatIsNotHereYetSaysWhenItComes() => Screen.Run(async () =>
    {
        Assert.Equal((36, 17), (ReadyMissions.All.Count(), MissionCatalog.All.Count(m => ReadyMissions.Comes(m) == "Comes in part 3")));
        Assert.All(MissionCatalog.All, m => Assert.Equal(m.Group == "The Moon", ReadyMissions.Comes(m) == "Comes in part 3"));
        var window = await Show(1500, 900);
        window.Explore.ShowsMissions = true;
        Screen.Tick();
        var apollo = Button(window.Explore, $"{Named("apollo11").Name}, {Named("apollo11").FlownBy}, Comes in part 3");
        Assert.False(apollo.IsEffectivelyEnabled);
        Click(window, apollo);
        Assert.False(window.Vm.Missions.IsOn);
        Assert.True(Button(window.Explore, "Juno, NASA, launched 2011").IsEffectivelyEnabled);
        Assert.True(Button(window.Explore, $"{Named("curiosity").Name}, {Named("curiosity").FlownBy}").IsEffectivelyEnabled);
        window.Close();
    });


    [Fact]
    public void InANarrowWindowTheListGivesWayToThePicture() => Screen.Run(async () =>
    {
        var window = await Show(700, 600);
        Click(window, window.Find<Avalonia.Controls.Primitives.ToggleButton>("ExploreButton"));
        Assert.True(window.Explore.IsVisible);
        window.Explore.ShowsMissions = true;
        Screen.Tick();
        window.Vm.Missions.StartCommand.Execute(Voyager1);
        Screen.Tick();
        Assert.False(window.Explore.IsVisible);
        Assert.True(window.MissionBar.IsVisible && window.MissionMessage.IsVisible);
        window.Close();
    });

    // ------------------------------------------------------------------ during a mission

    [Fact]
    public void DuringAMission() => Screen.Run(async () =>
    {
        var window = await Started(Voyager1);
        var missions = window.Vm.Missions;
        var saturn = Voyager1.Events.First(e => e.Name == "Saturn");
        GoTo(window, saturn);
        await Settled(window);
        Assert.Equal(["Saturn", "November 12, 1980 UTC", saturn.Message, "Close"], Texts(window.MissionMessage));
        Assert.Equal(660, window.MissionMessage.Bounds.Width); // as wide for each message: made to fit its text, that would sometimes need one more line
        Assert.Equal([.. Voyager1.Events.SelectMany(e => new[] { e.Name, $"{e.Utc.Year}" }), "Previous event", "Next event", "Speed: auto, slowed for Saturn"], Texts(window.MissionBar));
        var panel = Texts(Visible<CraftPanel>(window).Single());
        Assert.Equal(["NASA, launched 1977", "✓ Ride along", "Whole path", "Leave mission", "Nearest planet", "Saturn"], panel.Take(6));
        Assert.Contains("Tracked", panel);
        Assert.Equal("Keys during a mission", panel[^2]);
        Assert.Contains("Path shown as seen from Saturn", Texts(window));
        Assert.DoesNotContain("Center on it", Texts(window.Facts));

        Click(window, Button(window.Facts, "Whole path"));
        await Settled(window);
        Assert.True(missions.IsWholePath);
        Assert.Contains("✓ Whole path", Texts(window.Facts));
        Assert.Contains("Ride along", Texts(window.Facts));
        Assert.DoesNotContain("Path shown as seen from Saturn", Texts(window));

        Click(window, Button(window.MissionMessage, "Close the message"));
        Assert.False(window.MissionMessage.IsVisible);
        Assert.True(window.View.IsFocused);

        // Another body: its usual panel, with a way back.
        window.Vm.SelectedBody = window.Vm.System!.Find("Saturn");
        Screen.Tick();
        Assert.Empty(Visible<CraftPanel>(window));
        Assert.Contains("Center on it", Texts(window.Facts));
        Assert.Contains("Semi-major axis", Texts(window.Facts));
        Click(window, Button(window.Facts, "Back to Voyager 1"));
        Assert.Single(Visible<CraftPanel>(window));
        Assert.True(missions.IsWholePath);

        window.Explore.ShowsMissions = false; // does not leave the mission
        Screen.Tick();
        Assert.True(missions.IsOn && window.MissionBar.IsVisible);
        Click(window, Button(window.Facts, "Leave mission"));
        await Settled(window);
        Assert.False(window.MissionBar.IsVisible);
        Assert.Empty(Visible<CraftPanel>(window));
        Assert.Contains("Nothing selected", Texts(window.Facts));
        Assert.Equal("Sun", window.Vm.FocusName);
        window.Close();
    });

    [Fact]
    public void TheKeysAreCalledByTheirNamesOnEachSystem()
    {
        Assert.Equal("Ctrl+Left: previous event\nCtrl+Right: next event\nEsc: close the message", KeysInWords.Missions(false));
        Assert.Equal("Command+Left: previous event\nCommand+Right: next event\nEsc: close the message", KeysInWords.Missions(true));
    }

    [Fact]
    public void TheFactsChangeWhereOneHasScrolledTo() => Screen.Run(async () =>
    {
        var window = await Started(Voyager1, 1500, 500);
        var scroll = window.Facts.Find<ScrollViewer>("Scroll");
        scroll.Offset = new(0, 90);
        Screen.Tick();
        Assert.Equal(90, scroll.Offset.Y);
        string before = string.Join("|", Texts(window.Facts));
        window.Vm.Clock.IsRunning = true;
        await Screen.Until(() => string.Join("|", Texts(window.Facts)) != before, "other facts");
        Assert.Equal(90, scroll.Offset.Y);
        window.Close();
    });

    [Fact]
    public void AutoIsInTheSpeedBoxOnlyDuringAMission() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var box = window.Bar.Find<ComboBox>("SpeedBox");
        var week = TimeRate.All.First(r => r.InWords.Contains("week"));
        box.SelectedItem = week;
        Assert.Equal(TimeRate.All, box.Items.Cast<TimeRate>());
        window.Vm.Missions.StartCommand.Execute(Voyager1);
        Screen.Tick();
        Assert.Same(TimeRate.Auto, box.Items[0]);
        Assert.Same(TimeRate.Auto, box.SelectedItem);
        box.SelectedItem = week;
        Assert.False(window.Vm.Missions.IsAuto);
        box.SelectedItem = TimeRate.Auto;
        Assert.True(window.Vm.Missions.IsAuto);
        window.Vm.Missions.StartCommand.Execute(Voyager2);
        Screen.Tick();
        Assert.Same(TimeRate.Auto, box.SelectedItem);
        window.Vm.Missions.LeaveCommand.Execute(null);
        Screen.Tick();
        Assert.Equal(TimeRate.All, box.Items.Cast<TimeRate>());
        Assert.Same(week, box.SelectedItem);
        window.Close();
    });

    // ------------------------------------------------------------------ the bar

    [Fact]
    public void TheMarksTellThemselvesApartByShape() => Screen.Run(async () =>
    {
        foreach (double width in new[] { 1500.0, 800 })
        {
            var window = await Started(Voyager1, width);
            GoTo(window, Voyager1.Events[3]);
            var marks = Visible<Button>(window.MissionBar).Where(b => b.DataContext is MissionEventItem).Select(b => Visible<Ellipse>(b).ToList()).ToList();
            Assert.Equal([2, 2, 2, 2, 1, 1, 1, 1], marks.Select(m => m.Count)); // the second one fills the ring
            Assert.Equal([14, 14, 14, 26, 14, 14, 14, 14], marks.Select(m => m[0].Bounds.Width));
            double[] at = [.. marks.Select(m => Of(window, m[0]).Center.X)];
            double[] steps = [.. at.Zip(at.Skip(1), (a, b) => b - a)];
            Assert.InRange(steps.Max() - steps.Min(), 0, 1.5);
            Assert.InRange(steps.Min(), 40, 1000); // room to click
            Assert.Equal(width > 1000 ? 0 : 1, Texts(window.MissionBar).Count(t => t.StartsWith("Latest event: ")));
            Assert.Equal(width > 1000 ? 0 : 1, Texts(window.MissionBar).Count(t => t.StartsWith("Next event: ")));
            Click(window, (Button)marks[5][0].FindAncestorOfType<Button>()!);
            Assert.Equal(5, window.Vm.Missions.EventIndex);
            Assert.True(window.View.IsFocused);
            window.Close();
        }
    });

    /// <summary>Otherwise the picture would jump. In a narrow window the speed has its own line.</summary>
    [Fact]
    public void TheArrowsHaveTheColorOfTheirWords() => Screen.Run(async () =>
    {
        var window = await Show(1300, 800);
        window.Vm.Missions.StartCommand.Execute(Voyager1);
        window.Vm.Clock.IsRunning = false;
        foreach (var e in new[] { Voyager1.Events[1], Voyager1.Events[^1] })
        {
            GoTo(window, e);
            foreach (string name in new[] { "Previous event", "Next event" })
            {
                var button = Button(window.MissionBar, name);
                var arrow = Visible<Avalonia.Controls.Shapes.Path>(button).Single();
                var word = Visible<TextBlock>(button).Single();
                Assert.NotNull(arrow.Fill);
                Assert.Equal(word.Foreground, arrow.Fill);
            }
        }
        window.Close();
    });

    [Fact]
    public void AYearIsRightBelowItsName() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        foreach (var m in ReadyMissions.All)
        {
            window.Vm.Missions.StartCommand.Execute(m);
            window.Vm.Clock.IsRunning = false;
            foreach (int width in new[] { 1500, 1400, 1300, 1200, 1100 })
            {
                window.Width = width;
                Screen.Tick();
                if (window.MissionBar.IsNarrow) continue;
                foreach (var item in window.Vm.Missions.Timeline)
                {
                    var texts = Visible<TextBlock>(window.MissionBar).Where(t => t.DataContext == item && IsSeen(t)).ToList();
                    var (name, year) = (texts.Single(t => t.Text == item.Name), texts.Single(t => t.Text == $"{item.Year}"));
                    double gap = Of(window, year).Top - Of(window, name).Top - name.TextLayout.Height;
                    Assert.True(Math.Abs(gap) < 1, $"{m.Name} at {width}, {item.Name}: {gap} between");
                }
            }
        }
        window.Close();
    });

    [Fact]
    public void TheBarKeepsItsHeight() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        foreach (var (width, height) in new[] { (1500, 900), (1000, 640), (640, 600), (640, 400) })
        {
            (window.Width, window.Height) = (width, height);
            Screen.Tick();
            foreach (var m in ReadyMissions.All)
            {
                window.Vm.Missions.StartCommand.Execute(m);
                window.Vm.Clock.IsRunning = false;
                var heights = new List<double>();
                foreach (var e in m.Events) { GoTo(window, e); heights.Add(window.MissionBar.Bounds.Height); }
                Assert.True(heights.Max() - heights.Min() < 0.01, $"{width}x{height}, {m.Name}: {string.Join(", ", heights)}");
                Assert.True(window.View.Bounds.Height > 130, $"{width}x{height}, {m.Name}: {window.View.Bounds.Height} left for the picture");
                if (width != 1000 || m != Voyager1) continue;
                var (speed, previous) = (Visible<TextBlock>(window.MissionBar).Single(t => t.Name == "Speed"), Button(window.MissionBar, "Previous event"));
                Assert.True(Of(window, speed).Top >= Of(window, previous).Bottom - 0.5);
            }
        }
        window.Close();
    });

    // ------------------------------------------------------------------ the message

    private static IEnumerable<Core.Missions.MissionMessage> Coming(Mission m) => m.Craft.Select(c => m.Events.Where(e => m.CraftFor(e.CraftId) == c).ToArray()).Append([.. m.Events])
        .SelectMany(own => own.SkipLast(1).Zip(own.Skip(1), (e, next) => MissionMessages.At(m, e, next.Utc.AddTicks(-1), own.Length == m.Events.Count ? null : m.CraftFor(e.CraftId))));

    /// <summary>The room that the view of the whole path leaves at the top is at least as high as the tallest message of all missions, with this app's letters, at every width, and not much higher.</summary>
    [Fact]
    public void TheRoomForMessagesIsEnough() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var vm = window.Vm.Missions;
        window.Close();
        var messages = MissionCatalog.All.SelectMany(m => m.Events.Select(MissionMessages.For).Concat(Coming(m))
            .Append(MissionMessages.Hidden(m, m.Main, MissionState.BeforeLaunch)).Append(MissionMessages.Hidden(m, m.Main, MissionState.AfterEnd))).ToList();
        var tianwen = Named("tianwen-1");
        messages.AddRange([MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), true), MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), false), MissionMessages.Hidden(tianwen, tianwen.Main, MissionState.InOrbit)]);
        messages = [.. messages.DistinctBy(m => (m.Title, m.DateText, m.Text))];
        var view = new MissionMessage { DataContext = vm, Margin = new Thickness(8) };
        var room = new StackPanel { Children = { view }, HorizontalAlignment = HorizontalAlignment.Left };
        var host = new Window { Content = room, Width = 1400, Height = 900 };
        host.Show();
        var wrong = new List<string>();
        for (int width = 360; width <= 1400; width += width < 700 ? 20 : 140)
        {
            double tallest = 0;
            room.Width = width;
            foreach (var message in messages)
            {
                vm.Message = message;
                host.UpdateLayout();
                if (view.DesiredSize.Height > MissionStage.HeightOfMessages(width)) wrong.Add($"{width}: {view.DesiredSize.Height:0} high, {MissionStage.HeightOfMessages(width)} kept: {message.Text}");
                tallest = Math.Max(tallest, view.DesiredSize.Height);
            }
            if (tallest < MissionStage.HeightOfMessages(width) - 50) wrong.Add($"{width}: the tallest is {tallest:0}, {MissionStage.HeightOfMessages(width)} kept");
        }
        host.Close();
        Assert.True(wrong.Count == 0, $"{wrong.Count} times\n{string.Join("\n", wrong.Take(8))}");
    });

    /// <summary>A screen reader is told each message once: the whole message is the name of a live region.</summary>
    [Fact]
    public void AScreenReaderIsToldTheMessage() => Screen.Run(async () =>
    {
        var window = await Started(Voyager1);
        var saturn = Voyager1.Events.First(e => e.Name == "Saturn");
        GoTo(window, saturn);
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(window.MissionMessage));
        Assert.Equal($"Saturn. November 12, 1980 UTC. {saturn.Message}", AutomationProperties.GetName(window.MissionMessage));
        foreach (var part in new Control[] { window.MissionBar, window.MissionMessage, window.Explore.Find<MissionsPanel>("Missions"), Visible<CraftPanel>(window).Single() })
            foreach (var button in Visible<Button>(part)) Assert.False(string.IsNullOrEmpty(ControlAutomationPeer.CreatePeerForElement(button).GetName()), part.GetType().Name);
        window.Close();
    });

    // ------------------------------------------------------------------ whether it can be read, and what lies over what

    [Fact]
    public void AllMissionTextCanBeReadAndNothingCoversTheCraft() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        window.Explore.ShowsMissions = true;
        var wrong = new List<string>();
        foreach (var (width, height) in new[] { (1500, 900), (1000, 640), (640, 640), (640, 400) })
        {
            (window.Width, window.Height) = (width, height);
            Screen.Tick();
            foreach (var m in ReadyMissions.All)
            {
                if (width > 1000 && !window.Explore.IsVisible) throw new InvalidOperationException("the list is gone");
                window.Vm.Missions.StartCommand.Execute(m);
                window.Vm.Clock.IsRunning = false;
                foreach (var e in m.Events)
                {
                    GoTo(window, e);
                    string where = $"{width}x{height}, {m.Name}, {e.Name}";
                    foreach (var part in new Control[] { window.MissionBar, window.MissionMessage }.Concat(Visible<CraftPanel>(window)))
                    {
                        var around = Of(window, part).Inflate(0.6);
                        foreach (var text in Visible<TextBlock>(part).Where(IsSeen))
                        {
                            if (text.FontSize < (part is MissionMessage && text.Text != "Close" ? 18 : 14)) wrong.Add($"{where}: \"{text.Text}\" has size {text.FontSize}");
                            if (!around.Contains(Of(window, text))) wrong.Add($"{where}: \"{text.Text}\" runs out of its part");
                            if (IsCut(text) && height > 400) wrong.Add($"{where}: \"{text.Text}\" is cut off");
                            if (Contrast(text) < 4.5) wrong.Add($"{where}: \"{text.Text}\" has a contrast of {Contrast(text):0.0}");
                        }
                    }
                    var view = Of(window, window.View);
                    var (message, cube) = (Of(window, window.MissionMessage), Of(window, window.ViewCube));
                    var craft = new Rect(view.Center.X - 8, view.Center.Y - 8, 16, 16);
                    if (!view.Contains(message) || message.Intersects(cube) && height > 400) wrong.Add($"{where}: the message is at {message}, the picture at {view}, the cube at {cube}");
                    if (height > 400 && message.Intersects(craft)) wrong.Add($"{where}: the message at {message} covers the craft");
                    foreach (string name in new[] { "ExploreButton", "FactsButton" })
                        if (height > 400 && message.Intersects(Of(window, window.Find<Avalonia.Controls.Primitives.ToggleButton>(name)))) wrong.Add($"{where}: the message at {message} covers {name}");
                }
            }
        }
        window.Close();
        Assert.True(wrong.Count == 0, $"{wrong.Count} times\n{string.Join("\n", wrong.Take(8))}");
    });

    private static bool IsCut(TextBlock text)
    {
        TextBlock Copy(string words, TextWrapping wrapping) => new() { Text = words, FontSize = text.FontSize, FontFamily = text.FontFamily, FontWeight = text.FontWeight, TextWrapping = wrapping };
        var copy = Copy(text.Text!, text.TextWrapping);
        copy.Measure(new Size(text.TextWrapping == TextWrapping.NoWrap ? double.PositiveInfinity : text.Bounds.Width + 0.01, double.PositiveInfinity));
        if (copy.DesiredSize.Height > text.Bounds.Height + 1 || copy.DesiredSize.Width > text.Bounds.Width + 1) return true;
        return text.Text!.Split(' ', '\n').Any(word => { var one = Copy(word, TextWrapping.NoWrap); one.Measure(Size.Infinity); return one.DesiredSize.Width > text.Bounds.Width + 1; });
    }

    private static double Contrast(TextBlock text)
    {
        static double Linear(byte v) => v / 255.0 is var s && s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        static double Luminance(Color c) => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        var behind = text.GetVisualAncestors().Select(a => a switch { Border b => b.Background, Avalonia.Controls.Presenters.ContentPresenter p => p.Background, Panel p => p.Background, _ => null })
            .OfType<ISolidColorBrush>().First(b => b.Color.A == 255).Color;
        double front = Luminance(((ISolidColorBrush)text.Foreground!).Color), back = Luminance(behind);
        return (Math.Max(front, back) + 0.05) / (Math.Min(front, back) + 0.05);
    }

    /// <summary>In the whole path the craft is not in the middle. Its marker and its name are clear of every message, of the buttons in the corners and of the cube.</summary>
    [Theory]
    [InlineData(1400, 800), InlineData(1000, 700), InlineData(640, 600)]
    public void InTheWholePathNothingCoversTheCraft(double width, double height) => Screen.Run(async () =>
    {
        var window = await Show(width, height);
        var (missions, scene) = (window.Vm.Missions, window.Content3D);
        var wrong = new List<string>();
        int seen = 0;
        var others = new List<string>();
        foreach (var m in ReadyMissions.All)
        {
            missions.StartCommand.Execute(m);
            window.Vm.Clock.IsRunning = false;
            var tallest = m.Events.Select(MissionMessages.For).Concat(Coming(m)).MaxBy(t => t.Text.Length)!;
            var last = m.EndUtc < new DateTime(2049, 1, 1) ? m.EndUtc : new(2049, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            for (int k = 1; k <= 5; k++)
            {
                window.Vm.Clock.Utc = m.Events[0].Utc + (last - m.Events[0].Utc) * (k / 6.0) - TimeSpan.FromDays(1);
                missions.WholePathCommand.Execute(null);
                missions.Message = tallest;
                Screen.Tick();
                for (int n = 0; n < 60 && (n < 3 || window.Controller.IsMoving); n++) window.Controller.Frame(TimeSpan.FromSeconds(0.25));
                Assert.False(window.Controller.IsMoving);
                string at = $"{m.Name}, {window.Vm.Clock.Utc:yyyy-MM-dd}";
                var view = new Rect(window.View.Bounds.Size);
                var message = Of(window, window.MissionMessage).Translate(-(Vector)Of(window, window.View).Position);
                if (missions.State == MissionState.Flying && window.Vm.System!.Craft is { } craft)
                {
                    var (x, y) = scene.Camera.Project(scene.At(craft)) ?? (double.NaN, double.NaN);
                    var ring = new Rect(x / scene.DotsPerPixel - 8, y / scene.DotsPerPixel - 8, 16, 16);
                    seen++;
                    if (!view.Contains(ring)) wrong.Add($"{at}: {ring} is outside the picture {view}");
                    if (ring.Intersects(message)) wrong.Add($"{at}: {ring} is under the message {message}");
                }
                else if (missions.State is not (MissionState.Landed or MissionState.AfterEnd or MissionState.InOrbit)) others.Add($"{at}: {missions.State}");
            }
        }
        window.Close();
        Assert.True(others.Count == 0, string.Join("\n", others));
        Assert.True(seen >= 100, $"{seen} views in flight");
        Assert.True(wrong.Count == 0, $"{wrong.Count} times\n{string.Join("\n", wrong.Take(8))}");
    });

    /// <summary>In the smallest window no message is taller than its place. So the wheel over it zooms, as everywhere in the picture, and there is nothing to scroll.</summary>
    [Fact]
    public void InTheSmallestWindowEveryMessageIsSeenWhole() => Screen.Run(async () =>
    {
        var window = await Show(640, 400);
        var missions = window.Vm.Missions;
        var scroll = window.MissionMessage.Find<ScrollViewer>("Says")!;
        var cut = new List<string>();
        foreach (var m in ReadyMissions.All)
        {
            missions.StartCommand.Execute(m);
            window.Vm.Clock.IsRunning = false;
            foreach (var message in m.Events.Select(MissionMessages.For).Concat(Coming(m)))
            {
                missions.Message = message;
                Screen.Tick();
                Assert.True(scroll.Viewport.Height > 20);
                if (scroll.Extent.Height > scroll.Viewport.Height + 0.5) cut.Add($"{m.Name}: {scroll.Extent.Height:F0} in {scroll.Viewport.Height:F0}: {message.Text}");
            }
        }
        missions.Message = missions.Message! with { Text = string.Join(" ", Enumerable.Repeat("One that is far too long.", 40)) };
        Screen.Tick();
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height + 0.5, "a message that is too long is not noticed");
        window.Close();
        Assert.True(cut.Count == 0, $"{cut.Count} messages\n{string.Join("\n", cut.Take(12))}");
    });

    // ------------------------------------------------------------------ the keyboard

    [Theory]
    [InlineData(Key.Space, PhysicalKey.Space), InlineData(Key.Enter, PhysicalKey.Enter)]
    public void SpaceAndEnterPressTheMissionButtonWithTheFocus(Key key, PhysicalKey physical) => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var missions = window.Vm.Missions;
        window.Explore.ShowsMissions = true;
        Screen.Tick();
        void On(Visual root, string name)
        {
            Assert.True(Button(root, name).Focus(NavigationMethod.Tab), name);
            Press(window, key, physical);
        }
        On(window.Explore, "Voyager 1, NASA, launched 1977");
        Assert.Same(Voyager1, missions.Current);
        Assert.True(window.Vm.Clock.IsRunning);
        Assert.True(window.View.IsFocused); // now Space pauses, and does not start the mission again
        Press(window, Key.Space, PhysicalKey.Space);
        Assert.False(window.Vm.Clock.IsRunning);

        On(window.MissionBar, "Saturn, November 12, 1980 UTC, still to come");
        Assert.Equal(4, missions.EventIndex);
        Assert.True(Button(window.MissionBar, "Saturn, November 12, 1980 UTC, the latest event reached").IsFocused);
        On(window.MissionBar, "Next event");
        Assert.Equal(5, missions.EventIndex);
        On(window.Facts, "Whole path");
        Assert.True(missions.IsWholePath);

        // These go away when pressed. Then the picture has the keyboard, and Space plays.
        On(window.MissionMessage, "Close the message");
        Assert.Null(missions.Message);
        Assert.True(window.View.IsFocused);
        Assert.False(window.Vm.Clock.IsRunning);
        Press(window, Key.Space, PhysicalKey.Space);
        Assert.True(window.Vm.Clock.IsRunning);
        window.Vm.SelectedBody = window.Vm.System!.Find("Saturn");
        Screen.Tick();
        On(window.Facts, "Back to Voyager 1");
        Assert.True(window.Vm.IsCraftSelected);
        On(window.Facts, "Leave mission");
        Assert.False(missions.IsOn);
        Assert.True(window.View.IsFocused);
        window.Close();
    });

    [Fact]
    public void TheArrowsStepThroughTheEventsAndEscapeClosesTheMessage() => Screen.Run(async () =>
    {
        var window = await Started(Voyager2);
        var missions = window.Vm.Missions;
        var command = Application.Current!.PlatformSettings!.HotkeyConfiguration.CommandModifiers == KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;
        window.View.Focus();
        Press(window, Key.Right, PhysicalKey.ArrowRight, command);
        Press(window, Key.Right, PhysicalKey.ArrowRight, command);
        Assert.Equal(2, missions.EventIndex);
        Press(window, Key.Left, PhysicalKey.ArrowLeft, command);
        Assert.Equal(1, missions.EventIndex);
        for (int k = 0; k < 5; k++) window.KeyPress(Key.Right, command, PhysicalKey.ArrowRight, null); // held down
        Assert.Equal(2, missions.EventIndex);
        window.KeyRelease(Key.Right, command, PhysicalKey.ArrowRight, null);

        // In a text they are the text's.
        window.Explore.Find<MissionsPanel>("Missions").Find<TextBox>("FindBox").Focus();
        Press(window, Key.Right, PhysicalKey.ArrowRight, command);
        Assert.Equal(2, missions.EventIndex);
        Assert.NotNull(missions.Message);
        Press(window, Key.Escape, PhysicalKey.Escape);
        Assert.Null(missions.Message);

        // At the last event the keyboard goes from "Next event" to "Previous event".
        GoTo(window, Voyager2.Events[^2]);
        Button(window.MissionBar, "Next event").Focus(NavigationMethod.Tab);
        Press(window, Key.Enter, PhysicalKey.Enter);
        Assert.Equal(Voyager2.Events.Count - 1, missions.EventIndex);
        Assert.True(Button(window.MissionBar, "Previous event").IsFocused);
        window.Close();
    });

    /// <summary>All the notes of 1.8.1 are at the lower left.</summary>
    [Fact]
    public void EveryNoteIsShown() => Screen.Run(async () =>
    {
        var window = await Started(Voyager1);
        var missions = window.Vm.Missions;
        var notes = typeof(MissionsViewModel).GetProperties().Where(p => p.Name.EndsWith("Note") && p.Name != "CraftNote" && p.PropertyType == typeof(string)).Select(p => p.Name).Order().ToList();
        Assert.Equal(["CloseUpNote", "DepthNote", "LapseNote", "MapNote", "NamesNote", "OrbitsNote", "PathNote", "RingNote", "ShapeNote", "SizeNote"], notes);
        (missions.CloseUpNote, missions.DepthNote, missions.LapseNote, missions.MapNote, missions.NamesNote, missions.OrbitsNote, missions.RingNote, missions.ShapeNote) = ("a", "b", "c", "d", "e", "f", "g", "h");
        GoTo(window, Voyager1.Events.First(e => e.Name == "Saturn"));
        window.Vm.Display.BodyScale = 100;
        (missions.CloseUpNote, missions.DepthNote, missions.LapseNote, missions.MapNote, missions.NamesNote, missions.OrbitsNote, missions.RingNote, missions.ShapeNote) = ("a", "b", "c", "d", "e", "f", "g", "h");
        Assert.NotEqual("", missions.PathNote);
        Assert.NotEqual("", missions.SizeNote);
        var shown = window.GetVisualDescendants().OfType<Notes>().Single();
        window.UpdateLayout();
        Assert.Equal([missions.PathNote, "c", "f", "b", "d", "e", "g", "h", missions.SizeNote, "a"], Texts(shown));
        window.Close();
    });
}
