"""Brightness of Uranus by latitude, 20 S to the south pole, from Voyager 2's photos. Writes voyager_uranus.csv, which prepare_maps.py reads.

Why: Hubble's map of 2026 ends near the equator and the one of 2015 near 40 S. The south pole last faced the Sun, and a camera, in 1986.

Photos: every orange, green and blue narrow-angle photo of the "37-hour movie" taken in one turn of the planet, 1986-01-14 00:00 to 17:30
(57 photos, 13.8 to 12.8 million km away, whole disk, phase angle 13.8 deg). Files: the PDS Ring-Moon Systems Node's volumes VGISS_7xxx,
GEOMED (calibrated, camera distortion removed), 16 bits, I/F = value / 10,000. NASA/JPL; public.

Where each pixel is on the planet: the spacecraft's place and the planet from NAIF's vgr2.ura182.bsp, the camera's axes from the Ring-Moon Node's
vg2_ura_version1_type1_iss_sedr.bc, the IAU 2015 pole and rotation, radii 25559 and 24973 km (as OPAL). The pointing is a few hundredths of a
degree off, so the disk's center is fitted in each photo (a disk with Minnaert shading, steps down to 1/4 pixel).

Shading: I/F = B(latitude) x mu0^k x mu^(k-1) (Minnaert, as OPAL uses), k fitted for each color as the value with the least scatter within each
latitude band. Each photo is first scaled to the color's median level, because the levels differ by a few percent with the exposure. B is the median
in bands of 2.5 degrees of planetographic latitude, for mu0 > 0.3 and mu > 0.35.

Only the average of each latitude is kept. East-west differences are about half a percent and mostly marks of the camera. (One real cloud
shows in all three colors: 2% brighter, near 35 S, 130 to 165 E, drawn out by the wind over the 17 hours.)

    python -I tools/maps/voyager_uranus.py
Needs the kernels that tools/missions/build_paths.py downloads (naif0012.tls, vgr2.ura182.bsp).
"""
import csv
import re
import sys
from pathlib import Path

import numpy as np
import spiceypy as sp

sys.path.insert(0, str(Path(__file__).resolve().parent))  # python -I leaves this folder off the path
from prepare_maps import CACHE, ROOT, download  # noqa: E402

FOLDER = CACHE / "voyager"
OUT = Path(__file__).resolve().parent / "voyager_uranus.csv"
RINGS = "https://pds-rings.seti.org/"
INDEX = RINGS + "holdings/metadata/VGISS_7xxx/VGISS_7999/VGISS_7999_index.tab"
NAIF = "https://naif.jpl.nasa.gov/pub/naif/VOYAGER/kernels/"
FIRST, LAST = "1986-01-14T00:00", "1986-01-14T17:30"
COLORS = ("ORANGE", "GREEN", "BLUE")
EQUATOR_KM, POLE_KM = 25559.0, 24973.0
PIXEL = np.radians(4.4930e-4)  # HORIZONTAL_PIXEL_FOV of the GEOMED labels
BAND = 2.5
WORST_FIT = 0.005  # a good fit has 0.0002 to 0.0008; C2652719 (smeared) has 0.028


def photos():
    """(volume, path, filter) of the photos, from the node's index."""
    for row in csv.reader(open(download(INDEX, FOLDER / "index.tab"), newline="")):
        row = [x.strip() for x in row]
        if (row[3] == "GEOMETRICALLY_CORRECTED_IMAGE" and row[6] == "URANUS" and row[11].startswith("NARROW") and row[16] in COLORS
                and FIRST <= row[9] <= LAST and "37-HR" in row[19]):
            yield row[0], row[1], row[16]


def body_axes(et):
    """J2000 to the turning axes of Uranus, IAU 2015 (Archinal et al. 2018), as AstroCore has it."""
    turn = lambda axis, deg: sp.rotate(np.radians(deg), axis)
    return turn(3, 203.81 - 501.1600928 * et / 86400) @ turn(1, 90 + 15.175) @ turn(3, 90 + 257.311)


class Photo:
    def __init__(self, image, label):
        text = label.read_text()
        value = lambda key: re.search(key + r'\s+= "?([^\s"<]+)', text).group(1)
        assert float(value("HORIZONTAL_PIXEL_FOV")) == 4.4930e-4 and float(value("REFLECTANCE_SCALING_FACTOR")) == 1e-4
        self.name = image.name[:8]
        self.data = np.frombuffer(image.read_bytes()[2000:], "<i2").reshape(1000, 1000) * 1e-4
        et = (sp.str2et(value("START_TIME")) + sp.str2et(value("STOP_TIME"))) / 2
        self.camera, _ = sp.ckgp(-32100, sp.sce2c(-32, et), 800, "J2000")
        planet, light = sp.spkpos("799", et, "J2000", "LT+S", "-32")
        sun, _ = sp.spkpos("10", et - light, "J2000", "NONE", "7")
        axes = body_axes(et - light)
        self.z = planet / np.linalg.norm(planet)
        x = self.camera[0] - (self.camera[0] @ self.z) * self.z
        self.x = x / np.linalg.norm(x)
        self.y = np.cross(self.z, self.x)
        self.axes, self.eye, self.sun = axes, axes @ -planet, axes @ (sun / np.linalg.norm(sun))

    def geometry(self, cx, cy, step=1):
        """For every step-th pixel, with the planet's center at (cx, cy): on the disk?, mu0, mu, planetographic latitude."""
        row, column = np.mgrid[0:1000:step, 0:1000:step]
        ray = self.z + ((column - cx) * PIXEL)[..., None] * self.x + ((row - cy) * PIXEL)[..., None] * self.y
        ray = ray @ self.axes.T
        squash = 1 / np.array([EQUATOR_KM, EQUATOR_KM, POLE_KM])
        r, o = ray * squash, self.eye * squash
        a, b, c = (r ** 2).sum(-1), r @ o, o @ o - 1
        d = b * b - a * c
        normal = (self.eye + ((-b - np.sqrt(np.maximum(d, 0))) / a)[..., None] * ray) * squash ** 2
        normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
        mu = -(normal * ray).sum(-1) / np.linalg.norm(ray, axis=-1)
        return d > 0, normal @ self.sun, mu, np.degrees(np.arcsin(normal[..., 2]))

    def misfit(self, cx, cy, step=4, k=0.8):
        on, mu0, mu, _ = self.geometry(cx, cy, step)
        model = np.where(on & (mu0 > 0), np.clip(mu0, 0, 1) ** k * np.clip(mu, 1e-3, 1) ** (k - 1), 0)
        data = self.data[::step, ::step]
        gain = (model * data).sum() / (model * model).sum()
        return ((data - gain * model) ** 2).mean() / gain ** 2

    def fit(self):
        bright = self.data > 0.3 * np.percentile(self.data, 99)
        row, column = np.nonzero(bright)
        at, best = (column.mean(), row.mean()), None
        for step in (16, 8, 4, 2, 1, 0.5, 0.25):
            best = self.misfit(*at)
            moved = True
            while moved:
                moved = False
                for dx, dy in ((step, 0), (-step, 0), (0, step), (0, -step)):
                    cost = self.misfit(at[0] + dx, at[1] + dy)
                    if cost < best:
                        at, best, moved = (at[0] + dx, at[1] + dy), cost, True
                        break
        return at, best


def main():
    missions = ROOT / "tools" / "missions" / ".cache" / "kernels"
    for path in (missions / "naif0012.tls", missions / "vgr2.ura182.bsp",
                 download(NAIF + "sclk/vg200051.tsc", FOLDER / "vg200051.tsc"), download(NAIF + "fk/vg2_v02.tf", FOLDER / "vg2_v02.tf"),
                 download(RINGS + "voyager/ck/vg2_ura_version1_type1_iss_sedr.bc", FOLDER / "ura.bc")):
        sp.furnsh(str(path))
    samples = {color: [] for color in COLORS}
    for volume, label_path, color in photos():
        base = RINGS + f"holdings/volumes/VGISS_7xxx/{volume}/{label_path}"
        label = download(base, FOLDER / base.rsplit("/", 1)[1])
        photo = Photo(download(base[:-3] + "IMG", label.with_suffix(".IMG")), label)
        at, cost = photo.fit()
        used = cost < WORST_FIT
        print(f"  {photo.name} {color:6} center {at[0]:.2f}, {at[1]:.2f}; misfit {cost:.5f}{'' if used else '  NOT USED'}")
        if not used:
            continue
        on, mu0, mu, latitude = photo.geometry(*at)
        keep = on & (mu0 > 0.3) & (mu > 0.35) & (photo.data > 0)
        samples[color].append((photo.data[keep], mu0[keep], mu[keep], latitude[keep], np.median(photo.data[on & (mu > 0.9)])))
    edges = np.arange(-90, -14, BAND)
    middle = (edges[1:] + edges[:-1]) / 2
    table = []
    for color in COLORS:
        level = np.median([s[4] for s in samples[color]])
        value = np.concatenate([s[0] * level / s[4] for s in samples[color]])
        mu0, mu, latitude = (np.concatenate([s[j] for s in samples[color]]) for j in (1, 2, 3))
        band = np.digitize(latitude, edges) - 1
        groups = [np.flatnonzero(band == j)[::7] for j in range(len(middle))]  # every 7th pixel is plenty

        def scatter(k):
            total = 0
            for g in groups:
                y = np.log(value[g]) - k * np.log(mu0[g]) - (k - 1) * np.log(mu[g])
                total += np.clip((y - np.median(y)) ** 2, 0, 0.01).sum()
            return (total / sum(map(len, groups))) ** 0.5

        k = min(np.arange(0.5, 1.11, 0.01), key=scatter)
        table.append([np.median(value[g] / (mu0[g] ** k * mu[g] ** (k - 1))) for g in groups])
        print(f"  {color}: {len(samples[color])} photos, k = {k:.2f}, scatter within a band {scatter(k) * 100:.1f}%")
    with open(OUT, "w", newline="\n") as f:
        f.write("# Uranus, Voyager 2, 1986-01-14: I/F with the shading removed. Made by voyager_uranus.py.\nlatitude_planetographic," + ",".join(c.lower() for c in COLORS) + "\n")
        for j, latitude in enumerate(middle):
            f.write(f"{latitude:.2f}," + ",".join(f"{column[j]:.4f}" for column in table) + "\n")
    print(f"  wrote {OUT.name}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
