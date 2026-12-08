"""Prepare the Earth, Moon, Mars (Stage 1) and Mercury, Venus radar, Pluto (Stage 2) globe maps.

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

Stage 2 (all USGS Astrogeology products; the GeoTIFFs have no overviews, so each is downloaded whole, 0.2 to 0.8 GB,
and read in strips):
- Mercury: "Mercury MESSENGER MDIS Basemap Enhanced Color Global Mosaic 665m" (23040x11520, 3 bands). Product page:
  Simple Cylindrical, "Latitude Type Planetocentric", "Longitude Direction Positive East", "Longitude Domain -180 to
  180", radius 2439400 m. The GeoTIFF's central meridian is 0.
- Venus: "Venus Magellan Global C3-MDIR Mosaic 2025m" (18775x9388, radar, 1 band). Product page: Equirectangular,
  "Planetocentric", "Positive East", "-180 to 180", radius 6051000 m. Central meridian 0. Data gaps stay as delivered.
- Pluto: "Pluto New Horizons LORRI - MVIC Global Mosaic 300m" (24888x12444, 1 band). Product page: Simple Cylindrical,
  "Latitude Type Planetographic", "Longitude Direction Positive East", "Longitude Domain 0 to 360", radii
  1188300 m (a sphere, so planetographic = planetocentric). The GeoTIFF's central meridian is 180 (left edge 0 deg),
  so the columns are rolled by half a turn. The unmapped south stays as delivered.
  Steps for each: exact box resample of the -180..180, -90..90 region (from the GeoTIFF geotransform) to 4096x2048,
  then a check against the product page's own small JPEG of the same mosaic (best shift must be 0, 0).

Downloads go to tools/maps/.cache/downloads/ (git-ignored). Run with the venv in tools/maps/.cache/venv:
    python -I tools/maps/prepare_maps.py [stage1|stage2|all] [--no-verify]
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

USGS_MOSAIC = "https://planetarymaps.usgs.gov/mosaic/"
USGS_CKAN = "https://astrogeology.usgs.gov/ckan/dataset/"
# name: (GeoTIFF, product page's small JPEG, radius m, central meridian of the GeoTIFF, output file)
STAGE2 = {
    "Mercury": dict(
        tif=USGS_MOSAIC + "Mercury_MESSENGER_MDIS_Basemap_EnhancedColor_Mosaic_Global_665m.tif",
        sample=USGS_CKAN + "3599a192-1df1-49c7-a328-f5936df16155/resource/5196bc47-ec52-41c0-8396-90bae39a3068/download/"
                           "mercury_messenger_mdis_basemap_enhancedcolor_mosaic_global_1024.jpg",
        size=(23040, 11520, 3), radius=2439400.0, lon0=0.0, out="mercury.jpg", sample_lon0=0.0),
    "Venus": dict(
        tif=USGS_MOSAIC + "Venus_Magellan_C3-MDIR_Global_Mosaic_2025m.tif",
        sample=USGS_CKAN + "bf10c4f9-7587-4357-b0d9-81d5b6e6637c/resource/2a364ac3-8787-467e-8f0d-68bacaa0c128/download/browse.jpg",
        size=(18775, 9388, 1), radius=6051000.0, lon0=0.0, out="venus-radar.jpg", sample_lon0=0.0),
    "Pluto": dict(
        tif=USGS_MOSAIC + "Pluto_NewHorizons_Global_Mosaic_300m_Jul2017_8bit.tif",
        sample=USGS_CKAN + "a5f1b7f4-9822-4697-a201-e23ef4bd3e16/resource/96be2aa1-f384-4a9f-9458-a8431a0e7956/download/"
                           "pluto_newhorizons_global_mosaic_300m_jul2017_1024.jpg",
        size=(24888, 12444, 1), radius=1188300.0, lon0=180.0, out="pluto.jpg", sample_lon0=180.0),
}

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


def resample_global_geotiff(path, radius, lon0, size):
    """Exact box resample of a simple-cylindrical GeoTIFF (sphere of `radius`, central meridian `lon0`, x = R*(lon-lon0),
    y = R*lat) to the -180..180, -90..90 region at WIDTH x HEIGHT. Returns float32 (HEIGHT, WIDTH, bands) with east-positive
    longitude, -180 at the left. Read in row strips so the whole file is never held as floats."""
    import rasterio
    with rasterio.open(path) as ds:
        t, params = ds.transform, ds.crs.to_dict()
        w, h, bands = ds.width, ds.height, ds.count
        print(f"  source {w}x{h}x{bands} {ds.dtypes[0]}, origin ({t.c:.2f}, {t.f:.2f}) m, pixel {t.a} x {t.e} m, CRS {params}")
        assert (w, h, bands) == size, (w, h, bands)
        assert t.b == 0 and t.d == 0 and abs(t.a + t.e) < 1e-9
        assert params.get("proj") == "eqc" and params.get("lat_ts", 0) == 0 and params.get("lon_0", 0) == lon0, params
        assert abs(params.get("R", params.get("a", 0)) - radius) < 1e-6, params
        half_w, half_h = math.pi * radius, math.pi / 2 * radius
        # Source pixel box of the region: columns span one full turn around the central meridian, rows -90..90.
        box = ((-half_w - t.c) / t.a, (t.f - half_h) / -t.e, (half_w - t.c) / t.a, (t.f + half_h) / -t.e)
        print(f"  source box (left, top, right, bottom) = ({box[0]:.4f}, {box[1]:.4f}, {box[2]:.4f}, {box[3]:.4f}) px "
              f"of {w}x{h}")
        # Allow the file to differ from the exact globe by under one pixel at the left, right and top (as Mars), and by
        # less than a pixel and a half either way at the bottom; edges are clipped to the file, nothing is stretched.
        assert box[0] > -1.5 and box[1] > -1.5 and box[2] < w + 1.5 and box[3] < h + 1.5, box
        col_edges = np.linspace(box[0], box[2], WIDTH + 1)
        row_edges = np.linspace(box[1], box[3], HEIGHT + 1)
        for what, lo, hi, n in (("left", box[0], 0, 1), ("top", box[1], 0, 1)):
            if lo < 0:
                print(f"  note: the file begins {-lo:.4f} px after the {what} edge; the first output {what} cell "
                      f"averages the part that exists")
        if box[2] > w:
            print(f"  note: the file ends {box[2] - w:.4f} px short of the right edge; the last output column averages "
                  f"the part that exists")
        if box[3] > h:
            print(f"  note: the file ends {box[3] - h:.4f} px short of the south edge")
        if box[3] < h:
            print(f"  note: the file extends {h - box[3]:.4f} px beyond the south edge; those rows are not used")
        wide = np.empty((h, WIDTH, bands), dtype=np.float32)
        for r0 in range(0, h, 512):
            r1 = min(h, r0 + 512)
            block = np.moveaxis(ds.read(window=((r0, r1), (0, w))), 0, -1)  # (rows, w, bands)
            wide[r0:r1] = box_resample_axis(block, col_edges, axis=1)
    out = np.empty((HEIGHT, WIDTH, bands), dtype=np.float32)
    for c0 in range(0, WIDTH, 512):
        out[:, c0:c0 + 512] = box_resample_axis(wide[:, c0:c0 + 512], row_edges, axis=0)
    # Columns now run lon0-180 .. lon0+180. Move -180 to the left.
    per = 360.0 / WIDTH
    shift = lon0 / per
    assert shift == int(shift), lon0
    return np.roll(out, -int(shift) % WIDTH, axis=1)


def verify_against_sample(name, out_rgb, sample_path, sample_lon0):
    """Compare the result with the product page's own small JPEG of the same mosaic (its columns start at sample_lon0-180)."""
    with Image.open(sample_path) as im:
        sample = np.asarray(im.convert("RGB"), dtype=np.float64)
    h, w = sample.shape[:2]
    assert w == 2 * h, sample.shape
    # Put the result in the sample's layout (columns from sample_lon0 - 180), then box-reduce to the sample's size.
    layout = np.roll(out_rgb, -int(sample_lon0 / (360.0 / WIDTH)), axis=1)
    small = np.asarray(Image.fromarray(np.clip(np.rint(layout), 0, 255).astype(np.uint8), "RGB").resize((w, h), Image.BOX))
    a, b = luminance(sample), luminance(small)
    report_shift(f"{name} map vs the product page's {w}x{h} JPEG", correlation_by_shift(a, b, 3, 3))


def prepare_stage2(verify):
    for name, spec in STAGE2.items():
        print(f"== {name}")
        path = download(spec["tif"], CACHE / name.lower() / spec["tif"].rsplit("/", 1)[1])
        sample = download(spec["sample"], CACHE / name.lower() / spec["sample"].rsplit("/", 1)[1])
        print(f"  source sha256 {sha256(path)}")
        out = resample_global_geotiff(path, spec["radius"], spec["lon0"], spec["size"])
        rgb = np.repeat(out, 3, axis=2) if out.shape[2] == 1 else out
        zero = float((rgb.max(axis=2) == 0).mean())
        print(f"  output pixels that are exactly 0 in every band (no data or black): {zero * 100:.2f}%")
        if verify:
            verify_against_sample(name, rgb, sample, spec["sample_lon0"])
        save_jpeg(rgb, spec["out"])


def main():
    args = sys.argv[1:]
    verify = "--no-verify" not in args
    which = next((a for a in args if a in ("stage1", "stage2", "all")), "all")
    if which in ("stage1", "all"):
        prepare_earth(verify)
        prepare_moon()
        prepare_mars(verify)
    if which in ("stage2", "all"):
        prepare_stage2(verify)
    return 0


if __name__ == "__main__":
    sys.exit(main())
