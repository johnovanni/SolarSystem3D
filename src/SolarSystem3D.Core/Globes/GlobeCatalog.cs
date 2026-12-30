using AstroCore.Bodies;
using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Core.Globes;

/// <summary>The bodies that get a textured globe: those with a real global map that are round, of a mean diameter of at least <see cref="MinDiameterKm"/>.</summary>
public static class GlobeCatalog
{
    public const double MinDiameterKm = 390; // Mimas, the smallest moon that is round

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
                "Hubble cannot see the poles. They come from pictures by Juno: from about 78°N on from December 2024 and May 2025, and from about 72°S on from February and April 2019. " +
                "Their color is matched to Hubble's map."),
            OpalCredit + "; NASA/JPL/SwRI/MSSS/Gerald Eichstädt/John Rogers (Juno)", featureFile: null),
        Make("699", "Saturn", "saturn", BodyRotations.Saturn,
            CloudCaption("2026", "one brightness scale for all three filters, so the relative colors are kept; its blue filter is violet, so it looks more orange than to the eye",
                "The far north (out of view in 2026) and a band just north of the equator (hidden by the rings) come from Hubble's map from 2022, matched in color. " +
                "The last 3° around the south pole are filled in with the color beside them."),
            OpalCredit, featureFile: null),
        Make("799", "Uranus", "uranus", BodyRotations.Uranus,
            FaintCaption("2026", "one brightness scale for all three filters, so the relative colors are kept; not exactly as the eye sees",
                "Around the equator it is Hubble's map from 2015, and south of about 25°S the average color at each latitude in Voyager 2's photos " +
                "from January 1986, both matched in color to the newest map."),
            OpalCredit + "; NASA/JPL (Voyager 2), PDS Ring-Moon Systems Node", featureFile: null),
        Make("899", "Neptune", "neptune", BodyRotations.Neptune,
            FaintCaption("2026", "one brightness scale for all three filters, so the relative colors are kept; not exactly as the eye sees",
                "There is no good picture north of about 45°N, because the north has been tilted away from Earth since about 1964, so a plain color is shown there."),
            OpalCredit, featureFile: null, hasBlackAreas: true, filledNorthOf: 44),
        Make("999", "Pluto", "pluto", BodyRotations.Pluto,
            "Black-and-white New Horizons mosaic. South of about 30°S was in darkness during the flyby and is unmapped (black).",
            "New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology", hasBlackAreas: true),
        Make("501", "Io", "io", BodyRotations.Io,
            "Voyager and Galileo pictures. Color made from infrared, green and violet light: stronger than the eye would see. " +
            "Io's volcanoes keep changing it, so it will not match this date exactly. The last 5° around the poles are filled in. " +
            "Some pictures are much sharper than others, with straight edges where they meet.", Usgs + "; NASA/JPL (Voyager, Galileo)"),
        Make("502", "Europa", "europa", BodyRotations.Europa,
            "Black-and-white pictures from Voyager and Galileo, some much sharper than others. A small area around the south pole was not pictured (black).",
            Usgs + "; NASA/JPL (Voyager, Galileo)"),
        Make("503", "Ganymede", "ganymede", BodyRotations.Ganymede,
            "Voyager and Galileo pictures. Color made from infrared, green and violet light: not as the eye sees. " +
            "Near the poles the gray areas have no color pictures, and small black ones were not pictured at all. The straight edges are where pictures meet.",
            Usgs + "; NASA/JPL (Voyager, Galileo)"),
        Make("504", "Callisto", "callisto", BodyRotations.Callisto,
            "Black-and-white pictures from Voyager and Galileo, some much sharper than others. A small area near the south pole was not pictured (black).",
            Usgs + "; NASA/JPL (Voyager, Galileo)"),
        MakeTitan(),
        Make("801", "Triton", "triton", BodyRotations.Triton,
            "Voyager 2 pictures from August 1989, the only ones from close by. Color made from orange, violet and ultraviolet light: stronger than the eye would see. " +
            "Only the side that Voyager 2 passed is sharp and in color. Much of the north was in darkness or out of good view, so a plain color is shown there.",
            "NASA/JPL (Voyager 2); Paul Schenk (Lunar and Planetary Institute); " + Usgs, hasBlackAreas: true, plainColor: 0x73706B),
        Make("601", "Mimas", "mimas", BodyRotations.Mimas,
            SaturnMoon + "A bluish band along the equator is ice that was probably changed by electrons from Saturn's magnetic field. The poles are blurred.", SchenkCredit),
        Make("602", "Enceladus", "enceladus", BodyRotations.Enceladus,
            SaturnMoon + "Blue-green lines are young cracks in the ice. From those at the south pole, the \"tiger stripes\", ice and vapor shoot into space.", SchenkCredit),
        Make("603", "Tethys", "tethys", BodyRotations.Tethys, SaturnMoon + BrownSide, SchenkCredit),
        Make("604", "Dione", "dione", BodyRotations.Dione, SaturnMoon + BrownSide + " The bright lines there are cliffs of ice.", SchenkCredit),
        Make("605", "Rhea", "rhea", BodyRotations.Rhea, SaturnMoon + BrownSide, SchenkCredit),
        Make("608", "Iapetus", "iapetus", BodyRotations.Iapetus,
            SaturnMoon + "One side really is as dark as coal and the other bright: that is no gap in the map. The far north and south are blurred.", SchenkCredit),
        Make("901", "Charon", "charon", BodyRotations.Charon,
            "Black-and-white New Horizons pictures from July 2015. The side toward Pluto is sharp, and the other one was only seen from far away. " +
            "South of about 30°S was in darkness during the flyby and is unmapped (black).",
            "New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology", hasBlackAreas: true),
        MakeSun(),
    };

    // Saturn's middle-sized moons.
    private const string SaturnMoon = "Cassini pictures, 2004 to 2014. The colors reach into infrared and ultraviolet light: stronger than the eye would see. ";
    private const string BrownSide = "The side at the back, as it moves along its orbit, is darker and brown, probably from particles caught in Saturn's magnetic field.";
    private const string SchenkCredit = "NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk)";

    private const string Usgs = "USGS Astrogeology Science Center";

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
            "Surface by radar (Magellan), seen through the clouds. Radar needs no sunlight, so the night side is shown too, dimmer. Black patches were not mapped.",
            "PDS Geosciences Node (NASA Magellan); USGS Astrogeology", "venus.tsv",
            SurfaceMapOnlyWithNames: true,
            CaptionWithoutNames: "Venus is covered in cloud and looks nearly plain pale yellow to the eye. No full map of its ultraviolet " +
                                 "cloud patterns exists. Turn on Feature names to see the surface by radar (Magellan).",
            HasBlackAreas: true, OwnLight: 0.15);
    }

    // Titan, like Venus: with "Feature names" off it is a plain orange ball, as the Voyagers saw it; with names on it shows the surface.
    private static GlobeSpec MakeTitan() => Make("606", "Titan", "titan", BodyRotations.Titan,
        "Surface in infrared light (Cassini, 2004 to 2014), seen through the haze. The eye would see only haze. A smooth gray patch in the north was not pictured.",
        "NASA/JPL-Caltech/SSI (Cassini ISS); " + Usgs) with
    {
        SurfaceMapOnlyWithNames = true,
        CaptionWithoutNames = "Titan is wrapped in orange haze, which is all that the eye, and Voyager 1, could see. " +
                              "Turn on Feature names to see the surface in infrared light (Cassini).",
    };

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

    private static GlobeSpec Make(string id, string name, string file, IBodyRotation rotation, string caption, string credit, string? featureFile = "", bool hasBlackAreas = false,
        double? filledNorthOf = null, int? plainColor = null)
    {
        var (eq, polar) = BodyConstants.Radii(name);
        return new GlobeSpec(id, name, file + ".jpg", rotation, eq, polar, caption, credit, featureFile == "" ? file + ".tsv" : featureFile,
            HasBlackAreas: hasBlackAreas, FilledNorthOf: filledNorthOf, PlainColor: plainColor);
    }
}
