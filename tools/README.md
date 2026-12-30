# Catalog tools

These scripts regenerate the offline catalogs in `src/SolarSystem3D.Core/Data/Embedded/`.
The app doesn't need them at run time.

1. **`build_catalogs.py <out-dir>`** reads these files from the current folder:
   - `sats.html` from https://ssd.jpl.nasa.gov/sats/elem/
   - `phys.html` from https://ssd.jpl.nasa.gov/sats/phys_par/
   - `ast5k.json`: SBDB query `fields=spkid,full_name,a,e,i,om,w,ma,epoch,H,diameter,class&sb-kind=a&sb-ns=n&sort=H&limit=5000`
   - `neo.json`: the same fields with `sb-group=neo&sort=H&limit=500`
   - `com.json`: SBDB query `fields=spkid,full_name,q,e,i,om,w,tp,epoch,class,diameter&sb-kind=c`

   It writes `satellites.tsv`, `asteroids.tsv` and `comets.tsv`.

2. **`calibrate_satellites.py <satellites.tsv> <out.tsv>`** queries JPL Horizons for every moon at ten
   epochs from J2000 to 2026, then fits each moon's mean anomaly and rate (`M_fit_deg`, `n_fit_deg_d`)
   using exactly the same orbit model as `KeplerOrbit.ForSatellite`. Allow about 8 minutes.
   For strongly perturbed irregular moons (residual > 10°), it keeps JPL's mean period and fits only the phase.
   The epochs are at different hours on purpose: whole days apart, a rate that is wrong by a whole turn a day fits just as well.
   To fit only some moons and leave every other line as it is, add their numbers: `<satellites.tsv> <out.tsv> 603 613`.

3. **`mend_satellites.py <satellites.tsv>`** puts right what JPL's tables or step 2 have wrong or lack: two names, the sizes of 24 small moons
   (each with its source) and the motion of Helene, Polydeuces and Hyperion. Running it again changes nothing.

4. **`fetch_moon_places.py <satellites.tsv> <folder>`** and **`fit_outer_moons.py <satellites.tsv> <folder>`** (the second needs numpy; `--try` only writes a report). The Sun pulls so hard at the
   outer moons that JPL's mean figures miss half of them by more than 57°. The first reads 1,500 places of each from Horizons, 1950 to 2100. The second fits the whole orbit to those until 2050: its size, shape
   and plane, how fast its axis and its node turn, and the motion. It does the same for Pluto's four small moons, about the common center of Pluto and Charon. Run them last. About 9 minutes on six threads.
   Afterwards half of the outer moons are within 4.4° of their places on the average over the years, and the worst, Neso, within 17°. Step 2 leaves the moons of this step as they are.

5. **`fit_swinging_moons.py <satellites.tsv>`** (needs numpy) fits Mimas, Tethys and Titan to Horizons, 1950 to 2050. Mimas and Tethys pull at each other and swing ahead and back in 70 years,
   which takes three more columns (`swing_deg`, `swing_yr`, `swing_phase_deg`). Within 1°, 0.08° and 0.04°. Step 2 leaves these three as they are.

One adjustment was made by hand after calibration:

- **Triton's orbit** precesses about the Neptune system's Laplace pole, not Neptune's equator.
  Its row was refitted from Horizons orbit normals: pole RA 119.410°, Dec −43.264°, i = 22.978°,
  node 182.269° at J2000, nodal period 681.6 years. It was then recalibrated with step 2.

The **Uranus** "equatorial" frame uses the spin (right-hand) pole, RA 77.311° and Dec +15.175°.
That is the opposite of the IAU "north" pole, and it matches JPL's Uranian satellite elements.

# Globe map tools

The globe maps (`src/SolarSystem3D.Desktop/Assets/Maps/`) and the globes' feature names
(`src/SolarSystem3D.Core/Data/Embedded/Features/`) are made by the scripts in `tools/maps/`; see
[`tools/maps/README.md`](maps/README.md).

# Tools for a release

- **`make_notices.py`** writes `THIRD-PARTY-NOTICES.txt` from the packages that the app uses and the texts in `tools/notices/`. `--check` says whether it is up to date. Run it after a package gets a new version.
- **`make_icon.py`** draws the app's icon at every size that the Mac wants and writes `SolarSystem3D.icns`.
- **`pack-mac.py`** makes the Mac's application out of the published files; `test_pack_mac.py` tests it (`python -m unittest tools/test_pack_mac.py`). Signing: [`docs/apple-signing.md`](../docs/apple-signing.md).
