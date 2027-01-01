using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.App.ViewModels;

/// <summary>One line of the About window: a name that opens <paramref name="Url"/>, and what it is thanked for.</summary>
public sealed record AboutLine(string Name, string Url, string Text);

/// <summary>Some lines of the About window under one heading.</summary>
public sealed record AboutGroup(string Heading, IReadOnlyList<AboutLine> Lines);

/// <summary>The About window: the version, who made what the app shows, the libraries and the folder of its data.</summary>
/// <param name="openLink">Opens a page in the browser. False or an exception: it could not.</param>
/// <param name="openPath">Opens a file or a folder, in the same way.</param>
/// <param name="dataFolder">Where the app keeps its catalogs and pictures.</param>
/// <param name="noticesFile">The licenses' full texts.</param>
public sealed partial class AboutViewModel(Func<Uri, Task<bool>> openLink, Func<string, Task<bool>> openPath, string dataFolder, string noticesFile) : ObservableObject
{
    public const string NoticesFileName = "THIRD-PARTY-NOTICES.txt";

    public string VersionText { get; } = $"Version {AppInfo.Version}" + (AppInfo.Build == "" ? "" : $" (build {AppInfo.Build})");

    public string DataFolder { get; } = dataFolder;

    /// <summary>Why the last page, file or folder could not be opened, or "".</summary>
    [ObservableProperty] private string _message = "";

    [RelayCommand] private Task OpenLink(string url) => Try(() => openLink(new Uri(url)), url);
    [RelayCommand] private Task OpenNotices() => Try(() => openPath(noticesFile), noticesFile);
    [RelayCommand] private Task OpenDataFolder() => Try(() => openPath(DataFolder), DataFolder);

    /// <summary>The address stays in the message, so that it can be copied.</summary>
    private async Task Try(Func<Task<bool>> open, string what)
    {
        Message = "";
        try
        {
            if (!await open()) Message = $"Could not open {what}";
        }
        catch (Exception x) when (x is not OutOfMemoryException) { Message = $"Could not open {what}: {x.Message}"; }
    }

    // ------------------------------------------------------------------ thanks

    /// <summary>Where all that the app shows comes from. The full lists are in the CREDITS files of the project.</summary>
    public static IReadOnlyList<AboutGroup> CreditGroups { get; } =
    [
        new("Positions and orbits",
        [
            new("JPL Solar System Dynamics", "https://ssd.jpl.nasa.gov/", "Planets, moons, asteroids and comets: JPL Horizons, the Small-Body Database and the tables of planets and moons. Credit: NASA/JPL-Caltech"),
            new("NAIF", "https://naif.jpl.nasa.gov/", "How many of the worlds turn, and the paths of many spacecraft. Credit: NASA/JPL-Caltech, Navigation and Ancillary Information Facility"),
            new("International Astronomical Union", "https://doi.org/10.1007/s10569-017-9805-5", "Sizes and turning of the planets and moons: report of its working group for 2015 (Archinal and others, 2018)"),
        ]),
        new("Missions",
        [
            new("NASA and JPL", "https://ssd.jpl.nasa.gov/horizons/",
                "Mariner 2 and 4, Pioneer 10 and 11, Viking 1 and 2, Voyager 1 and 2, Magellan, Galileo, Cassini, Mars Pathfinder, Spirit, Opportunity, Phoenix, Dawn, Curiosity, Juno, GRAIL, InSight, Perseverance, Psyche and Europa Clipper. " +
                "Credit: NASA/JPL-Caltech; for GRAIL also MIT; J. D. Anderson for Mariner 2 and A. S. Konopliv for the Viking orbits"),
            new("NASA's Planetary Data System", "https://pds.nasa.gov/", "Path files of NEAR Shoemaker and OSIRIS-REx, the fall of Galileo's probe and of Huygens, the Vegas at Venus, shapes, maps and rings"),
            new("NASA's Apollo reports", "https://apollojournals.org/alsj/",
                "Apollo 8, Apollo 10, Apollo 11, Apollo 12, Apollo 13, Apollo 14, Apollo 15, Apollo 16 and Apollo 17: NASA's mission reports, in part by way of the Apollo Lunar Surface Journal, and “Apollo by the Numbers” (NASA SP-4029)"),
            new("NASA's Johnson Space Center", "https://ssd.jpl.nasa.gov/horizons/", "Artemis I and Artemis II, by way of JPL Horizons"),
            new("Johns Hopkins University Applied Physics Laboratory", "https://www.jhuapl.edu/", "NEAR Shoemaker, MESSENGER (with the Carnegie Institution of Washington), New Horizons (with the Southwest Research Institute) and DART; " +
                "KinetX's navigation of MESSENGER, New Horizons, OSIRIS-REx and Lucy"),
            new("University of Arizona and Lockheed Martin", "https://science.nasa.gov/mission/osiris-rex/", "OSIRIS-REx; the fall of its capsule: NASA's Langley Research Center"),
            new("European Space Agency", "https://www.cosmos.esa.int/web/spice", "Huygens (B. Kazeminejad and others), Rosetta and Philae (with CNES and DLR), BepiColombo, Giotto (T. Morley), JUICE and Hera"),
            new("Southwest Research Institute", "https://lucy.swri.edu/", "Lucy, with NASA's Goddard Space Flight Center"),
            new("Italian Space Agency (ASI)", "https://www.asi.it/en/", "LICIACube, which flew with DART"),
            new("JAXA", "https://www.isas.jaxa.jp/en/", "Hayabusa2 (its lander MASCOT: DLR and CNES), Akatsuki, and Mio of BepiColombo"),
            new("ISRO", "https://www.isro.gov.in/", "Chandrayaan-3, by way of JPL Horizons"),
            new("China's space program", "https://github.com/johnovanni/SolarSystem3D/blob/main/docs/research/change-sources.md",
                "Chang'e 3, Chang'e 4, Chang'e 5 and Chang'e 6: worked out for this app from the times, places and orbits that China's space agency, its engineers and its news agencies published"),
            new("Daniel Estévez, AMSAT-DL and Bill Gray", "https://destevez.net/tag/tianwen/", "The flight of Tianwen-1, from what volunteers received and saw. Data by Daniel Estévez under CC BY 4.0, changed to fit this app"),
            new("Soviet space research", "https://ntrs.nasa.gov/citations/19770020229",
                "Venera 7, Venera 9, Venera 10, Venera 13, Venera 14, Vega 1 and Vega 2: worked out for this app from the papers of the people who flew them (S. K. Abramovich, V. V. Kerzhanovich, R. Z. Sagdeev and others; NASA TM-75120, TM-75726 and TM-88516), " +
                "from A. A. Siddiqi's history “Beyond Earth” (NASA), and for the Vegas from J. Ellis and T. P. McElrath (NASA/JPL)"),
            new("The Moon's gravity", "https://pds-geosciences.wustl.edu/missions/grail/", "GRAIL's field GRGM1200A: NASA's Goddard Space Flight Center, from NASA's Planetary Data System"),
        ]),
        new("Maps", [.. GlobeCatalog.All.Where(g => g.MapFile is not null).Select(g => MapLine(g.Name, g.Credit)), .. SmallWorldCatalog.All.Where(w => w.Map is not null).Select(w => MapLine(w.Name, w.Map!.Credit))]),
        new("Names on the maps",
        [
            new("Gazetteer of Planetary Nomenclature", "https://planetarynames.wr.usgs.gov/", "International Astronomical Union (IAU) and United States Geological Survey (USGS)"),
            new("Natural Earth", "https://www.naturalearthdata.com/", "Names of the Earth's continents and oceans. Made with Natural Earth"),
        ]),
        new("Stars",
        [
            new("SKY2000 Master Catalog", "https://ui.adsabs.harvard.edu/abs/2015yCat.5145....0M", "Places, brightness, colors and distances of the stars: Version 5 (J. R. Myers and others, NASA's Goddard Space Flight Center), with values from ESA's Hipparcos and Tycho catalogs among others"),
            new("Deep Star Maps 2020", "https://svs.gsfc.nasa.gov/4851", "The Milky Way, changed to fit this app: NASA/Goddard Space Flight Center Scientific Visualization Studio. Gaia DR2: ESA/Gaia/DPAC"),
            new("d3-celestial", "https://github.com/ofrohn/d3-celestial", "Lines and borders of the constellations, by Olaf Frohn. BSD License"),
            new("Names of the stars", "https://exopla.net/star-names/modern-iau-star-names/", "Adopted by the International Astronomical Union (IAU)"),
        ]),
        new("Shapes of small worlds",
        [
            new("Comet 67P", SmallBodies, "R. Gaskell, L. Jorda, C. Capanna, S. Hviid and P. Gutierrez, NASA PDS and ESA PSA, 2017"),
            new("Halley's Comet", "https://doi.org/10.26033/yt84-5y91", "P. Stooke, with the pointing of the craft by A. Abergel, NASA PDS, 2025"),
            new("Eros and Phobos", SmallBodies, "R. Gaskell, NASA PDS, 2021 and 2020"),
            new("Ryugu", "https://www.hayabusa2.jaxa.jp/en/", "Hayabusa2 Shape Model team (N. Hirata, University of Aizu), JAXA, 2020"),
            new("Bennu", "https://science.nasa.gov/mission/osiris-rex/", "O. Barnouin (JHUAPL), M. Daly and J. Seabrook (York University), OSIRIS-REx"),
            new("Vesta", "https://naif.jpl.nasa.gov/", "R. Park and the Dawn gravity team, JPL, 2022"),
            new("Lutetia and Steins", SmallBodies, "T. Farnham; for Steins with L. Jorda, NASA PDS, 2013"),
            new("Mathilde, Gaspra, Ida and Deimos", SmallBodies, "P. Thomas, NASA PDS, 2021"),
            new("Didymos and Dimorphos", "https://doi.org/10.1038/s41586-023-05810-5", "R. Daly, O. Barnouin and others, DART, NASA PDS, 2023"),
            new("Donaldjohanson", "https://doi.org/10.1126/science.aec0503", "S. Marchi and others, Lucy (the model: DLR), 2026"),
            new("Psyche", "https://doi.org/10.3847/PSJ/abfdba", "M. Shepard and others, from radar and telescopes, 2021"),
            new("Arrokoth", "https://doi.org/10.26007/97r3-1e19", "S. Porter and others, NASA PDS, 2024"),
        ]),
        new("Rings",
        [
            new("NASA's Ring-Moon Systems Node", "https://pds-rings.seti.org/", "Places and widths of the rings of Jupiter, Saturn, Uranus and Neptune. Saturn's as two stars showed them to Cassini (UVIS; J. E. Colwell and others, 2010)"),
            new("French and others (2024)", "https://arxiv.org/abs/2401.04634", "Orbits of the rings of Uranus"),
            new("De Pater and others (2018)", "https://arxiv.org/abs/1906.11728", "The arcs of Neptune; also D. Souami and others (2022). How Jupiter's rings brighten: H. B. Throop and others (2004)"),
        ]),
        new("Pictures of the Sun",
        [
            new("Helioviewer.org", "https://helioviewer.org/", "Serves the pictures; part of the Helioviewer Project, funded by ESA and NASA"),
            new("Solar Dynamics Observatory", "https://sdo.gsfc.nasa.gov/", "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams."),
            new("SOHO", "https://soho.nascom.nasa.gov/", "Courtesy of SOHO/MDI consortium. SOHO is a project of international cooperation between ESA and NASA."),
        ]),
    ];

    private const string SmallBodies = "https://sbn.psi.edu/pds/shape-models/";

    public static IReadOnlyList<AboutLine> Credits { get; } = [.. CreditGroups.SelectMany(g => g.Lines)];

    /// <summary>The credit is the one beside the facts of the globe.</summary>
    private static AboutLine MapLine(string world, string credit) => new(world, world switch
    {
        "Earth" => "https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/",
        "Moon" => "https://svs.gsfc.nasa.gov/4720/",
        "Mars" => Usgs + "mars_viking_colorized_global_mosaic_232m",
        "Mercury" => Usgs + "mercury_messenger_mdis_basemap_enhanced_color_global_mosaic_665m",
        "Venus" => Usgs + "venus_magellan_global_c3_mdir_mosaic_2025m",
        "Pluto" => Usgs + "pluto_new_horizons_lorri_mvic_global_mosaic_300m",
        "Io" => Usgs + "io_galileo_ssi_voyager_color_merged_global_mosaic_1km",
        "Europa" => Usgs + "europa_voyager_galileo_ssi_global_mosaic_500m",
        "Ganymede" => Usgs + "ganymede_voyager_galileo_ssi_global_mosaic_1km",
        "Callisto" => Usgs + "callisto_galileo_voyager_global_mosaic_1km",
        "Titan" => Usgs + "titan_cassini_iss_global_mosaic_4005m",
        "Triton" => Usgs + "triton_voyager_2_global_color_mosaic_600m",
        "Mimas" => "https://www.jpl.nasa.gov/images/pia18437-color-maps-of-mimas-2014",
        "Enceladus" => "https://www.jpl.nasa.gov/images/pia18435-color-maps-of-enceladus-2014",
        "Tethys" => "https://www.jpl.nasa.gov/images/pia18439-color-maps-of-tethys-2014",
        "Dione" => "https://www.jpl.nasa.gov/images/pia18434-color-maps-of-dione-2014",
        "Rhea" => "https://www.jpl.nasa.gov/images/pia18438-color-maps-of-rhea-2014",
        "Iapetus" => "https://www.jpl.nasa.gov/images/pia18436-color-maps-of-iapetus-2014",
        "Charon" => "https://www.usgs.gov/media/images/charon-new-horizons-global-mosaic-300m",
        "Jupiter" or "Saturn" or "Uranus" or "Neptune" => "https://archive.stsci.edu/hlsp/opal",
        "Vesta" => Usgs + "vesta_dawn_fc_hamo_global_mosaic_60m",
        "Ceres" => Usgs + "ceres_dawn_fc_global_mosaic_140m",
        _ => throw new InvalidOperationException($"No page for the map of {world}."),
    }, credit + (credit.Contains("OPAL") ? ". Licensed under CC BY 4.0" + (credit.Contains("Juno") ? ", the poles under CC BY" : "") + "; changed to fit this app" : ""));

    private const string Usgs = "https://astrogeology.usgs.gov/search/map/";

    /// <summary>The software that is installed with the app. The full texts are in <see cref="NoticesFileName"/>.</summary>
    public static IReadOnlyList<AboutLine> Licenses { get; } =
    [
        new("Avalonia", "https://avaloniaui.net/", "The windows, on both systems. MIT License"),
        new("Dawn", "https://dawn.googlesource.com/dawn", "Drawing on the graphics card, by Google. BSD License"),
        new("AstroCore", "https://github.com/johnovanni/AstroCore", "Astronomy, made for this app and its sisters. MIT License"),
        new("SkiaSharp, Skia and HarfBuzz", "https://github.com/dotnet/SkiaSharp", "Letters and shapes. MIT and BSD Licenses"),
        new("CommunityToolkit.Mvvm", "https://github.com/CommunityToolkit/dotnet", "MIT License"),
        new("ANGLE", "https://chromium.googlesource.com/angle/angle", "BSD License"),
        new("MicroCom", "https://github.com/kekekeks/MicroCom", "MIT License"),
        new("Tmds.DBus", "https://github.com/tmds/Tmds.DBus", "MIT License"),
        new(".NET", "https://dotnet.microsoft.com/", "MIT License"),
    ];
}
