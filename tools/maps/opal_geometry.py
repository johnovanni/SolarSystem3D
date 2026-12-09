"""Shared geometry for the OPAL map tools: IAU rotation models and the sub-Earth point of a planet at a UTC time.

Rotation models: IAU 2015 (Archinal et al. 2018), the constants AstroCore uses. Neptune can also be evaluated with the IAU 2009 /
NAIF pck00010.tpc System III constants, which the OPAL Neptune map uses: pck00010.tpc (https://naif.jpl.nasa.gov/pub/naif/
generic_kernels/pck/pck00010.tpc, SHA-256 59468328349aa730d18bf1f8d7e86efe6e40b75dfb921908f99321b3a7a701d2) has
BODY899_POLE_RA = (299.36 0 0), BODY899_POLE_DEC = (43.46 0 0), BODY899_PM = (253.18 536.3128492 0),
BODY899_NUT_PREC_PM = (-0.48 ...) with the first Neptune angle N = 357.85 + 52.316 T.
Imported by prepare_maps.py and verify_opal_longitude.py (they add this folder to sys.path, since python -I does not).
"""
import numpy as np
from astropy.coordinates import get_body_barycentric, solar_system_ephemeris
from astropy.time import Time

solar_system_ephemeris.set("builtin")
C_AU_PER_DAY = 173.1446327


def elements(body, d, neptune_2009=False):
    """(alpha0, delta0, W) in degrees, d days from J2000 TDB. IAU 2015 (Archinal et al. 2018), as in AstroCore."""
    T = d / 36525.0
    if body == "jupiter":
        a0, d0 = 268.056595 - 0.006499 * T, 64.495303 + 0.002413 * T
        for sa, sd, ph, rate in ((0.000117, 0.000050, 99.360714, 4850.4046), (0.000938, 0.000404, 175.895369, 1191.9605),
                                 (0.001432, 0.000617, 300.323162, 262.5475), (0.000030, -0.000013, 114.012305, 6070.2476),
                                 (0.002150, 0.000926, 49.511251, 64.3)):
            ang = np.radians(ph + rate * T)
            a0 += sa * np.sin(ang)
            d0 += sd * np.cos(ang)
        return a0, d0, 284.95 + 870.536 * d
    if body == "saturn":
        return 40.589 - 0.036 * T, 83.537 - 0.004 * T, 38.90 + 810.7939024 * d
    if body == "uranus":
        return 257.311, -15.175, 203.81 - 501.1600928 * d
    if body == "neptune":
        n = np.radians(357.85 + 52.316 * T)
        w = (253.18 + 536.3128492 * d if neptune_2009 else 249.978 + 541.1397757 * d) - 0.48 * np.sin(n)
        return 299.36 + 0.70 * np.sin(n), 43.46 - 0.51 * np.cos(n), w
    raise ValueError(body)


def rot(axis, deg):
    c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg))
    return np.array([[1, 0, 0], [0, c, s], [0, -s, c]]) if axis == "x" else np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]])


def sub_earth(body, utc, neptune_2009=False):
    """Right-handed east longitude (deg, 0..360) and latitude of the surface point facing Earth at the given UTC."""
    tt = Time(utc, scale="utc").tt
    earth = get_body_barycentric("earth", tt).xyz.to("au").value
    tau = 0.0
    for _ in range(6):
        planet = get_body_barycentric(body, Time(tt.jd - tau, format="jd", scale="tt")).xyz.to("au").value
        vec = earth - planet
        tau = np.linalg.norm(vec) / C_AU_PER_DAY
    a0, d0, w = elements(body, tt.jd - tau - 2451545.0, neptune_2009)
    v = rot("z", w) @ rot("x", 90 - d0) @ rot("z", 90 + a0) @ (vec / np.linalg.norm(vec))
    return np.degrees(np.arctan2(v[1], v[0])) % 360.0, np.degrees(np.arcsin(v[2]))




def emission_d(body, utc):
    """Days from J2000 (TT) at which the light seen from Earth at `utc` left the planet (light time included)."""
    tt = Time(utc, scale="utc").tt
    earth = get_body_barycentric("earth", tt).xyz.to("au").value
    tau = 0.0
    for _ in range(6):
        planet = get_body_barycentric(body, Time(tt.jd - tau, format="jd", scale="tt")).xyz.to("au").value
        tau = np.linalg.norm(earth - planet) / C_AU_PER_DAY
    return tt.jd - tau - 2451545.0, tau * 24 * 60


def neptune_roll_deg(utc):
    """W(IAU 2009 System III) - W(IAU 2015) at the time the light seen at `utc` left Neptune, in degrees (mod 360).
    A feature at east longitude E in the 2009 system is at E + roll in the 2015 system at that moment."""
    d, _ = emission_d("neptune", utc)
    w09 = elements("neptune", d, neptune_2009=True)[2]
    w15 = elements("neptune", d, neptune_2009=False)[2]
    return (w09 - w15) % 360.0


def visit_geometry(body, fits_path, neptune_2009=False):
    """(east longitudes of the visits' sub-Earth points, mean sub-Earth latitude) from a mosaic's FITS header: one visit per DATAnnn
    keyword, equally spaced from DATE-OBS to EXPEND (the header does not list the visits' times)."""
    from astropy.io import fits
    h = fits.getheader(fits_path)
    n = sum(1 for k in h if k.startswith("DATA0"))
    t0, t1 = Time(h["DATE-OBS"]), Time(h["EXPEND"], format="mjd", scale="utc")
    pts = [sub_earth(body, (t0 + (t1 - t0) * (k / (n - 1))).utc.isot, neptune_2009) for k in range(n)]
    return np.array([p[0] for p in pts]), float(np.mean([p[1] for p in pts]))


def emission_angle_deg(h, w, nodes, east_cm, b_deg):
    """Emission angle (deg) of each map pixel as seen from the nearest visit's sub-Earth meridian (sphere approximation; the map
    columns are east longitude from the left edge). Pixel rows are planetographic latitude, treated as latitude on a sphere."""
    pitch = 360.0 / (w - 1 if nodes else w)
    x = (np.arange(w - 1 if nodes else w) + (0 if nodes else 0.5)) * pitch
    lat = np.radians(90.0 - (np.arange(h) * 180.0 / (h - 1) if nodes else (np.arange(h) + 0.5) * 180.0 / h))
    d = np.abs((x[:, None] - np.asarray(east_cm)[None, :] + 180) % 360 - 180).min(axis=1)
    b = np.radians(b_deg)
    cos_e = np.sin(lat)[:, None] * np.sin(b) + np.cos(lat)[:, None] * np.cos(b) * np.cos(np.radians(d))[None, :]
    return np.degrees(np.arccos(np.clip(cos_e, -1, 1)))
