"""Check the longitude direction and origin of the four Hubble OPAL maps (Jupiter, Saturn, Uranus, Neptune).

The OPAL README of each map states its longitude convention in words (quoted in CREDITS.md and asserted by prepare_maps.py).
This script checks those statements against the data, because a mirror image or a wrong origin on a banded planet can't be
seen by eye. Needs astropy (requirements.txt) and the files prepare_maps.py downloaded (tools/maps/.cache/downloads/opal/).

Method for Saturn, Uranus and Neptune. Each mosaic is built from a few Hubble visits spaced in time, each contributing the
strip of longitudes around its central meridian (CM). A visit only sees latitudes up to the limb, so the edge of the mapped
region (the "unmapped" black edge) is highest where the CM is and lower between visits: it has scallops centered on the visits'
CMs. The sub-Earth longitude at a visit's time is computed from the Earth and planet positions (astropy's built-in ephemeris,
light time included, so it is the longitude of the surface point facing Earth when the light left the planet) and the planet's
rotation model. The predicted scalloped edge for each longitude convention is compared with the real edge (RMS in degrees of
latitude). The visits' times are taken as equally spaced from the FITS header's DATE-OBS to EXPEND (the actual visit times are
not in the header; HST visits are regular, and the check tolerates a few degrees).

Rotation models are the IAU 2015 ones (Archinal et al. 2018, as in AstroCore) except Neptune, which is also tried with the IAU
2009 System III rate (W = 253.18 + 536.3128492 d - 0.48 sin N, Voyager radio period). Saturn has one extra check: the seam
(the largest jump of the edge) is where the last visit meets the first.

Jupiter: its edge is not scalloped (Earth is near its equatorial plane), so the Great Red Spot is used instead. Its System III
longitude on 2025-12-11 is estimated independently of the map from published measurements and compared with where the map has it.

Usage: python -I tools/maps/verify_opal_longitude.py   (exit 0 when every expectation holds)
"""
import sys
from pathlib import Path

import numpy as np
from astropy.coordinates import get_body_barycentric, solar_system_ephemeris
from astropy.io import fits
from astropy.time import Time
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OPAL = ROOT / "tools" / "maps" / ".cache" / "downloads" / "opal"
C_AU_PER_DAY = 173.1446327
solar_system_ephemeris.set("builtin")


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


def load(body, rot_letter="a"):
    stem = {"saturn": ("saturn-2026", "f395n-f502n-f631n", "f631n"), "uranus": ("uranus-2026", "f657n-f547m-f467m", "f657n"),
            "neptune": ("neptune-2026", "f467m-f547m-f657n", "f657n"), "jupiter": ("jupiter-2025", "f395n-f502n-f631n", "f631n")}[body]
    tif = OPAL / f"hlsp_opal_hst_wfc3-uvis_{stem[0]}{rot_letter}_{stem[1]}_v1_globalmap.tif"
    fit = OPAL / f"hlsp_opal_hst_wfc3-uvis_{stem[0]}{rot_letter}_{stem[2]}_v1_globalmap.fits"
    with Image.open(tif) as im:
        rgb = np.asarray(im, dtype=np.float64)
    return rgb, fit


def edge_profile(fit, side):
    """Latitude (planetographic, deg) of the first (side "north") or last ("south") mapped row in each column, from one filter's
    FITS mosaic (cleaner than the color preview, whose edge has colored fringes); 0 and NaN mean not mapped."""
    data = fits.getdata(fit)
    h, w = data.shape
    nodes = w % 2 == 1
    pitch = 360.0 / (w - 1 if nodes else w)
    cols = np.arange(w - 1 if nodes else w)
    lat = 90.0 - np.arange(h) * (180.0 / (h - 1 if nodes else h)) - (0 if nodes else pitch / 2)
    mapped = np.isfinite(data) & (data != 0)
    if side == "north":
        rows = np.argmax(mapped[:, cols], axis=0)
    else:
        rows = h - 1 - np.argmax(mapped[::-1, cols], axis=0)
    return cols * pitch, lat[rows]


def predicted_limit(xs, cm_x, b_deg, side):
    """Latitude limit of what the nearest-CM visit sees at columns xs (sphere approximation)."""
    d = np.abs((xs[:, None] - cm_x[None, :] + 180) % 360 - 180).min(axis=1)
    cd, b = np.cos(np.radians(d)), np.radians(b_deg)
    if side == "north":  # Earth south of the equator: the north is cut off; visible where cos d cos phi cos b + sin phi sin b >= 0
        return np.degrees(np.arctan(cd * np.cos(b) / abs(np.sin(b))))
    return np.degrees(np.arctan2(-cd * np.cos(b), np.sin(b)))


def visit_longitudes(body, fit, neptune_2009=False):
    h = fits.getheader(fit)
    n = sum(1 for k in h if k.startswith("DATA0"))
    t0, t1 = Time(h["DATE-OBS"]), Time(h["EXPEND"], format="mjd", scale="utc")
    out = [sub_earth(body, (t0 + (t1 - t0) * (k / (n - 1))).utc.isot, neptune_2009) for k in range(n)]
    return np.array([o[0] for o in out]), float(np.mean([o[1] for o in out])), n, h


def scallop_test(body, side, neptune_2009=False):
    _, fit = load(body)
    xs, edge = edge_profile(fit, side)
    east, b, n, h = visit_longitudes(body, fit, neptune_2009)
    print(f"  {body}: {n} visits {h['DATE-OBS']} to MJD {h['EXPEND']:.4f}, mean sub-Earth latitude {b:+.2f} deg"
          f"{' (IAU 2009 System III)' if neptune_2009 else ''}")
    rms = {}
    for label, cm in (("x = E (east increases to the right, left edge 0 E)", east % 360),
                      ("x = 360 - E (east increases to the left)", (-east) % 360)):
        rms[label] = float(np.sqrt(np.mean((predicted_limit(xs, cm, b, side) - edge) ** 2)))
        print(f"    {label}: visit CMs at x = {np.round(cm, 1)}, RMS edge mismatch {rms[label]:.2f} deg")
    return rms, east, xs, edge


def main():
    ok = True

    print("Neptune (README: left edge = 360 deg W. longitude, decreasing to the right, i.e. x = east longitude)")
    for use_2009 in (False, True):
        rms, *_ = scallop_test("neptune", "north", neptune_2009=use_2009)
        keys = list(rms)
        better = rms[keys[0]] < rms[keys[1]] / 2 and rms[keys[0]] < 1.0
        print(f"    -> README direction and origin {'FIT' if better else 'do not fit'} with the "
              f"{'IAU 2009 System III' if use_2009 else 'IAU 2015'} rotation")
        if use_2009:
            ok &= better
        else:
            ok &= not better  # the maps are not in AstroCore's (2015) frame: record that

    print("Uranus (README: right edge = 0 deg E. longitude, increasing to the left)")
    rms, *_ = scallop_test("uranus", "south")
    keys = list(rms)
    better = rms[keys[0]] < rms[keys[1]]
    print(f"    -> x = IAU east longitude fits better than the README's literal direction: {better}")
    ok &= better

    print("Saturn (README: left edge = 360 System III W. longitude, decreasing to the right)")
    rms, east, xs, edge = scallop_test("saturn", "north")
    smooth = np.convolve(np.pad(edge, 5, mode="wrap"), np.ones(11) / 11, "valid")
    seam = float(xs[int(np.argmax(np.abs(np.diff(smooth))))])
    arc = ((east[-1] - east[0] + 180) % 360) - 180
    expect = (east[0] + arc / 2) % 360
    print(f"    seam (largest edge jump) at x = {seam:.1f}; predicted center of the gap between the last and first visits "
          f"(x = E): {expect:.1f}; mirrored: {(-expect) % 360:.1f}")
    ok &= abs(((seam - expect + 180) % 360) - 180) < 10

    print("Jupiter (README: left edge = 0 System III W. longitude, decreasing to the right)")
    rgb, _ = load("jupiter")
    red = rgb[..., 0] / (rgb[..., 2] + 1.0)
    h, w = red.shape
    lat = 90.0 - (np.arange(h) + 0.5) * 0.1
    rows = np.where((lat < -10) & (lat > -35))[0]
    k = 15
    kern = np.ones((k, k)) / (k * k)
    sub = red[rows]
    best = (-1, 0, 0)
    for j in range(0, sub.shape[0] - k, 3):
        for i in range(0, w, 3):
            cols = np.arange(i, i + k) % w
            v = sub[j:j + k][:, cols].mean()
            if v > best[0]:
                best = (v, j, i)
    grs_lat = lat[rows[best[1] + k // 2]]
    grs_x = ((best[2] + k // 2) + 0.5) * 0.1
    print(f"    Great Red Spot in the map: planetographic latitude {grs_lat:.1f}, x = {grs_x:.1f} deg from the left edge "
          f"(x = E, so W = {(360 - grs_x) % 360:.1f})")
    # Independent expectation: BAA Report no. 7 (2019): GRS L2 = 313.8, L3 = 295.0 about 2019-07-21; JUPOS (via Project Pluto's
    # table of System II longitudes): 79 deg on 2025-12-01, drifting about 0.6 deg a month. L3 - L2 grows by the difference of
    # the two systems' rotation rates, 870.536 - 870.270 deg/day.
    days = (Time("2025-12-11T12:00:00").jd - Time("2019-07-21T12:00:00").jd)
    l2 = 79.0 + 0.6 * (10 / 30.0)
    l3 = (l2 + (295.0 - 313.8) + (870.536 - 870.270) * days) % 360
    print(f"    expected System III W longitude from the published measurements: {l3:.1f} (uncertainty about 5 deg)")
    east_sub, _ = sub_earth("jupiter", "2025-12-11T07:24:09")
    print(f"    (sub-Earth W longitude at the first visit, 2025-12-11 07:24 UT: {(-east_sub) % 360:.1f})")
    err = ((((360 - grs_x) % 360) - l3 + 180) % 360) - 180
    print(f"    difference map - expected: {err:+.1f} deg; mirrored map would differ by {((((grs_x) - l3 + 180) % 360) - 180):+.1f}")
    ok &= abs(err) < 10 and -30 < grs_lat < -15

    print("ALL LONGITUDE CHECKS PASSED" if ok else "LONGITUDE CHECKS FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
