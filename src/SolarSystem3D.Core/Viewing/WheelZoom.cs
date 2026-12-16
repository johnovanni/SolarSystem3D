namespace SolarSystem3D.Core.Viewing;

/// <summary>
/// Mouse-wheel zoom for the 3D view. The app does this itself instead of leaving it to HelixToolkit, whose zoom stops
/// once the camera is within sqrt(1e-5) scene units of the point it zooms toward. The scene is in AU, so that limit is
/// about 473,000 km: Earth could never be more than about 60 px across, and the Moon's map never loaded.
/// </summary>
public static class WheelZoom
{
    /// <summary>Distance factor for one wheel notch (delta 120) toward the target; about what HelixToolkit gave.</summary>
    public const double StepFactor = 0.88;

    /// <summary>Closest approach to the centred body, as a multiple of its drawn radius: half a radius above the surface, where
    /// the 4096-pixel maps are still reasonably sharp.</summary>
    public const double SurfaceMargin = 1.5;

    /// <summary>Farthest camera distance (AU). The whole path of Voyager 1 needs about 750 by 2050, and the wheel can go well beyond that.</summary>
    public const double MaxDistanceAu = 2000;

    /// <summary>
    /// The camera's new distance from its target after a wheel turn of <paramref name="wheelDelta"/> (positive = toward the
    /// target, 120 per notch). Zooming in stops at <paramref name="minDistance"/> and zooming out at <paramref name="maxDistance"/>;
    /// neither ever moves the camera the other way, so a camera already past a limit stays where it is.
    /// </summary>
    public static double NewDistance(double distance, int wheelDelta, double minDistance, double maxDistance = MaxDistanceAu)
    {
        if (wheelDelta == 0 || double.IsNaN(distance) || double.IsNaN(minDistance) || double.IsNaN(maxDistance)) return distance;
        double next = distance * Math.Pow(StepFactor, wheelDelta / 120.0);
        return wheelDelta > 0
            ? Math.Min(distance, Math.Max(next, minDistance))
            : Math.Max(distance, Math.Min(next, maxDistance));
    }
}
