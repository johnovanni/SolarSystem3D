using System.Diagnostics;
using SolarSystem3D.Drawing;
using Xunit.Abstractions;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>How long it takes to put everything where it is for one picture. Run it alone.</summary>
[Trait("Category", "Speed")]
public class SceneSpeedTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("Sun", 13), InlineData("Saturn", 0.02), InlineData("Earth", 0.02), InlineData("Jupiter", 0.02)]
    public void APictureIsPreparedInAFewMilliseconds(string name, double au)
    {
        var (system, scene, _) = SceneContentTests.Load(1920, 1009);
        SceneContentTests.LookAt(scene, system.Find(name)!, au);
        var ms = new List<double>();
        for (int k = 0; k < 130; k++)
        {
            long from = Stopwatch.GetTimestamp();
            scene.Update(SceneContentTests.Date + k * 0.5); // a month a second
            if (k >= 30) ms.Add(Stopwatch.GetElapsedTime(from).TotalMilliseconds);
        }
        ms.Sort();
        output.WriteLine($"{name}: usually {ms[50]:0.0} ms, 9 of 10 under {ms[90]:0.0}; {scene.Balls.Count} balls, {scene.Layers.Lines.Count} lines");
        Assert.True(ms[50] < 8, $"{ms[50]:0.0} ms");
    }
}
