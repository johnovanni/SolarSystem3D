using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using SolarSystem3D.App;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Desktop.Views;

namespace SolarSystem3D.Desktop.Tests;

public class AboutTests
{
    private static async Task<(MainWindow Main, AboutWindow About)> Show(double width = 1200, double height = 700)
    {
        var main = new MainWindow(SceneContentTests.BuiltIn) { Width = width, Height = height };
        main.Show();
        await Screen.Until(() => main.Vm.IsLoaded, "the catalogs");
        Screen.Tick();
        Press(main, main.StatusBar.Find<Button>("About"));
        await Screen.Until(() => main.OwnedWindows.Count > 0, "the About window");
        Screen.Tick();
        return (main, Assert.IsType<AboutWindow>(main.OwnedWindows.Single()));
    }

    private static void Press(Window window, Control what)
    {
        var at = what.TranslatePoint(new(what.Bounds.Width / 2, what.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Screen.Tick();
    }

    private static string AllText(Visual root) => string.Join("\n", root.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));

    [Fact]
    public void TheNameIsTheSameEverywhere() => Screen.Run(async () =>
    {
        var (main, about) = await Show();
        Assert.Equal((AppInfo.DisplayName, "About " + AppInfo.DisplayName, AppInfo.DisplayName), (main.Title, about.Title, Application.Current!.Name));
        var item = Assert.IsType<NativeMenuItem>(Assert.Single(NativeMenu.GetMenu(Application.Current)!.Items));
        Assert.Equal("About " + AppInfo.DisplayName, item.Header);
        string text = AllText(about);
        Assert.All(new[] { AppInfo.DisplayName, about.Vm.VersionText, AppInfo.Copyright, AppInfo.BuiltWith, AppInfo.ProjectPage, CatalogStore.DefaultFolder }, t => Assert.Contains(t, text));
        about.Close();
        main.Close();
    });

    [Fact]
    public void EveryLineIsThereAndCanBeReached() => Screen.Run(async () =>
    {
        var (main, about) = await Show();
        string text = AllText(about);
        Assert.All(AboutViewModel.Credits.Concat(AboutViewModel.Licenses), l => { Assert.Contains(l.Name, text); Assert.Contains(l.Text, text); });
        var buttons = about.GetVisualDescendants().OfType<Button>().Where(b => b.Name is null || !b.Name.StartsWith("PART_")).ToList();
        Assert.True(buttons.Count >= AboutViewModel.Credits.Count + AboutViewModel.Licenses.Count + 4);
        Assert.All(buttons, b => Assert.False(string.IsNullOrWhiteSpace(AutomationProperties.GetName(b) ?? b.Content as string)));
        // Nothing is wider than the window, and the last line comes into view.
        var scroll = about.Find<ScrollViewer>("Scroll");
        Assert.True(scroll.Extent.Width <= scroll.Viewport.Width + 0.5 && scroll.Extent.Height > scroll.Viewport.Height);
        scroll.ScrollToEnd();
        Screen.Tick();
        var last = about.Find<ItemsControl>("Software").GetVisualDescendants().OfType<Button>().Last();
        Assert.InRange(last.TranslatePoint(default, scroll)!.Value.Y, 0, scroll.Bounds.Height);
        about.Close();
        main.Close();
    });

    [Fact]
    public void TheKeyboardScrollsClosesAndGoesBackToThePicture() => Screen.Run(async () =>
    {
        foreach (var key in new[] { PhysicalKey.Escape, PhysicalKey.Enter })
        {
            var (main, about) = await Show();
            var scroll = about.Find<ScrollViewer>("Scroll");
            Assert.True(scroll.IsFocused);
            about.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
            Screen.Tick();
            Assert.True(scroll.Offset.Y > 50, $"{scroll.Offset.Y}");
            Assert.False(main.Vm.Clock.IsRunning && !about.IsVisible);
            about.KeyPressQwerty(key, RawInputModifiers.None);
            await Screen.Until(() => !about.IsVisible, "the window to close");
            Screen.Tick();
            Assert.True(main.View.IsFocused);
            main.Close();
        }
    });

    [Fact]
    public void AboutIsTheLastStopOfTheTabKeyAndOpensOnlyOnce() => Screen.Run(async () =>
    {
        var (main, about) = await Show();
        Assert.Same(about, AboutWindow.Open(main));
        Assert.Single(main.OwnedWindows);
        about.Close();
        Screen.Tick();
        var button = main.StatusBar.Find<Button>("About");
        button.Focus();
        main.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        Screen.Tick();
        var next = Assert.IsAssignableFrom<Visual>(main.FocusManager!.GetFocusedElement());
        Assert.True(next.GetVisualAncestors().Contains(main.Bar), next.ToString());
        main.Close();
    });

    /// <summary>A screen of 1366 x 768 at 150%.</summary>
    [Fact]
    public void ItFitsASmallScreen() => Screen.Run(async () =>
    {
        var (main, about) = await Show(910, 470);
        (about.Width, about.Height) = (600, 410);
        Screen.Tick();
        foreach (string name in new[] { "Shut", "Notices", "OpenFolder" })
        {
            var button = about.Find<Button>(name);
            var at = button.TranslatePoint(new(button.Bounds.Width, button.Bounds.Height), about)!.Value;
            Assert.True(at.X <= about.ClientSize.Width && at.Y <= about.ClientSize.Height, name);
        }
        Assert.True(about.Find<ScrollViewer>("Scroll").Bounds.Height > 150);
        about.Close();
        main.Close();
    });

    [Fact]
    public void TheLicenseTextsAreFoundOnBothSystems()
    {
        string app = Path.Combine(Path.GetTempPath(), $"SolarSystem3D-about-{Guid.NewGuid():N}", "Contents"), program = Path.Combine(app, "MacOS") + Path.DirectorySeparatorChar;
        try
        {
            Directory.CreateDirectory(program);
            string resources = Directory.CreateDirectory(Path.Combine(app, "Resources")).FullName;
            Assert.Equal(Path.Combine(program, AboutViewModel.NoticesFileName), AboutWindow.NoticesFile(program));
            File.WriteAllText(Path.Combine(resources, AboutViewModel.NoticesFileName), "");
            Assert.Equal(Path.Combine(resources, AboutViewModel.NoticesFileName), AboutWindow.NoticesFile(program));
            Assert.True(File.Exists(AboutWindow.NoticesFile(AppContext.BaseDirectory)));
        }
        finally { Directory.Delete(Path.GetDirectoryName(app)!, true); }
    }

    /// <summary>The names in the notices are those of the packages, and nothing that is installed with the app is missing.</summary>
    [Fact]
    public void EveryPackageIsInTheNotices()
    {
        string folder = AppContext.BaseDirectory, notices = File.ReadAllText(Path.Combine(folder, AboutViewModel.NoticesFileName));
        using var deps = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "SolarSystem3D.App.deps.json")));
        string[] packages = [.. deps.RootElement.GetProperty("libraries").EnumerateObject().Where(l => l.Value.GetProperty("type").GetString() == "package").Select(l => l.Name)];
        Assert.True(packages.Length > 15);
        Assert.All(packages, p =>
        {
            var (name, version) = (p.Split('/')[0], p.Split('/')[1]);
            string family = name.StartsWith("Avalonia") && !name.Contains("Angle") ? "Avalonia" : name.Split(".NativeAssets")[0];
            Assert.Contains($"{family} {version}", notices);
        });
        Assert.All(new[] { "\r\nDawn   (", "\r\nAstroCore   (", "\r\n.NET   (" }, t => Assert.Contains(t, notices));
    }
}
