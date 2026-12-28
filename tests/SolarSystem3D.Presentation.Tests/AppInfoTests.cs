using System.Xml.Linq;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.App.Tests;

public class AppInfoTests
{
    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "SolarSystem3D.sln"))) folder = folder.Parent!;
        return folder.FullName;
    }

    [Fact]
    public void TheNameTheVersionAndTheBuild()
    {
        Assert.Equal("Qapow Solar System 3D", AppInfo.DisplayName);
        var props = XDocument.Load(Path.Combine(Root(), "Directory.Build.props")).Root!;
        string Of(string name) => props.Descendants(name).Single().Value;
        Assert.Equal(Of("Version"), AppInfo.Version);
        Assert.Matches(@"^\d+\.\d+\.\d+$", AppInfo.Version);
        Assert.Equal((AppInfo.DisplayName, AppInfo.Copyright), (Of("Product"), Of("Copyright")));
        Assert.Matches("^([0-9a-f]{7})?$", AppInfo.Build);
    }

    [Fact]
    public void NothingThatIsShownIsWithoutThanks()
    {
        string all = string.Join("\n", AboutViewModel.Credits.Select(l => l.Name + ": " + l.Text));
        Assert.All(GlobeCatalog.All.Where(g => g.MapFile is not null), g => Assert.Contains($"{g.Name}: {g.Credit}", all));
        Assert.All(SmallWorldCatalog.All.Where(w => w.Map is not null), w => Assert.Contains($"{w.Name}: {w.Map!.Credit}", all));
        // "Viking 1 and 2" stands for both.
        string both = System.Text.RegularExpressions.Regex.Replace(all, @"(Mariner|Pioneer|Viking|Voyager) (\d+) and (\d+)", "$1 $2, $1 $3");
        Assert.All(MissionCatalog.All, m => Assert.All(m.Name.Split('–'), part => Assert.Contains(part, both)));
        var shapes = AboutViewModel.CreditGroups.Single(g => g.Heading.StartsWith("Shapes")).Lines;
        Assert.All(SmallWorldCatalog.All.Where(w => w is { Shape: not null, IsSmooth: false }), w => Assert.Contains(shapes, l => l.Name.Contains(w.Name)));
        var rings = AboutViewModel.CreditGroups.Single(g => g.Heading == "Rings").Lines;
        Assert.All(new[] { "Jupiter", "Saturn", "Uranus", "Neptune" }, p => Assert.Contains(rings, l => l.Text.Contains(p)));
    }

    [Fact]
    public void EveryLineIsWholeAndItsPageIsSafe()
    {
        Assert.All(AboutViewModel.Credits.Concat(AboutViewModel.Licenses), l =>
        {
            Assert.True(l.Name.Length >= 2 && l.Text.Length > 6, l.Name);
            Assert.True(Uri.TryCreate(l.Url, UriKind.Absolute, out var page) && page.Scheme == Uri.UriSchemeHttps, l.Url);
        });
        Assert.Equal(AboutViewModel.Credits.Count, AboutViewModel.Credits.DistinctBy(l => (l.Name, l.Text)).Count());
    }

    [Fact]
    public async Task WhatCannotBeOpenedIsSaidInTheWindow()
    {
        var opened = new List<string>();
        Func<Task<bool>> answer = () => Task.FromResult(true);
        var about = new AboutViewModel(u => { opened.Add(u.OriginalString); return answer(); }, p => { opened.Add(p); return answer(); }, "the folder", "the notices");
        Assert.Matches(@"^Version \d+\.\d+\.\d+( \(build [0-9a-f]{7}\))?$", about.VersionText);
        await about.OpenLinkCommand.ExecuteAsync("https://avaloniaui.net/");
        await about.OpenNoticesCommand.ExecuteAsync(null);
        await about.OpenDataFolderCommand.ExecuteAsync(null);
        Assert.Equal(["https://avaloniaui.net/", "the notices", "the folder"], opened);
        Assert.Equal("", about.Message);
        answer = () => Task.FromResult(false);
        await about.OpenLinkCommand.ExecuteAsync("https://avaloniaui.net/");
        Assert.Equal("Could not open https://avaloniaui.net/", about.Message);
        answer = () => throw new IOException("no program for it");
        await about.OpenNoticesCommand.ExecuteAsync(null);
        Assert.Equal("Could not open the notices: no program for it", about.Message);
        answer = () => Task.FromResult(true);
        await about.OpenDataFolderCommand.ExecuteAsync(null);
        Assert.Equal("", about.Message);
    }
}
