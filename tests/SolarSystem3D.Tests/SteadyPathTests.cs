using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// A craft between Earth and the Moon does not swing to one side and back. NASA's files of Artemis I and II do, for some 25 minutes at a time where one navigation
/// solution gives way to the next, and the app once drew Artemis II's worst one as a zigzag 818 km wide (SS-034).
/// </summary>
public class SteadyPathTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Second = 1 / 86400.0;

    /// <summary>
    /// The speed at a moment lies between the speeds four minutes before and after. An engine burn takes the craft from the one to the other; a swing leaves both
    /// and comes back. What an orbit's own turning adds is allowed for, and so is LEAST. Closer in than 20,000 km from Earth's center or 4,000 km from the Moon's the turning is too fast to tell.
    /// </summary>
    internal static (double KmPerSecond, double Jd) MostSwing(PathTrack track, double fromJd, double toJd)
    {
        const double apart = 240 * Second, half = 10 * Second;
        double most = 0, at = fromJd;
        for (double jd = fromJd + apart + half; jd < toJd - apart - half; jd += 20 * Second)
        {
            string center = track.CenterIdAt(jd);
            if (center is not ("399" or "301") || track.CenterIdAt(jd - apart - half) != center || track.CenterIdAt(jd + apart + half) != center) continue;
            double km = track.RelativeAt(jd).Length * AuKm;
            if (km < (center == "399" ? 20_000 : 4_000)) continue;
            Vector3d Speed(double q) => (track.RelativeAt(q + half) - track.RelativeAt(q - half)) * (AuKm / 20);
            Vector3d before = Speed(jd - apart), after = Speed(jd + apart), now = Speed(jd), change = after - before;
            double along = change.LengthSquared == 0 ? 0 : Math.Clamp(Vector3d.Dot(now - before, change) / change.LengthSquared, 0, 1);
            double turn = now.Length / km * 240, swing = (now - (before + change * along)).Length - now.Length * turn * turn;
            if (swing > most) (most, at) = (swing, jd);
        }
        return (most, at);
    }

    [Theory]
    [InlineData("artemis1")]
    [InlineData("artemis2")]
    public void OrionDoesNotSwingFromSideToSide(string id)
    {
        var track = PathData.Default.Track(MissionCatalog.All.Single(m => m.Id == id).Main.NaifId);
        var (swing, at) = MostSwing(track, track.StartJd, track.EndJd);
        output.WriteLine($"{1000 * swing:F1} m/s at {LandingSite.UtcOf(at):yyyy-MM-dd HH:mm:ss} UTC");
        Assert.InRange(swing, 0, 0.05);
    }
}
