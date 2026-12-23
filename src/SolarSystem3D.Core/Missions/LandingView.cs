using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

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
    private readonly MissionEvent? _entry; // null on a small world, which has no air to enter
    private readonly BodyShape? _shape; // the measured shape of a small world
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
        if (_site.World is { Shape: { } shape })
        {
            _shape = shape;
            LandedJd = _site.LandedFromJd(craft.Track);
            FromJd = _site.ComingDownFromJd(craft.Track)!.Value;
            _riseDays = RiseDays(mission);
            _ground = _site.BodyFixedKm!.Value / GlobeGeometry.AuKm;
            _incoming = _ground - OnPlanet(craft.RelativePositionAt(FromJd) - craft.BodyPositionAt(_site.BodyId, FromJd), FromJd);
            // Square to the way in over the last tenth of it, where it is seen from near by.
            double late = LandedJd - (LandedJd - FromJd) / 10;
            var lately = _ground - OnPlanet(craft.RelativePositionAt(late) - craft.BodyPositionAt(_site.BodyId, late), late);
            _side = RideCamera.Square(Vector3d.Cross(UpAt(_ground * 1.0001), lately.Normalized()), UpAt(_ground * 1.0001));
            return;
        }
        _entry = Entry(mission, lander, craft, _site);
        _entryJd = AstroTime.ToJulianDayTT(_entry.Utc);
        LandedJd = _site.LandedFromJd(craft.Track);
        FromJd = AstroTime.ToJulianDayTT(_entry.Utc - Lead);
        if (_site.HasGround) _riseDays = RiseDays(mission);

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

    private double RiseDays(Mission mission) =>
        RiseSeconds * 2 * mission.Events.Single(e => e.Utc == _site.TouchdownUtc).SlowHalfWidth.TotalDays / MissionPace.EventSeconds;

    /// <summary>
    /// The entry into the atmosphere: the first of the lander's events before its touchdown, on the part of its path that ends on the ground, at which it is no
    /// higher than the top of the atmosphere (<see cref="GroundFacts.AtmosphereTopKm"/>: Mars 125.5 km, Titan 1,270 km, Jupiter 450.5 km). Huygens has its parachute after the
    /// entry; on Mars the entry is the last event before the touchdown. A launch does not count, however low: Chang'e 5 lifts off from Earth and lands on it. The height counts from the body's equator, where its ground is highest.
    /// </summary>
    private static MissionEvent Entry(Mission mission, MissionCraft lander, Spacecraft craft, LandingSite site)
    {
        double top = GroundFacts.For(site).AtmosphereTopKm;
        var (start, _) = craft.Track.RunAt(site.LandedFromJd(craft.Track));
        MissionEvent? entry = null;
        foreach (var e in mission.Events)
        {
            if (e.Utc >= site.TouchdownUtc || mission.CraftFor(e.CraftId) != lander) continue;
            double jd = AstroTime.ToJulianDayTT(e.Utc);
            if (jd < start || !craft.Track.Covers(jd)) continue;
            double height = (craft.RelativePositionAt(jd) - craft.BodyPositionAt(site.BodyId, jd)).Length * GlobeGeometry.AuKm - site.GreatestRadiusKm;
            entry = height <= top ? entry ?? e : null; // up there again: that was the launch
        }
        return entry ?? mission.Events.Last(e => e.Utc < site.TouchdownUtc);
    }

    /// <summary>The real seconds at the automatic speed until the entry, from some days after <see cref="FromJd"/>.</summary>
    private double RealSecondsBefore(double days) => MissionPace.RealSecondsTo(_entry!, Math.Max(0, Lead.TotalSeconds - days * 86400));

    /// <summary>The Horizons id of the planet.</summary>
    public string BodyId => _site.BodyId;

    /// <summary>The landing place from the body's center, AU, J2000 ecliptic, at a TT Julian date.</summary>
    internal Vector3d SiteFromCenterAt(double jdTT) => _site.FromCenterAt(jdTT);

    /// <summary>Whether the landing is on a small world with a measured shape.</summary>
    internal bool IsOnASmallWorld => _shape is not null;

    /// <summary>The planet's greatest radius, at its equator, in km.</summary>
    public double GroundRadiusKm => _site.GreatestRadiusKm;

    /// <summary>Whether the craft is on its way down, or in the ten minutes before.</summary>
    public bool IsComingDown(double jdTT) => FromJd <= jdTT && jdTT < LandedJd;

    /// <summary>When the view from the side begins, as a TT Julian date.</summary>
    internal double FromJd { get; }

    /// <summary>Whether it ends on ground (<see cref="LandingSite.HasGround"/>).</summary>
    internal bool HasGround => _site.HasGround;

    /// <summary>The touchdown (<see cref="LandingSite.LandedFromJd"/>).</summary>
    internal double LandedJd { get; }

    /// <summary>From where the craft enters the atmosphere to its landing place, in AU, as the planet is turned at a date.</summary>
    public Vector3d IncomingAt(double jdTT) => _site.AxesAt(WorldJd(jdTT)) * _incoming;

    /// <summary>The date whose turn of the world is shown, while a time lapse holds it (<see cref="TimeLapse.WorldJd"/>). Otherwise the date itself.</summary>
    public double WorldJd(double jdTT) => _shape is null ? jdTT : _craft.Lapse.WorldJd(jdTT);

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

    /// <summary>The axes of <see cref="GroundAt"/> while they stand still, if they do until a date and after it; null if they turn by then.</summary>
    internal Matrix3d? StillGroundUntil(double jdTT) => jdTT <= FromJd - StartDays ? GroundAt(jdTT) : null;

    /// <summary>The axes of <see cref="GroundAt"/> as the world is shown now.</summary>
    internal Matrix3d ShownGroundAt(double jdTT) => jdTT >= FromJd && WorldJd(jdTT) is var world && world != jdTT ? _site.AxesAt(world) * _site.AxesAt(jdTT).Transpose() * GroundAt(jdTT) : GroundAt(jdTT);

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
        var axes = _site.AxesAt(WorldJd(jdTT));
        var at = axes.Transpose() * craft;
        double risen = jdTT - LandedJd;
        CameraPose Side() => _shape is null ? FromTheSide(at, _side, ClosestAt(jdTT)) : FromTheSideOfASmallWorld(at);
        var view = !landed ? Side()
            : !trueSize || risen >= _riseDays ? FromAbove(at, radiusAu)
            : new CameraFlight(Side(), FromAbove(at, radiusAu), _riseDays, turnPart: 1).Advance(risen);
        return view.Turned(axes);
    }

    /// <summary>
    /// How the planet has turned under the landed craft from one date to another: what turns the camera along with it. Only the time on the ground
    /// counts. Null if that is none.
    /// </summary>
    /// <param name="fromWorldJd">The date whose turn of the ground was shown at the first date (<see cref="WorldJd"/>), if another one.</param>
    /// <param name="toWorldJd">The same at the second date.</param>
    public Matrix3d? GroundTurn(double fromJdTT, double toJdTT, double? fromWorldJd = null, double? toWorldJd = null)
    {
        if (!_site.HasGround) return null;
        double Grounded(double jd) => Math.Min(Math.Max(jd, LandedJd), _craft.EndJd);
        var (from, to) = (Grounded(fromJdTT), Grounded(toJdTT));
        if (from == to && (from != fromJdTT || to != toJdTT || fromWorldJd == toWorldJd)) return null;
        double Shown(double grounded, double jd, double? world) => grounded == jd ? world ?? jd : grounded;
        return _site.AxesAt(Shown(to, toJdTT, toWorldJd)) * _site.AxesAt(Shown(from, fromJdTT, fromWorldJd)).Transpose();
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
    private CameraPose FromAbove(Vector3d craft, double radiusAu) =>
        CameraPose.Toward(RideCamera.DirectionToward(craft, Vector3d.Zero), RideCamera.Distance(craft.Length, radiusAu, _shape is null ? Spacecraft.ClosestViewKm : SmallClosestKm), Pole, Pole);

    // ------------------------------------------------------------------ on a small world

    /// <summary>How near the camera comes to a craft that comes down on a small world, in km (<see cref="ViewLimits"/>).</summary>
    private const double SmallClosestKm = 0.3;

    /// <summary>The ground that says which way is up: this part of the world's greatest radius around the place below the craft. A single boulder or the wall of a pit does not count.</summary>
    private const double UpPart = 0.2;

    /// <summary>The camera stands at least this part of its distance from the craft above the ground.</summary>
    private const double SmallClearance = 0.12;

    /// <summary>
    /// The way up at a place near a small world: square to the ground below, as a ball would roll there, or farther off away from the world's center. On a comet with two lobes the two can be far apart.
    /// </summary>
    private Vector3d UpAt(Vector3d at)
    {
        var km = at * GlobeGeometry.AuKm;
        double radius = _shape!.GreatestRadiusKm, height = _shape.HeightKm(km);
        double off = Math.Clamp((height / radius - 0.5) / 1.5, 0, 1);
        off = off * off * (3 - 2 * off);
        var away = at.Normalized();
        return off >= 1 ? away : (_shape.MeanNormal(_shape.NearestGround(km), UpPart * radius) * (1 - off) + away * off).Normalized();
    }

    /// <summary>
    /// The view from the side, as over a planet, with the way up square to the ground. Where a hill is in the way the camera rises, or goes to the other side of the path if it need not rise so far there.
    /// </summary>
    private CameraPose FromTheSideOfASmallWorld(Vector3d at)
    {
        var up = UpAt(at);
        var (view, rise) = Seen(_side);
        if (rise > LowestDegrees)
        {
            var (other, otherRise) = Seen(-_side);
            if (otherRise + 15 < rise) view = other;
        }
        return view;

        (CameraPose View, double Degrees) Seen(Vector3d from)
        {
            var side = RideCamera.Square(from, up);
            for (double degrees = LowestDegrees; ; degrees += 5)
            {
                double angle = degrees * Frames.Deg;
                var direction = -(side * Math.Cos(angle) + up * Math.Sin(angle));
                var top = RideCamera.Square(up, direction);
                var toSite = _ground - at;
                double beside = Math.Abs(Vector3d.Dot(toSite, Vector3d.Cross(direction, top))), below = Math.Abs(Vector3d.Dot(toSite, top));
                double distance = Math.Max(SmallClosestKm / GlobeGeometry.AuKm,
                    Math.Max(beside / RideCamera.TanBeside, below / RideCamera.TanAbove) - Vector3d.Dot(toSite, direction));
                var eye = (at - direction * distance) * GlobeGeometry.AuKm;
                double km = distance * GlobeGeometry.AuKm;
                if (degrees >= 85 || (_shape!.HeightKm(eye) > SmallClearance * km && !_shape.IsBetween(eye, at * GlobeGeometry.AuKm, 0.02 * km)))
                    return (CameraPose.Toward(direction, distance, up, up), degrees);
            }
        }
    }

    /// <summary>How far above the craft's horizon the camera is at least.</summary>
    private const double LowestDegrees = 25;
}
