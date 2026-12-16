using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>How far a spacecraft's path reaches, for the view of the whole path.</summary>
public sealed class PathExtent
{
    /// <summary>Jupiter's greatest distance from the Sun: the least the view shows.</summary>
    private const double JupiterAu = 5.46;

    private const double StepDays = 30;

    private readonly PathTrack _track;
    private readonly Func<string, double, Vector3d> _bodyPositionAt;
    private readonly List<(double Jd, Vector3d At)> _path = [];
    private readonly Vector3d[] _jupiter = Enumerable.Range(0, 48)
        .Select(k => new Vector3d(Math.Cos(k * Math.Tau / 48), Math.Sin(k * Math.Tau / 48), 0) * JupiterAu).ToArray();

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public PathExtent(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        _track = track;
        _bodyPositionAt = bodyPositionAt;
        for (double jd = track.StartJd; jd < track.EndJd; jd += StepDays)
            if (track.Covers(jd)) _path.Add((jd, At(jd))); // not in a gap, where the craft is in orbit and there is no path
        ViewDirection = RideCamera.WholePathDirection(At(track.EndJd));
    }

    /// <summary>The direction to look in to see this path from the side. It is the same on every date, so the view is always the same way up and round.</summary>
    public Vector3d ViewDirection { get; }

    /// <summary>Points from the Sun that the view must hold on a date: the path flown so far, and Jupiter's orbit.</summary>
    public IEnumerable<Vector3d> FlownBy(double jdTT)
    {
        foreach (var p in _jupiter) yield return p;
        foreach (var (jd, at) in _path)
        {
            if (jd > jdTT) break;
            yield return at;
        }
        if (jdTT >= _track.StartJd && _track.Covers(Math.Min(jdTT, _track.EndJd))) yield return At(Math.Min(jdTT, _track.EndJd));
    }

    private Vector3d At(double jd) => _track.HeliocentricAt(jd, id => _bodyPositionAt(id, jd));
}
