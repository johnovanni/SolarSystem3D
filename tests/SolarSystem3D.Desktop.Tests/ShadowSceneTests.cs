using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>Which shadows are in the picture, and what is said of them.</summary>
public class ShadowSceneTests
{
    private static double Utc(string date) => AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc));

    /// <summary>Looks at a body from the side of the Sun, from so many radii as it is drawn.</summary>
    private static void Look(SceneContent scene, string name, string utc, double radii = 4, double aside = 10) => Look(scene, name, Utc(utc), radii, aside);
    private static void Look(SceneContent scene, string name, double jd, double radii = 4, double aside = 10)
    {
        var body = scene.System!.Find(name)!;
        scene.MoveBodies(jd);
        scene.SetOrigin(body);
        var way = -body.Position.Normalized();
        scene.Camera.Pose = ViewPose.At(Math.Atan2(way.Y, way.X) / Frames.Deg + aside, Math.Asin(way.Z) / Frames.Deg, scene.DrawnRadius(body) * radii);
        scene.Update(jd);
    }
    private static Shading? On(SceneContent scene, string name) => scene.Globes.FirstOrDefault(g => g.Body.Name == name).Globe?.Shading;

    [Fact]
    public void AnEclipseOfTheSunIsOnTheEarth()
    {
        var (system, scene, options) = SceneContentTests.Load();
        Look(scene, "Earth", "2024-04-08 18:17");
        var shading = On(scene, "Earth")!;
        var moon = Assert.Single(shading.Shades);
        Assert.Null(moon.Rest);
        Assert.Equal((6378.137, ShadowCasters.SunKm), (Math.Round(shading.RadiusKm, 3), shading.SunRadiusKm));
        Assert.Equal(system.Find("Moon")!.Position * GlobeGeometry.AuKm - system.Find("Earth")!.Position * GlobeGeometry.AuKm, moon.Km, new Near(100)); // the Earth went on 38 km while the light came, and the Moon with it
        Assert.Equal("", scene.ShadowNote);
        // The shadow is as large on the ground however large the Earth is drawn, and it goes with the Moon
        options.BodyScale = 100;
        Look(scene, "Earth", "2024-04-08 18:17");
        Assert.Equal(shading.Shades, On(scene, "Earth")!.Shades);
        Assert.Equal(shading.RadiusKm, On(scene, "Earth")!.RadiusKm);
        options.ShowMoons = false;
        Look(scene, "Earth", "2024-04-08 18:17");
        Assert.Null(On(scene, "Earth"));
        options.ShowMoons = true;
        Look(scene, "Earth", "2024-04-20 18:17");
        Assert.Null(On(scene, "Earth"));
    }
    private sealed class Near(double km) : IEqualityComparer<Vector3d>
    {
        public bool Equals(Vector3d a, Vector3d b) => (a - b).Length < km;
        public int GetHashCode(Vector3d v) => 0;
    }

    [Fact]
    public void TheMoonIsRedInTheShadowOfTheEarthAndThatIsSaid()
    {
        var (_, scene, _) = SceneContentTests.Load();
        Look(scene, "Moon", "2026-03-03 11:33");
        Assert.NotNull(Assert.Single(On(scene, "Moon")!.Shades).Rest);
        Assert.StartsWith("The Moon is in the Earth's shadow.", scene.ShadowNote);
        Assert.Contains("brighter than it is", scene.ShadowNote);
        Look(scene, "Moon", "2026-03-03 11:33", aside: 170); // its other side has no red light
        Assert.Equal("", scene.ShadowNote);
        Look(scene, "Moon", "2026-03-03 11:33", radii: 60);
        Assert.Equal("", scene.ShadowNote);
        Look(scene, "Moon", "2026-03-03 10:00"); // only an edge of it is dark yet
        Assert.NotNull(On(scene, "Moon"));
        Assert.Equal("", scene.ShadowNote);
        Look(scene, "Moon", "2026-03-04 11:33");
        Assert.Null(On(scene, "Moon"));
        // Other moons turn black
        Look(scene, "Io", Dark(scene.System!.Find("Io")!));
        Assert.All(On(scene, "Io")!.Shades, s => Assert.Null(s.Rest));
        Assert.Equal("", scene.ShadowNote);
    }

    /// <summary>A time when a moon is all dark.</summary>
    private static double Dark(CelestialBody moon)
    {
        for (double jd = Utc("2026-01-01 00:00"); ; jd += 0.002) if (ShadowCasters.OpenAt(moon, ShadowCasters.On(moon, jd), jd) == 0) return jd;
    }

    [Fact]
    public void RingsShadeTheirPlanet()
    {
        var (_, scene, _) = SceneContentTests.Load();
        foreach (string name in new[] { "Saturn", "Uranus" })
        {
            Look(scene, name, "2026-12-15 18:30");
            Assert.Same(scene.Rings.Single(r => r.Planet.Name == name).Rings, On(scene, name)!.Rings);
        }
        Look(scene, "Mars", "2026-12-15 18:30");
        Assert.True(On(scene, "Mars") is null or { Rings: null });
    }

    /// <summary>Phobos is dark for nearly an hour in most of its turns of 7.7 hours.</summary>
    [Fact]
    public void PhobosGoesDarkAsAWhole()
    {
        SmallWorldCatalog.PrepareShapes().Wait();
        var (system, scene, _) = SceneContentTests.Load();
        var phobos = system.Find("Phobos")!;
        double dark = Dark(phobos);
        Look(scene, "Phobos", dark + 0.01);
        Assert.Equal(0, Assert.Single(scene.Shapes).Shape.Sunlight);
        Look(scene, "Phobos", dark + 0.16);
        Assert.Equal(1, Assert.Single(scene.Shapes).Shape.Sunlight);
    }

    /// <summary>With the Sun in the middle the picture began a hundredth of the way to it, and the Earth was cut away when it was nearer than that (SS-087).</summary>
    [Fact]
    public void NothingNearTheEyeIsCutAway()
    {
        var (system, scene, _) = SceneContentTests.Load();
        scene.MoveBodies(SceneContentTests.Date);
        scene.SetOrigin(system.Sun);
        var earth = system.Find("Earth")!;
        var way = earth.Position.Normalized();
        foreach (double behind in new[] { 2e6, 1.4e6, 9e5, 5e4 })
        {
            scene.Camera.Pose = ViewPose.At(Math.Atan2(way.Y, way.X) / Frames.Deg, Math.Asin(way.Z) / Frames.Deg, earth.Position.Length * GlobeGeometry.AuKm + behind);
            scene.Update(SceneContentTests.Date);
            Assert.InRange(scene.Camera.NearestKm, 1, behind - 6379);
        }
        // Beside the one in the middle all is as it was
        Look(scene, "Mars", SceneContentTests.Date);
        Assert.Equal(3 * 0.01 * scene.Camera.RadiusKm, scene.Camera.NearestKm, 1.0);
    }
}
