"""Makes the paths of the early missions to Mars and Venus in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_early_paths.py MISSION fetch|build|reference|check

MISSION    mariner4 (more follow, one step of the plan at a time)
fetch      downloads the files from NAIF and keeps them in tools/missions/.cache/ (files already there are kept)
build      works the path out, checks it against the reports, joins the pieces, fits them, and writes MISSION.paths and the top of MISSION-CREDITS.md
reference  writes the reference positions for the tests
check      compares the written file with those references

These paths were never archived whole. What is missing is worked out from the numbers that JPL printed, by sun_gravity.py: a craft falls under the Sun, the planets and the Moon, and at
the known course corrections its speed changes by the least that makes both ends meet. The pages are in docs/research/early-planet-reports/, the study in
docs/research/2026-12-23-early-planets-sources.md. What this shares with other missions (joining, fitting, writing) is in small_worlds.py.
"""
import functools, sys

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import small_worlds as sw
import sun_gravity as sg
from build_inner_paths import fitted
from build_paths import CALCULATED, EARTH, SUN, TRACKED
from small_worlds import Place, utc, utc_text

MARS = 499
DAY = 86400.0


class Flown:
    """A path worked out by sun_gravity.py, read from the Sun, Earth or Mars. Beside a planet it is as far from the planet as it was worked out."""
    file = "worked out"

    def __init__(self, path):
        self.path = path

    def edges(self):
        return []

    def at(self, t, center, first, last):
        t = np.atleast_1d(np.asarray(t, float))
        km = self.path.at(t)
        if center == SUN:
            return km
        sg.load()
        return km - np.array([sg.body(sg.MARS if center == MARS else center, s)[:3] for s in t])


def elements(state, t, gm, frame):
    """(a, e, tilt, node, argument of periapsis), km and degrees, of a state from the center, in the frame of a report."""
    m = sg.FRAMES[frame](t).T
    q = sp.oscelt(np.r_[m @ state[:3], m @ state[3:]], t, gm)
    return q[0] / (1 - q[1]), q[1], *np.degrees(q[2:5])


def seen_moves(corrections):
    for c in corrections:
        print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")


# ---- Mariner 4 (NASA, 1964)

class Mariner4:
    """JPL Technical Report 32-881. Its number is the app's own (1964-077), as NAIF has none."""
    CRAFT, key = -64077, "mariner4"
    # Table 2, page 6: radius, latitude, right ascension, inertial speed, path angle, azimuth, from Earth, in its equator and equinox of date
    INJECTED = ("1964-11-28T15:07:57", 6_872.9574, -28.130141, 20.742333, 11.206585, 12.650441, 90.421969)
    CORRECTED = ("1964-12-05T16:09:25", 2_022_402, 15.678090, 142.85406, 3.1515691, 89.557318, 47.958569)
    # Table 3, page 8, around the Sun: a (km), e, tilt to the ecliptic, node
    TABLE_3 = {"before": (190_929_830, 0.22750, 0.1257), "after": (200_588_100, 0.17322, 2.5437)}
    # The path starts two seconds after the Agena's second cutoff (15:04:27.7). NASA's history and NSSDC have the last contact on December 21, 1967.
    START, EARTH_TO, MARS_FROM, PASS, MARS_TO, END = ("1964-11-28T15:04:30", "1964-12-01T00:00:00", "1965-07-11T00:00:00", "1965-07-15T01:00:58.1", "1965-07-19T00:00:00",
                                                      "1967-12-21T23:59:00")
    EVENTS = [(MARS, PASS, [(13_201, 0, "JPL TR 32-881, Table 4", True), (9_846, 3_389.5, "NASA: 6,118 miles", True)])]
    place = Place(key, 60_000)
    place.tool = "build_early_paths.py mariner4"

    def fetch(self):
        print("Nothing to download: the path is worked out from the numbers above.")

    @functools.lru_cache
    def flown(self):
        """(to the correction, from it to Mars, past Mars and on), and the changes of speed in m/s."""
        t0, tc = utc(self.INJECTED[0]), utc(self.CORRECTED[0])
        first, second = sg.table_state(t0, *self.INJECTED[1:]), sg.table_state(tc, *self.CORRECTED[1:])
        passed, near = utc(self.PASS), utc(self.MARS_FROM)
        past = sg.mariner4_past_mars()
        before, after = sg.fall(passed, past, near - DAY), sg.fall(passed, past, utc(self.END) + 60)
        out, at_injection = sg.join(t0, first, [t0], tc, second[:3])
        cruise, at_correction = sg.join(tc, second, [tc], near, before.state(near)[:3])
        climb = sg.fall(t0, first + np.r_[np.zeros(3), at_injection[0]], utc(self.START) - 1)
        burn = 1000 * (second[3:] + at_correction[0] - out.state(tc)[3:])
        size = lambda v: float(np.linalg.norm(v))
        changes = dict(injection=1000 * size(at_injection), burn=size(burn), more=1000 * size(at_correction), arrival=1000 * size(before.state(near)[3:] - cruise.state(near)[3:]))
        return sg.Chain([climb, out]), cruise, sg.Chain([before, after]), changes

    @functools.lru_cache
    def path(self):
        out, cruise, mars, _ = self.flown()
        rows = [(utc(self.START), Flown(out), CALCULATED, "worked out from the state at injection (TR 32-881, Table 2)"),
                (utc(self.CORRECTED[0]), Flown(cruise), CALCULATED, "worked out from the state after the correction (Table 2) to the orbit past Mars (Table 4)"),
                (utc(self.MARS_FROM), Flown(mars), TRACKED, "the orbit past Mars, fitted to the tracking (TR 32-881, Table 4)"),
                (utc(self.MARS_TO), Flown(mars), CALCULATED, "the orbit past Mars, followed on")]
        windows = [(EARTH, utc(self.START), utc(self.EARTH_TO)), (MARS, utc(self.MARS_FROM), utc(self.MARS_TO))]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, utc(self.END))
        return craft, sw.join(craft, {SUN: 100, EARTH: 1, MARS: 1})

    def around_the_sun(self):
        """The orbits before and after Mars, as Table 3 has them."""
        _, cruise, mars, _ = self.flown()
        found = {}
        for name, path, day in (("before", cruise, "1965-03-01"), ("after", mars, "1966-01-01")):
            t = utc(day)
            found[name] = elements(path.state(t), t, sg.GM[SUN], "ecliptic 1950")
            a, e, tilt = self.TABLE_3[name]
            print(f"{name} Mars: a {found[name][0]:,.0f} km (report {a:,}), e {found[name][1]:.5f} ({e}), tilt {found[name][2]:.4f} ({tilt})")
        return found

    def build(self):
        stretches, corrections = self.path()
        approaches = sw.compare([(b, *sw.closest(stretches, b, around), figures) for b, around, figures in self.EVENTS])
        self.around_the_sun()
        changes = self.flown()[3]
        print({k: round(v, 2) for k, v in changes.items()})
        if changes["injection"] > 10 or changes["more"] > 2 or abs(changes["burn"] / 16.70 - 1) > 0.05 or changes["arrival"] > 20:
            raise SystemExit("The printed states do not lead to each other: stop.")
        seen_moves(corrections)
        sw.write(self.place, [(self.CRAFT, fitted(stretches))])
        sw.credits(self.place, "Path of Mariner 4",
                   ["Credit: NASA/JPL-Caltech. Worked out for this app from the numbers in \"Mariner Mars 1964 Project Report: Mission Operations\", JPL Technical Report 32-881, June 15, 1966:",
                    "https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf . No file of the path was kept by NASA's archives.", "",
                    "**Solid** from July 11 to 19, 1965: the orbit past Mars that JPL fitted to the tracking (Table 4: 13,201 km from the center at 01:00:58.1 UTC on July 15). The table's decimal",
                    "points have slipped in two places: it prints a = -22,092 km and e = 0.69753, which would be no flyby at all. With -2,209.2 km and 6.9753 it gives the closest distance of the",
                    "same table, and the orbits around the Sun of Table 3.", "",
                    "**Dashed** (Calculated) before and after. The path starts from JPL's place and speed at injection, and from those after the course correction of December 5, 1964 (Table 2). JPL's",
                    "numbers hold together: followed for seven months with nothing changed, the second passes Mars within 4,000 km and two and a half hours of the real pass. To make the ends meet, the",
                    f"speed was changed by {changes['injection']:.1f} m/s at the injection and {changes['more']:.1f} m/s at the correction, which then comes out as {changes['burn']:.1f} m/s (published: 16.70); where the solid line begins the two",
                    f"differ by {changes['arrival']:.0f} m/s. On the way the path may be off by some ten thousand km. After Mars the same orbit is followed on to the last day that NASA heard Mariner 4."],
                   stretches, {}, corrections, approaches,
                   after=["## Around the Sun", "", "The path against Table 3 of the report, which was not used to make it.", "", "| | a, km | e | tilt to the ecliptic |", "|---|---|---|---|",
                          *[f"| {n} Mars, {who} | {v[0]:,.0f} | {v[1]:.5f} | {v[2]:.3f}° |" for n, f in self.around_the_sun().items() for who, v in (("the path", f), ("Table 3", self.TABLE_3[n]))]])

    def reference(self):
        stretches, corrections = self.path()
        found = [(b, *sw.closest(stretches, b, around), None) for b, around, _ in self.EVENTS]
        report = {n: dict(aKm=a, e=e, tiltDeg=i) for n, (a, e, i) in self.TABLE_3.items()}
        sw.references(self.place, stretches, corrections, found, [], 20261223, dict(table3=report))

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


MISSIONS = {m.key: m for m in (Mariner4(),)}

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in MISSIONS or sys.argv[2] not in ("fetch", "build", "reference", "check"):
        raise SystemExit(__doc__)
    getattr(MISSIONS[sys.argv[1]], sys.argv[2])()
