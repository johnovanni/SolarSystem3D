using System.Diagnostics;
using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Desktop.Controllers;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Every mission that is here played from its launch to its end on Auto, 30 pictures to a second: no error, every event reached, and the craft marked whenever nothing is before it.
/// <para>
/// The times of the app's own work mean something only with nothing else running and in a Release build, so they are looked at only when SOLARSYSTEM3D_PLAY_OUT names a folder, where they are then written. In Debug
/// builds and beside other tests each fifth picture is enough.
/// </para>
/// </summary>
public class PlayThroughTests(ITestOutputHelper output)
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("SOLARSYSTEM3D_PLAY_OUT") is { Length: > 0 } folder ? folder : null;

    public static TheoryData<string> Ids { get { var ids = new TheoryData<string>(); foreach (var m in MissionCatalog.All) ids.Add(m.Id); return ids; } }

    [Theory, MemberData(nameof(MissionQuarters.Of), 0, MemberType = typeof(MissionQuarters))] public void PlayedToItsEnd1(string id) => Play(id);
    [Theory, MemberData(nameof(MissionQuarters.Of), 1, MemberType = typeof(MissionQuarters))] public void PlayedToItsEnd2(string id) => Play(id);
    [Theory, MemberData(nameof(MissionQuarters.Of), 2, MemberType = typeof(MissionQuarters))] public void PlayedToItsEnd3(string id) => Play(id);
    [Theory, MemberData(nameof(MissionQuarters.Of), 3, MemberType = typeof(MissionQuarters))] public void PlayedToItsEnd4(string id) => Play(id);

    private void Play(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        Assert.True(SolarSystem3D.Core.SmallWorlds.SmallWorldCatalog.PrepareShapes().Wait(TimeSpan.FromSeconds(60))); // begun when the app starts; here 13 years to Arrokoth take 8 seconds
        double step = Folder is null ? 1 / 6.0 : 1 / 30.0;
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Missions.IsAuto && s.Vm.Clock.IsRunning);
        var reached = new HashSet<MissionEvent>();
        var unseen = new List<string>();
        var times = new List<(double At, DateTime Utc, double Ms)>();
        int hidden = 0, away = 0;
        double onward = double.PositiveInfinity; // when to go on from the ground
        for (double at = 0; s.Vm.Clock.Utc < m.EndUtc; at += step)
        {
            Assert.True(at < 3 * 3600, $"still at {s.Vm.Clock.Utc:u} after three hours");
            if (!s.Vm.Clock.IsRunning)
            {
                // A day after a landing Auto stops, and says so. If there are later events, it says to press Next event: at an hour a second Spirit's seven years on Mars would take 17 hours.
                Assert.True(s.Missions.State == MissionState.Landed && s.Missions.Message is { } said && said.Text.StartsWith("Stopped "), $"the clock stopped at {s.Vm.Clock.Utc:u}: {s.Missions.Message?.Text}");
                onward = at;
            }
            if (at >= onward && s.Missions.State == MissionState.Landed)
            {
                if (reached.Count == m.Events.Count) break;
                s.Missions.NextEventCommand.Execute(null);
                s.Vm.Clock.IsRunning = true;
                onward = at + 20; // each is looked at for 20 seconds
            }
            var pause = GC.GetTotalPauseDuration();
            long start = Stopwatch.GetTimestamp();
            s.Frame(step);
            _ = s.Names; // they are placed anew for each picture
            times.Add((at, s.Vm.Clock.Utc, Stopwatch.GetElapsedTime(start).TotalMilliseconds - (GC.GetTotalPauseDuration() - pause).TotalMilliseconds));
            if (s.Missions.EventIndex >= 0) reached.Add(m.Events[s.Missions.EventIndex]);
            Assert.True(double.IsFinite(s.Camera.LookDirection.Length) && s.Camera.LookDirection.Length > 0, $"no view at {s.Vm.Clock.Utc:u}");
            if (s.Missions.State != MissionState.Flying || s.Controller.CraftMarker is not null) continue;
            if (IsBehindSomething(s)) hidden++;
            else if (s.Controller.Missions.IsFlying) away++; // on its way to another view the camera may lose it for a moment
            else unseen.Add($"{s.Vm.Clock.Utc:u}");
        }
        double[] ms = [.. times.Select(t => t.Ms).Order()];
        string summary = string.Create(CultureInfo.InvariantCulture,
            $"{m.Name}: {times.Count * step / 60:0.0} minutes, {times.Count:#,0} pictures, {hidden} with the craft behind something; ms of the app's own work: half {ms[ms.Length / 2]:0.0}, 95 in 100 {ms[(int)(0.95 * ms.Length)]:0.0}, worst after the first second {times.Where(t => t.At > 1).Max(t => t.Ms):0.0} at {times.Where(t => t.At > 1).MaxBy(t => t.Ms).Utc:u}");
        output.WriteLine(summary);
        Assert.True(unseen.Count == 0, $"{unseen.Count} times no marker though nothing is before the craft: {string.Join(", ", unseen.Take(10))}");
        Assert.InRange(away, 0, 5 / step); // five seconds of a whole mission: Magellan has five such flights, where its tracked orbits begin and end
        if (s.Missions.State != MissionState.Landed) Assert.Equal(m.EndUtc, s.Vm.Clock.Utc);
        Assert.Equal(m.Events.Count, reached.Count);
        if (Folder is null) return;
        File.WriteAllLines(Path.Combine(Folder, id + ".txt"), times.Select(t => string.Create(CultureInfo.InvariantCulture, $"{t.At:0.00}\t{t.Utc:u}\t{t.Ms:0.00}")).Prepend(summary));
        Assert.True(ms[(int)(0.95 * ms.Length)] <= 13, summary);
        Assert.True(times.Where(t => t.At > 1).Max(t => t.Ms) <= 100, summary);
    });

    /// <summary>Riding along and with the whole path, a little after every event, with each craft of the mission: none of the pictures takes long. With the whole path as Philae was released the app stood still
    /// for most of a minute (SS-064). Alone the slowest takes 0.2 seconds: the first
    /// of Chang'e 6's whole path, 53 days of it near the Moon. Beside ten other test processes that became 1.2, so this runs with the timed tests (tools/Run-Tests.ps1 knows them by the "Stall" in the name).</summary>
    [Theory]
    [MemberData(nameof(Ids))]
    public void NoViewStalls(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)));
        s.Seconds(1);
        foreach (var e in m.Events)
            foreach (var c in m.Craft)
                foreach (bool whole in new[] { false, true })
                {
                    s.Missions.GoToEventCommand.Execute(e);
                    s.Vm.Clock.Utc = e.Utc.AddMinutes(3);
                    s.Frame();
                    if (s.Missions.Session.Following != c)
                    {
                        if (!s.Missions.FollowCraftCommand.CanExecute(c)) continue;
                        s.Missions.FollowCraftCommand.Execute(c);
                    }
                    (whole ? s.Missions.WholePathCommand : s.Missions.RideAlongCommand).Execute(null);
                    for (int k = 0; k < 20; k++)
                    {
                        long start = Stopwatch.GetTimestamp();
                        s.Frame(0.1);
                        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                        Assert.True(ms < 1000, $"{ms:F0} ms for picture {k} of {m.Name}, {c.Name}, {(whole ? "whole path" : "ride along")}, after {e.Name}");
                    }
                }
    });

    /// <summary>The line from the eye to the craft meets a planet, a moon or the Sun, taken as a ball that is larger than it is: they are not quite round, and Vesta is not at all.</summary>
    private static bool IsBehindSomething(TestScene s)
    {
        var craft = s.System.Craft!;
        var eye = s.Controller.Center!.Position + new Vector3d(s.Camera.Position.X, s.Camera.Position.Y, s.Camera.Position.Z);
        var way = craft.Position - eye;
        return s.System.AllBodies.Where(b => b != craft && b.RadiusKm > 0).Any(b =>
        {
            var to = b.Position - eye;
            double along = Math.Clamp(Vector3d.Dot(to, way) / Vector3d.Dot(way, way), 0, 1);
            return (to - way * along).Length * 149_597_870.7 < (s.Controller.IsDrawnAsShape(b) ? 1.2 : 1.03) * b.RadiusKm;
        });
    }
}
