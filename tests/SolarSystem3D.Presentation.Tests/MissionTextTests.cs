using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Tests;

/// <summary>What the Missions tab, the timeline and the panel on the right say in each state, without a window.</summary>
public class MissionTextTests
{
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0), Voyager2 = NumberedMissions.Numbered(1);
    private static readonly Mission CassiniHuygens = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");

    private static DateTime Utc(int year, int month = 1, int day = 1) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    // ------------------------------------------------------------------ the facts are right at once

    /// <summary>With the clock stopped and nothing else having moved yet, the panel shows the new date's values, for every kind of body.</summary>
    [Fact]
    public void TheFactsAreRightAtOnceWhenTheDateChanges()
    {
        var vm = TestApp.ViewModel(out var system);
        vm.Clock.IsRunning = false;
        var bodies = new CelestialBody[]
        {
            system.Sun, system.Find("Earth")!, system.Find("Saturn")!, system.Find("Moon")!, system.Find("Titan")!, system.Find("Pluto")!, system.Find("Charon")!,
            system.Asteroids.First(), system.Comets.First(),
        };
        foreach (var body in bodies)
        {
            vm.SelectedBody = body;
            foreach (var utc in new[] { Utc(1980, 11, 12), Utc(2026, 12, 15), Utc(1700) })
            {
                var before = TestApp.Rows(vm);
                vm.Clock.Utc = utc;
                var atOnce = TestApp.Rows(vm);
                system.Update(vm.Clock.JulianDateTT);
                vm.RefreshInfo();
                Assert.Equal(TestApp.Rows(vm), atOnce);
                Assert.NotEqual(before, atOnce);
            }
        }
    }

    [Fact]
    public void JumpingToAnEventWithTheClockStoppedShowsItsFactsAtOnce()
    {
        var vm = TestApp.ViewModel(out var system);
        vm.Missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        foreach (var e in Voyager1.Events)
        {
            vm.Missions.GoToEventCommand.Execute(e);
            Assert.Equal(MissionFacts.At(vm.Missions.Craft!, system, e.Utc)!.Rows, TestApp.Rows(vm));
        }
        vm.Clock.Utc = Utc(1960);
        Assert.Equal([("Position", "None on this date")], TestApp.Rows(vm));
        vm.Clock.Utc = Utc(1985);
        Assert.Equal("Distance to Pluto", vm.InfoRows[1].Label);
    }

    /// <summary>While the clock runs, the facts are filled in a few times a second. When it stops, they must be those of the date it stopped on.</summary>
    [Fact]
    public void PausingLeavesTheFactsOfTheDateItPausedOn()
    {
        var vm = TestApp.ViewModel(out var system);
        vm.Missions.StartCommand.Execute(Voyager1);
        var craft = vm.Missions.Craft!;
        vm.Clock.Rate = TimeRate.All.Single(r => r.Name == "1 week / s");
        foreach (var body in new CelestialBody[] { craft, system.Find("Jupiter")!, system.Find("Moon")! })
            foreach (string way in new[] { "pause button", "date box", "end of the calendar", "end of the path" })
            {
                vm.SelectedBody = body;
                vm.Clock.IsReversed = false;
                vm.Clock.Utc = way switch { "end of the calendar" => SimulationClock.MaxTime.AddDays(-1), "end of the path" => MissionPace.PathEnd.AddDays(-1), _ => Utc(1979, 6) };
                vm.Clock.IsRunning = true;
                for (int k = 0; k < 30 && vm.Clock.IsRunning; k++) vm.Clock.Advance(TimeSpan.FromSeconds(1 / 30.0));
                if (way == "pause button") vm.TogglePlayCommand.Execute(null);
                else if (way == "date box") vm.Clock.IsRunning = false; // what the window does when the box gets the focus
                Assert.False(vm.Clock.IsRunning);
                var shown = TestApp.Rows(vm);
                vm.RefreshInfo();
                Assert.True(TestApp.Rows(vm).SequenceEqual(shown), $"{body.Name}, {way}: {string.Join("; ", shown.Except(TestApp.Rows(vm)))}");
            }
    }

    /// <summary>The rows stay the same objects while their labels do, so that a screen reader keeps its place.</summary>
    [Fact]
    public void TheRowsChangeInPlace()
    {
        var vm = TestApp.ViewModel(out var system);
        vm.Missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        foreach (var body in new CelestialBody[] { vm.Missions.Craft!, system.Find("Saturn")! })
        {
            vm.SelectedBody = body;
            vm.Clock.Utc = Utc(1985);
            var rows = vm.InfoRows.ToList();
            var before = TestApp.Rows(vm);
            var told = new List<string?>();
            rows[1].PropertyChanged += (_, e) => told.Add(e.PropertyName);
            vm.Clock.Utc = Utc(1985, 2);
            Assert.Equal(rows.Count, vm.InfoRows.Count);
            Assert.All(rows.Zip(vm.InfoRows), p => Assert.Same(p.First, p.Second));
            Assert.NotEqual(before, TestApp.Rows(vm));
            Assert.Equal(["Value"], told);
        }
        vm.SelectedBody = system.Find("Titan"); // other labels: other rows
        Assert.Contains(vm.InfoRows, r => r.Label == "Distance from Saturn");
    }

    /// <summary>Choosing the mission that is on already does not throw the user back to the launch.</summary>
    [Fact]
    public void ChoosingTheMissionThatIsOnRidesAlong()
    {
        var vm = TestApp.ViewModel(out var system);
        var missions = vm.Missions;
        missions.StartCommand.Execute(Voyager1);
        missions.WholePathCommand.Execute(null);
        missions.CloseMessageCommand.Execute(null);
        vm.SelectedBody = system.Find("Saturn");
        (vm.Clock.Utc, vm.Clock.IsRunning) = (Utc(1985), false);
        missions.CloseMessageCommand.Execute(null);
        missions.SpeedChoice = TimeRate.All[3];
        missions.StartCommand.Execute(Voyager1);
        Assert.Equal((Utc(1985), false, true, true), (vm.Clock.Utc, vm.Clock.IsRunning, missions.IsRideAlong, vm.IsCraftSelected));
        Assert.Same(TimeRate.All[3], missions.SpeedChoice);
        Assert.Null(missions.Message);
        missions.StartCommand.Execute(Voyager2);
        Assert.Equal(Voyager2.Events[0].Utc, vm.Clock.Utc);
    }

    // ------------------------------------------------------------------ the panel on the right

    [Fact]
    public void ThePanelShowsTheCraftOrAWayBackToIt()
    {
        var vm = TestApp.ViewModel(out var system);
        var missions = vm.Missions;
        Assert.False(vm.IsCraftSelected);
        Assert.False(missions.CanGoBack);
        Assert.Equal("", missions.BackText);

        missions.StartCommand.Execute(Voyager1);
        Assert.Equal((true, "Voyager 1", "NASA, launched 1977", false), (vm.IsCraftSelected, vm.SelectedTitle, vm.SelectedType, missions.CanGoBack));

        var raised = new List<string?>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
        missions.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
        foreach (var other in new[] { system.Find("Saturn"), null })
        {
            raised.Clear();
            vm.SelectedBody = other;
            Assert.Equal((false, true, "Back to Voyager 1"), (vm.IsCraftSelected, missions.CanGoBack, missions.BackText));
            Assert.Contains(nameof(vm.IsCraftSelected), raised);
            Assert.Contains(nameof(missions.CanGoBack), raised);
            missions.BackToCraftCommand.Execute(null);
            Assert.True(vm.IsCraftSelected);
        }
        vm.SelectedBody = system.Find("Saturn");
        missions.StartCommand.Execute(Voyager2);
        Assert.Equal((true, "Voyager 2", false, "Back to Voyager 2"), (vm.IsCraftSelected, vm.SelectedTitle, missions.CanGoBack, missions.BackText));

        missions.LeaveCommand.Execute(null);
        Assert.False(vm.IsCraftSelected);
        Assert.False(missions.CanGoBack);
        Assert.Equal("Click an object in the view, or search for one.", vm.SelectedType);
    }

    /// <summary>Back only selects the craft while a mission view is on, as the user may have turned it. From another body it also goes there.</summary>
    [Fact]
    public void BackGoesToTheCraftOnlyIfTheViewHasLeftIt()
    {
        var vm = TestApp.ViewModel(out var system);
        var missions = vm.Missions;
        var asked = new List<string>();
        missions.Scene = new Scene(asked);
        missions.StartCommand.Execute(Voyager1);

        foreach (bool whole in new[] { false, true })
        {
            if (whole) missions.WholePathCommand.Execute(null);
            vm.SelectedBody = system.Find("Saturn");
            asked.Clear();
            missions.BackToCraftCommand.Execute(null);
            Assert.True(vm.IsCraftSelected);
            Assert.Empty(asked);
            Assert.Equal(whole, missions.IsWholePath);
        }
        vm.SelectedBody = system.Find("Saturn");
        missions.View = MissionView.Elsewhere;
        missions.BackToCraftCommand.Execute(null);
        Assert.Equal(["ride"], asked);
        Assert.True(missions.IsRideAlong);
    }

    private sealed class Scene(List<string> asked) : IMissionScene
    {
        public object CaptureView() => this;
        public void RideAlong(bool waitForCamera) => asked.Add("ride");
        public void WholePath() => asked.Add("whole");
        public bool CloseUp(CelestialBody body) => false;
        public void EventReached() { }
        public void DateSet() { }
        public void Leave(object? view) { }
    }

    // ------------------------------------------------------------------ the list

    [Fact]
    public void TheListIsGroupedAndCanBeSearched()
    {
        var missions = TestApp.ViewModel(out _).Missions;
        Assert.Equal(["The Moon", "Mars", "Outer planets", "Asteroids and comets", "Mercury and Venus"], missions.Groups.Select(g => g.Name)); // the nearest first
        Assert.Equal(MissionCatalog.All.Where(m => m.Group == "The Moon").Select(m => m.Name), missions.Groups[0].Missions.Select(m => m.Mission.Name));
        Assert.Equal(["Giotto", "NEAR Shoemaker", "Rosetta and Philae", "Dawn", "Hayabusa2", "OSIRIS-REx", "Lucy", "DART", "Psyche", "Hera"], missions.Groups[3].Missions.Select(m => m.Mission.Name));
        Assert.Equal(["Mariner 2", "Venera 7", "Venera 9", "Venera 10", "Venera 13", "Venera 14", "Vega 1", "Vega 2", "Magellan", "MESSENGER", "Akatsuki", "BepiColombo"], missions.Groups[4].Missions.Select(m => m.Mission.Name));
        Assert.Equal(["Pioneer 10", "Pioneer 11", "Voyager 1", "Voyager 2", "Galileo", "Cassini–Huygens", "New Horizons", "Juno", "JUICE", "Europa Clipper"], missions.Groups[2].Missions.Select(m => m.Mission.Name));
        Assert.Equal("NASA, launched 1972", missions.Groups[2].Missions[0].Mission.FlownBy);
        // Inside Mars, in order of launch, as the catalog has them.
        var mars = missions.Groups[1].Missions.Select(m => m.Mission).ToList();
        Assert.Equal(["Mariner 4", "Viking 1", "Viking 2", "Mars Pathfinder", "Spirit", "Opportunity", "Phoenix", "Curiosity", "InSight", "Tianwen-1", "Perseverance"], mars.Select(m => m.Name));
        Assert.Equal(mars.OrderBy(m => m.LaunchUtc), mars);
        Assert.Equal(MissionCatalog.All.Where(m => m.Group == "Mars"), mars);
        Assert.Equal("", missions.NothingFound);

        missions.FindText = "rover"; // the kind of craft, and a place: Chandrayaan-3 carried the rover Pragyan, Chang'e 3 and 4 the Yutus, Apollo 15 to 17 the Lunar Roving Vehicle
        Assert.Equal(["The Moon", "Mars"], missions.Groups.Select(g => g.Name));
        Assert.Equal(["Apollo 15", "Apollo 16", "Apollo 17", "Chang'e 3", "Chang'e 4", "Chandrayaan-3"], missions.Groups[0].Missions.Select(m => m.Mission.Name));
        Assert.Equal(["Mars Pathfinder", "Spirit", "Opportunity", "Curiosity", "Tianwen-1", "Perseverance"], missions.Groups[1].Missions.Select(m => m.Mission.Name));
        missions.FindText = "China";
        Assert.Equal(["Chang'e 3", "Chang'e 4", "Chang'e 5", "Chang'e 6"], missions.Groups[0].Missions.Select(m => m.Mission.Name));
        Assert.Equal(["Tianwen-1"], missions.Groups[1].Missions.Select(m => m.Mission.Name));
        missions.FindText = "Saturn"; // the hint under the box
        Assert.Equal(["Pioneer 11", "Voyager 1", "Voyager 2", "Cassini–Huygens"], missions.Groups.Single().Missions.Select(m => m.Mission.Name));
        missions.FindText = "uranus";
        Assert.Equal(["Voyager 2"], missions.Groups.Single().Missions.Select(m => m.Mission.Name));
        missions.FindText = " voyager ";
        Assert.Equal(2, missions.Groups.Single().Missions.Count);
        missions.FindText = "Sputnik "; // not in the app (it was "Apollo" until Apollo 8 came)
        Assert.Empty(missions.Groups);
        Assert.Equal("No mission found for \"Sputnik\".", missions.NothingFound);
        missions.FindText = "";
        Assert.Equal([MissionCatalog.All.Count(m => m.Group == "The Moon"), 11, 10, MissionCatalog.All.Count(m => m.Group == "Asteroids and comets"), MissionCatalog.All.Count(m => m.Group == "Mercury and Venus")], missions.Groups.Select(g => g.Missions.Count));
        Assert.Equal("", missions.NothingFound);
    }

    /// <summary>The rows stay the same objects, so that the keyboard focus stays on the one that was chosen.</summary>
    [Fact]
    public void TheListMarksTheMissionThatIsOn()
    {
        var missions = TestApp.ViewModel(out _).Missions;
        var (one, two) = (missions.Groups[2].Missions[2], missions.Groups[2].Missions[3]); // the Voyagers, after the Pioneers
        Assert.Equal((false, "Voyager 1, NASA, launched 1977"), (one.IsOn, one.SpokenName));
        missions.StartCommand.Execute(Voyager1);
        Assert.Equal((true, false, "Voyager 1, NASA, launched 1977, showing now"), (one.IsOn, two.IsOn, one.SpokenName));
        missions.FindText = "Triton";
        missions.StartCommand.Execute(Voyager2);
        missions.FindText = "";
        Assert.Same(one, missions.Groups[2].Missions[2]);
        Assert.Equal((false, true), (one.IsOn, two.IsOn));
        missions.LeaveCommand.Execute(null);
        Assert.False(one.IsOn || two.IsOn);
    }

    // ------------------------------------------------------------------ the timeline

    [Fact]
    public void TheTimelineMarksWhatWasReached()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        Assert.Empty(missions.Timeline);
        missions.StartCommand.Execute(Voyager1);
        var rows = missions.Timeline;
        Assert.Equal(Voyager1.Events, rows.Select(r => r.Event));
        Assert.Equal(("Launch", "1977", true, false), (rows[0].Name, rows[0].Year, rows[0].IsFirst, rows[0].IsLast));
        Assert.True(rows[^1].IsLast);

        void Expect(int current, string last, string next)
        {
            Assert.Equal(rows.Select((_, k) => (k <= current, k == current)), rows.Select(r => (r.IsReached, r.IsCurrent)));
            Assert.Equal((last, next), (missions.LastEventText, missions.NextEventText));
        }
        Expect(0, "Latest event: Launch, 1977", "Next event: Jupiter, 1979");
        Assert.Equal("Launch, September 5, 1977 UTC, the latest event reached", rows[0].SpokenName);
        Assert.Equal("Jupiter, March 5, 1979 UTC, still to come", rows[1].SpokenName);
        missions.GoToEventCommand.Execute(Voyager1.Events[4]);
        Expect(4, "Latest event: Saturn, 1980", "Next event: Pale Blue Dot photo, 1990");
        Assert.Equal("Titan, November 12, 1980 UTC, passed", rows[3].SpokenName);
        missions.GoToEventCommand.Execute(Voyager1.Events[^1]);
        Expect(7, "Latest event: One light-day from Earth, 2026", "Next event: none");
        vm.Clock.Utc = Utc(1960);
        Expect(-1, "Latest event: none yet", "Next event: Launch, 1977");
        Assert.Same(rows, missions.Timeline); // so the keyboard focus stays where it is

        missions.StartCommand.Execute(Voyager2);
        Assert.Equal(Voyager2.Events, missions.Timeline.Select(r => r.Event));
        missions.LeaveCommand.Execute(null);
        Assert.Empty(missions.Timeline);
    }

    /// <summary>With two craft the timeline says in words whose each event is: "Huygens: Landing". The Voyagers and the Mars missions keep their names.</summary>
    [Fact]
    public void TheTimelineSaysWhichCraftEachEventBelongsTo()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        missions.StartCommand.Execute(CassiniHuygens);
        vm.Clock.IsRunning = false;
        var rows = missions.Timeline;
        Assert.Equal(CassiniHuygens.Events.Select(e => (e.CraftId == "huygens" ? "Huygens: " : "Cassini: ") + e.Name), rows.Select(r => r.Name));
        Assert.Equal(["Huygens: Separation", "Huygens: Entering the atmosphere", "Huygens: Parachute", "Huygens: Landing", "Huygens: Last data"],
            rows.Where(r => r.Event.CraftId == "huygens").Select(r => r.Name));
        Assert.Equal(("Cassini: Launch", "1997"), (rows[0].Name, rows[0].Year));
        missions.GoToEventCommand.Execute(CassiniHuygens.Events.Single(e => e.Name == "Landing"));
        Assert.Equal(("Latest event: Huygens: Landing, 2005", "Next event: Huygens: Last data, 2005"), (missions.LastEventText, missions.NextEventText));
        Assert.Equal("Huygens: Landing, January 14, 2005 UTC, the latest event reached", rows.Single(r => r.Event.Name == "Landing").SpokenName);
        Assert.Equal("Cassini: Enceladus, July 14, 2005 UTC, still to come", rows.Single(r => r.Event.Name == "Enceladus").SpokenName);

        foreach (var m in MissionCatalog.All.Where(m => m.Craft.Count == 1))
        {
            missions.StartCommand.Execute(m);
            Assert.Equal(m.Events.Select(e => e.Name), missions.Timeline.Select(r => r.Name));
        }
    }

    [Fact]
    public void TheSpeedIsGivenInWords()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        var raised = new List<string>();
        missions.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(missions.SpeedText)) raised.Add(missions.SpeedText); };
        missions.StartCommand.Execute(Voyager1);
        Assert.Equal("Speed: auto, slowed for launch", missions.SpeedText);
        missions.GoToEventCommand.Execute(Voyager1.Events[4]);
        Assert.Equal("Speed: auto, slowed for Saturn", raised[^1]);
        vm.Clock.Utc = Utc(1985);
        Assert.Equal("Speed: auto", raised[^1]);
        missions.SpeedChoice = TimeRate.All.Single(r => r.Name == "1 week / s");
        Assert.Equal("Speed: 1 week per second", raised[^1]);
        missions.SpeedChoice = TimeRate.All[0];
        Assert.Equal("Speed: real time", raised[^1]);
        Assert.All(TimeRate.All, r => Assert.DoesNotContain("/", r.InWords));
    }

    [Fact]
    public void TheNoteSaysWhereThePathIsSeenFrom()
    {
        var missions = TestApp.ViewModel(out _).Missions;
        Assert.Equal("", missions.PathNote);
        missions.PathSeenFrom = "Saturn";
        Assert.Equal("Path shown as seen from Saturn", missions.PathNote);
    }

    // ------------------------------------------------------------------ the ten missions

    /// <summary>Every mission starts at its launch, shows its events in turn with facts and a message for each, and leaves what it found.</summary>
    [Fact]
    public void EveryMissionStartsShowsItsEventsAndLeavesAgain()
    {
        foreach (var m in MissionCatalog.All)
        {
            var vm = TestApp.ViewModel(out var system);
            var (missions, before) = (vm.Missions, vm.Clock.Utc);
            vm.Clock.IsRunning = false;
            missions.StartCommand.Execute(m);
            vm.Clock.IsRunning = false;
            Assert.Equal((m, MissionState.Flying, MissionMessages.For(m.Events[0]), m.Events[0].Utc), (missions.Current, missions.State, missions.Message, vm.Clock.Utc));
            Assert.Equal(MissionPace.StopAfter(m, m.Main, m.Events[0].Utc) ?? m.EndUtc, vm.Clock.PauseAt); // a Mars day after a landing, or the end
            // The mission's name for a one-craft mission, and the followed craft's for Cassini–Huygens (controller's ruling on Task 3).
            // The craft Psyche is told from the asteroid that it flies to.
            string Title() => m.Id == "psyche" ? "Psyche (craft)" : m.Craft.Count == 1 ? m.Name : missions.Session.Following!.Name;
            Assert.Equal(Title(), vm.SelectedTitle);
            foreach (var e in m.Events)
            {
                missions.GoToEventCommand.Execute(e);
                Assert.Equal(MissionMessages.For(e), missions.Message);
                Assert.Equal(MissionFacts.At(missions.Craft!, system, e.Utc)!.Rows, TestApp.Rows(vm));
                Assert.NotEmpty(missions.SpeedText);
            }
            foreach (var utc in new[] { Utc(1960), Utc(2060) })
            {
                vm.Clock.Utc = utc;
                Assert.NotNull(missions.Message);
                Assert.Equal(Title(), vm.SelectedTitle);
            }
            missions.LeaveCommand.Execute(null);
            Assert.Equal((false, null, MissionState.None, before, null), (missions.IsOn, missions.Message, missions.State, vm.Clock.Utc, vm.Clock.PauseAt));
            Assert.Empty(missions.Timeline);
            Assert.Equal("", missions.SizeNote);
            Assert.DoesNotContain(missions.Groups.SelectMany(g => g.Missions), i => i.IsOn);
        }
    }

    /// <summary>A landed craft can be left for a Voyager without leaving first: nothing of the landing stays on.</summary>
    [Fact]
    public void FromALandedCraftStraightToAVoyager()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        vm.Display.BodyScale = 2;
        var curiosity = MissionCatalog.All.Single(m => m.Id == "curiosity");
        missions.StartCommand.Execute(curiosity);
        vm.Clock.Utc = curiosity.Landing!.TouchdownUtc.AddHours(3);
        Assert.Equal(MissionState.Landed, missions.State);
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        Assert.Equal((Voyager1, MissionState.Flying, Voyager1.Events[0].Utc, 0), (missions.Current, missions.State, vm.Clock.Utc, missions.EventIndex));
        Assert.Equal(MissionMessages.For(Voyager1.Events[0]), missions.Message);
        Assert.Equal(Voyager1.EndUtc, vm.Clock.PauseAt);
        Assert.Equal("Planets and moons are drawn 2 times too large, so the spacecraft can look inside them", missions.SizeNote);
        Assert.Equal("Speed: auto, slowed for launch", missions.SpeedText);
        Assert.Equal("Voyager 1", vm.SelectedTitle);
        Assert.Equal(["Launch", "Jupiter"], missions.Timeline.Take(2).Select(e => e.Name));
        missions.LeaveCommand.Execute(null);
        Assert.False(missions.IsOn);
    }

    /// <summary>The facts panel and the messages say the right thing in each state of a Mars lander.</summary>
    [Fact]
    public void EachStateOfALanderHasItsOwnFactsAndMessage()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        var tianwen = MissionCatalog.All.Single(m => m.Id == "tianwen-1");
        missions.StartCommand.Execute(tianwen);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = tianwen.Events[0].Utc.AddDays(30);
        Assert.Equal("Nearest planet", vm.InfoRows[0].Label);
        vm.Clock.Utc = new DateTime(2021, 3, 20, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(("Where", "In orbit around Mars (orbit not drawn)"), (vm.InfoRows[0].Label, vm.InfoRows[0].Value));
        Assert.Equal((MissionState.InOrbit, "In orbit around Mars"), (missions.State, missions.Message!.Title));
        vm.Clock.Utc = tianwen.Events.Single(e => e.Name == "Entering the atmosphere").Utc.AddSeconds(60);
        Assert.Equal("Height above the landing place", vm.InfoRows[1].Label);
        Assert.StartsWith("About ", vm.InfoRows[1].Value);
        vm.Clock.Utc = tianwen.Landing!.TouchdownUtc.AddHours(2);
        Assert.Equal("Landing place", vm.InfoRows[0].Label);
        Assert.Contains("Utopia Planitia", vm.InfoRows[0].Value);
        vm.Clock.Utc = new DateTime(2051, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal("After the path ends", missions.Message!.Title);
        Assert.Equal("Tianwen-1 is not shown on this date. The app shows it until January 1, 2050 UTC.", missions.Message.Text);
        vm.Clock.Utc = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal("Before the path starts", missions.Message!.Title);
        Assert.Contains("Its path starts on July 23, 2020, at 05:59 UTC", missions.Message.Text);
    }

    // ------------------------------------------------------------------ Cassini and Huygens

    private static readonly DateTime Touchdown = LandingSites.Huygens.TouchdownUtc;

    private static string Value(MainViewModel vm, string label) => vm.InfoRows.Single(r => r.Label == label).Value;

    /// <summary>
    /// Following Huygens the facts say where it landed, on which moon of which planet, and how long a day is there. Near a moon, in flight or coming down,
    /// they give the moon and its planet.
    /// </summary>
    [Fact]
    public void TheFactsOfHuygensAndCassiniNearAMoon()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        missions.StartCommand.Execute(CassiniHuygens);
        vm.Clock.IsRunning = false;

        missions.GoToEventCommand.Execute(CassiniHuygens.Events.Single(e => e.Name == "Landing"));
        vm.Clock.Utc = Touchdown.AddHours(5);
        Assert.Equal(("Huygens", MissionState.Landed), (vm.SelectedTitle, missions.State));
        var rows = TestApp.Rows(vm);
        Assert.Equal(("Where", "Landed on Titan, a moon of Saturn"), rows[0]);
        Assert.Equal(("Landing place", "Between Adiri and Shangri-La, Titan, 10.573° S, 167.665° E"), rows[1]); // the published place, to its published decimals
        Assert.Equal("On the surface since", rows[2].Label);
        Assert.Equal("Local time there (a Titan day is 16 Earth days)", rows[3].Label);
        Assert.EndsWith(", by the Sun, a Titan day in 24 hours", rows[3].Value);
        Assert.DoesNotContain(rows, r => r.Label == "Local time there");

        // Coming down: the moon and its planet.
        vm.Clock.Utc = Touchdown.AddMinutes(-60);
        Assert.Equal(("Nearest moon", "Titan, a moon of Saturn"), TestApp.Rows(vm)[0]);

        // Cassini passing Enceladus: the planet and the moon.
        missions.GoToEventCommand.Execute(CassiniHuygens.Events.Single(e => e.Name == "Enceladus"));
        Assert.Equal("Cassini", vm.SelectedTitle);
        Assert.Equal("Saturn", Value(vm, "Nearest planet"));
        Assert.Equal("Enceladus", Value(vm, "Nearest main moon"));

        // A Mars lander on the ground keeps its rows.
        var curiosity = MissionCatalog.All.Single(m => m.Id == "curiosity");
        missions.StartCommand.Execute(curiosity);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = curiosity.Landing!.TouchdownUtc.AddHours(2);
        Assert.Equal(["Landing place", "On the surface since", "Local time there", "Distance from Earth", "Light time from Earth", "Accuracy", "Source"],
            vm.InfoRows.Select(r => r.Label));
    }

    /// <summary>Auto stops one Titan day after Huygens lands, and says how long that is.</summary>
    [Fact]
    public void TheStopOnTitanSaysHowLongADayIs()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        missions.StartCommand.Execute(CassiniHuygens);
        missions.GoToEventCommand.Execute(CassiniHuygens.Events.Single(e => e.Name == "Landing"));
        vm.Clock.IsRunning = true;
        for (int k = 0; k < 20_000 && vm.Clock.IsRunning; k++) vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
        Assert.False(vm.Clock.IsRunning);
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        Assert.Equal(("Clock stopped", "Stopped one Titan day (16 Earth days) after landing. Press Next event or Play (space bar) to go on."),
            (missions.Message!.Title, missions.Message.Text));
    }

    /// <summary>After Cassini's end its own end note is the message, in place of "After the path ends". The other missions keep their words.</summary>
    [Fact]
    public void AfterCassinisEndItsEndNoteIsTheMessage()
    {
        var vm = TestApp.ViewModel(out _);
        var missions = vm.Missions;
        missions.StartCommand.Execute(CassiniHuygens);
        vm.Clock.IsRunning = false;
        foreach (var utc in new[] { new DateTime(2017, 9, 15, 10, 32, 1, DateTimeKind.Utc), Utc(2020), Utc(2060) })
        {
            vm.Clock.Utc = utc;
            Assert.Equal(MissionState.AfterEnd, missions.State);
            Assert.Equal(("", "", "Cassini burned up in Saturn's atmosphere on September 15, 2017, so that it could never land on a moon that might have life."),
                (missions.Message!.Title, missions.Message.DateText, missions.Message.Text));
        }
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.Utc = Utc(2060);
        Assert.Equal(("After the path ends", "Voyager 1 is not shown on this date. Its predicted path ends on January 1, 2050 UTC."), (missions.Message!.Title, missions.Message.Text));
    }
}
