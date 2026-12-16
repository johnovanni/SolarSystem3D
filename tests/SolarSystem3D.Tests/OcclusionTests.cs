using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Tests;

public class OcclusionTests
{
    private static readonly Vector3d Eye = new(0, 0, 0);
    private static readonly Sphere Earth = new(new Vector3d(10, 0, 0), 1);

    [Fact]
    public void PointBehindSphere_IsHidden()
    {
        Assert.True(Occlusion.IsHidden(Eye, new Vector3d(100, 0.5, 0), new[] { Earth })); // "Uranus is not on Earth"
    }

    [Fact]
    public void PointBesideOrInFrontOfSphere_IsNotHidden()
    {
        Assert.False(Occlusion.IsHidden(Eye, new Vector3d(100, 20, 0), new[] { Earth }));   // passes well clear
        Assert.False(Occlusion.IsHidden(Eye, new Vector3d(5, 0, 0), new[] { Earth }));      // between the eye and the sphere
        Assert.False(Occlusion.IsHidden(Eye, new Vector3d(100, 0.5, 0), Array.Empty<Sphere>()));
    }

    [Fact]
    public void SpheresOwnCentreAndSurface_AreNotHiddenByIt()
    {
        Assert.False(Occlusion.IsHidden(Eye, Earth.Centre, new[] { Earth }));               // a body's own label
        Assert.False(Occlusion.IsHidden(Eye, new Vector3d(9, 0, 0) * 1.001, new[] { Earth })); // a feature dot on the near side
    }

    [Fact]
    public void JustPastTheLimb_IsNotHidden_JustInside_IsHidden()
    {
        // From the eye at the origin, Earth's limb is at an angle asin(1/10) from its centre.
        double limb = Math.Asin(0.1);
        Vector3d At(double angle) => new(1000 * Math.Cos(angle), 1000 * Math.Sin(angle), 0);
        Assert.False(Occlusion.IsHidden(Eye, At(limb * 1.01), new[] { Earth }));
        Assert.True(Occlusion.IsHidden(Eye, At(limb * 0.99), new[] { Earth }));
    }

    /// <summary>
    /// A landing place on a turning, flattened ball goes out of sight once and comes back once, exactly at the edge, also if it lies a hair under or over the
    /// ground. What is above the ground can still be seen when the ground below it cannot.
    /// </summary>
    [Theory]
    [InlineData(-1e-5)]
    [InlineData(0)]
    [InlineData(1e-5)]
    public void APlaceOnTheGroundIsHiddenFromTheEdgeOn(double height)
    {
        var pole = new Vector3d(0.3, 0.4, Math.Sqrt(0.75));
        Vector3d a = Vector3d.Cross(pole, new Vector3d(1, 0, 0)).Normalized(), b = Vector3d.Cross(pole, a);
        var eye = new Vector3d(5, 0, 0);
        const double ratio = 0.9, latitude = 0.4;
        int changes = 0;
        bool? last = null;
        for (int k = 0; k < 20_000; k++)
        {
            double turn = k * Math.Tau / 20_000;
            var place = ((a * Math.Cos(turn) + b * Math.Sin(turn)) * Math.Cos(latitude) + pole * (ratio * Math.Sin(latitude))) * (1 + height);
            bool hidden = Occlusion.IsOverTheHorizon(eye, place, new Sphere(Vector3d.Zero, 1), pole, ratio);
            if (last is { } before && before != hidden) changes++;
            last = hidden;
            // The ground's own direction up, from the shape x² + y² + (z / ratio)² = 1.
            double along = Vector3d.Dot(place, pole);
            var up = (place - pole * along + pole * (along / (ratio * ratio))).Normalized();
            double camera = Vector3d.Dot((eye - place).Normalized(), up);
            if (Math.Abs(camera) > 0.01) Assert.Equal(camera < 0, hidden);
        }
        Assert.Equal(2, changes);
        Vector3d beyond = new(-0.2, Math.Sqrt(1 - 0.04), 0), ball = Vector3d.Zero;
        Assert.True(Occlusion.IsOverTheHorizon(eye, beyond, new Sphere(ball, 1), pole, 1));
        Assert.False(Occlusion.IsOverTheHorizon(eye, beyond * 1.2, new Sphere(ball, 1), pole, 1));
    }

    /// <summary>Saturn's poles are a tenth nearer its center than its equator, so a spacecraft just over a pole is in plain view.</summary>
    [Fact]
    public void AFlattenedBallHidesOnlyWhatIsBehindItsOwnShape()
    {
        var pole = new Vector3d(0, 0.6, 0.8);
        var across = new Vector3d(0, 0.8, -0.6); // in the equator's plane, seen from the side
        bool Hidden(Vector3d offset, double ratio = 0.9) =>
            Occlusion.IsHidden(new Vector3d(-1e6, 0, 0), new Vector3d(5, 0, 0) + offset, new Sphere(Vector3d.Zero, 1), pole, ratio);

        Assert.False(Hidden(pole * 0.95));  // over the pole: outside the flattened shape
        Assert.True(Hidden(pole * 0.95, 1)); // a round ball would have hidden it
        Assert.True(Hidden(pole * 0.89));
        Assert.True(Hidden(across * 0.99));
        Assert.False(Hidden(across * 1.01));
        Assert.False(Occlusion.IsHidden(new Vector3d(-1e6, 0, 0), new Vector3d(-5, 0, 0), new Sphere(Vector3d.Zero, 1), pole, 0.9)); // in front
    }

    [Fact]
    public void FeatureMinCos_MatchesTheOldValueFarAway_AndTheHorizonClose()
    {
        // Far away the visible cap is a hemisphere; names stop 12° short of its edge, as the fixed 0.2 did (~78°).
        Assert.Equal(Math.Cos(78 * Math.PI / 180), FeatureNames.MinCosForCamera(1e9), 6);
        // At 1.5 radii the horizon is acos(1/1.5) = 48.19° from the point below the camera; names stop at 36.19°.
        Assert.Equal(Math.Cos((Math.Acos(1 / 1.5) * 180 / Math.PI - 12) * Math.PI / 180), FeatureNames.MinCosForCamera(1.5), 9);
        Assert.True(FeatureNames.MinCosForCamera(1.5) > 1 / 1.5, "every name is on the visible side of the horizon");
        Assert.Equal(1, FeatureNames.MinCosForCamera(1.02), 9); // horizon 11.5° away, under the 12° margin: no names
        Assert.Equal(1, FeatureNames.MinCosForCamera(0.5), 9);  // camera inside: none
    }
}
