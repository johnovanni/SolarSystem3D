using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Tests;

/// <summary>Missions on the view model, without a scene.</summary>
public class MissionsViewModelTests
{
    private static readonly Mission Voyager1 = MissionCatalog.All[0], Voyager2 = MissionCatalog.All[1];
    private static readonly DateTime Before = new(2026, 12, 15, 18, 30, 21, 345, DateTimeKind.Utc);
    private static readonly TimeSpan Frame = TimeSpan.FromSeconds(1 / 60.0);

    /// <summary>Stands in for the scene and writes down what it is asked.</summary>
    private sealed class Scene : IMissionScene
    {
        public readonly List<string> Asked = [];
        public object View = new();
        public object CaptureView() { Asked.Add("capture"); return View; }
        public void RideAlong(bool waitForCamera) => Asked.Add(waitForCamera ? "arrive" : "ride");
        public void WholePath() => Asked.Add("whole");
        public bool CloseUp(CelestialBody body) { Asked.Add("close-up of " + body.Name); return false; }
        public void EventReached() => Asked.Add("event");
        public void DateSet() => Asked.Add("date");
        public void Leave(object? view) => Asked.Add(ReferenceEquals(view, View) ? "leave to the same view" : "leave to another view");
    }

    private static (MainViewModel Vm, MissionsViewModel Missions, SolarSystem System, Scene Scene) Open()
    {
        var vm = TestApp.ViewModel(out var system);
        var scene = new Scene();
        vm.Missions.Scene = scene;
        vm.Clock.Utc = Before;
        return (vm, vm.Missions, system, scene);
    }

    /// <summary>A moon with a map that is near can be looked at from close by, and there is a way back.</summary>
    [Fact]
    public void AMoonBeingPassedHasACloseUp()
    {
        var (vm, missions, _, scene) = Open();
        missions.StartCommand.Execute(Voyager2);
        Assert.False(missions.HasCloseUp); // the launch: our own Moon is near, but it is not being passed
        foreach (string moon in new[] { "Ganymede", "Triton" })
        {
            missions.GoToEventCommand.Execute(Named(Voyager2, moon));
            Assert.Equal("Close-up of " + moon, missions.CloseUpText);
            scene.Asked.Clear();
            missions.CloseUpCommand.Execute(null);
            Assert.Equal(["close-up of " + moon], scene.Asked);
            Assert.Equal(moon, vm.SelectedBody!.Name);
            Assert.Equal(MissionView.Elsewhere, missions.View);
            Assert.True(missions.CanGoBack);
            missions.BackToCraftCommand.Execute(null);
            Assert.Equal("ride", scene.Asked[^1]);
            Assert.Same(missions.Craft, vm.SelectedBody);
        }
        missions.GoToEventCommand.Execute(Named(Voyager2, "Uranus"));
        Assert.False(missions.HasCloseUp); // Miranda has no map
        Assert.Equal("", missions.CloseUpText);
        missions.GoToEventCommand.Execute(Named(Voyager2, "Triton"));
        missions.LeaveCommand.Execute(null);
        Assert.False(missions.HasCloseUp);
    }

    private static MissionEvent Named(Mission m, string name) => m.Events.Single(e => e.Name == name);

    private static DateTime Utc(int year, int month = 1, int day = 1) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NothingIsOnAtFirst()
    {
        var (vm, missions, _, _) = Open();
        Assert.False(missions.IsOn);
        Assert.Null(missions.Current);
        Assert.Null(missions.Craft);
        Assert.Null(missions.Message);
        Assert.Equal((MissionState.None, -1, false, false, false),
            (missions.State, missions.EventIndex, missions.IsAuto, missions.IsRideAlong, missions.IsWholePath));
        Assert.Equal(TimeRate.All, missions.SpeedChoices);
        Assert.Same(vm.Clock.Rate, missions.SpeedChoice);
        Assert.True(missions.StartCommand.CanExecute(Voyager1));
        foreach (var command in new[] { missions.LeaveCommand, missions.RideAlongCommand, missions.WholePathCommand, missions.NextEventCommand, missions.PreviousEventCommand })
            Assert.False(command.CanExecute(null));
        missions.IsAuto = true; // not offered outside a mission
        Assert.False(missions.IsAuto);
    }

    [Fact]
    public void AMissionNeedsTheCatalogs()
    {
        var vm = TestApp.EmptyViewModel();
        Assert.False(vm.Missions.StartCommand.CanExecute(Voyager1));
        vm.Missions.StartCommand.Execute(Voyager1);
        Assert.False(vm.Missions.IsOn);
    }

    [Fact]
    public void StartingGoesToTheLaunchAndRides()
    {
        var (vm, missions, _, scene) = Open();
        vm.Clock.IsReversed = true;
        missions.StartCommand.Execute(Voyager1);

        Assert.Same(Voyager1, missions.Current);
        Assert.Equal("Voyager 1", missions.Craft!.Name);
        Assert.Equal((Voyager1.Events[0].Utc, true, false), (vm.Clock.Utc, vm.Clock.IsRunning, vm.Clock.IsReversed));
        Assert.Equal((MissionState.Flying, 0, true, true, false),
            (missions.State, missions.EventIndex, missions.IsAuto, missions.IsRideAlong, missions.IsWholePath));
        Assert.Equal(MissionMessages.For(Voyager1.Events[0]), missions.Message);
        Assert.Same(missions.Craft, vm.SelectedBody);
        Assert.Equal(["capture", "arrive"], scene.Asked);
    }

    /// <summary>The whole cycle: start, switch, change things, leave. What comes back is from before the first mission.</summary>
    [Fact]
    public void StartSwitchAndLeave()
    {
        var (vm, missions, system, scene) = Open();
        var jupiter = system.Find("Jupiter");
        var week = TimeRate.All.Single(r => r.Name == "1 week / s");
        (vm.SelectedBody, vm.Clock.Rate, vm.Clock.IsReversed, vm.Clock.IsRunning) = (jupiter, week, true, true);

        missions.StartCommand.Execute(Voyager1);
        var first = missions.Craft;
        for (int k = 0; k < 600; k++) vm.Clock.Advance(Frame);
        missions.NextEventCommand.Execute(null);
        missions.StartCommand.Execute(Voyager2);
        Assert.NotSame(first, missions.Craft);
        Assert.Same(missions.Craft, vm.SelectedBody);
        Assert.Equal(MissionMessages.For(Voyager2.Events[0]), missions.Message);

        vm.SelectedBody = system.Find("Vesta") ?? system.Asteroids.First();
        (vm.Clock.Rate, vm.Clock.IsRunning, vm.Clock.Utc) = (TimeRate.All[0], false, Utc(1600));
        missions.WholePathCommand.Execute(null);
        missions.LeaveCommand.Execute(null);

        Assert.Equal((Before, true, true, week), (vm.Clock.Utc, vm.Clock.IsRunning, vm.Clock.IsReversed, vm.Clock.Rate));
        Assert.Null(vm.Clock.AutoSecondsPerSecond);
        Assert.Null(vm.Clock.PauseAt);
        Assert.Same(jupiter, vm.SelectedBody);
        Assert.Equal((false, null, null, null, MissionState.None, -1, false),
            (missions.IsOn, missions.Current, missions.Craft, missions.Message, missions.State, missions.EventIndex, missions.IsAuto));
        Assert.Equal(1, scene.Asked.Count(a => a == "capture"));
        Assert.Equal("leave to the same view", scene.Asked[^1]);
        Assert.False(missions.LeaveCommand.CanExecute(null));

        // The clock is an ordinary one again: no messages, and it does not stop in 2050.
        vm.Clock.Utc = Voyager1.Events[3].Utc;
        Assert.Null(missions.Message);
        (vm.Clock.IsReversed, vm.Clock.Utc) = (false, MissionPace.PathEnd.AddSeconds(-1));
        vm.Clock.Advance(Frame);
        Assert.True(vm.Clock.IsRunning);
        Assert.True(vm.Clock.Utc > MissionPace.PathEnd);
    }

    [Fact]
    public void LeavingRestoresNoSelection()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        missions.LeaveCommand.Execute(null);
        Assert.Null(vm.SelectedBody);
        Assert.Equal((Before, false), (vm.Clock.Utc, vm.Clock.IsRunning));
    }

    [Fact]
    public void AfterAReloadTheAsteroidOrCometWithTheSameIdIsSelected()
    {
        var (vm, missions, system, _) = Open();
        foreach (var body in new CelestialBody[] { system.Asteroids.First(), system.Comets.First() })
            foreach (bool stillThere in new[] { true, false })
            {
                vm.SelectedBody = system.SmallBodies.First(b => b.Id == body.Id);
                missions.StartCommand.Execute(Voyager1);
                TestApp.ViewModel(out var fresh);
                system.ReplaceSmallBodies(fresh.SmallBodies.Where(b => stillThere || b.Id != body.Id).ToList());
                missions.LeaveCommand.Execute(null);
                Assert.Same(stillThere ? system.SmallBodies.Single(b => b.Id == body.Id) : null, vm.SelectedBody);
                Assert.Equal(Before, vm.Clock.Utc);
            }
    }

    [Fact]
    public void ABodyStillThereIsSelectedAgain()
    {
        var (vm, missions, system, _) = Open();
        foreach (var body in new CelestialBody[] { system.Asteroids.First(), system.Comets.First(), system.Sun, system.Moons.First(), system.DwarfPlanets.First() })
        {
            vm.SelectedBody = body;
            missions.StartCommand.Execute(Voyager1);
            missions.LeaveCommand.Execute(null);
            Assert.Same(body, vm.SelectedBody);
        }
    }

    // ------------------------------------------------------------------ speed

    [Fact]
    public void AutoFollowsTheDateBothWaysAndSaysWhatItIsSlowedFor()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        foreach (bool back in new[] { false, true })
        {
            vm.Clock.IsReversed = back;
            for (int k = 0; k < 2000; k++)
            {
                var (rate, slowedFor) = MissionPace.At(Voyager1, Voyager1.Main, vm.Clock.Utc);
                Assert.Equal(rate, vm.Clock.AutoSecondsPerSecond);
                Assert.Same(slowedFor, missions.SlowedFor);
                vm.Clock.Advance(Frame);
            }
        }
        vm.Clock.Utc = Named(Voyager1, "Saturn").Utc;
        Assert.Equal("Auto, slowed for Saturn", missions.AutoText);
        vm.Clock.Utc = Utc(1985);
        Assert.Equal("Auto", missions.AutoText);
    }

    [Fact]
    public void ChoosingASpeedTurnsAutoOffAndAutoCanBeChosenAgain()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        Assert.Same(TimeRate.Auto, missions.SpeedChoice);
        Assert.Equal([TimeRate.Auto, .. TimeRate.All], missions.SpeedChoices);
        var raised = new List<string?>();
        missions.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        missions.SpeedChoice = vm.Clock.Rate; // also the one that was chosen before Auto
        Assert.False(missions.IsAuto);
        Assert.Null(vm.Clock.AutoSecondsPerSecond);
        Assert.Null(missions.SlowedFor);
        Assert.Contains(nameof(missions.IsAuto), raised);
        Assert.Contains(nameof(missions.SpeedChoice), raised);

        missions.SpeedChoice = TimeRate.Auto;
        Assert.True(missions.IsAuto);
        vm.Clock.Rate = TimeRate.All[2];
        Assert.False(missions.IsAuto);
        Assert.Same(TimeRate.All[2], missions.SpeedChoice);
        missions.IsAuto = true;
        Assert.Equal(MissionPace.At(Voyager1, Voyager1.Main, vm.Clock.Utc).Rate, vm.Clock.AutoSecondsPerSecond);

        // The list offers nothing for a moment while its choices change.
        missions.SpeedChoice = null;
        Assert.True(missions.IsAuto);
        missions.StartCommand.Execute(Voyager2);
        Assert.True(missions.IsAuto);
    }

    [Fact]
    public void TheClockPausesAtTheEndWithAMessage()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.Utc = Utc(2049, 12, 20);
        Assert.Equal(MissionState.Flying, missions.State);
        for (int k = 0; k < 60 && vm.Clock.IsRunning; k++) vm.Clock.Advance(Frame);
        Assert.Equal((MissionPace.PathEnd, false), (vm.Clock.Utc, vm.Clock.IsRunning));
        Assert.Equal(MissionState.AfterEnd, missions.State);
        Assert.Equal(MissionMessages.Hidden(Voyager1, Voyager1.Main, MissionState.AfterEnd), missions.Message);
        Assert.Equal(Voyager1.Events.Count - 1, missions.EventIndex);
    }

    // ------------------------------------------------------------------ events and messages

    /// <summary>Running through the mission at the automatic speed shows every event's message, and running back shows them all again.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EveryEventShowsItsMessageInBothDirections(int mission)
    {
        var m = MissionCatalog.All[mission];
        var (vm, missions, _, scene) = Open();
        missions.StartCommand.Execute(m);
        var shown = new List<string>();
        missions.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(missions.Message)) shown.Add(missions.Message?.Title ?? "none"); };
        while (vm.Clock.IsRunning) vm.Clock.Advance(Frame);
        Assert.Equal([.. m.Events.Skip(1).Select(e => e.Name), "After the path ends"], shown);
        Assert.Equal(m.Events.Count - 1, scene.Asked.Count(a => a == "event"));

        shown.Clear();
        (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
        while (vm.Clock.Utc > m.LaunchUtc.AddYears(-1)) vm.Clock.Advance(Frame);
        // The path starts less than a minute before the launch event, so the launch message shows for a frame or two, or not at all.
        shown.Remove("Launch");
        Assert.Equal(["none", .. m.Events.Reverse().SkipLast(1).Select(e => e.Name), "Before the path starts"], shown);
        Assert.Equal((MissionState.BeforeLaunch, -1), (missions.State, missions.EventIndex));
    }

    [Fact]
    public void AMessageStaysUntilTheNextEventOrUntilClosed()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.Utc = Utc(1978);
        Assert.Equal("Launch", missions.Message!.Title);
        missions.CloseMessageCommand.Execute(null);
        Assert.Null(missions.Message);
        vm.Clock.Utc = Utc(1979);
        Assert.Null(missions.Message);
        vm.Clock.Utc = Utc(1980);
        Assert.Equal("Io", missions.Message!.Title);

        // Going to the same event again shows it again.
        missions.GoToEventCommand.Execute(Voyager1.Events[2]);
        missions.CloseMessageCommand.Execute(null);
        missions.GoToEventCommand.Execute(Voyager1.Events[2]);
        Assert.Equal("Io", missions.Message!.Title);
    }

    /// <summary>After a date set by hand the message is about the latest event by then, whichever way the clock went, and never about a later one.</summary>
    [Fact]
    public void AfterADateSetByHandTheMessageIsForTheLatestEventByThen()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        void At(DateTime utc, string title)
        {
            vm.Clock.Utc = utc;
            Assert.Equal(title, missions.Message?.Title);
        }
        At(Utc(1980, 9, 5), "Io");
        vm.StepCommand.Execute("-1y"); // 1979-09-05
        Assert.Equal("Io", missions.Message!.Title);
        vm.StepCommand.Execute("-1y"); // 1978-09-05, over Io and Jupiter
        Assert.Equal("Launch", missions.Message!.Title);
        At(Utc(2026, 12, 1), "One light-day from Earth");
        At(Utc(1981, 2, 1), "Saturn");
        missions.GoToEventCommand.Execute(Named(Voyager1, "Saturn"));
        vm.StepCommand.Execute("-1h"); // Saturn itself is now to come
        Assert.Equal("Titan", missions.Message!.Title);

        // Nothing between the two dates: a closed message stays closed, and an open one stays.
        missions.CloseMessageCommand.Execute(null);
        vm.StepCommand.Execute("-1h");
        Assert.Null(missions.Message);
        vm.StepCommand.Execute("+1h");
        Assert.Null(missions.Message);
        vm.StepCommand.Execute("+1d"); // over Saturn
        Assert.Equal("Saturn", missions.Message!.Title);
        vm.StepCommand.Execute("+1y");
        Assert.Equal("Saturn", missions.Message!.Title);

        // Running back over an event shows that event, as before. A date set after that does not leave it there.
        missions.GoToEventCommand.Execute(Named(Voyager1, "Pale Blue Dot photo"));
        vm.Clock.Utc = vm.Clock.Utc.AddDays(1);
        (vm.Clock.Rate, vm.Clock.IsReversed, vm.Clock.IsRunning) = (TimeRate.All.Single(r => r.Name == "1 week / s"), true, true);
        missions.CloseMessageCommand.Execute(null);
        vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
        Assert.Equal(("Pale Blue Dot photo", 4), (missions.Message?.Title, missions.EventIndex));
        vm.StepCommand.Execute("-1d");
        Assert.Equal("Saturn", missions.Message!.Title);
    }

    /// <summary>With planets drawn too large the craft can be inside one. A note gives the number as the slider shows it, or with decimals where that would be 1.</summary>
    [Theory]
    [InlineData(1, "")]
    [InlineData(1.003, "")]
    [InlineData(1.12, "1.12 times")]
    [InlineData(1.4, "1.4 times")]
    [InlineData(1.5, "2 times")]
    [InlineData(9.6, "10 times")]
    [InlineData(1000, "1000 times")]
    public void ANoteSaysHowMuchTooLargeThePlanetsAre(double scale, string times)
    {
        var (vm, missions, _, _) = Open();
        vm.Display.BodyScale = scale;
        Assert.Equal(("", false), (missions.SizeNote, missions.HasNotes)); // not without a mission
        missions.StartCommand.Execute(Voyager1);
        string note = times == "" ? "" : $"Planets and moons are drawn {times} too large, so the spacecraft can look inside them";
        Assert.Equal((note, note != ""), (missions.SizeNote, missions.HasNotes));

        var changed = new List<string?>();
        missions.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        vm.Display.BodyScale = 1;
        Assert.Equal(("", false), (missions.SizeNote, missions.HasNotes));
        vm.Display.BodyScale = scale;
        Assert.Equal(note, missions.SizeNote);
        Assert.True(scale == 1 || (changed.Contains(nameof(missions.SizeNote)) && changed.Contains(nameof(missions.HasNotes))));
        changed.Clear();
        missions.LeaveCommand.Execute(null);
        Assert.Equal(("", false), (missions.SizeNote, missions.HasNotes));
        Assert.Contains(nameof(missions.SizeNote), changed);
        Assert.Contains(nameof(missions.HasNotes), changed);
    }

    /// <summary>Back from after the end of the path, the latest event shows again, unless the user closed its message or the one about the end.</summary>
    [Theory]
    [InlineData("nothing", "One light-day from Earth")]
    [InlineData("the event", null)]
    [InlineData("the end", null)]
    public void BackFromAfterTheEndTheLatestEventShows(string closed, string? title)
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        missions.GoToEventCommand.Execute(Voyager1.Events[^1]);
        if (closed == "the event") missions.CloseMessageCommand.Execute(null);
        vm.SelectedDate = Utc(2060);
        Assert.Equal("After the path ends", missions.Message!.Title);
        if (closed == "the end") missions.CloseMessageCommand.Execute(null);
        vm.SelectedDate = Utc(2040);
        Assert.Equal(title, missions.Message?.Title);

        // Over an event, it shows whatever was closed before.
        vm.SelectedDate = Utc(2060);
        vm.SelectedDate = Utc(2015);
        Assert.Equal("Interstellar space", missions.Message!.Title);
        missions.GoToEventCommand.Execute(Voyager1.Events[^1]);
        vm.SelectedDate = Utc(2060);
        vm.SelectedDate = Utc(2040);
        Assert.Equal("One light-day from Earth", missions.Message!.Title); // asked for again since it was closed
    }

    /// <summary>The view is aimed again after a date set by hand, and only then: not by running, at any speed, up to the end of the path and the calendar.</summary>
    [Fact]
    public void OnlyADateSetByHandIsADateSetByHand()
    {
        var (vm, missions, _, scene) = Open();
        missions.StartCommand.Execute(Voyager1);
        int Dates() => scene.Asked.Count(a => a == "date");
        foreach (var rate in TimeRate.All)
        {
            vm.Clock.Rate = rate;
            foreach (bool reversed in new[] { false, true })
            {
                (vm.Clock.IsReversed, vm.Clock.IsRunning) = (reversed, true);
                for (int k = 0; k < 40; k++) vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
            }
        }
        foreach (var e in Voyager1.Events) missions.GoToEventCommand.Execute(e);
        Assert.Equal(0, Dates());

        var set = new Action[]
        {
            () => vm.NowCommand.Execute(null), () => vm.StepCommand.Execute("-1h"), () => vm.StepCommand.Execute("+1y"),
            () => vm.SelectedDate = Utc(1985, 6, 1), () => vm.TimeText = "03:00",
        };
        foreach (var (by, k) in set.Select((a, k) => (a, k)))
        {
            by();
            Assert.Equal(k + 1, Dates());
        }
        missions.LeaveCommand.Execute(null);
        Assert.Equal(set.Length, Dates());
    }

    [Fact]
    public void EditingTheClockHidesAndShows()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        foreach (var utc in new[] { Voyager1.LaunchUtc.AddMinutes(10), Utc(1960), DateTime.MinValue, Utc(1977, 9, 5) })
        {
            vm.Clock.Utc = utc;
            Assert.Equal(MissionState.BeforeLaunch, missions.State);
            Assert.Equal(MissionMessages.Hidden(Voyager1, Voyager1.Main, MissionState.BeforeLaunch), missions.Message);
            Assert.Same(Voyager1.Events[0], missions.Session.Next(vm.Clock.Utc));
            Assert.True(missions.NextEventCommand.CanExecute(null));
            Assert.False(missions.PreviousEventCommand.CanExecute(null));
        }
        missions.CloseMessageCommand.Execute(null);
        vm.StepCommand.Execute("-1d");
        Assert.Null(missions.Message); // closed, and nothing new to say

        vm.NowCommand.Execute(null);
        Assert.Equal(MissionState.Flying, missions.State);
        Assert.NotNull(missions.Message);
        vm.Clock.Utc = DateTime.MaxValue;
        Assert.Equal("After the path ends", missions.Message!.Title);
        Assert.False(missions.NextEventCommand.CanExecute(null));
        Assert.True(missions.PreviousEventCommand.CanExecute(null));
        vm.Clock.Utc = Utc(2045);
        Assert.Equal("One light-day from Earth", missions.Message!.Title); // it is shown again, so the message no longer holds
        vm.SelectedDate = Utc(1981, 6, 1);
        Assert.Equal((MissionState.Flying, 4), (missions.State, missions.EventIndex));
    }

    [Fact]
    public void NextAndPreviousStepThroughTheEvents()
    {
        var (vm, missions, system, scene) = Open();
        missions.StartCommand.Execute(Voyager2);
        missions.WholePathCommand.Execute(null);
        Assert.Equal((false, true), (missions.IsRideAlong, missions.IsWholePath));
        vm.Clock.IsRunning = false;
        vm.SelectedBody = system.Find("Earth");
        for (int k = 1; k < Voyager2.Events.Count; k++)
        {
            missions.NextEventCommand.Execute(null);
            Assert.Equal((Voyager2.Events[k].Utc, k), (vm.Clock.Utc, missions.EventIndex));
            Assert.Equal(MissionMessages.For(Voyager2.Events[k]), missions.Message);
            Assert.Equal((true, "arrive"), (missions.IsRideAlong, scene.Asked[^1]));
            Assert.Same(missions.Craft, vm.SelectedBody);
        }
        Assert.False(missions.NextEventCommand.CanExecute(null));
        for (int k = Voyager2.Events.Count - 2; k >= 0; k--)
        {
            missions.PreviousEventCommand.Execute(null);
            Assert.Equal((Voyager2.Events[k].Utc, k), (vm.Clock.Utc, missions.EventIndex));
        }
        Assert.False(missions.PreviousEventCommand.CanExecute(null));
        Assert.False(vm.Clock.IsRunning); // a jump neither starts nor stops the clock
        missions.GoToEventCommand.Execute(Voyager1.Events[3]); // not of this mission
        Assert.Equal(0, missions.EventIndex);
    }

    [Fact]
    public void AnotherBodyCanBeSelectedWithoutLeaving()
    {
        var (vm, missions, system, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.SelectedBody = system.Find("Saturn");
        for (int k = 0; k < 100; k++) vm.Clock.Advance(Frame);
        Assert.True(missions.IsOn && missions.IsRideAlong);
        Assert.Equal("Saturn", vm.SelectedBody!.Name);
        missions.RideAlongCommand.Execute(null);
        Assert.Same(missions.Craft, vm.SelectedBody);
    }

    // ------------------------------------------------------------------ Mars: the stop after a landing

    private static readonly Mission Curiosity = MissionCatalog.All.Single(m => m.Id == "curiosity"), Tianwen = MissionCatalog.All.Single(m => m.Id == "tianwen-1");

    /// <summary>One Mars day after the touchdown: where the clock stops by itself.</summary>
    private static DateTime StopOf(Mission m) => MissionPace.StopAfter(m, m.Main, m.Events[0].Utc)!.Value;

    /// <summary>Runs the clock in steps of a quarter of a second until it stops, or for at most 20 minutes of real time.</summary>
    private static void RunToTheStop(MainViewModel vm)
    {
        for (int k = 0; k < 4800 && vm.Clock.IsRunning; k++) vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
    }

    /// <summary>With Auto on and running forward, the clock stops exactly one Mars day after the landing and says so. Play goes on, and so does Next event.</summary>
    [Fact]
    public void AutoStopsExactlyOneMarsDayAfterTheLandingAndPlayGoesOn()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Curiosity);
        Assert.Equal(StopOf(Curiosity), vm.Clock.PauseAt); // Auto and running forward from the launch: the stop is the next one ahead
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddMinutes(-30);
        RunToTheStop(vm);
        Assert.Equal((StopOf(Curiosity), false), (vm.Clock.Utc, vm.Clock.IsRunning));
        Assert.Equal(MissionState.Landed, missions.State);
        Assert.Equal(MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), false), missions.Message);
        Assert.Equal("Stopped one Mars day after landing. Press Play (space bar) to go on.", missions.Message!.Text); // Curiosity has no later event
        Assert.Equal(Curiosity.EndUtc, vm.Clock.PauseAt); // from the stop on, the next stop is the end of the mission

        // Play goes on, and the message of the latest event is back: it is no longer true that the clock stopped.
        vm.Clock.IsRunning = true;
        Assert.Equal(MissionMessages.For(Curiosity.Events.Single(e => e.Name == "Landing")), missions.Message);
        vm.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(vm.Clock.IsRunning);
        Assert.True(vm.Clock.Utc > StopOf(Curiosity));
        Assert.Equal(MissionState.Landed, missions.State);
    }

    /// <summary>A lander with a later event says "Next event" and goes on to it; Curiosity has none, so its text does not name the button and the button is off.</summary>
    [Theory]
    [InlineData("spirit")]
    [InlineData("perseverance")]
    public void NextEventGoesOnFromTheStop(string id)
    {
        var mission = MissionCatalog.All.Single(m => m.Id == id);
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(mission);
        vm.Clock.Utc = mission.Landing!.TouchdownUtc.AddMinutes(-30);
        RunToTheStop(vm);
        Assert.Equal(MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), true), missions.Message);
        Assert.Equal("Stopped one Mars day after landing. Press Next event or Play (space bar) to go on.", missions.Message!.Text);
        var after = mission.Events.First(e => e.Utc > vm.Clock.Utc);
        Assert.True(missions.NextEventCommand.CanExecute(null));
        missions.NextEventCommand.Execute(null);
        Assert.Equal((after.Utc, MissionMessages.For(after)), (vm.Clock.Utc, missions.Message));
    }

    [Fact]
    public void WithoutALaterEventTheStopDoesNotNameNextEvent()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Curiosity);
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddMinutes(-30);
        RunToTheStop(vm);
        Assert.False(missions.NextEventCommand.CanExecute(null));
        Assert.DoesNotContain("Next event", missions.Message!.Text);
    }

    /// <summary>Leaving at the stop, with the clock running before the mission: the stop message is up and Leave sets the clock running again.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LeavingAtTheStopPutsEverythingBack(bool wasRunning)
    {
        var (vm, missions, _, _) = Open();
        vm.Clock.IsRunning = wasRunning;
        var before = vm.Clock.Utc;
        missions.StartCommand.Execute(Curiosity);
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddMinutes(-30);
        RunToTheStop(vm);
        Assert.NotNull(missions.Message);
        missions.LeaveCommand.Execute(null);
        Assert.Equal((false, null, before, wasRunning, null), (missions.IsOn, missions.Message, vm.Clock.Utc, vm.Clock.IsRunning, vm.Clock.PauseAt));
        Assert.Empty(missions.Timeline);
    }

    /// <summary>A stop gives the keyboard to the view, so that the space bar plays: a button of the missions that had it would be pressed instead.</summary>
    [Fact]
    public void TheStopIsAnnounced()
    {
        var (vm, missions, _, _) = Open();
        int stops = 0;
        missions.ClockStoppedForLanding += (_, _) => stops++;
        missions.StartCommand.Execute(Curiosity);
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddMinutes(-30);
        RunToTheStop(vm);
        Assert.Equal(1, stops);
    }

    /// <summary>
    /// Next event onto the orbit event with the clock running: the first frame is already past the end of the path, in orbit. The event's message
    /// stays up, also 5 real seconds later.
    /// </summary>
    [Fact]
    public void TheOrbitEventsMessageStaysWhenTheClockRunsOnIntoOrbit()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Tianwen);
        var orbit = Tianwen.Events.Single(e => e.Name == "Orbit around Mars");
        vm.Clock.Utc = Tianwen.Events[0].Utc.AddDays(10);
        vm.Clock.IsRunning = true;
        missions.NextEventCommand.Execute(null);
        Assert.Equal((orbit.Utc, MissionMessages.For(orbit)), (vm.Clock.Utc, missions.Message));
        for (int k = 0; k < 20; k++) vm.Clock.Advance(TimeSpan.FromSeconds(0.25)); // 5 seconds
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.True(vm.Clock.Utc > new DateTime(2021, 2, 10, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(MissionMessages.For(orbit), missions.Message);
    }

    /// <summary>
    /// The marker is gone in orbit, so there is always a message. When the event's message is no longer up, nothing is kept: after running through
    /// the gap (which clears it) and back into it, and after closing it and running on.
    /// </summary>
    [Fact]
    public void InOrbitThereIsNeverNoMessage()
    {
        var orbit = Tianwen.Events.Single(e => e.Name == "Orbit around Mars");
        var inOrbit = new DateTime(2021, 4, 1, 0, 0, 0, DateTimeKind.Utc);
        var afterTheGap = new DateTime(2021, 5, 14, 22, 30, 0, DateTimeKind.Utc);
        void RunTo(MainViewModel vm, DateTime utc) => vm.Clock.AddSeconds((utc - vm.Clock.Utc).TotalSeconds);

        // Through the gap and back into it.
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Tianwen);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Tianwen.Events[0].Utc.AddDays(10);
        missions.NextEventCommand.Execute(null);
        RunTo(vm, inOrbit);
        Assert.Equal(MissionMessages.For(orbit), missions.Message); // the event that was the latest keeps its message
        RunTo(vm, afterTheGap);
        Assert.Equal(MissionState.Flying, missions.State);
        Assert.Null(missions.Message);
        RunTo(vm, afterTheGap.AddMinutes(-30));
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.Equal("In orbit around Mars", missions.Message?.Title);

        // The message closed just after Next event, and the clock runs into orbit.
        (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Tianwen);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Tianwen.Events[0].Utc.AddDays(10);
        missions.NextEventCommand.Execute(null);
        missions.CloseMessageCommand.Execute(null);
        RunTo(vm, inOrbit);
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.Equal("In orbit around Mars", missions.Message?.Title);
    }

    [Fact]
    public void SearchFindsTheLandingPlace()
    {
        var missions = TestApp.ViewModel(out _).Missions;
        foreach (var (text, name) in new[] { ("Gale", "Curiosity"), ("Jezero", "Perseverance"), ("Gusev", "Spirit"), ("Utopia", "Tianwen-1") })
        {
            missions.FindText = text;
            Assert.Equal([name], missions.Groups.Single().Missions.Select(m => m.Mission.Name));
        }
    }
    /// <summary>The stop belongs to Auto running forward from before it: not backwards, not at another speed, not from a later date.</summary>
    [Fact]
    public void NoStopBackwardsAtAnotherSpeedOrFromALaterDate()
    {
        var (vm, missions, _, _) = Open();
        var stop = StopOf(Curiosity);
        missions.StartCommand.Execute(Curiosity);

        // Backwards, through the stop.
        vm.Clock.Utc = stop.AddHours(2);
        Assert.Equal(Curiosity.EndUtc, vm.Clock.PauseAt); // from a later date, there is no stop ahead
        (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
        for (int k = 0; k < 40; k++) vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
        Assert.True(vm.Clock.IsRunning);
        Assert.True(vm.Clock.Utc < stop.AddHours(-2));
        Assert.NotEqual(MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), false), missions.Message);

        // Forward again from before the stop: it stops, as the stop is ahead again.
        vm.Clock.IsReversed = false;
        Assert.Equal(stop, vm.Clock.PauseAt);
        RunToTheStop(vm);
        Assert.Equal((stop, false), (vm.Clock.Utc, vm.Clock.IsRunning));

        // Another speed: none.
        vm.Clock.Utc = stop.AddHours(-3);
        missions.SpeedChoice = TimeRate.All.Single(r => r.Name == "1 day / s");
        Assert.Equal(Curiosity.EndUtc, vm.Clock.PauseAt);
        vm.Clock.IsRunning = true;
        vm.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(vm.Clock.IsRunning);
        Assert.True(vm.Clock.Utc > stop);
        // Auto again, from before the stop: the stop is back.
        vm.Clock.Utc = stop.AddHours(-3);
        missions.SpeedChoice = TimeRate.Auto;
        Assert.Equal(stop, vm.Clock.PauseAt);

        // The Voyagers have no such stop, and a mission that is left has none.
        missions.StartCommand.Execute(Voyager1);
        Assert.Equal(Voyager1.EndUtc, vm.Clock.PauseAt);
        missions.LeaveCommand.Execute(null);
        Assert.Null(vm.Clock.PauseAt);
    }

    /// <summary>The other Mars landers stop too, the Voyagers do not. A date typed in after the stop keeps the clock going.</summary>
    [Fact]
    public void EveryLanderStopsAfterItsLandingAndStartedLaterDoesNot()
    {
        foreach (var m in MissionCatalog.All.Where(m => m.Landing is not null))
        {
            var (vm, missions, _, _) = Open();
            missions.StartCommand.Execute(m);
            vm.Clock.Utc = m.Landing!.TouchdownUtc.AddHours(-1);
            RunToTheStop(vm);
            Assert.True(vm.Clock.Utc == m.Landing.TouchdownUtc.AddSeconds(GroundFacts.For("499").SolarDaySeconds), m.Name);
            Assert.False(vm.Clock.IsRunning, m.Name);

            vm.Clock.Utc = m.Landing.TouchdownUtc.AddSeconds(GroundFacts.For("499").SolarDaySeconds).AddMinutes(1);
            vm.Clock.IsRunning = true;
            vm.Clock.Advance(TimeSpan.FromSeconds(0.5));
            Assert.True(vm.Clock.IsRunning, m.Name);
        }
    }

    // ------------------------------------------------------------------ Mars: the speed on the ground

    [Fact]
    public void OnTheGroundTheSpeedSaysSoWhenTheCapBindsAndNoEventIsToBlame()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Curiosity);
        var landing = Curiosity.Landing!.TouchdownUtc;
        vm.Clock.Utc = landing;
        Assert.Equal("Speed: auto, slowed for the landing", missions.SpeedText);
        vm.Clock.Utc = landing.AddDays(0.5);
        Assert.Equal(GroundFacts.For("499").GroundRate, vm.Clock.AutoSecondsPerSecond);
        Assert.Equal("Speed: auto, one hour a second on the ground", missions.SpeedText);
        Assert.Equal("Auto, one hour a second on the ground", missions.AutoText);
        vm.Clock.Utc = Curiosity.Events[1].Utc;
        Assert.Equal("Speed: auto, slowed for entry into the atmosphere", missions.SpeedText);
        vm.Clock.Utc = Curiosity.Events[0].Utc.AddDays(60);
        Assert.Equal("Speed: auto", missions.SpeedText);

        // Told to the window: the text changes when the state does, not only when the event does.
        var raised = new List<string?>();
        missions.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
        vm.Clock.Utc = landing.AddDays(0.5);
        Assert.Contains(nameof(missions.SpeedText), raised);
        missions.SpeedChoice = TimeRate.All[3];
        Assert.Equal("Speed: 1 hour per second", missions.SpeedText);
    }

    // ------------------------------------------------------------------ Mars: in orbit

    /// <summary>An event reached by running while in orbit shows its message: the one about why there is no marker does not hide it.</summary>
    [Fact]
    public void AnEventReachedInOrbitShowsItsMessage()
    {
        var midway = new MissionEvent("Midway", "April 1, 2021 UTC", Utc(2021, 4, 1), "A test event in the middle of the orbit.", TimeSpan.Zero, null, null);
        var mission = Tianwen with { Events = [.. Tianwen.Events.Where(e => e.Utc < midway.Utc), midway, .. Tianwen.Events.Where(e => e.Utc > midway.Utc)] };
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(mission);
        vm.Clock.Utc = Utc(2021, 3, 31);
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.Equal(MissionMessages.Hidden(mission, mission.Main, MissionState.InOrbit), missions.Message);
        missions.SpeedChoice = TimeRate.All.Single(r => r.Name == "1 day / s");
        vm.Clock.IsRunning = true;
        vm.Clock.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.Equal(MissionMessages.For(midway), missions.Message);

        // Backwards over it, the same.
        vm.Clock.Utc = Utc(2021, 4, 2);
        missions.CloseMessageCommand.Execute(null);
        vm.Clock.IsReversed = true;
        vm.Clock.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(MissionMessages.For(midway), missions.Message);
    }

    /// <summary>
    /// Running backwards past the launch passes the launch event, but the craft is gone there, and the message says why. (The event's own message said that it
    /// lifted off.)
    /// </summary>
    [Fact]
    public void RunningBackPastTheLaunchSaysWhyTheCraftIsGone()
    {
        foreach (var m in new[] { Voyager1, Curiosity })
        {
            var (vm, missions, _, _) = Open();
            missions.StartCommand.Execute(m);
            vm.Clock.Utc = m.Events[0].Utc.AddHours(30);
            missions.SpeedChoice = TimeRate.All.Single(r => r.Name == "1 day / s");
            (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
            for (int k = 0; k < 120; k++) vm.Clock.Advance(TimeSpan.FromSeconds(1 / 30.0));
            Assert.Equal(MissionState.BeforeLaunch, missions.State);
            Assert.Equal(MissionMessages.Hidden(m, m.Main, MissionState.BeforeLaunch), missions.Message);
        }
    }

    /// <summary>A frame can pass the entry and end in orbit. The entry's message would then be about a craft that is not coming down.</summary>
    [Fact]
    public void RunningBackIntoTheOrbitSaysWhyThereIsNoMarker()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Tianwen);
        vm.Clock.Utc = Tianwen.Landing!.TouchdownUtc.AddDays(1);
        missions.SpeedChoice = TimeRate.All.Single(r => r.Name == "1 week / s");
        (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
        for (int k = 0; k < 30; k++) vm.Clock.Advance(TimeSpan.FromSeconds(1 / 30.0));
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.Equal(MissionMessages.Hidden(Tianwen, Tianwen.Main, MissionState.InOrbit), missions.Message);
    }

    /// <summary>Pathfinder's path starts in the middle of a minute, half a minute before its launch event. A date typed there shows the craft, so the message that it is not shown goes.</summary>
    [Fact]
    public void ADateBetweenTheStartOfThePathAndTheLaunchEventHasNoOldMessage()
    {
        var pathfinder = MissionCatalog.All.Single(m => m.Id == "pathfinder");
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(pathfinder);
        vm.Clock.IsRunning = false;
        vm.StepCommand.Execute("-1h");
        Assert.Equal((MissionState.BeforeLaunch, "Before the path starts"), (missions.State, missions.Message?.Title));
        vm.Clock.Utc = new DateTime(1996, 12, 4, 6, 58, 10, DateTimeKind.Utc);
        Assert.Equal((MissionState.Flying, -1), (missions.State, missions.EventIndex));
        Assert.Null(missions.Message);
    }

    [Fact]
    public void EnteringTheOrbitByHandShowsWhyThereIsNoMarker()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Tianwen);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Utc(2021, 3, 20);
        Assert.Equal(MissionState.InOrbit, missions.State);
        Assert.Equal("In orbit around Mars", missions.Message!.Title);
        Assert.Contains("no tracked orbit", missions.Message.Text);
        vm.Clock.Utc = Tianwen.Landing!.TouchdownUtc.AddMinutes(1);
        Assert.Equal(MissionState.Landed, missions.State);
    }

    // ------------------------------------------------------------------ Mars: the note about the size of the planets

    [Fact]
    public void TheSizeNoteIsTrueInEveryState()
    {
        var (vm, missions, _, _) = Open();
        vm.Display.BodyScale = 3;
        missions.StartCommand.Execute(Curiosity);
        vm.Clock.IsRunning = false;
        var changed = new List<string?>();
        missions.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        // In flight the craft can be inside a planet that is drawn too large.
        Assert.Equal("Planets and moons are drawn 3 times too large, so the spacecraft can look inside them", missions.SizeNote);
        // On the ground it stands on the ground of the larger planet.
        changed.Clear();
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddHours(1);
        Assert.Equal("Planets and moons are drawn 3 times too large. The marker is on the ground of the larger Mars", missions.SizeNote);
        Assert.Contains(nameof(missions.SizeNote), changed);
        Assert.Contains(nameof(missions.HasNotes), changed);
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddSeconds(-5); // still coming down
        Assert.Equal("Planets and moons are drawn 3 times too large, so the spacecraft can look inside them", missions.SizeNote);

        // In orbit nothing is shown that could be inside.
        missions.StartCommand.Execute(Tianwen);
        vm.Clock.Utc = Utc(2021, 3, 20);
        Assert.Equal("Planets and moons are drawn 3 times too large", missions.SizeNote);
        // Before the path starts and after it ends no craft is shown, and the Voyagers too say only how large the planets are.
        vm.Clock.Utc = Utc(2051);
        Assert.Equal("Planets and moons are drawn 3 times too large", missions.SizeNote);
        vm.Clock.Utc = Utc(2019);
        Assert.Equal("Planets and moons are drawn 3 times too large", missions.SizeNote);
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.Utc = Utc(1960);
        Assert.Equal("Planets and moons are drawn 3 times too large", missions.SizeNote);
        vm.Clock.Utc = Utc(2060);
        Assert.Equal("Planets and moons are drawn 3 times too large", missions.SizeNote);
        vm.Clock.Utc = Utc(1980);
        Assert.Equal("Planets and moons are drawn 3 times too large, so the spacecraft can look inside them", missions.SizeNote);
        vm.Display.BodyScale = 1;
        Assert.Equal("", missions.SizeNote);
    }
}
