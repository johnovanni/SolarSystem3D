using System.Globalization;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// A time lapse in short orbits around a planet. At the end of its mission Cassini went round Saturn in a week, at Auto's 5 days a second once in 1.4 real seconds; Magellan went round Venus every
/// 3¼ hours. When a trip round would take less than 4 seconds, the marker rests on its orbit and a note says so. The planet itself is never held.
/// </summary>
public class PlanetLapseTests(ITestOutputHelper output)
{
    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static DateTime Utc(string utc) => DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static TestScene Started(Mission m, string utc)
    {
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.Utc = Utc(utc);
        s.Seconds(3);
        return s;
    }

    private static double Angle(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;

    /// <summary>The most, in degrees, that the marker goes round the planet in any four seconds of real time, and the note seen last.</summary>
    private static (double Most, string Note) Fastest(TestScene s, string planetId, int frames, double frame)
    {
        var planet = s.System.Body(planetId);
        var window = new Queue<double>();
        double most = 0;
        string note = "";
        Vector3d? last = null;
        for (int k = 0; k < frames; k++)
        {
            s.Frame(frame);
            note = s.Missions.LapseNote != "" ? s.Missions.LapseNote : note;
            var now = s.Missions.Craft!.Position - planet.Position;
            if (last is { } was)
            {
                window.Enqueue(Angle(was, now));
                if (window.Count > 4 / frame) window.Dequeue();
                most = Math.Max(most, window.Sum());
            }
            last = now;
        }
        return (most, note);
    }

    /// <summary>
    /// On Auto and at every speed chosen by hand. At a true day a second a week's orbit takes 6.5 real seconds and is shown as it is. Juno's orbits of 33 to 38 days, from 2022 on, and Galileo's
    /// of 25 days in 1999 rest too, at a month or a week a second: they went round in under 2 seconds before.
    /// </summary>
    [Theory]
    [InlineData("cassini-huygens", "2017-05-01", "699", "auto", 30, "Cassini circles Saturn")]
    [InlineData("cassini-huygens", "2017-05-01", "699", "auto", 60, "Cassini circles Saturn")]
    [InlineData("cassini-huygens", "2017-05-01", "699", "1 day / s", 30, "")]
    [InlineData("cassini-huygens", "2017-05-01", "699", "1 week / s", 60, "Cassini circles Saturn")]
    [InlineData("cassini-huygens", "2017-05-01", "699", "1 month / s", 30, "Cassini circles Saturn")]
    [InlineData("juno", "2024-06-01", "599", "1 month / s", 30, "Juno circles Jupiter")]
    [InlineData("galileo", "1999-10-01", "599", "1 week / s", 30, "")] // its 25-day orbit takes 3.6 seconds: under a turn in four, so not held
    [InlineData("magellan", "1990-10-01", "299", "1 hour / s", 30, "Magellan circles Venus")] // its 3.26-hour orbit would take 3.3 seconds (plan, Review Focus 1)
    [InlineData("magellan", "1990-10-01", "299", "1 hour / s", 60, "Magellan circles Venus")]
    [InlineData("magellan", "1990-10-01", "299", "10 minutes / s", 30, "")] // 20 seconds a turn: let go, and shown as it is
    [InlineData("magellan", "1990-10-01", "299", "10 minutes / s", 60, "")]
    [InlineData("grail", "2012-06-01", "301", "auto", 30, "Ebb circles the Moon")] // 113 minutes round, at the Moon (stage 3D, Review Focus 4)
    [InlineData("grail", "2012-06-01", "301", "auto", 60, "Ebb circles the Moon")]
    [InlineData("grail", "2012-06-01", "301", "1 hour / s", 30, "Ebb circles the Moon")] // 1.9 seconds a turn: held
    [InlineData("grail", "2012-06-01", "301", "1 hour / s", 60, "Ebb circles the Moon")]
    [InlineData("grail", "2012-06-01", "301", "10 minutes / s", 30, "")] // 11 seconds a turn: shown as it is
    [InlineData("grail", "2012-06-01", "301", "10 minutes / s", 60, "")]
    public void NothingGoesRoundFasterThanOnceInFourSecondsAroundAPlanet(string mission, string utc, string planet, string speed, int pictures, string says) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get(mission), utc);
        if (speed != "auto")
        {
            s.Missions.IsAuto = false;
            s.Vm.Clock.Rate = TimeRate.All.Single(r => r.Name == speed);
            Assert.False(s.Missions.IsAuto);
        }
        s.Vm.Clock.IsRunning = true;
        var (most, note) = Fastest(s, planet, 6 * pictures, 1.0 / pictures);
        output.WriteLine($"{speed}, {pictures} pictures a second, to {s.Vm.Clock.Utc:u}: {most:F0} degrees in four seconds at most; {note}");
        Assert.InRange(most, 0, 375);
        if (says == "") Assert.Equal("", note);
        else Assert.StartsWith(says + " about every ", note);
    });

    /// <summary>The planet turns on as always: only the marker rests.</summary>
    [Fact]
    public void ThePlanetIsNotHeld() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("cassini-huygens"), "2017-05-01");
        s.Vm.Clock.IsRunning = true;
        s.Seconds(2);
        var craft = s.Missions.Craft!;
        Assert.True(craft.Lapse.HoldsCraft);
        Assert.False(craft.Lapse.HoldsWorld);
        double jd = s.Vm.Clock.JulianDateTT;
        Assert.Equal(jd, craft.Lapse.WorldJd(jd));
    });

    /// <summary>Juno's orbits take 33 days and more: even at Auto's 5 days a second they take over 6 seconds, and nothing changes for Juno.</summary>
    [Fact]
    public void JunoIsAsBefore() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("juno"), "2020-01-01");
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 300; k++)
        {
            s.Frame();
            Assert.Equal("", s.Missions.LapseNote);
            Assert.False(s.Missions.Craft!.Lapse.HoldsCraft);
            Assert.Null(s.Missions.Craft.Lapse.BesideThePath);
        }
    });

    /// <summary>While the marker rests, the planet in the view does not shake.</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    public void TheViewDoesNotShakeInATimeLapse(int pictures) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("cassini-huygens"), "2017-05-01");
        s.Vm.Clock.IsRunning = true;
        s.Seconds(2);
        Assert.True(s.Missions.Craft!.Lapse.HoldsCraft);
        var saturn = s.System.Body("699");
        System.Windows.Point? last = null;
        System.Windows.Vector? lastStep = null;
        int back = 0;
        for (int k = 0; k < 200; k++)
        {
            s.Frame(1.0 / pictures);
            new Projector(s.Camera, 1150, 760).TryProject(s.ScenePoint(saturn), out var at);
            if (last is { } was && at - was is var step && step.Length > 0.3)
            {
                if (lastStep is { } before && step * before < 0) { back++; output.WriteLine($"  {k}: {before.X:F1},{before.Y:F1} then {step.X:F1},{step.Y:F1}"); }
                lastStep = step;
            }
            last = at;
        }
        output.WriteLine($"Saturn turns back {back} times in 200 pictures");
        Assert.InRange(back, 0, 4);
    });
}
