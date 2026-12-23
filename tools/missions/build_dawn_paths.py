"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/dawn.paths: Dawn from an hour after launch past Mars to Vesta and Ceres, with every orbit, and where those two are.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_dawn_paths.py fetch|build|reference|check

fetch      asks JPL Horizons for half a million positions and keeps them in tools/missions/.cache/ (files already there are kept)
build      checks the pass of Mars and the orbits, joins the pieces, fits them, and writes dawn.paths and the top of DAWN-CREDITS.md
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those references

The parts that it shares with the other missions to small worlds are in small_worlds.py.
"""
import functools

import numpy as np

import build_paths as base
import small_worlds as sw
from build_paths import DAY, EARTH, PREDICTED, SUN, TRACKED, seconds, text_of
from small_worlds import Place, utc, utc_text

CRAFT, MARS, VESTA, CERES = -203, 499, 20000004, 20000001
place = Place("dawn", 3_000_000)
HOUR = 3600
# What Horizons calls the two as centers: where the navigation team had them.
CENTERS = {VESTA: 2000004, CERES: 2000001}
START, TRACKED_TO = "2007-09-27T12:41:00", "2018-10-31T00:00:00"
# Then JPL has a prediction to 2043, 8,000 orbits of 27 hours. Two months of them are kept, and the last days: in between the app says that the craft is in orbit, and draws none.
PREDICTED_TO, LAST_FROM, LAST_TO = "2018-12-31T00:00:00", "2043-10-01T00:00:00", "2043-10-28T00:00:00"
# (name, center, from, to, step in seconds): close enough together for the orbits of the time. The lowest took 4.3 hours at Vesta and 5.4 at Ceres; the last ones pass 35 km above the ground. From late April
# 2018 it came down to 440 km, where it turned by two thirds of a radian in half an hour: every 2 minutes from there (at 30 the path was up to 5 km off, SS-036).
SAMPLES = [("earth", EARTH, START, "2007-10-02T00:00:00", 120), ("sun-1", SUN, "2007-09-29T00:00:00", "2009-02-18T00:00:00", 6 * HOUR), ("mars", MARS, "2009-02-15T00:00:00", "2009-02-21T00:00:00", 120),
           ("sun-2", SUN, "2009-02-19T00:00:00", "2011-06-20T00:00:00", 6 * HOUR), ("vesta-1", VESTA, "2011-06-10T00:00:00", "2011-08-03T00:00:00", 1800), ("vesta-2", VESTA, "2011-08-01T00:00:00", "2012-08-10T00:00:00", 300),
           ("vesta-3", VESTA, "2012-08-08T00:00:00", "2012-10-05T00:00:00", 300), ("sun-3", SUN, "2012-09-28T00:00:00", "2015-02-05T00:00:00", 6 * HOUR), ("ceres-1", CERES, "2015-01-30T00:00:00", "2015-10-25T00:00:00", 900),
           ("ceres-2", CERES, "2015-10-22T00:00:00", "2016-09-12T00:00:00", 300), ("ceres-3", CERES, "2016-09-09T00:00:00", "2018-04-26T00:00:00", 1800),
           ("ceres-low", CERES, "2018-04-24T00:00:00", "2018-05-25T00:00:00", 120), ("ceres-4", CERES, "2018-05-22T00:00:00", "2019-01-01T00:00:00", 120),
           ("ceres-5", CERES, "2043-09-30T12:00:00", "2043-10-28T12:00:00", 120)]
# (center, from, to) where the path is stored from a world
LEAST_JUMP_KM, LEAST_JUMP_SUN_KM = 0.15, 5.0
STEPS_TAKEN_OUT, EASE_KM_S = [utc("2012-09-13T07:47:00"), utc("2012-09-13T09:15:00")], 0.0003
WINDOWS = [(EARTH, START, "2007-10-01T00:00:00"), (MARS, "2009-02-16T00:00:00", "2009-02-20T00:00:00"), (VESTA, "2011-06-15T00:00:00", "2012-10-01T00:00:00"), (CERES, "2015-02-01T00:00:00", PREDICTED_TO)]

# body, around (UTC), [(published km, the radius to take off, where, whether it must agree within 1%)]
EVENTS = [(MARS, "2009-02-18T00:27:58", [(542, 3396.19, "NASA's catalog of spacecraft (NSSDC), 2007-043A", True)])]


@functools.lru_cache
def sampled(name):
    _, center, a, b, step = next(s for s in SAMPLES if s[0] == name)
    samples = place.exact_series(f"craft-{name}", CRAFT, CENTERS.get(center, center), seconds(a), seconds(b), step, True)
    if name == "vesta-3":
        # On its way out from Vesta, 50,000 km away at 64 m/s, two steps within an hour and a half: too close together to be cut and joined (SS-036).
        for t, km, over in sw.cassini.take_out_steps([samples], STEPS_TAKEN_OUT, EASE_KM_S, step):
            print(f"  the step of {km:.1f} km at {utc_text(t)} is spread over the {over / DAY:.1f} days before it")
    return samples


class Slice:
    """Evenly spaced samples of one solution, by ten-point Lagrange interpolation, and up to half a step past both ends."""
    def __init__(self, t, km):
        self.t, self.km, self.step = t, km, t[1] - t[0]

    def at(self, t):
        n = min(10, len(self.t))
        u = (np.atleast_1d(np.asarray(t, float)) - self.t[0]) / self.step
        first = np.clip(np.floor(u).astype(int) - n // 2 + 1, 0, len(self.km) - n)
        u, out = u - first, 0
        for i in range(n):
            out = out + np.prod([(u - j) / (i - j) for j in range(n) if j != i], axis=0)[:, None] * self.km[first + i]
        return out


@functools.lru_cache
def slices(name):
    """[(from, to, samples)]: JPL's path is a chain of solutions, and where one ends and the next begins somewhere else, the samples on both sides must not be mixed."""
    _, center, *_ = next(s for s in SAMPLES if s[0] == name)
    whole = sampled(name)
    t, p, v, step = whole.t, whole.km, whole.speed, whole.t[1] - whole.t[0]
    # How far each step misses what the speeds at its two ends make of it. Along one solution that changes little from step to step; a jump shows in one step alone.
    miss = p[1:] - p[:-1] - (v[1:] + v[:-1]) / 2 * step
    apart = np.zeros(len(miss))
    apart[1:-1] = np.linalg.norm(miss[1:-1] - (miss[:-2] + miss[2:]) / 2, axis=1)
    found = [(k, apart[k]) for k in np.flatnonzero(apart > (LEAST_JUMP_SUN_KM if center == SUN else LEAST_JUMP_KM)) if apart[k] == apart[max(0, k - 2):k + 3].max()]
    cuts = [0, *(int(i) + 1 for i, _ in found), len(t)]
    out = []
    for a, b in zip(cuts, cuts[1:]):
        out.append((t[a] - (step / 2 if a else 0), t[b - 1] + (step / 2 if b < len(t) else 0), Slice(t[a:b], p[a:b])))
    return out


class Reconstruction:
    """Dawn by JPL's final reconstruction, from whichever center is asked for, in the steps of SAMPLES."""
    file, rank = "JPL Horizons", 0

    def edges(self):
        out = []
        for k, (name, center, a, b, _) in enumerate(SAMPLES):
            # Where two series of the same center overlap, the first counts, as in at().
            until = [seconds(y) for _, c, _, y, _ in SAMPLES[:k] if c == center and seconds(y) > seconds(a)]
            out += [e for _, e, _ in slices(name)[:-1] if not until or e > max(until)]
        return sorted(out)

    def at(self, t, center, first, last):
        t = np.atleast_1d(np.asarray(t, float))
        out = np.full((len(t), 3), np.nan)
        for name, of, a, b, step in SAMPLES:
            if of != center:
                continue
            inside = np.isnan(out[:, 0]) & (t >= seconds(a)) & (t <= seconds(b))
            if inside.any():
                middle = float(np.median(np.clip(t[inside], first + 1, last - 1)))       # no jump lies between first and last, so any of them tells which solution it is
                out[inside] = next(s for x, y, s in slices(name) if x <= middle <= y).at(t[inside])
        if np.isnan(out).any():
            raise SystemExit(f"No samples from {sw.NAMES[center]} at {text_of(t[np.isnan(out[:, 0])][0])}")
        return out


@functools.lru_cache
def path():
    source = Reconstruction()
    windows = [(c, seconds(a), seconds(b)) for c, a, b in WINDOWS]
    rows = [(seconds(START), source, TRACKED, "JPL Horizons, final reconstruction"), (seconds(TRACKED_TO), source, PREDICTED, "JPL Horizons, prediction")]
    craft = sw.stretches(place, CRAFT, rows, windows, seconds(PREDICTED_TO))
    corrections = sw.join(craft, {SUN: 2_000, VESTA: 400, CERES: 100, EARTH: 10, MARS: 10})
    last = sw.stretches(place, CRAFT, [(seconds(LAST_FROM), source, PREDICTED, "JPL Horizons, prediction")], [(CERES, seconds(LAST_FROM), seconds(LAST_TO))], seconds(LAST_TO))
    return craft + last, corrections


def passes():
    stretches, _ = path()
    return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in EVENTS]


def orbits(center, a, b):
    """The least and the greatest distance from the center, and the mean time of an orbit in hours, between two dates."""
    t = np.arange(seconds(a), seconds(b), 300)
    p = Reconstruction().at(t, center, t[0], t[-1])
    n = p / np.linalg.norm(p, axis=1)[:, None]
    turned = np.arctan2(np.linalg.norm(np.cross(n[:-1], n[1:]), axis=1), (n[:-1] * n[1:]).sum(axis=1)).sum() / (2 * np.pi)
    far = np.linalg.norm(p, axis=1)
    return far.min(), far.max(), (t[-1] - t[0]) / turned / 3600


def fetch():
    for name, *_ in SAMPLES:
        _, error = sampled(name).speed_error()
        print(f"{name}: the samples miss Horizons' own speed by at most {1e6 * error.max():.1f} mm/s", flush=True)
    for body in (VESTA, CERES):
        place.world(body)


LOWEST = (("Vesta", VESTA, "2011-12-15T00:00:00", "2012-04-28T00:00:00", 261.4, 210, 4.35), ("Ceres", CERES, "2015-12-20T00:00:00", "2016-08-25T00:00:00", 469.7, 385, 5.4), ("Ceres, the last orbits", CERES, "2018-06-25T00:00:00", "2018-10-30T00:00:00", 469.7, None, 27))


def build():
    approaches = sw.compare(passes())
    for name, center, a, b, radius, height, hours in LOWEST:
        low, high, period = orbits(center, a, b)
        print(f"{name}, {a[:10]} to {b[:10]}: {low - radius:.0f} to {high - radius:.0f} km above a ball of {radius} km" + (f" (published {height})" if height else "") + f", {period:.2f} hours around (published {hours})")
    stretches, corrections = path()
    for c in corrections:
        print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
    sw.write(place, [(CRAFT, sw.fitted(stretches)), sw.world_track(place, VESTA), sw.world_track(place, CERES)])
    sw.credits(place, "Path of Dawn",
               ["Credit: NASA/JPL-Caltech, the Dawn navigation team at JPL, by way of JPL Horizons.", "",
                "**Solid** from an hour after the launch to October 31, 2018, when Dawn fell silent: \"Final reconstruction from tracking data\", say the notes in Horizons. After that JPL has a prediction to October 2043, without any push",
                "that the craft may have given itself at the end. The app draws its first two months and its last, dashed, and says in between only that Dawn is in orbit."],
               stretches, {}, corrections, approaches,
               ["## Every orbit", "", "All orbits from 2011 to 2018 are in the file, some 800 in the lowest orbit of Vesta and 1,200 in that of Ceres. Horizons was asked for a place every 2 to 30 minutes, as close together as the orbits of the time ask for.",
                "The path is fitted to those within a ten-thousandth of the distance from the center."])


def reference():
    stretches, corrections = path()
    original = base.horizons_at
    # The references come from new requests, and not from the samples.
    class Asked(Reconstruction):
        def at(self, t, center, first, last):
            return original("-203", CENTERS.get(center, center), np.atleast_1d(np.asarray(t, float)))
    for s in stretches:
        s.reader = Asked()
    sw.references(place, stretches, corrections, [], [VESTA, CERES], 20261224, dict(mars=dict(zip(("utc", "centerKm"), (lambda p: (utc_text(p[0][1], 1), p[0][2]))(passes_of(stretches))))))


def passes_of(stretches):
    for s in stretches:
        s.reader = Reconstruction()
    return passes()


def check():
    judge, failed, *_ = sw.check(place)
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    sw.main(dict(fetch=fetch, build=build, reference=reference, check=check), __doc__)
