namespace SolarSystem3D.Core.Globes;

/// <summary>
/// Decides when to decode a globe's map. One instance per globe. Upgrade only: a preview is requested once the
/// globe is big enough to matter, full resolution once it is large, and a failed load is never retried.
/// </summary>
public sealed class MapLoadPolicy
{
    public enum State { NotLoaded, Loading, Loaded, Failed }

    public State CurrentState { get; private set; } = State.NotLoaded;

    /// <summary>Width of the map now in use, or 0 if none.</summary>
    public int LoadedWidth { get; private set; }

    /// <summary>Returns the width to start decoding now (and marks it loading), or null. One decode at a time.</summary>
    public int? NextRequest(double diameterPx, int fullWidth)
    {
        if (CurrentState is State.Failed or State.Loading) return null;
        if (diameterPx < GlobeThresholds.LoadPx) return null;

        int wanted = diameterPx >= GlobeThresholds.FullResPx ? fullWidth : Math.Min(GlobeThresholds.PreviewWidth, fullWidth);
        if (wanted <= LoadedWidth) return null;

        CurrentState = State.Loading;
        return wanted;
    }

    public void Completed(int width)
    {
        if (CurrentState == State.Failed) return;
        LoadedWidth = Math.Max(LoadedWidth, width);
        CurrentState = State.Loaded;
    }

    /// <summary>The decode failed: never request again (a previously loaded map, if any, stays in use).</summary>
    public void Failed()
    {
        CurrentState = State.Failed;
    }
}
