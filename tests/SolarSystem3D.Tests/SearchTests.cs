using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Tests;

/// <summary>The search box: Enter goes to the first body found, so the first has to be the one that is meant.</summary>
public class SearchTests
{
    private static readonly SolarSystem System = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);

    [Theory]
    [InlineData("Halley", "1P/Halley")] // and not the asteroid 2688 Halley
    [InlineData("halley", "1P/Halley")]
    [InlineData("  Encke ", "2P/Encke")]
    [InlineData("1P", "1P/Halley")]
    [InlineData("Titan", "Titan")]
    [InlineData("Vesta", "4 Vesta")]
    [InlineData("Eros", "433 Eros")]
    [InlineData("Io", "Io")]
    [InlineData("Puck", "Puck")]
    [InlineData("Ceres", "Ceres")]
    [InlineData("433", "433 Eros")]
    [InlineData("4", "4 Vesta")] // a number is the asteroid's, and not the comet 4P
    [InlineData("16", "16 Psyche")]
    [InlineData("10", "10 Hygiea")] // and not JPL's number of the Sun
    [InlineData("243", "243 Ida")]
    [InlineData("16P", "16P/Brooks 2")]
    [InlineData("Pall", "Pallene")] // a beginning: the kinds in their order, a moon of Saturn before 2 Pallas
    [InlineData("Palla", "2 Pallas")]
    [InlineData("Hale-Bopp", "C/1995 O1 (Hale-Bopp)")]
    [InlineData("Eart", "Earth")]
    public void TheFirstOneIsTheOneThatIsMeant(string text, string name) => Assert.StartsWith(name, System.Search(text).First().Name);

    [Fact]
    public void AllThatHaveTheTextAreFound()
    {
        Assert.Equal(["1P/Halley", "2688 Halley"], System.Search("Halley").Select(b => b.Name.Split(" (")[0]));
        Assert.Empty(System.Search("zzz"));
        Assert.Empty(System.Search("  "));
        Assert.Equal(60, System.Search("a", 60).Count());
        Assert.Equal(["499 Venusia", "Mars"], System.Search("499").Take(2).Select(b => b.Name)); // also by JPL's number
    }

    /// <summary>With the largest catalog the search runs at each key, on the thread of the window.</summary>
    [Fact]
    public void ASearchInTheLargestCatalogIsQuick()
    {
        var names = Enumerable.Range(1, 200_000).Select(k => k % 3 == 0 ? $"{k} Name{k}a" : $"({1990 + k % 30} A{(char)('A' + k % 26)}{k % 300})").ToArray();
        SolarSystem.Rank(BodyKind.Asteroid, "1", names[2], "a");
        var time = global::System.Diagnostics.Stopwatch.StartNew();
        int sum = names.Sum(n => SolarSystem.Rank(BodyKind.Asteroid, "1", n, "a"));
        Assert.True(sum > 0);
        Assert.True(time.ElapsedMilliseconds < 400, $"{time.ElapsedMilliseconds} ms"); // about 60 here
    }

    [Theory]
    [InlineData("1P/Halley", "Halley"), InlineData("2688 Halley (1982 HG1)", "Halley"), InlineData("C/1995 O1 (Hale-Bopp)", "Hale-Bopp"), InlineData("Titan", "Titan"), InlineData("73P/Schwassmann-Wachmann 3-A", "Schwassmann-Wachmann 3-A")]
    [InlineData("S/2004 S 12", "S/2004 S 12"), InlineData("(2010 AB12)", "2010 AB12"), InlineData("C/2024 A1", "C/2024 A1"), InlineData("433", "433"), InlineData("99942 Apophis", "Apophis"), InlineData("P/2005 T5 (Broughton)", "Broughton")]
    public void ANameWithoutItsNumbers(string name, string bare) => Assert.Equal(bare, SolarSystem.NameAlone(name));
}
