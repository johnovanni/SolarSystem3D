using System.Diagnostics;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The app's own work for a frame while riding along, beside that in Voyager 2's cruise in the same scene. The plan's limit is <see cref="Most"/> times as much, and the tests of Galileo's and Juno's cruise
/// both use just that, with nothing added.
/// </summary>
internal static class BesideVoyager
{
    public const double Most = 1.5;

    private static readonly DateTime Cruise = new(1983, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <param name="Times">The middle frame of the mission beside the middle one of Voyager 2.</param>
    /// <param name="Slowest">The slowest of the first frames at the new date, ms: the years in orbit are ready, and drawn for the first time.</param>
    public readonly record struct Result(double Times, double Ms, double VoyagerMs, double Slowest);

    /// <summary>
    /// The two are timed right after each other, as the computer's own speed can double from one minute to the next with what else it does. Of three such pairs the middle one counts, and the least of
    /// the slowest first frames, as anything else that the computer does only adds to that.
    /// </summary>
    public static Result Of(Mission m, DateTime at)
    {
        var voyager2 = MissionCatalog.All.Single(x => x.Id == "voyager-2");
        var pairs = new[] { 0, 1, 2 }.Select(_ => (Voyager: Measure(voyager2, Cruise).Median, Mission: Measure(m, at))).OrderBy(p => p.Mission.Median / p.Voyager).ToList();
        return new Result(pairs[1].Mission.Median / pairs[1].Voyager, pairs[1].Mission.Median, pairs[1].Voyager, pairs.Min(p => p.Mission.Slowest));
    }

    private static (double Median, double Slowest) Measure(Mission m, DateTime at)
    {
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(m);
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)), "the background work did not finish");
        double Frame()
        {
            var watch = Stopwatch.StartNew();
            s.Frame();
            return watch.Elapsed.TotalMilliseconds;
        }
        s.Vm.Clock.Utc = at;
        double slowest = Enumerable.Range(0, 60).Max(_ => Frame());
        s.Vm.Clock.IsRunning = true;
        s.Frames(20);
        var times = Enumerable.Range(0, 150).Select(_ => Frame()).Order().ToList();
        return (times[times.Count / 2], slowest);
    }
}
