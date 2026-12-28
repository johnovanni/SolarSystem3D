using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// The line of a craft in orbit follows its orbits. The owner saw Magellan's as a stick with sharp corners (SS-070): the line begins, is halved and ends at the farthest points of two orbits,
/// all at nearly the same place, and was taken for one short piece.
/// </summary>
public class OrbitShapeTests
{
    private const double AuKm = 149_597_870.7;

    /// <summary>The most that the path may be away from a piece of its line, as a part of its distance from the body: a piece is at most 0.3 of that long, and turns by 1.5 degrees.</summary>
    private const double Off = 0.01;

    /// <summary>Hayabusa2 does not go round Ryugu but hovers over it, and one small move to and fro there (110 m, in 5 hours of 80 days) is not in its line.</summary>
    private const double OffWhileHovering = 0.03;

    /// <summary>Every craft with a long stay in orbit at a planet, the Moon or a small world.</summary>
    public static TheoryData<int> Stayers()
    {
        var data = new TheoryData<int>();
        foreach (int id in MissionCatalog.All.SelectMany(m => m.Craft).Select(c => c.NaifId).Where(PathData.Default.Contains).Distinct())
            if (Stays(PathData.Default.Track(id)).Count > 0) data.Add(id);
        return data;
    }

    private static List<(double Start, double End, string CenterId)> Stays(PathTrack track) => [.. MissionPace.LongStays(track), .. MissionPace.SmallStays(track)];

    [Theory, MemberData(nameof(Stayers))]
    public void TheLineOfACraftInOrbitFollowsItsPath(int naifId)
    {
        var track = PathData.Default.Track(naifId);
        foreach (var stay in Stays(track))
        {
            var far = track.ApoapsesIn((stay.Start, stay.End));
            int step = Math.Max(1, far.Count / 40);
            for (int k = 2; k < far.Count; k += step)
                foreach (double part in new[] { 0.02, 0.2, 0.55 }) // just after the farthest point, on the way in, and low over the body
                {
                    double now = far[k - 1] + part * (far[k] - far[k - 1]);
                    if (track.Covers(now) && track.CenterIdAt(now) == stay.CenterId) AssertFollows(track, stay.CenterId, now);
                }
        }
    }

    [Theory]
    [InlineData("1990-09-15T12:06:00Z")]
    [InlineData("1990-09-15T12:37:07Z")] // the owner's picture
    [InlineData("1990-09-15T13:30:00Z")] // low over Venus: the two straight lines went through it
    public void MagellansLineGoesRoundVenus(string utc)
    {
        double now = AstroTime.ToJulianDayTT(DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.RoundtripKind));
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == "magellan").Main, Sky);
        var line = new MissionLine(craft, null);
        line.Update(now, PathFrame.Flyby, craft.BodyPositionAt("299", now), new PathView(craft.Track.RelativeAt(now) * 3, 1100));

        foreach (var points in new[] { line.Past, line.Future })
            for (int k = 0; k + 1 < points.Count; k += 2)
            {
                Vector3d a = points[k], b = points[k + 1];
                Assert.True(Vector3d.Dot(a.Normalized(), b.Normalized()) > Math.Cos(0.35), "a straight line across more than 20 degrees of the orbit");
            }
        double length = line.Past.Chunk(2).Concat(line.Future.Chunk(2)).Sum(p => (p[1] - p[0]).Length) * AuKm;
        Assert.InRange(length, 110_000, 135_000); // two orbits, of a half axis of 10,400 km each
    }

    /// <summary>Between the ends of each piece of the line the craft's path is beside it.</summary>
    private static void AssertFollows(PathTrack track, string body, double now)
    {
        var (from, to) = PathLines.Span(track, body, now);
        var view = new PathView(track.RelativeAt(now) * 3, 1100);
        var (past, future, _) = PathLines.BuildDated(track, body, now, from, to, Sky.PositionAt, view);
        foreach (var points in new[] { past, future })
            for (int k = 0; k + 1 < points.Count; k += 2)
            {
                Vector3d a = points[k].At, way = points[k + 1].At - a;
                foreach (double part in new[] { 0.25, 0.5, 0.75 })
                {
                    double jd = points[k].Jd + part * (points[k + 1].Jd - points[k].Jd);
                    if (!track.Covers(jd)) continue;
                    var at = PathLines.PositionIn(track, body, jd, Sky.PositionAt);
                    double on = way.LengthSquared > 0 ? Math.Clamp(Vector3d.Dot(at - a, way) / way.LengthSquared, 0, 1) : 0, off = (at - (a + way * on)).Length;
                    Assert.True(off <= (body == "20162173" ? OffWhileHovering : Off) * at.Length, $"at JD {jd:F4} the path is {off * AuKm:F1} km beside its line, {at.Length * AuKm:F0} km from {body} (craft at JD {now:F4})");
                }
            }
    }
}
