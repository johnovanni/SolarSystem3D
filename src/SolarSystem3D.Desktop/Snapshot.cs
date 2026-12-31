using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;
using AstroCore.Astronomy;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Desktop.Controllers;

namespace SolarSystem3D.Desktop;

/// <summary><c>--snapshot</c>: draws one view into a PNG file and quits, as the app for Windows does. See <see cref="SnapshotOptions"/>. The window opens where no screen is.</summary>
internal static class Snapshot
{
    private const double HeightFraction = 0.7, NarrowDeg = 5, WideDeg = 45;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>Reads the command line. A mistake is written beside the picture that was asked for, and to the console.</summary>
    /// <returns>Null after a mistake: the exit code is then 1.</returns>
    public static SnapshotOptions? Read(IReadOnlyList<string> args)
    {
        try
        {
            var options = SnapshotOptions.Parse(args);
            return options;
        }
        catch (FormatException x)
        {
            Tell(SnapshotOptions.ReportPathOf(args), x.Message);
            return null;
        }
    }

    private static Mission MissionOf(SnapshotOptions o) => MissionCatalog.All.Single(m => m.Id == o.MissionId);

    /// <param name="sun">Gets the Sun's pictures. Without it, as in tests, the network is not used.</param>
    public static MainWindow Window(SnapshotOptions o, SunPictureService? sun = null)
    {
        var window = new MainWindow(new CatalogStore(o.CatalogFolder), sun: sun) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual };
        var work = window.Screens.Primary is { } screen ? screen.WorkingArea.ToRect(screen.Scaling).Size : new Size(1500, 900);
        (window.Width, window.Height) = o.Size ?? (work.Width, work.Height);
        var all = window.Screens.All.Aggregate(new PixelRect(), (sum, s) => sum.Union(s.Bounds));
        window.Position = new(all.Right + 200, all.Bottom + 200);
        return window;
    }

    /// <summary>Draws the view, saves it and gives the exit code. A mistake goes to the report beside the picture.</summary>
    public static async Task<int> RunAsync(SnapshotOptions o, MainWindow window)
    {
        try
        {
            if (File.Exists(o.ReportPath)) File.Delete(o.ReportPath); // nothing from an earlier run
            string? failed = null;
            window.View.Failed += why => failed = why.Message;
            window.ShowPlainly();
            window.Show();
            var clock = Stopwatch.StartNew();
            async Task Until(Func<bool> so, string what)
            {
                while (!so())
                {
                    if ((failed ?? window.LoadError) is { } why) throw new InvalidOperationException(why);
                    if (clock.Elapsed > Patience) throw new TimeoutException($"Waited {Patience.TotalSeconds:0} seconds for {what}.");
                    await Task.Delay(20);
                }
            }
            await Until(() => window.Vm.IsLoaded, "the catalogs");
            var (vm, controller) = (window.Vm, window.Controller);
            vm.Clock.IsRunning = false;
            controller.NotesAtOnce = true;
            vm.Clock.Utc = o.Utc;
            if (o.BodySize is { } larger) vm.Display.BodyScale = larger;
            vm.Display.LabelFeatures = o.Names;
            (vm.Display.ShowStars, vm.Display.ShowConstellations, vm.Display.LabelStars) = (o.Stars, o.Constellations, o.Constellations);
            var scene = window.Content3D;
            scene.DrawsGlobes = !o.NoGlobes;
            var system = scene.System!;
            var body = system.Find(o.Body) ?? system.AllBodies.FirstOrDefault(b => b.Id == o.Body) ?? throw new ArgumentException($"No body named \"{o.Body}\".");
            vm.SelectedBody = o.Select ? body : null;

            int pictures = 0;
            window.View.AfterPicture += () => pictures++;
            await Until(() => pictures > 0, "a picture"); // the view has its size now
            if (o.Show is { } what) await ShowSky(what);
            else if (o.MissionId is null) controller.PlaceCamera(body, o.View, HeightFraction, o.FieldOfView ?? (o.DistanceKm is null ? NarrowDeg : WideDeg), o.DistanceKm);
            else
            {
                Show(o, vm);
                await Until(() => controller.Missions.OrbitsFound.IsCompleted, "the orbits"); // the picture is to have the whole line
                // The view is made anew after the bar and the message have taken their places. On some dates its last digits go on changing: less than a billionth of its size is standing still.
                var camera = scene.Camera;
                var (eye, look, up, seen, still) = (camera.EyeKm, camera.LookKm, camera.UpKm, pictures, 0);
                await Until(() =>
                {
                    if (pictures == seen) return false;
                    seen = pictures;
                    bool moved = controller.IsMoving || (camera.EyeKm - eye).Length > 1e-9 * camera.DistanceKm || (camera.LookKm - look).Length > 1e-9 || (camera.UpKm - up).Length > 1e-9;
                    (eye, look, up, still) = (camera.EyeKm, camera.LookKm, camera.UpKm, moved ? 0 : still + 1);
                    return still >= 10;
                }, "the camera to stand still");
            }
            if (o.Telescope is { } stronger) vm.Display.Telescope = stronger;
            async Task ShowSky(string name)
            {
                double jd = AstroTime.ToJulianDayTT(o.Utc);
                object? Find(double after) => name.ToLowerInvariant() switch
                {
                    "sun-eclipse" => EclipseFinder.OfTheSun(system, after, true),
                    "moon-eclipse" => EclipseFinder.OfTheMoon(system, after, true),
                    _ => EclipseFinder.Crossing(body, system.Find(name) ?? throw new ArgumentException($"No body named \"{name}\"."), after, true),
                };
                double Until(object e) => e is Eclipse x ? x.UntilJd : ((Crossing)e).UntilJd;
                double Middle(object e) => e is Eclipse x ? x.Jd : ((Crossing)e).Jd;
                var found = Find(jd - 3);
                while (found is not null && Until(found) < jd) found = Find(Middle(found));
                vm.Sky.Show(found ?? throw new ArgumentException($"Nothing to show of \"{name}\" from {body.Name} after {o.Utc:yyyy-MM-dd}."));
                (vm.Clock.IsRunning, vm.Clock.Utc) = (false, o.Utc);
                await Task.Delay(1200); // the camera flies there
            }
            async Task AllThere()
            {
                pictures = 0;
                await Until(() => pictures > 2 && SmallWorldCatalog.PrepareShapes().IsCompleted && scene.Maps.IsIdle && scene.Sun.IsIdle && scene.Stars.IsIdle, "the maps");
                pictures = 0;
                await Until(() => pictures > 2, "a picture");
            }
            await AllThere();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(o.OutputPath))!);
            if (o.Bench)
            {
                await BenchAsync(o, window);
                await AllThere(); // the Sun's picture of the date went while the clock ran
            }
            Window shown = window;
            if (o.About)
            {
                shown = Views.AboutWindow.Open(window);
                await Task.Delay(500);
            }
            await SaveAsync(shown, o.OutputPath);
            return 0;
        }
        catch (Exception x)
        {
            Tell(o.ReportPath, x is ArgumentException or TimeoutException or InvalidOperationException ? x.Message : x.ToString());
            return 1;
        }
    }

    /// <summary>Turns a mission on as its button does, stops the clock at the date, and follows a craft of it as its button does, or the main one.</summary>
    private static void Show(SnapshotOptions o, MainViewModel vm)
    {
        var (mission, missions) = (MissionOf(o), vm.Missions);
        missions.StartCommand.Execute(mission);
        (vm.Clock.IsRunning, vm.Clock.Utc) = (false, o.Utc);
        if (o.CraftId is not null && mission.CraftFor(o.CraftId) is var craft && missions.Session.Following != craft)
        {
            if (!missions.FollowCraftCommand.CanExecute(craft)) throw new InvalidOperationException($"{craft.Name} cannot be followed on {o.Utc:yyyy-MM-ddTHH:mm:ssZ}: {missions.CraftNote}");
            missions.FollowCraftCommand.Execute(craft);
        }
        (o.WholePath ? missions.WholePathCommand : missions.RideAlongCommand).Execute(null);
    }

    /// <summary>The window draws itself into a file, with what the card drew; the screen is not read.</summary>
    public static async Task SaveAsync(Window window, string file)
    {
        var visual = ElementComposition.GetElementVisual(window)!;
        using var picture = await visual.Compositor.CreateCompositionVisualSnapshot(visual, window.RenderScaling);
        picture.Save(file, PngBitmapEncoderOptions.Default);
    }

    /// <summary>With the clock at a month a second, for three seconds.</summary>
    private static async Task BenchAsync(SnapshotOptions o, MainWindow window)
    {
        var (clock, view) = (window.Vm.Clock, window.View);
        clock.Rate = TimeRate.All.MinBy(r => Math.Abs(r.SecondsPerSecond - 30 * 86400))!;
        clock.IsRunning = true;
        await Task.Delay(3000); // .NET makes its code faster in the first seconds
        window.Controller.TakeWork();
        int count = 0;
        void Count() => count++;
        view.AfterPicture += Count;
        var time = Stopwatch.StartNew();
        await Task.Delay(3000);
        double seconds = time.Elapsed.TotalSeconds, work = window.Controller.TakeWork();
        view.AfterPicture -= Count;
        (clock.IsRunning, clock.Utc) = (false, o.Utc);
        await Task.Delay(200);
        File.WriteAllText(o.ReportPath, string.Create(CultureInfo.InvariantCulture,
            $"Benchmark: {o.Body}, {count / seconds:0.0} pictures a second at {clock.Rate.Name}, {work:0.0} ms of work each, {view.Bounds.Width * window.RenderScaling:0} x {view.Bounds.Height * window.RenderScaling:0} dots, {(view.CopiesPictures ? "copied" : "shared")}\n"));
    }

    private static void Tell(string? report, string message)
    {
        string text = "Snapshot failed: " + message + Environment.NewLine;
        Console.Error.Write(text);
        if (report is null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(report))!);
            File.WriteAllText(report, text);
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { } // the exit code still says it
    }
}
