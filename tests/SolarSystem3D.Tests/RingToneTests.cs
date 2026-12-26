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
        var jupiter = Of("599");
        double front = RingTone.Wide(jupiter, 128_700, 0.05, 0.3, true, 30).Value;
        Assert.Equal(Math.Min(1, front * RingTone.Sunward(RingLook.Brightened, 179.5)), RingTone.Wide(jupiter, 128_700, 0.05, 0.3, true, 179.5).Value, 6);
    }

    /// <summary>
    /// Jupiter's two outer rings reach over more than half the width of all of them and are the thinnest: as bright as Neptune's narrow ones they lay over the sky like a gray sheet (the owner, December 2026).
    /// </summary>
    [Fact]
    public void JupitersWideRingsAreAFaintVeilAndNeptunesNarrowOnesStayAsTheyWere()
    {
        double At(string id, double km) => 255 * RingTone.Wide(Of(id), km, 0.05, 0.3, true, 30).Value;
        double halo = At("599", 110_000), main = At("599", 125_000), edge = At("599", 128_700), amalthea = At("599", 150_000), thebe = At("599", 200_000);
        Assert.InRange(edge, 55, 70);
        Assert.InRange(main, 45, edge - 5);
        Assert.InRange(halo, amalthea + 3, 30); // it was 53
        Assert.InRange(amalthea, 14, 22); // it was 45
        Assert.InRange(thebe, 6, 12); // it was 30, and with less it could not be found on the screen at all
        var neptune = Of("899");
        Assert.Equal(0.35, RingTone.Narrow(neptune, neptune.Narrow[^1], 0.5, 0.5, true, 30), 6);
        Assert.Equal(255 * 0.35 * Math.Pow(1e-4 / 3e-3, 0.25), At("899", 42_000), 6);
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
