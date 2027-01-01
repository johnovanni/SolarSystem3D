using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>The checks that every Apollo mission's path shares, from its reference file (tools/missions/build_apollo_paths.py).</summary>
internal static class ApolloChecks
{
    private const double AuKm = 149_597_870.7;

    /// <summary>A time from the launch as a report prints it ("102:45:39.9"), after a range zero.</summary>
    public static DateTime Get(DateTime rangeZero, string get)
    {
        var parts = get.Split(':');
        return rangeZero.AddSeconds(int.Parse(parts[0], CultureInfo.InvariantCulture) * 3600 + int.Parse(parts[1], CultureInfo.InvariantCulture) * 60
                                    + double.Parse(parts[2], CultureInfo.InvariantCulture));
    }

    /// <summary>Where a craft is from a body's center, km.</summary>
    public static Vector3d From(MissionCraft craft, string bodyId, double jd)
    {
        var track = PathData.Default.Track(craft.NaifId);
        return (track.RelativeAt(jd) + Sky.PositionAt(track.CenterIdAt(jd), jd) - Sky.PositionAt(bodyId, jd)) * AuKm;
    }

    /// <summary>Every craft's path goes through the place of every row it uses, and its landing, lift-off, impact and splashdown: within 1 km.</summary>
    public static void PassesThroughEveryRow(Mission m, ITestOutputHelper output, int atLeast)
    {
        int count = 0;
        foreach (var r in Load(m.Id).GetProperty("rows").EnumerateArray())
        {
            var craft = m.Craft.Single(c => c.NaifId == r.GetProperty("id").GetInt32());
            double jd = r.GetProperty("jdTdb").GetDouble();
            var want = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            var track = PathData.Default.Track(craft.NaifId);
            jd = Math.Clamp(jd, track.StartJd, track.EndJd); // a landing or an impact is the path's last moment, to the millisecond
            double km = (From(craft, r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), jd) - want).Length;
            output.WriteLine($"{craft.Name,-26} {r.GetProperty("event").GetString(),-56} {km,8:F3} km");
            Assert.True(km < 1, $"{craft.Name}, {r.GetProperty("event").GetString()}: {km:F3} km from the row's place");
            count++;
        }
        Assert.True(count >= atLeast, $"{count} rows");
    }

    /// <summary>Each coast is within the limits the owner approved on 2026-12-21: through both places with the speed changed by at most 30 m/s at either end, or two halves that come within 200 km of each other near the Moon and 800 km on the way.</summary>
    public static void CoastsAreWithinTheApprovedLimits(Mission m, ITestOutputHelper output)
    {
        foreach (var c in Load(m.Id).GetProperty("coasts").EnumerateArray())
        {
            string way = c.GetProperty("way").GetString()!;
            output.WriteLine($"{c.GetProperty("start").GetString()} -> {c.GetProperty("end").GetString()}: {way}");
            if (way.EndsWith("through both places", StringComparison.Ordinal))
            {
                Assert.InRange(c.GetProperty("startMs").GetDouble(), 0, 30);
                Assert.InRange(c.GetProperty("endMs").GetDouble(), 0, 30);
            }
            else Assert.InRange(c.GetProperty("meetKm").GetDouble(), 0, c.GetProperty("nearMoon").GetBoolean() ? 200 : 800);
        }
    }

    /// <summary>The lander ends within 1 km of its landing site, at its touchdown, and is on the ground from then to the mission's end.</summary>
    public static void LandsAtItsSite(Mission m, MissionCraft lander, LandingSite site, ITestOutputHelper output)
    {
        Assert.Equal(site, lander.Landing);
        var track = PathData.Default.Track(lander.NaifId);
        Assert.Equal(AstroTime.ToJulianDayTT(site.TouchdownUtc), track.EndJd, 1.0 / 86_400);
        double km = (From(lander, "301", track.EndJd) - site.FromCenterAt(track.EndJd) * AuKm).Length;
        output.WriteLine($"{lander.Name} ends {km * 1000:F0} m from {site.Place}");
        Assert.InRange(km, 0, 1);
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(DateTime.UtcNow, false, false, "", null, null));
        foreach (var utc in new[] { site.TouchdownUtc.AddMinutes(1), m.EndUtc.AddHours(-1) })
            Assert.Equal(MissionState.Landed, session.StateAt(lander, utc));
    }

    /// <summary>The ascent stage's path starts on the ground at the lander's site, at the lift-off.</summary>
    public static void LiftsOffFromTheSite(MissionCraft ascent, LandingSite site, DateTime liftOff, ITestOutputHelper output)
    {
        var track = PathData.Default.Track(ascent.NaifId);
        Assert.Equal(AstroTime.ToJulianDayTT(liftOff), track.StartJd, 1.0 / 86_400);
        double km = (From(ascent, "301", track.StartJd) - site.FromCenterAt(track.StartJd) * AuKm).Length;
        output.WriteLine($"lift-off {km * 1000:F0} m from {site.Place}");
        Assert.InRange(km, 0, 0.1);
    }

    /// <summary>
    /// No craft goes under the Moon's lowest ground (1,727 km from its center), every minute of its path: a blend of two halves on different planes once cut the chord
    /// (the final review of stage 3D part 2, C2). The landings, lift-offs and impacts are on the ground of their sites, well above that.
    /// </summary>
    public static void StaysAboveTheMoon(Mission m, ITestOutputHelper output)
    {
        foreach (var craft in m.Craft)
        {
            var track = PathData.Default.Track(craft.NaifId);
            double least = double.MaxValue, at = 0;
            for (double jd = track.StartJd; jd <= track.EndJd; jd += 1.0 / 1440)
            {
                if (!track.Covers(jd)) continue;
                double km = From(craft, "301", jd).Length;
                if (km < least) (least, at) = (km, jd);
            }
            output.WriteLine($"{craft.Name,-26} at least {least:N1} km from the Moon's center, {AstroTime.FromJulianDayUtc(at):yyyy-MM-dd HH:mm}");
            Assert.True(least >= 1727, $"{craft.Name}: {least:N1} km from the Moon's center at {AstroTime.FromJulianDayUtc(at):yyyy-MM-dd HH:mm} UTC, under the ground");
        }
    }

    /// <summary>How many times a craft goes round the Moon between two times of a report.</summary>
    public static double Turns(MissionCraft craft, DateTime from, DateTime to) =>
        PathData.Default.Track(craft.NaifId).TurnsAround(AstroTime.ToJulianDayTT(from), AstroTime.ToJulianDayTT(to));
}
