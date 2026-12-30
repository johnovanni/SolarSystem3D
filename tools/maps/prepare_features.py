"""Prepare the feature-name tables for the Earth, Moon, Mars, Mercury, Venus, Pluto, Io, Europa, Ganymede, Callisto, Titan, Triton, Mimas, Enceladus, Tethys, Dione, Rhea, Iapetus and Charon globes, and for Vesta and Ceres.

Output: src/SolarSystem3D.Core/Data/Embedded/Features/<body>.tsv, UTF-8, tab-separated, header
    name  lat  lon_east  diameter_km  type  key
with planetocentric latitude, east longitude in (-180, 180], and key 1 or 0. Rows are ordered key first, then
larger diameter first.

- Moon and Mars: USGS Gazetteer of Planetary Nomenclature, per-body shapefile of feature centre points (public
  domain). Only features with approval "Adopted by IAU". The 30 largest by diameter, plus the key features.
  Coordinates: the Gazetteer's IAU system for each body. Moon: east longitude (the file uses 0..360), and the Moon
  is a sphere, so planetocentric = planetographic latitude. Mars (MDIM 2.1 network): planetocentric latitude,
  east longitude 0..360. Longitudes are wrapped to (-180, 180].
  Apollo landing sites: Apollo 11 is the Gazetteer's "Statio Tranquillitatis"; the Gazetteer has no names for the
  other landing sites, so Apollo 12, 14, 15, 16 and 17 use NASA NSSDCA's "Apollo Landing Site Coordinates" (from LRO
  images, Wagner et al. 2017). Apollo 13 did not land.
- Mercury, Venus, Pluto: the same Gazetteer files and selection. The shapefiles hold east longitude 0..360 and
  planetocentric latitude (GIS Downloads page: "The images and KML files are in east longitude, planetocentric
  latitude"; the Gazetteer treats these bodies as spheres, so planetographic = planetocentric). The Target Coordinate
  Systems page lists Mercury as "Planetographic, +West" in the database itself; the shapefile values are east (Caloris
  Planitia 161.98, Rachmaninoff 57.37, matching MESSENGER's east-positive maps), so no flip is applied. Cthulhu Macula is
  an informal New Horizons name and not in the Gazetteer; its adopted counterpart is Belton Regio (key).
- Earth: the 7 continents and 5 oceans (key 1). Natural Earth 1:110m (v5.1.2, public domain) has no label points
  for these, so each label point is computed from Natural Earth's 1:110m region and marine polygons: the point
  inside the polygons farthest from their edge (on a 0.5 deg grid, great-circle distance). Its WGS 84 geodetic
  latitude is converted to geocentric. diameter_km = diameter of a circle of the polygons' area (sphere R 6371 km);
  it is an approximate extent, used only for ordering.

Run with the venv in tools/maps/.cache/venv:  python -I tools/maps/prepare_features.py [names of moons or small worlds, for only those]
"""
import math
import sys
from pathlib import Path

import numpy as np
import shapefile

sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves the script's folder off sys.path
from prepare_maps import CACHE, ROOT, WGS84_F, download  # noqa: E402

OUT_DIR = ROOT / "src" / "SolarSystem3D.Core" / "Data" / "Embedded" / "Features"
HEADER = ["name", "lat", "lon_east", "diameter_km", "type", "key"]
LARGEST = 30
ADOPTED = "Adopted by IAU"

GAZETTEER_URL = "https://asc-planetarynames-data.s3.us-west-2.amazonaws.com/{0}_nomenclature_center_pts.zip"

MOON_KEYS = ["Mare Tranquillitatis", "Mare Imbrium", "Tycho", "Copernicus", "Mare Crisium", "Oceanus Procellarum"]
MARS_KEYS = ["Olympus Mons", "Valles Marineris", "Hellas Planitia", "Tharsis Montes", "Syrtis Major Planum",
             "Utopia Planitia", "Gale", "Jezero"]
MERCURY_KEYS = ["Caloris Planitia", "Rachmaninoff", "Rembrandt", "Beethoven"]
VENUS_KEYS = ["Maxwell Montes", "Ishtar Terra", "Aphrodite Terra", "Beta Regio", "Lakshmi Planum"]
PLUTO_KEYS = ["Sputnik Planitia", "Tombaugh Regio", "Wright Mons", "Belton Regio"]  # Cthulhu Macula: see the docstring
MOON_OF_PLANET_KEYS = {
    "io": ["Loki Patera", "Pele", "Prometheus", "Tvashtar Paterae", "Ra Patera", "Marduk Fluctus"],
    "europa": ["Pwyll", "Conamara Chaos", "Argadnel Regio", "Minos Linea", "Tyre"],
    "ganymede": ["Galileo Regio", "Osiris", "Marius Regio", "Uruk Sulcus", "Tros"],
    "callisto": ["Valhalla", "Asgard", "Adlinda", "Burr"],
    "titan": ["Xanadu", "Shangri-La", "Kraken Mare", "Ligeia Mare", "Adiri"],
    "triton": ["Bubembe Regio", "Cipango Planum", "Slidr Sulci", "Leviathan Patera", "Mazomba"],
    "mimas": ["Herschel", "Arthur", "Ossa Chasma", "Pangea Chasma"],
    "enceladus": ["Samarkand Sulci", "Baghdad Sulcus", "Cairo Sulcus", "Damascus Sulcus", "Alexandria Sulcus", "Ali Baba", "Sarandib Planitia"],
    "tethys": ["Odysseus", "Ithaca Chasma", "Penelope", "Melanthius"],
    "dione": ["Evander", "Aeneas", "Padua Chasmata", "Palatine Chasmata", "Janiculum Dorsa"],
    "rhea": ["Tirawa", "Mamaldi", "Inktomi", "Avaiki Chasmata", "Yamsi Chasmata"],
    "iapetus": ["Cassini Regio", "Roncevaux Terra", "Saragossa Terra", "Turgis", "Engelier", "Toledo Montes"],
    "charon": ["Neverland Regio", "Argo Chasma", "Caleuche Chasma", "Dorothy", "Kubrick Mons"],
}
# Vesta has had two zeros of longitude. The Gazetteer has the IAU's ("Claudia Double Prime", east longitude), as the app's map and shape have.
WORLD_KEYS = {
    "vesta": ["Rheasilvia", "Veneneia", "Marcia", "Claudia", "Divalia Fossae"],
    "ceres": ["Occator", "Ahuna Mons", "Kerwan", "Haulani", "Dantu", "Cerealia Facula"],
}
APOLLO_11_GAZETTEER = "Statio Tranquillitatis"
# NASA NSSDCA, "Apollo Landing Site Coordinates" (last updated 06 March 2017), lunar module positions from LRO
# images (Wagner et al., Icarus 283, 92-103, 2017): degrees N latitude, degrees E longitude.
APOLLO_NASA = [
    ("Apollo 12 landing site", -3.0128, -23.4219),
    ("Apollo 14 landing site", -3.64589, -17.47194),
    ("Apollo 15 landing site", 26.13239, 3.63330),
    ("Apollo 16 landing site", -8.9734, 15.5011),
    ("Apollo 17 landing site", 20.1911, 30.7723),
]

NE_URL = "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/v5.1.2/geojson/{0}.geojson"
EARTH_FEATURES = [  # (display name, type, Natural Earth file, Natural Earth NAME values)
    ("Africa", "Continent", "ne_110m_geography_regions_polys", ["AFRICA"]),
    ("Antarctica", "Continent", "ne_110m_geography_regions_polys", ["ANTARCTICA"]),
    ("Asia", "Continent", "ne_110m_geography_regions_polys", ["ASIA"]),
    ("Australia", "Continent", "ne_110m_geography_regions_polys", ["AUSTRALIA"]),
    ("Europe", "Continent", "ne_110m_geography_regions_polys", ["EUROPE"]),
    ("North America", "Continent", "ne_110m_geography_regions_polys", ["NORTH AMERICA"]),
    ("South America", "Continent", "ne_110m_geography_regions_polys", ["SOUTH AMERICA"]),
    ("Pacific Ocean", "Ocean", "ne_110m_geography_marine_polys", ["North Pacific Ocean", "South Pacific Ocean"]),
    ("Atlantic Ocean", "Ocean", "ne_110m_geography_marine_polys", ["North Atlantic Ocean", "South Atlantic Ocean"]),
    ("Indian Ocean", "Ocean", "ne_110m_geography_marine_polys", ["INDIAN OCEAN"]),
    ("Southern Ocean", "Ocean", "ne_110m_geography_marine_polys", ["SOUTHERN OCEAN"]),
    ("Arctic Ocean", "Ocean", "ne_110m_geography_marine_polys", ["Arctic Ocean"]),
]
GRID_DEG = 0.5
EARTH_MEAN_RADIUS_KM = 6371.0


def wrap_lon(lon):
    """East longitude in (-180, 180]."""
    x = (lon + 180.0) % 360.0 - 180.0
    return 180.0 if x == -180.0 else x


def row(name, lat, lon, diameter, type_, key):
    assert "\t" not in name and "\n" not in name and "\t" not in type_, name
    assert -90.0 <= lat <= 90.0, (name, lat)
    lon = wrap_lon(lon)
    assert -180.0 < lon <= 180.0, (name, lon)
    return {"name": name, "lat": lat, "lon": lon, "diameter": max(0.0, diameter), "type": type_, "key": key}


def write_tsv(body, rows, required):
    rows = sorted(rows, key=lambda r: (-r["key"], -r["diameter"], r["name"]))
    names = [r["name"] for r in rows]
    assert len(names) == len(set(names)), "duplicate names"
    missing = [n for n in required if n not in names]
    assert not missing, f"{body}: missing key features {missing}"
    assert len(rows) >= 12, len(rows)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / f"{body}.tsv"
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\t".join(HEADER) + "\n")
        for r in rows:
            f.write(f"{r['name']}\t{r['lat']:.4f}\t{r['lon']:.4f}\t{r['diameter']:.2f}\t{r['type']}\t{r['key']}\n")
    print(f"  wrote {path.relative_to(ROOT)}: {len(rows)} rows, {sum(r['key'] for r in rows)} key")
    return rows


def gazetteer(body):
    path = download(GAZETTEER_URL.format(body), CACHE / "gazetteer" / f"{body}_nomenclature_center_pts.zip")
    reader = shapefile.Reader(str(path), encoding="utf-8")
    records = [rec.as_dict() for rec in reader.records()]
    approvals = sorted({r["approval"] for r in records})
    adopted = [r for r in records if r["approval"] == ADOPTED]
    print(f"  {len(records)} features, approvals {approvals}; {len(adopted)} adopted")
    for r in adopted:
        assert -180.0 <= r["center_lon"] <= 360.0 and -90.0 <= r["center_lat"] <= 90.0, r["name"]
    return adopted


def gazetteer_rows(adopted, keys):
    by_name = {}
    for r in adopted:
        by_name.setdefault(r["name"], []).append(r)
    chosen = {}
    for k in keys:
        assert len(by_name.get(k, [])) == 1, f"key feature {k!r}: {len(by_name.get(k, []))} matches"
        chosen[k] = 1
    for r in sorted(adopted, key=lambda r: -r["diameter"])[:LARGEST]:
        chosen.setdefault(r["name"], 0)
    rows = []
    for name, key in chosen.items():
        g = max(by_name[name], key=lambda r: r["diameter"])  # Dione's Eurotas Chasmata and Arpi Fossae are in the list in two pieces each
        rows.append(row(" ".join(name.split()), g["center_lat"], g["center_lon"], g["diameter"], g["type"], key))
    return rows


def prepare_moon():
    print("== Moon")
    adopted = gazetteer("MOON")
    rows = gazetteer_rows(adopted, MOON_KEYS + [APOLLO_11_GAZETTEER])
    for r in rows:
        if r["name"] == APOLLO_11_GAZETTEER:
            r["name"] = f"{APOLLO_11_GAZETTEER} (Apollo 11)"
    for name, lat, lon in APOLLO_NASA:
        rows.append(row(name, lat, lon, 0.0, "Landing site", 1))
    required = MOON_KEYS + [f"{APOLLO_11_GAZETTEER} (Apollo 11)"] + [a[0] for a in APOLLO_NASA]
    write_tsv("moon", rows, required)


def prepare_mars():
    print("== Mars")
    adopted = gazetteer("MARS")
    write_tsv("mars", gazetteer_rows(adopted, MARS_KEYS), MARS_KEYS)


def prepare_mercury():
    print("== Mercury")
    write_tsv("mercury", gazetteer_rows(gazetteer("MERCURY"), MERCURY_KEYS), MERCURY_KEYS)


def prepare_venus():
    print("== Venus")
    write_tsv("venus", gazetteer_rows(gazetteer("VENUS"), VENUS_KEYS), VENUS_KEYS)


def prepare_pluto():
    print("== Pluto")
    adopted = gazetteer("PLUTO")
    assert not [r for r in adopted if "thulhu" in r["name"]], "Cthulhu is now in the Gazetteer: add it to PLUTO_KEYS"
    write_tsv("pluto", gazetteer_rows(adopted, PLUTO_KEYS), PLUTO_KEYS)


def prepare_moons_of_planets(only=()):
    for body, keys in (MOON_OF_PLANET_KEYS | WORLD_KEYS).items():
        if only and body not in only:
            continue
        print(f"== {body.capitalize()}")
        write_tsv(body, gazetteer_rows(gazetteer(body.upper()), keys), keys)


def unit_vectors(lat_deg, lon_deg):
    lat, lon = np.radians(lat_deg), np.radians(lon_deg)
    return np.stack([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)], axis=-1)


def label_point(mask):
    """(lat, lon, area fraction of the sphere) of the cell centre inside mask farthest from any outside cell."""
    h, w = mask.shape
    lats = 90.0 - (np.arange(h) + 0.5) * GRID_DEG
    lons = -180.0 + (np.arange(w) + 0.5) * GRID_DEG
    lat_g, lon_g = np.meshgrid(lats, lons, indexing="ij")
    # Outside cells next to an inside cell (longitude wraps).
    near = np.zeros_like(mask)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        shifted = np.roll(mask, dx, axis=1)
        if dy:
            shifted = np.roll(shifted, dy, axis=0)
            shifted[0 if dy > 0 else -1, :] = False
        near |= shifted
    edge = near & ~mask
    inside_v = unit_vectors(lat_g[mask], lon_g[mask])
    edge_v = unit_vectors(lat_g[edge], lon_g[edge])
    best = np.empty(len(inside_v))
    for i in range(0, len(inside_v), 2000):
        best[i:i + 2000] = (inside_v[i:i + 2000] @ edge_v.T).max(axis=1)  # cos of nearest-edge distance
    k = int(np.argmin(best))
    cell_area = np.radians(GRID_DEG) * (np.sin(np.radians(lat_g + GRID_DEG / 2)) - np.sin(np.radians(lat_g - GRID_DEG / 2)))
    fraction = float(cell_area[mask].sum() / (4 * math.pi))
    return float(lat_g[mask][k]), float(lon_g[mask][k]), fraction, math.degrees(math.acos(min(1.0, best[k])))


def geocentric(lat_geodetic):
    return math.degrees(math.atan2((1 - WGS84_F) ** 2 * math.sin(math.radians(lat_geodetic)),
                                   math.cos(math.radians(lat_geodetic))))


def prepare_earth():
    print("== Earth")
    import json
    from rasterio import features
    from rasterio.transform import from_origin
    shape = (int(180 / GRID_DEG), int(360 / GRID_DEG))
    transform = from_origin(-180.0, 90.0, GRID_DEG, GRID_DEG)
    files = {}
    rows = []
    for name, type_, file, ne_names in EARTH_FEATURES:
        if file not in files:
            path = download(NE_URL.format(file), CACHE / "naturalearth" / f"{file}.geojson")
            with open(path, encoding="utf-8") as f:
                files[file] = json.load(f)["features"]
        wanted = {n.lower() for n in ne_names}
        geoms = [ft["geometry"] for ft in files[file]
                 if str(ft["properties"].get("NAME", ft["properties"].get("name"))).lower() in wanted]
        assert len(geoms) == len(ne_names), (name, len(geoms))
        mask = features.rasterize(((g, 1) for g in geoms), out_shape=shape, transform=transform,
                                  fill=0, dtype="uint8").astype(bool)
        lat, lon, fraction, depth = label_point(mask)
        area = fraction * 4 * math.pi * EARTH_MEAN_RADIUS_KM ** 2
        diameter = 2 * math.sqrt(area / math.pi)
        lat_c = geocentric(lat)
        print(f"  {name}: label point {lat:.2f}, {lon:.2f} (geodetic; {depth:.1f} deg from the edge) -> "
              f"geocentric {lat_c:.4f}; area {area / 1e6:.1f} million km2, diameter {diameter:.0f} km")
        rows.append(row(name, lat_c, lon, diameter, type_, 1))
    write_tsv("earth", rows, [f[0] for f in EARTH_FEATURES])


def main():
    if sys.argv[1:]:  # only these moons and small worlds
        prepare_moons_of_planets(sys.argv[1:])
        return 0
    prepare_earth()
    prepare_moon()
    prepare_mars()
    prepare_mercury()
    prepare_venus()
    prepare_pluto()
    prepare_moons_of_planets()
    return 0


if __name__ == "__main__":
    sys.exit(main())
