namespace SolarSystem3D.Core.Globes;

/// <summary>On-screen globe diameters (px) at which each globe feature switches on.</summary>
public static class GlobeThresholds
{
    public const double LoadPx = 24;
    public const double FullResPx = 400;
    public const double TerminatorPx = 60;
    public const double NamesPx = 150;

    /// <summary>Decode width for the preview map.</summary>
    public const int PreviewWidth = 1024;
}
