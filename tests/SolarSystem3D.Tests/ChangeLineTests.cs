using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>The line of the whole path of Chang'e 5 and 6, which go to the Moon for weeks and then land on Earth: the only craft whose line is drawn over the ground of the body that it is all seen from.</summary>
public class ChangeLineTests(ITestOutputHelper output)
{
    /// <summary>
    /// Until the way down begins, the line over Earth's ground is the same as one that knows of no landing. Its orbits at the Moon are the kept ones: worked out again for every picture,
    /// Chang'e 6's 400 took a tenth of a second each time, with ten times the pieces.
    /// </summary>
    [Theory]
    [InlineData("change5", "Launch", 2)]
    [InlineData("change5", "Launch", 2400)]
    [InlineData("change5", "The lander separates", 60)]
    [InlineData("change5", "The capsule is let go", 1)]
    [InlineData("change6", "Launch", 2)]
    [InlineData("change6", "Launch", 2400)]
    [InlineData("change6", "The lander separates", 60)]
    [InlineData("change6", "The capsule is let go", 1)]
    public void ItsOrbitsAtTheMoonAreTheKeptOnes(string id, string name, double minutes)
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var craft = Spacecraft.For(m.Main, Sky);
        var utc = m.Events.Single(e => e.Name == name).Utc.AddMinutes(minutes);
        double jd = AstroTime.ToJulianDayTT(utc);
        Vector3d earth = Sky.PositionAt("399", jd), eye = craft.PositionAt(jd) + new Vector3d(3000, 2000, 6000) / 149_597_870.7;
        var landing = new LandingView(m, craft);
        MissionLine over = new(craft, landing), plain = new(craft, null);
        foreach (var line in (MissionLine[])[over, plain]) line.Update(jd, PathFrame.Sun, earth, new PathView(eye - earth, 1000));

        output.WriteLine($"{over.Past.Count} + {over.Future.Count} points, {plain.Past.Count} + {plain.Future.Count} without the landing");
        Assert.NotNull(over.Ground);
        Assert.InRange(over.Past.Count + over.Future.Count, 100, 20_000);
        foreach (var (a, b) in ((IReadOnlyList<Vector3d>, IReadOnlyList<Vector3d>)[])[(over.Past, plain.Past), (over.Future, plain.Future)])
        {
            // In the line's own axes, which stand still until ten minutes before the view of the landing. Beyond 100,000 km from Earth: nearer, the way down is drawn over the turning ground.
            var still = landing.StillGroundUntil(landing.FromJd - 1)!.Value;
            var (own, other) = (Far(a), Far(b.Select(p => still.Transpose() * p)));
            Assert.Equal(other.Count, own.Count);
            double off = own.Zip(other, (x, y) => (x - y).Length * 149_597_870.7).DefaultIfEmpty(0).Max();
            output.WriteLine($"{own.Count} of them far from Earth, at most {off:F3} km off");
            Assert.InRange(off, 0, 1);
        }
        static List<Vector3d> Far(IEnumerable<Vector3d> points) => points.Where(p => p.Length * 149_597_870.7 > 100_000).ToList();
    }
}
