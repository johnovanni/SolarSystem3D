using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Missions;

/// <summary>What <see cref="MissionCamera"/> needs of an app: its camera, its scene and the lines of the mission. Places are in AU from the body in the middle.</summary>
internal interface IMissionStage
{
    SolarSystem? System { get; }

    // the camera
    /// <summary>The camera as it is on the screen now. Reading it twice gives the same to the last bit, if nothing has moved it.</summary>
    CameraPose Pose { get; set; }
    /// <summary>Where a move of the app's own will end; as <see cref="Pose"/> without one.</summary>
    CameraPose Goal { get; }
    /// <summary>The app moves the camera to a place of its own choice: after a turn of the wheel or a click on the cube. Not the turning on after a drag.</summary>
    bool IsMoving { get; }
    /// <summary>Ends all moves of the app's own, also the turning on after a drag. The camera stays where it is on the screen.</summary>
    void Freeze();
    double Width { get; }
    double Height { get; }
    /// <summary>Tangent of half the view's width as an angle.</summary>
    double TanHalfWidth { get; }
    /// <summary>How much of the top of the picture is kept free for the messages, in the units of <see cref="Height"/>.</summary>
    double MessageHeight => RideCamera.MessageHeight(Width);

    // the scene
    CelestialBody? Center { get; }
    /// <summary>What the next turn of the wheel goes toward.</summary>
    CelestialBody? ZoomToward { get; set; }
    /// <summary>Puts a body in the middle. Nothing visibly moves.</summary>
    /// <param name="update">False leaves the bodies where they were last, though the clock may have moved on.</param>
    void CenterOn(CelestialBody body, bool update = true);
    /// <summary>Puts a body in the middle, and the camera where it is told.</summary>
    void PutInTheMiddle(CelestialBody body, CameraPose view);
    /// <summary>Moves the bodies to the clock's date.</summary>
    void UpdateBodies();
    void ResetLapse();
    /// <summary>Back to the overview.</summary>
    void ResetView();
    double GreatestKm(CelestialBody body);
    /// <summary>Straight above a place in or just over the ground of a small world: the nearest place that is clear of it by a part of its greatest radius. Null if the place is clear.</summary>
    Vector3d? AboveShape(CelestialBody world, Vector3d at, double clearRadii);
    /// <summary>What to say about a map in view that has black areas, or nothing.</summary>
    string MapNote { get; }

    // the mission
    void Show(Spacecraft craft, PathFrame frame, LandingView? landing, IReadOnlyList<Spacecraft> others);
    void Hide();
    PathFrame PathFrame { get; set; }
    string? PathFrameBodyId { get; }
    bool PathTurnsWithTheGround { get; }
    IReadOnlyList<string> PassedAsteroids { get; set; }
    /// <summary>The ids of all worlds of the mission. The orbits of the small ones among them are drawn.</summary>
    IReadOnlyList<string> MissionWorlds { get; set; }
    (Spacecraft Craft, OrbitFrame Frame, PathExtent Extent)? WholeOrbits { get; set; }
}
