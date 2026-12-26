using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>Which rings are in the picture, and what is said of them.</summary>
public class PlanetRingsTests
{
    /// <summary>Looks at a planet that is so many units of the window wide.</summary>
    private static void Look(SceneContent scene, string name, double wide, double longitude = -90, double latitude = 34)
    {
        var body = scene.System!.Find(name)!;
        scene.SetOrigin(body);
        double dots = scene.Camera.Width / 2.0 / Math.Tan(scene.Camera.FieldOfView * Math.PI / 360);
        scene.Camera.Pose = ViewPose.At(longitude, latitude, 2 * body.RadiusKm * scene.Options.BodyScale * dots / (wide * scene.DotsPerPixel));
        scene.Update(SceneContentTests.Date);
    }
    private static double PartOf(SceneContent scene, string name) => scene.Rings.FirstOrDefault(r => r.Planet.Name == name).Rings?.Part ?? 0;

    [Fact]
    public void SaturnsRingsAreThereFromTheFirstDotOnAndTheOthersComeSoftly()
    {
        var (_, scene, options) = SceneContentTests.Load();
        Look(scene, "Saturn", 0.9);
        Assert.Equal(0, PartOf(scene, "Saturn"));
        Look(scene, "Saturn", 1.1);
        Assert.Equal(1, PartOf(scene, "Saturn"));
        foreach (string name in new[] { "Jupiter", "Uranus", "Neptune" })
        {
            Look(scene, name, 59);
            Assert.Equal(0, PartOf(scene, name));
            Look(scene, name, 90);
            Assert.Equal(0.5, PartOf(scene, name), 0.01);
            Look(scene, name, 130);
            Assert.Equal(1, PartOf(scene, name));
        }
        Look(scene, "Earth", 300);
        Assert.Empty(scene.Rings);
        // On a screen where all is drawn half as large again, they come at the same size in the window, and their lines are a unit of it wide.
        scene.DotsPerPixel = 1.5;
        options.BodyScale = 100;
        Look(scene, "Uranus", 90);
        var (_, rings) = Assert.Single(scene.Rings);
        Assert.Equal((0.5, 1.5, 100), (Math.Round(rings.Part, 2), rings.LineDots, rings.Scale));
        Assert.Same(rings, Assert.Single(scene.Layers.Rings));
    }

    [Fact]
    public void TheyLieInThePlaneOfTheEquatorAndGoWithThePlanet()
    {
        var (system, scene, _) = SceneContentTests.Load();
        foreach (string name in new[] { "Jupiter", "Saturn", "Uranus", "Neptune" })
        {
            Look(scene, name, 200);
            var rings = scene.Rings.Single(r => r.Planet.Name == name).Rings;
            var globe = scene.Globes.Single(g => g.Body.Name == name).Globe;
            Vector3d pole = rings.Turn * new Vector3d(0, 0, 1), own = globe.Turn * new Vector3d(0, 0, 1);
            Assert.Equal(1, Math.Abs(Vector3d.Dot(pole, own)), 1e-9);
            var (ra, dec) = ((Core.Bodies.Planet)system.Find(name)!).Pole;
            Assert.True(Vector3d.Dot(pole, Frames.EclipticFromEquatorial * Frames.PoleVector(ra, dec) * 1.0) > 0.99 || Vector3d.Dot(pole, Frames.PoleVector(ra, dec)) > 0.99);
            Assert.Equal((globe.RadiusKm, globe.PolarRatio, globe.Km), (rings.EquatorialKm, rings.PolarRatio, rings.Km));
        }
        // From a moon Saturn is not in the middle, and the rings are about it all the same.
        var titan = system.Find("Titan")!;
        scene.SetOrigin(titan);
        scene.Camera.Pose = ViewPose.At(0, 0, 10_000);
        scene.Update(SceneContentTests.Date);
        var way = scene.At(system.Find("Saturn")!).Normalized();
        scene.Camera.Pose = ViewPose.At(Math.Atan2(-way.Y, -way.X) * 180 / Math.PI, Math.Asin(-way.Z) * 180 / Math.PI, 10_000);
        scene.Update(SceneContentTests.Date);
        Assert.Equal(scene.At(system.Find("Saturn")!), scene.Rings.Single(r => r.Planet.Name == "Saturn").Rings.Km);
    }

    [Fact]
    public void WhatIsNotAsItLooksIsSaid()
    {
        var (_, scene, _) = SceneContentTests.Load();
        foreach (string name in new[] { "Jupiter", "Uranus", "Neptune" })
        {
            Look(scene, name, 149);
            Assert.Equal("", scene.RingNote);
            Look(scene, name, 151);
            Assert.Equal(RingCatalog.For(scene.Rings[0].Planet.Id)!.Note, scene.RingNote);
            Assert.NotEqual("", scene.RingNote);
        }
        Look(scene, "Saturn", 200);
        Assert.Equal(RingCatalog.For("699")!.Note, scene.RingNote);
        // Between the planet and its rings, looking at the ground: none is in view.
        Look(scene, "Uranus", 3000);
        Assert.Equal("", scene.RingNote);
        // Within Jupiter's faint outer ring, looking along it: the bright one is out of view, and still something has to be said.
        var jupiter = scene.System!.Find("Jupiter")!;
        scene.SetOrigin(jupiter);
        var turn = PlanetRings.AxesAt((Core.Bodies.Planet)jupiter, scene.Utc);
        Vector3d from = turn * new Vector3d(200_000, 0, 4000), look = (turn * new Vector3d(-0.02, 1, -0.2)).Normalized();
        var side = Vector3d.Cross(look, turn * new Vector3d(0, 0, 1)).Normalized();
        scene.Camera.Place(from, look, Vector3d.Cross(side, look));
        scene.Update(SceneContentTests.Date);
        Assert.Equal(RingCatalog.For("599")!.Note, scene.RingNote);
    }
}
