"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/near.paths: NEAR Shoemaker from two days after launch to its landing on Eros, and where Mathilde and Eros are.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_near_paths.py fetch|build|reference|check

fetch      downloads NASA's files and the positions JPL Horizons has into tools/missions/.cache/ (files already there are kept)
build      checks the passes and the landing place, joins the pieces, fits them, and writes near.paths and the top of NEAR-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references

The parts that it shares with the other missions to small worlds are in small_worlds.py.
"""
import functools, os, sys

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import small_worlds as sw
from build_paths import DAY, EARTH, NAIF, SUN, TRACKED, seconds
from small_worlds import Archive, Place, Spk, utc, utc_text

NEAR, MATHILDE, EROS = -93, 20000253, 20000433
place = Place("near", 900_000)
DATA = NAIF + "pds/data/near-a-spice-6-v1.0/nearsp_1000/data/"
CRUISE, ORBIT, LANDED, SPIN = "near_cruise_nav_v1.bsp", "near_erosorbit_nav_v1.bsp", "near_eroslanded_nav_v1.bsp", "erosatt_1999304_2001151.bpc"
FILES = {
    CRUISE: (DATA + "spk/", "7cfa191bc20ad97c8ae4f8987ea1a845639bc4fe48607421ea8ca24b3170f05a", 'The whole cruise, "created by merging final reconstructed OD solution SPK files from the NEAR NAV Team/JPL".'),
    ORBIT: (DATA + "spk/", "d979c2f2a124eedab87fa0f2f2c538c836d066be12129cac6e5b2d2374e4e471", 'The end of the cruise, the orbits of Eros, and "Eros descent and landing phases", made in the same way.'),
    LANDED: (DATA + "spk/", "291e81f282fe6fc562c44b8df07c3b0ec21d53d1f56495fb92d63d3510e8cb8f", '"The landed spacecraft location on Eros estimated by the NEAR NAV Team/JPL."'),
    SPIN: (DATA + "pck/", "26e4bc6ae54d711955b3fb300f2865c1d202ab8bd052472803519c2b1221abd2", "How Eros turned, by the same team."),
    "de403s.bsp": (DATA + "spk/", "27002a18d0f536be76886a478abee9ff7f8f554e6940474340cfe483789d6f97", ""), "math9749.bsp": (DATA + "spk/", "a0460c6663ebfbd42f200771229c79202efdec49b020e16c6dc060ffc9fb09ff", ""),   # for tools/shapes, to work out how Mathilde is turned
}
CENTERS = {2000253: MATHILDE, 2000433: EROS}
# Horizons has nothing before 02:00 on February 19; on April 2 it goes over to another solution, 18 km away; NASA's own file begins on May 31
HORIZONS_FROM, HORIZONS_NEXT, HORIZONS_TO = "1996-02-19T03:00:00", "1996-04-02T00:00:00", "1996-05-31T00:00:00"
# NASA's file runs on for 13 hours as if the engine burn of July 3, 1997 had not been, and then jumps by 13,025 km. The solution after the jump, run back by the Sun's
# gravity alone, meets the one before it, within 132 km, at 10:38 UTC: the burn. Its change of speed there is 269 m/s.
BURN, AFTER_BURN, MOST_APART_KM = "1997-07-03T10:37:57", "1997-07-04T00:00:00", 150
SUN_GM = 132_712_440_041.28
WINDOWS = [(MATHILDE, "1997-06-25", "1997-06-30"), (EARTH, "1998-01-20", "1998-01-26"), (EROS, "1998-12-21", "1998-12-26"), (EROS, "2000-02-01", None)]

# body, around (UTC), [(published km, the radius to take off, where, whether it must agree within 1%)]
NASA = "https://science.nasa.gov/mission/near-shoemaker/"
EVENTS = [(MATHILDE, "1997-06-27T12:55:00", [(1212, 0, "Horizons, notes on -93, and Veverka et al. 1997", True)]),
          (EARTH, "1998-01-23T07:22:00", [(540, 6378, NASA, False)]),
          (EROS, "1998-12-23T18:41:00", [(3827, 0, NASA, True)])]


@functools.lru_cache
def horizons_start():
    """From the Sun, every 15 minutes, in two parts."""
    a, b, c = map(seconds, (HORIZONS_FROM, HORIZONS_NEXT, HORIZONS_TO))
    return place.exact_series("craft-first", NEAR, SUN, a, b - 1, 900, True), place.exact_series("craft-second", NEAR, SUN, b + 1, c - 1, 900, True)


class RunBack:
    """The solution after the burn, run back to it by the Sun's gravity."""
    file = CRUISE

    def __init__(self, cruise):
        self.start = seconds(AFTER_BURN)
        at = lambda t: cruise.at(np.array([t]), SUN, self.start, self.start + DAY)[0]
        t = self.start + 60
        self.t, self.state = t, np.hstack([at(t), (at(t + 30) - at(t - 30)) / 60])

    def edges(self):
        return []

    def at(self, t, center, first, last):
        return np.array([sp.prop2b(SUN_GM, self.state, s - self.t)[:3] for s in np.atleast_1d(t)]) - sw.from_sun(place, center, t)


@functools.lru_cache
def path():
    cruise, orbit = Spk(place, CRUISE, NEAR, CENTERS), Spk(place, ORBIT, NEAR, CENTERS)
    end = landing_time()
    first, second = horizons_start()
    horizons = "JPL Horizons, from NASA's own files"
    rows = [(seconds(HORIZONS_FROM), Archive(place, {SUN: first}), TRACKED, horizons), (seconds(HORIZONS_NEXT), Archive(place, {SUN: second}), TRACKED, horizons),
            (seconds(HORIZONS_TO), cruise, TRACKED, f"`{CRUISE}`"), (utc(BURN), RunBack(cruise), TRACKED, f"`{CRUISE}`, run back from July 4 to the burn"),
            (seconds(AFTER_BURN), cruise, TRACKED, f"`{CRUISE}`"), (orbit.span[0], orbit, TRACKED, f"`{ORBIT}`")]
    windows = [(c, seconds(a), seconds(b) if b else end) for c, a, b in WINDOWS]
    stretches = sw.stretches(place, NEAR, rows, windows, end)
    corrections = sw.join(stretches, {SUN: 500, EROS: 25, MATHILDE: 5, EARTH: 20})
    burn = next(c for c in corrections if abs(c["jdTdb"] - sw.jd_of(utc(BURN))) < 1e-6)
    if burn["km"] > MOST_APART_KM:
        raise SystemExit(f"The two solutions are {burn['km']:.0f} km apart at the burn: stop.")
    # The flight in the file goes on through the ground for its last minute and a half, to 180 m below it. So its last hour is moved, by nothing at first, onto the landing place.
    last, (ground, _) = stretches[-1], site()
    last.offsets.append((end, -1, DOWN_SECONDS, eros_axes(end).T @ ground - last.source(np.array([end]))[0]))
    return stretches, corrections


def landing_time():
    """Where NASA's file of the flight ends and that of the landed craft begins."""
    return Spk(place, ORBIT, NEAR, CENTERS).span[1]


def eros_axes(t):
    """From the J2000 ecliptic to the axes that turn with Eros, by the navigation team."""
    cassini.load()
    sp.furnsh(os.path.join(place.kernels, SPIN))
    cassini._loaded = Spk._open = None
    return sp.tipbod("J2000", 2000433, t) @ cassini.TO_ECLIPTIC.T


def landing():
    """The landed craft in the axes of Eros, by its own file, and where the flight ends."""
    end = landing_time()
    flown = eros_axes(end) @ Spk(place, ORBIT, NEAR, CENTERS).at(np.array([end]), EROS, end - 60, end)[0]
    handle = sp.spklef(os.path.join(place.kernels, LANDED))
    segment, ident, _ = sp.spksfs(NEAR, end + 100, 60)
    landed = np.array(sp.spkpvn(segment, ident, end + 100)[1][:3])
    sp.spkuef(handle)
    return end, landed, flown


DOWN_SECONDS, MOST_OFF_KM = 3600, 0.1     # the last hour of the flight is moved onto the ground; the team's landing place must be this near the app's shape


@functools.lru_cache
def site():
    """Where the craft rests in the app: the place on the app's shape of Eros nearest to the team's, in the axes of Eros."""
    _, landed, _ = landing()
    ground, off = sw.on_shape(EROS, landed)
    if abs(off) > MOST_OFF_KM:
        raise SystemExit(f"The landing place is {1000 * off:.0f} m from the shape: stop.")
    return ground, off


def passes():
    stretches, _ = path()
    return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in EVENTS]


def fetch():
    place.download(FILES)
    horizons_start()
    for body in (MATHILDE, EROS):
        place.world(body)
    for part in horizons_start():
        _, error = part.speed_error()
        print(f"NEAR's first months: the samples miss Horizons' own speed by at most {1e6 * error.max():.2f} mm/s")


def build():
    approaches = sw.compare(passes())
    end, landed, flown = landing()
    ground, off = site()
    moved = float(np.linalg.norm(ground - flown))
    r, lon, lat = sp.reclat(landed)
    print(f"Landed at {landed.round(4).tolist()} km in the axes of Eros, {np.degrees(lat):.2f}, {np.degrees(lon) % 360:.2f} E; {1000 * np.linalg.norm(landed - flown):.1f} m from where the flight ends "
          f"({utc_text(end, 3)}); {1000 * off:+.1f} m from the app's shape of Eros")
    stretches, corrections = path()
    last = stretches[-1]
    for minutes in (60, 30, 10, 5, 2, 1, 0.5, 0.1):
        t = end - 60 * minutes
        print(f"    {minutes:5} minutes before: {1000 * sw.height(EROS, eros_axes(t) @ last.at(np.array([t]))[0]):8,.0f} m above the ground, moved {1000 * last.moved(t):.0f} m")
    print(f"The craft rests at {ground.round(5).tolist()} km")
    for c in corrections:
        print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.1f} days {'after' if c['after'] else 'before'}")
    sw.write(place, [(NEAR, sw.fitted(stretches)), sw.world_track(place, MATHILDE), sw.world_track(place, EROS)])
    sw.credits(place, "Path of NEAR Shoemaker",
               ["Credit: NASA/JPL-Caltech, Johns Hopkins University Applied Physics Laboratory, and the NEAR navigation team at JPL. The files are from NASA's Planetary Data System, at NAIF.", "",
                "**Solid all the way:** every file is fitted to tracking, and from Eros on to pictures too. The first two days after the launch are missing in all of them."],
               stretches, FILES, corrections, approaches,
               ["## The burn of July 3, 1997", "", "NASA's file runs on for 13 hours as if this burn of the engine had not been, and then jumps by 13,025 km onto the next solution. So has JPL Horizons, which",
                "is made from it. Here the next solution is run back by the Sun's gravity alone. It meets the one before, within 132 km, at 10:38 UTC on July 3, with a change of speed of 269 m/s:",
                "that was the burn, and the path goes over from one to the other there.", "", "## The landing", "", f"NASA's file of the flight ends at {utc_text(end, 3)[:-1].replace('T', ' ')} UTC, at the craft, and the file of the landed craft begins there. The place is",
                f"({', '.join(f'{x:.4f}' for x in landed)}) km in the axes that turn with Eros: latitude {np.degrees(lat):.1f}, longitude {np.degrees(lon) % 360:.1f} east. The two do not agree: the flight ends {1000 * np.linalg.norm(landed - flown):.0f} m",
                f"from the landing place, and for its last minute and a half it is under the ground, at last by 180 m. The landing place itself is {1000 * abs(off):.0f} m below the app's shape of Eros. So in the app",
                f"the craft rests on the shape, at the point nearest to the team's place, and the last hour of the flight is moved to end there: by {1000 * moved:.0f} m at the end, and by less and less before.",
                "The signal took 17.6 minutes to Earth, so the touchdown was known there at 20:01:52 UTC, the time that NASA gives."])


def reference():
    stretches, corrections = path()
    end, landed, flown = landing()
    sw.references(place, stretches, corrections, passes(), [MATHILDE, EROS], 20261220, dict(landing=dict(utc=utc_text(end, 3), km=site()[0].tolist(), teamKm=landed.tolist(), flightEndsKm=flown.tolist())))


def check():
    judge, failed, *_ = sw.check(place)
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    sw.main(dict(fetch=fetch, build=build, reference=reference, check=check), __doc__)
