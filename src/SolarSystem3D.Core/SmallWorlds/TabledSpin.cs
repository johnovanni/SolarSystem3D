using AstroCore.Astronomy;
using AstroCore.Bodies;
using AstroCore.Earth;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>
/// How a world turned whose spin changed, comet 67P: the right ascension and declination of its pole and the angle W of its prime meridian (as the IAU defines
/// them) at given dates. Between two dates it turns evenly. Outside them it goes on at its last rate, about its last pole.
/// </summary>
public sealed class TabledSpin : IBodyRotation
{
    private readonly (double JdTT, double RaDeg, double DecDeg, double WDeg)[] _rows;

    /// <param name="rows">In order of date, with W not cut back to 360 degrees.</param>
    public TabledSpin(IReadOnlyList<(double JdTT, double RaDeg, double DecDeg, double WDeg)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _rows = rows.ToArray();
        if (_rows.Length < 2 || _rows.Zip(_rows.Skip(1)).Any(p => !(p.First.JdTT < p.Second.JdTT))) throw new ArgumentException("The dates are out of order.", nameof(rows));
        (_firstRate, _lastRate) = (Rate(0, 1), Rate(_rows.Length - 1, -1));
    }

    private readonly double _firstRate, _lastRate;

    public double StartJd => _rows[0].JdTT;
    public double EndJd => _rows[^1].JdTT;

    /// <summary>Degrees a day, over the ten days or so from one end of the table inward: one row to the next is too short to tell a rate from a small step.</summary>
    private double Rate(int from, int step)
    {
        int to = from + step;
        while (to + step >= 0 && to + step < _rows.Length && Math.Abs(_rows[to].JdTT - _rows[from].JdTT) < 10) to += step;
        return (_rows[to].WDeg - _rows[from].WDeg) / (_rows[to].JdTT - _rows[from].JdTT);
    }

    /// <summary>The pole and W, in degrees, at a TT Julian date.</summary>
    public (double RaDeg, double DecDeg, double WDeg) AnglesAt(double jdTT)
    {
        if (jdTT <= StartJd) return (_rows[0].RaDeg, _rows[0].DecDeg, _rows[0].WDeg + _firstRate * (jdTT - StartJd));
        if (jdTT >= EndJd) return (_rows[^1].RaDeg, _rows[^1].DecDeg, _rows[^1].WDeg + _lastRate * (jdTT - EndJd));
        int low = 0, high = _rows.Length - 1;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (_rows[middle].JdTT <= jdTT) low = middle;
            else high = middle;
        }
        var (a, b) = (_rows[low], _rows[high]);
        double t = (jdTT - a.JdTT) / (b.JdTT - a.JdTT);
        return (a.RaDeg + (b.RaDeg - a.RaDeg) * t, a.DecDeg + (b.DecDeg - a.DecDeg) * t, a.WDeg + (b.WDeg - a.WDeg) * t);
    }

    /// <summary>The length of a turn, in hours, over the day around a date.</summary>
    public double PeriodHoursAt(double jdTT) => 24 * 360 / (AnglesAt(jdTT + 0.5).WDeg - AnglesAt(jdTT - 0.5).WDeg);

    /// <summary>The axes that turn with the world, as a matrix from them to the J2000 ecliptic.</summary>
    public Matrix3d AxesAt(double jdTT)
    {
        var (ra, dec, w) = AnglesAt(jdTT);
        return Matrix3d.RotationX(-Frames.ObliquityJ2000) * Matrix3d.RotationZ((90 + ra) * Frames.Deg) * Matrix3d.RotationX((90 - dec) * Frames.Deg)
             * Matrix3d.RotationZ(w % 360 * Frames.Deg);
    }

    private static double JdOf(DateTime utc) => AstroTime.ToJulianDayTT(utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc);

    public GeoPosition ToBodyFixed(Vector3d directionEclipticJ2000, DateTime utc) => GeoPosition.FromVector(AxesAt(JdOf(utc)).Transpose() * directionEclipticJ2000);

    public Matrix3d BodyFixedToEcliptic(DateTime utc) => AxesAt(JdOf(utc));
}
