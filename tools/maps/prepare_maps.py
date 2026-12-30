"""Prepare the Earth, Moon, Mars (Stage 1) and Mercury, Venus radar, Pluto, Jupiter, Saturn, Uranus, Neptune (Stage 2) globe maps.

Output format (Global Constraints): JPEG quality 85, 4096x2048, equirectangular, east-positive longitude,
left edge -180, top edge +90, planetocentric latitude. Files: src/SolarSystem3D.Desktop/Assets/Maps/<body>.jpg.

Sources and their documented conventions (details and licences in src/SolarSystem3D.Desktop/Assets/Maps/CREDITS.md):

- Earth: GlobeCore's bluemarble-8192.jpg (NASA Blue Marble Next Generation, July 2004, topography and bathymetry),
  read from a GlobeCore checkout beside this one. NASA's own GeoTIFF of the same image is WGS 84 geographic, left edge -180,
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

Hubble OPAL (Outer Planet Atmospheres Legacy, MAST HLSP, CC BY 4.0), the 2025 Jupiter and 2026 Saturn, Uranus and Neptune
global maps, rotation A of each. Jupiter uses OPAL's own color preview (395/502/631 nm). OPAL's previews of the other three stretch
each filter on its own (teal Neptune, gray-green Saturn), so they are rebuilt from the FITS mosaics: FITS value x the README's I/F
factor, README filters as R,G,B (Saturn 631/502/395 nm, Uranus and Neptune 657/547/467 nm), one gain for all channels, no gamma.
Every map gets an edge mask (MASK_DEG, max_emission) that blacks out the colored limb streaks. No black areas are left: Jupiter's poles come from JunoCam's maps (jupiter_poles.py),
Saturn's far north and the band behind the rings come from Hubble's 2022 map (complete_saturn), Uranus's south comes from Hubble's 2015 map and Voyager 2's photos (complete_uranus), Neptune's far north is a plain color (complete_neptune). The grids: Jupiter 3600x1800 (0.1 deg per pixel), Saturn 1800x900 (0.2), Uranus
and Neptune 721x361 (0.5 deg, nodes at 0 and 360 both included). Latitude is planetographic (README: "between -90 and +90 deg
planetographic latitude"; Jupiter "between 0 and +90"), with the README's equatorial and polar radii, so the rows are converted
to planetocentric latitude, tan(phi_c) = (b/a)^2 tan(phi_g), by interpolating the source at the planetographic latitude of each
output row's center. Longitude: in all four maps the column's east longitude (right-handed, east-positive as the app and the IAU
rotation models use it) equals the column's angle from the left edge, x = E (Jupiter, Saturn, Neptune: README "left edge = 360 [or
0] System III W. longitude, decreasing to the right", i.e. east longitude increasing to the right; Uranus: the README says
"right edge = 0 deg E. longitude, increasing to the left" but the visit geometry shows x = IAU east longitude, see
tools/maps/verify_opal_longitude.py and CREDITS.md). The output's -180 edge is at x = 180. Columns and rows are interpolated
bilinearly (the sources are coarser than the output except Jupiter's, which is 1.14 times coarser).

Downloads go to tools/maps/.cache/downloads/ (git-ignored). Run with the venv in tools/maps/.cache/venv:
    python -I tools/maps/prepare_maps.py [stage1|stage2|moons|small|worlds|opal|all] [--no-verify]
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
OUT_DIR = ROOT / "src" / "SolarSystem3D.Desktop" / "Assets" / "Maps"
WIDTH, HEIGHT = 4096, 2048
JPEG_QUALITY = 85

EARTH_SOURCE = ROOT.parent / "GlobeCore" / "src" / "GlobeCore.Earth" / "Assets" / "bluemarble-8192.jpg"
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

# Moons of other planets: name: (GeoTIFF, size, radius m, central meridian of the GeoTIFF, output file). All are USGS Astrogeology products, simple
# cylindrical, planetocentric latitude on a sphere, columns increasing to the east (checked with named features, see check_maps.py).
MOONS = {
    "Io": dict(tif=USGS_MOSAIC + "Io_GalileoSSI-Voyager_Global_Mosaic_ClrMerge_1km.tif", size=(11445, 5723, 3), radius=1821460.0, lon0=0.0, out="io.jpg"),
    "Europa": dict(tif=USGS_MOSAIC + "Europa_Voyager_GalileoSSI_global_mosaic_500m.tif", size=(19631, 9816, 1), radius=1562089.9658, lon0=180.0, out="europa.jpg"),
    "Ganymede": dict(tif=USGS_MOSAIC + "Ganymede_Voyager_GalileoSSI_Global_ClrMosaic_1435m.tif", size=(11520, 5760, 3), radius=2632345.0, lon0=180.0, out="ganymede.jpg"),
    "Callisto": dict(tif=USGS_MOSAIC + "Callisto_Voyager_GalileoSSI_global_mosaic_1km.tif", size=(15138, 7569, 1), radius=2409300.0488, lon0=180.0, out="callisto.jpg"),
    "Titan": dict(tif=USGS_MOSAIC + "Titan_ISS_P19658_Mosaic_Global_4km.tif", size=(4040, 2020, 1), radius=2575000.0, lon0=180.0, out="titan.jpg"),
    "Triton": dict(tif=USGS_MOSAIC + "Triton_Voyager2_ClrMosaic_GlobalFill_600m.tif", size=(14138, 7069, 3), radius=1350000.0, lon0=0.0, out="triton.jpg",
                   sharp=USGS_MOSAIC + "Triton_Voyager2_Orthographic_RGB_Mosaic_600m.tif"),
}

# Charon, like the moons above. South of about 30 S it was dark during the flyby and is black in the source.
CHARON = {
    "Charon": dict(tif=USGS_MOSAIC + "Charon_NewHorizons_Global_Mosaic_300m_Jul2017_8bit.tif", size=(12693, 6347, 1), radius=606000.0, lon0=0.0, out="charon.jpg", quality=75, gray=True),
}

# Saturn's six middle-sized moons: Cassini's pictures in infrared, green and ultraviolet light, joined by Paul Schenk (Lunar and Planetary Institute), 2014.
# The pages name no projection. Measured against the named craters of the USGS Gazetteer (planetocentric latitude, east longitude): the left edge is at 0,
# east is to the right, and latitude is planetographic with the longest equatorial radius (radii: IAU 2015, the longest and the polar one).
# Mimas alone is turned as well: its craters lie 5 degrees (+-0.3) too far west, 4 of which are the change of its zero of longitude between the
# IAU's 2006 and 2009 reports (W from 337.46 to 333.46). The others fit within half a degree. See CREDITS.md.
PHOTOJOURNAL = "https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia{0}/PIA{0}.jpg"
SATURN_MOONS = {
    "Mimas": dict(pia=18437, size=(6356, 3178), radii=(207.8, 190.6), turn=5.0, out="mimas.jpg"),
    "Enceladus": dict(pia=18435, size=(15960, 7980), radii=(256.6, 248.3), turn=0.0, out="enceladus.jpg"),
    "Tethys": dict(pia=18439, size=(13467, 6734), radii=(538.4, 526.3), turn=0.0, out="tethys.jpg"),
    "Dione": dict(pia=18434, size=(14134, 7067), radii=(563.4, 559.6), turn=0.0, out="dione.jpg"),
    "Rhea": dict(pia=18438, size=(12015, 6008), radii=(765.0, 762.4), turn=0.0, out="rhea.jpg"),
    "Iapetus": dict(pia=18436, size=(11741, 5871), radii=(745.7, 712.1), turn=0.0, out="iapetus.jpg"),
}
SATURN_MOONS_QUALITY = 70  # keeps the six within about 9 MB

# The two large worlds that Dawn went to. USGS copies of DLR's mosaics from the camera's pictures, black and white, simple cylindrical, planetocentric latitude on a sphere, east-positive, center 0.
# Vesta has had two zeros of longitude: USGS has turned this mosaic by 150 degrees to the one that the IAU approved (the crater Claudia at 146 degrees east), which the app's spin of Vesta has too.
# The Ceres mosaic is listed on its page only for "Map a Planet"; the file itself is in the same store as the others.
WORLDS = {
    "Vesta": dict(tif=USGS_MOSAIC + "Vesta_Dawn_FC_HAMO_Mosaic_Global_74ppd.tif", size=(26704, 13352, 1), radius=255000.0, lon0=0.0, out="vesta.jpg", quality=75),
    "Ceres": dict(tif="https://asc-pds-services.s3.us-west-2.amazonaws.com/mosaic/Ceres_Dawn_FC_DLR_global_59ppd_Feb2016.cub", size=(21093, 10546, 1), radius=470000.0, lon0=0.0, out="ceres.jpg", quality=56),
}
# The qualities keep the two together within 2.4 MB. Ceres is grainy, and needs more bytes than Vesta.

TRITON_PLAIN = (115, 112, 107)  # also GlobeCatalog.cs, PlainColor

OPAL_MAST = "https://archive.stsci.edu/missions/hlsp/opal/"
# name: cycle dir, product stem, color filters, grid size (w, h), degrees per pixel, node grid?, README quotes that must be present,
#       output file. The README (one per planet and cycle) gives the radii and the longitude convention.
OPAL = {
    "Jupiter": dict(
        dir="cycle32/jupiter/", stem="jupiter-2025", filters="f395n-f502n-f631n", size=(3600, 1800), pitch=0.1, nodes=False,
        radii=(71492.0, 66854.0), out="jupiter.jpg",
        readme_quotes=["equatorial and polar radii of 71492 and 66854 km",
                       "left edge = 0 System III W. longitude, decreasing to the right",
                       "between 0 and +90 deg planetographic latitude",
                       "Cycle 32 Jupiter data were acquired with WFC3/UVIS between December 11, 2025 07:24UT and December 12, 2025 02:54UT"]),
    "Saturn": dict(
        dir="cycle33/saturn/", stem="saturn-2026", filters="f395n-f502n-f631n", size=(1800, 900), pitch=0.2, nodes=False,
        radii=(60268.0, 54364.0), out="saturn.jpg", fits="f631n", rgb=("f631n", "f502n", "f395n"), max_emission=80.0,
        readme_quotes=["equatorial and polar radii of 60268 and 54364 km",
                       "left edge = 360 System III W. longitude, decreasing to the right",
                       "between -90 and +90 deg planetographic latitude",
                       "Cycle 33 Saturn data were acquired with WFC3/UVIS between September 14, 2026 09:19 to September 15, 2026 03:08 UT"],
        # Hubble's own map from 2022, for what was out of view or behind the rings in 2026 (see complete_saturn).
        older=dict(dir="cycle29/saturn/", stem="saturn-2022", readme="v1",
                   readme_quotes=["equatorial and polar radii of 60268 and 54364 km", "left edge = 360 System III W. longitude, decreasing to the right",
                                  "between -90 and +90 deg planetographic latitude"])),
    "Uranus": dict(
        dir="cycle34/uranus/", stem="uranus-2026", filters="f657n-f547m-f467m", size=(721, 361), pitch=0.5, nodes=True,
        radii=(25559.0, 24973.0), out="uranus.jpg", fits="f657n", rgb=("f657n", "f547m", "f467m"), max_emission=75.0,
        readme_quotes=["equatorial and polar radii of 25559 and 24973 km",
                       "right edge = 0 deg E. longitude, increasing to the left",
                       "between -90 and +90 deg planetographic latitude",
                       "Uranus data were acquired with WFC3/UVIS between October 19, 2026 00:50 UT and October 20, 2026 10:21 UT"],
        # Hubble's own map from 2015, for what Earth could not see in 2026 (see complete_uranus).
        older=dict(dir="cycle23/uranus/", stem="uranus-2015", readme="v3",
                   readme_quotes=["equatorial and polar radii of 25559 and 24973 km", "left edge = 0 deg E. longitude, increasing to the right",
                                  "between -90 and +90 deg planetographic latitude", "Rotation 1 (Sept. 12 05:04 to Sept. 12 20:07 UT)"])),
    "Neptune": dict(
        dir="cycle33/neptune/", stem="neptune-2026", filters="f467m-f547m-f657n", size=(721, 361), pitch=0.5, nodes=True,
        radii=(24764.0, 24341.0), out="neptune.jpg", fits="f657n", rgb=("f657n", "f547m", "f467m"), max_emission=75.0, system_2009=True,
        readme_quotes=["equatorial and polar radii of 24764 and 24341 km",
                       "left edge = 360 deg W. longitude, decreasing to the right",
                       "between -90 and +90 deg planetographic latitude",
                       "Neptune data were acquired with WFC3/UVIS between August 31, 2026 03:55 UT and September 1, 2026 18:04 UT"]),
}
OPAL_ROTATION = "a"
# Edge mask: a pixel is kept only if every channel has data there and it is at least this many degrees (of map, any direction) from
# the nearest pixel where a channel has none. The mosaics' edges are the planet's limb as seen on each visit; there the three
# filters cover slightly different areas and the limb-darkening (Minnaert) correction amplifies noise, which shows as red, green and
# blue streaks. Masked pixels are black (unmapped), with a clean edge.
MASK_DEG = 3.0  # edge erosion for every map (clean edge, nothing feathered)
# Saturn, Uranus, Neptune: also drop pixels seen at an emission angle above max_emission degrees from the nearest visit's meridian
# (0 deg = looking straight down, 90 = at the limb; computed from the visit geometry, see opal_geometry.py).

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


def save_jpeg(rgb, name, quality=JPEG_QUALITY, gray=False):
    img = Image.fromarray(np.clip(np.rint(rgb), 0, 255).astype(np.uint8), "RGB")
    if gray:
        img = img.convert("L")
    assert img.size == (WIDTH, HEIGHT), img.size
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / name
    img.save(path, "JPEG", quality=quality, optimize=True)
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
    print(f"  source {EARTH_SOURCE.relative_to(ROOT.parent)} (sha256 {sha256(EARTH_SOURCE)})")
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


def prepare_moons(moons):
    for name, spec in moons.items():
        print(f"== {name}")
        path = download(spec["tif"], CACHE / "moons" / spec["tif"].rsplit("/", 1)[1])
        print(f"  source sha256 {sha256(path)}")
        out = resample_global_geotiff(path, spec["radius"], spec["lon0"], spec["size"])
        rgb = np.repeat(out, 3, axis=2) if out.shape[2] == 1 else out
        mend_seam(rgb, spec["lon0"])
        if "sharp" in spec:
            rgb = sharpen_triton(rgb, spec)
        area = np.cos(np.radians(90 - (np.arange(HEIGHT) + 0.5) * 180 / HEIGHT))
        black = (rgb.max(axis=2) <= 8).mean(axis=1)
        print(f"  black: {100 * (black * area).sum() / area.sum():.2f}% of the globe")
        save_jpeg(rgb, spec["out"], spec.get("quality", JPEG_QUALITY), spec.get("gray", False))


def mend_edges(source):
    """Some of the pictures of Saturn's moons have a few dark or empty rows and columns at their edges. A row or column there (of the outer 12) that is
    clearly darker than the 13th gets a copy of the nearest good one. Changes the array, and returns how many it mended: top, bottom, left, right."""
    mended = []
    for lines in (source, source[::-1], source.swapaxes(0, 1), source.swapaxes(0, 1)[::-1]):
        level = luminance(lines[12]).mean()
        bad = [k for k in range(12) if luminance(lines[k]).mean() < 0.93 * level]
        if bad:
            lines[:bad[-1] + 1] = lines[bad[-1] + 1]
        mended.append(bad[-1] + 1 if bad else 0)
    return mended


def prepare_saturn_moons(names=None):
    for name, spec in SATURN_MOONS.items():
        if names and name.lower() not in names:
            continue
        print(f"== {name}")
        url = PHOTOJOURNAL.format(spec["pia"])
        path = download(url, CACHE / "moons" / url.rsplit("/", 1)[1])
        print(f"  source sha256 {sha256(path)}")
        w, h = spec["size"]
        Image.MAX_IMAGE_PIXELS = w * h + 1  # the known size of this file only
        with Image.open(path) as im:
            assert im.size == (w, h), im.size
            source = np.array(im.convert("RGB"))
        print("  rows and columns mended at the edges (top, bottom, left, right):", mend_edges(source))
        a, b = spec["radii"]
        # The planetographic latitude of each output row's edge: tan(phi_g) = (a/b)^2 tan(phi_c).
        phi_c = np.radians(np.linspace(90, -90, HEIGHT + 1))
        phi_g = np.degrees(np.arctan2(a ** 2 * np.sin(phi_c), b ** 2 * np.cos(phi_c)))
        print(f"  planetographic minus planetocentric latitude: largest {np.max(np.abs(phi_g - np.degrees(phi_c))):.2f} deg")
        rows = (90 - phi_g) / 180 * h
        rows[0], rows[-1] = 0, h
        wide = np.empty((h, WIDTH, 3), dtype=np.float32)
        for r in range(0, h, 512):
            wide[r:r + 512] = box_resample_axis(source[r:r + 512], np.linspace(0, w, WIDTH + 1), axis=1)
        out = np.empty((HEIGHT, WIDTH, 3), dtype=np.float32)
        for c in range(0, WIDTH, 512):
            out[:, c:c + 512] = box_resample_axis(wide[:, c:c + 512], rows, axis=0)
        # The columns run from 0 to 360 degrees east, plus the turn. Move -180 to the left.
        out = np.roll(out, WIDTH // 2 + round(spec["turn"] / 360 * WIDTH), axis=1)
        save_jpeg(out, spec["out"], SATURN_MOONS_QUALITY)


def prepare_worlds():
    for name, spec in WORLDS.items():
        print(f"== {name}")
        path = download(spec["tif"], CACHE / name.lower() / spec["tif"].rsplit("/", 1)[1])
        print(f"  source sha256 {sha256(path)}")
        out = resample_global_geotiff(path, spec["radius"], spec["lon0"], spec["size"])
        rgb = np.repeat(out, 3, axis=2)
        area = np.cos(np.radians(90 - (np.arange(HEIGHT) + 0.5) * 180 / HEIGHT))
        black = (rgb.max(axis=2) <= 8).mean(axis=1)
        print(f"  black: {100 * (black * area).sum() / area.sum():.2f}% of the globe, all of it at latitudes {[round(90 - (r + 0.5) * 180 / HEIGHT, 1) for r in np.flatnonzero(black > 0.5)[[0, -1]]] if (black > 0.5).any() else 'nowhere'}")
        save_jpeg(rgb, spec["out"], spec["quality"], gray=True)


def close_holes(valid, deg, pitch):
    """The mask with holes up to twice `deg` degrees wide filled in: grown by `deg`, then shrunk again."""
    grown = ~erode_mask(~valid, deg, pitch)
    return erode_mask(grown, deg, pitch)


def mend_seam(rgb, lon0):
    """The source's first and last columns meet at lon0 + 180, and some files have a dark line there. If the output columns beside that meridian are
    clearly darker than the ones next to them, they are drawn anew between those."""
    at = int(((lon0 + 180) % 360 + 180) % 360 / 360 * WIDTH)
    column = lambda k: luminance(rgb[:, (at + k) % WIDTH]).mean()
    level = (column(-4) + column(3)) / 2
    bad = [k for k in range(-3, 3) if column(k) < 0.93 * level]
    if bad:
        a, b = bad[0] - 1, bad[-1] + 1
        for k in bad:
            t = (k - a) / (b - a)
            rgb[:, (at + k) % WIDTH] = rgb[:, (at + a) % WIDTH] * (1 - t) + rgb[:, (at + b) % WIDTH] * t
        print(f"  mended {len(bad)} dark columns at the file's edge, east longitude {(lon0 + 180) % 360:g}")


def sharpen_triton(full, spec):
    """Triton: the sharp picture of the side that Voyager 2 passed (USGS's orthographic mosaic, as seen from above 18 N, 15 E), over the full map,
    which is blurred elsewhere and has noisy colors. The full map keeps its light and dark, scaled to the sharp picture where both exist, and gets
    that picture's average color. Where neither has a picture (the north, in the dark in 1989) there is one plain color."""
    import rasterio
    path = download(spec["sharp"], CACHE / "moons" / spec["sharp"].rsplit("/", 1)[1])
    print(f"  sharp side: sha256 {sha256(path)}")
    with rasterio.open(path) as ds:
        t, params = ds.transform, ds.crs.to_dict()
        assert params["proj"] == "ortho" and (params["lat_0"], params["lon_0"], params["R"]) == (18, 15, spec["radius"]), params
        assert t.a == 600 and t.e == -600 and t.b == 0 and t.d == 0
        sharp = np.moveaxis(ds.read(), 0, -1).astype(np.float32)
    lat = np.radians(90 - (np.arange(HEIGHT) + 0.5) * 180 / HEIGHT)[:, None]
    dlon = np.radians(-180 + (np.arange(WIDTH) + 0.5) * 360 / WIDTH - 15)[None, :]
    lat0 = math.radians(18)
    up = np.sin(lat0) * np.sin(lat) + np.cos(lat0) * np.cos(lat) * np.cos(dlon)  # 1 at the middle of the picture, 0 at the moon's edge
    column = (spec["radius"] * np.cos(lat) * np.sin(dlon) - t.c) / 600 - 0.5
    row = (t.f - spec["radius"] * (np.cos(lat0) * np.sin(lat) - np.sin(lat0) * np.cos(lat) * np.cos(dlon))) / 600 - 0.5
    h, w = sharp.shape[:2]
    inside = (up > 0.02) & (column > 1) & (column < w - 3) & (row > 1) & (row < h - 3)
    # 3 x 3 average: the output has 2 km per pixel, the source 0.6.
    padded = np.pad(sharp, ((1, 1), (1, 1), (0, 0)), mode="edge")
    soft = sum(padded[1 + dy:1 + dy + h, 1 + dx:1 + dx + w] for dy in (-1, 0, 1) for dx in (-1, 0, 1)) / 9
    c0, r0 = np.clip(column.astype(int), 0, w - 2), np.clip(row.astype(int), 0, h - 2)
    fc, fr = (column - c0)[..., None], (row - r0)[..., None]
    over = (soft[r0, c0] * (1 - fc) + soft[r0, c0 + 1] * fc) * (1 - fr) + (soft[r0 + 1, c0] * (1 - fc) + soft[r0 + 1, c0 + 1] * fc) * fr
    pitch = 360 / WIDTH
    # Deep shadows inside the picture are as black as the space around it: holes up to 4 degrees wide are closed.
    good = inside & close_holes(over.max(axis=2) > 6, 2, pitch)
    weight = np.mean([erode_mask(good, d, pitch) for d in np.arange(0.5, 5.01, 0.5)], axis=0) * smooth_step((up - 0.05) / 0.25)

    has_full = full.max(axis=2) > 8
    both = (weight > 0.9) & has_full
    light = luminance(full)
    gain = luminance(over)[both].mean() / light[both].mean()
    color = over[both].mean(axis=0) / luminance(over)[both].mean()
    base = np.where(has_full, light * gain, 0)[..., None] * color
    print(f"  the full map's light is scaled by {gain:.2f}; its color becomes {np.round(color, 3)} of its light; sharp picture on "
          f"{100 * (weight * np.cos(lat)).sum() / (np.cos(lat) * WIDTH).sum():.0f}% of the globe")
    out = np.where((weight > 0)[..., None], over * weight[..., None] + np.where(has_full[..., None], base, over) * (1 - weight)[..., None], base)

    # The far north, which nobody has pictured from close by, gets one plain color: the map's average from the equator to 20 N. Its edge is soft over 3 degrees.
    some = has_full | (weight > 0)
    tropic = some & (lat > 0) & (lat < math.radians(20))
    plain = np.round(weighted_mean(out, tropic * np.cos(lat)))
    soft = np.mean([erode_mask(some, d, pitch) for d in np.arange(0.5, 3.01, 0.5)], axis=0)[..., None]
    print(f"  the far north: plain color {plain} on {100 * ((1 - some) * np.cos(lat)).sum() / (np.cos(lat) * WIDTH).sum():.0f}% of the globe")
    assert tuple(plain) == TRITON_PLAIN, "GlobeCatalog.cs has this color too (PlainColor): change both"
    return out * soft + plain * (1 - soft)


def interp_axis(a, pos, axis, wrap):
    """Linear interpolation of array a along `axis` at fractional index positions `pos` (sample k is at index k). With wrap the
    axis is periodic with period a.shape[axis]; otherwise positions are clamped to the ends."""
    n = a.shape[axis]
    pos = np.asarray(pos, dtype=np.float64)
    i0 = np.floor(pos).astype(int)
    t = pos - i0
    if wrap:
        i0, i1 = i0 % n, (i0 + 1) % n
    else:
        i0 = np.clip(i0, 0, n - 1)
        i1 = np.clip(i0 + 1, 0, n - 1)
        t = np.where(pos < 0, 0.0, np.where(pos > n - 1, 0.0, t))
    shape = [1] * a.ndim
    shape[axis] = -1
    t = t.reshape(shape)
    return np.take(a, i0, axis=axis) * (1 - t) + np.take(a, i1, axis=axis) * t


def erode_mask(valid, deg, pitch):
    """Valid pixels at least `deg` degrees (Chebyshev distance on the map) from any invalid pixel; longitude wraps, and the top and
    bottom rows (the poles) do not count as edges."""
    out = valid.copy()
    for _ in range(int(round(deg / pitch))):
        p = np.pad(out, ((1, 1), (0, 0)), constant_values=True)
        grown = p[:-2] & p[1:-1] & p[2:]
        out = grown & np.roll(grown, 1, axis=1) & np.roll(grown, -1, axis=1)
    return out


def read_if_factors(readme_text, filters):
    """I/F scale factors per filter from the README's table (rows like 'F631N<TAB>0.80<TAB>.00378'): FITS value * factor = I/F."""
    out = {}
    for f in filters:
        for line in readme_text.splitlines():
            parts = line.split()
            if parts and parts[0].lower() == f.lower() and len(parts) >= 3:
                out[f] = float(parts[2])
                break
        else:
            raise SystemExit(f"README has no I/F factor row for {f}")
    return out


def opal_to_app_frame(rgb, spec, roll_deg=0.0, valid=None):
    """OPAL map (north up, planetographic latitude, column angle x = east longitude, left edge 0) -> the app's 4096x2048
    (planetocentric latitude, left edge -180, east-positive). roll_deg is added to every longitude (Neptune: from its own
    System III to the IAU 2015 frame the app uses)."""
    h, w = rgb.shape[:2]
    pitch, nodes = spec["pitch"], spec["nodes"]
    a_eq, b_pol = spec["radii"]
    if nodes:
        assert (w, h) == (round(360 / pitch) + 1, round(180 / pitch) + 1), (w, h)
        rgb = rgb[:, :-1]  # the 360-degree column repeats the 0-degree one
    else:
        assert (w, h) == (round(360 / pitch), round(180 / pitch)), (w, h)
    off = 0.0 if nodes else 0.5  # sample k is at k*pitch (nodes) or (k+0.5)*pitch (cell centers)
    lon = -180.0 + (np.arange(WIDTH) + 0.5) * 360.0 / WIDTH
    col = ((lon - roll_deg) % 360.0) / pitch - off
    phi_c = np.radians(90.0 - (np.arange(HEIGHT) + 0.5) * 180.0 / HEIGHT)
    phi_g = np.degrees(np.arctan2(a_eq ** 2 * np.sin(phi_c), b_pol ** 2 * np.cos(phi_c)))  # tan(phi_g) = (a/b)^2 tan(phi_c)
    print(f"  planetographic minus planetocentric latitude: largest {np.max(np.abs(phi_g - np.degrees(phi_c))):.3f} deg")
    row = (90.0 - phi_g) / pitch - off
    rgb = np.asarray(rgb, dtype=np.float64)
    if valid is None:
        out = interp_axis(rgb, col, axis=1, wrap=True)
        return interp_axis(out, row, axis=0, wrap=False)
    # Masked: interpolate color weighted by the mask and the mask itself, so no dark halo; keep where over half is valid.
    valid = valid[:, :-1] if nodes else valid
    m = valid.astype(np.float64)
    num = interp_axis(interp_axis(rgb * m[..., None], col, axis=1, wrap=True), row, axis=0, wrap=False)
    den = interp_axis(interp_axis(m, col, axis=1, wrap=True), row, axis=0, wrap=False)[..., None]
    return np.where(den >= 0.5, num / np.maximum(den, 1e-9), 0.0)


def neptune_roll(fits_path):
    """Longitude roll from Neptune's own System III (IAU 2009 / pck00010.tpc: W = 253.18 + 536.3128492 d - 0.48 sin N, which the OPAL
    map uses, see verify_opal_longitude.py) to the IAU 2015 model AstroCore uses (W = 249.978 + 541.1397757 d - 0.48 sin N), at
    the middle of the mosaic's observations and the time the light left Neptune (light time about 4 hours). A feature at east
    longitude E in the first is at E + roll in the second at that moment. The two differ by 4.83 deg/day, so the 14 hours of the
    mosaic span about 2.8 deg: that spread is the error of the roll."""
    sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves this folder off the path
    from astropy.io import fits
    from astropy.time import Time
    from opal_geometry import neptune_roll_deg
    h = fits.getheader(fits_path)
    t0, t1 = Time(h["DATE-OBS"]), Time(h["EXPEND"], format="mjd", scale="utc")
    ends = [neptune_roll_deg(t.utc.isot) for t in (t0, t1)]
    roll = neptune_roll_deg((t0 + (t1 - t0) / 2).utc.isot)
    print(f"  Neptune frame roll (2009 System III -> IAU 2015): {roll:.2f} deg at the mosaic's middle ({ends[0]:.2f} at the first "
          f"observation, {ends[1]:.2f} at the last)")
    return roll


def smooth_step(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def trust(emission, valid, full=62.0, none=75.0):
    """How much a mosaic counts in each pixel: fully up to an emission angle of `full` degrees, not at all from `none`."""
    return np.where(valid, smooth_step((none - emission) / (none - full)), 0.0)


def weighted_mean(values, weights):
    return (values * weights[..., None]).sum(axis=(0, 1)) / weights.sum()


def read_older(body, spec):
    """The older mosaic of spec["older"]: (I/F as R, G, B, where every filter has data, emission angle, sub-Earth latitude)."""
    from astropy.io import fits as pyfits
    sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves this folder off the path
    from opal_geometry import emission_angle_deg, visit_geometry
    old, cdir = spec["older"], CACHE / "opal"
    base = OPAL_MAST + old["dir"]
    name = f"hlsp_opal_hst_wfc3-uvis_{old['stem']}_all_{old['readme']}_readme.txt"
    readme = download(base + name, cdir / name)
    text = readme.read_text(encoding="utf-8", errors="replace")
    for quote in old["readme_quotes"]:
        assert quote in text, f"README no longer says: {quote}"
    factors, chans = read_if_factors(text, spec["rgb"]), []
    for f in spec["rgb"]:
        name = f"hlsp_opal_hst_wfc3-uvis_{old['stem']}{OPAL_ROTATION}_{f}_v1_globalmap.fits"
        path = download(base + name, cdir / name)
        print(f"  {name} sha256 {sha256(path)}")
        chans.append(pyfits.getdata(path).astype(np.float64) * factors[f])
    has_data = np.all([np.isfinite(c) & (c > 0) for c in chans], axis=0)
    h, w = has_data.shape
    east, b = visit_geometry(body, path)
    emission = emission_angle_deg(h, w, spec["nodes"], east, b)
    if spec["nodes"]:
        emission = np.concatenate([emission, emission[:, :1]], axis=1)  # the repeated 360-degree column
    return np.stack([np.where(has_data, c, 0.0) for c in chans], axis=2), has_data, emission, b


def complete_saturn(rgb, valid, emission, gain, spec):
    """Saturn without black areas. The 2026 mosaic counts wherever it has a good picture. Where the rings hid it (about 1 to 15 N), where
    it was near the limb or out of view (the far north), Hubble's 2022 mosaic shows through (the same filters; Earth was 15 deg north of the rings).
    At each latitude 2022 is scaled, color by color, to 2026; where 2026 has nothing the scale is interpolated between the latitudes on both sides,
    and north of 60 N it is the average of 45 to 60 N. The last 3 degrees around the south pole get the average color just beside them."""
    older, has_data, older_emission, b = read_older("saturn", spec)
    older = older * gain
    h, w = has_data.shape
    latitude = 90.0 - (np.arange(h) + 0.5) * spec["pitch"]
    older_ok = erode_mask(has_data, 2.0, spec["pitch"]) & (older_emission <= 80)  # 2 degrees: its edge at 5 S is the rings, not the limb
    # 1 well inside the 2026 picture, 0 outside it, over 2 degrees; in the north also by the emission angle.
    steps = [valid]
    for _ in range(5):
        steps.append(erode_mask(steps[-1], 0.4, spec["pitch"]))
    weight = smooth_step(np.mean(steps, axis=0))
    weight = np.where(latitude[:, None] > 30, np.minimum(weight, trust(emission, valid)), weight)
    south = latitude < -60
    weight[south] = valid[south]

    both = valid & older_ok
    rows = np.flatnonzero((both.mean(axis=1) > 0.6) & (latitude < 60))
    ratio = np.stack([(np.where(both[rows], rgb[rows, :, c], 0)).sum(1) / np.where(both[rows], older[rows, :, c], 0).sum(1) for c in range(3)], axis=1)
    top = (latitude[rows] > 45)
    scale = np.stack([np.interp(-latitude, np.concatenate([[-61.0], -latitude[rows]]), np.concatenate([[ratio[top, c].mean()], ratio[:, c]])) for c in range(3)], axis=1)
    kernel = np.hanning(2 * round(1.5 / spec["pitch"]) + 1)
    pad = len(kernel) // 2
    scale = np.stack([np.convolve(np.pad(scale[:, c], pad, mode="edge"), kernel / kernel.sum(), "valid") for c in range(3)], axis=1)
    show = lambda lat: np.round(scale[np.argmin(np.abs(latitude - lat))], 3)
    print(f"  2022: sub-Earth latitude {b:.1f} deg; scaled (R, G, B) at 80 N {show(80)}, 50 N {show(50)}, 17 N {show(17)}, 8 N {show(8)}, 0 {show(0)}")
    older = older * scale[:, None, :]
    # Where two visits of 2022 hardly meet, both saw the planet near its edge, which leaves a dark patch. There the average of the latitude is used.
    beside = older_emission - older_emission.min(axis=1, keepdims=True)
    good = older_ok * smooth_step((38 - beside) / 16)
    average = (older * good[..., None]).sum(axis=1) / np.maximum(good.sum(axis=1), 1e-9)[:, None]
    older = older * good[..., None] + average[:, None, :] * (1 - good)[..., None]
    print(f"  average of the latitude instead of 2022's picture: {((1 - good) * (1 - weight) * older_ok).mean() * 100:.1f}% of the map's pixels")
    cap = (latitude < -85.5)
    plain = weighted_mean(rgb[cap], valid[cap].astype(float))
    need = weight < 1
    print(f"  from 2022: {((1 - weight) * older_ok).mean() * 100:.1f}% of the map's pixels; plain color: {(need & ~older_ok).mean() * 100:.2f}%, "
          f"between {latitude[(need & ~older_ok).any(axis=1)].max():.1f} and {latitude[(need & ~older_ok).any(axis=1)].min():.1f} deg")
    assert older_ok[(latitude > -60)][need[latitude > -60]].all(), "the 2022 mosaic has a gap where it is needed"
    under = np.where(older_ok[..., None], older, plain)
    return rgb * weight[..., None] + under * (1 - weight)[..., None]


def complete_uranus(rgb, weight, gain, spec):
    """Uranus without black areas. North of 13 N the 2026 mosaic; it fades into Hubble's 2015 mosaic (the same filters) toward the equator; that
    fades between 20 S and 32 S into Voyager 2's average color at each latitude (voyager_uranus.csv, 1986), down to the south pole.

    The three are up to 40 years apart and Uranus changes, so each older source is scaled, color by color, to the newer one where they overlap:
    2015 to 2026 over the latitudes 8 to 25 N, Voyager to the scaled 2015 over 38 to 22 S. So only the differences between latitudes
    are the older source's own. Voyager's filters are other ones (orange, green, blue, about 590, 560 and 480 nm, for 657, 547 and 467 nm)."""
    older, has_data, emission, b = read_older("uranus", spec)
    older = older * gain
    h, w = has_data.shape
    assert has_data.shape == weight.shape
    latitude = (90.0 - np.arange(h) * spec["pitch"])[:, None]
    older_ok = erode_mask(has_data, MASK_DEG, spec["pitch"])
    both = weight * trust(emission, older_ok) * ((latitude >= 8) & (latitude <= 25))
    scale = weighted_mean(rgb, both) / weighted_mean(older, both)
    older *= scale
    print(f"  2015: sub-Earth latitude {b:.1f} deg; scaled to 2026 by {np.round(scale, 3)} (R, G, B) over 8 to 25 N")

    table = np.loadtxt(Path(__file__).resolve().parent / "voyager_uranus.csv", delimiter=",", skiprows=2)
    voyager = np.stack([np.interp(latitude[:, 0], table[:, 0], table[:, c]) for c in (1, 2, 3)], axis=1)[:, None, :]
    voyager = np.broadcast_to(voyager, older.shape)
    both = trust(emission, older_ok) * ((latitude >= -38) & (latitude <= -22))
    ratio = (np.where(older_ok[..., None], older, 0) * both[..., None]).sum(axis=1) / np.maximum((voyager * both[..., None]).sum(axis=1), 1e-9)
    rows = (latitude[:, 0] >= -32) & (latitude[:, 0] <= -22)
    scale = weighted_mean(older, both) / weighted_mean(voyager, both)
    print(f"  Voyager: scaled to that by {np.round(scale / gain, 3)} (I/F to I/F) over 38 to 22 S; row by row it would be within "
          f"{np.round(np.abs(ratio[rows] / scale - 1).max(axis=0) * 100, 1)}% of that")
    south = smooth_step((-20.0 - latitude) / 12.0)
    lower = older * (1 - south)[..., None] + voyager * scale * south[..., None]
    assert older_ok[(latitude[:, 0] > -32) & (latitude[:, 0] < 15)].all(), "the 2015 mosaic has a gap where it is needed"
    return rgb * weight[..., None] + lower * (1 - weight)[..., None]


def complete_neptune(rgb, weight, spec):
    """Neptune without black areas: the far north, of which there is no good picture, gets one plain color, the mosaic's average from 20 to 35 N."""
    latitude = (90.0 - np.arange(rgb.shape[0]) * spec["pitch"])[:, None]
    plain = weighted_mean(rgb, weight * ((latitude >= 20) & (latitude <= 35)))
    north = latitude[:, 0] > 0
    half = 90.0 - (weight[north] < 0.5).sum(axis=0) * spec["pitch"]
    print(f"  far north: plain color {np.round(plain, 1)}; more than half plain north of {half.min():.1f} to {half.max():.1f} N, on average {half.mean():.1f}")
    return rgb * weight[..., None] + plain * (1 - weight)[..., None]


def prepare_opal(verify):
    for name, spec in OPAL.items():
        print(f"== {name}")
        base = OPAL_MAST + spec["dir"]
        cdir = CACHE / "opal"
        readme_name = f"hlsp_opal_hst_wfc3-uvis_{spec['stem']}_all_v1_readme.txt"
        readme = download(base + readme_name, cdir / readme_name)
        text = readme.read_text(encoding="utf-8", errors="replace")
        for quote in spec["readme_quotes"]:
            assert quote in text, f"README no longer says: {quote}"
        print(f"  README (sha256 {sha256(readme)}) confirms: " + "; ".join(spec["readme_quotes"][:3]))
        tif_name = f"hlsp_opal_hst_wfc3-uvis_{spec['stem']}{OPAL_ROTATION}_{spec['filters']}_v1_globalmap.tif"
        tif = download(base + tif_name, cdir / tif_name)
        tif_b = tif_name.replace(f"{spec['stem']}{OPAL_ROTATION}_", f"{spec['stem']}b_")  # rotation B: only used by verify_opal_longitude.py
        download(base + tif_b, cdir / tif_b)
        print(f"  source sha256 {sha256(tif)}")
        if spec.get("fits"):  # one filter's FITS (about 1 to 6 MB): its header has the visit times, used by verify_opal_longitude.py
            fits_name = f"hlsp_opal_hst_wfc3-uvis_{spec['stem']}{OPAL_ROTATION}_{spec['fits']}_v1_globalmap.fits"
            download(base + fits_name, cdir / fits_name)
        with Image.open(tif) as im:
            assert im.mode == "RGB" and im.size == spec["size"], (im.mode, im.size)
            preview = np.asarray(im, dtype=np.float64)
        black = float((preview.max(axis=2) == 0).mean())
        print(f"  OPAL's own color preview {spec['size'][0]}x{spec['size'][1]}: mean R,G,B over its mapped pixels "
              f"{np.round(preview[preview.max(axis=2) > 8].mean(axis=0), 1)}; pixels 0 in every band: {black * 100:.2f}%")
        if spec.get("rgb"):
            # OPAL's preview stretches each filter on its own ("arbitrarily scaled"), which makes Neptune teal and Saturn gray-green
            # (every year's preview does). Build the color from the products' FITS mosaics instead: FITS value x the README's I/F
            # factor = I/F (reflectivity) per filter, red, green and blue as the README assigns them, ONE common gain for the three
            # channels (so colors keep the filters' true ratios), no gamma, no contrast enhancement.
            from astropy.io import fits as pyfits
            factors = read_if_factors(text, spec["rgb"])
            chans = []
            for f in spec["rgb"]:
                fname = f"hlsp_opal_hst_wfc3-uvis_{spec['stem']}{OPAL_ROTATION}_{f}_v1_globalmap.fits"
                chans.append(pyfits.getdata(download(base + fname, cdir / fname)).astype(np.float64) * factors[f])
            raw_valid = np.all([np.isfinite(c) & (c > 0) for c in chans], axis=0)
            assert raw_valid.shape == preview.shape[:2]
            cube = np.stack([np.where(raw_valid, c, 0.0) for c in chans], axis=2)
            gain = 255.0 / np.percentile(cube[raw_valid].max(axis=1), 99.5)
            rgb = cube * gain
            print(f"  FITS composite {', '.join(spec['rgb'])} as R,G,B, I/F factors {factors}, one gain {gain:.1f} (99.5th percentile "
                  f"of the brightest channel -> 255); mean R,G,B over mapped pixels {np.round(rgb[raw_valid].mean(axis=0), 1)}")
            lum_f, lum_p = luminance(rgb)[raw_valid], luminance(preview)[raw_valid]
            print(f"  orientation check: correlation of the FITS composite with OPAL's preview luminance {np.corrcoef(lum_f, lum_p)[0, 1]:.3f}")
        else:
            rgb = preview
            raw_valid = np.all(preview > 0, axis=2)
        pitch = spec["pitch"]
        valid = erode_mask(raw_valid, MASK_DEG, pitch)
        if spec.get("max_emission"):
            sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves this folder off the path
            from opal_geometry import emission_angle_deg, visit_geometry
            fits_path = cdir / f"hlsp_opal_hst_wfc3-uvis_{spec['stem']}{OPAL_ROTATION}_{spec['fits']}_v1_globalmap.fits"
            east, b_deg = visit_geometry(name.lower(), fits_path, neptune_2009=bool(spec.get("system_2009")))
            h_, w_ = raw_valid.shape
            emission = emission_angle_deg(h_, w_, spec["nodes"], east, b_deg)
            if spec["nodes"]:
                emission = np.concatenate([emission, emission[:, :1]], axis=1)  # the repeated 360-degree column
            valid &= emission <= spec["max_emission"]
        print(f"  edge mask: pixels with data in every channel {raw_valid.mean() * 100:.2f}% of the map; kept {valid.mean() * 100:.2f}% "
              f"(at least {MASK_DEG:g} deg from a pixel without data in some channel"
              + (f", and emission angle at most {spec['max_emission']:g} deg" if spec.get("max_emission") else "") + ")")
        if name == "Saturn":
            rgb, valid = complete_saturn(rgb, valid, emission, gain, spec), None
        elif name == "Uranus":
            rgb, valid = complete_uranus(rgb, trust(emission, valid), gain, spec), None
        elif name == "Neptune":
            rgb, valid = complete_neptune(rgb, trust(emission, valid), spec), None
        roll = 0.0
        if spec.get("system_2009"):
            roll = neptune_roll(cdir / f"hlsp_opal_hst_wfc3-uvis_{spec['stem']}{OPAL_ROTATION}_{spec['fits']}_v1_globalmap.fits")
        out = opal_to_app_frame(rgb, spec, roll, valid)
        if name == "Jupiter":
            sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves this folder off the path
            from jupiter_poles import fill
            out = fill(out, download, CACHE, sha256)
        zero = float((out.max(axis=2) < 1).mean())
        print(f"  output pixels below 1 in every band: {zero * 100:.2f}%")
        save_jpeg(out, spec["out"])


def main():
    args = sys.argv[1:]
    verify = "--no-verify" not in args
    which = next((a for a in args if a in ("stage1", "stage2", "moons", "small", "worlds", "opal", "all")), "all")
    if which in ("stage1", "all"):
        prepare_earth(verify)
        prepare_moon()
        prepare_mars(verify)
    if which in ("stage2", "all"):
        prepare_stage2(verify)
    if which in ("moons", "all"):
        prepare_moons(MOONS)
    if which in ("small", "all"):  # one or more names after it make only those
        names = {a.lower() for a in args if a.lower() in {n.lower() for n in SATURN_MOONS | CHARON}}
        prepare_saturn_moons(names)
        if not names or "charon" in names:
            prepare_moons(CHARON)
    if which in ("worlds", "all"):
        prepare_worlds()
    if which in ("stage2", "opal", "all"):
        prepare_opal(verify)
    return 0


if __name__ == "__main__":
    sys.exit(main())
