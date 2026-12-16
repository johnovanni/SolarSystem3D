using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Tests;

public class WheelZoomTests
{
    private const double AuKm = 149_597_870.7;

    [Fact]
    public void OneNotchIn_MovesCloserByTheStepFactor()
    {
        Assert.Equal(0.88, WheelZoom.NewDistance(1.0, 120, 0.001), 12);
        Assert.Equal(1 / 0.88, WheelZoom.NewDistance(1.0, -120, 0.001), 12);
        Assert.Equal(0.88 * 0.88, WheelZoom.NewDistance(1.0, 240, 0.001), 12); // a fast wheel sends a larger delta
    }

    [Fact]
    public void ZoomIn_ReachesCloseToEarth_FarInsideHelixsOldLimit()
    {
        // HelixToolkit 3.1.2 stops zooming in at sqrt(1e-5) scene units = 473,000 km here; the app must get much closer.
        double minAu = 6378.137 * WheelZoom.SurfaceMargin / AuKm;
        double d = 1_051_013 / AuKm; // where double-clicking Earth puts the camera
        for (int i = 0; i < 200; i++) d = WheelZoom.NewDistance(d, 120, minAu);
        Assert.Equal(minAu, d, 15);
        Assert.True(d * AuKm < 10_000, $"closest approach {d * AuKm:N0} km");
    }

    [Fact]
    public void ZoomIn_StopsAtMinimum_AndNeverPushesOutward()
    {
        Assert.Equal(0.5, WheelZoom.NewDistance(0.52, 120, 0.5), 15);
        Assert.Equal(0.4, WheelZoom.NewDistance(0.4, 120, 0.5), 15); // already inside: zooming in leaves it alone
    }

    [Fact]
    public void ZoomOut_StopsAtMaximum_AndNeverPullsInward()
    {
        Assert.Equal(WheelZoom.MaxDistanceAu, WheelZoom.NewDistance(WheelZoom.MaxDistanceAu * 0.95, -120, 0.001), 9);
        Assert.Equal(2 * WheelZoom.MaxDistanceAu, WheelZoom.NewDistance(2 * WheelZoom.MaxDistanceAu, -120, 0.001), 9);
    }

    [Fact]
    public void ZeroDeltaOrBadInput_ChangesNothing()
    {
        Assert.Equal(0.3, WheelZoom.NewDistance(0.3, 0, 0.001), 15);
        Assert.Equal(0.3, WheelZoom.NewDistance(0.3, 120, double.NaN), 15);
        Assert.True(double.IsNaN(WheelZoom.NewDistance(double.NaN, 120, 0.001)));
    }
}
