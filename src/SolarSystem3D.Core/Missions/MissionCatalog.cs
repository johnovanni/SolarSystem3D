using System.Globalization;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The missions the app knows. The Voyagers' dates are from NASA; the Mars missions' are from NASA, JPL, NASA's Planetary Data System, NSSDCA, a
/// Chinese news agency, Springer articles, Spaceflight Now, Universe Today and Wikipedia, each page opened and listed in the credits. The sources
/// are in Data/Embedded/Missions/CREDITS.md (the Voyagers), MARS-CREDITS.md (the Mars missions, under "Event sources"), CASSINI-CREDITS.md
/// (Cassini and Huygens, from NASA, JPL and ESA pages and the path files, under "Event sources"), PIONEER-CREDITS.md (the Pioneers, from NASA
/// pages and the path files, under "Event sources"), NEWHORIZONS-CREDITS.md, GALILEO-CREDITS.md, JUNO-CREDITS.md and NEAR-CREDITS.md (the same for New Horizons, Galileo, Juno and NEAR). The heights in the Voyagers'
/// messages are above the flattened planet (<see cref="SurfaceHeight"/>), rounded to 1,000 km, or to 100 km below 100,000 km. Tests work them out again.
/// </summary>
public static class MissionCatalog
{
    /// <summary>The source of both Voyagers' paths, as the facts have always said it. Only these two use the sentence about inferred tracking at Jupiter.</summary>
    internal const string VoyagerSource = "NASA/JPL, Voyager path files (NAIF archive)";

    /// <summary>The source of Tianwen-1's path. Its calculated parts start from positions the probe radioed, so they have a sentence of their own.</summary>
    internal const string TianwenSource = "Volunteers' path in JPL Horizons; later parts calculated here; descent from China's published flight data";

    private const string PioneerSource = "NASA/JPL, old Pioneer files (JPL Horizons)";

    private const string CassiniSource = "NASA/JPL, Cassini path files (NAIF archive) to Saturn, then JPL Horizons";

    private const string HuygensSource = "NASA/JPL, Huygens path file (NAIF archive); entry and descent from the Huygens team (NASA's Planetary Data System)";

    private const string GalileoSource = "NASA/JPL, Galileo path files (NAIF archive)";

    private const string GalileoProbeSource = "NASA/JPL, Galileo probe path file (NAIF archive); entry and fall from the probe's own data (NASA's Planetary Data System)";

    private const string JunoSource = "JPL's Juno navigation team (JPL Horizons)";

    private const string Mariner2Source = "John D. Anderson's path, fitted to the tracking at Venus (JPL Horizons)";

    private const string Mariner4Source = "Worked out for this app from the numbers in JPL's mission report of 1966 (Technical Report 32-881)";

    /// <summary>The last whole second of JPL's plan for Juno, where its path ends (JUNO-CREDITS.md).</summary>
    private static readonly DateTime DawnEnd = new(2043, 10, 27, 23, 58, 0, DateTimeKind.Utc);
    private static readonly DateTime Mariner2End = new(1962, 12, 31, 23, 58, 0, DateTimeKind.Utc);
    // The day of the last contact (MARINER4-CREDITS.md).
    private static readonly DateTime Mariner4End = new(1967, 12, 21, 23, 58, 0, DateTimeKind.Utc);
    private const string MagellanSource = "The navigation team's orbits (NASA's NAIF archive), with JPL's of 2006 for the first cycle of mapping";
    // A second after the loss of contact at 10:05:00 UTC, so that the moment of "The end" is on the path, as the path ends there (MAGELLAN-CREDITS.md).
    /// <summary>Viking 1's orbiter worked until August 7, 1980 (NASA; the hour is not published); its tracked orbit ends in December 1978. Viking 2's ends with its path.</summary>
    private static readonly DateTime VikingOneOrbiterEnd = new(1980, 8, 7, 23, 58, 0, DateTimeKind.Utc), VikingTwoOrbiterEnd = new(1978, 7, 25, 10, 28, 0, DateTimeKind.Utc);
    private const string VikingSource = "NASA/JPL: the tracked orbits (NAIF archive); the way there and the way down worked out from JPL's report of 1979";
    private static IReadOnlyDictionary<PathLabel, string> VikingOrbiterAccuracy(int n, int apart) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Tracked] = $"The orbit that JPL fitted to the tracking again in 1995. Where its pieces meet, they are up to {apart} km apart, and are eased together.",
        [PathLabel.Calculated] = $"Worked out from Viking {n}'s orbits as printed in JPL's report, or followed over some hours to the next tracked orbit, by the pull of the Sun and planets. On the way to Mars it may be off by some ten thousand km.",
    };
    private static IReadOnlyDictionary<PathLabel, string> VikingLanderAccuracy(int n) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = $"Worked out from JPL's reconstruction, made from the measurements of Viking {n}'s lander: a smooth curve through five points, from 78 km up to the ground.",
    };

    private static readonly DateTime VeneraNineEnd = new(1976, 3, 22, 12, 0, 30, DateTimeKind.Utc), VeneraTenEnd = new(1976, 6, 1, 12, 0, 30, DateTimeKind.Utc);
    // A lander stands on after them, but nothing flies any more after the last event: there the clock stops, as at Cassini's end.
    private static readonly DateTime VikingOneEnd = new(1982, 11, 11, 12, 0, 30, DateTimeKind.Utc), VikingTwoEnd = new(1980, 4, 11, 12, 0, 30, DateTimeKind.Utc);
    private const string VeneraSource = "Worked out for this app from the published times and landing place: no path of it was ever published";
    private const string VeneraOrbitSource = "Worked out for this app: the way there from the published times, the orbit from the flight controllers' own paper (NASA TM-75120)";
    private const string VeneraWay = "On the way to Venus it may be off by up to 300,000 km.";
    private static IReadOnlyDictionary<PathLabel, string> VeneraAccuracy(int n, string left = "") => new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = $"Worked out, not tracked: one fall from Earth to Venera {n}'s landing place, then the drag and the winds of Venus.{left} {VeneraWay}",
    };
    private static IReadOnlyDictionary<PathLabel, string> VeneraOrbiterAccuracy(int n) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = $"Worked out, not tracked: one fall from Earth, then Venera {n}'s first orbit as its flight controllers printed it, followed on by gravity. {VeneraWay}",
    };
    private const string MotherShip = "Two days before Venus the lander is let go. Its mother ship, not drawn here, flies past Venus and passes the lander's signals on to Earth.";

    // The day of the last contact is published, not its hour. The balloons: half a minute after their last signals left (VEGA1-CREDITS.md).
    private static readonly DateTime VegaOneEnd = new(1987, 1, 30, 12, 0, 30, DateTimeKind.Utc), VegaTwoEnd = new(1987, 3, 24, 12, 0, 30, DateTimeKind.Utc);
    private static readonly DateTime VegaOneBalloonEnd = new(1985, 6, 13, 0, 32, 47, DateTimeKind.Utc), VegaTwoBalloonEnd = new(1985, 6, 17, 0, 32, 31, DateTimeKind.Utc);
    private const string Halley = "1000036";
    private const string VegaSource = "Past Venus JPL's orbit (TDA Progress Report 42-93), at the comet JPL's file of 1994 (NAIF archive); the rest worked out for this app";
    private const string VegaLanderSource = "Worked out for this app from the published times and place, and the heights that Vega 2's lander measured (NASA PDS)";
    private const string VegaBalloonSource = "The places found by radio telescopes on Earth (NASA PDS, archive of Lorenz, Crisp and Huber)";
    private static IReadOnlyDictionary<PathLabel, string> VegaAccuracy(int n) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Tracked] = $"Fitted by JPL to the tracking by Soviet stations and NASA's radio telescopes: good to about {(n == 1 ? 4 : 6)} km near Venus.",
        [PathLabel.Calculated] = $"Worked out for Vega {n} under gravity between the published dates, not tracked. On the way to Venus it may be off by up to 300,000 km. From there to the comet, a Russian file has it up to {(n == 1 ? "212,000" : "19,000")} km nearer to or farther from the Sun. At the comet it is JPL's.",
    };
    private static IReadOnlyDictionary<PathLabel, string> VegaLanderAccuracy(int n) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = "Worked out from the published times and place, with the winds of Venus. " + (n == 1 ? "The heights are those that Vega 2's lander measured, fitted to the times of this one." : "On the parachute and below, the heights are those that the lander measured."),
    };
    private static IReadOnlyDictionary<PathLabel, string> VegaBalloonAccuracy(int n) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Tracked] = "A smooth curve through the places found by radio telescopes, one or two an hour at best. How good each is was not said.",
        [PathLabel.Calculated] = $"The last hours of balloon {n}, after its last tracked place: on to the west at its mean speed until then.",
    };

    private static readonly DateTime MagellanEnd = new(1994, 10, 13, 10, 5, 1, DateTimeKind.Utc);
    private const string AkatsukiSource = "The ISAS, JAXA and JPL navigation team's reconstruction, to April 2024, and JAXA's forecast (JPL Horizons)";
    // Where the path ends: Horizons' file jumps 456 million km on 2025-07-30 at 22:40 UTC (AKATSUKI-CREDITS.md).
    private static readonly DateTime AkatsukiEnd = new(2025, 7, 30, 20, 58, 0, DateTimeKind.Utc);

    /// <summary>The missions to the Moon. Their paths are seen from Earth (<see cref="PathTrack.WholeFrameId"/>).</summary>
    private const string MoonGroup = "The Moon";

    /// <summary>A close pass of the Moon is slow from six hours before it to six after: the Moon grows and shrinks over a day.</summary>
    private static readonly TimeSpan MoonPassSlow = TimeSpan.FromHours(6);

    private const string ArtemisOneSource = "NASA/JSC navigation, as flown (JPL Horizons)";
    private const string ChandrayaanSource = "ISRO's and JPL's navigation (ISRO/JPLNAV), by way of JPL Horizons";
    private const string ArtemisTwoSource = "NASA/JSC and JPL navigation (JPL Horizons)";
    private const string GrailSource = "JPL's navigation (JPL Horizons)";
    private const string ApolloSource = "Worked out from NASA's mission report";

    /// <summary>The ends of Apollo 11's paths: a day after the splashdown, 195:18:35 after range zero, and the ascent stage cast off at 130:09:31.2 (the report's Table 3-I).</summary>
    private static readonly DateTime ApolloElevenEnd = LandingSites.ApolloElevenHome.TouchdownUtc.AddDays(1), ApolloElevenAscentEnd = new(1969, 7, 21, 23, 41, 31, DateTimeKind.Utc);

    /// <summary>The ends of Apollo 14's paths: a day after the splashdown, 216:01:58 after range zero, and the ascent stage's impact, 147:42:23.4 (the report's Tables 6-I and 6-III).</summary>
    private static readonly DateTime ApolloFourteenEnd = LandingSites.ApolloFourteenHome.TouchdownUtc.AddDays(1), ApolloFourteenAscentEnd = new(1971, 2, 7, 0, 45, 25, 400, DateTimeKind.Utc);
    private static readonly DateTime ApolloFifteenEnd = LandingSites.ApolloFifteenHome.TouchdownUtc.AddDays(1), ApolloFifteenAscentEnd = new(1971, 8, 3, 3, 3, 37, DateTimeKind.Utc);
    private static readonly DateTime ApolloSixteenEnd = LandingSites.ApolloSixteenHome.TouchdownUtc.AddDays(1), ApolloSixteenAscentEnd = new(1972, 4, 24, 20, 54, 12, DateTimeKind.Utc);
    private static readonly DateTime ApolloSeventeenEnd = LandingSites.ApolloSeventeenHome.TouchdownUtc.AddDays(1), ApolloSeventeenAscentEnd = new(1972, 12, 15, 6, 50, 21, DateTimeKind.Utc);

    /// <summary>The ends of Apollo 13's paths: a day after the splashdown, 142:54:41 after range zero (the report's Table 3-I), and Aquarius meeting Earth's air, by its path.</summary>
    private static readonly DateTime ApolloThirteenEnd = LandingSites.ApolloThirteenHome.TouchdownUtc.AddDays(1), ApolloThirteenAquariusEnd = new(1970, 4, 17, 17, 53, 43, DateTimeKind.Utc);

    /// <summary>The ends of Apollo 12's paths: a day after the splashdown, 244:36:25 after range zero, and the ascent stage's impact, 149:55:16.4 (the report's Tables 5-I and 5-III).</summary>
    private static readonly DateTime ApolloTwelveEnd = LandingSites.ApolloTwelveHome.TouchdownUtc.AddDays(1), ApolloTwelveAscentEnd = new(1969, 11, 20, 22, 17, 16, 400, DateTimeKind.Utc);

    /// <summary>
    /// The ends of Apollo 10's paths: a day after the splashdown, 192:03:23 after range zero (the report's Table 3-I); Snoopy's staging, 102:45:16.9, where its descent stage was left in
    /// orbit; and the end of Horizons' path of the ascent stage, 23:59 TDB on May 27, in orbit round the Sun.
    /// </summary>
    private static readonly DateTime ApolloTenEnd = LandingSites.ApolloTenHome.TouchdownUtc.AddDays(1), ApolloTenSnoopyEnd = new(1969, 5, 22, 23, 34, 16, 900, DateTimeKind.Utc),
        ApolloTenAscentEnd = new(1969, 5, 27, 23, 58, 19, DateTimeKind.Utc);

    /// <summary>The end of Apollo 8's path: a day after the splashdown, 147:00:42 after range zero (the report's Table 3-I).</summary>
    private static readonly DateTime ApolloEightEnd = LandingSites.ApolloEightHome.TouchdownUtc.AddDays(1);

    /// <summary>
    /// What the panel says of an Apollo path, in the words the owner approved on 2026-12-21 (docs/superpowers/plans/2026-12-21-moon-method-results.md), naming the mission's
    /// own report.
    /// </summary>
    private static IReadOnlyDictionary<PathLabel, string> ApolloAccuracy(string mission) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = $"Worked out from the table of places and speeds in {mission}'s mission report. It passes through each of them; between them it may be off "
                                 + "by up to about 200 km around the Moon and 800 km on the way.",
    };

    /// <summary>Apollo 15's Endeavour: two days of it were tracked and kept by NAIF (apollo15-1.bsp), the only tracked path of an Apollo craft that was published.</summary>
    private static readonly IReadOnlyDictionary<PathLabel, string> ApolloFifteenAccuracy = new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = ApolloAccuracy("Apollo 15")[PathLabel.Calculated],
        [PathLabel.Tracked] = "Endeavour as tracked from Earth: A. Konopliv's fit of its orbit to the tracking, kept by NAIF. The report's own places are within about 5 km of it.",
    };

    /// <summary>Apollo 10's ascent stage: the report's table to the end of its engine's last burn, then JPL Horizons' reconstruction of its way out to an orbit round the Sun.</summary>
    private static readonly IReadOnlyDictionary<PathLabel, string> ApolloTenAscentAccuracy = new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = ApolloAccuracy("Apollo 10")[PathLabel.Calculated] + " After its engine's last burn it is JPL Horizons' reconstruction by D. Adamo, which "
                                 + "the report's last place meets within 1 km.",
    };

    /// <summary>
    /// The Chang'e paths, worked out from what China published (tools/missions/build_change_paths.py). The first two sentences are the owner's choice of 2026-12-21; the third is
    /// what building them showed: the orbit's size and plane are held by the published figures, the place along it only at the published moments.
    /// </summary>
    private const string ChangeSource = "Worked out from China's published figures";
    private static IReadOnlyDictionary<PathLabel, string> ChangeAccuracy(string mission) => new Dictionary<PathLabel, string>
    {
        [PathLabel.Calculated] = "Worked out from published times and orbit sizes, not tracked. Near the Moon it may be off by tens of km, on the way by hundreds. "
                                 + $"Where along its orbit {mission} was between the published moments is not known."
                                 + (mission == "Chang'e 6" ? " Much of what Chang'e 6 did was not published, and is drawn as Chang'e 5 did it, or as fits what was." : ""),
    };

    /// <summary>The Chang'e landers' missions end here a day after the landing, when their rovers had driven off: the drives are not drawn.</summary>
    private static readonly DateTime ChangeThreeEnd = new(2013, 12, 15, 13, 11, 17, DateTimeKind.Utc), ChangeFourEnd = new(2019, 1, 4, 2, 26, 0, DateTimeKind.Utc),
        ChangeFiveEnd = new(2020, 12, 17, 17, 59, 0, DateTimeKind.Utc), ChangeFiveAscentEnd = new(2020, 12, 7, 23, 30, 0, DateTimeKind.Utc),
        ChangeSixEnd = new(2024, 6, 26, 6, 7, 0, DateTimeKind.Utc), ChangeSixAscentEnd = new(2024, 6, 6, 6, 48, 0, DateTimeKind.Utc);

    /// <summary>The impacts of GRAIL, from Horizons' notes: Ebb at 22:29:54.430 TDB (22:28:48.2 UTC), Flow at 22:30:23.085 TDB (22:29:16.9 UTC), each the end of its path; to the second before.</summary>
    private static readonly DateTime EbbEnd = new(2012, 12, 17, 22, 28, 48, DateTimeKind.Utc), FlowEnd = new(2012, 12, 17, 22, 29, 16, DateTimeKind.Utc);

    private static readonly IReadOnlyDictionary<PathLabel, string> GrailAccuracy = new Dictionary<PathLabel, string>
    {
        [PathLabel.Tracked] = "JPL's navigation, fitted to the tracking. It is shown to within 1 km.",
        [PathLabel.Calculated] = "An hour where two of JPL's solutions meet, up to 2 km apart: the path is eased from one onto the next.",
    };

    /// <summary>The end of Artemis II's path, minutes before the entry into Earth's air: its last second.</summary>
    private static readonly DateTime ArtemisTwoEnd = new(2026, 4, 10, 23, 48, 51, DateTimeKind.Utc);

    /// <summary>The end of the propulsion module's path, when it left the Moon's pull for an orbit around Earth: its last second. Vikram stays on the ground till then.</summary>
    private static readonly DateTime ChandrayaanEnd = new(2023, 11, 10, 6, 57, 51, DateTimeKind.Utc);

    private static readonly IReadOnlyDictionary<PathLabel, string> ChandrayaanAccuracy = new Dictionary<PathLabel, string>
    {
        [PathLabel.Tracked] = "ISRO's and JPL's navigation, fitted to the tracking. It is shown to within 1 km.",
        [PathLabel.Calculated] = "Two of the teams' solutions meet here, up to 159 km apart: the path is eased from one onto the next, and where they are far apart it follows gravity.",
    };

    /// <summary>The end of Artemis I's path, 360 km up, 23 minutes before the splashdown: its last second (it ends 0.8 s later).</summary>
    private static readonly DateTime ArtemisOneEnd = new(2022, 12, 11, 17, 17, 51, DateTimeKind.Utc);
    private const string MpoSource = "ESA's flight dynamics team, to December 14, 2026, and its forecast (JPL Horizons)";
    private const string MioSource = "ESA's forecast of May 2026 (ESA's SPICE archive), read 93 minutes later (BEPICOLOMBO-CREDITS.md)";
    // Where ESA's files end, in UTC (BEPICOLOMBO-CREDITS.md).
    private static readonly DateTime MpoEnd = new(2027, 4, 10, 22, 58, 0, DateTimeKind.Utc), MioEnd = new(2027, 12, 9, 22, 24, 0, DateTimeKind.Utc);
    private const string MessengerSource = "The navigation team's final path of the whole mission (KinetX, by way of NASA's NAIF archive)";
    // The impact that the navigation team worked out, after the last tracking at 19:24 UTC.
    private static readonly DateTime MessengerEnd = new DateTime(2015, 4, 30, 19, 26, 1, DateTimeKind.Utc).AddMilliseconds(166);
    private static readonly DateTime OsirisEnd = new(2030, 3, 19, 23, 58, 0, DateTimeKind.Utc);
    private static readonly DateTime Hayabusa2End = new(2027, 3, 2, 23, 58, 0, DateTimeKind.Utc);
    private static readonly DateTime JunoEnd = new(2028, 9, 2, 1, 35, 50, DateTimeKind.Utc);

    /// <summary>Galileo's end in Jupiter, where its path ends (GALILEO-CREDITS.md).</summary>
    private static readonly DateTime GalileoEnd = new(2003, 9, 21, 18, 57, 0, DateTimeKind.Utc);

    /// <summary>Cassini's last signal, where its path ends (CASSINI-CREDITS.md).</summary>
    private static readonly DateTime CassiniEnd = new(2017, 9, 15, 10, 32, 0, DateTimeKind.Utc);

    /// <summary>
    /// Huygens' separation, the release of Galileo's probe and the two ends are slow for an hour either way; the equinox, the photo of Earth and the comet at Jupiter for a
    /// day. Galileo's burn into orbit too has an hour: a day would begin before the probe's entry, and take the view away from the probe just then.
    /// </summary>
    private static readonly TimeSpan SeparationSlow = TimeSpan.FromHours(1), EndSlow = TimeSpan.FromHours(1), DaySlow = TimeSpan.FromDays(1);

    /// <summary>Around the launch, 6 hours either way: long enough to watch Earth fall away behind the craft.</summary>
    private static readonly TimeSpan LaunchSlow = TimeSpan.FromHours(6);

    /// <summary>Venera 9's and 10's burn into orbit, 45 minutes before their landers meet the air.</summary>
    private static readonly TimeSpan ArrivalSlow = TimeSpan.FromMinutes(20);

    /// <summary>The climb of a Moon craft from its launch pad to where its rocket lets it go, which takes 19 to 40 minutes; Apollo is in orbit after 12.</summary>
    private static readonly TimeSpan ClimbSlow = TimeSpan.FromMinutes(30);

    private static readonly TimeSpan PlanetSlow = TimeSpan.FromDays(1.5), MoonSlow = TimeSpan.FromHours(3), OtherSlow = TimeSpan.FromDays(10);

    /// <summary>
    /// An asteroid is passed much nearer than most moons, and is out of sight soon. So slow, 2 minutes a second, the camera can keep it in view all the way past.
    /// </summary>
    private static readonly TimeSpan AsteroidSlow = TimeSpan.FromMinutes(30);

    /// <summary>
    /// The Vegas pass Halley's Comet at 79 km/s, ten times as fast as Galileo did Gaspra: at 40 seconds a second the close part, some minutes, can be seen. Venus they pass between their landers' entry and landing.
    /// </summary>
    private static readonly TimeSpan CometSlow = TimeSpan.FromMinutes(10), VegaVenusSlow = TimeSpan.FromMinutes(10); // at Venus after the balloon has had its five minutes

    /// <summary>The descent is slow from five minutes before entry to five minutes after it, and around the touchdown for ten minutes either way.</summary>
    private static readonly TimeSpan EntrySlow = TimeSpan.FromMinutes(5), LandingSlow = TimeSpan.FromMinutes(10);

    /// <summary>The heading of the craft that went to asteroids and comets.</summary>
    private const string JaxaSource = "JAXA, Hayabusa2 path files (NAIF archive); from September 2023 JPL Horizons", Ryugu = "20162173", Bennu = "20101955", Vesta = "20000004", Ceres = "20000001", DawnSource = "NASA/JPL, Dawn's final reconstruction (JPL Horizons)";
    private const string OsirisSource = "NASA and KinetX, OSIRIS-REx path files (NAIF archive); the plan after March 2027 from JPL Horizons";
    private const string EsaSource = "ESA, Rosetta path files (ESA's SPICE archive at NAIF)";
    private const string SmallWorldsGroup = "Asteroids and comets", InnerGroup = "Mercury and Venus";

    /// <summary>An asteroid passed at thousands of km and slowly, as NEAR passed Eros, is seen for hours. A craft that comes into orbit around one does so at a walking pace.</summary>
    private static readonly TimeSpan FarAsteroidSlow = TimeSpan.FromHours(2), SmallOrbitSlow = TimeSpan.FromHours(12);

    /// <summary>Philae's fall takes seven hours and its bounces two: with these each is seen well, and the touches are not over at once.</summary>
    private static readonly TimeSpan ReleaseSlow = TimeSpan.FromMinutes(20), BounceSlow = TimeSpan.FromMinutes(5);

    /// <summary>Declared before <see cref="All"/>, which uses it as it is made.</summary>
    private static readonly string[] Formats = ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss.FFF"];

    private const string RoverDrives = "The rover's drives after the landing are not drawn.";

    public static IReadOnlyList<Mission> All { get; } = Array.AsReadOnly(new[]
    {
        // The Pioneers. Every date and fact is from a page that was read, listed in PIONEER-CREDITS.md under "Event sources". A closest approach is at the
        // minute nearest the least distance of the path from the planet's center, and the height in its message is the path's least above the flattened
        // planet, to three figures (tests work them out again). Where NASA gives only the day, the clock goes to the middle of it.
        new Mission("pioneer-10", "Pioneer 10", "Outer planets", "NASA", Utc("1972-03-03 01:49"), -23, Array.AsReadOnly(new[]
        {
            Launch("1972-03-03 02:05",
                "Pioneer 10 lifted off from Cape Canaveral, Florida, at 01:49 UTC. The path shown here starts 15 minutes later."),
            Other("Through the asteroid belt", "1973-02-15 12:00", "the asteroid belt",
                "Pioneer 10 comes out of the asteroid belt unharmed, after seven months in it. It is the first spacecraft to cross the belt."),
            Planet("Jupiter", "1973-12-04 02:25", "599",
                "Pioneer 10 is the first spacecraft to visit Jupiter. It passes about 132,000 km above the cloud tops."),
            Other("Beyond Neptune", "1983-06-13 12:00", "Neptune's orbit",
                "Pioneer 10 crosses the orbit of Neptune, then the outermost planet. It is the first spacecraft to go beyond all the planets."),
            Other("Last signal", "2003-01-23 12:00", "the last signal",
                "Pioneer 10's last, faint signal reaches Earth from 12.2 billion km away, after more than 11 hours. The craft was designed to last 21 months."),
        })) { SearchWords = "first", Source = PioneerSource, AccuracyOf = PioneerAccuracy("127,000", 2003) },
        new Mission("pioneer-11", "Pioneer 11", "Outer planets", "NASA", Utc("1973-04-06 02:11"), -24, Array.AsReadOnly(new[]
        {
            Launch("1973-04-06 02:26",
                "Pioneer 11 lifted off from Cape Canaveral, Florida, at 02:11 UTC. The path shown here starts 14 minutes later."),
            Planet("Jupiter", "1974-12-03 05:21", "599",
                "Pioneer 11 passes Jupiter, about 42,300 km above the cloud tops. Jupiter's gravity swings it back across the solar system, toward Saturn."),
            Planet("Saturn", "1979-09-01 16:31", "699",
                "Pioneer 11 is the first spacecraft to visit Saturn. It passes about 20,700 km above the cloud tops, and discovers a narrow ring, the F ring."),
            Other("Last contact", "1995-09-30 12:00", "the last contact",
                "NASA has its last regular contact with Pioneer 11, from 6.6 billion km away. A few more minutes of data come in November, and then no more."),
        })) { SearchWords = "first", Source = PioneerSource + "; at Saturn, a JPL path fitted in 2010 (NAIF archive)", AccuracyOf = PioneerAccuracy("459,000", 1995) },
        new Mission("voyager-1", "Voyager 1", "Outer planets", "NASA", Utc("1977-09-05 12:56"), -31, Array.AsReadOnly(new[]
        {
            Launch("1977-09-05 13:59",
                "Voyager 1 lifted off from Cape Canaveral, Florida, at 12:56 UTC. The path shown here starts about an hour later."),
            Planet("Jupiter", "1979-03-05 12:04", "599",
                "Voyager 1 passes Jupiter, about 277,000 km above the cloud tops."),
            Moon("Io", "1979-03-05 15:13", "501",
                "Voyager 1 passes Jupiter's moon Io, about 18,800 km above the surface. Its pictures show the first active volcanoes seen beyond Earth."),
            Moon("Titan", "1980-11-12 05:40", "606",
                "Voyager 1 passes Saturn's moon Titan, about 3,900 km above the surface. Orange haze hides the ground."),
            Planet("Saturn", "1980-11-12 23:46", "699",
                "Voyager 1 passes Saturn, about 126,000 km above the cloud tops. Saturn's gravity bends its path away from the plane of the planets."),
            Other("Pale Blue Dot photo", "1990-02-14 04:48", "the photo",
                "Voyager 1 looks back and photographs Earth from about 6 billion km away. Earth is smaller than one dot of the picture."),
            // Only the day is known, so the clock goes to the middle of it.
            Other("Interstellar space", "2012-08-25 12:00", "interstellar space",
                "Voyager 1 becomes the first spacecraft to reach interstellar space, about 18 billion km from the Sun."),
            Other("One light-day from Earth", "2026-11-18 10:16", "one light-day",
                "Voyager 1 is 25.9 billion km from Earth, the first spacecraft to get one light-day away. Its radio signal takes 24 hours to reach us."),
        })) { Source = VoyagerSource },
        new Mission("voyager-2", "Voyager 2", "Outer planets", "NASA", Utc("1977-08-20 14:29"), -32, Array.AsReadOnly(new[]
        {
            Launch("1977-08-20 15:32",
                "Voyager 2 lifted off from Cape Canaveral, Florida, at 14:29 UTC, 16 days before Voyager 1. The path shown here starts about an hour later."),
            Moon("Ganymede", "1979-07-09 07:15", "503",
                "Voyager 2 passes Jupiter's moon Ganymede, about 59,500 km above the surface. Ganymede is the largest moon in the solar system."),
            Planet("Jupiter", "1979-07-09 22:29", "599",
                "Voyager 2 passes Jupiter, about 650,000 km above the cloud tops."),
            Planet("Saturn", "1981-08-26 03:24", "699",
                "Voyager 2 passes Saturn, about 101,000 km above the cloud tops. Saturn's gravity turns it toward Uranus."),
            Planet("Uranus", "1986-01-24 17:59", "799",
                "Voyager 2 passes Uranus, about 81,700 km above the cloud tops. It is the first spacecraft to visit Uranus."),
            Planet("Neptune", "1989-08-25 03:56", "899",
                "Voyager 2 passes Neptune, about 4,900 km above the cloud tops near the north pole. This is its closest pass of any planet."),
            Moon("Triton", "1989-08-25 09:10", "801",
                "Voyager 2 passes Neptune's moon Triton, about 38,400 km above the surface. Its pictures show signs of geysers."),
            Other("Interstellar space", "2018-11-05 12:00", "interstellar space",
                "Voyager 2 becomes the second spacecraft to reach interstellar space, about 18 billion km from the Sun."),
        })) { Source = VoyagerSource },

        // Galileo and its probe. Every date and fact is from a page that was read, listed in GALILEO-CREDITS.md under "Event sources". A closest approach is
        // at the second when the path is nearest the body's center. The minute would not do: the passes are so low and fast that the height in the facts
        // would not be the one in the message. That height is the path's own, to three figures (tests work it out again). It can differ from a published
        // one by some km, as the moons' radii are newer here: the credits say where.
        new Mission("galileo", "Galileo", "Outer planets", "NASA", Utc("1989-10-18 16:53"), -77, Array.AsReadOnly(new[]
        {
            Launch("1989-10-19 01:29",
                "The Space Shuttle Atlantis lifted off with Galileo from Florida on October 18, at 16:53 UTC. The path shown here starts 8.6 hours later."),
            Planet("Venus", "1990-02-10 05:58:48", "299",
                "Galileo passes Venus, about 16,100 km above the surface. Venus's gravity speeds it up, the first of three pushes on its way to Jupiter."),
            Planet("Earth", "1990-12-08 20:34:34", "399",
                "Galileo swings past Earth, about 960 km up, and gains speed. It will be back in two years."),
            Event("Gaspra", "1991-10-29 22:36:46",
                "Galileo is the first spacecraft to visit an asteroid. It passes about 1,600 km from the center of Gaspra, an uneven rock about 18 km long.", AsteroidSlow, "Gaspra", "20000951"),
            Event("Earth again", "1992-12-08 15:09:25",
                "Galileo passes Earth a second time, about 303 km up. Now it is fast enough to reach Jupiter.", PlanetSlow, "Earth", "399"),
            Event("Ida", "1993-08-28 16:52:05",
                "Galileo passes about 2,390 km from the center of Ida. Its pictures show a tiny moon, Dactyl, the first known of an asteroid (not drawn here).",
                AsteroidSlow, "Ida", "20000243"),
            // By Galileo's clock, as every event. NASA's time for its first picture, 08:06:10, is as seen from Earth: the light took 43.4 minutes from Jupiter
            // to Earth, and 13.2 to Galileo.
            Event("Comet hits Jupiter", "1994-07-22 07:36",
                "From 238 million km away, Galileo sees the last piece of Comet Shoemaker–Levy 9 hit Jupiter, on the side turned away from Earth.", DaySlow, "the comet", "599"),
            // The first tenth of a second on the probe's own path.
            Probe(Event("Release", "1995-07-13 05:30:01.4",
                "The probe separates from Galileo, about 81.5 million km from Jupiter. It coasts to Jupiter for five months.", SeparationSlow, "the release", "599")),
            Probe(Event("Entering the atmosphere", "1995-12-07 22:04:44",
                "The probe hits Jupiter's air about 450 km above the cloud tops, at 47 km/s. Its heat shield slows it, at up to 228 times the pull of gravity on Earth.",
                EntrySlow, "entry into the atmosphere", "599")),
            Probe(Event("Parachute", "1995-12-07 22:07:30",
                "The probe's parachute opens, 53 seconds late, about 23 km above the cloud tops. It sinks into Jupiter and radios what it measures to Galileo.",
                EntrySlow, "the parachute", "599")),
            Probe(Event("Last data", "1995-12-07 23:06:09",
                "The probe falls silent about 132 km below the cloud tops, at 22 times the pressure of the air on Earth's ground. It is night there by now.", LandingSlow, "the last data", "599")),
            Event("Arrival at Jupiter", "1995-12-08 00:27",
                "Galileo fires its main engine for 49 minutes, nearly 7 hours after passing Io. It is the first spacecraft to go into orbit around Jupiter.",
                SeparationSlow, "the burn into orbit", "599"),
            Moon("Ganymede", "1996-06-27 06:29:07", "503",
                "Galileo passes Ganymede, about 838 km above the surface, and finds that it has a magnetic field of its own: the first moon known to have one."),
            Moon("Europa", "2000-01-03 17:59:43", "502",
                "Galileo passes Europa, about 356 km above the surface. The magnetic field it measures there is a strong sign of a salty ocean under the ice."),
            Moon("Callisto", "2001-05-25 11:23:58", "504",
                "Galileo passes Callisto, about 131 km above the surface, its closest pass of this moon. Callisto's gravity turns it toward Io."),
            Moon("Io", "2002-01-17 14:08:28", "501",
                "Galileo passes Io about 103 km above the surface, its closest pass. It had just gone into standby and missed its planned observations."),
            Moon("Amalthea", "2002-11-05 06:18:40", "505",
                "Galileo passes little Amalthea, about 169 km above the surface. The moon's weak pull on it suggests that Amalthea is a loose pile of rubble."),
            Event("The end", "2003-09-21 18:56",
                "Galileo falls into Jupiter and burns up at 18:57 UTC. It was sent there so that it could never hit Europa, which may have an ocean under its ice.",
                EndSlow, "the end", "599"),
        })) { SearchWords = "first asteroid probe orbiter io europa ganymede callisto dactyl shoemaker-levy", Source = GalileoSource, EndUtc = GalileoEnd,
              Craft = [
                  new MissionCraft("galileo", "Galileo", -77) { Source = GalileoSource, EndUtc = GalileoEnd,
                      EndNote = "Galileo burned up in Jupiter on September 21, 2003, so that it could never hit Europa, which may have an ocean under its ice.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Predicted] = "The navigation team's forecast for the last eight days, carried on from its path fitted to tracking until September 13, 2003.",
                      } },
                  new MissionCraft("galileo-probe", "Galileo probe", -344) { Landing = LandingSites.GalileoProbe, CarriedById = "galileo", InSentence = "The probe", InTimeline = "Probe",
                      Source = GalileoProbeSource, EndUtc = LandingSites.GalileoProbe.TouchdownUtc,
                      EndNote = "The Galileo probe sent data for about an hour as it sank into Jupiter, until heat and pressure silenced it.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Fitted to radio tracking until the entry. In the fall, the height is from the probe's own sensors, and the place over Jupiter is " +
                                                "worked out from its tracked entry and the winds that its signal showed.",
                      } },
              ] },

        // Cassini and Huygens. Every date, time, distance and place is from a page that was read, listed in CASSINI-CREDITS.md under "Event sources".
        // A closest approach is at the minute nearest the least height of Cassini's path above the body's IAU shape, and the height in its message is
        // that of the path (tests work them out again), to three figures: where a published figure differs, the credits say why.
        new Mission("cassini-huygens", "Cassini–Huygens", "Outer planets", "NASA, ESA and Italy (ASI)", Utc("1997-10-15 08:43"), -82, Array.AsReadOnly(new[]
        {
            Launch("1997-10-15 09:27",
                "Cassini, carrying the Huygens probe, lifted off from Cape Canaveral, Florida, at 08:43 UTC. The path shown here starts 43 minutes later."),
            Planet("Venus", "1998-04-26 13:45", "299",
                "Cassini passes Venus, about 284 km above the surface. Venus's gravity speeds it up on its long way to Saturn."),
            Event("Venus again", "1999-06-24 20:30",
                "Cassini passes Venus a second time, about 603 km above the surface, and gains more speed.", PlanetSlow, "Venus", "299"),
            Planet("Earth", "1999-08-18 03:28", "399",
                "Cassini swings past Earth, about 1,171 km up. Earth's gravity sends it on toward Jupiter."),
            Planet("Jupiter", "2000-12-30 10:04", "599",
                "Cassini passes Jupiter, about 9.7 million km from the cloud tops. Jupiter's gravity bends its path toward Saturn."),
            Moon("Phoebe", "2004-06-11 19:34", "609",
                "Cassini passes Phoebe, a small, dark outer moon of Saturn, about 2,080 km above the surface."),
            Event("Arrival at Saturn", "2004-07-01 02:38",
                "Cassini crosses the rings and fires its engine to slow into orbit, about 20,500 km above Saturn's cloud tops.", PlanetSlow, "Saturn", "699"),
            Moon("Titan", "2004-10-26 15:30", "606",
                "Cassini passes Titan, about 1,174 km above the surface: its first close look at Saturn's largest moon."),
            Huygens(Event("Separation", "2004-12-25 02:00",
                "The Huygens probe, built by ESA, separates from Cassini. It coasts toward Titan for 20 days.", SeparationSlow, "the separation", "699")),
            Huygens(Event("Entering the atmosphere", "2005-01-14 09:05:52.5",
                "Huygens enters Titan's atmosphere about 1,250 km up, at 6 km/s. Its heat shield slows it.", EntrySlow, "entry into the atmosphere", "606")),
            Huygens(Event("Parachute", "2005-01-14 09:10:21",
                "Huygens' first parachute opens about 155 km up, and its heat shield falls away. The descent to the ground takes two and a half hours.",
                EntrySlow, "the parachute", "606")),
            Huygens(Event("Landing", LandingSites.Huygens.TouchdownUtc,
                "Huygens lands on Titan, between Adiri and Shangri-La. Turn on \"Feature names\" to see Titan's ground in infrared light instead of its haze.",
                LandingSlow, "the landing", null)),
            Huygens(Event("Last data", "2005-01-14 12:50:24",
                "Cassini stops hearing Huygens 72 minutes after the landing, as it moves out of the probe's radio beam.", LandingSlow, "the last data", null)),
            Moon("Enceladus", "2005-07-14 19:55", "602",
                "Cassini passes Enceladus, about 166 km above the surface, and finds water vapor and ice rising from cracks near its south pole."),
            Event("Lakes on Titan", "2006-07-22 00:25",
                "Cassini passes Titan, about 950 km up. Its radar finds lakes near the north pole, most likely of methane or a mix of methane and ethane.", MoonSlow, "Titan", "606"),
            // NASA gives the day only, so the clock goes to the middle of it. By the app's Saturn and its IAU pole the Sun crosses the equator at 00:46 UTC
            // that day (a test works it out), but a hundredth of a degree in the pole moves that by a day.
            Event("Equinox", "2009-08-11 12:00",
                "Equinox at Saturn: sunlight strikes the rings edge-on, so they almost vanish, and anything standing up from them casts long shadows.",
                DaySlow, "the equinox", "699"),
            // NASA's start of the 15 minutes in which Cassini took the Earth part of its mosaic.
            Event("Photo of Earth", "2013-07-19 21:27",
                "From Saturn's shadow, Cassini photographs Earth, 1.44 billion km away, as a pale blue dot. People on Earth were asked to wave.",
                DaySlow, "the photo of Earth", "699"),
            Event("Through the plume", "2015-10-28 15:23",
                "Cassini dives through the plume of Enceladus, 49 km above its south polar region: its deepest pass through the spray.", MoonSlow, "Enceladus", "602"),
            Event("Last Titan pass", "2017-04-22 06:08",
                "Cassini passes Titan for the last time, about 980 km up. Titan's gravity bends its orbit to pass inside Saturn's rings.", MoonSlow, "Titan", "606"),
            Event("First dive inside the rings", "2017-04-26 09:03",
                "Cassini makes its first dive through the gap between Saturn and its rings, about 2,950 km above the cloud tops.", PlanetSlow, "the first dive", "699"),
            Event("The end", "2017-09-15 10:31",
                "Cassini plunges into Saturn's atmosphere and burns up. Its last signal, sent at 10:32 UTC, reaches Earth 83 minutes later.", EndSlow, "the end", "699"),
        })) { SearchWords = "titan probe lander saturn enceladus rings esa europe italy", Source = CassiniSource, EndUtc = CassiniEnd,
              Craft = [
                  new MissionCraft("cassini", "Cassini", -82) { Source = CassiniSource, EndUtc = CassiniEnd,
                      EndNote = "Cassini burned up in Saturn's atmosphere on September 15, 2017, so that it could never land on a moon that might have life." },
                  new MissionCraft("huygens", "Huygens", -150) { Landing = LandingSites.Huygens, CarriedById = "cassini", Source = HuygensSource,
                      AccuracyNote = "The coast is fitted to Cassini's radio tracking and to pictures of the probe. The descent is the Huygens team's 2007 " +
                                     "reconstruction; its own notes say its heights do not quite match the probe's radar. The landing place, on today's map of Titan (2011), is known to about 10 km." },
              ] },

        // New Horizons. Every date and fact is from a page that was read, listed in NEWHORIZONS-CREDITS.md under "Event sources". A closest approach is at the
        // minute nearest the least distance of the path from the body's center, and its distance is the path's, to three figures at most (tests work them out again).
        new Mission("new-horizons", "New Horizons", "Outer planets", "NASA", Utc("2006-01-19 19:00"), -98, Array.AsReadOnly(new[]
        {
            Launch("2006-01-19 19:51",
                "New Horizons lifted off from Cape Canaveral, Florida, at 19:00 UTC. No craft had left Earth so fast. The path shown here starts 50 minutes later."),
            Planet("Jupiter", "2007-02-28 05:44", "599",
                "New Horizons passes Jupiter, about 2.3 million km from its center. Jupiter's gravity speeds it up and saves three years on the way to Pluto."),
            Planet("Pluto", "2015-07-14 11:48", "999",
                "New Horizons, the first spacecraft at Pluto, passes about 12,500 km above the surface. Half of Pluto's bright heart is a plain of nitrogen ice."),
            Moon("Charon", "2015-07-14 12:02", "901",
                "New Horizons passes Pluto's big moon Charon, about 28,800 km above the surface. Charon is half as wide as Pluto, with a reddish north pole."),
            Event("Arrokoth", "2019-01-01 05:33",
                "New Horizons passes about 3,540 km from the center of Arrokoth, the farthest world seen up close. It is really two joined lobes, not a ball.",
                AsteroidSlow, "Arrokoth", "20486958"),
            // The first whole minute after the last tracking that JPL used for this path, 19:10:46 UTC.
            Other("Forecast begins", "2026-07-20 19:11", "the start of the forecast",
                "The tracking used for this path ends here, 9.7 billion km from the Sun. New Horizons flies on, and from now on the path is JPL's forecast."),
        })) { SearchWords = "first kuiper belt ultima thule", Source = "NASA path files (Planetary Data System) to January 2024, then JPL Horizons",
              AccuracyOf = new Dictionary<PathLabel, string>
              {
                  [PathLabel.Predicted] = "JPL's forecast, carried on from the last tracking used for this path, on July 20, 2026.",
              } },

        // Juno. Every date and fact is from a page that was read, listed in JUNO-CREDITS.md under "Event sources", and every time is at the spacecraft. A closest approach is
        // at the second nearest the least distance of the path from the body's center, and the height in its message is the path's then, to three figures (tests work them
        // out again). It still flies: when the tools have newer tracking, the last event, the sentence for Predicted and the end note go with it.
        new Mission("juno", "Juno", "Outer planets", "NASA", Utc("2011-08-05 16:25"), -61, Array.AsReadOnly(new[]
        {
            Launch("2011-08-05 17:19",
                "Juno lifted off from Cape Canaveral, Florida, at 16:25 UTC. The path shown here starts 53 minutes later."),
            Planet("Earth", "2013-10-09 19:21:25", "399",
                "Juno swings past Earth, about 561 km up, off the coast of South Africa. Earth's gravity speeds it up and sends it on to Jupiter."),
            Event("Arrival at Jupiter", "2016-07-05 02:30",
                "Juno fires its main engine for 35 minutes and goes into orbit over Jupiter's poles. Earth hears of it 48 minutes later.", SeparationSlow, "the burn into orbit", "599"),
            // Juno goes from pole to pole in two hours, so its passes are slow for as long as those of a moon.
            Event("First science pass", "2016-08-27 12:50:44",
                "Juno passes about 4,160 km above Jupiter's cloud tops, for the first time with all of its science instruments on.", MoonSlow, "the first science pass", "599"),
            Moon("Ganymede", "2021-06-07 16:56:09", "503",
                "Juno passes Ganymede, about 1,050 km above the surface: the closest look at Jupiter's largest moon since Galileo's in 2000."),
            Moon("Europa", "2022-09-29 09:36:29", "502",
                "Juno passes Europa, about 354 km above the ice: the closest look at this moon since Galileo's in 2000."),
            Moon("Io", "2023-12-30 08:36:01", "501",
                "Juno passes Io, the most volcanic world known, about 1,500 km above the surface. No spacecraft had been so near in over 20 years."),
            Event("Io again", "2024-02-03 17:48:35",
                "Juno passes Io again, about 1,510 km above the surface. Io's gravity shortens each orbit of Jupiter from 35 days to 33.", MoonSlow, "Io", "501"),
            Event("Latest pass in the tracking", "2026-11-13 14:51:17",
                "Pass 89, about 12,900 km above the cloud tops, is the last one in the tracking. Juno flies on: JPL updated its path on December 8, 2026.", MoonSlow, "the latest pass", "599"),
        })) { SearchWords = "orbiter poles junocam", Source = JunoSource, EndUtc = JunoEnd,
              Craft = [
                  new MissionCraft("juno", "Juno", -61) { Source = JunoSource, EndUtc = JunoEnd,
                      EndNote = "JPL's plan for Juno ends here, on September 2, 2028. The app has no path for it after that.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Predicted] = "JPL's forecast of November 23, 2026, and after February 2027 its plan for the mission.",
                      } },
              ] },

        // Mariner 4. Every date and fact is from a page that was read, listed in MARINER4-CREDITS.md under "Event sources". The owner asked for it because of what a program on
        // television, "NOVA: The Red Planet", said of its pictures: so they have a message of their own, nine days after the pass, with nothing close after it.
        new Mission("mariner-4", "Mariner 4", "Mars", "NASA", Utc("1964-11-28 14:22:01"), -64077, Array.AsReadOnly(new[]
        {
            Launch("1964-11-28 15:05", "Mariner 4 lifted off from Cape Canaveral at 14:22 UTC. The path starts 42 minutes later, as its rocket sends it out of orbit toward Mars."),
            Other("Course correction", "1964-12-05 16:09:25", "the course correction", "Mariner 4 turns and fires its engine to aim better at Mars. Without this it would pass about 250,000 km from the planet."),
            Planet("Mars", "1965-07-15 01:00:58", "499", "Mariner 4 passes about 9,800 km above Mars and takes 21 pictures and part of a 22nd, the first ever taken close to another planet."),
            Later("The pictures are in", "1965-07-24 19:26:33", "the pictures", "“Three centuries of observations, overturned by a handful of fuzzy pictures” (NOVA, 1977): craters like the Moon's, and no canals."),
            Later("Last contact", "1967-12-21 12:00", "the last contact", "Mariner 4 has gone around the Sun twice. The gas that steadied it is used up, tiny meteoroids have knocked it, and contact ends."),
        })) { SearchWords = "flyby first pictures 1965 craters canals", Source = Mariner4Source, EndUtc = Mariner4End,
              Craft = [
                  new MissionCraft("mariner-4", "Mariner 4", -64077) { Source = Mariner4Source, EndUtc = Mariner4End,
                      EndNote = "The path ends on December 21, 1967, the day of the last contact with Mariner 4. It still goes around the Sun.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "The orbit past Mars that JPL fitted to its tracking in 1965, from its report, with two slipped decimal points put right.",
                          [PathLabel.Calculated] = "Worked out from the places and speeds in JPL's report and the pull of the Sun and planets. It may be off by some ten thousand km.",
                      } },
              ] },

        // Viking 1 and Viking 2: each an orbiter with a lander aboard. Every time and figure is listed with its page in VIKING1-CREDITS.md and VIKING2-CREDITS.md, "Event sources".
        new Mission("viking-1", "Viking 1", "Mars", "NASA", Utc("1975-08-20 21:22"), -27, Array.AsReadOnly(new[]
        {
            Launch("1975-08-20 21:53", "Viking 1, an orbiter with a lander aboard, lifted off from Cape Canaveral at 21:22 UTC. The path starts half an hour later."),
            Planet("Into orbit", "1976-06-19 22:58:32", "499", "After a burn of 38 minutes Mars holds Viking 1. Its pictures show that the landing place is too rough, and another is chosen.") with { SlowedFor = "the arrival" },
            VikingLander(Event("The lander separates", "1976-07-20 08:32:15", "The lander lets go of the orbiter. Small rockets slow it by about 156 m/s, and it falls toward Mars for three hours.",
                SeparationSlow, "the separation", "499")),
            VikingLander(Entry("1976-07-20 11:45:41.1", "The lander reaches the top of Mars's atmosphere, 125 km up. A heat shield, a parachute and three rocket engines slow it down.")),
            VikingLander(Landing("1976-07-20 11:53:05.800", "Viking 1 lands in Chryse Planitia, the first craft to work on the ground of Mars. 25 seconds later it begins its first picture.")),
            VikingLander(Event("First soil", "1976-07-28 12:00", "The arm scoops up soil to test it for life. The results could be a weak sign of life, but no organic matter is found in the soil.",
                DaySlow, "the first soil", null)),
            Event("The orbiter is shut down", "1980-08-07 12:00", "The gas that steadies the orbiter is used up, and it is shut down after 1,489 orbits. The lander works on.",
                TimeSpan.Zero, "the end", null),
            VikingLander(Later("Last contact", "1982-11-11 12:00", "the last contact", "A wrong command from Earth breaks off the contact with the lander, after more than six years on Mars.")),
        })) { SearchWords = "orbiter lander life 1975 1976 chryse planitia first landing", Source = VikingSource, EndUtc = VikingOneEnd,
              Craft = [
                  new MissionCraft("viking-1", "Viking 1", -27) { Source = VikingSource, EndUtc = VikingOneOrbiterEnd, AccuracyOf = VikingOrbiterAccuracy(1, 45),
                      GapNote = "No tracked orbit of the orbiter after December 25, 1978, was found, so it is not drawn. It works on until August 7, 1980.",
                      EndNote = "Viking 1's orbiter ran out of steadying gas and was shut down on August 7, 1980. The lander worked on until November 11, 1982." },
                  new MissionCraft("lander", "Lander", -327) { InSentence = "The lander", CarriedById = "viking-1", Landing = LandingSites.VikingOne, Source = VikingSource, AccuracyOf = VikingLanderAccuracy(1) },
              ] },
        new Mission("viking-2", "Viking 2", "Mars", "NASA", Utc("1975-09-09 18:39"), -30, Array.AsReadOnly(new[]
        {
            Launch("1975-09-09 19:13", "Viking 2, an orbiter with a lander aboard, lifted off from Cape Canaveral at 18:39 UTC. The path starts half an hour later."),
            Planet("Into orbit", "1976-08-07 12:09:27", "499", "After a burn of 40 minutes Mars holds Viking 2. Its first landing place looks too rough as well, and another is chosen.") with { SlowedFor = "the arrival" },
            VikingLander(Event("The lander separates", "1976-09-03 19:19:29", "The lander lets go of the orbiter. Small rockets slow it by about 156 m/s, and it falls toward Mars for three hours.",
                SeparationSlow, "the separation", "499")),
            VikingLander(Entry("1976-09-03 22:30:18.9", "The lander reaches the top of Mars's atmosphere, 125 km up. A heat shield, a parachute and three rocket engines slow it down.")),
            VikingLander(Landing("1976-09-03 22:37:49.870", "Viking 2 lands in Utopia Planitia, about 6,500 km from Viking 1, among more rocks. It stands tilted by 8.5 degrees.")),
            VikingLander(Event("First soil", "1976-09-12 12:00", "The arm scoops up soil to test it for life. As at Viking 1, the results do not settle whether anything lives there.",
                DaySlow, "the first soil", null)),
            Later("The orbiter is shut down", "1978-07-25 10:00", "the end", "The gas that steadies the orbiter has leaked away, and it is turned off after 706 orbits and almost 16,000 pictures."),
            VikingLander(Later("Last contact", "1980-04-11 12:00", "the last contact", "The lander's batteries fail, and the contact ends, after more than three and a half years on Mars.")),
        })) { SearchWords = "orbiter lander life 1975 1976 utopia planitia", Source = VikingSource, EndUtc = VikingTwoEnd,
              Craft = [
                  new MissionCraft("viking-2", "Viking 2", -30) { Source = VikingSource, EndUtc = VikingTwoOrbiterEnd, AccuracyOf = VikingOrbiterAccuracy(2, 148),
                      EndNote = "Viking 2's orbiter lost its steadying gas and was turned off on July 25, 1978. The lander worked on until April 11, 1980." },
                  new MissionCraft("lander", "Lander", -330) { InSentence = "The lander", CarriedById = "viking-2", Landing = LandingSites.VikingTwo, Source = VikingSource, AccuracyOf = VikingLanderAccuracy(2) },
              ] },

        // The Mars missions that landed. Each path starts when the file does, and the first event is the first whole minute inside it (Pathfinder's path starts at
        // the launch itself, so its first event is half a minute in). Entry is where the path is 125 km above Mars's smooth shape, to a tenth of a second;
        // the landing is the published touchdown. Every date and time is from a page that was read, listed in MARS-CREDITS.md under "Event sources".
        new Mission("pathfinder", "Mars Pathfinder", "Mars", "NASA", Utc("1996-12-04 06:58"), -530, Array.AsReadOnly(new[]
        {
            Launch("1996-12-04 06:58:30",
                "Mars Pathfinder lifted off from Cape Canaveral, Florida, at 06:58 UTC. The path shown here starts at the moment of launch."),
            Entry("1997-07-04 16:51:51.9",
                "Pathfinder reaches the top of Mars's atmosphere, 125 km up. A heat shield, parachute and rockets slow it; airbags soften the landing."),
            Landing("1997-07-04 16:56:55",
                "Pathfinder lands in Ares Vallis, on airbags, before dawn. The marker stays at the landing place as Mars turns."),
            Later("Last message", "1997-09-27 12:00", "the last message",
                "Pathfinder sends its last data to Earth, after nearly three months on Mars. It had sent back 2.3 billion bits of information."),
        })) { SearchWords = "rover lander Sojourner", Landing = LandingSites.Pathfinder, Source = "NASA/JPL (Horizons, NAIF archive) and NASA's Planetary Data System; first two months calculated here",
              AccuracyNote = "Its first two months, the 49 seconds before its sensors' record begins, and the last two minutes of its descent are calculated." },
        new Mission("spirit", "Spirit", "Mars", "NASA", Utc("2003-06-10 17:58"), -254, Array.AsReadOnly(new[]
        {
            Launch("2003-06-10 18:31",
                "Spirit lifted off from Cape Canaveral, Florida, at 17:58 UTC. The path shown here starts about half an hour later."),
            Entry("2004-01-04 04:19:54.5", "Spirit reaches the top of Mars's atmosphere, 125 km up. A heat shield, parachute and rockets slow it; airbags soften the landing."),
            Landing("2004-01-04 04:25:32",
                "Spirit lands in Gusev Crater, on airbags. The marker stays there; the rover's drives are not drawn."),
            Later("Last message", "2010-03-22 12:00", "the last message",
                "Spirit sends its last message, after more than six years on Mars. Stuck in sand, it could not tilt its panels to get through winter."),
        })) { SearchWords = "rover", Landing = LandingSites.Spirit, Source = "NASA/JPL, Spirit path files (NAIF archive)", AccuracyNote = RoverDrives },
        new Mission("opportunity", "Opportunity", "Mars", "NASA", Utc("2003-07-08 03:18"), -253, Array.AsReadOnly(new[]
        {
            Launch("2003-07-08 04:36",
                "Opportunity lifted off from Cape Canaveral, Florida, at 03:18 UTC. The path shown here starts about 78 minutes later."),
            Entry("2004-01-25 04:48:43.4", "Opportunity reaches the top of Mars's atmosphere, 125 km up. A heat shield, parachute and rockets slow it; airbags soften the landing."),
            Landing("2004-01-25 04:54:21",
                "Opportunity lands inside Eagle Crater on Meridiani Planum. The marker stays there; the rover's drives are not drawn."),
            Later("Last message", "2018-06-10 12:00", "the last message",
                "Opportunity sends its last message, after more than 14 years on Mars. A dust storm that soon covered the planet had blocked the Sun."),
        })) { SearchWords = "rover", Landing = LandingSites.Opportunity, Source = "NASA/JPL, Opportunity path files (NAIF archive)", AccuracyNote = RoverDrives },
        new Mission("phoenix", "Phoenix", "Mars", "NASA", Utc("2007-08-04 09:26:34"), -84, Array.AsReadOnly(new[]
        {
            Launch("2007-08-04 10:47",
                "Phoenix lifted off from Cape Canaveral, Florida, at 09:26 UTC. The path shown here starts about 80 minutes later."),
            Entry("2008-05-25 23:31:13.1", "Phoenix reaches the top of Mars's atmosphere, 125 km above the ground. A heat shield, parachute and rockets slow it for the landing."),
            Landing("2008-05-25 23:38:24",
                "Phoenix lands in Green Valley on Vastitas Borealis, in the far north, using rockets. The marker stays at the landing place."),
            Later("Last message", "2008-11-02 12:00", "the last message",
                "Phoenix sends its last message, after more than five months on Mars. Summer is ending there, and the Sun is too low to charge it."),
        })) { SearchWords = "lander", Landing = LandingSites.Phoenix, Source = "NASA/JPL, Phoenix path files (NAIF archive)" },
        new Mission("curiosity", "Curiosity", "Mars", "NASA", Utc("2011-11-26 15:02"), -76, Array.AsReadOnly(new[]
        {
            Launch("2011-11-26 15:52",
                "Curiosity lifted off from Cape Canaveral, Florida, at 15:02 UTC. The path shown here starts about 50 minutes later."),
            Entry("2012-08-06 05:10:46.3", "Curiosity reaches the top of Mars's atmosphere, 125 km above the ground. A heat shield, parachute and rockets slow it for the landing."),
            Landing("2012-08-06 05:17:57",
                "Curiosity lands in Gale Crater, lowered on cables by a rocket stage. The marker stays there; the rover's drives are not drawn."),
        })) { SearchWords = "rover", Landing = LandingSites.Curiosity, Source = "NASA/JPL, Curiosity path files (NAIF archive)", AccuracyNote = RoverDrives },
        new Mission("insight", "InSight", "Mars", "NASA", Utc("2018-05-05 11:05"), -189, Array.AsReadOnly(new[]
        {
            Launch("2018-05-05 12:39",
                "InSight lifted off from Vandenberg, California, at 11:05 UTC. The path shown here starts about 94 minutes later."),
            Entry("2018-11-26 19:39:04.4", "InSight reaches the top of Mars's atmosphere, 125 km above the ground. A heat shield, parachute and rockets slow it for the landing."),
            Landing("2018-11-26 19:44:52",
                "InSight lands in Elysium Planitia, a flat plain, using rockets. The marker stays at the landing place as Mars turns."),
            Later("End of mission", "2022-12-21 12:00", "the end of the mission",
                "NASA ends the InSight mission. The lander had not answered two calls since its last message on December 15, so its batteries had run out."),
        })) { SearchWords = "lander", Landing = LandingSites.InSight, Source = "NASA/JPL, InSight path files (NAIF archive)" },
        new Mission("tianwen-1", "Tianwen-1", "Mars", "China (CNSA)", Utc("2020-07-23 04:41"), -9901491, Array.AsReadOnly(new[]
        {
            Launch("2020-07-23 05:59",
                "Tianwen-1 lifted off from Wenchang, China, at 04:41 UTC. The path shown here starts about 78 minutes later."),
            // The burn that put it into orbit began at 11:52 UTC. The path is not drawn from 12:00 UTC, so this moment is still Flying, eight minutes
            // before the gap, and the marker is shown on the calculated path. The message says that the orbit is not drawn. The clock does not slow
            // for it: the craft is hidden for three months after it, so there is nothing to watch, and a slow window would take half a minute of
            // real time and put the whole run from launch to landing over two minutes.
            Event("Orbit around Mars", "2021-02-10 11:52",
                "Tianwen-1 fires its main engine for about 15 minutes and goes into orbit around Mars. Its orbit is not drawn, so the marker disappears.",
                TimeSpan.Zero, "orbit", null),
            Entry("2021-05-14 23:08:54.9",
                "The Zhurong lander reaches 125 km above the ground. The shape of its descent is from China's flight data, but the path is calculated."),
            Landing("2021-05-14 23:17:51",
                "The lander carrying the Zhurong rover touches down in Utopia Planitia. The marker stays there; the rover's drives are not drawn."),
            Later("Zhurong rover's last activity", "2022-05-18 12:00", "the rover's last activity",
                "Zhurong goes into hibernation for the Martian winter. China has not heard from the rover since, and dust may be covering its solar panels."),
        })) { SearchWords = "rover lander orbiter", Landing = LandingSites.Tianwen1, Source = TianwenSource,
              AccuracyNote = "The shape of its descent comes from China's published flight data, but it is not a measured path. The rover's drives are not drawn." },
        new Mission("perseverance", "Perseverance", "Mars", "NASA", Utc("2020-07-30 11:50"), -168, Array.AsReadOnly(new[]
        {
            Launch("2020-07-30 12:52",
                "Perseverance lifted off from Cape Canaveral, Florida, at 11:50 UTC. The path shown here starts about an hour later."),
            Entry("2021-02-18 20:36:52.5", "Perseverance reaches the top of Mars's atmosphere, 125 km up. A heat shield, parachute and rockets slow it for the landing."),
            Landing("2021-02-18 20:43:49",
                "Perseverance lands in Jezero Crater, lowered on cables by a rocket stage. The marker stays there; the rover's drives are not drawn."),
            Later("First flight of Ingenuity", "2021-04-19 07:34", "Ingenuity's first flight",
                "Ingenuity, a helicopter carried by Perseverance, makes the first powered, controlled flight on another planet. It lasts 39 seconds."),
        })) { SearchWords = "rover helicopter", Landing = LandingSites.Perseverance, Source = "NASA/JPL, Perseverance path files (NAIF archive)", AccuracyNote = RoverDrives },
        new Mission("near", "NEAR Shoemaker", SmallWorldsGroup, "NASA", Utc("1996-02-17 20:43"), -93, Array.AsReadOnly(new[]
        {
            Launch("1996-02-19 02:59",
                "NEAR lifted off from Cape Canaveral, Florida, at 20:43 UTC on February 17, 1996. No file has its first 30 hours, so the path starts here."),
            Event("Mathilde", "1997-06-27 12:55:55", "NEAR passes the asteroid Mathilde at about 1,210 km. Mathilde is about 50 km wide, as dark as coal, and turns only once in 17 days.",
                AsteroidSlow, "Mathilde", "20000253"),
            Planet("Earth", "1998-01-23 07:22:56", "399", "NEAR swings past Earth, about 540 km up. Earth's pull bends its path toward the asteroid Eros."),
            Event("Past Eros", "1998-12-23 18:40:28", "An engine burn had failed three days before, so NEAR cannot stop at Eros. It flies past at about 3,830 km, and will try again a year later.",
                FarAsteroidSlow, "Eros", "20000433"),
            Event("Into orbit", "2000-02-14 15:33", "NEAR goes into orbit around Eros, a rock 34 km long. It is the first craft to orbit an asteroid, and stays for a year, closer and closer.",
                SmallOrbitSlow, "the arrival at Eros", "20000433"),
            Event("Landing", LandingSites.Near.TouchdownUtc, "NEAR was made to orbit, not to land. It comes down on Eros at walking pace, the first landing on an asteroid, and goes on sending.",
                LandingSlow, "the landing", "20000433"),
            Later("Last signal", "2001-02-28 12:00", "the last signal", "NEAR is heard for the last time, after two weeks on the ground. It still stands on Eros."),
        })) { SearchWords = "asteroid lander orbiter", Landing = LandingSites.Near, Source = "NASA/JPL, NEAR path files (NAIF archive); its first months from JPL Horizons",
              AccuracyNote = "NASA's landing place is 75 m below the app's shape of Eros, so the marker stands above it, on the ground, and the last hour of the path is moved to end there." },

        // Rosetta and Philae. Every date and fact is from a page that was read, listed in ROSETTA-CREDITS.md under "Event sources".
        new Mission("rosetta", "Rosetta and Philae", SmallWorldsGroup, "ESA", Utc("2004-03-02 07:17:51"), -226, Array.AsReadOnly(new[]
        {
            Launch("2004-03-02 09:26",
                "Rosetta, carrying the lander Philae, lifted off from Kourou, French Guiana, at 07:17 UTC. The path shown here starts two hours later."),
            Planet("Earth", "2005-03-04 22:09:14", "399", "Rosetta swings past Earth, about 1,960 km up. It needs the pull of Earth three times, and of Mars once, to reach the comet's orbit."),
            Planet("Mars", "2007-02-25 01:57:59", "499", "Rosetta passes Mars, only about 260 km up. The pull of Mars turns its path back toward Earth."),
            Planet("Earth again", "2007-11-13 20:57:23", "399", "Rosetta swings past Earth a second time, about 5,310 km up, and gains speed for the asteroid belt."),
            Event("Steins", "2008-09-05 18:38:20", "Rosetta passes the asteroid Steins at about 800 km. Steins is about 5 km wide, and is shaped like a cut diamond.", AsteroidSlow, "Steins", "20002867"),
            Planet("Earth, the third time", "2009-11-13 07:45:40", "399", "Rosetta swings past Earth for the last time, about 2,480 km up, and sets out for the comet."),
            Event("Lutetia", "2010-07-10 15:44:55", "Rosetta passes the asteroid Lutetia at about 3,170 km. Lutetia's longest side is about 130 km.", AsteroidSlow, "Lutetia", "20000021"),
            Later("Rosetta wakes up", "2014-01-20 18:18", "the waking up", "Too far from the Sun for its solar panels, Rosetta slept for 31 months. Now it calls Earth again, 9 million km from the comet."),
            Event("At the comet", "2014-08-06 12:00", "After ten years Rosetta meets comet 67P, about 100 km above it, the first craft to go along with a comet. Its haze and tail are not shown.", SmallOrbitSlow, "the arrival at the comet", "1000012"),
            Philae(Event("Philae is released", "2014-11-12 08:35:01", "Rosetta lets go of Philae, 22.5 km from the comet's center. Philae cannot steer: it falls for seven hours.", ReleaseSlow, "the release", "1000012")),
            Philae(Event("First touch", "2014-11-12 15:34:04", "Philae touches the comet, but its harpoons do not fire and it bounces. It flies on for two hours, slower than a walk.", BounceSlow, "the first touch", "1000012")),
            Philae(Event("Against a cliff", "2014-11-12 16:20", "Philae strikes the edge of a cliff and tumbles on, a little slower than before.", BounceSlow, "the cliff", "1000012")),
            Philae(Event("Philae comes to rest", LandingSites.Philae.TouchdownUtc, "Philae comes to rest in the shade of a cliff, at the place called Abydos. It is the first landing on a comet.", BounceSlow, "the landing", "1000012")),
            Philae(Event("Philae falls silent", "2014-11-15 00:36", "Philae has worked for nearly 57 hours on the comet. In the shade its solar panels give too little, and its battery is empty.", SmallOrbitSlow, "the last of Philae's battery", null)),
            Later("Closest to the Sun", "2015-08-13 02:03", "the pass of the Sun", "The comet, with Rosetta beside it, is closest to the Sun: 186 million km. Rosetta watches from 330 km away as its ice turns to gas."),
            Later("Philae is found", "2016-09-02 20:00", "the pictures of Philae", "From 2.7 km away Rosetta's camera sees Philae at last, with its body and two of its legs, in a dark crack."),
            Event("Rosetta comes down", LandingSites.Rosetta.TouchdownUtc, "Rosetta ends its mission on the comet, at the place called Sais. It comes down at a walking pace, taking pictures to the last.", LandingSlow, "the end of Rosetta", "1000012"),
        })) { SearchWords = "comet 67p churyumov gerasimenko lander landing orbiter esa europe asteroid bounce", Landing = LandingSites.Rosetta, Source = EsaSource,
              Craft = [
                  new MissionCraft("rosetta", "Rosetta", -226) { Landing = LandingSites.Rosetta, Source = EsaSource,
                      AccuracyNote = "ESA's last place for Rosetta is 11 m below the app's shape of the comet, so the last hour of the path is moved to end on the ground.",
                      NameOf = new Dictionary<PathLabel, string> { [PathLabel.Approximate] = "Approximate (ESA's mission file)" },
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Fitted by ESA to radio tracking, and at the comet to pictures of it too. There it is good to a few tens of meters.",
                          [PathLabel.Approximate] = "ESA's file holds both tracked and forecast parts, and does not say which is which. Where its parts meet, they are up to 570 km apart.",
                          [PathLabel.Predicted] = "ESA's forecast of February 2011 for the years in which Rosetta slept. In 2014 it was 900 km off.",
                      } },
                  new MissionCraft("philae", "Philae", -226800) { Landing = LandingSites.Philae, CarriedById = "rosetta", Source = "ESA, CNES and the 7Dwarfs group, Philae path files (ESA's SPICE archive at NAIF)",
                      AccuracyNote = "ESA's place for Philae, known from pictures of it, is 2 m below the app's shape of the comet. The marker stands on the ground there.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Calculated] = "Worked out from the release and the comet's gravity. By itself it would end 10 seconds late and 7 m from the first touch.",
                          [PathLabel.Tracked] = "Worked out between pictures of Philae and its shadow, a print on the ground and the touches that it felt. Good to a few meters.",
                      } },
              ] },

        // Dawn. Every date and fact is from a page that was read, listed in DAWN-CREDITS.md under "Event sources".
        new Mission("dawn", "Dawn", SmallWorldsGroup, "NASA", Utc("2007-09-27 11:34"), -203, Array.AsReadOnly(new[]
        {
            Launch("2007-09-27 12:40", "Dawn lifted off from Cape Canaveral, Florida, at 11:34 UTC. The path starts an hour later. Its ion engines push weakly, but for years."),
            Planet("Mars", "2009-02-18 00:27:58", "499", "Dawn swings past Mars, about 550 km up. The pull of Mars sends it on toward the asteroid belt."),
            Event("At Vesta", "2011-07-16 04:47", "Vesta's gravity catches Dawn. Vesta is about 520 km wide, and has a huge old crater around its south pole.", SmallOrbitSlow, "the arrival at Vesta", Vesta),
            Event("Low over Vesta", "2011-12-12 12:00", "Dawn circles Vesta every 4.4 hours, about 210 km up, and takes pictures for nearly five months.", SmallOrbitSlow, "the lowest orbit", Vesta),
            Event("Leaving Vesta", "2012-09-05 06:26", "Dawn leaves Vesta for Ceres. No craft had gone into orbit around one world beyond Earth and then set out for another.", SmallOrbitSlow, "the departure", Vesta),
            Event("At Ceres", "2015-03-06 12:39", "Ceres catches Dawn, 61,000 km away. Ceres is the nearest dwarf planet, 940 km wide, and no craft had been to any before.", SmallOrbitSlow, "the arrival at Ceres", Ceres),
            Event("Low over Ceres", "2015-12-13 12:00", "Dawn circles Ceres every 5.4 hours, 385 km up. Turn on \"Feature names\" to find Occator: its bright spots are salt, left by water from below.", SmallOrbitSlow, "the low orbit", Ceres),
            Event("The last orbits", "2018-06-09 12:00", "Dawn's last orbits are long and narrow. Once in 27 hours it passes only some 35 km above the ground.", SmallOrbitSlow, "the last orbits", Ceres),
            Event("Dawn falls silent", "2018-10-31 12:00", "Out of fuel for turning, Dawn can no longer point at Earth. It stays in orbit around Ceres for decades.", SmallOrbitSlow, "the last signal", Ceres),
        })) { SearchWords = "asteroid vesta ceres ion dwarf planet orbiter", Source = DawnSource, EndUtc = DawnEnd,
              Craft = [
                  new MissionCraft("dawn", "Dawn", -203) { Source = DawnSource, EndUtc = DawnEnd,
                      EndNote = "JPL's prediction for Dawn ends here, in October 2043. It may stay in orbit around Ceres much longer.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "JPL's final reconstruction from radio tracking. The app keeps every orbit, within about 100 m of it.",
                          [PathLabel.Predicted] = "JPL's prediction from the last tracking. What the craft did to itself after its last signal is not known.",
                      } },
              ] },

        // Hayabusa2 and MASCOT. Every date and fact is from a page that was read, listed in HAYABUSA2-CREDITS.md under "Event sources".
        new Mission("hayabusa2", "Hayabusa2", SmallWorldsGroup, "Japan (JAXA)", Utc("2014-12-03 04:22:04"), -37, Array.AsReadOnly(new[]
        {
            Launch("2014-12-03 06:59",
                "Hayabusa2 lifted off from Tanegashima, Japan, at 04:22 UTC. The path shown here starts two and a half hours later."),
            Planet("Earth", "2015-12-03 10:08:07", "399", "Hayabusa2 swings past Earth, about 3,090 km up, west of Hawaii. Earth's pull sends it toward the asteroid Ryugu."),
            Event("At Ryugu", "2018-06-27 00:35", "Hayabusa2 reaches the asteroid Ryugu, a pile of dark rocks only 900 m wide, and waits about 20 km away.", SmallOrbitSlow, "the arrival at Ryugu", Ryugu),
            Mascot(Event("MASCOT is released", "2018-10-03 01:57:24", "About 40 m up, Hayabusa2 lets go of MASCOT, a German and French lander. Its little hopping robots, dropped before, are not shown.", BounceSlow, "the release", Ryugu)),
            Mascot(Event("MASCOT comes to rest", LandingSites.Mascot.TouchdownUtc, "After a few small bounces MASCOT lies still among the rocks. It works for 17 hours, and moves itself by three short hops.", BounceSlow, "the landing", Ryugu)),
            Event("First touch", "2019-02-21 22:29:10", "Hayabusa2 touches Ryugu for a moment, shoots a bullet into the ground, catches what flies up, and climbs away.", BounceSlow, "the first touch", Ryugu),
            Event("A new crater", "2019-04-05 02:36", "Hayabusa2 has dropped a charge that shoots a lump of copper into Ryugu, and is getting out of the way. The shot digs a crater 10 m wide.", ReleaseSlow, "the crater", Ryugu),
            Event("Second touch", "2019-07-11 01:06:20", "Hayabusa2 touches Ryugu again, near the new crater, to catch some of what was dug up from below the ground.", BounceSlow, "the second touch", Ryugu),
            Event("Leaving Ryugu", "2019-11-13 01:05", "Hayabusa2 leaves Ryugu after almost a year and a half, and sets out for Earth.", SmallOrbitSlow, "the departure", Ryugu),
            Planet("Home", "2020-12-05 17:32", "399", "Hayabusa2's capsule lands in Australia with about 5 grams of Ryugu. The craft itself flies on past Earth, to more asteroids."),
            Event("Torifune", "2026-07-05 09:30:00.31", "Hayabusa2 races past the asteroid Torifune at 5 km a second, only 744 m from its center. It measured the distance itself.", AsteroidSlow, "Torifune", "20098943"),
            Later("Last tracking", "2026-12-01 00:00", "the last tracking", "The last tracking in this path. Hayabusa2 flies on: the dashed path is a forecast, to March 2027."),
        })) { SearchWords = "asteroid ryugu sample return japan jaxa lander orbiter", Source = JaxaSource, EndUtc = Hayabusa2End,
              Craft = [
                  new MissionCraft("hayabusa2", "Hayabusa2", -37) { Source = JaxaSource, EndUtc = Hayabusa2End,
                      EndNote = "The forecast of Hayabusa2's path ends here, in March 2027. It flies on.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Fitted by JAXA to radio tracking, and at Ryugu to the craft's laser and pictures: good to a few meters near the ground, and to 1 or 2 km at 20 km.",
                          [PathLabel.Calculated] = "Nothing was published for these hours or days, so the path is worked out between the known places before and after.",
                          [PathLabel.Predicted] = "JAXA's forecast of December 2026, by way of JPL.",
                      } },
                  new MissionCraft("mascot", "MASCOT", -37700) { Landing = LandingSites.Mascot, CarriedById = "hayabusa2", Source = "DLR, MASCOT's descent and bouncing path (Scholten et al., 2019)",
                      AccuracyNote = "Its later hops, about a meter in all, are not drawn.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Measured by DLR in Hayabusa2's pictures of MASCOT and its shadow. Good to about 10 cm.",
                      } },
              ] },

        // OSIRIS-REx, its capsule, and the craft's second life as OSIRIS-APEX. Every date and fact is from a page that was read, listed in OSIRISREX-CREDITS.md under "Event sources".
        new Mission("osiris-rex", "OSIRIS-REx", SmallWorldsGroup, "NASA", Utc("2016-09-08 23:05"), -64, Array.AsReadOnly(new[]
        {
            Launch("2016-09-09 06:59",
                "OSIRIS-REx lifted off from Cape Canaveral, Florida, at 23:05 UTC on September 8. The path shown here starts eight hours later."),
            Planet("Earth", "2017-09-22 16:51:46", "399", "OSIRIS-REx swings past Earth, about 17,230 km above Antarctica. Earth's pull tilts its path to that of the asteroid Bennu."),
            Event("At Bennu", "2018-12-03 12:00", "OSIRIS-REx reaches the asteroid Bennu, a pile of rocks only 500 m wide, and looks at it from about 19 km.", SmallOrbitSlow, "the arrival at Bennu", Bennu),
            Event("Into orbit", "2018-12-31 19:43:55", "OSIRIS-REx goes into orbit about 2 km from Bennu's center. No world so small had been orbited before.", SmallOrbitSlow, "the first orbit", Bennu),
            Event("The touch", "2020-10-20 21:49:50", "OSIRIS-REx touches Bennu for a few seconds with an arm 3.4 m long, catches dust and pebbles, and backs away.", BounceSlow, "the touch", Bennu),
            Event("Leaving Bennu", "2021-05-10 20:23", "OSIRIS-REx fires its engines, already some 350 km from Bennu, and sets out for Earth with the sample.", SmallOrbitSlow, "the departure", Bennu),
            Capsule(Event("The capsule is released", "2023-09-24 10:42", "OSIRIS-REx lets go of the capsule with the sample, 102,000 km above Earth, and then turns aside to miss Earth itself.", ReleaseSlow, "the release", "399")),
            Capsule(Event("Entering the atmosphere", "2023-09-24 14:42:00.5", "The capsule reaches the top of Earth's atmosphere, 125 km up, at more than 12 km/s. A heat shield and parachutes slow it.", EntrySlow, "entry into the atmosphere", "399")),
            Capsule(Event("Landing", LandingSites.Capsule.TouchdownUtc, "The capsule comes down in the desert of Utah with some 120 grams of Bennu. The real one landed at 14:52 UTC; this is NASA's simulation.", LandingSlow, "the landing", null)),
            Planet("Earth again", "2025-09-23 17:00:03", "399", "Now called OSIRIS-APEX, the craft swings past Earth, about 3,440 km up, on its way to the asteroid Apophis."),
            Later("Last tracking", "2026-10-19 16:46", "the last tracking", "The last tracking in this path. From here on it is a forecast, and then the plan for Apophis."),
            Event("Apophis passes Earth", "2029-04-13 21:46", "Apophis, 340 m wide, will pass Earth only about 32,000 km above the ground. By the plan, OSIRIS-APEX follows close behind it.", SmallOrbitSlow, "Apophis and Earth", "20099942"),
            Event("At Apophis", "2029-06-10 12:00", "Planned: OSIRIS-APEX reaches Apophis and stays, to see what the close pass of Earth has changed.", SmallOrbitSlow, "the arrival at Apophis", "20099942"),
        })) { SearchWords = "asteroid bennu sample return capsule utah apophis apex orbiter", Source = OsirisSource, EndUtc = OsirisEnd,
              Craft = [
                  new MissionCraft("osiris-rex", "OSIRIS-REx", -64) { Source = OsirisSource, EndUtc = OsirisEnd,
                      EndNote = "The plan for OSIRIS-APEX at Apophis ends here, in March 2030.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Fitted by the navigation team to radio tracking, and at Bennu to pictures of it too: there it is good to a few meters.",
                          [PathLabel.Predicted] = "The navigation team's forecast between or after its trackings, the last of October 2026, and then its plan. It has been up to 1,000 km off after some months.",
                      } },
                  new MissionCraft("capsule", "Sample capsule", -64090) { InSentence = "The capsule", InTimeline = "Capsule", Landing = LandingSites.Capsule, CarriedById = "osiris-rex",
                      Source = "NASA, OSIRIS-REx capsule files (NAIF archive); the descent by NASA's Langley Research Center",
                      AccuracyNote = "It is where NASA's simulation of the fall comes down. No exact place was published.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Worked out from the craft's radio tracking and its pictures of the capsule as it left.",
                          [PathLabel.Calculated] = "NASA's simulation of the fall, from the release as it was and the weather of the day. The real capsule landed 3.5 minutes sooner.",
                      } },
              ] },

        // Mariner 2. Every date and fact is from a page that was read, listed in MARINER2-CREDITS.md under "Event sources".
        new Mission("mariner-2", "Mariner 2", InnerGroup, "NASA", Utc("1962-08-27 06:53:14"), -2, Array.AsReadOnly(new[]
        {
            Launch("1962-08-27 07:20", "Mariner 2 lifted off from Cape Canaveral at 06:53 UTC. Its first days of tracking are lost, so the path is worked back from Venus."),
            Other("Course correction", "1962-09-05 00:00", "the course correction", "Late on September 4, Mariner 2 turns and fires its engine to aim better at Venus. The whole maneuver takes about 34 minutes."),
            Planet("Venus", "1962-12-14 19:54:37", "299", "Mariner 2 passes Venus at about 34,900 km, the first craft to reach another planet. It finds Venus far too hot for life."),
        })) { SearchWords = "flyby first planet 1962", Source = Mariner2Source, EndUtc = Mariner2End,
              Craft = [
                  new MissionCraft("mariner-2", "Mariner 2", -2) { Source = Mariner2Source, EndUtc = Mariner2End,
                      EndNote = "The path ends here, at the end of 1962. NASA heard Mariner 2 until January 3, 1963, 87 million km from Earth.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "Fitted to the Doppler tracking of the flyby, the only tracking that is left. Its distance from Venus agrees with NASA's figures of 1962.",
                          [PathLabel.Calculated] = "Worked out from the fit to the flyby, with one burn for the course correction. The tracking of these weeks is lost.",
                      } },
              ] },

        // Venera 7, 9, 10, 13 and 14. Every time and figure is listed with its page in VENERA7-CREDITS.md and the others, "Event sources". A path starts as the craft leaves its orbit around Earth.
        new Mission("venera-7", "Venera 7", InnerGroup, "USSR", Utc("1970-08-17 05:38:22"), -1907, Array.AsReadOnly(new[]
        {
            Launch("1970-08-17 07:03:01", "Venera 7, built for the heat of Venus, lifted off at 05:38 UTC from Baikonur. The path starts as it leaves its orbit around Earth."),
            Entry("1970-12-15 04:58:38", "Venera 7 meets the air of Venus 135 km up, on the night side. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it."),
            Landing("1970-12-15 05:34:10", "Its parachute perhaps torn, Venera 7 hits the ground at 60 km/h. It is the first craft to send data from the ground of another planet."),
            LastSignal("1970-12-15 05:57:08", "After 23 minutes on the ground the signal ends. It was so weak that it was found only later, on the tapes: it is about 475 °C there."),
        })) { SearchWords = "lander soviet union russia 1970 first landing planet", Landing = LandingSites.VeneraSeven, Source = VeneraSource, AccuracyOf = VeneraAccuracy(7, " The tear in its parachute is left out: here it lands at 12 m/s, not 17.") },
        new Mission("venera-9", "Venera 9", InnerGroup, "USSR", Utc("1975-06-08 02:38"), -1909, Array.AsReadOnly(new[]
        {
            Launch("1975-06-08 04:12:01", "Venera 9, an orbiter with a lander aboard, lifted off at 02:38 UTC from Baikonur. The path starts as it leaves its orbit around Earth."),
            VikingLander(Event("The lander separates", "1975-10-20 03:53:51", "Two days before Venus the lander is let go. The orbiter then fires its engine, to pass beside Venus and not fall onto it.",
                SeparationSlow, "the separation", null)),
            Event("Into orbit", "1975-10-22 03:09:20", "Venera 9 fires its engine and becomes the first craft in orbit around Venus. One turn takes two days.",
                ArrivalSlow, "the arrival", "299"),
            VikingLander(Entry("1975-10-22 03:53:50", "The lander meets the air of Venus, 125 km up. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it.")),
            VikingLander(Landing("1975-10-22 05:08:23", "Venera 9 lands. It sends the first picture ever taken on the ground of another planet: flat rocks, in the light of a cloudy day.")),
            VikingLander(LastSignal("1975-10-22 06:01:23", "After 53 minutes on the ground of Venus the contact with the lander ends. The orbiter had passed its picture on to Earth.")),
            OrbiterEnds("1976-03-22 12:00", "The Soviet Union says that the orbiter has done its work. The day of the last contact was not found, and the path ends here."),
        })) { SearchWords = "orbiter lander soviet union russia 1975 first picture photo ground beta regio", Source = VeneraSource, EndUtc = VeneraNineEnd,
              Craft = [
                  new MissionCraft("venera-9", "Venera 9", -1909) { Source = VeneraOrbitSource, EndUtc = VeneraNineEnd, AccuracyOf = VeneraOrbiterAccuracy(9),
                      EndNote = "On March 22, 1976, the Soviet Union said that Venera 9's orbiter had done its work. The day of the last contact was not found." },
                  new MissionCraft("lander", "Lander", -190901) { InSentence = "The lander", CarriedById = "venera-9", Landing = LandingSites.VeneraNine, Source = VeneraSource, AccuracyOf = VeneraAccuracy(9) },
              ] },
        new Mission("venera-10", "Venera 10", InnerGroup, "USSR", Utc("1975-06-14 03:00:31"), -1910, Array.AsReadOnly(new[]
        {
            Launch("1975-06-14 04:30:07", "Venera 10, the twin of Venera 9, lifted off at 03:00 UTC from Baikonur. The path starts as it leaves its orbit around Earth."),
            VikingLander(Event("The lander separates", "1975-10-23 03:55:34", "Two days before Venus the lander is let go. The orbiter then fires its engine, to pass beside Venus and not fall onto it.",
                SeparationSlow, "the separation", null)),
            Event("Into orbit", "1975-10-25 03:08:07", "Three days after its twin, Venera 10 goes into orbit around Venus as well. Its orbit takes a little over two days.",
                ArrivalSlow, "the arrival", "299"),
            VikingLander(Entry("1975-10-25 03:55:33", "The lander meets the air of Venus, 125 km up. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it.")),
            VikingLander(Landing("1975-10-25 05:12:11", "Venera 10 lands, far south of Venera 9. Its picture shows large flat slabs of rock, like pancakes, and not the loose stones of its twin.")),
            VikingLander(LastSignal("1975-10-25 06:17:11", "After 65 minutes on the ground of Venus the contact with the lander ends. It had measured 465 °C, and 92 times the air pressure of Earth.")),
            OrbiterEnds("1976-06-01 12:00", "NASA's history has the orbiter sending data until at least June 1976. The day of the last contact was not found: the path ends here."),
        })) { SearchWords = "orbiter lander soviet union russia 1975 picture photo ground beta regio", Source = VeneraSource, EndUtc = VeneraTenEnd,
              Craft = [
                  new MissionCraft("venera-10", "Venera 10", -1910) { Source = VeneraOrbitSource, EndUtc = VeneraTenEnd, AccuracyOf = VeneraOrbiterAccuracy(10),
                      EndNote = "NASA's history has Venera 10's orbiter sending data until at least June 1976. The day of the last contact was not found, so the path ends on June 1." },
                  new MissionCraft("lander", "Lander", -191001) { InSentence = "The lander", CarriedById = "venera-10", Landing = LandingSites.VeneraTen, Source = VeneraSource, AccuracyOf = VeneraAccuracy(10) },
              ] },
        new Mission("venera-13", "Venera 13", InnerGroup, "USSR", Utc("1981-10-30 06:04"), -1913, Array.AsReadOnly(new[]
        {
            Launch("1981-10-30 07:34:01", "Venera 13 lifted off at 06:04 UTC from Baikonur, with a drill, microphones and color cameras. The path starts about 90 minutes later."),
            Event("The lander separates", "1982-02-27 02:57:21", MotherShip, SeparationSlow, "the separation", null),
            Entry("1982-03-01 02:57:21", "The lander meets the air of Venus, 125 km up. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it."),
            Landing("1982-03-01 03:57:21", "Venera 13 lands and sends the first color pictures from the ground of Venus. It drills up a sample, and its microphones hear the wind."),
            LastSignal("1982-03-01 06:04:21", "Built to last 32 minutes in the heat of Venus, about 460 °C, Venera 13 has worked for 127 minutes when its signal ends."),
        })) { SearchWords = "lander soviet union russia 1982 color picture photo drill sound microphone", Landing = LandingSites.VeneraThirteen, Source = VeneraSource, AccuracyOf = VeneraAccuracy(13) },
        new Mission("venera-14", "Venera 14", InnerGroup, "USSR", Utc("1981-11-04 05:31"), -1914, Array.AsReadOnly(new[]
        {
            Launch("1981-11-04 07:01:01", "Venera 14, the twin of Venera 13, lifted off at 05:31 UTC from Baikonur. The path starts about 90 minutes later."),
            Event("The lander separates", "1982-03-03 06:00:11", MotherShip, SeparationSlow, "the separation", null),
            Entry("1982-03-05 06:00:11", "The lander meets the air of Venus, 125 km up. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it."),
            Landing("1982-03-05 07:00:11", "Venera 14 lands about 890 km from Venera 13. Its arm, made to test the ground, comes down on a lens cap that has just fallen off."),
            LastSignal("1982-03-05 07:57:11", "Venera 14 has worked for 57 minutes when its signal ends. The rock that it drilled is like the basalt of the floors of Earth's oceans."),
        })) { SearchWords = "lander soviet union russia 1982 color picture photo drill", Landing = LandingSites.VeneraFourteen, Source = VeneraSource, AccuracyOf = VeneraAccuracy(14) },

        // Vega 1 and 2. Every time and figure is listed with its page in VEGA1-CREDITS.md and VEGA2-CREDITS.md, "Event sources". The times at Venus are those there, not of the signal on Earth.
        new Mission("vega-1", "Vega 1", InnerGroup, "USSR", Utc("1984-12-15 09:16:24"), -66, Array.AsReadOnly(new[]
        {
            Launch("1984-12-15 10:46:25", "Vega 1, named for Venus and Halley (in Russian Venera and Gallei), lifted off at 09:16 UTC from Baikonur. The path starts 90 minutes later."),
            VikingLander(Event("The lander separates", "1985-06-09 02:00:05", "Two days before Venus, Vega 1 lets its lander go, with a balloon packed inside. Then it turns aside, to pass Venus and fly on to Halley's Comet.",
                SeparationSlow, "the separation", null)),
            VikingLander(Entry("1985-06-11 02:00:04", "The lander meets the air of Venus, 125 km up. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it.")),
            Balloon(Event("The balloon drifts", "1985-06-11 02:12:45", "Let go 61 km up, the first balloon on another planet drifts west with the wind, some 54 km up. Twenty radio telescopes on Earth track it.",
                EntrySlow, "the balloon", null)),
            Event("Venus", "1985-06-11 02:27:42", "Vega 1 passes Venus about 39,100 km up. The pull of the planet bends its path toward Halley's Comet.",
                VegaVenusSlow, "Venus", "299"),
            VikingLander(Landing("1985-06-11 03:02:59", "The lander comes down at night. Its drill had gone off by mistake 15 minutes before, still in the air, so it brings up no soil.")),
            VikingLander(LastSignal("1985-06-11 03:58:59", "After 56 minutes on the ground of Venus, at about 467 °C and 94 times the air pressure of Earth, the signal of the lander ends.")),
            Balloon(Event("The balloon's last signal", "1985-06-13 00:32:17", "The balloon's battery is empty after 46 hours. It has drifted some 11,600 km, almost a third of the way around Venus, from night into day.",
                SeparationSlow, "the last signal", null)),
            Other("Toward the comet", "1985-06-25 12:00", "the burn", "Vega 1 fires its engine to meet Halley's Comet in March. The day is published, but not the hour or the size: about 190 m/s by its path."),
            Event("Halley's Comet", "1986-03-06 07:20:06", "Vega 1 passes about 8,890 km from Halley's Comet, at 79 km/s, and takes over 500 pictures. The comet's tail is not shown.",
                CometSlow, "Halley's Comet", Halley),
            Other("Last contact", "1987-01-30 12:00", "the last contact", "Vega 1 is heard for the last time, 11 months after the comet. It goes on around the Sun."),
        })) { SearchWords = "halley comet flyby lander balloon soviet union russia venera 1985 1986 giotto pathfinder", Source = VegaSource, EndUtc = VegaOneEnd,
              Craft = [
                  new MissionCraft("vega-1", "Vega 1", -66) { Source = VegaSource, EndUtc = VegaOneEnd, AccuracyOf = VegaAccuracy(1),
                      EndNote = "The last contact with Vega 1 was on January 30, 1987. It still goes around the Sun, but where it is now is not known." },
                  new MissionCraft("lander", "Lander", -6601) { InSentence = "The lander", CarriedById = "vega-1", Landing = LandingSites.VegaOne, Source = VegaLanderSource, AccuracyOf = VegaLanderAccuracy(1) },
                  new MissionCraft("balloon", "Balloon", -6602) { InSentence = "The balloon", CarriedById = "lander", Source = VegaBalloonSource, EndUtc = VegaOneBalloonEnd, AccuracyOf = VegaBalloonAccuracy(1),
                      EndNote = "The balloon's battery lasted 46 hours. What became of it after that is not known." },
              ] },
        new Mission("vega-2", "Vega 2", InnerGroup, "USSR", Utc("1984-12-21 09:13:52"), -67, Array.AsReadOnly(new[]
        {
            Launch("1984-12-21 10:43:53", "Vega 2, the twin of Vega 1, lifted off at 09:13 UTC from Baikonur, six days after it. The path starts 90 minutes later."),
            VikingLander(Event("The lander separates", "1985-06-13 01:59:43", "Two days before Venus, Vega 2 lets its lander go, with a balloon packed inside. Then it turns aside, to pass Venus and fly on to Halley's Comet.",
                SeparationSlow, "the separation", null)),
            VikingLander(Entry("1985-06-15 01:59:42", "The lander meets the air of Venus, 125 km up. Turn on \"Feature names\" to see the ground, as Magellan's radar mapped it.")),
            Balloon(Event("The balloon drifts", "1985-06-15 02:12:24", "The second balloon drifts west with the wind, some 54 km up, south of the equator. The first one flew north of it, four days before.",
                EntrySlow, "the balloon", null)),
            Event("Venus", "1985-06-15 02:37:41", "Vega 2 passes Venus about 24,500 km up. The pull of the planet bends its path toward Halley's Comet.",
                VegaVenusSlow, "Venus", "299"),
            VikingLander(Landing("1985-06-15 03:00:47", "The lander comes down by night, in the north of the highland Aphrodite. It drills up a rock rare on Earth, but not on the Moon.")),
            VikingLander(LastSignal("1985-06-15 03:57:47", "After 57 minutes on the ground of Venus, at 462 °C and 87 times the air pressure of Earth, the signal of the lander ends.")),
            Balloon(Event("The balloon's last signal", "1985-06-17 00:32:01", "The balloon's battery is empty after 46 hours. It has drifted some 11,100 km, almost a third of the way around Venus, from night into day.",
                SeparationSlow, "the last signal", null)),
            Other("Toward the comet", "1985-06-29 12:00", "the burn", "Vega 2 fires its engine to meet Halley's Comet in March. The day is published, but not the hour or the size: about 300 m/s by its path."),
            Event("Halley's Comet", "1986-03-09 07:20:00", "Vega 2 passes about 8,060 km from Halley's Comet, at 77 km/s. What the twins saw helps Europe's Giotto to pass at 600 km five days later.",
                CometSlow, "Halley's Comet", Halley),
            Other("Last contact", "1987-03-24 12:00", "the last contact", "Vega 2 is heard for the last time, a year after the comet. It goes on around the Sun."),
        })) { SearchWords = "halley comet flyby lander balloon soviet union russia venera 1985 1986 giotto pathfinder", Source = VegaSource, EndUtc = VegaTwoEnd,
              Craft = [
                  new MissionCraft("vega-2", "Vega 2", -67) { Source = VegaSource, EndUtc = VegaTwoEnd, AccuracyOf = VegaAccuracy(2),
                      EndNote = "The last contact with Vega 2 was on March 24, 1987. It still goes around the Sun, but where it is now is not known." },
                  new MissionCraft("lander", "Lander", -6701) { InSentence = "The lander", CarriedById = "vega-2", Landing = LandingSites.VegaTwo, Source = VegaLanderSource, AccuracyOf = VegaLanderAccuracy(2) },
                  new MissionCraft("balloon", "Balloon", -6702) { InSentence = "The balloon", CarriedById = "lander", Source = VegaBalloonSource, EndUtc = VegaTwoBalloonEnd, AccuracyOf = VegaBalloonAccuracy(2),
                      EndNote = "The balloon's battery lasted 46 hours. What became of it after that is not known." },
              ] },

        // Magellan. Every date and fact is from a page that was read, listed in MAGELLAN-CREDITS.md under "Event sources".
        new Mission("magellan", "Magellan", InnerGroup, "NASA", Utc("1989-05-04 18:46:59"), -18, Array.AsReadOnly(new[]
        {
            Launch("1989-05-05 01:06:30", "Space Shuttle Atlantis lifted off with Magellan at 18:46 UTC on May 4. Six hours later it set Magellan free, and its booster sent it on to Venus."),
            // The cruise is worked out and stops 75 minutes before; the first tracked orbit is six days later. So, as for Tianwen-1, the clock does not slow: the
            // craft is hidden, and the message says why.
            Event("Into orbit", "1990-08-10 17:00", "Magellan goes into orbit around Venus. Its first days of orbits are not drawn. Turn on \"Feature names\" to see Venus as its radar mapped it.",
                TimeSpan.Zero, "orbit", null),
            Event("The radar map begins", "1990-09-15 12:00", "Magellan begins to map Venus by radar through its clouds, a strip of ground each time it passes close.",
                PlanetSlow, "the radar map", "299"),
            Event("Aerobraking", "1993-05-26 12:00", "Magellan dips into the air of Venus on each pass, to shrink its orbit: the first craft to round off its orbit by braking in a planet's air.",
                PlanetSlow, "the aerobraking", "299"),
            Event("The end", "1994-10-13 10:05", "Magellan's orbit has been lowered into the air of Venus. Contact is lost at 10:05 UTC as it passes behind Venus, and most of it burns up.",
                EndSlow, "the end", "299"),
        })) { SearchWords = "venus radar map aerobraking", Source = MagellanSource, EndUtc = MagellanEnd,
              Craft = [
                  new MissionCraft("magellan", "Magellan", -18) { Source = MagellanSource, EndUtc = MagellanEnd,
                      EndNote = "Magellan was sent down into the air of Venus in October 1994, after four years of mapping it by radar. Most of it burned up.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Calculated] = "Worked out: an ellipse round the Sun from Earth to Venus, going round 1.5 times, as NASA published. No tracked path of the cruise was found.",
                          [PathLabel.Tracked] = "The navigation team's orbits, and JPL's of 2006 for the first cycle of mapping. Where a forecast in the files had drifted, the orbit is left out.",
                          [PathLabel.Predicted] = "The team's last forecast, to the loss of contact. A later one differs by thousands of km, so where Magellan was in its orbit is uncertain.",
                      } },
              ] },

        // MESSENGER. Every date and fact is from a page that was read, listed in MESSENGER-CREDITS.md under "Event sources". A flyby is at the second of the path's least
        // distance from the planet, and its height is the path's (tests work them out again).
        new Mission("messenger", "MESSENGER", InnerGroup, "NASA", Utc("2004-08-03 06:15:56"), -236, Array.AsReadOnly(new[]
        {
            Launch("2004-08-03 07:14", "MESSENGER lifted off from Cape Canaveral at 06:15 UTC. The path shown here starts an hour later."),
            Planet("Earth", "2005-08-02 19:13:08", "399", "MESSENGER swings past Earth, about 2,350 km up. To reach Mercury it must lose speed, and the pulls of Earth, Venus and Mercury take it away."),
            Planet("Venus", "2006-10-24 08:34:00", "299", "MESSENGER passes Venus, about 2,990 km up, and falls further in toward the Sun."),
            Planet("Venus again", "2007-06-05 23:08:19", "299", "MESSENGER passes Venus again, only about 338 km up, and is sent on to Mercury."),
            Planet("Mercury", "2008-01-14 19:04:39", "199", "MESSENGER passes Mercury about 201 km up: the first craft there since Mariner 10, in 1975."),
            Planet("Mercury again", "2008-10-06 08:40:22", "199", "MESSENGER passes Mercury a second time, about 199 km up."),
            Planet("Mercury, the third time", "2009-09-29 21:54:56", "199", "MESSENGER passes Mercury a third time, about 230 km up. Each pass slows it, so that it can stay."),
            Event("Into orbit", "2011-03-18 00:45", "MESSENGER fires its engine and goes into orbit around Mercury, the first craft to orbit the planet nearest the Sun.",
                PlanetSlow, "Mercury", "199"),
            Event("The end", "2015-04-30 19:26:01", "Out of fuel, MESSENGER falls onto Mercury at about 14,000 km/h, near the crater Janáček.",
                EndSlow, "the end", "199"),
        })) { SearchWords = "mercury orbit impact", Source = MessengerSource, EndUtc = MessengerEnd,
              Craft = [
                  new MissionCraft("messenger", "MESSENGER", -236) { Source = MessengerSource, EndUtc = MessengerEnd,
                      EndNote = "MESSENGER fell onto Mercury on April 30, 2015, after four years in orbit, leaving a new crater.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "The navigation team's final path, fitted to the radio tracking of the whole mission. Close to Mercury it is shown to within 1 km.",
                          [PathLabel.Predicted] = "The last two minutes, after the last tracking: the fall that the team worked out.",
                      } },
              ] },

        // Akatsuki. Every date and fact is from a page that was read, listed in AKATSUKI-CREDITS.md under "Event sources". The first try is at the second of the
        // path's least distance from Venus, and its height is the path's.
        new Mission("akatsuki", "Akatsuki", InnerGroup, "Japan (JAXA)", Utc("2010-05-20 21:58:22"), -5, Array.AsReadOnly(new[]
        {
            Launch("2010-05-21 00:52:30", "Akatsuki lifted off from Tanegashima, Japan, at 21:58 UTC on May 20, with the solar sail IKAROS. The path starts three hours later."),
            Event("The first try", "2010-12-07 00:00:11", "Akatsuki fires its engine at 23:49 UTC to go into orbit, but a valve fails and the burn stops early. It passes Venus about 550 km up.",
                PlanetSlow, "Venus", "299"),
            Event("Into orbit", "2015-12-06 23:51", "Five years later, at its second try, Akatsuki fires its small thrusters for 20 minutes and goes into orbit: Japan's first at Venus.",
                PlanetSlow, "Venus", "299"),
            Event("Contact is lost", "2024-04-26 12:00", "Akatsuki can no longer point well, and it stops answering. From here its path is JAXA's forecast. JAXA ends the mission in 2025.",
                OtherSlow, "the loss of contact", "299"),
        })) { SearchWords = "venus climate orbiter vco planet-c ikaros", Source = AkatsukiSource, EndUtc = AkatsukiEnd,
              Craft = [
                  new MissionCraft("akatsuki", "Akatsuki", -5) { Source = AkatsukiSource, EndUtc = AkatsukiEnd,
                      EndNote = "JAXA lost contact with Akatsuki in April 2024 and ended the mission on September 18, 2025. The path ends with JAXA's forecast, in July 2025.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "The navigation team's reconstruction (JAXA and JPL), fitted to the tracking. Where its solutions meet they are up to 118 km apart, and they are joined.",
                          [PathLabel.Calculated] = "The night it went into orbit: three of the team's solutions meet within three hours, up to 118 km apart, and the path is bent to join them.",
                          [PathLabel.Predicted] = "JAXA's preliminary solution and forecast, made after contact was lost in April 2024.",
                      } },
              ] },

        // BepiColombo. Every date and fact is from a page that was read, listed in BEPICOLOMBO-CREDITS.md under "Event sources". A flyby is at the second of the
        // path's least distance from the planet, and its height is the path's (tests work them out again). The events are MPO's: Mio rides on it until the end.
        new Mission("bepicolombo", "BepiColombo", InnerGroup, "ESA and Japan (JAXA)", Utc("2018-10-20 01:45"), -121, Array.AsReadOnly(new[]
        {
            Launch("2018-10-20 02:13:30", "BepiColombo lifted off from Kourou, French Guiana, at 01:45 UTC: ESA's MPO and Japan's Mio on one stack. The path starts half an hour later."),
            Planet("Earth", "2020-04-10 04:24:57", "399", "BepiColombo swings past Earth about 12,700 km up, which bends its path in toward Venus."),
            Planet("Venus", "2020-10-15 03:58:32", "299", "BepiColombo passes Venus about 10,720 km up, and its instruments look at the planet's air on the way."),
            Planet("Venus again", "2021-08-10 13:51:54", "299", "BepiColombo passes Venus again, only about 550 km up, and is sent on in toward Mercury."),
            Planet("Mercury", "2021-10-01 23:34:42", "199", "BepiColombo passes Mercury for the first time, about 200 km up. Six passes slow it down enough to stay."),
            Planet("Mercury again", "2022-06-23 09:44:22", "199", "BepiColombo passes Mercury a second time, about 200 km up."),
            Planet("Mercury, the third time", "2023-06-19 19:34:25", "199", "BepiColombo passes Mercury a third time, about 235 km up."),
            Planet("Mercury, the fourth time", "2024-09-04 21:48:49", "199", "BepiColombo passes Mercury a fourth time, only about 164 km up: the closest pass of a planet ever made."),
            Planet("Mercury, the fifth time", "2024-12-01 14:23:41", "199", "BepiColombo passes Mercury a fifth time, far out this once: about 37,630 km up."),
            Planet("Mercury, the sixth time", "2025-01-08 05:58:52", "199", "BepiColombo passes Mercury the sixth and last time, about 296 km up, and looks into the dark craters at its north pole."),
            Event("Into orbit", "2026-11-21 18:24", "MPO fires its thrusters 635 km above Mercury. The burn stops early, but Mercury and the Sun hold the stack: the first capture of its kind.",
                PlanetSlow, "Mercury", "199"),
            Event("Mio separates", "2026-12-09 22:47", "Mio separates from MPO 8,847 km above Mercury: for the first time, two craft orbit Mercury. Mio's path is ESA's forecast.",
                SeparationSlow, "the separation", "199"),
        })) { SearchWords = "mpo mio mmo europe jaxa", Source = MpoSource, EndUtc = MpoEnd,
              Craft = [
                  new MissionCraft("mpo", "MPO", -121) { Source = MpoSource, EndUtc = MpoEnd,
                      EndNote = "MPO's path ends on April 10, 2027, where ESA's forecast in JPL Horizons ends. It is to reach its science orbit, 2.4 hours round, early in 2027.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "ESA's flight dynamics team's path, fitted to the tracking. Near the planets it is shown to within 1 km.",
                          [PathLabel.Predicted] = "ESA's forecast, after the last tracking in JPL Horizons, December 14, 2026.",
                      } },
                  new MissionCraft("mio", "Mio", -68) { CarriedById = "mpo", Source = MioSource, EndUtc = MioEnd,
                      EndNote = "Mio's path ends on December 9, 2027, where ESA's forecast of May 2026 ends.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Predicted] = "ESA's forecast of May 2026, before the arrival. Its orbit is the one Mio reached, read 93 minutes later so that Mio starts where it left MPO.",
                      } },
              ] },

        // Apollo 8. Every time is the report's (MSC-PA-R-69-1) from range zero, 12:51:00 UTC; every fact is listed in APOLLO8-CREDITS.md under "Event sources".
        new Mission("apollo8", "Apollo 8", MoonGroup, "NASA", Utc("1968-12-21 12:51:00"), -908, Array.AsReadOnly(new[]
        {
            FromThePad("1968-12-21 12:51:01", "A Saturn V lifted off from Florida at 12:51 UTC with Frank Borman, Jim Lovell and Bill Anders: the first people to go to the Moon."),
            Event("Toward the Moon", "1968-12-21 15:41:37", "Over the Pacific, the third stage fires again for five minutes, and Apollo 8 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1968-12-24 09:59:20", "Behind the Moon, out of touch with Earth, Apollo 8 fires its engine for four minutes and goes into an orbit of about 306 by 111 km.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("Earthrise", "1968-12-24 16:37:19", "On their fourth orbit the crew see Earth rise over the Moon's edge, and Bill Anders takes the photograph \"Earthrise\".",
                SeparationSlow, "Earthrise", "301"),
            Event("Toward home", "1968-12-25 06:10:17", "After ten orbits, behind the Moon again, the engine fires for three minutes, and Apollo 8 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1968-12-27 15:37:13", "Apollo 8 meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1968-12-27 15:51:42", "Apollo 8 splashes down by parachute in the Pacific, near the USS Yorktown.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "borman lovell anders earthrise christmas crew", Source = ApolloSource, EndUtc = ApolloEightEnd,
              Craft = [
                  new MissionCraft("apollo8", "Apollo 8", -908) { Landing = LandingSites.ApolloEightHome, Source = ApolloSource, EndUtc = ApolloEightEnd, AccuracyOf = ApolloAccuracy("Apollo 8"),
                      EndNote = "The crew of Apollo 8 were picked up by the USS Yorktown. The clock stops here, a day after the splashdown." },
              ] },

        // Apollo 10. Every time is the report's (MSC-00126) from range zero, 16:49:00 UTC; every fact is listed in APOLLO10-CREDITS.md under "Event sources".
        new Mission("apollo10", "Apollo 10", MoonGroup, "NASA", Utc("1969-05-18 16:49:00"), -910, Array.AsReadOnly(new[]
        {
            FromThePad("1969-05-18 16:49:01", "A Saturn V lifted off from Florida at 16:49 UTC with Tom Stafford, John Young and Gene Cernan, to rehearse a landing without landing."),
            Event("Toward the Moon", "1969-05-18 19:22:27", "Over Australia, the third stage fires again for six minutes, and Apollo 10 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1969-05-21 20:44:54", "Behind the Moon, out of touch with Earth, the engine fires for six minutes, and Charlie Brown and Snoopy are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Snoopy(Event("Snoopy undocks", "1969-05-22 19:00:57", "Snoopy, with Stafford and Cernan, undocks from Charlie Brown, where Young stays in orbit.",
                SeparationSlow, "the undocking", "301")),
            Snoopy(Event("Lowest pass", "1969-05-22 21:30:43", "Snoopy passes 14.4 km (47,400 feet) above the Moon, its lowest, just south of the place where Apollo 11 would land.",
                SeparationSlow, "the lowest pass", "301")),
            AscentStage(Event("Staging", "1969-05-22 23:34:17", "Snoopy tumbles, a switch set wrong, and casts off its descent stage. The ascent stage climbs back toward Charlie Brown.",
                SeparationSlow, "the staging", "301")),
            Event("Docking", "1969-05-23 03:11:02", "Snoopy's ascent stage docks with Charlie Brown, and Stafford and Cernan join Young.",
                SeparationSlow, "the docking", "301"),
            AscentStage(Event("Snoopy leaves", "1969-05-23 05:41:05", "Cast off, the empty ascent stage fires its engine until its fuel runs out, and leaves the Moon for an orbit round the Sun.",
                SeparationSlow, "Snoopy leaving", "301")),
            Event("Toward home", "1969-05-24 10:25:28", "After 31 orbits, behind the Moon, the engine fires for nearly three minutes, and Apollo 10 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1969-05-26 16:37:54", "Charlie Brown meets Earth's air at 11 km/s, the fastest people have gone, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1969-05-26 16:52:23", "Charlie Brown splashes down by parachute in the Pacific, near the USS Princeton.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "stafford young cernan snoopy charlie brown rehearsal crew", Source = ApolloSource, EndUtc = ApolloTenEnd,
              Craft = [
                  new MissionCraft("csm", "Charlie Brown", -910) { Landing = LandingSites.ApolloTenHome, Source = ApolloSource, EndUtc = ApolloTenEnd, AccuracyOf = ApolloAccuracy("Apollo 10"),
                      EndNote = "The crew of Charlie Brown were picked up by the USS Princeton. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Snoopy", -910500) { CarriedById = "csm", Source = ApolloSource, EndUtc = ApolloTenSnoopyEnd, AccuracyOf = ApolloAccuracy("Apollo 10"),
                      EndNote = "Snoopy's descent stage was left in orbit round the Moon at 23:34 UTC on May 22, 1969, and is thought to have fallen to the Moon later." },
                  new MissionCraft("ascent", "Ascent stage", -910510) { InSentence = "Snoopy's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloTenAscentEnd, AccuracyOf = ApolloTenAscentAccuracy,
                      EndNote = "Snoopy's ascent stage was sent into orbit round the Sun on May 23, 1969. Its path, from Horizons, ends on May 27." },
              ] },

        // Apollo 11. Every time is the report's (MSC-00171) from range zero, 13:32:00 UTC; every fact is listed in APOLLO11-CREDITS.md under "Event sources".
        new Mission("apollo11", "Apollo 11", MoonGroup, "NASA", Utc("1969-07-16 13:32:00"), -911, Array.AsReadOnly(new[]
        {
            FromThePad("1969-07-16 13:32:01", "A Saturn V lifted off from Florida at 13:32 UTC with Neil Armstrong, Buzz Aldrin and Michael Collins."),
            Event("Toward the Moon", "1969-07-16 16:16:16", "Over the Pacific, the third stage fires again for six minutes, and Apollo 11 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1969-07-19 17:21:50", "Behind the Moon, out of touch with Earth, the engine fires for six minutes, and Columbia and Eagle are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Eagle(Event("Eagle undocks", "1969-07-20 17:44:00", "Eagle, with Armstrong and Aldrin, undocks from Columbia, where Collins stays in orbit.",
                SeparationSlow, "the undocking", "301")),
            Eagle(Event("The way down", "1969-07-20 20:05:05", "Eagle fires its engine to brake, and comes down over 12 minutes.",
                EntrySlow, "the way down", "301")),
            Eagle(Event("Landing", "1969-07-20 20:17:39.9", "Eagle lands in the Sea of Tranquility. Armstrong: \"The Eagle has landed.\" Its fuel is nearly gone.",
                LandingSlow, "the landing", "301")),
            Eagle(Event("First step", "1969-07-21 02:56:15", "\"That's one small step for man, one giant leap for mankind,\" says Neil Armstrong, the first person on the Moon.",
                SeparationSlow, "the first step", null)),
            AscentStage(Event("Lift-off", "1969-07-21 17:54:01", "After 21 hours on the Moon, Eagle's ascent stage lifts off. Its descent stage stays at Tranquility Base.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "1969-07-21 21:35:00", "Eagle's ascent stage docks with Columbia, and Armstrong and Aldrin join Collins.",
                SeparationSlow, "the docking", "301"),
            Event("Toward home", "1969-07-22 04:55:42", "After 30 orbits, behind the Moon again, the engine fires for two and a half minutes, and Apollo 11 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1969-07-24 16:35:06", "Columbia meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1969-07-24 16:50:35", "Columbia splashes down by parachute in the Pacific, near the USS Hornet.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "armstrong aldrin collins tranquility first landing crew", Source = ApolloSource, EndUtc = ApolloElevenEnd,
              Craft = [
                  new MissionCraft("csm", "Columbia", -911) { Landing = LandingSites.ApolloElevenHome, Source = ApolloSource, EndUtc = ApolloElevenEnd, AccuracyOf = ApolloAccuracy("Apollo 11"),
                      EndNote = "The crew of Columbia were picked up by the USS Hornet. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Eagle", -911500) { CarriedById = "csm", Landing = LandingSites.Tranquility, Source = ApolloSource, EndUtc = ApolloElevenEnd,
                      AccuracyOf = ApolloAccuracy("Apollo 11") },
                  new MissionCraft("ascent", "Ascent stage", -911510) { InSentence = "Eagle's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloElevenAscentEnd, AccuracyOf = ApolloAccuracy("Apollo 11"),
                      EndNote = "Eagle's ascent stage was cast off at 23:41 UTC on July 21, 1969, and left in lunar orbit. The report does not follow it further." },
              ] },

        // Apollo 12. Every time is the report's (MSC-01855) from range zero, 16:22:00 UTC; every fact is listed in APOLLO12-CREDITS.md under "Event sources".
        new Mission("apollo12", "Apollo 12", MoonGroup, "NASA", Utc("1969-11-14 16:22:00"), -912, Array.AsReadOnly(new[]
        {
            FromThePad("1969-11-14 16:22:01", "A Saturn V lifted off from Florida in the rain at 16:22 UTC with Pete Conrad, Dick Gordon and Alan Bean. Two bolts of lightning struck it."),
            Event("Toward the Moon", "1969-11-14 19:09:23", "Over the Pacific, the third stage fires again for six minutes, and Apollo 12 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1969-11-18 03:47:23", "Behind the Moon, the engine fires for six minutes, and Yankee Clipper and Intrepid are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Intrepid(Event("Intrepid undocks", "1969-11-19 04:16:03", "Intrepid, with Pete Conrad and Alan Bean, undocks from Yankee Clipper, where Dick Gordon stays in orbit.",
                SeparationSlow, "the undocking", "301")),
            Intrepid(Event("The way down", "1969-11-19 06:42:38", "Intrepid fires its engine to brake, and comes down over 12 minutes, aimed at an old lander.",
                EntrySlow, "the way down", "301")),
            Intrepid(Event("Landing", "1969-11-19 06:54:36.2", "Intrepid lands in the Ocean of Storms, 535 feet from Surveyor 3, which had landed there in April 1967.",
                LandingSlow, "the landing", "301")),
            Intrepid(Event("First step", "1969-11-19 11:44:22", "Pete Conrad steps onto the Moon, the third person to do so.",
                SeparationSlow, "the first step", null)),
            AscentStage(Event("Lift-off", "1969-11-20 14:25:48", "After 31 hours on the Moon, Intrepid's ascent stage lifts off. Its descent stage stays.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "1969-11-20 17:58:20", "Intrepid's ascent stage docks with Yankee Clipper, and Conrad and Bean join Gordon.",
                SeparationSlow, "the docking", "301"),
            AscentStage(Event("Impact on the Moon", "1969-11-20 22:17:15", "Sent down on purpose, the empty ascent stage strikes the Moon 73 km away, for the seismometer left there.",
                SeparationSlow, "the impact", "301")),
            Event("Toward home", "1969-11-21 20:49:17", "After 45 orbits, behind the Moon, the engine fires for two minutes, and Apollo 12 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1969-11-24 20:44:19", "Yankee Clipper meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1969-11-24 20:58:25", "Yankee Clipper splashes down by parachute in the Pacific, near the USS Hornet.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "conrad gordon bean surveyor lightning ocean of storms crew", Source = ApolloSource, EndUtc = ApolloTwelveEnd,
              Craft = [
                  new MissionCraft("csm", "Yankee Clipper", -912) { Landing = LandingSites.ApolloTwelveHome, Source = ApolloSource, EndUtc = ApolloTwelveEnd, AccuracyOf = ApolloAccuracy("Apollo 12"),
                      EndNote = "The crew of Yankee Clipper were picked up by the USS Hornet. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Intrepid", -912500) { CarriedById = "csm", Landing = LandingSites.Intrepid, Source = ApolloSource, EndUtc = ApolloTwelveEnd,
                      AccuracyOf = ApolloAccuracy("Apollo 12") },
                  new MissionCraft("ascent", "Ascent stage", -912510) { InSentence = "Intrepid's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloTwelveAscentEnd, AccuracyOf = ApolloAccuracy("Apollo 12"),
                      EndNote = "Intrepid's ascent stage struck the Moon at 22:17 UTC on November 20, 1969, 73 km from the landing site." },
              ] },

        // Apollo 13. Every time is the report's (MSC-02680) from range zero, 19:13:00 UTC; every fact is listed in APOLLO13-CREDITS.md under "Event sources".
        new Mission("apollo13", "Apollo 13", MoonGroup, "NASA", Utc("1970-04-11 19:13:00"), -913, Array.AsReadOnly(new[]
        {
            FromThePad("1970-04-11 19:13:01", "A Saturn V lifted off from Florida at 19:13 UTC with Jim Lovell, Jack Swigert and Fred Haise, bound for Fra Mauro on the Moon."),
            Event("Toward the Moon", "1970-04-11 21:48:46", "Over the Pacific, the third stage fires again for six minutes, and Apollo 13 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("An oxygen tank fails", "1970-04-14 03:07:54", "An oxygen tank in the service module bursts and blows a panel off. The landing is called off, and Aquarius becomes the lifeboat.",
                SeparationSlow, "the oxygen tank", null),
            Event("Back on course", "1970-04-14 08:42:44", "Aquarius's descent engine fires for 34 seconds, back onto a course that swings round the Moon and home.",
                SeparationSlow, "the burn", null),
            Event("Around the Moon", "1970-04-15 00:33:50", "Apollo 13 swings round the far side of the Moon, about 270 km above it.",
                MoonPassSlow, "the Moon", "301"),
            Event("Toward home", "1970-04-15 02:40:39", "Two hours past the Moon, the descent engine fires for four minutes to hurry home: the landing moves to the Pacific.",
                MoonSlow, "the Moon", "301"),
            Event("Service module cast off", "1970-04-17 13:14:48", "Odyssey casts off its service module, and the crew see and photograph its damaged side.",
                SeparationSlow, "the separation", null),
            Aquarius(Event("Aquarius cast off", "1970-04-17 16:43:01", "An hour before the entry, the crew let Aquarius go. It burns up in Earth's air.",
                SeparationSlow, "the release", null)),
            Event("Into the air", "1970-04-17 17:53:46", "Odyssey meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1970-04-17 18:07:41", "Odyssey splashes down by parachute in the Pacific, near the USS Iwo Jima.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "lovell swigert haise oxygen lifeboat odyssey aquarius crew", Source = ApolloSource, EndUtc = ApolloThirteenEnd,
              Craft = [
                  new MissionCraft("csm", "Odyssey", -913) { Landing = LandingSites.ApolloThirteenHome, Source = ApolloSource, EndUtc = ApolloThirteenEnd, AccuracyOf = ApolloAccuracy("Apollo 13"),
                      EndNote = "The crew of Odyssey were picked up by the USS Iwo Jima. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Aquarius", -913500) { CarriedById = "csm", Source = ApolloSource, EndUtc = ApolloThirteenAquariusEnd, AccuracyOf = ApolloAccuracy("Apollo 13"),
                      EndNote = "Aquarius met Earth's air at 17:53 UTC on April 17, 1970, and burned up. Some pieces fell into the sea between Samoa and New Zealand." },
              ] },

        // Apollo 14. Every time is the report's (MSC-04112) from range zero, 21:03:02 UTC; every fact is listed in APOLLO14-CREDITS.md under "Event sources".
        new Mission("apollo14", "Apollo 14", MoonGroup, "NASA", Utc("1971-01-31 21:03:02"), -914, Array.AsReadOnly(new[]
        {
            FromThePad("1971-01-31 21:03:03", "After a 40-minute hold for the weather, a Saturn V lifted off from Florida at 21:03 UTC with Alan Shepard, Stuart Roosa and Edgar Mitchell."),
            Event("Toward the Moon", "1971-01-31 23:31:34", "Over Australia, the third stage fires again for six minutes, and Apollo 14 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1971-02-04 06:59:43", "Behind the Moon, the engine fires for six minutes, and Kitty Hawk and Antares are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "1971-02-04 11:13:55", "With Antares still docked, Kitty Hawk lowers both craft's orbit, to save the lander's fuel for the landing.",
                SeparationSlow, "the burn", "301"),
            Antares(Event("Antares separates", "1971-02-05 04:50:44", "Antares, with Alan Shepard and Edgar Mitchell, separates from Kitty Hawk, where Stuart Roosa stays in orbit.",
                SeparationSlow, "the separation", "301")),
            Antares(Event("The way down", "1971-02-05 09:05:29", "Antares fires its engine to brake, and comes down over 13 minutes.",
                EntrySlow, "the way down", "301")),
            Antares(Event("Landing", "1971-02-05 09:18:11.3", "Antares lands at Fra Mauro, in the highlands that Apollo 13 had been sent to.",
                LandingSlow, "the landing", "301")),
            AscentStage(Event("Lift-off", "1971-02-06 18:48:42", "After 33 hours on the Moon, Antares's ascent stage lifts off. Its descent stage stays at Fra Mauro.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "1971-02-06 20:35:53", "Antares's ascent stage docks with Kitty Hawk, less than two hours after the lift-off.",
                SeparationSlow, "the docking", "301"),
            AscentStage(Event("Impact on the Moon", "1971-02-07 00:45:24", "Sent down on purpose, the empty ascent stage strikes the Moon 67 km from Fra Mauro, for the seismometers left there.",
                SeparationSlow, "the impact", "301")),
            Event("Toward home", "1971-02-07 01:39:04", "After 34 orbits, the engine fires for two and a half minutes, and Apollo 14 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1971-02-09 20:50:47", "Kitty Hawk meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1971-02-09 21:05:00", "Kitty Hawk splashes down by parachute in the Pacific, near the USS New Orleans.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "shepard roosa mitchell fra mauro kitty hawk antares crew", Source = ApolloSource, EndUtc = ApolloFourteenEnd,
              Craft = [
                  new MissionCraft("csm", "Kitty Hawk", -914) { Landing = LandingSites.ApolloFourteenHome, Source = ApolloSource, EndUtc = ApolloFourteenEnd, AccuracyOf = ApolloAccuracy("Apollo 14"),
                      EndNote = "The crew of Kitty Hawk were picked up by the USS New Orleans. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Antares", -914500) { CarriedById = "csm", Landing = LandingSites.Antares, Source = ApolloSource, EndUtc = ApolloFourteenEnd,
                      AccuracyOf = ApolloAccuracy("Apollo 14") },
                  new MissionCraft("ascent", "Ascent stage", -914510) { InSentence = "Antares's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloFourteenAscentEnd, AccuracyOf = ApolloAccuracy("Apollo 14"),
                      EndNote = "Antares's ascent stage struck the Moon at 00:45 UTC on February 7, 1971, 67 km from Fra Mauro." },
              ] },

        // Apollo 15. Every time is the report's from range zero, 13:34:00 UTC; every fact is listed in APOLLO15-CREDITS.md under "Event sources".
        new Mission("apollo15", "Apollo 15", MoonGroup, "NASA", Utc("1971-07-26 13:34:00"), -915, Array.AsReadOnly(new[]
        {
            FromThePad("1971-07-26 13:34:01", "A Saturn V lifted off from Florida at 13:34 UTC with David Scott, Alfred Worden and James Irwin, and the first car for the Moon."),
            Event("Toward the Moon", "1971-07-26 16:24:03", "Over the Pacific, the third stage fires again for six minutes, and Apollo 15 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1971-07-29 20:05:47", "Behind the Moon, the engine fires for six and a half minutes, and Endeavour and Falcon are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "1971-07-30 00:13:49", "With Falcon still docked, Endeavour lowers both craft's orbit to 18 km at its lowest, to save the lander's fuel.",
                SeparationSlow, "the burn", "301"),
            Event("Tracked", "1971-07-30 01:00", "For most of the next two days the path is Endeavour as tracked from Earth, drawn solid, not worked out from the report's table.",
                SmallOrbitSlow, "the tracked days", "301"),
            Falcon(Event("Falcon separates", "1971-07-30 18:13:16.5", "Falcon, with David Scott and James Irwin, separates from Endeavour, where Alfred Worden stays in orbit.",
                SeparationSlow, "the separation", "301")),
            Falcon(Event("The way down", "1971-07-30 22:04:09", "Falcon fires its engine to brake, and comes down over 12 minutes, more steeply than the landings before it.",
                EntrySlow, "the way down", "301")),
            Falcon(Event("Landing", "1971-07-30 22:16:29", "Falcon lands at Hadley Rille, below the Apennine mountains. Scott and Irwin will drive the first car on the Moon.",
                LandingSlow, "the landing", "301")),
            AscentStage(Event("Lift-off", "1971-08-02 17:11:23.3", "After 67 hours on the Moon, Falcon's ascent stage lifts off. Its descent stage and the car stay at Hadley.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "1971-08-02 19:10:26", "Falcon's ascent stage docks with Endeavour, two hours after the lift-off.",
                SeparationSlow, "the docking", "301"),
            AscentStage(Event("Impact on the Moon", "1971-08-03 03:03:36", "Sent down on purpose, the empty ascent stage strikes the Moon 91 km from Hadley, for the seismometers left there.",
                SeparationSlow, "the impact", "301")),
            Event("A small satellite", "1971-08-04 20:13:29", "Endeavour sets free a small satellite, which stays in orbit to measure the Moon's gravity and the particles around it.",
                SeparationSlow, "the satellite", "301"),
            Event("Toward home", "1971-08-04 21:22:46", "After 74 orbits, the engine fires for over two minutes, and Apollo 15 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1971-08-07 20:32:55", "Endeavour meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1971-08-07 20:45:53", "Endeavour splashes down by parachute north of Hawaii, near the USS Okinawa.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "scott worden irwin hadley rille apennine endeavour falcon rover crew", Source = ApolloSource, EndUtc = ApolloFifteenEnd,
              Craft = [
                  new MissionCraft("csm", "Endeavour", -915) { Landing = LandingSites.ApolloFifteenHome, Source = ApolloSource, EndUtc = ApolloFifteenEnd, AccuracyOf = ApolloFifteenAccuracy,
                      EndNote = "The crew of Endeavour were picked up by the USS Okinawa. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Falcon", -915500) { CarriedById = "csm", Landing = LandingSites.Falcon, Source = ApolloSource, EndUtc = ApolloFifteenEnd,
                      AccuracyOf = ApolloAccuracy("Apollo 15") },
                  new MissionCraft("ascent", "Ascent stage", -915510) { InSentence = "Falcon's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloFifteenAscentEnd, AccuracyOf = ApolloAccuracy("Apollo 15"),
                      EndNote = "Falcon's ascent stage struck the Moon at 03:03 UTC on August 3, 1971, 91 km west of Hadley." },
              ] },

        // Apollo 16. Every time is the report's (MSC-07230) from range zero, 17:54:00 UTC; every fact is listed in APOLLO16-CREDITS.md under "Event sources".
        new Mission("apollo16", "Apollo 16", MoonGroup, "NASA", Utc("1972-04-16 17:54:00"), -916, Array.AsReadOnly(new[]
        {
            FromThePad("1972-04-16 17:54:01", "A Saturn V lifted off from Florida at 17:54 UTC with John Young, Ken Mattingly and Charles Duke, bound for the Moon's highlands."),
            Event("Toward the Moon", "1972-04-16 20:27:37", "Over Australia, the third stage fires again for six minutes, and Apollo 16 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1972-04-19 20:22:28", "Behind the Moon, the engine fires for six minutes, and Casper and Orion are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "1972-04-20 00:27:45", "With Orion still docked, Casper lowers both craft's orbit to 20 km at its lowest, to save the lander's fuel.",
                SeparationSlow, "the burn", "301"),
            Orion(Event("Orion separates", "1972-04-20 18:07:31.5", "Orion, with John Young and Charles Duke, separates from Casper, where Ken Mattingly stays in orbit.",
                SeparationSlow, "the separation", "301")),
            Event("A late burn", "1972-04-21 01:15:43", "Casper fires its engine at last. A fault in the engine's steering had held up the landing for nearly six hours.",
                SeparationSlow, "the burn", "301"),
            Orion(Event("The way down", "1972-04-21 02:11:25", "Orion fires its engine to brake, and comes down over 12 minutes.",
                EntrySlow, "the way down", "301")),
            Orion(Event("Landing", "1972-04-21 02:23:35", "Orion lands in the Descartes highlands, nearly six hours later than planned.",
                LandingSlow, "the landing", "301")),
            AscentStage(Event("Lift-off", "1972-04-24 01:25:48.1", "After 71 hours on the Moon, Orion's ascent stage lifts off. Its descent stage stays at Descartes.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "1972-04-24 03:35:18", "Orion's ascent stage docks with Casper, two hours after the lift-off.",
                SeparationSlow, "the docking", "301"),
            Event("A small satellite", "1972-04-24 21:56:09", "Casper sets free a small satellite to measure the Moon's gravity and the particles around it.",
                SeparationSlow, "the satellite", "301"),
            Event("Toward home", "1972-04-25 02:15:33", "After 64 orbits, the engine fires for nearly three minutes, and Apollo 16 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1972-04-27 19:31:31", "Casper meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1972-04-27 19:45:05", "Casper splashes down by parachute in the Pacific, near the USS Ticonderoga.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "young mattingly duke descartes casper orion rover crew", Source = ApolloSource, EndUtc = ApolloSixteenEnd,
              Craft = [
                  new MissionCraft("csm", "Casper", -916) { Landing = LandingSites.ApolloSixteenHome, Source = ApolloSource, EndUtc = ApolloSixteenEnd, AccuracyOf = ApolloAccuracy("Apollo 16"),
                      EndNote = "The crew of Casper were picked up by the USS Ticonderoga. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Orion", -916500) { CarriedById = "csm", Landing = LandingSites.Orion, Source = ApolloSource, EndUtc = ApolloSixteenEnd,
                      AccuracyOf = ApolloAccuracy("Apollo 16") },
                  new MissionCraft("ascent", "Ascent stage", -916510) { InSentence = "Orion's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloSixteenAscentEnd, AccuracyOf = ApolloAccuracy("Apollo 16"),
                      EndNote = "Orion's ascent stage was cast off at 20:54 UTC on April 24, 1972. It could not be steered, and stayed in lunar orbit for about a year." },
              ] },

        // Apollo 17. Every time is the report's (JSC-07904) from range zero, 05:33:00 UTC; every fact is listed in APOLLO17-CREDITS.md under "Event sources".
        new Mission("apollo17", "Apollo 17", MoonGroup, "NASA", Utc("1972-12-07 05:33:00"), -917, Array.AsReadOnly(new[]
        {
            FromThePad("1972-12-07 05:33:01", "A Saturn V lifted off from Florida at night, at 05:33 UTC, with Eugene Cernan, Ronald Evans and Harrison Schmitt: the last Apollo to the Moon."),
            Event("Toward the Moon", "1972-12-07 08:45:37", "Over the Caribbean Sea, the third stage fires again for six minutes, and Apollo 17 leaves Earth's orbit for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "1972-12-10 19:47:23", "Behind the Moon, the engine fires for six and a half minutes, and America and Challenger are caught by the Moon.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "1972-12-11 00:04:37", "With Challenger still docked, America lowers both craft's orbit to 27 km at its lowest, to save the lander's fuel.",
                SeparationSlow, "the burn", "301"),
            Challenger(Event("Challenger separates", "1972-12-11 17:20:56.5", "Challenger, with Eugene Cernan and Harrison Schmitt, separates from America, where Ronald Evans stays in orbit.",
                SeparationSlow, "the separation", "301")),
            Challenger(Event("The way down", "1972-12-11 19:42:53", "Challenger fires its engine to brake, and comes down over 12 minutes into the valley of Taurus-Littrow.",
                EntrySlow, "the way down", "301")),
            Challenger(Event("Landing", "1972-12-11 19:54:57", "Challenger lands in the valley of Taurus-Littrow. Schmitt, a geologist, is the first scientist on the Moon.",
                LandingSlow, "the landing", "301")),
            AscentStage(Event("Lift-off", "1972-12-14 22:54:37.1", "After 75 hours on the Moon, Challenger's ascent stage lifts off. Its descent stage stays at Taurus-Littrow.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "1972-12-15 01:10:15", "Challenger's ascent stage docks with America, two hours after the lift-off.",
                SeparationSlow, "the docking", "301"),
            AscentStage(Event("Impact on the Moon", "1972-12-15 06:50:20", "Sent down on purpose, the empty ascent stage strikes the Moon 10 km away, for the instruments left there.",
                SeparationSlow, "the impact", "301")),
            Event("Toward home", "1972-12-16 23:35:09", "After 75 orbits, the engine fires for nearly two and a half minutes, and Apollo 17 heads home.",
                MoonSlow, "the Moon", "301"),
            Event("Into the air", "1972-12-19 19:11:38", "America meets Earth's air at 11 km/s, and the air slows it down.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "1972-12-19 19:24:59", "America splashes down by parachute in the Pacific, near the USS Ticonderoga.",
                LandingSlow, "the splashdown", "399"),
        })) { SearchWords = "cernan evans schmitt taurus littrow america challenger rover crew last", Source = ApolloSource, EndUtc = ApolloSeventeenEnd,
              Craft = [
                  new MissionCraft("csm", "America", -917) { Landing = LandingSites.ApolloSeventeenHome, Source = ApolloSource, EndUtc = ApolloSeventeenEnd, AccuracyOf = ApolloAccuracy("Apollo 17"),
                      EndNote = "The crew of America were picked up by the USS Ticonderoga. The clock stops here, a day after the splashdown." },
                  new MissionCraft("lm", "Challenger", -917500) { CarriedById = "csm", Landing = LandingSites.Challenger, Source = ApolloSource, EndUtc = ApolloSeventeenEnd,
                      AccuracyOf = ApolloAccuracy("Apollo 17") },
                  new MissionCraft("ascent", "Ascent stage", -917510) { InSentence = "Challenger's ascent stage", InTimeline = "Ascent stage", CarriedById = "lm", DocksWithId = "csm",
                      Source = ApolloSource, EndUtc = ApolloSeventeenAscentEnd, AccuracyOf = ApolloAccuracy("Apollo 17"),
                      EndNote = "Challenger's ascent stage struck the Moon at 06:50 UTC on December 15, 1972, about 10 km from the landing site." },
              ] },

        // GRAIL. Every date and fact is from a page that was read, or from the path's own burns, listed in GRAIL-CREDITS.md under "Event sources".
        new Mission("grail", "GRAIL", MoonGroup, "NASA", Utc("2011-09-10 13:08:52"), -177, Array.AsReadOnly(new[]
        {
            Launch("2011-09-10 14:29", "A Delta II lifted off at 13:08 UTC with the twin craft Ebb and Flow. They go to the Moon the long way, past a point 1.5 million km out."),
            Event("Into orbit", "2011-12-31 21:22", "Ebb comes in under the Moon's south pole, fires its engine, and goes into an orbit of about 11.4 hours.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("Both in orbit", "2012-01-01 22:02", "Flow goes into orbit too, 25 hours later. Lowered to about 50 km, one behind the other, the two map the Moon's gravity.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("The end", "2012-12-17 22:28:47", "Out of fuel, Ebb is flown into a mountain near the Moon's north pole, and Flow 29 seconds later.",
                EndSlow, "the end", "301"),
        })) { SearchWords = "gravity ebb flow twins moonkam", Source = GrailSource, EndUtc = FlowEnd,
              Craft = [
                  new MissionCraft("ebb", "Ebb", -177) { Source = GrailSource, EndUtc = EbbEnd, AccuracyOf = GrailAccuracy,
                      EndNote = "Ebb was flown into a mountain near the Moon's north pole on December 17, 2012, as planned, at the end of the mission." },
                  new MissionCraft("flow", "Flow", -181) { Source = GrailSource, EndUtc = FlowEnd, AccuracyOf = GrailAccuracy,
                      EndNote = "Flow was flown into the same mountain 29 seconds after Ebb, on December 17, 2012." },
              ] },

        // Chang'e 3. Every time and figure is listed with its page in CHANGE3-CREDITS.md; Beijing time is eight hours ahead of UTC.
        new Mission("change3", "Chang'e 3", MoonGroup, "China (CNSA)", Utc("2013-12-01 17:30"), -33000, Array.AsReadOnly(new[]
        {
            FromThePad("2013-12-01 17:30:01", "A Long March 3B lifted off from Xichang, China, at 17:30 UTC with Chang'e 3, named after the goddess of the Moon."),
            Event("Into orbit", "2013-12-06 09:47", "Chang'e 3 fires its engine for six minutes and is caught by the Moon, into a nearly round orbit about 100 km up.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "2013-12-10 13:20", "Over the far side, a small burn brings the lowest point of the orbit down to about 15 km.",
                SeparationSlow, "the burn", "301"),
            Event("The way down", "2013-12-14 12:59:52", "About 15 km up, Chang'e 3 fires its engine to brake, and comes down over 11 minutes, choosing a clear spot by itself.",
                EntrySlow, "the way down", "301"),
            Event("Landing", "2013-12-14 13:11:17", "Chang'e 3 lands in the Sea of Rains. It is China's first landing on the Moon, and the first soft landing there since 1976.",
                LandingSlow, "the landing", "301"),
            Event("Yutu drives off", "2013-12-14 20:35", "The rover Yutu, the Jade Rabbit, rolls down onto the Moon. Its drive is not drawn.",
                SeparationSlow, "the rover", "301"),
        })) { SearchWords = "change 3 china cnsa lander rover yutu jade rabbit mare imbrium", Source = ChangeSource, EndUtc = ChangeThreeEnd, Craft = [
                  new MissionCraft("change3", "Chang'e 3", -33000) { Landing = LandingSites.ChangeThree, Source = ChangeSource, EndUtc = ChangeThreeEnd, AccuracyOf = ChangeAccuracy("Chang'e 3"),
                      EndNote = "Chang'e 3 stays in the Sea of Rains. The clock stops here, a day after the landing." },
              ] },

        // Chang'e 4. Every time and figure is listed with its page in CHANGE4-CREDITS.md; Beijing time is eight hours ahead of UTC.
        new Mission("change4", "Chang'e 4", MoonGroup, "China (CNSA)", Utc("2018-12-07 18:23"), -34000, Array.AsReadOnly(new[]
        {
            FromThePad("2018-12-07 18:23:01", "A Long March 3B lifted off from Xichang, China, at 18:23 UTC with Chang'e 4, bound for the side of the Moon that never faces Earth."),
            Event("Into orbit", "2018-12-12 08:39", "About 130 km above the Moon, Chang'e 4 fires its engine for six minutes and is caught, into an orbit about 100 km up.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "2018-12-30 00:53", "After 18 days in orbit, Chang'e 4 brings the lowest point of its orbit down to about 15 km, over the far side.",
                SeparationSlow, "the burn", "301"),
            Event("The way down", "2019-01-03 02:14:35", "Behind the Moon, Chang'e 4 fires its engine to brake. The relay craft Queqiao passes its signals on to Earth.",
                EntrySlow, "the way down", "301"),
            Event("Landing", "2019-01-03 02:26", "Chang'e 4 lands in the crater Von Kármán. It is the first landing ever on the far side of the Moon.",
                LandingSlow, "the landing", "301"),
            Event("Yutu-2 drives off", "2019-01-03 14:22", "The rover Yutu-2 rolls down onto the far side of the Moon. Its drive is not drawn.",
                SeparationSlow, "the rover", "301"),
        })) { SearchWords = "change 4 china cnsa lander rover yutu jade rabbit far side von karman queqiao south pole-aitken", Source = ChangeSource, EndUtc = ChangeFourEnd, Craft = [
                  new MissionCraft("change4", "Chang'e 4", -34000) { Landing = LandingSites.ChangeFour, Source = ChangeSource, EndUtc = ChangeFourEnd, AccuracyOf = ChangeAccuracy("Chang'e 4"),
                      EndNote = "Chang'e 4 stays in Von Kármán. The clock stops here, a day after the landing." },
              ] },

        // Chang'e 5. Every time and figure is listed with its page in CHANGE5-CREDITS.md; Beijing time is eight hours ahead of UTC.
        new Mission("change5", "Chang'e 5", MoonGroup, "China (CNSA)", Utc("2020-11-23 20:30:12"), -35000, Array.AsReadOnly(new[]
        {
            FromThePad("2020-11-23 20:30:13", "A Long March 5 lifted off from Wenchang, on the island of Hainan, at 20:30 UTC with Chang'e 5, to bring back pieces of the Moon."),
            Event("Into orbit", "2020-11-28 12:58", "About 400 km above the Moon, Chang'e 5 fires its engine for 17 minutes and is caught, into a long orbit of eight hours.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("A lower orbit", "2020-11-29 12:23", "At the low point of its third long orbit, Chang'e 5 brakes again, into a round orbit about 200 km up.",
                SeparationSlow, "the burn", "301"),
            ChangeLander(Event("The lander separates", "2020-11-29 20:40", "The lander, with the ascent stage on top, separates from the orbiter, which carries the return capsule.",
                SeparationSlow, "the separation", "301")),
            ChangeLander(Event("The way down", "2020-12-01 14:57", "About 18 km up, the lander fires its engine to brake, and comes down over 14 minutes.",
                EntrySlow, "the way down", "301")),
            ChangeLander(Event("Landing", "2020-12-01 15:11:21", "The lander comes down in the Ocean of Storms, near Mons Rümker. It will drill and scoop up samples for 19 hours.",
                LandingSlow, "the landing", "301")),
            AscentStage(Event("Lift-off", "2020-12-03 15:10:21", "The ascent stage lifts off with the samples. It is China's first lift-off from another world.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "2020-12-05 21:42", "The orbiter reaches the ascent stage and docks with it, the first docking at the Moon with nobody aboard, and takes over the samples.",
                SeparationSlow, "the docking", "301"),
            AscentStage(Event("Impact on the Moon", "2020-12-07 23:29:59", "Its work done, the empty ascent stage is sent down to strike the Moon, so that it does not stay in orbit as litter.",
                SeparationSlow, "the impact", "301")),
            Event("Toward home", "2020-12-13 01:51", "A day after a first burn, the orbiter fires its engines for 22 minutes more, and leaves the Moon for Earth.",
                MoonSlow, "the Moon", "301"),
            Event("The capsule is let go", "2020-12-16 17:13:16", "The orbiter lets go of the capsule, about 5,000 km above Earth, and turns aside to miss Earth. The view stays with the capsule.",
                ReleaseSlow, "the release", "399"),
            Event("Into the air", "2020-12-16 17:33", "The capsule meets the air at about 11 km/s, skips off it once like a stone on water, and then falls in for good.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "2020-12-16 17:59", "The capsule lands by night in Siziwang Banner, Inner Mongolia, with 1,731 grams of the Moon, the first brought to Earth since 1976.",
                PlanetSlow, "the return", "399"),
        })) { SearchWords = "change 5 china cnsa sample return lander ascender orbiter capsule rumker oceanus procellarum", Source = ChangeSource, EndUtc = ChangeFiveEnd, Craft = [
                  new MissionCraft("main", "Chang'e 5", -35000) { Landing = LandingSites.ChangeFiveCapsule, Source = ChangeSource, EndUtc = ChangeFiveEnd, AccuracyOf = ChangeAccuracy("Chang'e 5"),
                      EndNote = "The capsule was flown to Beijing and opened there. The clock stops here, a day after the landing." },
                  new MissionCraft("lander", "Lander", -35001) { InSentence = "Chang'e 5's lander", CarriedById = "main", Landing = LandingSites.ChangeFive, Source = ChangeSource, EndUtc = ChangeFiveEnd,
                      AccuracyOf = ChangeAccuracy("Chang'e 5") },
                  new MissionCraft("ascent", "Ascent stage", -35002) { InSentence = "Chang'e 5's ascent stage", InTimeline = "Ascent stage", CarriedById = "lander", DocksWithId = "main",
                      Source = ChangeSource, EndUtc = ChangeFiveAscentEnd, AccuracyOf = ChangeAccuracy("Chang'e 5"),
                      EndNote = "Chang'e 5's ascent stage struck the Moon at about 23:30 UTC on December 7, 2020, near 30 degrees south, 0 degrees east." },
              ] },

        // Artemis I. Every date and fact is from a page that was read, listed in ARTEMIS1-CREDITS.md under "Event sources". A pass of the Moon is at the second of the
        // path's least distance from it, and its height is the path's (tests work them out again).
        new Mission("artemis1", "Artemis I", MoonGroup, "NASA", Utc("2022-11-16 06:47:44"), -1023, Array.AsReadOnly(new[]
        {
            Launch("2022-11-16 08:46", "NASA's SLS rocket lifted off at 06:47 UTC with Orion, and no crew. The path starts two hours later, after the burn toward the Moon."),
            Event("Past the Moon", "2022-11-21 12:57:37", "Orion fires its engine and swings past the Moon about 130 km up, on its way into a wide orbit around it.",
                MoonPassSlow, "the Moon", "301"),
            Event("Farthest from Earth", "2022-11-28 21:06:21", "In its wide orbit around the Moon, Orion is about 432,000 km from Earth's surface: farther than any craft built for people had gone.",
                DaySlow, "the farthest point", null),
            Event("Past the Moon again", "2022-12-05 16:43:57", "Orion swings past the Moon again, about 130 km up, and fires its engine for home.",
                MoonPassSlow, "the Moon", "301"),
            Event("Home", "2022-12-11 17:17:50", "Orion meets Earth's air and splashes down at 17:40 UTC in the Pacific, off Baja California. The path ends here, 360 km up.",
                PlanetSlow, "the return", "399"),
        })) { SearchWords = "orion sls moon", Source = ArtemisOneSource, EndUtc = ArtemisOneEnd,
              Craft = [
                  new MissionCraft("artemis1", "Artemis I", -1023) { Source = ArtemisOneSource, EndUtc = ArtemisOneEnd,
                      EndNote = "Orion splashed down in the Pacific, off Baja California, at 17:40 UTC on December 11, 2022. The path ends 23 minutes before, 360 km up.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "NASA's navigation team's path, as flown, fitted to the tracking. It is shown to within 1 km.",
                          [PathLabel.Calculated] = "Two of the navigation team's solutions meet here, 5 to 230 km apart. The path is worked out by gravity from the good places before and after.",
                      } },
              ] },

        // Chandrayaan-3. Every date and fact is from a page that was read, or from the path's own burns, listed in CHANDRAYAAN3-CREDITS.md under "Event sources".
        new Mission("chandrayaan3", "Chandrayaan-3", MoonGroup, "India (ISRO)", Utc("2023-07-14 09:05"), -158, Array.AsReadOnly(new[]
        {
            Launch("2023-07-14 09:25", "Chandrayaan-3 lifted off from Sriharikota, India, at 09:05 UTC: the lander Vikram, with a rover, on a propulsion module."),
            Event("Toward the Moon", "2023-07-31 18:43", "After five burns that raise its orbit around Earth, Chandrayaan-3 fires its engine toward the Moon.",
                DaySlow, "the burn", "399"),
            Event("Into orbit", "2023-08-05 13:57", "Chandrayaan-3 brakes for half an hour and is caught by the Moon, into a long orbit around it.",
                SmallOrbitSlow, "the Moon", "301"),
            Event("The two part", "2023-08-17 07:10", "Vikram, with Pragyan inside, parts from the propulsion module about 160 km above the Moon.",
                SeparationSlow, "the separation", "301"),
            Event("The way down", "2023-08-23 12:13:51", "About 30 km up, Vikram fires its engines to brake, and comes down over 19 minutes.",
                EntrySlow, "the way down", "301"),
            Event("Landing", "2023-08-23 12:33:16", "Vikram lands near the Moon's south pole, farther south than any craft before, at a place India named Shiv Shakti Point.",
                LandingSlow, "the landing", "301"),
            Module(Event("Toward Earth", "2023-10-13 04:13:37", "With fuel to spare, the propulsion module leaves its orbit, to watch Earth from afar with its instrument SHAPE.",
                DaySlow, "the burn", "301")),
            Module(Event("Leaves the Moon", "2023-11-10 06:57:50", "After four passes of the Moon, the propulsion module leaves its pull for an orbit around Earth.",
                EndSlow, "the end", "301")),
        })) { SearchWords = "india isro vikram pragyan rover lander south pole shiv shakti propulsion", Source = ChandrayaanSource, EndUtc = ChandrayaanEnd,
              Craft = [
                  new MissionCraft("vikram", "Vikram", -158) { Source = ChandrayaanSource, EndUtc = ChandrayaanEnd, Landing = LandingSites.Vikram, AccuracyOf = ChandrayaanAccuracy,
                      EndNote = "Vikram and Pragyan worked through one lunar day, as planned, and their instruments met all of the mission's aims (ISRO)." },
                  new MissionCraft("module", "Module", -169) { InSentence = "The propulsion module", InTimeline = "Module", CarriedById = "vikram", Source = ChandrayaanSource, EndUtc = ChandrayaanEnd, AccuracyOf = ChandrayaanAccuracy,
                      EndNote = "The propulsion module left the Moon's pull on November 10, 2023, for an orbit around Earth. Its path ends there." },
              ] },

        // Chang'e 6. Every time and figure is listed with its page in CHANGE6-CREDITS.md; Beijing time is eight hours ahead of UTC. When it braked into its lower orbits was not published,
        // so those burns are drawn, at times of our own, and are no events.
        new Mission("change6", "Chang'e 6", MoonGroup, "China (CNSA)", Utc("2024-05-03 09:27:29"), -36000, Array.AsReadOnly(new[]
        {
            FromThePad("2024-05-03 09:27:30", "A Long March 5 lifted off from Wenchang at 09:27 UTC with Chang'e 6, to fetch the first samples from the Moon's far side."),
            Event("Into orbit", "2024-05-08 02:12", "Chang'e 6 ends its first braking burn, caught by the Moon in a long orbit of 12 hours, against the Moon's own turn.",
                SmallOrbitSlow, "the Moon", "301"),
            ChangeLander(Event("The lander separates", "2024-05-30 08:38:01", "The lander, with the ascent stage on top, separates from the orbiter, which carries the return capsule.",
                SeparationSlow, "the separation", "301")),
            ChangeLander(Event("The way down", "2024-06-01 22:09", "Low over the far side, the lander fires its engine to brake and come down. The relay satellite Queqiao-2 passes on its signals.",
                EntrySlow, "the way down", "301")),
            ChangeLander(Event("Landing", "2024-06-01 22:23:16", "The lander comes down in the south of the Apollo basin, on the far side. For two days it drills and scoops up samples.",
                LandingSlow, "the landing", "301")),
            AscentStage(Event("Lift-off", "2024-06-03 23:38:11", "The ascent stage lifts off with the samples: the first lift-off ever from the far side of the Moon.",
                SeparationSlow, "the lift-off", "301")),
            Event("Docking", "2024-06-06 06:47:59", "The orbiter reaches the ascent stage and docks with it. Half an hour later the samples are in the return capsule.",
                SeparationSlow, "the docking", "301"),
            Event("Toward home", "2024-06-20 16:00", "After 13 days of waiting in orbit for the right moment, the orbiter fires its engines a second time, and leaves the Moon for Earth.",
                MoonSlow, "the Moon", "301"),
            Event("The capsule is let go", "2024-06-25 05:21", "The orbiter lets go of the capsule, about 5,000 km above the South Atlantic. The view stays with the capsule.",
                ReleaseSlow, "the release", "399"),
            Event("Into the air", "2024-06-25 05:41", "The capsule meets the air at about 11 km/s, skips off it once like a stone on water, and then falls in for good.",
                EntrySlow, "entry into the atmosphere", "399"),
            Event("Home", "2024-06-25 06:07", "The capsule lands in Siziwang Banner, Inner Mongolia, with 1,935 grams of the Moon's far side, the first ever brought to Earth.",
                PlanetSlow, "the return", "399"),
        })) { SearchWords = "change 6 china cnsa sample return lander ascender orbiter capsule far side apollo basin south pole-aitken queqiao", Source = ChangeSource, EndUtc = ChangeSixEnd, Craft = [
                  new MissionCraft("main", "Chang'e 6", -36000) { Landing = LandingSites.ChangeSixCapsule, Source = ChangeSource, EndUtc = ChangeSixEnd, AccuracyOf = ChangeAccuracy("Chang'e 6"),
                      EndNote = "The capsule was flown to Beijing and opened there. The clock stops here, a day after the landing." },
                  new MissionCraft("lander", "Lander", -36001) { InSentence = "Chang'e 6's lander", CarriedById = "main", Landing = LandingSites.ChangeSix, Source = ChangeSource, EndUtc = ChangeSixEnd,
                      AccuracyOf = ChangeAccuracy("Chang'e 6") },
                  new MissionCraft("ascent", "Ascent stage", -36002) { InSentence = "Chang'e 6's ascent stage", InTimeline = "Ascent stage", CarriedById = "lander", DocksWithId = "main",
                      Source = ChangeSource, EndUtc = ChangeSixAscentEnd, AccuracyOf = ChangeAccuracy("Chang'e 6"),
                      EndNote = "The plan was to let the ascent stage go and bring it down on the Moon. When and where was not published, so its path ends at the docking." },
              ] },

        // Artemis II. Every date and fact is from a page that was read, listed in ARTEMIS2-CREDITS.md under "Event sources". The far side is at the second of the path's
        // least distance from the Moon, and its distances are the path's (tests work them out again).
        new Mission("artemis2", "Artemis II", MoonGroup, "NASA", Utc("2026-04-01 22:35:12"), -1024, Array.AsReadOnly(new[]
        {
            Launch("2026-04-02 01:59", "Artemis II lifted off at 22:35 UTC on April 1 with Reid Wiseman, Victor Glover, Christina Koch and Jeremy Hansen."),
            Event("Toward the Moon", "2026-04-02 23:51:30", "Orion fires its engine for six minutes, and the four leave Earth for the Moon.",
                DaySlow, "the burn", "399"),
            Event("Around the far side", "2026-04-06 23:00:46", "Orion swings around the far side, 8,280 km from the Moon's center and about 413,000 km from Earth's, and heads home.",
                MoonPassSlow, "the Moon", "301"),
            Event("Home", "2026-04-10 23:48:50", "Orion meets the air at 23:53 UTC and splashes down off San Diego at 00:07 UTC. The path ends here.",
                PlanetSlow, "the return", "399"),
        })) { SearchWords = "orion integrity crew astronauts wiseman glover koch hansen canada sls moon", Source = ArtemisTwoSource, EndUtc = ArtemisTwoEnd,
              Craft = [
                  new MissionCraft("artemis2", "Artemis II", -1024) { Source = ArtemisTwoSource, EndUtc = ArtemisTwoEnd,
                      EndNote = "Orion splashed down in the Pacific, off San Diego, at 00:07 UTC on April 11, 2026. The path ends minutes before it met the air.",
                      AccuracyOf = new Dictionary<PathLabel, string>
                      {
                          [PathLabel.Tracked] = "NASA's and JPL's navigation, fitted to the tracking. It is shown to within 1 km.",
                          [PathLabel.Calculated] = "The navigation solutions do not agree here, by up to 90 km, or one leaves out the crew's hand flying. The path is worked out by gravity from the good places before and after.",
                          [PathLabel.Predicted] = "April 3 and 4: a forecast made without a burn, as two course corrections were canceled.",
                      } },
              ] },
    });

    /// <summary>
    /// The missions with this text in their name, group, operator, search words (rover, lander, helicopter), in the name or landing place of one of their
    /// craft (Huygens, Gale Crater, Adiri), or in the name of one of their events, ignoring case: "mars" finds the nine Mars missions and "china"
    /// Tianwen-1. All of them for no text.
    /// </summary>
    public static IReadOnlyList<Mission> Search(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();
        bool Has(string? name) => name is not null && name.Contains(text, StringComparison.OrdinalIgnoreCase);
        return All.Where(m => Has(m.Name) || Has(m.Group) || Has(m.Operator) || Has(m.SearchWords)
                              || m.Craft.Any(c => Has(c.Name) || Has(c.Landing?.Place)) || m.Events.Any(e => Has(e.Name))).ToArray();
    }

    /// <summary>
    /// A Pioneer's own sentences. The old files' pieces do not meet, and the largest gap between two of them, which the tool closes, shows how far off they can
    /// be (PIONEER-CREDITS.md). After them the path is carried on.
    /// </summary>
    private static IReadOnlyDictionary<PathLabel, string> PioneerAccuracy(string gapKm, int heardUntil) => new Dictionary<PathLabel, string>
    {
        [PathLabel.OldArchive] = $"{PathLabel.OldArchive.Accuracy()} Where its pieces met, they were up to {gapKm} km apart.",
        [PathLabel.Predicted] = $"Carried on from 1990 by calculation. The craft was heard until {heardUntil}.",
    };

    private static MissionEvent Launch(string utc, string message) => Event("Launch", utc, message, LaunchSlow, "launch", "399");

    /// <summary>
    /// A launch whose path starts on the pad and goes round Earth, half a turn (Chang'e) or up to two (Apollo), before it leaves: time to see the climb. At the usual pace of a launch it would swing round Earth in a second, and
    /// the camera, which looks from the side that the craft leaves toward, would find it behind Earth.
    /// </summary>
    private static MissionEvent FromThePad(string utc, string message) => Event("Launch", utc, message, ClimbSlow, "launch", "399");

    private static MissionEvent ChangeLander(MissionEvent e) => e with { CraftId = "lander" };
    private static MissionEvent VikingLander(MissionEvent e) => e with { CraftId = "lander" };
    private static MissionEvent Balloon(MissionEvent e) => e with { CraftId = "balloon" };

    private static MissionEvent Planet(string name, string utc, string bodyId, string message) => Event(name, utc, message, PlanetSlow, name, bodyId);

    private static MissionEvent Moon(string name, string utc, string bodyId, string message) => Event(name, utc, message, MoonSlow, name, bodyId);

    /// <summary>The path is 125 km above the ground, going down: the top of the atmosphere.</summary>
    private static MissionEvent Entry(string utc, string message) =>
        Event("Entering the atmosphere", utc, message, EntrySlow, "entry into the atmosphere", null);

    /// <summary>The touchdown, at the published second.</summary>
    private static MissionEvent Landing(string utc, string message) => Event("Landing", utc, message, LandingSlow, "the landing", null);

    /// <summary>The last signal of a lander that lived for an hour or two (Venera), at the published time after its landing.</summary>
    private static MissionEvent LastSignal(string utc, string message) => Event("Last signal", utc, message, LandingSlow, "the last signal", null);

    private static MissionEvent OrbiterEnds(string utc, string message) => Event("The orbiter's last months", utc, message, DaySlow, "the end", "299");

    /// <summary>Something that happened after the landing, or between launch and entry. Only the day is known, so it is at noon.</summary>
    private static MissionEvent Later(string name, string utc, string slowedFor, string message) => Event(name, utc, message, OtherSlow, slowedFor, null);

    private static MissionEvent Other(string name, string utc, string slowedFor, string message) =>
        Event(name, utc, message, OtherSlow, slowedFor, null);

    /// <summary>An event of Huygens, not of the mission's main craft.</summary>
    private static MissionEvent Capsule(MissionEvent e) => e with { CraftId = "capsule" };
    private static MissionEvent Mascot(MissionEvent e) => e with { CraftId = "mascot" };
    private static MissionEvent Philae(MissionEvent e) => e with { CraftId = "philae" };
    private static MissionEvent Module(MissionEvent e) => e with { CraftId = "module" };
    private static MissionEvent Snoopy(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Eagle(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Intrepid(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Aquarius(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Antares(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Falcon(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Orion(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent Challenger(MissionEvent e) => e with { CraftId = "lm" };
    private static MissionEvent AscentStage(MissionEvent e) => e with { CraftId = "ascent" };
    private static MissionEvent Huygens(MissionEvent e) => e with { CraftId = "huygens" };

    /// <summary>An event of Galileo's probe.</summary>
    private static MissionEvent Probe(MissionEvent e) => e with { CraftId = "galileo-probe" };

    private static MissionEvent Event(string name, string utc, string message, TimeSpan slow, string slowedFor, string? bodyId) =>
        Event(name, Utc(utc), message, slow, slowedFor, bodyId);

    private static MissionEvent Event(string name, DateTime date, string message, TimeSpan slow, string slowedFor, string? bodyId)
    {
        return new MissionEvent(name, date.ToString("MMMM d, yyyy 'UTC'", CultureInfo.InvariantCulture), date, message, slow, slowedFor, bodyId);
    }

    private static DateTime Utc(string date) => DateTime.ParseExact(date, Formats, CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
