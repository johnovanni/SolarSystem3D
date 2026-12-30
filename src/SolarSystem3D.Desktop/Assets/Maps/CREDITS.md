# Globe maps and feature names: sources and credits

All the maps share one format: JPEG (quality 85, the smaller moons and Ceres and Vesta lower), 4096×2048, equirectangular, east-positive longitude, left edge
−180°, top edge +90°, planetocentric latitude. They are made by `tools/maps/prepare_maps.py` and checked by
`tools/maps/check_maps.py` (see `tools/maps/README.md`). Stage 1 maps: earth, moon, mars. Stage 2 maps: mercury, venus-radar, pluto, jupiter, saturn, uranus, neptune (Venus has no cloud map: see
the section "Venus clouds"). Sources were read on 2026-12-08, and those of maps added later on the day given in their sections.

## earth.jpg

| | |
|---|---|
| Product | NASA Blue Marble: Next Generation with Topography and Bathymetry, July 2004 (`world.topo.bathy.200407`), produced by Reto Stöckli, NASA Earth Observatory |
| Source file | GlobeCore's `src/GlobeCore.Earth/Assets/bluemarble-8192.jpg` (SHA-256 `01a6edbe1f1efeb80ae1e8962b4930e97c892890d1e3099d5c5a91f61c2f670a`), which GlobeCore's README records as NASA's `https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/bmng-topography-bathymetry/july/world.topo.bathy.200407.3x21600x10800.jpg` resized to 8192×4096. Read from this repo's GlobeCore submodule (identical to `C:\repos\GlobeCore`) |
| Pages | https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/ and https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/base-topography-bathymetry/ |
| License | NASA: "Anyone using or republishing Blue Marble: Next Generation please credit "NASA Earth Observatory."" NASA's media guidelines (https://www.nasa.gov/nasa-brand-center/images-and-media/): NASA material "generally are not subject to copyright in the United States", and "NASA should be acknowledged as the source of the material." |
| Credit line | NASA Earth Observatory (Blue Marble Next Generation) |
| Source conventions | NASA's GeoTIFF of the same image (`world.topo.bathy.200407.3x5400x2700_geo.tif`): EPSG:4326 (WGS 84), origin −180°, +90°, east-positive, pixel 1/15°. So: centered on 0°, left edge −180°, latitude **geodetic** (WGS 84) |
| Conversion | 1. Checked the 8192×4096 file against NASA's GeoTIFF: both box-averaged to 1350×675, luminance correlation 0.9999 at shift (0, 0), best of all shifts within ±3 px. 2. Longitude: 2:1 box average to 4096 columns. 3. Latitude: each output row spans a band of planetocentric (geocentric) latitude; its edges were converted to geodetic latitude on WGS 84 (tan φ_geodetic = tan φ_geocentric / (1 − f)², f = 1/298.257223563) and the source rows between them were box-averaged. The largest shift is 0.192° (2.2 output rows, at ±45°). 4. JPEG quality 85 |

## moon.jpg

| | |
|---|---|
| Product | NASA SVS 4720 "CGI Moon Kit", original (2019) color map, `lroc_color_poles_4k.tif` (4096×2048, 24-bit RGB TIFF, 12.5 MB listed; 13,095,388 bytes, SHA-256 `918649a7f8ed2f1329b2cd95bb0d25483befdcb60ae1a66db681a637cc21344f`). Released 2019-09-06; page last updated 2026-01-09. Visualizer Ernie Wright, scientist Noah Petro. Color from the LROC WAC Hapke Normalized Mosaic (Arizona State University; 643, 566 and 415 nm as red, green, blue) |
| URL | https://svs.gsfc.nasa.gov/4720/ ; file https://svs.gsfc.nasa.gov/vis/a000000/a004700/a004720/lroc_color_poles_4k.tif |
| Version choice | The 2019 4096×2048 TIFF (12.5 MB) is the smaller download; the 2025 4096×2048 file is a 59.0 MB 16-bit TIFF |
| License | The page asks: "Please give credit for this item to: NASA's Scientific Visualization Studio", and links NASA's reproduction guidelines (quoted under earth.jpg). The page has no other license text |
| Credit line | NASA's Scientific Visualization Studio (CGI Moon Kit, LROC WAC) |
| Source conventions | SVS: "The map is centered on 0° longitude." Pixel-to-direction convention is not stated on the SVS page; its source, the LROC WAC Hapke mosaic (https://data.lroc.im-ldi.com/lroc/view_rdr/WAC_HAPKE), is "Equirectangular (centered at 0°N, 0°E)", coverage "0°E- 360°E". The IAU reference surface of the Moon is a sphere (R 1737.4 km), so planetocentric and planetographic latitude are the same. East-positive with −180° on the left is confirmed by `check_maps.py` (Mare Crisium, Mare Imbrium and Mare Moscoviense are dark where expected; the mirrored map is rejected) |
| Caveats (from the page) | The color data cover 70°N–70°S; the poles are filled with a lower-resolution monochrome albedo map (LOLA LDAM), "more than 20% of the map's pixels" but 6% of the surface. Exposure and white balance were adjusted toward human vision and small high-latitude dropouts inpainted; SVS notes the image "is optimized for aesthetics, not science" |
| Conversion | None besides re-encoding: checked 4096×2048, converted to JPEG quality 85 |

## mars.jpg

| | |
|---|---|
| Product | USGS Astrogeology "Mars Viking Colorized Global Mosaic 232m" (Colorized MDIM 2.1), published 2009-02-02. Primary author USGS Astrogeology Science Center; originator NASA Ames |
| URL | https://astrogeology.usgs.gov/search/map/mars_viking_colorized_global_mosaic_232m |
| File used | The product page's own 1 km/pixel version of the same mosaic (listed under "Ancillary Data"), `mars_viking_mdim21_clrmosaic_1km.jpg` (21339×10670, 36,708,552 bytes, SHA-256 `fdfcd335559c3dc67052b7e8a9565d850e336ac0d1f3ea7f5eb7826ffb44ecb2`, last modified 2023-08-16) with its `.aux.xml` georeferencing, from `https://astrogeology.usgs.gov/ckan/dataset/7131d503-cdc9-45a5-8f83-5126c0fd397e/resource/5ea881c6-01b3-41fa-a7af-42d2131b54f1/download/mars_viking_mdim21_clrmosaic_1km.jpg`. The full 232 m GeoTIFF (`https://planetarymaps.usgs.gov/mosaic/Mars_Viking_MDIM21_ClrMosaic_global_232m.tif`, 92160×46080, 12.7 GB) has no overviews and is stored uncompressed in one-row strips, so a 4096×2048 average would need most of it |
| License | Product page: Access Constraints "Public domain"; Use Constraints "None" |
| Credit line | USGS Astrogeology (Viking MDIM 2.1 colorized) |
| Source conventions | Product page and ISIS/PDS3 labels: Simple Cylindrical, "Latitude Type Planetocentric", "Longitude Direction Positive East", "Longitude Domain -180 to 180", radii 3396190 / 3376200 m, 256 pixels/degree; "lines of the map raster are equally spaced in planetocentric latitude". The 1 km JPEG's `.aux.xml`: equirectangular, sphere R 3396190 m, central meridian 0, origin (−10670000, +5335000) m, 1000 m pixels; so it begins 0.55 px west of −180° and 0.28 px north of +90°, and ends 0.45 px short of +180° |
| Color | Product page: NASA Ames "warped the original Viking colorized mosaic and blended over the latest black/white Mars Digital Image Model (MDIM 2.1)". The color source is the Viking Global Color Mosaic 925 m (about 1000 Viking Orbiter red- and violet-filter images; green synthesized from their average). The product page's Purpose field calls this "an artistically colorized version" of the MDIM |
| Conversion | 1. From the geotransform, the source pixel box of −180..180°, −90..90° (x = R·λ, y = R·φ): left 0.5544, top 0.2772, right 21339.4456, bottom 10669.7228 px. 2. Rows: exact box average of that band to 2048 rows. 3. Columns: exact box average to 4096 columns; the last column averages the 0.914 of it that the file holds. 4. Checked against the 232 m GeoTIFF: 12 sample rows (36 source rows per band, read remotely) box-averaged to 4096 columns; luminance correlation 0.973 at shift (0, 0) against 0.77 or less at any shift of one pixel or row. 5. JPEG quality 85 |

## mercury.jpg

| | |
|---|---|
| Product | USGS Astrogeology "Mercury MESSENGER MDIS Basemap Enhanced Color Global Mosaic 665m", published 2016-05-13. Primary author Applied Coherent Technology Corporation; originators NASA, Johns Hopkins University Applied Physics Laboratory, Arizona State University, Carnegie Science; publisher USGS Astrogeology Science Center. Data from the MESSENGER Mercury Dual Imaging System (MDIS), 2011-03-29 to 2015-04-30 |
| URL | https://astrogeology.usgs.gov/search/map/mercury_messenger_mdis_basemap_enhanced_color_global_mosaic_665m |
| File used | `https://planetarymaps.usgs.gov/mosaic/Mercury_MESSENGER_MDIS_Basemap_EnhancedColor_Mosaic_Global_665m.tif`: 23040×11520, 3 bands, 8 bits, 796,539,539 bytes, SHA-256 `1dc6cf382b739f5a3c5700c4df84177e3f590f6a33b24a02ac7e1760c5242c79`. It has no overviews and stores one row per strip, so it was downloaded whole (to the git-ignored cache) and read in strips |
| License | Product page: Access Constraints "None"; Use Constraints "Please cite authors" |
| Credit line | Applied Coherent Technology Corp.; NASA/JHU APL/ASU/Carnegie Science (MESSENGER MDIS); USGS Astrogeology |
| Source conventions | Product page: Map Projection Name "Simple Cylindrical", "Latitude Type Planetocentric", "Longitude Direction Positive East", "Longitude Domain -180 to 180", Radius A and Radius C 2439400 m, 64 pixels/degree. The GeoTIFF agrees: equirectangular sphere R 2439400 m, central meridian 0, origin (−7663601.12, +3831800.56) m, pixel 665.243 m, so its box is exactly −180..180°, −90..90° |
| Color | Product page: "enhanced color," a scheme "created to emphasize color differences on Mercury's surface. This is not what Mercury would look like to the human eye"; the 430, 750 and 1000 nm bands, with the second principal component, the first principal component and the 430/1000 ratio in the red, green and blue channels |
| Data gaps | Small gaps at the poles are black in the product and stay black here: 3.1% of the map's pixels, 0.2% of the area |
| Conversion | 1. Source pixel box of −180..180°, −90..90° from the geotransform: exactly the whole file. 2. Exact box average to 4096 columns and 2048 rows (5.625 source pixels per output pixel on each axis; no stretching). 3. Compared with the product page's own 1024×512 JPEG of the same mosaic: luminance correlation 0.915 at shift (0, 0), best of all shifts within ±3 px (the next best, one pixel along longitude, is 0.81). 4. JPEG quality 85: 2,703,052 bytes, SHA-256 `f52ec6da1d6551519bf317c28b1db147550e77533c64924f7889c86a7fb3f4a0`. East-positive with −180° on the left is also confirmed by `check_maps.py` (Caloris Planitia and Kuiper are bright where the Gazetteer puts them; the mirrored, shifted and flipped maps are rejected) |

## venus-radar.jpg

| | |
|---|---|
| Product | USGS Astrogeology "Venus Magellan Global C3-MDIR Mosaic 2025m" (mosaic of the Magellan C3-MIDR tiles; 2.025 km per pixel; radar image of the surface). Originator PDS Geosciences Node; publisher USGS Astrogeology Science Center; lineage process date 2022-09-01 |
| URL | https://astrogeology.usgs.gov/search/map/venus_magellan_global_c3_mdir_mosaic_2025m |
| File used | `https://planetarymaps.usgs.gov/mosaic/Venus_Magellan_C3-MDIR_Global_Mosaic_2025m.tif`: 18775×9388, 1 band, 8 bits, nodata 0, 176,335,453 bytes, SHA-256 `833d5368564b626a787b6d0a2b2432a0afaa89f72d4b46e5221a19b3a01ec380`. No overviews; downloaded whole and read in strips |
| License | Product page: Access Constraints "public domain"; Use Constraints "None" |
| Credit line | PDS Geosciences Node (NASA Magellan); USGS Astrogeology |
| Source conventions | Product page: Map Projection Name "Equirectangular", "Latitude Type Planetocentric", "Longitude Direction Positive East", "Longitude Domain -180 to 180", Radius A and Radius C 6051000 m, 52.153 pixels/degree. The GeoTIFF agrees: sphere R 6051000 m, central meridian 0, left edge −180° exactly. It is 0.09 px short of +180° at the right and extends 0.46 px south of −90°; the last output column averages the part that exists and the extra rows are not used |
| Content | Magellan synthetic aperture radar brightness (not visible light): rough or steep surfaces are bright, smooth plains dark. The page: built from the full-resolution F-BIDRs (about 75 m), compressed three times by 3×3 averaging; "in some cases a cross track seam removal process has been applied" |
| Data gaps | Left as delivered, with no filling: black (value 0, the file's nodata value) where Magellan did not map: the narrow swaths and cycle gaps across the map, and the area south of about 82.5°S. 2.4% of the globe's area (the page: 98% total coverage) |
| Conversion | 1. Source pixel box from the geotransform (left 0, top 0, right 18775.09, bottom 9387.54). 2. Exact box average to 4096×2048 (grayscale stored as RGB). 3. Compared with the product page's 512×256 browse JPEG: correlation 0.937 at shift (0, 0), best within ±3 px (next best 0.88). 4. JPEG quality 85: 1,330,569 bytes, SHA-256 `c4aef26c71f1c0615edae0ed0d87fc8d086273d77209f1c08d8d9863573ab058`. `check_maps.py`: Maxwell Montes, Beta Regio and Aphrodite Terra are radar-bright where the Gazetteer puts them; the wrong orientations are rejected |

## pluto.jpg

| | |
|---|---|
| Product | USGS Astrogeology "Pluto New Horizons LORRI - MVIC Global Mosaic 300m" ("Pluto's Surface in Detail"), published 2017-07-14. Primary author New Horizons Team; originators NASA, Johns Hopkins University Applied Physics Laboratory, Southwest Research Institute, Lunar and Planetary Institute; publisher USGS Astrogeology Science Center. Assembled from the highest-resolution LORRI and MVIC images, 2015-07-14 to 2016-10-25 |
| URL | https://astrogeology.usgs.gov/search/map/pluto_new_horizons_lorri_mvic_global_mosaic_300m |
| File used | `https://planetarymaps.usgs.gov/mosaic/Pluto_NewHorizons_Global_Mosaic_300m_Jul2017_8bit.tif`: 24888×12444, 1 band, 8 bits, 309,806,463 bytes, SHA-256 `592b7fb0f88cafa0bedf9f33bb71e983952a250ee8577edf2abfe814b473356b` (the page lists 296 MB). No overviews; downloaded whole and read in strips. The page: "The original 32bit pixel values were linearly stretched to 8bit (1-255) using the input range of 0.03344 to 0.99981" |
| License | Product page: Access Constraints "None"; Use Constraints "Please cite authors" |
| Credit line | New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology |
| Source conventions | Product page: Map Projection Name "Simple Cylindrical", "Latitude Type Planetographic", "Longitude Direction Positive East", "Longitude Domain 0 to 360", Radius A and Radius C 1188300 m ("produced using radii of 1188.3 kilometers for Pluto"), 69.13 pixels/degree. The radii are equal (a sphere), so planetographic and planetocentric latitude are the same. The GeoTIFF: sphere R 1188300 m, **central meridian 180°**, so its left edge is 0°E and its columns run 0° to 360° east |
| Data gaps | The unmapped south, in darkness during the flyby, stays as the product delivers it: black, no fill. The map is black south of about 30°S (fully black south of about 40°S); 24% of the globe's area |
| Conversion | 1. Source pixel box of the whole globe from the geotransform (left 0.15, right 24887.85, top 0.08, bottom 12443.92 px of 24888×12444). 2. Exact box average to 4096×2048 (about 6.08 source pixels per output pixel). 3. Columns rolled by half a turn (2048 columns), so the left edge is −180° (source 180°E) and 0° is in the middle. 4. Compared with the product page's 1024×512 JPEG, whose columns run 0°–360°: correlation 0.969 at shift (0, 0), best within ±3 px (next best 0.947). 5. Grayscale stored as RGB, JPEG quality 85: 1,080,423 bytes, SHA-256 `d288dad49d2288d1f91b360c7f80ec395644d7aa30b625db2b8787410438e65a`. `check_maps.py`: Sputnik Planitia is bright and Belton Regio dark where the Gazetteer puts them; the wrong orientations are rejected |

## Hubble OPAL maps: jupiter.jpg, saturn.jpg, uranus.jpg, neptune.jpg

Common to the four maps. Program: OPAL (Outer Planet Atmospheres Legacy), PI Amy Simon, Hubble Space Telescope WFC3/UVIS; a
MAST high-level science product (HLSP), https://archive.stsci.edu/hlsp/opal , DOI https://dx.doi.org/10.17909/T9G593 ,
references Simon et al. 2015 (ApJ 812, 55) and Wong et al. 2020 (ApJS 247, 58). License, from the page: "These HLSP data
products are licensed for use under CC BY 4.0" (https://creativecommons.org/licenses/by/4.0/); each FITS header repeats
`LICENSE = 'CC BY 4.0'` and `LIC_ATTR = 'NASA, ESA, A.A. Simon, M.H. Wong'`. The page asks for this acknowledgment: "This work used data
acquired from the NASA/ESA HST Space Telescope, associated with OPAL program (PI: Simon, GO13937)," and archived by STScI, "All maps
are available at http://dx.doi.org/10.17909/T9G593." The credit line used in the app is **NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL)**.
Nothing was changed in the data besides the conversion below, which is an adaptation in the CC BY 4.0 sense: the app shows the credit
line and this file records the changes.

**Year chosen.** The most recent complete observation set the program lists on the page (read 2026-12-08): Jupiter Cycle 32
(December 2025; the page has no Cycle 33 Jupiter yet), Saturn Cycle 33 (September 2026), Uranus Cycle 34 (October 2026), Neptune
Cycle 33 (August to September 2026). Each set has two rotations (A and B, "Rotation 1" and "Rotation 2" in the READMEs); rotation A
is used for all (for Saturn the README says moons and their shadows "can be seen crossing the mosaics, especially in rotation 2").

**Color: what is used.** OPAL's own color previews (`..._v1_globalmap.tif`, and its medium and small versions and PNGs; same colors in every size and in
earlier years' products) stretch each filter on its own: the README says the TIFFs are "arbitrarily scaled", with "slight" (Saturn,
Uranus) or "some" (Neptune) "contrast enhancement" (Jupiter's README says only "arbitrarily scaled"). The result is not natural: mean
R,G,B over the mapped pixels is 101, 196, 158 for Neptune (teal-green), 164, 178, 160 for Saturn (gray-green) and 182, 223, 215 for Uranus
(pale cyan); every OPAL preview in the years checked (Neptune 2023, 2026; Saturn 2023, 2025, 2026; Uranus 2025, 2026) looks like this.
So for Saturn, Uranus and Neptune the app map is **built from the products' FITS mosaics** (rotation A, one file per filter): each FITS
value times the README's I/F factor ("The FITS values can be converted to I/F by multiplying by the values in the table below") gives the
reflectivity I/F in that filter; red, green and blue are the filters the README assigns (Saturn F631N, F502N, F395N, "from the F631N
(red), F502N (green), and F395N (blue) filters"; Uranus F657N, F547M, F467M, "F657N (red), F547M (green), and F467M (blue)"; Neptune the
same three as Uranus); **one gain common to the three channels** (99.5th percentile of the brightest channel over the mapped pixels
→ 255, gain 284.1, 330.5, 271.6 for Saturn, Uranus, Neptune), **no gamma, no contrast enhancement, no white balance**, so the colors keep the
filters' true reflectivity ratios. Mean R,G,B over the mapped pixels: Neptune 60, 146, 203 (blue), Uranus 119, 200, 238 (light sky blue, a
near-white north polar cap), Saturn 184, 125, 46 (amber: Saturn's I/F is 0.64, 0.44 and 0.16 in the red, green and violet filters; the
README's blue is 395 nm violet, which Saturn reflects far less than 450 nm blue, so this is more orange than the eye would see; F467M was
rejected as the blue because its I/F is higher than at 502 nm, which does not fit Saturn's spectrum, so its factor or scaling is suspect).
The FITS composite agrees with OPAL's preview in structure (luminance correlation 0.999, 0.999 and 0.989 for Saturn, Uranus and Neptune), which also
confirms the FITS and TIFF share one orientation. Jupiter: OPAL's own preview is used unchanged (its colors are natural: tan with the
red Spot; its FITS are 26 MB each), with the README's "arbitrarily scaled". NASA's published OPAL pictures are processed by hand and are not
reproduced here.

**File used.** For Jupiter, the product's color preview, `hlsp_opal_hst_wfc3-uvis_jupiter-2025a_f395n-f502n-f631n_v1_globalmap.tif` (RGB TIFF, from
`https://archive.stsci.edu/missions/hlsp/opal/cycle32/jupiter/`; red, green, blue are F631N, F502N, F395N). For Saturn, Uranus and Neptune, the three
FITS mosaics `hlsp_opal_hst_wfc3-uvis_<planet>-<year>a_<filter>_v1_globalmap.fits` of the filters above (Saturn 6.5 MB each, Uranus and Neptune
1 MB each) and the READMEs; the color previews are downloaded only to compare. The READMEs (one per planet and cycle) are
`hlsp_opal_hst_wfc3-uvis_<planet>-<year>_all_v1_readme.txt` in the same directories; `prepare_maps.py` asserts that the quotes below are
still in them. Each map is a mosaic of a few Hubble visits spaced over about 8 to 15 hours (about one rotation), seams "interpolated to
smooth, where needed"; the READMEs list the Minnaert limb-darkening correction applied to each filter.

**Conversion (the same for all four).** 1. Orientation: north up, all four maps. 2. Longitude: in every map the column's angle
from the left edge is the right-handed east longitude E (east-positive, as the app and the IAU rotation models use it): see the
per-map sections for the quotes and the checks. The output's left edge is −180°, i.e. source x = 180°, so the source is read at
x = E mod 360. 3. Latitude: the README of each map says its latitude is planetographic, with the equatorial and polar radii it quotes
(quoted per map), so each output row (planetocentric latitude at the row's center) is read at the planetographic latitude
tan φ_g = (a/b)² tan φ_c (largest difference: Jupiter 3.84°, Saturn 5.90°, Uranus 1.33°, Neptune 0.99°, as for Earth in earth.jpg). The
README's phrase "pixels/deg" is taken as uniform in planetographic latitude. 4. Both axes are interpolated linearly (Jupiter's
grid is 3600×1800, 0.1° per pixel, a 1.14× upsampling; Saturn's 1800×900, 0.2°; Uranus's and Neptune's 721×361, 0.5°, whose
360° column repeats the 0° one and whose samples sit on the degree nodes; Jupiter's and Saturn's samples are taken at pixel
centers: a half-pixel, at most 0.1°, is the uncertainty). 5. Color (above) and the edge mask (below), applied before the interpolation, which weights color by the mask so the edge has no dark halo. 5b. JPEG quality 85. 6. Edge mask (see below). 7. Neptune only: the longitudes are then rolled by +154.7° (from its own System III to the IAU 2015 model AstroCore uses; see the Neptune section). 8. Areas the mosaic does not cover are black (0 in
every band) in the source and are filled, see each planet's section. A black line of one source pixel borders them and
some edges have colored fringes (the sources' own).

**Edge mask.** The mosaics' edges are the planet's limb as seen on each visit. There the three filters cover slightly different areas (their
edges differ by up to 8.6° for Saturn, 6° for Uranus, 4.5° for Neptune) and the Minnaert limb-darkening correction amplifies noise, which
shows as red, green and blue streaks. A pixel is kept only if (1) every channel has data there (nonzero, finite) and it is at least **3°**
(map degrees, in any direction, longitude wrapping; the poles are not edges) from any pixel where some channel has none (all four maps); and
(2) for Saturn, Uranus and Neptune, its **emission angle** (0° looking straight down, 90° at the limb; sphere approximation from the visits'
sub-Earth longitudes and latitude, as in the longitude checks) from the nearest visit's meridian is at most **80°** (Saturn) or
**75°** (Uranus, Neptune, whose streaks reach deeper). Everything else is filled, with a soft edge. The limits were set by looking at
the result: smaller emission limits (Neptune 80°, Uranus 80° and 84°) left streaks at the cusps where two visits meet and along the edge; Jupiter (an RGB preview, 3°
only) has no streak problem beyond its outer 2° to 3°. The mask removes 3.6% (Jupiter), 7.7% (Saturn), 9.5% (Uranus) and 9.5% (Neptune) of the map's pixels beyond the pixels where some channel had no data.

**Longitude checks.** `tools/maps/verify_opal_longitude.py` (needs astropy and the downloads; geometry in `opal_geometry.py`) does two
tests per map, using the planet and Earth positions (astropy's built-in ephemeris, light time included) and the rotation models.
*Direction (decisive, Saturn, Uranus, Neptune):* between each map's rotation A and rotation B, the mosaic's own pattern (limb-darkening
residuals and seams tied to each visit's central meridian, seen as the high-pass structure of each fully mapped latitude band) moves
with the sub-Earth longitude, because each rotation's visits are at different times. The measured shift is compared with the computed
change of the sub-Earth east longitude between the rotations' start times (README), modulo the visits' spacing (the pattern repeats
every visit). A mirror image would move the other way. *Origin:* the mosaic's unmapped edge is scalloped, highest at each visit's
central meridian; the predicted edge for x = E is compared with the real one (RMS degrees of latitude; supporting evidence only,
because equally spaced visits make the edge nearly mirror-symmetric). Times: the FITS header's `DATE-OBS` to `EXPEND`, visits
taken as equally spaced. Jupiter has its Great Red Spot instead (below). `tools/maps/check_maps.py` checks north-south with each
map and, for Jupiter, east-west with the Great Red Spot. For Saturn, Uranus and Neptune no pair of map positions can tell east from
west (banded or featureless), so the check script says "not applicable" for the east-west mirror and the 180° shift of those three
and relies on the drift test.

## jupiter.jpg

| | |
|---|---|
| Product | Hubble OPAL Jupiter Cycle 32 (observed 2025-12-11 07:24 UT to 2025-12-12 02:54 UT), rotation A (2025-12-11 07:24 to 15:40 UT), color preview of F395N, F502N and F631N: `hlsp_opal_hst_wfc3-uvis_jupiter-2025a_f395n-f502n-f631n_v1_globalmap.tif` (3600×1800, 19,444,834 bytes, SHA-256 `52b6cc32639f699ff5614b169c4c2727fff98e7eb432aff7c718177191716e6c`; file dated 2026-03-31) |
| URL | https://archive.stsci.edu/hlsp/opal/opal-jupiter-cycle-32 ; README https://archive.stsci.edu/missions/hlsp/opal/cycle32/jupiter/hlsp_opal_hst_wfc3-uvis_jupiter-2025_all_v1_readme.txt (SHA-256 `344f5c1bcae360edfc7b4f1183b9ed47f887cbbe7fa0518fdf577c915784fdad`) |
| License, credit | See the common section: CC BY 4.0; NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL) |
| README statements | "equatorial and polar radii of 71492 and 66854 km"; "Maps were mosaicked to cover 360 deg of longitude (left edge = 0 System III W. longitude, decreasing to the right)"; "Each map was generated at the sub-earth longitude at 10 pixels/deg resolution, between 0 and +90 deg planetographic latitude" (evidently each visit's map; the mosaic covers both hemispheres, and its Great Red Spot sits at planetographic 22°S, see below) |
| Longitude system | **System III (1965), west longitude**, the system of the IAU 2015 rotation model for Jupiter that AstroCore uses (W = 284.95° + 870.536°/day; AstroCore's `BodyRotations.Jupiter`). Left edge 0° W = 360° W, west longitude decreasing to the right, so east longitude E = 360° − W increases to the right and the column angle x equals E. No conversion beyond that. The model's rate was not checked against the OPAL pipeline's directly; the Great Red Spot check below does that to about 1° over the 6.5 years since the anchor measurements |
| East-west check | The Great Red Spot is at x = 38.9° from the left edge, i.e. System III W = 321.1° in the map (found by `verify_opal_longitude.py`, the reddest 1.5° patch between 10°S and 35°S). Expected from published measurements independent of the map: the BAA Jupiter Section's Report no. 7 of 2019 (https://britastro.org/?p=219143) gives the Spot's longitude about 2019-07-21 as L2 = 313.8° and L3 = 295.0° (System III) from eight images; JUPOS (via the table at https://mail.projectpluto.com/grs_lon.txt, System II longitudes) puts it at L2 = 79° on 2025-12-01, +0.6° a month; Systems II and III differ by 870.536 − 870.270 = 0.266°/day, so on 2025-12-11 it is at L3 = 321.5° (uncertainty about 5°). Map minus expected: −0.4°. A mirrored map would put it 77° off, and a 180° shift 180° off. (Also: at the time of the first visit, 2025-12-11 07:24 UT, the sub-Earth point was at W = 321.0°, from the IAU model and ephemeris, so the Spot was near the center of the first strip.) `check_maps.py` repeats this with the Spot's redness (mean red / mean blue about 3.5 to 4.1 times that of the mirror, flipped and shifted positions) |
| North-south check | The Spot is in the southern hemisphere, planetographic 22°S (the literature value, e.g. Wong et al. 2021 use planetographic latitude and System III longitude; the map has the Spot's center at about 22° to 23°S), planetocentric about 19.5°S in the converted map. The flipped map is rejected. This also supports the README's statement that the rows are planetographic: as planetocentric they would put the Spot at 19.5°S before conversion |
| Coverage | 6.35% of the source is black (not mapped), near the poles; with the 3° edge mask Hubble's map ends at about 80° to 82°N and 76° to 79°S (1.7% of the globe's area; 11.4% of the map's pixels lie beyond); the source's jagged edges and colored fringes are masked. The poles are filled from JunoCam's pictures, see below |
| Output | 703,964 bytes, SHA-256 `2519114d4fe5518ea8eff9d2a0853df029af84275cf250cbd886068e81c2645a` |

### Jupiter's poles, from Juno

Added 2026-12-19, by `tools/maps/jupiter_poles.py`. Read 2026-12-19.

| | |
|---|---|
| Product | Polar projection maps of JunoCam's color pictures, one for each pass (perijove, "PJ") of Juno, by Gerald Eichstädt and John Rogers |
| Pages | https://missionjuno.swri.edu/junocam/think-tank/maps-archive ; https://www.missionjuno.swri.edu/junocam/think-tank?id=68 (north) and ?id=50 (south); the same at https://britastro.org/?p=611936 and https://britastro.org/node/25715 |
| Files, north | `PJ62-PJ72_N-polar-CPCs-maps_75N.zip` (34,015,261 bytes, SHA-256 `8decbddded23110b1792daa8cc892f1a0a963d7d1a508f894be499c501d91720`), from https://junodownloads.s3.amazonaws.com/junocam_maps/ : PJ72 (`PJ72C0028&29_polN-map-merged_75N-&hipass_final.jpg`, dated 2025 May 7 on the map) and PJ68 (`PJ68C041&42_polN-map_75N_merged&hipass.jpg`, 2024 Dec. 27), 120 pixels per degree, down to 75°N |
| Files, south | `S-polar-maps_JunoCam-RGB_PJ1-PJ26.zip` (46,335,925 bytes, SHA-256 `25ba64fa39e06215362b44ff3c42ee4a00f112fab4b1396b4570587ba3c7ebaf`), same place: PJ18 (`PJ18_polS-60deg-map.jpg`, 2019 Feb. 12) and PJ19 (`PJ19_polS-maps-60deg.jpg`, 2019 Apr. 6; dates from https://www.missionjuno.swri.edu/mission-perijoves ), 30 pixels per degree, down to 60°S. Later southern maps are coarser, and the pole has turned away from the Sun |
| License | "The maps are provided under a CC-BY license" (no version given), and "should always be credited as indicated (NASA / JPL / SwRI / MSSS / Gerald Eichstädt / John Rogers)". The pages of the two sets add: "we ask that anyone wishing to use them for research or commercial purposes would contact us first." This app is free and is not a research project. This file records the changes made |
| Credit line | For the whole map: NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL); NASA/JPL/SwRI/MSSS/Gerald Eichstädt/John Rogers (Juno) |
| Conventions | "polar azimuthal equidistant projection with planetocentric latitude", "longitude (System 3, L3)", "L3=0 to the left for the south, L3=0 to the right for the north". The direction was read off the numbers on two of their labeled maps: in the north (`PJ63&PJ65_N-polar-maps-combined-labeld.jpg`) 270 is at the top and 180 to the left, in the south (`PJ1_S-polar-maps_60S-&grid.jpg`) 270 is at the top and 80 to 100 at the bottom. So both are as seen from above their pole, not mirrored. East longitude is E = −L3 |
| Accuracy | "small uncertainties in navigation so positions may be uncertain by a few pixels"; "Intensities and color balance are arbitrary, and have been adjusted to reduce visible seams between images and to enhance regional contrast" |
| Two passes for each pole | On a pass only one side of the pole is in sunlight. Two passes are joined along a line where both show the same cyclones (those of PJ18 and PJ19 sit within about half a degree of each other). The authors joined PJ68 and PJ72 themselves (`PJ68&PJ72_polN-maps_75N_merged_labeld.jpg`) |
| Brightness and color | Each channel is divided by its mean over about 2.5° around, which takes away the shadow at the edge of the sunlight. What is left is put on Hubble's median color at 70° to 74°N, or 66° to 70°S, with somewhat less contrast (power 0.8) and 0.4 of the differences in color. So the clouds are real, and **their contrast and color are a choice**, made to fit Hubble's map. To the camera the poles look bluer than the rest of the planet, which is lost here |
| Join with Hubble | Hubble's map gives way gradually, from 75.2° to 80.0°N and from 68.5° to 76.0°S (planetocentric). It gets brighter and streaky toward its edge, where the planet was seen at a low angle |
| Dates | Hubble's map is from December 2025, so the north is 7 and 12 months older and the south nearly 7 years. The cyclones round the poles last for years and move slowly; the clouds between them do not last |
| Checks | `check_maps.py`: a white cloud at 78°S 135°E and a cyclone at 81.2°N 70°E, read off the source maps with their own scales, are in their places, and a mirrored, shifted or flipped map is refused |
| Not used | Björn Jónsson's composite maps (https://www.planetary.org/space-images/merged-cassini-and-juno and the polar mosaics): the Planetary Society's pages give CC BY-NC-ND 3.0, which allows no changed versions, and the middle of his northern one is colored infrared data |

## saturn.jpg

| | |
|---|---|
| Product | Hubble OPAL Saturn Cycle 33 (observed 2026-09-14 09:19 UT to 2026-09-15 03:08 UT), rotation A (2026-09-14 09:19 to 17:43 UT). The shipped map is a FITS composite (see "Color: what is used" above); the color preview is listed here for its checksum only: `hlsp_opal_hst_wfc3-uvis_saturn-2026a_f395n-f502n-f631n_v1_globalmap.tif` (1800×900, 4,882,016 bytes, SHA-256 `40299aea6fcbde8a6b69286f5dac6acaab2377b58f47d0c43f9d9a9220ae0ad1`); header times from `…saturn-2026a_f631n_v1_globalmap.fits` (6 visits) |
| URL | https://archive.stsci.edu/hlsp/opal/opal-saturn-cycle-33 ; README https://archive.stsci.edu/missions/hlsp/opal/cycle33/saturn/hlsp_opal_hst_wfc3-uvis_saturn-2026_all_v1_readme.txt (SHA-256 `c2f819e8d5c3516062f601864bf5394439e05be92b48c96886b12e86ed7b6b56`) |
| Why not Cassini | Evaluated 2026-12-08: Cassini ISS Global Maps of Jupiter and Saturn (Li 2023, PDS4 bundle `co_iss_global-maps`, DOI 10.17189/rkkb-6y30, https://atmos.nmsu.edu/PDS/data/PDS4/co_iss_global-maps/). The Saturn product is one color map from images of 2011-08-11 (`Cassini_ISS_RGB_Saturn_global_color_map_original`/`..._contrast_enhance`, FITS 74 MB, 3601×1801, 0.1° per pixel), PDS4 label: equirectangular, planetocentric, "Positive West", 0 to 360° (central meridian 180°), 60268/54364 km. **It stays out because:** (1) coverage is not better: its user guide says Saturn's rings forced the choice of 2011 images "despite some areas near the equator being obscured by the rings", and the browse plot shows black north of about 78°N, south of about 82°S and a band from about 5°S to 17°S, about 12% of the globe by area (estimated from the plot) against 9.3% for OPAL's map (area-weighted, measured); (2) neither the label nor the user guide states the longitude system (System III is not mentioned); (3) the PDS page and the bundle label give no license or reuse terms (they link NASA and JPL policy pages); (4) the data are from 2011, 15 years older than the OPAL map. The user guide also says the seams are removed by "an empirical approach" |
| License, credit | See the common section: CC BY 4.0; NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL) |
| README statements | "equatorial and polar radii of 60268 and 54364 km"; "Each map was generated at the sub-earth longitude +/- 90 at 5 pixels/deg resolution, between -90 and +90 deg planetographic latitude"; "Maps were mosaicked to cover 360 deg of longitude (left edge = 360 System III W. longitude, decreasing to the right)" |
| Longitude system | **System III (1980, Voyager radio), west longitude**: the system of the IAU 2015 rotation model that AstroCore uses (W = 38.90° + 810.7939024°/day). Left edge 360° W = 0° E, so the column angle x equals the east longitude E; no conversion |
| East-west check | Direction: from rotation A to rotation B (9.41 h) the sub-Earth east longitude moves +42.1° and the pattern in 12 of 14 fully mapped latitude bands moves +42.2° (median; the mirror image would move the other way, residual −21.4° modulo the 52.8° visit spacing). Origin: computed visit meridians (x = E) are at 239°, 187°, 134°, 81°, 28° and 335°, so the first and last visits (95.8° apart) meet at x = 287.2°; the mosaic's edge has its largest jump at x = 284.0°. Mirrored (x = 360° − E) they would meet at 72.8°. This also confirms to a few degrees that OPAL's longitude uses the same rotation rate as the IAU model (a rate error of 0.01°/day would move the 2026 meridians by about 100° from the model's J2000 epoch) |
| North-south check | The sub-Earth latitude on 2026-09-14 is −8.1° (computed from the IAU pole), so the north pole was turned away: the map is black north of about 70°N and complete to the south pole. `check_maps.py` tests that, and the flipped map is rejected. The README warns that moons and their shadows cross the mosaics (mostly in rotation 2); any such spot in this map was not removed |
| Coverage of the 2026 map | 12.5% of the source is black (9.3% of the globe by area): north of about 70°N, and a band between about 3°N and 13°N, the near arc of the rings: with Earth 8.1° south of the ring plane the front rings cross the disk north of the equator and cover about 2°N to 11°N at the central meridian (a geometric argument; the README does not say why the band is black). With the edge mask the map is black north of about 65°N (edge 58°N to 68°N), in the ring band, and south of about 87°S: 16.1% of the globe's area (21.9% of the map's pixels) |
| Filled areas (added 2026-12-16, owner's request) | No black is left (`complete_saturn` in `prepare_maps.py`). The far north and the band behind the rings (about 1 to 15°N) come from **Hubble OPAL 2022** (Cycle 29, 2022-09-21, rotation A, sub-Earth latitude +15.0°, so the rings hid a strip south of the equator and the north pole was in view), the same three filters: `hlsp_opal_hst_wfc3-uvis_saturn-2022a_{f631n,f502n,f395n}_v1_globalmap.fits` (SHA-256 `b1fa32fd…`, `c3aea9d6…`, `f622191e…`), https://archive.stsci.edu/hlsp/opal/opal-saturn-cycle-29, CC BY 4.0. At each latitude 2022 is scaled, color by color, to 2026; across the gaps the scale is interpolated or carried on. It is 0.97 to 1.05 (red, green, blue) at 80, 50 and 17°N, and 1.06, 1.09 and 1.15 in the middle of the band, where it only rests on both sides. Where two visits of 2022 hardly meet, the average of the latitude replaces a dark patch (2% of the map). The last 3° around the south pole have the plain average color of the latitudes beside them (0.1% of the globe). Saturn's colors change with its seasons, so the north is as it was in 2022 |
| Output | 190,072 bytes, SHA-256 `1e4489f59133d25c521d6a80bca65146a61669782888e5f8cea01629fd67aca7` |

## uranus.jpg

| | |
|---|---|
| Product | Hubble OPAL Uranus Cycle 34 (observed 2026-10-19 00:50 UT to 2026-10-20 10:21 UT), rotation A (2026-10-19 00:50 to 15:33 UT). The shipped map is a FITS composite (see "Color: what is used" above); the color preview, listed for its checksum only, is of F657N (red), F547M (green) and F467M (blue): `hlsp_opal_hst_wfc3-uvis_uranus-2026a_f657n-f547m-f467m_v1_globalmap.tif` (721×361, 789,926 bytes, SHA-256 `047ef5642a4c3a1346a642579103b7aa1a06ef092e8020a4358214b12db303eb`); header times from `…uranus-2026a_f657n_v1_globalmap.fits` (4 visits) |
| URL | https://archive.stsci.edu/hlsp/opal/opal-uranus-cycle-34 ; README https://archive.stsci.edu/missions/hlsp/opal/cycle34/uranus/hlsp_opal_hst_wfc3-uvis_uranus-2026_all_v1_readme.txt (SHA-256 `2530829e8a7ba42afaf649a05f36f39ce8f5b5309b9b16775b8cbcd02fdd8520`) |
| License, credit | See the common section: CC BY 4.0; NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL); NASA/JPL (Voyager 2), PDS Ring-Moon Systems Node |
| README statements | "equatorial and polar radii of 25559 and 24973 km"; "Each map was generated at the sub-earth longitude +/-90 at 2 pixels/deg resolution, between -90 and +90 deg planetographic latitude; this oversamples the data"; "Maps were mosaicked to cover 360 deg of longitude (right edge = 0 deg E. longitude, increasing to the left)"; "In addition, north polar maps were generated in each filter" |
| Longitude system | The README does not name a system. The maps' meridians agree with the IAU 2015 rotation model's (W = 203.81° − 501.1600928°/day, retrograde, so planetographic longitude is east-positive; AstroCore's `BodyRotations.Uranus`) to within about 3°, with the column angle from the left edge equal to the IAU east longitude: **x = E**. **The README's words ("right edge = 0 deg E. longitude, increasing to the left") are contradicted by the data**: that reading is a mirror image, and the rotation A to B drift test rejects it (next row). It is probably the IAU west longitude labeled "E" (west increasing to the left is east increasing to the right). `prepare_maps.py` reads the map as x = E and still asserts the README's wording so a change in the README is noticed |
| East-west check | **Direction (decisive):** between rotation A (starts 2026-10-19 00:50 UT) and rotation B (19:38 UT, 18.80 h later) the IAU model turns the sub-Earth east longitude by +32.6° (W changes by −501.16 × 18.80/24 = −392.6°). The pattern shift measured in all 9 fully mapped latitude bands (80°N to 0°) is +32.5° (the visits' spacing is 98.1°, so the pattern also aliases at −65.5°). The mirror image would move by −32.6° (residual −33.0° modulo the spacing). Origin: computed visit meridians (IAU model, light time 155 min) at x = 73.7°, 171.8°, 269.9° and 8.0°; the unmapped southern edge reaches farthest south on plateaus centered at about 72°, 175°, 269° and 8° (RMS edge mismatch 1.10°) |
| North-south check | The sub-Earth latitude on 2026-10-19 is +75.1° (computed): the north pole is turned toward Earth, and OPAL provides north-polar maps of Uranus for this cycle. The map is mapped to the north pole and black south of about 14°S. `check_maps.py` tests that; the flipped map is rejected |
| Coverage of the 2026 map | 42.1% of the source is black (unmapped), everything south of about 14°S; at emission angles up to 75° it reaches about 1°N. The cloud features are faint at these wavelengths: a pale, almost white north polar region fading to light blue toward the equator is most of what the map shows |
| The south (added 2026-12-16, owner's request) | The 2026 map counts fully up to an emission angle of 62° (about 13°N) and fades out at 75°. Under it lie two older sources (`complete_uranus` in `prepare_maps.py`). **1. Hubble OPAL 2015** (Cycle 23, 2015-09-12, rotation A, sub-Earth latitude +31.5°), the same three filters, from the equator to 20°S: `hlsp_opal_hst_wfc3-uvis_uranus-2015a_{f657n,f547m,f467m}_v1_globalmap.fits` (SHA-256 `6ad940c3…`, `00bbb4d2…`, `df4af42d…`), https://archive.stsci.edu/hlsp/opal/opal-uranus-cycle-23, CC BY 4.0. **2. Voyager 2, 1986-01-14**, fading in between 20°S and 32°S and alone from there to the south pole: the average brightness at each latitude in 56 photos (11 orange, 29 green, 16 blue) taken in one turn of the planet, 13 million km away. Every older source is one of the planet years apart, so each is scaled, one factor per color, to the newer one where they overlap: 2015 by 0.94, 1.006 and 1.002 (8 to 25°N), Voyager by 0.525, 1.07 and 1.106 (22 to 38°S; its orange filter, about 590 nm, stands in for 657 nm, which methane darkens much more). After that the two agree within 0.7% at every latitude from 22 to 32°S, 29 years apart |
| Voyager's photos | NASA/JPL, Voyager 2 ISS narrow-angle camera, from the PDS Ring-Moon Systems Node, volumes VGISS_7xxx, `C2652545_GEOMED.IMG` to `C2654713_GEOMED.IMG` (https://pds-rings.seti.org/holdings/volumes/VGISS_7xxx/). Camera axes: the node's `vg2_ura_version1_type1_iss_sedr.bc` (https://pds-rings.seti.org/voyager/ck/, SHA-256 `433f81e8c29623fa1143fb7832d4044a98a1c16c5cc641a901c8a371ee626f96`). `tools/maps/voyager_uranus.py` says how the photos were measured; the result is `tools/maps/voyager_uranus.csv`. One photo of 57, `C2652719`, is left out: the planet's disk does not fit it |
| What is not shown | (1) East-west detail in the far south: in the photos it is about half a percent, mostly marks of the camera. One real cloud shows in all three colors (2% brighter, near 35°S, 130 to 165°E, drawn out by the wind), and is left out. (2) In the far south red is taken from Voyager's orange filter, and the polar haze brightens real red more than orange, so the south pole is probably a little paler than shown. (3) One map stands for three dates (2026, 2015, 1986), and Uranus changes with its 84-year seasons: the pole in summer is the bright one |
| Output | 93,975 bytes, SHA-256 `ac48686d4f5c4e2436c4fde4f65f630517bc0c60bce8f5b48173208f70a2c61a` |

## neptune.jpg

| | |
|---|---|
| Product | Hubble OPAL Neptune Cycle 33 (observed 2026-08-31 03:55 UT to 2026-09-01 18:04 UT), rotation A (2026-08-31 04:00 to 18:29 UT). The shipped map is a FITS composite (see "Color: what is used" above); the color preview, listed for its checksum only, is of F467M (blue), F547M (green) and F657N (red): `hlsp_opal_hst_wfc3-uvis_neptune-2026a_f467m-f547m-f657n_v1_globalmap.tif` (721×361, 789,926 bytes, SHA-256 `6a4d8be60f3eb81dbf06d332e9cc4c19ba070931a16d59f30fbe63145003aeee`); header times from `…neptune-2026a_f657n_v1_globalmap.fits` (4 visits) |
| URL | https://archive.stsci.edu/hlsp/opal/opal-neptune-cycle-33 ; README https://archive.stsci.edu/missions/hlsp/opal/cycle33/neptune/hlsp_opal_hst_wfc3-uvis_neptune-2026_all_v1_readme.txt (SHA-256 `f97b4f9f57c8363419c7f59076ad6050341a2fdb21241420dbd3b9b495dd6101`) |
| License, credit | See the common section: CC BY 4.0; NASA, ESA, A. A. Simon, M. H. Wong (Hubble OPAL) |
| README statements | "equatorial and polar radii of 24764 and 24341 km"; "Each map was generated at the sub-earth longitude +/-90 at 2 pixels/deg resolution, between -90 and +90 deg planetographic latitude; this oversamples the data"; "Maps were mosaicked to cover 360 deg of longitude (left edge = 360 deg W. longitude, decreasing to the right)" |
| Longitude system | West longitude, left edge 360° W = 0° E, decreasing to the right: the column angle x equals the east longitude E. **The system is the older Neptune System III (Voyager radio rotation, 16.11 h), not the IAU 2015 model AstroCore uses.** Constants, from NAIF `pck00010.tpc` (https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00010.tpc, SHA-256 `59468328349aa730d18bf1f8d7e86efe6e40b75dfb921908f99321b3a7a701d2`; the IAU 2009 report values): `BODY899_POLE_RA = (299.36 0 0)`, `BODY899_POLE_DEC = (43.46 0 0)`, `BODY899_PM = (253.18 536.3128492 0)`, `BODY899_NUT_PREC_PM = (-0.48 ...)`, angle N = 357.85 + 52.316 T: W = 253.18° + 536.3128492°/day − 0.48° sin N. AstroCore's (IAU 2015, Archinal et al. 2018): W = 249.978° + 541.1397757°/day − 0.48° sin N. The visit geometry fits x = E with the 2009 System III to 0.43° (RMS edge mismatch; every visit's meridian within 1° of the plateau) and not with the 2015 model (4.30°). Direction: see the next row |
| East-west check | **Direction (decisive):** between rotation A (2026-08-31 04:00:57 UT) and B (2026-09-01 03:30:24 UT, 23.49 h later) the sub-Earth east longitude changes by −165.0° (2009 System III; −169.7° with the 2015 model); the visits are 105.1° apart, so the pattern repeats every 105°. The pattern shift measured in the 9 latitude bands with correlation ≥ 0.3 (3 of them within 3° of the median) is −61.5° (alias of −165.0° + 105.1° = −59.9°); residual −1.6°. The mirror image would give residual −16.4° (margin smaller than for Saturn and Uranus because 105° nearly divides the shift). Origin: computed visit meridians with the 2009 System III (light time 241 min, x = E): 262.9°, 157.8°, 52.7° and 307.7°; the mosaic's unmapped northern edge reaches farthest north on plateaus centered at about 264°, 157°, 53° and 308° |
| North-south check | The sub-Earth latitude on 2026-08-31 is −18.7° (computed), so the north is turned away: black north of about 68°N, complete to the south pole. `check_maps.py` tests that; the flipped map is rejected |
| Frame roll | **Applied:** the output longitudes are the map's plus **154.73°** (E in IAU 2015 = E in 2009 System III + W2009 − W2015, evaluated at the middle of the mosaic's observations, 2026-08-31 11:11 UT, at the time the light left Neptune: light time 241 min). The two models' prime meridians drift apart by 4.83°/day, so the 14 hours of the mosaic span 2.8° (156.15° at the first observation, 153.31° at the last): that is the roll's error. The result: Neptune's features sit where Hubble saw them in AstroCore's frame when the globe shows the emission time (the app takes no light time, so on the observation date itself the globe is turned by Neptune's light-time rotation, about 87° of IAU rotation, from Hubble's view). Computed by `opal_geometry.neptune_roll_deg` |
| Coverage | 11.9% of the source is black, the far north. The map counts fully up to an emission angle of 62° and fades out at 75°; between the visits' meridians that is farther south, so the edge is scalloped. A few faint bright cloud patches are about all that is visible at these wavelengths |
| The far north (added 2026-12-16, owner's request) | **A plain color, not a picture:** the mosaic's own average from 20°N to 35°N (R, G, B = 59, 147, 205). More than half of the color is plain north of 27°N to 49.5°N, depending on longitude, on average 44°N (`complete_neptune` in `prepare_maps.py`). No usable picture was found: the sub-Earth latitude has been negative since about 1964 and stays so until about 2045 (computed from the IAU pole), so Hubble has only seen the north at a grazing angle or not at all. Voyager 2 flew over the north in 1989, but the Sun stood over 23°S, so it was night north of about 67°N, and the rest was near the edge of the sunlit disk |
| Output | 88,868 bytes, SHA-256 `81c171b6860e54564f5097397de793f19323a92f701322514f8241e6c489e31d` |

## Moons of other planets: io.jpg, europa.jpg, ganymede.jpg, callisto.jpg, titan.jpg, triton.jpg

Added 2026-12-16 (`prepare_maps.py moons`). All come from USGS Astrogeology GeoTIFFs in simple cylindrical projection on a sphere, with planetocentric
latitude and columns increasing to the east. Europa, Ganymede, Callisto and Titan start at longitude 0 and are rolled by half a turn. Product pages
that say "Positive West" mean the printed longitudes, not the order of the columns: named features are where the Gazetteer has them
(`check_maps.py`). Each is averaged down to 4096x2048 (2.2 to 4 km per pixel). A dark line one pixel wide where Europa's and Ganymede's files begin and end
is mended. The moons turn by the IAU 2015 models (AstroCore `BodyRotations`), checked against JPL Horizons within 0.02 degrees.

## io.jpg

| | |
|---|---|
| Product | Io Galileo SSI / Voyager Color Merged Global Mosaic 1km: `Io_GalileoSSI-Voyager_Global_Mosaic_ClrMerge_1km.tif` (SHA-256 `135f88cb645bfdb4e045b380971ab2ba14e230590c96c9c86cfe7310fda881ac`), https://planetarymaps.usgs.gov/mosaic/Io_GalileoSSI-Voyager_Global_Mosaic_ClrMerge_1km.tif |
| Product page | https://astrogeology.usgs.gov/search/map/io_galileo_ssi_voyager_color_merged_global_mosaic_1km |
| Terms | Access constraints "public domain", use constraints "None" |
| Credit in the app | USGS Astrogeology Science Center; NASA/JPL (Voyager, Galileo) |
| Pictures and colors | Galileo color (756 nm, green, violet) laid over sharper black-and-white Galileo and Voyager pictures. More than 20 years lie between the two missions, and the page warns that some places changed in between |
| Gaps | None; the product fills the last 5 degrees around the poles by interpolation |
| Output | 895,271 bytes, SHA-256 `dec1d01ba170b471354c30f66a5e7841edd0e5131e1999c9046495d078e19632` |

## europa.jpg

| | |
|---|---|
| Product | Europa Voyager - Galileo SSI Global Mosaic 500m: `Europa_Voyager_GalileoSSI_global_mosaic_500m.tif` (SHA-256 `a323f0c9ccb47d5af9902ea8297fe81f9a9708795645b80801f103c3f7c9a624`), https://planetarymaps.usgs.gov/mosaic/Europa_Voyager_GalileoSSI_global_mosaic_500m.tif |
| Product page | https://astrogeology.usgs.gov/search/map/europa_voyager_galileo_ssi_global_mosaic_500m |
| Terms | Access and use constraints "None" |
| Credit in the app | USGS Astrogeology Science Center; NASA/JPL (Voyager, Galileo) |
| Pictures and colors | Black and white; source pictures from 200 m to 20 km per pixel |
| Gaps | 0.5% of the globe, around the south pole, is black |
| Output | 1,567,314 bytes, SHA-256 `e09b3626bf8ad98b09e8b8f7a80b9d14116f96ab6272cf292abb133fee4f2aec` |

## ganymede.jpg

| | |
|---|---|
| Product | Ganymede Voyager - Galileo SSI color mosaic, 1435 m: `Ganymede_Voyager_GalileoSSI_Global_ClrMosaic_1435m.tif` (SHA-256 `da47087e75bc530456d8206d5100ad3c687706353700b0cb44a8400957005a33`), https://planetarymaps.usgs.gov/mosaic/Ganymede_Voyager_GalileoSSI_Global_ClrMosaic_1435m.tif |
| Product page | https://astrogeology.usgs.gov/search/map/ganymede_voyager_galileo_ssi_global_mosaic_1km |
| Terms | Access constraints "public domain", use constraints "None" (the page of the black-and-white 1 km version, which also describes the color; no page for the color file was found) |
| Credit in the app | USGS Astrogeology Science Center; NASA/JPL (Voyager, Galileo) |
| Pictures and colors | Red is 991 nm (infrared), green 559 nm, blue 413 nm from Galileo. From 210 to 250 degrees west the color is Voyager 2's, with red worked out from the other two |
| Gaps | 0.4% of the globe, near the poles, is black |
| Output | 1,418,515 bytes, SHA-256 `0c59c07fc103440b9ccfa6e6e69727d736abe72f001c4e95d37bf8febb6856b4` |

## callisto.jpg

| | |
|---|---|
| Product | Callisto Galileo/Voyager Global Mosaic 1km: `Callisto_Voyager_GalileoSSI_global_mosaic_1km.tif` (SHA-256 `e1f0bd2e0e05de605d067d6b5f5ededddaf31ca6c064562a1ca770f15a7dbaa3`), https://planetarymaps.usgs.gov/mosaic/Callisto_Voyager_GalileoSSI_global_mosaic_1km.tif |
| Product page | https://astrogeology.usgs.gov/search/map/callisto_galileo_voyager_global_mosaic_1km |
| Terms | Access constraints "public domain", use constraints "None" |
| Credit in the app | USGS Astrogeology Science Center; NASA/JPL (Voyager, Galileo) |
| Pictures and colors | Black and white; source pictures from 400 m to 60 km per pixel |
| Gaps | 0.9% of the globe, near the south pole, is black |
| Output | 1,352,585 bytes, SHA-256 `cd7c5c24db195e84a973eb230ba4ba8bb99b8e2b2cf20fbb7776b50ec98a3300` |

## titan.jpg

| | |
|---|---|
| Product | Titan Cassini ISS Global Mosaic 4005m (PIA19658, June 2015): `Titan_ISS_P19658_Mosaic_Global_4km.tif` (SHA-256 `ca0fe5f6f9bdba1b6d03245969a42336a010ddc17d636e5e06fffa939d10ca83`), https://planetarymaps.usgs.gov/mosaic/Titan_ISS_P19658_Mosaic_Global_4km.tif |
| Product page | https://astrogeology.usgs.gov/search/map/titan_cassini_iss_global_mosaic_4005m |
| Terms | Access constraints "None", use constraints "Please cite authors" |
| Credit in the app | NASA/JPL-Caltech/SSI (Cassini ISS); USGS Astrogeology Science Center |
| Pictures and colors | Infrared, 938 nm, where the haze lets light through; pictures up to April 2014 |
| Gaps | The product page says that 3 to 5% of the surface, in the northern middle latitudes, is missing. In the map about 1% is a flat gray patch there; the caption says so |
| When it shows | Only with "Feature names" on. Otherwise Titan is a plain orange ball (`0xD9A54E`, chosen by eye): its haze is all that the eye or Voyager 1 could see |
| Output | 1,048,241 bytes, SHA-256 `a2af0c5d9f3fe53b7f1e10eb1d2f63e8e7901f4f92a6439db26127a593b1b556` |

## triton.jpg

| | |
|---|---|
| Product | Triton Voyager 2 Global Color Mosaic 600m (PIA18668, Paul Schenk, Lunar and Planetary Institute, 2014): `Triton_Voyager2_ClrMosaic_GlobalFill_600m.tif` (SHA-256 `f20ed332e85df469725629b81d3a73ad026897fe561ec59d6245d249a09507db`), https://planetarymaps.usgs.gov/mosaic/Triton_Voyager2_ClrMosaic_GlobalFill_600m.tif |
| Product page | https://astrogeology.usgs.gov/search/map/triton_voyager_2_global_color_mosaic_600m |
| Terms | Access constraints "public domain", use constraints "Please cite authors" |
| Credit in the app | NASA/JPL (Voyager 2); Paul Schenk (Lunar and Planetary Institute); USGS Astrogeology Science Center |
| Pictures and colors | Orange, violet and ultraviolet pictures from Voyager 2, shown as red, green and blue |
| Gaps | Much of the north is black in the source (33% of the globe): the edge is at about 44°N near longitude 0 and between 0° and 12°N over half of all longitudes. In August 1989 the Sun stood over 45°S, so only north of 45°N (15% of the globe) was dark all day; the rest was out of good view. Here it has one plain color, 115, 112, 107, the map's average from 0 to 20°N, with a soft edge; the caption and a note in the view say so |
| The sharp side | Over it lies the Triton Voyager 2 Global Color Orthomosaic 600m (PIA00317, 1998; `Triton_Voyager2_Orthographic_RGB_Mosaic_600m.tif`, SHA-256 `cd64c7dfe1e9df58ea10a0941aedf5589b51b1b055c273aa00651bff79d3047e`; https://astrogeology.usgs.gov/search/map/triton_voyager_2_global_color_orthomosaic_600m; use constraints "Public domain"), one view from above 18°N, 15°E, unwrapped onto the map: 25% of the globe. It keeps some of the shading of the low Sun |
| Changed colors | Outside the sharp side the colors of the 2014 map are noisy (green and purple patches). Only its light and dark are kept, in the average color of the sharp side |
| Output | 652,356 bytes, SHA-256 `69b6e60bbc25e4dab672cd0989807de2278194472f779c996ce31b37b63cd0c0` |

## Saturn's middle-sized moons: mimas.jpg, enceladus.jpg, tethys.jpg, dione.jpg, rhea.jpg, iapetus.jpg

Added 2026-12-30 (`prepare_maps.py small`). The maps are JPEG pictures from NASA's Photojournal (November 4, 2014), made by Paul Schenk (Lunar and Planetary Institute) from
Cassini's pictures of its first ten years at Saturn. The pages say that the colors are "enhanced, or broader, relative to human vision", from ultraviolet to infrared. They do not name the filters,
the projection, the zero of longitude or the kind of latitude. Those were measured on 2026-12-30 with the craters of the USGS Gazetteer (34 to 77 for each moon; east longitude, planetocentric
latitude), by looking for the shift at which the craters' rims in the map lie on the circles of the Gazetteer:

- **Longitude:** the left edge is 0, and east is to the right. Tethys, Dione, Rhea, Enceladus and Iapetus fit within half a degree and are left as they are.
- **Mimas is 5.0 degrees off** (±0.3): its craters lie too far west, the large crater Herschel at 243° instead of 248.2° east. The map here is turned by 5 degrees. Four of them
  are explained: between its reports of 2006 and 2009 the IAU moved Mimas's zero of longitude by 4 degrees (W from 337.46 to 333.46, both in NAIF's pck00010.tpc). The fifth is not.
- **Latitude is planetographic.** The tangents of the latitudes in the map are larger than the Gazetteer's by a factor of 1.19 for Mimas, 1.09 for Enceladus, 1.10 for Tethys, 1.02 for Dione and Rhea and 1.12
  for Iapetus. Planetographic latitude with the longest and the polar radius (IAU 2015) gives 1.189, 1.068, 1.047, 1.014, 1.007 and 1.097. The rows are converted with these. That moves places by up to 4.9 degrees on Mimas and 0.2
  on Rhea. What is left over is less than about a degree and a half; some of the Gazetteer's own places are no better (Seveki on Rhea is 3 degrees from its crater in the map).

A few dark or empty rows and columns at the edges of the files get a copy of the nearest good one. The maps are averaged down to 4096x2048 (JPEG quality 70). The moons turn by the IAU 2015 models
(AstroCore `BodyRotations`), which agree with JPL Horizons within 0.001 degrees. The app draws them as spheroids: the two radii along the equator, which differ by 0.2% (Rhea) to 5.6% (Mimas), are averaged.

## mimas.jpg

| | |
|---|---|
| Product | PIA18437, "Color Maps of Mimas - 2014": `PIA18437.jpg`, 200 m per pixel (SHA-256 `303d5653875d507e8859a26d0afdedd0173c7d4e691f27c3266ca63d1aa4f97f`), https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia18437/PIA18437.jpg |
| Product page | https://www.jpl.nasa.gov/images/pia18437-color-maps-of-mimas-2014 |
| Terms | The page names only the credit. JPL's image use policy (https://www.jpl.nasa.gov/jpl-image-use-policy/, read 2026-12-30): any use without asking, with the credit; pictures owned by others, as noted in their captions, only for journalism, education and personal use unless the owner agrees. The credit names two institutes beside NASA and JPL-Caltech; no caption says that they own the picture |
| Credit in the app | NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk) |
| Pictures and colors | Cassini, 2004 to 2014. A band along the equator is brighter in ultraviolet light and looks bluish. It lies where electrons caught in Saturn's magnetic field should strike the ice |
| Gaps | None. Rows mended at the top and bottom, and columns at the left and right: 1, 3, 2 and 0 |
| Output | 914,722 bytes, SHA-256 `51eb637548ccc9113eddaf3ae5aa3c36dfd348d35e0fe6627fc82b0066416ca4` |

## enceladus.jpg

| | |
|---|---|
| Product | PIA18435, "Color Maps of Enceladus - 2014": `PIA18435.jpg`, 100 m per pixel (SHA-256 `5b60d0161efd659f6d95281559ad4b30826fd02ee72944dbb3f8b7679f65ed4d`), https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia18435/PIA18435.jpg |
| Product page | https://www.jpl.nasa.gov/images/pia18435-color-maps-of-enceladus-2014 |
| Terms | The page names only the credit. JPL's image use policy (https://www.jpl.nasa.gov/jpl-image-use-policy/, read 2026-12-30): any use without asking, with the credit; pictures owned by others, as noted in their captions, only for journalism, education and personal use unless the owner agrees. The credit names two institutes beside NASA and JPL-Caltech; no caption says that they own the picture |
| Credit in the app | NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk) |
| Pictures and colors | Cassini, 2004 to 2014. Young cracks are brighter in ultraviolet light and look blue-green. The other differences are thought to come from how thick the fallen ice dust lies |
| Gaps | None. Rows mended at the top and bottom, and columns at the left and right: 7, 12, 1 and 0 |
| Output | 1,861,327 bytes, SHA-256 `efc68288d94d90c035eaa259cfe733c24bec8285649efcdaf75099eed8e7c2dc` |

## tethys.jpg

| | |
|---|---|
| Product | PIA18439, "Color Maps of Tethys - 2014": `PIA18439.jpg`, 250 m per pixel (SHA-256 `aa3c249de2432699157638dae11c6f5c5e22c3dda94dd803af8666269f1a3da4`), https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia18439/PIA18439.jpg |
| Product page | https://www.jpl.nasa.gov/images/pia18439-color-maps-of-tethys-2014 |
| Terms | The page names only the credit. JPL's image use policy (https://www.jpl.nasa.gov/jpl-image-use-policy/, read 2026-12-30): any use without asking, with the credit; pictures owned by others, as noted in their captions, only for journalism, education and personal use unless the owner agrees. The credit names two institutes beside NASA and JPL-Caltech; no caption says that they own the picture |
| Credit in the app | NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk) |
| Pictures and colors | Cassini, 2004 to 2014. The trailing side is darker, which is thought to come from particles and radiation in Saturn's magnetic field; the leading side is coated with ice dust from the E ring. The bluish band is like that of Mimas |
| Gaps | None. Rows mended at the top and bottom, and columns at the left and right: 11, 4, 0 and 0 |
| Output | 1,543,167 bytes, SHA-256 `d328650109c8603bd47f0eb67ae1422477c8297c2368b0bfef024991cea797d8` |

## dione.jpg

| | |
|---|---|
| Product | PIA18434, "Color Maps of Dione - 2014": `PIA18434.jpg`, 250 m per pixel (SHA-256 `5e885d0e3bac1e1ee36934063d5c9cdf609dc10ad44677cba31bc9e703b674ff`), https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia18434/PIA18434.jpg |
| Product page | https://www.jpl.nasa.gov/images/pia18434-color-maps-of-dione-2014 |
| Terms | The page names only the credit. JPL's image use policy (https://www.jpl.nasa.gov/jpl-image-use-policy/, read 2026-12-30): any use without asking, with the credit; pictures owned by others, as noted in their captions, only for journalism, education and personal use unless the owner agrees. The credit names two institutes beside NASA and JPL-Caltech; no caption says that they own the picture |
| Credit in the app | NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk) |
| Pictures and colors | Cassini, 2004 to 2014. The trailing side is darker, as that of Tethys |
| Gaps | None. Rows mended at the top and bottom, and columns at the left and right: 1, 1, 0 and 0 |
| Output | 1,309,682 bytes, SHA-256 `a051b18a080198f06d0b7d47d05dff1b9abcb4dea34af051318cc3e6b5229fa6` |

## rhea.jpg

| | |
|---|---|
| Product | PIA18438, "Color Maps of Rhea - 2014": `PIA18438.jpg`, 400 m per pixel (SHA-256 `4a3f4c5cca6ec558a6dcd664ee818dd700df527fc07fe623d1c56d4e2ae81bc4`), https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia18438/PIA18438.jpg |
| Product page | https://www.jpl.nasa.gov/images/pia18438-color-maps-of-rhea-2014 |
| Terms | The page names only the credit. JPL's image use policy (https://www.jpl.nasa.gov/jpl-image-use-policy/, read 2026-12-30): any use without asking, with the credit; pictures owned by others, as noted in their captions, only for journalism, education and personal use unless the owner agrees. The credit names two institutes beside NASA and JPL-Caltech; no caption says that they own the picture |
| Credit in the app | NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk) |
| Pictures and colors | Cassini, 2004 to 2014. The trailing side is darker, as that of Tethys |
| Gaps | None. Rows mended at the top and bottom, and columns at the left and right: 2, 9, 4 and 0 |
| Output | 1,685,486 bytes, SHA-256 `7f5dc7201522321c717b6fe90caeda8e95ea6c52c99889e3934b96bf35c310c9` |

## iapetus.jpg

| | |
|---|---|
| Product | PIA18436, "Color Maps of Iapetus - 2014": `PIA18436.jpg`, 400 m per pixel (SHA-256 `6e0e1d17a50343d9176912d047392c4f7cd67c48bdb30789918a4ff24d9f683b`), https://assets.science.nasa.gov/content/dam/science/psd/photojournal/pia/pia18/pia18436/PIA18436.jpg |
| Product page | https://www.jpl.nasa.gov/images/pia18436-color-maps-of-iapetus-2014 |
| Terms | The page names only the credit. JPL's image use policy (https://www.jpl.nasa.gov/jpl-image-use-policy/, read 2026-12-30): any use without asking, with the credit; pictures owned by others, as noted in their captions, only for journalism, education and personal use unless the owner agrees. The credit names two institutes beside NASA and JPL-Caltech; no caption says that they own the picture |
| Credit in the app | NASA/JPL-Caltech/Space Science Institute/Lunar and Planetary Institute (Cassini; Paul Schenk) |
| Pictures and colors | Cassini, 2004 to 2014. The page says nothing about the dark side. It is real, not a gap |
| Gaps | None. Rows mended at the top and bottom, and columns at the left and right: 1, 7, 0 and 0 |
| Output | 863,082 bytes, SHA-256 `f0f4087168d35233463bd3fa1ab35efe09d195f998d8223f4b69b86c76c78f34` |

## charon.jpg

| | |
|---|---|
| Product | Charon New Horizons Global Mosaic 300m: `Charon_NewHorizons_Global_Mosaic_300m_Jul2017_8bit.tif` (12693 x 6347, SHA-256 `4a874809e0a33a851cd026b8e4647f5875ed15807e677d413812367509564b00`), https://planetarymaps.usgs.gov/mosaic/Charon_NewHorizons_Global_Mosaic_300m_Jul2017_8bit.tif |
| Product page | https://www.usgs.gov/media/images/charon-new-horizons-global-mosaic-300m |
| Terms | "Public Domain." |
| Credit in the app | New Horizons Team: NASA/JHU APL/SwRI/LPI; USGS Astrogeology |
| Conventions | Simple cylindrical on a sphere of 606 km, center 0, east to the right (from the file). The craters of the Gazetteer lie where they should. Longitude 0 faces Pluto |
| Pictures and colors | Black and white, from the flyby of July 14, 2015. Sharp from about 75° west to 75° east (measured in the map), and more and more blurred toward 180°, the side that was only seen from far away |
| Gaps | The south, from about 30° to 37°S on, was dark and is black: 27% of the globe |
| Output | JPEG quality 75, shades of gray. 636,883 bytes, SHA-256 `8bd09e08779ec0c812a12f0fd1c61e3bc99f825af693925b7ff6a168e97f6b2b` |

## vesta.jpg and ceres.jpg

The two large worlds that Dawn went to. They are not globes of the app's catalog: Vesta's map lies on its measured shape, and that of Ceres on a smooth one (`ShapeRenderer`, `SmallWorldCatalog`).

| | |
|---|---|
| Sources | Vesta: "Vesta Dawn FC HAMO Global Mosaic 60m", https://planetarymaps.usgs.gov/mosaic/Vesta_Dawn_FC_HAMO_Mosaic_Global_74ppd.tif (26704 x 13352, 356,659,263 bytes, SHA-256 `e7a5dab2924ed590947230e70b11fd42e61e6582f94c01180ddb64b3a9f86ff4`). Ceres: "Ceres Dawn FC Global Mosaic 140m", https://asc-pds-services.s3.us-west-2.amazonaws.com/mosaic/Ceres_Dawn_FC_DLR_global_59ppd_Feb2016.cub (21093 x 10546, 224,158,431 bytes, SHA-256 `d384bd5d58305948e06085875042243987b1a0b2d7fee5a0199794132d5fd3b4`). Both downloaded 2026-12-20. |
| Pages | https://astrogeology.usgs.gov/search/map/vesta_dawn_fc_hamo_global_mosaic_60m and https://astrogeology.usgs.gov/search/map/ceres_dawn_fc_global_mosaic_140m |
| Made by | DLR, from the pictures of Dawn's framing camera: Roatsch et al. (2012), doi:10.1016/j.pss.2012.08.021 (Vesta), and Roatsch et al. (2016), doi:10.1016/j.pss.2016.05.011 (Ceres) |
| License | USGS Astrogeology's products are in the public domain; the pages ask: "Please cite authors". NASA material: see the guidelines under earth.jpg. Credit: NASA/JPL-Caltech/UCLA/MPS/DLR/IDA |
| Conventions | Simple cylindrical, planetocentric latitude on a sphere (255 and 470 km), positive east, center 0 |
| Vesta's longitudes | Vesta has had two zeros. The page: "shifted 150 degrees eastward (such that Claudia crater is located at 146E) to match the IAU-approved Claudia Double Prime system". The app's shape and spin of Vesta have the same one. Checked: the relief of the shape and the light and shade of the map agree best with no shift (correlation 0.40; at most 0.12 for any other shift over 4 degrees, or mirrored), and the crater Marcia is a hole 6 km deep in the shape where the map and the Gazetteer have it. |
| Steps | Exact box average to 4096 x 2048. Black and white, as delivered, with no change of brightness. JPEG quality 75 and 56, to keep the two within 2.4 MB |
| Black areas | Vesta's far north (two thirds of the ground beyond 75 degrees) and the far south of Ceres (nearly all beyond 85 degrees) were in darkness, and so were single deep places nearer to the equator: 3% of each globe in all. During a mission the app says so when 5% of what is in view is black |

## Venus clouds: no cloud map is shipped

With "Feature names" off Venus is a plain pale-yellow ball (the owner's decision, 2026-12-08); with names on it shows the Magellan radar
surface (venus-radar.jpg). The spec asked for an Akatsuki UVI 365 nm longitude-latitude map (JAXA DARTS, dataset `darts:vco-00016`, "Venus
Climate Orbiter Akatsuki UVI Level3 dataset: Map data", v1.1, 2010-12-09 to 2023-12-02, https://darts.isas.jaxa.jp/en/datasets/darts:vco-00016).
It was found and examined, and was not used, for these reasons:
- **No global map exists.** The product is one map per image (`uvi_<date>_<time>_365_l3b_v21.nc`, about 12 MB each, an image about every 2 h, 2880×1440,
  NetCDF-4). The file examined (2018-11-27 07:04 UT, orbit r0100) has valid data over 45% of the grid. DARTS lists no global composite. A global
  cloud map would have to be a mosaic built from many images (choice of images, compensation for the clouds' rotation to a common time,
  limb and phase normalization): our own derivation, not a published product.
- **No single super-rotation period.** The cloud-top rotation is "roughly 4 to 5 days" in the Akatsuki literature (about 85 to 100 m/s,
  varying with year and method), so no one figure could be cited, and the Venus cloud rotation (`VenusClouds`) was removed.
- License, for the record: the dataset's `00readme.txt` says it is distributed "under 'ISAS Data Policy' ... compatible with Creative
  Commons Attribution 4.0 International License (CC BY 4.0)". Longitude: the algorithm document (`vco_l3_algorithm_v01.pdf`) uses the
  IAU_VENUS frame and the variable document gives `degrees_east` (east-positive in the Venus body-fixed frame at the image time).

## The Sun: white-light pictures, downloaded for the clock's date (not shipped)

No Sun picture is shipped in the app; two small reference pictures (one SOHO/MDI, one SDO/HMI) are in the test data, `tests/SolarSystem3D.Tests/Data/Sun/`, with their credit lines in the README there. When the Sun is at least 24 px across, the app downloads the white-light (continuum) picture nearest the
clock's hour from Helioviewer and caches it in `%LOCALAPPDATA%\SolarSystem3D\SunPictures` (at most 100 MB, least recently used
dropped). Requests carry only a date and image settings. Code: `src/SolarSystem3D.Core/Sun/` and `src/SolarSystem3D.Desktop/Scene/SunPicture.cs`.
Pages were read on 2026-12-08.

| | |
|---|---|
| Service | Helioviewer API v2 (https://api.helioviewer.org/docs/v2/), `getClosestImage` (picture time and disk geometry) and `takeScreenshot` (1024×1024 PNG at 2.4″ per pixel, centered on the Sun, `display=true`, `watermark=false`). Sources: SOHO/MDI continuum (`sourceId` 7, 1996-05-19 to 2011-01-11) and SDO/HMI continuum (`sourceId` 18, from 2010-12-06), as listed on the API's Data Sources page (https://api.helioviewer.org/docs/v2/appendix/data_sources.html: "7 MDI Int SOHO MDI Continuum", "18 HMI Int SDO HMI Continuum") |
| Helioviewer terms | No terms of use, credit line, API key or published rate limit were found on the API documentation pages, helioviewer.org's About dialog (https://helioviewer.org/, "About Helioviewer.org", last updated 2026-11-16, version 5.0.1) or the project's GitHub README (https://github.com/Helioviewer-Project/helioviewer.org). What they say: "Helioviewer.org is part of the Helioviewer Project, an open-source project for the visualization of solar and heliospheric data. The Helioviewer Project is funded by ESA and NASA." The About dialog lists "Rate-Limit - API level rate-limiting by Nikola Posa" among its tools, so the server limits request rates, but no limit is stated; the screenshot page asks callers to "cache the response if you simply intend to serve exactly the same screenshot to multiple users". The code is under the Mozilla Public License ("Helioviewer.org is licensed under the Mozilla Public License"); we use the service, not the code. The app sends at most one download at a time, only after the clock has been still for a second, caches every picture, and waits 60 s after a failure (`SunDownloadPolicy`) |
| SDO/HMI credit and terms | https://sdo.gsfc.nasa.gov/data/rules.php: "SDO images and movies are not copyrighted unless explicitly noted." "The use of SDO images for non-commercial purposes and public education and information efforts is strongly encouraged" and "requires no expressed authorization." Requested credit: "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams." |
| SOHO/MDI credit and terms | https://soho.nascom.nasa.gov/data/summary/copyright.html: "The use of SOHO images or data for public education efforts and non-commercial purposes is strongly encouraged and requires no expressed authorization." Requested credit: "Courtesy of SOHO/[instrument] consortium. SOHO is a project of international cooperation between ESA and NASA.", here with the instrument MDI. (A shorter credit, "SOHO (ESA & NASA)", is also accepted there) |
| Credit shown in the app | The line of the spacecraft whose picture is shown, then "Picture served by Helioviewer.org (the Helioviewer Project, funded by ESA and NASA)." (`SunCaption.Credit`). No credit shows while the plain Sun is drawn |
| Processing | The PNG is gray (R = G = B). Its disk center is (511.5, 511.5) px and its radius `rsun × scale / 2.4` px (`SunPictureInfo.RadiusPx`); for 2024-05-10 12:00 UTC the measured disk is centered at (511.6, 511.6) with radius 400.0 px against 399.9 px computed. Each picture is divided by its median brightness at each distance from the center (removing the limb darkening), wrapped onto a 2048×1024 Carrington-longitude map for Earth's view at the picture's time (B0 and L0 from the IAU Sun rotation model, with light-time), used to 75° from the Earth-facing point with a 10° blend to plain, and tinted with the app's Sun color. The app then draws its own limb darkening on top (Cox 2000, see `LimbDarkening`) |
| Orientation check | The pictures are solar north up (no flip, no mirror), checked against NOAA's Solar Region Summaries (SRS) and, for 2003, the Debrecen Photoheliographic Data (DPD), by measuring the largest sunspot group in each reference picture (test `SunNorthUpTests`). 2003-10-28 (SOHO/MDI): within 3° of the SRS (3° tolerance; the longitude is 2.28° off, because the SRS gives preliminary, whole-degree positions) and, against the independent DPD position of the same group, +0.08° latitude and −0.28° longitude. 2024-05-10 (SDO/HMI): against the SRS only (DPD has no 2024 file), −0.52° latitude and −1.19° longitude. The app's drawing also agrees with the source picture (six sunspot groups to 0.005 of the solar radius, rms, after a best-fit rotation of 6.56° against 6.54° predicted between solar and ecliptic north; a mirrored fit is 80 times worse) |
| Not checked | DPD is one observatory's measurement and was not checked against a third catalog; 2024 has the SRS check only |

## Feature names (src/SolarSystem3D.Core/Data/Embedded/Features/)

Made by `tools/maps/prepare_features.py`. Columns `name lat lon_east diameter_km type key`; planetocentric latitude,
east longitude in (−180, 180].

### moon.tsv, mars.tsv, mercury.tsv, venus.tsv and pluto.tsv: USGS Gazetteer of Planetary Nomenclature

| | |
|---|---|
| Source | Gazetteer of Planetary Nomenclature (IAU WGPSN and USGS Astrogeology), https://planetarynames.wr.usgs.gov/GIS_Downloads: `MOON_nomenclature_center_pts.zip` (LOLA 2011 control network) and `MARS_nomenclature_center_pts.zip` (MDIM 2.1 control network), from `https://asc-planetarynames-data.s3.us-west-2.amazonaws.com/`. Regenerated nightly; downloaded 2026-12-08 |
| License | The metadata in each zip (`metadata_nomenclature_points_<BODY>.xml`): use constraints "Public domain."; data credit "International Astronomical Union (IAU) and United States Geologic Survey (USGS)" |
| Conventions | GIS Downloads page: KML files "are in east longitude, planetocentric latitude"; all bodies are treated as spheres except Mars. Target Coordinate Systems page: Moon "Planetographic, +East, -180 - 180" (a sphere, so the same as planetocentric); Mars "Planetocentric, +East, 0 - 360" (MDIM 2.1). The shapefiles hold `center_lon` 0..360 east for both bodies (e.g. Copernicus 339.92, Olympus Mons 226.20; the Mars KML, stated planetocentric east, gives Olympus Mons −133.8025, 18.6528, the same point). Longitudes are wrapped to (−180, 180] |
| Moons of other planets | io.tsv, europa.tsv, ganymede.tsv, callisto.tsv, titan.tsv and triton.tsv: same source, license and selection (`IO_`, `EUROPA_`, `GANYMEDE_`, `CALLISTO_`, `TITAN_` and `TRITON_nomenclature_center_pts.zip`, downloaded 2026-12-16), with a few key features each (`MOON_OF_PLANET_KEYS` in `prepare_features.py`). `center_lon` is east, 0..360 (Pele 104.7, where the map has its red ring) |
| Smaller moons | mimas.tsv, enceladus.tsv, tethys.tsv, dione.tsv, rhea.tsv, iapetus.tsv and charon.tsv: same source, license and selection (`MIMAS_` to `CHARON_nomenclature_center_pts.zip`, downloaded 2026-12-30). A name that is in the list in two pieces (Eurotas Chasmata and Arpi Fossae on Dione) has the place of the larger one |
| Vesta and Ceres | vesta.tsv and ceres.tsv: same source, license and selection (`VESTA_` and `CERES_nomenclature_center_pts.zip`, downloaded 2026-12-20). Vesta's longitudes are those of the IAU (Claudia at 146° east), as in the map |
| Stage 2 bodies | Same source (`MERCURY_`, `VENUS_` and `PLUTO_nomenclature_center_pts.zip`, downloaded 2026-12-08; every feature in each is "Adopted by IAU") and the same metadata license ("Public domain."). The GIS Downloads page: "The images and KML files are in east longitude, planetocentric latitude. All bodies are cartographically treated as spheres, except Mars, which means there is no difference between a planetocentric and planetographic latitude system." The Target Coordinate Systems page lists Venus and Pluto as "Planetocentric, +East, 0 - 360" and Mercury as "Planetographic, +West, 0 - 360" for the database itself; the shapefiles' `center_lon` is east, 0..360, for all three (Mercury: Caloris Planitia 161.98, Rachmaninoff 57.37; Venus: Maxwell Montes 3.3; Pluto: Sputnik Planitia 178.69; the maps' bright features agree, see `check_maps.py`), so no flip is applied |
| Selection | Features with approval "Adopted by IAU" (every feature in both files). The 30 largest by `diameter`, plus key features (key = 1). Moon: Mare Tranquillitatis, Mare Imbrium, Tycho, Copernicus, Mare Crisium, Oceanus Procellarum, and the Apollo landing sites. Mars: Olympus Mons, Valles Marineris, Hellas Planitia, Tharsis Montes, Syrtis Major Planum, Utopia Planitia, Gale, Jezero. Names keep the Gazetteer's diacritics; types are the Gazetteer's descriptor text. Mercury: Caloris Planitia, Rachmaninoff, Rembrandt, Beethoven. Venus: Maxwell Montes, Ishtar Terra, Aphrodite Terra, Beta Regio, Lakshmi Planum. Pluto: Sputnik Planitia, Tombaugh Regio, Wright Mons and Belton Regio. **Cthulhu Macula is not in the Gazetteer** (an informal New Horizons name, not adopted), so it is dropped; Belton Regio (9.21°S, 91.42°E), the adopted name for that dark region, is a key feature instead |

Apollo landing sites: Apollo 11 is the Gazetteer's "Statio Tranquillitatis" (shown as "Statio Tranquillitatis
(Apollo 11)"). The Gazetteer has no names for the other landing sites, so Apollo 12, 14, 15, 16 and 17 use NASA
NSSDCA, "Apollo Landing Site Coordinates" (https://nssdc.gsfc.nasa.gov/planetary/lunar/lunar_sites.html, last
updated 06 March 2017): lunar module positions "determined from Lunar Reconnaissance Orbiter images", Wagner et al.,
Icarus 283, 92–103 (2017). Apollo 13 did not land. NASA material; see the NASA guidelines under earth.jpg.

### earth.tsv: continents and oceans

| | |
|---|---|
| Source | Natural Earth 1:110m physical, v5.1.2: `ne_110m_geography_regions_polys` (the 7 features of class Continent) and `ne_110m_geography_marine_polys` (class ocean; North and South Pacific, and North and South Atlantic, are merged), from `https://raw.githubusercontent.com/nvkelso/natural-earth-vector/v5.1.2/geojson/` |
| License | https://www.naturalearthdata.com/about/terms-of-use/: "All versions of Natural Earth raster + vector map data found on this website are in the public domain." Optional credit: "Made with Natural Earth." |
| Method | Natural Earth has no label points for continents and oceans, so each label point is computed from its polygons: rasterized on a 0.5° grid, the inside cell farthest (great-circle) from the polygons' edge. Its WGS 84 geodetic latitude is converted to geocentric. `diameter_km` is the diameter of a circle with the polygons' area (sphere, R 6371 km): an approximate extent, used only for ordering |
