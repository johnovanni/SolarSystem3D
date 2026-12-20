"""Jupiter's poles, which Hubble cannot see, from JunoCam's pictures: used by prepare_maps.py for jupiter.jpg.

The source is the polar maps by Gerald Eichstädt and John Rogers (NASA / JPL / SwRI / MSSS / Gerald Eichstädt / John Rogers, CC BY), one for each pass of
Juno. They are polar azimuthal equidistant, with planetocentric latitude and System III west longitude W ("L3"), both as seen from above their own pole:
- north: W = 0 to the right, 90 at the bottom, 270 at the top (the numbers on "PJ63&PJ65_N-polar-maps-combined-labeld.jpg");
- south: W = 0 to the left, 90 at the bottom, 270 at the top (the numbers on "PJ1_S-polar-maps_60S-&grid.jpg").
The app's map has east longitude E = -W.

On each pass one side of the pole is in sunlight, so each pole is joined from two passes a few months apart, along a line drawn by hand where both show the same
cyclones. The mapmakers joined the same two northern passes themselves ("PJ68&PJ72_polN-maps_75N_merged_labeld.jpg").
"""
import io
import zipfile

import numpy as np
from PIL import Image

MAPS = "https://junodownloads.s3.amazonaws.com/junocam_maps/"
HALF = 23.0   # the working picture of each pole reaches this many degrees from it ...
PX = 50       # ... at this many pixels per degree
FLATTEN = 2.5  # degrees: brightness and color are compared with their mean over about this distance, which takes the shadow at the edge of the sunlight away
SEAM = 0.35   # degrees: how softly the two passes are joined
CONTRAST = 0.8  # of the contrast of the JunoCam maps, whose own is strongly stretched
TINT = 0.4      # of the differences in color in them, the same

# For each pole: the archive, its SHA-256, and the two passes as (file, date, pole's pixel x, y, pixels per degree). The first is used to the left of the line, the second to its right.
# The line: how far right of the pole (degrees) at each height (degrees below the pole, as the maps are drawn).
# join: from which latitude on Hubble's map counts less, and where it ends. That is inside the first gap in Hubble's map (80.5 N, 76.4 S). The northern maps reach to 75 N.
# color: the latitudes that the color is taken from. Farther on Hubble's map gets brighter and streaky toward its edge, where the planet was seen at a low angle and its
# correction for that is too strong.
POLES = {
    "north": dict(
        zip="PJ62-PJ72_N-polar-CPCs-maps_75N.zip", sha256="8decbddded23110b1792daa8cc892f1a0a963d7d1a508f894be499c501d91720",
        passes=[("PJ72C0028&29_polN-map-merged_75N-&hipass_final.jpg", "2025-05-07", 1800, 1800, 120),
                ("PJ68C041&42_polN-map_75N_merged&hipass.jpg", "2024-12-27", 1800, 1800, 120)],
        line=[(-13.4, -10.2), (-10.8, -8.1), (-8.1, -7.0), (-5.4, -4.6), (-2.7, -2.4), (-2.1, -1.1), (-0.5, 2.1), (2.7, 4.3), (5.4, 5.9), (8.1, 7.0), (10.8, 7.6), (13.4, 8.0)],
        join=(75.2, 80.0), color=(70, 74)),
    "south": dict(
        zip="S-polar-maps_JunoCam-RGB_PJ1-PJ26.zip", sha256="25ba64fa39e06215362b44ff3c42ee4a00f112fab4b1396b4570587ba3c7ebaf",
        passes=[("PJ18_polS-60deg-map.jpg", "2019-02-12", 900, 971, 30),
                ("PJ19_polS-maps-60deg.jpg", "2019-04-06", 900, 900, 30)],
        line=[(-13.4, 5.9), (-5.9, 4.0), (-4.5, 1.1), (-2.1, -1.6), (3.2, -1.3), (6.4, -1.3), (13.4, -3.2)],
        join=(68.5, 76.0), color=(66, 70)),
}


def blur(a, sigma):
    """Gaussian blur of a 2-D array, sigma in pixels; the edge pixels go on beyond the edge."""
    r = int(np.ceil(4 * sigma))
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2)
    k /= k.sum()
    for axis in (0, 1):
        a = np.moveaxis(a, axis, -1)
        p = np.pad(a, ((0, 0), (r, r)), mode="edge")
        n = 2 ** int(np.ceil(np.log2(p.shape[1] + 2 * r)))
        a = np.fft.irfft(np.fft.rfft(p, n) * np.fft.rfft(k, n), n)[:, 2 * r:2 * r + a.shape[1]]
        a = np.moveaxis(a, -1, axis)
    return a


def sample(a, y, x):
    """Values of a 2-D array at fractional pixels, 0 outside it."""
    h, w = a.shape
    inside = (y >= 0) & (y <= h - 1) & (x >= 0) & (x <= w - 1)
    y, x = np.clip(y, 0, h - 1), np.clip(x, 0, w - 1)
    i, j = np.minimum(y.astype(int), h - 2), np.minimum(x.astype(int), w - 2)
    t, u = y - i, x - j
    return np.where(inside, (a[i, j] * (1 - u) + a[i, j + 1] * u) * (1 - t) + (a[i + 1, j] * (1 - u) + a[i + 1, j + 1] * u) * t, 0.0)


def grid():
    """(degrees below, degrees right) of the pole for each pixel of the working picture."""
    g = (np.arange(int(2 * HALF * PX)) + 0.5) / PX - HALF
    return np.meshgrid(g, g, indexing="ij")


def detail(rgb):
    """Each channel divided by its own mean over the neighborhood, so 1 is neither brighter nor darker than what is around it; and where there is a picture."""
    has = blur(rgb.mean(axis=2), 0.25 * PX) > 20
    m = has.astype(np.float64)
    weight = np.maximum(blur(m, FLATTEN * PX), 1e-3)
    out = np.stack([np.maximum(c, 1.0) / np.maximum(blur(c * m, FLATTEN * PX) / weight, 4.0) for c in np.moveaxis(rgb, 2, 0)], axis=2)
    return np.where(has[..., None], out, 1.0), has


def pole_picture(pole, path):
    """The two passes joined, as detail (see above)."""
    down, right = grid()
    seam = np.interp(down[:, 0], *zip(*pole["line"]))[:, None]
    to_right = blur((right > seam).astype(np.float64), SEAM * PX)
    parts = []
    with zipfile.ZipFile(path) as z:
        for name, date, x0, y0, px in pole["passes"]:
            with Image.open(io.BytesIO(z.read(name))) as im:
                a = np.asarray(im.convert("RGB"), dtype=np.float64)
            size = max(px / PX * 0.5, 0.3)  # one pixel of the working picture covers this many of the map's
            rgb = np.stack([sample(blur(a[..., c], size), y0 + down * px - 0.5, x0 + right * px - 0.5) for c in range(3)], axis=2)
            parts.append((name, date, *detail(rgb)))
    used = np.hypot(down, right) <= 90 - pole["join"][0]
    for (name, date, _, has), weight in zip(parts, (1 - to_right, to_right)):
        missing = (used & ~has & (weight > 0.02)).sum() / used.sum()
        print(f"  {name} ({date}): {(weight * used).sum() / used.sum() * 100:.0f}% of the cap, {missing * 100:.2f}% of it without a picture")
        assert missing < 0.002, "the line between the passes leaves the sunlight"
    return parts[0][2] * (1 - to_right[..., None]) + parts[1][2] * to_right[..., None]


def fill(out, download, cache, sha256):
    """Fills both caps of the app's map (equirectangular, left edge -180, planetocentric), black there so far."""
    h, w = out.shape[:2]
    lat = 90 - (np.arange(h) + 0.5) * 180 / h
    west = np.radians(-(-180 + (np.arange(w) + 0.5) * 360 / w))
    out = out.copy()
    for which, pole in POLES.items():
        path = download(MAPS + pole["zip"], cache / "junocam" / pole["zip"])
        assert sha256(path) == pole["sha256"], f"{pole['zip']} is not the file this was made with"
        picture = pole_picture(pole, path)
        north = which == "north"
        start, end = pole["join"]
        size = np.abs(lat)
        rows = np.flatnonzero((lat > 0) == north)
        rows = rows[size[rows] >= start]
        edge = out[[i for i in rows if size[i] < end]]
        assert edge.max(axis=2).min() > 12, "Hubble's map has a gap where the two are joined"
        ring = [i for i in np.flatnonzero((lat > 0) == north) if pole["color"][0] <= size[i] <= pole["color"][1]]
        hubble = np.median(out[ring].reshape(-1, 3), axis=0)  # the color that goes on over the pole
        away = (90 - size[rows])[:, None]
        x = away * np.cos(west) * (1 if north else -1)
        y = away * np.sin(west)
        cap = np.stack([sample(blur(picture[..., c], 180 / h * PX * 0.4), (y + HALF) * PX - 0.5, (x + HALF) * PX - 0.5) for c in range(3)], axis=2)
        gray = cap.mean(axis=2, keepdims=True)
        cap = np.clip(hubble * np.maximum(gray + (cap - gray) * TINT, 0.01) ** CONTRAST, 0, 255)
        t = np.clip((size[rows] - start) / (end - start), 0, 1)
        t = (t * t * (3 - 2 * t))[:, None, None]
        out[rows] = out[rows] * (1 - t) + cap * t
        print(f"  {which} pole filled from {start} degrees on, Hubble's color there {np.round(hubble)}; contrast of the cap {cap.mean(axis=2).std():.1f}")
    return out
