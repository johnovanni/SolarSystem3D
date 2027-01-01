using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Core.Missions;

/// <summary>Where a spacecraft's path is seen from.</summary>
public enum PathFrame
{
    /// <summary>The whole path, as seen from the Sun, or from Earth for a mission that stays near it (<see cref="PathTrack.WholeFrameId"/>).</summary>
    Sun,
    /// <summary>While the craft is in a planet's flyby window (or Earth's, after launch, or nearer to the Moon on the way there), that window only, as seen from the planet. Otherwise as <see cref="Sun"/>.</summary>
    Flyby,
}

/// <summary>A line that fades with the distance from a place.</summary>
/// <param name="Center">The place, in AU, where the line's points are counted from.</param>
/// <param name="WholeAu">As far from there as this the line is whole.</param>
/// <param name="GoneAu">From here on nothing is left of it.</param>
public readonly record struct PathFade(Vector3d Center, double WholeAu, double GoneAu);

/// <summary>
/// The line of one spacecraft, kept up to date as the clock and the camera move. It always ends exactly at the craft. The rest of it is built
/// again only when the craft has moved enough to show, or when the camera has moved enough to change how long the dashes look.
/// <para>
/// While the craft is in an orbit that is not drawn, the path flown so far stays. When it has landed, or ended at a planet or moon, its path goes some minutes later (<see cref="IsOver"/>). Only the whole
/// path, which looks back, keeps it.
/// </para>
/// <para>
/// Seen from the planet that it lands on, the way down is drawn over the turning ground, from where the <see cref="LandingView"/> begins: each place of
/// the path is above the ground that it was above at its time. So the line ends at the landing place at any date while the craft comes down. Drawn as it was
/// among the stars, it would run some 100 km past the landing place, as that is still on its way. The whole path is never drawn so, but as it was flown.
/// </para>
/// <para>
/// The years of a long stay in orbit, seen from the Sun, take long to work out, so the app does that on another thread (<see cref="Spacecraft.FindStays"/>).
/// Until it is done the line leaves them out: it ends where the stay begins, and goes on where it ends. Then <see cref="HasMoreToDraw"/> is true, and the next
/// <see cref="Update"/> draws the line whole.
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

    /// <summary>Forget the known points beyond this many. A build uses about 2,000 and adds about 100; that of a craft that goes round the Sun nine times uses 10,000.</summary>
    private const int MostKnown = 60_000;

    /// <summary>
    /// In a long stay in orbit the line is only split again at the craft until the craft has moved by this part of the camera's distance from it. A build
    /// cuts the pieces finer near the craft: one this far from where it was built is at most 0.3 times as long, and turns by at most 1.5 degrees, so it
    /// is within about 0.0033 of its length (1e-4 of the camera's distance) of the path. Measured on Cassini's orbits, the path is then nowhere more than
    /// 0.27 pixels farther from the line than from one built at that moment (MissionGeometryTests).
    /// </summary>
    private const double SplitFor = 0.1;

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
    private List<PathLines.Point> _dated = []; // in a long stay, the pieces of the last build in order of date, the craft's place among them
    private (double From, double To)? _orbit; // in a long stay, the orbit the craft was on at the last build: the line is only split again while it is on it
    private readonly LongStays _stays; // seen from the Sun, the solid and the dashed parts of each long stay in orbit, worked out once
    private readonly MoonPasses _passes;
    private double? _passJd; // the date that the line was built for, if a part of it goes with a moon
    private IReadOnlyList<StayLine>? _cruise; // seen from the Sun, the solid stretches outside the long stays, worked out once (Cruise)
    private bool _waits; // the line was built without them, as they were not ready
    private bool _isGone; // its points were taken away (IsOver)
    private (double From, double To) _leg = WholeLeg; // the line was built for the dates between these

    private static readonly (double From, double To) WholeLeg = (double.NegativeInfinity, double.PositiveInfinity);

    /// <summary>Whether the line begins where the craft left the Moon, without the launch and the way out.</summary>
    public bool IsFromTheMoon => FrameBodyId is not null && double.IsFinite(_leg.From);

    /// <summary>Where on its path the craft is.</summary>
    private enum Part { Flying, InOrbit, Landed }

    /// <param name="landing">The landing of this craft, or null if it does not land.</param>
    public MissionLine(Spacecraft craft, LandingView? landing) : this(craft.Track, craft.BodyPositionAt, craft.LongStays) => (_landing, _endJd) = (landing, craft.EndJd);

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public MissionLine(PathTrack track, Func<string, double, Vector3d> bodyPositionAt) : this(track, bodyPositionAt, new LongStays(track, bodyPositionAt, PathLines.ShortestAu)) { }

    private MissionLine(PathTrack track, Func<string, double, Vector3d> bodyPositionAt, LongStays stays)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        _track = track;
        _bodyPositionAt = bodyPositionAt;
        _stays = stays;
        _passes = new(track, bodyPositionAt);
    }

    /// <summary>The body the line is drawn around: "10" for the Sun, "399" for Earth (the whole path of a mission to the Moon), or the planet being passed. Null while there is no line.</summary>
    public string? FrameBodyId { get; private set; }

    /// <summary>The moon of that planet which the craft is near now, so that only the path near it is drawn, as seen from the moon (<see cref="MoonPasses"/>), or null.</summary>
    public string? PassedMoonId { get; private set; }

    /// <summary>How strongly the line is to be drawn, up to 1. It is faint for a while when the craft comes near to a moon or leaves it, as another line takes its place then.</summary>
    public double Strength { get; private set; } = 1;

    /// <summary>How the line fades away from the moon being passed, or null.</summary>
    public PathFade? Fade { get; private set; }

    /// <summary>
    /// Pairs of points where the craft has been, in AU from the center of <see cref="FrameBodyId"/>. Around a planet that the craft lands on they are in axes
    /// that turn with it: <see cref="InScene"/> turns them.
    /// </summary>
    public IReadOnlyList<Vector3d> Past => _past;

    /// <summary>Pairs of points where the craft is going.</summary>
    public IReadOnlyList<Vector3d> Future => _future;

    /// <summary>Whether the line is drawn over the turning ground of the planet that the craft lands on: from where the <see cref="LandingView"/> begins.</summary>
    public bool TurnsWithTheGround => _ground is not null && _groundJd >= _landing!.FromJd;

    /// <summary>
    /// The body that the craft ended at without a landing, after its end; null otherwise. Its last path is as it was at the end (an ascent stage that struck the Moon, Cassini in Saturn).
    /// </summary>
    public string? EndedAt { get; private set; }

    /// <summary>
    /// Whether the craft has landed, or has ended at a planet or moon, and the clock has moved on. Riding along, its path is then no longer drawn, as nothing flies on it any more: only the mark on the
    /// place where it came down is left, and that turns with the ground. The view of the whole path looks back, and keeps it.
    /// </summary>
    public bool IsOver { get; private set; }

    /// <summary>
    /// How long the path stays after that, in days: five minutes. The clock stops at the end of a mission, at a whole minute, and the path must be there then. After a landing the camera rises
    /// in the first four.
    /// </summary>
    private const double StaysDays = 5 / 1440.0;

    /// <summary>How many times the line was built.</summary>
    internal int Builds { get; private set; }

    /// <summary>
    /// Whether the kept pieces of a long stay seen from the Sun are drawn with fewer pieces where that does not show (<see cref="KeptPieces"/>). Without, the
    /// line is the same as one built from nothing.
    /// </summary>
    internal bool FewerPiecesFarOff { get; init; } = true;

    /// <summary>How many times fewer pieces were made for a part of a long stay seen from the Sun.</summary>
    internal int StaysThinned => _stays.Ready()?.Sum(s => s.Thinned) ?? 0;

    /// <summary>How many solid stretches of a cruise are kept (<see cref="Cruise"/>).</summary>
    internal int StretchesKept => _cruise?.Count ?? 0;

    /// <summary>Whether the line was drawn without its long stays in orbit and they are ready now, so that <see cref="Update"/> draws them, though nothing has moved.</summary>
    public bool HasMoreToDraw => _waits && !_stays.IsPending;

    /// <summary>The first and last dates drawn, as TT Julian dates, since the last build. The paths of the other craft are drawn for the same dates.</summary>
    public (double From, double To) Span { get; private set; }

    /// <summary>Where the center of <see cref="FrameBodyId"/> is now, from the scene's origin.</summary>
    public Vector3d CenterInScene { get; private set; }

    /// <summary>
    /// Around the planet that the craft lands on, where a place of a date is put so that it is above the ground it was above at its time, in the axes of
    /// <see cref="Ground"/>. Near a moon of the planet that the line is drawn around, where to put it so that it is as far from the moon as it was then. Null otherwise. The paths of the other craft are drawn the same way, over the same ground.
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

    /// <summary>
    /// Whether the line stays as it is at a date but for its end at the craft: around the same body, on the same part of the path, and not over turning ground. Then <see cref="Update"/> can wait until
    /// the camera has moved too, so that the line is made once for a picture and not twice.
    /// </summary>
    public bool CanWait(double jdNow, PathFrame seenFrom) =>
        !IsOver && FrameBodyId is { } body && PartAt(jdNow, seenFrom) is var part && part == _part && (part != Part.Flying || _track.Covers(jdNow)) && body != _landing?.BodyId &&
        body == (seenFrom == PathFrame.Flyby ? NearAt(part, jdNow) : _track.WholeFrameId) && _leg == Leg(seenFrom, body, jdNow);

    /// <summary>
    /// Riding along on the way home from the Moon to Earth, only that way is drawn: by the splashdown the launch and the way out are days old, and cross the view of Earth
    /// (the owner, 2026-12-22: "Apollo 11 should only have one by splashdown"). And on the way out only the way as far as the Moon: seen from Earth, the orbits there would be curls strung out along the
    /// Moon's way for days, far from where the Moon is now ("a curly path but the moon itself isn't visible"). From halfway on the line is seen from the Moon (<see cref="PathTrack.WaysToTheMoon"/>), with its orbits. The whole path has everything.
    /// </summary>
    private (double From, double To) Leg(PathFrame seenFrom, string frame, double jd) => LegOf(_track, seenFrom, frame, jd);

    /// <summary>The same for any craft of the mission: GRAIL's Ebb went round the Moon while Flow was still on its way.</summary>
    public static (double From, double To) LegOf(PathTrack track, PathFrame seenFrom, string frame, double jd)
    {
        if (seenFrom != PathFrame.Flyby || frame != PathLines.EarthId || track.WholeFrameId != PathLines.EarthId) return WholeLeg;
        var (from, to) = track.WayHomeFromJd is { } home && jd >= home ? (home, WholeLeg.To) : WholeLeg;
        foreach (var (arrives, leaves) in track.MoonOrbits)
        {
            if (jd >= leaves) from = Math.Max(from, leaves);
            else to = Math.Min(to, arrives); // also while it goes round there, for the line of a craft seen from Earth, as another one is followed
        }
        return (from, to);
    }

    /// <summary>A craft that has landed stands there until its mission ends. The whole path, which looks back, is drawn after that too.</summary>
    private Part PartAt(double jdNow, PathFrame seenFrom) => _landing is not null && jdNow >= _landing.LandedJd && (jdNow <= _endJd || (seenFrom == PathFrame.Sun && _landing.HasGround)) ? Part.Landed : _track.IsInGap(jdNow) ? Part.InOrbit : Part.Flying;

    private string NearAt(Part part, double jdNow) => part switch { Part.Landed => _landing!.BodyId, Part.InOrbit => _track.GapCenterIdAt(jdNow), _ => _track.SeenFromIdAt(jdNow) };

    /// <summary>Brings the line up to date. Returns whether anything changed: the points, the frame, <see cref="CenterInScene"/>, or how far a planet has turned.</summary>
    /// <param name="origin">What is at the scene's (0,0,0), in AU from the Sun.</param>
    /// <param name="view">The camera, relative to the scene's origin.</param>
    /// <param name="onPathJd">Where on the path the marker is shown, if not at its place of now: while a <see cref="TimeLapse"/> holds it.</param>
    /// <param name="besideAt">Where the marker is shown while a time lapse has it on its way to the path, from the center of the body the path is centered on; the line ends there.</param>
    public bool Update(double jdNow, PathFrame seenFrom, Vector3d origin, PathView view, double? onPathJd = null, Vector3d? besideAt = null)
    {
        bool wasOver = IsOver;
        IsOver = seenFrom == PathFrame.Flyby && jdNow > (_landing is { HasGround: true } ? _landing.LandedJd : _track.EndJd) + StaysDays;
        return UpdateLine(jdNow, seenFrom, origin, view, onPathJd, besideAt) | IsOver != wasOver;
    }

    private bool UpdateLine(double jdNow, PathFrame seenFrom, Vector3d origin, PathView view, double? onPathJd, Vector3d? besideAt)
    {
        double jdClock = jdNow;
        (PassedMoonId, Strength, Fade) = (null, 1, null);
        jdNow = onPathJd ?? jdNow;
        EndedAt = jdNow > _track.EndJd && _landing is not { HasGround: true } && _track.CenterIdAt(_track.EndJd) is var last && last != PathLines.SunId ? last : null;
        if (EndedAt is not null) jdNow = _track.EndJd;
        var part = PartAt(jdNow, seenFrom);
        if (part == Part.Flying && !_track.Covers(jdNow))
        {
            if (FrameBodyId is null) return false;
            (FrameBodyId, _past, _future, _ground, Placed, _orbit, _dated, _waits) = (null, [], [], null, null, null, [], false);
            return true;
        }

        // Where the line ends: at the craft, at the landing place, or where the craft went into orbit.
        string near = NearAt(part, jdNow);
        double end = part switch { Part.Landed => _landing!.LandedJd, Part.InOrbit => PathLines.Span(_track, near, jdNow).To, _ => jdNow };
        // The whole path is seen from the Sun, or from Earth for a mission that stays near it (PathTrack.WholeFrameId).
        string frame = seenFrom == PathFrame.Flyby ? near : _track.WholeFrameId;
        var center = (frame == PathLines.SunId ? Vector3d.Zero : _bodyPositionAt(frame, jdClock)) - origin;
        bool changed = center != CenterInScene;
        CenterInScene = center;

        if (IsOver) // nothing of it is drawn, and nothing is worked out for it
        {
            _leg = Leg(seenFrom, frame, end);
            var (earliest, latest) = PathLines.Span(_track, frame, end);
            (FrameBodyId, _part, Span) = (frame, part, (Math.Max(earliest, _leg.From), Math.Min(latest, _leg.To)));
            (_past, _future, _ground, Placed, _orbit, _dated, _waits, _isGone) = ([], [], null, null, null, [], false, true);
            return changed;
        }

        bool isBeside = part == Part.Flying && besideAt is not null && frame == _track.CenterIdAt(end);
        var craft = isBeside ? besideAt!.Value : PathLines.PositionIn(_track, frame, end, _bodyPositionAt);
        // On the Moon, seen from Earth (the whole path), the craft goes round Earth with the Moon: its line goes on from the touchdown along its landing place.
        bool riding = part == Part.Landed && frame != PathLines.SunId && frame != _landing!.BodyId;
        if (riding) craft = OnTheGround(frame, Math.Min(jdNow, _endJd));
        view = view with { Eye = view.Eye - center };
        Func<double, Vector3d, Vector3d>? placed = null;
        MoonPasses.Passed? passed = null;
        if (_landing is not null && frame == _landing.BodyId && seenFrom == PathFrame.Flyby)
        {
            placed = (jd, p) => _landing.GroundAt(jd).Transpose() * p;
            craft = placed(end, craft);
            changed |= _ground is null || jdNow != _groundJd || (jdNow >= _landing.FromJd && _landing.WorldJd(jdNow) != jdNow);
            (_ground, _groundJd) = (_landing.ShownGroundAt(jdNow), jdNow);
            view = view with { Eye = _ground.Value.Transpose() * view.Eye };
        }
        else
        {
            changed |= _ground is not null;
            _ground = null;
            if (seenFrom == PathFrame.Flyby && part == Part.Flying && !isBeside && jdNow == jdClock ) (passed, Strength) = _passes.At(frame, jdNow);
            if (passed is not null) (PassedMoonId, Fade, placed) = (passed.Moon, passed.Fade, passed.Placed);
        }
        bool passes = placed is not null && _ground is null; // the places move with the moon
        bool replaced = (Placed is null) != (placed is null); // in other axes: every place is another one
        Placed = placed;
        double moved = (craft - _builtAt).Length, away = (craft - view.Eye).Length;
        bool craftShows = moved > 0 && !(moved <= Shows * away);
        bool viewChanged = (view.Eye - _builtFor.Eye).Length > ViewChange * _clearance ||
                           Math.Abs(view.PixelsPerRadian - _builtFor.PixelsPerRadian) > ViewChange * _builtFor.PixelsPerRadian;
        // In a long stay in orbit the two orbits drawn stay the same until the craft passes the next apoapsis (or goes back past the last one): there
        // the line is split again at the craft, and built again only when the pieces near it would show their corners.
        bool split = _orbit is { } orbit && orbit.From <= jdNow && jdNow < orbit.To && frame == FrameBodyId && part == _part && !viewChanged && !_isGone &&
                     moved <= SplitFor * away;
        var leg = Leg(seenFrom, frame, end);
        if (!split && (frame != FrameBodyId || leg != _leg || part != _part || craftShows || viewChanged || replaced || _isGone || HasMoreToDraw || (passes && jdNow != _passJd)))
        {
            (_waits, _isGone) = (false, false);
            if (frame != FrameBodyId || replaced || (passes && jdNow != _passJd) || _known.Count > MostKnown) _known.Clear();
            var (from, to) = PathLines.Span(_track, frame, part == Part.InOrbit ? jdNow : end);
            if (part == Part.Landed) to = end; // the file can end a millisecond later
            (from, to) = (Math.Max(from, leg.From), Math.Min(to, leg.To));
            if (passed is not null) (from, to) = (Math.Max(from, passed.From), Math.Min(to, passed.To));
            _leg = leg;
            _passJd = passes ? jdNow : null;
            // On the way down to a small world, the orbits before it would turn with its ground, round and round.
            if (_ground is not null && _landing!.IsOnASmallWorld && end >= _landing.FromJd) from = Math.Max(from, _landing.FromJd);
            double shortest = _landing is null ? PathLines.ShortestAu : PathLines.ShortestToTheGroundAu, kept = double.PositiveInfinity;
            // Over the ground of the body that the whole path is seen from (Chang'e 5 and 6 land on Earth), the kept stays are turned into its axes, which stand still in them.
            Matrix3d? still = _ground is not null && MissionPace.LongStays(_track).Count > 0 ? _landing!.StillGroundUntil(MissionPace.LongStays(_track)[^1].End) : null;
            var stays = frame == _track.WholeFrameId && (placed is null || still is not null) ? Stays(from, to, end, _track.Covers(end) ? craft : null, view, ref kept, still) : null;
            if (frame == PathLines.SunId && placed is null && !isBeside && !_waits) stays = [.. stays ?? [], .. Cruise(from, to, end, _track.Covers(end) ? craft : null, view, shortest)];
            var (past, future, clearance) = PathLines.BuildDated(_track, frame, end, from, to, _bodyPositionAt, view, _known, shortest, placed, stays, passed?.FromMoon);
            clearance = Math.Min(clearance, kept);
            (_past, _future) = (past.ConvertAll(p => p.At), future.ConvertAll(p => p.At));
            if (riding) _past.AddRange(Riding(frame, Math.Min(jdNow, _endJd)));
            if (isBeside) // the marker is not on the path yet: the line ends where it is
            {
                if (_past.Count > 0) _past[^1] = craft;
                if (_future.Count > 0) _future[0] = craft;
            }
            (FrameBodyId, _part, _builtAt, _end, _builtFor, _clearance, Span) = (frame, part, craft, craft, view, clearance, (from, to));
            // Only a plain path of one kind can be split again anywhere: no dashes (their sizes depend on where the craft is), and not over a turning ground.
            _orbit = part == Part.Flying && placed is null && frame != PathLines.SunId && double.IsPositiveInfinity(clearance) ? PathLines.OrbitAt(_track, frame, end) : null;
            _dated = _orbit is null ? [] : [.. past, .. future];
            Builds++;
            return true;
        }
        if (craft == _end) return changed;
        if (split)
        {
            SplitAt(jdNow, craft);
            return true;
        }
        if (_waits && MissionPace.LongStays(_track).Any(s => s.Start <= end && end <= s.End)) return changed; // the line does not reach the craft yet
        _end = craft;
        if (_past.Count > 0) _past[^1] = craft;
        if (_future.Count > 0) _future[0] = craft;
        return true;
    }

    /// <summary>
    /// Seen from the Sun, the pieces of each long stay in orbit between the dates drawn, made once (<see cref="StayLine"/>): Cassini's 13 years at Saturn are
    /// some 66,000 pieces, which took 300 ms and more to work out at every build while riding along in the cruise. A stay may end dashed, as Juno's does at
    /// Jupiter: its dashed stretches are kept too (<see cref="StayDashes"/>). While another thread still works them out, the stays have no pieces.
    /// </summary>
    /// <param name="still">The axes that the craft, the view and the line are in, as a matrix to the ecliptic; null for the ecliptic's own, which the kept pieces are in.</param>
    /// <param name="clearance">Set to how near the camera is to any dash or part drawn with fewer pieces: the line is built again when it has moved by a fiftieth of that.</param>
    private List<(double From, double To, List<PathLines.Point> Past, List<PathLines.Point> Future)>? Stays(double from, double to, double end, Vector3d? craft,
        PathView view, ref double clearance, Matrix3d? still = null)
    {
        var stays = new List<(double, double, List<PathLines.Point>, List<PathLines.Point>)>();
        if (_stays.Ready() is not { } parts)
        {
            _waits = true;
            foreach (var (start, stop, center) in MissionPace.LongStays(_track))
                if (center != _track.WholeFrameId) stays.Add((start, stop, [], []));
            return stays;
        }
        if (parts.Count == 0) return null;
        if (still is { } axes) (craft, view) = (craft is { } c ? axes * c : null, view with { Eye = axes * view.Eye });
        foreach (var stay in parts)
        {
            if (stay.From < from || stay.To > to) continue;
            var (past, future, away) = stay.Pieces(end, craft, view, FewerPiecesFarOff);
            if (still is { } turned)
            {
                var into = turned.Transpose();
                (past, future) = (past.ConvertAll(p => p with { At = into * p.At }), future.ConvertAll(p => p with { At = into * p.At }));
            }
            stays.Add((stay.From, stay.To, past, future));
            clearance = Math.Min(clearance, away);
        }
        return stays;
    }

    /// <summary>
    /// Seen from the Sun, the pieces of each solid stretch outside the long stays, made once as those are. Galileo passes five worlds on its way to Jupiter, and near each of them the pieces are short: to
    /// work them out again for every picture of its cruise took as long as all the rest. Only the pieces near the craft are cut again, so the line is the same as one built from nothing.
    /// <para>Not for a craft that goes round the Sun many times with a small world or close to a planet: how finely its path is cut everywhere depends on where the craft is.</para>
    /// </summary>
    private IEnumerable<(double From, double To, List<PathLines.Point> Past, List<PathLines.Point> Future)> Cruise(double from, double to, double end, Vector3d? craft, PathView view, double shortest)
    {
        _cruise ??= _track.WholeFrameId != PathLines.SunId || MissionPace.SmallStays(_track).Count > 0 || MissionPace.TightStays(_track).Count > 0 ? [] :
            [.. _track.Stretches.Where(s => s.Label.IsSolid() && !MissionPace.LongStays(_track).Any(l => l.Start <= s.Start && s.End <= l.End))
                .Select(s => new StayLine(_track, s.Start, s.End, _bodyPositionAt, shortest))];
        foreach (var stretch in _cruise)
        {
            if (stretch.From < from || stretch.To > to) continue;
            var (past, future, _) = stretch.Pieces(end, craft, view, fewer: false);
            yield return (stretch.From, stretch.To, past, future);
        }
    }

    /// <summary>Where a landed craft is at a date, from the center of the frame's body: on its landing place, carried by the body it landed on.</summary>
    private Vector3d OnTheGround(string frame, double jd) => _bodyPositionAt(_landing!.BodyId, jd) + _landing.SiteFromCenterAt(jd) - _bodyPositionAt(frame, jd);

    /// <summary>The line of a landed craft from its touchdown to a date, as the body it landed on carries it: pairs of points an hour apart, the last at the date.</summary>
    private List<Vector3d> Riding(string frame, double jdNow)
    {
        var line = new List<Vector3d>();
        double from = _landing!.LandedJd, step = 1 / 24.0;
        var last = OnTheGround(frame, from);
        for (double jd = from + step; ; jd += step)
        {
            double at = Math.Min(jd, jdNow);
            var next = OnTheGround(frame, at);
            line.Add(last);
            line.Add(next);
            last = next;
            if (at >= jdNow) break;
        }
        return line;
    }

    /// <summary>
    /// Splits the pieces of the last build into the past and the future at the craft, as a build does: the piece that the craft is on is cut at it. The
    /// pieces are pairs in order of date that join end to end, so the one it is on is found by halving.
    /// </summary>
    private void SplitAt(double jdNow, Vector3d craft)
    {
        int pairs = _dated.Count / 2, low = 0, high = pairs;
        while (low < high) // the first piece that ends after the craft
        {
            int middle = (low + high) / 2;
            if (_dated[2 * middle + 1].Jd <= jdNow) low = middle + 1;
            else high = middle;
        }
        var (past, future) = (new List<Vector3d>(2 * low + 2), new List<Vector3d>(2 * (pairs - low) + 2));
        for (int k = 0; k < 2 * low; k++) past.Add(_dated[k].At);
        int next = low;
        if (low < pairs && _dated[2 * low].Jd <= jdNow)
        {
            if (_dated[2 * low].Jd < jdNow) past.AddRange([_dated[2 * low].At, craft]);
            future.AddRange([craft, _dated[2 * low + 1].At]);
            next++;
        }
        for (int k = 2 * next; k < _dated.Count; k++) future.Add(_dated[k].At);
        (_past, _future, _end) = (past, future, craft);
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
    private (string? Frame, double From, double To, bool Placed, double? PassJd) _builtFor;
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
    /// <param name="ground">The followed craft's <see cref="MissionLine.Ground"/>: the axes the points are in, or null for the ecliptic's.</param>
    public bool Update(double jdNow, string? frameBodyId, (double From, double To) span, Vector3d origin, PathView view,
        Func<double, Vector3d, Vector3d>? placed = null, Matrix3d? ground = null)
    {
        double from = Math.Max(span.From, _track.StartJd), to = Math.Min(span.To, _track.EndJd);
        if (frameBodyId is null || !(from < to) || jdNow < _track.StartJd)
        {
            if (_builtFor.Frame is null) return false;
            (_builtFor, _points, _ground) = ((null, 0, 0, false, null), [], null);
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
        double? passJd = placed is not null && ground is null ? jdNow : null; // the places move with a moon
        if (_builtFor == (frameBodyId, from, to, placed is not null, passJd) && !viewChanged) return changed;
        if (_builtFor.Frame != frameBodyId || _builtFor.Placed != (placed is not null) || _builtFor.PassJd != passJd) _known.Clear();
        var (points, clearance) = PathLines.BuildPlain(_track, frameBodyId, from, to, _bodyPositionAt, view, _known, placed);
        (_points, _builtFor, _view, _clearance) = (points.ConvertAll(p => p.At), (frameBodyId, from, to, placed is not null, passJd), view, clearance);
        Builds++;
        return true;
    }
}
