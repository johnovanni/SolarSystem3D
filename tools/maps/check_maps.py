"""Check the globe maps in src/SolarSystem3D.Desktop/Assets/Maps/.

Each map must be a 4096x2048 equirectangular JPEG: east-positive longitude, left edge -180, top edge +90,
planetocentric latitude. Orientation is checked by mean luminance in a box of +/-2 degrees around known
bright and dark regions (lat, lon east). Every pair must hold on the real map.

As a self-test, the same pairs are run on the map mirrored east-west, shifted by 180 degrees in longitude and
flipped north-south. Each of those wrong maps must fail at least one pair (so the check would reject it);
the per-pair results are printed so a reader can see how strongly each pair discriminates.

Stage 1 (earth, moon, mars) and Stage 2 (mercury, venus-radar, pluto, jupiter, saturn, uranus, neptune) are checked the same
way. Pairs normally compare mean luminance; a pair may name another measure ("redness": mean red / mean blue, for Jupiter's
Great Red Spot). Saturn, Uranus and Neptune are banded or featureless planets with no persistent feature to tell east from
west, so for them the east-west mirror and the 180-degree shift cannot be rejected by a pair; their east-west direction is
established from the data: the shift of each mosaic's pattern between its rotation A and rotation B maps against the sub-Earth
longitude (tools/maps/verify_opal_longitude.py, see CREDITS.md; for Uranus the README's words say the opposite),
and the self-test says so instead of pretending. The north-south flip is always checked.

Usage: python tools/maps/check_maps.py [maps-dir]
Exit code 0 when every check passes, 1 otherwise.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 4096, 2048
BUDGET_BYTES = 8 * 1024 * 1024  # Stage 1: earth, moon, mars
STAGE2_BUDGET_BYTES = 15 * 1024 * 1024  # Stage 2: every Stage 2 map file present (later tasks add theirs)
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

# Stage 2. Points are Gazetteer coordinates (planetocentric latitude, east longitude) of the features named; the comparison
# points are mirror images of them (same latitude and opposite longitude, or same longitude and opposite latitude) or a
# second named feature, as in Stage 1.
STAGE2_PAIRS = {
    "mercury.jpg": [
        ("Caloris Planitia (31.65N 162E) brighter than 162W", (31.65, 161.98), (31.65, -161.98), 1.5),
        ("Caloris Planitia (31.65N 162E) brighter than 31.65S 162E", (31.65, 161.98), (-31.65, 161.98), 1.5),
        ("Kuiper (11.34S 31.32W, bright rayed crater) brighter than 11.34N 31.32W", (-11.34, -31.32), (11.34, -31.32), 1.5),
        ("Kuiper brighter than Rachmaninoff (27.66N 57.37E)", (-11.34, -31.32), (27.66, 57.37), 1.5),
    ],
    "venus-radar.jpg": [
        ("Maxwell Montes (65.2N 3.3E, radar-bright) brighter than 65.2S 3.3E", (65.2, 3.3), (-65.2, 3.3), 1.25),
        ("Maxwell Montes brighter than 65.2N 176.7W", (65.2, 3.3), (65.2, -176.7), 1.25),
        ("Beta Regio (25.3N 282.8E) brighter than 25.3N 77.2E", (25.3, -77.2), (25.3, 77.2), 1.1),
        ("Aphrodite Terra (5.8S 104.8E) brighter than 5.8S 104.8W", (-5.8, 104.8), (-5.8, -104.8), 1.1),
    ],
    "pluto.jpg": [
        ("Sputnik Planitia (19.51N 178.69E) brighter than Belton Regio (9.21S 91.42E, Cthulhu Macula's area)",
         (19.51, 178.69), (-9.21, 91.42), 3.0),
        ("Sputnik Planitia brighter than 19.51S 178.69E", (19.51, 178.69), (-19.51, 178.69), 1.5),
        ("Belton Regio (9.21S 91.42E) darker than 9.21S 91.42W", (-9.21, -91.42), (-9.21, 91.42), 1.25),
        ("Belton Regio darker than 9.21N 91.42E", (9.21, 91.42), (-9.21, 91.42), 1.25),
    ],
}

# Jupiter: Great Red Spot, planetographic 22 S (Wong et al. 2021 and others), System III longitude about 322 W on 2025-12-11 (see
# CREDITS.md), i.e. 38 E in the app's east-positive convention. Planetocentric latitude from tan(phi_c) = (b/a)^2 tan(phi_g)
# with the OPAL README's radii 71492 and 66854 km: -19.45. "redness" = mean red / mean blue.
# Saturn, Uranus, Neptune: the OPAL maps cover -90..+90 planetographic latitude only where the planet was in view. Earth was
# south of Saturn's equatorial plane (sub-Earth latitude -8.1 deg), north of Uranus's (+75.1 deg) and south of Neptune's (-18.7
# deg), computed from the IAU poles (CREDITS.md), so Saturn's and Neptune's far north and Uranus's far south are out of view.
# Saturn's north is filled from Hubble's 2022 map, Uranus's south from older pictures and Neptune's north with a plain color (CREDITS.md), so there the
# pairs test that nothing is black and that Uranus's bright polar region (2026) is in the north; the 50 S of Neptune is redder than the plain color.
STAGE2_PAIRS.update({
    "jupiter.jpg": [
        ("Great Red Spot (19.45S 38E, redness) redder than 19.45S 38W", (-19.45, 38.0), (-19.45, -38.0), 1.15, "redness"),
        ("Great Red Spot redder than 19.45N 38E", (-19.45, 38.0), (19.45, 38.0), 1.15, "redness"),
        ("Great Red Spot redder than 19.45S 142W", (-19.45, 38.0), (-19.45, -142.0), 1.15, "redness"),
        # The poles, from JunoCam's maps. The places were read off the source maps with their own scales (see jupiter_poles.py): x and y from the pole, then west longitude.
        ("White cloud near the south pole (78S 135E, 2019) brighter than 78S 135W", (-78.0, 135.0), (-78.0, -135.0), 1.03),
        ("Cyclone near the north pole (81.2N 70E, 2024) brighter than 81.2N 70W", (81.2, 70.0), (81.2, -70.0), 1.03),
    ],
    "saturn.jpg": [
        ("Far north (82N, 2022) redder than 70N", (82.0, 0.0), (70.0, 0.0), 1.2, "redness"),
        ("Far north (82N, 2022) redder than 70N, other longitude", (82.0, 135.0), (70.0, 135.0), 1.2, "redness"),
        ("The bright band behind the rings (8N, 2022) brighter than 30N", (8.0, 0.0), (30.0, 0.0), 1.15),
        ("30N brighter than 30S (2026, both seen directly)", (30.0, 0.0), (-30.0, 0.0), 1.04),
        ("74N (2022) redder than 74S (2026)", (74.0, 135.0), (-74.0, 135.0), 1.1, "redness"),
    ],
    "uranus.jpg": [
        ("Bright north (70N, 2026) redder than the south (70S, 1986)", (70.0, 0.0), (-70.0, 0.0), 1.3, "redness"),
        ("Bright north (70N) redder than the south (70S), other longitude", (70.0, 135.0), (-70.0, 135.0), 1.3, "redness"),
        ("The south (70S, Voyager) brighter than the middle south (20S)", (-70.0, 0.0), (-20.0, 0.0), 1.02),
    ],
    "neptune.jpg": [
        ("South (50S) redder than the plain far north (70N)", (-50.0, 0.0), (70.0, 0.0), 1.02, "redness"),
        ("South (50S) redder than the plain far north (70N), other longitude", (-50.0, 135.0), (70.0, 135.0), 1.02, "redness"),
    ],
})

# Moons of other planets: places named in the USGS Gazetteer (src/SolarSystem3D.Core/Data/Embedded/Features), bright against dark.
STAGE2_PAIRS.update({
    "io.jpg": [
        ("Pele's red ring (25S 104E, redness) redder than 25S 104W", (-25.0, 104.0), (-25.0, -104.0), 1.1, "redness"),
        ("Pele's red ring redder than 25N 104E", (-25.0, 104.0), (25.0, 104.0), 1.3, "redness"),
    ],
    "europa.jpg": [
        ("Pwyll's bright rays (28S 88E) brighter than the dark ground at 12N 88E", (-28.0, 88.0), (12.0, 88.0), 1.1),
        ("Pwyll's bright rays brighter than the equator at 88W", (-28.0, 88.0), (0.0, -88.0), 1.0),
    ],
    "ganymede.jpg": [
        ("Osiris (38S 166W) brighter than Galileo Regio (36N 137W)", (-38.0, -166.3), (36.0, -137.0), 1.3),
        ("Osiris brighter than 38S 166E", (-38.0, -166.3), (-38.0, 166.3), 1.1),
    ],
    "callisto.jpg": [
        ("Valhalla (14.7N 56W) brighter than 14.7N 56E", (14.7, -56.0), (14.7, 56.0), 1.1),
        ("Valhalla brighter than 14.7S 56W", (14.7, -56.0), (-14.7, -56.0), 1.1),
    ],
    "titan.jpg": [
        ("Xanadu (15S 100W) brighter than Shangri-La (10S 165W)", (-15.0, -100.0), (-10.0, -165.0), 1.3),
        ("Xanadu brighter than 15S 100E", (-15.0, -100.0), (-15.0, 100.0), 1.0),
        ("Ligeia Mare, a northern sea (79N 112E), darker than 79S 112E", (-79.0, 112.0), (79.0, 112.0), 1.3),
    ],
    "triton.jpg": [
        ("Bright southern cap (40S 10E) brighter than the plain far north (70N)", (-40.0, 10.0), (70.0, 10.0), 1.2),
        ("20S 70W brighter than 20S 70E (as in Voyager 2's photo C1138703)", (-20.0, -70.0), (-20.0, 70.0), 1.3),
    ],
})

# Saturn's middle-sized moons (Cassini) and Charon (New Horizons). The trailing sides of Tethys, Dione and Rhea, around 90 E, are brown, and so is that of Mimas a little;
# Iapetus is dark around 90 W. That their craters lie where the Gazetteer has them was measured when the maps were made (CREDITS.md).
SMALL_MOON_PAIRS = {
    "mimas.jpg": [
        ("Brown trailing side (20S 92E, redness) redder than 20S 92W", (-20.0, 92.0), (-20.0, -92.0), 1.5, "redness"),
        ("Brown trailing side redder than 20N 92E", (-20.0, 92.0), (20.0, 92.0), 1.5, "redness"),
        ("Ground at 36S 116E brighter than 36S 116W", (-36.0, 116.0), (-36.0, -116.0), 1.25),
    ],
    "enceladus.jpg": [
        ("Craters near Shahryar (60N 134E) brighter than 60N 134W", (59.8, 134.3), (59.8, -134.3), 1.1),
        ("Craters near Shahryar brighter than 60S 134E", (59.8, 134.3), (-59.8, 134.3), 1.1),
        ("Craters near Shahryar brighter than 60N 46W", (59.8, 134.3), (59.8, -45.7), 1.1),
    ],
    "tethys.jpg": [
        ("Brown trailing side (15S 117E, redness) redder than 15S 117W", (-14.8, 117.4), (-14.8, -117.4), 2.0, "redness"),
        ("Brown trailing side redder than 15N 117E", (-14.8, 117.4), (14.8, 117.4), 2.0, "redness"),
        ("Near Odysseus (32N 102W) brighter than 32N 102E", (31.6, -102.0), (31.6, 102.0), 1.25),
    ],
    "dione.jpg": [
        ("Brown trailing side (13S 77E, redness) redder than 13S 77W", (-13.4, 76.6), (-13.4, -76.6), 3.0, "redness"),
        ("Brown trailing side redder than 13N 77E", (-13.4, 76.6), (13.4, 76.6), 3.0, "redness"),
        ("Bright ground near the crater Creusa (43N 89W) brighter than 43N 89E", (42.9, -89.3), (42.9, 89.3), 1.25),
    ],
    "rhea.jpg": [
        ("Brown trailing side (13S 140E, redness) redder than 13S 140W", (-13.4, 139.9), (-13.4, -139.9), 2.0, "redness"),
        ("Brown trailing side redder than 13N 140E", (-13.4, 139.9), (13.4, 139.9), 1.5, "redness"),
    ],
    "iapetus.jpg": [
        ("Bright trailing side (6S 130E) brighter than Cassini Regio (6S 130W)", (-6.3, 130.1), (-6.3, -130.1), 2.0),
        ("Bright ground at 6S 130E brighter than 6N 130E", (-6.3, 130.1), (6.3, 130.1), 1.5),
    ],
    "charon.jpg": [
        ("33N 87W brighter than 33N 87E", (33.0, -86.5), (33.0, 86.5), 1.25),
        ("Argo Chasma (26N 80E) brighter than the unmapped south", (26.0, 79.5), (-50.0, 79.5), 1.25),
        ("33N 87W brighter than 33S 87W", (33.0, -86.5), (-33.0, -86.5), 1.25),
    ],
}
SMALL_MOONS_BUDGET_BYTES = 9 * 1024 * 1024

# Vesta and Ceres (Dawn). Named features of the Gazetteer, far from 0 and 180 degrees, against their mirror images: a map in Vesta's other system of longitudes, 150 degrees off, fails too.
WORLD_PAIRS = {
    "vesta.jpg": [
        ("Albalonga Catena (7S 73E) brighter than 7S 73W", (-7.2, 72.6), (-7.2, -72.6), 1.25),
        ("13N 48E brighter than Aricia Tholus (13N 48W), the darkest hill", (13.4, 48.5), (13.4, -48.5), 1.3),
        ("Robigalia Catena (14S 20E) brighter than 38N 162W", (-14.0, 19.8), (37.7, -162.2), 1.3),
        ("10S 80E brighter than Neptunalia Dorsa (45S 81E)", (-10.0, 80.7), (-45.1, 80.7), 1.2),
    ],
    "ceres.jpg": [
        ("Cerealia Facula in Occator (20N 120W) brighter than 20N 120E", (19.7, -120.4), (19.7, 120.4), 1.25),
        ("Haulani (6N 11E) brighter than 6N 11W", (5.8, 10.8), (5.8, -10.8), 1.15),
        ("Occator brighter than 20S 121W", (19.8, -120.7), (-19.8, -120.7), 1.25),
    ],
}
WORLDS_BUDGET_BYTES = int(2.4 * 1024 * 1024)

# Maps whose east-west direction no luminance pair can test (no persistent asymmetric feature): wrong orientation -> reason.
EAST_WEST_NOT_CHECKABLE = {
    name: "no persistent east-west feature; direction established by the rotation A -> B drift test in verify_opal_longitude.py (CREDITS.md)"
    for name in ("saturn.jpg", "uranus.jpg", "neptune.jpg")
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


def measure(path, kind):
    """Image as a 2-D array: luminance, or for kind "redness" the ratio image red / (blue + 1)."""
    with Image.open(path) as im:
        rgb = np.asarray(im.convert("RGB"), dtype=np.float64)
    if kind == "redness":
        return rgb[..., 0] / (rgb[..., 2] + 1.0)
    raise ValueError(kind)


def box_mean(y, lat, lon):
    """Mean of pixels whose centres lie within +/-BOX_DEG of (lat, lon); longitude wraps at +/-180."""
    h, w = y.shape
    lats = 90.0 - (np.arange(h) + 0.5) * 180.0 / h
    lons = -180.0 + (np.arange(w) + 0.5) * 360.0 / w
    rows = np.abs(lats - lat) <= BOX_DEG
    dlon = (lons - lon + 180.0) % 360.0 - 180.0
    cols = np.abs(dlon) <= BOX_DEG
    return float(y[np.ix_(rows, cols)].mean())


def run_pairs(images, pairs):
    """images: {measure kind: 2-D array}. A pair is (label, bright, dark, min ratio[, kind]); kind defaults to luminance."""
    results = []
    for pair in pairs:
        label, bright, dark, min_ratio = pair[:4]
        y = images[pair[4] if len(pair) > 4 else "luminance"]
        b, d = box_mean(y, *bright), box_mean(y, *dark)
        ratio = b / d if d > 0 else float("inf")
        results.append((label, b, d, ratio, min_ratio, ratio >= min_ratio if min_ratio > 1.0 else ratio > 1.0))
    return results


def check_map(maps_dir, name, pairs):
    """Run the checks for one map. Returns (ok, file size in bytes or 0 when missing)."""
    path = maps_dir / name
    print(f"== {name}")
    if not path.is_file():
        print(f"  FAIL: {path} does not exist")
        return False, 0
    nbytes = path.stat().st_size
    size, y = luminance(path)
    if size != (WIDTH, HEIGHT):
        print(f"  FAIL: size {size[0]}x{size[1]}, expected {WIDTH}x{HEIGHT}")
        return False, nbytes
    print(f"  size {size[0]}x{size[1]}, {nbytes:,} bytes")
    images = {"luminance": y}
    for kind in {p[4] for p in pairs if len(p) > 4}:
        images[kind] = measure(path, kind)
    ok = True
    for label, b, d, ratio, min_ratio, passed in run_pairs(images, pairs):
        need = f">= {min_ratio}" if min_ratio > 1.0 else "> 1"
        print(f"  {'PASS' if passed else 'FAIL'}: {label}: {b:.1f} / {d:.1f} = {ratio:.3f} (need {need})")
        ok &= passed
    for wrong, transform in WRONG_ORIENTATIONS.items():
        if wrong != "flipped north-south" and name in EAST_WEST_NOT_CHECKABLE:
            print(f"  self-test {wrong}: not applicable: {EAST_WEST_NOT_CHECKABLE[name]}")
            continue
        results = run_pairs({k: transform(v) for k, v in images.items()}, pairs)
        rejected = not all(r[5] for r in results)
        detail = ", ".join(f"{r[3]:.3f} {'pass' if r[5] else 'fail'}" for r in results)
        print(f"  self-test {wrong}: {'rejected' if rejected else 'NOT REJECTED'} ({detail})")
        ok &= rejected
    return ok, nbytes


def main():
    maps_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else (
        Path(__file__).resolve().parents[2] / "src" / "SolarSystem3D.Desktop" / "Assets" / "Maps")
    ok = True
    for stage, table, budget in (("Stage 1", PAIRS, BUDGET_BYTES), ("Stage 2", STAGE2_PAIRS, STAGE2_BUDGET_BYTES), ("Smaller moons", SMALL_MOON_PAIRS, SMALL_MOONS_BUDGET_BYTES), ("Vesta and Ceres", WORLD_PAIRS, WORLDS_BUDGET_BYTES)):
        total = 0
        for name, pairs in table.items():
            map_ok, nbytes = check_map(maps_dir, name, pairs)
            ok &= map_ok
            total += nbytes
        print(f"== {stage} total {total:,} bytes ({total / 1024 / 1024:.2f} MB), budget {budget / 1024 / 1024:.0f} MB")
        if total > budget:
            print("  FAIL: over budget")
            ok = False
    print("ALL CHECKS PASSED" if ok else "CHECKS FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
