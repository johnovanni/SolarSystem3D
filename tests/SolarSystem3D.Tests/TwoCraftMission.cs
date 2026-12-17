using System.Globalization;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

/// <summary>
/// A mission with two craft, Cassini and Huygens, for the tests of Core until the catalog has the real one (Task 3 of the plan). Only what the
/// states, positions, pace and facts need is filled in; the event texts are placeholders.
/// </summary>
internal static class TwoCraftMission
{
    /// <summary>Cassini's last signal, where its path ends (cassini-reference.json, "cassiniEndUtc").</summary>
    public static readonly DateTime CassiniEnd = Utc("2017-09-15 10:32:00");

    public const string EndNote = "It burned up in Saturn's atmosphere at 10:32 UTC on September 15, 2017.";

    public static MissionCraft Cassini { get; } = new("cassini", "Cassini", -82) { EndUtc = CassiniEnd, EndNote = EndNote, Source = "Test source" };

    public static MissionCraft Huygens { get; } = new("huygens", "Huygens", -150) { Landing = LandingSites.Huygens, CarriedById = "cassini", Source = "Test source" };

    public static Mission Mission { get; } = new("cassini-huygens-test", "Cassini–Huygens", "Outer planets", "NASA, ESA and ASI", Utc("1997-10-15 08:43"), -82,
    [
        Event("Launch", "1997-10-15 09:28", "399", null, TimeSpan.FromHours(6)),
        Event("Titan", "2004-10-26 15:30", "606", null, TimeSpan.FromHours(1)),
        Event("Separation", "2004-12-25 02:00", "699", "huygens", TimeSpan.FromHours(1)),
        Event("Entering the atmosphere", "2005-01-14 09:06", "606", "huygens", TimeSpan.FromMinutes(5)),
        new MissionEvent("Landing", "", LandingSites.Huygens.TouchdownUtc, "", TimeSpan.FromMinutes(10), "the landing", null) { CraftId = "huygens" },
        Event("Enceladus", "2005-07-14 19:55", "602", null, TimeSpan.FromHours(1)),
        Event("The end", "2017-09-15 10:31", "699", null, TimeSpan.FromMinutes(10)),
    ]) { Craft = [Cassini, Huygens], EndUtc = CassiniEnd };

    public static MissionEvent Named(string name) => Mission.Events.Single(e => e.Name == name);

    private static MissionEvent Event(string name, string utc, string? lookAt, string? craftId, TimeSpan slow) =>
        new(name, "", Utc(utc), "", slow, name, lookAt) { CraftId = craftId };

    public static DateTime Utc(string date) =>
        DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
