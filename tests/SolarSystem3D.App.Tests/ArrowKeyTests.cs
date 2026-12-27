using System.Windows.Input;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Tests;

namespace SolarSystem3D.App.Tests;

/// <summary>The keys that turn and move the camera take it over from a mission, as the mouse does (SS-017).</summary>
public class ArrowKeyTests
{
    [Theory]
    [InlineData(Key.Left)]
    [InlineData(Key.Up)]
    [InlineData(Key.PageDown)]
    public void AKeyThatMovesTheCameraStopsTheFlightOfAMission(Key key) => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(NumberedMissions.Numbered(0));
        w.Seconds(0.5);
        Assert.True(w.Controller.Missions.IsFlying);
        w.Viewport.Focus();
        w.Press(key);
        Assert.False(w.Controller.Missions.IsFlying);
        // The camera stays where it was left, but for what the key itself turns or moves.
        var there = w.Camera().Position;
        w.Seconds(1);
        Assert.True((w.Camera().Position - there).Length < 0.2 * w.Camera().LookDirection.Length, "The flight went on.");
    });

    [Fact]
    public void AnyOtherKeyLeavesIt() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(NumberedMissions.Numbered(0));
        w.Seconds(0.5);
        w.Viewport.Focus();
        w.Press(Key.K);
        Assert.True(w.Controller.Missions.IsFlying);
    });
}
