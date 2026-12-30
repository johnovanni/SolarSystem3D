using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// "The flight path is changing due to the moon's gravity. Where is the moon? Why didn't it move into the frame?" (the owner, 2026-12-23, on Apollo 17 at 91,000 km from the Moon and Artemis II at 110,000 km.)
/// Riding along, Earth was kept behind the craft until 66,000 km from the Moon, so the Moon was behind the camera. From where the craft is nearer to the Moon than to Earth, it is the Moon that is watched, and the
/// path is seen from it.
/// </summary>
public class HalfwayToTheMoonTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private const string Earth = "399", Moon = "301";

    private static readonly SolarSystem3D.Core.SolarSystem Bodies =
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);

    private static DateTime Utc(string date) => DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static MissionSession Riding(Mission m, MissionCraft craft)
    {
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(default, true, false, "", null, null));
        session.Follow(craft.Id);
        return session;
    }

    [Theory]
    [InlineData("apollo17", "1972-12-09 20:16:10", Moon)] // the owner's two pictures
    [InlineData("artemis2", "2026-04-05 15:07:03", Moon)]
    [InlineData("apollo17", "1972-12-07 08:46:00", Earth)] // the burn for the Moon
    [InlineData("apollo17", "1972-12-08 06:00:00", Earth)] // not yet halfway
    [InlineData("apollo17", "1972-12-11 00:00:00", Moon)] // in orbit
    [InlineData("apollo17", "1972-12-18 12:00:00", Earth)] // on the way home, as before
    [InlineData("apollo8", "1968-12-22 14:30:00", Moon)] // past halfway, while the day of "Toward the Moon" still runs
    [InlineData("artemis1", "2022-11-28 21:06:00", Moon)] // in its high orbit of the Moon, farthest from Earth
    public void TheBodyToWatch(string id, string date, string expected)
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var session = Riding(m, m.Craft[0]);
        Assert.Equal(expected, session.BodyToWatch(Utc(date)));
    }

    /// <summary>Every craft that flies from Earth to the Moon: Earth is watched while it is nearer, then the Moon until the craft is there, with one change between them.</summary>
    [Fact]
    public void TheMoonIsWatchedFromWhereItIsNearer()
    {
        int ways = 0;
        foreach (var m in MissionCatalog.All)
            foreach (var craft in m.Craft.Where(c => PathData.Default.Contains(c.NaifId)))
            {
                var track = PathData.Default.Track(craft.NaifId);
                if (track.WholeFrameId != Earth || track.CenterIdAt(track.StartJd) != Earth) continue;
                var session = Riding(m, craft);
                double there = track.Stretches.First(s => s.CenterId == Moon).Start, from = Math.Max(track.StartJd + 0.01, there - 20);
                double? change = null;
                for (double jd = there - 0.002; jd > from; jd -= 0.01)
                {
                    var at = track.HeliocentricAt(jd, b => Bodies.PositionAt(b, jd));
                    double toEarth = (at - Bodies.PositionAt(Earth, jd)).Length, toMoon = (at - Bodies.PositionAt(Moon, jd)).Length;
                    if (Math.Abs(toEarth - toMoon) * AuKm < 2_000) continue; // which side of the middle it is on depends on the last digits
                    bool nearer = toMoon < toEarth;
                    if (!nearer) change ??= jd;
                    // Before the last time that Earth was nearer it stays Earth: GRAIL, far beyond both, was nearer to the one and the other in turn.
                    Assert.True(session.BodyToWatch(TerrestrialTime.ToUtc(jd)) == (change is null ? Moon : Earth), $"{m.Id}, {TerrestrialTime.ToUtc(jd):u}: {toEarth * AuKm:N0} km from Earth, {toMoon * AuKm:N0} km from the Moon");
                }
                output.WriteLine($"{m.Id}, {craft.Name}: the Moon from {there - change:F2} days before");
                ways++;
            }
        Assert.Equal(18, ways);
    }

    /// <summary>The path is drawn from the same body, and as seen from the Moon it leads to the Moon, and past it: not to where the Moon will be by then.</summary>
    [Theory]
    [InlineData("apollo17", "1972-12-09 20:16:10")]
    [InlineData("apollo17", "1972-12-08 12:00:00")]
    [InlineData("artemis2", "2026-04-05 15:07:03")]
    [InlineData("apollo13", "1970-04-14 03:08:00")]
    [InlineData("grail", "2011-12-24 00:00:00")]
    public void ThePathLeadsToTheMoon(string id, string date)
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var craft = Spacecraft.For(m.Craft[0], Bodies);
        double jd = AstroTime.ToJulianDayTT(Utc(date));
        var at = craft.PositionAt(jd);
        var line = new MissionLine(craft, null);
        line.Update(jd, PathFrame.Flyby, at, new PathView(new Vector3d(0, 0, 50_000 / AuKm), 1500));
        Assert.Equal(Moon, line.FrameBodyId);
        double now = (at - Bodies.PositionAt(Moon, jd)).Length * AuKm, nearest = line.Future.Min(p => p.Length) * AuKm, farthest = line.Future.Max(p => p.Length) * AuKm;
        output.WriteLine($"{id}: {now:N0} km away; the path ahead comes within {nearest:N0} km and goes at most {farthest:N0} km off; {line.Past.Count} points flown, {line.Future.Count} ahead");
        Assert.InRange(nearest, 1_737, 12_000);
        Assert.InRange(farthest, 0, now + 2_000);
        Assert.Equal(0, (line.Past[^1] - (at - Bodies.PositionAt(Moon, jd))).Length * AuKm, 1.0);
        Assert.NotEmpty(line.Past);
    }
}
