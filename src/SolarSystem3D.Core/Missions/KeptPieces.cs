using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// Pieces of a line that are worked out once and kept, as pairs of points. Far off they are drawn with fewer pieces where that does not show: every point left
/// out is within <see cref="TolerancePixels"/> of the line drawn, as seen from the camera, in any direction, and so wherever on the screen it is.
/// </summary>
internal class KeptPieces
{
    /// <summary>The most that a point of the kept pieces may be off the fewer pieces drawn for them, in pixels, when they are made.</summary>
    internal const double TolerancePixels = 0.25;

    /// <summary>
    /// The fewer pieces are kept while what is left out could look at most this many times as far off as when they were made: the camera nearer them, or
    /// zoomed in. So nothing left out is more than 0.3 pixels off when the line is built. They are also made again when it could look half as far off, to draw fewer.
    /// </summary>
    private const double MostGrowth = 1.2, LeastGrowth = 0.5;

    private List<PathLines.Point>? _drawn; // the fewer pieces, the camera they were made for, and its distance from the sphere then
    private PathView _drawnFor;
    private double _drawnAway;

    /// <param name="pieces">The pieces, in order of date.</param>
    /// <param name="others">Other points that the sphere around them must hold.</param>
    public KeptPieces(PathLines.Point[] pieces, PathLines.Point[] others)
    {
        Pieces = pieces;
        var points = pieces.Concat(others).Select(p => p.At).ToList();
        var low = new Vector3d(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
        Center = (low + new Vector3d(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z))) / 2;
        Radius = points.Max(p => (p - Center).Length) * (1 + 1e-9);
    }

    public PathLines.Point[] Pieces { get; }

    /// <summary>A sphere that holds every point.</summary>
    public Vector3d Center { get; }
    public double Radius { get; }

    /// <summary>How many times fewer pieces were made.</summary>
    public int Thinned { get; private set; }

    /// <summary>
    /// The fewer pieces for the camera, made again if it has come so much nearer or zoomed in so far since that they could show, or gone so far
    /// that fewer would do; null where the camera is in among the pieces. Also how near the camera is to them.
    /// </summary>
    public List<PathLines.Point>? Drawn(PathView view, out double away)
    {
        away = (view.Eye - Center).Length - Radius;
        if (!(view.PixelsPerRadian > 0) || !(away > 0)) return _drawn = null;
        // How many times as far off on screen something left out could now look as when they were made: as near as the sphere, by the camera's distance.
        if (_drawn is not null && _drawnAway / away * (view.PixelsPerRadian / _drawnFor.PixelsPerRadian) is var growth &&
            growth is >= LeastGrowth and <= MostGrowth)
            return _drawn;
        (_drawn, _drawnFor, _drawnAway) = (Fewer(Pieces, TolerancePixels * away / view.PixelsPerRadian), view, away);
        Thinned++;
        return _drawn;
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
