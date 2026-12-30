using System.Runtime.CompilerServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Core.Eclipses;

/// <summary>A body that stands before the Sun for some place on another.</summary>
/// <param name="Km">Where it was when the light passed it that arrives now, from the middle of the other body, along the axes of the ecliptic.</param>
/// <param name="RadiusKm">Of its equator. The Earth's air makes its shadow on the Moon a little larger, and that is in it.</param>
/// <param name="PolarRatio">The radius at its poles divided by that of its equator.</param>
/// <param name="Pole">The way to its pole, of length 1.</param>
/// <param name="Covers">How much of the Sun it covers at most, from 0 to 1, seen from the nearest place on the other body.</param>
public sealed record ShadowCaster(CelestialBody Body, Vector3d Km, double RadiusKm, double PolarRatio, Vector3d Pole, double Covers)
{
    /// <summary>Its full shadow is not black but red, from light that is bent through its air: that of the Earth.</summary>
    public bool IsRed => Body.Id == ShadowCasters.EarthId;
}

/// <summary>The line from the Sun through a body, past another one.</summary>
/// <param name="OffKm">How far the middle of the other body is from that line.</param>
/// <param name="AlongKm">How far behind the first body that is. Below 0 before it, on the side of the Sun.</param>
/// <param name="FromSunKm">How far the first body is from the Sun.</param>
/// <param name="Way">Along the line, away from the Sun, of length 1.</param>
/// <param name="Km">Where the first body was when the light passed it that arrives now, from the middle of the other.</param>
public readonly record struct ShadowAxis(double OffKm, double AlongKm, double FromSunKm, Vector3d Way, Vector3d Km)
{
    /// <summary>The radius of the full shadow there, for a body of a radius. Below 0 the full shadow has ended, and a ring of the Sun is seen round the body.</summary>
    public double FullKm(double radiusKm) => radiusKm - (ShadowCasters.SunKm - radiusKm) * AlongKm / FromSunKm;
    /// <summary>The radius of the half shadow there.</summary>
    public double HalfKm(double radiusKm) => radiusKm + (ShadowCasters.SunKm + radiusKm) * AlongKm / FromSunKm;
}

/// <summary>
/// Finds the bodies that throw a shadow on another one. The light needs time from the one to the other, 1.3 seconds from the Moon to the Earth, and in that time the first moves on: without it every eclipse of the
/// Sun would be over half a minute late.
/// </summary>
public static class ShadowCasters
{
    public const string EarthId = "399", MoonId = "301";
    /// <summary>The Sun's radius: the IAU's nominal one (2015).</summary>
    public const double SunKm = 695_700;
    /// <summary>How much larger the Earth's air makes its shadow. NASA's list of eclipses of the Moon has the rule of Danjon, 1% of the Earth's radius; Chauvenet's is 2% of the shadow.</summary>
    public const double EarthsAir = 1.01;
    /// <summary>What covers less of the Sun than this throws no shadow that could be seen.</summary>
    public const double Least = 0.01;
    /// <summary>There were never more than seven at once in the years that were tried, on Saturn.</summary>
    public const int Most = 8;

    private const double AuKm = GlobeGeometry.AuKm, KmPerDayOfLight = 299_792.458 * 86_400;

    /// <summary>Those that can matter at all for a body: they are always the same.</summary>
    private static readonly ConditionalWeakTable<CelestialBody, IReadOnlyList<CelestialBody>> Family = [];

    /// <summary>The bodies that cover some of the Sun for some place on this one, those that cover the most first.</summary>
    /// <param name="isThere">Whether a body is in the picture. One that is not throws no shadow. Null: all are.</param>
    public static IReadOnlyList<ShadowCaster> On(CelestialBody body, double jdTT, Func<CelestialBody, bool>? isThere = null)
    {
        var family = Family.GetValue(body, FamilyOf);
        if (family.Count == 0) return [];
        List<ShadowCaster>? found = null;
        double radius = SizeOf(body).Km;
        var here = body.PositionAt(jdTT) * AuKm;
        foreach (var other in family)
        {
            var (km, polar, spec) = SizeOf(other);
            if (other.Id == EarthId) km *= EarthsAir;
            // First where it is now, with room for how far it moves while the light is on its way.
            var now = other.PositionAt(jdTT) * AuKm - here;
            if (!(Vector3d.Dot(now, here) < 0) || isThere?.Invoke(other) == false) continue;
            double far = now.Length, moves = far * 2e-4;
            if (Vector3d.Cross(now, here).Length / here.Length > (radius + km) * 1.01 + SunKm * 1.01 * far / (here.Length - far) + moves) continue;
            var axis = AxisOf(other, body, jdTT);
            if (axis.AlongKm <= 0 || axis.OffKm >= radius + axis.HalfKm(km)) continue;
            double nearest = Math.Max(axis.AlongKm - radius, km), covers = Math.Min(1, Math.Pow(km / nearest / (SunKm / (axis.FromSunKm + nearest)), 2));
            if (covers < Least) continue;
            var pole = spec is null ? new Vector3d(0, 0, 1) : spec.Rotation.BodyFixedToEcliptic(TerrestrialTime.ToUtc(jdTT)) * new Vector3d(0, 0, 1);
            (found ??= []).Add(new(other, axis.Km, km, polar, pole, covers));
        }
        return found is null ? [] : [.. found.OrderByDescending(c => c.Covers).Take(Most)];
    }

    /// <summary>The line from the Sun through a body, past the middle of another, as the light goes that arrives at a time.</summary>
    public static ShadowAxis AxisOf(CelestialBody body, CelestialBody past, double jdTT)
    {
        var here = past.PositionAt(jdTT) * AuKm;
        double far = (body.PositionAt(jdTT) * AuKm - here).Length;
        var then = body.PositionAt(jdTT - far / KmPerDayOfLight) * AuKm;
        double fromSun = then.Length;
        var way = then * (1 / fromSun);
        var from = here - then;
        double along = Vector3d.Dot(from, way);
        return new((from - way * along).Length, along, fromSun, way, from * -1);
    }

    /// <summary>How much of the Sun is seen from the middle of a body, from 0 to 1: enough for one so small that all of it is in the same light.</summary>
    public static double OpenAt(CelestialBody body, IReadOnlyList<ShadowCaster> casters, double jdTT)
    {
        double open = 1;
        var toSun = body.PositionAt(jdTT) * -AuKm;
        foreach (var c in casters)
        {
            var toBody = c.Km;
            open *= SunCover.Open(Math.Asin(SunKm / toSun.Length), Math.Asin(Math.Min(1, c.RadiusKm / toBody.Length)), Math.Atan2(Vector3d.Cross(toBody, toSun).Length, Vector3d.Dot(toBody, toSun)));
        }
        return open;
    }

    private static (double Km, double PolarRatio, GlobeSpec? Spec) SizeOf(CelestialBody body) =>
        GlobeCatalog.TryGet(body.Id, out var spec) ? (spec.EquatorialKm, spec.PolarRatio, spec) : (body.RadiusKm, 1, null);

    /// <summary>A planet's moons, or the planet of a moon and its other moons, without those that are always too small or too far away.</summary>
    private static IReadOnlyList<CelestialBody> FamilyOf(CelestialBody body)
    {
        var planet = body is NaturalSatellite ? body.Parent! : body;
        if (planet is not (Planet or DwarfPlanet)) return [];
        double sunSeen = SunKm / (planet.Orbit!.Describe(AstroTime.J2000).SemiMajorAxisAu is { } a ? a * 1.3 * AuKm : planet.PositionAt(AstroTime.J2000).Length * 1.3 * AuKm);
        double radius = SizeOf(planet).Km;
        double Reach(CelestialBody moon, bool far) => moon.Orbit!.Describe(AstroTime.J2000) is var o && far ? (o.ApoapsisAu ?? double.PositiveInfinity) * AuKm : o.PeriapsisAu * AuKm;
        // The nearest that a moon comes to the planet's ground, or to the ground of another moon.
        double Gap(CelestialBody moon)
        {
            if (moon is not NaturalSatellite { IsIrregular: false } || body is not NaturalSatellite { IsIrregular: false }) return Reach(moon, false) - radius;
            return Math.Max(Reach(moon, false) - Reach(body, true), Reach(body, false) - Reach(moon, true)) - body.RadiusKm;
        }
        bool IsLarge(CelestialBody moon) => moon.RadiusKm / Math.Max(Gap(moon), moon.RadiusKm) > Math.Sqrt(Least) * sunSeen;
        var moons = planet.Satellites.Where(m => m is NaturalSatellite && m != body && IsLarge(m));
        return body == planet ? [.. moons] : [planet, .. moons];
    }
}
