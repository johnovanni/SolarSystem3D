using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The pieces of a long stay in orbit (Cassini's 13 years at Saturn) in the line of the whole path seen from the Sun. There they are some 66,000 pieces, which
/// each build of the line worked out again whenever the craft had moved enough to show: 300 ms and more a frame while riding along in the cruise, years
/// before the stay. Here they are worked out once, with no craft, and kept in runs of <see cref="RunPieces"/>.
/// <para>
/// A build with the craft cuts wherever one without it does, and more only near the craft: a piece is cut again where it is longer than
/// <see cref="PathLines.SolidStep"/> of its distance from the craft, or where the craft is on it. So a run is kept as it is while the craft is not on it and
/// is farther from every point of it than its longest piece divided by that. Otherwise its pieces are cut again as that build would cut them
/// (<see cref="PathLines.Refine"/>). Either way the pieces are those of a line built from nothing.
/// </para>
/// <para>
/// A kept run is drawn with fewer pieces where that does not show: every point left out is within <see cref="TolerancePixels"/> of the line drawn, as seen
/// from the camera, in any direction, and so wherever on the screen it is. They are made again before that could grow by a fifth, as the camera comes
/// nearer or zooms in (<see cref="MostGrowth"/>). Seen from the cruise, AUs away, an orbit then takes a dozen pieces or so instead of hundreds.
/// </para>
/// </summary>
internal sealed class StayLine
{
    /// <summary>The pieces of a run: about 500 a year at Saturn.</summary>
    private const int RunPieces = 256;

    /// <summary>The most that a point of the kept pieces may be off the fewer pieces drawn for them, in pixels, when they are made.</summary>
    internal const double TolerancePixels = 0.25;

    /// <summary>
    /// The fewer pieces are kept while what is left out could look at most this many times as far off as when they were made: the camera nearer the run, or
    /// zoomed in. So nothing left out is more than 0.3 pixels off when the line is built. They are also made again when it could look half as far off, to draw fewer.
    /// </summary>
    private const double MostGrowth = 1.2, LeastGrowth = 0.5;

    /// <summary>Forget the points worked out near the craft beyond this many.</summary>
    private const int MostKnown = 20_000;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly double _shortest;
    private readonly bool _fewer;
    private readonly Run[] _runs;
    private readonly Dictionary<double, PathLines.Point> _known = [];

    /// <summary>Some pieces of the stay in order, with what is needed to tell whether a build with the craft would cut them again.</summary>
    private sealed class Run(PathLines.Point[] pieces, PathLines.Point[] middles)
    {
        public readonly PathLines.Point[] Pieces = pieces;
        public readonly PathLines.Point[] Middles = middles;
        public readonly double First = pieces[0].Jd, Last = pieces[^1].Jd;
        public Vector3d Center;
        public double Radius, Longest;

        /// <summary>The fewer pieces drawn, the camera they were made for, and its distance from the run then; null if none are made.</summary>
        public List<PathLines.Point>? Drawn;
        public PathView DrawnFor;
        public double DrawnAway;
    }

    /// <param name="from">The first date of the stay: the start of a stretch.</param>
    /// <param name="to">The last date of the stay: the end of a stretch. Every stretch between is solid.</param>
    /// <param name="fewer">Whether kept runs are drawn with fewer pieces where that does not show.</param>
    public StayLine(PathTrack track, double from, double to, Func<string, double, Vector3d> bodyPositionAt, double shortestAu, bool fewer)
    {
        (_track, _bodyPositionAt, _shortest, _fewer, From, To) = (track, bodyPositionAt, shortestAu, fewer, from, to);
        var known = new Dictionary<double, PathLines.Point>();
        var (_, pieces, _) = PathLines.BuildDated(track, PathLines.SunId, double.NegativeInfinity, from, to, bodyPositionAt, new PathView(), known, shortestAu);
        var runs = new List<Run>();
        for (int first = 0; first < pieces.Count; first += 2 * RunPieces)
        {
            var run = pieces.GetRange(first, Math.Min(2 * RunPieces, pieces.Count - first)).ToArray();
            var middles = new PathLines.Point[run.Length / 2];
            double longest = 0;
            for (int k = 0; k < middles.Length; k++)
            {
                var (a, b) = (run[2 * k], run[2 * k + 1]);
                // A build always works out the middle of a piece, to decide whether to cut it. If it is not known, the run is always cut again.
                if (!known.TryGetValue(PathLines.MiddleJd(a, b), out middles[k])) (middles[k], longest) = (a, double.PositiveInfinity);
                longest = Math.Max(longest, (middles[k].At - a.At).Length + (b.At - middles[k].At).Length);
            }
            var points = run.Concat(middles).Select(p => p.At).ToList();
            var low = new Vector3d(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
            var center = (low + new Vector3d(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z))) / 2;
            runs.Add(new Run(run, middles) { Center = center, Radius = points.Max(p => (p - center).Length) * (1 + 1e-9), Longest = longest });
        }
        _runs = [.. runs];
    }

    /// <summary>The first and last dates of the stay.</summary>
    public double From { get; }
    public double To { get; }

    /// <summary>How many times fewer pieces were made for a run.</summary>
    internal int Thinned { get; private set; }

    /// <summary>
    /// The pieces of the stay for a build of the line: those before the craft and those after it, and how near the camera is to any run drawn with fewer
    /// pieces (infinite if none is). The line must be built again when the camera has moved by a small part of that, for them to be looked at again.
    /// </summary>
    /// <param name="jdNow">Where the craft is: the date that the line is built for.</param>
    /// <param name="craft">Where the craft is from the Sun, or null if the path does not cover the date.</param>
    /// <param name="view">The camera, from the Sun.</param>
    public (List<PathLines.Point> Past, List<PathLines.Point> Future, double Clearance) Pieces(double jdNow, Vector3d? craft, PathView view)
    {
        var (past, future, clearance) = (new List<PathLines.Point>(), new List<PathLines.Point>(), double.PositiveInfinity);
        foreach (var run in _runs)
        {
            bool on = run.First <= jdNow && jdNow <= run.Last;
            if (craft is { } c && (on || (c - run.Center).Length - run.Radius <= run.Longest / PathLines.SolidStep * (1 + 1e-6)))
            {
                if (_known.Count > MostKnown) _known.Clear();
                for (int k = 0; k < run.Middles.Length; k++)
                    foreach (var p in new[] { run.Pieces[2 * k], run.Middles[k], run.Pieces[2 * k + 1] })
                        _known.TryAdd(p.Jd, p);
                var (before, after) = PathLines.Refine(_track, PathLines.SunId, jdNow, _bodyPositionAt, _known, _shortest, run.Pieces);
                past.AddRange(before);
                future.AddRange(after);
                continue;
            }
            if (on) // no craft: each piece is in the past or the future by its end, as in a build
            {
                for (int k = 0; k + 1 < run.Pieces.Length; k += 2)
                    (run.Pieces[k + 1].Jd <= jdNow ? past : future).AddRange([run.Pieces[k], run.Pieces[k + 1]]);
                continue;
            }
            var side = run.Last <= jdNow ? past : future;
            if (Drawn(run, view, out double away) is { } drawn)
            {
                side.AddRange(drawn);
                clearance = Math.Min(clearance, away);
            }
            else side.AddRange(run.Pieces);
        }
        return (past, future, clearance);
    }

    /// <summary>
    /// The fewer pieces of a run for the camera, made again if it has come so much nearer or zoomed in so far since that they could show, or gone so far
    /// that fewer would do; null where the camera is in among the pieces, or if there are to be none. Also how near the camera is to the run.
    /// </summary>
    private List<PathLines.Point>? Drawn(Run run, PathView view, out double away)
    {
        away = (view.Eye - run.Center).Length - run.Radius;
        if (!_fewer || !(view.PixelsPerRadian > 0) || !(away > 0)) return run.Drawn = null;
        // How many times as far off on screen something left out could now look as when they were made: as near as the run, by the camera's distance.
        if (run.Drawn is not null && run.DrawnAway / away * (view.PixelsPerRadian / run.DrawnFor.PixelsPerRadian) is var growth &&
            growth is >= LeastGrowth and <= MostGrowth)
            return run.Drawn;
        (run.Drawn, run.DrawnFor, run.DrawnAway) = (Fewer(run.Pieces, TolerancePixels * away / view.PixelsPerRadian), view, away);
        Thinned++;
        return run.Drawn;
    }

    /// <summary>
    /// Fewer pieces for pieces that join end to end, from the same points: every point left out is within <paramref name="most"/> (in AU) of the piece drawn
    /// in its place, and so is every point of the pieces left out. (Douglas and Peucker's way, in space.) Where two pieces do not join, both ends stay.
    /// </summary>
    internal static List<PathLines.Point> Fewer(IReadOnlyList<PathLines.Point> pieces, double most)
    {
        var drawn = new List<PathLines.Point>();
        var stack = new Stack<(int From, int To)>();
        int count = pieces.Count / 2;
        for (int first = 0; first < count;)
        {
            int last = first + 1;
            while (last < count && pieces[2 * last].Jd == pieces[2 * last - 1].Jd) last++;
            // The points of the pieces first..last-1: the start of each, and the end of the last.
            PathLines.Point Vertex(int k) => k < last ? pieces[2 * k] : pieces[2 * last - 1];
            var keep = new bool[last - first + 1];
            keep[0] = keep[^1] = true;
            stack.Push((first, last));
            while (stack.Count > 0)
            {
                var (from, to) = stack.Pop();
                Vector3d a = Vertex(from).At, b = Vertex(to).At;
                int farthest = -1;
                double worst = most;
                for (int k = from + 1; k < to; k++)
                {
                    double off = Off(Vertex(k).At, a, b);
                    if (off > worst) (worst, farthest) = (off, k);
                }
                if (farthest < 0) continue;
                keep[farthest - first] = true;
                stack.Push((from, farthest));
                stack.Push((farthest, to));
            }
            int previous = first;
            for (int k = first + 1; k <= last; k++)
            {
                if (!keep[k - first]) continue;
                drawn.Add(Vertex(previous));
                drawn.Add(Vertex(k));
                previous = k;
            }
            first = last;
        }
        return drawn;
    }

    /// <summary>How far a point is from the piece between two others.</summary>
    private static double Off(Vector3d p, Vector3d a, Vector3d b)
    {
        Vector3d along = b - a;
        double t = along.LengthSquared > 0 ? Math.Clamp(Vector3d.Dot(p - a, along) / along.LengthSquared, 0, 1) : 0;
        return (a + along * t - p).Length;
    }
}
