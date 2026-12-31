"""Writes src/SolarSystem3D.Core/Sky/constellation-borders.tsv from constellations.bounds.json of d3-celestial (BSD license, see THIRD-PARTY-NOTICES.txt).

    python tools/sky/build_borders.py <constellations.bounds.json>

The International Astronomical Union's borders run along lines of right ascension and declination of the year 1875 (Delporte, 1930). The file has their corners turned to J2000, where the lines between
them are slightly bent. Here they are turned back, and put on the round numbers that they have there: then every line is straight again, and what is between two corners is exact.
"""
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "src/SolarSystem3D.Core/Sky/constellation-borders.tsv"
NAMES = ROOT / "external/AstroCore/src/AstroCore.Stars/Stars/real-sky/figures.tsv"
B1875 = 2405889.25855


def to_1875(ra: float, dec: float) -> tuple[float, float]:
    """Precession as in AstroCore's Precession.FromJ2000 (Meeus, eq. 21.2)."""
    t = (B1875 - 2451545.0) / 36525
    zeta = math.radians((2306.2181 * t + 0.30188 * t**2 + 0.017998 * t**3) / 3600)
    z = math.radians((2306.2181 * t + 1.09468 * t**2 + 0.018203 * t**3) / 3600)
    theta = math.radians((2004.3109 * t - 0.42665 * t**2 - 0.041833 * t**3) / 3600)
    a, d = math.radians(ra), math.radians(dec)
    x = math.cos(d) * math.sin(a + zeta)
    y = math.cos(theta) * math.cos(d) * math.cos(a + zeta) - math.sin(theta) * math.sin(d)
    s = math.sin(theta) * math.cos(d) * math.cos(a + zeta) + math.cos(theta) * math.sin(d)
    return math.degrees(math.atan2(x, y) + z) % 360, math.degrees(math.atan2(s, math.hypot(x, y)))


def without_helpers(corners: list) -> list:
    """Without the corners between two slanted lines: near the pole the file has three, on the way along declination 88 degrees."""
    on_a_line = lambda p, q: p[0] == q[0] or p[1] == q[1]
    n = len(corners)
    return [c for k, c in enumerate(corners) if on_a_line(corners[k - 1], c) or on_a_line(c, corners[(k + 1) % n])]


def main(source: Path) -> None:
    names = dict(line.split("\t")[:2] for line in NAMES.read_text(encoding="utf-8").splitlines()[1:])
    worst, slanted, rows = 0.0, [], ["code\tname\tcorners: right ascension in minutes of time, declination in minutes of arc, of 1875"]
    for feature in json.loads(source.read_text(encoding="utf-8"))["features"]:
        ring = feature["geometry"]["coordinates"][0]
        corners = []
        for ra, dec in ring[:-1] if ring[0] == ring[-1] else ring:
            a, d = to_1875(ra, dec)
            minutes, arc = a * 4, d * 60
            near = (round(minutes * 12) / 12, round(arc))  # to 5 seconds of time and a minute of arc
            worst = max(worst, math.hypot((near[0] - minutes) / 4 * math.cos(math.radians(d)), (near[1] - arc) / 60) * 3600)
            corners.append((near[0] % 1440, near[1]))
        corners = without_helpers(corners)
        for (a, d), (b, e) in zip(corners, corners[1:] + corners[:1]):
            if a != b and d != e: slanted.append((feature["id"], a, d, b, e))
        rows.append(feature["id"][:3] + "\t" + names[feature["id"][:3]] + "\t" + " ".join(f"{a:g},{d:g}" for a, d in corners))
    print(f"{len(rows) - 1} pieces; the farthest corner is {worst:.0f} seconds of arc from a round number; {len(slanted)} edges are not along a line: {slanted[:12]}")
    OUT.write_text("\n".join(rows) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main(Path(sys.argv[1]))
