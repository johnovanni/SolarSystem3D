using System.Text.Json;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// The checks that every Chang'e mission's path shares, from its reference file (tools/missions/build_change_paths.py): the paths are worked out from published times, places
/// and orbit sizes, and here the paths in the app are held against what was published.
/// </summary>
internal static class ChangeChecks
{
    private const double MoonRadiusKm = 1737.4, AuKm = 149_597_870.7;

    /// <summary>
    /// The lowest and highest the craft goes in one turn round the Moon after each published orbit was reached, within 5 km of the published heights;
    /// and its height at each published moment, within 5 km.
    /// </summary>
    public static void OrbitsAreAsPublished(Mission m, ITestOutputHelper output, int atLeast)
    {
        int count = 0;
        foreach (var c in Load(m.Id).GetProperty("checks").EnumerateArray())
        {
            var craft = m.CraftFor(c.GetProperty("craft").GetString());
            double jd = c.GetProperty("jdTdb").GetDouble();
            string what = $"{craft.Name}: {c.GetProperty("what").GetString()}";
            double Up(double t) => ApolloChecks.From(craft, "301", t).Length - MoonRadiusKm;
            if (c.GetProperty("kind").GetString() == "height")
            {
                double published = c.GetProperty("km").GetDouble();
                output.WriteLine($"{what}: {Up(jd):F1} km up, published {published:F1}");
                double within = c.TryGetProperty("within", out var w) ? w.GetDouble() : 5; // more where only "about" so high was published
                Assert.InRange(Up(jd), published - within, published + within);
            }
            else
            {
                double turn = c.GetProperty("path").GetProperty("periodMin").GetDouble() / 1440;
                var heights = Enumerable.Range(0, 721).Select(k => Up(jd + turn * k / 720)).ToList();
                output.WriteLine($"{what}: {heights.Min():F1} x {heights.Max():F1} km, published {c.GetProperty("lowKm")} x {(c.TryGetProperty("highKm", out var h) ? h : "-")}");
                if (c.TryGetProperty("nominal", out _))
                {
                    // published as the orbit's design, not measured on a day: the Moon's uneven gravity soon makes it an ellipse, but keeps its average height
                    double mean = (c.GetProperty("lowKm").GetDouble() + c.GetProperty("highKm").GetDouble()) / 2;
                    double within = c.TryGetProperty("within", out var w) ? w.GetDouble() : 3; // Chang'e 5: its times and its design do not quite agree (CHANGE5-CREDITS.md)
                    Assert.InRange((heights.Min() + heights.Max()) / 2, mean - within, mean + within);
                }
                else
                {
                    Near(c, "lowKm", heights.Min(), what);
                    Near(c, "highKm", heights.Max(), what);
                }
            }
            count++;
        }
        Assert.True(count >= atLeast, $"{count} published figures");
    }

    private static void Near(JsonElement c, string name, double km, string what)
    {
        if (!c.TryGetProperty(name, out var value)) return; // only one end of the orbit was published
        Assert.True(Math.Abs(km - value.GetDouble()) < 5, $"{what}: {name} {km:F1} km, published {value.GetDouble():F1}");
    }

    /// <summary>
    /// What was not used to make the path and yet comes out right: the launch pad lies in the plane of the way out, and the craft came in along the plane of its orbit; and for
    /// Chang'e 5 and 6 the tilts, where the empty ascent stage came down, and when the capsule was let go.
    /// </summary>
    public static void TheWayOutFitsWhatWasNotFedIn(Mission m, ITestOutputHelper output)
    {
        foreach (var f in Load(m.Id).GetProperty("facts").EnumerateArray())
        {
            output.WriteLine($"{f.GetProperty("what").GetString()}: {f.GetProperty("path").GetString()}, {f.GetProperty("published").GetString()}");
            double value = f.GetProperty("value").GetDouble();
            if (OnThePath(m, f.GetProperty("what").GetString()!) is { } own) // the tool's figure is the app's path's too
            {
                output.WriteLine($"   on the app's path: {own.Value:F2}");
                Assert.InRange(own.Value, value - own.Within, value + own.Within);
                value = own.Value;
            }
            if (f.TryGetProperty("expected", out var expected)) // Chang'e 5 and 6: a published figure, and how near the path must come to it
                Assert.InRange(value, expected.GetDouble() - f.GetProperty("within").GetDouble(), expected.GetDouble() + f.GetProperty("within").GetDouble());
            else Assert.InRange(value, 0, 3);
        }
    }

    /// <summary>A figure that was not fed in, measured on the path in the app, and how near the tool's own figure must be. Null for the few that only the tool can work out.</summary>
    private static (double Value, double Within)? OnThePath(Mission m, string what)
    {
        MissionCraft main = m.Main, lander = m.Craft.Count > 1 ? m.Craft[1] : m.Main;
        double At(string name) => AstroTime.ToJulianDayTT(m.Events.Single(e => e.Name == name).Utc);
        static Vector3d Normal(MissionCraft craft, string body, double jd) =>
            Vector3d.Cross(ApolloChecks.From(craft, body, jd), ApolloChecks.From(craft, body, jd + 10.0 / 86_400) - ApolloChecks.From(craft, body, jd - 10.0 / 86_400)).Normalized();
        Vector3d Axis(string body, double latitude, double longitude, double jd) => new LandingSite(body, latitude, longitude, m.LaunchUtc, "").FromCenterAt(jd).Normalized();
        static double Degrees(Vector3d a, Vector3d b) => Math.Acos(Math.Clamp(Vector3d.Dot(a, b), -1, 1)) / Frames.Deg;

        if (what.StartsWith("The orbit's tilt to the Moon's equator", StringComparison.Ordinal))
        {
            double jd = At("The way down") - 1.0 / 1440;
            return (Degrees(Normal(lander, "301", jd), Axis("301", 90, 0, jd)), 0.3);
        }
        if (what.StartsWith("The orbiter's tilt to Earth's equator", StringComparison.Ordinal))
        {
            const double obliquity = 23.4392911 * Frames.Deg;
            return (Degrees(Normal(main, "301", AstroTime.ToJulianDayTT(new DateTime(2020, 12, 3, 11, 0, 0, DateTimeKind.Utc))), new Vector3d(0, Math.Sin(obliquity), Math.Cos(obliquity))), 0.5);
        }
        if (what.StartsWith("The ascent stage's heading", StringComparison.Ordinal))
        {
            double jd = At("Lift-off");
            Vector3d up = ApolloChecks.From(m.Craft[2], "301", jd).Normalized(), pole = Axis("301", 90, 0, jd);
            Vector3d east = Vector3d.Cross(pole, up).Normalized(), north = Vector3d.Cross(up, east), along = Vector3d.Cross(Normal(m.Craft[2], "301", jd + 10.0 / 1440), up);
            return (Math.Atan2(Vector3d.Dot(along, east), Vector3d.Dot(along, north)) / Frames.Deg, 0.5);
        }
        if (what.StartsWith("How far east or west", StringComparison.Ordinal))
        {
            double jd = PathData.Default.Track(m.Craft[2].NaifId).EndJd;
            var at = ApolloChecks.From(m.Craft[2], "301", jd);
            return (Math.Atan2(Vector3d.Dot(at, Axis("301", 0, 90, jd)), Vector3d.Dot(at, Axis("301", 0, 0, jd))) / Frames.Deg, 0.05); // the published place is at 0 degrees
        }
        if (what.StartsWith("How long before the entry", StringComparison.Ordinal))
        {
            double entry = At("Into the air"), km = m.Id == "change5" ? 5008 : 5000, jd = entry;
            while (ApolloChecks.From(main, "399", jd).Length - 6378.137 < km) jd -= 1.0 / 86_400;
            return ((entry - jd) * 1440, 0.1);
        }
        if (what.StartsWith("The way from the entry", StringComparison.Ordinal))
        {
            double entry = At("Into the air");
            var from = ApolloChecks.From(main, "399", entry).Normalized();
            var site = main.Landing!;
            return (Degrees(from, Axis("399", site.LatitudeDeg, site.EastLongitudeDeg, entry)) * Frames.Deg * 6378.137, 40);
        }
        return null;
    }

    /// <summary>
    /// The capsule comes down within 1 km of its published landing place, and on the way it skips: into the air, out of it again, and in for good, which only Chang'e 5 and 6 did
    /// of the app's missions.
    /// </summary>
    public static void TheCapsuleLandsAt(Mission m, LandingSite site, ITestOutputHelper output)
    {
        Assert.Equal(site, m.Main.Landing);
        var track = PathData.Default.Track(m.Main.NaifId);
        Assert.Equal(AstroTime.ToJulianDayTT(site.TouchdownUtc), track.EndJd, 1.0 / 86_400);
        double off = (ApolloChecks.From(m.Main, "399", track.EndJd) - site.FromCenterAt(track.EndJd) * AuKm).Length;
        output.WriteLine($"{m.Main.Name} ends {off * 1000:F0} m from {site.Place}");
        Assert.InRange(off, 0, 1);

        var up = new List<double>(); // from the last time at 120 km going down for the first time, every 5 s
        for (double jd = track.EndJd - 40.0 / 1440; jd <= track.EndJd; jd += 5.0 / 86_400)
        {
            var from = ApolloChecks.From(m.Main, "399", jd);
            up.Add(from.Length - 6371);
        }
        int air = up.FindIndex(h => h < 115), low = up.FindIndex(air, h => h > 90 && h > up[air]);
        Assert.True(air >= 0 && low > air, "it does not come up again");
        double dip = up.Skip(air).Take(low - air).Min(), top = up.Skip(low).Max();
        output.WriteLine($"down to {dip:F0} km, up to {top:F0} km, and down");
        Assert.InRange(dip, 50, 75);
        Assert.InRange(top, 110, 145);
    }

    /// <summary>The ascent stage lifts off from the lander's place, meets the orbiter at the docking, has no path of its own while docked, and starts from the orbiter again.</summary>
    public static void DocksAndLeaves(Mission m, MissionCraft ascent, ITestOutputHelper output)
    {
        double middle = Docks(m, ascent, output) + 3.0 / 24;
        var track = PathData.Default.Track(ascent.NaifId);
        double Apart(double jd) => (ApolloChecks.From(ascent, "301", jd) - ApolloChecks.From(m.Main, "301", jd)).Length;
        Assert.False(track.Covers(middle));
        Assert.Same(m.Main, m.CarrierAt(ascent, m.Events.Single(e => e.Name == "Docking").Utc.AddHours(3)));
        double free = middle;
        while (!track.Covers(free)) free += 1.0 / 1440;
        output.WriteLine($"apart again at {AstroTime.FromJulianDayUtc(free):yyyy-MM-dd HH:mm}, {Apart(free) * 1000:F0} m");
        Assert.InRange(Apart(free), 0, 1.5);
        double end = ApolloChecks.From(ascent, "301", track.EndJd).Length - MoonRadiusKm;
        output.WriteLine($"ends {end:F1} km from the Moon's mean radius");
        Assert.InRange(end, -5, 5);
    }

    /// <summary>The ascent stage lifts off from the landing place and comes to within 1 km of the orbiter at the published docking. Gives the docking's moment, a second early.</summary>
    public static double Docks(Mission m, MissionCraft ascent, ITestOutputHelper output)
    {
        DateTime At(string name) => m.Events.Single(e => e.Name == name).Utc;
        var site = m.Craft.Single(c => c.Id == ascent.CarriedById).Landing!;
        ApolloChecks.LiftsOffFromTheSite(ascent, site, At("Lift-off"), output);
        double Apart(double jd) => (ApolloChecks.From(ascent, "301", jd) - ApolloChecks.From(m.Main, "301", jd)).Length;
        double docking = AstroTime.ToJulianDayTT(At("Docking")) - 1.0 / 86_400; // a second before: its own path ends there
        output.WriteLine($"at the docking {Apart(docking) * 1000:F0} m apart");
        Assert.InRange(Apart(docking), 0, 1);
        Assert.InRange(Apart(docking - 3.0 / 24), 1, 60); // three hours before: near, and still apart
        return docking;
    }

    /// <summary>The path starts at the launch pad, given as on a map, on Earth turned as the app turns it.</summary>
    public static void StartsAtThePad(Mission m, double mapLatitude, double eastLongitude, ITestOutputHelper output)
    {
        var track = PathData.Default.Track(m.Main.NaifId);
        double centric = Math.Atan(Math.Tan(mapLatitude * Frames.Deg) * Math.Pow(1 - 1 / 298.257223563, 2)) / Frames.Deg;
        var pad = new LandingSite(GroundFacts.EarthId, centric, eastLongitude, m.LaunchUtc, "the launch pad");
        double off = (ApolloChecks.From(m.Main, "399", track.StartJd) - pad.FromCenterAt(track.StartJd) * AuKm).Length;
        output.WriteLine($"{m.Name} starts {off * 1000:F0} m from the pad");
        Assert.InRange(off, 0, 1);
    }

    /// <summary>All of it is worked out, and so dashed; and the panel says how good it is in the words the owner approved on 2026-12-21.</summary>
    public static void IsDashedAndSaysHowGoodItIs(Mission m)
    {
        foreach (var craft in m.Craft)
        {
            Assert.All(PathData.Default.Track(craft.NaifId).Stretches, s => Assert.Equal(PathLabel.Calculated, s.Label));
            Assert.StartsWith("Worked out from published times and orbit sizes, not tracked. Near the Moon it may be off by tens of km, on the way by hundreds.",
                craft.AccuracyOf![PathLabel.Calculated]);
        }
    }
}
