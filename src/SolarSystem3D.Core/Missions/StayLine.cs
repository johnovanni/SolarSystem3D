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
/// A kept run is drawn with fewer pieces where that does not show: every point left out is within <see cref="KeptPieces.TolerancePixels"/> of the line drawn, as seen
/// from the camera, in any direction, and so wherever on the screen it is. They are made again before that could grow by a fifth, as the camera comes
/// nearer or zooms in (<see cref="KeptPieces"/>). Seen from the cruise, AUs away, an orbit then takes a dozen pieces or so instead of hundreds.
/// </para>
/// <para>
/// It holds the solid part of a stay. The dashed stretches of one, if any, are <see cref="StayDashes"/>.
/// </para>
/// </summary>
internal sealed class StayLine : IStayPart
{
    /// <summary>The pieces of a run: about 500 a year at Saturn.</summary>
    private const int RunPieces = 256;

    /// <summary>How far the pieces of one run of a tight stay may reach from its first point: MESSENGER's runs would otherwise each sweep half of Mercury's orbit, and the
    /// craft, flying near that orbit before it arrives, would be within all of them, so that every run would be cut again in every picture.</summary>
    internal const double TightRunAu = 0.05;

    /// <summary>Forget the points worked out near the craft beyond this many.</summary>
    private const int MostKnown = 20_000;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly double _shortest;
    private readonly Run[] _runs;
    private readonly Dictionary<double, PathLines.Point> _known = [];

    /// <summary>Some pieces of the stay in order, with what is needed to tell whether a build with the craft would cut them again.</summary>
    private sealed class Run(PathLines.Point[] pieces, PathLines.Point[] middles, double longest) : KeptPieces(pieces, middles)
    {
        public readonly PathLines.Point[] Middles = middles;
        public readonly double First = pieces[0].Jd, Last = pieces[^1].Jd, Longest = longest;
    }

    /// <param name="from">The first date of the stay, or of a solid part of it: the start of a stretch.</param>
    /// <param name="to">The last date of it: the end of a stretch. Every stretch between is solid.</param>
    /// <param name="mostSpreadAu">How far a run may reach from its first point (<see cref="TightRunAu"/>); by count alone if infinite.</param>
    public StayLine(PathTrack track, double from, double to, Func<string, double, Vector3d> bodyPositionAt, double shortestAu, double mostSpreadAu = double.PositiveInfinity)
    {
        (_track, _bodyPositionAt, _shortest, From, To) = (track, bodyPositionAt, shortestAu, from, to);
        var known = new Dictionary<double, PathLines.Point>();
        var (_, pieces, _) = PathLines.BuildDated(track, track.WholeFrameId, double.NegativeInfinity, from, to, bodyPositionAt, new PathView(), known, shortestAu);
        var runs = new List<Run>();
        for (int first = 0, count; first < pieces.Count; first += count)
        {
            count = Math.Min(2 * RunPieces, pieces.Count - first);
            if (!double.IsPositiveInfinity(mostSpreadAu))
                for (int k = 2; k < count; k += 2)
                    if ((pieces[first + k + 1].At - pieces[first].At).Length > mostSpreadAu)
                    {
                        count = k;
                        break;
                    }
            var run = pieces.GetRange(first, count).ToArray();
            var middles = new PathLines.Point[run.Length / 2];
            double longest = 0;
            for (int k = 0; k < middles.Length; k++)
            {
                var (a, b) = (run[2 * k], run[2 * k + 1]);
                // A build always works out the middle of a piece, to decide whether to cut it. If it is not known, the run is always cut again.
                if (!known.TryGetValue(PathLines.MiddleJd(a, b), out middles[k])) (middles[k], longest) = (a, double.PositiveInfinity);
                longest = Math.Max(longest, (middles[k].At - a.At).Length + (b.At - middles[k].At).Length);
            }
            runs.Add(new Run(run, middles, longest));
        }
        _runs = [.. runs];
    }

    public double From { get; }
    public double To { get; }
    public int Thinned => _runs.Sum(r => r.Thinned);

    public (List<PathLines.Point> Past, List<PathLines.Point> Future, double Clearance) Pieces(double jdNow, Vector3d? craft, PathView view, bool fewer)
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
                var (before, after) = PathLines.Refine(_track, _track.WholeFrameId, jdNow, _bodyPositionAt, _known, _shortest, run.Pieces);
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
            if (fewer && run.Drawn(view, out double away) is { } drawn)
            {
                side.AddRange(drawn);
                clearance = Math.Min(clearance, away);
            }
            else side.AddRange(run.Pieces);
        }
        return (past, future, clearance);
    }
}
