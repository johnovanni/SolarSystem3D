using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Desktop.Views;
using static SolarSystem3D.Desktop.Tests.MainWindowTests;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>The panels on both sides, in a wide window and in a narrow one, with the mouse and with the keyboard.</summary>
public class ExploreTests
{
    private static void Press(Window window, Key key, PhysicalKey physical, RawInputModifiers with = RawInputModifiers.None) { window.KeyPress(key, with, physical, null); window.KeyRelease(key, with, physical, null); }

    private static void Click(Window window, Control c)
    {
        var at = c.TranslatePoint(new(c.Bounds.Width / 2, c.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Screen.Tick();
    }

    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

    private static void OpenAll(ExplorePanel panel)
    {
        foreach (var e in panel.GetVisualDescendants().OfType<Expander>().ToList()) e.IsExpanded = true;
        Screen.Tick();
    }

    // ------------------------------------------------------------------ what is there

    /// <summary>The gate of stage 4: the words of the old app's window, but for its missions, are in the new one.</summary>
    [Fact]
    public void ThePanelsHaveAllThatTheOldOnesHave() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        OpenAll(window.Explore);
        var sides = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "MainWindow-1.8.1.xaml")).Root!.Elements().First(e => e.Name.LocalName == "DockPanel").Elements()
            .Where(e => (string?)e.Attribute("DockPanel.Dock") is "Left" or "Right").ToList();
        Assert.Equal(2, sides.Count);
        var now = new Control[] { window.Explore, window.Facts }.SelectMany(p => p.GetVisualDescendants().OfType<Control>()).ToList();
        int seen = 0;
        foreach (var old in sides.SelectMany(s => s.Descendants()))
        {
            string? word = (string?)(old.Attribute("Content") ?? old.Attribute("Header") ?? (old.Name.LocalName == "TextBlock" ? old.Attribute("Text") : null));
            if (word is null || word.StartsWith('{') || word is "Missions" or "Explore") continue;
            Assert.True(now.Exists(c => c is ContentControl { Content: string s } && s == word || c is HeaderedContentControl { Header: string h } && h == word || c is TextBlock { Text: string t } && t == word), word);
            seen++;
        }
        Assert.InRange(seen, 45, 70);
        Assert.Equal(window.Vm.Legend.Select(l => l.Name), window.Explore.Find<ItemsControl>("Colors").GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        Assert.Equal(window.Vm.Legend.Select(l => Color.FromRgb(l.Color.R, l.Color.G, l.Color.B)),
            window.Explore.Find<ItemsControl>("Colors").GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().Select(e => ((ISolidColorBrush)e.Fill!).Color));
        window.Close();
    });

    /// <summary>Each switch has a box that shows and changes it, and nothing else.</summary>
    [Fact]
    public void EverySwitchHasItsBox() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        OpenAll(window.Explore);
        var display = window.Vm.Display;
        var boxes = window.Explore.GetVisualDescendants().OfType<CheckBox>().ToList();
        var switches = typeof(DisplayOptions).GetProperties().Where(p => p.PropertyType == typeof(bool)).ToList();
        Assert.Equal(switches.Count, boxes.Count);
        bool[] All() => [.. switches.Select(p => (bool)p.GetValue(display)!)];
        var found = new HashSet<string>();
        foreach (var box in boxes)
        {
            var before = All();
            Assert.Equal(before.Count(b => b), boxes.Count(b => b.IsChecked == true));
            box.IsChecked = !box.IsChecked;
            var after = All();
            string changed = switches[Enumerable.Range(0, before.Length).Single(k => before[k] != after[k])].Name;
            Assert.True(found.Add(changed), changed);
            box.IsChecked = !box.IsChecked;
            Assert.Equal(before, All());
        }
        Assert.Equal("LabelFeatures", switches.Single(p => p.Name == "LabelFeatures").Name);
        window.Explore.Find<CheckBox>("Names").IsChecked = true;
        Assert.True(display.LabelFeatures);

        var irregular = window.Explore.Find<CheckBox>("IrregularOrbits");
        Assert.True(irregular.IsEffectivelyEnabled);
        display.ShowMoonOrbits = false;
        Assert.False(irregular.IsEffectivelyEnabled);
        Assert.False(window.Explore.Find<Slider>("OrbitCount").IsEffectivelyEnabled);
        display.ShowAsteroidOrbits = true;
        var count = window.Explore.Find<Slider>("OrbitCount");
        Assert.True(count.IsEffectivelyEnabled);
        count.Value = 250;
        await Screen.Until(() => display.AsteroidOrbitCount == 250, "the number of orbits");

        var (figures, starNames, bright) = (window.Explore.Find<CheckBox>("Constellations"), window.Explore.Find<CheckBox>("StarNames"), window.Explore.Find<Slider>("StarBrightness"));
        Assert.Equal((false, false, false), (figures.IsEffectivelyEnabled, starNames.IsEffectivelyEnabled, bright.IsEffectivelyEnabled));
        display.ShowStars = true;
        Assert.Equal((true, true, true), (figures.IsEffectivelyEnabled, starNames.IsEffectivelyEnabled, bright.IsEffectivelyEnabled));
        bright.Value = 1.5;
        Assert.Equal(1.5, display.StarBrightness);
        Assert.Contains("Star brightness ×1.5", window.Explore.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));

        var size = window.Explore.Find<Slider>("BodySize");
        size.Value = 2;
        Assert.Equal(100, display.BodyScale, 6);
        display.BodyScale = 1.5;
        Assert.Equal(Math.Log10(1.5), size.Value, 6);
        Assert.Contains("Body size ×1.5", window.Explore.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        // The Sun is drawn no more than ten times as large. The panel says so as soon as that shows.
        var limit = window.Explore.Find<TextBlock>("SunLimit");
        foreach (var (scale, says) in new[] { (10, false), (11, true) }) { display.BodyScale = scale; Assert.Equal(says, limit.IsVisible); }
        Assert.Contains($"×{GlobeLayers.StarScaleCap}", limit.Text);
        window.Explore.Find<Slider>("MarkerSize").Value = 2.5;
        Assert.Equal(2.5, display.MarkerSize);
        Assert.Contains("Marker size ×2.5", window.Explore.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        window.Close();
    });

    [Fact]
    public void AClickOnTheirControlsIsNoneOnThePictureAndGivesTheKeyboardBack() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        double distance = window.Content3D.Camera.DistanceKm;
        var moons = window.Explore.Find<CheckBox>("Moons");
        Click(window, moons);
        Assert.False(window.Vm.Display.ShowMoons);
        window.MouseWheel(moons.TranslatePoint(new(8, 8), window)!.Value, new Vector(0, 1));
        await Settled(window);
        Assert.Equal(distance, window.Content3D.Camera.DistanceKm);
        Assert.True(window.View.IsFocused);
        Press(window, Key.Space, PhysicalKey.Space);
        Assert.True(window.Vm.Clock.IsRunning);

        foreach (string name in new[] { "Saturn", "Ceres", "Eris" })
        {
            Click(window, window.Explore.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == name));
            Assert.Equal((name, true), (window.Vm.FocusName.Split(' ')[^1], window.View.IsFocused));
            Assert.Contains(name, window.Vm.SelectedTitle);
        }
        Click(window, window.Explore.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Overview"));
        Assert.Equal("Sun", window.Vm.FocusName);
        Click(window, window.Explore.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Center on selected"));
        Assert.Contains("Eris", window.Vm.FocusName);
        window.Close();
    });

    // ------------------------------------------------------------------ the search

    [Fact]
    public void TheSearchFindsAndGoesThere() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var (vm, box, list, note) = (window.Vm, window.Explore.Find<TextBox>("SearchBox"), window.Explore.Find<ListBox>("Results"), window.Explore.Find<TextBlock>("SearchNote"));
        Assert.False(list.IsVisible);
        Press(window, Key.F, PhysicalKey.F, OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control);
        Assert.True(box.IsFocused);
        window.KeyTextInput("halley");
        Assert.Equal(("halley", 2, false), (vm.SearchText, vm.SearchResults.Count, note.IsVisible));
        Screen.Tick();
        Assert.True(list.IsVisible);
        Assert.Contains("1P/Halley  (comet)", list.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Inlines is { Count: > 0 } runs ? runs.Text : t.Text));
        Press(window, Key.Enter, PhysicalKey.Enter);
        Assert.Equal(("1P/Halley", "1P/Halley", true), (vm.FocusName, vm.SelectedTitle, window.View.IsFocused));

        // The arrow down goes into the list, and Enter there to the one chosen.
        window.Explore.Find();
        Press(window, Key.Down, PhysicalKey.ArrowDown);
        await Screen.Until(() => list.IsKeyboardFocusWithin, "the keyboard in the list");
        Press(window, Key.Down, PhysicalKey.ArrowDown);
        Assert.StartsWith("2688 Halley", vm.SelectedTitle);
        Assert.Equal("1P/Halley", vm.FocusName);
        Press(window, Key.Enter, PhysicalKey.Enter);
        Assert.StartsWith("2688 Halley", vm.FocusName);

        // Another text has other results, and none of them is chosen yet.
        window.Explore.Find();
        window.KeyTextInput("zzz");
        Assert.Equal((0, true, "Nothing has “zzz” in its name."), (vm.SearchResults.Count, note.IsVisible, note.Text));
        Press(window, Key.Enter, PhysicalKey.Enter);
        Assert.StartsWith("2688 Halley", vm.FocusName);
        Press(window, Key.Escape, PhysicalKey.Escape);
        Assert.Equal(("", false, true), (vm.SearchText, note.IsVisible, box.IsFocused));
        window.KeyTextInput("a");
        Assert.Equal("The first 60 are shown.", note.Text);
        window.Close();
    });

    [Fact]
    public void InTheSearchTheKeysAreLetters() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        window.Vm.SelectedBody = window.Content3D.System!.Find("Saturn");
        window.Vm.CenterOnSelectedCommand.Execute(null);
        await Settled(window);
        double distance = window.Content3D.Camera.DistanceKm;
        window.Explore.Find();
        foreach (var (key, physical) in new[] { (Key.H, PhysicalKey.H), (Key.F, PhysicalKey.F), (Key.Space, PhysicalKey.Space), (Key.Home, PhysicalKey.Home), (Key.OemPlus, PhysicalKey.Equal), (Key.Left, PhysicalKey.ArrowLeft) }) Press(window, key, physical);
        await Settled(window);
        Assert.Equal(("Saturn", false, distance), (window.Vm.FocusName, window.Vm.Clock.IsRunning, window.Content3D.Camera.DistanceKm));
        window.Close();
    });

    [Fact]
    public void WithTheMouseTheListSelectsAndGoesThere() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var (vm, list) = (window.Vm, window.Explore.Find<ListBox>("Results"));
        vm.SearchText = "titan";
        Screen.Tick();
        Control Item(int k) => list.ContainerFromIndex(k)!;
        Click(window, Item(0));
        Assert.Equal(("Titan", "Sun"), (vm.SelectedTitle, vm.FocusName));
        vm.SelectedBody = null; // a click on the one that the list has chosen already selects it again
        Click(window, Item(0));
        Assert.Equal("Titan", vm.SelectedTitle);
        // Two clicks take too long here for a double click: with a window that draws all the time each of them waits for ten pictures.
        Click(window, Item(1));
        list.AddHandler(InputElement.PointerReleasedEvent, (_, e) => ((Interactive)e.Source!).RaiseEvent(new TappedEventArgs(InputElement.DoubleTappedEvent, e)), handledEventsToo: true);
        Click(window, Item(1));
        Assert.Equal((vm.SearchResults[1].Name, vm.SearchResults[1].Name), (vm.SelectedTitle, vm.FocusName));
        window.Close();
    });

    /// <summary>One can type before the catalogs are there. "Nothing" would not be true then.</summary>
    [Fact]
    public void WhatIsTypedWhileTheCatalogsLoadIsFoundAfterwards() => Screen.Run(async () =>
    {
        var window = new MainWindow(SceneContentTests.BuiltIn) { Width = 1200, Height = 700 };
        window.Show();
        window.Vm.SearchText = "Halley";
        Assert.False(window.Vm.IsLoaded);
        Assert.False(window.Explore.Find<TextBlock>("SearchNote").IsVisible);
        await Screen.Until(() => window.Vm.IsLoaded, "the catalogs", 60);
        Assert.Equal((2, false), (window.Vm.SearchResults.Count, window.Explore.Find<TextBlock>("SearchNote").IsVisible));
        window.Close();
    });

    /// <summary>The note belongs to the list, not to the text: another catalog can have what this one has not.</summary>
    [Fact]
    public void TheNoteOfTheSearchGoesWithTheList() => Screen.Run(async () =>
    {
        var window = await Show(1200, 700);
        var (vm, note) = (window.Vm, window.Explore.Find<TextBlock>("SearchNote"));
        vm.SearchText = "2688 Halley";
        Assert.Equal((1, false), (vm.SearchResults.Count, note.IsVisible));
        window.Content3D.System!.ReplaceSmallBodies([]);
        vm.SearchAgain();
        Assert.Equal((0, true, "Nothing has “2688 Halley” in its name."), (vm.SearchResults.Count, note.IsVisible, note.Text));
        window.Close();
    });

    [Fact]
    public void EachButtonGoesWhereItSays() => Screen.Run(async () =>
    {
        var window = await Show(1200, 700);
        var buttons = window.Explore.GetVisualDescendants().OfType<Button>().Where(b => b.Command == window.Vm.GoToCommand).ToList();
        Assert.Equal(["Sun", "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Ceres", "Eris"], buttons.Select(b => b.Content));
        foreach (var b in buttons)
        {
            b.Command!.Execute(b.CommandParameter);
            Assert.EndsWith((string)b.Content!, window.Vm.FocusName);
        }
        window.Close();
    });

    [Fact]
    public void TheWheelZoomsAlsoOverTheButtonsInThePicture() => Screen.Run(async () =>
    {
        var window = await Show(1200, 700);
        foreach (var c in new Control[] { window.Find<ToggleButton>("ExploreButton"), window.ViewCube, window.View })
        {
            double distance = window.Content3D.Camera.DistanceKm;
            window.MouseWheel(c.TranslatePoint(new(c.Bounds.Width / 2, c.Bounds.Height / 2), window)!.Value, new Vector(0, 1));
            await Settled(window);
            Assert.InRange(window.Content3D.Camera.DistanceKm / distance, 0.7, 0.95); // once, and not twice
        }
        window.Close();
    });

    /// <summary>The list could show bodies that are no longer there.</summary>
    [Fact]
    public void OtherCatalogsAreSearchedAnew() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var vm = window.Vm;
        vm.SearchText = "Halley";
        var old = vm.SearchResults.ToList();
        await window.Controller.ReloadSmallBodiesAsync();
        Assert.Equal(old.Select(b => b.Name), vm.SearchResults.Select(b => b.Name));
        Assert.All(vm.SearchResults, b => Assert.Contains(b.Body!, window.Content3D.System!.SmallBodies));
        Assert.DoesNotContain(old[0], vm.SearchResults);
        window.Close();
    });

    [Fact]
    public void TheCatalogsCannotBeChangedWhileTheyAreDownloaded() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        OpenAll(window.Explore);
        var (vm, load, own, size) = (window.Vm, window.Explore.Find<Button>("Download"), window.Explore.Find<Button>("BuiltIn"), window.Explore.Find<ComboBox>("CatalogSize"));
        Assert.Equal((true, true, "20,000 brightest asteroids"), (load.IsEffectivelyEnabled, own.IsEffectivelyEnabled, vm.SelectedCatalogOption!.Label));
        size.SelectedIndex = 2;
        Assert.Equal(100_000, vm.SelectedCatalogOption!.Count);
        vm.IsDownloading = true;
        Assert.False(load.IsEffectivelyEnabled || own.IsEffectivelyEnabled);
        vm.CatalogStatus = "Downloading …";
        Assert.Equal("Downloading …", window.Explore.Find<TextBlock>("CatalogStatus").Text);
        window.Close();
    });

    // ------------------------------------------------------------------ narrow windows

    [Fact]
    public void InANarrowWindowOnePanelAtMostIsOpen() => Screen.Run(async () =>
    {
        var window = await Show(1500, 700);
        var (explore, facts) = (window.Find<ToggleButton>("ExploreButton"), window.Find<ToggleButton>("FactsButton"));
        (bool, bool) Open() { Assert.Equal((window.Explore.IsVisible, window.Facts.IsVisible), (explore.IsChecked, facts.IsChecked)); return (window.Explore.IsVisible, window.Facts.IsVisible); }
        Assert.Equal((true, true), Open());
        Click(window, facts);
        Assert.Equal((true, false), Open());
        Assert.True(window.View.IsFocused);
        double wide = window.View.Bounds.Width;
        Click(window, explore);
        Assert.Equal((false, false), Open());
        Assert.Equal(1500, window.View.Bounds.Width);
        Click(window, explore);
        Assert.Equal((true, false), Open());
        Assert.Equal(wide, window.View.Bounds.Width);

        (window.Width, window.Height) = (640, 400);
        await Settled(window);
        Assert.Equal((false, false), Open());
        Click(window, facts);
        Assert.Equal((false, true), Open());
        Click(window, explore);
        Assert.Equal((true, false), Open());
        Assert.True(window.View.Bounds.Width >= 320);
        Press(window, Key.F, PhysicalKey.F, OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control);
        Assert.True(window.Explore.Find<TextBox>("SearchBox").IsFocused);
        Click(window, explore); // the panel with the keyboard goes: the picture gets it
        Assert.Equal((false, false), Open());
        Assert.True(window.View.IsFocused);
        Press(window, Key.F, PhysicalKey.F, OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control); // and opens it when it is closed
        Assert.True(window.Explore.Find<TextBox>("SearchBox").IsFocused);

        facts.IsChecked = true; // as a screen reader does it
        Assert.Equal((false, true), Open());

        window.Width = 1500;
        await Settled(window);
        Assert.Equal((true, false), Open()); // as it was before
        window.Close();
    });

    [Fact]
    public void InASmallWindowEverythingCanBeReached() => Screen.Run(async () =>
    {
        var window = await Show(640, 400);
        Click(window, window.Find<ToggleButton>("ExploreButton"));
        OpenAll(window.Explore);
        foreach (var c in window.Explore.GetVisualDescendants().OfType<Control>().Where(c => c is CheckBox or Slider or ComboBox || c is Button { Content: string }).ToList())
        {
            c.BringIntoView();
            Screen.Tick();
            var at = c.TranslatePoint(default, window)!.Value;
            var place = window.Explore.TranslatePoint(default, window)!.Value;
            Assert.True(at.X >= 0 && at.X + c.Bounds.Width <= 290 && at.Y >= place.Y - 0.5 && at.Y + c.Bounds.Height <= place.Y + window.Explore.Bounds.Height + 0.5, $"{c.Name} {(c as ContentControl)?.Content} at {at}");
        }
        window.Close();
    });

    // ------------------------------------------------------------------ the keyboard

    [Fact]
    public void TheTabKeyGoesFromLeftToRightAndAllHaveNames() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        OpenAll(window.Explore);
        window.Vm.SelectedBody = window.Content3D.System!.Find("Mars");
        Screen.Tick();
        window.Bar.Find<Button>("NowButton").Focus();
        var order = new List<Control>();
        for (int k = 0; k < 120; k++)
        {
            ((Interactive)window.FocusManager!.GetFocusedElement()!).RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Tab }); // a hundred real key presses take minutes here
            var at = (Control)window.FocusManager.GetFocusedElement()!;
            if (order.Contains(at)) break;
            order.Add(at);
        }
        int Where(Control part) => order.FindIndex(c => part.IsVisualAncestorOf(c) || part == c);
        int LastOf(Control part) => order.FindLastIndex(c => part.IsVisualAncestorOf(c) || part == c);
        Assert.True(Where(window.Bar) < Where(window.Explore) && LastOf(window.Explore) < Where(window.View) && Where(window.View) < Where(window.Facts), string.Join(", ", order.Select(c => c.GetType().Name)));
        foreach (var c in window.GetVisualDescendants().OfType<CheckBox>().Where(c => c.IsEffectivelyEnabled && c.IsEffectivelyVisible)) Assert.Contains(c, order);
        foreach (var c in order)
        {
            string? name = AutomationProperties.GetName(c) is { Length: > 0 } given ? given : (c as ContentControl)?.Content as string ?? (c.TemplatedParent as Expander)?.Header as string ??
                (c.TemplatedParent is Control owner ? AutomationProperties.GetName(owner) : null) ?? (c.FindAncestorOfType<Expander>()?.Header as string);
            Assert.False(string.IsNullOrEmpty(name), $"{c.GetType().Name} {c.Name}");
        }
        // Two switches with the same words have different names.
        var names = window.Explore.GetVisualDescendants().OfType<CheckBox>().Select(c => AutomationProperties.GetName(c) is { Length: > 0 } n ? n : (string)c.Content!).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        window.Close();
    });

    /// <summary>One gets to a box with the Tab key only, so Space is for it. On a button of the bar it plays.</summary>
    [Fact]
    public void SpaceChangesACheckBox() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var moons = window.Explore.Find<CheckBox>("Moons");
        moons.Focus(NavigationMethod.Tab);
        Press(window, Key.Space, PhysicalKey.Space);
        Assert.Equal((false, false, true), (window.Vm.Display.ShowMoons, window.Vm.Clock.IsRunning, moons.IsFocused));
        Press(window, Key.Space, PhysicalKey.Space);
        Assert.True(window.Vm.Display.ShowMoons);
        window.Vm.SelectedBody = window.Content3D.System!.Find("Mars");
        Press(window, Key.F, PhysicalKey.F); // the other keys are for the picture
        Assert.Equal("Mars", window.Vm.FocusName);
        window.Close();
    });
}
