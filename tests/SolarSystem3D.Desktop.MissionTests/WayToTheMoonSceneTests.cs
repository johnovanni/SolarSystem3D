using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Found by the owner on every Apollo (2026-12-22): "Before orbiting the moon, each Apollo spacecraft shows a curly path but the moon itself isn't visible." Seen from Earth, the orbits of the Moon that are still
/// to come are curls strung out along the Moon's way, far from where the Moon is now. Riding along, the path ahead goes as far as the Moon; from halfway on it is seen from the Moon, with its orbits around it.
/// </summary>
public class WayToTheMoonSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    [Theory]
    [InlineData("apollo8")]
    [InlineData("apollo10")]
    [InlineData("apollo11")]
    [InlineData("apollo12")]
    [InlineData("apollo14")]
    [InlineData("apollo15")]
    [InlineData("apollo16")]
    [InlineData("apollo17")]
    [InlineData("grail")]
    [InlineData("grail", "Flow")]
    [InlineData("chandrayaan3")]
    [InlineData("change3")]
    [InlineData("change4")]
    [InlineData("change5")]
    [InlineData("change6")]
    public void ThePathAheadEndsAtTheMoon(string id, string? follow = null) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        if (follow is not null) s.Missions.FollowCraftCommand.Execute(m.Craft.Single(c => c.Name == follow));
        var track = s.Missions.Craft!.Track;
        // Just before the craft is nearer to the Moon than to Earth, where the view of the Moon has not begun.
        s.Vm.Clock.Utc = TerrestrialTime.ToUtc(Halfway(s, track) - 0.05);
        s.Seconds(4);
        Assert.Equal("399", s.Controller.PathSeenFrom);
        int ahead = Turns(s.Controller.MissionLines.FuturePoints), others = Turns(s.Controller.MissionLines.OtherPoints);
        output.WriteLine($"{id}: {s.Controller.MissionLines.FuturePoints.Count} points ahead, {ahead} turns; {s.Controller.MissionLines.OtherPoints.Count} of others, {others} turns");
        Assert.InRange(ahead, 1, 2);
        if (s.Missions.Current!.Id == "grail") Assert.InRange(others, 1, 4); // the twin, out on its own way
        else Assert.Equal(0, others);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(4);
        int whole = Turns(s.Controller.MissionLines.FuturePoints);
        output.WriteLine($"{id} whole path: {whole} turns, {s.Controller.MissionLines.OrbitPoints.Count} points of orbits");
        Assert.True(whole > ahead || s.Controller.MissionLines.OrbitPoints.Count > 0, "the whole path has no more than the way there");

        // How often a line turns back toward the Earth or away from it: once or twice on the way to the Moon, twice in every orbit there.
        int Turns(IEnumerable<System.Windows.Media.Media3D.Point3D> line)
        {
            var earth = s.System.Body("399").Position - s.Controller.Center!.Position;
            var far = line.Select(p => (new Vector3d(p.X, p.Y, p.Z) - earth).Length * AuKm).ToList();
            int turns = 0, way = 0;
            for (int k = 1; k < far.Count; k++)
                if (Math.Abs(far[k] - far[k - 1]) > 100 && Math.Sign(far[k] - far[k - 1]) is var now && now != way) (turns, way) = (turns + 1, now);
            return turns;
        }
    });

    /// <summary>The last date before the Moon at which the craft was as near to Earth as to the Moon, or the date it first left the Moon's own piece of the path, if it was nearer to the Moon all the time.</summary>
    private static double Halfway(TestScene s, PathTrack track)
    {
        double jd = track.Stretches.First(x => x.CenterId == "301").Start - 0.001;
        Vector3d At(double t, string id) => track.HeliocentricAt(t, b => s.System.PositionAt(b, t)) - s.System.PositionAt(id, t);
        while (At(jd, "301").Length < At(jd, "399").Length) jd -= 0.001;
        return jd;
    }

    /// <summary>
    /// "The flight path is changing due to the moon's gravity. Where is the moon? Why didn't it move into the frame?" (the owner, 2026-12-23.) From halfway on the Moon is in the view, with the path seen from it.
    /// </summary>
    [Theory]
    [InlineData("apollo8")]
    [InlineData("apollo10")]
    [InlineData("apollo11")]
    [InlineData("apollo12")]
    [InlineData("apollo13")]
    [InlineData("apollo14")]
    [InlineData("apollo15")]
    [InlineData("apollo16")]
    [InlineData("apollo17")]
    [InlineData("grail")]
    [InlineData("grail", "Flow")]
    [InlineData("change3")]
    [InlineData("change4")]
    [InlineData("change5")]
    [InlineData("artemis1")]
    [InlineData("chandrayaan3")]
    [InlineData("change6")]
    [InlineData("artemis2")]
    public void TheMoonIsInViewFromHalfway(string id, string? follow = null) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        if (follow is not null) s.Missions.FollowCraftCommand.Execute(m.Craft.Single(c => c.Name == follow));
        var track = s.Missions.Craft!.Track;
        double near = track.Stretches.First(x => x.CenterId == "301").Start, half = Halfway(s, track);
        foreach (double part in new[] { 0.01, 0.3, 0.6, 0.95, 1.01 })
        {
            s.Vm.Clock.Utc = TerrestrialTime.ToUtc(half + part * (near - half));
            s.Seconds(4);
            var moon = s.ScenePoint(s.System.Body("301"));
            double off = System.Windows.Media.Media3D.Vector3D.AngleBetween(moon - s.Camera.Position, s.Camera.LookDirection), away = ((System.Windows.Media.Media3D.Vector3D)moon).Length * AuKm;
            double ahead = s.Controller.MissionLines.FuturePoints.Min(p => (p - moon).Length) * AuKm;
            output.WriteLine($"{id}, {part:P0}: {away:N0} km from the Moon, {off:N1} degrees from the middle; the path ahead comes within {ahead:N0} km of it");
            Assert.InRange(off, 0, 13); // the view is 45 degrees wide and 30 high
            Assert.Equal("301", s.Controller.PathSeenFrom);
            Assert.InRange(ahead, 1_000, 12_000);
        }
    });

    /// <summary>Played on Auto from the burn, the view turns to the Moon once and stays on it until the craft is there.</summary>
    [Theory]
    [InlineData("apollo17")]
    [InlineData("artemis2")]
    public void PlayedOnAutoTheMoonComesIntoView(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == "Toward the Moon"));
        s.Seconds(2);
        s.Vm.Clock.IsRunning = true;
        double cameIn = 0, seconds = 0, near = s.Missions.Craft!.Track.Stretches.First(x => x.CenterId == "301").Start;
        while (s.Vm.Clock.JulianDateTT < near)
        {
            s.Frame();
            var moon = s.ScenePoint(s.System.Body("301"));
            bool seen = System.Windows.Media.Media3D.Vector3D.AngleBetween(moon - s.Camera.Position, s.Camera.LookDirection) < 14;
            // Early on, near Earth, the Moon can cross the view by chance.
            if (s.Controller.PathSeenFrom != "301") continue;
            if (seen) (cameIn, seconds) = (cameIn > 0 ? cameIn : ((System.Windows.Media.Media3D.Vector3D)moon).Length * AuKm, seconds + 1 / 30.0);
            else Assert.Equal(0, cameIn); // once in the view, it stays
        }
        output.WriteLine($"{id}: the Moon was in view from {cameIn:N0} km, for {seconds:N1} s before 66,000 km");
        Assert.InRange(cameIn, 120_000, 230_000);
    });

    /// <summary>
    /// "After leaving the moon, with the Speed set to Auto, there is a point where the craft appears to stop moving and the moon stops shrinking" (the owner, on Apollo 17): played on Auto from the burn for home,
    /// the craft is where its path has it in every frame, and always farther from the Moon.
    /// </summary>
    [Theory]
    [InlineData("apollo8")]
    [InlineData("apollo17")]
    public void OnTheWayHomeTheCraftKeepsGoing(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == "Toward home"));
        s.Seconds(2);
        s.Vm.Clock.IsRunning = true;
        var craft = s.Missions.Craft!;
        double was = 0, off = 0, slowest = double.PositiveInfinity, away = 0;
        while (away < 150_000)
        {
            s.Frame();
            double jd = s.Vm.Clock.JulianDateTT;
            var center = s.System.Body(craft.Track.CenterIdAt(jd)).Position;
            off = Math.Max(off, (craft.Position - center - craft.Track.RelativeAt(jd)).Length * AuKm);
            away = (craft.Position - s.System.Body("301").Position).Length * AuKm;
            // From 5,000 km on, past the turn of the burn itself.
            if (was > 5_000) slowest = Math.Min(slowest, away - was);
            was = away;
        }
        output.WriteLine($"{id}: at most {off:N1} km off its path, at least {slowest:N1} km farther in each frame");
        Assert.InRange(off, 0, 1);
        Assert.True(slowest > 0, $"{slowest:N1} km");
    });
}
