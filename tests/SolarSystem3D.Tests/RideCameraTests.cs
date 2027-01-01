using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>Where the camera goes while riding along with a spacecraft, and how it gets there.</summary>
public class RideCameraTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static readonly Vector3d North = new(0, 0, 1);

    private static readonly SolarSystem Bodies =
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"))).Create(out _);

    private static double RadiusAu(string id) => Bodies.Body(id).RadiusKm / AuKm; // an asteroid that a craft passes too

    private static Vector3d Direction(double longitude, double latitude)
    {
        double a = longitude * Math.PI / 180, b = latitude * Math.PI / 180;
        return new Vector3d(Math.Cos(a) * Math.Cos(b), Math.Sin(a) * Math.Cos(b), Math.Sin(b));
    }

    private static double Angle(Vector3d a, Vector3d b) =>
        Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;

    private static void IsUnit(Vector3d v) => Assert.Equal(1, v.Length, 1e-12);

    /// <summary>Every 30 degrees round the sky, and both poles.</summary>
    private static IEnumerable<Vector3d> Sky() =>
        from latitude in new[] { -90, -89.9, -60, -30, 0, 30, 60, 89.9, 90 }
        from longitude in Enumerable.Range(0, 12)
        select Direction(longitude * 30, latitude);

    // ------------------------------------------------------------------ the parts

    [Fact]
    public void TheBodyIsBehindTheCraftALittleToOneSide()
    {
        var craft = new Vector3d(3, -4, 0.5);
        foreach (var way in Sky())
        {
            var direction = RideCamera.DirectionToward(craft, craft + way * 0.002);
            IsUnit(direction);
            Assert.InRange(Angle(direction, way), 3, 12);
        }
    }

    [Fact]
    public void ADirectionExistsWhenTheBodyIsAtTheCraft() => IsUnit(RideCamera.DirectionToward(new(1, 2, 3), new(1, 2, 3)));

    [Fact]
    public void TurnGoesTheShortWayByAtMostTheLimit()
    {
        foreach (var from in Sky())
            foreach (var to in Sky())
            {
                double apart = Angle(from, to);
                var turned = RideCamera.Turn(from, to, 10);
                IsUnit(turned);
                Assert.Equal(Math.Min(10, apart), Angle(from, turned), 1e-5);
                Assert.Equal(Math.Max(0, apart - 10), Angle(turned, to), 1e-5);
                Assert.Equal(0, Angle(RideCamera.Turn(from, to, 180), to), 1e-5);
                Assert.Equal(0, Angle(RideCamera.Turn(from, to, 0), from), 1e-5);
            }
    }

    /// <summary>At every event with a body, the whole body is in the view, which is 45 degrees wide and, in a 1,150 x 760 window, 30.6 high.</summary>
    [Fact]
    public void TheDistanceShowsTheWholeBodyBehindTheCraft()
    {
        foreach (var (mission, e) in MissionCatalog.All.SelectMany(m => m.Events.Where(e => e.LookAtBodyId != null).Select(e => (m, e))))
        {
            double jd = AstroTime.ToJulianDayTT(e.Utc), radius = RadiusAu(e.LookAtBodyId!);
            if (e.Utc >= mission.CraftFor(e.CraftId).Landing?.TouchdownUtc) continue; // on the ground: the path is over
            var craft = PathData.Default.Track(mission.CraftFor(e.CraftId).NaifId).HeliocentricAt(jd, id => Bodies.PositionAt(id, jd));
            var body = Bodies.PositionAt(e.LookAtBodyId!, jd);
            double away = (craft - body).Length, distance = RideCamera.Distance(away, radius);
            var direction = RideCamera.DirectionToward(craft, body);
            var fromEye = body - (craft - direction * distance);
            double half = Math.Asin(radius / fromEye.Length) * 180 / Math.PI;
            output.WriteLine($"{mission.Name}, {e.Name}: camera {distance * AuKm:N0} km from the craft; the body is {2 * half:F1} degrees wide");
            // At least a degree wide for a flyby closer than 5 million km. A farther one (Cassini's Jupiter, 9.7 million km away) is only in view
            // (controller's ruling on Task 3). An asteroid is too small for that, and so is Deimos, 12 km across: it shows as a dot with its name.
            if (away * AuKm < 5e6 && radius * AuKm > 10 && MissionSmallBodies.Find(e.LookAtBodyId!) is null) Assert.InRange(half, mission.Id == "near" ? 0.49 : 0.5, 12.5); // NEAR's path starts a million km from Earth
            else if (mission.CraftFor(e.CraftId).Landing is { BodyFixedKm: not null } site && (e.Utc - site.TouchdownUtc).Duration() < TimeSpan.FromHours(9)) continue; // seen from the side: SmallWorldRideTests
            else Assert.InRange(half, 0, 12.5);
            var up = RideCamera.Level(direction, North, 180);
            double above = Math.Abs(90 - Angle(fromEye, up)), aside = Math.Abs(90 - Angle(fromEye, Vector3d.Cross(direction, up)));
            Assert.True(above + half < 14 && aside + half < 21, $"{e.Name}: {above:F1} above or below, {aside:F1} to the side, {half:F1} in radius");
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1e-9, 0)]
    [InlineData(3e-5, 1e-9)]
    [InlineData(1e9, 1e-5)]
    public void TheDistanceIsNeverUnder2000Km(double toBody, double radius) =>
        Assert.True(RideCamera.Distance(toBody, radius) >= 2000 / AuKm);

    [Fact]
    public void CarryingKeepsTheRightAngleAndLevelingTurnsNorthUp()
    {
        foreach (var from in Sky())
        {
            var up = RideCamera.Level(from, new Vector3d(1, 0.1, 0.2), 180);
            IsUnit(up);
            Assert.Equal(90, Angle(up, from), 1e-6);
            if (Math.Abs(from.Z) < 0.99) Assert.True(Vector3d.Dot(up, North) > 0.1);
            foreach (var to in Sky())
            {
                var carried = RideCamera.Carry(up, from, to);
                IsUnit(carried);
                Assert.Equal(90, Angle(carried, to), 1e-5);
            }
        }
        // A small limit rolls by that much only.
        var start = new Vector3d(0, 0, -1);
        Assert.Equal(7, Angle(start, RideCamera.Level(new Vector3d(1, 0, 0), start, 7)), 1e-6);
    }

    // ------------------------------------------------------------------ flying to a view

    private static CameraPose At(Vector3d direction, double distance) => CameraPose.Toward(direction, distance, North);

    [Fact]
    public void AFlightStartsAndEndsExactlyAndHasNoJump()
    {
        var views = new[]
        {
            At(Direction(90, -34), 13), At(Direction(200, -5), 3e-5), At(Direction(20, -5), 3e-5), At(Direction(30, -89), 400),
            new CameraPose(new(1, 2, 3), new(0.1, 0.2, -7), North), // moved aside by the user, not looking at the center
        };
        foreach (var from in views)
            foreach (var to in views)
            {
                var flight = new CameraFlight(from, to, 1.5);
                var last = from;
                int steps = 0;
                while (!flight.IsDone)
                {
                    Assert.True(++steps < 200, "The flight does not end.");
                    var next = flight.Advance(1 / 60.0);
                    Assert.True(Angle(last.Look, next.Look) < 8, $"Turned {Angle(last.Look, next.Look):F1} degrees in one frame");
                    Assert.InRange(next.Position.Length / last.Position.Length, 1 / 1.8, 1.8);
                    last = next;
                }
                Assert.Equal(to, last); // to the last bit
                Assert.Equal(90, steps, 2.0);
            }
    }

    [Fact]
    public void AFlightWithALongFrameStillEndsExactly()
    {
        var to = At(Direction(200, -5), 3e-5);
        Assert.Equal(to, new CameraFlight(At(Direction(90, -34), 13), to, 1.5).Advance(10));
    }

    // ------------------------------------------------------------------ riding along

    private static double Farthest(Mission m)
    {
        var track = PathData.Default.Track(m.NaifId);
        return Enumerable.Range(0, 3000).Select(k => track.StartJd + k * 9.0).Where(jd => jd < track.EndJd && track.Covers(jd)).Max(jd => CraftAt(m, jd).Length);
    }

    private static Vector3d CraftAt(Mission m, double jd) => PathData.Default.Track(m.NaifId).HeliocentricAt(jd, id => Bodies.PositionAt(id, jd));

    /// <summary>The same from the center of what the whole path is seen from: the Sun, or Earth for a mission to the Moon (<see cref="PathTrack.WholeFrameId"/>).</summary>
    private static Vector3d CraftInWholeFrame(Mission m, double jd) => CraftAt(m, jd) - (m.StaysNearEarth ? Bodies.PositionAt("399", jd) : Vector3d.Zero);

    /// <summary>Flies a mission at the automatic speed with the camera guided, and calls back at each frame.</summary>
    private static void Ride(Mission m, double framesPerSecond, bool backwards, DateTime from, DateTime to, Action<DateTime, CameraPose, Vector3d> seen)
    {
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(from, true, false, "", null, null));
        var guide = new RideGuide();
        double dt = 1 / framesPerSecond;
        var pose = At(Direction(100, 10), 12_000 / AuKm);
        for (var utc = from; backwards ? utc > to : utc < to; utc = utc.AddSeconds((backwards ? -dt : dt) * MissionPace.At(m, m.Main, utc).Rate))
        {
            double jd = AstroTime.ToJulianDayTT(utc);
            var craft = CraftAt(m, jd);
            if (session.BodyToWatch(utc) is { } id) pose = guide.Next(pose, Bodies.PositionAt(id, jd) - craft, RadiusAu(id), dt);
            else guide.Rest();
            seen(utc, pose, craft);
        }
    }

    /// <summary>Through both missions, forwards and backwards, the view turns at 40 degrees a second at most and is never inside a planet or moon.</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    public void RidingAlongIsSmoothAndNeverInsideABody(int mission, bool backwards)
    {
        const double fps = 60;
        var m = NumberedMissions.Numbered(mission);
        DateTime first = m.Events[0].Utc, end = m.Events.Last(e => e.LookAtBodyId != null).Utc.AddDays(60);
        string[] balls = ["399", "301", "501", "502", "503", "504", "599", "606", "699", "701", "702", "703", "704", "705", "799", "801", "899"];
        CameraPose? last = null;
        double fastest = 0, nearest = double.PositiveInfinity, zoom = 1, worstRoll = 0;
        Ride(m, fps, backwards, backwards ? end : first, backwards ? first : end, (utc, pose, craft) =>
        {
            IsUnit(pose.Up);
            Assert.Equal(0, (pose.Position + pose.Look).Length / pose.Look.Length, 1e-9); // the craft stays in the middle
            if (last is { } before)
            {
                fastest = Math.Max(fastest, Angle(before.Look, pose.Look) * fps);
                zoom = Math.Max(zoom, Math.Max(pose.Look.Length / before.Look.Length, before.Look.Length / pose.Look.Length));
                worstRoll = Math.Max(worstRoll, Angle(RideCamera.Carry(before.Up, before.Look.Normalized(), pose.Look.Normalized()), pose.Up) * fps);
            }
            last = pose;
            if (!m.Events.Any(e => e.LookAtBodyId != null && (utc - e.Utc).Duration() < TimeSpan.FromDays(60))) return; // nothing is near
            double jd = AstroTime.ToJulianDayTT(utc);
            foreach (var id in balls)
            {
                double away = (craft + pose.Position - Bodies.PositionAt(id, jd)).Length / RadiusAu(id);
                if (away < nearest) nearest = away;
                Assert.True(away > 1.05, $"{away:F2} radii from {id} at {utc:u}");
            }
        });
        output.WriteLine($"Fastest turn {fastest:F1} and roll {worstRoll:F1} degrees a second; nearest to a body {nearest:F2} radii; zoom {zoom:F3} a frame");
        Assert.InRange(fastest, 5, 40.0001);
        Assert.True(worstRoll < 25);
        Assert.True(zoom < 1.04);
    }

    /// <summary>The same view after the same time, whatever the frame rate.</summary>
    [Fact]
    public void TheTurnDoesNotDependOnTheFrameRate()
    {
        var body = Direction(170, 20) * 0.002;
        CameraPose After(double fps, double seconds)
        {
            var guide = new RideGuide();
            var pose = At(Direction(0, 0), 1e-4);
            for (int k = 0; k < (int)Math.Round(seconds * fps); k++) pose = guide.Next(pose, body, 4e-4, 1 / fps);
            return pose;
        }
        foreach (double seconds in new[] { 1.0, 2, 3, 5, 8 })
        {
            var smooth = After(1000, seconds);
            foreach (double fps in new[] { 15.0, 30, 60, 144 })
            {
                var pose = After(fps, seconds);
                Assert.True(Angle(pose.Look, smooth.Look) < 3, $"{Angle(pose.Look, smooth.Look):F2} degrees off at {fps} fps after {seconds} s");
                Assert.InRange(pose.Look.Length / smooth.Look.Length, 0.93, 1.07);
            }
        }
        // It gets there, stops, and stays.
        var done = After(60, 15);
        Assert.True(Angle(done.Look, RideCamera.DirectionToward(Vector3d.Zero, body)) < 0.01);
        Assert.Equal(0, Angle(After(60, 15.5).Look, done.Look), 0.01);
    }

    [Fact]
    public void AVeryLongFrameDoesNotOvershoot()
    {
        var body = Direction(20, 0) * 0.002;
        var pose = new RideGuide().Next(At(Direction(0, 0), 1e-4), body, 4e-4, 30);
        Assert.True(Angle(pose.Look, body) < 21);
        Assert.Equal(pose, new RideGuide().Next(pose, body, 4e-4, 0));
    }

    // ------------------------------------------------------------------ a landing

    private static readonly IReadOnlyList<Mission> Landings = MissionCatalog.All.Where(m => m.LandsFarFromHome() && m.Landing is { BodyFixedKm: null }).ToArray();

    /// <summary>
    /// On the side asked for, square to the way in, as near as asked or as much farther as it takes to see the landing place, 25 degrees above the horizon or
    /// as much more as it takes to stay 250 km above the ground.
    /// </summary>
    [Fact]
    public void ALandingIsSeenFromTheSideWithItsPlaceInTheView()
    {
        const double radius = 3_390 / AuKm;
        foreach (var down in Sky())
            foreach (double along in new[] { 0, 2.0, 12, 55 }) // degrees round the planet from under the craft to the landing place
                foreach (double height in new[] { 1.0, 125, 2_000 })
                    foreach (double closest in new[] { 300.0, 500, 1_500, 4_000 })
                    {
                        var east = RideCamera.Level(down, new Vector3d(0.3, 0.5, 0.8), 0);
                        Vector3d Around(double degrees) => down * Math.Cos(degrees * Math.PI / 180) + east * Math.Sin(degrees * Math.PI / 180);
                        var (craft, site, side) = (Around(0) * (radius + height / AuKm), Around(along) * radius, Vector3d.Cross(down, east));
                        var (direction, distance) = RideCamera.LandingAim(craft, site, side * 3, closest / AuKm);
                        IsUnit(direction);
                        Assert.True(Angle(direction, down) >= 90 + 25 - 1e-6);
                        Assert.Equal(90, Angle(direction, east), 1e-6);
                        Assert.True(Vector3d.Dot(-direction, side) > 0);
                        Assert.True(distance >= closest / AuKm * 0.999999);
                        double above = (craft - direction * distance).Length - radius;
                        Assert.True(above * AuKm > 254.9, $"{above * AuKm:F0} km above the ground");
                        if (Angle(direction, down) > 90 + 25 + 1e-6) Assert.Equal(255, above * AuKm, 0.1); // no higher than it must
                        var up = RideCamera.Level(direction, down, 180, down);
                        var seen = site - (craft - direction * distance);
                        double depth = Vector3d.Dot(seen, direction), beside = Vector3d.Dot(seen, Vector3d.Cross(direction, up)) / depth, upward = Vector3d.Dot(seen, up) / depth;
                        Assert.True(depth > 0 && Math.Abs(beside) < Math.Tan(21 * Math.PI / 180) && upward <= 1e-9 && upward > -Math.Tan(14 * Math.PI / 180),
                            $"{along} degrees, {height} km high, {closest} km: {beside:F2}, {upward:F2}");
                        if (along == 0 && height < 2) Assert.Equal(closest, distance * AuKm, 1e-6);
                    }
    }

    /// <summary>Straight down, straight up or nowhere is no side of the path. There is a view all the same.</summary>
    [Fact]
    public void ALandingIsSeenAlsoWithoutASide()
    {
        foreach (var down in Sky())
            foreach (double side in new[] { 0.0, 1, -1 })
            {
                var craft = down * (3_400 / AuKm);
                var (direction, distance) = RideCamera.LandingAim(craft, craft * 0.99, down * side, 500 / AuKm);
                IsUnit(direction);
                Assert.True(Angle(direction, down) >= 90 + 25 - 1e-6);
                Assert.Equal(500, distance * AuKm, 1e-6);
            }
    }

    /// <summary>
    /// The view depends on the date and on nothing else. At the automatic speed it comes closer and rises gently, rolls less than a quarter turn to have
    /// north up, and stays well above the ground. A minute before the touchdown it is near enough for the last kilometers to be seen.
    /// </summary>
    [Fact]
    public void TheViewOfALandingIsSmoothFromDateToDate()
    {
        foreach (var m in Landings)
        {
            var craft = Spacecraft.For(m.Main, Bodies);
            var landing = new LandingView(m, craft);
            DateTime touchdown = m.Landing!.TouchdownUtc, entry = m.Events.Last(e => e.Utc < touchdown).Utc;
            double radius = RadiusAu(m.Landing!.BodyId);
            CameraPose? View(DateTime utc, double scale = 1)
            {
                double jd = AstroTime.ToJulianDayTT(utc);
                return landing.At(jd, craft.RelativePositionAt(jd) - Bodies.PositionAt(m.Landing!.BodyId, jd), radius * scale, scale);
            }
            bool ComingDown(DateTime utc) => landing.IsComingDown(AstroTime.ToJulianDayTT(utc));

            Assert.Null(View(entry.AddMinutes(-10.1)));
            Assert.False(ComingDown(entry.AddMinutes(-10.1)) || ComingDown(touchdown));
            Assert.True(ComingDown(entry.AddMinutes(-9.9)) && ComingDown(touchdown.AddSeconds(-1)));
            Assert.Null(View(entry, 1.5)); // it would look out from inside the planet
            Assert.NotNull(View(touchdown, 1.5));

            const double step = 0.05; // real seconds
            double turn = 0, roll = 0, rise = 0, rolled = 0, nearing = 0, early = 0, lowest = double.PositiveInfinity, seconds = 0, arrived = 0;
            CameraPose? last = null;
            for (var utc = entry.AddMinutes(-9.99); utc < touchdown.AddMinutes(20); utc = utc.AddSeconds(step * MissionPace.At(m, m.Main, utc).Rate))
            {
                double jd = AstroTime.ToJulianDayTT(utc);
                var view = View(utc)!.Value;
                var eye = craft.RelativePositionAt(jd) - Bodies.PositionAt(m.Landing!.BodyId, jd) + view.Position;
                lowest = Math.Min(lowest, SurfaceHeight.Km(Bodies.MajorBodies.Single(b => b.Id == m.Landing!.BodyId), Bodies.PositionAt(m.Landing!.BodyId, jd) + eye, utc));
                IsUnit(view.Up);
                Assert.Equal(90, Angle(view.Up, view.Look), 1e-6);
                if (last is { } before)
                {
                    double turned = Angle(before.Look, view.Look) / step, closer = Math.Log(before.Look.Length / view.Look.Length) / step;
                    double rolls = Angle(RideCamera.Carry(before.Up, before.Look.Normalized(), view.Look.Normalized()), view.Up);
                    turn = Math.Max(turn, turned);
                    if (utc > touchdown) (rise, roll, rolled) = (Math.Max(rise, -closer), Math.Max(roll, rolls / step), rolled + rolls);
                    else if (before.Look.Length * AuKm > 1.0001 * 500 && utc > entry) (nearing, arrived) = (Math.Max(nearing, closer), (touchdown - utc).TotalSeconds);
                    else if (utc <= entry) early = Math.Max(early, closer);
                }
                last = view;
                seconds += step;
            }
            output.WriteLine($"{m.Name}: at most {turn:F1} degrees turned a second; comes {early:P0} closer a second before the entry and {nearing:P1} after it, and is there {arrived:F0} s before the touchdown; " +
                             $"then rolls {rolled:F0} degrees, at most {roll:F1} a second, and goes {rise:F2} e-folds back a second; {lowest:N0} km above the ground at the lowest");
            Assert.True(turn < 30);
            Assert.True(rolled < 91 && roll < 25);
            Assert.True(early < 0.15 && nearing < 0.15);
            Assert.True(lowest >= 250);
            Assert.InRange(View(touchdown.AddSeconds(-60))!.Value.Look.Length * AuKm, 499.9, 520);
            Assert.Equal(500, View(touchdown)!.Value.Look.Length * AuKm, 1e-3);
        }
    }

    /// <summary>
    /// A view from under the lowest height is raised to it, and no other is touched. The craft keeps its distance and its place on the screen, and doing it
    /// again changes nothing. Also from straight below, and from a craft far inside a body that is drawn too large.
    /// </summary>
    [Fact]
    public void AViewFromTooLowIsRaisedToTheLowestHeight()
    {
        const double ground = 3_396, lowest = ground + 50;
        int raised = 0;
        foreach (var down in Sky())
            foreach (double height in new[] { -2_000.0, 0, 30, 2_000 })
                foreach (double km in new[] { 300.0, 500, 3_000, 20_000 })
                    foreach (var look in Sky())
                    {
                        var craft = down * ((ground + height) / AuKm);
                        var view = CameraPose.Toward(look, km / AuKm, new Vector3d(0.3, 0.1, 0.9));
                        var kept = RideCamera.KeptAbove(view, craft, lowest / AuKm);
                        double before = (craft + view.Position).Length * AuKm, after = (craft + kept.Position).Length * AuKm;
                        if (before >= lowest)
                        {
                            Assert.Equal(view, kept);
                            continue;
                        }
                        raised++;
                        Assert.Equal(lowest, after, 1e-3);
                        Assert.Equal(0, (kept.Position + kept.Look).Length * AuKm, 1e-3); // the craft stays in the middle
                        Assert.Equal(Math.Max(km, lowest - ground - height), kept.Look.Length * AuKm, 1e-3);
                        Assert.Equal(90, Angle(kept.Up, kept.Look), 1e-6);
                        Assert.Equal(kept, RideCamera.KeptAbove(kept, craft, lowest / AuKm));
                    }
        Assert.True(raised > 1_000);
    }

    /// <summary>A craft that flies straight down to a place on Mars at 5.5 km/s, 12 degrees below level there, on a heading (0 north, 90 east).</summary>
    private static (Mission Mission, Spacecraft Craft) MadeUpLanding(double latitude, double heading)
    {
        var touchdown = new DateTime(2020, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        var site = new LandingSite("499", latitude, 40, touchdown, "Nowhere");
        double end = AstroTime.ToJulianDayTT(touchdown), days = 40 / 1440.0, km = 5.5 * 40 * 60;
        var axes = site.AxesAt(end);
        Vector3d place = site.FromCenterAt(end) * AuKm, up = place.Normalized(), pole = axes * new Vector3d(0, 0, 1);
        Vector3d north = (pole - up * Vector3d.Dot(pole, up)).Normalized(), east = Vector3d.Cross(north, up);
        double h = heading * Math.PI / 180, down = 12 * Math.PI / 180;
        var way = (north * Math.Cos(h) + east * Math.Sin(h)) * Math.Cos(down) - up * Math.Sin(down);
        Vector3d middle = place - way * (km / 2), half = way * (km / 2); // a straight line: two coefficients for each axis
        var track = new PathTrack([new PathTrack.Piece(end - days, end, PathLabel.Tracked, "499", [middle.X, half.X, middle.Y, half.Y, middle.Z, half.Z])]);
        var mission = new Mission("made-up", "Made up", "Mars", "Test", touchdown.AddMinutes(-40), 0,
        [
            new("Launch", "", touchdown.AddMinutes(-40), "", TimeSpan.FromMinutes(1), null, null),
            new("Entry", "", touchdown.AddMinutes(-6), "", TimeSpan.FromMinutes(5), null, null),
            new("Landing", "", touchdown, "", TimeSpan.FromMinutes(10), null, null),
        ]) { Landing = site };
        return (mission, new Spacecraft("0", "Made up", track, (_, _) => Vector3d.Zero, site));
    }

    /// <summary>
    /// Of the two sides of the path the camera takes the one from which the view rolls less to have north up, for the eight missions and for a landing at any
    /// latitude on any heading. Every view on the way is a real one.
    /// </summary>
    [Fact]
    public void TheSideOfALandingIsTheOneWithTheSmallerRoll()
    {
        var landings = Landings.Select(m => (m.Name, Mission: m, Craft: Spacecraft.For(m.Main, Bodies))).ToList();
        for (int latitude = -85; latitude <= 85; latitude += 10)
            for (int heading = 0; heading < 360; heading += 10)
            {
                var (m, craft) = MadeUpLanding(latitude, heading);
                landings.Add(($"latitude {latitude}, heading {heading}", m, craft));
            }
        var wrong = new List<string>();
        foreach (var (name, m, craft) in landings)
        {
            var landing = new LandingView(m, craft);
            DateTime touchdown = m.Landing!.TouchdownUtc, entry = m.Events.Last(e => e.Utc < touchdown).Utc;
            Vector3d At(double jd) => craft.RelativePositionAt(jd) - craft.BodyPositionAt(m.Landing!.BodyId, jd);
            CameraPose View(DateTime utc)
            {
                double jd = AstroTime.ToJulianDayTT(utc);
                var view = landing.At(jd, At(jd), RadiusAu(m.Landing!.BodyId), 1)!.Value;
                foreach (var v in new[] { view.Position, view.Look, view.Up }) Assert.True(double.IsFinite(v.X + v.Y + v.Z), $"{name} at {utc:u}: {v}");
                Assert.InRange(view.Look.Length * AuKm, 499.9, 40_000);
                return view;
            }
            foreach (double minutes in new[] { -9.9, -5, 0, 2 }) View(entry.AddMinutes(minutes));
            View(touchdown.AddSeconds(90));

            double landed = AstroTime.ToJulianDayTT(touchdown), later = AstroTime.ToJulianDayTT(touchdown.AddMinutes(30));
            CameraPose side = View(touchdown), above = View(touchdown.AddMinutes(30)).Turned(landing.GroundTurn(later, landed)!.Value);
            var craftAt = At(landed);
            var (direction, distance) = RideCamera.LandingAim(craftAt, craftAt, side.Look, 500 / AuKm); // it looks away from one side, so toward the camera on the other
            var other = CameraPose.Toward(direction, distance, North, craftAt.Normalized());
            Assert.True(Vector3d.Dot(side.Position, other.Position) < 0);
            double rolls = Math.Abs(CameraFlight.RollBetween(side, above)), otherwise = Math.Abs(CameraFlight.RollBetween(other, above));
            if (!(rolls <= otherwise + 1e-6)) wrong.Add($"{name}: {rolls:F0} degrees instead of {otherwise:F0}");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {landings.Count} on the wrong side: {string.Join("; ", wrong.Take(12))}");
    }

    /// <summary>
    /// Huygens on Titan: the view from the side starts ten minutes before the entry into the atmosphere (1,270 km up, GroundFacts), not before the parachute,
    /// the last event before the landing. It comes to 500 km from the craft for the last part of the descent, stays well above Titan's ground, and turns gently.
    /// </summary>
    [Fact]
    public void TheViewOfHuygensLandingStartsBeforeTheEntry()
    {
        var m = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
        var huygens = m.CraftFor("huygens");
        var craft = Spacecraft.For(huygens, Bodies);
        var landing = new LandingView(m, craft);
        DateTime entry = m.Events.Single(e => e.Name == "Entering the atmosphere").Utc, touchdown = huygens.Landing!.TouchdownUtc;
        bool ComingDown(DateTime utc) => landing.IsComingDown(AstroTime.ToJulianDayTT(utc));
        Assert.False(ComingDown(entry.AddMinutes(-10.1)));
        Assert.True(ComingDown(entry.AddMinutes(-9.9)) && ComingDown(touchdown.AddSeconds(-1)));

        var titan = Bodies.MajorBodies.Single(b => b.Id == "606");
        double radius = RadiusAu("606"), turn = 0, lowest = double.PositiveInfinity;
        const double step = 0.05; // real seconds
        CameraPose? last = null;
        for (var utc = entry.AddMinutes(-9.99); utc < touchdown.AddMinutes(20); utc = utc.AddSeconds(step * MissionPace.At(m, huygens, utc).Rate))
        {
            double jd = AstroTime.ToJulianDayTT(utc);
            var view = landing.At(jd, craft.RelativePositionAt(jd) - Bodies.PositionAt("606", jd), radius, 1)!.Value;
            var eye = craft.RelativePositionAt(jd) + view.Position;
            lowest = Math.Min(lowest, SurfaceHeight.Km(titan, eye, utc));
            if (last is { } before) turn = Math.Max(turn, Angle(before.Look, view.Look) / step);
            last = view;
        }
        double At(DateTime utc) => landing.At(AstroTime.ToJulianDayTT(utc), craft.RelativePositionAt(AstroTime.ToJulianDayTT(utc)) -
            Bodies.PositionAt("606", AstroTime.ToJulianDayTT(utc)), radius, 1)!.Value.Look.Length * AuKm;
        output.WriteLine($"Huygens: at most {turn:F1} degrees turned a second, {lowest:N0} km above the ground at the lowest, {At(entry):N0} km away at the entry, " +
                         $"{At(touchdown.AddMinutes(-60)):N0} an hour before the touchdown");
        Assert.True(turn < 30);
        Assert.True(lowest >= 50);
        Assert.InRange(At(touchdown.AddMinutes(-30)), 499.9, 520);
        Assert.Equal(500, At(touchdown), 1e-3);
    }

    // ------------------------------------------------------------------ the whole path

    /// <summary>All of the path flown, and Jupiter's orbit, are in view, with the Sun in the middle, in a wide, a small and a tall window.</summary>
    [Theory]
    [InlineData(1150, 760)]
    [InlineData(390, 500)]
    [InlineData(1400, 400)]
    public void TheWholePathFits(double width, double height)
    {
        double across = Math.Tan(22.5 * Math.PI / 180), upward = across * height / width;
        foreach (var m in MissionCatalog.All)
        {
            var track = PathData.Default.Track(m.NaifId);
            var extent = new PathExtent(track, Bodies.PositionAt);
            var direction = extent.ViewDirection;
            IsUnit(direction);
            Assert.True(direction.Z < -0.2, "It looks down from the north.");
            var up = RideCamera.Level(direction, North, 180);
            var right = Vector3d.Cross(direction, up);

            foreach (int year in new[] { 1960, 1977, 1978, 1981, 1990, 2026, 2049, 2080 })
            {
                double now = AstroTime.ToJulianDayTT(new DateTime(year, 12, 1, 0, 0, 0, DateTimeKind.Utc));
                double distance = RideCamera.FitDistance(extent.FlownBy(now), direction, up, across, upward);
                // The orbit that frames the path: Jupiter's for the Voyagers, and Mars's (1.666 AU at its farthest) for the missions that stay inside it.
                double ring = m.StaysNearEarth ? 406_000 / 149_597_870.7 : m.Id is "giotto" ? 1.017 : m.Group == "Asteroids and comets" ? Farthest(m) : m.Group == "Mercury and Venus" ? 1.017 : m.Landing is null && m.Group != "Mars" ? 5.2 : 1.666; // and for those that stay at an asteroid or a comet, as far as they go; Earth's for the inner planets, and for Giotto, which passes no other; the Moon's, seen from Earth, for the missions to it
                var flown = Enumerable.Range(0, 3000).Select(k => track.StartJd + k * (m.StaysNearEarth ? 0.5 : 9.0)).Where(jd => jd <= now && jd < track.EndJd && track.Covers(jd))
                    .Select(jd => CraftInWholeFrame(m, jd)).Concat(Enumerable.Range(0, 90).Select(k => Direction(4 * k, 0) * ring)).ToList();
                double widest = flown.Max(p => Math.Max(Math.Abs(Vector3d.Dot(p, right)) / across, Math.Abs(Vector3d.Dot(p, up)) / upward)
                                               / (distance + Vector3d.Dot(p, direction)));
                Assert.All(flown, p => Assert.True(distance + Vector3d.Dot(p, direction) > 0));
                output.WriteLine($"{m.Name} in {year}, {width}x{height}: {distance:F0} AU, filling {widest:P0}");
                Assert.InRange(widest, 0.7, 0.93);
            }
        }
    }

    /// <summary>The wheel can zoom out well beyond the whole path, to the end of it, also in the smallest window.</summary>
    [Theory]
    [InlineData(926, 575)]
    [InlineData(374, 391)]
    public void TheWheelReachesBeyondTheWholePath(double width, double height)
    {
        double across = Math.Tan(22.5 * Math.PI / 180);
        foreach (var m in MissionCatalog.All)
        {
            var extent = new PathExtent(PathData.Default.Track(m.NaifId), Bodies.PositionAt);
            var direction = extent.ViewDirection;
            double farthest = new[] { 1990, 2026, 2049, 2051 }.Max(year => RideCamera.WholePathView(
                extent.FlownBy(AstroTime.ToJulianDayTT(new DateTime(year, 12, 1, 0, 0, 0, DateTimeKind.Utc))), direction, RideCamera.Level(direction, North, 180),
                across, across * height / width, RideCamera.MessageHeight(width) / height).Look.Length);
            output.WriteLine($"{m.Name}, {width}x{height}: {farthest:F0} AU");
            Assert.True(SolarSystem3D.Core.Viewing.WheelZoom.MaxDistanceAu > 1.5 * farthest, $"{m.Name}, {width}x{height}: {farthest:F0} AU");
        }
    }

    /// <summary>All of the path flown lies below the place of the messages, and the far end on the left, away from the view cube.</summary>
    [Theory]
    [InlineData(926, 575, 118)]
    [InlineData(374, 391, 182)]
    [InlineData(300, 250, 182)] // more than half: only half is kept free
    public void TheWholePathLiesBelowTheMessages(double width, double height, double message)
    {
        double across = Math.Tan(22.5 * Math.PI / 180), upward = across * height / width, covered = Math.Min(0.5, message / height);
        foreach (var m in MissionCatalog.All)
        {
            var track = PathData.Default.Track(m.NaifId);
            var extent = new PathExtent(track, Bodies.PositionAt);
            var direction = extent.ViewDirection;
            var up = RideCamera.Level(direction, North, 180);
            var right = Vector3d.Cross(direction, up);
            Assert.True(Vector3d.Dot(CraftInWholeFrame(m, track.EndJd - 1e-4), right) < 0, m.Name); // the last moment of the path (a day before is in Tianwen-1's gap)
            foreach (int year in new[] { 1960, 1978, 1981, 1990, 2026, 2049 })
            {
                double now = AstroTime.ToJulianDayTT(new DateTime(year, 12, 1, 0, 0, 0, DateTimeKind.Utc));
                var view = RideCamera.WholePathView(extent.FlownBy(now), direction, up, across, upward, message / height);
                (double X, double Y) Pixel(Vector3d p)
                {
                    var from = p - view.Position;
                    double depth = Vector3d.Dot(from, direction);
                    Assert.True(depth > 0);
                    return (width / 2 * (1 + Vector3d.Dot(from, right) / depth / across), height / 2 * (1 - Vector3d.Dot(from, up) / depth / upward));
                }
                var sun = Pixel(Vector3d.Zero);
                Assert.Equal(width / 2, sun.X, 1e-6);
                Assert.Equal(height * (1 + covered) / 2, sun.Y, 1e-6);
                foreach (var (x, y) in extent.FlownBy(now).Select(Pixel))
                    Assert.True(x > 0.07 * width && x < 0.93 * width && y > height * covered + 9 && y < height - 9, $"{m.Name} in {year}: ({x:F0}, {y:F0})");
            }
        }
    }

    [Fact]
    public void TheWholePathGrowsSmoothly()
    {
        var m = NumberedMissions.Numbered(0);
        var extent = new PathExtent(PathData.Default.Track(m.NaifId), Bodies.PositionAt);
        var up = RideCamera.Level(extent.ViewDirection, North, 180);
        double last = 0;
        for (double jd = AstroTime.ToJulianDayTT(m.Events[0].Utc); jd < AstroTime.ToJulianDayTT(new DateTime(2049, 1, 1, 0, 0, 0, DateTimeKind.Utc)); jd += 5)
        {
            double distance = RideCamera.FitDistance(extent.FlownBy(jd), extent.ViewDirection, up, 0.41, 0.27);
            if (last > 0) Assert.InRange(distance / last, 0.9999, 1.02);
            last = distance;
        }
    }

    // ------------------------------------------------------------------ what to keep in view

    [Theory]
    [InlineData(0, "1977-09-05 14:30", "399")]
    [InlineData(0, "1978-06-01 00:00", null)]
    [InlineData(0, "1979-02-10 00:00", "599")]
    [InlineData(0, "1979-03-05 12:04", "599")]
    [InlineData(0, "1979-03-05 15:13", "501")]
    [InlineData(0, "1979-03-06 00:00", "599")]
    [InlineData(0, "1980-11-12 05:40", "606")]
    [InlineData(0, "1980-11-12 23:46", "699")]
    [InlineData(0, "1990-02-14 04:48", null)]
    [InlineData(0, "1960-01-01 00:00", null)]
    [InlineData(0, "2070-01-01 00:00", null)]
    [InlineData(1, "1989-08-25 03:56", "899")]
    [InlineData(1, "1989-08-25 09:10", "801")]
    public void TheBodyToWatch(int mission, string date, string? id)
    {
        var session = new MissionSession();
        session.Start(NumberedMissions.Numbered(mission), () => new BeforeMission(default, true, false, "", null, null));
        Assert.Equal(id, session.BodyToWatch(Utc(date)));
        session.Leave();
        Assert.Null(session.BodyToWatch(Utc(date)));
    }

    private static DateTime Utc(string date) =>
        DateTime.SpecifyKind(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);

    /// <summary>
    /// Looking almost straight north or south of the ecliptic the guide rolls slowly while the view turns, as a small turn swings north far round. Once the view has
    /// stopped turning nothing swings, and the roll that is left is done at the usual pace: Apollo 13's Home, looking 11 degrees from the south pole with most of a
    /// half turn of roll to go, went on rolling for 40 seconds with the clock stopped (stage 3D part 2).
    /// </summary>
    [Theory]
    [InlineData(-0.982)]
    [InlineData(0.982)]
    public void TheRollSettlesNearAPoleOnceTheViewHasStoppedTurning(double z)
    {
        var d = new Vector3d(0.12, 0.15, z / Math.Sqrt(1 - z * z) * Math.Sqrt(0.12 * 0.12 + 0.15 * 0.15)).Normalized();
        var level = RideCamera.Level(d, new Vector3d(0, 1, 0), 180);
        var now = new CameraPose(-d * 2.8e-4, d * 2.8e-4, RideCamera.Roll(level, d, 170)); // nearly a half turn of roll to go
        var guide = new RideGuide();
        int frames = 0;
        for (; frames < 600 && (guide.Next(now, (d, 2.8e-4), 1 / 30.0) is var next) && (next.Up - now.Up).Length > 1e-9; frames++) now = next;
        Assert.True(frames < 450, $"{frames} frames"); // within 15 seconds
    }
}
