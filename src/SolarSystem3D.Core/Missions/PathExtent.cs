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

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly List<(double Jd, Vector3d At)> _path = [];
    private readonly Vector3d[] _orbit;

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

    private Vector3d At(double jd) => _track.HeliocentricAt(jd, id => _bodyPositionAt(id, jd));
}
