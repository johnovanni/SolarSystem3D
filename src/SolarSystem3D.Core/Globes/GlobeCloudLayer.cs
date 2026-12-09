using AstroCore.Astronomy;
using AstroCore.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>A cloud shell drawn over a globe (Venus), with its own map, rotation and notes.</summary>
public sealed record GlobeCloudLayer(string MapFile, IBodyRotation Rotation, double RadiusFactor, string Caption, string Credit);

/// <summary>Venus's cloud-top layer: a shell slightly above the surface that rotates with the upper-atmosphere super-rotation.</summary>
public static class VenusClouds
{
    public const double RadiusFactor = 1.0116;

    /// <summary>Super-rotation period of the cloud tops in days (retrograde, like the surface).</summary>
    public const double PeriodDays = 4.0; // provisional and not cited: the published values run about 4 to 5 days; see the Task 4 report

    /// <summary>
    /// A rotation with Venus's pole whose prime meridian turns at the cloud rate and matches the surface
    /// frame at <paramref name="mapEpochUtc"/>, so the cloud map sits where it was observed at that moment.
    /// </summary>
    public static IBodyRotation Rotation(DateTime mapEpochUtc)
    {
        const double omega = -360.0 / PeriodDays;
        double dMap = AstroTime.ToJulianDayTT(mapEpochUtc) - AstroTime.J2000;
        var v = IauRotationElements.Venus;
        double wMap = v.W.Evaluate(dMap);
        return new IauRotationModel(new IauRotationElements(v.Alpha0, v.Delta0, new Polynomial(wMap - omega * dMap, omega, 0), []));
    }
}
