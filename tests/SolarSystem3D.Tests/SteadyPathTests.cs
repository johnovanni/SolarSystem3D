using AstroCore.Astronomy;
using SolarSystem3D.Core;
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
    [InlineData("grail")]
    [InlineData("chandrayaan3")]
    [InlineData("change3")]
    [InlineData("change4")]
    [InlineData("change5")]
    [InlineData("change6")]
    public void DoesNotSwingFromSideToSide(string id)
    {
        var track = PathData.Default.Track(MissionCatalog.All.Single(m => m.Id == id).Main.NaifId);
        var (swing, at) = MostSwing(track, track.StartJd, track.EndJd);
        output.WriteLine($"{1000 * swing:F1} m/s at {TerrestrialTime.ToUtc(at):yyyy-MM-dd HH:mm:ss} UTC");
        Assert.InRange(swing, 0, 0.05);
    }

    /// <summary>
    /// A small engine burn on the way does not move a craft to one side at once. The reports print a place at its start and one at its end, rounded and sometimes read
    /// otherwise, and Apollo 13 once went 520 to 680 km aside in 4 to 34 seconds, at three of its burns (SS-035).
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
    public void ApolloDoesNotStepAsideAtABurn(string id)
    {
        var track = PathData.Default.Track(MissionCatalog.All.Single(m => m.Id == id).Main.NaifId);
        var (swing, at) = MostSwing(track, track.StartJd, track.EndJd);
        output.WriteLine($"{1000 * swing:F1} m/s at {TerrestrialTime.ToUtc(at):yyyy-MM-dd HH:mm:ss} UTC");
        Assert.InRange(swing, 0, 0.05);
    }

    /// <summary>
    /// The same for every craft of every mission, all along its path (the owner, 2026-12-23: "Please check all the missions for this issue"). A swing is a push that neither the Sun, the planets nor
    /// their big moons give, and that is gone again four minutes later: an engine burn, a landing or a close pass of a moon is not one. Cassini had 19, up to 188 km (SS-036).
    /// </summary>
    [Fact]
    public void NoCraftOfAnyMissionSwingsToOneSideAndBack()
    {
        const double apart = 240 * Second, half = 10 * Second;
        var found = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(EveryCraft(), craft =>
        {
            var (mission, name, track) = craft;
            var spans = SameCenter(track);
            Vector3d Speed(double q) => (track.RelativeAt(q + half) - track.RelativeAt(q - half)) * (AuKm / 20);
            double last = 0;
            // A path is stored as curves, and a jump needs very short ones: so nine places on every curve find it, however long the flight.
            foreach (double jd in track.Pieces.SelectMany(p => Enumerable.Range(0, 9).Select(k => p.Start + k * (p.End - p.Start) / 8)))
            {
                if (jd - last < apart || !spans.Any(s => s.From < jd - apart - 2 * half && jd + apart + 2 * half < s.To)) continue;
                Vector3d before = Speed(jd - apart), now = Speed(jd), after = Speed(jd + apart);
                double least = Math.Max(0.005, now.Length * HalfADegree); // 5 m/s for the 20 seconds is 100 m
                if ((now - (before + after) * 0.5).Length < least) continue;
                // what is left of the change of speed before and after it when gravity is taken off: alike for a burn, opposite for a swing
                double Swing(bool whole)
                {
                    Vector3d aside = now - before - Pull.Over(track, jd - apart, jd, whole), back = after - now - Pull.Over(track, jd, jd + apart, whole);
                    double size = Math.Min(aside.Length, back.Length);
                    return size < least || whole && (aside + back).Length > size / 2 ? 0 : size;
                }
                if (Swing(false) == 0) continue; // first by the pull of the body it flies around alone, which is quick
                double swing = Swing(true);
                if (swing == 0) continue;
                last = jd;
                found.Add($"{mission} {name}: {1000 * swing:F0} m/s at {TerrestrialTime.ToUtc(jd):yyyy-MM-dd HH:mm:ss} UTC");
            }
        });
        Assert.True(found.IsEmpty, string.Join("\n", found.Order()));
    }

    /// <summary>
    /// Where one part of a path gives way to the next, the craft flies on: no step, and no corner of over a degree that gravity does not make. Only the burns and landings listed here are at a join, and real:
    /// Chandrayaan-3's two burns for home, Philae's first touchdown, Pathfinder's parachute, where its measured descent ends, the five largest burns that changed the Vikings' orbits at Mars,
    /// and the Vegas' turn away from their landers two days before Venus.
    /// </summary>
    [Fact]
    public void NoCraftTurnsACornerWhereTwoPartsOfItsPathMeet()
    {
        string[] real = ["chandrayaan3 Module 2023-10-09", "chandrayaan3 Module 2023-10-13", "rosetta Philae 2014-11-12", "pathfinder Mars Pathfinder 1997-07-04",
            "viking-1 Viking 1 1976-07-09", "viking-1 Viking 1 1977-01-22", "viking-2 Viking 2 1976-09-30", "viking-2 Viking 2 1976-12-20", "viking-2 Viking 2 1977-10-23",
            "vega-1 Vega 1 1985-06-09", "vega-2 Vega 2 1985-06-13"];
        var found = new List<string>();
        foreach (var (mission, name, track) in EveryCraft())
            foreach (var (from, to, center) in SameCenter(track))
                foreach (var join in track.Stretches.Skip(1).Select(s => s.Start).Where(j => from < j - 40 * Second && j + 40 * Second < to))
                {
                    // the place and speed at the join, carried on from three places on each side
                    (Vector3d Place, Vector3d Speed) Side(double way)
                    {
                        Vector3d At(int k) => track.RelativeAt(join + way * k * 10 * Second) * AuKm;
                        Vector3d a = At(1), b = At(2), c = At(3);
                        return (a * 3 - b * 3 + c, (a * -5 + b * 8 - c * 3) * (1 / (20 * way)));
                    }
                    var ((p, v), (q, w)) = (Side(-1), Side(1));
                    if (w.Length < 0.01) continue; // hovering by an asteroid
                    if ((q - p).Length < 1 && (w - v).Length < 2 * HalfADegree * w.Length) continue;
                    string where = $"{mission} {name} {TerrestrialTime.ToUtc(join):yyyy-MM-dd}";
                    if (!real.Contains(where)) found.Add($"{where} {TerrestrialTime.ToUtc(join):HH:mm:ss} UTC: {(q - p).Length:F1} km, {1000 * (w - v).Length:F0} m/s of {w.Length:F2} km/s");
                }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    private const double HalfADegree = Math.PI / 360;

    private static List<(string Mission, string Name, PathTrack Track)> EveryCraft() =>
        MissionCatalog.All.SelectMany(m => m.Craft.Select(c => (m.Id, c.Name, PathData.Default.Track(c.NaifId)))).ToList();

    /// <summary>The spans that a path is stored from one body, whatever their labels.</summary>
    private static List<(double From, double To, string Center)> SameCenter(PathTrack track)
    {
        var spans = new List<(double From, double To, string Center)>();
        foreach (var s in track.Stretches)
            if (spans.Count > 0 && spans[^1].Center == s.CenterId && s.Start - spans[^1].To < Second / 2) spans[^1] = (spans[^1].From, s.End, s.CenterId);
            else spans.Add((s.Start, s.End, s.CenterId));
        return spans;
    }

    /// <summary>The pull of the Sun, the planets and the big moons on a craft, as seen from the body its path is stored from. Masses times G in km3/s2 (JPL, DE440 and the satellite ephemerides).</summary>
    private static class Pull
    {
        private static readonly (string Id, double Gm)[] Bodies =
        [
            ("10", 132_712_440_041.28), ("199", 22_031.87), ("299", 324_858.59), ("399", 398_600.44), ("301", 4_902.80), ("499", 42_828.37), ("599", 126_686_531.9), ("501", 5_959.92), ("502", 3_202.74),
            ("503", 9_887.83), ("504", 7_179.28), ("699", 37_931_206.2), ("606", 8_978.14), ("799", 5_793_951.3), ("899", 6_835_099.97), ("801", 1_428.5), ("20000001", 62.63), ("20000004", 17.29),
        ];

        private static Vector3d Body(string id, double jd) => id == "10" ? default : SmallWorldReference.Sky.PositionAt(id, jd) * AuKm;

        private static Vector3d At(string center, Vector3d craft, double jd, bool whole)
        {
            if (!whole) return craft * (-Bodies.FirstOrDefault(b => b.Id == center).Gm / Math.Pow(craft.Length, 3));
            Vector3d from = Body(center, jd), sum = default;
            foreach (var (id, gm) in Bodies)
            {
                Vector3d body = Body(id, jd) - from, to = craft - body;
                sum -= to * (gm / Math.Pow(to.Length, 3));
                if (id != center) sum -= body * (gm / Math.Pow(body.Length, 3));
            }
            return sum;
        }

        /// <summary>The change of speed it makes from one moment to another, km/s (Simpson's rule): of all of them, or only of the body the path is stored from.</summary>
        public static Vector3d Over(PathTrack track, double from, double to, bool whole)
        {
            const int n = 12;
            double step = (to - from) / n;
            string center = track.CenterIdAt((from + to) / 2);
            Vector3d sum = default;
            for (int k = 0; k <= n; k++)
                sum += At(center, track.RelativeAt(from + k * step) * AuKm, from + k * step, whole) * ((k is 0 or n ? 1 : k % 2 == 1 ? 4 : 2) * step / 3 / Second);
            return sum;
        }
    }
}
