using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The time lapse at a small world, on a made-up craft in a 5-hour orbit, 10 km from the middle of comet 67P, which turns once in 12.4 hours.</summary>
public class TimeLapseTests(ITestOutputHelper output)
{
    private const string Comet = "1000012";
    private const double AuKm = 149_597_870.7, OrbitHours = 5, Frame = 1 / 30.0;
    private static readonly double Start = AstroTime.ToJulianDayTT(new DateTime(2014, 9, 1, 0, 0, 0, DateTimeKind.Utc)), Days = 60;

    private static SmallWorld World => SmallWorldCatalog.TryGet(Comet, out var w) ? w : throw new InvalidOperationException();

    /// <summary>A path given by a function of the days since its start, in km from the comet, cut into pieces of an hour.</summary>
    internal static PathTrack Track(string center, double start, double days, Func<double, Vector3d> km, Func<double, PathLabel>? label = null)
    {
        const int degree = 8;
        var nodes = Enumerable.Range(0, degree + 1).Select(k => Math.Cos(Math.PI * (k + 0.5) / (degree + 1))).ToArray();
        var pieces = new List<PathTrack.Piece>();
        int count = (int)Math.Round(days * 24);
        for (int p = 0; p < count; p++)
        {
            double a = p * days / count, b = (p + 1) * days / count;
            var at = nodes.Select(n => km((a + b) / 2 + n * (b - a) / 2)).ToArray();
            var c = new double[3 * (degree + 1)];
            for (int j = 0; j <= degree; j++)
                for (int k = 0; k <= degree; k++)
                {
                    double w = (j == 0 ? 1.0 : 2.0) / (degree + 1) * Math.Cos(j * Math.Acos(nodes[k]));
                    c[j] += w * at[k].X;
                    c[degree + 1 + j] += w * at[k].Y;
                    c[2 * (degree + 1) + j] += w * at[k].Z;
                }
            pieces.Add(new(start + a, start + b, label?.Invoke(a) ?? PathLabel.Tracked, center, c));
        }
        return new PathTrack(pieces.ToArray());
    }

    private static Spacecraft Circling() => new("-999", "Testcraft", Track(Comet, Start, Days, d =>
    {
        double turn = Math.Tau * d * 24 / OrbitHours;
        return new Vector3d(Math.Cos(turn), Math.Sin(turn) * 0.8, Math.Sin(turn) * 0.6) * 10;
    }), (_, _) => Vector3d.Zero);

    /// <summary>Hayabusa2's way: it stays over one place, swaying by some hundred meters.</summary>
    private static Spacecraft Hovering() => new("-998", "Hoverer", Track(Comet, Start, Days, d =>
        new Vector3d(20, 0.4 * Math.Sin(7 * d), 0.4 * Math.Cos(5 * d))), (_, _) => Vector3d.Zero);

    [Fact]
    public void TheStayIsCutIntoTripsOnceAround()
    {
        var (_, _, trips, _) = Circling().Track.TripAt(Start + 1)!.Value;
        Assert.InRange(trips.Count, 288, 289);
        Assert.All(trips.SkipLast(1), t =>
        {
            Assert.True(t.GoesRound && t.Turns == 1);
            Assert.Equal(OrbitHours, (t.To - t.From) * 24, 0.02);
        });
        Assert.All(trips.Zip(trips.Skip(1)), p => Assert.Equal(p.First.To, p.Second.From));
        Assert.DoesNotContain(Hovering().Track.TripAt(Start + 1)!.Value.All, t => t.GoesRound);
        // The line shows the orbit that the craft is on and the one before.
        var (from, to) = PathLines.Span(Circling().Track, Comet, Start + 10);
        Assert.Equal(2 * OrbitHours, (to - from) * 24, 0.05);
    }

    private static double Angle(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;

    private static Vector3d Face(double jd) => World.Spin!.BodyFixedToEcliptic(TerrestrialTime.ToUtc(jd)) * new Vector3d(1, 0, 0);

    /// <summary>
    /// Every speed of the speed box, one after another and back, and a speed that changes all the time as the automatic one does, forward and backward: neither the marker nor the comet is ever
    /// seen to turn faster than once in four seconds.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void NothingGoesRoundFasterThanOnceInFourSeconds(int way)
    {
        var craft = Circling();
        var lapse = new TimeLapse();
        double jd = way > 0 ? Start + 2 : Start + Days - 2, most = 90 * Frame * 1.02 + 0.05;
        double[] byHand = [1, 60, 600, 3600, 6 * 3600, 86_400, 7 * 86_400, 86_400, 6 * 3600, 3600, 600, 0, 3600];
        var rates = byHand.SelectMany(r => Enumerable.Repeat(r, r > 80_000 ? 45 : 200))
            .Concat(Enumerable.Range(0, 900).Select(k => 1000 * Math.Pow(100, 0.5 - 0.5 * Math.Cos(k / 60.0)))).ToList();
        Vector3d? marker = null, face = null;
        double fastestMarker = 0, fastestFace = 0;
        int held = 0;
        foreach (double rate in rates)
        {
            jd += way * rate * Frame / 86_400;
            if (jd < Start + 1 || jd > Start + Days - 1) break;
            lapse.Advance(jd, way * rate, Frame, craft, World);
            Vector3d m = craft.Track.RelativeAt(lapse.CraftJd(jd)), f = Face(lapse.WorldJd(jd));
            if (marker is { } was && Angle(was, m) is var by)
            {
                if (by > most) output.WriteLine($"{by:F2} degrees at {rate:F0}, held {lapse.HoldsCraft}, lag {(jd - lapse.CraftJd(jd)) * 24:F3} h");
                fastestMarker = Math.Max(fastestMarker, by);
            }
            if (face is { } wasFace) fastestFace = Math.Max(fastestFace, Angle(wasFace, f));
            (marker, face) = (m, f);
            if (lapse.HoldsCraft) held++;
        }
        output.WriteLine($"a frame turns the marker by {fastestMarker:F2} degrees at most and the comet by {fastestFace:F2}; a turn in 4 s is {90 * Frame:F2}; held in {held} frames");
        Assert.InRange(fastestMarker, 0.5, most);
        Assert.InRange(fastestFace, 0.5, most);
        Assert.True(held > 50);
    }

    [Fact]
    public void TheNoteSaysWhy()
    {
        var craft = Circling();
        var lapse = new TimeLapse();
        lapse.Advance(Start + 5, 600, Frame, craft, World);
        Assert.Equal(("", false, false), (lapse.Note, lapse.HoldsCraft, lapse.HoldsWorld));
        lapse.Advance(Start + 5, 5000, Frame, craft, World); // 3.6 s an orbit, 8.9 s a turn of the comet
        Assert.Equal(("Testcraft circles comet 67P about every 5 hours: too fast to show", true, false), (lapse.Note, lapse.HoldsCraft, lapse.HoldsWorld));
        Assert.Equal(5, lapse.TripHours!.Value, 0.02);
        lapse.Advance(Start + 5, 86_400, Frame, craft, World);
        Assert.Equal((true, true), (lapse.HoldsCraft, lapse.HoldsWorld));
        Assert.Equal("Testcraft circles comet 67P about every 5 hours: too fast to show", lapse.Note);

        var alone = new TimeLapse();
        alone.Advance(Start + 5, 86_400, Frame, null, World);
        Assert.Equal("Comet 67P turns once in 12.4 hours: too fast to show", alone.Note);
        var hovers = new TimeLapse();
        hovers.Advance(Start + 5, 86_400, Frame, Hovering(), World);
        Assert.Equal((false, true, "Comet 67P turns once in 12.4 hours: too fast to show"), (hovers.HoldsCraft, hovers.HoldsWorld, hovers.Note));
        Assert.Equal(Start + 5, hovers.CraftJd(Start + 5)); // it keeps moving
        lapse.Advance(Start + 5, 0, Frame, craft, World); // the clock was stopped
        Assert.Equal("", lapse.Note);
    }

    /// <summary>The way of the clock is turned round in the middle of a time lapse, held or catching up: nothing is seen to jump.</summary>
    [Theory]
    [InlineData(86_400, 60)] // held
    [InlineData(1_000, 5)] // on its way back to its place
    public void TurningTheClockRoundMovesNothing(double rate, int frames)
    {
        var craft = Circling();
        var lapse = new TimeLapse();
        double jd = Start + 10;
        void Go(double speed)
        {
            jd += speed * Frame / 86_400;
            lapse.Advance(jd, speed, Frame, craft, World);
        }
        for (int k = 0; k < 20; k++) Go(1_000);
        for (int k = 0; k < 60; k++) Go(86_400);
        for (int k = 0; k < frames; k++) Go(rate);
        foreach (int way in new[] { -1, 1, -1 })
        {
            Vector3d marker = craft.Track.RelativeAt(lapse.CraftJd(jd)), face = Face(lapse.WorldJd(jd));
            Go(way * rate);
            output.WriteLine($"way {way}: the marker moves {Angle(marker, craft.Track.RelativeAt(lapse.CraftJd(jd))):F2} degrees, the comet {Angle(face, Face(lapse.WorldJd(jd))):F2}");
            Assert.InRange(Angle(marker, craft.Track.RelativeAt(lapse.CraftJd(jd))), 0, 90 * Frame * 1.02 + 0.05);
            Assert.InRange(Angle(face, Face(lapse.WorldJd(jd))), 0, 90 * Frame * 1.02 + 0.05);
        }
    }

    /// <summary>NEAR's orbits of July 2000 took from 17 to 30 hours, at 5 days a second six of them in a second. The note can still be read.</summary>
    [Fact]
    public void TheNoteCanBeRead()
    {
        var near = MissionCatalog.All.Single(m => m.Id == "near");
        var craft = new Spacecraft("-93", near.Name, PathData.Default.Track(-93), (_, _) => Vector3d.Zero);
        Assert.True(SmallWorldCatalog.TryGet("20000433", out var eros));
        var lapse = new TimeLapse();
        var seen = new List<(int Frame, string Note)>();
        double jd = AstroTime.ToJulianDayTT(new DateTime(2000, 5, 1, 0, 0, 0, DateTimeKind.Utc));
        for (int k = 0; k < 40 / Frame; k++)
        {
            jd += MissionPace.OrbitRate * Frame / 86_400;
            lapse.Advance(jd, MissionPace.OrbitRate, Frame, craft, eros);
            if (seen.Count == 0 || seen[^1].Note != lapse.Note) seen.Add((k, lapse.Note));
        }
        foreach (var (frame, note) in seen) output.WriteLine($"{frame * Frame:F1} s: {note}");
        Assert.All(seen, s => Assert.StartsWith("NEAR Shoemaker circles Eros about every ", s.Note));
        Assert.All(seen.Zip(seen.Skip(1)), p => Assert.True((p.Second.Frame - p.First.Frame) * Frame > 2.9, $"a note for {(p.Second.Frame - p.First.Frame) * Frame:F1} s"));
        Assert.True(seen.Count > 2); // it does change: the orbits did
    }

    [Fact]
    public void TheLapseDoesNotSwitchToAndFro()
    {
        double At(double seconds) => OrbitHours * 3600 / seconds; // the speed at which an orbit takes so many real seconds
        var craft = Circling();
        var lapse = new TimeLapse();
        lapse.Advance(Start + 5, At(4.5), Frame, craft, World);
        Assert.False(lapse.HoldsCraft);
        lapse.Advance(Start + 5, At(3.9), Frame, craft, World);
        Assert.True(lapse.HoldsCraft);
        lapse.Advance(Start + 5, At(4.5), Frame, craft, World);
        Assert.True(lapse.HoldsCraft);
        lapse.Advance(Start + 5, At(5.1), Frame, craft, World);
        Assert.False(lapse.HoldsCraft);
    }

    /// <summary>The marker rests at one place of the ring. Slow again, it runs on from there and is at its true place within a few seconds; a date that is set is shown as it was at once.</summary>
    [Fact]
    public void LeavingTheLapseDoesNotJump()
    {
        var craft = Circling();
        var lapse = new TimeLapse();
        double jd = Start + 5;
        lapse.Advance(jd, 600, Frame, craft, World);
        var rest = craft.Track.RelativeAt(lapse.CraftJd(jd));
        for (int k = 0; k < 60; k++)
        {
            jd += 86_400 * Frame / 86_400;
            lapse.Advance(jd, 86_400, Frame, craft, World);
            Assert.InRange(Angle(rest, craft.Track.RelativeAt(lapse.CraftJd(jd))), 0, 1.5);
            Assert.InRange(Math.Abs(lapse.CraftJd(jd) - jd) * 24, 0, 1.01 * OrbitHours); // on the orbit of now
        }
        double seconds = 0;
        var last = craft.Track.RelativeAt(lapse.CraftJd(jd));
        do
        {
            jd += 60 * Frame / 86_400;
            lapse.Advance(jd, 60, Frame, craft, World);
            var now = craft.Track.RelativeAt(lapse.CraftJd(jd));
            Assert.InRange(Angle(last, now), 0, 90 * Frame * 1.05);
            last = now;
            seconds += Frame;
            Assert.True(seconds < 5);
        } while (lapse.IsCatchingUp);
        Assert.Equal((jd, jd), (lapse.CraftJd(jd), lapse.WorldJd(jd)));

        for (int k = 0; k < 10; k++) lapse.Advance(jd += Frame, 86_400, Frame, craft, World);
        Assert.NotEqual(jd, lapse.CraftJd(jd));
        lapse.Reset();
        Assert.Equal((jd, jd, ""), (lapse.CraftJd(jd), lapse.WorldJd(jd), lapse.Note));
    }

    /// <summary>
    /// A world that tumbles has two motions with two periods, 3.69 and 7.1 days for Halley's Comet. Held, neither goes on; slow again, both run on forward to where they belong, and no faster than
    /// once in four seconds, so that it never jumps.
    /// </summary>
    [Fact]
    public void ATumblingWorldIsHeldAndLetGoWithoutAJump()
    {
        var spin = new TumblingSpin(6.78, -60.42, 66, 3.69, 7.1, Start, 40, 250);
        var tumbler = World with { Spin = spin };
        var lapse = new TimeLapse();
        double jd = Start;
        Matrix3d Shown() => lapse.WorldAxes(jd) ?? spin.AxesAt(jd);
        double Moved(Matrix3d a, Matrix3d b) => new[] { new Vector3d(1, 0, 0), new Vector3d(0, 1, 0), new Vector3d(0, 0, 1) }.Max(v => Angle(a * v, b * v));

        for (int k = 0; k < 30; k++) lapse.Advance(jd += 0.5 * Frame, 43_200, Frame, null, tumbler); // half a day a second: a turn in over 7 seconds
        Assert.Equal((false, ""), (lapse.HoldsWorld, lapse.Note));
        Assert.Null(lapse.WorldAxes(jd));
        var still = Shown();

        for (int k = 0; k < 300; k++) // a week a second, for ten seconds: many turns
        {
            lapse.Advance(jd += 7 * Frame, 7 * 86_400, Frame, null, tumbler);
            Assert.InRange(Moved(still, Shown()), 0, 1e-4);
        }
        Assert.Equal((true, "Comet 67P tumbles once around in 3.7 days: too fast to show"), (lapse.HoldsWorld, lapse.Note));

        double seconds = 0, fastest = 0;
        var last = Shown();
        do
        {
            lapse.Advance(jd += 3600 * Frame / 86_400, 3600, Frame, null, tumbler);
            var now = Shown();
            fastest = Math.Max(fastest, Moved(last, now) / Frame);
            last = now;
            seconds += Frame;
            Assert.True(seconds < 5);
        } while (lapse.IsCatchingUp);
        output.WriteLine($"{seconds:F1} s to where it belongs, at most {fastest:F0} degrees a second");
        Assert.InRange(fastest, 20, 180); // both at once, each once in four seconds: 90 degrees a second each
        Assert.InRange(Moved(spin.AxesAt(jd), Shown()), 0, 1e-6);

        // Also when the clock turns round while it is held.
        for (int k = 0; k < 40; k++) lapse.Advance(jd += 7 * Frame, 7 * 86_400, Frame, null, tumbler);
        still = Shown();
        for (int k = 0; k < 40; k++)
        {
            lapse.Advance(jd -= 7 * Frame, -7 * 86_400, Frame, null, tumbler);
            Assert.InRange(Moved(still, Shown()), 0, 1e-4);
        }
        lapse.Reset();
        Assert.Null(lapse.WorldAxes(jd));
    }

    /// <summary>A long stay at a planet is in trips round it too: Cassini's last orbits took about a week, Juno's 53 days.</summary>
    [Fact]
    public void TripsAroundAPlanet()
    {
        var cassini = PathData.Default.Track(-82);
        var trip = cassini.TripAt(AstroTime.ToJulianDayTT(new DateTime(2017, 5, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.NotNull(trip);
        output.WriteLine($"Cassini: {trip!.Value.Trip.TurnDays:F2} days");
        Assert.InRange(trip.Value.Trip.TurnDays, 6, 8);
        Assert.True(trip.Value.Trip.GoesRound);
        var juno = PathData.Default.Track(-61).TripAt(AstroTime.ToJulianDayTT(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        output.WriteLine($"Juno: {juno!.Value.Trip.TurnDays:F2} days, {juno.Value.Trip.Turns:F2} turns in {juno.Value.Trip.To - juno.Value.Trip.From:F1} days");
        Assert.False(juno.Value.Trip.GoesRound); // its orbits of 53 days are cut at 40 days: it is never held
    }

    /// <summary>A made-up craft going round Mercury every 3 hours for 400 days: held at an hour a second (a turn in 3 s), let go at 10 minutes a second (a turn in 18 s); the note names the planet.</summary>
    [Fact]
    public void ThreeHourOrbitsAreHeldThenLetGo()
    {
        double start = AstroTime.ToJulianDayTT(new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var craft = new Spacecraft("-996", "Testcraft", Track("199", start, 400, d =>
        {
            double turn = Math.Tau * d * 8;
            return new Vector3d(Math.Cos(turn) * 9_000 - 3_000, Math.Sin(turn) * 7_000, Math.Sin(turn) * 3_000);
        }), (_, _) => Vector3d.Zero);
        double jd = start + 200;
        for (int k = 0; k < 60; k++) craft.Lapse.Advance(jd += 1 / 24.0 / 30, 3_600, 1 / 30.0, craft, null, ("199", "Mercury"));
        output.WriteLine($"an hour a second: {craft.Lapse.Note}");
        Assert.True(craft.Lapse.HoldsCraft);
        Assert.StartsWith("Testcraft circles Mercury about every 3 hours", craft.Lapse.Note);
        for (int k = 0; k < 600 && craft.Lapse.HoldsCraft; k++) craft.Lapse.Advance(jd += 1 / 144.0 / 30, 600, 1 / 30.0, craft, null, ("199", "Mercury"));
        Assert.False(craft.Lapse.HoldsCraft);
        Assert.Equal("", craft.Lapse.Note);
    }

    /// <summary>The last part of a stay is only part of a trip: it must not count as a quick one. Juno's path ends in 2028, Galileo's in Jupiter in 2003: on Auto their markers keep moving there.</summary>
    [Theory]
    [InlineData(-61, "599", "Jupiter")]
    [InlineData(-77, "599", "Jupiter")]
    public void TheLastPartOfAStayIsNotAQuickTrip(int id, string planet, string name)
    {
        var craft = new Spacecraft(id.ToString(), name, PathData.Default.Track(id), (_, _) => Vector3d.Zero);
        var stay = MissionPace.LongStays(craft.Track).Last();
        var trips = craft.Track.TripsIn((stay.Start, stay.End));
        output.WriteLine($"last trips: {string.Join(", ", trips.TakeLast(3).Select(t => $"{t.TurnDays:F1} d ({t.Turns:F2} turns)"))}");
        // The marker on Auto, five days a second, in the last trip.
        double jd = Math.Min(trips[^1].From + 0.4 * (trips[^1].To - trips[^1].From), craft.Track.EndJd - 0.01);
        bool held = false;
        for (int k = 0; k < 30; k++) { craft.Lapse.Advance(jd += 5.0 / 30, 5 * 86_400, 1 / 30.0, craft, null, (planet, name)); held |= craft.Lapse.HoldsCraft && jd < trips[^1].To; }
        Assert.True(trips[^2].TurnDays > 20); // a month and more: five days a second is not too quick for them
        Assert.False(held);
    }

    /// <summary>Only the marker rests. The place that the facts are worked out from goes on.</summary>
    [Fact]
    public void TheFactsGoOnWhileTheMarkerRests()
    {
        var craft = Circling();
        double jd = Start + 5;
        for (int k = 0; k < 30; k++)
        {
            craft.Lapse.Advance(jd += Frame, 86_400, Frame, craft, World);
            craft.UpdatePosition(jd);
        }
        Assert.Equal(craft.Track.RelativeAt(jd), craft.PositionAt(jd));
        // The marker rests on the path, or a little beside it while it calmly goes to where the orbit of now has the resting place.
        var rest = craft.Track.RelativeAt(craft.Lapse.CraftJd(jd));
        Assert.Equal(craft.Lapse.BesideThePath ?? rest, craft.Position);
        Assert.InRange((craft.Position - rest).Length / rest.Length, 0, 0.01);
        Assert.True((craft.Position - craft.PositionAt(jd)).Length * AuKm > 0.5);
    }
}
