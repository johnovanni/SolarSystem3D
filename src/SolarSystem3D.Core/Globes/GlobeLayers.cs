using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>Which layers of a globe are drawn, and which globes are drawn at all.</summary>
public static class GlobeLayers
{
    /// <summary>Clouds replace the surface map unless feature names are on (names need the surface visible).</summary>
    public static bool ShowClouds(GlobeSpec s, bool labelFeatures) => s.Clouds != null && !labelFeatures;

    public static bool ShowSurfaceMap(GlobeSpec s, bool labelFeatures) => s.Clouds == null || labelFeatures;

    public static bool IsShown(CelestialBody body, bool showMoons, bool showDwarfPlanets) =>
        body switch
        {
            NaturalSatellite => showMoons,
            DwarfPlanet => showDwarfPlanets,
            _ => true,
        };
}
