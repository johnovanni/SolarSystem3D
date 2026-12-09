using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class GlobeLayersTests
{
    private static GlobeSpec Spec(string id) { Assert.True(GlobeCatalog.TryGet(id, out var g)); return g; }

    [Fact]
    public void GlobeLayers_VenusPlainBallUnlessNamesOn()
    {
        var venus = Spec("299");
        Assert.False(GlobeLayers.ShowSurfaceMap(venus, false));
        Assert.True(GlobeLayers.ShowSurfaceMap(venus, true));
        foreach (var g in GlobeCatalog.All.Where(g => g.BodyId != "299"))
            foreach (bool names in new[] { false, true })
                Assert.True(GlobeLayers.ShowSurfaceMap(g, names), g.Name);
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
