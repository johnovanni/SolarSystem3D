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

    public static bool IsShown(CelestialBody body, bool showMoons, bool showDwarfPlanets) =>
        body switch
        {
            NaturalSatellite => showMoons,
            DwarfPlanet => showDwarfPlanets,
            _ => true,
        };
}
