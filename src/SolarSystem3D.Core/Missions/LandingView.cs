using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// How one landing is seen while riding along, on Mars or on Titan, or how Galileo's probe sinks into Jupiter. From ten minutes before the craft enters the atmosphere the camera is to the side of the path
/// (<see cref="RideCamera.LandingAim"/>). After the touchdown it rises until all of the planet is in view, with the landing place on the near side,
/// and then turns with the planet, so that day and night pass over a place that stays in front.
/// <para>
/// The camera comes closer on the way down, as the last few km would be too small to see from where the whole way in is in view.
/// </para>
/// <para>
/// The view depends on the date only. It is therefore the same however the user came to the date, and with the clock running either way. The side
/// of the path is chosen once, in axes that turn with the planet: the one from which the view rolls less to end with the planet's north up. For a craft
/// that comes in from the west or the east the camera looks north.
/// </para>
/// <para>
/// A planet with no ground (<see cref="LandingSite.HasGround"/>) has only the way down: at its end the path ends, and with it this view.
/// </para>
/// </summary>
public sealed class LandingView
{
    /// <summary>How long before the entry into the atmosphere the view from the side begins.</summary>
    public static readonly TimeSpan Lead = TimeSpan.FromMinutes(10);

    /// <summary>How long the camera takes to rise after the touchdown, in real seconds at the automatic speed.</summary>
    private const double RiseSeconds = 6;

    /// <summary>
    /// How near the camera comes to the craft before the touchdown, in km. The last 10 km down are then some 25 pixels high, the map of the ground still shows
    /// what it is, and the horizon is in view. From 400 km the horizon is gone and the ground a blur; from 800 km the drop is hard to see.
    /// </summary>
    private const double ClosestKm = 500;

    /// <summary>How much nearer the camera comes in a real second at the automatic speed, from the entry on: by a factor of e to this power at most.</summary>
    private const double Approach = 0.13;

    /// <summary>How many dates before the entry are looked at to find how fast the camera can come closer: every 10 seconds.</summary>
    private const int Samples = 60;

    /// <summary>The last part of the approach, in which it slows to a stop.</summary>
    private const double SlowingPart = 0.3;

    /// <summary>The north pole in the axes that turn with the planet.</summary>
    private static readonly Vector3d Pole = new(0, 0, 1);

    private readonly Spacecraft _craft;
    private readonly LandingSite _site;
    private readonly MissionEvent _entry;
    private readonly double _riseDays, _entryJd, _firstAu, _entryAu, _approachDays;
    private readonly Vector3d _ground, _incoming, _side; // in the axes that turn with the planet

    /// <param name="mission">The mission. One of its events before the landing is the entry into the atmosphere (<see cref="Entry"/>).</param>
    /// <param name="craft">One of the mission's craft, with a <see cref="Spacecraft.Landing"/>.</param>
    public LandingView(Mission mission, Spacecraft craft)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(craft);
        (_craft, _site) = (craft, craft.Landing ?? throw new ArgumentException($"{craft.Name} does not land.", nameof(craft)));
        var lander = mission.Craft.Single(c => c.Landing == _site);
        _entry = Entry(mission, lander, craft, _site);
        _entryJd = AstroTime.ToJulianDayTT(_entry.Utc);
        LandedJd = _site.LandedFromJd(craft.Track);
        FromJd = AstroTime.ToJulianDayTT(_entry.Utc - Lead);
        if (_site.HasGround)
        {
            var touchdown = mission.Events.Single(e => e.Utc == _site.TouchdownUtc);
            _riseDays = RiseSeconds * 2 * touchdown.SlowHalfWidth.TotalDays / MissionPace.EventSeconds;
        }

        Vector3d Place(double jd) => OnPlanet(craft.RelativePositionAt(jd) - craft.BodyPositionAt(_site.BodyId, jd), jd);
        _ground = Place(LandedJd);
        _incoming = _ground - Place(_entryJd);
        _side = Vector3d.Cross(_ground, _incoming).Normalized();
        double RollFrom(Vector3d side) => Math.Abs(CameraFlight.RollBetween(FromTheSide(_ground, side, ClosestKm / GlobeGeometry.AuKm), FromAbove(_ground, _ground.Length)));
        if (RollFrom(-_side) < RollFrom(_side)) _side = -_side;

        // Until the entry the camera comes closer evenly, as fast as it can with the landing place in the view all the time. That needs less and less room,
        // but not evenly: if the camera always came as near as it could, it would rush at first and again at the entry.
        double Needed(double part) => RideCamera.LandingAim(Place(FromJd + part * Lead.TotalDays), _ground, _side, 0).Distance;
        _firstAu = Math.Max(ClosestKm / GlobeGeometry.AuKm, Needed(0));
        double rate = Enumerable.Range(1, Samples).Select(k => (double)k / Samples)
            .Min(part => Math.Log(_firstAu / Needed(part)) / (RealSecondsBefore(0) - RealSecondsBefore(part * Lead.TotalDays)));
        _entryAu = _firstAu * Math.Exp(-rate * RealSecondsBefore(0));
        _approachDays = Math.Log(_entryAu * GlobeGeometry.AuKm / ClosestKm) / (1 - SlowingPart / 2) / Approach * MissionPace.At(mission, lander, _entry.Utc).Rate / 86400;
    }

    /// <summary>
    /// The entry into the atmosphere: the first of the lander's events before its touchdown, on the part of its path that ends on the ground, at which it is no
    /// higher than the top of the atmosphere (<see cref="GroundFacts.AtmosphereTopKm"/>: Mars 125.5 km, Titan 1,270 km, Jupiter 450.5 km). Huygens has its parachute after the
    /// entry; on Mars the entry is the last event before the touchdown. The height counts from the body's equator, where its ground is highest.
    /// </summary>
    private static MissionEvent Entry(Mission mission, MissionCraft lander, Spacecraft craft, LandingSite site)
    {
        double top = GroundFacts.For(site.BodyId).AtmosphereTopKm;
        var (start, _) = craft.Track.RunAt(site.LandedFromJd(craft.Track));
        foreach (var e in mission.Events)
        {
            if (e.Utc >= site.TouchdownUtc || mission.CraftFor(e.CraftId) != lander) continue;
            double jd = AstroTime.ToJulianDayTT(e.Utc);
            if (jd < start || !craft.Track.Covers(jd)) continue;
            double height = (craft.RelativePositionAt(jd) - craft.BodyPositionAt(site.BodyId, jd)).Length * GlobeGeometry.AuKm - site.GreatestRadiusKm;
            if (height <= top) return e;
        }
        return mission.Events.Last(e => e.Utc < site.TouchdownUtc);
    }

    /// <summary>The real seconds at the automatic speed until the entry, from some days after <see cref="FromJd"/>.</summary>
    private double RealSecondsBefore(double days) => MissionPace.RealSecondsTo(_entry, Math.Max(0, Lead.TotalSeconds - days * 86400));

    /// <summary>The Horizons id of the planet.</summary>
    public string BodyId => _site.BodyId;

    /// <summary>The planet's greatest radius, at its equator, in km.</summary>
    public double GroundRadiusKm => _site.GreatestRadiusKm;

    /// <summary>Whether the craft is on its way down, or in the ten minutes before.</summary>
    public bool IsComingDown(double jdTT) => FromJd <= jdTT && jdTT < LandedJd;

    /// <summary>When the view from the side begins, as a TT Julian date.</summary>
    internal double FromJd { get; }

    /// <summary>The touchdown (<see cref="LandingSite.LandedFromJd"/>).</summary>
    internal double LandedJd { get; }

    /// <summary>From where the craft enters the atmosphere to its landing place, in AU, as the planet is turned at a date.</summary>
    public Vector3d IncomingAt(double jdTT) => _site.AxesAt(jdTT) * _incoming;

    /// <summary>The time before <see cref="FromJd"/>, in days, in which the axes of <see cref="GroundAt"/> begin to turn.</summary>
    private const double StartDays = 10 / 1440.0;

    /// <summary>
    /// The axes for drawing the way down over the ground, as a matrix to the ecliptic. From <see cref="FromJd"/> on they are the planet's own. Long before it they
    /// stand still, so that the way to the planet is drawn as it was. In between they begin to turn little by little, or the line would have a corner there.
    /// </summary>
    internal Matrix3d GroundAt(double jdTT)
    {
        double into = jdTT - (FromJd - StartDays);
        return _site.AxesAt(into >= StartDays ? jdTT : FromJd - StartDays / 2 + Math.Pow(Math.Max(0, into), 2) / (2 * StartDays));
    }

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
        var view = !landed ? FromTheSide(at, _side, ClosestAt(jdTT))
            : !trueSize || risen >= _riseDays ? FromAbove(at, radiusAu)
            : new CameraFlight(FromTheSide(at, _side, ClosestAt(jdTT)), FromAbove(at, radiusAu), _riseDays, turnPart: 1).Advance(risen);
        return view.Turned(axes);
    }

    /// <summary>
    /// How the planet has turned under the landed craft from one date to another: what turns the camera along with it. Only the time on the ground
    /// counts. Null if that is none.
    /// </summary>
    public Matrix3d? GroundTurn(double fromJdTT, double toJdTT)
    {
        if (!_site.HasGround) return null;
        double Grounded(double jd) => Math.Min(Math.Max(jd, LandedJd), _craft.EndJd);
        var (from, to) = (Grounded(fromJdTT), Grounded(toJdTT));
        return from == to ? null : _site.AxesAt(to) * _site.AxesAt(from).Transpose();
    }

    private Vector3d OnPlanet(Vector3d fromCenter, double jdTT) => _site.AxesAt(jdTT).Transpose() * fromCenter;

    private CameraPose FromTheSide(Vector3d craft, Vector3d side, double closestAu)
    {
        var (direction, distance) = RideCamera.LandingAim(craft, _ground, side, closestAu);
        return CameraPose.Toward(direction, distance, Pole, craft.Normalized());
    }

    /// <summary>
    /// How near the camera comes at a date, in AU: closer by equal factors in equal real times at the automatic speed, until the entry and from it on, and
    /// slowing to a stop at <see cref="ClosestKm"/>.
    /// </summary>
    private double ClosestAt(double jdTT)
    {
        if (jdTT < _entryJd)
            return _entryAu * Math.Pow(_firstAu / _entryAu, RealSecondsBefore(jdTT - FromJd) / RealSecondsBefore(0));
        double part = _approachDays > 0 ? Math.Clamp((jdTT - _entryJd) / _approachDays, 0, 1) : 1, speed = 1 / (1 - SlowingPart / 2), left = 1 - part;
        double done = left > SlowingPart ? speed * part : 1 - speed * left * left / (2 * SlowingPart);
        return _entryAu * Math.Pow(ClosestKm / GlobeGeometry.AuKm / _entryAu, done);
    }

    /// <summary>The usual view of the craft with the body behind it, but upright for the planet and not for its orbit, so that it stands still on the turning planet.</summary>
    private static CameraPose FromAbove(Vector3d craft, double radiusAu) =>
        CameraPose.Toward(RideCamera.DirectionToward(craft, Vector3d.Zero), RideCamera.Distance(craft.Length, radiusAu), Pole, Pole);
}
