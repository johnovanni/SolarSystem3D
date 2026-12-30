using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>Finds the shadows on the bodies in the picture, and what has to be said of them.</summary>
internal static class Shadows
{
    /// <summary>A body is this wide in the picture, in dots, when its shadows are worked out: on a smaller one they could not be seen.</summary>
    private const double From = 4;
    /// <summary>The Moon is at least this wide, in units of the window, when a note says that it is drawn brighter than it is.</summary>
    private const double NoteFrom = 60;

    /// <summary>The light on the Moon where the Earth covers all of the Sun: that which comes through the Earth's air. In truth it is far fainter, and changes from one eclipse to
    /// the next, from nearly black to a bright copper. This is a brick red, the middle of the scale of Danjon, as bright as an eye that is used to the dark has it.</summary>
    internal static readonly (double, double, double) RedLight = (0.105, 0.030, 0.014);

    /// <summary>What takes the sunlight from a body, or null. Moons that are switched off throw no shadows.</summary>
    /// <param name="km">Where it is in the picture, and how large it is drawn.</param>
    /// <param name="trueKm">The true radius of its equator.</param>
    public static Shading? Of(SceneContent scene, CelestialBody body, Vector3d km, double drawnKm, double trueKm)
    {
        if (!(scene.Camera.DotsAcross(2 * drawnKm, km) >= From) || !scene.Camera.Sees(km, drawnKm)) return null;
        var casters = CastersOn(scene, body);
        var rings = scene.Rings.FirstOrDefault(r => r.Planet == body).Rings;
        if (casters.Count == 0 && rings is null) return null;
        return new(trueKm, body.Position * -GlobeGeometry.AuKm, ShadowCasters.SunKm, [.. casters.Select(c => new Shade(c.Km, c.RadiusKm, c.Pole, c.PolarRatio, c.IsRed ? RedLight : null))]) { Rings = rings };
    }

    /// <summary>The part of the Sun that a small world sees, from 0 to 1: all of it is in the same light.</summary>
    public static double SunFor(SceneContent scene, CelestialBody body) => CastersOn(scene, body) is { Count: > 0 } casters ? ShadowCasters.OpenAt(body, casters, scene.JdTT) : 1;

    private static IReadOnlyList<ShadowCaster> CastersOn(SceneContent scene, CelestialBody body) => ShadowCasters.On(body, scene.JdTT, b => b is not NaturalSatellite || scene.Options.ShowMoons);

    /// <summary>What has to be said while the Moon is in view and goes through the Earth's full shadow, or nothing.</summary>
    public static string NoteOf(SceneContent scene)
    {
        foreach (var (body, _, globe) in scene.Globes)
        {
            if (body.Id != ShadowCasters.MoonId || globe.Shading?.Shades.Any(s => s.Rest is not null) != true || scene.PixelsAcross(2 * globe.RadiusKm, globe.Km) < NoteFrom) continue;
            var earth = body.Parent!;
            var axis = ShadowCasters.AxisOf(earth, body, scene.JdTT);
            double full = axis.FullKm(globe.Shading.Shades.First(s => s.Rest is not null).RadiusKm);
            var toSun = body.Position * -1;
            // Half of it is in the full shadow, and it is seen from the side that had the sunlight.
            if (axis.OffKm < full && Vector3d.Dot((scene.Camera.EyeKm - globe.Km).Normalized(), toSun.Normalized()) > 0) return "The Moon is in the Earth's shadow. Only light bent through the Earth's air reaches it. It is drawn brighter than it is.";
        }
        return "";
    }
}
