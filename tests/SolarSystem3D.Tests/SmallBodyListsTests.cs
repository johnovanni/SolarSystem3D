using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Tests;

/// <summary>Every picture goes through the comets. With 200,000 asteroids, finding them among the rest each time took 20 ms.</summary>
public class SmallBodyListsTests
{
    [Fact]
    public void TheListsAreKeptUntilThereAreOtherBodies()
    {
        var system = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);
        var (asteroids, comets) = (system.Asteroids, system.Comets);
        Assert.Equal(system.SmallBodies.Count, asteroids.Count() + comets.Count());
        Assert.Same(asteroids, system.Asteroids);
        Assert.Same(comets, system.Comets);

        system.ReplaceSmallBodies([.. asteroids.Take(3), .. comets.Take(2)]);
        Assert.Equal(asteroids.Take(3), system.Asteroids);
        Assert.Equal(comets.Take(2), system.Comets);

        var more = asteroids.ElementAt(5);
        system.Add(more);
        Assert.Contains(more, system.Asteroids);
    }
}
