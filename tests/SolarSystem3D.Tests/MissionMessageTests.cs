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
            Assert.Contains("1977", before.Text);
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
}
