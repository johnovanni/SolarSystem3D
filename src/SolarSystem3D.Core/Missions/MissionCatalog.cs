using System.Globalization;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The missions the app knows. The Voyagers' dates are from NASA; the Mars missions' are from NASA, JPL, NASA's Planetary Data System, NSSDCA, a
/// Chinese news agency, Springer articles, Spaceflight Now, Universe Today and Wikipedia, each page opened and listed in the credits. The sources
/// are in Data/Embedded/Missions/CREDITS.md (the Voyagers) and MARS-CREDITS.md (the Mars missions, under "Event sources"). The heights in the Voyagers'
/// messages are above the flattened planet (<see cref="SurfaceHeight"/>), rounded to 1,000 km, or to 100 km below 100,000 km. Tests work them out again.
/// </summary>
public static class MissionCatalog
{
    /// <summary>The source of both Voyagers' paths, as the facts have always said it. Only these two use the sentence about inferred tracking at Jupiter.</summary>
    internal const string VoyagerSource = "NASA/JPL, Voyager path files (NAIF archive)";

    /// <summary>The source of Tianwen-1's path. Its calculated parts start from positions the probe radioed, so they have a sentence of their own.</summary>
    internal const string TianwenSource = "Volunteers' path in JPL Horizons; later parts calculated here; descent from China's published flight data";

    /// <summary>Around the launch, 6 hours either way: long enough to watch Earth fall away behind the craft.</summary>
    private static readonly TimeSpan LaunchSlow = TimeSpan.FromHours(6);

    private static readonly TimeSpan PlanetSlow = TimeSpan.FromDays(1.5), MoonSlow = TimeSpan.FromHours(3), OtherSlow = TimeSpan.FromDays(10);

    /// <summary>The descent is slow from five minutes before entry to five minutes after it, and around the touchdown for ten minutes either way.</summary>
    private static readonly TimeSpan EntrySlow = TimeSpan.FromMinutes(5), LandingSlow = TimeSpan.FromMinutes(10);

    /// <summary>Declared before <see cref="All"/>, which uses it as it is made.</summary>
    private static readonly string[] Formats = ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss.f"];

    private const string RoverDrives = "The rover's drives after the landing are not drawn.";

    public static IReadOnlyList<Mission> All { get; } = Array.AsReadOnly(new[]
    {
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

        // The Mars missions. Each path starts when the file does, and the first event is the first whole minute inside it (Pathfinder's path starts at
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
    });

    /// <summary>
    /// The missions with this text in their name, group, operator, landing place (Gale Crater) or search words (rover, lander, helicopter), or in the name of one of their events, ignoring case: "mars" finds the eight
    /// Mars missions and "china" Tianwen-1. All of them for no text.
    /// </summary>
    public static IReadOnlyList<Mission> Search(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();
        bool Has(string? name) => name is not null && name.Contains(text, StringComparison.OrdinalIgnoreCase);
        return All.Where(m => Has(m.Name) || Has(m.Group) || Has(m.Operator) || Has(m.SearchWords) || Has(m.Landing?.Place) || m.Events.Any(e => Has(e.Name))).ToArray();
    }

    private static MissionEvent Launch(string utc, string message) => Event("Launch", utc, message, LaunchSlow, "launch", "399");

    private static MissionEvent Planet(string name, string utc, string bodyId, string message) => Event(name, utc, message, PlanetSlow, name, bodyId);

    private static MissionEvent Moon(string name, string utc, string bodyId, string message) => Event(name, utc, message, MoonSlow, name, bodyId);

    /// <summary>The path is 125 km above the ground, going down: the top of the atmosphere.</summary>
    private static MissionEvent Entry(string utc, string message) =>
        Event("Entering the atmosphere", utc, message, EntrySlow, "entry into the atmosphere", null);

    /// <summary>The touchdown, at the published second.</summary>
    private static MissionEvent Landing(string utc, string message) => Event("Landing", utc, message, LandingSlow, "the landing", null);

    /// <summary>Something that happened after the landing, or between launch and entry. Only the day is known, so it is at noon.</summary>
    private static MissionEvent Later(string name, string utc, string slowedFor, string message) => Event(name, utc, message, OtherSlow, slowedFor, null);

    private static MissionEvent Other(string name, string utc, string slowedFor, string message) =>
        Event(name, utc, message, OtherSlow, slowedFor, null);

    private static MissionEvent Event(string name, string utc, string message, TimeSpan slow, string slowedFor, string? bodyId)
    {
        var date = Utc(utc);
        return new MissionEvent(name, date.ToString("MMMM d, yyyy 'UTC'", CultureInfo.InvariantCulture), date, message, slow, slowedFor, bodyId);
    }

    private static DateTime Utc(string date) => DateTime.ParseExact(date, Formats, CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
