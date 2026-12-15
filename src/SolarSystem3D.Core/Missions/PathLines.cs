using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// Turns a track into pieces of line to draw. Each stretch of the track is halved again and again until a piece is short enough. The cuts
/// therefore stay at the same dates while the craft moves, so dashes far from it stand still.
/// <para>
/// A piece is short enough when it is small beside its distance from the craft, from the frame's center and from the body being passed, and
/// when the path hardly turns along it. Dashes follow the same rule, so they show at any zoom: from 2,000 km to 200 AU, a dashed line near
/// what the camera looks at never passes for a solid one.
/// </para>
/// </summary>
public static class PathLines
{
    /// <summary>The Sun's Horizons id: the frame for the whole path.</summary>
    public const string SunId = "10";

    private const double AuKm = 149_597_870.7;

    /// <summary>The most a solid piece's length may be, as a part of its distance from what it is near.</summary>
    private const double SolidStep = 0.3;

    /// <summary>The same for a dash together with its gap: beside the distance from the craft, and from the frame's center.</summary>
    private const double DashStepFromCraft = 0.5, DashStepFromCenter = 0.3;

    /// <summary>A dashed stretch has at least this many dashes, however short it is.</summary>
    private const int FewestDashes = 8;

    /// <summary>Pieces are not cut shorter than this. The craft's marker covers it, as the camera stays 2,000 km away.</summary>
    private const double ShortestAu = 10 / AuKm;

    /// <summary>The most the path may turn between the two halves of a piece: 0.75 degrees.</summary>
    private static readonly double MaxTurnTangent = Math.Tan(0.75 * Math.PI / 180);

    /// <summary>A point of the line, its date (TT Julian date), and its distance from the frame's center or the body being passed, whichever is nearer.</summary>
    internal readonly record struct Point(double Jd, Vector3d At, double FromCenter);

    /// <summary>
    /// Line pieces for drawing, in AU relative to the frame's center: pairs of points, in order of date. The past ends exactly at the craft
    /// and the future starts there. Tracked stretches are unbroken. The others are dashed, with gaps as long as the dashes, and with a gap
    /// where the label changes. The dash that the craft is on reaches it from both sides.
    /// </summary>
    /// <param name="frameBodyId">"10" draws the path as seen from the Sun. A planet's id draws only the pieces centered on that planet, as seen from it.</param>
    /// <param name="jdNow">Where the craft is. If that is outside the dates drawn, the line is all future or all past.</param>
    /// <param name="jdFrom">The first date to draw; the line starts with the track if that is later. See <see cref="Span"/>.</param>
    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date. Not asked for the Sun.</param>
    public static (IReadOnlyList<Vector3d> Past, IReadOnlyList<Vector3d> Future) Build(
        PathTrack track, string frameBodyId, double jdNow, double jdFrom, double jdTo, Func<string, double, Vector3d> bodyPositionAt)
    {
        var (past, future) = BuildDated(track, frameBodyId, jdNow, jdFrom, jdTo, bodyPositionAt);
        return (past.ConvertAll(p => p.At), future.ConvertAll(p => p.At));
    }

    /// <summary>The dates to draw in a frame: the whole track for the Sun, or the planet's flyby window that holds the date (none: an empty span).</summary>
    public static (double From, double To) Span(PathTrack track, string frameBodyId, double jdNow)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (frameBodyId == SunId) return (track.StartJd, track.EndJd);
        foreach (var s in track.Stretches)
            if (s.CenterId == frameBodyId && s.Start <= jdNow && jdNow <= s.End) return (s.Start, s.End);
        return (jdNow, jdNow);
    }

    /// <summary>Where the track is at a date, from the frame's center. The track must cover the date.</summary>
    internal static Vector3d PositionIn(PathTrack track, string frameBodyId, double jd, Func<string, double, Vector3d> bodyPositionAt)
    {
        if (frameBodyId != SunId && track.CenterIdAt(jd) == frameBodyId) return track.RelativeAt(jd);
        var fromSun = track.HeliocentricAt(jd, id => bodyPositionAt(id, jd));
        return frameBodyId == SunId ? fromSun : fromSun - bodyPositionAt(frameBodyId, jd);
    }

    /// <param name="known">
    /// Points already worked out for this track and frame, by date; new ones are added. The cuts fall on the same dates each time, so building
    /// again with it is several times quicker.
    /// </param>
    internal static (List<Point> Past, List<Point> Future) BuildDated(PathTrack track, string frameBodyId, double jdNow, double jdFrom, double jdTo,
        Func<string, double, Vector3d> bodyPositionAt, Dictionary<double, Point>? known = null)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(frameBodyId);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        var builder = new Builder(track, frameBodyId, jdNow, bodyPositionAt, known ?? []);
        foreach (var (start, end, label, center) in track.Stretches)
        {
            double from = Math.Max(start, jdFrom), to = Math.Min(end, jdTo);
            if (from < to && (frameBodyId == SunId || center == frameBodyId)) builder.Add(from, to, label.IsSolid());
        }
        return (builder.Past, builder.Future);
    }

    private sealed class Builder
    {
        private readonly PathTrack _track;
        private readonly string _frame;
        private readonly double _now;
        private readonly Func<string, double, Vector3d> _bodies;
        private readonly Dictionary<double, Point> _known;
        private readonly Point? _craft;

        public Builder(PathTrack track, string frame, double now, Func<string, double, Vector3d> bodies, Dictionary<double, Point> known)
        {
            (_track, _frame, _now, _bodies, _known) = (track, frame, now, bodies, known);
            if (track.Covers(now)) _craft = At(now);
        }

        public List<Point> Past { get; } = [];
        public List<Point> Future { get; } = [];

        public void Add(double from, double to, bool solid) => Cut(At(from), At(to), solid ? double.PositiveInfinity : (to - from) / FewestDashes);

        private Point At(double jd)
        {
            if (_known.TryGetValue(jd, out var point)) return point;
            var at = PositionIn(_track, _frame, jd, _bodies);
            double fromCenter = at.Length;
            if (_frame == SunId && _track.CenterIdAt(jd) != SunId) fromCenter = Math.Min(fromCenter, _track.RelativeAt(jd).Length);
            return _known[jd] = new Point(jd, at, fromCenter);
        }

        /// <summary>Draws from <paramref name="a"/> to <paramref name="b"/> as one piece, or one dash with half a gap on each side, or cuts it in two.</summary>
        /// <param name="longestDays">The longest a dash with its gap may be, in days. Infinite for a solid line.</param>
        private void Cut(Point a, Point b, double longestDays)
        {
            var middle = At(a.Jd + (b.Jd - a.Jd) / 2);
            bool solid = double.IsPositiveInfinity(longestDays);
            bool hasCraft = _craft is not null && a.Jd <= _now && _now <= b.Jd;
            double length = (middle.At - a.At).Length + (b.At - middle.At).Length;
            if (length > ShortestAu && a.Jd < middle.Jd && middle.Jd < b.Jd)
            {
                if (hasCraft || length > Math.Min(Longest(a, solid), Math.Min(Longest(middle, solid), Longest(b, solid))) ||
                    (solid ? Turns(a, middle, b) : b.Jd - a.Jd > longestDays))
                {
                    Cut(a, middle, longestDays);
                    Cut(middle, b, longestDays);
                    return;
                }
            }

            if (hasCraft)
            {
                Draw(Past, a, _craft!.Value);
                Draw(Future, _craft.Value, b);
            }
            else if (solid) Draw(Side(b), a, b);
            else
            {
                double quarter = (b.Jd - a.Jd) / 4;
                Dash(At(a.Jd + quarter), At(b.Jd - quarter), Side(b));
            }
        }

        private void Dash(Point a, Point b, List<Point> side)
        {
            var middle = At(a.Jd + (b.Jd - a.Jd) / 2);
            if ((b.At - a.At).Length > ShortestAu && Turns(a, middle, b))
            {
                Dash(a, middle, side);
                Dash(middle, b, side);
            }
            else Draw(side, a, b);
        }

        private List<Point> Side(Point end) => end.Jd <= _now ? Past : Future;

        private static void Draw(List<Point> side, Point a, Point b)
        {
            if (a.Jd == b.Jd) return;
            side.Add(a);
            side.Add(b);
        }

        /// <summary>The longest a piece here may be, for its distance from what the camera may be close to: the craft, the frame's center, the body being passed.</summary>
        private double Longest(Point p, bool solid)
        {
            double fromCraft = _craft is { } craft ? (p.At - craft.At).Length : double.PositiveInfinity;
            return solid ? SolidStep * Math.Min(fromCraft, p.FromCenter) : Math.Min(DashStepFromCraft * fromCraft, DashStepFromCenter * p.FromCenter);
        }

        private static bool Turns(Point a, Point middle, Point b)
        {
            Vector3d first = middle.At - a.At, second = b.At - middle.At;
            return !(Vector3d.Cross(first, second).Length <= MaxTurnTangent * Vector3d.Dot(first, second));
        }
    }
}
