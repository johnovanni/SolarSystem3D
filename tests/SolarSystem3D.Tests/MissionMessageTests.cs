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

    private static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0) => new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    private static MissionMessage At(Mission m, DateTime utc) => MissionMessages.At(m, m.Events.Last(e => e.Utc <= utc), utc);

    /// <summary>SS-050: six hours before Voyager 1 is nearest to Jupiter, the message was still about its launch, a year and a half before.</summary>
    [Fact]
    public void BetweenTwoEventsItSaysWhatComesNext()
    {
        Assert.Equal(new MissionMessage("Next: Jupiter", "March 5, 1979, 12:04 UTC", "Latest event: Launch, September 5, 1977."), At(Voyager1, Utc(1979, 3, 5, 6)));
        Assert.Equal(MissionMessages.For(Named("Jupiter")), At(Voyager1, Utc(1979, 3, 5, 13)));
        Assert.Equal("Next: Io", At(Voyager1, Utc(1979, 3, 5, 14)).Title); // Io is nearer in time now
        // Only the day of this event is known: the app has it at noon, and must not give that as its time.
        Assert.Equal(new MissionMessage("Next: Interstellar space", "August 25, 2012 UTC", "Latest event: Pale Blue Dot photo, February 14, 1990."), At(Voyager1, Utc(2000, 1, 1)));
    }

    [Fact]
    public void WithTwoCraftItSaysWhoseEventsTheyAre()
    {
        var cassini = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
        var landing = cassini.Events.Single(e => e.Name == "Landing");
        var message = At(cassini, landing.Utc.AddMinutes(-1));
        Assert.Equal("Next: Landing (Huygens)", message.Title);
        Assert.Contains("(Huygens), January 14, 2005.", message.Text);
    }

    [Fact]
    public void ThereIsTimeToReadEveryMessage()
    {
        foreach (var e in MissionCatalog.All.SelectMany(m => m.Events)) Assert.InRange(MissionMessages.For(e).ReadingSeconds, 5, 25);
        Assert.Equal(3 + 6 / 3.0, new MissionMessage("One", "two three", "four five six").ReadingSeconds);
        Assert.Equal(new MissionMessage("Next: Jupiter", "March 5, 1979, 12:04 UTC", ""), MissionMessages.Next(Voyager1, Named("Jupiter"), null));
    }

    /// <summary>For one craft, only its own events count: while Huygens lands, Cassini is between Titan and Enceladus.</summary>
    [Fact]
    public void ForOneCraftItSaysWhatThatCraftDoes()
    {
        var m = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
        MissionEvent Of(string name) => m.Events.Single(e => e.Name == name);
        var landing = Of("Landing").Utc.AddMinutes(-10);
        Assert.Equal(new MissionMessage("Next: Enceladus (Cassini)", "July 14, 2005, 19:55 UTC", "Latest event: Titan (Cassini), October 26, 2004."),
            MissionMessages.At(m, Of("Titan"), landing, m.CraftFor("cassini")));
        Assert.Equal("Next: Landing (Huygens)", MissionMessages.At(m, Of("Parachute"), landing, m.CraftFor("huygens")).Title);
        // Nothing more is to come for Huygens.
        Assert.Equal(MissionMessages.For(Of("Last data")), MissionMessages.At(m, Of("Last data"), Utc(2008, 1, 1), m.CraftFor("huygens")));
    }

    /// <summary>The message is true at every moment up to the next event, as it stays while the clock runs: it has no countdown.</summary>
    [Fact]
    public void ForEveryMissionTheMessageIsAboutTheNearerEvent()
    {
        foreach (var m in MissionCatalog.All)
        {
            for (int k = 0; k < m.Events.Count; k++)
            {
                var (e, next) = (m.Events[k], k + 1 < m.Events.Count ? m.Events[k + 1] : null);
                Assert.Equal(MissionMessages.For(e), MissionMessages.At(m, e, e.Utc));
                if (next is null)
                {
                    Assert.Equal(MissionMessages.For(e), MissionMessages.At(m, e, e.Utc.AddYears(10))); // nothing to come
                    continue;
                }
                var half = (next.Utc - e.Utc) / 2;
                if (half > Second) Assert.Equal(MissionMessages.For(e), MissionMessages.At(m, e, e.Utc + Second));
                if (half <= TimeSpan.Zero) continue;
                var before = MissionMessages.At(m, e, next.Utc.AddTicks(-1));
                Assert.StartsWith($"Next: {next.Name}", before.Title);
                Assert.StartsWith($"Latest event: {e.Name}", before.Text);
                Assert.Equal(before, MissionMessages.At(m, e, next.Utc - half * 0.99));
                Assert.DoesNotContain("12:00 UTC", before.DateText);
            }
        }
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
