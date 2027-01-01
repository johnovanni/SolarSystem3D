"""Makes the paths of the missions to the Moon in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_moon_paths.py MISSION fetch|inspect|build|reference|check

MISSION    artemis1 (more follow, one step of the plan at a time)
fetch      downloads the samples from JPL Horizons and keeps them in tools/missions/.cache/ (files already there are kept)
inspect    prints where the path comes within MOON_KM of the Moon, and the ends of the file
build      checks the passes, joins the pieces, fits them, and writes MISSION.paths and the top of MISSION-CREDITS.md
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those references

A craft is stored from Earth's center, and from the Moon's within MOON_KM of it, as the app draws a mission that stays near Earth as seen from Earth. The Moon is
where the app has it (AstroCore's own file holds it from Earth; within 0.2 km of JPL Horizons from 1968 to 2026, measured 2026-12-21).
"""
import functools, json, os, sys

import numpy as np

import build_cassini_paths as cassini
import build_paths as base
import build_inner_paths as inner
import small_worlds as sw
import steady
from build_paths import CALCULATED, EARTH, SUN, TRACKED, seconds, text_of
from small_worlds import Place, utc, utc_text

MOON = 301
sw.NAMES.update({EARTH: "Earth", MOON: "Moon"})
MOON_KM = 66_000            # within this of the Moon's center a path is stored from the Moon: about where its pull is greater than Earth's
HOUR, DAY = 3600, 86400

_app_planet = cassini.app_planet


def app_planet(body, t):
    """As the app has it, from the Sun: the app's file holds the Moon from Earth."""
    return _app_planet(EARTH, t) + _app_planet(MOON, t) if body == MOON else _app_planet(body, t)


cassini.app_planet = app_planet


def is_swing(place):
    """Of a place steady.find has found: its pushes cancel out, so that it is no burn."""
    return place["net"] < max(0.5, place["all"] / 20)


SWING_MS = 60               # a swing whose pushes add up to more than this shows in the app


MOON_RADIUS_KM = 1737.4     # the app's Moon, a ball (GlobeCatalog)


def app_moon_site(latitude, east_longitude, t):
    """A place on the app's Moon, from its center, km, J2000 ecliptic, at a TDB time: on a ball of the app's radius, turned as AstroCore turns it. AstroCore's Moon is
    the IAU's (2009) as NAIF's pck00011.tpc carries it. Taken at the TDB time it matches the app's place of Vikram's site to the meter (ChandrayaanThreeTests); taken at
    the UTC date it was 113 m off, so the app's rotation counts the date back to TDB itself."""
    import spiceypy as sp
    for kernel in (os.path.join(cassini.KERNELS, cassini.LEAPS), os.path.join(base.CACHE, "mars-kernels", "pck00011.tpc")):
        sp.furnsh(kernel)
    lat, lon = np.radians(latitude), np.radians(east_longitude)
    on_ball = MOON_RADIUS_KM * np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)])
    return sp.pxform("IAU_MOON", "ECLIPJ2000", t) @ on_ball


def iso(t):
    """Seconds past J2000 as the TDB text that build_paths.seconds reads back."""
    import datetime
    return (datetime.datetime(2000, 1, 1, 12) + datetime.timedelta(seconds=float(t))).isoformat(timespec="seconds")


def near_the_moon(samples, start, end):
    """The times between which a craft is within MOON_KM of the Moon's center, by samples from the Moon: [(from, to)], each edge found to a second."""
    t = np.arange(start, end, 60.0)
    inside = np.linalg.norm(samples.at(t), axis=1) < MOON_KM
    windows, k = [], 0
    while k < len(t):
        if not inside[k]:
            k += 1
            continue
        j = k
        while j + 1 < len(t) and inside[j + 1]:
            j += 1
        a = start if k == 0 else bisect(samples, t[k - 1], t[k])
        b = end if j == len(t) - 1 else bisect(samples, t[j], t[j + 1])
        windows.append((float(round(a)), float(round(b))))
        k = j + 1
    return windows


def bisect(samples, a, b):
    far = lambda x: float(np.linalg.norm(samples.at(np.array([x]))[0])) - MOON_KM
    fa = far(a)
    while b - a > 0.5:
        m = (a + b) / 2
        if (far(m) > 0) == (fa > 0):
            a, fa = m, far(m)
        else:
            b = m
    return (a + b) / 2


def without_mended(place, *chains):
    """Leaves out of the reference the dates within five minutes of a seam between two solutions, and those where a swing was taken out: the path is not Horizons' there."""
    edges, mended = np.array([t for c in chains for t, *_ in c.seams()] or [0.0]), [(m["start"], m["end"]) for c in chains for m in c.mended.values()]
    doc = json.load(open(place.reference, encoding="utf-8"))
    times = [inner.seconds_of_jd(r["jdTdb"]) for r in doc["rows"]]
    keep = [r for r, t in zip(doc["rows"], times) if np.abs(edges - t).min() > 300 and not any(a <= t <= b for a, b in mended)]
    print(f"{len(doc['rows']) - len(keep)} dates beside a seam or where a swing was taken out left out of the reference")
    doc["rows"] = keep
    with open(place.reference, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")


# ---- Artemis I (NASA, 2022)

class Artemis1:
    """From JPL Horizons, object -1023: "Post-launch Orion trajectory data from NASA/JSC navigation", one file, Post_TLI_Orion_AsFlown_20221213_EPH_OEM."""
    CRAFT, key = -1023, "artemis1"
    START, END = "2022-11-16T08:47:00", "2022-12-11T17:19:00"     # TDB, a minute inside the file's 08:46 and 17:20
    EVENTS = [(MOON, "2022-11-21T12:58:00", [(130.4, 1737.4, "NASA, Artemis I mission timeline: about 81 miles above the surface", True)]),
              (MOON, "2022-12-05T16:45:00", [(129.7, 1737.4, "NASA, Artemis I mission timeline: 80.6 miles above the surface", True)])]
    place = Place(key, 1_000_000)
    place.tool = "build_moon_paths.py artemis1"

    WORDS = "JPL Horizons: NASA/JSC navigation, as flown"

    @functools.lru_cache
    def orion(self):
        out = Chain(self.place, self.CRAFT, self.START, self.END, self.WORDS, swings=lambda p: is_swing(p) and p["all"] > 40)     # one of 41 m/s, on November 28, shows; Artemis II has one of 51 that does not, beside a burn
        out.LEAST_JUMP_KM = 1_000   # one file, that crosses over from solution to solution itself: a cut would only be made in a burn
        return out

    def path(self):
        return self.orion().path()

    def passes(self):
        stretches, _ = self.path()
        return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]

    def fetch(self):
        self.orion().fetch()
        print(f"moon windows: {[(text_of(a), text_of(b)) for a, b in self.orion().windows()]}")

    def inspect(self):
        self.fetch()
        stretches, _ = self.path()
        for t, s in ((stretches[0].start, stretches[0]), (stretches[-1].end, stretches[-1])):
            p = s.at(np.array([t]))[0]
            print(f"{text_of(t)}: {np.linalg.norm(p):,.1f} km from Earth's center, {np.linalg.norm(p) - 6378.137:,.1f} km above its equator's radius")

    def build(self):
        approaches = sw.compare(self.passes())
        stretches, corrections = self.path()
        for c in corrections:
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days, from {sw.NAMES[c['center']]}")
        sw.write(self.place, [(self.CRAFT, inner.fitted(stretches))])
        sw.credits(self.place, "Path of Artemis I",
                   ["Credit: NASA; NASA/JSC navigation, by way of JPL Horizons (object -1023).", "",
                    "One path, Post_TLI_Orion_AsFlown_20221213_EPH_OEM: \"Post-launch Orion trajectory data from NASA/JSC navigation\", as flown. It begins about two hours after",
                    "the launch, after the burn toward the Moon, and ends a little before the splashdown.", "",
                    f"It is stored from Earth's center, and from the Moon's within {MOON_KM:,} km of it. **Solid**, but **dashed** (Calculated)",
                    "where the file swings from side to side (below)."],
                   stretches, {}, corrections, approaches, after=self.orion().mends_table())

    def reference(self):
        stretches, corrections = self.path()
        craft = str(self.CRAFT)
        found = self.passes()

        class Asked:
            file = "JPL Horizons"
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(craft, center, np.atleast_1d(np.asarray(t, float)))
        for s in stretches:
            s.reader = Asked()
        sw.references(self.place, stretches, corrections, found, [], 20261221)
        without_mended(self.place, self.orion())

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


# ---- a chain of navigation solutions in Horizons, from Earth and from the Moon

class Chain(inner.Akatsuki):
    """A craft in JPL Horizons whose path is a chain of its team's solutions: sampled from Earth, and from the Moon within MOON_KM of it (an hour more on each
    side), cut where one solution ends and the next begins elsewhere (inner.Sliced), and joined there. Akatsuki's machinery, with Earth and the Moon."""
    LEAST_JUMP_KM = LEAST_JUMP_SUN_KM = 0.5
    ORBITS, BURNS = {}, []
    DOWN_S = 10
    JOINED = []
    EVENTS = []

    def __init__(self, place, craft, start, end, words, step=60, moon_step=60, labeled=(), swings=None, mends=(), down=None):
        """labeled: (from, to, label, words) where the path is labeled otherwise than Tracked, such as a forecast. swings: tells of a place steady.find has found
        whether the craft is to be followed under gravity there instead; mends: (from, to, UTC, words), other such places, chosen by hand; a fourth value is the moment
        of a burn just after one, where the two solutions meet (steady.met_early). down: from when the samples are every DOWN_S seconds, for a landing (TDB)."""
        self.place, self.CRAFT, self.START, self.END, self.WORDS, self.step, self.moon_step = place, craft, start, end, (words, words), step, moon_step
        self.labeled, self.swings, self.mends, self.down, self.mended = labeled, swings, mends, down, {}
        self.key = f"{place.key}-{craft}"

    @functools.lru_cache
    def moon_coarse(self):
        return self.place.exact_series(f"craft{self.CRAFT}-moon-coarse", self.CRAFT, MOON, seconds(self.START), seconds(self.END), 600)

    @functools.lru_cache
    def windows(self):
        return near_the_moon(self.moon_coarse(), seconds(self.START), seconds(self.END))

    @property
    def SAMPLES(self):
        a, b = seconds(self.START), seconds(self.END)
        out, edge = [], a
        for k, (s, e) in enumerate(self.windows()):
            s0, e0 = max(a, s - HOUR), min(b, e + HOUR)
            if s0 - edge > 0:
                out.append((f"craft{self.CRAFT}-earth-{k}", EARTH, iso(edge), iso(min(b, s0 + HOUR)), self.step))
            if self.down and s0 < seconds(self.down) < e0:
                down = seconds(self.down)
                out += [(f"craft{self.CRAFT}-moon-{k}-to-down", MOON, iso(s0), iso(down + 600), self.moon_step), (f"craft{self.CRAFT}-moon-{k}-down", MOON, iso(down), iso(e0), self.DOWN_S)]
            else:
                out.append((f"craft{self.CRAFT}-moon-{k}", MOON, iso(s0), iso(e0), self.moon_step))
            edge = max(a, e0 - HOUR) if e0 < b else b
        if b - edge > 0:
            out.append((f"craft{self.CRAFT}-earth-last", EARTH, iso(edge), iso(b), self.step))
        return out

    @property
    def WINDOWS(self):
        return [(MOON, iso(s), iso(e)) for s, e in self.windows()] + [(EARTH, self.START, self.END)]

    @functools.lru_cache
    def sampled(self, name):
        _, center, a, b, step = next(x for x in self.SAMPLES if x[0] == name)
        samples = self.place.exact_series(name, self.CRAFT, center, seconds(a), seconds(b), step, True)
        return self.steadied(samples, center) if self.swings or self.mends else samples

    def steadied(self, samples, center):
        """The samples with the craft followed under gravity where the file swings it from side to side (steady.py). The places are kept in self.mended."""
        near, by_hand = self.windows(), [(utc(a), utc(b), words, *map(utc, burn)) for a, b, words, *burn in self.mends]
        meets = lambda a, b, spans: any(a < e and b > s for s, e in spans)
        own = near if center == MOON else [(s, e) for s, e in zip([samples.start] + [e for _, e in near], [s for s, _ in near] + [samples.end]) if s < e]
        by_hand = [m for m in by_hand if meets(m[0], m[1], own) and samples.start <= m[0] and m[1] <= samples.end]
        places = [p for p in (steady.find(samples, center) if self.swings else []) if not meets(p["start"], p["end"], [m[:2] for m in by_hand])]
        found = [(a, b, "between its solutions, under gravity alone") for a, b in steady.spans(places, lambda p: self.swings(p) and meets(p["start"], p["end"], own))]
        for a, b, words, *burn in sorted(by_hand + found):
            apart, moved = steady.mend(samples, center, a, b, *burn)
            self.mended[(round(a), round(b))] = dict(start=a, end=b, words=words, apart=apart, moved=moved, center=center)
        return samples

    def mends_table(self):
        """For the credits page: every place where the craft was followed under gravity instead."""
        if not self.mended:
            return []
        return ["", "## Swings taken out", "", "Horizons' file swings the craft to one side and back where one solution gives way to the next, though no engine was running. There it is followed under gravity",
                "(`tools/missions/steady.py`) from the good places on both sides, the one eased into the other. A burn is left as it is.", "", *self.mends_rows()]

    def mends_rows(self):
        return ["| From (UTC) | To | The two sides come within | Moved by at most | From the center of | What it is |", "|---|---|---|---|---|---|"] + [
            f"| {utc_text(m['start'], 0)} | {utc_text(m['end'], 0)} | {m['apart']:.1f} km | {m['moved']:.1f} km | {sw.NAMES[m['center']]} | {m['words']} |" for _, m in sorted(self.mended.items())]

    # Where two solutions meet more than JOIN_KM apart, the hour before is drawn dashed and eased onto the next; more than HOLE_KM apart in a low orbit (within
    # ORBIT_KM of the center), the one before is a forecast that drifted (as Magellan's): kept while its drift, taken to grow evenly from its start, is under
    # HOLE_KM, and the rest is a hole. Farther out, as in the coast to the Moon, a large seam is only a dashed hour: a hole there would say "in orbit".
    JOIN_KM, HOLE_KM, ORBIT_KM = 1.0, 200.0, 10_000.0

    @functools.lru_cache
    def seams(self):
        """Where one solution gives way to the next: (time, km apart, start of the solution before), in order; each once, though the series overlap."""
        found = []
        for name, *_ in self.SAMPLES:
            cut = self.sliced(name)
            for (a, _, s), (t, _, s2) in zip(cut.parts, cut.parts[1:]):
                p = s2.at([t])[0]
                found.append((t, float(np.linalg.norm(s.at([t])[0] - p)), a, float(np.linalg.norm(p))))
        out = []
        for seam in sorted(found):
            if not out or seam[0] - out[-1][0] > 300:
                out.append(seam)
        return out

    def is_hole(self, km, away):
        return km > self.HOLE_KM and away < self.ORBIT_KM

    @functools.lru_cache
    def path(self):
        source, words = self.source(), self.WORDS[0]
        a0, b0 = seconds(self.START), seconds(self.END)
        self.seams()                # which reads, and so steadies, every series
        holes = [(start + (t - start) * self.HOLE_KM / km, t) for t, km, start, away in self.seams() if self.is_hole(km, away) and a0 < t < b0]
        dashed = [(max(start, t - HOUR), t) for t, km, start, away in self.seams() if self.JOIN_KM < km and not self.is_hole(km, away) and a0 < t < b0]
        windows = [(c, seconds(a), seconds(b)) for c, a, b in self.WINDOWS]
        edges = [a0] + [x for h in holes for x in h] + [b0]
        craft, corrections = [], []
        for a, b in zip(edges[::2], edges[1::2]):
            rows = [(a, source, TRACKED, words)]
            for s, e, label, other in self.labeled:
                s, e = seconds(s), seconds(e)
                if s < b and e > a:
                    rows += [(max(a, s), source, label, other)] + ([(e, source, TRACKED, words)] if e < b else [])
            for s, e in dashed:
                if a < e <= b:
                    rows += [(max(a, s), source, CALCULATED, words + ", joined where its solutions meet"), (e, source, TRACKED, words)]
            rows = [r for r in sorted(rows, key=lambda r: r[0]) if r[0] < b]
            for m in (m for _, m in sorted(self.mended.items())):  # dashed, but for what is dashed already as a forecast
                here = lambda t: [r for r in rows if r[0] <= t][-1]
                if a < m["start"] < b and here(m["start"])[2] == TRACKED:
                    rows = sorted([r for r in rows if not m["start"] <= r[0] <= m["end"]] + [(m["start"], source, CALCULATED, f"{words}, {m['words']}"), (m["end"], *here(m["end"])[1:])],
                                  key=lambda r: r[0])
            block = sw.stretches(self.place, self.CRAFT, rows, windows, b)
            craft += block
            corrections += sw.join(block, {SUN: 1, EARTH: 1_000, MOON: 1_000})  # over HOLE_KM only far out, where a hole would say "in orbit"
        return craft, corrections

    def holes(self):
        a0, b0 = seconds(self.START), seconds(self.END)
        return [(start + (t - start) * self.HOLE_KM / km, t, km) for t, km, start, away in self.seams() if self.is_hole(km, away) and a0 < t < b0]


# ---- Chandrayaan-3 (India, 2023)

class Chandrayaan3:
    """The lander Vikram (-158) and the propulsion module (-169) from JPL Horizons: "Post-launch trajectories from ISRO/JPLNAV", chains of navigation solutions.
    Vikram's path ends at the touchdown; the module's when it left the Moon for Earth orbit."""
    key = "chandrayaan3"
    LANDER, MODULE = -158, -169
    # TDB. Vikram's path ends at the touchdown: where its distance from the Moon's center stops falling and it moves only as the ground turns, 12:33:16 UTC (inspect).
    START, LANDED, MODULE_END = "2023-07-14T09:26:00", "2023-08-23T12:34:25", "2023-11-10T06:59:00"
    place = Place(key, 2_000_000)
    place.tool = "build_moon_paths.py chandrayaan3"

    # Where solutions meet 30 to 160 km apart, mostly ahead or behind in the orbit, an hour is too short to ease the one onto the next (up to 110 m/s, and a corner of 2
    # degrees; SS-037): the craft is followed under gravity from before and from after. The first burn for home, on October 9, comes at such a place.
    WORDS = "where its solutions meet, under gravity alone"
    # From here Vikram's samples are every 10 seconds: at every minute the braking looked like a jump of 4.9 km between solutions, and the way down was bent (SS-037).
    DOWN = "2023-08-23T11:50:00"
    LANDER_MENDS = [("2023-08-07T05:55:00", "2023-08-07T13:58:00", WORDS)]
    MODULE_MENDS = [*((a, b, "where its solutions meet, under gravity alone") for a, b in (
        ("2023-08-29T09:33:00", "2023-08-29T13:36:00"), ("2023-08-31T10:00:00", "2023-08-31T14:03:00"), ("2023-09-01T11:00:00", "2023-09-01T15:03:00"),
        ("2023-09-08T17:00:00", "2023-09-08T21:03:00"), ("2023-09-10T20:00:00", "2023-09-11T00:03:00"), ("2023-09-15T22:00:00", "2023-09-16T02:03:00"),
        ("2023-09-17T23:00:00", "2023-09-18T03:03:00"), ("2023-10-14T05:00:00", "2023-10-15T01:18:00"), ("2023-10-24T04:00:00", "2023-10-25T00:03:00"))),
        ("2023-10-09T02:31:00", "2023-10-09T06:31:40", "just before the first burn for home, under gravity alone", "2023-10-09T06:31:40")]

    @functools.lru_cache
    def lander(self):
        return Chain(self.place, self.LANDER, self.START, self.LANDED, "JPL Horizons: ISRO/JPLNAV navigation, Vikram", mends=self.LANDER_MENDS, down=self.DOWN)

    # The two rode as one until 2023-08-17: Horizons has them within 60 m (two versions of a solution) to 07:08 UTC, and then they draw apart (inspect). The
    # module's own path starts at 07:10 UTC (07:11:09 TDB); before that it rides on Vikram.
    SEPARATION = "2023-08-17T07:11:09"

    @functools.lru_cache
    def module(self):
        return Chain(self.place, self.MODULE, self.SEPARATION, self.MODULE_END, "JPL Horizons: ISRO/JPLNAV navigation, the propulsion module", mends=self.MODULE_MENDS)

    # Vikram's place in Horizons' notes, -69.373 S, 32.319 E (Descriptions/chandrayaan3.json). Horizons' path ends 0.64 km from it as the app places it (most of it height: its
    # ground is 0.5 km above the app's ball): the last two minutes are eased onto it, so that the line ends at the marker on the ground.
    SITE, ONTO_SITE_SECONDS = (-69.373, 32.319), 120.0

    def onto_the_site(self, stretches):
        last = stretches[-1]
        t = last.end
        km = app_moon_site(*self.SITE, t) - last.at(np.array([t]))[0]
        last.offsets.append((t, -1, self.ONTO_SITE_SECONDS, km))
        print(f"  Vikram's path ends {np.linalg.norm(km):.3f} km from its site on the app's Moon: eased onto it over the last {self.ONTO_SITE_SECONDS:.0f} s")
        return dict(craft=self.LANDER, jdTdb=base.jd_of(t), date=text_of(t), km=float(np.linalg.norm(km)), days=self.ONTO_SITE_SECONDS / DAY, after=False,
                    file=last.origin, ontoFile="the landing site, on the app's Moon", center=MOON, ontoCenter=MOON)

    def build(self):
        lander, module = self.lander(), self.module()
        tracks, everything, corrections = [], [], []
        for c in (lander, module):
            stretches, joins = c.path()
            if c is lander:
                joins = joins + [self.onto_the_site(stretches)]
            for t, km, *_ in c.seams():
                print(f"  {c.CRAFT}: solutions meet {km:,.2f} km apart at {utc_text(t, 0)}")
            for a, b, km in c.holes():
                print(f"  {c.CRAFT}: a hole from {utc_text(a, 0)} to {utc_text(b, 0)}, before a seam of {km:,.0f} km")
            tracks.append((c.CRAFT, inner.fitted(stretches)))
            everything += stretches
            corrections += joins
        sw.write(self.place, tracks)
        sw.credits(self.place, "Paths of Chandrayaan-3: Vikram and the propulsion module",
                   ["Credit: ISRO; ISRO's and JPL's navigation (ISRO/JPLNAV), by way of JPL Horizons (objects -158 and -169).", "",
                    "**Vikram** (-158), the lander, with the rover Pragyan inside: from 20 minutes after the launch to the touchdown, 12:33:16 UTC on 2023-08-23, where its",
                    "distance from the Moon's center stops falling and it moves only as the ground turns. **The propulsion module** (-169) rode with it, one stack, until they",
                    "parted on 2023-08-17 at about 07:10 UTC; its own path runs from there to 2023-11-10, when it left the Moon for an orbit around Earth.", "",
                    f"Each is stored from Earth's center, and from the Moon's within {MOON_KM:,} km of it. Horizons' path is a chain of the teams' solutions. Where one gives",
                    f"way to the next more than {Chain.JOIN_KM:.0f} km away, the hour before is **dashed** (Calculated) and eased onto the next. Where they are more than",
                    f"{Chain.HOLE_KM:.0f} km apart, the one before is a forecast that had drifted (as Magellan's): it is kept while its drift, taken to grow evenly from its",
                    "start, is under that, and the rest is a hole, \"in orbit, orbit not drawn\". That happens only to the module, around the Moon in September and October."],
                   everything, {}, corrections, [], after=[
                       "", "## Followed under gravity", "", "Where solutions meet 30 to 160 km apart, an hour is too short to ease the one onto the next. There the craft is followed under gravity",
                       "(`tools/missions/steady.py`) from before and from after, the one eased into the other over hours. No engine was running, but for the burn right after the one of October 9.", "",
                       *self.lander().mends_rows(), *self.module().mends_rows()[2:]])

    def reference(self):
        lander, module = self.lander(), self.module()
        stretches = lander.path()[0] + module.path()[0]
        corrections = lander.path()[1] + module.path()[1] + [self.onto_the_site(lander.path()[0])]

        class Asked:
            file = "JPL Horizons"
            def __init__(self, craft):
                self.craft = str(craft)
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(self.craft, center, np.atleast_1d(np.asarray(t, float)))
        for x in stretches:
            x.reader = Asked(x.craft)
        sw.references(self.place, stretches, corrections, [], [], 20261223)
        without_mended(self.place, self.lander(), self.module())

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")

    def fetch(self):
        for c in (self.lander(), self.module()):
            print(c.CRAFT, "moon windows:", [(text_of(a), text_of(b)) for a, b in c.windows()])
            c.fetch()

    def inspect(self):
        self.fetch()
        # the touchdown: where Vikram stops moving over the Moon's ground
        t = np.arange(seconds("2023-08-23T12:20:00"), seconds(self.LANDED), 1.0)
        lander = self.lander()
        km = lander.source().at(t, MOON, t[0], t[-1])
        r = np.linalg.norm(km, axis=1)
        speed = np.linalg.norm(np.diff(km, axis=0), axis=1)
        for k in range(0, len(t) - 1, 60):
            print(utc_text(t[k], 0), f"{r[k]:,.3f} km from the center, {speed[k] * 1000:,.1f} m/s")


# ---- Artemis II (NASA, 2026)

class Artemis2:
    """From JPL Horizons, object -1024: "Post-launch Orion II trajectory data from NASA/JSC navigation (concatenated)", 15 solutions from Orion's separation from its upper
    stage, 3 h 24 min after the launch, to the return. One of them, NoBurn_Orion_OEM_20260404_2046, is by its name a forecast made without a burn: dashed (Predicted)."""
    key, CRAFT = "artemis2", -1024
    START, END = "2026-04-02T02:00:00", "2026-04-10T23:50:00"     # TDB, a minute inside the file
    NO_BURN = ("2026-04-03T17:36:00", "2026-04-04T11:58:00")
    # On April 5 from 01:09 UTC the crew flew Orion by hand for 41 minutes ("Artemis II Flight Day 4": 9:09 p.m. EDT on April 4), and its thrusters left it 1.8 m/s
    # faster to one side. The solution before 02:45 does not have all of that, the next has it, the one from 04:30 to 15:00 has none of it, and all later ones have it
    # again. So for ten and a half hours the file has Orion 17 to 86 km from where the solutions on both sides put it, and at 15:00 it swings back (SS-034). The two
    # tracks cross at 01:35, in the middle of the hand flying. Beside the burn to the Moon the file swings too, up to 9 km just before it.
    MENDS = [("2026-04-02T23:34:00", "2026-04-02T23:48:45", "just before the burn to the Moon, under gravity alone"),
             ("2026-04-02T23:57:00", "2026-04-03T00:10:00", "just after the burn to the Moon, under gravity alone"),
             ("2026-04-04T11:57:10", "2026-04-04T12:12:00", "where the forecast ends, under gravity alone"),
             ("2026-04-05T01:10:00", "2026-04-05T02:50:00", "from before the hand flying to after it, under gravity alone"),
             ("2026-04-05T04:10:00", "2026-04-05T15:20:00", "the track of the solutions before and after, under gravity: the one here leaves out the push of the hand flying")]
    EVENTS = [(MOON, "2026-04-06T23:01:00", [(8_282, 0, "JPL Horizons' notes on -1024: closest approach to Moon center", True)])]
    place = Place(key, 1_000_000)
    place.tool = "build_moon_paths.py artemis2"
    WORDS = "JPL Horizons: NASA/JSC and JPL navigation"

    @functools.lru_cache
    def orion(self):
        return Chain(self.place, self.CRAFT, self.START, self.END, self.WORDS,
                     labeled=[(*self.NO_BURN, base.PREDICTED, "JPL Horizons: NoBurn_Orion_OEM_20260404_2046, a forecast made without a burn")],
                     swings=lambda p: is_swing(p) and (p["km"] > Chain.JOIN_KM or p["all"] > SWING_MS), mends=self.MENDS)

    def fetch(self):
        c = self.orion()
        print("moon windows:", [(text_of(a), text_of(b)) for a, b in c.windows()])
        c.fetch()
        for t, km, _, away in c.seams():
            print(f"  solutions meet {km:,.3f} km apart at {utc_text(t, 0)}, {away:,.0f} km from the center")

    def passes(self):
        stretches, _ = self.orion().path()
        return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]

    def build(self):
        approaches = sw.compare(self.passes())
        stretches, corrections = self.orion().path()
        for c in corrections:
            if c["km"] > 0.5:
                print(f"  {c['date']}  moved {c['km']:.3f} km, from {sw.NAMES[c['center']]}")
        sw.write(self.place, [(self.CRAFT, inner.fitted(stretches))])
        sw.credits(self.place, "Path of Artemis II",
                   ["Credit: NASA; NASA/JSC and JPL navigation, by way of JPL Horizons (object -1024).", "",
                    "One path, from Orion's separation from its upper stage, 3 hours 24 minutes after the launch, to 23:50 TDB on April 10, 2026, minutes before the entry into",
                    "Earth's air. Horizons chains 15 of the navigation teams' solutions. One of them, NoBurn_Orion_OEM_20260404_2046 (April 3, 17:36, to April 4, 11:58 TDB), is",
                    "by its name a forecast made without a burn (two course corrections were canceled): **dashed** (Predicted).", "",
                    f"It is stored from Earth's center, and from the Moon's within {MOON_KM:,} km of it. Where two solutions meet more than {Chain.JOIN_KM:.0f} km apart, the hour",
                    "before is **dashed** (Calculated) and eased onto the next; so are the places where the file swings from side to side (below).", "",
                    "On April 5 from 01:09 UTC the crew flew Orion by hand for 41 minutes (NASA, \"Artemis II Flight Day 4: Crew Completes Manual Piloting Demonstration\"). By the later",
                    "solutions that left it 1.8 m/s faster to one side. The solution from 04:30 to 15:00 leaves that out, and has Orion up to 86 km off: it is not used."],
                   stretches, {}, corrections, approaches, after=self.orion().mends_table())

    def reference(self):
        stretches, corrections = self.orion().path()
        found = self.passes()  # from the samples, before the readers ask Horizons date by date

        class Asked:
            file = "JPL Horizons"
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at("-1024", center, np.atleast_1d(np.asarray(t, float)))
        for x in stretches:
            x.reader = Asked()
        sw.references(self.place, stretches, corrections, found, [], 20261224)
        without_mended(self.place, self.orion())

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


# ---- GRAIL (NASA, 2011 to 2012)

class Grail:
    """GRAIL-A, "Ebb" (-177), and GRAIL-B, "Flow" (-181), from JPL Horizons: "POST-LAUNCH TRAJECTORY (JPL Navigation)", five files each, from the launch to the impacts of
    2012-12-17. Flow rides with Ebb until both files begin. Around the Moon, orbits of 113 minutes about 50 km up. Samples every minute: at 5 and 10 minutes the burns, of 1 to
    40 minutes, looked like jumps between solutions, and the path was cut and bent there (SS-037)."""
    key, EBB, FLOW = "grail", -177, -181
    START = "2011-09-10T14:30:00"   # TDB: an hour and a half after the launch, inside both files (checked in fetch)
    # The impacts, from Horizons' notes (MOON_ME_DE421): Ebb at 22:29:54.430 TDB, Flow at 22:30:23.085 TDB. Each path ends at its impact.
    ENDS = {EBB: "2012-12-17T22:29:54.430", FLOW: "2012-12-17T22:30:23.085"}
    SITES = {EBB: (75.60944540632815, 333.4129271225229, 0.74873630705), FLOW: (75.65420233410117, 333.1571429566540, 1.0344947629)}
    place = Place(key, 6_000_000)
    place.tool = "build_moon_paths.py grail"

    @functools.lru_cache
    def craft(self, which):
        name = "Ebb (GRAIL-A)" if which == self.EBB else "Flow (GRAIL-B)"
        return Chain(self.place, which, self.START, self.ENDS[which], f"JPL Horizons: JPL navigation, {name}")

    def fetch(self):
        for which in (self.EBB, self.FLOW):
            c = self.craft(which)
            print(which, "moon windows:", [(text_of(a), text_of(b)) for a, b in c.windows()])
            c.fetch()
            for t, km, _, away in c.seams():
                if km > 0.5:
                    print(f"  {which}: solutions meet {km:,.3f} km apart at {utc_text(t, 0)}, {away:,.0f} km from the center")

    def build(self):
        tracks, everything, corrections = [], [], []
        for which in (self.EBB, self.FLOW):
            c = self.craft(which)
            stretches, joins = c.path()
            for a, b, km in c.holes():
                print(f"  {which}: a hole from {utc_text(a, 0)} to {utc_text(b, 0)}, before a seam of {km:,.0f} km")
            end = stretches[-1].at(np.array([stretches[-1].end]))[0]
            print(f"  {which}: the path ends {np.linalg.norm(end) - 1737.4:,.3f} km above the app's Moon")
            tracks.append((which, inner.fitted(stretches)))
            everything += stretches
            corrections += joins
        sw.write(self.place, tracks)
        sw.credits(self.place, "Paths of GRAIL: Ebb and Flow",
                   ["Credit: NASA/JPL-Caltech/MIT; JPL's navigation, by way of JPL Horizons (objects -177 and -181).", "",
                    "**Ebb** (GRAIL-A) and **Flow** (GRAIL-B) were launched on one rocket and flew to the Moon apart, the long way, by the Sun-Earth L1 point. Around the Moon they",
                    "flew one behind the other in orbits about 50 km up and later lower, measuring the distance between them to map the Moon's gravity, until they were flown into a mountain near",
                    "the north pole on 2012-12-17. Each path ends at its impact, as Horizons' notes give it. **Solid** all the way, but for the joins below.", "",
                    f"Each is stored from Earth's center, and from the Moon's within {MOON_KM:,} km of it. Where two solutions meet more than {Chain.JOIN_KM:.0f} km apart, the",
                    "hour before is **dashed** (Calculated) and eased onto the next."],
                   everything, {}, corrections, [])

    def reference(self):
        everything, corrections = [], []
        for which in (self.EBB, self.FLOW):
            stretches, joins = self.craft(which).path()
            everything += stretches
            corrections += joins

        class Asked:
            file = "JPL Horizons"
            def __init__(self, craft):
                self.craft = str(craft)
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(self.craft, center, np.atleast_1d(np.asarray(t, float)))
        for x in everything:
            x.reader = Asked(x.craft)
        sw.references(self.place, everything, corrections, [], [], 20261225)
        import json
        edges = np.array([t for w in (self.EBB, self.FLOW) for t, *_ in self.craft(w).seams()] or [0.0])
        doc = json.load(open(self.place.reference, encoding="utf-8"))
        keep = [r for r in doc["rows"] if np.abs(edges - inner.seconds_of_jd(r["jdTdb"])).min() > 600]
        print(f"{len(doc['rows']) - len(keep)} dates beside a seam left out of the reference")
        doc["rows"] = keep
        with open(self.place.reference, "w", encoding="utf-8", newline="\n") as f:
            json.dump(doc, f, indent=1, ensure_ascii=False)
            f.write("\n")

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


MISSIONS = {m.key: m for m in (Artemis1(), Chandrayaan3(), Artemis2(), Grail())}

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in MISSIONS or sys.argv[2] not in ("fetch", "inspect", "build", "reference", "check"):
        raise SystemExit(__doc__)
    getattr(MISSIONS[sys.argv[1]], sys.argv[2])()
