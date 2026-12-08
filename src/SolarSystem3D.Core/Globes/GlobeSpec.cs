using AstroCore.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>Everything needed to draw one textured globe: its map, orientation model, shape and map notes.</summary>
public sealed record GlobeSpec(
    string BodyId,
    string Name,
    string? MapFile,
    IBodyRotation Rotation,
    double EquatorialKm,
    double PolarKm,
    string Caption,
    string Credit,
    string? FeatureFile,
    GlobeCloudLayer? Clouds = null,
    bool Emissive = false)
{
    /// <summary>Polar radius divided by equatorial radius.</summary>
    public double PolarRatio => PolarKm / EquatorialKm;
}
