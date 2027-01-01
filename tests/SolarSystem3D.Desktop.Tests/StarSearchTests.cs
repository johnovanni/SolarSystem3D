using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Sky;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>Stars, constellations and the way the Sun goes: to find them, to look at them, and what is said about them.</summary>
public class StarSearchTests
{
    private static (MainViewModel Vm, SceneContent Scene, SceneController To) Load()
    {
        var loaded = StarSkyTests.Load();
        loaded.Vm.Display.ShowStars = false; // as at the start of the app
        Picture(loaded.To);
        return loaded;
    }

    private static void Picture(SceneController to) => to.Frame(TimeSpan.FromSeconds(0.02));
    private static List<Name> Names(SceneContent scene) => NameLayer.Place(scene, (t, s) => new(t.Length * s * 0.55, s * 1.3));
    private static List<string> Find(MainViewModel vm, string text) { vm.SearchText = text; return [.. vm.SearchResults.Select(r => r.Name + r.KindInWords)]; }
    private static string Fact(MainViewModel vm, string label) => vm.InfoRows.Single(r => r.Label == label).Value;

    private static void Choose(MainViewModel vm, string text, string name)
    {
        vm.SearchText = text;
        vm.SelectedSearchResult = vm.SearchResults.Single(r => r.Name == name && r.Body is null);
    }

    private static void GoThere(MainViewModel vm, SceneController to)
    {
        vm.CenterOnSelectedCommand.Execute(null);
        while (to.IsMoving) Picture(to);
        Picture(to);
    }

    // ------------------------------------------------------------------ the search

    [Theory]
    [InlineData("aldeb", "Aldebaran  (star)")]
    [InlineData("vega", "Vega  (star)")]
    [InlineData("orion", "Orion  (constellation)")]
    [InlineData("bootes", "Boötes  (constellation)")] // as it can be typed
    [InlineData("UMa", "Ursa Major  (constellation)")]
    [InlineData("alpha tau", "Aldebaran  (star)")]
    [InlineData("α Tau", "Aldebaran  (star)")]
    [InlineData("70 her", "70 Herculis  (star)")]
    [InlineData("solar ap", "Solar apex  (direction)")]
    [InlineData("solar an", "Solar antapex  (direction)")]
    public void TheBestIsFirst(string text, string first) => Assert.Equal(first, Find(Load().Vm, text)[0]);

    [Fact]
    public void AllNamedStarsAndAllConstellationsAreFound()
    {
        var (vm, scene, _) = Load();
        vm.SearchText = "a"; // the stars are read now
        foreach (var star in scene.Stars.Set!.Stars.Where(s => s.Name != "")) Assert.Contains(star.Name + "  (star)", Find(vm, star.Name));
        Assert.Equal(88, scene.Stars.Set.Figures.Count);
        foreach (var figure in scene.Stars.Set.Figures) Assert.Contains(figure.Name + "  (constellation)", Find(vm, figure.Name));
    }

    /// <summary>A planet or a moon goes before a star, and a star before the many asteroids.</summary>
    [Fact]
    public void BodiesKeepTheirPlace()
    {
        var vm = Load().Vm;
        Assert.Equal("Mars  (planet)", Find(vm, "mar")[0]);
        Assert.Equal(["1P/Halley  (comet)", "2688 Halley  (asteroid)"], Find(vm, "halley"));
        var all = Find(vm, "al");
        Assert.InRange(all.FindIndex(n => n.EndsWith("(star)")), 0, all.FindIndex(n => n.EndsWith("(asteroid)")) - 1);
        Assert.Equal(MainViewModel.MostSearchResults, Find(vm, "a").Count);
        Assert.Empty(Find(vm, " "));
    }

    // ------------------------------------------------------------------ to look at it

    /// <summary>Choosing one says what it is. Only going there turns the stars on, and the view.</summary>
    [Theory]
    [InlineData("Sun")] [InlineData("Earth")] [InlineData("Saturn")]
    public void GoingToAStarTurnsTheViewToIt(string from)
    {
        var (vm, scene, to) = Load();
        scene.SetOrigin(scene.System!.Find(from)!);
        scene.Camera.Pose = ViewPose.At(20, 10, from == "Sun" ? 13 * 149_597_870.7 : 1.3 * scene.DrawnRadius(scene.Origin!));
        foreach (string name in new[] { "Aldebaran", "Polaris", "Canopus", "Orion", "Octans", "Solar apex", "Solar antapex" })
        {
            vm.Display.ShowStars = false;
            Choose(vm, name, name);
            Assert.Equal((name, null, false), (vm.SelectedTitle, vm.SelectedBody, vm.Display.ShowStars));
            GoThere(vm, to);
            Assert.True(vm.Display.ShowStars);
            Assert.Same(scene.System.Find(from), scene.Origin);
            var place = new Sight(scene).Visible(scene.Stars.Far(scene.Stars.WayTo(vm.SelectedPlace!)!.Value));
            Assert.NotNull(place); // in view, and not behind the body in the middle
            Assert.InRange(place.Value.X, 300, 900);
            Assert.InRange(place.Value.Y, 60, 740);
            Assert.Contains(Names(scene), n => n.Text == name && n.Color == Palette.Selection);
        }
        Assert.False(vm.Display.ShowConstellations); // the one chosen is drawn, and the others stay as they were
    }

    [Fact]
    public void TheConstellationChosenIsDrawnAlone()
    {
        var (vm, scene, to) = Load();
        Choose(vm, "orion", "Orion");
        GoThere(vm, to);
        var orion = scene.Stars.Set!.Figures.Single(f => f.Name == "Orion");
        Assert.Single(scene.Layers.Sky!.Lines, l => l.Color == Palette.Selection && l.Pairs.Count == 2 * orion.Lines.Count);
        Assert.Null(NameLayer.SelectionPlace(scene)); // a ring would be round nothing
        vm.Display.ShowConstellations = true;
        Picture(to);
        Assert.Single(Names(scene), n => n.Text == "Orion");
        vm.SelectedBody = scene.System!.Sun;
        Picture(to);
        Assert.DoesNotContain(scene.Layers.Sky.Lines, l => l.Color == Palette.Selection);
    }

    [Fact]
    public void WithTheTelescopeTheStarIsStillInView()
    {
        var (vm, scene, to) = Load();
        vm.Display.Telescope = 200;
        Choose(vm, "vega", "Vega");
        GoThere(vm, to);
        Assert.Equal(1, vm.Display.Telescope);
        Assert.NotNull(NameLayer.SelectionPlace(scene));
    }

    // ------------------------------------------------------------------ what is said

    [Fact]
    public void AConstellationHasFacts()
    {
        var (vm, scene, _) = Load();
        Choose(vm, "taurus", "Taurus");
        Assert.Equal("Constellation, a part of the sky and not of the Solar System", vm.SelectedType);
        Assert.Equal("Aldebaran, magnitude 0.9", Fact(vm, "Brightest star"));
        foreach (var figure in scene.Stars.Set!.Figures)
        {
            Choose(vm, figure.Name, figure.Name);
            Assert.NotEqual("", Fact(vm, "Brightest star"));
        }
    }

    [Theory]
    [InlineData("Solar apex", "In Hercules, ", "toward")]
    [InlineData("Solar antapex", "In Lepus, ", "away from")]
    public void TheSunsWayIsExplained(string name, string where, string word)
    {
        var vm = Load().Vm;
        Choose(vm, name, name);
        Assert.Equal("Direction, not a star and not a body", vm.SelectedType);
        Assert.StartsWith(where, Fact(vm, "Seen from Earth"));
        Assert.Contains(word, Fact(vm, "What it is"));
        Assert.Contains("18 km/s", Fact(vm, "Speed"));
        Assert.Contains("20°", Fact(vm, "How well known"));
    }

    // ------------------------------------------------------------------ the marks

    [Fact]
    public void TheMarksHaveNamesAndCanBeClicked()
    {
        var (vm, scene, to) = Load();
        vm.Display.ShowStars = true;
        foreach (var (name, way) in new[] { ("Solar apex", SolarApex.Way), ("Solar antapex", -SolarApex.Way) })
        {
            vm.SelectedPlace = null;
            StarSkyTests.LookAt(scene, way);
            Picture(to);
            var at = new Sight(scene).Visible(scene.Stars.Far(way))!.Value;
            foreach (double times in new[] { 1, 4.0 }) // the ring grows in the telescope, and its name stays outside it
            {
                vm.Display.Telescope = times;
                Picture(to);
                var middle = new Sight(scene).Visible(scene.Stars.Far(way))!.Value;
                double ring = scene.PixelsAcross(0.7 * Math.PI / 180 * 1e15, scene.Stars.Far(way));
                Assert.InRange(Names(scene).Single(n => n.Text == name && n.Color == Palette.SunsWay).Place.Left - middle.X - ring, 2, 10);
            }
            vm.Display.Telescope = 1;
            Picture(to);
            to.Click(new(at.X + 2, at.Y + 1));
            Assert.Equal(name, vm.SelectedTitle);
            Picture(to);
            Assert.InRange(Point.Distance(NameLayer.SelectionPlace(scene)!.Value, at), 0, 0.5);
        }
        vm.Display.ShowStars = false;
        Picture(to);
        Assert.DoesNotContain(Names(scene), n => n.Text.StartsWith("Solar "));
    }

    // ------------------------------------------------------------------ in the window

    [Fact]
    public void EnterGoesToAStarAndTheButtonSaysSo() => Screen.Run(async () =>
    {
        var window = new MainWindow(SceneContentTests.BuiltIn) { Width = 1500, Height = 900 };
        window.Show();
        await Screen.Until(() => window.Vm.IsLoaded, "the catalogs", 60);
        window.Vm.SearchText = "aldeb";
        Screen.Tick();
        var list = window.Explore.Find<ListBox>("Results")!;
        Assert.Contains("Aldebaran  (star)", list.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Inlines is { Count: > 0 } runs ? runs.Text : t.Text));
        window.Vm.SelectedSearchResult = window.Vm.SearchResults[0];
        var button = window.Facts.Find<Button>("CenterOnIt")!;
        Screen.Tick();
        Assert.Equal(("Look at it", true), (button.Content, button.IsEffectivelyEnabled));
        window.Vm.SelectedBody = window.Content3D.System!.Sun;
        Screen.Tick();
        Assert.Equal(("Center on it", true), (button.Content, button.IsEffectivelyEnabled));
        window.Close();
    });
}
