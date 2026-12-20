using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Dawn past Mars to Vesta and Ceres, every orbit of seven years, and what is said after its last signal.</summary>
public class DawnTests(ITestOutputHelper output)
{
    private const string Vesta = "20000004", Ceres = "20000001";
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "dawn");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);
    private static double Km(string body, DateTime utc) => SurfaceHeight.Km(Sky.Body(body), Craft.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
    private static double Away(string body, string utc) => Jd(utc) is var jd ? (Craft.PositionAt(jd) - Sky.Body(body).PositionAt(jd)).Length * AuKm : 0;

    [Fact]
    public void DawnMatchesItsSource() => PathsMatch("dawn", output);

    [Fact]
    public void MarsIsPassedAsPublished() => output.WriteLine($"{ClosestApproach(M, "Mars", 542, true, 3_396.19):F1} km");

    [Fact]
    public void TheOrbitsAreAsPublished()
    {
        Assert.InRange(Away(Ceres, "2015-03-06 12:39"), 60_000, 62_000);
        Assert.InRange(Away(Vesta, "2011-07-16 04:47"), 15_000, 17_000);
        var track = Craft.Track;
        Assert.Equal(4.35, track.TripAt(Jd("2012-02-01"))!.Value.Trip.TurnDays * 24, 0.15);
        Assert.Equal(5.4, track.TripAt(Jd("2016-03-01"))!.Value.Trip.TurnDays * 24, 0.15);
        Assert.InRange(track.TripAt(Jd("2018-09-01"))!.Value.Trip.TurnDays * 24, 26, 28);
        Assert.InRange(Enumerable.Range(0, 200).Average(k => Km(Vesta, Utc("2012-02-01").AddHours(k))), 190, 230); // published: 210
        Assert.InRange(Enumerable.Range(0, 200).Average(k => Km(Ceres, Utc("2016-03-01").AddHours(k))), 370, 400); // published: 385
        double lowest = Enumerable.Range(0, 60_000).Min(k => Km(Ceres, Utc("2018-06-25").AddMinutes(3 * k)));
        output.WriteLine($"{lowest:F1} km at the lowest");
        Assert.InRange(lowest, 25, 40); // published: 35
        // Every orbit is there: the lowest at Ceres took 8 months.
        Assert.True(track.TripAt(Jd("2016-03-01"))!.Value.All.Count(t => t.From > Jd("2015-12-20") && t.To < Jd("2016-08-25")) > 1_050);
    }

    /// <summary>Two worlds with a map, the one on its measured shape and the other on a smooth one. Their names are the IAU's, and stand where the maps and the shapes have those places.</summary>
    [Fact]
    public void VestaAndCeresHaveShapesMapsAndNames()
    {
        Assert.True(SmallWorldCatalog.TryGet(Vesta, out var vesta) && SmallWorldCatalog.TryGet(Ceres, out _));
        SmallWorldCatalog.TryGet(Ceres, out var ceres);
        Assert.True(ceres!.IsSmooth && !vesta.IsSmooth);
        Assert.Equal(482.10, ceres.Shape!.GreatestRadiusKm, 0.01);
        double volume = 0;
        for (int k = 0; k < ceres.Shape.Triangles.Count; k += 3)
            volume += Vector3d.Dot(ceres.Shape.CornersKm[ceres.Shape.Triangles[k]], Vector3d.Cross(ceres.Shape.CornersKm[ceres.Shape.Triangles[k + 1]], ceres.Shape.CornersKm[ceres.Shape.Triangles[k + 2]])) / 6;
        Assert.Equal(469.7, Math.Cbrt(3 * volume / (4 * Math.PI)), 0.3); // and the triangles are wound outward, or it would be negative
        Assert.Equal(1, ceres.Shape.HeightKm(new(0, 0, 446.94)), 0.05);
        foreach (var world in new[] { vesta, ceres })
        {
            var names = FeatureNames.Load(world.Map!.FeatureFile);
            Assert.True(names.Count >= 30);
            Assert.DoesNotContain('�', world.Map.Caption + world.Map.Credit);
        }
        // The crater Marcia is a hole in the shape at the place that the Gazetteer gives, and not 150 degrees from it, as in Vesta's other system of longitudes.
        var marcia = FeatureNames.Load("vesta.tsv").Single(f => f.Name == "Marcia");
        double Ground(double latitude, double longitude)
        {
            double a = latitude * Math.PI / 180, b = longitude * Math.PI / 180;
            return vesta.Shape!.GroundBelow(new(Math.Cos(a) * Math.Cos(b), Math.Cos(a) * Math.Sin(b), Math.Sin(a)))!.Value.Length;
        }
        double Depth(double turned) => Enumerable.Range(0, 12).Average(k => Ground(marcia.LatDeg + 11 * Math.Sin(k * Math.PI / 6), marcia.LonEastDeg + turned + 11 * Math.Cos(k * Math.PI / 6))) - Ground(marcia.LatDeg, marcia.LonEastDeg + turned);
        output.WriteLine($"Marcia is {Depth(0):F1} km deep in the shape; 150 degrees off {Depth(150):F1} and {Depth(-150):F1}");
        Assert.True(Depth(0) > 4);
    }

    /// <summary>JPL predicts 25 years of orbits after the last signal. The app draws two months of them, and then says that Dawn is in orbit.</summary>
    [Fact]
    public void AfterItsLastSignalDawnIsStillInOrbit()
    {
        string Row(string utc, string label) => MissionFacts.At(Craft, Sky, Utc(utc))!.Rows.Single(r => r.Label == label).Value;
        Assert.Equal("Tracked", Row("2018-10-30", "Path"));
        Assert.Equal("Predicted", Row("2018-11-15", "Path"));
        Assert.Equal("In orbit around Ceres (orbit not drawn)", Row("2026-12-20", "Where"));
        Assert.NotNull(MissionFacts.At(Craft, Sky, Utc("2043-10-15")));
        Assert.Null(MissionFacts.At(Craft, Sky, Utc("2044-01-01")));
    }
}
