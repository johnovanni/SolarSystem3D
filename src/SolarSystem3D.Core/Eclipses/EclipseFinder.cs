using AstroCore.Astronomy;
using AstroCore.Ephemeris;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Core.Eclipses;

/// <summary>What is seen of an eclipse at best: of the Sun from some place on the Earth, or of the Moon. <see cref="RingAndTotal"/>: total for some places, and a ring for others.</summary>
public enum EclipseKind { Partial, Ring, RingAndTotal, Total }

/// <summary>An eclipse of the Sun or the Moon. The times are terrestrial.</summary>
/// <param name="On">Where the shadow falls: on the Earth or on the Moon.</param>
/// <param name="Jd">When the axis of the shadow is nearest to the middle of that body.</param>
/// <param name="FromJd">For the Earth, when the soft shadow first touches it; for the Moon, when the full shadow does.</param>
public sealed record Eclipse(CelestialBody On, EclipseKind Kind, double Jd, double FromJd, double UntilJd);

/// <summary>A planet passes before the Sun, for an eye in the middle of another one. The times are terrestrial, those at which it is seen.</summary>
/// <param name="Jd">When it is nearest to the middle of the Sun.</param>
/// <param name="FromJd">When its disk first touches that of the Sun.</param>
public sealed record Crossing(CelestialBody From, CelestialBody Body, double Jd, double FromJd, double UntilJd);

/// <summary>
/// Finds eclipses, and planets that pass before the Sun, from the app's own places of the bodies: so what it finds is always what the picture shows then. There is no table. It goes from new Moon to new Moon, or from one
/// time that a planet overtakes another to the next, and looks closely only there.
/// </summary>
public static class EclipseFinder
{
    /// <summary>Crossings are looked for from 1800, from where on the app's places are good enough, to 2150. Some are so rare that the search would go on for thousands of years.</summary>
    public static readonly double FirstJd = AstroTime.ToJulianDayTT(new DateTime(1800, 1, 1, 0, 0, 0, DateTimeKind.Utc)), LastJd = AstroTime.ToJulianDayTT(new DateTime(2150, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private const double AuKm = GlobeGeometry.AuKm, KmPerDayOfLight = 299_792.458 * 86_400;
    /// <summary>A new Moon, on average, and the time from one to the next.</summary>
    private const double NewMoonJd = 2_451_550.1, MonthDays = 29.530588861;
    /// <summary>The Moon for its full shadow on the Earth: sunlight still comes through the valleys at its edge, so NASA's lists have it 0.7 km smaller than it is on average (0.272281 radii of the Earth).</summary>
    private const double MoonWithoutMountainsKm = 0.272281 * 6378.137;

    /// <summary>Whether the places of the planets and the Moon come from JPL at a time, from 1950 to the end of 2049. Outside they come from simpler formulas, and what is found is only about right.</summary>
    public static bool IsExact(double jdTT) => PlanetEphemeris.Weight(jdTT) >= 1;

    // ------------------------------------------------------------------ eclipses

    /// <summary>The next eclipse of the Sun after a time, or the last before it, by its middle.</summary>
    public static Eclipse? OfTheSun(SolarSystem system, double jdTT, bool forward) => Find(system, jdTT, forward, 0, AtNewMoon);

    /// <summary>The same for the Moon. The faint ones, in which it only passes the soft edge of the shadow, are left out: hardly anyone can see them.</summary>
    public static Eclipse? OfTheMoon(SolarSystem system, double jdTT, bool forward) => Find(system, jdTT, forward, 0.5, AtFullMoon);

    private static Eclipse? Find(SolarSystem system, double jdTT, bool forward, double phase, Func<CelestialBody, CelestialBody, double, Eclipse?> look)
    {
        if (system.Find("Earth") is not { } earth || system.Find("Moon") is not { } moon) return null;
        int step = forward ? 1 : -1;
        double first = Math.Round((jdTT - NewMoonJd) / MonthDays - phase) - step;
        for (int k = 0; k < 100; k++) // there is one of each sort within three years and a half
        {
            var found = look(earth, moon, NewMoonJd + (first + step * k + phase) * MonthDays);
            if (found is not null && (forward ? found.Jd > jdTT : found.Jd < jdTT)) return found;
        }
        return null;
    }

    private static Eclipse? AtNewMoon(CelestialBody earth, CelestialBody moon, double about)
    {
        double jd = Least(t => ShadowCasters.AxisOf(moon, earth, t).OffKm, about - 1, about + 1);
        var (axis, reach) = OnEarth(jd);
        if (axis.OffKm >= reach + axis.HalfKm(moon.RadiusKm)) return null;
        double Edge(int way, Func<double, bool> inside) => EdgeOf(inside, jd, way * 0.25);
        double from = Edge(-1, Touches), until = Edge(1, Touches);
        return new(earth, Kind(), jd, from, until);

        bool Touches(double t) => OnEarth(t) is var (a, r) && a.OffKm < r + a.HalfKm(moon.RadiusKm);
        // How far the edge of the flattened Earth is from its middle, on the side where the axis passes.
        (ShadowAxis Axis, double ReachKm) OnEarth(double t)
        {
            var a = ShadowCasters.AxisOf(moon, earth, t);
            if (!GlobeCatalog.TryGet(earth.Id, out var globe)) return (a, earth.RadiusKm);
            var toAxis = (a.Km + a.Way * a.AlongKm) * (1 / Math.Max(a.OffKm, 1e-9));
            double sine = Vector3d.Dot(toAxis, globe.Rotation.BodyFixedToEcliptic(TerrestrialTime.ToUtc(t)) * new Vector3d(0, 0, 1)), polar = globe.PolarRatio;
            return (a, globe.EquatorialKm * Math.Sqrt(1 - sine * sine * (1 - polar * polar)));
        }
        EclipseKind Kind()
        {
            double Full(double t) => OnEarth(t) is var (a, r) ? a.FullKm(MoonWithoutMountainsKm) + (MoonWithoutMountainsKm - a.FullKm(MoonWithoutMountainsKm)) / a.AlongKm * Math.Sqrt(Math.Max(0, r * r - a.OffKm * a.OffKm)) : 0;
            double middle = Full(jd);
            if (axis.OffKm >= reach + Math.Abs(middle)) return EclipseKind.Partial;
            if (axis.OffKm >= reach) return middle > 0 ? EclipseKind.Total : EclipseKind.Ring; // only the edge of the shadow is on the ground
            bool OnGround(double t) => OnEarth(t) is var (a, r) && a.OffKm < r;
            double begin = Full(Edge(-1, OnGround)), end = Full(Edge(1, OnGround));
            return middle <= 0 ? EclipseKind.Ring : begin <= 0 || end <= 0 ? EclipseKind.RingAndTotal : EclipseKind.Total; // the middle is nearest to the Moon, where the shadow is widest
        }
    }

    private static Eclipse? AtFullMoon(CelestialBody earth, CelestialBody moon, double about)
    {
        double jd = Least(t => ShadowCasters.AxisOf(earth, moon, t).OffKm, about - 1, about + 1), radius = (GlobeCatalog.TryGet(earth.Id, out var globe) ? globe.EquatorialKm : earth.RadiusKm) * ShadowCasters.EarthsAir;
        bool Reaches(double t, double moonKm) => ShadowCasters.AxisOf(earth, moon, t) is var a && a.OffKm < a.FullKm(radius) + moonKm;
        if (!Reaches(jd, moon.RadiusKm)) return null;
        return new(moon, Reaches(jd, -moon.RadiusKm) ? EclipseKind.Total : EclipseKind.Partial, jd, EdgeOf(t => Reaches(t, moon.RadiusKm), jd, -0.25), EdgeOf(t => Reaches(t, moon.RadiusKm), jd, 0.25));
    }

    // ------------------------------------------------------------------ planets before the Sun

    /// <summary>The planets that can pass before the Sun for one of them, from the Sun outward.</summary>
    public static IReadOnlyList<CelestialBody> InsideOf(SolarSystem system, CelestialBody planet) =>
        planet is Planet { Orbit: not null } ? [.. system.Planets.Where(p => Period(p) < Period(planet)).OrderBy(Period)] : [];

    /// <summary>The next time after a time that a planet passes before the Sun, or the last before it, by its middle. Null: there is none from 1800 to 2150.</summary>
    public static Crossing? Crossing(CelestialBody from, CelestialBody body, double jdTT, bool forward)
    {
        double rate = 1 / Period(body) - 1 / Period(from); // overtakings a day, on average
        if (!(rate > 0)) return null;
        double start = Math.Clamp(jdTT, FirstJd, LastJd), first = start - Turns(start) / rate;
        for (int k = -1; ; k++)
        {
            double about = first + (forward ? k : -k) / rate;
            if (about > LastJd + 1 / rate || about < FirstJd - 1 / rate) return null;
            double together = about;
            for (int i = 0; i < 12; i++) // to where both are in the same direction from the Sun
            {
                double now = Turns(together), speed = Math.Max((Turns(together + 0.05) - Turns(together - 0.05)) / 0.1, 0.2 * rate), by = now / speed;
                together -= by;
                if (Math.Abs(by) < 1e-5) break;
            }
            var found = Near(together);
            if (found is null || found.Jd < FirstJd || found.Jd > LastJd) continue;
            if (forward ? found.Jd > jdTT : found.Jd < jdTT) return found;
        }

        // How far ahead the inner one is, in turns from -1/2 to 1/2.
        double Turns(double t)
        {
            Vector3d a = body.PositionAt(t), b = from.PositionAt(t);
            return Math.IEEERemainder(Math.Atan2(a.Y, a.X) - Math.Atan2(b.Y, b.X), 2 * Math.PI) / (2 * Math.PI);
        }

        Crossing? Near(double t)
        {
            var (apart, both) = Apart(from, body, t);
            if (!(apart < 4 * both)) return null;
            double inner = body.PositionAt(t).Length, outer = from.PositionAt(t).Length, speed = Math.Max((Turns(t + 0.05) - Turns(t - 0.05)) / 0.1, 0.2 * rate);
            double half = 6 * ShadowCasters.SunKm / AuKm * (outer - inner) / (inner * outer) / (2 * Math.PI) / speed + outer * AuKm / KmPerDayOfLight; // days: some widths of the Sun, and as long as the light needs
            double middle = Least(x => Apart(from, body, x).Apart, t - half, t + half);
            if (!IsBeforeTheSun(from, body, middle)) return null;
            return new(from, body, middle, EdgeOf(x => IsBeforeTheSun(from, body, x), middle, -half), EdgeOf(x => IsBeforeTheSun(from, body, x), middle, half));
        }
    }

    /// <summary>Whether the disk of a body lies over that of the Sun or touches it, for an eye in the middle of another one.</summary>
    public static bool IsBeforeTheSun(CelestialBody from, CelestialBody body, double jdTT) => Apart(from, body, jdTT) is var a && a.Apart < a.Both;

    /// <summary>Where a body is seen at a time from another: where it was when the light left it that arrives then. From the Sun, in AU.</summary>
    public static double SeenJd(CelestialBody from, CelestialBody body, double jdTT) => jdTT - (body.PositionAt(jdTT) - from.PositionAt(jdTT)).Length * AuKm / KmPerDayOfLight;

    /// <summary>The angle between the middle of a body and that of the Sun, and the sum of their radii as they are seen. A body behind the Sun, or beside it, is far away.</summary>
    private static (double Apart, double Both) Apart(CelestialBody from, CelestialBody body, double jdTT)
    {
        var eye = from.PositionAt(jdTT);
        Vector3d toBody = body.PositionAt(SeenJd(from, body, jdTT)) - eye, toSun = eye * -1;
        double both = Math.Asin(ShadowCasters.SunKm / (toSun.Length * AuKm)) + Math.Asin(body.RadiusKm / (toBody.Length * AuKm));
        return (toBody.Length < toSun.Length ? Math.Atan2(Vector3d.Cross(toBody, toSun).Length, Vector3d.Dot(toBody, toSun)) : Math.PI, both);
    }

    private static double Period(CelestialBody planet) => planet.Orbit!.Describe(AstroTime.J2000).PeriodDays!.Value;

    // ------------------------------------------------------------------ searching

    /// <summary>The time at which something is least that has one low place between two times, to a tenth of a second.</summary>
    private static double Least(Func<double, double> f, double a, double b)
    {
        const double part = 0.6180339887498949;
        double x = b - part * (b - a), y = a + part * (b - a), fx = f(x), fy = f(y);
        while (b - a > 1e-6)
        {
            if (fx < fy) { (b, y, fy) = (y, x, fx); x = b - part * (b - a); fx = f(x); }
            else { (a, x, fx) = (x, y, fy); y = a + part * (b - a); fy = f(y); }
        }
        return (a + b) / 2;
    }

    /// <summary>When something ends that is so at one time and no longer so many days after it (or before, if negative).</summary>
    private static double EdgeOf(Func<double, bool> isSo, double jd, double days)
    {
        double yes = jd, no = jd + days;
        while (Math.Abs(no - yes) > 1e-6)
        {
            double middle = (yes + no) / 2;
            if (isSo(middle)) yes = middle; else no = middle;
        }
        return yes;
    }
}
