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

    [Theory, MemberData(nameof(MissionQuarters.Of), 0, MemberType = typeof(MissionQuarters))] public void TheSameView1(string id) => Compare(id);
    [Theory, MemberData(nameof(MissionQuarters.Of), 1, MemberType = typeof(MissionQuarters))] public void TheSameView2(string id) => Compare(id);
    [Theory, MemberData(nameof(MissionQuarters.Of), 2, MemberType = typeof(MissionQuarters))] public void TheSameView3(string id) => Compare(id);
    [Theory, MemberData(nameof(MissionQuarters.Of), 3, MemberType = typeof(MissionQuarters))] public void TheSameView4(string id) => Compare(id);

    /// <summary>The missions that 1.8.1 did not have.</summary>
    private static readonly string[] Since = ["europa-clipper", "juice", "lucy", "psyche", "dart", "hera", "giotto"];

    private static void Compare(string id) => TestApp.OnUiThread(() =>
    {
        var then = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Data", "views-1.8.1.tsv")).Where(l => l.StartsWith(id + "\t")).ToList();
        Assert.Equal(Since.Contains(id), then.Count == 0);
        if (then.Count == 0) return;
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
        // The Apollo missions have one more event now, the splashdown: that of 1.8.1 with this name is "Into the air", at the same time.
        Assert.Equal(then.Count + (id.StartsWith("apollo", StringComparison.Ordinal) ? 2 : 0), rows.Count);
        var wrong = then.Zip(rows, (a, b) => Difference(a, b, m)).Where((d, k) => d is not null && !Mended.Any(x => then[k].StartsWith(x, StringComparison.Ordinal))).ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {rows.Count} views differ\n{string.Join("\n", wrong.Take(6))}");
    });

    /// <summary>
    /// What was wrong in 1.8.1 and is not the same now: at its launch Chang'e 3 was just behind the edge of the Earth (SS-065). Craft that came home to Earth were seen from the side that they had been
    /// launched to, mostly from behind Earth (SS-076). OSIRIS-REx's capsule comes down on the printed latitude as a map has it, a few kilometers away (SS-094).
    /// </summary>
    private static readonly string[] Mended = ["change3\t0\tride along\t", "artemis1\t4\tride along\t", "artemis2\t3\tride along\t", "change5\t10\tride along\t", "change6\t8\tride along\t", "osiris-rex\t7\tride along\t", "osiris-rex\t8\tride along\t",
        "apollo8\t5\tride along\t", .. new[] { "10", "11", "12", "13", "14", "15", "16", "17" }.Select(n => $"apollo{n}\t{MissionCatalog.All.Single(m => m.Id == "apollo" + n).Events.Count - 2}\tride along\t")];

    /// <summary>The path no longer turns with the ground after a landing, nor in the whole path (SS-074, SS-075), so the note no longer says so. The camera is where it was.</summary>
    private static bool TurnedWithTheGround(string[] then, Mission m) => then[8].Contains("turning with it", StringComparison.Ordinal) &&
        (then[2] == "whole path" || m.Craft.Any(c => c.Landing is { } site && DateTime.Parse(then[3], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) > site.TouchdownUtc.AddMinutes(5)));

    /// <summary>At a moon the path is as seen from the moon, no longer from its planet (SS-097), and the note says so.</summary>
    private static bool IsSeenFromTheMoon(string[] then, string[] now, Mission m) => then[2] == "ride along" &&
        m.Events[int.Parse(then[1], CultureInfo.InvariantCulture)] is { LookAtBodyId: { Length: 3 } id } && id[0] is >= '5' and <= '8' && !id.EndsWith("99", StringComparison.Ordinal) &&
        new[] { "Jupiter", "Saturn", "Neptune" }.Any(planet => now[8] == then[8].Replace(planet, MoonNames[id], StringComparison.Ordinal) && now[8] != then[8]);

    private static readonly Dictionary<string, string> MoonNames = new()
    {
        ["501"] = "Io", ["502"] = "Europa", ["503"] = "Ganymede", ["504"] = "Callisto", ["505"] = "Amalthea", ["602"] = "Enceladus", ["606"] = "Titan", ["609"] = "Phoebe", ["801"] = "Triton",
    };

    private static string Say(double x, double y, double z) => string.Create(CultureInfo.InvariantCulture, $"{x:R} {y:R} {z:R}");
    private static Vector3D Read(string text) => text.Split(' ').Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray() is [var x, var y, var z] ? new(x, y, z) : throw new FormatException(text);

    /// <summary>One part in a million of the distance, and of a right angle.</summary>
    private static string? Difference(string then, string now, Mission m)
    {
        var (a, b) = (then.Split('\t'), now.Split('\t'));
        string at = $"{a[0]}, event {a[1]}, {a[2]}";
        foreach (int k in new[] { 0, 1, 2, 3, 4, 8 }) if (a[k] != b[k] && !(k == 8 && (TurnedWithTheGround(a, m) || IsSeenFromTheMoon(a, b, m)))) return $"{at}: \"{a[k]}\" is now \"{b[k]}\"";
        double far = Read(a[6]).Length;
        double eye = (Read(a[5]) - Read(b[5])).Length / far, up = (Read(a[7]) - Read(b[7])).Length;
        var (look, looks) = (Read(a[6]), Read(b[6]));
        double turned = (look / look.Length - looks / looks.Length).Length;
        return eye < 1e-6 && up < 1e-6 && turned < 1e-6 ? null : string.Create(CultureInfo.InvariantCulture, $"{at}: the eye is off by {eye:E1} of the distance, the way it looks by {turned:E1}, up by {up:E1}");
    }
}
