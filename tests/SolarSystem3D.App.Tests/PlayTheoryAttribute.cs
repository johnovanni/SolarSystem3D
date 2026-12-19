namespace SolarSystem3D.App.Tests;

/// <summary>A test that plays whole missions and takes minutes: left out of a usual run, unless <see cref="Variable"/> names a folder for its tables.</summary>
public sealed class PlayTheoryAttribute : TheoryAttribute
{
    public const string Variable = "SOLARSYSTEM3D_PLAY_OUT";

    public PlayTheoryAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Variable))) Skip = $"Plays every mission, and takes about 30 minutes. Set {Variable} to a folder to run it.";
    }
}
