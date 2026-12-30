using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.App.Rendering;

/// <summary>What the panels say of a world's measured shape: where it comes from, and what of the real world is not in the picture.</summary>
public static class ShapeWords
{
    public static string Of(SmallWorld world, CelestialBody body, double jdTT)
    {
        if (world.IsSmooth) return "A smooth ball, flattened by its turning, with the measured radii.";
        string from = world.Doubt is { } doubt ? $"{doubt.From} {doubt.At(jdTT)}. Plain gray: not its real color."
            : world.Map is not null ? "As measured from pictures." : "As measured from pictures or by laser. Plain gray: not its real color.";
        if (body is not Comet) return from;
        return from + (world.HazeKm > 0 ? " Near the Sun its dust is drawn as a haze, whose brightness was chosen. There is no tail." : " There is no haze and no tail.");
    }
}
