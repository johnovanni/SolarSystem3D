namespace SolarSystem3D.Core.Globes;

/// <summary>A named surface feature. Latitude is planetocentric; longitude is east-positive in (-180, 180].</summary>
public sealed record FeatureName(string Name, double LatDeg, double LonEastDeg, double DiameterKm, string Type, bool Key);
