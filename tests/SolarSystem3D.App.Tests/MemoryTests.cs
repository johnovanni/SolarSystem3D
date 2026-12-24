using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SolarSystem3D.Core.Missions;
using Xunit;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>What the app keeps in memory. It runs for hours with one window, so what each mission leaves behind would add up.</summary>
public class MemoryTests(ITestOutputHelper output)
{
    /// <summary>
    /// Through every mission in one window, again and again: each one started, played at some of its events, with the whole path on and off, and left. The first round loads what is kept on purpose
    /// (paths, pictures, shapes); the ones after it add nothing.
    /// </summary>
    [Fact]
    public void GoingFromMissionToMissionKeepsNothing() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var held = new List<double> { Held() };
        for (int round = 0; round < 3; round++)
        {
            foreach (var m in MissionCatalog.All) Visit(w, m);
            held.Add(Held());
            output.WriteLine($"after round {round + 1}: {held[^1]:F1} MB, and the whole process {System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 / 1048576} MB");
        }
        output.WriteLine($"before: {held[0]:F1} MB");
        double each = (held[^1] - held[1]) / 2;
        Assert.True(each < 2, $"each round through the missions keeps {each:F1} MB more");
    });

    /// <summary>
    /// A test process makes hundreds of windows and scenes, one after another. When a test is over, nothing stays of what it used, also after a mission, a click and a key (SS-044).
    /// Here nothing may do WPF's waiting work before the check, as <see cref="Held"/> does: what waits is one of the things that kept them.
    /// </summary>
    [Fact]
    public void WhatATestUsedIsLetGoWhenItIsOver()
    {
        var used = new List<(string Name, WeakReference Part)>();
        for (int k = 0; k < 3; k++)
        {
            int number = k;
            TestWindow.Run(() => used.AddRange(UseAWindow(number)));
            TestWindow.Run(() => used.AddRange(UseAScene(number)));
        }
        TestWindow.Run(() => AssertLetGo(used));
    }

    /// <summary>Some tests go through every mission at four sizes with a window for each, more than 200 in one test. They do not wait for its end.</summary>
    [Fact]
    public void AClosedWindowIsLetGoDuringTheTest() => TestWindow.Run(() => AssertLetGo([.. UseAWindow(0), .. UseAWindow(1)]));

    private static void AssertLetGo(List<(string Name, WeakReference Part)> used)
    {
        for (int k = 0; k < 3; k++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        var alive = used.Where(u => u.Part.IsAlive).Select(u => u.Name).ToList();
        Assert.True(alive.Count == 0, "Still in memory: " + string.Join(", ", alive));
    }

    // In methods of their own, so that no local variable of the test keeps what they use.

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<(string, WeakReference)> UseAWindow(int number)
    {
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(MissionCatalog.All[number]);
        w.Seconds(1);
        w.Click(TestWindow.Visible<Button>(w.Root).First(b => b is { IsEnabled: true, Focusable: true } && b.Command == w.Vm.Missions.WholePathCommand));
        w.Press(Key.Right);
        return Parts($"of window {number + 1}", ("window", w.Window), ("content", w.Root), ("3D view", w.Viewport), ("scene", w.Controller), ("view model", w.Vm));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<(string, WeakReference)> UseAScene(int number)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(MissionCatalog.All[number]);
        s.Seconds(1);
        return Parts($"of scene {number + 1}", ("3D view", s.Viewport), ("scene", s.Controller), ("view model", s.Vm));
    }

    private static List<(string, WeakReference)> Parts(string whose, params (string Name, object Part)[] parts) =>
        parts.Select(p => ($"{p.Name} {whose}", new WeakReference(p.Part))).ToList();

    private static void Visit(TestWindow w, Mission m)
    {
        var missions = w.Vm.Missions;
        missions.StartCommand.Execute(m);
        w.Seconds(0.2);
        foreach (int k in new[] { 1, missions.Events.Count / 2, missions.Events.Count - 1 })
        {
            missions.GoToEventCommand.Execute(missions.Events[k]);
            w.Seconds(0.2);
        }
        missions.WholePathCommand.Execute(null);
        w.Seconds(0.2);
        missions.RideAlongCommand.Execute(null);
        w.Seconds(0.1);
        missions.LeaveCommand.Execute(null);
        w.Seconds(0.1);
    }

    /// <summary>In MB, what is still in use when everything that nobody holds has been cleared away.</summary>
    private static double Held()
    {
        for (int k = 0; k < 3; k++)
        {
            TestWindow.Pump(DispatcherPriority.ApplicationIdle);
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }
        return GC.GetTotalMemory(true) / 1048576.0;
    }
}
