using System.ComponentModel;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>
/// The telescope, and the views that "Show it" opens. For an eclipse the camera stands before the side where the shadow falls. For a planet before the Sun it stands just above the ground of the body from which that is seen,
/// where the Sun is overhead, and looks at the Sun through the telescope. In both the bodies have their true sizes. What was before comes back when one leaves the view.
/// </summary>
internal sealed class SkyStage
{
    private const double AuKm = GlobeGeometry.AuKm;
    /// <summary>How much of the smaller side of the view the Sun, the Earth or the Moon fills.</summary>
    private const double SunPart = 0.7, GlobePart = 0.62;
    /// <summary>The eye above the ground, in radii from the middle: above the Earth's air, and near enough that the camera looks round as on the ground (<see cref="ViewCamera"/>).</summary>
    private const double EyeRadii = 1.06;
    private static readonly double Widest = Math.Tan(ViewCamera.DefaultFieldOfView * Math.PI / 360);

    private readonly MainViewModel _vm;
    private readonly SceneContent _scene;
    private readonly SceneController _control;
    private (CelestialBody Origin, ViewPose Pose, double Telescope, double BodySize, bool Moons, TimeRate Rate, double? Auto)? _before;
    private TimeRate? _rate; // the one that this chose
    private bool _aims, _moving;

    public SkyStage(MainViewModel vm, SceneContent scene, SceneController control)
    {
        (_vm, _scene, _control) = (vm, scene, control);
        vm.Sky.ShowRequested += (_, view) => Show(view);
        vm.Sky.LeaveRequested += (_, _) => Leave(goBack: true);
        vm.Display.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DisplayOptions.Telescope)) scene.Camera.FieldOfView = 2 * Math.Atan(Widest / Math.Clamp(vm.Display.Telescope, 1, DisplayOptions.StrongestTelescope)) * 180 / Math.PI;
        };
    }

    /// <summary>How many times slower the picture turns under the mouse than without the telescope.</summary>
    public double Slower => Widest / Math.Tan(_scene.Camera.FieldOfView * Math.PI / 360);

    /// <summary>A planet before the Sun is watched. The wheel then makes the telescope stronger: going nearer would show nothing.</summary>
    public bool IsWatching => _scene.Watched is not null;

    public void Enlarge(double notches) => _vm.Display.Telescope = Math.Clamp(_vm.Display.Telescope * Math.Pow(WheelZoom.StepFactor, -notches), 1, DisplayOptions.StrongestTelescope);

    /// <summary>The user turns the camera: it no longer follows the Sun by itself.</summary>
    public void LetGo() => _aims = false;

    // ------------------------------------------------------------------ showing

    private void Show(SkyView view)
    {
        if (_scene.System is not { } system) return;
        var (display, clock) = (_vm.Display, _vm.Clock);
        _before ??= (_scene.Origin!, _control.WhereItGoes, display.Telescope, display.BodyScale, display.ShowMoons, clock.Rate, clock.AutoSecondsPerSecond);
        _moving = true;
        try
        {
            _control.Missions.HandOver();
            (display.BodyScale, display.ShowMoons) = (1, true); // without the Moon there is no eclipse
            clock.IsRunning = false;
            clock.Utc = view.StartUtc;
            clock.Rate = _rate = view.Rate;
            clock.IsReversed = false;
            var crossing = view.Of as Crossing;
            _scene.Watched = crossing;
            _control.MakeOrigin(crossing?.From ?? ((Eclipse)view.Of).On);
            _aims = crossing is not null;
            if (crossing is not null)
            {
                double sun = Math.Asin(ShadowCasters.SunKm / (crossing.From.Position.Length * AuKm)), smaller = Math.Min(1, (double)_scene.Camera.Height / _scene.Camera.Width);
                display.Telescope = Math.Clamp(Widest * SunPart * smaller / Math.Tan(sun), 1, DisplayOptions.StrongestTelescope);
                Aim();
            }
            else
            {
                display.Telescope = 1;
                _control.FlyTo(Before((Eclipse)view.Of, system), SceneController.FlySeconds);
            }
            clock.IsRunning = true;
        }
        finally { _moving = false; }
        _vm.Sky.IsShowing = true;
    }

    /// <summary>Before the side of the Earth where the shadow falls, or the side of the Moon that is seen from the Earth.</summary>
    private ViewPose Before(Eclipse e, Core.SolarSystem system)
    {
        var body = e.On;
        Vector3d way;
        if (body.Id == ShadowCasters.MoonId) way = system.Find("Earth")!.PositionAt(e.Jd) - body.PositionAt(e.Jd);
        else
        {
            // Between the side of the Sun and the place on the ground where the most of the Sun is covered: that can be near the edge of the Earth as the Sun sees it.
            var axis = ShadowCasters.AxisOf(system.Find("Moon")!, body, e.Jd);
            var aside = (axis.Km + axis.Way * axis.AlongKm) * (1 / body.RadiusKm);
            double off = aside.Length;
            if (off > 1) (aside, off) = (aside * (1 / off), 1);
            way = aside - axis.Way * (Math.Sqrt(1 - off * off) + 1);
        }
        way = way.Normalized();
        var camera = _scene.Camera;
        double dots = camera.Width / 2.0 / Widest;
        return ViewPose.At(Math.Atan2(way.Y, way.X) * 180 / Math.PI, Math.Asin(way.Z) * 180 / Math.PI, 2 * _scene.DrawnRadius(body) * dots / (GlobePart * Math.Min(camera.Width, camera.Height)));
    }

    /// <summary>For each picture, after the bodies have moved: the eye goes with the body it stands on, and stays with the Sun; or with the planet before it, once the telescope shows only a part of the Sun.</summary>
    public void Aim()
    {
        if (!_aims || _scene.Watched is not { } watched) return;
        var camera = _scene.Camera;
        var toSun = _scene.At(_scene.System!.Sun);
        var up = toSun.Normalized();
        double eye = _scene.DrawnRadius(watched.From) * EyeRadii;
        camera.Pose = new(Math.Atan2(up.Y, up.X) * 180 / Math.PI, Math.Asin(up.Z) * 180 / Math.PI, eye, new(0, 0, 1), new(0, 1, 0));
        double sun = 2 * ShadowCasters.SunKm / toSun.Length, seen = 2 * Math.Tan(camera.FieldOfView * Math.PI / 360) * Math.Min(1, (double)camera.Height / camera.Width);
        double part = Math.Clamp((1.1 - seen / sun) / 0.6, 0, 1);
        if (part == 0) return;
        var toBody = (_scene.At(watched.Body) - camera.EyeKm).Normalized();
        var look = (up * (1 - part) + toBody * part).Normalized();
        camera.Place(camera.EyeKm, look, (camera.UpKm - look * Vector3d.Dot(camera.UpKm, look)).Normalized());
    }

    // ------------------------------------------------------------------ leaving

    /// <summary>The camera goes to a body, by the user's wish or a mission's.</summary>
    public void Centering(CelestialBody body)
    {
        if (_moving) return;
        if (body != _scene.Origin) _vm.Display.Telescope = 1;
        Leave(goBack: false);
    }

    /// <summary>What "Show it" changed is as it was before; but what the user has changed since then stays.</summary>
    /// <param name="goBack">The camera goes back to where it was too.</param>
    public void Leave(bool goBack)
    {
        if (_before is not { } before) return;
        (_before, _aims, _scene.Watched, _vm.Sky.IsShowing) = (null, false, null, false);
        var (display, clock) = (_vm.Display, _vm.Clock);
        if (display.BodyScale == 1) display.BodyScale = before.BodySize;
        display.ShowMoons = before.Moons;
        if (clock.Rate == _rate) (clock.Rate, clock.AutoSecondsPerSecond) = (before.Rate, before.Auto);
        display.Telescope = goBack ? before.Telescope : 1;
        _control.UpdateBodies(); // the planet that was watched is where it is again
        if (!goBack) return;
        if (before.Origin is Spacecraft)
        {
            if (_vm.Missions.IsOn) _vm.Missions.RideAlongCommand.Execute(null);
            else _control.ResetView();
            return;
        }
        _control.MakeOrigin(_scene.System!.Current(before.Origin) ?? _scene.System.Sun);
        _scene.Camera.Pose = before.Pose;
        display.Telescope = before.Telescope;
    }
}
