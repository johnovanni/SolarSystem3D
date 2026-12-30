using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>Where the camera is and what it looks at, in AU from the scene's center.</summary>
/// <param name="Look">From the camera to the point it turns about.</param>
public readonly record struct CameraPose(Vector3d Position, Vector3d Look, Vector3d Up)
{
    /// <summary>Looking along a direction (unit vector) at the scene's center, with north up, or as near <paramref name="up"/> as can be when looking straight north or south.</summary>
    /// <param name="north">What to take for north, as a unit vector; null for the north of the ecliptic.</param>
    public static CameraPose Toward(Vector3d direction, double distance, Vector3d up, Vector3d? north = null) =>
        new(-direction * distance, direction * distance, RideCamera.Level(direction, up, 180, north));

    /// <summary>The same view with everything turned about the scene's center.</summary>
    public CameraPose Turned(Matrix3d by) => new(by * Position, by * Look, by * Up);
}

/// <summary>
/// Moves the camera from one view to another. It turns first, so that what it flies to is soon in the middle, and the distance changes by equal
/// factors in equal times, so that flying from the whole solar system to a spacecraft does not end in a jump.
/// </summary>
/// <param name="turnPart">The turn is over after this part of the time.</param>
/// <param name="atFullSpeed">Starts at full speed and slows to a stop, so that one flight after another, as the wheel turns, goes on smoothly.</param>
public sealed class CameraFlight(CameraPose from, CameraPose to, double seconds, double turnPart = CameraFlight.TurnPart, bool atFullSpeed = false)
{
    private const double TurnPart = 0.65;

    /// <summary>How much faster than on average the view turns in the middle of the turn (see <see cref="Ease"/>).</summary>
    private const double Peak = 1.5;

    private double _elapsed;

    public CameraPose End { get; } = to;
    public bool IsDone => _elapsed >= seconds;

    /// <summary>How long a flight must take for the view to turn no faster than in a flyby, in seconds. Not under <paramref name="atLeast"/>.</summary>
    public static double GentleSeconds(CameraPose from, CameraPose to, double atLeast)
    {
        double turn = RideCamera.AngleDegrees(from.Look, to.Look), roll = RollBetween(from, to);
        return Math.Max(atLeast, Math.Sqrt(turn * turn + roll * roll) * Peak / TurnPart / RideGuide.FastestTurn);
    }

    /// <summary>What is left to roll, in degrees, after the view has turned the short way.</summary>
    internal static double RollBetween(CameraPose from, CameraPose to)
    {
        Vector3d first = from.Look.Normalized(), last = to.Look.Normalized();
        return RideCamera.SignedAngle(RideCamera.Carry(from.Up, first, last), RideCamera.Carry(to.Up, last, last), last);
    }

    /// <summary>The view after some more real time. The last one is exactly <see cref="End"/>.</summary>
    public CameraPose Advance(double realSeconds)
    {
        _elapsed += realSeconds;
        if (IsDone) return End;
        double part = _elapsed / seconds, zoomed = Ease(part), turned = Ease(Math.Min(1, part / turnPart));
        var position = Between(from.Position, End.Position, turned, zoomed);
        var look = Between(from.Look, End.Look, turned, zoomed);

        var now = look.Normalized();
        return new CameraPose(position, look, RideCamera.Roll(RideCamera.Carry(from.Up, from.Look.Normalized(), now), now, RollBetween(from, End) * turned));
    }

    private static Vector3d Between(Vector3d a, Vector3d b, double turned, double zoomed)
    {
        double start = a.Length, end = b.Length;
        if (!(start > 0) || !(end > 0)) return a + (b - a) * zoomed;
        return RideCamera.Turn(a, b, RideCamera.AngleDegrees(a, b) * turned) * (start * Math.Pow(end / start, zoomed));
    }

    private double Ease(double t) => atFullSpeed ? t * (2 - t) : t * t * (3 - 2 * t);
}
