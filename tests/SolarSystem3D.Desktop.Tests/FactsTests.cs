using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Desktop.Views;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>What the panels say, and the panel on the right.</summary>
public class FactsTests
{
    private static MainViewModel Load(DateTime utc)
    {
        var vm = new MainViewModel(SceneContentTests.BuiltIn) { DrawsShadowsAndHaze = true };
        vm.Clock.Utc = utc;
        vm.AttachSystem(new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out var report), report);
        return vm;
    }

    private static string Fact(MainViewModel vm, string label) => vm.InfoRows.Single(r => r.Label == label).Value;

    /// <summary>SS-007. At this time the Moon is a few hundred-thousandths of a degree south of the ecliptic as seen from the Sun.</summary>
    [Fact]
    public void TheFactsAboutTheMoonAreEachThereOnceAndCanBeRead()
    {
        var vm = Load(new(2026, 12, 15, 18, 0, 0, DateTimeKind.Utc));
        vm.SelectedBody = vm.System!.Find("Moon");
        Assert.Equal("83.252° / 0.000°", Fact(vm, "Heliocentric ecl. lon / lat"));
        Assert.EndsWith(" km", Fact(vm, "Distance from Earth")); // there is one
        Assert.InRange(double.Parse(Fact(vm, "Light time from Earth").Split(" s")[0], CultureInfo.InvariantCulture), 1.1, 1.4);
        foreach (var (name, end) in new[] { ("Mars", " min"), ("Neptune", " h"), ("Io", " min") })
        {
            vm.SelectedBody = vm.System.Find(name);
            Assert.EndsWith(end, Fact(vm, "Light time from Earth"));
        }
        vm.SelectedBody = vm.System.Find("Mars");
        Assert.Matches(@"^\d+\.\d{3}° / [+-]\d\.\d{3}°$", Fact(vm, "Heliocentric ecl. lon / lat"));
    }

    /// <summary>SS-018.</summary>
    [Theory]
    [InlineData(1, "1"), InlineData(1.5, "1.5"), InlineData(2.04, "2"), InlineData(9.6, "9.6"), InlineData(9.96, "10"), InlineData(12.4, "12"), InlineData(1000, "1000")]
    public void TheBodySizeIsWrittenAsItIs(double size, string text)
    {
        var vm = new MainViewModel(SceneContentTests.BuiltIn);
        var told = new List<string?>();
        vm.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        vm.Display.BodyScale = size;
        Assert.Equal(text, vm.BodyScaleText);
        Assert.Equal(size != 1, told.Contains(nameof(vm.BodyScaleText)));
    }

    /// <summary>SS-014. The old count was of the moons near enough to be drawn, wherever they are.</summary>
    [Fact]
    public void OnlyMoonsInThePictureAreCounted()
    {
        var (system, scene, _) = SceneContentTests.Load(1500, 900);
        var io = system.Find("Io")!;
        SceneContentTests.LookAt(scene, io, 0.0002);
        scene.Update(SceneContentTests.Date);
        int near = NameLayer.MoonsInView(scene);
        Assert.InRange(near, 1, scene.VisibleMoons.Count - 1);
        var seen = scene.VisibleMoons.Where(m => scene.Camera.Project(scene.At(m)) is { } p && scene.Camera.IsInPicture(p)).ToList();
        Assert.True(near <= seen.Count && seen.Contains(io), $"{near} of {string.Join(", ", seen.Select(m => m.Name))}");

        // Looking the other way there is none; and none behind the planet.
        SceneContentTests.LookAt(scene, system.Find("Mars")!, 0.0006);
        scene.Update(SceneContentTests.Date);
        Assert.Equal(2, NameLayer.MoonsInView(scene));
        scene.Options.ShowMoons = false;
        scene.Update(SceneContentTests.Date);
        Assert.Equal(0, NameLayer.MoonsInView(scene));
        scene.Options.ShowMoons = true;
        var phobos = system.Find("Phobos")!;
        var away = scene.At(system.Find("Mars")!) - scene.At(phobos);
        scene.Camera.Pose = Drawing.ViewPose.At(Math.Atan2(away.Y, away.X) * 180 / Math.PI, Math.Asin(away.Z / away.Length) * 180 / Math.PI, 90_000); // Mars is before Phobos now
        scene.Update(SceneContentTests.Date);
        Assert.True(NameLayer.MoonsInView(scene) < 2);
    }

    // ------------------------------------------------------------------ the panel

    [Fact]
    public void ThePanelSaysWhatTheAppKnows() => Screen.Run(async () =>
    {
        var window = await MainWindowTests.Show(1500, 900);
        var (vm, panel) = (window.Vm, window.Facts);
        string[] Texts() { Screen.Tick(); return [.. panel.Find<ItemsControl>("Rows").GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "")]; }
        Assert.Equal(("Nothing selected", "Click an object in the view, or search for one.", false),
            (panel.Find<TextBlock>("Subject").Text, panel.Find<TextBlock>("Sort").Text, panel.Find<Button>("CenterOnIt").IsEffectivelyEnabled));
        Assert.Empty(Texts());
        foreach (string name in new[] { "Sun", "Saturn", "1P/Halley", "Vesta", "Venus" })
        {
            vm.SelectedBody = vm.System!.Search(name).First();
            Assert.Equal((vm.SelectedBody.Name, vm.SelectedBody.TypeDescription, true), (panel.Find<TextBlock>("Subject").Text, panel.Find<TextBlock>("Sort").Text, panel.Find<Button>("CenterOnIt").IsEffectivelyEnabled));
            Assert.Equal(vm.InfoRows.SelectMany(r => new[] { r.Label, r.Value }), Texts());
            Assert.True(vm.InfoRows.Count > 5);
        }
        window.Close();
    });

    [Fact]
    public void ThePlaceWhereOneReadsStaysWhileTheClockRuns() => Screen.Run(async () =>
    {
        var window = await MainWindowTests.Show(1000, 450);
        var (vm, scroll) = (window.Vm, window.Facts.Find<ScrollViewer>("Scroll"));
        vm.SelectedBody = vm.System!.Find("Saturn");
        await MainWindowTests.Settled(window);
        scroll.Offset = new(0, 120);
        var rows = window.Facts.Find<ItemsControl>("Rows").GetVisualDescendants().OfType<TextBlock>().ToList();
        string before = rows[1].Text!;
        vm.StepCommand.Execute("+1mo");
        await MainWindowTests.Settled(window);
        Assert.NotEqual(before, rows[1].Text); // the same controls with other numbers
        Assert.Equal(rows, window.Facts.Find<ItemsControl>("Rows").GetVisualDescendants().OfType<TextBlock>());
        Assert.Equal(120, scroll.Offset.Y);
        vm.SelectedBody = vm.System.Find("Mars"); // another body is read from the top
        Screen.Tick();
        Assert.Equal(0, scroll.Offset.Y);
        window.Close();
    });

    [Fact]
    public void TheHelpNamesOnlyKeysThatThereAre()
    {
        string mac = KeysInWords.Help(mac: true), windows = KeysInWords.Help(mac: false);
        Assert.DoesNotContain("Home", mac);
        Assert.DoesNotContain("Ctrl", mac);
        Assert.Contains("H or Home: overview", windows);
        Assert.All(new[] { mac, windows }, t => Assert.All(new[] { "Left-drag", "Right-drag", "Click", "Mouse wheel", "Double-click", "Space: play/pause", "F: center on selected" }, w => Assert.Contains(w, t)));
    }
}
