using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.App.Missions;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>Where the marks of a mission's craft are in the view, in units of the window: of the one that is followed, and of the others.</summary>
/// <param name="IsLanded">The craft that is followed stands on the ground, or struck it here: its mark has a short upright line then, as a pin in a map.</param>
/// <param name="LandingPlace">The place where it will land, while it comes down.</param>
/// <param name="FromTheLeft">It comes down to there from the left, as seen in the picture.</param>
internal readonly record struct MissionMarks(Point? Craft, IReadOnlyList<(Spacecraft Craft, Point At)> Others, bool IsLanded = false, Point? LandingPlace = null, bool FromTheLeft = true);

/// <summary>The spacecraft of the mission that is on, and their paths, in the picture.</summary>
internal sealed class MissionPicture
{
    private const double AuKm = GlobeGeometry.AuKm;
    /// <summary>How the lines are painted, the last one over the others. The widths are in units of the window.</summary>
    private static readonly (PathPart Part, Rgb Color, double Width)[] Lines =
    [
        (PathPart.Orbits, Palette.MissionOrbits, 1.2), (PathPart.Dashes, Palette.MissionOrbits, 1.2), (PathPart.Others, Palette.Mission, 1.2), (PathPart.Future, Palette.Mission, 1.2), (PathPart.Past, Palette.Mission, 3),
    ];
    /// <summary>A world that looks smaller than this is hidden by a mark that lies on it.</summary>
    private const double LostWorld = 24;

    private readonly SceneContent _scene;
    private LandingView? _landing;

    public MissionPicture(SceneContent scene)
    {
        _scene = scene;
        Paths = new(Draw);
    }

    public MissionPaths Paths { get; }

    /// <summary>
    /// Shows a spacecraft with its path, instead of any shown before, and has it move with the clock. If the one before is in the middle, this one takes its place there, and the camera keeps its
    /// place beside it.
    /// </summary>
    /// <param name="landing">Its landing, or null if it does not land.</param>
    /// <param name="others">The mission's other craft: each with its mark, its name and a thin path, but not followed.</param>
    public void Show(Spacecraft craft, PathFrame frame, LandingView? landing, IReadOnlyList<Spacecraft> others)
    {
        var system = _scene.System ?? throw new InvalidOperationException("There is no solar system yet.");
        (system.Craft, system.OtherCraft, _landing) = (craft, others, landing);
        if (_scene.Origin is Spacecraft) _scene.ReplaceOrigin(craft); // the one before stands still from now on
        Paths.Show(craft, frame, landing, others);
    }

    /// <summary>Takes it all away. If the craft is in the middle, put something else there first.</summary>
    public void Hide()
    {
        if (_scene.System is { } system) (system.Craft, system.OtherCraft) = (null, []);
        _landing = null;
        _scene.PassedAsteroids = _scene.MissionWorlds = [];
        Paths.Hide();
    }

    /// <summary>Brings the paths to the date of the picture. They are made for what the camera sees.</summary>
    public void Update()
    {
        var camera = _scene.Camera;
        Paths.Update(_scene.JdTT, _scene.Origin!.Position, new PathView(camera.EyeKm * (1 / AuKm), camera.DotsAcross(1, camera.EyeKm + camera.LookKm) / _scene.DotsPerPixel));
        LineFade? fade = Paths.Fade is { } f ? new(f.Center * AuKm, f.WholeAu * AuKm, f.GoneAu * AuKm) : null;
        foreach (var (part, color, width) in Lines)
            if (part is PathPart.Orbits or PathPart.Dashes) _scene.Layers.StyleLine(Id(part), color, width * _scene.DotsPerPixel);
            else _scene.Layers.StyleLine(Id(part), color, width * _scene.DotsPerPixel, Paths.Strength, fade);
    }

    private void Draw(PathPart part, Vector3d[] au)
    {
        if (au.Length == 0) { _scene.Layers.RemoveLine(Id(part)); return; }
        var km = new Vector3d[au.Length];
        for (int k = 0; k < km.Length; k++) km[k] = au[k] * AuKm;
        var (_, color, width) = Lines.First(l => l.Part == part);
        _scene.Layers.SetPieces(Id(part), km, color, width * _scene.DotsPerPixel);
    }

    /// <summary>They are painted in the order of these numbers.</summary>
    private static int Id(PathPart part) => SceneContent.Id(Part.Mission, (Array.FindIndex(Lines, l => l.Part == part) << 8) + (int)part);

    public MissionMarks Marks() => Marks(new Sight(_scene));

    public MissionMarks Marks(Sight sight)
    {
        if (_scene.System is not { Craft: { } craft } system) return new(null, []);
        List<(Spacecraft, Point)> others = [];
        foreach (var other in system.OtherCraft) if (sight.Visible(other) is { } there && !CoversItsWorld(other, there)) others.Add((other, there));
        var (at, place) = (sight.Visible(craft), LandingPlace(sight, craft));
        return new(at, others, craft.IsLanded || craft.IsWhereItStruck, place, place is not { } pin || ComesFromTheLeft(craft, at, pin));
    }

    /// <summary>Where to mark the place that the craft will land on, or null: only while it comes in, not where its world looks small or is switched off, and not on a planet with no ground.</summary>
    private Point? LandingPlace(Sight sight, Spacecraft craft) =>
        _landing?.IsComingDown(_scene.JdTT) == true && craft is { Lands: true, Landing: { } site } && _scene.WorldOf(site.BodyId) is { } world
            && _scene.Balls.Any(b => b.Body == world) && _scene.PixelsAcross(2 * _scene.DrawnRadius(world), _scene.At(world)) >= GlobeThresholds.NamesPx ? sight.Visible(site) : null;

    /// <summary>
    /// Whether the craft comes in from the left, as seen in the picture: the pin is to its right. When the two are nearly one above the other, the whole way down decides, so that the answer stays the
    /// same at the end.
    /// </summary>
    private bool ComesFromTheLeft(Spacecraft craft, Point? mark, Point pin)
    {
        if (mark is { } at && Math.Abs(pin.X - at.X) > 10) return pin.X > at.X;
        var km = _scene.At(craft);
        return _scene.Camera.Project(km) is { } now && _scene.Camera.Project(km + _landing!.IncomingAt(_scene.JdTT) * (0.01 * AuKm)) is { } later && later.X > now.X;
    }

    /// <summary>
    /// Whether the mark of a craft that is not followed would lie on the world that it is at, where that looks no larger than the mark. Its ring and name would take the place of the planet's own, and
    /// the planet is what there is to see from there.
    /// </summary>
    private bool CoversItsWorld(Spacecraft craft, Point at)
    {
        double jd = _scene.JdTT;
        string? id = craft.IsLanded ? craft.Landing!.BodyId : craft.IsWhereItStruck ? craft.StruckAt!.BodyId : craft.Track.Covers(jd) ? craft.Track.CenterIdAt(jd) : null;
        if (_scene.WorldOf(id) is not { } world || world is Star) return false;
        var middle = _scene.At(world);
        if (_scene.PixelsAcross(2 * world.RadiusKm * GlobeLayers.DrawScale(world, _scene.Options.BodyScale), middle) >= LostWorld || _scene.Camera.Project(middle) is not { } p) return false;
        double x = p.X / _scene.DotsPerPixel - at.X, y = p.Y / _scene.DotsPerPixel - at.Y;
        return x * x + y * y < LostWorld * LostWorld;
    }
}
