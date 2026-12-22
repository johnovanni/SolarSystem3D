using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// Keeps the planet or moon being passed behind the craft while riding along: turns the view, rolls it level, and moves nearer or farther, all
/// gently and at the same pace at any frame rate. It starts from whatever the view is, so it can be stopped and started at any time.
/// </summary>
public sealed class RideGuide
{
    /// <summary>The fastest the view turns, in degrees per real second.</summary>
    public const double FastestTurn = 40;

    /// <summary>The fastest the view rolls, in degrees per real second.</summary>
    private const double FastestRoll = 20;

    /// <summary>A roll of less than this, in degrees, is hardly seen.</summary>
    private const double SmallRoll = 1;

    /// <summary>A turn of the view that is left, in degrees, under which the roll no longer slows near the poles.</summary>
    private const double SmallTurn = 1;

    /// <summary>How near a pole of the ecliptic (the cosine of the angle from it) the view must look for that: elsewhere the roll is not much slowed, and every view stays as it was.</summary>
    private const double NearAPole = 0.9;

    /// <summary>The fastest the distance changes: by a factor of e to this power in a real second.</summary>
    private const double FastestZoom = 1.5;

    /// <summary>Seconds to reach full speed.</summary>
    private const double StartSeconds = 0.5;

    /// <summary>Near the end, the part of what is left that is done in a second, as a rate.</summary>
    private const double Settle = 2.5;

    private double _turn, _roll, _zoom; // speeds now
    private double _toGo = double.PositiveInfinity; // degrees left to turn

    /// <summary>
    /// Whether the view should move only when the bodies do, a few hundredths of a second apart. That is so while a body is followed, however fast, as it
    /// would shudder otherwise, and when the view moves so slowly that it looks as smooth. Not while it swings round to another body.
    /// </summary>
    public bool MovesWithTheBodies => _toGo < Followed || (_turn < 5 && _roll < 5 && _zoom < 0.25);

    /// <summary>Within this many degrees of where it should be, a body counts as followed. Turning at its fastest, the view lags by 16 degrees or more.</summary>
    private const double Followed = 30;

    /// <summary>Says that the view stands still, so that the next move starts gently.</summary>
    public void Rest() => (_turn, _roll, _zoom, _toGo) = (0, 0, 0, double.PositiveInfinity);

    /// <summary>The view after some more real time, looking at the craft in the scene's center.</summary>
    /// <param name="body">The center of the planet or moon, from the craft, in AU.</param>
    /// <param name="bodyRadiusAu">Its radius as it is drawn.</param>
    public CameraPose Next(CameraPose now, Vector3d body, double bodyRadiusAu, double realSeconds) =>
        Next(now, (RideCamera.DirectionToward(Vector3d.Zero, body), RideCamera.Distance(body.Length, bodyRadiusAu)), realSeconds);

    /// <summary>The same toward any view of the craft.</summary>
    /// <param name="north">What to roll upright, as a unit vector: the craft's own up during a landing, for example. Null for the north of the ecliptic.</param>
    /// <param name="levelsSoon">Looking almost straight north or south, the last degree of the roll goes as quickly as elsewhere. At small worlds, which are seen from any side for months.</param>
    public CameraPose Next(CameraPose now, (Vector3d Direction, double Distance) aim, double realSeconds, Vector3d? north = null, bool levelsSoon = false)
    {
        double distance = now.Look.Length;
        if (!(realSeconds > 0) || !(distance > 0)) return now;

        var direction = now.Look.Normalized();
        var target = aim.Direction;
        _toGo = RideCamera.AngleDegrees(direction, target);
        var turned = RideCamera.Turn(direction, target, Step(ref _turn, RideCamera.AngleDegrees(direction, target), FastestTurn, realSeconds));

        // Looking almost straight north or south, a small turn swings north far round, so roll more slowly there.
        var up = RideCamera.Carry(now.Up, direction, turned);
        double along = north is { } n ? Vector3d.Dot(turned, n) : turned.Z, level = Math.Sqrt(Math.Max(0, 1 - along * along));
        // But not the last of it, which is hardly seen: the view would go on creeping for half a minute.
        double off = Math.Abs(RideCamera.RollToNorth(turned, up, north));
        if (levelsSoon) level = Math.Max(level, 1 - off / SmallRoll);
        // Near a pole, once the view has stopped turning, nothing swings: the roll that is left goes at the usual pace (Apollo 13's Home rolled on for 40 seconds).
        if (Math.Abs(along) > NearAPole) level = Math.Max(level, 1 - _toGo / SmallTurn);
        up = RideCamera.Level(turned, up, level * Step(ref _roll, off, FastestRoll, realSeconds), north);

        distance *= ZoomFactor(distance, aim.Distance, realSeconds);
        return new CameraPose(-turned * distance, turned * distance, up);
    }

    /// <summary>The view after some more real time, moving only nearer to or farther from the scene's center.</summary>
    public CameraPose Zoom(CameraPose now, double distance, double realSeconds)
    {
        if (!(realSeconds > 0) || !(now.Look.Length > 0) || !(distance > 0)) return now;
        double factor = ZoomFactor(now.Look.Length, distance, realSeconds);
        return now with { Position = now.Position * factor, Look = now.Look * factor };
    }

    private double ZoomFactor(double distance, double wanted, double realSeconds)
    {
        double left = Math.Log(wanted / distance);
        return Math.Exp(Math.CopySign(Step(ref _zoom, Math.Abs(left), FastestZoom, realSeconds), left));
    }

    /// <summary>How much of what is left to do now: gathering speed at first, then at full speed, then slowing to a stop.</summary>
    private static double Step(ref double speed, double left, double fastest, double seconds)
    {
        speed = Math.Min(Math.Min(fastest, speed + fastest / StartSeconds * seconds), left * (1 - Math.Exp(-Settle * seconds)) / seconds);
        return speed * seconds;
    }
}
