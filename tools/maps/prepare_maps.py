"""Prepare the Earth, Moon and Mars globe maps.

Output format (Global Constraints): JPEG quality 85, 4096x2048, equirectangular, east-positive longitude,
left edge -180, top edge +90, planetocentric latitude. Files: src/SolarSystem3D.App/Assets/Maps/<body>.jpg.

Sources and their documented conventions (details and licences in src/SolarSystem3D.App/Assets/Maps/CREDITS.md):

- Earth: GlobeCore's bluemarble-8192.jpg (NASA Blue Marble Next Generation, July 2004, topography and bathymetry),
  read from the GlobeCore submodule. NASA's own GeoTIFF of the same image is WGS 84 geographic, left edge -180,
  top edge +90, east-positive, so its latitude is geodetic. Steps: 2:1 box average in longitude; rows resampled
  from geodetic to planetocentric (geocentric) latitude on the WGS 84 ellipsoid with an exact box filter.
  Before converting, the file is compared with NASA's GeoTIFF (best shift must be 0, 0).
- Moon: NASA SVS 4720 "CGI Moon Kit", 2019 colour map lroc_color_poles_4k.tif (4096x2048), "centered on 0 deg
  longitude". The Moon's IAU reference surface is a sphere, so planetocentric and planetographic latitude are
  the same. Step: none besides re-encoding as JPEG.
- Mars: USGS Astrogeology "Mars Viking Colorized Global Mosaic 232m" (MDIM 2.1 colorized). The 12 GB GeoTIFF has no
  overviews, so the product page's own 1 km/pixel JPEG of the same mosaic (with its .aux.xml georeferencing) is
  used. Convention (USGS label): simple cylindrical, planetocentric latitude, positive east, -180..180, sphere
  R = 3396190 m. Step: exact box resample of the -180..180, -90..90 region (from the .aux.xml geotransform) to
  4096x2048. Afterwards the result is compared with rows read from the 232 m GeoTIFF (best shift must be 0, 0).

Downloads go to tools/maps/.cache/downloads/ (git-ignored). Run with the venv in tools/maps/.cache/venv:
    python -I tools/maps/prepare_maps.py [--no-verify]
"""
import hashlib
import math
import os
import sys
from pathlib import Path

import numpy as np
import requests
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "tools" / "maps" / ".cache" / "downloads"
OUT_DIR = ROOT / "src" / "SolarSystem3D.App" / "Assets" / "Maps"
WIDTH, HEIGHT = 4096, 2048
JPEG_QUALITY = 85

EARTH_SOURCE = ROOT / "external" / "GlobeCore" / "src" / "GlobeCore.Earth" / "Assets" / "bluemarble-8192.jpg"
EARTH_REFERENCE_GEOTIFF = ("https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/"
                           "bmng-topography-bathymetry/july/world.topo.bathy.200407.3x5400x2700_geo.tif")
WGS84_F = 1.0 / 298.257223563

MOON_URL = "https://svs.gsfc.nasa.gov/vis/a000000/a004700/a004720/lroc_color_poles_4k.tif"

MARS_CKAN = "https://astrogeology.usgs.gov/ckan/dataset/7131d503-cdc9-45a5-8f83-5126c0fd397e/resource/"
MARS_JPG_URL = MARS_CKAN + "5ea881c6-01b3-41fa-a7af-42d2131b54f1/download/mars_viking_mdim21_clrmosaic_1km.jpg"
MARS_AUX_URL = MARS_CKAN + "69f3953f-9791-4d92-bffe-ebe24945eb95/download/mars_viking_mdim21_clrmosaic_1km.jpg.aux.xml"
MARS_FULL_GEOTIFF = "https://planetarymaps.usgs.gov/mosaic/Mars_Viking_MDIM21_ClrMosaic_global_232m.tif"
MARS_RADIUS_M = 3396190.0

GDAL_REMOTE = dict(GDAL_DISABLE_READDIR_ON_OPEN="EMPTY_DIR", CPL_VSIL_CURL_ALLOWED_EXTENSIONS=".tif",
                   GDAL_HTTP_MAX_RETRY="3", GDAL_HTTP_RETRY_DELAY="2")


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def download(url, dest):
    """Download url to dest once (kept in the cache). Returns dest."""
    if dest.is_file():
        print(f"  cached {dest.name} ({dest.stat().st_size:,} bytes)")
        return dest
    dest.parent.mkdir(parents=True, exist_ok=True)
    part = dest.with_suffix(dest.suffix + ".part")
    print(f"  downloading {url}")
    with requests.get(url, stream=True, timeout=120) as r:
        r.raise_for_status()
        with open(part, "wb") as f:
            for chunk in r.iter_content(1 << 20):
                f.write(chunk)
    os.replace(part, dest)
    print(f"  saved {dest.name} ({dest.stat().st_size:,} bytes, sha256 {sha256(dest)})")
    return dest


def box_resample_axis(a, edges, axis):
    """Exact box filter along one axis: output cell k is the mean of source cells over [edges[k], edges[k+1]),
    in source pixel units (fractions allowed; each source cell is uniform)."""
    a = np.moveaxis(np.asarray(a, dtype=np.float64), axis, 0)
    c = np.concatenate([np.zeros((1,) + a.shape[1:]), np.cumsum(a, axis=0)], axis=0)
    edges = np.clip(np.asarray(edges, dtype=np.float64), 0.0, a.shape[0])
    i = np.minimum(np.floor(edges).astype(int), a.shape[0] - 1)
    t = (edges - i).reshape((-1,) + (1,) * (a.ndim - 1))
    ce = c[i] + t * (c[i + 1] - c[i])
    out = (ce[1:] - ce[:-1]) / np.diff(edges).reshape((-1,) + (1,) * (a.ndim - 1))
    return np.moveaxis(out, 0, axis)


def luminance(rgb):
    rgb = np.asarray(rgb, dtype=np.float64)
    return 0.2126 * rgb[..., 0] + 0.7152 * rgb[..., 1] + 0.0722 * rgb[..., 2]


def correlation_by_shift(a, b, max_dx, max_dy):
    """Pearson correlation of a with b shifted by (dy, dx) pixels (b wraps in longitude); a and b same shape."""
    table = {}
    for dy in range(-max_dy, max_dy + 1):
        for dx in range(-max_dx, max_dx + 1):
            bs = np.roll(b, dx, axis=1)
            if dy:
                bs = np.roll(bs, dy, axis=0)
            rows = slice(max_dy, a.shape[0] - max_dy) if max_dy else slice(None)
            table[(dy, dx)] = float(np.corrcoef(a[rows].ravel(), bs[rows].ravel())[0, 1])
    return table


def report_shift(name, table):
    best = max(table, key=table.get)
    print(f"  {name}: correlation at (0, 0) = {table[(0, 0)]:.4f}; best (dy, dx) = {best} at {table[best]:.4f}")
    others = sorted(((v, k) for k, v in table.items() if k != (0, 0)), reverse=True)[:3]
    print("    next best: " + ", ".join(f"{k} {v:.4f}" for v, k in others))
    if best != (0, 0):
        raise SystemExit(f"{name}: the best alignment is not (0, 0); stop and investigate")


def save_jpeg(rgb, name):
    img = Image.fromarray(np.clip(np.rint(rgb), 0, 255).astype(np.uint8), "RGB")
    assert img.size == (WIDTH, HEIGHT), img.size
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / name
    img.save(path, "JPEG", quality=JPEG_QUALITY, optimize=True)
    print(f"  wrote {path.relative_to(ROOT)} ({path.stat().st_size:,} bytes, sha256 {sha256(path)})")


def verify_earth_source(src):
    """Compare GlobeCore's 8192 map with NASA's GeoTIFF of the same image (WGS 84, -180 left, +90 top)."""
    import rasterio
    print("  verifying against NASA's GeoTIFF " + EARTH_REFERENCE_GEOTIFF)
    with rasterio.Env(**GDAL_REMOTE), rasterio.open("/vsicurl/" + EARTH_REFERENCE_GEOTIFF) as ds:
        t = ds.transform
        print(f"    reference {ds.width}x{ds.height}, CRS {ds.crs.to_string()}, origin ({t.c:.6f}, {t.f:.6f}), "
              f"pixel {t.a:.8f} x {t.e:.8f} deg")
        assert ds.crs.to_epsg() == 4326 and abs(t.c + 180) < 1e-6 and abs(t.f - 90) < 1e-6 and t.b == 0 and t.d == 0
        assert abs(t.a * ds.width - 360) < 1e-4 and abs(-t.e * ds.height - 180) < 1e-4
        ref = np.moveaxis(ds.read(), 0, -1)
    size = (1350, 675)
    a = luminance(np.asarray(Image.fromarray(ref).resize(size, Image.BOX)))
    b = luminance(np.asarray(src.resize(size, Image.BOX)))
    report_shift("Earth source vs NASA GeoTIFF (1350x675 grid)", correlation_by_shift(a, b, 3, 3))


def prepare_earth(verify):
    print("== Earth")
    print(f"  source {EARTH_SOURCE.relative_to(ROOT)} (sha256 {sha256(EARTH_SOURCE)})")
    src = Image.open(EARTH_SOURCE).convert("RGB")
    assert src.size == (8192, 4096), src.size
    if verify:
        verify_earth_source(src)
    # Longitude: exact 2:1 box average (rows untouched).
    half = np.asarray(src.resize((WIDTH, src.height), Image.BOX), dtype=np.float64)
    # Latitude: output row edges are planetocentric; find the geodetic latitude of each edge on WGS 84
    # (tan(geodetic) = tan(geocentric) / (1 - f)^2) and box-average the source rows between them.
    phi_c = np.radians(90.0 - np.arange(HEIGHT + 1) * 180.0 / HEIGHT)
    phi_g = np.degrees(np.arctan2(np.sin(phi_c), (1.0 - WGS84_F) ** 2 * np.cos(phi_c)))
    edges = (90.0 - phi_g) / 180.0 * src.height
    print(f"  largest geodetic-geocentric shift {np.max(np.abs(np.degrees(phi_c) - phi_g)):.4f} deg "
          f"({np.max(np.abs(edges - np.arange(HEIGHT + 1) * 2)) / 2:.2f} output rows)")
    out = box_resample_axis(half, edges, axis=0)
    save_jpeg(out, "earth.jpg")


def prepare_moon():
    print("== Moon")
    path = download(MOON_URL, CACHE / "moon" / "lroc_color_poles_4k.tif")
    print(f"  source sha256 {sha256(path)}")
    with Image.open(path) as im:
        print(f"  source {im.size[0]}x{im.size[1]} mode {im.mode}")
        assert im.size == (WIDTH, HEIGHT), im.size
        rgb = np.asarray(im.convert("RGB"), dtype=np.float64)
    save_jpeg(rgb, "moon.jpg")


def verify_mars(out_rgb):
    """Compare sample rows of the 232 m GeoTIFF (read remotely, about 10 MB) with the prepared map."""
    import rasterio
    from rasterio.windows import Window
    print("  verifying against the 232 m GeoTIFF " + MARS_FULL_GEOTIFF)
    out_y = luminance(out_rgb)
    rows_out = np.linspace(300, HEIGHT - 300, 12).round().astype(int)
    ref_rows = []
    with rasterio.Env(**GDAL_REMOTE), rasterio.open("/vsicurl/" + MARS_FULL_GEOTIFF) as ds:
        t = ds.transform
        assert (ds.width, ds.height) == (92160, 46080)
        assert abs(t.c + math.pi * MARS_RADIUS_M) < 1.0 and abs(t.f - math.pi / 2 * MARS_RADIUS_M) < 1.0
        per_out = ds.height / HEIGHT  # 22.5 source rows per output row
        for j in rows_out:
            centre = int((j + 0.5) * per_out)
            block = ds.read(window=Window(0, centre - 1, ds.width, 3)).astype(np.float64)  # (3 bands, 3 rows, W)
            y = luminance(np.moveaxis(block.mean(axis=1), 0, -1))
            ref_rows.append(box_resample_axis(y, np.linspace(0, ds.width, WIDTH + 1), axis=0))
    ref = np.array(ref_rows)
    table = {}
    for dy in range(-2, 3):
        for dx in range(-3, 4):
            ours = np.roll(out_y[rows_out + dy], dx, axis=1)
            table[(dy, dx)] = float(np.corrcoef(ref.ravel(), ours.ravel())[0, 1])
    report_shift("Mars map vs 232 m GeoTIFF rows", table)


def prepare_mars(verify):
    print("== Mars")
    import rasterio
    jpg = download(MARS_JPG_URL, CACHE / "mars" / "mars_viking_mdim21_clrmosaic_1km.jpg")
    download(MARS_AUX_URL, CACHE / "mars" / "mars_viking_mdim21_clrmosaic_1km.jpg.aux.xml")
    print(f"  source sha256 {sha256(jpg)}")
    with rasterio.open(jpg) as ds:  # reads the georeferencing from the .aux.xml beside it
        t, crs = ds.transform, ds.crs
        w, h = ds.width, ds.height
    params = crs.to_dict()
    print(f"  source {w}x{h}, origin ({t.c:.1f}, {t.f:.1f}) m, pixel {t.a} x {t.e} m, CRS {params}")
    assert t.b == 0 and t.d == 0 and t.a == -t.e
    assert params.get("proj") == "eqc" and params.get("lon_0", 0) == 0 and params.get("lat_ts", 0) == 0
    assert abs(params.get("R", params.get("a", 0)) - MARS_RADIUS_M) < 1e-6, params
    # Source pixel coordinates of the -180..180, -90..90 region (x = R * lon, y = R * lat, in radians).
    half_w, half_h = math.pi * MARS_RADIUS_M, math.pi / 2 * MARS_RADIUS_M
    box = ((-half_w - t.c) / t.a, (t.f - half_h) / -t.e, (half_w - t.c) / t.a, (t.f + half_h) / -t.e)
    print(f"  source box (left, top, right, bottom) = ({box[0]:.4f}, {box[1]:.4f}, {box[2]:.4f}, {box[3]:.4f}) px")
    assert box[0] >= 0 and box[1] >= 0 and box[3] <= h
    if box[2] > w:
        # The file stops short of +180 by a fraction of a pixel; the last output column averages what exists.
        missing = box[2] - w
        assert missing < 1.0, missing
        print(f"  the file ends {missing:.4f} source px ({missing * t.a:.0f} m) short of +180; the last output "
              f"column averages the part that exists ({missing / ((box[2] - box[0]) / WIDTH):.3f} of it is missing)")
    Image.MAX_IMAGE_PIXELS = w * h + 1  # the known size of this file only
    with Image.open(jpg) as im:
        assert im.size == (w, h)
        # Rows: exact box filter by Pillow (columns unchanged). Columns: exact box filter with edges clipped
        # to the file, so every column but the last is a full average and nothing is stretched.
        rows = np.asarray(im.convert("RGB").resize((w, HEIGHT), Image.BOX, box=(0, box[1], w, box[3])),
                          dtype=np.float64)
    out = box_resample_axis(rows, np.linspace(box[0], box[2], WIDTH + 1), axis=1)
    if verify:
        verify_mars(out)
    save_jpeg(out, "mars.jpg")


def main():
    verify = "--no-verify" not in sys.argv[1:]
    prepare_earth(verify)
    prepare_moon()
    prepare_mars(verify)
    return 0


if __name__ == "__main__":
    sys.exit(main())
