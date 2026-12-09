namespace SolarSystem3D.Core.Sun;

/// <summary>
/// Visible-light limb darkening of the Sun, quadratic law at 550 nm:
/// I(mu)/I(1) = a0 + a1*mu + a2*mu^2 with a0 = 0.3, a1 = 0.93, a2 = -0.23 (the coefficients sum to 1).
/// Source: Cox, A. N. (ed.) 2000, Allen's Astrophysical Quantities, 4th ed., Springer, ISBN 0-387-98746-0, as quoted
/// on the Wikipedia page "Limb darkening" (https://en.wikipedia.org/wiki/Limb_darkening, read 2026-12-08), which gives
/// "550 nm, N = 2: a0 = 0.3, a1 = 0.93, a2 = -0.23" and the equivalent form 1 - 0.47(1 - mu) - 0.23(1 - mu)^2.
/// The coefficients were verified only through that page, not in the book itself. The law gives an edge intensity of
/// 0.30 of the center. mu = cos of the angle from disk center.
/// </summary>
public static class LimbDarkening
{
    public const double A0 = 0.3, A1 = 0.93, A2 = -0.23;

    public static double Relative(double mu)
    {
        mu = Math.Clamp(mu, 0, 1);
        return A0 + A1 * mu + A2 * mu * mu;
    }
}
