using AstroCore.Bodies;

namespace SolarSystem3D.Core.Globes;

/// <summary>The bodies that get a textured globe (real global map, mean diameter at least <see cref="MinDiameterKm"/>).</summary>
public static class GlobeCatalog
{
    public const double MinDiameterKm = 2000;

    public static IReadOnlyList<GlobeSpec> All { get; } = new[]
    {
        Make("399", "Earth", "earth", BodyRotations.Earth,
            "NASA Blue Marble: a cloud-free composite of July 2004's satellite images.",
            "NASA Earth Observatory (Blue Marble Next Generation)"),
        Make("301", "Moon", "moon", BodyRotations.Moon,
            "LRO color mosaic, color balanced for display. Polar regions (above 70°) in monochrome.",
            "NASA's Scientific Visualization Studio (CGI Moon Kit, LROC WAC)"),
        Make("499", "Mars", "mars", BodyRotations.Mars,
            "Viking mosaic, color added from low-resolution data.",
            "USGS Astrogeology (Viking MDIM 2.1 colorized)"),
        Make("199", "Mercury", "mercury", BodyRotations.Mercury,
            "MESSENGER enhanced color: not what the eye would see; color differences are exaggerated.",
            "Applied Coherent Technology Corp.; NASA/JHU APL/ASU/Carnegie Science (MESSENGER MDIS); USGS Astrogeology"),
        MakeVenus(),
        Make("599", "Jupiter", "jupiter", BodyRotations.Jupiter, CloudCaption, "NASA/JPL (Cassini)", featureFile: null),
        Make("699", "Saturn", "saturn", BodyRotations.Saturn, CloudCaption, "NASA/JPL (Cassini)", featureFile: null),
        Make("799", "Uranus", "uranus", BodyRotations.Uranus, FaintCaption, "NASA/ESA Hubble", featureFile: null),
        Make("899", "Neptune", "neptune", BodyRotations.Neptune, FaintCaption, "NASA/ESA Hubble", featureFile: null),
        Make("999", "Pluto", "pluto", BodyRotations.Pluto,
            "Black-and-white New Horizons mosaic. South of about 30°S was in darkness during the flyby and is unmapped (black).",
            "New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology"),
        MakeSun(),
    };

    private const string CloudCaption = "Cloud map from <year>. Bands and spots drift, so features will not match this date.";
    private const string FaintCaption = "Low-resolution Hubble map: real detail is faint.";

    // Credits, years and wording are confirmed against each source when the maps are added (Tasks 3 and 4).
    private static GlobeSpec MakeVenus()
    {
        var (eq, polar) = BodyConstants.Radii("venus");
        var clouds = new GlobeCloudLayer("venus-clouds.jpg", VenusClouds.Rotation(VenusCloudMapEpochUtc), VenusClouds.RadiusFactor,
            "Clouds in ultraviolet light (Akatsuki). To the eye Venus looks nearly plain pale yellow. Cloud pattern is a sample, not this date's.",
            "JAXA/ISAS (Akatsuki UVI)");
        return new GlobeSpec("299", "Venus", "venus-radar.jpg", BodyRotations.Venus, eq, polar,
            "Surface by radar (Magellan), seen through the clouds. Black patches were not mapped.",
            "PDS Geosciences Node (NASA Magellan); USGS Astrogeology", "venus.tsv", clouds);
    }

    // Placeholder map epoch; Task 4 supplies the real value.
    private static readonly DateTime VenusCloudMapEpochUtc = new(2016, 1, 1, 0, 0, 0, DateTimeKind.Utc); // cite in Task 4

    private static GlobeSpec MakeSun()
    {
        var (eq, polar) = BodyConstants.Radii("sun");
        return new GlobeSpec("10", "Sun", null, BodyRotations.Sun, eq, polar,
            "Shows only the side of the Sun that faced Earth; the far side is plain.", "", null, Emissive: true);
    }

    public static bool TryGet(string bodyId, out GlobeSpec spec)
    {
        foreach (var g in All)
        {
            if (g.BodyId == bodyId) { spec = g; return true; }
        }
        spec = null!;
        return false;
    }

    private static GlobeSpec Make(string id, string name, string file, IBodyRotation rotation, string caption, string credit, string? featureFile = "")
    {
        var (eq, polar) = BodyConstants.Radii(name);
        return new GlobeSpec(id, name, file + ".jpg", rotation, eq, polar, caption, credit, featureFile == "" ? file + ".tsv" : featureFile);
    }
}
