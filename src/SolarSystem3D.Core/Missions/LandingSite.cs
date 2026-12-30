using System.Diagnostics.CodeAnalysis;
using AstroCore.Astronomy;
using AstroCore.Earth;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Missions;

/// <summary>A place on a body's surface that turns with the body.</summary>
/// <param name="BodyId">The Horizons id of the body, such as "499" for Mars.</param>
/// <param name="LatitudeDeg">Planetocentric, as the rotation of the body gives it: the angle from the equator at the body's center.</param>
/// <param name="EastLongitudeDeg">East of the body's prime meridian, on the grid of AstroCore's rotation of the body.</param>
/// <param name="TouchdownUtc">When the craft touched down. The path of a craft that landed ends then.</param>
/// <param name="Place">Where it is, such as "Gale Crater".</param>
public sealed record LandingSite(string BodyId, double LatitudeDeg, double EastLongitudeDeg, DateTime TouchdownUtc, string Place)
{
    /// <summary>
    /// How many decimals of the latitude and longitude the facts show: as many as were published for Huygens (10.573° S, 167.665° E), so that every digit
    /// shown is the source's and none is made by rounding a double (167.665 is 167.66499... as a double, which two decimals would show as 167.66). The
    /// Mars sites show two, as they always have.
    /// </summary>
    public int ShownDecimals { get; init; } = 2;

    /// <summary>
    /// False for a craft that sank into a planet with no ground: this is then the last known place of Galileo's probe, in Jupiter's air. Its path goes down there
    /// like any descent, but it does not land: nothing marks the place, the clock does not stop, and there is no time on the ground. Its path just ends.
    /// </summary>
    public bool HasGround { get; init; } = true;

    /// <summary>False where no exact landing place was published, and the place is where the calculated path comes down.</summary>
    public bool IsPublished { get; init; } = true;

    /// <summary>False where only the district was published: the place drawn is then a stand-in, and its latitude and longitude are not shown as the craft's own.</summary>
    public bool IsPlaceKnown { get; init; } = true;

    /// <summary>What to add after the latitude and longitude where the published place is itself not good to a kilometer: "approximate", "uncertain". Null where it is.</summary>
    public string? PlaceWord { get; init; }

    /// <summary>Whether it came down in the sea, as the Apollo capsules did: the panel then speaks of a splashdown, and not of a landing on the ground.</summary>
    public bool IsAtSea { get; init; }

    /// <summary>With <see cref="PlaceWord"/>: how well the place is known, for the panel, such as "It is known to about 150 km." Null where <see cref="PlaceWord"/> is.</summary>
    public string? PlaceNote { get; init; }

    /// <summary>
    /// For a craft on a small world: its place in the axes that turn with the world, in km from its center, on the measured shape. Latitude and longitude are then only for the text. Null on a
    /// planet or a large moon, where those say it all.
    /// </summary>
    public Vector3d? BodyFixedKm { get; init; }

    /// <summary>How long before the touchdown the way down to a small world begins, if the craft's own path does not begin later: NEAR left its orbit five hours before.</summary>
    private const double SmallWorldDescentDays = 5 / 24.0;

    /// <summary>
    /// From when a craft is coming down on a small world, as a TT Julian date: there is no air to enter. Null on a planet or a large moon, where the height says it.
    /// </summary>
    internal double? ComingDownFromJd(PathTrack track) =>
        BodyFixedKm is null ? null : Math.Max(track.RunAt(LandedFromJd(track)).Start, LandedFromJd(track) - SmallWorldDescentDays);

    /// <summary>Whether a path with this site (null for a craft with none) ends on the ground, where the craft then stays.</summary>
    public static bool IsOnTheGround([NotNullWhen(true)] LandingSite? site) => site is { HasGround: true };

    /// <summary>The place from the body's center, in AU, J2000 ecliptic, on the body's IAU ellipsoid.</summary>
    /// <param name="jdTT">A TT Julian date. The rotation of the body counts it as UTC, so it is turned back to UTC first.</param>
    public Vector3d FromCenterAt(double jdTT) => FromCenterAt(jdTT, 1);

    /// <summary>The same, for a body drawn <paramref name="drawScale"/> times its size: the place stays on its ground.</summary>
    public Vector3d FromCenterAt(double jdTT, double drawScale)
    {
        if (BodyFixedKm is { } km) return AxesAt(jdTT) * km * (drawScale / GlobeGeometry.AuKm);
        var shape = Shape;
        double latitude = LatitudeDeg * Frames.Deg;
        double radiusKm = shape.EquatorialKm * shape.PolarKm /
                          Math.Sqrt(Math.Pow(shape.PolarKm * Math.Cos(latitude), 2) + Math.Pow(shape.EquatorialKm * Math.Sin(latitude), 2));
        var onBody = new GeoPosition(LatitudeDeg, EastLongitudeDeg).ToUnitVector() * radiusKm;
        return AxesAt(jdTT) * onBody * (drawScale / GlobeGeometry.AuKm);
    }

    /// <summary>The axes that turn with the body, as a matrix from them to the J2000 ecliptic, at a TT Julian date. Their third axis is the body's north pole.</summary>
    public Matrix3d AxesAt(double jdTT) => (World?.Spin ?? Shape.Rotation).BodyFixedToEcliptic(UtcOf(jdTT));

    /// <summary>The body's radius at its equator, where its ground is highest, in km.</summary>
    public double GreatestRadiusKm => World is { } world ? ViewLimits.GreatestKm(world) : Shape.EquatorialKm;

    /// <summary>The small world that this is on, or null.</summary>
    internal SmallWorld? World => BodyFixedKm is not null && SmallWorldCatalog.TryGet(BodyId, out var world) ? world : null;

    private GlobeSpec Shape => GlobeCatalog.TryGet(BodyId, out var spec) ? spec : throw new InvalidOperationException($"{BodyId} has no known shape.");

    /// <summary>
    /// A point in the axes that turn with the body, in km: from the body's center, in AU, J2000 ecliptic, at a TT Julian date. A craft's change of
    /// place in these axes is its movement over the ground.
    /// </summary>
    public Vector3d ToBodyFixedKm(Vector3d fromCenterAu, double jdTT) => AxesAt(jdTT).Transpose() * fromCenterAu * GlobeGeometry.AuKm;

    /// <summary>
    /// The first date, as a TT Julian date, from which the craft counts as landed: the end of its path or the published touchdown, whichever is
    /// earlier. The file's end and the published second differ by a millisecond or so, and the clock is often set to exactly the published time.
    /// This is the one rule for <see cref="Spacecraft.IsLanded"/>, <see cref="MissionState.Landed"/> and the position on the ground.
    /// </summary>
    public double LandedFromJd(PathTrack track) => Math.Min(track.EndJd, AstroTime.ToJulianDayTT(TouchdownUtc));

    /// <summary>
    /// The UTC of a TT Julian date. TT is ahead of UTC by the leap seconds and 32.184 s, and which leap seconds count depends on the date, so
    /// the answer is found by trying again. Two rounds are exact, as a leap second can only change the guess once.
    /// </summary>
    public static DateTime UtcOf(double jdTT)
    {
        var utc = AstroTime.FromJulianDayUtc(jdTT - AstroTime.TtMinusUtcSeconds(AstroTime.FromJulianDayUtc(jdTT)) / 86400.0);
        return AstroTime.FromJulianDayUtc(jdTT - AstroTime.TtMinusUtcSeconds(utc) / 86400.0);
    }
}

/// <summary>
/// The landing places of the craft that came down on Mars (sources in Data/Embedded/Missions/MARS-CREDITS.md) and of Huygens on Titan
/// (CASSINI-CREDITS.md), and the last place of Galileo's probe in Jupiter (GALILEO-CREDITS.md).
/// </summary>
public static class LandingSites
{
    private const string Mars = GroundFacts.MarsId;

    public static LandingSite Pathfinder { get; } = new(Mars, 19.095, 326.747, Utc(1997, 7, 4, 16, 56, 55), "Ares Vallis");
    public static LandingSite Spirit { get; } = new(Mars, -14.5692, 175.4729, Utc(2004, 1, 4, 4, 25, 32), "Gusev Crater");
    public static LandingSite Opportunity { get; } = new(Mars, -1.9462, 354.4734, Utc(2004, 1, 25, 4, 54, 21), "Eagle Crater, Meridiani Planum");
    public static LandingSite Phoenix { get; } = new(Mars, 68.2184, 234.2487, Utc(2008, 5, 25, 23, 38, 24), "Green Valley, Vastitas Borealis");
    public static LandingSite Curiosity { get; } = new(Mars, -4.5895, 137.4417, Utc(2012, 8, 6, 5, 17, 57), "Gale Crater");
    public static LandingSite InSight { get; } = new(Mars, 4.5024, 135.6234, Utc(2018, 11, 26, 19, 44, 52), "Elysium Planitia");
    public static LandingSite Perseverance { get; } = new(Mars, 18.4446, 77.4509, Utc(2021, 2, 18, 20, 43, 49), "Jezero Crater");
    /// <summary>The time is the published entry into the atmosphere, 23:08:54 UTC, and the published 537 seconds after it.</summary>
    public static LandingSite Tianwen1 { get; } = new(Mars, 25.066, 109.925, Utc(2021, 5, 14, 23, 17, 51), "Utopia Planitia");

    /// <summary>The eight on Mars whose missions are named for them: without the two Vikings, which are parts of a mission.</summary>
    public static IReadOnlyList<LandingSite> All { get; } =
        [Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance, Tianwen1];

    /// <summary>
    /// Viking 1's lander: the place on today's grid of Mars, where the cameras of later orbiters found it (Washington University's list of landing sites), and the touchdown of JPL's
    /// reconstruction, 3 h 20 min 50.8 s after the separation (JPL Publication 78-38, Table 16; VIKING1-CREDITS.md). It is not one of <see cref="All"/>: its mission is named for the orbiter too.
    /// </summary>
    public static LandingSite VikingOne { get; } = new(Mars, 22.269, 312.049, Utc(1976, 7, 20, 11, 53, 5, 800), "Chryse Planitia");

    /// <summary>Viking 2's lander, from the same sources (Table 17; VIKING2-CREDITS.md).</summary>
    public static LandingSite VikingTwo { get; } = new(Mars, 47.668, 134.280, Utc(1976, 9, 3, 22, 37, 49, 870), "Utopia Planitia");

    /// <summary>
    /// Venera 7 on Venus: 5 S, 351 E, and 05:34:10 (NASA, "Beyond Earth", 2018, p. 93). The place was found from its radio signal alone; the published angle of its entry does not lead there
    /// (VENERA7-CREDITS.md).
    /// </summary>
    public static LandingSite VeneraSeven { get; } = new(GroundFacts.VenusId, -5, 351, Utc(1970, 12, 15, 5, 34, 10), "Near the equator")
    {
        ShownDecimals = 0, PlaceWord = "uncertain", PlaceNote = "It was found from the lander's radio signal alone. The published angle of its entry would fit a place at least 1,500 km away.",
    };

    /// <summary>
    /// Venera 9 on Venus: the place in "Beyond Earth", p. 129, "within a 150-kilometer radius", and the time at Venus in NASA TM-75120, 08:08:23 Moscow time. NASA's 05:13:07 is when the signal
    /// came to Earth.
    /// </summary>
    public static LandingSite VeneraNine { get; } = new(GroundFacts.VenusId, 31.01, 290.64, Utc(1975, 10, 22, 5, 8, 23), "Near Beta Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };

    /// <summary>Venera 10 on Venus, from the same two sources: 08:12:11 Moscow time; NASA's 05:17:06 is when the signal came.</summary>
    public static LandingSite VeneraTen { get; } = new(GroundFacts.VenusId, 15.42, 291.51, Utc(1975, 10, 25, 5, 12, 11), "Southeast of Beta Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };

    /// <summary>Venera 13 on Venus: place and time from "Beyond Earth", p. 157. The time is probably that of the signal on Earth, 3.7 minutes later than at Venus.</summary>
    public static LandingSite VeneraThirteen { get; } = new(GroundFacts.VenusId, -7.55, 303.69, Utc(1982, 3, 1, 3, 57, 21), "East of Phoebe Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };

    /// <summary>Venera 14 on Venus: "Beyond Earth", p. 158, which prints March 3 by mistake: it was March 5 (NASA TM-77198 and others; VENERA14-CREDITS.md). The time as for Venera 13.</summary>
    public static LandingSite VeneraFourteen { get; } = new(GroundFacts.VenusId, -13.055, 310.19, Utc(1982, 3, 5, 7, 0, 11), "East of Phoebe Regio") { PlaceWord = "approximate", PlaceNote = VenusNote };

    /// <summary>
    /// Vega 1's lander on Venus: the place of NASA's archive of its data (PDS, vega_5001), which fits where its balloon was first tracked; NASA's history has 176.7 E. The time is the Soviet
    /// report's (NASA TM-88516), 06:08:42 Moscow time, less the 343 seconds that the signal took to Earth (VEGA1-CREDITS.md).
    /// </summary>
    public static LandingSite VegaOne { get; } = new(GroundFacts.VenusId, 8.10, 175.85, Utc(1985, 6, 11, 3, 2, 59), "Rusalka Planitia") { PlaceWord = "approximate", PlaceNote = "The sources differ by up to 110 km." };

    /// <summary>Vega 2's lander, from the same sources: 06:06:46 Moscow time less 359 seconds. NASA's history has 7.2 S, 179.4 E.</summary>
    public static LandingSite VegaTwo { get; } = new(GroundFacts.VenusId, -7.14, 177.67, Utc(1985, 6, 15, 3, 0, 47), "Northern Aphrodite Terra") { PlaceWord = "approximate", PlaceNote = "The sources differ by up to 230 km." };

    private const string VenusNote = "It is known to about 150 km.";

    /// <summary>
    /// Huygens on Titan: the place published in 2011 on today's map of Titan, planetocentric, on AstroCore's rotation of Titan (IAU 2009/2015), and the
    /// touchdown of the European team's reconstruction of the descent. tools/missions/build_cassini_paths.py ends the path here (cassini-reference.json, "landing").
    /// The place is in NASA's words: "on the boundary between the bright region called Adiri and the dark one called Shangri-la", spelled as on the
    /// IAU's map of Titan, where the app's "Feature names" take theirs from.
    /// </summary>
    public static LandingSite Huygens { get; } = new(GroundFacts.TitanId, -10.573, 167.665, Utc(2005, 1, 14, 11, 38, 10, 769), "Between Adiri and Shangri-La, Titan")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Galileo's probe in Jupiter at its last data, 133 km below the 1-bar level, where tools/missions/build_galileo_paths.py ends its path (galileo-reference.json,
    /// "probe"). Jupiter has no ground there or anywhere. The place is planetocentric, on Jupiter's System III.
    /// </summary>
    public static LandingSite GalileoProbe { get; } = new(GroundFacts.JupiterId, 6.410, 357.880, Utc(1995, 12, 7, 23, 6, 13, 654), "Jupiter's air") { HasGround = false };

    /// <summary>
    /// NEAR Shoemaker on Eros: the point on the app's shape nearest to the place in its navigation team's file, which is 75 m below the shape. tools/missions/build_near_paths.py ends the path
    /// there (near-reference.json, "landing").
    /// </summary>
    public static LandingSite Near { get; } = new("20000433", -39.80, 80.50, Utc(2001, 2, 12, 19, 44, 15, 815), "Eros") { BodyFixedKm = new(0.82665, 4.93843, -4.17233) };

    /// <summary>
    /// Philae on comet 67P: the point on the app's shape nearest to the final place in ESA's file, 1.7 m below the shape. It is the end of the last hop. tools/missions/build_rosetta_paths.py ends the path
    /// there (rosetta-reference.json, "sites").
    /// </summary>
    public static LandingSite Philae { get; } = new("1000012", -8.12, 358.52, Utc(2014, 11, 12, 17, 31, 17), "Abydos, comet 67P") { BodyFixedKm = new(2.44869, -0.06310, -0.34955) };

    /// <summary>
    /// Rosetta on comet 67P, at the time of ESA's reconstruction: the point on the app's shape nearest to the end of ESA's file, 11 m below the shape. Its path ends there as Philae's does.
    /// </summary>
    public static LandingSite Rosetta { get; } = new("1000012", 31.75, 12.26, Utc(2016, 9, 30, 10, 39, 34), "Sais, comet 67P") { BodyFixedKm = new(1.69142, 0.36750, 1.07108) };

    /// <summary>
    /// MASCOT on Ryugu: the point on the app's shape nearest to the end of DLR's measured path, 0.65 m below the shape. Its own hops later that day moved it by about a meter. tools/missions/build_hayabusa2_paths.py
    /// ends the path there (hayabusa2-reference.json, "mascot").
    /// </summary>
    public static LandingSite Mascot { get; } = new("20162173", -22.22, 317.30, Utc(2018, 10, 3, 2, 14, 17, 100), "Ryugu") { BodyFixedKm = new(0.304035, -0.280559, -0.169007) };

    /// <summary>
    /// The capsule of OSIRIS-REx in Utah, planetocentric, on AstroCore's rotation of Earth: where and when NASA's simulation of its fall comes down (osirisrex-reference.json, "capsule"). It was
    /// seen to land 3.5 minutes sooner, at 14:52 UTC, and the exact place was not published.
    /// </summary>
    public static LandingSite Capsule { get; } = new(GroundFacts.EarthId, 40.2013, 246.7917, Utc(2023, 9, 24, 14, 55, 34, 822), "Utah Test and Training Range") { IsPublished = false };

    /// <summary>
    /// Vikram, Chandrayaan-3's lander, at the place in JPL Horizons' notes, "-69.373 deg. (S), 32.319 deg. (E)", which India named Shiv Shakti Point. The touchdown is
    /// where its path stops falling and moves only as the ground turns (tools/missions/build_moon_paths.py chandrayaan3). It is not one of <see cref="All"/>, the Mars landers.
    /// </summary>
    public static LandingSite Vikram { get; } = new(GroundFacts.MoonId, -69.373, 32.319, Utc(2023, 8, 23, 12, 33, 16), "Shiv Shakti Point, near the Moon's south pole")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Apollo 11's Eagle, at Tranquility Base, where LRO's cameras and laser ranging put its descent stage: 0.67416 N, 23.47314 E, within 0.3 m (Wagner et al. 2017, Icarus 283;
    /// LROC's ANTHROPOGENIC_OBJECTS, A11_LM). Touchdown at 102:45:39.9 from range zero, 20:17:39.9 UTC on July 20, 1969 (the mission report, Table 3-I).
    /// </summary>
    public static LandingSite Tranquility { get; } = new(GroundFacts.MoonId, 0.67416, 23.47314, Utc(1969, 7, 20, 20, 17, 39, 900), "Tranquility Base, in the Sea of Tranquility")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Apollo 12's Intrepid, in the Ocean of Storms, 535 feet from Surveyor 3: LRO's place, 3.01280 S, 23.42190 W, within 2.2 m (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS,
    /// A12_LM). Touchdown at 110:32:36.2 from range zero, 06:54:36.2 UTC on November 19, 1969 (the mission report, Table 5-III).
    /// </summary>
    public static LandingSite Intrepid { get; } = new(GroundFacts.MoonId, -3.01280, -23.42190, Utc(1969, 11, 19, 6, 54, 36, 200), "the Ocean of Storms, beside Surveyor 3")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Apollo 14's Antares, at Fra Mauro: LRO's place, 3.64589 S, 17.47194 W, within 0.4 m (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A14_LM). First touch at 108:15:09.3
    /// from range zero, 09:18:11.3 UTC on February 5, 1971 (the mission report, Table 6-III).
    /// </summary>
    public static LandingSite Antares { get; } = new(GroundFacts.MoonId, -3.64589, -17.47194, Utc(1971, 2, 5, 9, 18, 11, 300), "Fra Mauro")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Apollo 15's Falcon, at Hadley Rille: LRO's place, 26.13239 N, 3.63330 E, within 1.0 m (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A15_LM). Landing at
    /// 104:42:29 from range zero, 22:16:29 UTC on July 30, 1971 (the mission report, Table 3-I).
    /// </summary>
    public static LandingSite Falcon { get; } = new(GroundFacts.MoonId, 26.13239, 3.63330, Utc(1971, 7, 30, 22, 16, 29, 0), "Hadley Rille")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Apollo 16's Orion, in the Descartes highlands: LRO's place, 8.97340 S, 15.50110 E, within 3.0 m (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS, A16_LM). Landing
    /// at 104:29:35 from range zero, 02:23:35 UTC on April 21, 1972 (the mission report, Table 3-I).
    /// </summary>
    public static LandingSite Orion { get; } = new(GroundFacts.MoonId, -8.97340, 15.50110, Utc(1972, 4, 21, 2, 23, 35, 0), "the Descartes highlands")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Apollo 17's Challenger, in the valley of Taurus-Littrow: LRO's place, 20.19110 N, 30.77230 E, within 3.5 m (Wagner et al. 2017; LROC's ANTHROPOGENIC_OBJECTS,
    /// A17_LM). Landing at 110:21:57 from range zero, 19:54:57 UTC on December 11, 1972 (the mission report, Table 3-I).
    /// </summary>
    public static LandingSite Challenger { get; } = new(GroundFacts.MoonId, 20.19110, 30.77230, Utc(1972, 12, 11, 19, 54, 57, 0), "Taurus-Littrow")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Chang'e 3, in the north of the Sea of Rains: LRO's place, 44.12140 N, 19.51170 W, within 9.1 m (LROC's ANTHROPOGENIC_OBJECTS, ChangE3). Landing at 21:11:17 Beijing
    /// time, 13:11:17 UTC on December 14, 2013 (Zhang and others, 2014, p. 382).
    /// </summary>
    public static LandingSite ChangeThree { get; } = new(GroundFacts.MoonId, 44.12140, -19.51170, Utc(2013, 12, 14, 13, 11, 17), "the Sea of Rains")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Chang'e 4, in the crater Von Kármán on the far side: LRO's place, 45.45620 S, 177.58860 E, within 10 m (LROC's ANTHROPOGENIC_OBJECTS, ChangE4). Landing at 10:26
    /// Beijing time, 02:26 UTC on January 3, 2019 (Zhang and others, 2019, p. 1425); the second is not published.
    /// </summary>
    public static LandingSite ChangeFour { get; } = new(GroundFacts.MoonId, -45.45620, 177.58860, Utc(2019, 1, 3, 2, 26, 0), "the crater Von Kármán, on the far side")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Chang'e 5's lander, in the north of the Ocean of Storms: LRO's place, 43.05760 N, 51.91610 W, within 10 m (LROC's ANTHROPOGENIC_OBJECTS, ChangE5). Landing at 23:11:21
    /// Beijing time, 15:11:21 UTC on December 1, 2020 (Yang and others, 2021, p. 748).
    /// </summary>
    public static LandingSite ChangeFive { get; } = new(GroundFacts.MoonId, 43.05760, -51.91610, Utc(2020, 12, 1, 15, 11, 21), "the Ocean of Storms, near Mons Rümker")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Chang'e 5's return capsule, in Siziwang Banner, Inner Mongolia: 42.339 N on a map, 111.439 E (Yang and others, 2021, p. 748), which is 42.14747 from Earth's center. Landing at
    /// 01:59 Beijing time, 17:59 UTC on December 16, 2020 (CNSA); the paper has 02:00.
    /// </summary>
    public static LandingSite ChangeFiveCapsule { get; } = new(GroundFacts.EarthId, 42.14747, 111.439, Utc(2020, 12, 16, 17, 59, 0), "Siziwang Banner, Inner Mongolia");

    /// <summary>
    /// Chang'e 6's lander, in the south of the Apollo basin on the far side: LRO's place, 41.6383 S, 206.0143 E, within 30 m, 5,252 m below the Moon's mean radius (LROC,
    /// 2024-06-14). Landing at 22:23:16 UTC on June 1, 2024 (Wikipedia for the second; CNSA has 06:23 Beijing time on June 2).
    /// </summary>
    public static LandingSite ChangeSix { get; } = new(GroundFacts.MoonId, -41.6383, -153.9857, Utc(2024, 6, 1, 22, 23, 16), "the Apollo basin, on the far side")
    {
        ShownDecimals = 3,
    };

    /// <summary>
    /// Chang'e 6's return capsule: only "Siziwang Banner, Inner Mongolia" was published, so it is shown where Chang'e 5's came down, in the same Banner. Landing at 14:07 Beijing
    /// time, 06:07 UTC on June 25, 2024 (CNSA).
    /// </summary>
    public static LandingSite ChangeSixCapsule { get; } = new(GroundFacts.EarthId, 42.14747, 111.439, Utc(2024, 6, 25, 6, 7, 0), "Siziwang Banner, Inner Mongolia")
    {
        IsPublished = false, IsPlaceKnown = false,
    };

    // Where the Apollo capsules splashed down, by the mission reports (Apollo 14: NASA SP-4029), and when: APOLLO8-CREDITS.md to APOLLO17-CREDITS.md. The paths end within 1 km of them.
    public static LandingSite ApolloEightHome { get; } = Splashdown(8.125, -165.02, Utc(1968, 12, 27, 15, 51, 42), "southwest of Hawaii");
    public static LandingSite ApolloTenHome { get; } = Splashdown(-15.03, -164.65, Utc(1969, 5, 26, 16, 52, 23), "east of American Samoa");
    public static LandingSite ApolloElevenHome { get; } = Splashdown(13.3, -169.15, Utc(1969, 7, 24, 16, 50, 35), "southwest of Hawaii");
    public static LandingSite ApolloTwelveHome { get; } = Splashdown(-15.86667, -165.16667, Utc(1969, 11, 24, 20, 58, 25), "east of American Samoa");
    public static LandingSite ApolloThirteenHome { get; } = Splashdown(-21.64, -165.36167, Utc(1970, 4, 17, 18, 7, 41), "southeast of American Samoa");
    public static LandingSite ApolloFourteenHome { get; } = Splashdown(-27.02, -172.67, Utc(1971, 2, 9, 21, 5, 0), "south of American Samoa");
    public static LandingSite ApolloFifteenHome { get; } = Splashdown(26.13, -158.14, Utc(1971, 8, 7, 20, 45, 53), "north of Hawaii");
    public static LandingSite ApolloSixteenHome { get; } = Splashdown(-0.7, -156.2167, Utc(1972, 4, 27, 19, 45, 5), "just south of the equator");
    public static LandingSite ApolloSeventeenHome { get; } = Splashdown(-17.88, -166.11, Utc(1972, 12, 19, 19, 24, 59), "southeast of American Samoa");

    private static LandingSite Splashdown(double latitudeDeg, double eastLongitudeDeg, DateTime utc, string where) =>
        new(GroundFacts.EarthId, latitudeDeg, eastLongitudeDeg, utc, "the Pacific, " + where) { IsAtSea = true };

    private static DateTime Utc(int year, int month, int day, int hour, int minute, int second, int millisecond = 0) =>
        new(year, month, day, hour, minute, second, millisecond, DateTimeKind.Utc);
}
