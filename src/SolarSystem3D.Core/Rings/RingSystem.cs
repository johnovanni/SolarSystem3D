using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Rings;

/// <summary>How a planet's rings are drawn.</summary>
public enum RingLook
{
    /// <summary>As bright and as opaque as they are, from their measured opacity.</summary>
    AsTheyAre,
    /// <summary>Somewhat brighter than they are, and no line thinner than one dot, as they could not be found otherwise.</summary>
    ThinAndDark,
    /// <summary>Far brighter than they are, as they could not be seen otherwise.</summary>
    Brightened,
}

/// <summary>A wide, round ring. Lengths are from the planet's center.</summary>
/// <param name="Tau">Its optical depth, seen straight down.</param>
/// <param name="Reflectivity">The part of the light that its particles send back, 0 to 1.</param>
public sealed record RingBand(string Name, double InnerKm, double OuterKm, double Tau, double Reflectivity);

/// <summary>
/// A narrow ring, which may be off center, and wider where it is farther from the planet.
/// Longitudes are in the planet's ring plane, eastward from where that plane crosses the Earth's equator of J2000 going north
/// (<see cref="Frames.EclipticFromPlaneWithPole"/>), around the pole that the planet turns eastward about.
/// </summary>
/// <param name="PeriapsisDeg">Where it was nearest to the planet at <see cref="Epoch"/>.</param>
/// <param name="DegPerDay">How fast that place moves on.</param>
public sealed record NarrowRing(string Name, double SemiMajorKm, double Eccentricity, double MinWidthKm, double MaxWidthKm, double Tau, double Reflectivity,
    double PeriapsisDeg = 0, double DegPerDay = 0)
{
    /// <summary>1986-01-19 12:00 TDB, the date of French et al. (2024).</summary>
    public const double Epoch = 2446450.0;

    /// <summary>How far its middle is from the planet's center, and how wide it is, at a longitude on a date (TT).</summary>
    public (double RadiusKm, double WidthKm) At(double longitudeDeg, double jdTT)
    {
        double anomaly = (longitudeDeg - PeriapsisDegAt(jdTT)) * Frames.Deg, cos = Math.Cos(anomaly);
        double radius = SemiMajorKm * (1 - Eccentricity * Eccentricity) / (1 + Eccentricity * cos);
        // From least to greatest in step with the distance.
        double part = Eccentricity > 0 ? (radius / SemiMajorKm - 1 + Eccentricity) / (2 * Eccentricity) : 0.5;
        return (radius, MinWidthKm + (MaxWidthKm - MinWidthKm) * Math.Clamp(part, 0, 1));
    }

    public double PeriapsisDegAt(double jdTT) => Frames.NormalizeDegrees(PeriapsisDeg + DegPerDay * (jdTT - Epoch));
}

/// <summary>A bright stretch of Neptune's outermost ring.</summary>
/// <param name="AheadDeg">How far its middle is ahead of the middle of Fraternité.</param>
/// <param name="GoneJd">When it could no longer be seen; null if it still can.</param>
public sealed record RingArc(string Name, double AheadDeg, double LengthDeg, double? GoneJd = null)
{
    // The middle of Fraternité at 251.88 degrees at JD 2447757.0, on Neptune's clock (Porco et al. 1995), and the arcs' motion (Souami et al. 2022).
    private const double Epoch = 2447757.0, AtEpochDeg = 251.88, DegPerDay = 820.11178;

    /// <summary>The longitude of its middle on a date (TT) at Neptune, counted as <see cref="NarrowRing"/> says.</summary>
    public double MiddleDeg(double jdTT) => Frames.NormalizeDegrees(AtEpochDeg + AheadDeg + DegPerDay * (jdTT - Epoch));

    public bool IsThere(double jdTT) => !(jdTT >= GoneJd);
}

/// <summary>The rings of one planet.</summary>
/// <param name="ArcRadiusKm">How far out the arcs are; 0 without arcs.</param>
/// <param name="Red">The color of the rings, as light sent back: the strongest of the three is 1.</param>
/// <param name="Note">What to say on the screen where the rings are drawn otherwise than they look; empty if there is nothing to say.</param>
/// <param name="About">Which rings the planet has, for its facts on the screen.</param>
/// <param name="LeftOut">Which of the planet's rings are not drawn; empty if none.</param>
public sealed record RingSystem(string PlanetId, RingLook Look, IReadOnlyList<RingBand> Bands, IReadOnlyList<NarrowRing> Narrow, IReadOnlyList<RingArc> Arcs, double ArcRadiusKm,
    (double Red, double Green, double Blue) Color, string Note, string About, string LeftOut, string Source)
{
    /// <summary>The distance that no ring drawn goes beyond.</summary>
    public double OuterKm { get; } = Bands.Select(b => b.OuterKm).Concat(Narrow.Select(r => r.SemiMajorKm * (1 + r.Eccentricity) + r.MaxWidthKm / 2)).Max();

    /// <summary>What to say about the rings among the facts of the planet.</summary>
    public string Facts => LeftOut == "" ? About : $"{About} Not drawn: {LeftOut}.";

    /// <summary>Of rings that are drawn far brighter than they are: the brightest of them, of white, and how much of the difference in thickness is seen (1: all of it; 0: all are alike). Chosen.</summary>
    public (double Brightest, double Evened) Shine { get; init; } = (RingTone.Brightened, RingTone.Evened);

    /// <summary>The greatest optical depth in the table.</summary>
    public double GreatestTau { get; } = Bands.Select(b => b.Tau).Concat(Narrow.Select(r => r.Tau)).Max();

    /// <summary>How opaque the wide rings were measured to be, every few km; null where only the figures of the <see cref="Bands"/> are known.</summary>
    public SaturnProfile? Profile => PlanetId == "699" ? SaturnProfile.Default : null;

    /// <summary>The optical depth of the wide rings, seen straight down, at a distance from the planet's center.</summary>
    public double TauAt(double radiusKm) => Profile is { } measured ? measured.TauAt(radiusKm) : BandAt(radiusKm)?.Tau ?? 0;

    public double ReflectivityAt(double radiusKm) => BandAt(radiusKm)?.Reflectivity ?? 0;

    private RingBand? BandAt(double radiusKm)
    {
        foreach (var band in Bands)
            if (radiusKm >= band.InnerKm && radiusKm < band.OuterKm) return band;
        return null;
    }
}
