using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.Tests;

/// <summary>How bright the rings are on the screen: the numbers that both apps draw with.</summary>
public class RingToneTests
{
    private static RingSystem Of(string id) => RingCatalog.For(id)!;

    [Fact]
    public void TheBRingIsBrightAndHidesNearlyAllFromItsSunnySide()
    {
        var saturn = Of("699");
        // Sun and camera 24 degrees over the ring, the Sun behind the camera: it sends back 0.5 of half the light, times 2.7, and is then turned into the screen's value.
        var (hides, value) = RingTone.Wide(saturn, 105_000, 0.4, 0.4, true, 0);
        Assert.InRange(hides, 0.95, 1);
        Assert.Equal(Math.Pow(2.7 * 0.5 * 0.5, 1 / 2.2), value, 0.03);
        Assert.True(RingTone.Wide(saturn, 105_000, 0.4, 0.4, false, 0).Value < 0.3 * value);
        Assert.Equal((0.0, 0.0), RingTone.Wide(saturn, 50_000, 0.4, 0.4, true, 0));
    }

    [Fact]
    public void DustShinesTowardTheSunAndBallsShowTheirNightSides()
    {
        Assert.Equal(1, RingTone.Sunward(RingLook.Brightened, 60));
        Assert.Equal(1 + 0.5 * Math.Log10(2200), RingTone.Sunward(RingLook.Brightened, 179), 6);
        Assert.Equal(1, RingTone.Sunward(RingLook.AsTheyAre, 0), 6);
        Assert.Equal(RingTone.OnScreen(0.1), RingTone.Sunward(RingLook.AsTheyAre, 179), 6);
        Assert.Equal(0.35, RingTone.Wide(Of("599"), 128_700, 0.05, 0.3, true, 30).Value, 6);
        Assert.Equal(1, RingTone.Wide(Of("599"), 128_700, 0.05, 0.3, true, 179.5).Value * 1.0 / Math.Min(1, 0.35 * RingTone.Sunward(RingLook.Brightened, 179.5)), 6);
    }

    [Fact]
    public void UranusRingsKeepAQuarterOfTheirLightOnTheDarkSide()
    {
        var uranus = Of("799");
        var epsilon = uranus.Narrow[^1];
        Assert.Equal(RingTone.OnScreen(2.7 * 0.018), RingTone.Narrow(uranus, epsilon, 0.5, 0.5, true, 20), 6);
        Assert.Equal(RingTone.OnScreen(2.7 * 0.018 * 0.25), RingTone.Narrow(uranus, epsilon, 0.1, 0.1, false, 20), 6);
        Assert.Equal(0.6, RingTone.Arc(Of("899"), 45), 6);
    }
}
