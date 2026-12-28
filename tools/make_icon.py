"""Draws the app's icon in any size, for the Mac: the largest picture in SolarSystem3D.ico has 256 dots a side, and the Dock shows up to 1024.

    python tools/make_icon.py            writes src/SolarSystem3D.Desktop/Assets/SolarSystem3D.icns
    python tools/make_icon.py --compare  says how far a drawing of 256 dots is from the picture in SolarSystem3D.ico

The shapes and colors were measured in that picture. Needs numpy and Pillow.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ASSETS = Path(__file__).resolve().parents[1] / "src" / "SolarSystem3D.Desktop" / "Assets"
NIGHT = (11, 16, 32)
TILT = -18.0  # degrees, of the orbits and of the planet's ring
ORBITS = [(97.3, (124, 115, 170)), (79.4, (92, 125, 166)), (51.7, (77, 134, 153))]  # half the length, color
FLAT = 0.39  # an orbit's height, as a part of its length
LINE = 2.8
# x, y, how bright from 0 to 1, how wide
STARS = [(138.4, 14.5, .75, 1.9), (89.5, 20.5, .25, 1), (139.5, 23.1, .3, 1), (22.9, 24.2, .3, 1.4), (42.6, 36.2, .65, 1.4), (48.4, 36.2, .4, 1.3), (95.4, 37.4, .85, 2.8),
         (85.7, 44.3, .3, 2.6), (155.3, 43.8, .45, 1.3), (50.2, 63.8, .5, 1.4), (39.0, 67.4, .65, 1.8), (90.2, 71.5, .35, 2.9), (149.5, 71.1, .25, 1.1), (116.7, 79.9, .7, 2.6),
         (183.2, 77.0, .35, 2.9), (218.1, 83.3, .6, 2.6), (32.5, 95.4, .5, 1.1), (17.0, 112.1, .12, 1.7), (27.3, 115.8, .8, 1.9), (171.5, 110.4, .7, 1.4), (66.6, 145.9, .8, 1.9),
         (17.4, 168.4, .6, 2.7), (108.3, 189.7, .5, 1.3), (223.9, 195.3, .75, 2.9), (109.9, 206.5, .35, 1.2), (204.6, 215.4, .5, 1.6), (94.1, 220.2, .32, 3.3), (158.6, 235.5, .5, 2.1),
         (163.3, 246.3, .42, 2.9)]


def draw(size: int, corner: float = 60.0) -> np.ndarray:
    """The picture as numbers from 0 to 1, red, green, blue, and how solid it is. The dark tile fills it from edge to edge."""
    scale = 248 / size  # the drawing is 248 wide, from 4 to 252, as in the .ico
    y, x = (np.mgrid[0:size, 0:size] + 0.5) * scale + 4
    picture = np.empty((size, size, 3))
    picture[:] = NIGHT

    def inside(distance):  # 1 inside, 0 outside, and an edge one dot wide
        return np.clip(0.5 - distance / scale, 0, 1)

    def paint(cover, color):
        picture[:] = picture * (1 - cover[..., None]) + np.asarray(color, float) * cover[..., None]

    def ellipse(cx, cy, a, b, width):
        """How much of each dot a line along an ellipse covers, and which side of its long axis the dot is on."""
        t = np.radians(TILT)
        u, v = (x - cx) * np.cos(t) + (y - cy) * np.sin(t), (y - cy) * np.cos(t) - (x - cx) * np.sin(t)
        value = np.hypot(u / a, v / b)
        slope = np.hypot(u / a**2, v / b**2) / np.maximum(value, 1e-9)
        return inside(np.abs(value - 1) / np.maximum(slope, 1e-9) - width / 2), v

    for sx, sy, bright, wide in STARS:
        paint(inside(np.hypot(x - sx, y - sy) - wide / 2) * bright, (255, 255, 255))
    for a, color in ORBITS:
        paint(ellipse(128, 128, a, a * FLAT, LINE)[0] * 0.9, color)
    # The Sun and its light, which covers the orbits in part.
    r = np.hypot(x - 128, y - 128)
    glow = [np.interp(r, [18, 21, 33, 45], [c0, c1, c2, c3]) for c0, c1, c2, c3 in [(250, 247, 233, 217), (200, 180, 134, 119), (70, 42, 9, 6)]]
    paint(np.interp(r, [31, 34, 38, 45], [0.98, 0.86, 0.5, 0.0]), np.stack(glow, -1))
    paint(inside(r - 21), (255, 243, 176))

    def ball(cx, cy, radius, colors):
        """Lit from the upper left: the colors go from the light to the far side."""
        away = np.hypot(x - cx + radius * 0.35, y - cy + radius * 0.35) / radius
        paint(inside(np.hypot(x - cx, y - cy) - radius), np.stack([np.interp(away, [0, 0.55, 1.1, 1.4], [c[i] for c in colors]) for i in range(3)], -1))

    ball(53.2, 141.0, 11, [(125, 185, 242), (90, 150, 220), (37, 100, 196), (28, 84, 172)])
    ball(150.7, 140.2, 8, [(240, 158, 118), (229, 130, 86), (198, 72, 20), (192, 63, 10)])
    ring, below = ellipse(219.7, 111.7, 25.0, 25.0 * FLAT * 0.8, 3.2)
    paint(ring, (232, 200, 125))
    ball(219.6, 111.8, 13, [(250, 224, 165), (238, 206, 140), (208, 158, 78), (196, 143, 58)])
    paint(ring * (below > 0), (245, 212, 138))

    edge = 124 - corner
    cover = inside(np.hypot(np.maximum(np.abs(x - 128) - edge, 0), np.maximum(np.abs(y - 128) - edge, 0)) - corner)
    return np.concatenate([picture / 255, cover[..., None]], -1)


def for_the_mac() -> Image.Image:
    """On Apple's grid: a tile of 824 in a picture of 1024, with corners of 185. Twice as fine, to be made smaller."""
    fine = draw(824 * 2, corner=185.4 * 248 / 824)
    fine[..., :3] *= fine[..., 3:]
    tile = Image.fromarray((fine * 255).round().astype(np.uint8), "RGBa").convert("RGBA")
    whole = Image.new("RGBA", (2048, 2048))
    whole.paste(tile, (200, 200))
    return whole


if __name__ == "__main__":
    if "--compare" in sys.argv:
        old = np.asarray(Image.open(ASSETS / "SolarSystem3D.ico").convert("RGBA")).astype(float)[4:252, 4:252]
        new = draw(248) * 255
        difference = np.abs(old - new)[..., :3].max(-1) * (old[..., 3] > 250)
        print(f"mean {difference.mean():.1f} of 255, more than 60 in {(difference > 60).mean():.2%} of the dots")
    else:
        fine = for_the_mac()
        largest, *others = (fine.resize((s, s), Image.LANCZOS) for s in (1024, 512, 256, 128, 64, 32, 16))
        largest.save(ASSETS / "SolarSystem3D.icns", append_images=others)
        print(ASSETS / "SolarSystem3D.icns", (ASSETS / "SolarSystem3D.icns").stat().st_size)
