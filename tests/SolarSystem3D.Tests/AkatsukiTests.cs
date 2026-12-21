using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Akatsuki: its engine failed at Venus in 2010, so it only passed; five years later, at the second try, its small thrusters put it into orbit. Contact was lost in
/// April 2024, and JAXA's forecast carries the path on, dashed, to August 2025.
/// </summary>
public class AkatsukiTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "akatsuki");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);

    [Fact]
    public void AkatsukiMatchesItsSource() => PathsMatch("akatsuki", output);

    /// <summary>Wikipedia: on December 6, 2010 it passed Venus 550 km up. No stay, no time lapse, and the path is seen from the Sun again within days.</summary>
    [Fact]
    public void TheFirstTryOnlyPassesVenus()
    {
        var track = Craft.Track;
        var first = M.Events.Single(e => e.Name == "The first try");
        double km = ClosestApproach(M, "The first try", 550, true, 6_051.8);
        output.WriteLine($"{km:F0} km above Venus");
        Assert.Null(Craft.LongStayAt(Jd("2010-12-07")));
        Assert.Null(track.TripAt(Jd("2010-12-07")));
        Assert.Equal("299", track.CenterIdAt(AstroCore.Astronomy.AstroTime.ToJulianDayTT(first.Utc)));
        Assert.Equal("10", track.CenterIdAt(Jd("2010-12-14")));
    }

    /// <summary>
    /// In orbit from December 7, 2015. The first orbit took 13 days 14 hours (Wikipedia, from JAXA). By the path the orbits take 10.4 to 11.2 days from December 20,
    /// 2015 on; Wikipedia and Horizons' notes put the trim on March 26, 2016 (scientific-inconsistencies list).
    /// </summary>
    [Fact]
    public void TheSecondTryStays()
    {
        Assert.Equal("299", Craft.LongStayAt(Jd("2016-01-01")));
        Assert.Equal("299", Craft.LongStayAt(Jd("2023-01-01")));
        var lows = LowPoints("2015-12-01", "2016-06-01");
        var days = lows.Zip(lows.Skip(1), (a, b) => b - a).ToList();
        output.WriteLine(string.Join(", ", days.Select(d => d.ToString("F2", System.Globalization.CultureInfo.InvariantCulture))));
        Assert.InRange(days[0], 13.5, 13.7);
        Assert.All(days.Skip(1), d => Assert.InRange(d, 10.3, 11.3));
    }

    /// <summary>The dates of the path's nearest points to Venus between two dates, to about ten minutes.</summary>
    private static List<double> LowPoints(string from, string to)
    {
        var track = Craft.Track;
        var at = new List<double>();
        for (double jd = Jd(from); jd <= Jd(to); jd += 1 / 144.0) at.Add(jd);
        var r = at.ConvertAll(jd => track.RelativeAt(jd).Length);
        return Enumerable.Range(1, at.Count - 2).Where(k => r[k] < r[k - 1] && r[k] <= r[k + 1]).Select(k => at[k]).ToList();
    }

    /// <summary>After April 26, 2024 the path is JAXA's forecast, dashed, and the panel says that contact was lost.</summary>
    [Fact]
    public void AfterContactWasLostTheFactsSaySo()
    {
        string Row(string utc, string label) => MissionFacts.At(Craft, Sky, Utc(utc))!.Rows.Single(r => r.Label == label).Value;
        Assert.Equal("Tracked", Row("2024-04-01", "Path"));
        Assert.Equal("Predicted", Row("2024-08-01", "Path"));
        Assert.Contains("contact was lost", Row("2024-08-01", "Accuracy"));
        Assert.Contains("contact", M.Main.EndNote);
    }

    [Fact]
    public void ItIsInTheGroupMercuryAndVenus()
    {
        Assert.Equal("Mercury and Venus", M.Group);
        Assert.Equal(-5, M.NaifId);
        Assert.Equal(new DateTime(2010, 5, 20, 21, 58, 22, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal(["Launch", "The first try", "Into orbit", "Contact is lost"], M.Events.Select(e => e.Name));
    }

    [Theory]
    [InlineData("akatsuki")]
    [InlineData("japan")]
    [InlineData("planet-c")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "akatsuki");
}
