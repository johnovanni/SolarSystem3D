using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

public class MissionMessageTests
{
    private static readonly Mission Voyager1 = MissionCatalog.All[0];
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
            var before = MissionMessages.Hidden(m, MissionState.BeforeLaunch);
            Assert.Contains(m.Name, before.Text);
            Assert.Contains($"{m.Events[0].Utc.Year}", before.Text);
            // It also shows in the hour after the real launch.
            Assert.DoesNotContain("not launched", before.Text);
            Assert.DoesNotContain("has not", before.Text);

            var after = MissionMessages.Hidden(m, MissionState.AfterEnd);
            Assert.Contains("January 1, 2050 UTC", after.Text);
            Assert.All(new[] { before, after }, x => Assert.True(x.Text.Length < 160 && x.Title.Length > 0));
        }
        Assert.Equal("Voyager 1 is not shown on this date. Its path starts on September 5, 1977, at 13:59 UTC, 63 minutes after launch.",
            MissionMessages.Hidden(Voyager1, MissionState.BeforeLaunch).Text);
    }

    /// <summary>Pathfinder's path starts at the launch itself, so the text must not say "0 minutes after launch".</summary>
    [Fact]
    public void TheMarsMissionsSayWhereTheirPathStarts()
    {
        var pathfinder = MissionCatalog.All.Single(m => m.Id == "pathfinder");
        Assert.Equal("Mars Pathfinder is not shown on this date. Its path starts on December 4, 1996, at 06:58 UTC, at the launch.",
            MissionMessages.Hidden(pathfinder, MissionState.BeforeLaunch).Text);
        Assert.Equal("Spirit is not shown on this date. Its path starts on June 10, 2003, at 18:31 UTC, 33 minutes after launch.",
            MissionMessages.Hidden(MissionCatalog.All.Single(m => m.Id == "spirit"), MissionState.BeforeLaunch).Text);
        foreach (var m in MissionCatalog.All.Where(m => m.Group == "Mars"))
            Assert.DoesNotContain(" 0 minutes", MissionMessages.Hidden(m, MissionState.BeforeLaunch).Text);
        Assert.Equal("Tianwen-1 is in orbit on this date, and its orbit is not drawn.",
            MissionMessages.Hidden(MissionCatalog.All.Single(m => m.Id == "tianwen-1"), MissionState.InOrbit).Text);
    }

    [Fact]
    public void EveryMessageIsOneOrTwoPlainSentences()
    {
        foreach (var m in MissionCatalog.All.Where(m => m.Group == "Mars"))
            foreach (var e in m.Events)
            {
                var message = MissionMessages.For(e);
                // The room kept free for a message (RideCamera.MessageHeight) was made for the longest of the Voyagers', 138 characters.
                Assert.True(message.Text.Length <= 138, $"{m.Name}, {e.Name}: {message.Text.Length}");
                Assert.InRange(message.Text.Split(". ").Length, 1, 2);
                Assert.DoesNotContain("colour", message.Text);
                Assert.DoesNotContain("metre", message.Text);
                Assert.DoesNotContain("centre", message.Text);
            }
    }

    [Fact]
    public void AfterTheEndALandedCraftIsNotCalledAPredictedPath()
    {
        var spirit = MissionCatalog.All.Single(m => m.Id == "spirit");
        Assert.Equal("Spirit is not shown on this date. The app shows it until January 1, 2050 UTC.", MissionMessages.Hidden(spirit, MissionState.AfterEnd).Text);
        Assert.Equal("Voyager 1 is not shown on this date. Its predicted path ends on January 1, 2050 UTC.", MissionMessages.Hidden(Voyager1, MissionState.AfterEnd).Text);
    }
}
