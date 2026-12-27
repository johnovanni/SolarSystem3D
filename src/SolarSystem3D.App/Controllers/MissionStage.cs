using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Missions;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Controllers;

/// <summary>WPF's camera and scene, for the camera of the missions that both apps share.</summary>
internal sealed class MissionStage(SceneController scene, SceneRenderer renderer, HelixViewport3D viewport) : IMissionStage
{
    private PerspectiveCamera Camera => (PerspectiveCamera)viewport.Camera!;

    public SolarSystem? System => scene.System;

    public CameraPose Pose
    {
        get => new(From((Vector3D)Camera.Position), From(Camera.LookDirection), From(Camera.UpDirection));
        set => (Camera.Position, Camera.LookDirection, Camera.UpDirection) = ((Point3D)To(value.Position), To(value.Look), To(value.Up));
    }

    public CameraPose Goal => new(From((Vector3D)(Point3D)Base(ProjectionCamera.PositionProperty)), From((Vector3D)Base(ProjectionCamera.LookDirectionProperty)),
        From((Vector3D)Base(ProjectionCamera.UpDirectionProperty)));

    private object Base(global::System.Windows.DependencyProperty property) => Camera.GetAnimationBaseValue(property);

    public bool IsMoving => Camera.HasAnimatedProperties;

    public void Freeze()
    {
        SceneController.FreezeCamera(Camera);
        viewport.CameraController?.StopSpin();
    }

    public double Width => viewport.ActualWidth;
    public double Height => viewport.ActualHeight;
    public double TanHalfWidth => Math.Tan(Camera.FieldOfView * Math.PI / 360); // WPF's FieldOfView is horizontal

    public CelestialBody? Center => scene.Center;
    public CelestialBody? ZoomToward { get => scene.ZoomToward; set => scene.ZoomToward = value; }
    public void CenterOn(CelestialBody body, bool update = true) => scene.CenterOn(body, update);

    public void PutInTheMiddle(CelestialBody body, CameraPose view)
    {
        Pose = view;
        renderer.SetOrigin(body);
    }

    public void UpdateBodies() => scene.UpdateBodies();
    public void Redraw() => scene.Redraw();
    public void ResetLapse() => scene.ResetLapse();
    public void ResetView() => scene.ResetView();
    public double GreatestKm(CelestialBody body) => renderer.GreatestKm(body);
    public Vector3d? AboveShape(CelestialBody world, Vector3d at, double clearRadii) => renderer.AboveShape(world, (Point3D)To(at), clearRadii) is { } above ? From((Vector3D)above) : null;
    public string MapNote => System?.Craft is null ? "" : renderer.MapNote; // without a mission the panel says it

    public void Show(Spacecraft craft, PathFrame frame, LandingView? landing, IReadOnlyList<Spacecraft> others) => renderer.ShowMission(craft, frame, landing, others);
    public void Hide() => renderer.HideMission();
    public PathFrame PathFrame { get => renderer.MissionFrame; set => renderer.MissionFrame = value; }
    public string? PathFrameBodyId => renderer.MissionFrameBodyId;
    public bool PathTurnsWithTheGround => renderer.MissionTurnsWithTheGround;
    public IReadOnlyList<string> PassedAsteroids { get => renderer.MissionAsteroids; set => renderer.MissionAsteroids = value; }
    public (Spacecraft Craft, OrbitFrame Frame, PathExtent Extent)? WholeOrbits { get => renderer.MissionOrbits; set => renderer.MissionOrbits = value; }

    private static Vector3d From(Vector3D v) => new(v.X, v.Y, v.Z);
    private static Vector3D To(Vector3d v) => new(v.X, v.Y, v.Z);
}
