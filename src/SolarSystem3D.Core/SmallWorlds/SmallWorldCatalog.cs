using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core.Orbits;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>
/// The small worlds: how each turns, in the IAU's form, and its measured shape (<see cref="ShapeData"/>). The figures of a spin are those that its shape was made
/// with, or those of the mission that went there, which can differ by a degree from the IAU's. Data/Embedded/Shapes/SHAPES-CREDITS.md has every source.
/// </summary>
public static class SmallWorldCatalog
{
    private const double Century = 36525;

    /// <summary>1986-03-09 07:20:38, as Vega 2 passed: the date of the direction of Halley's long axis in NASA's table.</summary>
    private const double HalleySeenJd = 2446498.806;

    /// <summary>2022-09-26 23:14:24 UTC.</summary>
    private const double DartHitsJd = 2459849.469135;

    private const string TrojanSize = "Its size: JPL's Small-Body Database, https://ssd.jpl.nasa.gov/tools/sbdb_lookup.html, from NASA's NEOWISE telescope",
        PairSize = "Diameters of 113 and 104 km: the Lucy team, https://lucy.swri.edu/Tour.html and https://lucy.swri.edu/PatroclusMenoetius.html";

    private static readonly PeriodicTerm[] PhobosTerms =
    [   // M1 to M5 of NAIF's pck00011.tpc, whose rates are for a century
        new(-1.78428399, -1.07516537, 1.42421769, 190.72646643, 15917.10818695 / Century, 0),
        new(0.02212824, 0.00668626, -0.02273783, 21.46892470, 31834.27934054 / Century, 0),
        new(-0.01028251, -0.00648740, 0.00410711, 332.86082793, 19139.89694742 / Century, 0),
        new(-0.00475595, 0.00281576, 0.00631964, 394.93256437, 38280.79631835 / Century, 0),
        new(0, 0, -1.143, 189.63271560, 41215158.18420050 / Century, 12.711923222 / Century / Century),
    ];

    private static readonly PeriodicTerm[] DeimosTerms =
    [   // M6 to M10
        new(3.09217726, 1.83936004, -2.73954829, 121.46893664, 660.22803474 / Century, 0),
        new(0.22980637, 0.14325320, -0.39968606, 231.05028581, 660.99123540 / Century, 0),
        new(0.06418655, 0.01911409, -0.06563259, 251.37314025, 1320.50145245 / Century, 0),
        new(0.02533537, -0.01482590, -0.02912940, 217.98635955, 38279.96125550 / Century, 0),
        new(0.00778695, 0.00192430, 0.01699160, 196.19729402, 19139.83628608 / Century, 0),
    ];

    private static readonly Lazy<IReadOnlyList<SmallWorld>> LazyAll = new(() =>
    [
        Visited(20000001, "Ceres", Steady(291.42763, 66.76033, 170.309, 952.1532635), 469.7,
            "the Dawn team's \"Ceres Coordinate System Description\" (2018), in NAIF's dawn_ceres_v06.tpc") with
        {
            // Round at the equator, as in that file. The measured shape is 4.4 km longer one way than the other, but that way is not at longitude 0, and no page that was read says where. Its hills are 8 km high at most, and the orbits of Dawn were never lower than 35 km.
            Shape = BodyShape.Ellipsoid(482.10, 482.10, 445.94, 180), IsSmooth = true,
            Map = new WorldMap("ceres.jpg", "Black-and-white pictures by Dawn, 2015. The bright spots in the crater Occator are salt. Much of the far south was in darkness (black).",
                "NASA/JPL-Caltech/UCLA/MPS/DLR/IDA; Roatsch et al. (2016); USGS Astrogeology", "ceres.tsv"),
        },
        Visited(20000004, "Vesta", new IauRotationModel(new(new(309.06109533038847, -0.2252128522309539, 0.0002980197183368481),
                new(42.23238610238792, -0.0521838177833105, 0.0001118346176992791), new(284.643097580454, 1617.333129223909, 5.2334553e-12), [])), 261.46,
            "Park et al. (2025), doi:10.1038/s41550-025-02533-7") with
        {
            Map = new WorldMap("vesta.jpg", "Black-and-white pictures by Dawn, 2011 and 2012. Much of the far north was in darkness (black).",
                "NASA/JPL-Caltech/UCLA/MPS/DLR/IDA; Roatsch et al. (2012); USGS Astrogeology", "vesta.tsv"),
        },
        Visited(20000021, "Lutetia", Steady(51.80, 10.83, 94.2 - 164.7, 1057.751519), 49.17, // its shape counts longitude from 164.7° east of the spin figures
            "Farnham (2013), NASA Planetary Data System, RO-A-OSINAC/OSIWAC-5-LUTETIA-SHAPE-V1.0"),
        Visited(20000243, "Ida", Steady(348.76, 87.12, 265.95, -1864.6280070), 15.67, // its shape has its north where the IAU now has the south
            "Thomas et al. (1996), doi:10.1006/icar.1996.0033; https://sbnarchive.psi.edu/pds4/non_mission/ast-sat.thomas.shape-models_V1_0/data/243ida.tab"),
        Visited(20000253, "Mathilde", Steady(91.217, 89.655, 84.541, 360 / 17.406), 25.08,
            "Thomas et al. (1999), doi:10.1006/icar.1999.6121"),
        Visited(20000433, "Eros", Steady(11.3503, 17.2146, 325.87361, 1639.38582933), 8.427,
            "Gaskell (2021), NASA Planetary Data System, gaskell.ast-eros.shape-model V1.1; spin: NEAR's navigation team"),
        Visited(20000951, "Gaspra", Steady(9.47, 26.70, 83.67, 1226.9114850), 6.10,
            "Thomas et al. (1994), doi:10.1006/icar.1994.1004; https://sbnarchive.psi.edu/pds4/non_mission/ast-sat.thomas.shape-models_V1_0/data/951gaspra.tab"),
        Visited(20002867, "Steins", Steady(90.7317, -62.14, 321.76, 1428.099174), 2.631,
            "Farnham and Jorda (2013), NASA Planetary Data System, RO-A-OSINAC/OSIWAC-5-STEINS-SHAPE-V1.0"),
        Visited(20098943, "Torifune", null, 0.2325,
            "A diameter of 465 m: https://www.aanda.org/articles/aa/full_html/2024/08/aa50447-24/aa50447-24.html"),
        Visited(20099942, "Apophis", null, 0.17,
            "A diameter of 340 m: JPL's Small-Body Database, https://ssd.jpl.nasa.gov/tools/sbdb_lookup.html#/?sstr=99942"),
        Visited(20101955, "Bennu", new IauRotationModel(new(new(85.45864, 0, 0), new(-60.36468, 0, 0), new(150.48977, 2011.143058731885, 2.0e-6), [])), 0.2446,
            "Daly et al. (2020), doi:10.1126/sciadv.abd3649"),
        Visited(20162173, "Ryugu", Steady(96.43112, -66.38741, 274.16225, 1131.98280286), 0.4491,
            "Watanabe et al. (2019), doi:10.1126/science.aav8032"),
        Visited(20486958, "Arrokoth", Steady(319.3685820, -25.5875063, 71.9541475, 559.3936173188264), 9.95,
            "Porter et al. (2026), https://arxiv.org/abs/2605.30069"),
        // Psyche, where a craft of that name arrives in 2029, and the worlds of Lucy, DART and Hera
        Visited(20000016, "Psyche", Steady(36.0, 6.0, 266.75, 2059.12942677), 111.2,
            "Shepard et al. (2021), doi:10.3847/PSJ/abfdba") with
        {
            Doubt = Always("Worked out from radar, telescopes and changes of its brightness. No spacecraft has been there yet.", "No spacecraft has seen Psyche yet: its shape is from radar and telescopes"),
        },
        Visited(20052246, "Donaldjohanson", Steady(324.66115, 50.95721, 293.17865, 34.409504086), 2.405,
            "Marchi et al. (2026), doi:10.1126/science.aec0503, in NAIF's lcy_donj_k548_iso20m_v10.bds") with
        {
            Doubt = Always("From Lucy's pictures of April 20, 2025. It also wobbles, once in about 26 days, which is not shown.", "Donaldjohanson also wobbles, which is not shown"),
        },
        Visited(20065803, "Didymos", Steady(69.326861266078069, -72.724550395829496, 0, 3823.008849557522), 0.3647,
            "Daly et al. (2023), doi:10.1038/s41586-023-05810-5, NASA Planetary Data System, pds4-dart_shapemodel V1.0"),
        Visited(120065803, "Dimorphos", new IauRotationModel(new(new(69.326861266078069, 0, 0), new(-72.724550395829496, 0, 0), new(73.070565080143595, 724.724388306834840, 1.0270736140e-06), [])), 0.0749,
            "Daly et al. (2024), doi:10.3847/PSJ/ad0b07, NASA Planetary Data System, pds4-dart_shapemodel V1.0") with
        {
            // Its turn from JPL's figures, for after the impact; before it, 11 hours 55 minutes
            Beside = new("20065803", false, 1.1615, 360 / 760.0679875, Circle(1.1614729, 170.700871, 39.994047, 129.662463, 2461376.0, 760.0679875)),
            Doubt = new("From DART's last pictures. The side that it did not see is a smooth guess.", "Dimorphos as DART saw it: the far side is a guess",
                "Dimorphos as it was before DART hit it. Since then it has a large crater and tumbles, which is not shown", DartHitsJd - 30, 30),
        },
        Visited(20152830, "Dinkinesh", null, 0.3595, // it turns once in 3.74 hours, but which way its axis points was not found as figures, and its shape is not public
            "Levison et al. (2024), https://arxiv.org/abs/2406.19337: a diameter of 719 m"),
        Visited(20003548, "Eurybates", null, 31.94, TrojanSize),
        Visited(20015094, "Polymele", null, 10.54, TrojanSize),
        Visited(20011351, "Leucus", null, 17.08, TrojanSize),
        Visited(20021900, "Orus", null, 25.41, TrojanSize),
        Visited(20000617, "Patroclus", null, 56.5, PairSize),
        Visited(120000617, "Menoetius", null, 52, PairSize) with
        {
            Beside = new("20000617", true, 691.1, 360 / 84.07858350, Circle(691.13642, 152.565824, 324.247485, 215.626057, 2463655.5, 84.07858350)),
        },
        Visited(1000034, "Comet Grigg-Skjellerup", null, 1.3,
            "A diameter of 2.6 km: JPL's Small-Body Database, https://ssd.jpl.nasa.gov/tools/sbdb_lookup.html#/?sstr=26P"),
        Visited(1000012, "Comet 67P", ShapeData.Default.Spins[1000012], 1.647,
            "Jorda et al. (2016), doi:10.1016/j.icarus.2016.05.002"),
        // It tumbles. The direction that its long axis goes round, the angle between and both periods are Belton et al.'s (1991): right ascension 6.2, declination -60.7 for the equinox of 1950, 66 degrees,
        // 3.69 and 7.1 days. NASA's table of comet spins says where the long axis pointed as Vega 2 passed, right ascension 314 and declination -7, which gives the first angle at that date. The second
        // is from the label of the shape's file: Vega 2 then stood over 270 degrees east. SHAPES-CREDITS.md has the rest; HalleyTests compares it with the other two flybys.
        Visited(1000036, "Halley's Comet", new TumblingSpin(6.78, -60.42, 66, 3.69, 7.1, HalleySeenJd, 239.70, 283.80), 4.58,
            "Stooke and Abergel, Stooke small bodies shape models V1.0 (2025), NASA Planetary Data System, doi:10.26033/yt84-5y91; spin: Belton et al. (1991), Icarus 93, 183") with
        {
            OnlyOnItsMission = true, HazeKm = 0.3,
            Doubt = new("Worked out from the blurred pictures of Vega 1, Vega 2 and Giotto (1986).", "Halley's shape is known to about 1 km, and which way it faced to about 10°", "Halley's shape is known to about 1 km. Which way it faces on this date is not known", HalleySeenJd, 30),
        },
        new("401", "Phobos", new IauRotationModel(new(new(317.67071657, -0.10844326, 0), new(52.88627266, -0.06134706, 0),
                new(35.18774440, 1128.84475928, 9.536137031212154e-09), PhobosTerms)), ShapeData.Default.Shapes[401], null, 11.12,
            "Gaskell (2020), NASA Planetary Data System, gaskell.phobos.shape-model V1.0"),
        new("402", "Deimos", new IauRotationModel(new(new(316.65705808, -0.10518014, 0), new(53.50992033, -0.05979094, 0),
                new(79.39932954, 285.16188899, 0), DeimosTerms)), ShapeData.Default.Shapes[402], null, 6.23,
            "Thomas (1993), doi:10.1006/icar.1993.1130"),
    ]);

    private static readonly Lazy<Dictionary<string, SmallWorld>> ById = new(() => All.ToDictionary(w => w.Id));

    public static IReadOnlyList<SmallWorld> All => LazyAll.Value;

    public static bool TryGet(string bodyId, [NotNullWhen(true)] out SmallWorld? world) => ById.Value.TryGetValue(bodyId, out world);

    /// <summary>
    /// Makes every shape ready for its heights (<see cref="BodyShape.Prepare"/>) on another thread, once: a tenth of a second and more for some. The moons of Mars, which are drawn without a mission,
    /// come first.
    /// </summary>
    public static Task PrepareShapes() => Prepared.Value;

    private static readonly Lazy<Task> Prepared = new(() => Task.Run(() =>
    {
        foreach (var world in All.OrderByDescending(w => w.TrackId is null)) world.Shape?.Prepare();
    }));

    /// <summary>One that a spacecraft visits: its track has the same number as its id.</summary>
    private static SmallWorld Visited(int id, string name, IBodyRotation? spin, double meanRadiusKm, string source) =>
        new(id.ToString(CultureInfo.InvariantCulture), name, spin, ShapeData.Default.Shapes.GetValueOrDefault(id), id, meanRadiusKm, source);

    /// <summary>A doubt that holds on every date.</summary>
    private static ShapeDoubt Always(string from, string note) => new(from, note, note, AstroTime.J2000, 0);

    /// <summary>A circle round another small world: km, degrees to the ecliptic, and where on it at a date; degrees a day. Fitted to the places that JPL Horizons has in the days of the missions.</summary>
    private static KeplerOrbit Circle(double km, double tilt, double node, double at, double epochJd, double rate) =>
        KeplerOrbit.ForSatellite(km, 0, 0, at, tilt, node, 360 / rate, 0, 0, epochJd, Matrix3d.Identity, "J2000 ecliptic", rate, "Fitted to JPL Horizons");

    /// <summary>A spin with a fixed pole and an even rate: right ascension and declination of the pole, the angle of the prime meridian at J2000, and degrees a day.</summary>
    private static IauRotationModel Steady(double ra, double dec, double w, double rate) => new(new(new(ra, 0, 0), new(dec, 0, 0), new(w, rate, 0), []));
}
