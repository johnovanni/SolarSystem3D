using AstroCore.Astronomy;
using AstroCore.Orbits;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>The path round the Sun of a small world that goes round another one, as Dimorphos round Didymos: the other's place, and its own from there.</summary>
/// <param name="lead">The orbit of the other one round the Sun.</param>
/// <param name="beside">Where it is from the other one.</param>
internal sealed class CompanionOrbit(IOrbitModel lead, IOrbitModel beside) : IOrbitModel
{
    public IOrbitModel Lead => lead;
    public IOrbitModel Beside => beside;

    public Vector3d PositionAt(double jdTT) => lead.PositionAt(jdTT) + beside.PositionAt(jdTT);

    /// <summary>Once round the Sun. Its own turn round the other one is among the body's details.</summary>
    public double? PeriodDays => lead.PeriodDays;

    /// <summary>The line of the other one: beside it, the two are one at any scale that shows the Sun.</summary>
    public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu) => lead.SamplePath(jdTT, segments, maxRadiusAu);

    public OrbitSummary Describe(double jdTT) => lead.Describe(jdTT);
}

/// <summary>What a small world goes round, if that is another small world.</summary>
/// <param name="LeadId">The other one.</param>
/// <param name="IsPair">The two are nearly of one size, so that neither is called the other's moon.</param>
/// <param name="Km">How far apart they are, and</param>
/// <param name="Days">how long one turn takes.</param>
/// <param name="Orbit">A circle for the dates on which the app has no places from JPL.</param>
public sealed record Companion(string LeadId, bool IsPair, double Km, double Days, IOrbitModel Orbit);
