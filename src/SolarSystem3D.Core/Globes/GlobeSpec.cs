using AstroCore.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>Everything needed to draw one textured globe: its map, orientation model, shape and map notes.</summary>
/// <param name="HasBlackAreas">The map is black where its source has no picture, on more than a hundredth of the globe, or filled in (<paramref name="FilledNorthOf"/>).</param>
/// <param name="FilledNorthOf">North of about this latitude, in degrees, the map has a plain color, because there is no good picture. Null: nowhere.</param>
/// <param name="PlainColor">The color, as 0xRRGGBB, of the part of the map that is filled in for want of a picture, if that part has no simple outline.</param>
/// <param name="OwnLight">How bright the map is where the Sun does not shine, as a part of its full brightness: for a radar map, as a radar brings its own light. 0 for a picture taken in sunlight.</param>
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
    bool HasBlackAreas = false,
    double? FilledNorthOf = null,
    int? PlainColor = null,
    double OwnLight = 0)
{
    /// <summary>What to say when a clear part of the globe that has no picture is in view. A black area looks like shadow, and can lie on the sunlit
    /// side. There can be shadow as well, so the note does not say that there is none.</summary>
    public string MissingNote =>
        FilledNorthOf is not null ? $"There is no good picture of {Name}'s far north, so a plain color is shown there" :
        PlainColor is not null ? $"There is no good picture of much of {Name}'s north, so a plain color is shown there" :
        $"Parts of {Name} are missing from the map and show as black";

    /// <summary>The map note for the current "Feature names" setting: bodies with <see cref="SurfaceMapOnlyWithNames"/> (Venus) show a
    /// plain ball, with their own note, while names are off.</summary>
    public string CaptionFor(bool labelFeatures) => !labelFeatures && CaptionWithoutNames != null ? CaptionWithoutNames : Caption;

    /// <summary>Polar radius divided by equatorial radius.</summary>
    public double PolarRatio => PolarKm / EquatorialKm;
}
