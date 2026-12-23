using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>When a craft set off from the Moon for home (<see cref="PathTrack.WayHomeFromJd"/>): riding along, only the path from then on is drawn near Earth.</summary>
public class WayHomeTests(ITestOutputHelper output)
{
    /// <summary>At the burn for home, or for the two that swung round the Moon at their pass of it: within an hour of the published time.</summary>
    [Theory]
    [InlineData("apollo8", "Toward home")]
    [InlineData("apollo10", "Toward home")]
    [InlineData("apollo11", "Toward home")]
    [InlineData("apollo12", "Toward home")]
    [InlineData("apollo14", "Toward home")]
    [InlineData("apollo15", "Toward home")]
    [InlineData("apollo16", "Toward home")]
    [InlineData("apollo17", "Toward home")]
    [InlineData("artemis1", "Past the Moon again")]
    public void BeginsWhereItLeftTheMoon(string mission, string name)
    {
        var m = MissionCatalog.All.Single(x => x.Id == mission);
        var published = m.Events.Single(e => e.Name == name).Utc;
        double minutes = (PathData.Default.Track(m.Main.NaifId).WayHomeFromJd!.Value - AstroTime.ToJulianDayTT(published)) * 1440;
        output.WriteLine($"{mission} {minutes:F1} minutes from {name}");
        Assert.InRange(minutes, -60, 60);
    }

    /// <summary>Only a craft that comes home from the Moon has one: not a lander, an ascent stage, a craft that stays at the Moon or ends in a high orbit of Earth, or one that never went there.</summary>
    [Fact]
    public void OnlyThoseThatComeHomeHaveOne()
    {
        var home = MissionCatalog.All.SelectMany(m => m.Craft.Select(c => (m, c))).Where(x => PathData.Default.Track(x.c.NaifId).WayHomeFromJd is not null).Select(x => $"{x.m.Id} {x.c.Name}").ToList();
        output.WriteLine(string.Join("; ", home));
        Assert.Equal(["apollo8 Apollo 8", "apollo10 Charlie Brown", "apollo11 Columbia", "apollo12 Yankee Clipper", "apollo13 Odyssey", "apollo14 Kitty Hawk", "apollo15 Endeavour", "apollo16 Casper",
            "apollo17 America", "artemis1 Artemis I", "artemis2 Artemis II", "change5 Chang'e 5", "change6 Chang'e 6"], home.Order(Comparer<string>.Create((a, b) => Rank(a).CompareTo(Rank(b)))));
        static int Rank(string s) => new[] { "apollo8 ", "apollo10", "apollo11", "apollo12", "apollo13", "apollo14", "apollo15", "apollo16", "apollo17", "artemis1", "artemis2", "change5", "change6" }
            .Select((start, k) => s.StartsWith(start, StringComparison.Ordinal) ? k : 99).Min();
    }
}
