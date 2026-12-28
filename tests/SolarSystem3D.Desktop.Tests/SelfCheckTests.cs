using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

public class SelfCheckTests : IDisposable
{
    private readonly string _report = Path.Combine(Path.GetTempPath(), $"SolarSystem3D-check-{Guid.NewGuid():N}.txt");
    public void Dispose() => File.Delete(_report);

    private SelfCheck Quick(string? picture = null) => new(_report, picture) { Patience = TimeSpan.FromSeconds(20), Warmth = TimeSpan.Zero, Length = TimeSpan.FromMilliseconds(300) };

    /// <summary>In these tests somebody has to ask for the pictures.</summary>
    private static async Task<int> Run(SelfCheck check, MainWindow window)
    {
        var running = check.RunAsync(window);
        await Screen.Until(() => running.IsCompleted, "the check", 40);
        window.Close();
        return await running;
    }

    [Theory]
    [InlineData(CardChoice.Best)]
    [InlineData(CardChoice.Software)]
    public void AComputerThatCanDrawSaysHow(CardChoice choice) => Screen.Run(async () =>
    {
        if (choice == CardChoice.Software && !OperatingSystem.IsWindows()) return;
        Assert.Equal(SelfCheck.CanDraw, await Run(Quick(), new MainWindow(SceneContentTests.BuiltIn, () => GraphicsCard.Open(choice))));
        string[] lines = File.ReadAllLines(_report);
        Assert.StartsWith("Can draw: ", lines[0]);
        if (choice == CardChoice.Software) Assert.EndsWith(", software", lines[0]);
        Assert.Matches(@"^Pictures: \d+\.\d a second, \d+ x \d+ dots, ", lines[1]);
        Assert.Matches(@"^First picture: \d+\.\d seconds after the start$", lines[2]);
    });

    [Fact]
    public void AComputerThatCannotDrawSaysWhy() => Screen.Run(async () =>
    {
        Assert.Equal(SelfCheck.CannotDraw, await Run(Quick(), new MainWindow(SceneContentTests.BuiltIn, () => throw new NoGraphicsException("There is no card."))));
        Assert.Equal("Cannot draw: There is no card.\n", File.ReadAllText(_report));
    });

    [Fact]
    public void WithoutAPictureThereIsNoAnswer() => Screen.Run(async () =>
    {
        var window = new MainWindow(SceneContentTests.BuiltIn);
        var running = (Quick() with { Patience = TimeSpan.FromMilliseconds(200) }).RunAsync(window);
        Assert.Same(running, await Task.WhenAny(running, Task.Delay(10_000))); // nobody asks for a picture
        Assert.Equal(SelfCheck.NoAnswer, await running);
        Assert.StartsWith("No answer: ", File.ReadAllText(_report));
        window.Close();
    });

    [Fact]
    public void AWindowThatHangsIsLeftAfterTheLimit() => Screen.Run(() =>
    {
        using var left = new ManualResetEventSlim();
        int code = -1;
        Quick().Watch(TimeSpan.FromMilliseconds(200), c => { code = c; left.Set(); });
        Assert.True(left.Wait(10_000)); // and this is the window's thread, which does nothing else
        Assert.Equal(SelfCheck.NoAnswer, code);
        Assert.StartsWith("No answer: ", File.ReadAllText(_report));
    });

    /// <summary>A driver can also hang while the window closes. The installer waits for the end of the program, not for the answer.</summary>
    [Fact]
    public void AProgramThatHangsAfterItsAnswerIsLeftWithThatAnswer() => Screen.Run(async () =>
    {
        var check = Quick() with { Goodbye = TimeSpan.FromMilliseconds(300) };
        var left = new TaskCompletionSource<int>();
        check.Watch(TimeSpan.FromSeconds(60), left.SetResult);
        Assert.Equal(SelfCheck.CanDraw, await Run(check, new MainWindow(SceneContentTests.BuiltIn)));
        Assert.Same(left.Task, await Task.WhenAny(left.Task, Task.Delay(10_000)));
        Assert.Equal(SelfCheck.CanDraw, await left.Task);
        Assert.StartsWith("Can draw: ", File.ReadAllText(_report));
    });

    [Fact]
    public void AnErrorAnywhereIsToldAndTheFirstAnswerStays()
    {
        var check = Quick();
        Assert.Equal(SelfCheck.CannotDraw, check.Fail(new InvalidOperationException("Something broke.")));
        Assert.StartsWith("Cannot draw: System.InvalidOperationException: Something broke.", File.ReadAllText(_report));
        check.Fail(new InvalidOperationException("And again."));
        Assert.DoesNotContain("And again.", File.ReadAllText(_report));
    }

    [Fact]
    public void CatalogsThatCannotBeReadOpenNoMessage() => Screen.Run(async () =>
    {
        var window = new MainWindow(SceneContentTests.BuiltIn, load: () => throw new IOException("The file is damaged."));
        var running = Quick().RunAsync(window);
        await Screen.Until(() => running.IsCompleted, "the check", 40);
        Assert.NotNull(window.LoadError);
        Assert.Empty(window.OwnedWindows);
        window.Close();
    });

    [Theory]
    [InlineData(null, "--other")]
    [InlineData(null, "--check")]
    [InlineData("r.txt|", "--check", "r.txt")]
    [InlineData("r.txt|p.png", "--check", "r.txt", "p.png")]
    public void ItIsAskedForOnTheCommandLine(string? expected, params string[] args)
    {
        var check = SelfCheck.From(args);
        Assert.Equal(expected, check is null ? null : $"{Path.GetFileName(check.Report)}|{Path.GetFileName(check.Picture)}");
    }
}
