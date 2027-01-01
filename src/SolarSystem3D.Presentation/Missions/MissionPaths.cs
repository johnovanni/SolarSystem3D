using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Missions;

/// <summary>The lines of a mission.</summary>
internal enum PathPart
{
    /// <summary>The bright line: the path flown, or in the whole path at a planet the orbit the craft is on.</summary>
    Past,
    /// <summary>The thin line of the path ahead.</summary>
    Future,
    /// <summary>The paths of the other craft.</summary>
    Others,
    /// <summary>Every tracked orbit, in the whole path at a planet.</summary>
    Orbits,
    /// <summary>The dashes of the other orbits there.</summary>
    Dashes,
}

/// <summary>
/// Works out what to draw of the mission that is on: bright and thick where the spacecraft has been, thin where it is going. <see cref="MissionLine"/>
/// works out the pieces. The paths of the mission's other craft are thin and plain (<see cref="PlainLine"/>), drawn as seen from the same body over the same
/// dates. In the view of the whole path while a craft is in orbit for years, every orbit is drawn thin, and the one it is on bright: the tracked ones are built once,
/// and the others dashed (<see cref="DashedOrbits"/>).
/// The app draws the lines, and the markers and the names.
/// </summary>
internal sealed class MissionPaths(Action<PathPart, Vector3d[]> draw)
{
    /// <summary>The lines drawn now, as pairs of ends from the scene's origin, in AU.</summary>
    public IReadOnlyList<Vector3d> this[PathPart part] => _drawn[(int)part];
    private readonly Vector3d[][] _drawn = [[], [], [], [], []];

    private void Draw(PathPart part, IEnumerable<Vector3d> points)
    {
        var drawn = points.ToArray();
        if (drawn.Length == 0 && _drawn[(int)part].Length == 0) return;
        draw(part, _drawn[(int)part] = drawn);
    }

    private MissionLine? _line;
    private Spacecraft? _followed;
    private List<(Spacecraft Craft, PlainLine Line)> _plain = []; // every craft of the mission, the followed one too

    /// <summary>The orbits drawn for the whole path, as they were built: for which craft and stay, around which point of the scene, and the one shown bright.</summary>
    private (Spacecraft Craft, OrbitFrame Frame)? _orbitsBuiltFor;
    private IReadOnlyList<Vector3d> _orbitPoints = [], _brightPoints = []; // the tracked ones
    private DashedOrbits? _dashes;
    private bool _orbitsShown;
    private Vector3d _orbitsCenter;
    private (double From, double To)? _brightOrbit;

    /// <summary>Where the path is seen from; takes effect at the next <see cref="Update"/>.</summary>
    public PathFrame Frame { get; set; }

    /// <summary>
    /// The orbits to draw for the view of the whole path, or null for the usual lines: a craft in a long stay in orbit, and that stay
    /// (<see cref="PathExtent.OrbitsAt"/>), with the extent that has the lines of all of them (<see cref="PathExtent.OrbitLines"/>). The craft's own line then
    /// is the orbit it is on, bright, and every other craft's path is drawn plain, as seen from the body orbited. Takes effect at the next <see cref="Update"/>.
    /// </summary>
    public (Spacecraft Craft, OrbitFrame Frame, PathExtent Extent)? Orbits { get; set; }

    /// <summary>The Horizons id of the body the path is drawn around, or null while none shows.</summary>
    public string? FrameBodyId => Orbits is { } o ? o.Frame.BodyId : _line is { IsOver: true } && !_showsOthers ? null : _line?.FrameBodyId;

    /// <summary>The same, or the moon of that body which the craft is near, when the path is drawn as seen from the moon (<see cref="MissionLine.PassedMoonId"/>).</summary>
    public string? SeenFromId => FrameBodyId is { } body ? Orbits is null && _line?.PassedMoonId is { } moon ? moon : body : null;

    /// <summary>How strongly to draw the past, the future and the other craft, up to 1 (<see cref="MissionLine.Strength"/>).</summary>
    public double Strength => Orbits is null && _line is { } line ? line.Strength : 1;

    /// <summary>How these fade away from a moon being passed, from the scene's origin, or null.</summary>
    public PathFade? Fade => Orbits is null && _line is { Fade: { } fade } line ? fade with { Center = line.CenterInScene + fade.Center } : null;

    private bool _showsOthers; // a path of a craft that is not followed is drawn

    /// <summary>Whether the path is drawn over the turning ground of the planet that the craft lands on.</summary>
    public bool TurnsWithTheGround => Orbits is null && _line is { TurnsWithTheGround: true };

    /// <summary>
    /// Whether a part of the path that was not ready is ready now (<see cref="MissionLine.HasMoreToDraw"/>, <see cref="DashedOrbits.HasMoreToDraw"/>), so that
    /// <see cref="Update"/> draws it.
    /// </summary>
    public bool HasMoreToDraw => Orbits is null ? _line is { HasMoreToDraw: true } : _dashes is { HasMoreToDraw: true };

    /// <param name="landing">The landing of the craft, or null if it does not land.</param>
    /// <param name="others">The mission's other craft, shown but not followed.</param>
    public void Show(Spacecraft craft, PathFrame frame, LandingView? landing, IReadOnlyList<Spacecraft>? others = null)
    {
        Hide();
        (_line, _followed) = (new MissionLine(craft, landing), craft);
        _plain = (others ?? []).Prepend(craft).Select(c => (c, new PlainLine(c.Track, c.BodyPositionAt))).ToList();
        Frame = frame;
    }

    public void Hide()
    {
        (_line, _followed, _plain, Orbits, _brightOrbit, _orbitsShown, _showsOthers) = (null, null, [], null, null, false, false);
        foreach (var part in Enum.GetValues<PathPart>()) Draw(part, []);
    }

    /// <summary>Whether <see cref="Update"/> can wait until the camera has moved to its place of this picture.</summary>
    public bool CanWait(double jdTT) => _line is null || (Orbits is null && !_orbitsShown && _line.CanWait(jdTT, Frame));

    /// <summary>Brings the lines up to date. Does nothing if the clock, the origin and the frame are the same and the camera has hardly moved.</summary>
    /// <param name="origin">What is at the scene's (0,0,0), from the Sun.</param>
    /// <param name="view">The camera, in scene coordinates.</param>
    public void Update(double jdTT, Vector3d origin, PathView view)
    {
        if (_line is null) return;
        if (Orbits is { } orbits)
        {
            UpdateOrbits(jdTT, origin, view, orbits.Craft, orbits.Frame, orbits.Extent);
            return;
        }
        bool left = _orbitsShown; // the view of the orbits has just ended: its lines go, but are kept for the next time
        if (left)
        {
            Draw(PathPart.Orbits, []);
            Draw(PathPart.Dashes, []);
            (_brightOrbit, _orbitsShown) = (null, false);
        }
        // At a small world the marker can rest on the line, while the clock runs too fast to show its trips.
        bool changed = _line.Update(jdTT, Frame, origin, view, Frame == PathFrame.Flyby ? _followed!.Lapse.CraftJd(jdTT) : null, Frame == PathFrame.Flyby ? _followed!.Lapse.BesideThePath : null) || left;
        // After the end or the landing of the craft followed the others go on: each is drawn on the orbit that it is on now. After a way home, not from before it set off.
        UpdateOthers(jdTT, _line.FrameBodyId, c =>
        {
            var span = _line.Span;
            // Of one that has ended too, nothing is left when the path of the craft followed is gone.
            if (_line.IsOver && !c.Track.Covers(jdTT)) return (jdTT, jdTT);
            if ((_line.IsOver ? _line.FrameBodyId : _line.EndedAt) is { } body && body == _line.FrameBodyId && c.Track.Covers(jdTT))
            {
                var its = PathLines.Span(c.Track, body, jdTT);
                span = _line.IsFromTheMoon ? (Math.Max(its.From, span.From), its.To) : its;
            }
            // Each without its own orbits of the Moon, as seen from Earth.
            if (_line.FrameBodyId is not { } frame) return span;
            var leg = MissionLine.LegOf(c.Track, Frame, frame, Math.Min(jdTT, c.Track.EndJd));
            return (Math.Max(span.From, leg.From), Math.Min(span.To, leg.To));
        }, origin, view, except: _followed!, _line.Placed, _line.Ground);
        if (!changed) return;
        Draw(PathPart.Past, _line.InScene(_line.Past));
        Draw(PathPart.Future, _line.InScene(_line.Future));
    }

    /// <summary>
    /// Every orbit thin, made once for the craft and its stay and kept; the one it is on bright, made again only for the next orbit. Dashed orbits, thin and bright,
    /// are made again when the camera moves. The other craft as seen from the body orbited, over all of their own paths.
    /// </summary>
    private void UpdateOrbits(double jdTT, Vector3d origin, PathView view, Spacecraft craft, OrbitFrame frame, PathExtent extent)
    {
        var center = craft.BodyPositionAt(frame.BodyId, jdTT) - origin;
        if (_orbitsBuiltFor is not { } built || built.Craft != craft || built.Frame != frame)
        {
            _orbitPoints = extent.OrbitLines(frame); // made in the background when the mission started, if that has finished
            _dashes = new DashedOrbits(craft, frame);
            _orbitsBuiltFor = (craft, frame);
            _orbitsCenter = new Vector3d(double.NaN, 0, 0);
            _brightOrbit = null;
        }
        bool placed = !_orbitsShown || !((center - _orbitsCenter).Length <= 1e-6 * (view.Eye - center).Length);
        if (placed)
        {
            _orbitsShown = true;
            Draw(PathPart.Orbits, _orbitPoints.Select(p => center + p)); // the scene is centered on the body, so this is done once
            _orbitsCenter = center;
            _brightOrbit = null;
        }
        var orbit = PathLines.OrbitAt(craft.Track, frame.BodyId, Math.Min(Math.Max(jdTT, frame.ArrivalJd), craft.Track.EndJd));
        var dashes = _dashes!.Update(view with { Eye = view.Eye - center }, orbit);
        if (dashes.Points || placed) Draw(PathPart.Dashes, _dashes.Points.Select(p => center + p));
        bool next = orbit != _brightOrbit;
        if (next)
        {
            _brightOrbit = orbit;
            _brightPoints = orbit is { } o ? PathLines.Orbits(craft.Track, frame.BodyId, o.From, o.To, craft.BodyPositionAt) : [];
            Draw(PathPart.Future, []);
        }
        if (next || dashes.Bright) Draw(PathPart.Past, _brightPoints.Concat(_dashes.Bright).Select(p => center + p));
        // Another craft that stays at the same body is drawn on its own orbit there, as this one: all of Flow's 4,400 at the Moon would take seconds, and hide it.
        // So too after its end there: its last orbit.
        UpdateOthers(jdTT, frame.BodyId, c => Math.Min(jdTT, c.Track.EndJd) is var at && c.LongStayAt(at) == frame.BodyId && PathLines.OrbitAt(c.Track, frame.BodyId, at) is { } its
            ? its : (double.NegativeInfinity, double.PositiveInfinity), origin, view, except: craft);
    }

    /// <param name="except">The craft whose path is drawn otherwise.</param>
    /// <param name="placed">As the followed craft's line places its own over the turning ground (<see cref="MissionLine.Placed"/>), or null.</param>
    /// <param name="ground">The axes of that ground now (<see cref="MissionLine.Ground"/>), or null.</param>
    private void UpdateOthers(double jdTT, string? frameBodyId, (double From, double To) span, Vector3d origin, PathView view, Spacecraft except,
        Func<double, Vector3d, Vector3d>? placed = null, Matrix3d? ground = null) => UpdateOthers(jdTT, frameBodyId, _ => span, origin, view, except, placed, ground);

    /// <param name="spanOf">The dates to draw each craft for.</param>
    private void UpdateOthers(double jdTT, string? frameBodyId, Func<Spacecraft, (double From, double To)> spanOf, Vector3d origin, PathView view, Spacecraft except,
        Func<double, Vector3d, Vector3d>? placed = null, Matrix3d? ground = null)
    {
        bool changed = false;
        foreach (var (craft, line) in _plain)
            changed |= line.Update(jdTT, craft == except ? null : frameBodyId, spanOf(craft), origin, view, placed, ground);
        if (!changed) return;
        var points = _plain.SelectMany(p => p.Line.InScene).ToList();
        _showsOthers = points.Count > 0;
        Draw(PathPart.Others, points);
    }

    /// <summary>The lines of every orbit that were made into <see cref="PathPart.Orbits"/>, as the extent gave them.</summary>
    public IReadOnlyList<Vector3d> OrbitLines => _orbitPoints;
}
