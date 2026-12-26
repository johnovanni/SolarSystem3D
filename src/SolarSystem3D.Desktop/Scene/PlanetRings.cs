using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>Decides which rings are in the picture, how they lie, and what has to be said of how they are drawn.</summary>
internal static class PlanetRings
{
    /// <summary>A planet is this wide in the view when its thin or brightened rings begin to show, and when they show fully: smaller they would run into one bright patch. Saturn's show from the first size on.</summary>
    private const double FadeFrom = 60, FadeUntil = 120, SaturnFrom = 1;
    /// <summary>A planet is at least this wide when a note says how its rings are drawn.</summary>
    private const double NoteFrom = 150;

    public static (List<(Planet Planet, Rings Rings)> Rings, string Note) Of(SceneContent scene)
    {
        List<(Planet, Rings)> all = [];
        string note = "";
        double widest = NoteFrom;
        foreach (var planet in scene.System!.Planets)
        {
            if (RingCatalog.For(planet.Id) is not { } system) continue;
            double scale = GlobeLayers.DrawScale(planet, scene.Options.BodyScale), size = scene.PixelsAcross(2 * planet.RadiusKm * scale, scene.At(planet));
            double part = system.Look == RingLook.AsTheyAre ? size > SaturnFrom ? 1 : 0 : Math.Clamp((size - FadeFrom) / (FadeUntil - FadeFrom), 0, 1);
            if (part == 0 || !scene.Camera.Sees(scene.At(planet), system.OuterKm * scale)) continue;
            var (equator, polar) = GlobeCatalog.TryGet(planet.Id, out var globe) ? (globe.EquatorialKm, globe.PolarRatio) : (planet.RadiusKm, 1);
            var rings = new Rings(system, scene.At(planet), scale, AxesAt(planet, scene.Utc), equator, polar, scene.JdTT) { Part = part, LineDots = scene.DotsPerPixel };
            all.Add((planet, rings));
            if (size >= widest && system.Note != "" && IsInView(rings, scene.Camera)) (note, widest) = (system.Note, size);
        }
        return (all, note);
    }

    /// <summary>The plane of the planet's equator, with the pole that the planet turns eastward around: the pole of the globe, or the opposite one.</summary>
    public static Matrix3d AxesAt(Planet planet, DateTime utc)
    {
        var (ra, dec) = planet.Pole;
        if (GlobeCatalog.TryGet(planet.Id, out var globe))
        {
            var pole = globe.Rotation.BodyFixedToEcliptic(utc) * new Vector3d(0, 0, 1);
            if (Vector3d.Dot(pole, Frames.PoleVector(ra, dec)) < 0) pole = -pole;
            pole = Frames.EclipticFromEquatorial.Transpose() * pole;
            (ra, dec) = (Math.Atan2(pole.Y, pole.X) / Frames.Deg, Math.Asin(Math.Clamp(pole.Z, -1, 1)) / Frames.Deg);
        }
        return Frames.EclipticFromPlaneWithPole(ra, dec);
    }

    /// <summary>Whether some of the brightest ring is in the picture and not behind the planet, or wide rings lie behind some of the places that are looked at: near a faint one it can fill the view.</summary>
    private static bool IsInView(Rings r, ViewCamera camera)
    {
        double brightest = r.System.Narrow.Count > 0 ? r.System.Narrow[^1].SemiMajorKm : r.System.Bands.MaxBy(b => b.Tau)!.OuterKm, ball = r.EquatorialKm * r.Scale;
        bool Clear(Vector3d way) // from the eye to a place, past the planet
        {
            var middle = r.Km - camera.EyeKm;
            return (way * Math.Clamp(Vector3d.Dot(middle, way) / way.LengthSquared, 0, 1) - middle).Length > ball;
        }
        for (int k = 0; k < 120; k++)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * k / 120);
            var place = r.Km + r.Turn * new Vector3d(cos, sin, 0) * (brightest * r.Scale);
            if (camera.Project(place) is { } at && camera.IsInPicture(at) && Clear(place - camera.EyeKm)) return true;
        }
        if (r.System.Bands.Count == 0) return false;
        var pole = r.Turn * new Vector3d(0, 0, 1);
        for (int k = 0; k < 15; k++)
        {
            var way = camera.WayTo(camera.Width * (k % 5 + 0.5) / 5, camera.Height * (k / 5 + 0.5) / 3);
            double far = Vector3d.Dot(r.Km - camera.EyeKm, pole) / Vector3d.Dot(way, pole);
            if (!(far > 0) || double.IsInfinity(far)) continue;
            double km = (camera.EyeKm + way * far - r.Km).Length / r.Scale;
            if (km >= r.System.Bands[0].InnerKm && km <= r.System.Bands[^1].OuterKm && Clear(way * far)) return true;
        }
        return false;
    }
}
