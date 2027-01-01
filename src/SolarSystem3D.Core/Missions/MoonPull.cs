using AstroCore.Astronomy;
using SolarSystem3D.Core.Orbits;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// What holds a moon with a track on its orbit. From that and the track comes the orbit that the moon is on at a date: a closed ellipse through it, which is what its line shows. The places of the track themselves will not
/// do for a line: they end a day or a month from the flyby, and after a turn they do not come back to where they began.
/// </summary>
/// <remarks>
/// GM, J2 and its radius are JPL's for its orbits of the moons, https://ssd.jpl.nasa.gov/tools/gravity.html ("Outer planets"); those of Pluto and Charon are of PLU060, https://ssd.jpl.nasa.gov/sats/phys_par/ . Both were read on 2026-12-27.
/// </remarks>
internal sealed class MoonPull
{
    private const double AuKm = 149_597_870.7, DaySeconds = 86_400, PlutoGm = PairMoonOrbit.PlutoGm, CharonGm = PairMoonOrbit.CharonGm;

    /// <summary>How far to each side of the date the speed is taken, in days.</summary>
    private const double SpeedDays = 0.002;

    private readonly double _gm, _flattening;
    private readonly PathTrack? _partner;
    private readonly double _partnersShare;

    private MoonPull(double gm, double j2 = 0, double radiusKm = 0, PathTrack? partner = null, double partnersShare = 0)
    {
        _gm = gm * (DaySeconds * DaySeconds / (AuKm * AuKm * AuKm));
        _flattening = 1.5 * j2 * (radiusKm / AuKm) * (radiusKm / AuKm);
        _partner = partner;
        _partnersShare = partnersShare;
    }

    /// <summary>The pull on a moon, or null for a planet that has no moons with tracks.</summary>
    /// <param name="planet">The planet's name.</param>
    /// <param name="moonId">The moon's Horizons id.</param>
    public static MoonPull? On(string planet, int moonId) => planet switch
    {
        "Mars" => new(42_828.375, 1_956.6e-6, 3_396), // the gravity field MRO120D: A. S. Konopliv, R. S. Park and W. M. Folkner, Icarus 274, 253 (2016)
        "Jupiter" => new(126_686_531.9, 14_696.5e-6, 71_492),
        "Saturn" => new(37_931_206.2, 16_290.6e-6, 60_330),
        "Uranus" => new(5_793_951.3, 3_510.7e-6, 25_559),
        "Neptune" => new(6_835_100.0, 3_536.3e-6, 24_764),
        // Charon goes round Pluto. The four small moons go round the common center of mass of the two, which is outside Pluto, and Pluto swings about it by 2,100 km.
        "Pluto" => moonId == CharonId ? new(PlutoGm + CharonGm) : new(PlutoGm + CharonGm, partner: PathData.Default.Track(CharonId), partnersShare: PairMoonOrbit.Share),
        _ => null,
    };
    private const int CharonId = 901;

    /// <summary>The orbit of a date: the place, from the planet, after a part of a turn from where the moon is then.</summary>
    /// <param name="track">The moon's own track.</param>
    /// <param name="jdTT">A date within one of its stretches.</param>
    public Func<double, Vector3d> OrbitAt(PathTrack track, double jdTT)
    {
        var (start, end, _, _) = track.Stretches.First(s => jdTT >= s.Start && jdTT <= s.End);
        double before = Math.Max(start, jdTT - SpeedDays), after = Math.Min(end, jdTT + SpeedDays);
        Vector3d middle = MiddleAt(jdTT), place = track.RelativeAt(jdTT) - middle;
        var speed = (track.RelativeAt(after) - MiddleAt(after) - track.RelativeAt(before) + MiddleAt(before)) * (1 / (after - before));
        var axis = Vector3d.Cross(place, speed);
        // The small moons' orbits are round within a percent or two. An ellipse from their speed would not be nearer: the pair pulls them to and fro as it turns.
        if (_partner is not null)
        {
            var side = Vector3d.Cross(axis.Normalized(), place);
            return part => middle + place * Math.Cos(Math.Tau * part) + side * Math.Sin(Math.Tau * part);
        }

        // A flattened planet pulls a little more on what goes round near its equator.
        double gm = _gm * (1 + _flattening / place.LengthSquared);
        var toLowest = Vector3d.Cross(speed, axis) * (1 / gm) - place.Normalized();
        double e = toLowest.Length, size = axis.LengthSquared / gm / ((1 - e) * (1 + e));
        // A round orbit has no lowest place; then it is counted from the moon.
        var along = e > 1e-9 ? toLowest.Normalized() : place.Normalized();
        var across = Vector3d.Cross(axis.Normalized(), along) * Math.Sqrt((1 - e) * (1 + e));
        double now = Math.Atan2(Vector3d.Dot(place, across) / across.LengthSquared / size, Vector3d.Dot(place, along) / size + e), meanNow = now - e * Math.Sin(now);
        return part =>
        {
            double turned = Conic.SolveElliptic(Math.IEEERemainder(meanNow + Math.Tau * part, Math.Tau), e);
            return along * (size * (Math.Cos(turned) - e)) + across * (size * Math.Sin(turned));
        };
    }

    /// <summary>What the moon goes round, from the planet's center.</summary>
    private Vector3d MiddleAt(double jdTT) => _partner is null ? Vector3d.Zero : _partner.RelativeAt(jdTT) * _partnersShare;
}
