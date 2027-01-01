using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Sky;

/// <summary>
/// Where the Sun goes, and the planets with it, among the stars near it: the solar apex. The other way is the antapex.
///
/// It is measured against the mean motion of the stars near the Sun, and what one takes for that matters: published places differ by up to 20 degrees. Used here is R. Schönrich, J. Binney and
/// W. Dehnen, "Local kinematics and the local standard of rest", MNRAS 403, 1829 (2010), https://arxiv.org/abs/0912.3693: 11.1, 12.24 and 7.25 km/s toward the middle of the Milky Way, along its
/// turning and toward its north pole. The old value, 20 km/s toward 18 h and +30° for 1900, is 8 degrees away; that of Dehnen and Binney of 1998 (https://arxiv.org/abs/astro-ph/9710077) 20 degrees.
/// It is not the way from which the thin gas between the stars comes, which has a motion of its own.
/// </summary>
public static class SolarApex
{
    private static readonly Vector3d Motion = new(11.1, 12.24, 7.25);

    /// <summary>From the axes of the Milky Way to those of the equator of J2000 (The Hipparcos Catalogue, ESA SP-1200, vol. 1, 1.5.11).</summary>
    private static readonly Matrix3d EquatorialFromGalactic = Matrix3d.FromColumns(
        new(-0.0548755604, -0.8734370902, -0.4838350155), new(0.4941094279, -0.4448296300, 0.7469822445), new(-0.8676661490, -0.1980763734, 0.4559837762));

    public static double KmPerSecond => Motion.Length;

    /// <summary>The way to the apex, along the axes of the ecliptic of J2000, of length 1.</summary>
    public static Vector3d Way { get; } = (Frames.EclipticFromEquatorial * (EquatorialFromGalactic * Motion)).Normalized();
}
