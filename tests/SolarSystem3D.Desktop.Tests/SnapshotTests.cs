using Avalonia.Controls;
using Avalonia.Media.Imaging;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Desktop.Scene;

namespace SolarSystem3D.Desktop.Tests;

public class SnapshotTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-" + Guid.NewGuid().ToString("N"));
    private string Png => Path.Combine(_folder, "new", "mars.png");
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true); }

    private string[] Args(params string[] more) => ["--snapshot", "Mars", "2026-12-08T00:00:00Z", Png, "--size", "1000x640", .. more];

    [Theory]
    [InlineData("--sideways", "Unknown option"), InlineData("--distance", "needs a value")]
    public void AWrongOptionGivesASentence(string option, string sentence)
    {
        Assert.Null(Snapshot.Read(Args(option)));
        string said = File.ReadAllText(Png + ".txt");
        Assert.StartsWith("Snapshot failed: ", said);
        Assert.Contains(sentence, said);
    }

    [Fact]
    public void ThePictureIsOfTheBodyFromThere() => Screen.Run(async () =>
    {
        var options = Snapshot.Read(Args("--distance", "100000", "--select"))!;
        var window = Snapshot.Window(options);
        var run = Snapshot.RunAsync(options, window);
        await Screen.Until(() => run.IsCompleted, "the picture", 90);
        Assert.True(await run == 0, File.Exists(options.ReportPath) ? File.ReadAllText(options.ReportPath) : "");
        var camera = window.Content3D.Camera;
        Assert.Equal((100000, 45), (camera.DistanceKm, camera.FieldOfView));
        Assert.Equal(("Mars", "Mars"), (window.Vm.SelectedBody?.Name, window.Vm.FocusName));
        Assert.Equal(options.Utc, window.Vm.Clock.Utc);
        using (var picture = new Bitmap(Png)) Assert.Equal((1000, 640), (picture.PixelSize.Width, picture.PixelSize.Height));
        window.Close();
    });

    [Theory]
    [InlineData(true), InlineData(false)]
    public void ThePictureWaitsForTheMap(bool globes) => Screen.Run(async () =>
    {
        var options = Snapshot.Read(globes ? Args("--names", "--distance", "12000") : Args("--no-globes"))!;
        var window = Snapshot.Window(options);
        var run = Snapshot.RunAsync(options, window);
        await Screen.Until(() => run.IsCompleted, "the picture", 90);
        Assert.Equal(0, await run);
        Assert.Equal(globes ? 4096 : 0, window.Content3D.Layers.MapWidth(GlobeMaps.NumberOf(SolarSystem3D.Core.Globes.GlobeCatalog.All.Single(g => g.Name == "Mars"))));
        Assert.Equal(globes, window.Vm.Display.LabelFeatures);
        Assert.All(new Control[] { window.Explore, window.Facts, window.ViewCube }, c => Assert.False(c.IsVisible));
        window.Close();
    });

    [Fact]
    public void ThePictureOfTheSunIsWaitedForAlsoAfterABenchmark() => Screen.Run(async () =>
    {
        var archive = new SunPictureTests.Archive();
        var options = SnapshotOptions.Parse(["--snapshot", "Sun", "2026-03-05T12:10:00Z", Png, "--size", "1000x640", "--bench"]);
        var window = Snapshot.Window(options, archive.Service(() => DateTime.UtcNow));
        var run = Snapshot.RunAsync(options, window);
        await Screen.Until(() => run.IsCompleted, "the picture", 90);
        Assert.True(await run == 0, File.ReadAllText(options.ReportPath));
        Assert.NotNull(window.Content3D.Sun.Picture);
        Assert.Equal(2048, window.Content3D.Layers.MapWidth(GlobeMaps.NumberOf(SolarSystem3D.Core.Globes.GlobeCatalog.All.Single(g => g.Emissive))));
        window.Close();
    });

    [Theory]
    [InlineData(false, "Neptune", "1989-08-25T03:56:00Z"), InlineData(true, "Sun", "2020-01-01T00:00:00Z")]
    public void ThePictureOfAMissionHasItsOwnView(bool whole, string middle, string date) => Screen.Run(async () =>
    {
        string[] more = ["--mission", "voyager-2", .. whole ? new[] { "--whole-path" } : []];
        var options = Snapshot.Read(["--snapshot", "Neptune", date, Png, "--size", "1000x640", .. more])!;
        var window = Snapshot.Window(options);
        var run = Snapshot.RunAsync(options, window);
        await Screen.Until(() => run.IsCompleted, "the picture", 90);
        Assert.True(await run == 0, File.Exists(options.ReportPath) ? File.ReadAllText(options.ReportPath) : "");
        var missions = window.Vm.Missions;
        Assert.Equal(("voyager-2", whole, options.Utc, false), (missions.Current?.Id, missions.IsWholePath, window.Vm.Clock.Utc, window.Vm.Clock.IsRunning));
        Assert.Equal(whole ? "Sun" : "Voyager 2", window.Content3D.Origin!.Name);
        Assert.Contains(middle, new[] { window.Content3D.Origin.Name, missions.PathNote.Split(' ')[^1] });
        Assert.False(window.Controller.IsMoving);
        Assert.NotNull(window.Content3D.Mission.Marks().Craft);
        Assert.True(window.MissionBar.IsVisible);
        Assert.True(new FileInfo(Png).Length > 10_000);
        window.Close();
    });

    [Theory]
    [InlineData("voyager-3", "No mission \"voyager-3\""), InlineData("apollo11", "cannot show Apollo 11 yet")]
    public void AMissionThatIsNotThereIsSaid(string id, string sentence)
    {
        Assert.Null(Snapshot.Read(Args("--mission", id)));
        Assert.Contains(sentence, File.ReadAllText(Png + ".txt"));
    }

    [Fact]
    public void ABodyThatIsNotThereIsSaid() => Screen.Run(async () =>
    {
        var options = SnapshotOptions.Parse(["--snapshot", "Vulcan", "2026-12-08T00:00:00Z", Png]);
        var window = Snapshot.Window(options);
        var run = Snapshot.RunAsync(options, window);
        await Screen.Until(() => run.IsCompleted, "the end", 90);
        Assert.Equal(1, await run);
        Assert.Contains("No body named \"Vulcan\"", File.ReadAllText(options.ReportPath));
        window.Close();
    });
}
