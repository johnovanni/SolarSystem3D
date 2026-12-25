using AstroCore.Astronomy;
using AstroCore.Bodies;
using AstroCore.Earth;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>
/// How a long world tumbles that does not turn about one of its own axes, Halley's Comet: its long axis goes round a fixed direction (that of its angular momentum) at an even rate and at one
/// angle from it, and the world rolls about the long axis at an even rate. So does any body that is as wide one way as the other across its long axis, if nothing pushes it.
/// </summary>
/// <param name="raDeg">Right ascension (J2000) of the fixed direction.</param>
/// <param name="decDeg">And its declination.</param>
/// <param name="angleDeg">From the fixed direction to the north end of the long axis, which is the world's +z.</param>
/// <param name="roundDays">How long the long axis takes to go once round, counterclockwise seen from the tip of the fixed direction.</param>
/// <param name="rollDays">How long the world takes to roll once about its long axis, against the stars that go round with that axis. Negative if clockwise, seen from its north end.</param>
/// <param name="epochJdTT">The date of the last two.</param>
/// <param name="roundDeg">How far the long axis is round, from 90 degrees east of the fixed direction on the sky's equator, plus 90.</param>
/// <param name="rollDeg">How far the world has rolled: from the line where its equator crosses the plane across the fixed direction, to its zero of longitude.</param>
public sealed class TumblingSpin(double raDeg, double decDeg, double angleDeg, double roundDays, double rollDays, double epochJdTT, double roundDeg, double rollDeg) : IBodyRotation
{
    /// <summary>The TT Julian date that the two angles were given for.</summary>
    public double EpochJd => epochJdTT;

    /// <summary>How long the long axis takes to go once round, in days.</summary>
    public double RoundDays => roundDays;

    /// <summary>How long a roll about the long axis takes, in days: negative if clockwise, seen from the north end.</summary>
    public double RollDays => rollDays;

    /// <summary>The two angles, in degrees, at a TT Julian date.</summary>
    public (double RoundDeg, double RollDeg) AnglesAt(double jdTT) => (roundDeg + 360 * (jdTT - epochJdTT) / roundDays, rollDeg + 360 * (jdTT - epochJdTT) / rollDays);

    private readonly Matrix3d _toFixed = Matrix3d.RotationX(-Frames.ObliquityJ2000) * Matrix3d.RotationZ((90 + raDeg) * Frames.Deg) * Matrix3d.RotationX((90 - decDeg) * Frames.Deg);

    /// <summary>The axes that turn with the world, as a matrix from them to the J2000 ecliptic.</summary>
    public Matrix3d AxesAt(double jdTT) => AxesAt(jdTT, jdTT);

    /// <summary>The same with the long axis where it is at one date and the roll about it as at another: what a time lapse shows (<see cref="Missions.TimeLapse.WorldAxes"/>).</summary>
    internal Matrix3d AxesAt(double jdOfRound, double jdOfRoll)
    {
        double round = AnglesAt(jdOfRound).RoundDeg, roll = AnglesAt(jdOfRoll).RollDeg;
        return _toFixed * Matrix3d.RotationZ(round % 360 * Frames.Deg) * Matrix3d.RotationX(angleDeg * Frames.Deg) * Matrix3d.RotationZ(roll % 360 * Frames.Deg);
    }

    private static double JdOf(DateTime utc) => AstroTime.ToJulianDayTT(utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc);

    public GeoPosition ToBodyFixed(Vector3d directionEclipticJ2000, DateTime utc) => GeoPosition.FromVector(AxesAt(JdOf(utc)).Transpose() * directionEclipticJ2000);

    public Matrix3d BodyFixedToEcliptic(DateTime utc) => AxesAt(JdOf(utc));
}
