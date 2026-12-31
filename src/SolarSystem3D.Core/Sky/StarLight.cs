namespace SolarSystem3D.Core.Sky;

/// <summary>
/// How a star is drawn. The dots of the bodies are signs, not their brightness, and true differences between stars could not be shown. So the stars have a scale of their own: their order is true, and the differences are
/// made smaller, so that none is taken for a body.
/// </summary>
public static class StarLight
{
    /// <summary>The faintest stars that are shown, and how many magnitudes brighter the strongest dot is.</summary>
    private const double Faintest = 5.5, Range = 7;

    private static double Part(double magnitude) => Math.Clamp((Faintest - magnitude) / Range, 0, 1);

    /// <summary>The width of its dot, in units of the window: from 1.6 to 3.4. An asteroid has 2, and the smallest dot of a moon 3.5.</summary>
    public static double Size(double magnitude) => 1.6 + 1.8 * Part(magnitude);

    /// <summary>From 0.5 to 0.95, where the dot of a moon has 1.</summary>
    public static double Strength(double magnitude) => 0.5 + 0.45 * Part(magnitude);

    /// <summary>
    /// How much of the stars comes through the air and clouds round an eye: 1 is all. By day the lit air outshines them; from under thick clouds or haze there are never any.
    /// </summary>
    /// <param name="worldId">The world whose ground, or cloud tops, are below.</param>
    /// <param name="sunHeightDeg">Of the Sun over the horizon there.</param>
    public static double Through(string worldId, double heightKm, double sunHeightDeg) => worldId switch
    {
        EarthId => Math.Max(Night(sunHeightDeg), Rise(heightKm, 20, 80)),
        "499" => Math.Max(Night(sunHeightDeg), Rise(heightKm, 15, 60)),
        "299" => Rise(heightKm, 55, 90), // the clouds end at about 70 km
        "606" => Rise(heightKm, 100, 500), // the haze
        "599" or "699" or "799" or "899" => Rise(heightKm, -20, 20),
        _ => 1,
    };

    public const string EarthId = "399";

    /// <summary>None while the Sun is up, and all when it is 12 degrees down.</summary>
    private static double Night(double sunHeightDeg) => Rise(-sunHeightDeg, 3, 12);

    private static double Rise(double x, double from, double to)
    {
        double t = Math.Clamp((x - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
