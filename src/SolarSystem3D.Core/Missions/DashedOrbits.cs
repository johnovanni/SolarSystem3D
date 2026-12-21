using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The dashed orbits of a long stay, for the view of the whole path: those that are not fitted to tracking, as Juno's forecast at Jupiter. The tracked ones are
/// made once and do not depend on the camera (<see cref="PathExtent.OrbitLines"/>). These do, as a dash is sized on the screen, like any other dashed path.
/// <para>
/// Each orbit, from one farthest point to the next, is dashed by itself. So the dashes of orbits that lie close together lie side by side, and their gaps stay open.
/// </para>
/// <para>
/// The path in them is worked out with the craft's long stays, on another thread (<see cref="Spacecraft.FindStays"/>). Until that is done there are none.
/// </para>
/// </summary>
public sealed class DashedOrbits
{
    /// <summary>The dashes of an orbit are chosen again when the camera has moved by this part of its distance from the nearest of them, as for <see cref="MissionLine"/>.</summary>
    private const double ViewChange = 0.02;

    /// <summary>
    /// The most orbits whose dashes are chosen at one update; the others follow at the next ones (<see cref="HasMoreToDraw"/>). The flight to the view of the whole path
    /// starts at the craft, in among the orbits, where Juno's 20 take some 9,000 pieces and change at every frame.
    /// </summary>
    internal const int OrbitsAtATime = 3;

    private readonly LongStays _stays;
    private readonly OrbitFrame _frame;
    private List<Orbit>? _orbits;
    private (double From, double To)? _bright;
    private int _next; // the orbit to look at first at the next update
    private bool _behind; // some were left for it

    /// <summary>One orbit, or the dashed part of it, as it was last drawn.</summary>
    private sealed class Orbit(StayDashes dashes)
    {
        private PathView _view;
        private double _clearance = -1; // below zero: not drawn yet, so nothing fits

        public double From => dashes.From;
        public double To => dashes.To;
        public List<Vector3d> Points { get; private set; } = [];

        /// <summary>Whether its dashes are still right for the camera.</summary>
        public bool Fits(PathView view) => (view.Eye - _view.Eye).Length <= ViewChange * _clearance
            && Math.Abs(view.PixelsPerRadian - _view.PixelsPerRadian) <= ViewChange * _view.PixelsPerRadian;

        public void Update(PathView view)
        {
            var (_, points, clearance) = dashes.Pieces(double.NegativeInfinity, null, view, fewer: false); // no craft on it: all of it is ahead
            (Points, _view, _clearance) = (points.ConvertAll(p => p.At), view, clearance);
        }
    }

    /// <param name="frame">The stay (<see cref="PathExtent.OrbitsAt"/>). What is before the arrival in it is left out.</param>
    public DashedOrbits(Spacecraft craft, OrbitFrame frame)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(frame);
        (_stays, _frame) = (craft.LongStays, frame);
    }

    /// <summary>Pairs of points of every dash, in AU from the center of the body orbited.</summary>
    public IReadOnlyList<Vector3d> Points { get; private set; } = [];

    /// <summary>Those of <see cref="Points"/> in the orbit that is to be bright.</summary>
    public IReadOnlyList<Vector3d> Bright { get; private set; } = [];

    /// <summary>Whether the next <see cref="Update"/> has more to draw for the same camera: they were not ready at the last one and are now, or it left some orbits.</summary>
    public bool HasMoreToDraw => _orbits is null ? !_stays.IsPending : _behind;

    /// <summary>Brings the dashes up to date. Call it on the thread that draws.</summary>
    /// <param name="view">The camera, from the center of the body orbited.</param>
    /// <param name="bright">The orbit that the craft is on (<see cref="PathLines.OrbitAt"/>), or null.</param>
    /// <returns>Whether <see cref="Points"/> changed, and whether <see cref="Bright"/> did.</returns>
    public (bool Points, bool Bright) Update(PathView view, (double From, double To)? bright)
    {
        if (_orbits is null)
        {
            if (_stays.Ready() is null) return (false, false);
            _orbits = [.. _stays.Orbits.Where(o => o.BodyId == _frame.BodyId && o.Dashes.From >= _frame.ArrivalJd && o.Dashes.To <= _frame.EndJd).Select(o => new Orbit(o.Dashes))];
        }
        bool IsBright(Orbit orbit) => bright is { } b && b.From <= orbit.From && orbit.To <= b.To;
        // When a stay's orbits are thinned (OrbitFrame.DrawnEvery), every n-th is drawn, and always the one that the craft is on.
        var shown = _frame.DrawnEvery == 1 ? _orbits : _orbits.Where(o => _frame.Draws(o.From) || IsBright(o)).ToList();
        bool all = bright != _bright && _frame.DrawnEvery > 1, some = bright != _bright;
        _bright = bright;
        int done = 0, looked = 0;
        for (; looked < shown.Count && done < OrbitsAtATime; looked++)
        {
            var orbit = shown[(_next + looked) % shown.Count];
            if (orbit.Fits(view)) continue;
            orbit.Update(view);
            done++;
            all = true;
            some |= IsBright(orbit);
        }
        if (shown.Count > 0) _next = (_next + looked) % shown.Count;
        _behind = !shown.All(o => o.Fits(view));
        if (all) Points = [.. shown.SelectMany(o => o.Points)];
        if (some) Bright = [.. shown.Where(IsBright).SelectMany(o => o.Points)];
        return (all, some);
    }
}
