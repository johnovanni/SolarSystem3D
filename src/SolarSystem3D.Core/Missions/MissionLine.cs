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
/// <para>
/// When the craft has landed, or is in an orbit that is not drawn, the path flown so far stays.
/// </para>
/// <para>
/// Seen from the planet that it lands on, the way down is drawn over the turning ground, from where the <see cref="LandingView"/> begins: each place of
/// the path is above the ground that it was above at its time. So the line ends at the landing place at any date, while the craft comes down and while
/// the planet turns afterwards. Drawn as it was among the stars, it would run some 100 km past the landing place, as that is still on its way.
/// </para>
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
    private readonly LandingView? _landing;
    private readonly double _endJd = double.PositiveInfinity;
    private Matrix3d? _ground; // the axes that the points are in, if they turn with a planet
    private double _groundJd;
    private Part _part;

    /// <summary>Where on its path the craft is.</summary>
    private enum Part { Flying, InOrbit, Landed }

    /// <param name="landing">The landing of this craft, or null if it does not land.</param>
    public MissionLine(Spacecraft craft, LandingView? landing) : this(craft.Track, craft.BodyPositionAt) => (_landing, _endJd) = (landing, craft.EndJd);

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

    /// <summary>
    /// Pairs of points where the craft has been, in AU from the center of <see cref="FrameBodyId"/>. Around a planet that the craft lands on they are in axes
    /// that turn with it: <see cref="InScene"/> turns them.
    /// </summary>
    public IReadOnlyList<Vector3d> Past => _past;

    /// <summary>Pairs of points where the craft is going.</summary>
    public IReadOnlyList<Vector3d> Future => _future;

    /// <summary>Whether the line is drawn over the turning ground of the planet that the craft lands on: from where the <see cref="LandingView"/> begins.</summary>
    public bool TurnsWithTheGround => _ground is not null && _groundJd >= _landing!.FromJd;

    /// <summary>How many times the line was built.</summary>
    internal int Builds { get; private set; }

    /// <summary>The first and last dates drawn, as TT Julian dates, since the last build. The paths of the other craft are drawn for the same dates.</summary>
    public (double From, double To) Span { get; private set; }

    /// <summary>Where the center of <see cref="FrameBodyId"/> is now, from the scene's origin.</summary>
    public Vector3d CenterInScene { get; private set; }

    /// <summary>
    /// Around the planet that the craft lands on, where a place of a date is put so that it is above the ground it was above at its time, in the axes of
    /// <see cref="Ground"/>; null otherwise. The paths of the other craft are drawn the same way, over the same ground.
    /// </summary>
    public Func<double, Vector3d, Vector3d>? Placed { get; private set; }

    /// <summary>The axes that <see cref="Past"/> and <see cref="Future"/> are in, as a matrix to the ecliptic, while they turn with a planet; null otherwise.</summary>
    public Matrix3d? Ground => _ground;

    /// <summary>Points of <see cref="Past"/> or <see cref="Future"/> relative to the scene's origin.</summary>
    public IEnumerable<Vector3d> InScene(IReadOnlyList<Vector3d> points)
    {
        var center = CenterInScene;
        return _ground is { } ground ? points.Select(p => center + ground * p) : points.Select(p => center + p);
    }

    /// <summary>Brings the line up to date. Returns whether anything changed: the points, the frame, <see cref="CenterInScene"/>, or how far a planet has turned.</summary>
    /// <param name="origin">What is at the scene's (0,0,0), in AU from the Sun.</param>
    /// <param name="view">The camera, relative to the scene's origin.</param>
    public bool Update(double jdNow, PathFrame seenFrom, Vector3d origin, PathView view)
    {
        var part = _landing is not null && jdNow >= _landing.LandedJd && jdNow <= _endJd ? Part.Landed : _track.IsInGap(jdNow) ? Part.InOrbit : Part.Flying;
        if (part == Part.Flying && !_track.Covers(jdNow))
        {
            if (FrameBodyId is null) return false;
            (FrameBodyId, _past, _future, _ground, Placed) = (null, [], [], null, null);
            return true;
        }

        // Where the line ends: at the craft, at the landing place, or where the craft went into orbit.
        string near = part switch { Part.Landed => _landing!.BodyId, Part.InOrbit => _track.GapCenterIdAt(jdNow), _ => _track.CenterIdAt(jdNow) };
        double end = part switch { Part.Landed => _landing!.LandedJd, Part.InOrbit => PathLines.Span(_track, near, jdNow).To, _ => jdNow };
        string frame = seenFrom == PathFrame.Flyby ? near : PathLines.SunId;
        var center = (frame == PathLines.SunId ? Vector3d.Zero : _bodyPositionAt(frame, jdNow)) - origin;
        bool changed = center != CenterInScene;
        CenterInScene = center;

        var craft = PathLines.PositionIn(_track, frame, end, _bodyPositionAt);
        view = view with { Eye = view.Eye - center };
        Func<double, Vector3d, Vector3d>? placed = null;
        if (_landing is not null && frame == _landing.BodyId)
        {
            placed = (jd, p) => _landing.GroundAt(jd).Transpose() * p;
            craft = placed(end, craft);
            changed |= _ground is null || jdNow != _groundJd;
            (_ground, _groundJd) = (_landing.GroundAt(jdNow), jdNow);
            view = view with { Eye = _ground.Value.Transpose() * view.Eye };
        }
        else _ground = null;
        Placed = placed;
        double moved = (craft - _builtAt).Length;
        bool craftShows = moved > 0 && !(moved <= Shows * (craft - view.Eye).Length);
        bool viewChanged = (view.Eye - _builtFor.Eye).Length > ViewChange * _clearance ||
                           Math.Abs(view.PixelsPerRadian - _builtFor.PixelsPerRadian) > ViewChange * _builtFor.PixelsPerRadian;
        if (frame != FrameBodyId || part != _part || craftShows || viewChanged)
        {
            if (frame != FrameBodyId || _known.Count > MostKnown) _known.Clear();
            var (from, to) = PathLines.Span(_track, frame, part == Part.InOrbit ? jdNow : end);
            if (part == Part.Landed) to = end; // the file can end a millisecond later
            var (past, future, clearance) = PathLines.BuildDated(_track, frame, end, from, to, _bodyPositionAt, view, _known,
                _landing is null ? PathLines.ShortestAu : PathLines.ShortestToTheGroundAu, placed);
            (_past, _future) = (past.ConvertAll(p => p.At), future.ConvertAll(p => p.At));
            (FrameBodyId, _part, _builtAt, _end, _builtFor, _clearance, Span) = (frame, part, craft, craft, view, clearance, (from, to));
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

/// <summary>
/// The path of a mission's craft that the view does not follow, such as Huygens while the view rides with Cassini: thin and plain, with no part brighter than
/// another, as seen from where the followed craft's line is, over the same dates. Built again only when those change, or when the camera has moved enough to
/// change how long its dashes look. Nothing is drawn before the craft's own path starts, while another craft carries it.
/// <para>
/// While the followed craft's line is drawn over the turning ground of the planet it lands on, so is this one, in the same way (as Cassini's while the view
/// rides with Huygens on Titan): otherwise it would sweep across the view as the planet turns, and not meet the other line where the craft parted.
/// </para>
/// </summary>
public sealed class PlainLine
{
    /// <summary>As for <see cref="MissionLine"/>.</summary>
    private const double ViewChange = 0.02;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly Dictionary<double, PathLines.Point> _known = [];
    private List<Vector3d> _points = [];
    private (string? Frame, double From, double To, bool Placed) _builtFor;
    private PathView _view;
    private double _clearance;
    private Matrix3d? _ground;
    private double _groundJd;

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public PlainLine(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        (_track, _bodyPositionAt) = (track, bodyPositionAt);
    }

    /// <summary>Pairs of points in AU from the center of the frame's body; in the axes of the ground while it is drawn over the turning ground.</summary>
    public IReadOnlyList<Vector3d> Points => _points;

    /// <summary>The points of <see cref="Points"/> relative to the scene's origin.</summary>
    public IEnumerable<Vector3d> InScene
    {
        get
        {
            var center = CenterInScene;
            return _ground is { } ground ? _points.Select(p => center + ground * p) : _points.Select(p => center + p);
        }
    }

    /// <summary>Where the center of the frame's body is now, from the scene's origin.</summary>
    public Vector3d CenterInScene { get; private set; }

    /// <summary>How many times the line was built.</summary>
    internal int Builds { get; private set; }

    /// <summary>Brings the line up to date. Returns whether anything changed: the points or <see cref="CenterInScene"/>.</summary>
    /// <param name="frameBodyId">The body the followed craft's line is drawn around (<see cref="MissionLine.FrameBodyId"/>), or null for no line.</param>
    /// <param name="span">The dates that it is drawn for (<see cref="MissionLine.Span"/>).</param>
    /// <param name="origin">What is at the scene's (0,0,0), in AU from the Sun.</param>
    /// <param name="view">The camera, relative to the scene's origin.</param>
    /// <param name="placed">The followed craft's <see cref="MissionLine.Placed"/>, or null.</param>
    /// <param name="ground">The followed craft's <see cref="MissionLine.Ground"/>: the axes the points are in while <paramref name="placed"/> is given.</param>
    public bool Update(double jdNow, string? frameBodyId, (double From, double To) span, Vector3d origin, PathView view,
        Func<double, Vector3d, Vector3d>? placed = null, Matrix3d? ground = null)
    {
        double from = Math.Max(span.From, _track.StartJd), to = Math.Min(span.To, _track.EndJd);
        if (frameBodyId is null || !(from < to) || jdNow < _track.StartJd)
        {
            if (_builtFor.Frame is null) return false;
            (_builtFor, _points, _ground) = ((null, 0, 0, false), [], null);
            return true;
        }
        if (placed is null) ground = null;
        var center = (frameBodyId == PathLines.SunId ? Vector3d.Zero : _bodyPositionAt(frameBodyId, jdNow)) - origin;
        bool changed = center != CenterInScene || (ground is null) != (_ground is null) || (ground is not null && jdNow != _groundJd);
        (CenterInScene, _ground, _groundJd) = (center, ground, jdNow);
        view = view with { Eye = view.Eye - center };
        if (ground is { } axes) view = view with { Eye = axes.Transpose() * view.Eye };
        bool viewChanged = (view.Eye - _view.Eye).Length > ViewChange * _clearance ||
                           Math.Abs(view.PixelsPerRadian - _view.PixelsPerRadian) > ViewChange * _view.PixelsPerRadian;
        if (_builtFor == (frameBodyId, from, to, placed is not null) && !viewChanged) return changed;
        if (_builtFor.Frame != frameBodyId || _builtFor.Placed != (placed is not null)) _known.Clear();
        var (points, clearance) = PathLines.BuildPlain(_track, frameBodyId, from, to, _bodyPositionAt, view, _known, placed);
        (_points, _builtFor, _view, _clearance) = (points.ConvertAll(p => p.At), (frameBodyId, from, to, placed is not null), view, clearance);
        Builds++;
        return true;
    }
}
