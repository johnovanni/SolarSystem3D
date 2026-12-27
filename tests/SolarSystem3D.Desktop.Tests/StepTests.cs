using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using SolarSystem3D.Desktop.Steps;
using SolarSystem3D.Desktop.Views;
using static SolarSystem3D.Desktop.Tests.MainWindowTests;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>The small file that says what the app did last (SS-058).</summary>
public class StepTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true); }

    private static string[] Lines(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file);
        return reader.ReadToEnd().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    }

    private DateTime _now = new(2026, 12, 26, 15, 0, 0);
    private StepFile Begin() { _now = _now.AddMinutes(1); return StepFile.Begin(_folder, () => _now); }

    /// <summary>It is there at once, without closing the file: so a process that dies the next moment has left it.</summary>
    [Fact]
    public void ALineIsThereAtOnce()
    {
        using var steps = Begin();
        steps.Write("one");
        steps.Write("two\r\n  and more");
        Assert.Equal(["2026-12-26 15:01:00.000  one", "2026-12-26 15:01:00.000  two | and more"], Lines(steps.PathName!));
        Assert.EndsWith("steps-2026-12-26-150100.txt", steps.PathName);
    }

    /// <summary>For real: another process writes, and is killed.</summary>
    [Fact]
    public void AProcessThatIsKilledLeavesItsSteps()
    {
        string library = typeof(StepFile).Assembly.Location, script = Path.Combine(_folder, "write.ps1"), folder = Path.Combine(_folder, "steps");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(script, """
            param($library, $folder)
            $type = [Reflection.Assembly]::LoadFrom($library).GetType('SolarSystem3D.Desktop.Steps.StepFile')
            $steps = $type.GetMethod('Begin').Invoke($null, @($folder, $null))
            for ($k = 0; $true; $k++) { $steps.GetType().GetMethod('Write').Invoke($steps, @("step $k")) }
            """);
        using var process = Process.Start(new ProcessStartInfo("pwsh", ["-NoProfile", "-File", script, library, folder]) { UseShellExecute = false, CreateNoWindow = true })!;
        try
        {
            string[] Files() => Directory.Exists(folder) ? Directory.GetFiles(folder) : [];
            var clock = Stopwatch.StartNew();
            while (Files().Length == 0 || new FileInfo(Files()[0]).Length < 5000) { Assert.False(process.HasExited || clock.Elapsed.TotalSeconds > 60); Thread.Sleep(20); }
            Assert.Empty(StepFile.NotEnded(folder)); // it still runs
        }
        finally { process.Kill(); }
        process.WaitForExit();
        string path = Assert.Single(StepFile.NotEnded(folder));
        var lines = Lines(path);
        Assert.True(lines.Length > 50);
        for (int k = 0; k < lines.Length - 1; k++) Assert.EndsWith($"  step {k}", lines[k]);
    }

    [Fact]
    public void OnlyARunThatDidNotEndWellIsToldOfAndOnlyOnce()
    {
        Assert.Empty(StepFile.NotEnded(_folder)); // the first start of all
        var died = Begin();
        died.Write("something");
        Assert.Empty(StepFile.NotEnded(_folder)); // it goes on
        string path = died.PathName!;
        died.Dispose();
        Assert.Equal([path], StepFile.NotEnded(_folder));
        using (var other = Begin()) Assert.Equal([path], StepFile.NotEnded(_folder)); // a second copy of the app runs beside
        File.Delete(Directory.GetFiles(_folder).Max()!);
        StepFile.WasTold(path, _now);
        Assert.Empty(StepFile.NotEnded(_folder));
        Assert.Contains("something", Lines(path)[0]);

        using (var well = Begin()) { well.Write("something"); well.End("The app was asked to end."); well.Write("window closed"); }
        Assert.Empty(StepFile.NotEnded(_folder));
        using (var closing = Begin()) { closing.End("The app was asked to end."); closing.Death("while it closed"); }
        Assert.Single(StepFile.NotEnded(_folder));
        File.Delete(Directory.GetFiles(_folder).Max()!);
        // A word in a step is not the end.
        using (var says = Begin()) says.Write("selected ENDED. TOLD.");
        Assert.Single(StepFile.NotEnded(_folder));
    }

    [Fact]
    public void TenFilesAreKept()
    {
        for (int k = 0; k < 14; k++) using (var steps = Begin()) steps.End($"{k}");
        File.WriteAllText(Path.Combine(_folder, "mine.txt"), "not ours");
        using var last = Begin();
        var files = Directory.GetFiles(_folder, "steps-*").Order().ToList();
        Assert.Equal(StepFile.MostFiles, files.Count);
        Assert.Equal(last.PathName, files[^1]);
        Assert.EndsWith("ENDED. 13", Lines(files[^2])[0]);
        Assert.True(File.Exists(Path.Combine(_folder, "mine.txt")));
        _now = _now.AddMinutes(-1);
        using var same = Begin(); // in the same second
        Assert.NotEqual(last.PathName, same.PathName);
    }

    [Fact]
    public void AFullFileKeepsItsBeginningAndItsEnd()
    {
        using var steps = Begin();
        for (int k = 0; k < 40_000; k++) steps.Write($"step {k}");
        Assert.InRange(new FileInfo(steps.PathName!).Length, 200 << 10, StepFile.MostBytes + 200);
        var lines = Lines(steps.PathName!);
        Assert.EndsWith("  step 0", lines[0]);
        Assert.EndsWith("  step 39999", lines[^1]);
        Assert.Single(lines, l => l.Contains("left out"));
        Assert.All(lines.Where(l => !l.Contains("left out")), l => Assert.Matches(@"^2026-12-26 15:01:00\.000  step \d+$", l));
    }

    [Fact]
    public void WithoutAPlaceToWriteTheAppGoesOn()
    {
        Directory.CreateDirectory(_folder);
        string file = Path.Combine(_folder, "a file");
        File.WriteAllText(file, "");
        using var steps = StepFile.Begin(Path.Combine(file, "steps")); // no folder can be made there
        steps.Write("something");
        steps.End("well");
        Assert.Null(steps.PathName);
        Assert.Empty(StepFile.NotEnded(Path.Combine(file, "steps")));
    }

    [Fact]
    public void TheNameOfTheUsersFolderIsLeftOut()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.Equal("no file ~" + Path.DirectorySeparatorChar + "x.txt", StepFile.Clean($"no file {home}{Path.DirectorySeparatorChar}x.txt"));
    }

    /// <summary>What was missing on 2026-12-26: which comet, which switch, what the mouse did, which card and which screen.</summary>
    [Fact]
    public void ItSaysWhatHappens() => Screen.Run(async () =>
    {
        var window = new MainWindow(SceneContentTests.BuiltIn) { Width = 1200, Height = 700 };
        using var steps = Begin();
        var log = App.KeepSteps(steps, window, []);
        window.Show();
        await Screen.Until(() => window.Vm.IsLoaded, "the catalogs", 60);
        await Settled(window);
        string All() => string.Join("\n", Lines(steps.PathName!));
        Assert.Contains("Solar System 3D ", Lines(steps.PathName!)[0]);
        Assert.Contains($"process {Environment.ProcessId}", All());
        Assert.Contains("window open: ", All());
        Assert.Contains("graphics card opened (1): " + window.View.CardName, All());
        Assert.Contains("picture ", All());
        Assert.Contains("catalogs: ", All());

        window.Vm.SearchText = "Hale-Bopp";
        window.Vm.SelectedBody = window.Vm.SearchResults[0];
        Assert.Contains("selected C/1995 O1 (Hale-Bopp) (Comet, ", All());
        window.Vm.SearchText = "a secret";
        window.Vm.Display.LabelComets = true;
        Assert.Contains("LabelComets = True", All());
        window.Vm.CenterOnSelectedCommand.Execute(null);
        Assert.Contains("centered on C/1995 O1", All());
        window.Vm.Clock.Utc = new(1997, 4, 1, 0, 0, 0, DateTimeKind.Utc);
        window.Vm.Clock.IsRunning = true;
        Assert.Contains("clock runs", All());
        var at = window.View.TranslatePoint(new(300, 300), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        for (int k = 1; k < 8; k++) window.MouseMove(at + new Vector(8 * k, 0));
        window.MouseUp(at + new Vector(60, 0), MouseButton.Left);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Assert.Contains("click at 300, 300: ", All());
        window.View.Stage.Card.Lose();
        await Screen.Until(() => All().Contains("graphics card opened (2)"), "the new card");
        Assert.Contains("graphics card lost", All());
        await log.WriteState();
        Assert.Matches(@"state: 1997-\d\d-\d\d \d\d:\d\d UTC, centered on C/1995 O1 \(Hale-Bopp\), .* km away, [\d.]+ pictures a second, memory \d+ MB", All());
        window.Close();
        string end = All();
        Assert.EndsWith("ENDED. The window was closed.", end);
        Assert.Contains("  turn", end);
        Assert.Null(MessageWindow.Showing);
        Assert.DoesNotContain("secret", end);
        Assert.True(Lines(steps.PathName!).Length < 60, end);
    });

    /// <summary>A drag is not a line for each picture.</summary>
    [Fact]
    public void ItSaysWhatAMissionDoes() => Screen.Run(async () =>
    {
        var window = new MainWindow(SceneContentTests.BuiltIn) { Width = 1200, Height = 700 };
        using var steps = Begin();
        App.KeepSteps(steps, window, []);
        window.Show();
        await Screen.Until(() => window.Vm.IsLoaded, "the catalogs", 60);
        var missions = window.Vm.Missions;
        missions.StartCommand.Execute(SolarSystem3D.Core.Missions.MissionCatalog.All.Single(m => m.Id == "voyager-2"));
        window.Vm.Clock.IsRunning = false;
        missions.NextEventCommand.Execute(null);
        missions.WholePathCommand.Execute(null);
        missions.LeaveCommand.Execute(null);
        await Settled(window);
        window.Close();
        string all = string.Join("\n", Lines(steps.PathName!));
        int at = 0;
        foreach (string line in new[] { "mission Voyager 2 started", "mission view RideAlong, Voyager 2", "mission event Ganymede", "mission view WholePath, Voyager 2", "mission left" })
        {
            int found = all.IndexOf(line, at, StringComparison.Ordinal);
            Assert.True(found >= 0, $"no \"{line}\" after {at} in\n{all}");
            at = found;
        }
    });

    [Fact]
    public void WhatComesManyTimesIsWrittenOnceASecond() => Screen.Run(async () =>
    {
        var window = await Show();
        using var steps = Begin();
        var log = new StepLog(steps, window);
        for (int k = 0; k < 200; k++) log.Often("many", $"many {k}");
        window.Close();
        string[] many = [.. Lines(steps.PathName!).Where(l => l.Contains("  many "))];
        Assert.InRange(many.Length, 2, 3);
        Assert.EndsWith("  many 0", many[0]);
        Assert.Contains("  many 199 (", many[^1]);
    });

    [Fact]
    public void ThatTheAppDiedIsSaidAtTheNextStart() => Screen.Run(async () =>
    {
        using (var died = Begin()) died.Write("older");
        string path;
        using (var died = Begin()) { died.Write("something"); path = died.PathName!; }
        using (var well = Begin()) well.End("The window was closed."); // started again so soon that the dead one still held its file
        Assert.Equal(2, StepFile.NotEnded(_folder).Count);
        var window = new MainWindow(SceneContentTests.BuiltIn) { Width = 900, Height = 600 };
        using var steps = Begin();
        App.KeepSteps(steps, window, StepFile.NotEnded(_folder));
        window.Show();
        await Screen.Until(() => MessageWindow.Showing is not null, "the message");
        Assert.Contains("did not end as it should", MessageWindow.Showing!.Text);
        Assert.Contains(path, MessageWindow.Showing.Text);
        Assert.Contains("not sent anywhere", MessageWindow.Showing.Text);
        Assert.Equal(("Show the file", true), (MessageWindow.Showing.Find<Button>("More").Content, MessageWindow.Showing.Find<Button>("More").IsVisible));
        // Another message waits until this one is read, and is not said twice.
        for (int k = 0; k < 9; k++) MessageWindow.Tell(window, "x", "Could not load the catalogs.");
        Assert.Contains(path, MessageWindow.Showing.Text);
        MessageWindow.Showing.Close();
        Assert.Equal("Could not load the catalogs.", MessageWindow.Showing?.Text);
        MessageWindow.Showing!.Close();
        Assert.Null(MessageWindow.Showing);
        Assert.Empty(StepFile.NotEnded(_folder));
        window.Close();
    });
}
