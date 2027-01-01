using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

/// <summary>
/// The landing places as they were entered by hand from their sources, so that a slip in a mission's file is noticed (Data/Embedded/Missions/Descriptions, where each says what its source is).
/// Used by three test projects.
/// </summary>
internal static class LandingSites
{
    private const string Mars = GroundFacts.MarsId;

    public static LandingSite Pathfinder { get; } = new(Mars, 19.095, 326.747, Utc(1997, 7, 4, 16, 56, 55), "Ares Vallis");
    public static LandingSite Spirit { get; } = new(Mars, -14.5692, 175.4729, Utc(2004, 1, 4, 4, 25, 32), "Gusev Crater");
    public static LandingSite Opportunity { get; } = new(Mars, -1.9462, 354.4734, Utc(2004, 1, 25, 4, 54, 21), "Eagle Crater, Meridiani Planum");
    public static LandingSite Phoenix { get; } = new(Mars, 68.2184, 234.2487, Utc(2008, 5, 25, 23, 38, 24), "Green Valley, Vastitas Borealis");
    public static LandingSite Curiosity { get; } = new(Mars, -4.5895, 137.4417, Utc(2012, 8, 6, 5, 17, 57), "Gale Crater");
    public static LandingSite InSight { get; } = new(Mars, 4.5024, 135.6234, Utc(2018, 11, 26, 19, 44, 52), "Elysium Planitia");
    public static LandingSite Perseverance { get; } = new(Mars, 18.4446, 77.4509, Utc(2021, 2, 18, 20, 43, 49), "Jezero Crater");
    public static LandingSite Tianwen1 { get; } = new(Mars, 25.066, 109.925, Utc(2021, 5, 14, 23, 17, 51), "Utopia Planitia");
    public static IReadOnlyList<LandingSite> All { get; } =
        [Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance, Tianwen1];

    public static LandingSite VikingOne { get; } = new(Mars, 22.269, 312.049, Utc(1976, 7, 20, 11, 53, 5, 800), "Chryse Planitia");
    public static LandingSite VikingTwo { get; } = new(Mars, 47.668, 134.280, Utc(1976, 9, 3, 22, 37, 49, 870), "Utopia Planitia");
    public static LandingSite VeneraSeven { get; } = new(GroundFacts.VenusId, -5, 351, Utc(1970, 12, 15, 5, 34, 10), "Near the equator")
    {
        ShownDecimals = 0, PlaceWord = "uncertain", PlaceNote = "It was found from the lander's radio signal alone. The published angle of its entry would fit a place at least 1,500 km away.",
    };

    public static LandingSite VeneraNine { get; } = new(GroundFacts.VenusId, 31.01, 290.64, Utc(1975, 10, 22, 5, 8, 23), "Near Beta Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };
    public static LandingSite VeneraTen { get; } = new(GroundFacts.VenusId, 15.42, 291.51, Utc(1975, 10, 25, 5, 12, 11), "Southeast of Beta Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };
    public static LandingSite VeneraThirteen { get; } = new(GroundFacts.VenusId, -7.55, 303.69, Utc(1982, 3, 1, 3, 57, 21), "East of Phoebe Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };
    public static LandingSite VeneraFourteen { get; } = new(GroundFacts.VenusId, -13.055, 310.19, Utc(1982, 3, 5, 7, 0, 11), "East of Phoebe Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };
    public static LandingSite VegaOne { get; } = new(GroundFacts.VenusId, 8.10, 175.85, Utc(1985, 6, 11, 3, 2, 59), "Rusalka Planitia") { PlaceWord = "approximate", PlaceNote = "The sources differ by up to 110 km." };
    public static LandingSite VegaTwo { get; } = new(GroundFacts.VenusId, -7.14, 177.67, Utc(1985, 6, 15, 3, 0, 47), "Northern Aphrodite Terra") { PlaceWord = "approximate", PlaceNote = "The sources differ by up to 230 km." };

    private const string VenusNote = "It is known to about 150 km.";

    public static LandingSite Huygens { get; } = new(GroundFacts.TitanId, -10.573, 167.665, Utc(2005, 1, 14, 11, 38, 10, 769), "Between Adiri and Shangri-La, Titan")
    {
        ShownDecimals = 3,
    };

    public static LandingSite GalileoProbe { get; } = new(GroundFacts.JupiterId, 6.410, 357.880, Utc(1995, 12, 7, 23, 6, 13, 654), "Jupiter's air") { HasGround = false };
    public static LandingSite Near { get; } = new("20000433", -39.80, 80.50, Utc(2001, 2, 12, 19, 44, 15, 815), "Eros") { BodyFixedKm = new(0.82665, 4.93843, -4.17233) };
    public static LandingSite Philae { get; } = new("1000012", -8.12, 358.52, Utc(2014, 11, 12, 17, 31, 17), "Abydos, comet 67P") { BodyFixedKm = new(2.44869, -0.06310, -0.34955) };
    public static LandingSite Rosetta { get; } = new("1000012", 31.75, 12.26, Utc(2016, 9, 30, 10, 39, 34), "Sais, comet 67P") { BodyFixedKm = new(1.69142, 0.36750, 1.07108) };
    public static LandingSite Mascot { get; } = new("20162173", -22.22, 317.30, Utc(2018, 10, 3, 2, 14, 17, 100), "Ryugu") { BodyFixedKm = new(0.304035, -0.280559, -0.169007) };
    public static LandingSite Capsule { get; } = OnEarth(40.3911, 246.7917, Utc(2023, 9, 24, 14, 55, 34, 822), "Utah Test and Training Range") with { IsPublished = false };
    public static LandingSite Vikram { get; } = new(GroundFacts.MoonId, -69.373, 32.319, Utc(2023, 8, 23, 12, 33, 16), "Shiv Shakti Point, near the Moon's south pole")
    {
        ShownDecimals = 3,
    };

    public static LandingSite Tranquility { get; } = new(GroundFacts.MoonId, 0.67416, 23.47314, Utc(1969, 7, 20, 20, 17, 39, 900), "Tranquility Base, in the Sea of Tranquility")
    {
        ShownDecimals = 3,
    };

    public static LandingSite Intrepid { get; } = new(GroundFacts.MoonId, -3.01280, -23.42190, Utc(1969, 11, 19, 6, 54, 36, 200), "the Ocean of Storms, beside Surveyor 3")
    {
        ShownDecimals = 3,
    };

    public static LandingSite Antares { get; } = new(GroundFacts.MoonId, -3.64589, -17.47194, Utc(1971, 2, 5, 9, 18, 11, 300), "Fra Mauro")
    {
        ShownDecimals = 3,
    };

    public static LandingSite Falcon { get; } = new(GroundFacts.MoonId, 26.13239, 3.63330, Utc(1971, 7, 30, 22, 16, 29, 0), "Hadley Rille")
    {
        ShownDecimals = 3,
    };

    public static LandingSite Orion { get; } = new(GroundFacts.MoonId, -8.97340, 15.50110, Utc(1972, 4, 21, 2, 23, 35, 0), "the Descartes highlands")
    {
        ShownDecimals = 3,
    };

    public static LandingSite Challenger { get; } = new(GroundFacts.MoonId, 20.19110, 30.77230, Utc(1972, 12, 11, 19, 54, 57, 0), "Taurus-Littrow")
    {
        ShownDecimals = 3,
    };

    public static LandingSite ChangeThree { get; } = new(GroundFacts.MoonId, 44.12140, -19.51170, Utc(2013, 12, 14, 13, 11, 17), "the Sea of Rains")
    {
        ShownDecimals = 3,
    };

    public static LandingSite ChangeFour { get; } = new(GroundFacts.MoonId, -45.45620, 177.58860, Utc(2019, 1, 3, 2, 26, 0), "the crater Von Kármán, on the far side")
    {
        ShownDecimals = 3,
    };

    public static LandingSite ChangeFive { get; } = new(GroundFacts.MoonId, 43.05760, -51.91610, Utc(2020, 12, 1, 15, 11, 21), "the Ocean of Storms, near Mons Rümker")
    {
        ShownDecimals = 3,
    };

    public static LandingSite ChangeFiveCapsule { get; } = OnEarth(42.339, 111.439, Utc(2020, 12, 16, 17, 59, 0), "Siziwang Banner, Inner Mongolia");
    public static LandingSite ChangeSix { get; } = new(GroundFacts.MoonId, -41.6383, -153.9857, Utc(2024, 6, 1, 22, 23, 16), "the Apollo basin, on the far side")
    {
        ShownDecimals = 3,
    };

    public static LandingSite ChangeSixCapsule { get; } = OnEarth(42.339, 111.439, Utc(2024, 6, 25, 6, 7, 0), "Siziwang Banner, Inner Mongolia") with
    {
        IsPublished = false, IsPlaceKnown = false,
    };

    public static LandingSite ApolloEightHome { get; } = Splashdown(8.125, -165.02, Utc(1968, 12, 27, 15, 51, 42), "southwest of Hawaii") with { ShownDecimals = 3 };
    public static LandingSite ApolloTenHome { get; } = Splashdown(-15.03, -164.65, Utc(1969, 5, 26, 16, 52, 23), "east of American Samoa");
    public static LandingSite ApolloElevenHome { get; } = Splashdown(13.3, -169.15, Utc(1969, 7, 24, 16, 50, 35), "southwest of Hawaii");
    public static LandingSite ApolloTwelveHome { get; } = Splashdown(-15.86667, -165.16667, Utc(1969, 11, 24, 20, 58, 25), "east of American Samoa");
    public static LandingSite ApolloThirteenHome { get; } = Splashdown(-21.64, -165.36167, Utc(1970, 4, 17, 18, 7, 41), "southeast of American Samoa");
    public static LandingSite ApolloFourteenHome { get; } = Splashdown(-27.02, -172.67, Utc(1971, 2, 9, 21, 5, 0), "south of American Samoa");
    public static LandingSite ApolloFifteenHome { get; } = Splashdown(26.13, -158.14, Utc(1971, 8, 7, 20, 45, 53), "north of Hawaii");
    public static LandingSite ApolloSixteenHome { get; } = Splashdown(-0.7, -156.2167, Utc(1972, 4, 27, 19, 45, 5), "just south of the equator");
    public static LandingSite ApolloSeventeenHome { get; } = Splashdown(-17.88, -166.11, Utc(1972, 12, 19, 19, 24, 59), "southeast of American Samoa");

    private static LandingSite Splashdown(double latitudeDeg, double eastLongitudeDeg, DateTime utc, string where) =>
        OnEarth(latitudeDeg, eastLongitudeDeg, utc, "the Pacific, " + where) with { IsAtSea = true };

    private static LandingSite OnEarth(double mapLatitudeDeg, double eastLongitudeDeg, DateTime utc, string place) =>
        new(GroundFacts.EarthId, LandingSite.FromMapLatitude(mapLatitudeDeg), eastLongitudeDeg, utc, place) { MapLatitudeDeg = mapLatitudeDeg };

    private static DateTime Utc(int year, int month, int day, int hour, int minute, int second, int millisecond = 0) =>
        new(year, month, day, hour, minute, second, millisecond, DateTimeKind.Utc);
}
