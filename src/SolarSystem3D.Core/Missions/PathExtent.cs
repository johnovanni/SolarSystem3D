using System.Globalization;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>How far a spacecraft's path reaches, for the view of the whole path.</summary>
public sealed class PathExtent
{
    /// <summary>Jupiter's greatest distance from the Sun: the least the view shows, for a mission that goes there.</summary>
    private const double JupiterAu = 5.46;
    /// <summary>A path that goes farther out than this has left the orbits of the inner planets, in AU.</summary>
    private const double BeyondMarsAu = 2;

    /// <summary>
    /// The greatest distance from the Sun of the planets inside Jupiter's orbit, in AU. A mission that visits only these is framed by the orbit of
    /// the farthest one it visits (Mars, for the Mars missions), not by Jupiter's, which would leave its path small in the middle of the view.
    /// </summary>
    private static readonly Dictionary<string, double> InnerPlanetAu = new() { ["199"] = 0.467, ["299"] = 0.729, ["399"] = 1.017, ["499"] = 1.666 };

    private const double StepDays = 30;

    /// <summary>The same for a mission that stays near Earth, whose whole path is seen from Earth: a trip to the Moon and back takes days.</summary>
    private const double NearEarthStepDays = 0.1;

    /// <summary>The Moon's greatest distance from Earth, in AU (406,000 km): the least that the view of such a mission shows.</summary>
    private const double MoonOrbitAu = 406_000 / 149_597_870.7;

    /// <summary>A sample of a long stay in orbit every 6 hours, kept if it is the farthest out in one of 400 directions.</summary>
    private const double OrbitStepDays = 0.25;
    private const int OrbitDirections = 400;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly List<(double Jd, Vector3d At)> _path = [];
    private readonly Vector3d[] _orbit;
    private readonly IReadOnlyList<(double Start, double End, string CenterId)> _stays;
    private readonly Orbits _orbits;

    /// <summary>
    /// The orbits of a track's long stays and their lines, worked out once for each track, on whichever thread asks first (<see cref="FindOrbits"/>):
    /// they depend on the track alone. A view of the whole path made later for the same track finds them ready.
    /// </summary>
    private sealed class Orbits(PathTrack track)
    {
        public readonly Lazy<IReadOnlyList<OrbitFrame>> Frames = new(() => FindFrames(track), LazyThreadSafetyMode.ExecutionAndPublication);
        public readonly ConcurrentDictionary<OrbitFrame, IReadOnlyList<Vector3d>> Lines = new();
    }

    private static readonly ConditionalWeakTable<PathTrack, Orbits> OrbitsOf = new();

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public PathExtent(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        _track = track;
        _bodyPositionAt = bodyPositionAt;
        double radius = OrbitRadiusAu(track, bodyPositionAt);
        _orbit = Enumerable.Range(0, 48)
            .Select(k => new Vector3d(Math.Cos(k * Math.Tau / 48), Math.Sin(k * Math.Tau / 48), 0) * radius).ToArray();

        // A sample every 30 days, and the edges of every gap, which a sample can miss by weeks: the last place before the craft went into orbit
        // and the first after it. (The end of the path is held by FlownBy itself, once the date reaches it.)
        var dates = new List<double>();
        double step = track.WholeFrameId == PathLines.SunId ? StepDays : NearEarthStepDays;
        for (double jd = track.StartJd; jd < track.EndJd; jd += step) dates.Add(jd);
        foreach (var (before, after) in track.Stretches.Zip(track.Stretches.Skip(1)).Where(p => p.First.End != p.Second.Start))
            dates.AddRange([before.End, after.Start]);
        foreach (double jd in dates.Order().Distinct())
            if (track.Covers(jd)) _path.Add((jd, At(jd))); // not in a gap, where the craft is in orbit and there is no path
        ViewDirection = RideCamera.WholePathDirection(At(track.EndJd));
        _stays = MissionPace.LongStays(track);
        _orbits = OrbitsOf.GetValue(track, t => new Orbits(t));
    }

    /// <summary>
    /// Works out the orbits that frame the whole path in each long stay of a track, and the lines of all of them (<see cref="OrbitLines"/>), so that the
    /// first view of the whole path there does not wait for them: about a tenth of a second for Cassini's 13 years at Saturn. It may run on any thread,
    /// and does nothing for a track with no long stay. Lines that would need where a body is are left to be made when they are shown.
    /// </summary>
    public static void FindOrbits(PathTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (MissionPace.LongStays(track).Count == 0) return;
        var orbits = OrbitsOf.GetValue(track, t => new Orbits(t));
        foreach (var frame in orbits.Frames.Value)
        {
            if (orbits.Lines.ContainsKey(frame)) continue;
            try { orbits.Lines.TryAdd(frame, Lines(track, frame, NoBody)); }
            catch (NoBodyException) { } // not centered on the body all through: made on the thread that shows it
        }
    }

    /// <summary>Whether the orbits of every long stay of a track and their lines are ready (<see cref="FindOrbits(PathTrack)"/>). True for a track with none.</summary>
    public static bool HasOrbitsReady(PathTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (MissionPace.LongStays(track).Count == 0) return true;
        return OrbitsOf.TryGetValue(track, out var orbits) && orbits.Frames.IsValueCreated && orbits.Frames.Value.All(orbits.Lines.ContainsKey);
    }

    /// <summary>
    /// Every orbit of one of this path's long stays, for the view of the whole path (<see cref="PathLines.Orbits"/>, from the arrival to the end of the
    /// stay or of the path): made once for the track, in the background if <see cref="FindOrbits(PathTrack)"/> has run, and then the same list.
    /// </summary>
    public IReadOnlyList<Vector3d> OrbitLines(OrbitFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return _orbits.Lines.TryGetValue(frame, out var lines) ? lines : _orbits.Lines.GetOrAdd(frame, Lines(_track, frame, _bodyPositionAt));
    }

    private static IReadOnlyList<Vector3d> Lines(PathTrack track, OrbitFrame frame, Func<string, double, Vector3d> bodyPositionAt)
    {
        double last = Math.Min(frame.EndJd, track.EndJd);
        if (frame.DrawnEvery == 1) return PathLines.Orbits(track, frame.BodyId, frame.ArrivalJd, last, bodyPositionAt);
        var ends = track.ApoapsesIn(MissionPace.LongStays(track).Select(s => (s.Start, s.End)).First(s => s.Start <= frame.ArrivalJd && frame.EndJd <= s.End));
        var lines = new List<Vector3d>();
        var all = ends.ToList();
        foreach (double from in frame.Drawn)
        {
            int k = all.BinarySearch(from);
            double to = k >= 0 && k + 1 < ends.Count ? ends[k + 1] : k < 0 && ~k < ends.Count ? ends[~k] : last;
            lines.AddRange(PathLines.Orbits(track, frame.BodyId, from, Math.Min(to, last), bodyPositionAt));
        }
        return lines;
    }

    /// <summary>The most orbits of a stay that the whole path draws: Cassini's 294 all.</summary>
    public const int MostOrbitsDrawn = 300;

    /// <summary>1 for up to <see cref="MostOrbitsDrawn"/> orbits; else the least of 2, 5, 10, 20, 50 and so on that leaves no more than that.</summary>
    internal static int DrawnEveryOf(int orbits)
    {
        for (int every = 1, k = 0; ; k++)
        {
            if (orbits <= MostOrbitsDrawn * every) return every;
            every = (k % 3) switch { 0 => every * 2, 1 => every / 2 * 5, _ => every * 2 };
        }
    }

    /// <summary>For the lines made in the background, which have no solar system to ask: a stay centered on its body all through never asks.</summary>
    private static Vector3d NoBody(string id, double jd) => throw new NoBodyException();

    private sealed class NoBodyException : Exception;

    /// <summary>The direction to look in to see this path from the side. It is the same on every date, so the view is always the same way up and round.</summary>
    public Vector3d ViewDirection { get; }

    /// <summary>
    /// The direction to look in on a date: <see cref="ViewDirection"/>, but for a long stay whose orbits all lie about in one plane that it would see nearly from the edge,
    /// square to that plane. Juno's orbits over Jupiter's poles would be one narrow bundle; from there they open like a fan. (Cassini's lie in many planes, and Galileo's are seen well.)
    /// </summary>
    public Vector3d ViewDirectionAt(double jdTT) => OrbitsAt(jdTT) is { Facing: { } facing } && IsEdgeOn(facing) ? facing : ViewDirection;

    /// <summary>Whether <see cref="ViewDirectionAt"/> is not the same on every date.</summary>
    public bool TurnsForOrbits => _stays.Count > 0 && _orbits.Frames.Value.Any(f => f.Facing is { } facing && IsEdgeOn(facing));

    /// <summary>Whether the usual direction is within 15 degrees of the plane that this one is square to.</summary>
    private bool IsEdgeOn(Vector3d facing) => Math.Abs(Vector3d.Dot(ViewDirection, facing)) < Math.Sin(15 * Frames.Deg);

    /// <summary>
    /// The body the whole path is seen from (<see cref="PathTrack.WholeFrameId"/>): the Sun, or Earth for a mission that stays near it. <see cref="FlownBy"/> is from its center.
    /// </summary>
    public string FrameBodyId => _track.WholeFrameId;

    /// <summary>
    /// Points from the center of <see cref="FrameBodyId"/> that the view must hold on a date: first the 48 points of the orbit that frames the path, then the path flown so far.
    /// </summary>
    public IEnumerable<Vector3d> FlownBy(double jdTT)
    {
        foreach (var p in _orbit) yield return p;
        foreach (var (jd, at) in _path)
        {
            if (jd > jdTT) break;
            yield return at;
        }
        if (jdTT >= _track.StartJd && _track.Covers(Math.Min(jdTT, _track.EndJd))) yield return At(Math.Min(jdTT, _track.EndJd));
    }

    /// <summary>The orbit of the farthest planet that the path visits, if all of them are inside Jupiter's orbit, or how far out the path goes if that is far beyond them, and otherwise Jupiter's; the Moon's for a mission that stays near Earth.</summary>
    private static double OrbitRadiusAu(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
    {
        if (track.WholeFrameId == PathLines.EarthId) return MoonOrbitAu; // a mission to the Moon is framed by the Moon's orbit around Earth
        // A small world that is only passed frames nothing: the Vegas pass Halley's Comet near Venus's orbit.
        var planets = track.Stretches.Select(s => s.CenterId).Where(id => id != "10" && !SmallWorlds.SmallWorldCatalog.TryGet(id, out _)).Distinct().ToList();
        // A craft that stays at an asteroid or a comet goes as far out as that does.
        if (MissionPace.SmallStays(track).Count > 0) return Math.Max(Farthest(), InnerPlanetAu["399"]);
        if (planets.Count == 0 || !planets.All(InnerPlanetAu.ContainsKey)) return JupiterAu;
        // Nor does one that goes far beyond the planets it passes stay near their orbits: Lucy passes only Earth, and goes as far out as Jupiter.
        return Farthest() is > BeyondMarsAu and var far ? far : planets.Max(id => InnerPlanetAu[id]);

        double Farthest()
        {
            double farthest = 0;
            for (double jd = track.StartJd; jd < track.EndJd; jd += StepDays)
                if (track.Covers(jd)) farthest = Math.Max(farthest, track.HeliocentricAt(jd, id => bodyPositionAt(id, jd)).Length);
            return farthest;
        }
    }

    /// <summary>
    /// What frames the view of the whole path on this date when the craft is in a long stay in orbit, more than <see cref="MissionPace.OrbitStayDays"/>
    /// centered on one body: all of its orbits there, from the arrival on, so that the view does not grow orbit by orbit. Also after the path ends in
    /// such a stay, as Cassini's does at Saturn. Null before the arrival, and for a path with no long stay (the Voyagers, the Mars missions): the view is
    /// then framed by <see cref="FlownBy"/>, which is the same as before. Worked out the first time a date in or after a stay is asked for.
    /// <para>
    /// In a hole in the path around a planet, as in Magellan's tapes, the stay before it there frames the view, or the next one if none came before; a run between two
    /// stays there, too short to be one, is framed by the stay before it; a stay that begins after such a hole frames it from its start. Otherwise the view would swing out
    /// to the Sun and back at every hole.
    /// </para>
    /// </summary>
    public OrbitFrame? OrbitsAt(double jdTT)
    {
        foreach (var (start, end, _) in _stays)
            if (jdTT >= start && (jdTT <= end || end >= _track.EndJd))
                return _orbits.Frames.Value.FirstOrDefault(f => f.EndJd == end) is { } o && (jdTT >= o.ArrivalJd || AfterAHole(start)) ? o : null;
        if (_stays.Count == 0 || jdTT <= _track.StartJd || jdTT >= _track.EndJd) return null;
        bool gap = _track.IsInGap(jdTT);
        string body = gap ? _track.GapCenterIdAt(jdTT) : _track.CenterIdAt(jdTT);
        var there = _orbits.Frames.Value.Where(f => f.BodyId == body).ToList();
        var before = there.LastOrDefault(f => f.EndJd <= jdTT);
        // A short run between two holes, too short to be a stay, as in Magellan's last days, is framed as the holes are; a flyby before the first stay is not.
        return gap ? before ?? there.FirstOrDefault(f => f.ArrivalJd >= jdTT) : before is not null && there.Any(f => f.ArrivalJd >= jdTT) ? before : null;
    }

    /// <summary>Whether a stay begins where a hole in the path ends.</summary>
    private bool AfterAHole(double start) => _track.IsInGap(start - 1 / 1440.0);

    /// <summary>
    /// The orbits of each long stay: from the first closest approach to the body in the stay, the arrival (Cassini's orbit insertion, July 1, 2004), to the
    /// end of the stay. Of a sample every <see cref="OrbitStepDays"/>, only those that are farthest out in one of <see cref="OrbitDirections"/> directions
    /// are kept: they need the camera as far back as all of the orbits do, within a fraction of a percent, and are quick to fit.
    /// </summary>
    private static IReadOnlyList<OrbitFrame> FindFrames(PathTrack track)
    {
        var frames = new List<OrbitFrame>();
        foreach (var (start, end, center) in MissionPace.LongStays(track))
        {
            double arrival = FirstClosest(track, start, end);
            var samples = new List<Vector3d>();
            for (double jd = arrival; jd < end; jd += OrbitStepDays)
                if (track.Covers(jd)) samples.Add(track.RelativeAt(jd)); // a gap has no position
            // Just before the end: there the path may go on from another center, as from Earth's when a craft leaves the Moon.
            samples.Add(track.RelativeAt(end >= track.EndJd ? end : Math.Max(arrival, end - 1.0 / 86_400)));

            var kept = new SortedSet<int> { Enumerable.Range(0, samples.Count).MaxBy(k => samples[k].LengthSquared) };
            double golden = Math.PI * (3 - Math.Sqrt(5));
            for (int d = 0; d < OrbitDirections; d++)
            {
                double z = 1 - (2 * d + 1.0) / OrbitDirections, r = Math.Sqrt(1 - z * z);
                var way = new Vector3d(r * Math.Cos(golden * d), r * Math.Sin(golden * d), z);
                int best = 0;
                double most = double.NegativeInfinity;
                for (int k = 0; k < samples.Count; k++)
                {
                    double along = Vector3d.Dot(samples[k], way);
                    if (along > most) (most, best) = (along, k);
                }
                kept.Add(best);
            }
            // Thousands of orbits (MESSENGER's 4,000 at Mercury) would take seconds to draw and hide the planet: every n-th one is drawn then.
            var ends = track.ApoapsesIn((start, end)).Where(jd => jd > arrival).ToList();
            int count = ends.Count + 1, every = DrawnEveryOf(count);
            double[] starts = [arrival, .. ends];
            frames.Add(new OrbitFrame(center, arrival, end, kept.Select(k => samples[k]).ToArray())
            {
                Facing = Facing(samples), OrbitCount = count, DrawnEvery = every,
                Drawn = every == 1 ? [] : starts.Where((_, k) => k % every == 0).ToArray(), Starts = every == 1 ? [] : starts.ToList(),
            });
        }
        return frames;
    }

    /// <summary>
    /// The direction square to the plane of the orbits, looking down on the planets, if they all lie about in one; otherwise null. Each step between two samples has the direction
    /// square to it and the center. In one plane these are all the same, and their mean is as long as they are.
    /// </summary>
    private static Vector3d? Facing(IReadOnlyList<Vector3d> samples)
    {
        const double onePlane = 0.95;
        var sum = Vector3d.Zero;
        for (int k = 1; k < samples.Count; k++) sum += Vector3d.Cross(samples[k - 1], samples[k]).Normalized();
        if (sum.Length < onePlane * (samples.Count - 1)) return null;
        return sum.Normalized() * (sum.Z > 0 ? -1 : 1);
    }

    /// <summary>The first closest approach to the center in a stay: where the distance first stops falling, found to about a second.</summary>
    private static double FirstClosest(PathTrack track, double start, double end)
    {
        double Distance(double jd) => track.RelativeAt(jd).Length;
        const double step = 1 / 24.0;
        double at = start;
        while (at + step < end && Distance(at + step) < Distance(at)) at += step;
        double low = Math.Max(start, at - step), high = Math.Min(end, at + step);
        while (high - low > 1e-5)
        {
            double a = low + (high - low) / 3, b = high - (high - low) / 3;
            if (Distance(a) < Distance(b)) high = b;
            else low = a;
        }
        return (low + high) / 2;
    }

    private Vector3d At(double jd) => PathLines.PositionIn(_track, _track.WholeFrameId, jd, _bodyPositionAt);
}

/// <summary>What frames the view of the whole path while a craft is in orbit for years: all of its orbits around one body.</summary>
/// <param name="BodyId">The body orbited, by its Horizons id: "699" for Saturn.</param>
/// <param name="ArrivalJd">The first closest approach to it, as a TT Julian date: from here on the view is framed by the orbits.</param>
/// <param name="EndJd">The end of the stay in orbit, as a TT Julian date.</param>
/// <param name="Points">Points of the orbits, from the body's center, in AU, J2000 ecliptic. The view must hold them around the body.</param>
public sealed record OrbitFrame(string BodyId, double ArrivalJd, double EndJd, IReadOnlyList<Vector3d> Points)
{
    /// <summary>The direction to look in to see the orbits from the side, if they all lie about in one plane; otherwise null. See <see cref="PathExtent.ViewDirectionAt"/>.</summary>
    public Vector3d? Facing { get; init; }

    /// <summary>How many orbits the stay has, from the arrival on.</summary>
    public int OrbitCount { get; init; }

    /// <summary>Every how many-th orbit the whole path draws: 1 up to <see cref="PathExtent.MostOrbitsDrawn"/> orbits, else 2, 5, 10, 20 and so on.</summary>
    public int DrawnEvery { get; init; } = 1;

    /// <summary>The farthest points at which the orbits drawn begin, as TT Julian dates, in order; empty when all are drawn.</summary>
    public IReadOnlyList<double> Drawn { get; init; } = [];

    /// <summary>What to say on the screen when not every orbit is drawn, or nothing.</summary>
    public string Note => DrawnEvery == 1 ? "" : string.Create(CultureInfo.InvariantCulture, $"Every {Ordinal(DrawnEvery)} of {OrbitCount:N0} orbits is drawn");

    private static string Ordinal(int n) => n + (n % 100 is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });

    /// <summary>Where every orbit of the stay begins, as TT Julian dates, in order; empty when all are drawn.</summary>
    public IReadOnlyList<double> Starts { get; init; } = [];

    /// <summary>Whether the orbit that begins at a date is drawn: every one, or one that begins at a farthest point of <see cref="Drawn"/>, within a minute.</summary>
    public bool Draws(double fromJd)
    {
        if (DrawnEvery == 1) return true;
        int low = 0, high = Drawn.Count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (Drawn[middle] <= fromJd) low = middle;
            else high = middle - 1;
        }
        const double minute = 1 / 1440.0;
        if (Drawn.Count > 0 && (Math.Abs(Drawn[low] - fromJd) < minute || (low + 1 < Drawn.Count && Math.Abs(Drawn[low + 1] - fromJd) < minute))) return true;
        // A part of an orbit that does not begin at a farthest point, as where a dashed stretch begins, is drawn.
        int at = Starts is List<double> list ? list.BinarySearch(fromJd) : -1;
        if (at < 0) at = ~at;
        return !(at < Starts.Count && Math.Abs(Starts[at] - fromJd) < minute) && !(at > 0 && Math.Abs(Starts[at - 1] - fromJd) < minute);
    }
}
