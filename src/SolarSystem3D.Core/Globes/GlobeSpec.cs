using AstroCore.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>Everything needed to draw one textured globe: its map, orientation model, shape and map notes.</summary>
/// <param name="HasBlackAreas">The map is black where its source has no picture, on more than a hundredth of the globe.</param>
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
    bool Emissive = false,
    bool SurfaceMapOnlyWithNames = false,
    string? CaptionWithoutNames = null,
    bool HasBlackAreas = false)
{
    /// <summary>The map note for the current "Feature names" setting: bodies with <see cref="SurfaceMapOnlyWithNames"/> (Venus) show a
    /// plain ball, with their own note, while names are off.</summary>
    public string CaptionFor(bool labelFeatures) => !labelFeatures && CaptionWithoutNames != null ? CaptionWithoutNames : Caption;

    /// <summary>Polar radius divided by equatorial radius.</summary>
    public double PolarRatio => PolarKm / EquatorialKm;
}
