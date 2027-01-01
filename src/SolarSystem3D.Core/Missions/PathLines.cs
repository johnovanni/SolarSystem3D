using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>Where the camera is, for choosing dashes that can be seen.</summary>
/// <param name="Eye">The camera, in AU from the center of the frame the line is drawn in.</param>
/// <param name="PixelsPerRadian">The size on screen of a small angle in the middle of the view.</param>
public readonly record struct PathView(Vector3d Eye, double PixelsPerRadian);

/// <summary>
/// Turns a track into pieces of line to draw. Each stretch of the track is halved again and again until a piece is short enough. The cuts
/// therefore stay at the same dates while the craft or the camera moves: a dash stands still until it is cut in two or joined.
/// <para>
/// Only a tracked path may look solid, so dashes are cut by their size on screen, as seen by the camera, also where the path runs toward it.
/// Every gap is at least 4 pixels wide, beside a line 3 pixels thick, and a dash with its gap is at most 64. A piece with no room for a dash
/// between two such gaps is left open. Only right beside the craft, under its marker, can a gap be narrower.
/// </para>
/// <para>
/// A solid piece is short enough when it is small beside its distance from the craft, from the frame's center and from the body being
/// passed, and when the path hardly turns along it, and never when it is more than half an orbit. It does not depend on the camera.
/// </para>
/// </summary>
public static class PathLines
{
    /// <summary>The Sun's Horizons id: the frame for the whole path.</summary>
    public const string SunId = "10";

    /// <summary>Earth's and the Moon's Horizons ids. Earth is the frame for the whole path of a mission that stays near it (<see cref="PathTrack.WholeFrameId"/>).</summary>
    public const string EarthId = "399", MoonId = "301";

    /// <summary>
    /// Whether a stretch centered on a body is drawn in a frame: in the Sun's every stretch is, and in a body's those centered on it. In Earth's, those centered on the
    /// Moon too, so that a mission to the Moon is one line as seen from Earth.
    /// </summary>
    public static bool Shows(string frameBodyId, string centerId) => frameBodyId == SunId || centerId == frameBodyId || (frameBodyId == EarthId && centerId == MoonId);

    private const double AuKm = 149_597_870.7;

    /// <summary>The most a solid piece's length may be, as a part of its distance from what it is near.</summary>
    internal const double SolidStep = 0.3;

    /// <summary>The least that is left open on each side of a dash, in pixels on screen.</summary>
    private const double SmallestGapPixels = 4;

    /// <summary>A dash together with its gap is always cut in two from this size on screen, in pixels.</summary>
    private const double LargestDashPixels = 64;

    /// <summary>The same for the dash that the craft is on. The craft's marker, 16 pixels wide, covers most of what is left.</summary>
    private const double LargestCraftDashPixels = 16;

    /// <summary>
    /// Where a dash may lie in its piece, in eighths, best first: the middle half, so that the gap between two pieces is as long as their
    /// dashes, or a quarter. A piece seen at a slant has its room to one side.
    /// </summary>
    private static readonly (int From, int To)[] DashPlaces = [(2, 6), (3, 5), (2, 4), (4, 6), (1, 3), (5, 7)];

    /// <summary>Pieces are not cut shorter than this. The craft's marker covers it, as the camera stays 2,000 km away from a craft that does not land.</summary>
    internal const double ShortestAu = 10 / AuKm;

    /// <summary>
    /// The same for the path of a craft that lands. The camera comes nearer, and within the last few km the path bends from almost level to straight
    /// down, so it takes shorter pieces for that to look round.
    /// </summary>
    internal const double ShortestToTheGroundAu = 0.05 / AuKm;

    /// <summary>The same around a small world: a meter. The camera comes within 300 m of a craft there, and Philae's bounces are small.</summary>
    internal const double ShortestAtASmallWorldAu = 0.001 / AuKm;

    /// <summary>The least length for a path as seen from a body.</summary>
    private static double ShortestFrom(string frameBodyId, double shortestAu) =>
        frameBodyId != SunId && ViewLimits.IsSmall(frameBodyId, out _) ? Math.Min(shortestAu, ShortestAtASmallWorldAu) : shortestAu;

    /// <summary>The most the path may turn between the two halves of a piece: 0.75 degrees.</summary>
    private static readonly double MaxTurnTangent = Math.Tan(0.75 * Math.PI / 180);

    /// <summary>
    /// The same for a craft that stays at a small world, as seen from the Sun, away from the craft: 1.5 degrees from <see cref="NearInSunDistances"/> on, and 2 degrees from the Sun's own distance on.
    /// Those craft go round the Sun up to nine times, and the line is made again in nearly every frame of a cruise. The path is still nowhere a pixel off.
    /// </summary>
    private static readonly double AwayTurnTangent = Math.Tan(1.5 * Math.PI / 180), FarTurnTangent = Math.Tan(2.0 * Math.PI / 180);

    /// <summary>Nearer to the craft than this part of its distance from the Sun, the path is cut as finely as every other.</summary>
    private const double NearInSunDistances = 0.75;

    /// <summary>
    /// For those craft, as seen from the Sun, a piece near a planet that is passed need not be shorter than for this distance from it, in AU. The line is seen so only days from the pass, and where the path
    /// bends it is cut for that.
    /// </summary>
    private const double PassedAu = 0.003;

    /// <summary>A point of the line, its date (TT Julian date), and its distance from the frame's center or the body being passed, whichever is nearer.</summary>
    internal readonly record struct Point(double Jd, Vector3d At, double FromCenter);

    /// <summary>
    /// Line pieces for drawing, in AU relative to the frame's center: pairs of points, in order of date. The past ends exactly at the craft
    /// and the future starts there. Tracked stretches are unbroken. The others are dashed, with gaps as long as the dashes, and with half a
    /// gap where the label changes. The dash nearest the craft reaches it from both sides.
    /// </summary>
    /// <param name="frameBodyId">"10" draws the path as seen from the Sun. A planet's id draws only the pieces centered on that planet, as seen from it.</param>
    /// <param name="jdNow">Where the craft is. If that is outside the dates drawn, the line is all future or all past.</param>
    /// <param name="jdFrom">The first date to draw; the line starts with the track if that is later. See <see cref="Span"/>.</param>
    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date. Not asked for the Sun.</param>
    public static (IReadOnlyList<Vector3d> Past, IReadOnlyList<Vector3d> Future) Build(
        PathTrack track, string frameBodyId, double jdNow, double jdFrom, double jdTo, Func<string, double, Vector3d> bodyPositionAt, PathView view)
    {
        var (past, future, _) = BuildDated(track, frameBodyId, jdNow, jdFrom, jdTo, bodyPositionAt, view);
        return (past.ConvertAll(p => p.At), future.ConvertAll(p => p.At));
    }

    /// <summary>
    /// The dates to draw in a frame: the whole track for the Sun, or the time around the planet that holds the date (none: an empty span). That is every
    /// stretch centered on the planet that touches the next, whatever their labels. In a gap, with the craft in orbit, it is the time before the gap.
    /// <para>
    /// Around the Moon, the last part of the way there belongs to it (<see cref="PathTrack.WaysToTheMoon"/>).
    /// </para>
    /// <para>
    /// In a long stay in orbit (<see cref="PathTrack.ApoapsesIn"/>) it is only the orbit that the craft is on and the one before: from the second apoapsis
    /// behind to the next one ahead, or the start or end of the stay where there is none. Thirteen years of orbits at once would hide the planet.
    /// </para>
    /// </summary>
    public static (double From, double To) Span(PathTrack track, string frameBodyId, double jdNow)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (frameBodyId == SunId) return (track.StartJd, track.EndJd);
        // Seen from Earth, the whole path of a mission to the Moon is all of it, as seen from the Sun, but in a long stay around Earth.
        if (frameBodyId == track.WholeFrameId && StayAround(track, frameBodyId, jdNow) is null) return (track.StartJd, track.EndJd);
        if (frameBodyId == MoonId && track.WaysToTheMoon.Count > 0) return SpanAtTheMoon(track, jdNow);
        return SpanAround(track, frameBodyId, jdNow);
    }

    private static (double From, double To) SpanAround(PathTrack track, string frameBodyId, double jdNow)
    {
        if (Around(track, frameBodyId, jdNow) is not { } run) return (jdNow, jdNow);
        var apoapses = track.ApoapsesIn(run);
        if (apoapses.Count == 0) return run;
        int behind = Behind(apoapses, jdNow);
        return (behind >= 2 ? apoapses[behind - 2] : run.Start, behind < apoapses.Count ? apoapses[behind] : run.End);
    }

    /// <summary>
    /// The dates to draw as seen from the Moon: on the way there, that and what is drawn on arriving. There, the last part of the way too as long as the line goes back to the arrival. Artemis I's two
    /// close passes, and its time farther out between them, are one.
    /// </summary>
    private static (double From, double To) SpanAtTheMoon(PathTrack track, double jdNow)
    {
        var ways = track.WaysToTheMoon;
        var (from, to) = track.WayToTheMoonAt(jdNow) ?? SpanAround(track, MoonId, jdNow);
        if (from == to) return (from, to);
        for (int k = ways.Count - 1; k >= 0; k--) // back
            if (ways[k].To == from) from = ways[k].From;
            else if (ways[k].From == from && SpanAround(track, MoonId, from) is var before && before.To == from) from = before.From;
        for (int k = 0; k < ways.Count; k++) // and on
        {
            if (ways[k].From == to) to = ways[k].To;
            if (ways[k].To == to) to = Math.Max(to, SpanAround(track, MoonId, to).To);
        }
        return (from, to);
    }

    /// <summary>
    /// The orbit that the craft is on in a long stay around a body: from the apoapsis behind to the next one ahead, or the start or end of the stay where there
    /// is none. Null outside a long stay around that body.
    /// </summary>
    public static (double From, double To)? OrbitAt(PathTrack track, string bodyId, double jdNow)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (bodyId == SunId || Around(track, bodyId, jdNow) is not { } run) return null;
        var apoapses = track.ApoapsesIn(run);
        if (apoapses.Count == 0) return null;
        int behind = Behind(apoapses, jdNow);
        return (behind >= 1 ? apoapses[behind - 1] : run.Start, behind < apoapses.Count ? apoapses[behind] : run.End);
    }

    /// <summary>How many of the dates, in order, are at or before the date.</summary>
    private static int Behind(IReadOnlyList<double> dates, double jd)
    {
        int low = 0, high = dates.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (dates[middle] <= jd) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    /// <summary>
    /// The first and last dates of the stretches centered on a planet that touch one another and hold the date, or in a gap the ones before it. Null if the
    /// track is not centered on the planet then.
    /// </summary>
    private static (double Start, double End)? Around(PathTrack track, string bodyId, double jdNow)
    {
        // A long stay around the body is a run of its own, though seen from Earth a run of Earth's and the Moon's stretches goes on through it.
        if (StayAround(track, bodyId, jdNow) is { } stay) return stay;
        var all = track.Stretches;
        bool inGap = track.IsInGap(jdNow);
        for (int k = 0; k < all.Count; k++)
        {
            if (!Shows(bodyId, all[k].CenterId)) continue;
            if (inGap ? !(all[k].End < jdNow && all[k + 1].Start > jdNow) : !(all[k].Start <= jdNow && jdNow <= all[k].End)) continue;
            int first = k, last = k;
            while (first > 0 && all[first - 1].End == all[first].Start && Shows(bodyId, all[first - 1].CenterId)) first--;
            while (last + 1 < all.Count && all[last].End == all[last + 1].Start && Shows(bodyId, all[last + 1].CenterId)) last++;
            return (all[first].Start, all[last].End);
        }
        return null;
    }

    /// <summary>The long stay around a body that holds the date, or null.</summary>
    private static (double Start, double End)? StayAround(PathTrack track, string bodyId, double jdNow)
    {
        foreach (var (start, end, center) in MissionPace.LongStays(track))
            if (center == bodyId && start <= jdNow && jdNow <= end) return (start, end);
        return null;
    }

    /// <summary>The most the path may turn between the two halves of a piece of the whole path's orbits.</summary>
    private static readonly double OrbitTurnTangent = Math.Tan(2.0 * Math.PI / 180);

    /// <summary>
    /// Every orbit of a long stay around a body, for the view of the whole path: pairs of points in AU from the body's center, built once. Each piece is cut
    /// where the path turns by 2 degrees, so they look round from any distance (a piece is off by under a 400th of its distance from the body, near a
    /// close pass of Saturn a pixel when Saturn fills the view), and Cassini's 294 orbits take some 40,000 pieces. The track must be centered on the body between the dates.
    /// <para>
    /// Only tracked stretches are drawn. Dashes are sized for the camera, and these lines are not built again when it moves: <see cref="DashedOrbits"/> draws the others.
    /// </para>
    /// </summary>
    public static IReadOnlyList<Vector3d> Orbits(PathTrack track, string bodyId, double jdFrom, double jdTo, Func<string, double, Vector3d> bodyPositionAt) =>
        OrbitsDated(track, bodyId, jdFrom, jdTo, bodyPositionAt).ConvertAll(p => p.At);

    internal static List<Point> OrbitsDated(PathTrack track, string bodyId, double jdFrom, double jdTo, Func<string, double, Vector3d> bodyPositionAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        // No craft: the whole of it is "past", and every piece is cut by how much the path turns and by its distance from the body only.
        var builder = new Builder(track, bodyId, double.NegativeInfinity, bodyPositionAt, new PathView(), [], ShortestAu, null, OrbitTurnTangent);
        foreach (var (start, end, label, center) in track.Stretches)
        {
            double from = Math.Max(start, jdFrom), to = Math.Min(end, jdTo);
            if (from < to && center == bodyId && label.IsSolid()) builder.Add(from, to, solid: true);
        }
        return builder.Future;
    }

    /// <summary>
    /// The path of a craft that the view does not follow, between two dates, as seen from the frame of the one it does follow: pairs of points in AU from the
    /// frame's center, all of one kind, with no craft on them. Stretches centered elsewhere are drawn as seen from the frame too. Tracked stretches are solid and
    /// the others dashed, as always.
    /// </summary>
    /// <param name="placed">Where to draw a place on the path of a date, if not where it was: as the followed craft's line places its own (<see cref="MissionLine.Placed"/>).</param>
    internal static (List<Point> Points, double Clearance) BuildPlain(PathTrack track, string frameBodyId, double jdFrom, double jdTo,
        Func<string, double, Vector3d> bodyPositionAt, PathView view, Dictionary<double, Point>? known = null, Func<double, Vector3d, Vector3d>? placed = null)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        var builder = new Builder(track, frameBodyId, double.NegativeInfinity, bodyPositionAt, view, known ?? [], ShortestAu, placed);
        foreach (var (start, end, label, _) in track.Stretches)
        {
            double from = Math.Max(start, jdFrom), to = Math.Min(end, jdTo);
            if (from < to) builder.Add(from, to, label.IsSolid());
        }
        return (builder.Future, builder.Clearance);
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
    /// <param name="shortestAu">Pieces are not cut shorter than this.</param>
    /// <param name="placed">Where to draw a place on the path of a date, if not where it was.</param>
    /// <param name="kept">
    /// Runs of whole stretches, inside the dates drawn, whose pieces are already made (<see cref="StayLine"/>): they are put in their place, in the past and
    /// the future as given, and not built.
    /// </param>
    /// <param name="fromMoon">How far a place of the path is from the moon that the craft passes (<see cref="MoonPasses"/>): near it the pieces are as short as near the body that the line is around.</param>
    /// <returns>
    /// The line, and how near the camera is to any dashed stretch. The dashes keep nearly the same size on screen until the camera has moved by
    /// a fair part of that distance. Infinite if nothing is dashed.
    /// </returns>
    internal static (List<Point> Past, List<Point> Future, double Clearance) BuildDated(PathTrack track, string frameBodyId, double jdNow, double jdFrom, double jdTo,
        Func<string, double, Vector3d> bodyPositionAt, PathView view, Dictionary<double, Point>? known = null, double shortestAu = ShortestAu,
        Func<double, Vector3d, Vector3d>? placed = null, IReadOnlyList<(double From, double To, List<Point> Past, List<Point> Future)>? kept = null,
        Func<double, Vector3d, double>? fromMoon = null)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(frameBodyId);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        var builder = new Builder(track, frameBodyId, jdNow, bodyPositionAt, view, known ?? [], shortestAu, placed, fromMoon: fromMoon);
        foreach (var (start, end, label, center) in track.Stretches)
        {
            if (kept is not null && Kept(kept, start, end) is { } run)
            {
                if (start == run.From) builder.Insert(run.Past, run.Future);
                continue;
            }
            double from = Math.Max(start, jdFrom), to = Math.Min(end, jdTo);
            if (from < to && Shows(frameBodyId, center)) builder.Add(from, to, label.IsSolid());
            else if (from < to && frameBodyId == MoonId && center == EarthId)
                foreach (var way in track.WaysToTheMoon)
                    if (Math.Max(from, way.From) is var first && Math.Min(to, way.To) is var last && first < last) builder.Add(first, last, label.IsSolid());
        }
        return (builder.Past, builder.Future, builder.Clearance);
    }

    private static (double From, double To, List<Point> Past, List<Point> Future)? Kept(
        IReadOnlyList<(double From, double To, List<Point> Past, List<Point> Future)> kept, double start, double end)
    {
        foreach (var run in kept)
            if (run.From <= start && end <= run.To) return run;
        return null;
    }

    /// <summary>
    /// Pieces of a line built with no craft (a <see cref="BuildDated"/> with the date at minus infinity), cut again as a build with the craft would cut them:
    /// near the craft they are shorter, and the one it is on is cut at it. A build with the craft cuts wherever one without it does, so this is the same as
    /// that build. The pieces are pairs; each is given with the point halfway along it. One that is short beside its distance from the craft stays as it is, which is most of them.
    /// </summary>
    internal static (List<Point> Past, List<Point> Future) Refine(PathTrack track, string frameBodyId, double jdNow, Func<string, double, Vector3d> bodyPositionAt,
        Dictionary<double, Point> known, double shortestAu, Point[] pieces, Point[] middles, Vector3d craft)
    {
        var builder = new Builder(track, frameBodyId, jdNow, bodyPositionAt, new PathView(), known, shortestAu, null);
        for (int k = 0; k < middles.Length; k++)
        {
            Point a = pieces[2 * k], middle = middles[k], b = pieces[2 * k + 1];
            double length = (middle.At - a.At).Length + (b.At - middle.At).Length;
            double near = Math.Min((middle.At - craft).Length, Math.Min((a.At - craft).Length, (b.At - craft).Length));
            bool isOn = a.Jd <= jdNow && jdNow <= b.Jd;
            if (!isOn && middle.Jd == MiddleJd(a, b) && length <= SolidStep * near) // a middle that is not known is given as the start
            {
                builder.Keep(a, b);
                continue;
            }
            known.TryAdd(a.Jd, a);
            if (middle.Jd == MiddleJd(a, b)) known.TryAdd(middle.Jd, middle);
            known.TryAdd(b.Jd, b);
            builder.Refine(a, b);
        }
        return (builder.Past, builder.Future);
    }

    /// <summary>
    /// A dashed stretch as seen from the frame's center, as a build of the whole line draws it, with each dash that the craft is not on taken from <paramref name="kept"/>
    /// (<see cref="StayDashes"/>). Where the dashes lie is chosen again for the camera each time, from the points in <paramref name="known"/>.
    /// </summary>
    /// <param name="kept">The pieces of a dash between two points, and how near the camera is to it if it is drawn with fewer pieces (infinite if it is not).</param>
    internal static (List<Point> Past, List<Point> Future, double Clearance) BuildDashes(PathTrack track, string frameBodyId, double jdNow, double jdFrom, double jdTo,
        Func<string, double, Vector3d> bodyPositionAt, PathView view, Dictionary<double, Point> known, double shortestAu,
        Func<Point, Point, (IReadOnlyList<Point> Pieces, double Away)> kept)
    {
        var builder = new Builder(track, frameBodyId, jdNow, bodyPositionAt, view, known, shortestAu, null) { KeptDash = kept };
        builder.Add(jdFrom, jdTo, solid: false);
        return (builder.Past, builder.Future, builder.Clearance);
    }

    /// <summary>The pieces of one dash between two dates as seen from the frame's center, with no craft on it. They depend on the path alone, and not on the camera.</summary>
    internal static List<Point> DashPieces(PathTrack track, string frameBodyId, double jdFrom, double jdTo, Func<string, double, Vector3d> bodyPositionAt,
        Dictionary<double, Point> known, double shortestAu)
    {
        var builder = new Builder(track, frameBodyId, double.NegativeInfinity, bodyPositionAt, new PathView(), known, shortestAu, null);
        builder.AddDash(jdFrom, jdTo);
        return builder.Future;
    }

    /// <summary>The date halfway along a piece, as a build cuts it.</summary>
    internal static double MiddleJd(Point a, Point b) => a.Jd + (b.Jd - a.Jd) / 2;

    private sealed class Builder
    {
        private readonly PathTrack _track;
        private readonly string _frame;
        private readonly double _now;
        private readonly Func<string, double, Vector3d> _bodies;
        private readonly PathView _view;
        private readonly Dictionary<double, Point> _known;
        private readonly double _shortest;
        private readonly Func<double, Vector3d, Vector3d>? _placed;
        private readonly Func<double, Vector3d, double>? _fromMoon;
        private readonly Point? _craft;

        private readonly double _maxTurn;
        private readonly IReadOnlyList<(double Start, double End, string CenterId)> _smallStays;
        private readonly IReadOnlyList<(double Start, double End, string CenterId)> _longStays;
        private IReadOnlyList<(double Start, double End, string CenterId)>? _tightStays;
        private readonly bool _loops, _isAllAtASmallWorld;
        private double _halfTurn = double.PositiveInfinity; // in days, of the quickest orbit around the frame's body among those being cut

        /// <summary>
        /// In a stay at a small world, seen from the Sun, the path is that of the world: the craft goes round it by some km while both go a billion. Cut for the distance between
        /// the two, the line would have millions of pieces.
        /// <para>The same goes for such a craft's passes of other small worlds: the path hardly bends there. And for a lander whose own path is all at one, though it takes only hours: Philae and MASCOT.</para>
        /// </summary>
        private bool IsAtASmallWorld(double jd) => ((_smallStays.Count > 0 || _isAllAtASmallWorld) && ViewLimits.IsSmall(_track.CenterIdAt(jd), out _)) || IsInATightStay(jd);

        /// <summary>The same for a long stay whose orbits keep close to the planet (<see cref="MissionPace.TightStays"/>).</summary>
        /// Asked only inside a long stay, so that a line that does not reach one never waits for its farthest points.
        private bool IsInATightStay(double jd)
        {
            bool inOne = false;
            foreach (var (start, end, _) in _longStays) inOne |= start <= jd && jd <= end;
            if (!inOne) return false;
            foreach (var (start, end, _) in _tightStays ??= MissionPace.TightStays(_track))
                if (start <= jd && jd <= end) return true;
            return false;
        }

        public Builder(PathTrack track, string frame, double now, Func<string, double, Vector3d> bodies, PathView view, Dictionary<double, Point> known, double shortestAu,
            Func<double, Vector3d, Vector3d>? placed, double? maxTurnTangent = null, Func<double, Vector3d, double>? fromMoon = null)
        {
            _fromMoon = fromMoon;
            (_track, _frame, _now, _bodies, _view, _known, _shortest, _placed) = (track, frame, now, bodies, view, known, ShortestFrom(frame, shortestAu), placed);
            // Seen from the Sun, or from Earth for a mission to the Moon (the whole path, PathTrack.WholeFrameId), the stays at other bodies are drawn along with them; a stay
            // around the frame's own body, as Chandrayaan-3's orbits of Earth seen from Earth, is drawn as any other part.
            bool whole = frame == SunId || frame == track.WholeFrameId;
            _smallStays = whole ? MissionPace.SmallStays(track).Where(s => s.CenterId != frame).ToList() : [];
            _isAllAtASmallWorld = whole && track.Stretches.All(s => ViewLimits.IsSmall(s.CenterId, out _));
            _longStays = whole ? MissionPace.LongStays(track).Where(s => s.CenterId != frame).ToList() : [];
            // A craft that stays at a small world, or in a tight orbit of a planet, goes round the Sun many times on its way (MESSENGER some fifteen). Whether a stay is
            // tight waits for its farthest points, found on another thread, except at the Moon, where it is known at once (GRAIL's year, seen from Earth).
            _loops = _smallStays.Count > 0 || (_longStays.Count > 0 && (_longStays.Any(s => MissionPace.IsTightAtOnce(s.CenterId))
                || (PathExtent.HasOrbitsReady(track) && MissionPace.TightStays(track).Count > 0)));
            _maxTurn = maxTurnTangent ?? MaxTurnTangent;
            if (track.Covers(now)) _craft = At(now);
        }

        public List<Point> Past { get; } = [];
        public List<Point> Future { get; } = [];

        public double Clearance { get; private set; } = double.PositiveInfinity;

        /// <summary>Where the pieces of a dash that the craft is not on come from, if they are kept; null to work them out.</summary>
        public Func<Point, Point, (IReadOnlyList<Point> Pieces, double Away)>? KeptDash { get; init; }

        /// <summary>Pieces made before, in their place.</summary>
        public void Insert(List<Point> past, List<Point> future)
        {
            Past.AddRange(past);
            Future.AddRange(future);
        }

        /// <summary>A solid piece that a build with no craft did not cut, cut as this build would.</summary>
        public void Refine(Point a, Point b) => Solid(a, b);

        /// <summary>A piece that this build would not cut either.</summary>
        public void Keep(Point a, Point b) => Draw(a, b);

        public void Add(double from, double to, bool solid)
        {
            _halfTurn = HalfTurnIn(from, to);
            Point a = At(from), b = At(to);
            if (solid)
            {
                Solid(a, b);
                return;
            }
            // Turns around the Sun that lie on each other are cut in the same places, if an eighth of a turn has room for a dash.
            if (_frame == SunId && _track.SameDirections is { Count: > 1 } cuts && Pixels(At(cuts[0]), At(cuts[1])) >= 4 * SmallestGapPixels)
                foreach (double cut in cuts)
                {
                    if (cut <= a.Jd || cut >= to) continue;
                    var next = At(cut);
                    Dashes(a, next);
                    a = next;
                }
            Dashes(a, b);
        }

        public void AddDash(double from, double to)
        {
            _halfTurn = HalfTurnIn(from, to);
            Dash(At(from), At(to));
        }

        /// <summary>Half of the shortest turn around the frame's body that a craft makes between two dates of a stay there, in days; infinite if it is on no such stay.</summary>
        private double HalfTurnIn(double from, double to)
        {
            double least = double.PositiveInfinity;
            if (_frame == SunId) return least;
            foreach (var (start, end, center) in MissionPace.LongStays(_track).Concat(MissionPace.SmallStays(_track)))
            {
                if (center != _frame || end <= from || start >= to) continue;
                foreach (var trip in _track.TripsIn((start, end)))
                    if (trip.GoesRound && trip.To > from && trip.From < to) least = Math.Min(least, trip.TurnDays / 2);
            }
            return least;
        }

        /// <summary>
        /// Whether a piece is more than half an orbit, however short it looks. The line of a stay goes from one farthest point to another, two orbits on: that piece's ends and its middle are
        /// all at about the same place, and it was taken for a short one (Magellan's orbits were two straight lines).
        /// </summary>
        private bool GoesRound(Point a, Point b) => b.Jd - a.Jd > _halfTurn;

        private Point At(double jd)
        {
            if (_known.TryGetValue(jd, out var point)) return point;
            var at = PositionIn(_track, _frame, jd, _bodies);
            double fromMoon = _fromMoon?.Invoke(jd, at) ?? double.PositiveInfinity;
            if (_placed is not null) at = _placed(jd, at);
            double fromCenter = Math.Min(at.Length, fromMoon);
            // Seen from the Sun near a planet, or from Earth near the Moon, the pieces are as short as they are seen from that body, but in a stay that is drawn along with it.
            string center = _track.CenterIdAt(jd);
            if ((_frame == SunId || (_frame == EarthId && center == MoonId)) && center != _frame && !IsAtASmallWorld(jd))
                fromCenter = Math.Min(fromCenter, Math.Max(_track.RelativeAt(jd).Length, _loops ? PassedAu : 0));
            return _known[jd] = new Point(jd, at, fromCenter);
        }

        private Point Middle(Point a, Point b) => At(MiddleJd(a, b));

        private bool HasCraft(Point a, Point b) => _craft is not null && a.Jd <= _now && _now <= b.Jd;

        private bool CanCut(Point a, Point middle, Point b) =>
            (middle.At - a.At).Length + (b.At - middle.At).Length > _shortest && a.Jd < middle.Jd && middle.Jd < b.Jd;

        private void Solid(Point a, Point b)
        {
            var middle = Middle(a, b);
            // In a tight stay seen from the Sun the craft goes round within 50,000 km of the planet, under a pixel from any distance the Sun's frame is used at: its turns are
            // not followed, or thousands of orbits would be (MESSENGER: 122,582 points and 75 ms a build), only its way along with the planet.
            if (GoesRound(a, b) || CanCut(a, middle, b) && (HasCraft(a, b) || (!(_longStays.Count > 0 && IsInATightStay(a.Jd) && IsInATightStay(b.Jd)) && Turns(a, middle, b)) ||
                (middle.At - a.At).Length + (b.At - middle.At).Length > Math.Min(Longest(a), Math.Min(Longest(middle), Longest(b)))))
            {
                Solid(a, middle);
                Solid(middle, b);
            }
            else Draw(a, b);
        }

        /// <summary>Draws one dash with half a gap on each side, or cuts the piece in two, or leaves it open.</summary>
        private void Dashes(Point a, Point b)
        {
            Point middle = Middle(a, b), early = Middle(a, middle), late = Middle(middle, b);
            Clearance = Math.Min(Clearance, Math.Min(FromEye(a).Length, Math.Min(FromEye(middle).Length, FromEye(b).Length)));
            bool hasCraft = HasCraft(a, b);
            bool goesRound = GoesRound(a, b);
            if (goesRound || CanCut(a, middle, b))
            {
                double pixels = Pixels(a, early) + Pixels(early, middle) + Pixels(middle, late) + Pixels(late, b);
                if (goesRound || pixels >= (hasCraft ? LargestCraftDashPixels : LargestDashPixels) || !hasCraft && HasRoom(a, middle) && HasRoom(middle, b))
                {
                    Dashes(a, middle);
                    Dashes(middle, b);
                    return;
                }
            }

            if (hasCraft)
            {
                // It reaches the craft from both sides. Near an end of the piece it goes halfway on to that end, so a gap is left there too.
                Dash(early.Jd <= _now ? early : At(a.Jd + (_now - a.Jd) / 2), late.Jd >= _now ? late : At(_now + (b.Jd - _now) / 2));
                return;
            }
            double eighth = (b.Jd - a.Jd) / 8;
            foreach (var (from, to) in DashPlaces)
            {
                Point start = At(a.Jd + from * eighth), end = At(a.Jd + to * eighth);
                if (!IsOpen(a, start) || !IsOpen(end, b)) continue;
                if (KeptDash is null)
                {
                    Dash(start, end);
                    return;
                }
                var (pieces, away) = KeptDash(start, end);
                (end.Jd <= _now ? Past : Future).AddRange(pieces);
                Clearance = Math.Min(Clearance, away);
                return;
            }
        }

        /// <summary>Whether a piece has room for a dash in its middle half.</summary>
        private bool HasRoom(Point a, Point b)
        {
            var middle = Middle(a, b);
            return IsOpen(a, Middle(a, middle)) && IsOpen(Middle(middle, b), b);
        }

        private bool IsOpen(Point a, Point b) => Pixels(a, b) >= SmallestGapPixels;

        private Vector3d FromEye(Point p) => p.At - _view.Eye;

        /// <summary>How far apart two points are on screen. Away from the middle of the view they show a little farther apart.</summary>
        private double Pixels(Point a, Point b)
        {
            Vector3d first = FromEye(a), second = FromEye(b);
            return Math.Atan2(Vector3d.Cross(first, second).Length, Vector3d.Dot(first, second)) * _view.PixelsPerRadian;
        }

        private void Dash(Point a, Point b)
        {
            var middle = Middle(a, b);
            if (GoesRound(a, b) || CanCut(a, middle, b) && Turns(a, middle, b))
            {
                Dash(a, middle);
                Dash(middle, b);
            }
            else Draw(a, b);
        }

        /// <summary>Adds a piece to the past or the future, or to both if the craft is on it.</summary>
        private void Draw(Point a, Point b)
        {
            if (HasCraft(a, b))
            {
                Add(Past, a, _craft!.Value);
                Add(Future, _craft.Value, b);
            }
            else Add(b.Jd <= _now ? Past : Future, a, b);
        }

        private static void Add(List<Point> side, Point a, Point b)
        {
            if (a.Jd == b.Jd) return;
            side.Add(a);
            side.Add(b);
        }

        /// <summary>The longest a solid piece here may be, for its distance from the craft, the frame's center and the body being passed.</summary>
        private double Longest(Point p)
        {
            double fromCraft = _craft is { } craft ? (p.At - craft.At).Length : double.PositiveInfinity;
            return SolidStep * Math.Min(fromCraft, p.FromCenter);
        }

        private bool Turns(Point a, Point middle, Point b)
        {
            Vector3d first = middle.At - a.At, second = b.At - middle.At;
            double most = _maxTurn;
            if (_loops)
            {
                double away = _craft is { } craft ? (middle.At - craft.At).Length / middle.At.Length : double.PositiveInfinity;
                most = away < NearInSunDistances ? _maxTurn : away < 1 ? AwayTurnTangent : FarTurnTangent;
            }
            return !(Vector3d.Cross(first, second).Length <= most * Vector3d.Dot(first, second));
        }
    }
}
