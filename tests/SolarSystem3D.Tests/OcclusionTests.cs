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
