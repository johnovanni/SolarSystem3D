using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>A part of a long stay in orbit in the line of the whole path seen from the Sun, kept so that it is not worked out again at each build.</summary>
internal interface IStayPart
{
    /// <summary>The first and last dates of the part: whole stretches of the path.</summary>
    double From { get; }
    double To { get; }

    /// <summary>How many times fewer pieces were made for something in it.</summary>
    int Thinned { get; }

    /// <summary>
    /// The pieces of the part for a build of the line: those before the craft and those after it, and how near the camera is to any that depend on it, as
    /// dashes and those drawn with fewer pieces do (infinite if none does). The line must be built again when the camera has moved by a small part of that,
    /// for them to be looked at again.
    /// </summary>
    /// <param name="jdNow">Where the craft is: the date that the line is built for.</param>
    /// <param name="craft">Where the craft is from the Sun, or null if the path does not cover the date.</param>
    /// <param name="view">The camera, from the Sun.</param>
    (List<PathLines.Point> Past, List<PathLines.Point> Future, double Clearance) Pieces(double jdNow, Vector3d? craft, PathView view);
}

/// <summary>
/// A dashed stretch of a long stay in orbit, as Juno's forecast is at the end of its years at Jupiter. Where the dashes lie depends on the camera, so that is
/// chosen again at each build, as for any dashed path: it takes a few points for each dash. What a dash looks like does not, and far off it can hold several
/// orbits of hundreds of pieces each. So the path is worked out once, and each dash is kept and drawn with fewer pieces where that does not show
/// (<see cref="KeptPieces"/>). Its ends stay, so the gaps are those of a line built from nothing.
/// </summary>
internal sealed class StayDashes : IStayPart
{
    /// <summary>Forget the points that the path itself does not need, such as those at the craft, beyond this many.</summary>
    private const int MostOthers = 50_000;

    /// <summary>Forget the dashes beyond this many. A view holds some hundreds, and a zoom makes others.</summary>
    private const int MostDashes = 5_000;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly double _shortest;
    private readonly bool _fewer;
    private readonly Dictionary<double, PathLines.Point> _path = []; // the points of the whole stretch, as if it were one dash
    private Dictionary<double, PathLines.Point> _known;
    private readonly Dictionary<(double From, double To), KeptPieces> _dashes = [];

    /// <param name="from">The first date of the stretch.</param>
    /// <param name="to">Its last date.</param>
    /// <param name="fewer">Whether dashes are drawn with fewer pieces where that does not show.</param>
    public StayDashes(PathTrack track, double from, double to, Func<string, double, Vector3d> bodyPositionAt, double shortestAu, bool fewer)
    {
        (_track, _bodyPositionAt, _shortest, _fewer, From, To) = (track, bodyPositionAt, shortestAu, fewer, from, to);
        PathLines.DashPieces(track, from, to, bodyPositionAt, _path, shortestAu);
        _known = new(_path);
    }

    public double From { get; }
    public double To { get; }
    public int Thinned { get; private set; }

    public (List<PathLines.Point> Past, List<PathLines.Point> Future, double Clearance) Pieces(double jdNow, Vector3d? craft, PathView view)
    {
        if (_known.Count > _path.Count + MostOthers) _known = new(_path);
        if (_dashes.Count > MostDashes) _dashes.Clear();
        return PathLines.BuildDashes(_track, jdNow, From, To, _bodyPositionAt, view, _known, _shortest, (start, end) => Dash(start, end, view));
    }

    private (IReadOnlyList<PathLines.Point> Pieces, double Away) Dash(PathLines.Point start, PathLines.Point end, PathView view)
    {
        if (!_dashes.TryGetValue((start.Jd, end.Jd), out var dash))
            _dashes[(start.Jd, end.Jd)] = dash = new([.. PathLines.DashPieces(_track, start.Jd, end.Jd, _bodyPositionAt, _known, _shortest)], []);
        if (!_fewer || dash.Pieces.Length <= 2) return (dash.Pieces, double.PositiveInfinity);
        int before = dash.Thinned;
        var drawn = dash.Drawn(view, out double away);
        Thinned += dash.Thinned - before;
        return drawn is null ? (dash.Pieces, double.PositiveInfinity) : (drawn, away);
    }
}
