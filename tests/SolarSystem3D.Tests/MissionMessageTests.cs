using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

public class MissionMessageTests
{
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0);
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private static MissionEvent Named(string name) => Voyager1.Events.Single(e => e.Name == name);

    [Fact]
    public void EachEventIsReachedInBothDirections()
    {
        foreach (var m in MissionCatalog.All)
            foreach (var e in m.Events)
            {
                Assert.Same(e, MissionMessages.Reached(m, e.Utc - Second, e.Utc));
                Assert.Same(e, MissionMessages.Reached(m, e.Utc - Second, e.Utc + Second));
                Assert.Same(e, MissionMessages.Reached(m, e.Utc + Second, e.Utc));
                Assert.Same(e, MissionMessages.Reached(m, e.Utc + Second, e.Utc - Second));
                // Leaving it is not reaching it again, and neither is standing still.
                Assert.Null(MissionMessages.Reached(m, e.Utc, e.Utc + Second));
                Assert.Null(MissionMessages.Reached(m, e.Utc, e.Utc - Second));
                Assert.Null(MissionMessages.Reached(m, e.Utc, e.Utc));
            }
    }

    [Fact]
    public void ALongStepShowsTheLastEventItPassed()
    {
        var between = new DateTime(1985, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Same(Named("Saturn"), MissionMessages.Reached(Voyager1, Voyager1.Events[0].Utc, between));
        Assert.Same(Named("Pale Blue Dot photo"), MissionMessages.Reached(Voyager1, new(2040, 1, 1, 0, 0, 0, DateTimeKind.Utc), between));
    }

    [Fact]
    public void TheMessageHasTheEventsNameDateAndText()
    {
        var e = Named("Titan");
        Assert.Equal(new MissionMessage(e.Name, e.DateText, e.Message), MissionMessages.For(e));
    }

    [Fact]
    public void OutsideThePathItSaysWhyTheCraftIsHidden()
    {
        foreach (var m in MissionCatalog.All)
        {
            var before = MissionMessages.Hidden(m, m.Main, MissionState.BeforeLaunch);
            Assert.Contains(m.Name, before.Text);
            Assert.Contains($"{m.Events[0].Utc.Year}", before.Text);
            // It also shows in the hour after the real launch.
            Assert.DoesNotContain("not launched", before.Text);
            Assert.DoesNotContain("has not", before.Text);

            var after = MissionMessages.Hidden(m, m.Main, MissionState.AfterEnd);
            // A craft whose path ends for a reason of its own (Cassini) says why; the others are shown until the end of the app's planets.
            Assert.Contains(m.Main.EndNote ?? "January 1, 2050 UTC", after.Text);
            Assert.All(new[] { before, after }, x => Assert.True(x.Text.Length < 160));
            // A craft's own end note takes the place of the title "After the path ends" (the plan, Task 5).
            Assert.Equal((true, m.Main.EndNote is null), (before.Title.Length > 0, after.Title.Length > 0));
        }
        Assert.Equal("Voyager 1 is not shown on this date. Its path starts on September 5, 1977, at 13:59 UTC, 63 minutes after launch.",
            MissionMessages.Hidden(Voyager1, Voyager1.Main, MissionState.BeforeLaunch).Text);
    }

    /// <summary>Pathfinder's path starts at the launch itself, so the text must not say "0 minutes after launch".</summary>
    [Fact]
    public void TheMarsMissionsSayWhereTheirPathStarts()
    {
        var pathfinder = MissionCatalog.All.Single(m => m.Id == "pathfinder");
        Assert.Equal("Mars Pathfinder is not shown on this date. Its path starts on December 4, 1996, at 06:58 UTC, at the launch.",
            MissionMessages.Hidden(pathfinder, pathfinder.Main, MissionState.BeforeLaunch).Text);
        var spirit = MissionCatalog.All.Single(m => m.Id == "spirit");
        Assert.Equal("Spirit is not shown on this date. Its path starts on June 10, 2003, at 18:31 UTC, 33 minutes after launch.",
            MissionMessages.Hidden(spirit, spirit.Main, MissionState.BeforeLaunch).Text);
        foreach (var m in MissionCatalog.All.Where(m => m.Group == "Mars"))
            Assert.DoesNotContain(" 0 minutes", MissionMessages.Hidden(m, m.Main, MissionState.BeforeLaunch).Text);
    }

    /// <summary>In orbit: why there is no marker, where the craft really is, and when the marker comes back. The gap ends on the day of the landing.</summary>
    [Fact]
    public void InOrbitTheMessageSaysWhyThereIsNoMarkerWhereTheCraftIsAndWhenItReturns()
    {
        var tianwen = MissionCatalog.All.Single(m => m.Id == "tianwen-1");
        var message = MissionMessages.Hidden(tianwen, tianwen.Main, MissionState.InOrbit);
        Assert.Equal("In orbit around Mars", message.Title);
        Assert.Equal("Tianwen-1 is circling Mars. The app has no tracked orbit for it, so no marker shows until May 14, 2021, the day its lander touches down.", message.Text);
        Assert.True(message.Text.Length <= 138); // the room kept free for a message
        Assert.Equal(new DateTime(2021, 5, 14), tianwen.Landing!.TouchdownUtc.Date);
        var track = PathData.Default.Track(tianwen.NaifId); // the gap ends on that day, an hour before the touchdown
        Assert.True(track.IsInGap(AstroCore.Astronomy.AstroTime.ToJulianDayTT(new DateTime(2021, 5, 14, 22, 0, 0, DateTimeKind.Utc))));
        Assert.False(track.IsInGap(AstroCore.Astronomy.AstroTime.ToJulianDayTT(new DateTime(2021, 5, 14, 22, 30, 0, DateTimeKind.Utc))));
    }

    /// <summary>The clock's stop after a landing: the message says what happened and how to go on.</summary>
    [Fact]
    public void TheStopAfterALandingSaysHowToGoOn()
    {
        var (later, none) = (MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), true), MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), false));
        Assert.Equal("Clock stopped", later.Title);
        Assert.Equal("Stopped one Mars day after landing. Press Next event or Play (space bar) to go on.", later.Text);
        Assert.Equal("Stopped one Mars day after landing. Press Play (space bar) to go on.", none.Text);
        Assert.Equal("", later.DateText);
        Assert.True(later.Text.Length <= 138);
    }

    [Fact]
    public void EveryMessageIsOneOrTwoPlainSentences()
    {
        foreach (var m in MissionCatalog.All.Where(m => m.Group == "Mars" || m.Id == "cassini-huygens"))
            foreach (var e in m.Events)
            {
                var message = MissionMessages.For(e);
                // The room kept free for a message (RideCamera.MessageHeight) was made for the longest of the Voyagers', 138 characters.
                Assert.True(message.Text.Length <= 138, $"{m.Name}, {e.Name}: {message.Text.Length}");
                Assert.InRange(message.Text.Split(". ").Length, 1, 2);
                Assert.DoesNotContain("colour", message.Text);
                Assert.DoesNotContain("metre", message.Text);
                Assert.DoesNotContain("centre", message.Text);
                Assert.DoesNotContain("NASA says", message.Text);
                Assert.DoesNotContain("  ", message.Text);
            }
    }

    [Fact]
    public void AfterTheEndALandedCraftIsNotCalledAPredictedPath()
    {
        var spirit = MissionCatalog.All.Single(m => m.Id == "spirit");
        Assert.Equal("Spirit is not shown on this date. The app shows it until January 1, 2050 UTC.", MissionMessages.Hidden(spirit, spirit.Main, MissionState.AfterEnd).Text);
        Assert.Equal("Voyager 1 is not shown on this date. Its predicted path ends on January 1, 2050 UTC.", MissionMessages.Hidden(Voyager1, Voyager1.Main, MissionState.AfterEnd).Text);
    }

    /// <summary>Cassini–Huygens: where each craft is when it is hidden, in the plan's words.</summary>
    [Fact]
    public void CassiniAndHuygensSayWhereTheyAre()
    {
        var m = MissionCatalog.All.Single(x => x.Id == "cassini-huygens");
        var (cassini, huygens) = (m.CraftFor("cassini"), m.CraftFor("huygens"));
        Assert.Equal("Huygens rides on Cassini until December 25, 2004.", MissionMessages.Hidden(m, huygens, MissionState.Carried).Text);
        Assert.Equal("Cassini burned up in Saturn's atmosphere on September 15, 2017, so that it could never land on a moon that might have life.",
            MissionMessages.Hidden(m, cassini, MissionState.AfterEnd).Text);
        Assert.Equal("", MissionMessages.Hidden(m, cassini, MissionState.AfterEnd).Title);
        Assert.Equal("After the path ends", MissionMessages.Hidden(m, huygens, MissionState.AfterEnd).Title);
        Assert.Equal("Cassini–Huygens is not shown on this date. Its path starts on October 15, 1997, at 09:27 UTC, 44 minutes after launch.",
            MissionMessages.Hidden(m, cassini, MissionState.BeforeLaunch).Text);
        Assert.Equal("Huygens is not shown on this date. The app shows it until January 1, 2050 UTC.", MissionMessages.Hidden(m, huygens, MissionState.AfterEnd).Text);
    }
}
