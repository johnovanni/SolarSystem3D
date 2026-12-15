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
/// again only when the craft has moved enough to show.
/// </summary>
public sealed class MissionLine
{
    /// <summary>A move this small beside the camera's distance is under half a pixel on a 1,500-pixel view.</summary>
    private const double Shows = 3e-4;

    /// <summary>Forget the known points beyond this many. A build uses about 2,000 and adds about 100.</summary>
    private const int MostKnown = 20_000;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private List<Vector3d> _past = [], _future = [];
    private Vector3d _builtAt, _end;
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

    /// <summary>Brings the line up to date. Returns whether <see cref="Past"/>, <see cref="Future"/> or <see cref="FrameBodyId"/> changed.</summary>
    /// <param name="viewDistanceAu">How far the camera is from the craft.</param>
    public bool Update(double jdNow, PathFrame seenFrom, double viewDistanceAu)
    {
        if (!_track.Covers(jdNow))
        {
            if (FrameBodyId is null) return false;
            (FrameBodyId, _past, _future) = (null, [], []);
            return true;
        }

        string frame = seenFrom == PathFrame.Flyby ? _track.CenterIdAt(jdNow) : PathLines.SunId;
        var craft = PathLines.PositionIn(_track, frame, jdNow, _bodyPositionAt);
        double moved = (craft - _builtAt).Length;
        if (frame != FrameBodyId || moved > 0 && !(moved <= Shows * viewDistanceAu))
        {
            if (frame != FrameBodyId || _known.Count > MostKnown) _known.Clear();
            var (from, to) = PathLines.Span(_track, frame, jdNow);
            var (past, future) = PathLines.BuildDated(_track, frame, jdNow, from, to, _bodyPositionAt, _known);
            (_past, _future) = (past.ConvertAll(p => p.At), future.ConvertAll(p => p.At));
            (FrameBodyId, _builtAt, _end) = (frame, craft, craft);
            Builds++;
            return true;
        }
        if (craft == _end) return false;
        _end = craft;
        if (_past.Count > 0) _past[^1] = craft;
        if (_future.Count > 0) _future[0] = craft;
        return true;
    }
}
