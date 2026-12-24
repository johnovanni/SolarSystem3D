using AstroCore.Astronomy;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.Tests;

public class RingCatalogTests
{
    private static readonly double EpsilonEpoch = Jd(new DateTime(1986, 1, 19, 12, 0, 0));

    private static double Jd(DateTime utc) => AstroTime.ToJulianDayTT(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
    private static NarrowRing Uranian(string name) => RingCatalog.For("799")!.Narrow.Single(r => r.Name == name);

    [Fact]
    public void FourPlanetsHaveRings() =>
        Assert.Equal(["599", "699", "799", "899"], new[] { "10", "199", "299", "399", "499", "599", "699", "799", "899", "999" }.Where(id => RingCatalog.For(id) is not null));

    [Fact]
    public void SaturnsGapsAreEmptyAndTheirEdgesAreNot()
    {
        double Least(double from, double to) => At(from, to).Min();
        double[] At(double from, double to) => Enumerable.Range(0, (int)((to - from) / 10) + 1).Select(k => SaturnProfile.Default.TauAt(from + 10 * k)).ToArray();
        Assert.True(At(133_450, 133_720).Max() < 0.06, "the Encke gap is not empty");
        Assert.True(Least(136_492, 136_512) < 0.05, "the Keeler gap is not empty");
        Assert.True(Least(133_100, 133_400) > 0.3 && Least(133_800, 134_100) > 0.3, "the A ring beside the Encke gap is not there");
        double Mean(double from, double to) => At(from, to).Average();
        Assert.True(Mean(91_980, 117_500) > 4 * Mean(122_060, 136_760), "B is not much thicker than A");
        Assert.True(Mean(122_060, 136_760) > 4 * Mean(117_580, 122_040), "A is not much thicker than the Division");
        Assert.InRange(Mean(74_500, 91_970), 0.05, 0.35);
        Assert.InRange(Mean(117_580, 122_040), 0.02, 0.2);
        Assert.Equal(0, SaturnProfile.Default.TauAt(60_000));
        Assert.Equal(0, SaturnProfile.Default.TauAt(200_000));
    }

    [Fact]
    public void AMangledProfileIsRefused()
    {
        using var stream = new MemoryStream([.. "SS3DRNG1"u8, .. new byte[60]]);
        Assert.Throws<InvalidDataException>(() => SaturnProfile.Load(stream));
    }

    [Fact]
    public void EpsilonIsNarrowWhereItIsNearestAndWideWhereItIsFarthest()
    {
        var epsilon = Uranian("Epsilon");
        var near = epsilon.At(307.076, EpsilonEpoch);
        var far = epsilon.At(127.076, EpsilonEpoch);
        Assert.InRange(near.RadiusKm, 50_742.4, 50_744.4);
        Assert.InRange(far.RadiusKm, 51_554.2, 51_556.2);
        Assert.Equal(20, near.WidthKm, 6);
        Assert.Equal(96, far.WidthKm, 6);
        // A hundred days later it has turned by 136.3 degrees.
        Assert.InRange(epsilon.At(307.076 + 136.32576, EpsilonEpoch + 100).RadiusKm, 50_742.4, 50_744.4);
    }

    [Fact]
    public void UranusHasTenNarrowRingsInOrder()
    {
        var rings = RingCatalog.For("799")!.Narrow;
        Assert.Equal(["6", "5", "4", "Alpha", "Beta", "Eta", "Gamma", "Delta", "Lambda", "Epsilon"], rings.Select(r => r.Name));
        Assert.Equal(rings.OrderBy(r => r.SemiMajorKm), rings);
        Assert.All(rings, r => Assert.True(r.MinWidthKm > 0 && r.MaxWidthKm >= r.MinWidthKm && r.MaxWidthKm < 100 && r.Eccentricity is >= 0 and < 0.01));
    }

    /// <summary>
    /// Souami et al. (2022) saw the middle of Fraternite at 217.43 degrees on 2016-08-23, on Earth's clock. The place built in is from Voyager 2's time, 27 years before, on Neptune's.
    /// Light took 4.0 hours. The arcs turn 0.6 degrees in a minute, about as much as the difference between the two ways to count time (TT and UTC), and the papers leave open which one is meant.
    /// </summary>
    [Fact]
    public void NeptunesArcsComeWhereTheyWereSeen27YearsLater()
    {
        var neptune = MajorBodyCatalog.CreateSkeleton();
        double seen = Jd(new DateTime(2016, 8, 23, 5, 33, 52));
        neptune.Update(seen);
        double au = (neptune.Body("899").Position - neptune.Body("399").Position).Length;
        double then = seen - au * 499.004784 / 86400;
        double off = Frames.NormalizeDegrees(RingCatalog.For("899")!.Arcs.Single(a => a.Name == "Fraternité").MiddleDeg(then) - 217.43 + 180) - 180;
        Assert.True(Math.Abs(off) < 1.2, $"{off:F2} degrees off, with Neptune {au:F3} AU away");
    }

    [Fact]
    public void TheLeadingArcsFadedAway()
    {
        var arcs = RingCatalog.For("899")!.Arcs;
        Assert.Equal(5, arcs.Count);
        Assert.Equal(5, arcs.Count(a => a.IsThere(Jd(new DateTime(1989, 8, 25)))));
        Assert.Equal(["Fraternité", "Égalité 2", "Égalité 1"], arcs.Where(a => a.IsThere(Jd(new DateTime(2010, 1, 1)))).Select(a => a.Name));
        // Between 1 and 10 degrees long each, and within 40 degrees together.
        Assert.All(arcs, a => Assert.InRange(a.LengthDeg, 1, 10));
        Assert.True(arcs.Max(a => a.AheadDeg + a.LengthDeg / 2) - arcs.Min(a => a.AheadDeg - a.LengthDeg / 2) < 40);
        Assert.Equal(arcs.OrderBy(a => a.AheadDeg), arcs);
        Assert.All(arcs.Zip(arcs.Skip(1)), p => Assert.True(p.First.AheadDeg + p.First.LengthDeg / 2 < p.Second.AheadDeg - p.Second.LengthDeg / 2, $"{p.First.Name} runs into {p.Second.Name}"));
    }

    [Theory]
    [InlineData(1600)]
    [InlineData(2500)]
    public void AnyDateGivesAnglesAndSizesThatMakeSense(int year)
    {
        double jd = Jd(new DateTime(year, 3, 1));
        Assert.All(RingCatalog.For("899")!.Arcs, a => Assert.InRange(a.MiddleDeg(jd), 0, 360));
        foreach (var ring in RingCatalog.For("799")!.Narrow)
        foreach (double at in new[] { -720.0, 0, 90, 1e6 })
        {
            var (radius, width) = ring.At(at, jd);
            Assert.InRange(radius, ring.SemiMajorKm * (1 - ring.Eccentricity) - 1e-6, ring.SemiMajorKm * (1 + ring.Eccentricity) + 1e-6);
            Assert.InRange(width, ring.MinWidthKm - 1e-6, ring.MaxWidthKm + 1e-6);
        }
    }

    [Fact]
    public void EveryRingLiesOutsideItsPlanetAndSaysWhereItsFiguresAreFrom()
    {
        foreach (string id in new[] { "599", "699", "799", "899" })
        {
            var system = RingCatalog.For(id)!;
            double radius = MajorBodyCatalog.CreateSkeleton().Body(id).RadiusKm;
            Assert.All(system.Bands, b => Assert.True(b.InnerKm > radius && b.OuterKm > b.InnerKm, $"{id} {b.Name}"));
            Assert.All(system.Narrow, r => Assert.True(r.SemiMajorKm > 1.2 * radius, $"{id} {r.Name}"));
            Assert.Contains("https://", system.Source);
            Assert.True(system.OuterKm >= system.Bands.Select(b => b.OuterKm).Concat(system.Narrow.Select(r => r.SemiMajorKm)).Max());
        }
    }

    [Fact]
    public void OnlyRingsDrawnOtherwiseThanTheyLookHaveANote()
    {
        Assert.Equal("", RingCatalog.For("699")!.Note);
        Assert.All(new[] { "599", "799", "899" }, id => Assert.InRange(RingCatalog.For(id)!.Note.Length, 40, 170));
    }
}
