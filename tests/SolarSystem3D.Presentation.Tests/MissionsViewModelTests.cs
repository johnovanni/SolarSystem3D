using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Missions on the view model, without a scene.</summary>
public class MissionsViewModelTests(ITestOutputHelper output)
{
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0), Voyager2 = NumberedMissions.Numbered(1);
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

    /// <summary>A mission to the Moon shows the Moon, also with moons switched off. Starting another mission, or leaving, puts the owner's switch back as it was.</summary>
    [Fact]
    public void TheMoonIsShownAndThenRestored()
    {
        var (vm, missions, _, _) = Open();
        var artemis = MissionCatalog.All.Single(m => m.Id == "artemis1");
        foreach (bool own in new[] { false, true })
        {
            vm.Display.ShowMoons = own;
            missions.StartCommand.Execute(artemis);
            Assert.True(vm.Display.ShowMoons);
            missions.StartCommand.Execute(Voyager1);
            Assert.Equal(own, vm.Display.ShowMoons);
            missions.StartCommand.Execute(artemis);
            Assert.True(vm.Display.ShowMoons);
            missions.LeaveCommand.Execute(null);
            Assert.Equal(own, vm.Display.ShowMoons);
        }
    }

    private static Dictionary<string, bool> Switches(MainViewModel vm) =>
        typeof(DisplayOptions).GetProperties().Where(p => p.PropertyType == typeof(bool)).ToDictionary(p => p.Name, p => (bool)p.GetValue(vm.Display)!);

    private static void Turn(MainViewModel vm, string name, bool on) => typeof(DisplayOptions).GetProperty(name)!.SetValue(vm.Display, on);

    /// <summary>
    /// A mission shows the planets with their orbits, the names, and the stars with the constellations; no other orbits and no swarms of dots: "That makes the mission look so much clearer" (the
    /// owner, 2026-12-31, SS-096). After it all is as it was.
    /// </summary>
    [Fact]
    public void AMissionHasAClearPicture()
    {
        var (vm, missions, _, _) = Open();
        var before = Switches(vm);
        missions.StartCommand.Execute(Voyager1);
        string[] on = ["ShowPlanetOrbits", "LabelPlanets", "LabelDwarfPlanets", "LabelMoons", "LabelFeatures", "ShowStars", "ShowConstellations", "LabelStars"];
        string[] off = ["ShowDwarfPlanetOrbits", "ShowMoonOrbits", "ShowIrregularMoonOrbits", "ShowAsteroidOrbits", "ShowCometOrbits", "ShowPeriodicCometOrbits", "ShowAsteroids", "ShowComets"];
        var during = Switches(vm);
        Assert.All(on, name => Assert.True(during[name], name));
        Assert.All(off, name => Assert.False(during[name], name));
        Assert.All(before.Keys.Except(on).Except(off), name => Assert.Equal(before[name], during[name]));
        missions.StartCommand.Execute(Voyager2);
        Assert.Equal(during, Switches(vm));
        missions.LeaveCommand.Execute(null);
        Assert.Equal(before, Switches(vm));
    }

    /// <summary>"If the user has changed settings, those should stay changed": before the mission, during it, in the next one and after it.</summary>
    [Fact]
    public void WhatTheUserSwitchedStays()
    {
        var (vm, missions, _, _) = Open();
        Turn(vm, "ShowStars", true);
        Turn(vm, "ShowStars", false); // off as at the start, but the user's own choice now
        Turn(vm, "ShowMoonOrbits", false);
        Turn(vm, "ShowMoonOrbits", true);
        missions.StartCommand.Execute(Voyager1);
        Assert.Equal((false, true), (vm.Display.ShowStars, vm.Display.ShowMoonOrbits));
        Turn(vm, "LabelFeatures", false); // during a mission
        Turn(vm, "ShowComets", true);
        missions.StartCommand.Execute(Voyager2);
        Assert.Equal((false, true, false, true), (vm.Display.ShowStars, vm.Display.ShowMoonOrbits, vm.Display.LabelFeatures, vm.Display.ShowComets));
        Turn(vm, "LabelStars", false);
        missions.LeaveCommand.Execute(null);
        Assert.Equal((false, true, false, true), (vm.Display.ShowStars, vm.Display.ShowMoonOrbits, vm.Display.LabelFeatures, vm.Display.ShowComets));
        Assert.Equal((true, true, false), (vm.Display.ShowAsteroids, vm.Display.ShowDwarfPlanetOrbits, vm.Display.LabelStars));
        missions.StartCommand.Execute(Voyager1);
        Assert.Equal((false, true, false, true), (vm.Display.ShowStars, vm.Display.ShowMoonOrbits, vm.Display.LabelFeatures, vm.Display.ShowComets));
        Assert.False(vm.Display.ShowAsteroids);
    }

    /// <summary>"None of the names on the Moon is in view" answers someone who asked for names. In a mission they are on by themselves, and it would only be in the way.</summary>
    [Fact]
    public void OnlyWhoAskedForNamesIsToldThatThereAreNone()
    {
        var (vm, missions, _, _) = Open();
        Turn(vm, "LabelFeatures", true);
        missions.StartCommand.Execute(Voyager1);
        Assert.True(missions.NamesAskedFor);
        (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        Assert.False(missions.NamesAskedFor);
        Turn(vm, "LabelFeatures", false);
        Turn(vm, "LabelFeatures", true);
        Assert.True(missions.NamesAskedFor);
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

    /// <summary>Io is near enough for a close-up while Galileo's probe flies in. From the probe's entry into Jupiter's air there is none: its fall is what there is to see.</summary>
    [Fact]
    public void WhileTheProbeFallsThroughJupitersAirThereIsNoCloseUp()
    {
        var (vm, missions, _, scene) = Open();
        var galileo = MissionCatalog.All.Single(m => m.Id == "galileo");
        missions.StartCommand.Execute(galileo);
        vm.Clock.IsRunning = false;
        var (entry, last) = (Named(galileo, "Entering the atmosphere").Utc, Named(galileo, "Last data").Utc);
        missions.GoToEventCommand.Execute(Named(galileo, "Entering the atmosphere"));
        Assert.Equal("Galileo probe", missions.Craft!.Name);
        Assert.False(missions.HasCloseUp);
        vm.Clock.Utc = entry.AddMinutes(-10);
        Assert.Equal("Close-up of Io", missions.CloseUpText);
        Assert.True(missions.HasCloseUp);
        foreach (var utc in new[] { entry, entry.AddMinutes(3), entry.AddMinutes(30), last, last.AddMinutes(10) })
        {
            vm.Clock.Utc = utc;
            Assert.False(missions.HasCloseUp, $"a close-up of {missions.CloseUpBody?.Name} at {utc:HH:mm:ss}");
            scene.Asked.Clear();
            missions.CloseUpCommand.Execute(null);
            Assert.Empty(scene.Asked);
        }
    }

    /// <summary>
    /// The probe's path ends seconds after its last data. With the clock running the message of the last data stays all the same, so that it can be read. A later
    /// date set by hand says why the probe is not shown.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void TheMessageOfTheProbesLastDataStaysToBeRead(double secondsBefore)
    {
        var (vm, missions, _, _) = Open();
        var galileo = MissionCatalog.All.Single(m => m.Id == "galileo");
        var last = Named(galileo, "Last data");
        missions.StartCommand.Execute(galileo);
        vm.Clock.IsRunning = false;
        missions.GoToEventCommand.Execute(last);
        vm.Clock.Utc = last.Utc.AddSeconds(-secondsBefore);
        vm.Clock.IsRunning = true;
        while (vm.Clock.Utc < last.Utc.AddMinutes(5)) vm.Clock.Advance(Frame);
        Assert.Equal((MissionState.AfterEnd, MissionMessages.For(last)), (missions.State, missions.Message));

        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Utc(1999);
        Assert.Equal("Galileo probe", missions.Craft!.Name);
        Assert.Equal(galileo.Craft[1].EndNote, missions.Message!.Text);
    }

    /// <summary>The mission Galileo has the name of one of its two craft, so the way back to the other one names that one.</summary>
    [Fact]
    public void TheWayBackNamesTheCraftThatIsFollowed()
    {
        var (vm, missions, _, _) = Open();
        var galileo = MissionCatalog.All.Single(m => m.Id == "galileo");
        missions.StartCommand.Execute(galileo);
        vm.Clock.IsRunning = false;
        Assert.Equal("Back to Galileo", missions.BackText);
        var told = new List<string?>();
        missions.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        missions.GoToEventCommand.Execute(Named(galileo, "Parachute"));
        Assert.Equal("Back to Galileo probe", missions.BackText);
        Assert.Contains(nameof(missions.BackText), told);

        missions.StartCommand.Execute(CassiniHuygens);
        vm.Clock.IsRunning = false;
        missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Parachute"));
        Assert.Equal(("Huygens", "Back to Cassini–Huygens"), (missions.Craft!.Name, missions.BackText));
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

    /// <summary>In orbit the bar names an event only while that slows the clock: with Juno today, and a month after an event of Cassini's and of Galileo's, it names none.</summary>
    [Fact]
    public void InOrbitTheBarDoesNotBlameAnEventThatIsOver()
    {
        var (vm, missions, _, _) = Open();
        foreach (var (id, utc, text) in new[]
        {
            ("juno", Utc(2026, 11, 15), "Speed: auto, slowed for the latest pass"), ("juno", Utc(2026, 12, 18), "Speed: auto"), ("juno", Utc(2027, 6, 1), "Speed: auto"),
            ("cassini-huygens", Utc(2009, 8, 13), "Speed: auto, slowed for the equinox"), ("cassini-huygens", Utc(2009, 9, 10), "Speed: auto"),
            ("galileo", Utc(2000, 1, 5), "Speed: auto, slowed for Europa"), ("galileo", Utc(2000, 2, 1), "Speed: auto"),
        })
        {
            missions.StartCommand.Execute(MissionCatalog.All.Single(m => m.Id == id));
            vm.Clock.IsRunning = false;
            vm.Clock.Utc = utc;
            Assert.Equal((id, utc, text), (id, utc, missions.SpeedText));
        }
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
        var m = NumberedMissions.Numbered(mission);
        var (vm, missions, _, scene) = Open();
        missions.StartCommand.Execute(m);
        var shown = new List<string>();
        missions.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(missions.Message)) shown.Add(missions.Message?.Title ?? "none"); };
        while (vm.Clock.IsRunning) vm.Clock.Advance(Frame);
        // Between two events far apart the first gives way to "Next:" with the name of the second.
        for (int k = 0; k + 1 < shown.Count; k++) if (shown[k].StartsWith("Next: ")) Assert.Equal("Next: " + shown[k + 1], shown[k]);
        Assert.NotEqual(0, shown.RemoveAll(t => t.StartsWith("Next: ")));
        Assert.Equal([.. m.Events.Skip(1).Select(e => e.Name), "After the path ends"], shown);
        Assert.Equal(m.Events.Count - 1, scene.Asked.Count(a => a == "event"));

        shown.Clear();
        (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
        while (vm.Clock.Utc > m.LaunchUtc.AddYears(-1)) vm.Clock.Advance(Frame);
        // The path starts less than a minute before the launch event, so the launch message shows for a frame or two, or not at all.
        shown.Remove("Launch");
        // Each gives way to "Next:" with its name, if there is time to read it before the one before it.
        for (int k = 1; k < shown.Count; k++) if (shown[k].StartsWith("Next: ")) Assert.Equal("Next: " + shown[k - 1], shown[k]);
        Assert.True(shown.RemoveAll(t => t.StartsWith("Next: ")) > m.Events.Count / 2);
        Assert.Equal(["none", .. m.Events.Reverse().SkipLast(1).Select(e => e.Name), "Before the path starts"], shown);
        Assert.Equal((MissionState.BeforeLaunch, -1), (missions.State, missions.EventIndex));
    }

    [Fact]
    public void AMessageStaysUntilTheNextEventOrUntilClosed()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.Utc = Utc(1978);
        Assert.Equal("Next: Jupiter", missions.Message!.Title);
        missions.CloseMessageCommand.Execute(null);
        Assert.Null(missions.Message);
        vm.Clock.Utc = Utc(1979);
        Assert.Null(missions.Message);
        vm.Clock.Utc = Utc(1980);
        Assert.Equal("Next: Titan", missions.Message!.Title);

        // Going to the same event again shows it again.
        missions.GoToEventCommand.Execute(Voyager1.Events[2]);
        missions.CloseMessageCommand.Execute(null);
        missions.GoToEventCommand.Execute(Voyager1.Events[2]);
        Assert.Equal("Io", missions.Message!.Title);
    }

    /// <summary>SS-050: the message about what comes next goes when the clock gets there. That of Jupiter gives way in its turn, when Io is nearer.</summary>
    [Fact]
    public void AfterADateSetByHandTheMessageSaysWhatComesNextUntilItComes()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = new DateTime(1979, 3, 5, 6, 0, 0, DateTimeKind.Utc);
        var coming = new MissionMessage("Next: Jupiter", "March 5, 1979, 12:04 UTC", "Latest event: Launch, September 5, 1977.");
        Assert.Equal(coming, missions.Message);

        var shown = new List<string>();
        missions.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(missions.Message)) shown.Add(missions.Message?.Title ?? "none"); };
        vm.Clock.IsRunning = true;
        while (vm.Clock.Utc < Named(Voyager1, "Io").Utc.AddMinutes(-30)) vm.Clock.Advance(Frame);
        Assert.Equal(["Jupiter", "Next: Io"], shown);

        // By hand to the time between Jupiter and Io, and back again.
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Named(Voyager1, "Io").Utc.AddMinutes(-10);
        Assert.Equal("Next: Io", missions.Message!.Title);
        vm.Clock.Utc = Named(Voyager1, "Jupiter").Utc.AddMinutes(10);
        Assert.Equal("Jupiter", missions.Message!.Title);
    }

    /// <summary>
    /// The owner's find on Juno (2026-12-27): played forward, "Earth, October 9, 2013" still stood there in July 2016, seconds before Jupiter. Once there was time to read a message and its event is not near any more, it says what
    /// comes next, as on a date set by hand.
    /// </summary>
    [Fact]
    public void PlayedForwardAnEventsMessageGivesWayToWhatComesNext()
    {
        var juno = MissionCatalog.All.Single(m => m.Id == "juno");
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(juno);
        var earth = Named(juno, "Earth");
        while (vm.Clock.Utc < earth.Utc) vm.Clock.Advance(Frame);
        Assert.Equal(MissionMessages.For(earth), missions.Message);
        double seconds = 0;
        while (missions.Message == MissionMessages.For(earth))
        {
            vm.Clock.Advance(Frame);
            seconds += Frame.TotalSeconds;
            Assert.True(seconds < 60, "the message stays");
        }
        output.WriteLine($"{seconds:0.0} s, {vm.Clock.Utc:u}");
        Assert.InRange(seconds, MissionMessages.For(earth).ReadingSeconds - 0.1, 40);
        var coming = new MissionMessage("Next: Arrival at Jupiter", "July 5, 2016, 02:30 UTC", "Latest event: Earth, October 9, 2013.");
        Assert.Equal(coming, missions.Message);
        while (vm.Clock.Utc < new DateTime(2016, 7, 5, 2, 29, 37, DateTimeKind.Utc)) vm.Clock.Advance(Frame);
        Assert.Equal(coming, missions.Message);

        // Closed, it stays closed until the next event.
        missions.GoToEventCommand.Execute(earth);
        missions.CloseMessageCommand.Execute(null);
        while (vm.Clock.Utc < new DateTime(2016, 7, 5, 2, 29, 0, DateTimeKind.Utc))
        {
            vm.Clock.Advance(Frame);
            Assert.Null(missions.Message);
        }
        while (vm.Clock.Utc < Named(juno, "Arrival at Jupiter").Utc) vm.Clock.Advance(Frame);
        Assert.Equal("Arrival at Jupiter", missions.Message!.Title);
    }

    /// <summary>In every mission, played from its launch to its last event: no message is about an event long past once there was time to read it, and none is gone too soon to be read.</summary>
    [Fact]
    public void PlayedForwardEveryMessageFitsTheDate()
    {
        var hurried = new List<string>();
        foreach (var m in MissionCatalog.All)
        {
            var (vm, missions, _, _) = Open();
            missions.StartCommand.Execute(m);
            const double step = 0.25;
            double seconds = 0, old = 0;
            var before = missions.Message;
            for (int k = 0; k < 4 * 60 * 40 && vm.Clock.Utc < m.Events[^1].Utc; k++)
            {
                if (!vm.Clock.IsRunning) vm.Clock.IsRunning = true; // it stops a day after a landing
                vm.Clock.Advance(TimeSpan.FromSeconds(step));
                if (missions.Message != before)
                {
                    // An event soon after another one comes when it comes; but no message about what comes next cuts another short, nor flashes up for a moment.
                    if (missions.Message is { } now && now.Title.StartsWith("Next: ") && before is not null && seconds < before.ReadingSeconds - step) hurried.Add($"{m.Name}: {before.Title} {seconds:0.0} s, then {now.Title}");
                    if (before is not null && before.Title.StartsWith("Next: ") && seconds < 3) hurried.Add($"{m.Name}: {before.Title} for {seconds:0.0} s");
                    (before, seconds) = (missions.Message, 0);
                }
                seconds += step;
                var told = m.Events.FirstOrDefault(e => MissionMessages.For(e) == missions.Message);
                bool past = told is not null && MissionMessages.At(m, told, vm.Clock.Utc) != missions.Message;
                old = past ? old + step : 0;
                Assert.True(old <= 25, $"{m.Name}, {vm.Clock.Utc:u}: {missions.Message}");
            }
        }
        Assert.True(hurried.Count == 0, string.Join("\n", hurried));
    }

    /// <summary>
    /// In reverse the message of an event stays long enough to be read, and then says that the event is still to come: it stayed until the event before,
    /// from Jupiter back to the launch. From the event itself, too, where the clock does not reach it again.
    /// </summary>
    [Theory]
    [InlineData("from the event", "Auto")]
    [InlineData("over the event", "Auto")]
    [InlineData("over the event", "1 week / s")]
    public void InReverseAnEventsMessageGivesWayToWhatComesNext(string start, string speed)
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        var jupiter = Named(Voyager1, "Jupiter");
        missions.GoToEventCommand.Execute(jupiter);
        if (start == "over the event") vm.Clock.Utc = jupiter.Utc.AddMinutes(1);
        if (speed != "Auto") missions.SpeedChoice = TimeRate.All.Single(r => r.Name == speed);
        (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
        Assert.Equal(MissionMessages.For(jupiter), missions.Message);
        double seconds = 0;
        while (missions.Message == MissionMessages.For(jupiter))
        {
            vm.Clock.Advance(Frame);
            seconds += Frame.TotalSeconds;
            Assert.True(seconds < 60, "the message stays");
        }
        output.WriteLine($"{seconds:0.0} s");
        Assert.InRange(seconds, 8, 25);
        var coming = new MissionMessage("Next: Jupiter", "March 5, 1979, 12:04 UTC", "Latest event: Launch, September 5, 1977.");
        Assert.Equal(coming, missions.Message);

        // Forward again it is still true, and at Jupiter its own message is back.
        vm.Clock.IsReversed = false;
        missions.SpeedChoice = TimeRate.Auto;
        while (vm.Clock.Utc < jupiter.Utc.AddMinutes(-5)) vm.Clock.Advance(Frame);
        Assert.Equal(coming, missions.Message);
        while (vm.Clock.Utc < jupiter.Utc) vm.Clock.Advance(Frame);
        Assert.Equal(MissionMessages.For(jupiter), missions.Message);

        // A message closed in reverse stays closed until the next event.
        missions.CloseMessageCommand.Execute(null);
        vm.Clock.Utc = jupiter.Utc.AddMinutes(1);
        vm.Clock.IsReversed = true;
        while (missions.Message is null) vm.Clock.Advance(Frame);
        missions.CloseMessageCommand.Execute(null);
        for (int k = 0; k < 60 * 30; k++) vm.Clock.Advance(Frame);
        Assert.True(missions.Message is null || missions.Message == MissionMessages.For(Voyager1.Events[0]) || missions.State == MissionState.BeforeLaunch, $"{missions.Message}");
    }

    /// <summary>In every mission, running back from its end: no message is about an event still to come for longer than it takes to read it.</summary>
    [Fact]
    public void InReverseNoMissionKeepsTheMessageOfAnEventStillToCome()
    {
        foreach (var m in MissionCatalog.All)
        {
            var (vm, missions, _, _) = Open();
            missions.StartCommand.Execute(m);
            vm.Clock.IsRunning = false;
            missions.GoToEventCommand.Execute(m.Events[^1]);
            (vm.Clock.IsReversed, vm.Clock.IsRunning) = (true, true);
            double seconds = 0;
            for (int k = 0; k < 4 * 60 * 5 && vm.Clock.Utc > m.Events[0].Utc; k++)
            {
                vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
                bool toCome = m.Events.Any(e => e.Utc > vm.Clock.Utc && MissionMessages.For(e) == missions.Message);
                seconds = toCome ? seconds + 0.25 : 0;
                Assert.True(seconds <= 25, $"{m.Name}, {vm.Clock.Utc:u}: {missions.Message}");
            }
        }
    }

    /// <summary>After a date set by hand the message is about the latest event by then if that is near, and otherwise about the next one, whichever way the clock went.</summary>
    [Fact]
    public void AfterADateSetByHandTheMessageFitsTheDate()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        void At(DateTime utc, string title)
        {
            vm.Clock.Utc = utc;
            Assert.Equal(title, missions.Message?.Title);
        }
        At(Utc(1980, 9, 5), "Next: Titan");
        vm.StepCommand.Execute("-1y"); // 1979-09-05
        Assert.Equal("Next: Titan", missions.Message!.Title);
        vm.StepCommand.Execute("-1y"); // 1978-09-05, over Io and Jupiter
        Assert.Equal("Next: Jupiter", missions.Message!.Title);
        At(Utc(2026, 12, 1), "One light-day from Earth");
        At(Utc(1981, 2, 1), "Next: Pale Blue Dot photo");
        missions.GoToEventCommand.Execute(Named(Voyager1, "Saturn"));
        vm.StepCommand.Execute("-1h"); // Saturn itself is now to come
        Assert.Equal("Next: Saturn", missions.Message!.Title);

        // Nothing between the two dates: a closed message stays closed, and an open one stays.
        missions.CloseMessageCommand.Execute(null);
        vm.StepCommand.Execute("-1h");
        Assert.Null(missions.Message);
        vm.StepCommand.Execute("+1h");
        Assert.Null(missions.Message);
        vm.StepCommand.Execute("+1d"); // over Saturn
        Assert.Equal("Saturn", missions.Message!.Title);
        vm.StepCommand.Execute("+1y");
        Assert.Equal("Next: Pale Blue Dot photo", missions.Message!.Title);

        // Running back over an event shows that event, as before. A date set after that does not leave it there.
        missions.GoToEventCommand.Execute(Named(Voyager1, "Pale Blue Dot photo"));
        vm.Clock.Utc = vm.Clock.Utc.AddDays(1);
        (vm.Clock.Rate, vm.Clock.IsReversed, vm.Clock.IsRunning) = (TimeRate.All.Single(r => r.Name == "1 week / s"), true, true);
        missions.CloseMessageCommand.Execute(null);
        vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
        Assert.Equal(("Pale Blue Dot photo", 4), (missions.Message?.Title, missions.EventIndex));
        vm.StepCommand.Execute("-1d");
        Assert.Equal("Next: Pale Blue Dot photo", missions.Message!.Title);
    }

    /// <summary>With planets drawn too large the craft can be inside one. A note gives the number as the slider shows it, or with two decimals where that would be 1.</summary>
    [Theory]
    [InlineData(1, "")]
    [InlineData(1.003, "")]
    [InlineData(1.04, "1.04 times")]
    [InlineData(1.12, "1.1 times")]
    [InlineData(1.5, "1.5 times")]
    [InlineData(9.6, "9.6 times")]
    [InlineData(9.96, "10 times")]
    [InlineData(12.4, "12 times")]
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
        Assert.Equal("Next: One light-day from Earth", missions.Message!.Title);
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
        foreach (var (text, name) in new[] { ("Gale", "Curiosity"), ("Jezero", "Perseverance"), ("Gusev", "Spirit"), ("Utopia", "Viking 2, Tianwen-1") })
        {
            missions.FindText = text;
            Assert.Equal(name, string.Join(", ", missions.Groups.Single().Missions.Select(m => m.Mission.Name)));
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
        foreach (var m in MissionCatalog.All.Where(m => m.LandsFarFromHome()))
        {
            var (vm, missions, _, _) = Open();
            missions.StartCommand.Execute(m);
            vm.Clock.Utc = m.Landing!.TouchdownUtc.AddHours(-1);
            RunToTheStop(vm);
            double day = m.Landing.BodyId == "299" ? 86_400 : GroundFacts.For(m.Landing).SolarDaySeconds; // a day of Venus is 117 of ours: there it stops after one Earth day
            Assert.True(vm.Clock.Utc == m.Landing.TouchdownUtc.AddSeconds(day), m.Name);
            Assert.False(vm.Clock.IsRunning, m.Name);

            vm.Clock.Utc = m.Landing.TouchdownUtc.AddSeconds(day).AddMinutes(1);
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

    /// <summary>
    /// On Titan's ground the limit is not one hour a second: a Titan day (15.97 Earth days) passes in the same 24.7 real seconds as a Mars day, so the
    /// clock runs about 15.5 hours a second there, and the speed bar says so.
    /// </summary>
    [Fact]
    public void OnTitansGroundTheSpeedSaysTitansOwnRate()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(CassiniHuygens);
        missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Landing"));
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Touchdown.AddDays(3);
        var titan = GroundFacts.For("606");
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        Assert.Equal(titan.GroundRate, vm.Clock.AutoSecondsPerSecond);
        output.WriteLine($"Titan's ground: {titan.GroundRate:N0} s a second, {titan.GroundRate / 3600:F2} hours, a Titan day in {titan.SolarDaySeconds / titan.GroundRate:F1} s");
        Assert.InRange(titan.GroundRate / 3600, 15.45, 15.55); // the words below round this
        Assert.Equal("Speed: auto, 15.5 hours a second on the ground", missions.SpeedText);
        Assert.Equal("Auto, 15.5 hours a second on the ground", missions.AutoText);

        // Mars keeps its own words.
        missions.StartCommand.Execute(Curiosity);
        vm.Clock.Utc = Curiosity.Landing!.TouchdownUtc.AddDays(0.5);
        Assert.Equal("Speed: auto, one hour a second on the ground", missions.SpeedText);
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

    // ------------------------------------------------------------------ two craft: the buttons

    private static readonly Mission CassiniHuygens = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
    private static readonly MissionCraft Cassini = CassiniHuygens.CraftFor("cassini"), Huygens = CassiniHuygens.CraftFor("huygens");
    private static readonly DateTime Touchdown = LandingSites.Huygens.TouchdownUtc;
    private const string RidesOnCassini = "Huygens rides on Cassini until December 25, 2004.";

    /// <summary>A craft button says what that craft does on the date, and goes on doing so for the next dates, until an event comes.</summary>
    [Fact]
    public void ACraftButtonSaysWhatThatCraftDoesOnTheDate()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(CassiniHuygens);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = Named(CassiniHuygens, "Landing").Utc.AddMinutes(-20);
        Assert.Equal("Next: Landing (Huygens)", missions.Message!.Title);
        missions.FollowCraftCommand.Execute(Huygens);
        Assert.Equal("Next: Landing (Huygens)", missions.Message!.Title);
        missions.FollowCraftCommand.Execute(Cassini);
        var cassinis = new MissionMessage("Next: Enceladus (Cassini)", "July 14, 2005, 19:55 UTC", "Latest event: Titan (Cassini), October 26, 2004.");
        Assert.Equal(cassinis, missions.Message);
        vm.Clock.Utc = vm.Clock.Utc.AddMinutes(1); // no event between: still Cassini's
        Assert.Equal(cassinis, missions.Message);
        missions.FollowCraftCommand.Execute(Huygens);
        Assert.Equal("Next: Landing (Huygens)", missions.Message!.Title);
        missions.FollowCraftCommand.Execute(Cassini);
        vm.Clock.Utc = Named(CassiniHuygens, "Landing").Utc.AddMinutes(5); // over an event of the mission: that is told
        Assert.Equal("Landing", missions.Message!.Title);

        // On the ground of Titan there is nothing more to come for Huygens, whichever way the message came.
        vm.Clock.Utc = Utc(2008);
        missions.FollowCraftCommand.Execute(Huygens);
        Assert.Equal("Last data", missions.Message!.Title);
        vm.Clock.Utc = Utc(2008, 2, 1);
        Assert.Equal("Last data", missions.Message!.Title);
    }

    /// <summary>In every mission, a craft chosen in flight or on the ground has a message, and never an old event of its own while another is to come.</summary>
    [Fact]
    public void EachCraftChosenHasAMessageThatFitsTheDate()
    {
        int chosen = 0;
        foreach (var m in MissionCatalog.All.Where(m => m.Craft.Count > 1))
        {
            var (vm, missions, _, _) = Open();
            missions.StartCommand.Execute(m);
            vm.Clock.IsRunning = false;
            for (int k = 0; k + 1 < m.Events.Count; k++)
            {
                vm.Clock.Utc = m.Events[k].Utc + (m.Events[k + 1].Utc - m.Events[k].Utc) * 0.7;
                foreach (var craft in m.Craft)
                {
                    if (craft == missions.Session.Following || !missions.FollowCraftCommand.CanExecute(craft)) continue;
                    if (missions.Message is null) continue; // closed, or none
                    missions.FollowCraftCommand.Execute(craft);
                    if (missions.State is not (MissionState.Flying or MissionState.Landed)) continue;
                    chosen++;
                    string where = $"{m.Name}, {craft.Name}, {vm.Clock.Utc:u}: {missions.Message}";
                    Assert.True(missions.Message is not null, where);
                    var (latest, next) = (m.Events.LastOrDefault(e => m.CraftFor(e.CraftId) == craft && e.Utc <= vm.Clock.Utc), m.Events.FirstOrDefault(e => m.CraftFor(e.CraftId) == craft && e.Utc > vm.Clock.Utc));
                    if (latest is not null) Assert.Contains(latest.Name, missions.Message.Title + missions.Message.Text);
                    if (latest is not null && next is not null && vm.Clock.Utc - latest.Utc > TimeSpan.FromDays(11)) Assert.StartsWith($"Next: {next.Name}", missions.Message.Title);
                }
            }
        }
        Assert.True(chosen > 100, $"{chosen}");
    }

    /// <summary>
    /// The two buttons in every state of both craft: the followed one is pressed (a check mark, not only a color), and Huygens is greyed with the reason beside it
    /// while Cassini carries it. A press follows the craft, moves the selection with it, and shows the message that is true for it.
    /// </summary>
    [Fact]
    public void TheCraftButtonsInEachStateOfBothCraft()
    {
        var (vm, missions, system, _) = Open();
        Assert.Empty(missions.CraftChoices);
        missions.StartCommand.Execute(Voyager1);
        Assert.Empty(missions.CraftChoices); // one craft: no buttons
        Assert.Equal("", missions.CraftNote);
        missions.StartCommand.Execute(CassiniHuygens);
        vm.Clock.IsRunning = false;
        var choices = missions.CraftChoices;
        Assert.Equal([Cassini, Huygens], choices.Select(c => c.Craft));

        void Expect(MissionCraft followed, bool huygensFree, string where)
        {
            bool onCassini = followed == Cassini, beforeLaunch = vm.Clock.Utc < CassiniHuygens.LaunchUtc; // then Cassini does not carry it yet, and no reason is given
            Assert.True(followed == missions.Session.Following, where);
            Assert.Equal(followed.Name, missions.Craft!.Name);
            Assert.Equal(followed.Name, vm.SelectedTitle);
            Assert.Same(missions.Craft, vm.SelectedBody);
            Assert.Equal(onCassini ? ["✓ Cassini", "Huygens"] : ["Cassini", "✓ Huygens"], choices.Select(c => c.Text));
            Assert.Equal([onCassini, !onCassini], choices.Select(c => c.IsFollowed));
            Assert.Equal([true, huygensFree], choices.Select(c => c.CanFollow));
            Assert.Equal([true, huygensFree], choices.Select(c => missions.FollowCraftCommand.CanExecute(c.Craft)));
            Assert.Equal(huygensFree || beforeLaunch ? "" : RidesOnCassini, missions.CraftNote);
            Assert.Equal(onCassini ? "Cassini, followed" : "Cassini", choices[0].SpokenName);
            Assert.Equal(!onCassini ? "Huygens, followed" : huygensFree || beforeLaunch ? "Huygens" : "Huygens, rides on Cassini until December 25, 2004", choices[1].SpokenName);
        }

        // Carried: on the launch pad, on the way to Saturn and in orbit before the separation. A press does nothing.
        Expect(Cassini, false, "the launch");
        missions.FollowCraftCommand.Execute(Huygens);
        Expect(Cassini, false, "the launch, pressed");
        foreach (var utc in new[] { Utc(1960), Utc(2002), Named(CassiniHuygens, "Separation").Utc.AddMinutes(-1) })
        {
            vm.Clock.Utc = utc;
            Expect(Cassini, false, $"{utc:u}");
        }

        // From the separation both can be followed.
        foreach (var (utc, state) in new[] { (Utc(2005), MissionState.Flying), (Touchdown.AddMinutes(-60), MissionState.Flying), (Utc(2005, 2, 15), MissionState.Landed) })
        {
            vm.Clock.Utc = utc;
            Expect(Cassini, true, $"{utc:u}, Cassini");
            missions.FollowCraftCommand.Execute(Huygens);
            Expect(Huygens, true, $"{utc:u}, Huygens");
            Assert.Equal(state, missions.State);
            missions.FollowCraftCommand.Execute(Cassini);
            Expect(Cassini, true, $"{utc:u}, back");
            Assert.Equal(MissionState.Flying, missions.State);
        }

        // After Cassini's end its own words say where it is, and Huygens is still on Titan with the message of its own latest event, not Cassini's end.
        vm.Clock.Utc = Utc(2018);
        Assert.Equal(MissionState.AfterEnd, missions.State);
        Assert.Equal(new MissionMessage("", "", Cassini.EndNote!), missions.Message);
        missions.FollowCraftCommand.Execute(Huygens);
        Expect(Huygens, true, "2018, Huygens");
        Assert.Equal((MissionState.Landed, MissionMessages.For(Named(CassiniHuygens, "Last data"))), (missions.State, missions.Message));
        missions.FollowCraftCommand.Execute(Cassini);
        Expect(Cassini, true, "2018, Cassini");
        Assert.Equal(new MissionMessage("", "", Cassini.EndNote!), missions.Message);

        // A message about an event of the other craft gives way to the followed craft's latest event: in 2008 Huygens' "Last data". Back at Cassini, whose
        // "Lakes on Titan" is the mission's latest, the words are again those for the date.
        vm.Clock.Utc = Utc(2008);
        var in2008 = new MissionMessage("Next: Equinox (Cassini)", "August 11, 2009 UTC", "Latest event: Lakes on Titan (Cassini), July 22, 2006.");
        Assert.Equal(in2008, missions.Message);
        missions.FollowCraftCommand.Execute(Huygens);
        Assert.Equal(MissionMessages.For(Named(CassiniHuygens, "Last data")), missions.Message);
        missions.FollowCraftCommand.Execute(Cassini);
        Assert.Equal(in2008, missions.Message);
        missions.CloseMessageCommand.Execute(null); // a message closed stays closed
        missions.FollowCraftCommand.Execute(Huygens);
        Assert.Null(missions.Message);
        missions.FollowCraftCommand.Execute(Cassini);
        vm.Clock.Utc = Utc(2018);

        // Pressing the followed one again selects it, from wherever the user has looked.
        vm.SelectedBody = system.Find("Saturn");
        missions.FollowCraftCommand.Execute(Cassini);
        Expect(Cassini, true, "2018, again");

        // Following Huygens, a date on which it is carried, or before the launch, gives the view back to Cassini.
        foreach (var utc in new[] { Utc(2003), Utc(1960) })
        {
            vm.Clock.Utc = Utc(2005);
            missions.FollowCraftCommand.Execute(Huygens);
            vm.Clock.Utc = utc;
            Expect(Cassini, false, $"{utc:u} from Huygens");
        }
        missions.LeaveCommand.Execute(null);
        Assert.Empty(missions.CraftChoices);
        Assert.Equal("", missions.CraftNote);
    }

    /// <summary>
    /// A craft button changes the automatic speed smoothly, in every state where both craft can be followed: by at most 3 times in a frame, over about a
    /// second, to the new craft's own speed. From Huygens on Titan to Cassini in orbit the speed goes up 7.7 times; down onto the ground it is above
    /// Titan's limit for at most two frames, so that day and night do not flicker. That rule comes first: from Cassini after its end, 300 times faster
    /// than Huygens on the ground, the first frame drops to 3 times the ground's limit.
    /// </summary>
    [Fact]
    public void ACraftButtonChangesTheSpeedSmoothly()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(CassiniHuygens);
        double groundRate = GroundFacts.For("606").GroundRate;
        var cases = new (string What, Func<bool> Set)[]
        {
            ("coasting", () => { vm.Clock.Utc = new DateTime(2004, 12, 28, 0, 0, 0, DateTimeKind.Utc); return false; }),
            ("coming down", () => { vm.Clock.Utc = Touchdown.AddMinutes(-60); return false; }),
            ("just landed", () => { vm.Clock.Utc = Touchdown.AddHours(2); return false; }),
            ("on Titan, Cassini in orbit", () => { vm.Clock.Utc = Utc(2005, 2, 15); return true; }),
            ("at Enceladus", () => { missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Enceladus")); return false; }),
            ("2012", () => { vm.Clock.Utc = Utc(2012, 3, 15); return true; }),
            ("after Cassini's end", () => { vm.Clock.Utc = Utc(2018); return false; }),
        };
        int sevenTimes = 0;
        foreach (var (what, set) in cases)
            foreach (var (from, to) in new[] { (Cassini, Huygens), (Huygens, Cassini) })
            {
                vm.Clock.IsRunning = false;
                missions.SpeedChoice = TimeRate.Auto;
                bool far = set();
                missions.FollowCraftCommand.Execute(from);
                vm.Clock.IsRunning = true;
                for (int k = 0; k < 90; k++) vm.Clock.Advance(Frame); // the speed of the first craft settles
                string where = $"{what}, {from.Name} to {to.Name}";
                Assert.Equal(MissionPace.At(CassiniHuygens, from, vm.Clock.Utc).Rate, vm.Clock.AutoSecondsPerSecond!.Value, 1e-9);

                var rates = new List<double> { vm.Clock.AutoSecondsPerSecond!.Value };
                missions.FollowCraftCommand.Execute(to);
                rates.Add(vm.Clock.AutoSecondsPerSecond!.Value);
                for (int k = 0; k < 75; k++)
                {
                    vm.Clock.Advance(Frame);
                    Assert.True(missions.Session.Following == to, $"{where}: an event of the other craft was reached");
                    rates.Add(vm.Clock.AutoSecondsPerSecond!.Value);
                }
                var steps = rates.Zip(rates.Skip(1), (a, b) => Math.Max(a / b, b / a)).ToList();
                double target = MissionPace.At(CassiniHuygens, to, vm.Clock.Utc).Rate, all = Math.Max(rates[0] / target, target / rates[0]);
                output.WriteLine($"{where}: {rates[0]:N0} to {target:N0} ({all:F1}x), at most {steps.Max():F2}x a frame");
                bool ontoTheGround = to == Huygens && missions.State == MissionState.Landed && rates[0] > 9 * groundRate;
                if (ontoTheGround) Assert.True(rates[1] <= 3 * groundRate && steps.Skip(1).Max() <= 3, $"{where}: {rates[1]:N0}, then {steps.Skip(1).Max():F2}x in a frame");
                else Assert.True(steps.Max() <= 3, $"{where}: {steps.Max():F2}x in a frame");
                Assert.Equal(target, rates[^1], 1e-9 * target); // there after about a second
                if (to == Huygens && missions.State == MissionState.Landed)
                    Assert.True(rates.Skip(1).Count(r => r > groundRate * 1.0001) <= 2, $"{where}: above the ground's limit for {rates.Count(r => r > groundRate)} frames");
                if (all > 3)
                {
                    sevenTimes += far ? 1 : 0;
                    // Smoothly, and not at once: half a second in, it is still on the way.
                    double half = rates[31];
                    Assert.True(to == Huygens && missions.State == MissionState.Landed && rates[0] > target
                        || Math.Min(half / rates[0], rates[0] / half) < 0.95 && Math.Min(half / target, target / half) < 0.95, $"{where}: {half:N0} half a second in");
                }
            }
        Assert.True(sevenTimes >= 2, $"{sevenTimes}"); // the case of the ruling: Huygens on the ground, Cassini in orbit
    }

    /// <summary>
    /// A craft button, and in the second after it the clock reaches an event of the other craft, which the view then follows: every frame the speed goes
    /// up by at most 3 times. Down it may go at once, as at any event, but only to the followed craft's own speed (or onto Titan's ground, to at most 3
    /// times its limit, as after a button).
    /// </summary>
    [Fact]
    public void AnEventOfTheOtherCraftJustAfterAButtonKeepsTheSpeedSmooth()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(CassiniHuygens);
        double groundRate = GroundFacts.For("606").GroundRate;
        int reachedInTheSecond = 0;
        foreach (var e in CassiniHuygens.Events)
            foreach (double ahead in new[] { 60.0, 600, 3600, 6 * 3600, 86_400, 3 * 86_400, 10 * 86_400 }) // simulated seconds before the event
            {
                var owner = CassiniHuygens.CraftFor(e.CraftId);
                var other = owner == Cassini ? Huygens : Cassini;
                vm.Clock.IsRunning = false;
                missions.SpeedChoice = TimeRate.Auto;
                vm.Clock.Utc = e.Utc.AddSeconds(-ahead);
                if (!missions.FollowCraftCommand.CanExecute(owner) || !missions.FollowCraftCommand.CanExecute(other)) continue;
                missions.FollowCraftCommand.Execute(owner);
                vm.Clock.Utc = e.Utc.AddSeconds(-ahead - 1); // by hand: the owner's own speed at once
                vm.Clock.IsRunning = true;
                string where = $"{e.Name}, {ahead:N0} s before, {owner.Name} to {other.Name}";

                var frames = new List<(double Rate, double Own)> { (vm.Clock.AutoSecondsPerSecond!.Value, 0) };
                missions.FollowCraftCommand.Execute(other);
                frames.Add((vm.Clock.AutoSecondsPerSecond!.Value, MissionPace.At(CassiniHuygens, other, vm.Clock.Utc).Rate));
                bool reached = false;
                for (int k = 0; k < 90 && vm.Clock.IsRunning; k++)
                {
                    vm.Clock.Advance(Frame);
                    var following = missions.Session.Following!;
                    frames.Add((vm.Clock.AutoSecondsPerSecond!.Value, MissionPace.At(CassiniHuygens, following, vm.Clock.Utc).Rate));
                    reached |= following == owner && k < 60;
                }
                if (reached) reachedInTheSecond++;
                for (int k = 1; k < frames.Count; k++)
                {
                    var (a, (b, own)) = (frames[k - 1].Rate, frames[k]);
                    if (b > a) Assert.True(b / a <= 1.25, $"{where}, frame {k}: up from {a:N0} to {b:N0}"); // smoothly: the 7.7 times of the ruling take 1.03 a frame
                    else if (a / b > 3 * (1 + 1e-12))
                        Assert.True(Math.Abs(b - own) <= 1e-9 * own || b <= 3 * groundRate * (1 + 1e-12), $"{where}, frame {k}: down from {a:N0} to {b:N0}, its own {own:N0}");
                }
            }
        output.WriteLine($"{reachedInTheSecond} cases reach an event of the other craft within a second of the button");
        Assert.True(reachedInTheSecond >= 3, $"{reachedInTheSecond}");

        // In the catalog both craft have the same speed near every event, so no case above could jump. An event that does not slow the clock, as
        // Tianwen-1's orbit does not, can: Cassini in orbit (196,000 s/s here), the button to Huygens on Titan (down to 55,951), and half a second later
        // the clock passes such an event of Cassini, which the view follows again. The speed sets out again from where it is.
        var pass = new MissionEvent("Test pass", "March 1, 2005 UTC", Utc(2005, 3, 1), "A made-up event of Cassini that does not slow the clock.", TimeSpan.Zero, null, null);
        var m = CassiniHuygens with { Events = [.. CassiniHuygens.Events.Append(pass).OrderBy(x => x.Utc)] };
        missions.LeaveCommand.Execute(null);
        missions.StartCommand.Execute(m);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = pass.Utc.AddSeconds(-30_000);
        Assert.True(vm.Clock.AutoSecondsPerSecond > 3 * groundRate);
        vm.Clock.IsRunning = true;
        var rates = new List<double> { vm.Clock.AutoSecondsPerSecond!.Value };
        missions.FollowCraftCommand.Execute(Huygens);
        rates.Add(vm.Clock.AutoSecondsPerSecond!.Value);
        int back = -1;
        for (int k = 0; k < 120; k++) // the speed sets out again when the view is back on Cassini, and is there a second later
        {
            vm.Clock.Advance(Frame);
            rates.Add(vm.Clock.AutoSecondsPerSecond!.Value);
            if (back < 0 && missions.Session.Following == Cassini) back = k;
        }
        output.WriteLine($"back on Cassini at frame {back}: {string.Join(", ", rates.Take(back + 6).Select(r => r.ToString("N0")))}");
        Assert.InRange(back, 1, 59); // within the second
        for (int k = 1; k < rates.Count; k++)
            Assert.True(rates[k] / rates[k - 1] <= 1.25, $"frame {k}: up from {rates[k - 1]:N0} to {rates[k]:N0}");
        Assert.Equal(MissionPace.At(m, Cassini, vm.Clock.Utc).Rate, rates[^1]);
    }

    /// <summary>
    /// Running on from Huygens on Titan, the view goes to Cassini as the clock enters the slow window of Cassini's pass of Enceladus, not at its moment, so the
    /// approach is seen; the message stays until the event. Inside the window the user's own choice holds until the event, which then takes the view as before.
    /// </summary>
    [Fact]
    public void TheViewGoesToTheOtherCraftAsTheClockEntersItsEventsWindow()
    {
        var (vm, missions, _, _) = Open();
        missions.StartCommand.Execute(CassiniHuygens);
        var enceladus = Named(CassiniHuygens, "Enceladus");
        missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Last data"));
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = enceladus.Utc - enceladus.SlowHalfWidth - TimeSpan.FromHours(6);
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        var message = missions.Message;
        vm.Clock.IsRunning = true;
        for (int k = 0; k < 60 * 60 && missions.Craft!.Name == "Huygens"; k++) vm.Clock.Advance(Frame);
        Assert.Equal("Cassini", missions.Craft!.Name);
        Assert.Same(missions.Craft, vm.SelectedBody);
        Assert.InRange(vm.Clock.Utc, enceladus.Utc - enceladus.SlowHalfWidth, enceladus.Utc - enceladus.SlowHalfWidth + TimeSpan.FromMinutes(1));
        Assert.Equal(message, missions.Message); // nothing has happened yet
        Assert.Equal("Speed: auto, slowed for Enceladus", missions.SpeedText);

        // Huygens again, by its button, inside the window: it stays until the closest approach, which shows its message and takes the view to Cassini.
        missions.FollowCraftCommand.Execute(Huygens);
        for (int k = 0; k < 60 * 30 && vm.Clock.Utc < enceladus.Utc; k++)
        {
            vm.Clock.Advance(Frame);
            if (vm.Clock.Utc < enceladus.Utc) Assert.Equal("Huygens", missions.Craft!.Name);
        }
        Assert.True(vm.Clock.Utc >= enceladus.Utc);
        Assert.Equal("Cassini", missions.Craft!.Name);
        Assert.Equal(MissionMessages.For(enceladus), missions.Message);

        // Running backwards into a window of Huygens' events (here the last data) from Cassini, the view goes to Huygens there too.
        var last = Named(CassiniHuygens, "Last data");
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = last.Utc + last.SlowHalfWidth + TimeSpan.FromMinutes(30);
        missions.FollowCraftCommand.Execute(Cassini);
        vm.Clock.IsReversed = true;
        vm.Clock.IsRunning = true;
        for (int k = 0; k < 60 * 60 && missions.Craft!.Name == "Cassini"; k++) vm.Clock.Advance(Frame);
        Assert.Equal("Huygens", missions.Craft!.Name);
        Assert.InRange(vm.Clock.Utc, last.Utc + last.SlowHalfWidth - TimeSpan.FromMinutes(1), last.Utc + last.SlowHalfWidth);
    }

    /// <summary>The mission can be started and left from each of its events, by either craft: everything comes back, and nothing of the two craft stays.</summary>
    [Fact]
    public void StartAndLeaveFromEachEvent()
    {
        var (vm, missions, system, scene) = Open();
        var jupiter = system.Find("Jupiter");
        var week = TimeRate.All.Single(r => r.Name == "1 week / s");
        (vm.SelectedBody, vm.Clock.Rate, vm.Clock.IsRunning) = (jupiter, week, true);
        foreach (var e in CassiniHuygens.Events)
        {
            missions.StartCommand.Execute(CassiniHuygens);
            Assert.True(missions.Session.Following == Cassini);
            missions.GoToEventCommand.Execute(e);
            Assert.Equal(e.CraftId ?? "cassini", missions.Session.Following!.Id);
            Assert.Equal(missions.Session.Following.Name, vm.SelectedTitle);
            for (int k = 0; k < 30; k++) vm.Clock.Advance(Frame);
            missions.LeaveCommand.Execute(null);
            Assert.Equal((Before, true, false, week), (vm.Clock.Utc, vm.Clock.IsRunning, vm.Clock.IsReversed, vm.Clock.Rate));
            Assert.Equal((false, null, null, null, MissionState.None, -1), (missions.IsOn, missions.Craft, missions.Session.Following, missions.Message, missions.State, missions.EventIndex));
            Assert.Same(jupiter, vm.SelectedBody);
            Assert.Null(vm.Clock.AutoSecondsPerSecond);
            Assert.Null(vm.Clock.PauseAt);
            Assert.Empty(missions.CraftChoices);
            Assert.Empty(missions.Timeline);
            Assert.Equal("", missions.CraftNote);
            Assert.Equal("leave to the same view", scene.Asked[^1]);
            vm.Clock.Utc = Before; // it has run on since
        }
    }

    /// <summary>
    /// From Huygens on the ground, straight to Perseverance or Voyager 2 without leaving: each starts on its own craft, with its own speed, stop and
    /// texts, and Leave brings back what was there before the first mission.
    /// </summary>
    [Theory]
    [InlineData("perseverance")]
    [InlineData("voyager-2")]
    [InlineData("leave")]
    public void LeavingFromHuygensOnTheGround(string next)
    {
        var (vm, missions, system, scene) = Open();
        var jupiter = system.Find("Jupiter");
        var week = TimeRate.All.Single(r => r.Name == "1 week / s");
        (vm.SelectedBody, vm.Clock.Rate, vm.Clock.IsReversed, vm.Clock.IsRunning) = (jupiter, week, true, true);
        vm.Display.BodyScale = 2;

        missions.StartCommand.Execute(CassiniHuygens);
        missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Landing"));
        for (int k = 0; k < 120; k++) vm.Clock.Advance(Frame);
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        Assert.Equal("Planets and moons are drawn 2 times too large. The marker is on the ground of the larger Titan", missions.SizeNote);
        missions.FollowCraftCommand.Execute(Cassini); // the speed is still on its way when the mission changes
        missions.FollowCraftCommand.Execute(Huygens);

        if (next != "leave")
        {
            var m = MissionCatalog.All.Single(x => x.Id == next);
            missions.StartCommand.Execute(m);
            Assert.True(missions.Session.Following == m.Main);
            Assert.Equal((m.Name, m.Name, MissionState.Flying), (missions.Craft!.Name, vm.SelectedTitle, missions.State));
            Assert.Same(missions.Craft, vm.SelectedBody);
            Assert.Equal((m.Events[0].Utc, true, false), (vm.Clock.Utc, vm.Clock.IsRunning, vm.Clock.IsReversed));
            Assert.Equal(MissionMessages.For(m.Events[0]), missions.Message);
            Assert.Equal(MissionPace.At(m, m.Main, m.Events[0].Utc).Rate, vm.Clock.AutoSecondsPerSecond);
            Assert.Equal(MissionPace.StopAfter(m, m.Main, m.Events[0].Utc) ?? m.EndUtc, vm.Clock.PauseAt);
            Assert.Equal("Speed: auto, slowed for launch", missions.SpeedText);
            Assert.Equal("Planets and moons are drawn 2 times too large, so the spacecraft can look inside them", missions.SizeNote);
            Assert.Empty(missions.CraftChoices);
            Assert.Equal("", missions.CraftNote);
            Assert.Equal(m.Events.Select(e => e.Name), missions.Timeline.Select(e => e.Name));
            // Its own speed, unchanged by the craft button pressed in the other mission.
            for (int k = 0; k < 60; k++)
            {
                vm.Clock.Advance(Frame);
                Assert.Equal(MissionPace.At(m, m.Main, vm.Clock.Utc).Rate, vm.Clock.AutoSecondsPerSecond);
            }
        }
        missions.LeaveCommand.Execute(null);
        Assert.Equal((Before, true, true, week), (vm.Clock.Utc, vm.Clock.IsRunning, vm.Clock.IsReversed, vm.Clock.Rate));
        Assert.Same(jupiter, vm.SelectedBody);
        Assert.Equal((false, null, MissionState.None, ""), (missions.IsOn, missions.Craft, missions.State, missions.CraftNote));
        Assert.Null(vm.Clock.AutoSecondsPerSecond);
        Assert.Null(vm.Clock.PauseAt);
        Assert.Equal(1, scene.Asked.Count(a => a == "capture"));
        Assert.Equal("leave to the same view", scene.Asked[^1]);
        vm.Display.BodyScale = 1;
    }
}
