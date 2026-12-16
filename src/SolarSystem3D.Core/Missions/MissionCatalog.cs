using System.Globalization;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The missions the app knows. Dates are from NASA; the sources are in Data/Embedded/Missions/CREDITS.md. The heights in the messages are
/// above the flattened planet (<see cref="SurfaceHeight"/>), rounded to 1,000 km, or to 100 km below 100,000 km. Tests work them out again.
/// </summary>
public static class MissionCatalog
{
    private const string VoyagerSource = "NASA/JPL, Voyager path files (NAIF archive)";

    /// <summary>Around the launch, 6 hours either way: long enough to watch Earth fall away behind the craft.</summary>
    private static readonly TimeSpan LaunchSlow = TimeSpan.FromHours(6);

    private static readonly TimeSpan PlanetSlow = TimeSpan.FromDays(1.5), MoonSlow = TimeSpan.FromHours(3), OtherSlow = TimeSpan.FromDays(10);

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
    });

    /// <summary>The missions with this text in their name or in the name of one of their events, ignoring case. All of them for no text.</summary>
    public static IReadOnlyList<Mission> Search(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();
        bool Has(string name) => name.Contains(text, StringComparison.OrdinalIgnoreCase);
        return All.Where(m => Has(m.Name) || m.Events.Any(e => Has(e.Name))).ToArray();
    }

    private static MissionEvent Launch(string utc, string message) => Event("Launch", utc, message, LaunchSlow, "launch", "399");

    private static MissionEvent Planet(string name, string utc, string bodyId, string message) => Event(name, utc, message, PlanetSlow, name, bodyId);

    private static MissionEvent Moon(string name, string utc, string bodyId, string message) => Event(name, utc, message, MoonSlow, name, bodyId);

    private static MissionEvent Other(string name, string utc, string slowedFor, string message) =>
        Event(name, utc, message, OtherSlow, slowedFor, null);

    private static MissionEvent Event(string name, string utc, string message, TimeSpan slow, string slowedFor, string? bodyId)
    {
        var date = Utc(utc);
        return new MissionEvent(name, date.ToString("MMMM d, yyyy 'UTC'", CultureInfo.InvariantCulture), date, message, slow, slowedFor, bodyId);
    }

    private static DateTime Utc(string date) => DateTime.ParseExact(date, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
