using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>Where a spacecraft's path is seen from.</summary>
public enum PathFrame
{
    /// <summary>The whole path, as seen from the Sun.</summary>
    Sun,
    /// <summary>While the craft is in a planet's flyby window (or Earth's, after launch), that window only, as seen from the planet. Otherwise as <see cref="Sun"/>.</summary>
    Flyby,
}

/// <summary>
/// The line of one spacecraft, kept up to date as the clock and the camera move. It always ends exactly at the craft. The rest of it is built
/// again only when the craft has moved enough to show, or when the camera has moved enough to change how long the dashes look.
/// </summary>
public sealed class MissionLine
{
    /// <summary>A move this small beside the camera's distance is under half a pixel on a 1,500-pixel view.</summary>
    private const double Shows = 3e-4;

    /// <summary>
    /// The dashes are chosen again when the camera has moved by this part of its distance from the nearest of them, or when the size of things on
    /// screen has changed by this part. The cuts stay at the same dates, so this moves no dash.
    /// </summary>
    private const double ViewChange = 0.02;

    /// <summary>Forget the known points beyond this many. A build uses about 2,000 and adds about 100.</summary>
    private const int MostKnown = 20_000;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private List<Vector3d> _past = [], _future = [];
    private Vector3d _builtAt, _end;
    private PathView _builtFor;
    private double _clearance;
    private readonly Dictionary<double, PathLines.Point> _known = [];

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public MissionLine(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        _track = track;
        _bodyPositionAt = bodyPositionAt;
    }

    /// <summary>The body the line is drawn around: "10" for the Sun, or the planet being passed. Null while there is no line.</summary>
    public string? FrameBodyId { get; private set; }

    /// <summary>Pairs of points where the craft has been, in AU from the center of <see cref="FrameBodyId"/>.</summary>
    public IReadOnlyList<Vector3d> Past => _past;

    /// <summary>Pairs of points where the craft is going.</summary>
    public IReadOnlyList<Vector3d> Future => _future;

    /// <summary>How many times the line was built.</summary>
    internal int Builds { get; private set; }

    /// <summary>Where the center of <see cref="FrameBodyId"/> is now, from the scene's origin.</summary>
    public Vector3d CenterInScene { get; private set; }

    /// <summary>Points of <see cref="Past"/> or <see cref="Future"/> relative to the scene's origin.</summary>
    public IEnumerable<Vector3d> InScene(IReadOnlyList<Vector3d> points)
    {
        var center = CenterInScene;
        return points.Select(p => center + p);
    }

    /// <summary>Brings the line up to date. Returns whether anything changed: the points, the frame, or <see cref="CenterInScene"/>.</summary>
    /// <param name="origin">What is at the scene's (0,0,0), in AU from the Sun.</param>
    /// <param name="view">The camera, relative to the scene's origin.</param>
    public bool Update(double jdNow, PathFrame seenFrom, Vector3d origin, PathView view)
    {
        if (!_track.Covers(jdNow))
        {
            if (FrameBodyId is null) return false;
            (FrameBodyId, _past, _future) = (null, [], []);
            return true;
        }

        string frame = seenFrom == PathFrame.Flyby ? _track.CenterIdAt(jdNow) : PathLines.SunId;
        var center = (frame == PathLines.SunId ? Vector3d.Zero : _bodyPositionAt(frame, jdNow)) - origin;
        bool changed = center != CenterInScene;
        CenterInScene = center;

        var craft = PathLines.PositionIn(_track, frame, jdNow, _bodyPositionAt);
        view = view with { Eye = view.Eye - center };
        double moved = (craft - _builtAt).Length;
        bool craftShows = moved > 0 && !(moved <= Shows * (craft - view.Eye).Length);
        bool viewChanged = (view.Eye - _builtFor.Eye).Length > ViewChange * _clearance ||
                           Math.Abs(view.PixelsPerRadian - _builtFor.PixelsPerRadian) > ViewChange * _builtFor.PixelsPerRadian;
        if (frame != FrameBodyId || craftShows || viewChanged)
        {
            if (frame != FrameBodyId || _known.Count > MostKnown) _known.Clear();
            var (from, to) = PathLines.Span(_track, frame, jdNow);
            var (past, future, clearance) = PathLines.BuildDated(_track, frame, jdNow, from, to, _bodyPositionAt, view, _known);
            (_past, _future) = (past.ConvertAll(p => p.At), future.ConvertAll(p => p.At));
            (FrameBodyId, _builtAt, _end, _builtFor, _clearance) = (frame, craft, craft, view, clearance);
            Builds++;
            return true;
        }
        if (craft == _end) return changed;
        _end = craft;
        if (_past.Count > 0) _past[^1] = craft;
        if (_future.Count > 0) _future[0] = craft;
        return true;
    }
}
