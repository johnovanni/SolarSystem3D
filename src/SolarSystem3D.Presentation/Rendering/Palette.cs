using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App.Rendering;

/// <summary>Colors used by the scene.</summary>
public static class Palette
{
    public static readonly Rgb Background = new(4, 6, 14);
    public static readonly Rgb Grid = new(34, 44, 70);
    public static readonly Rgb GridLabel = new(90, 110, 150);
    public static readonly Rgb DwarfOrbit = new(120, 92, 150);
    public static readonly Rgb MoonOrbit = new(78, 82, 92);
    public static readonly Rgb AsteroidOrbit = new(92, 80, 60);
    public static readonly Rgb CometOrbit = new(30, 72, 86);
    public static readonly Rgb Selection = new(255, 230, 60);
    public static readonly Rgb MoonMarker = new(190, 190, 196);
    public static readonly Rgb DwarfMarker = new(200, 160, 235);
    public static readonly Rgb CometMarker = new(120, 230, 255);

    /// <summary>A spacecraft's path and name: a bright green-blue that no orbit line has.</summary>
    public static readonly Rgb Mission = new(30, 240, 195);

    /// <summary>
    /// Every orbit of a craft in orbit for years, in the view of the whole path: the same green-blue, darker, so that the orbit it is on, bright and thicker,
    /// stands out among some 300.
    /// </summary>
    public static readonly Rgb MissionOrbits = new(14, 112, 91);

    public static readonly Rgb PlanetLabel = new(235, 235, 240);
    public static readonly Rgb DwarfLabel = new(205, 175, 235);
    public static readonly Rgb MoonLabel = new(175, 180, 190);
    public static readonly Rgb FeatureLabel = new(184, 196, 214);
    /// <summary>Names over the bright Sun, when a planet before it is watched.</summary>
    public static readonly Rgb OnTheSun = new(24, 20, 8);
    /// <summary>What is behind the bodies is darker than they are. The ecliptic goes on with the grid round the Sun, in a color that is not one of the orbits.</summary>
    public static readonly Rgb Ecliptic = new(138, 122, 69);
    public static readonly Rgb EclipticLabel = new(150, 136, 88);
    public static readonly Rgb Constellation = new(43, 63, 99);
    public static readonly Rgb ConstellationLabel = new(95, 114, 153);
    public static readonly Rgb StarLabel = new(140, 150, 172);
    /// <summary>The marks of the way the Sun goes, and their names.</summary>
    public static readonly Rgb SunsWay = new(176, 118, 84);
    public static readonly Rgb Terminator = new(230, 195, 106);
    /// <summary>An asteroid that a mission passes, as a plain ball.</summary>
    public static readonly Rgb RockBall = new(176, 168, 158);
    public static readonly Rgb SmallBodyLabel = new(200, 185, 150);

    /// <summary>Asteroid groups drawn as separate marker layers.</summary>
    public enum AsteroidGroup { MainBelt, NearEarth, MarsCrosser, Trojan, Outer }

    public static AsteroidGroup GroupOf(Asteroid a) => a.OrbitClass switch
    {
        "APO" or "ATE" or "AMO" or "IEO" => AsteroidGroup.NearEarth,
        "MCA" => AsteroidGroup.MarsCrosser,
        "TJN" => AsteroidGroup.Trojan,
        "TNO" or "CEN" or "PAA" or "HYA" => AsteroidGroup.Outer,
        _ => AsteroidGroup.MainBelt,
    };

    public static Rgb ColorOf(AsteroidGroup g) => g switch
    {
        AsteroidGroup.NearEarth => new(255, 96, 80),
        AsteroidGroup.MarsCrosser => new(240, 160, 80),
        AsteroidGroup.Trojan => new(120, 200, 110),
        AsteroidGroup.Outer => new(110, 150, 240),
        _ => new(170, 150, 120),
    };

    public static string Describe(AsteroidGroup g) => g switch
    {
        AsteroidGroup.NearEarth => "Near-Earth",
        AsteroidGroup.MarsCrosser => "Mars-crosser",
        AsteroidGroup.Trojan => "Jupiter trojan",
        AsteroidGroup.Outer => "Centaur / TNO",
        _ => "Main belt",
    };
}
