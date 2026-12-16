using AstroCore.Bodies;
using SolarSystem3D.Core.Sun;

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
        Make("599", "Jupiter", "jupiter", BodyRotations.Jupiter,
            CloudCaption("2025", "color stretched for display; not as the eye sees",
                "The poles (beyond about 78°) were out of view or too near the limb and are unmapped (black)."), OpalCredit, featureFile: null, hasBlackAreas: true),
        Make("699", "Saturn", "saturn", BodyRotations.Saturn,
            CloudCaption("2026", "one brightness scale for all three filters, so the relative colors are kept; its blue filter is violet, so it looks more orange than to the eye",
                "North of about 65°N (out of view or too near the limb) and a band just north of the equator (hidden by the rings) are unmapped (black)."),
            OpalCredit, featureFile: null, hasBlackAreas: true),
        Make("799", "Uranus", "uranus", BodyRotations.Uranus,
            FaintCaption("2026", "one brightness scale for all three filters, so the relative colors are kept; not exactly as the eye sees",
                "South of about 1°N was out of view from Earth or too near the limb and is unmapped (black)."), OpalCredit, featureFile: null, hasBlackAreas: true),
        Make("899", "Neptune", "neptune", BodyRotations.Neptune,
            FaintCaption("2026", "one brightness scale for all three filters, so the relative colors are kept; not exactly as the eye sees",
                "North of about 50°N was out of view from Earth or too near the limb and is unmapped (black)."), OpalCredit, featureFile: null, hasBlackAreas: true),
        Make("999", "Pluto", "pluto", BodyRotations.Pluto,
            "Black-and-white New Horizons mosaic. South of about 30°S was in darkness during the flyby and is unmapped (black).",
            "New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology", hasBlackAreas: true),
        MakeSun(),
    };

    // Hubble OPAL (Outer Planet Atmospheres Legacy), CC BY 4.0; the credit names are the product's own license attribution.
    private const string OpalCredit = "NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL)";

    private static string CloudCaption(string year, string color, string coverage) =>
        $"Cloud map from {year} (Hubble, {color}). Bands and spots drift, so features will not match this date. {coverage}";

    private static string FaintCaption(string year, string color, string coverage) =>
        $"Low-resolution Hubble map from {year} ({color}): real detail is faint. Clouds drift, so features will not match this date. {coverage}";

    // Credits, years and wording of every map are confirmed against its source and recorded in Assets/Maps/CREDITS.md.
    // Venus: with "Feature names" off it is a plain pale-yellow ball (no global map of its ultraviolet clouds exists, see CREDITS.md);
    // with names on it shows the Magellan radar surface.
    private static GlobeSpec MakeVenus()
    {
        var (eq, polar) = BodyConstants.Radii("venus");
        return new GlobeSpec("299", "Venus", "venus-radar.jpg", BodyRotations.Venus, eq, polar,
            "Surface by radar (Magellan), seen through the clouds. Black patches were not mapped.",
            "PDS Geosciences Node (NASA Magellan); USGS Astrogeology", "venus.tsv",
            SurfaceMapOnlyWithNames: true,
            CaptionWithoutNames: "Venus is covered in cloud and looks nearly plain pale yellow to the eye. No full map of its ultraviolet " +
                                 "cloud patterns exists. Turn on Feature names to see the surface by radar (Magellan).",
            HasBlackAreas: true);
    }

    private static GlobeSpec MakeSun()
    {
        var (eq, polar) = BodyConstants.Radii("sun");
        return new GlobeSpec("10", "Sun", null, BodyRotations.Sun, eq, polar,
            SunCaption.Note, "", null, Emissive: true);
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

    private static GlobeSpec Make(string id, string name, string file, IBodyRotation rotation, string caption, string credit, string? featureFile = "", bool hasBlackAreas = false)
    {
        var (eq, polar) = BodyConstants.Radii(name);
        return new GlobeSpec(id, name, file + ".jpg", rotation, eq, polar, caption, credit, featureFile == "" ? file + ".tsv" : featureFile,
            HasBlackAreas: hasBlackAreas);
    }
}
