using AstroCore.Astronomy;
using SolarSystem3D.App.Missions;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>The camera and the scene of this app, for the camera of the missions that it shares with the app for Windows.</summary>
internal sealed class MissionStage(SceneController control, SceneContent scene) : IMissionStage
{
    private const double AuKm = GlobeGeometry.AuKm;

    public SolarSystem? System => scene.System;

    // ------------------------------------------------------------------ the camera

    /// <summary>
    /// How long the look is, this camera does not know. It is given as that to the plane through the body in the middle, square to it: the distance when looking straight at the body, and in the whole
    /// path, which looks over it, what that view was made with.
    /// </summary>
    public CameraPose Pose
    {
        get
        {
            Vector3d eye = scene.Camera.EyeKm * (1 / AuKm), look = scene.Camera.LookKm;
            double ahead = -Vector3d.Dot(eye, look), far = eye.Length;
            return new(eye, look * (ahead > 1e-3 * far ? ahead : far), scene.Camera.UpKm);
        }
        set => scene.Camera.Place(value.Position * AuKm, value.Look, value.Up);
    }

    public CameraPose Goal
    {
        get
        {
            var now = scene.Camera.Pose;
            scene.Camera.Pose = control.WhereItGoes;
            var goal = Pose;
            scene.Camera.Pose = now;
            return goal;
        }
    }

    public bool IsMoving => control.IsOnItsWay;
    public void Freeze() => control.Freeze();
    public double Width => scene.Camera.Width / scene.DotsPerPixel;
    public double Height => scene.Camera.Height / scene.DotsPerPixel;
    /// <summary>Without the telescope: if the camera went farther away with it to have all in view, it would enlarge nothing.</summary>
    public double TanHalfWidth => Math.Tan(ViewCamera.DefaultFieldOfView * Math.PI / 360);

    public double MessageHeight => HeightOfMessages(Width) + control.MessageTop;

    /// <summary>As <see cref="RideCamera.MessageHeight"/>, for the letters of this app: the longest messages need one more line at some widths. In a wide picture it is the same.</summary>
    internal static double HeightOfMessages(double width) => width < 440 ? 192 : width < 480 ? 170 : width < 680 ? 158 : 118;

    // ------------------------------------------------------------------ the scene

    public CelestialBody? Center => scene.Origin;
    public CelestialBody? ZoomToward { get => control.ZoomToward; set => control.ZoomToward = value; }
    public void CenterOn(CelestialBody body, bool update = true) => control.CenterOn(body, update);

    public void PutInTheMiddle(CelestialBody body, CameraPose view)
    {
        scene.ReplaceOrigin(body);
        Pose = view;
    }

    public void UpdateBodies() => control.UpdateBodies();
    public void ResetLapse() => control.ResetLapse();
    public void ResetView() => control.ResetView();
    public double GreatestKm(CelestialBody body) => SmallWorlds.GreatestKm(body);
    public Vector3d? AboveShape(CelestialBody world, Vector3d at, double clearRadii) => scene.AboveShape(world, at * AuKm, clearRadii) is { } above ? above * (1 / AuKm) : null;
    public string MapNote => scene.BlackAreasInView?.MissingNote ?? "";

    // ------------------------------------------------------------------ the mission

    public void Show(Spacecraft craft, PathFrame frame, LandingView? landing, IReadOnlyList<Spacecraft> others) => scene.Mission.Show(craft, frame, landing, others);
    public void Hide() => scene.Mission.Hide();
    public PathFrame PathFrame { get => scene.Mission.Paths.Frame; set => scene.Mission.Paths.Frame = value; }
    public string? PathFrameBodyId => scene.Mission.Paths.FrameBodyId;
    public bool PathTurnsWithTheGround => scene.Mission.Paths.TurnsWithTheGround;
    public IReadOnlyList<string> MissionWorlds { get => scene.MissionWorlds; set => scene.MissionWorlds = value; }
    public IReadOnlyList<string> PassedAsteroids { get => scene.PassedAsteroids; set => scene.PassedAsteroids = value; }
    public (Spacecraft Craft, OrbitFrame Frame, PathExtent Extent)? WholeOrbits { get => scene.Mission.Paths.Orbits; set => scene.Mission.Paths.Orbits = value; }
}
