using System.Windows;
using System.Windows.Controls;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Feature names asked for near the ground, where often none is within the view: words say so, or it looks as if the choice had done nothing.</summary>
public class NamesNoteTests(ITestOutputHelper output)
{
    /// <remarks>It speaks of names and not of features: the landers of the Vegas come down in Rusalka Planitia itself, and its name, in the middle of that plain, is out of view.</remarks>
    /// <summary>All the way through a landing: whenever the names have been on for a while there is a name or a sentence, never neither and never both, and the sentence does not flicker.</summary>
    [Theory]
    [InlineData("vega-1", "Venus", "venus.tsv")]
    [InlineData("venera-13", "Venus", "venus.tsv")]
    [InlineData("viking-1", "Mars", "mars.tsv")]
    [InlineData("apollo11", "the Moon", "moon.tsv")]
    public void ThereIsANameOrASentence(string id, string world, string file) => TestWindow.Run(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name is "Entering the atmosphere" or "The way down"));
        w.Seconds(8);
        Assert.Equal("", w.Vm.Missions.NamesNote); // not asked for
        w.Vm.Display.LabelFeatures = true;
        w.Seconds(1.2);
        string said = w.Vm.Missions.NamesNote;
        Assert.StartsWith($"None of the names on {world} is in view. The nearest is ", said);
        var known = FeatureNames.Load(file).Select(f => f.Name).ToHashSet();
        Assert.Contains(said[(said.LastIndexOf(" is ", StringComparison.Ordinal) + 4)..^1], known);
        var note = TestWindow.Visible<TextBlock>(w.Root).Single(t => t.Text == said);
        Assert.True(note.FontSize >= 14);
        Assert.True(note.ActualHeight < 2.5 * note.FontSize || note.TextWrapping == TextWrapping.Wrap, "cut off");

        int changes = 0, none = 0, longest = 0, withNames = 0;
        for (int k = 0; k < 60 * 5; k++)
        {
            string before = w.Vm.Missions.NamesNote;
            w.Seconds(0.2);
            if (w.Vm.Missions.NamesNote != before) changes++;
            int names = w.Named<Canvas>("Overlay").Children.OfType<Border>().Count(b => b.Visibility == Visibility.Visible && known.Contains(((TextBlock)b.Child).Text));
            if (names > 0) withNames++;
            Assert.False(names > 0 && w.Vm.Missions.NamesNote != "", $"{names} names and \"{w.Vm.Missions.NamesNote}\"");
            none = names == 0 && w.Vm.Missions.NamesNote == "" ? none + 1 : 0;
            longest = Math.Max(longest, none);
        }
        output.WriteLine($"\"{said}\", {changes} changes in a minute, names in {withNames} of 300 looks, neither for at most {longest / 5.0} s");
        Assert.True(longest <= 7, $"for {longest / 5.0} s neither a name nor a word");
        Assert.InRange(changes, 0, 12);
        w.Vm.Display.LabelFeatures = false;
        w.Seconds(0.2);
        Assert.Equal("", w.Vm.Missions.NamesNote);
    });
}
