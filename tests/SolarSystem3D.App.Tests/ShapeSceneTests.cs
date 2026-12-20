using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>The small worlds in their measured shapes, visited without a mission.</summary>
public class ShapeSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    private static PerspectiveCamera Camera(TestWindow s) => (PerspectiveCamera)s.Viewport.Camera!;

    private static CelestialBody GoTo(TestWindow s, string id)
    {
        var body = s.Controller.System!.AllBodies.Single(b => b.Id == id);
        s.Vm.SelectedBody = body;
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.StopAnimations();
        s.Seconds(0.2);
        Assert.Same(body, s.Controller.Center);
        return body;
    }

    private static Projector Proj(TestWindow s) => new(Camera(s), s.Viewport.ActualWidth, s.Viewport.ActualHeight);

    /// <summary>Where the corners of the shape are on the screen, by the app's own axes and scale.</summary>
    private static List<System.Windows.Point> OnScreen(TestWindow s, CelestialBody body)
    {
        SmallWorldCatalog.TryGet(body.Id, out var world);
        var axes = s.Controller.ShapeAxes(body)!.Value;
        var proj = Proj(s);
        var center = body.Position - s.Controller.Center!.Position;
        var points = new List<System.Windows.Point>();
        foreach (var c in world!.Shape!.CornersKm)
        {
            var p = center + axes * c * (s.Vm.Display.BodyScale / AuKm);
            if (proj.TryProject(new Point3D(p.X, p.Y, p.Z), out var at)) points.Add(at);
        }
        return points;
    }

    /// <summary>Torifune and Apophis are plain balls, and the panel says so. A world with a shape has no shadows on itself, and a comet no haze: it says that too.</summary>
    [Fact]
    public void ThePanelSaysWhatIsNotShown() => TestApp.OnUiThread(() =>
    {
        var vm = TestApp.ViewModel(out var system);
        string Shape(string id)
        {
            vm.SelectedBody = system.AllBodies.Concat(system.PassedSmallBodies).First(b => b.Id == id);
            return TestApp.Rows(vm).Single(r => r.Label == "Shape").Value;
        }
        foreach (string id in new[] { "20098943", "20099942" }) Assert.Contains("plain ball", Shape(id));
        foreach (string id in new[] { "20000433", "20000004", "1000012" }) Assert.Contains("no shadows", Shape(id));
        Assert.Contains("haze", Shape("1000012"));
        Assert.DoesNotContain("haze", Shape("20000433"));
    });

    public static IEnumerable<object[]> Shaped => SmallWorldCatalog.All.Where(w => w.Shape is not null).Select(w => new object[] { w.Id });

    [Theory]
    [MemberData(nameof(Shaped))]
    public void AWorldWithAShapeIsDrawnWithIt(string id) => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        s.Vm.Clock.IsRunning = false;
        var body = s.Controller.System!.AllBodies.Single(b => b.Id == id);
        Assert.False(s.Controller.IsDrawnAsShape(body));
        GoTo(s, id);
        Assert.True(s.Controller.IsDrawnAsShape(body));
        // A quarter to the whole of the view's height: none is lost in the distance, and none sticks out.
        var at = OnScreen(s, body);
        double part = (at.Max(p => p.Y) - at.Min(p => p.Y)) / s.Viewport.ActualHeight;
        output.WriteLine($"{body.Name}: {100 * part:F0}% of the view's height");
        Assert.InRange(part, 0.2, 0.75);
        // Its own dot is gone. (A moon's stays: it is in the middle, where the moon hides it.)
        if (body is not NaturalSatellite) Assert.Equal((true, false), s.Controller.AsteroidShown(body));
        s.Vm.ResetViewCommand.Execute(null);
        s.StopAnimations();
        s.Seconds(0.2);
        if (body is not (NaturalSatellite or DwarfPlanet)) Assert.False(s.Controller.IsDrawnAsShape(body)); // those are in the scene all the time
    });

    /// <summary>Eros, Bennu, the comet and Phobos fill a quarter to two thirds of the view's height.</summary>
    [Theory]
    [InlineData("20000433")]
    [InlineData("20101955")]
    [InlineData("1000012")]
    [InlineData("401")]
    public void GoingToItShowsItLarge(string id) => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        s.Vm.Clock.IsRunning = false;
        var at = OnScreen(s, GoTo(s, id));
        Assert.InRange((at.Max(p => p.Y) - at.Min(p => p.Y)) / s.Viewport.ActualHeight, 0.25, 0.67);
        for (int k = 0; k < 60; k++) { s.Controller.Wheel(120); s.StopAnimations(); }
        s.Seconds(0.2);
        SmallWorldCatalog.TryGet(id, out var world);
        double km = ((Vector3D)Camera(s).Position).Length * AuKm;
        Assert.Equal(1.5, km / world!.Shape!.GreatestRadiusKm, 0.01); // the wheel stops outside it
    });

    private static byte[] Picture(TestWindow s, out int width, out int height)
    {
        s.Layout();
        (width, height) = ((int)s.Viewport.ActualWidth, (int)s.Viewport.ActualHeight);
        var bitmap = new RenderTargetBitmap(s.Width, s.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(s.Root);
        var origin = s.Viewport.TransformToAncestor(s.Root).Transform(new System.Windows.Point());
        var pixels = new byte[4 * width * height];
        bitmap.CopyPixels(new System.Windows.Int32Rect((int)origin.X, (int)origin.Y, width, height), pixels, 4 * width, 0);
        return pixels;
    }

    /// <summary>From a quarter turn beside the Sun's direction, the ground that faces the Sun is bright and the ground that faces away is dark.</summary>
    [Theory]
    [InlineData("1000012")]
    [InlineData("20000433")]
    [InlineData("401")]
    public void TheSunlitSideIsBright(string id) => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        s.Vm.Clock.IsRunning = false;
        s.Vm.Display.LabelPlanets = s.Vm.Display.ShowSelectedOrbit = s.Vm.Display.ShowMoonOrbits = false;
        var body = GoTo(s, id);
        double far = ((Vector3D)Camera(s).Position).Length;
        var sun = new Vector3D(-body.Position.X, -body.Position.Y, -body.Position.Z);
        sun.Normalize();
        var up = new Vector3D(0, 0, 1);
        var side = Vector3D.CrossProduct(sun, up); // the camera here has the Sun on its left
        side.Normalize();
        (Camera(s).Position, Camera(s).LookDirection, Camera(s).UpDirection) = ((Point3D)(side * far), -side * far, up);
        s.Seconds(0.1);
        var pixels = Picture(s, out int width, out int height);
        // The brightness of the picture at every corner that faces the camera, by how the ground there faces the Sun.
        SmallWorldCatalog.TryGet(id, out var world);
        var axes = s.Controller.ShapeAxes(body)!.Value;
        var proj = Proj(s);
        var (toSun, toCamera) = (new Vector3d(sun.X, sun.Y, sun.Z), new Vector3d(side.X, side.Y, side.Z));
        var (lit, night) = (new List<double>(), new List<double>());
        foreach (var (corner, normal) in world!.Shape!.CornersKm.Zip(world.Shape.CornerNormals()))
        {
            var (p, n) = (axes * corner / AuKm, axes * normal);
            if (Vector3d.Dot(n, toCamera) < 0.3 || !proj.TryProject(new Point3D(p.X, p.Y, p.Z), out var at) || !proj.IsOnScreen(at, -2)) continue;
            int k = 4 * ((int)at.Y * width + (int)at.X);
            double light = (pixels[k] + pixels[k + 1] + pixels[k + 2]) / 3.0, facing = Vector3d.Dot(n, toSun);
            if (facing > 0.6) lit.Add(light);
            else if (facing < -0.2) night.Add(light);
        }
        double Middle(List<double> of) => of.Order().ElementAt(of.Count / 2);
        output.WriteLine($"{body.Name}: {Middle(lit):F0} at {lit.Count} places in the Sun, {Middle(night):F0} at {night.Count} in the dark");
        Assert.True(lit.Count > 100 && night.Count > 100);
        Assert.InRange(Middle(lit), 110, 200);
        Assert.InRange(Middle(night), 20, 45);
    });

    [Fact]
    public void ItTurnsWithTheClock() => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        s.Vm.Clock.IsRunning = false;
        var bennu = GoTo(s, "20101955");
        SmallWorldCatalog.TryGet("20101955", out var world);
        var before = s.Controller.ShapeAxes(bennu)!.Value * new Vector3d(1, 0, 0);
        s.Vm.Clock.Utc = s.Vm.Clock.Utc.AddHours(4.296 / 4); // a quarter of a turn
        s.Seconds(0.1);
        var after = s.Controller.ShapeAxes(bennu)!.Value * new Vector3d(1, 0, 0);
        Assert.Equal(90, Math.Acos(Vector3d.Dot(before, after)) * 180 / Math.PI, 0.2);
        var pole = s.Controller.ShapeAxes(bennu)!.Value * new Vector3d(0, 0, 1);
        Assert.True(Vector3d.Dot(Vector3d.Cross(before, after), pole) > 0.99); // counterclockwise about its north
        Assert.Equal(world!.Spin!.BodyFixedToEcliptic(s.Vm.Clock.Utc) * new Vector3d(1, 0, 0), after);
    });

    [Fact]
    public void ItIsADotUntilItIsLargeEnough() => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        s.Vm.Clock.IsRunning = false;
        var eros = GoTo(s, "20000433");
        Assert.Equal((true, false), s.Controller.AsteroidShown(eros));
        bool wasDot = false;
        for (int k = 0; k < 60; k++)
        {
            s.Controller.Wheel(-120);
            s.StopAnimations();
            s.Seconds(0.1);
            var shown = s.Controller.AsteroidShown(eros);
            Assert.True(shown.Ball != shown.Dot);
            Assert.False(s.Controller.IsAmongTheSmallDots(eros));
            double px = Proj(s).PixelSize(2 * eros.RadiusKm / AuKm, new Point3D());
            Assert.Equal(px < 4.5 * s.Vm.Display.MarkerSize, shown.Dot);
            wasDot |= shown.Dot;
        }
        Assert.True(wasDot);
    });

    [Fact]
    public void LargerBodiesKeepTheCameraOutside() => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        s.Vm.Clock.IsRunning = false;
        s.Vm.Display.BodyScale = 20;
        var eros = GoTo(s, "20000433");
        var at = OnScreen(s, eros);
        Assert.InRange((at.Max(p => p.Y) - at.Min(p => p.Y)) / s.Viewport.ActualHeight, 0.2, 0.75);
        for (int k = 0; k < 60; k++) { s.Controller.Wheel(120); s.StopAnimations(); }
        Assert.True(((Vector3D)Camera(s).Position).Length * AuKm > 20 * 17.6);
    });

    /// <summary>
    /// Not a test: pictures of the worlds from where a craft was when it took a well-known photo, to lay beside the photo. A shape that is a mirror image, or turned wrongly, shows at once.
    /// With the folder to write to in SOLARSYSTEM3D_PHOTOS_OUT. Up is the north of the sky's ecliptic, so a photo may have to be turned.
    /// </summary>
    [Theory]
    [InlineData("galileo", "-77", "20000951", "1991-10-29T22:26:15Z")]
    [InlineData("galileo", "-77", "20000243", "1993-08-28T16:48:00Z")]
    [InlineData("new-horizons", "-98", "20486958", "2019-01-01T05:26:54Z")]
    [InlineData("rosetta", "-226", "1000012", "2014-08-03T00:30:00Z")] // the hour is found by eye: ESA's photo of that day looks like this turned to the right
    [InlineData("rosetta", "-226", "20000021", "2010-07-10T15:44:00Z")]
    [InlineData("rosetta", "-226", "20002867", "2008-09-05T18:38:00Z")]
    [InlineData("near", "-93", "20000253", "1997-06-27T12:57:00Z")]
    [InlineData("hayabusa2", "-37", "20162173", "2018-06-30T14:13:00Z")]
    [InlineData("osiris-rex", "-64", "20101955", "2018-12-02T12:00:00Z")]
    [InlineData("dawn", "-203", "20000004", "2011-07-24T12:00:00Z")]
    public void PicturesToCompareWithPhotos(string missionId, string craftId, string id, string utc)
    {
        string? folder = Environment.GetEnvironmentVariable("SOLARSYSTEM3D_PHOTOS_OUT");
        if (string.IsNullOrEmpty(folder)) return;
        TestWindow.Run(() =>
        {
            using var s = new TestWindow().Load();
            s.Vm.Clock.IsRunning = false;
            s.Vm.Clock.Utc = DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AdjustToUniversal);
            s.Vm.Display.LabelPlanets = s.Vm.Display.ShowSelectedOrbit = s.Vm.Display.ShowMoonOrbits = s.Vm.Display.ShowEclipticGrid = false;
            var body = GoTo(s, id);
            double jd = s.Controller.System!.JulianDateTT;
            var track = Core.Missions.PathData.Default.Track(int.Parse(craftId));
            var from = track.HeliocentricAt(jd, b => s.Controller.System.PositionAt(b, jd)) - body.Position;
            SmallWorldCatalog.TryGet(id, out var world);
            var way = new Vector3D(from.X, from.Y, from.Z);
            double km = way.Length * AuKm;
            way.Normalize();
            double far = 5 * world!.Shape!.GreatestRadiusKm / AuKm;
            (Camera(s).Position, Camera(s).LookDirection, Camera(s).UpDirection) = ((Point3D)(way * far), -way * far, new Vector3D(0, 0, 1));
            s.Seconds(0.1);
            s.SavePng(System.IO.Path.Combine(folder, $"{world.Name}-{missionId}.png".Replace(' ', '-')));
            var place = world.Spin!.ToBodyFixed(from, s.Vm.Clock.Utc);
            var sun = world.Spin.ToBodyFixed(-body.Position, s.Vm.Clock.Utc);
            output.WriteLine($"{world.Name} from {km:N0} km over {place.LatitudeDeg:F1}, {place.LongitudeDeg:F1}; the Sun over {sun.LatitudeDeg:F1}, {sun.LongitudeDeg:F1}");
        });
    }
}
