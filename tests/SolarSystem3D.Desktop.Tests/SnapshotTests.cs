using Avalonia.Media.Imaging;
using SolarSystem3D.Core.Diagnostics;

namespace SolarSystem3D.Desktop.Tests;

public class SnapshotTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-" + Guid.NewGuid().ToString("N"));
    private string Png => Path.Combine(_folder, "new", "mars.png");
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true); }

    private string[] Args(params string[] more) => ["--snapshot", "Mars", "2026-12-08T00:00:00Z", Png, "--size", "1000x640", .. more];

    [Theory]
    [InlineData("--sideways", "Unknown option"), InlineData("--names", "cannot do --names yet"), InlineData("--distance", "needs a value")]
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
