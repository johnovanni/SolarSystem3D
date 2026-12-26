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
        Assert.Equal(System.Find("Mars"), System.Search("499").First()); // JPL's number
    }

    [Theory]
    [InlineData("1P/Halley", "Halley"), InlineData("2688 Halley (1982 HG1)", "Halley"), InlineData("C/1995 O1 (Hale-Bopp)", "Hale-Bopp"), InlineData("Titan", "Titan"), InlineData("73P/Schwassmann-Wachmann 3-A", "Schwassmann-Wachmann 3-A")]
    [InlineData("S/2004 S 12", "S/2004 S 12"), InlineData("(2010 AB12)", "2010 AB12"), InlineData("C/2024 A1", "C/2024 A1"), InlineData("433", "433"), InlineData("99942 Apophis", "Apophis"), InlineData("P/2005 T5 (Broughton)", "Broughton")]
    public void ANameWithoutItsNumbers(string name, string bare) => Assert.Equal(bare, SolarSystem.NameAlone(name));
}
