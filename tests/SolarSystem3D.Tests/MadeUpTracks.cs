using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

/// <summary>Tracks made in the tests, for what no path file has yet: a long stay in orbit that ends dashed, and asteroids where JPL would have them.</summary>
internal static class MadeUpTracks
{
    private const double AuKm = 149_597_870.7, JupiterGm = 126_686_534; // km3/s2

    /// <summary>One piece of a track through a path given in km: the Chebyshev series that meets it at the series' own points.</summary>
    public static PathTrack.Piece Piece(double start, double end, PathLabel label, string centerId, Func<double, Vector3d> kmAt, int degree = 12)
    {
        int n = degree + 1;
        var samples = Enumerable.Range(0, n).Select(j => kmAt(start + (end - start) * (1 + Math.Cos(Math.PI * (j + 0.5) / n)) / 2)).ToArray();
        var km = new double[3 * n];
        for (int c = 0; c < n; c++)
        {
            var sum = Vector3d.Zero;
            for (int j = 0; j < n; j++) sum += samples[j] * Math.Cos(Math.PI * c * (j + 0.5) / n);
            sum *= (c == 0 ? 1.0 : 2.0) / n;
            (km[c], km[n + c], km[2 * n + c]) = (sum.X, sum.Y, sum.Z);
        }
        return new PathTrack.Piece(start, end, label, centerId, km);
    }

    /// <summary>
    /// A craft that cruises from near Earth to Jupiter, seen from the Sun and tracked, and then goes round Jupiter for years: tracked too, but for the last days,
    /// which are predicted.
    /// </summary>
    /// <param name="periodDays">How long one orbit takes.</param>
    /// <param name="eccentricity">How long and thin the orbits are.</param>
    public static PathTrack JupiterOrbiter(SolarSystem planets, double launch, double arrival, double end, double predictedDays, double periodDays, double eccentricity)
    {
        double size = Math.Cbrt(JupiterGm * Math.Pow(periodDays * 86_400 / Math.Tau, 2)), flat = Math.Sqrt(1 - eccentricity * eccentricity);
        Vector3d long_ = new Vector3d(0.6, 0.74, 0.3).Normalized(), across = Vector3d.Cross(new Vector3d(0.3, -0.2, 0.9).Normalized(), long_).Normalized();
        Vector3d InOrbit(double jd)
        {
            double mean = (jd - arrival) / periodDays * Math.Tau, around = Math.Round(mean / Math.Tau) * Math.Tau, m = mean - around, angle = Math.PI * Math.Sign(m);
            for (int round = 0; round < 60; round++) angle -= (angle - eccentricity * Math.Sin(angle) - m) / (1 - eccentricity * Math.Cos(angle));
            return (long_ * (Math.Cos(angle) - eccentricity) + across * (flat * Math.Sin(angle))) * size;
        }

        Vector3d from = planets.PositionAt("399", launch) * AuKm * 1.01, to = planets.PositionAt("599", arrival) * AuKm + InOrbit(arrival);
        double first = Math.Atan2(from.Y, from.X), turn = Math.Atan2(to.Y, to.X) - first;
        while (turn < Math.PI) turn += Math.Tau;
        double FlatLength(Vector3d p) => Math.Sqrt(p.X * p.X + p.Y * p.Y);
        Vector3d InCruise(double jd)
        {
            double part = (jd - launch) / (arrival - launch), far = FlatLength(from) + (FlatLength(to) - FlatLength(from)) * part;
            return new Vector3d(far * Math.Cos(first + turn * part), far * Math.Sin(first + turn * part), from.Z + (to.Z - from.Z) * part);
        }

        var pieces = new List<PathTrack.Piece>();
        const int cruise = 60;
        double Cut(int k) => k == cruise ? arrival : launch + (arrival - launch) * k / cruise;
        for (int k = 0; k < cruise; k++) pieces.Add(Piece(Cut(k), Cut(k + 1), PathLabel.Tracked, "10", InCruise));

        // Pieces of the orbits that are short near Jupiter, where the craft is quick, and a cut where the label changes.
        double predicted = end - predictedDays;
        var cuts = new SortedSet<double> { arrival, predicted, end };
        for (int orbit = 0; arrival + orbit * periodDays < end; orbit++)
            for (int k = 0; k < 24; k++)
            {
                double angle = Math.Tau * k / 24, jd = arrival + (orbit + (angle - eccentricity * Math.Sin(angle)) / Math.Tau) * periodDays;
                if (jd > arrival && jd < end) cuts.Add(jd);
            }
        foreach (var (a, b) in cuts.Zip(cuts.Skip(1))) pieces.Add(Piece(a, b, a < predicted ? PathLabel.Tracked : PathLabel.Predicted, "599", InOrbit));
        return new PathTrack([.. pieces]);
    }
}
