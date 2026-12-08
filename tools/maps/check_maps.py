"""Check the globe maps in src/SolarSystem3D.App/Assets/Maps/.

Each map must be a 4096x2048 equirectangular JPEG: east-positive longitude, left edge -180, top edge +90,
planetocentric latitude. Orientation is checked by mean luminance in a box of +/-2 degrees around known
bright and dark regions (lat, lon east). Every pair must hold on the real map.

As a self-test, the same pairs are run on the map mirrored east-west, shifted by 180 degrees in longitude and
flipped north-south. Each of those wrong maps must fail at least one pair (so the check would reject it);
the per-pair results are printed so a reader can see how strongly each pair discriminates.

Usage: python tools/maps/check_maps.py [maps-dir]
Exit code 0 when every check passes, 1 otherwise.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 4096, 2048
BUDGET_BYTES = 8 * 1024 * 1024
BOX_DEG = 2.0

# (body file, [(label, bright (lat, lon), dark (lat, lon), minimum bright/dark ratio)])
# The first two pairs per body are the plan's. The plan's pairs alone do not reject a mirrored Earth or Moon,
# or a north-south flipped Mars (see the self-test), so one more pair per body is added whose two points are
# mirror images of each other (same latitude, opposite longitude; or same longitude, opposite latitude):
# the wrong map swaps them, so the ratio inverts and the pair fails.
PAIRS = {
    "earth.jpg": [
        ("Sahara brighter than the Pacific", (23.0, 13.0), (0.0, -150.0), 1.5),
        ("Australia brighter than the Indian Ocean", (-25.0, 134.0), (-25.0, 80.0), 1.0),
        ("Arabian Desert (20N 50E) brighter than the Atlantic (20N 50W)", (20.0, 50.0), (20.0, -50.0), 1.5),
    ],
    "moon.jpg": [
        ("Far-side highland brighter than Mare Crisium", (-10.0, 150.0), (17.0, 59.1), 1.25),
        ("Highland brighter than Mare Imbrium", (-30.0, 10.0), (32.8, -15.6), 1.0),
        ("Highland (27.3N 148.1W) brighter than Mare Moscoviense (27.3N 148.1E)",
         (27.3, -148.1), (27.3, 148.1), 1.25),
    ],
    "mars.jpg": [
        ("Arabia Terra brighter than Syrtis Major", (21.0, 6.0), (8.4, 69.5), 1.0),
        ("Tharsis brighter than Acidalia Planitia", (0.0, -112.0), (46.7, -22.0), 1.0),
        ("Elysium (24.7N 150E) brighter than Terra Cimmeria (24.7S 150E)", (24.7, 150.0), (-24.7, 150.0), 1.1),
    ],
}

WRONG_ORIENTATIONS = {
    "mirrored east-west": lambda y: y[:, ::-1],
    "shifted 180 deg": lambda y: np.roll(y, y.shape[1] // 2, axis=1),
    "flipped north-south": lambda y: y[::-1, :],
}


def luminance(path):
    with Image.open(path) as im:
        size = im.size
        rgb = np.asarray(im.convert("RGB"), dtype=np.float64)
    y = 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]
    return size, y


def box_mean(y, lat, lon):
    """Mean of pixels whose centres lie within +/-BOX_DEG of (lat, lon); longitude wraps at +/-180."""
    h, w = y.shape
    lats = 90.0 - (np.arange(h) + 0.5) * 180.0 / h
    lons = -180.0 + (np.arange(w) + 0.5) * 360.0 / w
    rows = np.abs(lats - lat) <= BOX_DEG
    dlon = (lons - lon + 180.0) % 360.0 - 180.0
    cols = np.abs(dlon) <= BOX_DEG
    return float(y[np.ix_(rows, cols)].mean())


def run_pairs(y, pairs):
    results = []
    for label, bright, dark, min_ratio in pairs:
        b, d = box_mean(y, *bright), box_mean(y, *dark)
        ratio = b / d if d > 0 else float("inf")
        results.append((label, b, d, ratio, min_ratio, ratio >= min_ratio if min_ratio > 1.0 else ratio > 1.0))
    return results


def main():
    maps_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else (
        Path(__file__).resolve().parents[2] / "src" / "SolarSystem3D.App" / "Assets" / "Maps")
    ok = True
    total = 0
    for name, pairs in PAIRS.items():
        path = maps_dir / name
        print(f"== {name}")
        if not path.is_file():
            print(f"  FAIL: {path} does not exist")
            ok = False
            continue
        total += path.stat().st_size
        size, y = luminance(path)
        if size != (WIDTH, HEIGHT):
            print(f"  FAIL: size {size[0]}x{size[1]}, expected {WIDTH}x{HEIGHT}")
            ok = False
            continue
        print(f"  size {size[0]}x{size[1]}, {path.stat().st_size:,} bytes")
        for label, b, d, ratio, min_ratio, passed in run_pairs(y, pairs):
            need = f">= {min_ratio}" if min_ratio > 1.0 else "> 1"
            print(f"  {'PASS' if passed else 'FAIL'}: {label}: {b:.1f} / {d:.1f} = {ratio:.3f} (need {need})")
            ok &= passed
        for wrong, transform in WRONG_ORIENTATIONS.items():
            results = run_pairs(transform(y), pairs)
            rejected = not all(r[5] for r in results)
            detail = ", ".join(f"{r[3]:.3f} {'pass' if r[5] else 'fail'}" for r in results)
            print(f"  self-test {wrong}: {'rejected' if rejected else 'NOT REJECTED'} ({detail})")
            ok &= rejected
    print(f"== total {total:,} bytes ({total / 1024 / 1024:.2f} MB), budget {BUDGET_BYTES / 1024 / 1024:.0f} MB")
    if total > BUDGET_BYTES:
        print("  FAIL: over budget")
        ok = False
    print("ALL CHECKS PASSED" if ok else "CHECKS FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
