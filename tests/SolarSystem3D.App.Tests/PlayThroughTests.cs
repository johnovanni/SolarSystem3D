using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Every mission played from its launch to its end on Auto, riding along in the app's whole window (never shown), 30 frames to a second of the clock on the wall, with
/// WPF's own work after each frame. It finds errors, and times every frame, phase by phase: near each event, and between two events.
/// <para>
/// On the ground of Mars the clock runs at most an hour a second, so a rover's years there would take days. So after the stop, a day after a landing, it plays on for half a minute, then goes on with
/// "Next event" to each event while the craft followed is on the ground, and at last to the end.
/// </para>
/// <para>
/// That takes some 30 minutes, and the times mean something only in a Release build with nothing else running. So it runs only when the environment variable
/// SOLARSYSTEM3D_PLAY_OUT names a folder for its tables, and one mission at a time, as closed windows stay in memory (SS-044) and hold up the pictures of later missions:
/// <c>dotnet test tests/SolarSystem3D.App.Tests -c Release --filter "Category=PlayThrough&amp;DisplayName~galileo"</c>.
/// </para>
/// </summary>
[Trait("Category", "PlayThrough")]
public class PlayThroughTests(ITestOutputHelper output)
{
    private const double FrameSeconds = 1 / 30.0;

    /// <summary>The limits: the middle frame of a phase beside Voyager 2's cruise, the time that 95 of its 100 frames keep to, and the longest the window may stall after the first second.</summary>
    private const double MostTimesVoyager = 1.5, MostMs = 13, MostStallMs = 100;

    /// <summary>
    /// MESSENGER's cruises: its solid line loops round the Sun some fifteen times, close in, so the part near the craft is made again in every picture. Measured at
    /// 1.1 to 1.7 times Voyager 2, about 5 ms a picture (stage 3C2, Task 4, ruled in its ledger); 95 in 100 still within <see cref="MostMs"/>. BepiColombo's the same:
    /// its line loops round the Sun close in for seven years; measured at 1.25 to 1.63 times, 5 to 6 ms (Task 7).
    /// </summary>
    private static double MostTimesVoyagerIn(string id, string phase) =>
        id is "messenger" or "bepicolombo" && phase.Contains(" to ", StringComparison.Ordinal) ? 2.0 : MostTimesVoyager;

    public static TheoryData<string> Ids
    {
        get
        {
            var ids = new TheoryData<string>();
            foreach (var m in MissionCatalog.All) ids.Add(m.Id);
            return ids;
        }
    }

    private static readonly string Folder = Environment.GetEnvironmentVariable(PlayTheoryAttribute.Variable) ?? "";
    private static readonly bool EveryAsteroid = Environment.GetEnvironmentVariable("SOLARSYSTEM3D_PLAY_ASTEROIDS") == "all";

    /// <summary>One frame: what the app itself did, what WPF did after it, and how much of that was the garbage collector's, or not this thread's at all.</summary>
    /// <param name="App">The clock, the bodies, the camera, the scene and the names, and the shapes of the lines and dots that the camera's move has made again.</param>
    /// <param name="Cpu">The time that this thread had the processor for the app's own part. Less than <paramref name="App"/> when something else had it.</param>
    /// <param name="WpfCpu">The same for WPF's part.</param>
    private sealed record Timed(double At, DateTime Utc, string Phase, double App, double Wpf, double Gc, double Cpu, double WpfCpu, double Megabytes, double Voyager);

    private static TestWindow Window()
    {
        var w = new TestWindow();
        if (!EveryAsteroid) w.Load();
        else
        {
            TestApp.ViewModel(out var loaded);
            w.Controller.Attach(loaded, new CatalogLoadReport(0, 0, 0, 0, false, false, false));
            w.StopAnimations();
            w.Seconds(0.1);
        }
        w.Named<TabControl>("Tabs").SelectedIndex = 1;
        return w;
    }

    private static Timed Frame(TestWindow w, double at, string phase, double voyager)
    {
        var gc = GC.GetTotalPauseDuration();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        ulong cycles = Cycles();
        var watch = Stopwatch.StartNew();
        w.Controller.Frame(w.Now(FrameSeconds));
        RemakeShapes(w);
        double app = watch.Elapsed.TotalMilliseconds;
        double cpu = (Cycles() - cycles) / CyclesPerMs;
        cycles = Cycles();
        TestWindow.Pump(DispatcherPriority.Background);
        double all = watch.Elapsed.TotalMilliseconds;
        return new Timed(at, w.Vm.Clock.Utc, phase, app, all - app, (GC.GetTotalPauseDuration() - gc).TotalMilliseconds, cpu,
            (Cycles() - cycles) / CyclesPerMs, (GC.GetAllocatedBytesForCurrentThread() - bytes) / 1e6, voyager);
    }

    /// <summary>
    /// The lines and dots keep their size on the screen, so a move of the camera has them made again. HelixToolkit asks for that when WPF is about to draw, which a window that is not shown does not do for every
    /// frame. So it is asked for here, in the same way, and WPF then finds it done.
    /// </summary>
    private static void RemakeShapes(TestWindow w)
    {
        foreach (var shapes in w.Viewport.Children.OfType<ScreenSpaceVisual3D>())
        {
            var (update, make) = Remaking(shapes.GetType());
            if ((bool)update.Invoke(shapes, null)!) make.Invoke(shapes, null);
        }
    }

    private static readonly Dictionary<Type, (MethodInfo, MethodInfo)> RemakingOf = [];

    private static (MethodInfo Update, MethodInfo Make) Remaking(Type type)
    {
        if (RemakingOf.TryGetValue(type, out var found)) return found;
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic;
        return RemakingOf[type] = (type.GetMethod("UpdateTransforms", any)!, type.GetMethod("UpdateGeometry", any)!);
    }

    /// <summary>Voyager 2 in the middle of its cruise, in a window of its own, to be timed now and then: the computer's speed can double from one minute to the next.</summary>
    private sealed class Reference : IDisposable
    {
        private static readonly DateTime Cruise = new(1983, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        private readonly TestWindow _w = Window();

        public Reference()
        {
            _w.Vm.Missions.StartCommand.Execute(MissionCatalog.All.Single(m => m.Id == "voyager-2"));
            Now();
            Now();
        }

        public double Now()
        {
            _w.Vm.Clock.Utc = Cruise;
            _w.Vm.Clock.IsRunning = true;
            for (int k = 0; k < 20; k++) Frame(_w, 0, "", 0);
            return Middle(Enumerable.Range(0, 60).Select(_ => Frame(_w, 0, "", 0).App));
        }

        public void Dispose() => _w.Dispose();
    }

    private static double Part(IEnumerable<double> all, double part) => all.Order().ToArray() is var sorted ? sorted[Math.Min(sorted.Length - 1, (int)(part * sorted.Length))] : 0;
    private static double Middle(IEnumerable<double> all) => Part(all, 0.5);

    /// <summary>Where in the mission a date is: in an event's slow window, or between two events.</summary>
    private static string Phase(Mission m, MissionSession session, DateTime utc)
    {
        int last = session.EventIndexAt(utc);
        var near = m.Events.Where(e => e.SlowHalfWidth > TimeSpan.Zero && (utc - e.Utc).Duration() <= e.SlowHalfWidth).MinBy(e => (utc - e.Utc).Duration());
        string where = near is not null ? near.Name : $"{(last < 0 ? "start" : m.Events[last].Name)} to {(last + 1 < m.Events.Count ? m.Events[last + 1].Name : "end")}";
        var state = session.StateAt(utc);
        return m.Craft.Count > 1 ? $"{where} [{session.Following!.Name}]" : state is MissionState.Flying or MissionState.None ? where : $"{where} ({state})";
    }

    private sealed class BindingErrors : TraceListener
    {
        public List<string> All { get; } = [];
        public override void Write(string? message) { }
        public override void WriteLine(string? message) { if (message is not null) All.Add(message); }
    }

    [PlayTheory]
    [MemberData(nameof(Ids))]
    public void PlayedToItsEnd(string id) => TestWindow.Run(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var errors = new BindingErrors();
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
        using var reference = new Reference();
        using var w = Window();
        var (missions, clock) = (w.Vm.Missions, w.Vm.Clock);
        var frames = new List<Timed>();
        var reached = new HashSet<MissionEvent>();
        int plays = 0, hidden = 0;
        var unseen = new SortedSet<string>(StringComparer.Ordinal); // when there is no marker, to the minute
        double voyager = reference.Now(), at = 0, goOnAt = double.PositiveInfinity, untilStop = 0;

        var start = Stopwatch.StartNew();
        missions.StartCommand.Execute(m);
        double started = start.Elapsed.TotalMilliseconds;
        Assert.True(missions.IsAuto && clock.IsRunning);
        while (clock.Utc < m.EndUtc && at < 3 * 3600)
        {
            if (!clock.IsRunning)
            {
                // A Mars day after a landing the clock stops by itself: the user presses Play.
                clock.IsRunning = true;
                plays++;
                if (missions.State == MissionState.Landed) (untilStop, goOnAt) = (untilStop == 0 ? at : untilStop, at + 30);
            }
            // Back on the ground for the last event, after an event of another craft (Viking's lander, after its orbiter is shut down): there it would stay until 2050.
            if (goOnAt == double.PositiveInfinity && untilStop > 0 && missions.State == MissionState.Landed && !missions.NextEventCommand.CanExecute(null) && m.EndUtc - clock.Utc > TimeSpan.FromDays(1)) goOnAt = at + 40;
            if (at > goOnAt)
            {
                bool more = missions.NextEventCommand.CanExecute(null);
                if (more) missions.NextEventCommand.Execute(null);
                else clock.Utc = m.EndUtc.AddHours(-10); // once: on Eros those ten hours take 47 seconds
                // To an event of a craft that flies on (OSIRIS-REx, after its capsule is in Utah): then it plays on by itself.
                goOnAt = more && missions.State == MissionState.Landed ? at + 40 : double.PositiveInfinity;
            }
            if (frames.Count % 900 == 899) voyager = reference.Now();
            at += FrameSeconds;
            frames.Add(Frame(w, at, Phase(m, missions.Session, clock.Utc), voyager));
            if (missions.EventIndex >= 0) reached.Add(m.Events[missions.EventIndex]);
            if (missions.State is MissionState.Flying or MissionState.Landed && w.Controller.CraftMarker is null)
            {
                hidden++;
                unseen.Add($"{missions.Craft!.Name} {clock.Utc:yyyy-MM-dd HH:mm}");
            }
        }
        for (int k = 0; k < 90; k++) frames.Add(Frame(w, at += FrameSeconds, "after the end", voyager));
        PresentationTraceSources.DataBindingSource.Listeners.Remove(errors);

        Write(id, frames);
        var table = Table(frames);
        double minutes = at / 60;
        table.Insert(0, string.Create(CultureInfo.InvariantCulture,
            $"{m.Name}: {minutes:F1} minutes on Auto{(untilStop == 0 ? "" : $", {untilStop / 60:F1} of them to the first stop after a landing, and then by Next event while it is on the ground")}, {plays} times Play after a stop, {frames.Count:N0} frames; the command to start {started:F0} ms; {hidden} frames without the craft's marker while it flies"));
        if (unseen.Count > 0) table.Add($"no marker: {string.Join(", ", unseen)}");
        File.WriteAllLines(Path.Combine(Folder, $"{id}.txt"), table);
        foreach (string line in table) output.WriteLine(line);

        Assert.Empty(errors.All);
        Assert.Equal(m.EndUtc, clock.Utc);
        Assert.Equal(m.Events.Count, reached.Count);
        var stalls = frames.Where(f => f.At > 1 && f.App + f.Wpf - f.Gc > MostStallMs).ToList();
        Assert.True(stalls.Count == 0, $"the window stalls: {string.Join("; ", stalls.Select(f => $"{f.Utc:u} {f.App:F0} + {f.Wpf:F0} ms"))}");
#if !DEBUG
        foreach (var phase in frames.GroupBy(f => f.Phase).Where(g => g.Count() >= 30))
            Assert.True(Middle(phase.Select(f => f.App / f.Voyager)) <= MostTimesVoyagerIn(id, phase.Key) && Part(phase.Select(f => f.App), 0.95) <= MostMs,
                $"{m.Name}, {phase.Key}: {Part(phase.Select(f => f.App), 0.95):F1} ms for 95 in 100, {Middle(phase.Select(f => f.App / f.Voyager)):F2} times Voyager 2");
#endif
    });

    /// <summary>The same at a speed that the user has chosen, in the cruise: near the Sun the craft and its line move most beside each other.</summary>
    [PlayTheory]
    [MemberData(nameof(Ids))]
    public void RidingAtSpeedsChosenByHand(string id) => TestWindow.Run(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        using var reference = new Reference();
        using var w = Window();
        w.Vm.Missions.StartCommand.Execute(m);
        Assert.True(SpinWait.SpinUntil(() => w.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)));
        var track = PathData.Default.Track(m.Main.NaifId);
        // The days on which the craft is nearest the Sun, in its first six years, and some after the launch.
        double Sun(double jd) => track.HeliocentricAt(jd, b => w.Vm.System!.PositionAt(b, jd)).Length;
        var days = Enumerable.Range(4, 2200).Where(d => m.Events[0].Utc.AddDays(d) < m.EndUtc && track.Covers(track.StartJd + d) && track.CenterIdAt(track.StartJd + d) == PathLines.SunId).ToList();
        var chosen = new[] { 5, 30, 100, 250, 600, 1500 }.Where(days.Contains).ToHashSet();
        var sun = days.ToDictionary(d => d, d => Sun(track.StartJd + d));
        foreach (int d in days)
            if (sun.GetValueOrDefault(d - 1, 0) > sun[d] && sun.GetValueOrDefault(d + 1, 0) > sun[d]) chosen.Add(d);
        var frames = new List<Timed>();
        foreach (int day in chosen.Order())
            foreach (string rate in new[] { "1 hour / s", "1 day / s" })
            {
                double voyager = reference.Now();
                w.Vm.Clock.IsRunning = false;
                w.Vm.Clock.Utc = m.Events[0].Utc.AddDays(day);
                w.Vm.Missions.SpeedChoice = TimeRate.All.Single(r => r.Name == rate);
                for (int k = 0; k < 90; k++) Frame(w, 0, "", 1); // the view has come to rest
                w.Vm.Clock.IsRunning = true;
                string phase = string.Create(CultureInfo.InvariantCulture, $"day {day}, {w.Vm.Clock.Utc:yyyy-MM-dd}, {sun[day]:F2} AU, {rate}");
                for (int k = 0; k < 300; k++) frames.Add(Frame(w, k * FrameSeconds, phase, voyager));
            }
        Write(id + "-by-hand", frames);
        var table = Table(frames);
        File.WriteAllLines(Path.Combine(Folder, $"{id}-by-hand.txt"), table);
        foreach (string line in table) output.WriteLine(line);
    });

    private static void Write(string name, List<Timed> frames)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllLines(Path.Combine(Folder, $"{name}.csv"), frames.Select(f => string.Create(CultureInfo.InvariantCulture,
            $"{f.At:F2},{f.Utc:yyyy-MM-ddTHH:mm:ss},\"{f.Phase}\",{f.App:F3},{f.Wpf:F3},{f.Gc:F3},{f.Cpu:F3},{f.WpfCpu:F3},{f.Megabytes:F3},{f.Voyager:F3}"))
            .Prepend("second,utc,phase,app ms,wpf ms,gc ms,app cpu ms,wpf cpu ms,megabytes,voyager 2 ms"));
    }

    /// <summary>A line for each phase. The worst frame is given twice: as it was, and the worst without what the garbage collector took.</summary>
    private static List<string> Table(List<Timed> frames)
    {
        var lines = new List<string> { $"{"phase",-70} {"frames",7} {"median",7} {"95%",7} {"worst",7} {"-gc",7} {"cpu",7} {"window",7} {"-gc",7} {"x Voy2",7}" };
        foreach (var g in frames.GroupBy(f => f.Phase))
            lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"{g.Key,-70} {g.Count(),7} {Middle(g.Select(f => f.App)),7:F2} {Part(g.Select(f => f.App), 0.95),7:F2} {g.Max(f => f.App),7:F1} {g.Max(f => Math.Max(0, f.App - f.Gc)),7:F1} {g.Max(f => f.Cpu),7:F1} {g.Max(f => f.App + f.Wpf),7:F1} {g.Max(f => f.App + f.Wpf - f.Gc),7:F1} {Middle(g.Select(f => f.App / f.Voyager)),7:F2}"));
        return lines;
    }

    // ------------------------------------------------------------------ the processor time of this thread

    private static readonly double CyclesPerMs = Calibrate();

    private static double Calibrate()
    {
        var watch = Stopwatch.StartNew();
        ulong before = Cycles();
        while (watch.ElapsedMilliseconds < 50) { }
        return (Cycles() - before) / watch.Elapsed.TotalMilliseconds;
    }

    private static ulong Cycles()
    {
        QueryThreadCycleTime(GetCurrentThread(), out ulong cycles);
        return cycles;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll")]
    private static extern bool QueryThreadCycleTime(IntPtr thread, out ulong cycles);
}
