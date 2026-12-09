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

sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves the script's folder off the path

import numpy as np
from astropy.io import fits
from astropy.time import Time
from PIL import Image

from opal_geometry import sub_earth

ROOT = Path(__file__).resolve().parents[2]
OPAL = ROOT / "tools" / "maps" / ".cache" / "downloads" / "opal"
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


# Rotation A and B start times from each README ("Rotation 1 ... Rotation 2 ..." lists; the other-filters line where there are two).
ROTATION_STARTS = {
    "saturn": ("2026-09-14T09:19:28", "2026-09-14T18:43:57"),
    "uranus": ("2026-10-19T00:50:00", "2026-10-19T19:38:00"),
    "neptune": ("2026-08-31T04:00:57", "2026-09-01T03:30:24"),
}


def band_shifts(body, step=10.0):
    """Shift (deg, + = toward larger column x) of the high-pass structure between map A and map B, per latitude band that is
    mapped in both. Features of the planet (winds aside) do not move between the maps; what moves is the mosaic's own pattern
    (limb-darkening residuals and seams tied to each visit's central meridian), which follows the sub-Earth longitude."""
    maps = []
    for letter in "ab":
        rgb, _ = load(body, letter)
        maps.append(rgb.sum(axis=2))
    a, b = maps
    h, w = a.shape
    nodes = w % 2 == 1
    if nodes:
        a, b, w = a[:, :-1], b[:, :-1], w - 1
    pitch = 360.0 / w
    lats = np.array([90.0 - (r * 180.0 / (h - 1) if nodes else (r + 0.5) * 180.0 / h) for r in range(h)])

    def high_pass(row):
        k = max(3, int(round(w * 30 / 360)) | 1)
        padded = np.concatenate([row[-k:], row, row[:k]])
        return row - np.convolve(padded, np.ones(k) / k, "same")[k:-k]

    shifts = (np.arange(w) * pitch + 180) % 360 - 180
    out = []
    for lat0 in np.arange(80, -81, -step):
        rows = np.where(np.abs(lats - lat0) <= step / 2)[0]
        if (a[rows] > 0).mean() < 0.97 or (b[rows] > 0).mean() < 0.97:
            continue
        fa, fb = high_pass(a[rows].mean(axis=0)), high_pass(b[rows].mean(axis=0))
        fa, fb = (fa - fa.mean()) / (fa.std() + 1e-9), (fb - fb.mean()) / (fb.std() + 1e-9)
        c = np.real(np.fft.ifft(np.fft.fft(fb) * np.conj(np.fft.fft(fa)))) / w
        i = int(np.argmax(np.where(np.abs(shifts) <= 120, c, -9)))
        out.append((lat0, float(shifts[i]), float(c[i])))
    return out


def drift_test(body, neptune_2009=False):
    """Rotation A -> B meridian offset: the measured shift of the mosaic pattern against the shift of the sub-Earth longitude
    computed for x = E (the direction the maps are read in) and for the mirror image (x = 360 - E). The pattern repeats with the
    visits' spacing, so shifts are compared modulo that spacing. Returns True when x = E is confirmed with a margin."""
    t_a, t_b = ROTATION_STARTS[body]
    e_a, _ = sub_earth(body, t_a, neptune_2009)
    e_b, _ = sub_earth(body, t_b, neptune_2009)
    predicted = ((e_b - e_a + 180) % 360) - 180
    _, fit = load(body)
    visits, _, n, _ = visit_longitudes(body, fit, neptune_2009)
    spacing = abs(((visits[1] - visits[0] + 180) % 360) - 180)
    bands = band_shifts(body)
    good = [s for _, s, c in bands if c >= 0.3]
    meas = float(np.median(good))

    def resid(x):
        return ((x + spacing / 2) % spacing) - spacing / 2

    err_e = resid(meas - predicted)
    err_mirror = resid(meas + predicted)  # the mirror image moves the other way
    print(f"  {body}: A -> B {t_a} -> {t_b}: sub-Earth east longitude moves {predicted:+.1f} deg; visit spacing {spacing:.1f} deg")
    print(f"    measured pattern shift, median of {len(good)} of {len(bands)} latitude bands (correlation >= 0.3): {meas:+.1f} deg "
          f"(bands within 3 deg of the median: {sum(abs(resid(s - meas)) <= 3 for s in good)})")
    print(f"    x = E: residual {err_e:+.1f} deg (modulo the spacing); mirror image (x = 360 - E): residual {err_mirror:+.1f} deg")
    return abs(err_e) <= 4.0 and abs(err_mirror) >= 3 * max(abs(err_e), 1.0) and abs(err_mirror) >= 10.0


def main():
    ok = True

    print("DIRECTION (decisive): the mosaic pattern's shift between rotation A and rotation B follows the sub-Earth longitude's")
    print("shift when the maps are read as x = east longitude (not as the mirror image)")
    for body, n09 in (("saturn", False), ("uranus", False), ("neptune", True)):
        passed = drift_test(body, n09)
        print(f"    -> x = E confirmed with a margin: {passed}")
        ok &= passed

    print("ORIGIN: scalloped unmapped edge against the visits' central meridians (x = E)")
    print("Neptune (README: left edge = 360 deg W. longitude, decreasing to the right)")
    rms09, *_ = scallop_test("neptune", "north", neptune_2009=True)
    rms15, *_ = scallop_test("neptune", "north", neptune_2009=False)
    key = next(iter(rms09))
    fits09, fits15 = rms09[key] < 1.0, rms15[key] > 3.0
    print(f"    -> x = E fits with the IAU 2009 System III ({rms09[key]:.2f} deg, need < 1): {fits09}; "
          f"does not fit with the IAU 2015 model ({rms15[key]:.2f} deg, need > 3): {fits15}")
    ok &= fits09 and fits15
    from opal_geometry import neptune_roll_deg
    print("    frame roll applied by prepare_maps.py (2009 System III -> IAU 2015), by observation time: "
          + ", ".join(f"{neptune_roll_deg(t):.2f}" for t in ("2026-08-31T04:08:00", "2026-08-31T11:11:00", "2026-08-31T18:14:00")))

    print("Uranus (README: right edge = 0 deg E. longitude, increasing to the left; the data say otherwise, see the direction test)")
    rms, *_ = scallop_test("uranus", "south")
    key = next(iter(rms))
    fit = rms[key] < 1.5
    print(f"    -> x = E, IAU 2015 model, fits the edge ({rms[key]:.2f} deg, need < 1.5): {fit}")
    ok &= fit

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
