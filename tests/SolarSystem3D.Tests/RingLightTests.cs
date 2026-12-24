using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.Tests;

public class RingLightTests
{
    private const double C = 0.1, Division = 0.14, A = 0.7, B = 3.4; // optical depths
    private static readonly double Up25 = Math.Sin(25 * Math.PI / 180);

    [Fact]
    public void OnTheLitSideTheThickRingIsBrightest()
    {
        double Lit(double tau) => RingLight.Bright(tau, Up25, Up25, lit: true);
        Assert.True(Lit(B) > Lit(A) && Lit(A) > Lit(Division) && Lit(Division) > Lit(C) && Lit(C) > 0);
        Assert.InRange(Lit(B), 0.499, 0.5); // no light gets through: half, whatever the height, when both are equally high
    }

    [Fact]
    public void OnTheUnlitSideTheThickRingIsDarkest()
    {
        double Unlit(double tau) => RingLight.Bright(tau, Up25, Up25, lit: false);
        foreach (double tau in new[] { A, Division, C }) Assert.True(Unlit(B) < 0.05 * Unlit(tau), $"the B ring lets light through, against {tau}");
    }

    [Theory]
    [InlineData(0.1, 0.1)]
    [InlineData(1, 0.3)]
    [InlineData(3, 0.45)]
    public void NothingJumpsWhereSunAndCameraAreEquallyHigh(double tau, double sin)
    {
        double at = RingLight.Bright(tau, sin, sin, lit: false);
        foreach (double off in new[] { 1e-3, 1e-5, 1e-7, 1e-9, 1e-12 })
        {
            Assert.Equal(at, RingLight.Bright(tau, sin, sin + off, lit: false), 2 * tau / (sin * sin) * off + 1e-7);
            Assert.Equal(at, RingLight.Bright(tau, sin, sin - off, lit: false), 2 * tau / (sin * sin) * off + 1e-7);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithTheSunInThePlaneTheRingsAreDark(bool lit)
    {
        foreach (double tau in new[] { 0, C, B, 9.5 }) Assert.Equal(0, RingLight.Bright(tau, 0, Up25, lit));
    }

    [Fact]
    public void EveryAngleAndThicknessStaysWithinItsLimits()
    {
        double[] sines = [0, 1e-300, 1e-9, 1e-3, 0.1, 0.5, 1];
        foreach (double tau in new[] { 0, 1e-7, C, B, 9.5, 1e6 })
        foreach (double view in sines)
        {
            Assert.InRange(RingLight.Opacity(tau, view), 0, 1);
            foreach (double sun in sines)
            foreach (bool lit in new[] { true, false }) Assert.InRange(RingLight.Bright(tau, sun, view, lit), 0, 1);
        }
        Assert.Equal(0, RingLight.Opacity(0, 0));
        Assert.Equal(1, RingLight.Opacity(C, 0)); // edge-on nothing shows through
        Assert.Equal(1 - Math.Exp(-0.2), RingLight.Opacity(0.1, 0.5), 9);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(90, 0.3183)] // 1 / pi
    [InlineData(180, 0)]
    public void BoulderSizedBodiesDarkenAsTheirNightSidesTurnToTheCamera(double phase, double part)
    {
        Assert.Equal(part, RingLight.Balls(phase), 4);
        for (double p = 0; p < 180; p += 1) Assert.True(RingLight.Balls(p + 1) <= RingLight.Balls(p));
    }

    [Fact]
    public void DustBrightensTowardTheSunAndNeverFades()
    {
        Assert.Equal(1, RingLight.AgainstSun(0));
        Assert.Equal(1, RingLight.AgainstSun(90), 9);
        double last = 1;
        for (double phase = 0; phase <= 180; phase += 0.1)
        {
            double now = RingLight.AgainstSun(phase);
            Assert.True(now >= last, $"darker at {phase:F1} degrees");
            last = now;
        }
        // Throop et al. (2004), figure 4: about twice at 120 degrees, 80 times at 174, 500 times at 177.5.
        Assert.InRange(RingLight.AgainstSun(120), 1.5, 2.5);
        Assert.InRange(RingLight.AgainstSun(174), 60, 110);
        Assert.InRange(RingLight.AgainstSun(177.5), 350, 700);
    }
}
