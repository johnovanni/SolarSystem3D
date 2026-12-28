using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.App.Tests;

internal static class TestApp
{
    /// <summary>The built-in catalogs, whatever has been downloaded on this computer.</summary>
    public static readonly CatalogStore BuiltIn = new(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"));

    /// <summary>A view model with nothing loaded. It must never get at the user's own downloaded catalogs, which it can replace and delete.</summary>
    public static MainViewModel EmptyViewModel() => new(BuiltIn);

    /// <summary>The facts in the panel as they are now.</summary>
    public static List<(string Label, string Value)> Rows(MainViewModel vm) => vm.InfoRows.Select(r => (r.Label, r.Value)).ToList();

    /// <summary>A view model with the solar system loaded, and no scene.</summary>
    public static MainViewModel ViewModel(out SolarSystem system)
    {
        system = new SolarSystemFactory(BuiltIn).Create(out var report);
        var vm = EmptyViewModel();
        system.Update(vm.Clock.JulianDateTT);
        vm.AttachSystem(system, report);
        return vm;
    }
}
