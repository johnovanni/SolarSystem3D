using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>Which layers of a globe are drawn, and which globes are drawn at all.</summary>
public static class GlobeLayers
{
    /// <summary>
    /// Whether the surface map is drawn. Venus's radar surface only shows when feature names are on (names need the surface
    /// visible); with names off Venus is a plain ball, because no global map of its cloud patterns exists. Titan's haze hides its
    /// surface in the same way. Every other body always shows its map.
    /// </summary>
    public static bool ShowSurfaceMap(GlobeSpec s, bool labelFeatures) => !s.SurfaceMapOnlyWithNames || labelFeatures;

    /// <summary>The Sun is drawn at most 10 times its true size, whatever the body-scale slider says; every other body at the slider's scale.</summary>
    public const double StarScaleCap = 10;

    /// <summary>The scale <paramref name="body"/> is drawn at for the slider value <paramref name="bodyScale"/>.</summary>
    public static double DrawScale(CelestialBody body, double bodyScale) => body is Star ? Math.Min(bodyScale, StarScaleCap) : bodyScale;

    public static bool IsShown(CelestialBody body, bool showMoons, bool showDwarfPlanets) =>
        body switch
        {
            NaturalSatellite => showMoons,
            DwarfPlanet => showDwarfPlanets,
            _ => true,
        };
}
