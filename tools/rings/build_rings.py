"""Makes src/SolarSystem3D.Core/Data/Embedded/Rings/rings.bin: how opaque Saturn's rings are, every 10 km.

Run from the repository root, in the venv of tools/missions (see tools/missions/README.md):
    python tools/rings/build_rings.py fetch     downloads the two tables below into tools/rings/.cache/ (files already there are kept)
    python tools/rings/build_rings.py build     compares them, joins them and writes rings.bin

Source: Cassini's Ultraviolet Imaging Spectrograph watched stars go behind the rings. NASA's Ring-Moon Systems Node keeps the measurements, worked out
as in Colwell et al. (2010), in COUVIS_8001. Beta Centauri (2008, day 188) shone brightest and through the thickest parts, so it is used wherever its rows are good.
A stretch of its rows in the A ring, with the Encke gap, is marked as damaged. Alpha Arae (2008, day 92) fills it.

File format, little-endian:
    8 bytes "SS3DRNG1"; int32 number of values; float64 radius of the first, km; float64 step, km
    float32 per value: the optical depth seen straight down
    32 bytes: SHA-256 of everything before
"""
import hashlib, os, struct, sys, urllib.request

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CACHE = os.path.join(ROOT, "tools", "rings", ".cache")
OUT = os.path.join(ROOT, "src", "SolarSystem3D.Core", "Data", "Embedded", "Rings", "rings.bin")
BASE = "https://pds-rings.seti.org/holdings/volumes/COUVIS_8xxx/COUVIS_8001/data/"
FILES = {
    "UVIS_HSP_2008_188_BETCEN_I_TAU10KM.TAB": "98234c569b9221a4abd2e8637eb4706b7f0b0c511ce47b9005b32c8d9d3ec629",
    "UVIS_HSP_2008_092_ALPARA_E_TAU10KM.TAB": "61ff39dabee6ebb42536aea6a067c5cd270ece4623b8af1af5c94750aef571c6",
}
BETA, ALPHA = FILES
CORRUPTED = 64  # of the table's note flag
FIRST, LAST, STEP = 74_000.0, 137_200.0, 10.0  # the F ring is left out: it is a line of its own in the app, as it is not round and lies elsewhere for each star
PARTS = [("C", 74_491, 91_975), ("B", 91_975, 117_500), ("Division", 117_570, 122_050), ("A", 122_050, 133_423), ("Encke", 133_440, 133_730), ("outer A", 133_745, 136_487),
         ("Keeler", 136_500, 136_510), ("outside", 136_800, 137_200)]


def fetch():
    os.makedirs(CACHE, exist_ok=True)
    for name, wanted in FILES.items():
        path = os.path.join(CACHE, name)
        if not os.path.exists(path):
            with urllib.request.urlopen(urllib.request.Request(BASE + name, headers={"User-Agent": "SolarSystem3D-tools"}), timeout=60) as answer:
                data = answer.read()
            with open(path, "wb") as f:
                f.write(data)
        found = hashlib.sha256(open(path, "rb").read()).hexdigest()
        if found != wanted:
            raise SystemExit(f"{name} is another file than the one this was made from: SHA-256 {found}")
        print(name, "is here")


def read(name):
    """Radius and optical depth of the good rows."""
    rows = np.array([[float(x) for x in line.split(",")] for line in open(os.path.join(CACHE, name))])
    rows = rows[np.argsort(rows[:, 0])]
    good = (rows[:, 11].astype(int) & CORRUPTED == 0) & (rows[:, 4] > -1) & (rows[:, 5] > 0)
    return rows[:, 0], rows[:, 4], good


def on_grid(name, radii):
    km, tau, good = read(name)
    values = np.interp(radii, km[good], tau[good])
    # A place counts only if a good row lies within a step of it: none is guessed across a hole.
    at = np.searchsorted(km[good], radii)
    near = np.minimum(np.abs(km[good][np.clip(at, 0, good.sum() - 1)] - radii), np.abs(km[good][np.clip(at - 1, 0, good.sum() - 1)] - radii))
    return values, near <= STEP


def build():
    radii = np.arange(FIRST, LAST + STEP / 2, STEP)
    beta, beta_good = on_grid(BETA, radii)
    alpha, alpha_good = on_grid(ALPHA, radii)
    both = beta_good & alpha_good
    print("Light let through straight down, exp(-tau), by each star where both are good, and how the two agree:")
    for name, inner, outer in PARTS:
        here = (radii >= inner) & (radii <= outer)
        a, b = np.exp(-np.maximum(alpha, 0)), np.exp(-np.maximum(beta, 0))
        k = here & both
        says = f"alpha {a[k].mean():.3f}, beta {b[k].mean():.3f}, typical difference {np.median(np.abs(a - b)[k]):.3f}" if k.any() else "not in both"
        print(f"  {name:9} {says}; beta missing {np.sum(here & ~beta_good)} of {here.sum()}, alpha missing {np.sum(here & ~alpha_good)}")
    tau = np.where(beta_good, beta, alpha)
    if not np.all(beta_good | alpha_good):
        raise SystemExit(f"neither star has {radii[~(beta_good | alpha_good)]}")
    tau = np.maximum(tau, 0)  # noise in the empty places goes a little below 0
    filled = radii[~beta_good]
    print(f"{filled.size} places from alpha Arae, {filled.min():.0f} to {filled.max():.0f} km")
    data = b"SS3DRNG1" + struct.pack("<idd", tau.size, FIRST, STEP) + tau.astype("<f4").tobytes()
    data += hashlib.sha256(data).digest()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "wb") as f:
        f.write(data)
    print(f"{OUT}: {len(data):,} bytes, {tau.size} values, greatest {tau.max():.2f}")
    for name, inner, outer in PARTS:
        here = (radii >= inner) & (radii <= outer)
        print(f"  {name:9} mean {tau[here].mean():.3f}, from {tau[here].min():.3f} to {tau[here].max():.3f}")


if __name__ == "__main__":
    {"fetch": fetch, "build": build}[sys.argv[1]]()
