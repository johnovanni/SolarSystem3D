using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// How one landing is seen while riding along. From ten minutes before the craft enters the atmosphere the camera is to the side of the path
/// (<see cref="RideCamera.LandingAim"/>). After the touchdown it rises until all of the planet is in view, with the landing place on the near side,
/// and then turns with the planet, so that day and night pass over a place that stays in front.
/// <para>
/// The view depends on the date only. It is therefore the same however the user came to the date, and with the clock running either way. The side
/// is chosen once, from the place of the entry, the landing place, and the Sun at the touchdown, in axes that turn with the planet.
/// </para>
/// </summary>
public sealed class LandingView
{
    /// <summary>How long before the entry into the atmosphere the view from the side begins.</summary>
    public static readonly TimeSpan Lead = TimeSpan.FromMinutes(10);

    /// <summary>How long the camera takes to rise after the touchdown, in real seconds at the automatic speed.</summary>
    private const double RiseSeconds = 4;

    /// <summary>The north pole in the axes that turn with the planet.</summary>
    private static readonly Vector3d Pole = new(0, 0, 1);

    private readonly Spacecraft _craft;
    private readonly LandingSite _site;
    private readonly double _riseDays;
    private readonly Vector3d _ground, _incoming, _sun; // in the axes that turn with the planet

    /// <param name="mission">A mission with a <see cref="Mission.Landing"/>. The event before the landing is the entry into the atmosphere.</param>
    public LandingView(Mission mission, Spacecraft craft)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(craft);
        (_craft, _site) = (craft, mission.Landing ?? throw new ArgumentException($"{mission.Name} does not land.", nameof(mission)));
        var entry = mission.Events.Last(e => e.Utc < _site.TouchdownUtc);
        double entryJd = AstroTime.ToJulianDayTT(entry.Utc);
        LandedJd = _site.LandedFromJd(craft.Track);
        FromJd = AstroTime.ToJulianDayTT(entry.Utc - Lead);
        var slow = mission.Events.Single(e => e.Utc == _site.TouchdownUtc).SlowHalfWidth;
        _riseDays = RiseSeconds * 2 * slow.TotalDays / MissionPace.EventSeconds;

        Vector3d Place(double jd) => OnPlanet(craft.RelativePositionAt(jd) - craft.BodyPositionAt(_site.BodyId, jd), jd);
        _ground = Place(LandedJd);
        _incoming = _ground - Place(entryJd);
        _sun = OnPlanet(-craft.BodyPositionAt(_site.BodyId, LandedJd), LandedJd);
    }

    /// <summary>The Horizons id of the planet.</summary>
    public string BodyId => _site.BodyId;

    /// <summary>Whether the craft is on its way down, or in the ten minutes before.</summary>
    public bool IsComingDown(double jdTT) => FromJd <= jdTT && jdTT < LandedJd;

    /// <summary>When the view from the side begins, as a TT Julian date.</summary>
    internal double FromJd { get; }

    /// <summary>The touchdown (<see cref="LandingSite.LandedFromJd"/>).</summary>
    internal double LandedJd { get; }

    /// <summary>From where the craft enters the atmosphere to its landing place, in AU, as the planet is turned at a date.</summary>
    public Vector3d IncomingAt(double jdTT) => _site.AxesAt(jdTT) * _incoming;

    /// <summary>The axes that turn with the planet, as a matrix to the ecliptic. They start to turn when the view from the side begins.</summary>
    internal Matrix3d GroundAt(double jdTT) => _site.AxesAt(Math.Max(jdTT, FromJd));

    /// <summary>The view at a date, with the craft in the scene's center, or null before the landing begins and after the mission's end.</summary>
    /// <param name="craft">Where the craft is, from the planet's center, in AU.</param>
    /// <param name="radiusAu">The planet's radius as it is drawn.</param>
    /// <param name="drawScale">
    /// How many times too large the planet is drawn. If that is more than a hair, the craft comes down inside the planet and there is nothing to see from
    /// its side, so the answer is null until the touchdown.
    /// </param>
    public CameraPose? At(double jdTT, Vector3d craft, double radiusAu, double drawScale)
    {
        bool landed = _craft.IsLandedAt(jdTT), trueSize = drawScale <= 1.001;
        if (!landed && !(trueSize && IsComingDown(jdTT))) return null;
        var axes = _site.AxesAt(jdTT);
        var at = axes.Transpose() * craft;
        double risen = jdTT - LandedJd;
        var view = !landed ? FromTheSide(at)
            : !trueSize || risen >= _riseDays ? FromAbove(at, radiusAu)
            : new CameraFlight(FromTheSide(at), FromAbove(at, radiusAu), _riseDays).Advance(risen);
        return view.Turned(axes);
    }

    /// <summary>
    /// How the planet has turned under the landed craft from one date to another: what turns the camera along with it. Only the time on the ground
    /// counts. Null if that is none.
    /// </summary>
    public Matrix3d? GroundTurn(double fromJdTT, double toJdTT)
    {
        double Grounded(double jd) => Math.Min(Math.Max(jd, LandedJd), _craft.EndJd);
        var (from, to) = (Grounded(fromJdTT), Grounded(toJdTT));
        return from == to ? null : _site.AxesAt(to) * _site.AxesAt(from).Transpose();
    }

    private Vector3d OnPlanet(Vector3d fromCenter, double jdTT) => _site.AxesAt(jdTT).Transpose() * fromCenter;

    private CameraPose FromTheSide(Vector3d craft)
    {
        var (direction, distance) = RideCamera.LandingAim(craft, _ground, _incoming, _sun);
        return CameraPose.Toward(direction, distance, Pole, craft.Normalized());
    }

    /// <summary>The usual view of the craft with the body behind it, but upright for the planet and not for its orbit, so that it stands still on the turning planet.</summary>
    private static CameraPose FromAbove(Vector3d craft, double radiusAu) =>
        CameraPose.Toward(RideCamera.DirectionToward(craft, Vector3d.Zero), RideCamera.Distance(craft.Length, radiusAu), Pole, Pole);
}
