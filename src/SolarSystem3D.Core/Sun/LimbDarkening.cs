namespace SolarSystem3D.Core.Sun;

/// <summary>
/// Visible-light limb darkening of the Sun. Linear law I(mu)/I(1) = 1 - u(1 - mu) with u = 0.6, the classical
/// value near 550 nm (C. W. Allen, Astrophysical Quantities; Cox 2000 gives about 0.56-0.6 in the visible).
/// NOTE: coefficient taken from memory of those references, not checked against the book in this build;
/// a Neckel and Labs (1994) polynomial would be a closer fit and can replace it. mu = cos of the angle from disk center.
/// </summary>
public static class LimbDarkening
{
    public const double U = 0.6;

    public static double Relative(double mu) => 1 - U * (1 - Math.Clamp(mu, 0, 1));
}
