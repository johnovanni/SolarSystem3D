using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Magellan: a worked-out ellipse round the Sun to Venus, then the navigation team's orbits where the tapes could be read: the first cycle of radar mapping, the
/// aerobraking, and the last weeks. In the holes it is in orbit, orbit not drawn.
/// </summary>
public class MagellanTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "magellan");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);

    private static double Hours(string utc) => Craft.Track.TripAt(Jd(utc))!.Value.Trip.TurnDays * 24;

    [Fact]
    public void MagellanMatchesItsSource() => PathsMatch("magellan", output);

    /// <summary>
    /// The view of the whole path stays at Venus across every hole in the tapes and in the first orbit after one: framed by the orbits before the hole, or for the
    /// days after the arrival by the first ones, and never by the Sun's (final review). Stepped by an hour across the short holes and by a day across the long ones.
    /// </summary>
    [Theory]
    [InlineData("1990-08-10 16:00", "1990-09-16 00:00", 1)]
    [InlineData("1991-05-15 00:00", "1993-05-27 00:00", 24)]
    [InlineData("1993-07-23 00:00", "1993-08-07 00:00", 1)]
    [InlineData("1994-10-11 17:00", "1994-10-12 11:00", 1)]
    public void TheWholePathStaysAtVenusAcrossTheHoles(string from, string to, int hours)
    {
        var extent = new PathExtent(Craft.Track, (id, jd) => Sky.Body(id).PositionAt(jd));
        int holes = 0;
        for (double jd = Jd(from); jd <= Jd(to); jd += hours / 24.0)
        {
            if (Craft.Track.IsInGap(jd)) holes++;
            Assert.True(extent.OrbitsAt(jd) is { BodyId: "299" }, $"{jd:F3}: {(Craft.Track.IsInGap(jd) ? "in a hole" : "flying")}, no frame at Venus");
        }
        Assert.True(holes > 0);
    }

    /// <summary>
    /// The ellipse reaches the center of Venus at the insertion, so it stops 20,000 km out, 75 minutes before; from there to the first tracked orbit, on August
    /// 16, Magellan is in orbit, orbit not drawn. The ellipse cannot meet the first tracked place, six days and some 45 orbits later (ledger ruling).
    /// </summary>
    [Fact]
    public void TheCruiseMeetsTheFirstTrackedPlace()
    {
        var track = Craft.Track;
        Assert.Equal(PathLabel.Calculated, track.LabelAt(Jd("1989-12-01")));
        Assert.Equal("10", track.CenterIdAt(Jd("1989-12-01")));
        double last = Jd("1990-08-10 15:44");
        output.WriteLine($"{track.RelativeAt(last).Length * AuKm:N0} km from Venus at 15:44 UTC");
        Assert.Equal(PathLabel.Calculated, track.LabelAt(last));
        Assert.Equal("299", track.CenterIdAt(last));
        Assert.InRange(track.RelativeAt(last).Length * AuKm, 20_000, 21_500);
        Assert.True(track.IsInGap(Jd("1990-08-12")));
        Assert.Equal("299", track.GapCenterIdAt(Jd("1990-08-12")));
        Assert.Equal(PathLabel.Tracked, track.LabelAt(Jd("1990-08-17")));
    }

    /// <summary>Wikipedia: the first orbit took 3.26 hours. Aerobraking from the end of May 1993 lowered the far point from 8,467 km to 540 km: about 1.6 hours.</summary>
    [Fact]
    public void AerobrakingLowersTheOrbit()
    {
        double first = Hours("1990-08-17 04:00"), before = Hours("1993-05-27"), after = Hours("1993-08-10");
        output.WriteLine($"first {first:F2} h; aerobraking from {before:F2} h to {after:F2} h");
        Assert.InRange(first, 3.2, 3.3);
        Assert.InRange(before, 3.0, 3.4);
        Assert.InRange(after, 1.5, 1.7);
    }

    /// <summary>
    /// After the aerobraking the orbits are nearly round, 180 by 540 km up, and lower at the end: each is still one orbit, from one farthest point to the next, so the
    /// last weeks are counted orbit by orbit, and the last day's 15 are each dashed by itself in the view of the whole path.
    /// </summary>
    [Theory]
    [InlineData("1994-09-15")]
    [InlineData("1994-10-13 09:50")]
    public void NearlyRoundOrbitsAreCountedOneByOne(string utc)
    {
        var track = Craft.Track;
        var stay = MissionPace.LongStays(track).Single(s => s.Start <= Jd(utc) && Jd(utc) <= s.End);
        double counted = track.ApoapsesIn((stay.Start, stay.End)).Count + 1, expected = (stay.End - stay.Start) * 24 / Hours(utc);
        output.WriteLine($"{counted} orbits counted, {expected:F1} by the length of one");
        Assert.InRange(counted / expected, 0.9, 1.1);
    }

    /// <summary>
    /// The 5-day hole in the aerobraking, where the navigation team's forecast had drifted 12,765 km, and the last day, after the team's last forecast that agreed:
    /// dashed, as a path cannot end in a hole.
    /// </summary>
    [Fact]
    public void WhereAForecastDriftedThereIsAHole()
    {
        var track = Craft.Track;
        Assert.Equal(PathLabel.Tracked, track.LabelAt(Jd("1993-07-29 10:00")));
        Assert.True(track.IsInGap(Jd("1993-07-31")));
        Assert.Equal(PathLabel.Tracked, track.LabelAt(Jd("1993-08-03 12:00")));
        Assert.Equal(PathLabel.Tracked, track.LabelAt(Jd("1994-10-12 10:40")));
        Assert.Equal(PathLabel.Predicted, track.LabelAt(Jd("1994-10-13")));
    }

    /// <summary>Wikipedia: contact was lost at 10:05:00 UTC on October 13, 1994. The path ends a second later, about 150 km above the ball of Venus.</summary>
    [Fact]
    public void ItEndsInTheAirOfVenus()
    {
        var track = Craft.Track;
        Assert.Equal(new DateTime(1994, 10, 13, 10, 5, 1, DateTimeKind.Utc), M.Main.EndUtc);
        Assert.Equal(new DateTime(1994, 10, 13, 10, 5, 0, DateTimeKind.Utc), M.Events[^1].Utc);
        Assert.InRange((track.EndJd - AstroCore.Astronomy.AstroTime.ToJulianDayTT(M.Main.EndUtc)) * 86_400, -1, 1);
        double km = track.RelativeAt(track.EndJd).Length * AuKm - 6_051.8;
        output.WriteLine($"{km:F1} km above the ball of Venus");
        Assert.Equal("299", track.CenterIdAt(track.EndJd));
        Assert.InRange(km, 0, 8_500);
    }

    [Fact]
    public void ItIsInTheGroupMercuryAndVenus()
    {
        Assert.Equal("Mercury and Venus", M.Group);
        Assert.Equal(-18, M.NaifId);
        Assert.Equal(new DateTime(1989, 5, 4, 18, 46, 59, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal(["Launch", "Into orbit", "The radar map begins", "Aerobraking", "The end"], M.Events.Select(e => e.Name));
        Assert.Contains("\"Feature names\"", M.Events.Single(e => e.Name == "Into orbit").Message);
        Assert.Contains("radar", M.Events.Single(e => e.Name == "Into orbit").Message);
    }

    [Theory]
    [InlineData("magellan")]
    [InlineData("radar")]
    [InlineData("aerobraking")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "magellan");

    /// <summary>How long the clock has until the next hole, by which the view decides whether to leave Venus (SS-068): four holes lie in July and August 1993.</summary>
    [Theory]
    [InlineData("1993-08-04", false, 1.82)]   // to 08-05 19:44
    [InlineData("1993-08-04", true, 0.51)]    // back to 08-03 11:40
    [InlineData("1994-10-12 20:00", false, double.PositiveInfinity)] // the last run
    [InlineData("1990-08-10 12:00", true, double.PositiveInfinity)]  // the first run
    [InlineData("1993-08-01", false, double.PositiveInfinity)]       // in a hole
    public void TheTrackTellsHowFarTheNextHoleIs(string date, bool backward, double days) =>
        Assert.Equal(days, Craft.Track.DaysToGap(Jd(date), backward), days > 1e9 ? 0 : 0.01);
}
