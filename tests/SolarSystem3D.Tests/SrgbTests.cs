using SolarSystem3D.Core.Sun;
using Xunit;

namespace SolarSystem3D.Tests;

public class SrgbTests
{
    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(1.0, 1.0)]
    [InlineData(0.0031308, 0.04045)] // the joint of the linear and power pieces
    [InlineData(0.18, 0.4614)]       // photographic mid-gray
    [InlineData(-0.5, 0.0)]          // clamped
    [InlineData(2.0, 1.0)]           // clamped
    public void Encode_KnownValues(double linear, double expected) => Assert.Equal(expected, Srgb.Encode(linear), 4);
}
