# Globe map and feature-name tools

These scripts make the globe maps in `src/SolarSystem3D.Desktop/Assets/Maps/` and the feature-name tables in
`src/SolarSystem3D.Core/Data/Embedded/Features/`. The app doesn't need them at run time. Sources, licenses,
conventions and conversion steps are recorded in `src/SolarSystem3D.Desktop/Assets/Maps/CREDITS.md`.

Map format: JPEG quality 85, 4096×2048, equirectangular, east-positive longitude, left edge −180°, top edge +90°,
planetocentric latitude (texture u = (lon + 180) / 360, v = (90 − lat) / 180).

## Setup

Python 3.13. Packages go into a venv in the git-ignored `tools/maps/.cache/`, never globally:

```
python -m venv tools/maps/.cache/venv
tools/maps/.cache/venv/Scripts/python -m pip install -r tools/maps/requirements.txt
```

Downloads are kept in `tools/maps/.cache/downloads/` and treated as data only. Run the scripts with `python -I`.
For the Earth map, GlobeCore must be checked out beside this repo, as `../GlobeCore` (the map's source is in it).

## No Venus cloud map

No cloud map of Venus is made or shipped (owner's decision): with "Feature names" off Venus is a plain ball. JAXA DARTS's Akatsuki UVI
365 nm longitude-latitude files (`darts:vco-00016`, CC BY 4.0 compatible) are single-image snapshots covering about half the globe each,
there is no global composite, and the cloud-top rotation period is "roughly 4 to 5 days", not one citeable figure. Details in CREDITS.md.

## Scripts

1. **`prepare_maps.py [stage1|stage2|moons|small|worlds|opal|all]`** writes `earth.jpg`, `moon.jpg` and `mars.jpg` (Stage 1), and `mercury.jpg`,
   `venus-radar.jpg` and `pluto.jpg` (Stage 2: USGS GeoTIFFs with no overviews, downloaded whole, 0.2 to 0.8 GB, plus the
   product pages' small JPEGs; each result is compared with that JPEG, best shift must be 0, 0; Pluto's columns are rolled
   because its GeoTIFF is centered on 180°). `jupiter.jpg`, `saturn.jpg`, `uranus.jpg` and `neptune.jpg` come from Hubble OPAL (Jupiter: its color preview, 19 MB; Saturn, Uranus, Neptune: a composite of the three FITS mosaics
   weighted by the README's I/F factors with one common gain, because OPAL's own previews stretch each filter separately and look teal
   or gray-green; see CREDITS.md. Jupiter's poles come from JunoCam's maps, two zip files of 34 and 46 MB, joined by `jupiter_poles.py`. Every map also gets an edge mask: pixels where any channel lacks data, within 3 degrees of such a
   pixel, or (Saturn, Uranus, Neptune) at an emission angle above 80, 75 and 75 degrees are left out, which removes the colored limb
   streaks; read
   latitude as planetographic and converted to planetocentric; Neptune's longitudes are also rolled from its own System III to the
   IAU 2015 frame; `opal` runs only these). Stage 1 downloads about 50 MB (Moon 13 MB,
   Mars 37 MB) and reads about 30 MB more remotely for its checks: it compares the Earth source with NASA's
   GeoTIFF of the same image, and the Mars result with rows of USGS's full 232 m GeoTIFF. Each comparison must be
   best aligned at a shift of (0, 0) or the script stops. `--no-verify` skips both.
   `small` makes the maps of Mimas, Enceladus, Tethys, Dione, Rhea, Iapetus and Charon; with names after it, only those. How the six of Saturn were placed is in CREDITS.md.
2. **`check_maps.py`** is the acceptance gate. It checks that each map is 4096×2048, that bright and dark regions
   are where they should be (mean luminance in ±2° boxes), that a mirrored, 180°-shifted or north-south flipped copy
   of each map would be rejected, and that the three Stage 1 files total at most 8 MB and all Stage 2 files at most 15 MB. Saturn, Uranus and Neptune have no
   east-west feature, so their east-west self-tests are reported as not applicable (see the verification script).
3. **`verify_opal_longitude.py`** checks the OPAL maps' longitude direction and origin from the data: the shift of each mosaic's
   pattern between its rotation A and B maps against the sub-Earth longitude's shift (direction), the scalloped unmapped edge against the
   visits' central meridians (origin; sub-Earth longitudes from astropy's built-in ephemeris and the IAU models in `opal_geometry.py`),
   and Jupiter's Great Red Spot against published measurements. Needs the downloads from `prepare_maps.py opal` (it also downloads
   the A and B previews).
4. **`prepare_features.py`** writes `earth.tsv`, `moon.tsv`, `mars.tsv`, `mercury.tsv`, `venus.tsv` and `pluto.tsv` (header
   `name	lat	lon_east	diameter_km	type	key`; planetocentric latitude, east longitude in (−180, 180]).
   Moon, Mars, Mercury, Venus and Pluto come from the USGS Gazetteer of Planetary Nomenclature (IAU-adopted names: the 30 largest plus the
   key features; names of moons or small worlds after the command make only those); Earth's continents and oceans are computed from Natural Earth 1:110m polygons.

5. **`voyager_uranus.py`** measures Uranus's brightness at each latitude in 57 of Voyager 2's photos (downloads 115 MB) and writes `voyager_uranus.csv`, which
   `prepare_maps.py` uses for the far south. It needs the kernels that `tools/missions/build_paths.py` downloads. Only run it to change that table.

```
tools/maps/.cache/venv/Scripts/python -I tools/maps/prepare_maps.py
tools/maps/.cache/venv/Scripts/python -I tools/maps/check_maps.py
tools/maps/.cache/venv/Scripts/python -I tools/maps/verify_opal_longitude.py
tools/maps/.cache/venv/Scripts/python -I tools/maps/prepare_features.py
```

The Gazetteer is regenerated nightly, so a later run can give slightly different feature tables.
