# Globe maps and feature names: sources and credits

All the maps share one format: JPEG (quality 85), 4096×2048, equirectangular, east-positive longitude, left edge
−180°, top edge +90°, planetocentric latitude. They are made by `tools/maps/prepare_maps.py` and checked by
`tools/maps/check_maps.py` (see `tools/maps/README.md`). Stage 1 maps: earth, moon, mars. Stage 2 maps: mercury, venus-radar, pluto (and, in a later task, the others). Sources were
read on 2026-12-08.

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

## Feature names (src/SolarSystem3D.Core/Data/Embedded/Features/)

Made by `tools/maps/prepare_features.py`. Columns `name lat lon_east diameter_km type key`; planetocentric latitude,
east longitude in (−180, 180].

### moon.tsv, mars.tsv, mercury.tsv, venus.tsv and pluto.tsv: USGS Gazetteer of Planetary Nomenclature

| | |
|---|---|
| Source | Gazetteer of Planetary Nomenclature (IAU WGPSN and USGS Astrogeology), https://planetarynames.wr.usgs.gov/GIS_Downloads: `MOON_nomenclature_center_pts.zip` (LOLA 2011 control network) and `MARS_nomenclature_center_pts.zip` (MDIM 2.1 control network), from `https://asc-planetarynames-data.s3.us-west-2.amazonaws.com/`. Regenerated nightly; downloaded 2026-12-08 |
| License | The metadata in each zip (`metadata_nomenclature_points_<BODY>.xml`): use constraints "Public domain."; data credit "International Astronomical Union (IAU) and United States Geologic Survey (USGS)" |
| Conventions | GIS Downloads page: KML files "are in east longitude, planetocentric latitude"; all bodies are treated as spheres except Mars. Target Coordinate Systems page: Moon "Planetographic, +East, -180 - 180" (a sphere, so the same as planetocentric); Mars "Planetocentric, +East, 0 - 360" (MDIM 2.1). The shapefiles hold `center_lon` 0..360 east for both bodies (e.g. Copernicus 339.92, Olympus Mons 226.20; the Mars KML, stated planetocentric east, gives Olympus Mons −133.8025, 18.6528, the same point). Longitudes are wrapped to (−180, 180] |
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
