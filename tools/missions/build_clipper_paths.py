"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/clipper.paths: Europa Clipper from launch to the end of JPL's plan for it in 2034, and Jupiter's moons during the passes.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_clipper_paths.py fetch|build|passes|reference|check

fetch      as in build_onway_paths.py, and downloads the moons
build      joins the pieces, fits them, and writes clipper.paths and the top of CLIPPER-CREDITS.md
passes     lists every planned pass of a moon
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those

On the way it is done as the other craft still flying (build_onway_paths.py, which also says what to do when JPL has a newer path). At Jupiter it is done as for Juno
(build_juno_paths.py): the path is counted from Jupiter, and each moon has a track for every pass, where the plan itself has the moon, so that the height of a pass is the plan's.
"""
import functools, json, sys

import numpy as np

import build_cassini_paths as cassini
import build_galileo_paths as galileo
import build_onway_paths as onway
import build_paths as base
import small_worlds as sw
from build_onway_paths import JUPITER, MARS, NOTE, OnWay
from build_paths import CALCULATED, DAY, EARTH, PREDICTED, SUN, seconds
from small_worlds import utc_text

IO, EUROPA, GANYMEDE, CALLISTO = 501, 502, 503, 504
RADII = {EUROPA: 1560.8, GANYMEDE: 2631.2, CALLISTO: 2410.3}
sw.NAMES.update({IO: "Io", EUROPA: "Europa", GANYMEDE: "Ganymede", CALLISTO: "Callisto"})


class Clipper(OnWay):
    CRAFT, key, NAME, TITLE = -159, "clipper", "Europa Clipper", "Path of Europa Clipper"
    START, TRACKED_TO, END = "2024-10-14T17:09:00", "2026-12-09T00:00:00", "2034-09-03T04:45:00"
    NOTES = ("tracking data through 2026-Dec-09.", "ref_241014_340903_21F31_MEGA_L241014_A300411_LP05_V7 2027-Apr-17 2034-Sep-03")
    AT_JUPITER = "2030-04-01T00:00:00"
    DENSE, LIMIT = 20, 2_000_000
    PASSES = [(MARS, "2025-03-01T17:57:00", 2, 20, [(884, 3389.5, "NASA/JPL, after the flyby", True)]),
              (EARTH, "2026-12-03T20:14:00", 2, 20, [(3_228, 6378.14, "NASA, after the flyby", True)])]
    AFTER = [(JUPITER, AT_JUPITER, END, 600)]
    MOST_KM = OnWay.MOST_KM | {SUN: 200_000}
    # The moons have a track for every pass within this distance, and a day to each side, over which the app glides between its own orbit and the plan's
    MOON_BODIES, MOON_KM, MOON_DAYS, MOON_STEP = [EUROPA, GANYMEDE, CALLISTO], 100_000, 1, 3600
    LOW_KM, FIT_LOW_KM = 2_000, 0.1                 # within this of a moon's ground the path and the moon are fitted more closely
    INTRO = ["Credit: NASA/JPL-Caltech; the mission's navigation team, by way of JPL Horizons.", "",
             "One path, Horizons' object -159: the team's solutions, fitted to tracking to 2026-12-09 (**solid**), then its prediction of that day to April 2027, and from there the plan made",
             "before the launch, `21F31_MEGA_L241014_A300411_LP05_V7`, to 2034-09-03 (**dashed**, Predicted). That plan ends just before Clipper is to hit Ganymede.", "",
             "Horizons has the 55 minutes from 16:13 to 17:08 TDB on the launch day only as a prediction from before the launch. The path here begins after them."]

    def __init__(self, place=None):
        super().__init__(place)
        self.place.tool = "build_clipper_paths.py"

    @functools.lru_cache
    def moon_usual(self, body):
        """JPL's moon for the whole stay, to find the passes with."""
        return self.place.series(f"moon-{body}", body, JUPITER, seconds(self.AT_JUPITER) - 2 * DAY, seconds(self.END) + 2 * DAY, self.MOON_STEP)

    @functools.lru_cache
    def coarse(self):
        """Every 10 minutes at Jupiter: the times and the craft's place."""
        got = self.sampled("stay-jupiter")
        return got.t, got.km

    @functools.lru_cache
    def spans(self, body):
        """The times of a moon's track."""
        t, km = self.coarse()
        out = []
        for a, b in galileo.runs(t, np.linalg.norm(km - self.moon_usual(body).at(t), axis=1) < self.MOON_KM):
            a, b = a - self.MOON_DAYS * DAY, min(b + self.MOON_DAYS * DAY, seconds(self.END) - 60)
            if out and a <= out[-1][1]:
                out[-1] = (out[-1][0], b)
            else:
                out.append((a, b))
        return out

    @functools.lru_cache
    def moon(self, body):
        """A moon from Jupiter during the passes, as the plan has it: Clipper's place from Jupiter less its place from the moon. Horizons takes the moon of the second from the team's files."""
        parts, step = [], self.MOON_STEP
        for a, b in self.spans(body):
            first, n = a, max(12, int(np.ceil((b - a) / step)))
            two = [self.place.exact_series(f"pass-{body}-{a:.0f}@{center}", self.CRAFT, center, first, b, (b - a) / n) for center in (JUPITER, body)]
            parts.append(cassini.Samples(np.c_[base.jd_of(two[0].t), two[0].km - two[1].km]))
        return cassini.Mosaic(parts)

    def from_moon(self, body, t):
        """The joined path from a moon."""
        t, out = np.atleast_1d(np.asarray(t, float)), None
        for s in self.path()[0]:
            take = (t >= s.start) & (t <= s.end)
            if s.center == JUPITER and take.any():
                out = np.full((len(t), 3), np.nan) if out is None else out
                out[take] = s.at(t[take])
        return out - self.moon(body).at(t)

    @functools.lru_cache
    def flybys(self, most_km=25_000):
        """Every pass of a moon within this distance of its center: [(moon, time, km from the center)], in order of time."""
        found = []
        for body in self.MOON_BODIES:
            for a, b in self.spans(body):
                t = np.arange(a, b, 60.0)
                km = np.linalg.norm(self.from_moon(body, t), axis=1)
                for k in np.flatnonzero((km[1:-1] < km[:-2]) & (km[1:-1] <= km[2:])) + 1:
                    if km[k] < most_km:
                        fine = np.arange(t[k] - 60, t[k] + 60, 0.5)
                        near = np.linalg.norm(self.from_moon(body, fine), axis=1)
                        found.append((body, float(fine[near.argmin()]), float(near.min())))
        return sorted(found, key=lambda f: f[1])

    def low(self, body):
        """When the craft is within 2,000 km of a moon's ground, to the second."""
        out = []
        for moon, when, km in self.flybys():
            if moon == body and km < RADII[body] + self.LOW_KM:
                t = np.arange(when - 3000, min(when + 3000, seconds(self.END) - 60), 1.0)
                out += galileo.runs(t, np.linalg.norm(self.from_moon(body, t), axis=1) < RADII[body] + self.LOW_KM)
        return out

    def fetch(self):
        super().fetch()
        for body in [*self.MOON_BODIES, IO]:
            self.moon_usual(body)
        for body in self.MOON_BODIES:
            self.moon(body)
        t, km = self.coarse()
        print(f"Never nearer to Io than {np.linalg.norm(km - self.moon_usual(IO).at(t), axis=1).min():,.0f} km")

    def passes_listed(self):
        for body, when, km in self.flybys():
            print(f"{sw.NAMES[body]:9} {utc_text(when, 0)}  {km - RADII[body]:10,.1f} km up")
        for body in self.MOON_BODIES:
            print(sw.NAMES[body], sum(f[0] == body for f in self.flybys()))

    def build(self):
        path, moved = self.path()
        found = sw.compare(self.passes())
        zones, tracks, pieces = [(*z, self.FIT_LOW_KM) for body in self.MOON_BODIES for z in self.low(body)], [], []
        for s in path:
            usual = functools.partial(sw.limit_at, s.center)
            for a, b, limit in galileo.cut(s.start, s.end, zones, None) if s.center == JUPITER else [(s.start, s.end, None)]:
                got, _ = sw.fit(s.at, a, b, usual if limit is None else lambda _: limit)
                pieces += [(x, y, s.center, s.label, c) for x, y, c in got]
        tracks.append((self.CRAFT, pieces))
        for body in self.MOON_BODIES:
            stored = []
            for a, b in self.spans(body):
                for p, q, limit in galileo.cut(a, b, [(*z, self.FIT_LOW_KM) for z in self.low(body)], sw.FIT_PLANET_KM):
                    stored += [(x, y, JUPITER, CALCULATED, c) for x, y, c in sw.fit(self.moon(body).at, p, q, lambda _: limit)[0]]
            tracks.append((body, stored))
        print("bytes: " + ", ".join(f"{sw.NAMES.get(t, t)} {292 * len(p):,}" for t, p in tracks))
        sw.write(self.place, tracks)
        shown = [c for c in moved if c["km"] >= 0.05]
        counts = {body: sum(f[0] == body and f[2] < RADII[body] + 12_000 for f in self.flybys()) for body in self.MOON_BODIES}
        sw.credits(self.place, self.TITLE, self.INTRO, path, {}, shown, found,
                   [f"{len(moved) - len(shown)} more joins, of under 50 m, are not in the table: most are where samples 10 minutes or an hour apart go over to samples every 20 seconds.", "",
                    "## Moons", "", f"Europa, Ganymede and Callisto have a track for every pass within {self.MOON_KM:,} km of Clipper, and a day to each side, over which the app glides between it and its own orbit",
                    "of the moon. They are where the plan has them: Clipper's place from Jupiter less its place from the moon, both by Horizons.", "",
                    "Passes in the path within 12,000 km of the ground: " + ", ".join(f"{sw.NAMES[b]} {n}" for b, n in counts.items()) + "."])
        for c in shown:
            print(f"  {c['date']} {c['km']:.3f} km over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")

    def asked_near(self, t, center):
        """Clipper's place from a body at one moment. A request for many moments, years apart, takes Horizons many minutes for this craft, and is cut off; a minute from one moment on takes seconds."""
        jd = base.jd_of(t)
        _, rows = base.horizons(str(self.CRAFT), center, START_TIME=f"'JD {jd:.9f}'", STOP_TIME=f"'JD {jd + 1 / 1440:.9f}'", STEP_SIZE="'1'")
        if abs(rows[0][0] - jd) > 1e-8:
            raise SystemExit(f"Horizons did not return the date asked for ({jd:.9f})")
        return rows[0][1:]

    def reference(self):
        super().reference()
        self.moons_reference()

    def moons_reference(self):
        doc = json.load(open(self.place.reference, encoding="utf-8"))
        rng, moons = np.random.default_rng(20270101), []
        for body in self.MOON_BODIES:
            spans = self.spans(body)
            t = np.array(sorted(float(round(rng.uniform(spans[k][0] + 60, spans[k][1] - 60))) for k in rng.integers(0, len(spans), 20)))
            km = np.array([self.asked_near(x, JUPITER) - self.asked_near(x, body) for x in t])
            moons += [dict(id=body, center=JUPITER, jdTdb=base.jd_of(x), xKm=p[0], yKm=p[1], zKm=p[2]) for x, p in zip(t, km.tolist())]
        doc["moons"] = moons
        doc["flybys"] = [dict(body=b, name=sw.NAMES[b], utc=utc_text(when, 1), jdTdb=base.jd_of(when), centerKm=round(km, 2)) for b, when, km in self.flybys()]
        with open(self.place.reference, "w", encoding="utf-8", newline="\n") as f:
            json.dump(doc, f, indent=1, ensure_ascii=False)
            f.write("\n")

    def check(self):
        judge, failed, tracks, doc = sw.check(self.place)
        for body in self.MOON_BODIES:
            worst = max(float(np.linalg.norm(base.evaluate(tracks[body], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]])) for r in doc["moons"] if r["id"] == body)
            judge(worst < 1.5, f"{sw.NAMES[body]}: worst {worst:.3f} km from the plan's")
        for f in doc["flybys"]:
            km = float(np.linalg.norm(base.evaluate(tracks[self.CRAFT], f["jdTdb"])[0] - base.evaluate(tracks[f["body"]], f["jdTdb"])[0]))
            if abs(km - f["centerKm"]) > (0.3 if f["centerKm"] < RADII[f["body"]] + self.LOW_KM else 2.5):
                judge(False, f"{f['name']} {f['utc']}: {km:,.2f} km, and {f['centerKm']:,.2f} before it was stored")
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=Clipper.fetch, build=Clipper.build, passes=Clipper.passes_listed, reference=Clipper.reference, check=Clipper.check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]](Clipper())
