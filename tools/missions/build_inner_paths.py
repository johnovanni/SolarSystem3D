"""Makes the paths of the missions to Mercury and Venus in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_inner_paths.py MISSION fetch|inspect|build|reference|check

MISSION    mariner2, messenger, magellan (more follow, one step of the plan at a time)
fetch      downloads the files from JPL Horizons or NAIF and keeps them in tools/missions/.cache/ (files already there are kept)
inspect    (magellan) prints what each file holds: its parts, centers and holes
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
DAY = 24 * HOUR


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


class Magellan:
    """The navigation team's orbits around Venus, from NASA's archive of 1996: made from the team's files on tapes, "There are both large and small gaps".
    The app keeps the first cycle of mapping, the aerobraking, and the last weeks; between them the craft is in orbit, orbit not drawn."""
    CRAFT, key = -18, "magellan"
    NAV, GRAV = NAIF + "MGN/kernels/spk/nav/", NAIF + "MGN/kernels/spk/jplgrav_2006/"
    PRE, CYCLE1, AERO, CYCLE6, GRAV1 = "PRECYCL1.BSP", "CYCLE1.BSP", "AEROBRAK.BSP", "CYCLE6.BSP", "mgn_cycle1_grav.bsp"
    FILES = {PRE: (NAV, "297f2aa7188268528bfdc80aaa3da3086234c5de77a9bc77561f1ed555f99670", "The only tracked path before the first cycle of mapping: 1990-08-16 to 17."),
             CYCLE1: (NAV, "a1840ac7addf002e0bcb659d6e2f5972247be269361e5534810fd90e4c117e6b", "The first cycle of mapping, 1990-09-15 to 1991-05-16, with holes where the tapes could not be read: used from 1991-05-01."),
             AERO: (NAV, "b9e555bba7e136ba15d1b4ef5bc9f4a5c07b4bfcf67a839580ca6fd0ca557982", "The aerobraking, 1993-05-25 to 1993-08-16."),
             CYCLE6: (NAV, "b232fb313f9161876929640aa0d4e3f0827a6c328737032cf9161341c354ef14", "The sixth cycle, 1994-04-15 to the end: its last weeks."),
             GRAV1: (GRAV, "9fbb3444d6b65ab1065575f7a81e2e99e9876784898ec22bdfb2ce6fea95cc4e", "The first cycle worked out again from the gravity data by JPL in 2006, 1990-09-15 to 1991-05-01: used in place of the navigation team's.")}
    place = Place(key, 8_000_000)
    place.tool = "build_inner_paths.py magellan"
    # Wikipedia, Magellan (spacecraft): the booster fired on "May 5, 1989 01:06:00 UTC, sending the spacecraft into a Type IV heliocentric orbit where it would circle
    # the Sun 1.5 times, before reaching Venus 15 months later on August 10, 1990", the insertion at 17:00 UTC; "Loss of contact at 10:05:00 UTC" on October 13, 1994.
    DEPART, ARRIVE, END = "1989-05-05T01:06:00", "1990-08-10T17:00:00", "1994-10-13T10:05:01"  # a second past the loss of contact, so that its moment is on the path
    LAST_WEEKS = "1994-08-29T00:00:00"  # the end of the fifth cycle; then the orbit was lowered, for the "Windmill" experiment and the end
    SEAM_KM = 50                       # parts of a file that end further apart than this: the one before is a forecast that drifted
    NEAR_VENUS_KM = 20_000              # the worked-out path stops this far from the center of Venus: it was not tracked, and would end in the middle of Venus
    GM_SUN = 1.32712440041279419e11     # km3/s2, DE440

    @functools.lru_cache
    def ellipse(self):
        """The craft's state, from the Sun, as it left Earth: on an ellipse round the Sun alone that reaches the center of Venus at the insertion after a
        turn and a half, as published (between 540 and 720 degrees)."""
        t0, t1 = utc(self.DEPART), utc(self.ARRIVE)
        r0, r1 = cassini.app_planet(EARTH, t0)[0], cassini.app_planet(VENUS, t1)[0]
        earth_v = (cassini.app_planet(EARTH, t0 + 60)[0] - cassini.app_planet(EARTH, t0 - 60)[0]) / 120
        end = lambda v: sp.prop2b(self.GM_SUN, np.concatenate([r0, v]), t1 - t0)[:3]
        found = []
        for f in np.linspace(0.80, 1.0, 41):
            v = earth_v * f
            for _ in range(40):
                miss = end(v) - r1
                if np.linalg.norm(miss) < 1:
                    break
                jac = np.column_stack([(end(v + dv) - end(v - dv)) / 2e-3 for dv in np.eye(3) * 1e-3])
                v = v - np.linalg.solve(jac, miss)
            else:
                continue
            states = [sp.prop2b(self.GM_SUN, np.concatenate([r0, v]), s) for s in np.linspace(0, t1 - t0, 2000)]
            swept = sum(np.arccos(np.clip(np.dot(a[:3], b[:3]) / np.linalg.norm(a[:3]) / np.linalg.norm(b[:3]), -1, 1)) for a, b in zip(states, states[1:]))
            if not any(np.linalg.norm(v - w) < 1e-3 for w, *_ in found):
                found.append((v, np.degrees(swept), np.linalg.norm(v - earth_v)))
        for v, swept, vinf in found:
            print(f"  an ellipse: {swept:.0f} degrees round the Sun, leaving Earth at {vinf:.3f} km/s")
        v, swept, vinf = min((x for x in found if 540 < x[1] < 720), key=lambda x: x[2])
        arrive = sp.prop2b(self.GM_SUN, np.concatenate([r0, v]), t1 - t0 - 60)[3:] - (cassini.app_planet(VENUS, t1)[0] - cassini.app_planet(VENUS, t1 - 120)[0]) / 120
        print(f"the cruise: {swept:.0f} degrees round the Sun; leaving Earth at {vinf:.3f} km/s, reaching Venus at {np.linalg.norm(arrive):.3f} km/s")
        return t0, np.concatenate([r0, v])

    class Conic:
        file = "worked out by the tool: an ellipse round the Sun"

        def __init__(self, place, t0, state):
            self.place, self.t0, self.state = place, t0, state

        def edges(self):
            return []

        def at(self, t, center, first, last):
            t = np.atleast_1d(np.asarray(t, float))
            return np.array([sp.prop2b(Magellan.GM_SUN, self.state, s - self.t0)[:3] for s in t]) - sw.from_sun(self.place, center, t)

    @functools.lru_cache
    def path(self):
        t0, state = self.ellipse()
        conic = self.Conic(self.place, t0, state)
        t1 = utc(self.ARRIVE)
        far = lambda t: np.linalg.norm(conic.at([t], VENUS, t, t)[0]) - self.NEAR_VENUS_KM
        a, b = t1 - DAY, t1
        for _ in range(60):
            a, b = (a, (a + b) / 2) if far((a + b) / 2) < 0 else ((a + b) / 2, b)
        cut = a
        print(f"the worked-out path stops {(t1 - cut) / 60:.0f} minutes before the insertion, {self.NEAR_VENUS_KM:,} km from Venus")
        words = "worked out: an ellipse round the Sun from Earth to Venus"
        cruise = [sw.Stretch(self.place, self.CRAFT, s, e, conic, words, CALCULATED, c)
                  for c, s, e in [(EARTH, t0, t0 + 3 * DAY), (SUN, t0 + 3 * DAY, t1 - 3 * DAY), (VENUS, t1 - 3 * DAY, cut)]]
        blocks, run = [cruise], []
        for f, a, b in [(self.PRE, None, None), (self.GRAV1, None, None), (self.CYCLE1, Spk(self.place, self.GRAV1, self.CRAFT).span[1], None), (self.AERO, None, None),
                        (self.CYCLE6, self.LAST_WEEKS, self.END)]:
            for x, y, spk, kept in self.spans(f, a, b, last=b == self.END):
                if run and x > run[-1].end + 1:
                    blocks.append(run)
                    run = []
                words = f"`{f}`: " + ("JPL's orbit of 2006, from the gravity data" if f == self.GRAV1 else "the navigation team's orbit")
                run.append(sw.Stretch(self.place, self.CRAFT, x, y, spk, words if kept else words + ", where its forecast had drifted", TRACKED if kept else PREDICTED, VENUS))
        blocks.append(run)
        corrections = [c for block in blocks for c in sw.join(block, {SUN: 200, EARTH: 5, VENUS: self.SEAM_KM})]
        return blocks, corrections

    def spans(self, f, lo=None, hi=None, last=False):
        """The tracked spans of one file between two times, as (start, end, file, kept), one for each of its parts, with every sliver of under a minute between two
        parts given to the one before. Where a part ends more than SEAM_KM from the part after it, it is a forecast that had drifted: it is kept only until its drift,
        taken to grow evenly from nothing at its start, reaches SEAM_KM, and the rest is left out, a hole. If it is the last part ('last'), the rest is kept dashed:
        a path cannot end in a hole."""
        spk = Spk(self.place, f, self.CRAFT, {2: VENUS})
        lo, hi = utc(lo) if isinstance(lo, str) else (lo or spk.span[0]), utc(hi) if isinstance(hi, str) else (hi or spk.span[1])
        parts = sorted(spk.parts)
        good = {}
        for (a0, a1, _), (b0, b1, _) in zip(parts, parts[1:]):
            if b0 > a1 + 60:
                continue
            km = float(np.linalg.norm(spk.at([b0], VENUS, a0, a1)[0] - spk.at([b0], VENUS, b0, b1)[0]))  # each part where the next begins
            if km > self.SEAM_KM:
                good[(a0, a1)] = a0 + (min(a1, b0) - a0) * self.SEAM_KM / km
                print(f"  {f}: the part {text_of(a0)} to {text_of(a1)} ends {km:,.1f} km from the next; kept to {text_of(good[(a0, a1)])}")
        cuts = sorted({lo, hi} | {t for t in spk.edges() if lo + 1 < t < hi - 1})
        spans = []
        for x, y in zip(cuts, cuts[1:]):
            covering = [p for p in parts if p[0] - 0.01 <= (x + y) / 2 <= p[1] + 0.01]
            if not covering:
                if spans and y - x < 60:  # a sliver between two parts: the one before goes on over it
                    spans[-1][1] = y
                continue
            k = spk.part_at((x + y) / 2)
            g = good.get(spk.parts[k][:2], y)
            if x < g:
                spans.append([x, min(g, y), True])
            if g < y and last and y >= hi - 1:
                spans.append([max(g, x), y, False])
        return [(x, y, spk, kept) for x, y, kept in spans]

    def compare_grav(self):
        """The first cycle by the navigation team (1996) and by JPL's work on the gravity data (2006), on 10 dates."""
        nav, grav = Spk(self.place, self.CYCLE1, self.CRAFT, {2: VENUS}), Spk(self.place, self.GRAV1, self.CRAFT, {2: VENUS})
        a, b = max(nav.span[0], grav.span[0]), min(nav.span[1], grav.span[1])
        worst = 0
        for t in np.linspace(a + DAY, b - DAY, 10):
            try:
                k1, k2 = nav.parts[nav.part_at(t)], grav.parts[grav.part_at(t)]
            except SystemExit:
                print(f"  {text_of(t)}: in a hole of one of them")
                continue
            km = np.linalg.norm(nav.at([t], VENUS, k1[0], k1[1])[0] - grav.at([t], VENUS, k2[0], k2[1])[0])
            worst = max(worst, km)
            print(f"  {text_of(t)}: 1996 and 2006 {km:.3f} km apart")
        print(f"the navigation team's orbit against JPL's of 2006: {worst:.3f} km at most")

    def build(self):
        blocks, corrections = self.path()
        for block, after in zip(blocks, blocks[1:]):
            print(f"  hole {text_of(block[-1].end)} to {text_of(after[0].start)}: {(after[0].start - block[-1].end) / HOUR:,.1f} h")
        for c in corrections:
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}")
        end = blocks[-1][-1]
        print(f"the end, {text_of(end.end)}: {np.linalg.norm(end.source([end.end])[0]) - 6_051.8:.1f} km above a ball of 6,051.8 km")
        self.compare_grav()
        stretches = [s for block in blocks for s in block]
        sw.write(self.place, [(self.CRAFT, fitted(stretches))])
        sw.credits(self.place, "Path of Magellan",
                   ["Credit: NASA/JPL; the Magellan navigation team, by way of NASA's Navigation and Ancillary Information Facility (NAIF), which made the team's files of 1990 to",
                    "1994 into SPICE files in 1996; and JPL, which worked out the first cycle again from the gravity data in 2006.", "",
                    "No tracked path of the cruise was found: it is **worked out** (dashed), an ellipse round the Sun alone from Earth, where the booster fired, to Venus at the",
                    "insertion. Around Venus the path is tracked (solid), where the tapes could be read: the first cycle of mapping (JPL's work of 2006, which fills the holes in",
                    "the tapes of late 1990), the aerobraking, and the last weeks. In the holes Magellan is in orbit, and its orbit is not drawn.", "",
                    f"The navigation team's files are a string of orbits, each worked out from the tracking and then carried on as a forecast until the next. Where one ends more than",
                    f"{Magellan.SEAM_KM} km from the next, its forecast had drifted: it is kept only until its drift, taken to grow evenly from nothing at its start, reaches {Magellan.SEAM_KM} km,",
                    "and the rest is a hole. That the drift grows evenly is an assumption: the files cannot show how a forecast drifted, and where it grew more slowly at first, more",
                    "of each forecast could have been kept. So the aerobraking has holes of 10 minutes, 13 hours and 5 days, and the last two days holes of 1 to 5 hours. The last forecast,",
                    "from 1994-10-12 10:46 to the loss of contact, is drawn **predicted** (dashed), as a path cannot end in a hole: the next orbit in the file begins ten hours",
                    "after the loss of contact, 8,680 km from it, so where Magellan was in its orbit at the end is uncertain by thousands of km."],
                   stretches, self.FILES, corrections, [])

    def reference(self):
        blocks, corrections = self.path()
        sw.references(self.place, [s for block in blocks for s in block], corrections, [], [], 20261222)

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")

    def fetch(self):
        self.place.download(self.FILES)

    def inspect(self):
        """What each file holds: its segments' centers and spans, and every hole over 6 hours."""
        for f in self.FILES:
            path = os.path.join(self.place.kernels, f)
            spans = []
            for handle in [sp.dafopr(path)]:
                sp.dafbfs(handle)
                while sp.daffna():
                    dc, ic = sp.dafus(sp.dafgs(n=125), 2, 6)
                    if ic[0] == self.CRAFT:
                        spans.append((dc[0], dc[1], ic[1], ic[2], ic[3]))
                sp.dafcls(handle)
            spans.sort()
            centers = sorted({c for _, _, c, _, _ in spans})
            print(f"{f}: {len(spans)} segments, centers {centers}, frames {sorted({fr for *_, fr, _ in spans})}, types {sorted({ty for *_, ty in spans})}, {text_of(spans[0][0])} to {text_of(max(b for _, b, *_ in spans))}")
            end = spans[0][1]
            for a, b, *_ in spans[1:]:
                if a - end > 6 * HOUR:
                    print(f"    hole {text_of(end)} to {text_of(a)}: {(a - end) / HOUR:.1f} h")
                end = max(end, b)


def seconds_of_jd(jd):
    return (jd - 2451545.0) * DAY


class Slice:
    """Evenly spaced samples of one solution, by ten-point Lagrange interpolation; near the ends it uses the outermost ten (as build_dawn_paths.Slice). The step is
    taken over the whole span, as cassini.Samples does: the first two samples give it with an error of 1e-8 that grows to 0.7 s, 28 km, over 13,000 steps."""
    def __init__(self, t, km):
        self.t, self.km, self.step = t, km, (t[-1] - t[0]) / (len(t) - 1)

    def at(self, t):
        u = (np.atleast_1d(np.asarray(t, float)) - self.t[0]) / self.step
        first = np.clip(np.floor(u).astype(int) - 4, 0, len(self.km) - 10)
        u, out = u - first, 0
        for i in range(10):
            out = out + np.prod([(u - j) / (i - j) for j in range(10) if j != i], axis=0)[:, None] * self.km[first + i]
        return out


def in_orbit(km, speed, seconds, gm):
    """Where a craft is so many seconds later, by the pull of one world alone (Runge-Kutta, steps of 5 seconds: within a meter)."""
    pull, x, v = lambda q: -gm * q / np.linalg.norm(q) ** 3, np.array(km), np.array(speed)
    n = max(1, int(np.ceil(seconds / 5)))
    h = seconds / n
    for _ in range(n):
        a = pull(x)
        b = pull(x + h / 2 * v)
        c = pull(x + h / 2 * v + h * h / 4 * a)
        d = pull(x + h * v + h * h / 2 * b)
        x, v = x + h * v + h * h / 6 * (a + b + c), v + h / 6 * (a + 2 * b + 2 * c + d)
    return x


class Sliced:
    """Evenly spaced samples of a chain of solutions, cut where one ends and the next begins somewhere else, so that no interpolation runs across a jump. A jump
    shows as a step whose change of place differs from what the speeds at its two ends make of it, and from its neighbors' (as in build_dawn_paths). Cuts
    closer than ten samples are not made: each part needs ten for its interpolation."""
    def __init__(self, samples, least_km, gm=0.0, burns=()):
        """burns: moments of engine burns, which are not jumps either. gm: of the world it goes around, km3/s2. Where the samples are far apart for the turn the craft makes, as at the lowest part of an orbit, the turn itself looks like
        a jump; with gm, only a step counts that the orbit around that world does not make either (Akatsuki, SS-036)."""
        t, p, v, step = samples.t, samples.km, samples.speed, samples.step
        miss = p[1:] - p[:-1] - (v[1:] + v[:-1]) / 2 * step
        apart = np.zeros(len(miss))
        apart[1:-1] = np.linalg.norm(miss[1:-1] - (miss[:-2] + miss[2:]) / 2, axis=1)
        if gm:
            off = [float(np.linalg.norm(p[k + 1] - in_orbit(p[k], v[k], step, gm))) if apart[k] > least_km else 0.0 for k in range(len(miss))]
            apart = np.where(np.array(off) > least_km, apart, 0.0)
        for burn in burns:
            apart[:-1][np.abs(t[:-2] + step / 2 - burn) < step] = 0.0
        found = [int(k) + 1 for k in np.flatnonzero(apart > least_km) if apart[k] == apart[max(0, k - 2):k + 3].max()]
        cuts = [0]
        for k in found:
            if k - cuts[-1] >= 10 and len(t) - k >= 10:
                cuts.append(k)
        cuts.append(len(t))
        self.parts = [(t[a] - (step / 2 if a else 0), t[b - 1] + (step / 2 if b < len(t) else 0), Slice(t[a:b], p[a:b])) for a, b in zip(cuts, cuts[1:])]
        self.jumps = sorted((float(apart[k - 1]) for k in cuts[1:-1]), reverse=True)

    def edges(self):
        return [a for a, _, _ in self.parts[1:]]

    def at(self, t, first, last):
        middle = float(np.median(np.clip(t, first + 1, last - 1)))  # no jump lies between first and last, so any of them tells which part it is
        return next((x for a, b, x in self.parts if a - 1e-3 <= middle <= b + 1e-3), self.parts[-1][2]).at(t)


class Akatsuki:
    """From JPL Horizons, object -5: the ISAS/JAXA/JPL navigation team's reconstruction to 2024-04-26, when contact was lost, then JAXA's preliminary solution and
    prediction to 2025-08-24. Past Venus in 2010, when the engine failed; five years around the Sun; into orbit at the second try, in 2015."""
    CRAFT, key = -5, "akatsuki"
    # Horizons' last file runs to 2025-08-24, but from 22:40 UTC on 2025-07-30 it puts the craft 456 million km from Venus (scientific-inconsistencies list): the
    # path ends before that, a week into JAXA's prediction.
    START, TRACKED_TO, END = "2010-05-21T00:53:00", "2024-04-26T00:00:00", "2025-07-30T21:00:00"
    # (name, center, from, to, step in seconds). Around Venus the orbits pass 400 to some 12,000 km up at about 10 km/s, every 9 to 14 days: 5 minutes is a
    # fourth of a radian of the turn at the lowest, which ten-point interpolation follows to well under a km (the speeds are checked in build).
    # Around the Sun, an hour: the burns of 2011 and 2015 bend the path within hours.
    SAMPLES = [("earth", EARTH, START, "2010-05-24T00:00:00", 120), ("sun-1h-1", SUN, "2010-05-22T00:00:00", "2010-12-31T00:00:00", HOUR),
               ("venus-1", VENUS, "2010-12-02T00:00:00", "2010-12-12T00:00:00", 120), ("sun-1h-2", SUN, "2010-12-08T00:00:00", "2015-12-06T00:00:00", HOUR),
               ("venus-2", VENUS, "2015-11-28T00:00:00", "2025-08-23T23:00:00", 300)]
    # Horizons' path is a chain of the team's solutions, and where one ends the next begins up to 75 km away: the samples are cut there (Sliced) and the pieces
    # joined, as for Dawn. A jump under these sizes is left to the interpolation.
    LEAST_JUMP_KM, LEAST_JUMP_SUN_KM = 1.0, 5.0
    ORBITS = {"venus-2": 324_858.592}       # {series: GM}: where the lowest part of an orbit must not be taken for a jump
    BURNS = ["2015-12-20T14:12:30"]         # nor the burn at the lowest point that brought the farthest one closer
    WINDOWS = [(EARTH, START, "2010-05-23T00:00:00"), (VENUS, "2010-12-03T00:00:00", "2010-12-11T00:00:00"), (VENUS, "2015-11-29T00:00:00", END)]
    EVENTS = [(VENUS, "2010-12-07T00:00:00", [(550, 6051.8, "Wikipedia, Akatsuki (spacecraft), its infobox", True)])]
    WORDS = ("JPL Horizons: the navigation team's reconstruction", "JPL Horizons: JAXA's preliminary solution and prediction, after contact was lost")
    # The night of the insertion: three of the team's solutions meet at 23:02, 00:02 (25 km apart, 615 km above Venus) and 02:02 (118 km apart), and the joins bend
    # the path between them: dashed (Calculated), so that it is not taken for tracking (final review).
    JOINED = [("2015-12-06T22:00:00", "2015-12-07T03:00:00")]
    place = Place(key, 1_500_000)
    place.tool = "build_inner_paths.py akatsuki"

    @functools.lru_cache
    def sampled(self, name):
        _, center, a, b, step = next(x for x in self.SAMPLES if x[0] == name)
        return self.place.exact_series(f"craft-{name}", self.CRAFT, center, seconds(a), seconds(b), step, True)

    @functools.lru_cache
    def sliced(self, name):
        _, center, *_ = next(x for x in self.SAMPLES if x[0] == name)
        return Sliced(self.sampled(name), self.LEAST_JUMP_SUN_KM if center == SUN else self.LEAST_JUMP_KM, self.ORBITS.get(name, 0.0), [seconds(b) for b in self.BURNS])

    def source(self):
        return Akatsuki.Source(self)

    class Source:
        """The craft from the first series in SAMPLES of the center asked for that holds the date, by the solution that holds the stretch."""
        file, rank = "JPL Horizons", 0

        def __init__(self, mission):
            self.mission = mission

        def edges(self):
            return sorted({e for name, *_ in self.mission.SAMPLES for e in self.mission.sliced(name).edges()})

        def at(self, t, center, first, last):
            t = np.atleast_1d(np.asarray(t, float))
            out = np.full((len(t), 3), np.nan)
            for name, of, a, b, _ in self.mission.SAMPLES:
                if of != center:
                    continue
                inside = np.isnan(out[:, 0]) & (t >= seconds(a) - 1) & (t <= seconds(b) + 1)
                if inside.any():
                    out[inside] = self.mission.sliced(name).at(t[inside], first, last)
            if np.isnan(out).any():
                raise SystemExit(f"No samples from {sw.NAMES[center]} at {text_of(t[np.isnan(out[:, 0])][0])}")
            return out

    @functools.lru_cache
    def path(self):
        source = self.source()
        rows = [(seconds(self.START), source, TRACKED, self.WORDS[0])]
        for a, b in self.JOINED:  # hours where the team's solutions meet and are joined: they match none of them
            rows += [(seconds(a), source, CALCULATED, self.WORDS[0] + ", joined where its solutions meet"), (seconds(b), source, TRACKED, self.WORDS[0])]
        rows.append((seconds(self.TRACKED_TO), source, PREDICTED, self.WORDS[1]))
        windows = [(c, seconds(a), seconds(b)) for c, a, b in self.WINDOWS]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, seconds(self.END))
        corrections = sw.join(craft, {SUN: 600, EARTH: 1, VENUS: 150, MERCURY: 150})
        return craft, corrections

    def fetch(self):
        for name, *_ in self.SAMPLES:
            got = self.sampled(name)
            t, err = got.speed_error()
            cut = self.sliced(name)
            print(f"{name}: {len(got.t)} places in {len(cut.parts)} solutions; jumps up to {max(cut.jumps, default=0):.1f} km; the interpolated speed is off by "
                  f"{err.max() * 1000:.2f} m/s at most, at {text_of(t[err.argmax()])}", flush=True)

    def passes(self):
        stretches, _ = self.path()
        return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]

    def build(self):
        stretches, corrections = self.path()
        print("the pass of 2010:", sw.closest(stretches, VENUS, "2010-12-07T00:00:00", 48))
        approaches = sw.compare(self.passes()) if self.EVENTS else []
        for c in corrections:
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
        sw.write(self.place, [(self.CRAFT, fitted(stretches))])
        sw.credits(self.place, "Path of Akatsuki",
                   ["Credit: JAXA/ISAS; the ISAS, JAXA and JPL navigation team, by way of JPL Horizons.", "",
                    "One path from Horizons' object -5: the team's final reconstruction, fitted to the tracking up to 2024-04-26, when contact was lost (**solid**); then JAXA's",
                    "preliminary solution to 2025-07-23 and its prediction to 2025-08-24 (**dashed**, Predicted). Horizons' notes: \"Final reconstruction fit to tracking data",
                    "up to 2024-Apr-26. Preliminary solution 2024-Apr-26 to 2025-Jul-23, prediction thereafter.\"", "",
                    "Horizons' last file runs to 2025-08-24, but from 22:40 UTC on 2025-07-30 it puts the craft 456 million km from Venus, so the path ends at 21:00 TDB that day.", "",
                    "Horizons' path is a chain of the team's solutions, and where one ends the next can begin up to 118 km away (the largest at Venus, on 2015-12-07 at 02:00, as the",
                    f"approach gives way to the orbit). The samples are cut at every jump over {Akatsuki.LEAST_JUMP_KM:.0f} km ({Akatsuki.LEAST_JUMP_SUN_KM:.0f} km around the Sun), so that no",
                    "interpolation runs across one, and the pieces are joined below. On the night of the insertion three solutions meet within three hours, one of them 615 km above",
                    "Venus, so from 22:00 to 03:00 TDB the joined path matches none of them: it is drawn **dashed** (Calculated)."],
                   stretches, {}, corrections, approaches)

    def reference(self):
        stretches, corrections = self.path()
        craft = str(self.CRAFT)

        class Asked:
            file = "JPL Horizons"
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(craft, center, np.atleast_1d(np.asarray(t, float)))
        for x in stretches:
            x.reader = Asked()
        sw.references(self.place, stretches, corrections, [], [], 20261221)
        self.away_from_cuts()

    def away_from_cuts(self):
        """Leaves out of the reference the dates within a sample's step of a cut between two of the team's solutions: where between the two samples the file goes from
        one to the next is not known (the cut is halfway), so the move made there cannot be compared with Horizons (final review: 1.6 km from Horizons, 118 km by the move)."""
        import json
        steps = {c: min(st for _, cc, *_, st in self.SAMPLES if cc == c) for _, c, *_ in self.SAMPLES}
        edges = np.array(self.source().edges())
        doc = json.load(open(self.place.reference, encoding="utf-8"))
        keep = [r for r in doc["rows"] if np.abs(edges - seconds_of_jd(r["jdTdb"])).min() > steps.get(r["center"], HOUR)]
        print(f"{len(doc['rows']) - len(keep)} dates within a sample's step of a cut left out of the reference")
        doc["rows"] = keep
        with open(self.place.reference, "w", encoding="utf-8", newline="\n") as f:
            json.dump(doc, f, indent=1, ensure_ascii=False)
            f.write("\n")

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


class BepiColombo(Akatsuki):
    """MPO from JPL Horizons, object -121 (ESA's file bc_mpo_fcp_00253, fitted to the tracking through 2026-12-14 and predicted to 2027-04-10), with Mio on it until
    the separation, and Mio from ESA's file of its forecast, made in May 2026 (dashed). Horizons' path is cut where its solutions meet, as Akatsuki's."""
    CRAFT, MIO, key = -121, -68, "bepicolombo"
    ORBITS, BURNS = {}, []
    START, TRACKED_TO, END = "2018-10-20T02:14:00", "2026-12-14T00:00:00", "2027-04-10T23:00:00"
    MIO_FILE, MIO_SEPARATION = "bc_mmo_jlp_20261209_20271210_v01.bsp", "bc_mmo_separation_20261209_20261209_v01.bsp"
    ESA = "https://spiftp.esac.esa.int/data/SPICE/BEPICOLOMBO/kernels/spk/"
    FILES = {MIO_FILE: (ESA, "b0c0d05db594617ba0643ccd4cfdd4f0746b7657cb929580663a764155f4b556",
                        "Mio's forecast \"as delivered by the Flight Dynamics team on May 27, 2026\", from Mercury, 2026-12-09 22:48:51 UTC to 2027-12-09."),
             MIO_SEPARATION: (ESA, "44c0f3ff754c496c9c4ef3595bd4d77cff9a9b18ffeb3f3598029961c87856ad",
                              "Mio from MPO for the 54 seconds before the forecast begins, 22:47:57 to 22:48:51 UTC: read for the distance only.")}
    # (name, center, from, to, step in seconds): 2 minutes near the worlds, an hour around the Sun (the electric engine pushes for months, smoothly).
    FLYBYS = [(EARTH, "2020-04-10T04:25:00", 12_700), (VENUS, "2020-10-15T03:58:00", 10_720), (VENUS, "2021-08-10T13:52:00", 552),
              (MERCURY, "2021-10-01T23:35:00", 199), (MERCURY, "2022-06-23T09:44:00", 200), (MERCURY, "2023-06-19T19:34:00", 236),
              (MERCURY, "2024-09-04T21:48:00", 165), (MERCURY, "2024-12-01T14:23:00", 37_626), (MERCURY, "2025-01-08T05:59:00", 295)]
    RADII = {EARTH: 6_378.14, VENUS: 6_051.8, MERCURY: 2_439.7}
    ARRIVE = "2026-10-15T00:00:00"  # from here the path is counted from Mercury: Wikipedia has the stack 200,000 km away on October 18
    WIKIPEDIA = "Wikipedia, BepiColombo, its table of the mission"

    @property
    def SAMPLES(self):
        out = [("earth-0", EARTH, self.START, "2018-10-23T00:00:00", 120), ("sun", SUN, "2018-10-21T00:00:00", "2026-10-20T00:00:00", HOUR)]
        for k, (body, when, _) in enumerate(self.FLYBYS):
            t = utc(when)
            out.append((f"pass-{k + 1}", body, utc_text(t - 4 * DAY, 0)[:19], utc_text(t + 4 * DAY, 0)[:19], 120))
        out.append(("mercury", MERCURY, "2026-10-10T00:00:00", self.END, 120))
        return out

    @property
    def WINDOWS(self):
        out = [(EARTH, self.START, "2018-10-22T00:00:00")]
        for body, when, _ in self.FLYBYS:
            t = utc(when)
            out.append((body, utc_text(t - 3 * DAY, 0)[:19], utc_text(t + 3 * DAY, 0)[:19]))
        return out + [(MERCURY, self.ARRIVE, self.END)]

    @property
    def EVENTS(self):
        return [(body, when, [(km, self.RADII[body], self.WIKIPEDIA, True)]) for body, when, km in self.FLYBYS]

    LEAST_JUMP_KM, LEAST_JUMP_SUN_KM = 1.0, 5.0
    WORDS = ("JPL Horizons: ESA's reconstruction of MPO", "JPL Horizons: ESA's prediction for MPO")
    JOINED = []

    def __init__(self):
        self.place = Place(self.key, 2_500_000)
        self.place.tool = "build_inner_paths.py bepicolombo"
        self.place.kernels = os.path.join(base.CACHE, "bepi-kernels")

    class Shifted:
        """A source read some time later than asked: Mio's forecast, which has Mio on the orbit it reached but 93 minutes off along it."""
        def __init__(self, source, seconds):
            self.source, self.seconds, self.file = source, seconds, source.file

        def edges(self):
            return [e - self.seconds for e in self.source.edges()]

        def at(self, t, center, first, last):
            return self.source.at(np.atleast_1d(np.asarray(t, float)) + self.seconds, center, first + self.seconds, last + self.seconds)

    @functools.lru_cache
    def shift(self):
        """How much later ESA's forecast must be read so that Mio is at MPO's place where the forecast begins, to a second: the orbit of the forecast is the one
        MPO was on at the separation (590 by 11,638 km up, 9.30 hours, to 1 km and 0.1 degrees), but Mio is placed 93 minutes off along it. The forecast was made in
        May 2026, before the insertion burn of November 21 stopped early and the arrival was planned again."""
        spk = Spk(self.place, self.MIO_FILE, self.MIO, {199: MERCURY})
        a = spk.span[0]
        mpo = self.source().at([a], MERCURY, a - HOUR, a + HOUR)[0]
        apart = lambda d: float(np.linalg.norm(spk.at([a + d], MERCURY, a + d, a + d + 2)[0] - mpo))
        lo, hi = min(((apart(d), d) for d in np.arange(0, 9.3 * HOUR, 30)))[1] + np.array([-60.0, 60.0])
        for _ in range(60):
            m1, m2 = lo + (hi - lo) / 3, hi - (hi - lo) / 3
            lo, hi = (lo, m2) if apart(m1) < apart(m2) else (m1, hi)
        d = round((lo + hi) / 2)
        print(f"Mio's forecast begins {apart(0):,.1f} km from MPO, on the same orbit; read {d / 60:.2f} minutes later it is {apart(d):.1f} km from it")
        return spk, d

    @functools.lru_cache
    def mio(self):
        """Mio's forecast, read later by shift(), and eased at its start onto MPO's place (it rode on MPO until then) over an hour."""
        spk, d = self.shift()
        source = self.Shifted(spk, d)
        a, b = spk.span[0], spk.span[1] - d
        words = f"`{self.MIO_FILE}`: ESA's forecast of May 2026, read {d / 60:.0f} minutes later"
        mio = sw.stretches(self.place, self.MIO, [(a, source, PREDICTED, words)], [(MERCURY, a, b)], b)  # one for each part of the file
        mpo = next(x for x in self.path()[0] if x.start <= a <= x.end and x.center == MERCURY)
        km = mpo.source([a])[0] - mio[0].source([a])[0]
        mio[0].offsets.append((a, 1, min(HOUR, (mio[0].end - a) / 2), km))
        print(f"Mio's path begins {np.linalg.norm(km):,.3f} km from MPO's at {utc_text(a, 0)}; eased over an hour")
        return mio, dict(craft=self.MIO, jdTdb=base.jd_of(a), date=text_of(a), km=float(np.linalg.norm(km)), days=HOUR / DAY, after=True,
                           file=mio[0].origin, ontoFile="JPL Horizons: MPO", center=MERCURY, ontoCenter=MERCURY)

    def fetch(self):
        self.place.download(self.FILES)
        super().fetch()

    def build(self):
        approaches = sw.compare(self.passes())
        stretches, corrections = self.path()
        mio, joined = self.mio()
        mio = list(mio)
        for c in corrections:
            if c["km"] > 20:
                print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
        sw.write(self.place, [(self.CRAFT, fitted(stretches)), (self.MIO, fitted(mio))])
        sw.credits(self.place, "Paths of BepiColombo: MPO and Mio",
                   ["Credit: ESA, JAXA; ESA's flight dynamics team, by way of JPL Horizons (MPO) and ESA's SPICE archive (Mio).", "",
                    "**MPO** (-121), ESA's Mercury Planetary Orbiter, carried Mio and the transfer module until it reached Mercury: Horizons' object -121, \"data fit through",
                    "2026-Dec-14, prediction thereafter\": **solid** to 2026-12-14, **dashed** (Predicted) to 2027-04-10, where Horizons' file ends.", "",
                    "**Mio** (-68), JAXA's Mercury Magnetospheric Orbiter, rode on MPO until the separation at 22:47 UTC on 2026-12-09. Its own path is ESA's forecast, made",
                    "in May 2026, before the insertion burn of November 21 stopped early and the arrival was planned again. Its orbit is the one MPO was on at the separation",
                    "(590 by 11,638 km up, 9.30 hours, in the same plane to 0.1 degrees), but it places Mio 93 minutes off along it, 5,400 km from MPO. So the app reads the",
                    f"forecast {self.shift()[1] / 60:.2f} minutes later, which puts Mio where MPO was, and eases the last km over an hour (see the joins). **Dashed** (Predicted)",
                    "to 2027-12-09, less those minutes.", "",
                    "Horizons' path is a chain of ESA's solutions; where one ends and the next begins elsewhere the samples are cut and the pieces joined, as for Akatsuki."],
                   stretches + mio, self.FILES, corrections + [joined], approaches)

    def reference(self):
        stretches, corrections = self.path()
        mio, joined = self.mio()
        craft = str(self.CRAFT)

        class Asked:
            file = "JPL Horizons"
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(craft, center, np.atleast_1d(np.asarray(t, float)))
        for x in stretches:
            x.reader = Asked()
        sw.references(self.place, stretches + mio, corrections + [joined], [], [], 20261222)
        self.away_from_cuts()


MISSIONS = {m.key: m for m in (Mariner2(), Messenger(), Magellan(), Akatsuki(), BepiColombo())}

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in MISSIONS or sys.argv[2] not in ("fetch", "inspect", "build", "reference", "check"):
        raise SystemExit(__doc__)
    getattr(MISSIONS[sys.argv[1]], sys.argv[2])()
