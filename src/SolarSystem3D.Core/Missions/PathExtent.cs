using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>How far a spacecraft's path reaches, for the view of the whole path.</summary>
public sealed class PathExtent
{
    /// <summary>Jupiter's greatest distance from the Sun: the least the view shows, for a mission that goes there.</summary>
    private const double JupiterAu = 5.46;

    /// <summary>
    /// The greatest distance from the Sun of the planets inside Jupiter's orbit, in AU. A mission that visits only these is framed by the orbit of
    /// the farthest one it visits (Mars, for the Mars missions), not by Jupiter's, which would leave its path small in the middle of the view.
    /// </summary>
    private static readonly Dictionary<string, double> InnerPlanetAu = new() { ["199"] = 0.467, ["299"] = 0.729, ["399"] = 1.017, ["499"] = 1.666 };

    private const double StepDays = 30;

    /// <summary>A sample of a long stay in orbit every 6 hours, kept if it is the farthest out in one of 400 directions.</summary>
    private const double OrbitStepDays = 0.25;
    private const int OrbitDirections = 400;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly List<(double Jd, Vector3d At)> _path = [];
    private readonly Vector3d[] _orbit;
    private readonly IReadOnlyList<(double Start, double End, string CenterId)> _stays;
    private readonly Lazy<IReadOnlyList<OrbitFrame>> _orbits;

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public PathExtent(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        _track = track;
        _bodyPositionAt = bodyPositionAt;
        _orbit = Enumerable.Range(0, 48)
            .Select(k => new Vector3d(Math.Cos(k * Math.Tau / 48), Math.Sin(k * Math.Tau / 48), 0) * OrbitRadiusAu(track)).ToArray();

        // A sample every 30 days, and the edges of every gap, which a sample can miss by weeks: the last place before the craft went into orbit
        // and the first after it. (The end of the path is held by FlownBy itself, once the date reaches it.)
        var dates = new List<double>();
        for (double jd = track.StartJd; jd < track.EndJd; jd += StepDays) dates.Add(jd);
        foreach (var (before, after) in track.Stretches.Zip(track.Stretches.Skip(1)).Where(p => p.First.End != p.Second.Start))
            dates.AddRange([before.End, after.Start]);
        foreach (double jd in dates.Order().Distinct())
            if (track.Covers(jd)) _path.Add((jd, At(jd))); // not in a gap, where the craft is in orbit and there is no path
        ViewDirection = RideCamera.WholePathDirection(At(track.EndJd));
        _stays = MissionPace.LongStays(track);
        _orbits = new Lazy<IReadOnlyList<OrbitFrame>>(FindOrbits);
    }

    /// <summary>The direction to look in to see this path from the side. It is the same on every date, so the view is always the same way up and round.</summary>
    public Vector3d ViewDirection { get; }

    /// <summary>Points from the Sun that the view must hold on a date: first the 48 points of the orbit that frames the path, then the path flown so far.</summary>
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

    /// <summary>The orbit of the farthest planet that the path visits, if all of them are inside Jupiter's orbit, and otherwise Jupiter's.</summary>
    private static double OrbitRadiusAu(PathTrack track)
    {
        var planets = track.Stretches.Select(s => s.CenterId).Where(id => id != "10").Distinct().ToList();
        return planets.Count > 0 && planets.All(InnerPlanetAu.ContainsKey) ? planets.Max(id => InnerPlanetAu[id]) : JupiterAu;
    }

    /// <summary>
    /// What frames the view of the whole path on this date when the craft is in a long stay in orbit, more than <see cref="MissionPace.OrbitStayDays"/>
    /// centered on one body: all of its orbits there, from the arrival on, so that the view does not grow orbit by orbit. Also after the path ends in
    /// such a stay, as Cassini's does at Saturn. Null before the arrival, and for a path with no long stay (the Voyagers, the Mars missions): the view is
    /// then framed by <see cref="FlownBy"/>, which is the same as before. Worked out the first time a date in or after a stay is asked for.
    /// </summary>
    public OrbitFrame? OrbitsAt(double jdTT)
    {
        foreach (var (start, end, _) in _stays)
            if (jdTT >= start && (jdTT <= end || end >= _track.EndJd))
                return _orbits.Value.FirstOrDefault(f => f.EndJd == end) is { } o && jdTT >= o.ArrivalJd ? o : null;
        return null;
    }

    /// <summary>
    /// The orbits of each long stay: from the first closest approach to the body in the stay, the arrival (Cassini's orbit insertion, July 1, 2004), to the
    /// end of the stay. Of a sample every <see cref="OrbitStepDays"/>, only those that are farthest out in one of <see cref="OrbitDirections"/> directions
    /// are kept: they need the camera as far back as all of the orbits do, within a fraction of a percent, and are quick to fit.
    /// </summary>
    private IReadOnlyList<OrbitFrame> FindOrbits()
    {
        var frames = new List<OrbitFrame>();
        foreach (var (start, end, center) in _stays)
        {
            double arrival = FirstClosest(start, end);
            var samples = new List<Vector3d>();
            for (double jd = arrival; jd < end; jd += OrbitStepDays)
                if (_track.Covers(jd)) samples.Add(_track.RelativeAt(jd)); // a gap has no position
            samples.Add(_track.RelativeAt(end));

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
            frames.Add(new OrbitFrame(center, arrival, end, kept.Select(k => samples[k]).ToArray()));
        }
        return frames;
    }

    /// <summary>The first closest approach to the center in a stay: where the distance first stops falling, found to about a second.</summary>
    private double FirstClosest(double start, double end)
    {
        double Distance(double jd) => _track.RelativeAt(jd).Length;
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

    private Vector3d At(double jd) => _track.HeliocentricAt(jd, id => _bodyPositionAt(id, jd));
}

/// <summary>What frames the view of the whole path while a craft is in orbit for years: all of its orbits around one body.</summary>
/// <param name="BodyId">The body orbited, by its Horizons id: "699" for Saturn.</param>
/// <param name="ArrivalJd">The first closest approach to it, as a TT Julian date: from here on the view is framed by the orbits.</param>
/// <param name="EndJd">The end of the stay in orbit, as a TT Julian date.</param>
/// <param name="Points">Points of the orbits, from the body's center, in AU, J2000 ecliptic. The view must hold them around the body.</param>
public sealed record OrbitFrame(string BodyId, double ArrivalJd, double EndJd, IReadOnlyList<Vector3d> Points);
