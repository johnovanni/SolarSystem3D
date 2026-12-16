using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class FeatureNamesTests
{
    private static FeatureName F(string name, double lat, double lon, double d, bool key = false) =>
        new(name, lat, lon, d, "Test", key);

    [Fact]
    public void Facing_FiltersAndOrders()
    {
        var camera = new Vector3d(1, 0, 0); // sub-camera point is lat 0, lon 0
        var all = new List<FeatureName>
        {
            F("Centre", 0, 0, 100),
            F("Edge84", 0, 84, 900),     // cos 84 deg = 0.104, excluded
            F("Far", 0, 180, 900),
            F("BigNonKey", 10, 10, 800),
            F("SmallKey", -10, -10, 50, key: true),
            F("MidNonKey", 5, 5, 300),
        };

        var result = FeatureNames.Facing(all, camera);
        Assert.Equal(new[] { "SmallKey", "BigNonKey", "MidNonKey", "Centre" }, result.Select(f => f.Name));

        var capped = FeatureNames.Facing(all, camera, max: 2);
        Assert.Equal(new[] { "SmallKey", "BigNonKey" }, capped.Select(f => f.Name));
    }

    [Fact]
    public void Facing_NormalisesCameraDirection()
    {
        var all = new List<FeatureName> { F("Centre", 0, 0, 100) };
        Assert.Single(FeatureNames.Facing(all, new Vector3d(5000, 0, 0)));
        Assert.Empty(FeatureNames.Facing(all, new Vector3d(0, 0, 0)));
    }

    [Fact]
    public void Load_ReadsEmbeddedMoon()
    {
        var moon = FeatureNames.Load("moon.tsv");
        Assert.NotEmpty(moon);
        var crisium = Assert.Single(moon, f => f.Name == "Mare Crisium");
        Assert.InRange(crisium.LatDeg, 16.18 - 0.5, 16.18 + 0.5);
        Assert.InRange(crisium.LonEastDeg, 59.1 - 0.5, 59.1 + 0.5);
        Assert.True(crisium.Key);
        Assert.Empty(FeatureNames.Load(null));
        Assert.Empty(FeatureNames.Load("nonexistent.tsv"));
    }

    [Theory]
    [InlineData("mercury.tsv", "Caloris Planitia", 31.6525, 161.9848)]
    [InlineData("venus.tsv", "Maxwell Montes", 65.2, 3.3)]
    [InlineData("pluto.tsv", "Sputnik Planitia", 19.51, 178.69)]
    [InlineData("io.tsv", "Pele", -18.7, 104.7)]
    [InlineData("europa.tsv", "Pwyll", -25.2, 88.6)]
    [InlineData("ganymede.tsv", "Osiris", -38.1, -166.4)]
    [InlineData("callisto.tsv", "Valhalla", 14.7, -56.0)]
    [InlineData("titan.tsv", "Xanadu", -15.0, -100.0)]
    [InlineData("triton.tsv", "Cipango Planum", 11.5, 34.0)]
    public void Load_ReadsEmbeddedStage2(string file, string name, double latDeg, double lonEastDeg)
    {
        var f = Assert.Single(FeatureNames.Load(file), x => x.Name == name);
        Assert.InRange(f.LatDeg, latDeg - 0.5, latDeg + 0.5);
        Assert.InRange(f.LonEastDeg, lonEastDeg - 0.5, lonEastDeg + 0.5);
        Assert.True(f.Key);
    }

    [Theory]
    [InlineData("earth.tsv")]
    [InlineData("moon.tsv")]
    [InlineData("mars.tsv")]
    [InlineData("mercury.tsv")]
    [InlineData("venus.tsv")]
    [InlineData("pluto.tsv")]
    [InlineData("io.tsv")]
    [InlineData("europa.tsv")]
    [InlineData("ganymede.tsv")]
    [InlineData("callisto.tsv")]
    [InlineData("titan.tsv")]
    [InlineData("triton.tsv")]
    public void Load_AllEmbeddedFilesParse(string file)
    {
        var list = FeatureNames.Load(file);
        Assert.NotEmpty(list);
        Assert.All(list, f =>
        {
            Assert.False(string.IsNullOrWhiteSpace(f.Name));
            Assert.InRange(f.LatDeg, -90, 90);
            Assert.InRange(f.LonEastDeg, -180, 180);
        });
    }
}
