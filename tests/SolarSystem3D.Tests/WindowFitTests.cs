using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Tests;

public class WindowFitTests
{
    [Fact]
    public void OwnersLaptop_WindowFitsInsideTheWorkArea_Centred()
    {
        // The owner's main screen: 1536 x 816 work area (device-independent pixels at its scaling).
        var r = WindowFit.Fit(0, 0, 1536, 816, 1500, 920);
        Assert.True(r.Width <= 1536 && r.Height <= 816, $"{r.Width} x {r.Height}");
        Assert.True(r.Left >= 0 && r.Top >= 0 && r.Left + r.Width <= 1536 && r.Top + r.Height <= 816);
        Assert.Equal((1536 - r.Width) / 2, r.Left, 9);
        Assert.Equal((816 - r.Height) / 2, r.Top, 9);
        Assert.Equal(816 * WindowFit.MaxFraction, r.Height, 9);
    }

    [Fact]
    public void LargeScreen_KeepsThePreferredSize()
    {
        var r = WindowFit.Fit(-1920, -170, 1920, 1032, 1500, 920); // a monitor left of and above the main one
        Assert.Equal(1500, r.Width, 9);
        Assert.Equal(920, r.Height, 9);
        Assert.Equal(-1920 + (1920 - 1500) / 2.0, r.Left, 9);
        Assert.Equal(-170 + (1032 - 920) / 2.0, r.Top, 9);
    }
}
