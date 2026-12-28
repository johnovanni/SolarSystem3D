using System.Windows;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>No craft shows through a planet or a moon, in any mission with several.</summary>
public class CraftBehindTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    public static TheoryData<string> Ids
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var m in MissionCatalog.All.Where(m => m.Craft.Count > 1)) data.Add(m.Id);
            return data;
        }
    }

    /// <summary>At each event and some time after it, with each craft followed: the straight line from the camera to every marker on the screen does not go through a globe.</summary>
    [Theory]
    [MemberData(nameof(Ids))]
    public void NoMarkerShinesThroughAGlobe(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)));
        s.Vm.Clock.IsRunning = false;
        var globes = s.System.MajorBodies.Where(b => b.RadiusKm > 1000).ToList();
        int seen = 0;
        var wrong = new List<string>();
        foreach (var e in m.Events)
        {
            s.Vm.Clock.Utc = e.Utc;
            foreach (var craft in s.Missions.CraftChoices.ToList())
            {
                s.Missions.FollowCraftCommand.Execute(craft.Craft);
                foreach (double hours in new[] { 0, 0.4, 1, 5, 17, 30 })
                {
                    s.Vm.Clock.Utc = e.Utc.AddHours(hours);
                    s.Seconds(0.5);
                    Look($"{e.Name} + {hours} h with {s.Missions.Craft!.Name}");
                }
            }
        }
        output.WriteLine($"{seen} markers looked at");
        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Take(12)));

        void Look(string when)
        {
            var center = s.Controller.Center!.Position;
            var eye = center + new Vector3d(s.Camera.Position.X, s.Camera.Position.Y, s.Camera.Position.Z);
            var proj = new Rendering.Projector(s.Camera, s.Viewport.ActualWidth, s.Viewport.ActualHeight);
            foreach (var c in s.System.OtherCraft.Prepend(s.Missions.Craft!).Where(c => c.HasPosition && !c.IsLanded))
            {
                bool shown = c == s.Missions.Craft ? s.Controller.CraftMarker is not null : s.Controller.OtherCraftMarkers.Any(p => IsAt(p, c));
                if (!shown) continue;
                seen++;
                foreach (var b in globes)
                {
                    if (proj.PixelsPerRadian * 2 * b.RadiusKm / AuKm / (b.Position - eye).Length < 4) continue; // only a dot, in front of which a marker is never hidden
                    // Well inside, by 40 km or 1 in 200: the globes are flattened, and Galileo's probe sinks a little way into Jupiter.
                    double r = (b.RadiusKm - Math.Max(40, b.RadiusKm / 200)) / AuKm;
                    if (b.Name is "Saturn" or "Jupiter" or "Uranus" or "Neptune") r *= 0.9;
                    var way = c.Position - eye;
                    double t = Math.Clamp(Vector3d.Dot(b.Position - eye, way) / way.LengthSquared, 0, 1);
                    double miss = (eye + way * t - b.Position).Length;
                    if (miss < r && t < 1) wrong.Add($"{when} at {s.Vm.Clock.Utc:u}: {c.Name} shines through {b.Name}, {(r - miss) * AuKm:N0} km deep, camera {(eye - b.Position).Length * AuKm:N0} km and craft {(c.Position - b.Position).Length * AuKm:N1} km from its middle, marker {s.Controller.CraftMarker}, landing {c.Landing?.Place} {c.Landing?.HasGround}, still flying {s.Controller.Missions.IsFlying}");
                }
            }
        }

        bool IsAt(Point p, Spacecraft c)
        {
            var proj = new Rendering.Projector(s.Camera, s.Viewport.ActualWidth, s.Viewport.ActualHeight);
            var at = c.Position - s.Controller.Center!.Position;
            return proj.TryProject(new Point3D(at.X, at.Y, at.Z), out var q) && (p - q).Length < 0.5;
        }
    });
}
