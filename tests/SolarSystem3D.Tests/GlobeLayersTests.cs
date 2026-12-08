using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class GlobeLayersTests
{
    private static GlobeSpec Spec(string id) { Assert.True(GlobeCatalog.TryGet(id, out var g)); return g; }

    [Fact]
    public void GlobeLayers_VenusSwap()
    {
        var venus = Spec("299");
        Assert.True(GlobeLayers.ShowClouds(venus, false));
        Assert.False(GlobeLayers.ShowSurfaceMap(venus, false));
        Assert.False(GlobeLayers.ShowClouds(venus, true));
        Assert.True(GlobeLayers.ShowSurfaceMap(venus, true));
        var mars = Spec("499");
        foreach (bool names in new[] { false, true })
        {
            Assert.True(GlobeLayers.ShowSurfaceMap(mars, names));
            Assert.False(GlobeLayers.ShowClouds(mars, names));
        }
    }

    [Fact]
    public void GlobeLayers_IsShown()
    {
        var sys = MajorBodyCatalog.CreateSkeleton().AllBodies;
        CelestialBody Find(string name) => sys.First(b => b.Name == name);
        Assert.False(GlobeLayers.IsShown(Find("Pluto"), true, false));
        Assert.True(GlobeLayers.IsShown(Find("Pluto"), false, true));
        Assert.False(GlobeLayers.IsShown(Find("Moon"), false, true));
        Assert.True(GlobeLayers.IsShown(Find("Moon"), true, false));
        Assert.True(GlobeLayers.IsShown(Find("Mars"), false, false));
    }
}
