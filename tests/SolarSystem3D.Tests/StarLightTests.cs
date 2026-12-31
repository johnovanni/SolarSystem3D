using SolarSystem3D.Core.Sky;

namespace SolarSystem3D.Tests;

public class StarLightTests
{
    /// <summary>The design had 1 to 2.4 wide and 0.35 to 0.9 strong: beside the dots of asteroids most stars were lost then.</summary>
    [Theory]
    [InlineData(-1.5, 3.4, 0.95)] [InlineData(5.5, 1.6, 0.5)] [InlineData(6.2, 1.6, 0.5)] [InlineData(2, 2.5, 0.725)] [InlineData(-30, 3.4, 0.95)]
    public void ABrighterStarIsLargerAndStronger(double magnitude, double size, double strength)
    {
        Assert.Equal(size, StarLight.Size(magnitude), 3);
        Assert.Equal(strength, StarLight.Strength(magnitude), 3);
        // The brightest is no larger than the dot of a moon, 3.5, and no stronger than it, 1.
        Assert.InRange(StarLight.Size(magnitude), 1.6, 3.4000001);
        Assert.InRange(StarLight.Strength(magnitude), 0.5, 0.9500001);
    }

    [Theory]
    [InlineData("399", 0.01, 40, 0)] [InlineData("399", 0.01, -20, 1)] [InlineData("399", 318, 40, 1)] [InlineData("399", 100, 40, 1)] // Earth: by day, by night, and above the air
    [InlineData("499", 0, 30, 0)] [InlineData("499", 0, -25, 1)] [InlineData("499", 200, 30, 1)] // Mars
    [InlineData("299", 0, -60, 0)] [InlineData("299", 40, -60, 0)] [InlineData("299", 200, 60, 1)] // under the clouds of Venus there is no night with stars
    [InlineData("606", 0, -60, 0)] [InlineData("606", 700, 60, 1)] // Titan
    [InlineData("599", -100, -60, 0)] [InlineData("599", 200, 40, 1)] // Galileo's probe
    [InlineData("301", 0, 60, 1)] [InlineData("199", 0, 60, 1)] [InlineData("2000433", 0, 60, 1)] // no air
    public void AirHidesTheStarsByDayAndCloudsAlways(string world, double heightKm, double sunHeight, double shown) => Assert.Equal(shown, StarLight.Through(world, heightKm, sunHeight), 6);

    [Fact]
    public void TheStarsComeOutSlowly()
    {
        double dusk = StarLight.Through("399", 0, -8), high = StarLight.Through("399", 50, 40);
        Assert.InRange(dusk, 0.1, 0.9);
        Assert.InRange(high, 0.05, 0.95);
        Assert.True(StarLight.Through("399", 0, -10) > dusk && StarLight.Through("399", 60, 40) > high);
    }
}
