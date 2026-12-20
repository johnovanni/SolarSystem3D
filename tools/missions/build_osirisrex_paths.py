"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/osirisrex.paths: OSIRIS-REx, now OSIRIS-APEX, from eight hours after launch to the end of its plan at Apophis, its capsule from the
release to the desert of Utah, and where the asteroids Bennu and Apophis are.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_osirisrex_paths.py fetch|build|reference|check

fetch      downloads NASA's files from NAIF (1.1 GB) and the positions JPL Horizons has into tools/missions/.cache/ (files already there are kept)
build      checks the passes, the touch and the landing, joins the pieces, fits them, and writes osirisrex.paths and the top of OSIRISREX-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references

The parts that it shares with the other missions to small worlds are in small_worlds.py.
"""
import functools, hashlib, os, re

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import small_worlds as sw
from build_paths import CALCULATED, DAY, EARTH, NAIF, PREDICTED, SUN, TRACKED, seconds, text_of
from small_worlds import Archive, Place, Spk, utc, utc_text

CRAFT, CAPSULE, BENNU, APOPHIS = -64, -64090, 20101955, 20099942
place = Place("osirisrex", 2_200_000)
FINAL, LATER = NAIF + "pds/pds4/orex/orex_spice/spice_kernels/spk/", NAIF + "ORX/kernels/spk/"
CENTERS = {2101955: BENNU}
# (file, from when it is used, until when its tracking goes if that is before the next). The name of each has the day of its last tracking, and so has NAIF's guide to the archive: "the data-cutoff
# date, which is the stop date of the reconstructed part of the file". In the final archive each is used only before that day.
CHAIN = [(f"orx_{name}_v{v}.bsp", start) for name, v, start in (
    ("160909_171201_170830_od023", 1, "2016-09-09T07:00:01"), ("170501_180710_171005_od027", 1, "2017-05-01T00:00:00"), ("170923_180710_180321_od031", 1, "2017-09-23T12:00:00"),
    ("180301_181201_180921_od044", 1, "2018-03-01T00:00:00"), ("180801_190302_181218_od077", 1, "2018-08-01T00:00:00"), ("181203_190302_190104_od085", 1, "2018-12-03T17:30:00"),
    ("181231_190305_190215_od099", 1, "2018-12-31T21:00:00"), ("190201_190327_190315_od110", 1, "2019-02-01T00:00:00"), ("190301_190424_190412_od125", 1, "2019-03-01T00:00:00"),
    ("190401_190522_190508_od137", 1, "2019-04-01T00:00:00"), ("190426_190605_190522_od143", 1, "2019-04-26T00:00:00"), ("190511_190619_190603_od148", 1, "2019-05-11T17:30:00"),
    ("190601_190625_190614_od154", 1, "2019-06-01T17:30:00"), ("190612_190917_190730_od170", 1, "2019-06-12T20:00:00"), ("190712_190917_190814_od175", 1, "2019-07-12T20:00:00"),
    ("190809_191015_191004_od187", 1, "2019-08-09T01:00:00"), ("190915_191029_191014_od191", 1, "2019-09-15T15:00:00"), ("191001_191105_191021_od194", 1, "2019-10-01T00:00:00"),
    ("191015_191112_191030_od198", 1, "2019-10-15T18:00:00"), ("191027_200101_191104_od200", 1, "2019-10-27T02:00:00"), ("191101_200225_200214_od223", 1, "2019-11-01T00:00:00"),
    ("200127_200324_200311_od232", 1, "2020-01-27T00:00:00"), ("200305_200421_200410_od239", 1, "2020-03-05T00:00:00"), ("200401_200418_200418_od242", 2, "2020-04-01T00:00:00"),
    ("200414_200519_200504_od248", 1, "2020-04-14T22:50:00"), ("200430_200714_200701_od263", 1, "2020-04-30T23:00:00"), ("200616_200811_200727_od269", 1, "2020-06-16T20:00:00"),
    ("200709_200814_200814_od276", 1, "2020-07-09T23:00:00"), ("200811_200908_200828_od280", 1, "2020-08-11T22:31:00"), ("200827_201020_201020_od294", 1, "2020-08-27T23:00:00"),
    ("201020_201020_201020_od294", 1, "2020-10-20T21:50:58.700"), ("201020_201109_201020_od294", 1, "2020-10-20T21:52:12"), ("201020_210524_210103_od297", 1, "2020-10-22T00:00:00"),
    ("210101_210330_210310_od302", 1, "2021-01-01T00:00:00"), ("210115_230917_230915_merged", 1, "2021-01-15T00:00:00"), ("230809_231001_230930_od383a", 1, "2023-08-09T00:00:00"))]
# What came after the final archive, by the spans of tracking in each file's own label.
NEWER = [("orx_230924_251025_231016_od385-N-TCM14-F_v1.bsp", "2023-09-30T19:44:00", "2023-10-16T00:00:00"), ("orx_240210_251001_240602_od391-N-DSM3-F_v1.bsp", "2024-02-10T07:53:00", "2024-06-02T23:23:00"),
         ("orx_241010_251001_250127_od398-N-TCM17-F_v1.bsp", "2024-10-11T08:08:00", "2025-01-27T12:54:00"), ("orx_250610_251006_250909_od411-N-TCM19-F_v1.bsp", "2025-06-10T06:24:00", "2025-09-01T07:20:00"),
         ("orx_250901_270401_250929_od420-N-TCM20-F_v1.bsp", "2025-09-01T07:20:00", "2025-09-29T08:54:00"), ("orx_251005_270317_260210_od426-N_v1.bsp", "2025-10-05T04:02:00", "2026-02-10T06:38:00"),
         ("orx_260701_270401_261019_od435-C-TCM22-F-TCM24a_v1.bsp", "2026-07-01T05:14:00", "2026-10-19T16:46:00")]
CAPSULE_FREE, CAPSULE_DOWN = "src_230924_230924_230930_od383a_v1.bsp", "src_230924_230924_231027_edlp_v1.bsp"
PLAN_FROM, APOPHIS_FROM, PLAN_TO = "2027-03-30T00:00:00", "2029-04-15T00:00:00", "2030-03-21T00:00:00"
BENNU_FROM, BENNU_TO = "2018-10-20T00:00:00", "2021-05-15T00:00:00"
EARTHS = (("2016-09-09T07:00:01", "2016-09-12T00:00:00"), ("2017-09-20T00:00:00", "2017-09-25T00:00:00"), ("2023-09-21T00:00:00", "2023-09-27T00:00:00"), ("2025-09-21T00:00:00", "2025-09-26T00:00:00"),
          ("2027-03-13T00:00:00", "2027-03-19T00:00:00"))
TOUCH = "2020-10-20T21:49:50"
EASE_DOWN = 330                              # seconds: the last part of the fall, under the parachute
SHAS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "osirisrex-files.sha256")

# body, around (UTC), [(published km, the radius to take off, where, whether it must agree within 1%)]
EVENTS = [(EARTH, "2017-09-22T16:51:46", [(23_592, 0, "JPL Horizons, notes on -64", True)]),
          (EARTH, "2025-09-23T17:00:00", [(3_438, 6378.14, "https://science.nasa.gov/blogs/osiris-apex/2025/11/25/nasas-osiris-apex-spacecraft-slingshots-past-earth", True)])]


def files():
    """{name: (folder, sha256, words)}; the sums are kept in a file of their own, as there are so many."""
    sums = dict(reversed(line.split()) for line in open(SHAS, encoding="ascii")) if os.path.exists(SHAS) else {}
    words = lambda n: f"Solution {re.search('(od[0-9]+a?|merged)', n)[1]} of the navigation team."
    out = {n: (FINAL, sums.get(n), words(n)) for n, _ in CHAIN}
    out |= {n: (LATER, sums.get(n), words(n)) for n, *_ in NEWER}
    out[CAPSULE_FREE] = FINAL, sums.get(CAPSULE_FREE), '"OD reconstruction of OSIRIS-REx Bus and SRC", with pictures of the capsule after its release.'
    out[CAPSULE_DOWN] = FINAL, sums.get(CAPSULE_DOWN), '"Preliminary simulated Entry Descent Landing trajectory", from the release as it was, with the weather of the day.'
    out["bennu_v17.tpc"] = NAIF + "pds/pds4/orex/orex_spice/spice_kernels/pck/", sums.get("bennu_v17.tpc"), "How Bennu turns."
    return out


class Nav(Spk):
    """One solution of the navigation team. From Bennu it is read as that team had both."""
    def __init__(self, file, craft=CRAFT):
        super().__init__(place, file, craft, CENTERS)

    def at(self, t, center, first, last):
        if center != BENNU:
            return super().at(t, center, first, last)
        self.load()
        a, b = self.span
        out = np.empty((len(np.atleast_1d(t)), 3))
        for i, s in enumerate(np.atleast_1d(t)):
            inside = min(max(s, max(a, first) + 1e-3), min(b, last) - 1e-3)
            state = sp.spkgeo(self.craft, inside, "ECLIPJ2000", 2101955)[0]
            out[i] = state[:3] + state[3:] * (s - inside)
        return out


class ApophisSeries:
    """Apophis from the Sun, with finer steps over the ten days around its pass of Earth in 2029, which bends its way in hours."""
    def __init__(self):
        self.near = utc("2029-04-13T21:46:00") - 10 * DAY, utc("2029-04-13T21:46:00") + 10 * DAY
        a, b = map(seconds, sw.TRACK_SPAN)
        self.parts = (place.exact_series("world-apophis-before", "99942;", SUN, a - 30 * DAY, self.near[0] + 30, 5 * DAY), place.exact_series("world-apophis-near", "99942;", SUN, self.near[0], self.near[1], 600),
                      place.exact_series("world-apophis-after", "99942;", SUN, self.near[1] - 30, b + 30 * DAY, 2 * DAY))

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        out = np.empty((len(t), 3))
        for part, inside in zip(self.parts, (t < self.near[0], (t >= self.near[0]) & (t <= self.near[1]), t > self.near[1])):
            if inside.any():
                out[inside] = part.at(t[inside])
        return out


sw.own_series[APOPHIS] = functools.lru_cache(ApophisSeries)


@functools.lru_cache
def plan():
    """The plan after the last solution: from the Sun, and from 2029 on from Apophis as the plan has it."""
    return (place.series("plan-sun", CRAFT, SUN, seconds(PLAN_FROM), seconds(APOPHIS_FROM), DAY / 8, True),
            place.exact_series("plan-apophis", CRAFT, 2099942, seconds(APOPHIS_FROM) - DAY / 24, seconds(PLAN_TO), 600, True))


@functools.lru_cache
def landing():
    """When the simulated capsule is down, where it is then from Earth's center, and that place brought straight down to Earth's smooth ground, as the app draws it."""
    end = Spk(place, CAPSULE_DOWN, CAPSULE, CENTERS)
    when = end.span[1]
    down = end.at(np.array([when]), EARTH, when - 60, when)[0]
    cassini.load()
    Spk._open = cassini._loaded = None
    north = np.array(sp.pxform("ECLIPJ2000", "J2000", when)) @ down
    sine = north[2] / np.linalg.norm(north)            # of the latitude; Earth's pole has moved by a tenth of a degree since 2000, which changes the radius by some meters
    a, b = 6378.1366, 6356.7519
    radius = a * b / np.sqrt((b * b * (1 - sine * sine)) + a * a * sine * sine)
    return when, down, down * radius / np.linalg.norm(down)


@functools.lru_cache
def path():
    rows = []
    for name, start in CHAIN:
        rows.append((seconds(start), Nav(name), TRACKED, f"`{name}`"))
        # The file of the climb after the touch has the number of the solution before, but its notes say that it "fits data through Nov 9".
        cut = re.match(r"orx_\d+_\d+_(\d\d)(\d\d)(\d\d)_", name.replace("201109_201020", "201109_201109"))
        rows[-1] += (seconds(f"20{cut[1]}-{cut[2]}-{cut[3]}") + DAY,)
    for (*_, until), (start, *_) in zip(rows, rows[1:]):
        if start > until:
            raise SystemExit(f"{text_of(start)}: the solution before that has no tracking so late: stop.")
    rows = [r[:4] for r in rows]
    for name, start, tracked in NEWER:
        source = Nav(name)
        rows.append((seconds(start), source, TRACKED, f"`{name}`"))
        if tracked != next((s for _, s, _ in NEWER if s == tracked), None):
            rows.append((seconds(tracked), source, PREDICTED, f"`{name}`"))
    sun, apophis = plan()
    end = seconds(PLAN_TO) - DAY
    rows += [(seconds(PLAN_FROM), Archive(place, {SUN: sun}), PREDICTED, "JPL Horizons, from the team's plan"), (seconds(APOPHIS_FROM), Archive(place, {APOPHIS: apophis}), PREDICTED, "JPL Horizons, from the team's plan")]
    windows = [(EARTH, seconds(a), seconds(b)) for a, b in EARTHS] + [(BENNU, seconds(BENNU_FROM), seconds(BENNU_TO)), (APOPHIS, seconds(APOPHIS_FROM), end)]
    craft = sw.stretches(place, CRAFT, rows, windows, end)
    corrections = sw.join(craft, {SUN: 30_000, BENNU: 3, EARTH: 100, APOPHIS: 3})
    free, down = Nav(CAPSULE_FREE, CAPSULE), Nav(CAPSULE_DOWN, CAPSULE)
    when, _, ground = landing()
    capsule = sw.stretches(place, CAPSULE, [(free.span[0], free, TRACKED, f"`{CAPSULE_FREE}`"), (free.span[1], down, CALCULATED, f"`{CAPSULE_DOWN}`")], [(EARTH, free.span[0], when)], when)
    corrections += sw.join(capsule, {SUN: 0, EARTH: 1})
    capsule[-1].offsets.append((when, -1, EASE_DOWN, ground - capsule[-1].source(np.array([when]))[0]))
    return craft + capsule, corrections


def bennu_axes(t):
    """From the J2000 ecliptic to the axes that turn with Bennu."""
    if Spk._open != ("bennu",) or cassini._loaded is not None:
        cassini.load()
        sp.furnsh(os.path.join(place.kernels, "bennu_v17.tpc"))
        Spk._open, cassini._loaded = ("bennu",), None
    return np.array(sp.pxform("ECLIPJ2000", "IAU_BENNU", t))


def touch():
    """[(seconds from the touch, height of the craft's middle above the app's shape in m)], and where it was over the ground."""
    stretches, _ = path()
    out, where = [], None
    for s in (-600, -60, -10, 0, 5, 10, 60, 600):
        t = utc(TOUCH) + s
        part = next(p for p in stretches if p.craft == CRAFT and p.start <= t <= p.end)
        km = part.at(np.array([t]))[0]
        over = bennu_axes(t) @ km
        out.append((s, 1000 * sw.height(BENNU, over)))
        where = over if s == 0 else where
    return out, where


def passes():
    stretches, _ = path()
    return [(body, *sw.closest([s for s in stretches if s.craft == CRAFT], body, around), figures) for body, around, figures in EVENTS]


def fetch():
    place.download(files())
    if not os.path.exists(SHAS):
        with open(SHAS, "w", encoding="ascii", newline="\n") as f:
            f.writelines(f"{sw.sha_of(os.path.join(place.kernels, n))} {n}\n" for n in files())
    place.world(BENNU), place.world(APOPHIS), plan()


def build():
    approaches = sw.compare(passes())
    heights, where = touch()
    _, lon, lat = sp.reclat(where)
    print(f"The touch, {TOUCH}: the craft's middle is " + ", ".join(f"{h:.1f} m up at {s:+d} s" for s, h in heights) + f"; {np.degrees(lat):.2f}, {np.degrees(lon) % 360:.2f} E")
    if not 2 < dict(heights)[0] < 6:
        raise SystemExit("The arm of 3.4 m does not reach the ground at the touch: stop.")
    when, down, ground = landing()
    print(f"The capsule is down at {utc_text(when, 1)}, {np.linalg.norm(down) - np.linalg.norm(ground):.3f} km above the smooth ground")
    stretches, corrections = path()
    for c in corrections:
        if c["km"] > (10 if c["center"] == SUN else 0.05):
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
    parts = {craft: [s for s in stretches if s.craft == craft] for craft in (CRAFT, CAPSULE)}
    sw.write(place, [(CRAFT, sw.fitted(parts[CRAFT])), (CAPSULE, sw.fitted(parts[CAPSULE])), sw.world_track(place, BENNU), sw.world_track(place, APOPHIS)])
    sw.credits(place, "Paths of OSIRIS-REx, OSIRIS-APEX and the capsule",
               ["Credit: NASA, the University of Arizona, Lockheed Martin, and the navigation team of KinetX, Inc.; the capsule's descent: NASA's Langley Research Center. The files are from NASA's Planetary Data System and from", "NAIF; the plan after March 2027 is from JPL Horizons.", "",
                "**Solid** as far as the tracking goes that each solution was fitted to: to September 30, 2023 without a break, and after that as the labels of the newer files say. Between one solution's last tracking and the next",
                "one's first, and after October 19, 2026, the path is a forecast, and dashed. The capsule is solid to the top of the atmosphere, as it was seen leaving; its fall is NASA's simulation, and dashed."],
               stretches, {k: v for k, v in files().items()}, corrections, approaches,
               ["## The touch", "", f"At {TOUCH[11:]} UTC on October 20, 2020 the craft's middle is {dict(heights)[0]:.1f} m above the app's shape of Bennu, which is from another instrument, the laser. The arm that touched the ground is 3.4 m long.",
                "The path is therefore not moved.", "", "## The capsule", "",
                f"In NASA's simulation the capsule is down at {utc_text(when, 1)[11:19]} UTC, {np.linalg.norm(down) - np.linalg.norm(ground):.2f} km above sea level. NASA saw it down at 14:52. This file, made after the landing from the plan of the fall and the weather of the day,",
                "is 3.5 minutes later, and does not say why. The app keeps its times. Its Earth is smooth, at sea level, so the last 5.5 minutes are moved down by that height."])


def reference():
    stretches, corrections = path()
    when, down, ground = landing()
    heights, where = touch()
    extra = dict(touch=dict(utc=TOUCH + "Z", km=where.tolist(), heightsM=[[s, round(h, 2)] for s, h in heights]), capsule=dict(utc=utc_text(when, 3), fromEarthKm=ground.tolist(), simulatedKm=down.tolist()))
    sw.references(place, stretches, [c for c in corrections if c["km"] > 1], passes(), [BENNU], 20261223, extra)


def check():
    judge, failed, *_ = sw.check(place)
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    sw.main(dict(fetch=fetch, build=build, reference=reference, check=check), __doc__)
