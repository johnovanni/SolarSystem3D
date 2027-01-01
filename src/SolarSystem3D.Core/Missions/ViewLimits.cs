using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// How close a view may come to a craft, by the size of the world it is at. For every planet and moon, and for the asteroids that Galileo and New Horizons passed: 2,000 km, and 300 km near
/// the ground. At the small worlds where a craft stays, those would leave the world a dot.
/// </summary>
/// <param name="ClosestKm">The closest to a craft in flight.</param>
/// <param name="ClosestNearGroundKm">The closest to a craft within <paramref name="NearGroundKm"/> of the ground.</param>
/// <param name="NearGroundKm">Below this height the craft counts as near the ground. Zero where no craft lands.</param>
public readonly record struct ViewLimits(double ClosestKm, double ClosestNearGroundKm, double NearGroundKm)
{
    /// <summary>At a small world the view comes to this many of its greatest radii, and the ground is near below this many.</summary>
    private const double ClosestRadii = 4, NearGroundRadii = 2;

    /// <summary>The closest near the ground of a small world, in km.</summary>
    private const double SmallNearGroundKm = 0.3;

    /// <summary>Up to the first number of radii from a small world its own limits count in full, and from the second on the usual ones.</summary>
    private const double NearRadii = 100, FarRadii = 400;

    /// <summary>Worlds of a km or two across that are passed at hundreds of km, which is hundreds of their radii: Dinkinesh, Didymos and Dimorphos, and Comet Grigg-Skjellerup. Their own limits count up to this far, in km.</summary>
    private static readonly HashSet<string> PassedFarOff = ["20152830", "20065803", "120065803", "1000034"];
    private const double NearATinyKm = 1_000;

    /// <summary>Galileo passed Gaspra and Ida, and New Horizons Arrokoth, before there were limits like these. Their views stay as they were.</summary>
    private static readonly HashSet<string> AsBefore = ["20000951", "20000243", "20486958"];

    /// <param name="bodyId">The world that the craft is at, by its Horizons id, or null for none.</param>
    /// <param name="distanceKm">How far the craft is from its center.</param>
    public static ViewLimits For(string? bodyId, double distanceKm)
    {
        if (bodyId is null || !IsSmall(bodyId, out var world))
            return new(Spacecraft.ClosestViewKm, Spacecraft.ClosestNearGroundKm, bodyId is null or GroundFacts.EarthId ? 0 : GroundFacts.TryFor(bodyId)?.NearGroundKm ?? 0); // every craft has left Earth once: its launch is seen from farther off
        double radius = GreatestKm(world), near = ClosestRadii * radius;
        // Little by little in between, so that the camera never jumps: equal steps of the distance as a factor are equal steps of the limit as a factor.
        double ownKm = PassedFarOff.Contains(bodyId) ? NearATinyKm : NearRadii * radius;
        double part = Math.Clamp(Math.Log(distanceKm / ownKm) / Math.Log(FarRadii / NearRadii), 0, 1);
        part = part * part * (3 - 2 * part);
        return new(near * Math.Pow(Spacecraft.ClosestViewKm / near, part), SmallNearGroundKm, NearGroundRadii * radius);
    }

    /// <summary>Whether a body is a small world with limits of its own.</summary>
    public static bool IsSmall(string bodyId, out SmallWorld world) => SmallWorldCatalog.TryGet(bodyId, out world!) && world.TrackId is not null && !AsBefore.Contains(bodyId);

    internal static double GreatestKm(SmallWorld world) => world.Shape?.GreatestRadiusKm ?? world.MeanRadiusKm;
}
