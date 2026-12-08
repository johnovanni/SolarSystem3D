using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class MapLoadPolicyTests
{
    [Fact]
    public void Policy_UpgradeOnly()
    {
        var p = new MapLoadPolicy();
        Assert.Equal(MapLoadPolicy.State.NotLoaded, p.CurrentState);
        Assert.Null(p.NextRequest(23, 4096));
        Assert.Equal(1024, p.NextRequest(24, 4096));
        Assert.Equal(MapLoadPolicy.State.Loading, p.CurrentState);
        Assert.Null(p.NextRequest(24, 4096));
        p.Completed(1024);
        Assert.Equal(1024, p.LoadedWidth);
        Assert.Null(p.NextRequest(399, 4096));
        Assert.Equal(4096, p.NextRequest(400, 4096));
        p.Completed(4096);
        Assert.Equal(4096, p.LoadedWidth);
        Assert.Null(p.NextRequest(50, 4096));
        Assert.Null(p.NextRequest(1000, 4096));
        Assert.Equal(MapLoadPolicy.State.Loaded, p.CurrentState);
    }

    [Fact]
    public void Policy_FullResDirectWhenLarge()
    {
        var p = new MapLoadPolicy();
        Assert.Equal(4096, p.NextRequest(500, 4096));
        p.Completed(4096);
        Assert.Null(p.NextRequest(30, 4096));
    }

    [Fact]
    public void Policy_FailedNeverRetries()
    {
        var p = new MapLoadPolicy();
        Assert.Equal(1024, p.NextRequest(30, 4096));
        p.Failed();
        Assert.Equal(MapLoadPolicy.State.Failed, p.CurrentState);
        Assert.Null(p.NextRequest(1000, 4096));
    }
}
