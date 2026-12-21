"""Makes the paths of the missions to Mercury and Venus in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_inner_paths.py MISSION fetch|build|reference|check

MISSION    mariner2, messenger (more follow, one step of the plan at a time)
fetch      asks JPL Horizons for the positions and keeps them in tools/missions/.cache/ (files already there are kept)
build      checks the passes, joins the pieces, fits them, and writes MISSION.paths and the top of MISSION-CREDITS.md
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those references

What it shares with the missions to small worlds (reading, joining, fitting, writing) is in small_worlds.py; the planets are where the app has them.
"""
import functools, os, sys

import numpy as np

import spiceypy as sp

import build_cassini_paths as cassini
import build_paths as base
import small_worlds as sw
from build_paths import CALCULATED, EARTH, NAIF, PREDICTED, SUN, TRACKED, seconds, text_of
from small_worlds import Place, Spk, utc, utc_text

MERCURY, VENUS = 199, 299
sw.NAMES.update({MERCURY: "Mercury", VENUS: "Venus"})
HOUR = 3600


def longest(position, start, end, limit, shortest=60.0):
    """As small_worlds.fit, but each piece as long as it can be: halving gives pieces up to half as long as they need be, and four years
    of orbits of a few hours would take twice the room. Pieces of base.DEGREE, so the app reads them as any other."""
    def tried(a, b):
        middle, half = (a + b) / 2, (b - a) / 2
        at = middle + half * base.NODES
        at[0], at[-1] = a, b
        coefficients = base.TO_COEFFICIENTS @ position(at)
        true = position(middle + half * base.TEST)
        error = np.linalg.norm(base.TEST_BASIS @ coefficients - true, axis=1).max()
        return coefficients, error, error <= limit(np.linalg.norm(true, axis=1).min())
    done, worst, a, length = [], 0.0, start, 3600.0
    while a < end:
        b = min(end, a + length)
        coefficients, error, good = tried(a, b)
        if good:  # longer, while it still fits
            while b < end:
                longer = min(end, a + 1.25 * (b - a))
                c2, e2, g2 = tried(a, longer)
                if not g2: break
                b, coefficients, error = longer, c2, e2
        else:  # shorter, until it fits
            while not good:
                if b - a < shortest:
                    raise SystemExit(f"Can't fit {text_of(a)}: the source jumps there ({error:.3f} km)")
                b = a + 0.8 * (b - a)
                coefficients, error, good = tried(a, b)
        done.append((a, b, coefficients))
        worst, length, a = max(worst, error), b - a, b
    return done, worst


def fitted(path):
    """As small_worlds.fitted, with the longest pieces that fit."""
    pieces = []
    for s in path:
        got, worst = longest(s.at, s.start, s.end, functools.partial(sw.limit_at, s.center, craft=s.craft))
        pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
        print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin:42} {sw.LABELS[s.label]:10} from {sw.NAMES[s.center]:9} {len(got):5} pieces, max error {1000 * worst:8.1f} m", flush=True)
    return pieces


# ---- Mariner 2 (NASA, 1962)

class Mariner2:
    """From JPL Horizons, object -2: John D. Anderson's path, fitted to the Doppler data of the Venus encounter, integrated backward to the course correction of
    September 1962, where an instantaneous burn was worked out, and on back to Earth. The data from the launch to that correction are lost."""
    CRAFT, key = -2, "mariner2"
    START, TCM, END = "1962-08-27T07:20:00", "1962-09-05T00:00:00", "1963-01-01T00:00:00"
    # Where the path is fitted to the tracking of the encounter: the eight days of the flyby, as the notes give no dates (see the ledger).
    FIT_FROM, FIT_TO = "1962-12-10T00:00:00", "1962-12-18T00:00:00"
    EARTH_TO = "1962-08-29T00:00:00"
    # (name, center, from, to, step in seconds). The burn at TCM was instantaneous: no series runs across it.
    SAMPLES = [("earth", EARTH, START, EARTH_TO, 120), ("sun-1", SUN, "1962-08-28T00:00:00", TCM, HOUR), ("sun-2", SUN, TCM, END, 6 * HOUR),
               ("venus", VENUS, FIT_FROM, FIT_TO, 120)]
    WINDOWS = [(EARTH, START, EARTH_TO), (VENUS, FIT_FROM, FIT_TO)]
    EVENTS = [(VENUS, "1962-12-14T19:55:19", [(34_773, 6051.8, "NASA's catalog of spacecraft (NSSDC), 1962-041A", True),
                                               (34_854, 6051.8, "NASA's mission page, science.nasa.gov/mission/mariner-2", True)])]
    place = Place(key, 300_000)
    place.tool = "build_inner_paths.py mariner2"

    @functools.lru_cache
    def sampled(self, name):
        _, center, a, b, step = next(s for s in self.SAMPLES if s[0] == name)
        return self.place.exact_series(f"craft-{name}", self.CRAFT, center, seconds(a), seconds(b), step)

    def source(self, *names):
        """The craft from the series of these names: one for each center."""
        return sw.Archive(self.place, {next(s for s in self.SAMPLES if s[0] == n)[1]: self.sampled(n) for n in names})

    @functools.lru_cache
    def path(self):
        before, after = self.source("earth", "sun-1"), self.source("sun-2", "venus")
        rows = [(seconds(self.START), before, CALCULATED, "JPL Horizons: worked back from the fit to the encounter"),
                (seconds(self.TCM), after, CALCULATED, "JPL Horizons: the fit to the encounter, integrated back to the burn"),
                (seconds(self.FIT_FROM), after, TRACKED, "JPL Horizons: fitted to the Doppler tracking of the encounter"),
                (seconds(self.FIT_TO), after, CALCULATED, "JPL Horizons: the fit to the encounter, integrated on")]
        windows = [(c, seconds(a), seconds(b)) for c, a, b in self.WINDOWS]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, seconds(self.END))
        # Neighbors of one center and one source meet exactly; only the change of center at Earth is joined. Nothing is moved across the burn.
        corrections = sw.join(craft, {SUN: 100, EARTH: 1, VENUS: 1})
        return craft, corrections

    def passes(self):
        stretches, _ = self.path()
        return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]

    def fetch(self):
        for name, *_ in self.SAMPLES:
            print(f"{name}: {len(self.sampled(name).t)} places", flush=True)

    def build(self):
        approaches = sw.compare(self.passes())
        stretches, corrections = self.path()
        for c in corrections:
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
        sw.write(self.place, [(self.CRAFT, fitted(stretches))])
        sw.credits(self.place, "Path of Mariner 2",
                   ["Credit: NASA/JPL-Caltech; John D. Anderson (JPL), by way of JPL Horizons.", "",
                    "One path, made by John D. Anderson from the Doppler tracking of the Venus encounter, the only tracking that is left: \"Data between orbital injection at Earth and the",
                    "TCM are not included and are presumably lost\", say Horizons' notes. The fit was integrated back to the course correction of September 4, 1962, where an instantaneous",
                    "burn of 467.5 m/s was worked out, and from there back to a parking orbit 118 km above Earth.", "",
                    "**Solid** over the eight days of the flyby, as the notes give no dates for the data that the fit used. **Dashed** (Calculated) before and after."],
                   stretches, {}, corrections, approaches)

    def reference(self):
        stretches, corrections = self.path()
        craft = str(self.CRAFT)
        # The closest pass from the samples, before the readers ask Horizons date by date.
        found = [(body, *sw.closest(stretches, body, around)) for body, around, _ in self.EVENTS]

        class Asked:
            file = "JPL Horizons"
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(craft, center, np.atleast_1d(np.asarray(t, float)))
        for s in stretches:
            s.reader = Asked()
        sw.references(self.place, stretches, corrections, [], [], 20261220, dict(venus=dict(utc=utc_text(found[0][1], 1), centerKm=found[0][2])))

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


# ---- MESSENGER (NASA, 2004 to 2015)

class Messenger:
    """The navigation team's final reconstruction of the whole mission (KinetX, for Johns Hopkins APL), from NASA's archive. Its notes: "Orbit data cut-off time: 30 APR 2015 19:24:00
    UTC", and "The ephemeris ends 1 second after the final estimated spacecraft-Mercury surface impact time of 30 APR 2015 19:26:01.166 UTC." The two minutes between are dashed."""
    CRAFT, key = -236, "messenger"
    DATA = NAIF + "pds/data/mess-e_v_h-spice-6-v1.0/messsp_1000/data/spk/"
    FINAL, LASER = "msgr_040803_150430_150430_od431sc_2.bsp", "msgr_140501_150429_recon_gsfc_1.bsp"
    FILES = {FINAL: (DATA, "2f0b08f3d45ec21f11ccc2286d538d714367c04710bdf391d5c48909d5f22125", 'The whole mission: "full-mission final reconstructed spacecraft trajectory", by the KinetX navigation team.'),
             LASER: (DATA, "2f22130c9d6be44c920df8c088f80f775fb8115ad7bfbcce546bf3d7ba9458ae", "The last year in orbit, reconstructed again by the laser altimeter's team at NASA Goddard: compared only.")}
    CENTERS = {1: MERCURY, 2: VENUS, 3: EARTH}
    CUT_OFF, IMPACT = "2015-04-30T19:24:00", "2015-04-30T19:26:01.166"
    WINDOWS = [(EARTH, None, "2004-08-06T00:00:00"), (EARTH, "2005-07-31T00:00:00", "2005-08-05T00:00:00"), (VENUS, "2006-10-22T00:00:00", "2006-10-27T00:00:00"),
               (VENUS, "2007-06-03T00:00:00", "2007-06-08T00:00:00"), (MERCURY, "2008-01-12T00:00:00", "2008-01-17T00:00:00"), (MERCURY, "2008-10-04T00:00:00", "2008-10-09T00:00:00"),
               (MERCURY, "2009-09-27T00:00:00", "2009-10-02T00:00:00"), (MERCURY, "2011-03-10T00:00:00", None)]
    NSSDC = "NASA's catalog of spacecraft (NSSDC), 2004-030A"
    # body, around (UTC), [(published km, the radius to take off, where, whether it must agree within 1%)]
    EVENTS = [(EARTH, "2005-08-02T19:13:00", [(2_347, 6_378.14, NSSDC, True)]),
              (VENUS, "2006-10-24T08:34:00", [(2_990, 6_051.8, NSSDC, False)]),
              (VENUS, "2007-06-05T23:08:00", [(337, 6_051.8, NSSDC + ', "approximately"', False), (338, 6_051.8, "Wikipedia, MESSENGER", False)]),
              (MERCURY, "2008-01-14T19:04:39", [(200.6, 2_439.7, "Horizons' notes on -236", False)]),
              (MERCURY, "2008-10-06T08:40:22", [(200, 2_439.7, NSSDC + ', "roughly"', False)]),
              (MERCURY, "2009-09-29T21:54:58", [(228, 2_439.7, NSSDC, False)])]
    place = Place(key, 8_000_000)
    place.tool = "build_inner_paths.py messenger"
    FIT_KM = float(os.environ.get("INNER_FIT_KM", sw.FIT_PLANET_KM))  # how closely the path is fitted near the planets

    @functools.lru_cache
    def path(self):
        final = Spk(self.place, self.FINAL, self.CRAFT, self.CENTERS)
        start, impact = final.span[0], utc(self.IMPACT)
        rows = [(start, final, TRACKED, f"`{self.FINAL}`: fitted to tracking"),
                (utc(self.CUT_OFF), final, PREDICTED, f"`{self.FINAL}`: after the last tracking, to the impact")]
        windows = [(c, seconds(a) if a else start, seconds(b) if b else impact) for c, a, b in self.WINDOWS]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, impact)
        corrections = sw.join(craft, {SUN: 200, EARTH: 5, VENUS: 5, MERCURY: 50})  # the seams between the solutions merged into the file, up to some km at Mercury
        return craft, corrections

    def passes(self):
        stretches, _ = self.path()
        return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]

    def impact(self):
        """Where the path ends on Mercury, by the IAU's turning of Mercury: (latitude, east longitude, height above a ball of 2,439.7 km)."""
        cassini.load()
        sp.furnsh(os.path.join(self.place.kernels, self.FINAL))
        Spk._open = None
        p = sp.spkpos(str(self.CRAFT), utc(self.IMPACT), "IAU_MERCURY", "NONE", "1")[0]  # Mercury's barycenter is Mercury: it has no moons
        r, lon, lat = sp.reclat(p)
        return np.degrees(lat), np.degrees(lon) % 360, r - 2_439.7

    def fetch(self):
        self.place.download(self.FILES)

    def build(self):
        approaches = sw.compare(self.passes())
        lat, lon, h = self.impact()
        print(f"impact: {lat:.2f} N, {lon:.2f} E ({360 - lon:.2f} W), {h:.2f} km from a ball of 2,439.7 km; published 54.4 N, 149.9 W")
        stretches, corrections = self.path()
        for c in corrections:
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
        self.compare_laser()
        sw.FIT_PLANET_KM = self.FIT_KM
        sw.write(self.place, [(self.CRAFT, fitted(stretches))])
        sw.credits(self.place, "Path of MESSENGER",
                   ["Credit: NASA/Johns Hopkins University Applied Physics Laboratory/Carnegie Institution of Washington; the MESSENGER navigation team at KinetX Aerospace, by way of NASA's",
                    "Navigation and Ancillary Information Facility (NAIF).", "",
                    "One file, the navigation team's final reconstruction of the whole mission. **Solid** to the last tracking, 19:24 UTC on April 30, 2015; **dashed** for the two minutes",
                    "after it, to the impact that the team estimated, 19:26:01 UTC."],
                   stretches, self.FILES, corrections, approaches)

    def compare_laser(self):
        """The last year in orbit by the final file and by the laser team's reconstruction, on 10 dates."""
        final, laser = Spk(self.place, self.FINAL, self.CRAFT, self.CENTERS), Spk(self.place, self.LASER, self.CRAFT, self.CENTERS)
        a, b = laser.span
        worst = 0
        for t in np.linspace(a + 3600, b - 3600, 10):
            km = np.linalg.norm(final.at(np.array([t]), MERCURY, t - 1, t + 1)[0] - laser.at(np.array([t]), MERCURY, t - 1, t + 1)[0])
            worst = max(worst, km)
            print(f"  {text_of(t)}: final and laser files {km:.3f} km apart")
        print(f"laser team against the final file: {worst:.3f} km at most")

    def reference(self):
        stretches, corrections = self.path()
        approaches = [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]
        sw.references(self.place, stretches, corrections, approaches, [], 20261221)

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


MISSIONS = {m.key: m for m in (Mariner2(), Messenger())}

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in MISSIONS or sys.argv[2] not in ("fetch", "build", "reference", "check"):
        raise SystemExit(__doc__)
    getattr(MISSIONS[sys.argv[1]], sys.argv[2])()
