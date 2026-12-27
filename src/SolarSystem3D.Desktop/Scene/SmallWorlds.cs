using System.Diagnostics.CodeAnalysis;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>The worlds with a measured shape as they are drawn: their triangles for the card, their maps, their dust, and what has to be said of them.</summary>
internal static class SmallWorlds
{
    private static readonly Rgb DustColor = new(255, 247, 237); // that of sunlight a little reddened
    private static readonly Dictionary<string, (ShapeMesh Mesh, double InnerKm)> Made = [];

    /// <summary>The bodies with a measured shape and a known spin.</summary>
    public static bool Has(CelestialBody body, [NotNullWhen(true)] out SmallWorld? world) =>
        SmallWorldCatalog.TryGet(body.Id, out world) && world is { Shape: not null, Spin: not null } || (world = null) is not null;

    /// <summary>From its middle to its farthest point, in km; for a ball its radius.</summary>
    public static double GreatestKm(CelestialBody body) => Has(body, out var world) ? world.Shape!.GreatestRadiusKm : body.RadiusKm;

    /// <summary>Whether a shape can be drawn at once. If not, it is made ready on another thread, and until then the world is a ball.</summary>
    public static bool IsReady(BodyShape shape)
    {
        if (shape.IsPrepared) return true;
        _ = SmallWorldCatalog.PrepareShapes();
        return false;
    }

    public static ShapeMesh MeshOf(SmallWorld world) => MadeOf(world).Mesh;

    /// <summary>The radius of the largest ball about its middle that is all inside it.</summary>
    public static double InnerKm(SmallWorld world) => MadeOf(world).InnerKm;

    private static (ShapeMesh Mesh, double InnerKm) MadeOf(SmallWorld world)
    {
        if (!Made.TryGetValue(world.Id, out var made))
            Made[world.Id] = made = (new(world.Shape!.CornersKm, world.Shape.CornerNormals(), world.Shape.Triangles), Math.Max(0, -world.Shape.HeightKm(Vector3d.Zero)));
        return made;
    }

    /// <summary>Those with a map, described as the globes are.</summary>
    public static IReadOnlyList<GlobeSpec> Maps { get; } =
    [
        .. SmallWorldCatalog.All.Where(w => w is { Map: not null, Shape: not null, Spin: not null }).Select(w => new GlobeSpec(w.Id, w.Name, w.Map!.File, w.Spin!, w.Shape!.GreatestRadiusKm,
            w.Shape.CornersKm.Max(c => Math.Abs(c.Z)), w.Map.Caption, w.Map.Credit, w.Map.FeatureFile, HasBlackAreas: true)),
    ];
    public static IReadOnlyDictionary<string, GlobeSpec> MapsById { get; } = Maps.ToDictionary(m => m.BodyId);
    public static GlobeSpec? MapOf(SmallWorld world) => MapsById.GetValueOrDefault(world.Id);

    /// <summary>The dust about a comet that is active on this date, or null.</summary>
    /// <param name="part">How much of it is seen, from 0 to 1, so that it can come in softly.</param>
    public static Dust? DustOf(CelestialBody body, SmallWorld world, double part) =>
        world.HazeKm / world.Shape!.GreatestRadiusKm * SmallWorld.HazeAt(body.Position.Length) * part is > 0 and var light ? new(light, DustColor) : null;

    /// <summary>What has to be said of the largest in view of whose shape little is known, and of dust that is drawn; or nothing.</summary>
    public static string NoteOf(SceneContent scene)
    {
        string note = "";
        double widest = 0;
        foreach (var (_, world, shape) in scene.Shapes)
        {
            double wide = scene.PixelsAcross(2 * shape.RadiusKm, shape.Km);
            if (wide <= widest) continue;
            List<string> parts = [];
            if (world.Doubt is { } doubt && wide >= GlobeThresholds.TerminatorPx && scene.Camera.Sees(shape.Km, shape.RadiusKm)) parts.Add(doubt.At(scene.JdTT));
            if (shape.Dust is not null) parts.Add($"The dust of {world.Name} is drawn as a haze. How bright that is was chosen, and its tail is not shown");
            if (parts.Count > 0) (note, widest) = (string.Join(". ", parts), wide);
        }
        return note;
    }
}

/// <summary>A world with its shape in the picture, for what it hides. All in its own axes and its own km.</summary>
internal readonly struct ShapeInView(SmallWorld world, Shape shape, Vector3d eyeKm)
{
    public Shape Shape { get; } = shape;
    public BodyShape Body { get; } = world.Shape!;
    public Vector3d Eye { get; } = shape.Turn.Transpose() * (eyeKm - shape.Km) * (1 / shape.Scale);

    /// <summary>A place in the picture as the world itself counts it.</summary>
    public Vector3d Own(Vector3d km) => Shape.Turn.Transpose() * (km - Shape.Km) * (1 / Shape.Scale);
    public Vector3d InThePicture(Vector3d own) => Shape.Km + Shape.Turn * own * Shape.Scale;

    /// <summary>
    /// Whether the ground is between the eye and a place. What is inside the world is not hidden by it, and never its own middle, which is outside the ground of a world of two lobes such as Arrokoth.
    /// </summary>
    /// <param name="onTheGround">The place is on its ground, which does not hide it then right there.</param>
    public bool Hides(Vector3d km, bool onTheGround = false)
    {
        var to = Own(km);
        double greatest = Body.GreatestRadiusKm;
        if (!onTheGround && (to.Length < 1e-6 * greatest || to.Length < greatest && Body.HeightKm(to) < 0) || Eye.Length < greatest && Body.HeightKm(Eye) < 0) return false;
        return Body.IsBetween(Eye, to, (onTheGround ? 0.01 : 0.001) * Math.Min(greatest, (to - Eye).Length));
    }

    /// <summary>How far it is to the ground in the picture along a way of length 1, or null beside it.</summary>
    public double? FarAlong(Vector3d way)
    {
        var own = Shape.Turn.Transpose() * way;
        double low = 0, high = Eye.Length + Body.GreatestRadiusKm;
        if (!Body.IsBetween(Eye, Eye + own * high)) return null;
        for (int k = 0; k < 40; k++)
        {
            double middle = (low + high) / 2;
            if (Body.IsBetween(Eye, Eye + own * middle)) high = middle; else low = middle;
        }
        return high * Shape.Scale;
    }
}
