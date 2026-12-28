using System.Globalization;
using System.IO;
using System.Windows.Media.Media3D;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// What version 1.8.1 shows at every event of every mission, riding along and with the whole path: where the camera is, what is in the middle, and what the notes say. Both apps are to show the
/// same. The file was written by these tests in the code of 1.8.1 (423e86c), with SOLARSYSTEM3D_VIEWS_OUT set to a folder.
/// </summary>
public class ViewsOf181Tests
{
    public static TheoryData<string> Missions { get { var ids = new TheoryData<string>(); foreach (var m in MissionCatalog.All) ids.Add(m.Id); return ids; } }

    [Theory]
    [MemberData(nameof(Missions))]
    public void TheSameView(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)));
        var rows = new List<string>();
        for (int k = 0; k < m.Events.Count; k++)
        {
            s.Missions.GoToEventCommand.Execute(m.Events[k]);
            foreach (bool whole in new[] { false, true })
            {
                (whole ? s.Missions.WholePathCommand : s.Missions.RideAlongCommand).Execute(null);
                s.Seconds(4);
                var c = s.Camera;
                rows.Add(string.Join("\t", id, k, whole ? "whole path" : "ride along", s.Vm.Clock.Utc.ToString("O"), s.Controller.Center!.Name, Say(c.Position.X, c.Position.Y, c.Position.Z),
                    Say(c.LookDirection.X, c.LookDirection.Y, c.LookDirection.Z), Say(c.UpDirection.X, c.UpDirection.Y, c.UpDirection.Z),
                    string.Join(" / ", s.Missions.PathNote, s.Missions.OrbitsNote, s.Missions.DepthNote, s.Missions.SizeNote)));
            }
        }
        if (Environment.GetEnvironmentVariable("SOLARSYSTEM3D_VIEWS_OUT") is { Length: > 0 } folder)
        {
            File.WriteAllLines(Path.Combine(folder, id + ".tsv"), rows);
            return;
        }
        var then = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Data", "views-1.8.1.tsv")).Where(l => l.StartsWith(id + "\t")).ToList();
        Assert.Equal(then.Count, rows.Count);
        var wrong = then.Zip(rows, Difference).Where((d, k) => d is not null && !Mended.Any(m => then[k].StartsWith(m, StringComparison.Ordinal))).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {rows.Count} views differ\n{string.Join("\n", wrong.Take(6))}");
    });

    /// <summary>What was wrong in 1.8.1 and is not the same now: at its launch Chang'e 3 was just behind the edge of the Earth (SS-065).</summary>
    private static readonly string[] Mended = ["change3\t0\tride along\t"];

    private static string Say(double x, double y, double z) => string.Create(CultureInfo.InvariantCulture, $"{x:R} {y:R} {z:R}");
    private static Vector3D Read(string text) => text.Split(' ').Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray() is [var x, var y, var z] ? new(x, y, z) : throw new FormatException(text);

    /// <summary>One part in a million of the distance, and of a right angle.</summary>
    private static string? Difference(string then, string now)
    {
        var (a, b) = (then.Split('\t'), now.Split('\t'));
        string at = $"{a[0]}, event {a[1]}, {a[2]}";
        foreach (int k in new[] { 0, 1, 2, 3, 4, 8 }) if (a[k] != b[k]) return $"{at}: \"{a[k]}\" is now \"{b[k]}\"";
        double far = Read(a[6]).Length;
        double eye = (Read(a[5]) - Read(b[5])).Length / far, up = (Read(a[7]) - Read(b[7])).Length;
        var (look, looks) = (Read(a[6]), Read(b[6]));
        double turned = (look / look.Length - looks / looks.Length).Length;
        return eye < 1e-6 && up < 1e-6 && turned < 1e-6 ? null : string.Create(CultureInfo.InvariantCulture, $"{at}: the eye is off by {eye:E1} of the distance, the way it looks by {turned:E1}, up by {up:E1}");
    }
}
