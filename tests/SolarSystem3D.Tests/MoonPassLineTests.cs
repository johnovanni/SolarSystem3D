using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Near a moon the line is drawn as seen from the moon, for the part that lies near it: "Galileo path appears to drift until it passes through Callisto" (the owner, 2026-12-31, SS-097). Seen from
/// Jupiter, the line was where Callisto had been or would be, and Callisto goes 8 km every second.
/// </summary>
public class MoonPassLineTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    /// <summary>Every event of a mission at a moon of another planet than ours, but for landings, and but for Charon.</summary>
    public static TheoryData<string, string, string> Passes
    {
        get
        {
            var data = new TheoryData<string, string, string>();
            foreach (var m in MissionCatalog.All)
                foreach (var e in m.Events)
                    if (e is { CraftId: null, LookAtBodyId: { Length: 3 } id } && id[0] is >= '5' and <= '9' && !id.EndsWith("99") && id != Charon) data.Add(m.Id, id, e.Utc.ToString("s"));
            return data;
        }
    }

    private const string Charon = "901";

    [Fact]
    public void ThereAreNineteenPasses() => Assert.Equal(19, Passes.Count());

    /// <summary>Charon is so near to Pluto, and so slow, that the path past both is seen from Pluto. It does not come near Charon.</summary>
    [Fact]
    public void ThePathPastCharonIsSeenFromPluto()
    {
        var (craft, closest, km) = Find("new-horizons", Charon, "2015-07-14T12:02:00");
        var line = new MissionLine(craft, null);
        for (int minutes = -600; minutes <= 600; minutes += 20)
        {
            double jd = closest + minutes / 1440.0;
            LineAt(line, craft, jd);
            Assert.Equal(("999", null), (line.FrameBodyId, line.PassedMoonId));
            Assert.InRange(Nearest(line, craft.BodyPositionAt(Charon, jd) - craft.BodyPositionAt("999", jd)), km * 0.6, km * 1.4);
        }
    }

    private static (Spacecraft Craft, double ClosestJd, double ClosestKm) Find(string mission, string moon, string utc)
    {
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == mission).Main, Sky);
        double From(double jd) => (craft.PositionAt(jd) - craft.BodyPositionAt(moon, jd)).Length * AuKm;
        double at = AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc));
        for (double step = 1 / 144.0; step > 1e-7; step /= 4)
            for (bool nearer = true; nearer;)
            {
                nearer = false;
                foreach (double next in new[] { at - step, at + step })
                    if (From(next) < From(at)) (at, nearer) = (next, true);
            }
        return (craft, at, From(at));
    }

    private static MissionLine LineAt(MissionLine line, Spacecraft craft, double jd)
    {
        var at = craft.PositionAt(jd);
        line.Update(jd, PathFrame.Flyby, at, new PathView(new Vector3d(0, 20_000 / AuKm, 0), 900));
        return line;
    }

    /// <summary>How near the line comes to a place, km from the center of the body that it is drawn around.</summary>
    private static double Nearest(MissionLine line, Vector3d place)
    {
        double least = double.PositiveInfinity;
        foreach (var points in new[] { line.Past, line.Future })
            for (int k = 0; k + 1 < points.Count; k += 2)
            {
                Vector3d a = points[k] - place, along = points[k + 1] - points[k];
                double part = along.LengthSquared > 0 ? Math.Clamp(-Vector3d.Dot(a, along) / along.LengthSquared, 0, 1) : 0;
                least = Math.Min(least, (a + along * part).Length * AuKm);
            }
        return least;
    }

    /// <summary>From an hour before the closest approach to an hour after it, the line passes the moon as it is drawn now just as far away as the craft passes it in truth, and never goes into it.</summary>
    [Theory, MemberData(nameof(Passes))]
    public void TheLinePassesTheMoonAsFarOffAsTheCraft(string mission, string moon, string utc)
    {
        var (craft, closest, km) = Find(mission, moon, utc);
        string planet = craft.Track.CenterIdAt(closest);
        double radius = Sky.Body(moon).RadiusKm, least = double.PositiveInfinity, most = 0;
        var line = new MissionLine(craft, null);
        foreach (double minutes in new double[] { -60, -40, -20, -10, -5, -2, 0, 1, 3, 4, 8, 15, 30, 60 })
        {
            double jd = closest + minutes / 1440;
            LineAt(line, craft, jd);
            if ((craft.PositionAt(jd) - craft.BodyPositionAt(moon, jd)).Length * AuKm > MoonPasses.NearKmOf(moon)) continue; // the line does not go wholly with the moon yet, as an hour from Amalthea
            Assert.Equal(moon, line.PassedMoonId);
            double off = Nearest(line, craft.BodyPositionAt(moon, jd) - craft.BodyPositionAt(line.FrameBodyId!, jd));
            (least, most) = (Math.Min(least, off), Math.Max(most, off));
        }
        output.WriteLine($"{mission} {utc} {Sky.Body(moon).Name}, seen from {planet}: passed at {km:F0} km from its center, radius {radius:F0}; the line {least:F0} to {most:F0}");
        Assert.InRange(least, km * 0.97 - 5, km * 1.03 + 5);
        Assert.InRange(most, km * 0.97 - 5, km * 1.03 + 5);
        Assert.True(least > radius);
    }

    /// <summary>The line always goes through the craft, and does not jump: no part of it near the moon moves faster than a moon or a craft can.</summary>
    [Theory, MemberData(nameof(Passes))]
    public void TheLineDoesNotJump(string mission, string moon, string utc)
    {
        var (craft, closest, _) = Find(mission, moon, utc);
        var line = new MissionLine(craft, null);
        const double step = 2 / 1440.0;
        Vector3d? before = null;
        double fastest = 0;
        bool passed = false;
        var through = new List<string>();
        for (double jd = closest - 0.35; jd <= closest + 0.35; jd += step)
        {
            if (!craft.Track.Covers(jd) || craft.Track.CenterIdAt(jd) != craft.Track.CenterIdAt(closest)) { before = null; continue; }
            LineAt(line, craft, jd);
            passed |= line.PassedMoonId == moon;
            var moonNow = craft.BodyPositionAt(moon, jd) - craft.BodyPositionAt(line.FrameBodyId!, jd);
            double away = (craft.PositionAt(jd) - craft.BodyPositionAt(moon, jd)).Length * AuKm;
            if (away < MoonPasses.NearKmOf(moon) && Nearest(line, moonNow) < Sky.Body(moon).RadiusKm) through.Add($"{(jd - closest) * 1440:F0} min at {away:F0} km");
            var here = craft.PositionAt(jd) - craft.BodyPositionAt(line.FrameBodyId!, jd);
            if (line.Past.Count > 0) Assert.True((line.Past[^1] - here).Length * AuKm < 0.01, "the line does not end at the craft");
            var drawn = craft.PositionAt(closest) - craft.BodyPositionAt(line.FrameBodyId!, closest);
            if (line.Placed is { } placed) drawn = placed(closest, drawn);
            if (before is { } b) fastest = Math.Max(fastest, (drawn - b).Length * AuKm / (step * 86_400));
            before = drawn;
        }
        output.WriteLine($"{mission} {utc} {Sky.Body(moon).Name}: the place of the closest approach moves at up to {fastest:F1} km/s on the line; through the moon: {string.Join(", ", through)}");
        Assert.True(passed);
        Assert.Empty(through);
        Assert.InRange(fastest, 0, 90);
    }

    /// <summary>Far from every moon nothing is changed.</summary>
    [Fact]
    public void AwayFromMoonsItIsSeenFromThePlanet()
    {
        var (craft, closest, _) = Find("galileo", "504", "2001-05-25T11:23:58");
        var line = LineAt(new MissionLine(craft, null), craft, closest - 2);
        Assert.Equal(("599", null, null), (line.FrameBodyId, line.PassedMoonId, line.Placed));
    }
}
