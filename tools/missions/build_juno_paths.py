"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/juno.paths: Juno from launch to the end of JPL's plan for it, and Jupiter's moons during the passes.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_juno_paths.py fetch|build|reference|check

With the environment variable JUNO_OUT set to a folder, the three files it writes go there, to try something out.

fetch      asks JPL Horizons how far its tracking reaches, and downloads its positions and NASA's lists and notes into tools/missions/.cache/ (files there are kept)
build      checks every pass of Jupiter against NASA's list, joins the pieces, fits them, and writes juno.paths and the top of JUNO-CREDITS.md
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those references and with the app's own planets

Juno still flies. When JPL has new tracking, fetch stops and says so. Then these need the new values:
- here: NOTES, PREDICTION_NOTE, NOTES_REVISED, ASKED, FORECAST_FILE, PLAN_FILE, the hashes in FILES, LISTS_OF, the end of SOLUTIONS, LABELS_SHA, TRACKING_END,
  PLAN_START, END, and the last two rows of EVENTS. The dates and the name of the last solution in JUNO-CREDITS.md are read from the labels. Read what
  write_credits says about Horizons' notes and the last label again: it may not hold for the new ones. The folder .cache/juno-horizons goes
- in Descriptions/juno.json: the last event, the sentence for "predicted", the end and the end note; and their tests
- by hand: the rows of the last event and the notes under them in JUNO-CREDITS.md, and the Juno parts of tools/missions/README.md and the main README.md

The file format is described in build_paths.py. Its parts and those of the other tools are used here. All times inside are seconds past J2000 TDB.
Heights are above the shapes that AstroCore has, as in the app; for Jupiter that is the level where the pressure is 1 bar.
"""
import datetime, functools, hashlib, json, os, random, re, sys, time, urllib.parse, urllib.request

import numpy as np

import build_cassini_paths as cassini
import build_galileo_paths as galileo
import build_paths as base
import build_pioneer_paths as pioneer
from build_paths import (CALCULATED, DAY, EARTH, EVENT_HEADING, NAIF, PREDICTED, SUN, TRACKED, evaluate, fit, jd_of, pack, piece_at, read_paths, seconds,
                         t_of, text_of)

KERNELS, HORIZONS = os.path.join(base.CACHE, "juno-kernels"), os.path.join(base.CACHE, "juno-horizons")
OUT = os.environ.get("JUNO_OUT")
PATHS, CREDITS = os.path.join(OUT or base.OUT, "juno.paths"), os.path.join(OUT or base.OUT, "JUNO-CREDITS.md")
REFERENCE = os.path.join(OUT or os.path.dirname(base.REFERENCE), "juno-reference.json")
utc, utc_text = cassini.utc, cassini.utc_text

JUNO, JUPITER, IO, EUROPA, GANYMEDE, CALLISTO, AMALTHEA, THEBE = -61, 599, 501, 502, 503, 504, 505, 514
LABELS = base.LABELS
NAMES = base.NAMES | {THEBE: "Thebe"}

# What Horizons' notes say about the parts of its path, with every run of spaces made one. If that has changed, fetch stops.
NOTES = ("spk_rec_110805_*_261208 2011-Aug-05 17:19 2026-Nov-30 23:05", "juno_pred_orbit 2026-Nov-30 23:05 2027-Feb-22 15:15",
         "spk_ref_260808_280902_260926 2027-Feb-22 15:15 2028-Sep-02 01:37")
PREDICTION_NOTE = "The trajectory after 2026-Nov-23 is a planning prediction."
NOTES_REVISED, ASKED = "Dec 08, 2026", "2026-12-18"

SPK = NAIF + "JUNO/kernels/spk/"
PASSES, FORECAST_PASSES = "juno_rec_orbit.orb", "juno_pred_orbit.orb"
FORECAST_FILE, PLAN_FILE = "spk_pre_261012_270222_261123_jm0910.bsp", "spk_ref_260808_280902_260926.bsp"
FILES = {                                    # NASA writes the two lists anew after every pass: a copy with another hash is another list
    PASSES: "86e7dc7fa7a708909b9996379a3af09d1f22eaeec6e09ad7303b9252987db8bd",
    FORECAST_PASSES: "6d5d4e42c19c1471aadce7ccff2dadd548975f7875face008f1b6a2c033f5129",
    FORECAST_FILE + ".lbl": "bce85d972c58bcc29aea3f07cc40f25aae2ff830786f331cb9709edc436bbe02",
    PLAN_FILE + ".lbl": "d73886a4573ec556f302da81711e0d0d9b4950f8f3daba340dee1df5825f4824"}
LISTS_OF = {PASSES: "2026-12-08", FORECAST_PASSES: "2026-11-23"}     # when NASA put the two lists there
GENERIC = [cassini.LEAPS, cassini.SHAPES]    # kept with Cassini's files, where its functions look for them

# The navigation team's solutions that Horizons' path is made of: NAIF's files, spk_rec_<these>.bsp. Each starts where its label says, and the one before it
# ends there (found from Horizons' positions, which jump at those times). Only the labels are downloaded.
SOLUTIONS = """
110805_111026_120302 111026_120308_120726 120308_120825_121109 120825_130515_130708 130515_131005_151210 131005_131014_131101 131014_131114_140222
131114_140918_141208 140903_151003_160118 151003_160312_160418 160312_160522_160614 160522_160729_160909 160729_160923_161027 160923_161115_161121
161115_170106_170113 170106_170228_170307 170228_170422_170427 170422_170608_170621 170608_170728_170803 170728_170918_170922 170918_171121_171127
171121_180113_180117 180113_180307_180312 180307_180429_180504 180429_180621_180626 180620_180812_180821 180812_181004_181011 181004_181126_181205
181126_190118_190124 190118_190312_190319 190312_190504_190509 190504_190626_190627 190626_190817_190822 190817_191010_191022 191010_191201_191210
191201_200124_200129 200124_200316_200324 200316_200508_200512 200508_200629_200709 200629_200822_200826 200822_201014_201016 201014_201205_201208
201205_210127_210210 210127_210321_210329 210321_210513_210517 210513_210630_210707 210630_210813_210825 210813_210925_211005 210925_211108_211115
211108_211222_220104 211222_220204_220210 220204_220319_220330 220319_220502_220510 220502_220614_220622 220614_220728_220805 220728_220909_220913
220909_221019_221027 221019_221127_221208 221127_230104_230111 230104_230211_230221 230211_230321_230327 230321_230428_230504 230428_230605_230613
230605_230713_230720 230713_230820_230823 230820_230927_231003 230927_231104_231109 231104_231212_231220 231212_240118_240119 240118_240221_240226
240221_240325_240401 240325_240426_240430 240426_240529_240605 240529_240701_240705 240701_240802_240814 240802_240904_240910 240904_241007_241014
241007_241109_241119 241109_241211_241218 241211_250113_250116 250113_250215_250219 250215_250320_250325 250320_250421_250429 250421_250524_250602
250524_250626_250708 250626_250728_250805 250728_250830_250904 250830_251002_251009 251002_251104_251106 251104_251206_251211 251206_260108_260115
260108_260210_260212 260210_260314_260401 260314_260416_260423 260416_260518_260522 260518_260619_260624 260619_260723_260728 260723_260824_260901
260824_260926_261006 260926_261029_261103 261029_261130_261208
""".split()
LABELS_SHA = "34af25f3c8a38f9b32afc0b428ded49a69f047410aaa94d7256be9fbd11cb436"                      # of all those labels, one after the other
FIRST_HOURS = "2011-08-06T01:00:00"          # TDB: to here the first file has the solution of the days after the launch (OD007, 2011-08-09)

TRACKING_END = "2026-11-30T23:05:00"         # TDB, as all of these. From here JPL's forecast, from there its plan, which ends there
PLAN_START, END = "2027-02-22T15:15:36.265000", "2028-09-02T01:37:00"
LAUNCH_HOURS, FORECAST, PLAN = "OD007 of 2011", "forecast", "plan"
# Where the path is stored from a planet's center. The first days are from Earth's.
EARTH_DAYS, WINDOWS = 3, [(EARTH, "2013-10-07", "2013-10-12"), (JUPITER, "2016-06-04", END)]
AT_JUPITER = WINDOWS[-1][1]

# JPL Horizons' positions: every hour in cruise, 5 minutes near Earth and 10 at Jupiter, and every 20 seconds where that is not enough (cassini.dense_windows)
STEPS, DENSE_STEP = {SUN: 3600, EARTH: 300, JUPITER: 600}, 20
MAX_SPEED_ERROR = 1e-3                       # km/s, between Horizons' own speed and that of the interpolated samples. The most is in burns

# The moons have a track for every pass of Juno within this distance, and a day to each side, over which the app glides between its own orbit and JPL's. Juno never
# comes that near to Callisto (build checks that), so it has none.
MOONS, MOON_KM, MOON_DAYS = [IO, EUROPA, GANYMEDE, AMALTHEA, THEBE], 100_000, 1
MOON_STEP, MOON_SPAN = {AMALTHEA: 1800, THEBE: 1800}, ("2016-05-30", "2028-09-06")

EASE_DAYS, ARC_DAYS = 30, 1                  # a move fades over this; and between two solutions at Jupiter, where they meet far from the planet
MAX_SOLID_KM = 1_000
FIT_CRUISE_KM, FIT_NEAR_KM, FIT_LOW_KM = 10.0, 1.0, 0.1
LOW_KM = 2_000                               # within this of a big moon's ground the path and the moon are fitted more closely
MAX_PASS_SECONDS, MAX_PASS_KM = 10, 10       # a pass of Jupiter further than this from NASA's list stops the build
CHECK_JOINT_KM, CHECK_PUBLISHED, MAX_BYTES = 50.0, 0.01, 2_000_000
RANDOM_DATES, SEED = 20, 20261221

# The closest approaches: body, around (UTC), and every published figure found: km, the radius it was counted from (None: the body's center; "": a height), where.
JPL, NASA_PAGE, HORIZONS_NOTES = "https://www.jpl.nasa.gov/news/", "https://science.nasa.gov/mission/juno/", "JPL Horizons, notes on -61"
PLAN_LABEL = f"label of `{PLAN_FILE}`"
EVENTS = [(EARTH, "2013-10-09T19:21:25", [(558.848, "", HORIZONS_NOTES)]),
          (JUPITER, "2016-07-05T02:47:30", [(4_667, "", JPL + "nasas-juno-spacecraft-to-risk-jupiters-fireworks-for-science/ (written before the arrival)")]),
          (JUPITER, "2016-08-27T12:50:44", [(4_200, "", JPL + "nasas-juno-successfully-completes-jupiter-flyby/")]),
          (GANYMEDE, "2021-06-07T16:56:08", [(1_038, "", HORIZONS_NOTES + "; " + NASA_PAGE + " (a caption)"), (1_049, "", NASA_PAGE + " (652 miles)"),
                                             (1_046, "", "Duling et al. (2022), https://kups.ub.uni-koeln.de/75594/")]),
          (EUROPA, "2022-09-29T09:36:29", [(352, "", JPL + "nasas-juno-shares-first-image-from-flyby-of-jupiters-moon-europa")]),
          (IO, "2023-12-30T08:36:01", [(1_500, "", JPL + "nasas-juno-gives-aerial-views-of-mountain-lava-lake-on-io")]),
          (IO, "2024-02-03T17:48:35", [(1_500, "", JPL + "nasas-juno-gives-aerial-views-of-mountain-lava-lake-on-io")]),
          (JUPITER, "2026-11-13T14:51:17", [(12_900.97, "", PLAN_LABEL), (80_110.47, None, PLAN_LABEL)]),
          (THEBE, "2026-12-16T05:32:06", [(9_317.40, None, PLAN_LABEL)])]


# ---- the sources

def kernel(file):
    return os.path.join(KERNELS, file)


def cached(name):
    """Where Cassini's functions keep a series: a full path takes the place of their own folder."""
    return os.path.join(HORIZONS, name)


def label_of(solution):
    return f"spk_rec_{solution}.bsp.lbl"


def made(label):
    """The day a file was made, by its label."""
    return datetime.date.fromisoformat(re.search(r"PRODUCT_CREATION_TIME=(\S{10})", open(kernel(label), encoding="utf-8").read()).group(1))


def in_words(day, year=True):
    return f"{day:%B} {day.day}" + (f", {day.year}" if year else "")


@functools.lru_cache
def solutions():
    """The parts of Horizons' path, one after the other: (start, what it is, label)."""
    out = []
    for solution in SOLUTIONS:
        text = open(kernel(label_of(solution)), encoding="latin-1").read()
        begins = re.search(r"^ *-61 JUNO +(\d{4} [A-Z]{3} \d\d \S+)", text, re.M).group(1).title()
        start = (datetime.datetime.strptime(begins, "%Y %b %d %H:%M:%S.%f") - datetime.datetime(2000, 1, 1, 12)).total_seconds()
        out.append((start, "OD" + re.search(r"/reconstruction/+(?:RECON_)?OD(\d+)_", text).group(1), TRACKED))
    out[:1] = [(out[0][0], LAUNCH_HOURS, TRACKED), (seconds(FIRST_HOURS), out[0][1], TRACKED)]
    out += [(seconds(TRACKING_END), FORECAST, PREDICTED), (seconds(PLAN_START), PLAN, PREDICTED)]
    if any(b[0] - a[0] < 3600 for a, b in zip(out, out[1:])):
        raise SystemExit("The solutions are not in order of date: stop.")
    return out


def coarse(stretch):
    """Horizons' series of Juno for a stretch. It stays a second inside, as the next solution may be some km away."""
    a, b = stretch.start + 1, stretch.end - 1
    step = DENSE_STEP if stretch.origin == LAUNCH_HOURS else STEPS[stretch.center]
    return cached(f"juno@{stretch.center}-{a:.0f}"), JUNO, stretch.center, a, b, (b - a) / np.ceil((b - a) / step), True


def dense(stretch):
    """The same, every 20 seconds, where the first series misses Horizons' own speed: near planets and moons, and in burns."""
    first = coarse(stretch)
    if first[5] > 2 * DENSE_STEP:
        for a, b in cassini.dense_windows(got(first)):
            a, b = max(a, first[3]), min(b, first[4])
            yield cached(f"juno@{stretch.center}-{a:.0f}-dense"), JUNO, stretch.center, a, b, (b - a) / np.ceil((b - a) / DENSE_STEP), True


def moon_series(body):
    """JPL's moon for the whole stay, to find the passes with."""
    return cached(f"moon-{body}"), body, JUPITER, seconds(MOON_SPAN[0]), seconds(MOON_SPAN[1]), MOON_STEP.get(body, 3600), False


def pass_series(body):
    """For every pass two series at the same times: Juno from Jupiter, and Juno from the moon. Horizons takes the moon of the second from the files of the
    navigation team, if they have it. That is the moon which Juno's path was worked out with, some km from JPL's usual one."""
    step = MOON_STEP.get(body, 3600)
    for a, b in moon_spans(body):
        first, steps = a - 6 * step, int(np.ceil((b - a) / step)) + 12
        yield [(cached(f"pass-{body}-{a:.0f}@{center}"), JUNO, center, first, first + steps * step, step, False) for center in (JUPITER, body)]


def got(wanted):
    return cassini.series(wanted[0], wanted[-1])


@functools.lru_cache(maxsize=None)
def moon(body):
    """A moon from Jupiter's center during the passes, as the navigation team had it: Juno's place from Jupiter less its place from the moon."""
    def difference(from_jupiter, from_moon):
        a, b = (np.fromfile(w[0] + ".f64").reshape(-1, 4) for w in (from_jupiter, from_moon))
        return cassini.Samples(np.c_[a[:, 0], a[:, 1:] - b[:, 1:]])
    return cassini.Mosaic([difference(*pair) for pair in pass_series(body)])


@functools.lru_cache
def nasas_passes():
    """Every pass in NASA's two lists, and in the label of the plan: [(number, time of the farthest point before it, its height, time of the pass, which list)]."""
    rows, known = [], set()
    for file in (PASSES, FORECAST_PASSES):
        for line in open(kernel(file), encoding="ascii").read().splitlines()[2:]:
            times = re.findall(r"\d{4} [A-Z]{3} \d\d [\d:]{8}", line)
            number = int(line.split()[0])
            if len(times) == 2 and number not in known:           # the last line of a list has no time for the pass
                known.add(number)
                rows.append((number, utc(times[0]), float(line.split()[-2]), utc(times[1]), file))
    for number, when in re.findall(r"Orbit (\d+) +(\S+ [\d:]+) UTC", open(kernel(PLAN_FILE + ".lbl"), encoding="latin-1").read().split("Descending")[0]):
        if int(number) not in known:
            rows.append((int(number), None, None, utc(when), PLAN_FILE))
    if [r[0] for r in rows] != list(range(1, len(rows) + 1)):
        raise SystemExit("NASA's lists do not have every pass: stop.")
    return rows


# ---- the path

class Stretch(cassini.Stretch):
    def __init__(self, start, end, origin, label, center):
        super().__init__(JUNO, start, end, "JPL Horizons", origin, center, lambda t: samples(self).at(t))
        self.label = label


@functools.lru_cache(maxsize=None)
def samples(stretch):
    return cassini.Mosaic([got(coarse(stretch)), *map(got, dense(stretch))])


@functools.lru_cache
def stretches():
    starts = [s for s, *_ in solutions()] + [seconds(END)]
    windows = [(EARTH, starts[0], starts[0] + EARTH_DAYS * DAY)] + [(c, seconds(a), seconds(b)) for c, a, b in WINDOWS]
    out = []
    for (_, origin, label), a, b in zip(solutions(), starts, starts[1:]):
        cuts = sorted({a, b} | {t for _, *ends in windows for t in ends if a < t < b})
        for s, e in zip(cuts, cuts[1:]):
            out.append(Stretch(s, e, origin, label, next((c for c, ws, we in windows if ws <= s and e <= we), SUN)))
    return out


@functools.lru_cache
def path():
    """The stretches, joined, and what was corrected. A Sun-centered one bends to a planet-centered one, and an earlier solution to the later one; but the forecast
    bends to the tracking, and the plan to the forecast, which is newer."""
    parts, found = stretches(), []
    for a, b in zip(parts, parts[1:]):
        t = a.end
        if (a.center == SUN) != (b.center == SUN):
            bent, kept = (a, b) if a.center == SUN else (b, a)
        else:
            bent, kept = (b, a) if b.label == PREDICTED else (a, b)
        km = (kept.from_sun(t) - bent.from_sun(t))[0]
        size = float(np.linalg.norm(km))
        if size < 1e-3:
            continue
        if size > MAX_SOLID_KM:
            raise SystemExit(f"{text_of(t)}: {bent.origin} would have to move {size:,.1f} km: stop.")
        fade = min((ARC_DAYS if bent.center == JUPITER else EASE_DAYS) * DAY, (bent.end - bent.start) / 2)
        bent.offsets.append((t, 1 if bent is b else -1, fade, km))
        found.append(dict(craft=JUNO, jdTdb=jd_of(t), date=text_of(t), label=bent.label, onto=kept.label, km=size, days=fade / DAY, after=bent is b,
                          file=bent.origin, ontoFile=kept.origin, ontoCenter=kept.center))
    return parts, found


def from_jupiter(t):
    """Juno from Jupiter, joined, for any times of its stay there."""
    t = np.atleast_1d(np.asarray(t, float))
    out = np.full((len(t), 3), np.nan)
    for s in path()[0]:
        take = (t >= s.start) & (t <= s.end)
        if s.center == JUPITER and take.any():
            out[take] = s.at(t[take])
    return out


@functools.lru_cache
def stay():
    """Every 10 minutes at Jupiter: the times and Juno's place."""
    t = np.append(np.arange(seconds(AT_JUPITER), seconds(END), 600.0), seconds(END))
    return t, from_jupiter(t)


def apart(body, t):
    return np.linalg.norm(from_jupiter(t) - moon(body).at(t), axis=1)


@functools.lru_cache(maxsize=None)
def passes(body):
    t, craft = stay()
    return galileo.runs(t, np.linalg.norm(craft - got(moon_series(body)).at(t), axis=1) < MOON_KM)


@functools.lru_cache(maxsize=None)
def low(body):
    """When Juno is within 2,000 km of a big moon's ground, to the second."""
    out = []
    for a, b in passes(body) if body not in (AMALTHEA, THEBE) else []:
        if apart(body, np.arange(a, b + 1, 600.0)).min() < 60_000:
            t = np.arange(a, b, 1.0)
            out += galileo.runs(t, apart(body, t) < galileo.radii(body)[0] + LOW_KM)
    return out


def callisto():
    """The least distance from Callisto, in km, by the 10-minute samples. Stops if it needs a track too."""
    t, craft = stay()
    least = float(np.linalg.norm(craft - got(moon_series(CALLISTO)).at(t), axis=1).min())
    if least < 1.1 * MOON_KM:
        raise SystemExit(f"Juno comes within {least:,.0f} km of Callisto: give it a track.")
    return least


def moon_spans(body):
    out = []
    for a, b in passes(body):
        a, b = a - MOON_DAYS * DAY, b + MOON_DAYS * DAY
        if out and a <= out[-1][1]:
            out[-1] = (out[-1][0], b)
        else:
            out.append((a, b))
    return out


def moon_shifts():
    """How far the navigation team's moons are from JPL's usual ones during the passes: {moon: (least, most)} in km."""
    out = {}
    for body in MOONS:
        t = np.concatenate([np.arange(a, b, 3600.0) for a, b in moon_spans(body)])
        km = np.linalg.norm(moon(body).at(t) - got(moon_series(body)).at(t), axis=1)
        out[body] = float(km.min()), float(km.max())
    return out


def limit_parts(s):
    if s.center != JUPITER:
        return [(s.start, s.end, FIT_CRUISE_KM if s.center == SUN else FIT_LOW_KM)]
    return galileo.cut(s.start, s.end, [(a, b, FIT_LOW_KM) for body in MOONS for a, b in low(body)], FIT_NEAR_KM)


# ---- the checks

def check_passes(position):
    """Every pass of Jupiter against NASA's lists: [(number, list, time, km from the center, seconds off, km off at the farthest point before it)]."""
    out = []
    distance = lambda t: np.linalg.norm(position(t), axis=1)
    for number, far, height, near, file in nasas_passes():
        when, km = base.closest(distance, near)
        off = None
        if far is not None:
            farthest = base.closest(lambda t: -distance(t), far)[0]
            off = galileo.above(JUPITER, farthest, position(farthest)[0])[0] - height
        out.append((number, file, when, km, when - near, off))
    for file in (PASSES, FORECAST_PASSES, PLAN_FILE):
        rows = [r for r in out if r[1] == file]
        late, wide = max(abs(r[4]) for r in rows), max((abs(r[5]) for r in rows if r[5] is not None), default=0)
        print(f"  passes {rows[0][0]} to {rows[-1][0]} against {file}: at most {late:.2f} s off" + (f", and {wide:.2f} km at the farthest point before them" if wide else ""))
        if file == PASSES and (late > MAX_PASS_SECONDS or wide > MAX_PASS_KM):
            raise SystemExit("Over the limit: stop.")
    return out


def closest(position, body, around):
    """The least distance from the body's center: time, km, and for all but little Thebe the height above its shape, and the latitude."""
    if body != THEBE:
        return galileo.closest(position, body, around)
    return (*base.closest(lambda t: np.linalg.norm(position(t), axis=1), around), None, None)


def joined(body, around):
    """Juno from a body's center as the path here has it, joined."""
    if body == EARTH:
        return next(s for s in path()[0] if s.start <= around <= s.end).at
    return from_jupiter if body == JUPITER else lambda t: from_jupiter(t) - moon(body).at(t)


def from_horizons(body, around):
    """Juno from a body's center, straight from Horizons, every 10 seconds for an hour and a half."""
    first = round(around) - 2700
    return cassini.Samples(cassini.horizons(JUNO, body, first, first + 5400, 540, False)[0]).at


def approaches(position_of):
    out = []
    for body, around, figures in EVENTS:
        when, km, height, latitude = closest(position_of(body, utc(around)), body, utc(around))
        print(f"{NAMES[body]}: {km:,.1f} km from the center{f', {height:,.1f} km up over {latitude:.1f} degrees' if height else ''}, at {utc_text(when, 1)}")
        for figure, radius, where in figures:
            ours, theirs, off = galileo.compared(km, height, figure, radius)
            print(f"    {ours:,.1f} km {'up' if radius == '' else 'from the center'}; published {theirs:,.1f}, {off:+.2f}% ({where})")
        out.append((body, when, km, height, latitude, figures))
    return out


# ---- the commands

def ask():
    """What Horizons says about the parts of its path today. Stops if that is not what this tool was written for."""
    url = base.API + "?" + urllib.parse.urlencode(dict(format="text", COMMAND=f"'{JUNO}'", OBJ_DATA="YES", MAKE_EPHEM="NO"))
    text = urllib.request.urlopen(urllib.request.Request(url, headers=base.AGENT), timeout=300).read().decode()
    time.sleep(1)
    with open(cached("notes.txt"), "w", encoding="utf-8") as f:
        f.write(text)
    plain = re.sub(r"\s+", " ", text)
    if f"Revised: {NOTES_REVISED}" not in plain or any(n not in plain for n in (*NOTES, PREDICTION_NOTE)):
        raise SystemExit("JPL Horizons' notes on Juno have changed: there may be new tracking. Read what this file says about that at its top.\n"
                         + text[text.find("SPACECRAFT TRAJECTORY"):])
    print(f"Horizons' notes on Juno, revised {NOTES_REVISED}: " + "; ".join(NOTES))


def labels_sha():
    return hashlib.sha256(b"".join(open(kernel(label_of(s)), "rb").read() for s in SOLUTIONS)).hexdigest()


def fetch():
    for folder in (KERNELS, HORIZONS, cassini.KERNELS):
        os.makedirs(folder, exist_ok=True)
    ask()
    for file, sha in FILES.items():
        pioneer.download(SPK + file, kernel(file), sha)
    for file in GENERIC:
        folder, sha, _ = cassini.DOWNLOADS[file]
        pioneer.download(folder + file, os.path.join(cassini.KERNELS, file), sha)
    for solution in SOLUTIONS:
        if not os.path.exists(kernel(label_of(solution))):
            with urllib.request.urlopen(urllib.request.Request(SPK + label_of(solution), headers=base.AGENT), timeout=300) as r:
                content = r.read()
            with open(kernel(label_of(solution)), "wb") as f:
                f.write(content)
            time.sleep(1)
    if labels_sha() != LABELS_SHA:
        raise SystemExit("The labels of the solutions are not those this tool was written for. Read them again.")
    print(f"{len(SOLUTIONS)} labels of solutions", flush=True)
    for body in [*MOONS, CALLISTO]:
        cassini.fetch_series(*moon_series(body))
    count, worst = 0, (0.0, 0.0)
    for s in stretches():
        cassini.fetch_series(*coarse(s))
        for wanted in dense(s):
            series = cassini.fetch_series(*wanted)
            count += 1
            if len(series.t) > 10:
                t, error = series.speed_error()
                worst = max(worst, (float(error.max()), float(t[error.argmax()])))
    for body in MOONS:
        for wanted in pass_series(body):
            for one in wanted:
                cassini.fetch_series(*one)
    print(f"Horizons' series are complete: {count} of them every {DENSE_STEP} seconds. They miss Horizons' own speed by at most {1e6 * worst[0]:.1f} mm/s, on {text_of(worst[1])}")
    if worst[0] > MAX_SPEED_ERROR:
        raise SystemExit("They are too far apart: stop.")


def build():
    parts, corrections = path()
    print("Juno, before the path is stored:")
    rows = check_passes(from_jupiter)
    near = approaches(joined)
    for body, (least, most) in moon_shifts().items():
        print(f"{NAMES[body]}, as the navigation team had it, is {least:.2f} to {most:.2f} km from JPL's usual one")
    print(f"Never nearer to Callisto than {callisto():,.0f} km")
    pieces, errors = [], {}
    for s in parts:
        for a, b, limit in limit_parts(s):
            fitted, worst = fit(s.at, a, b, limit, shortest=2)
            pieces += [(p, q, s.center, s.label, c) for p, q, c in fitted]
            count, most = errors.get((s.label, s.center, limit), (0, 0.0))
            errors[s.label, s.center, limit] = count + len(fitted), max(most, worst)
    for (label, center, limit), (count, most) in errors.items():
        print(f"Juno, {LABELS[label]}, from {NAMES[center]}, limit {limit} km: {count} pieces, max error {most:.3f} km")
    tracks = [(JUNO, pieces)]
    for body in MOONS:
        stored, most = [], 0.0
        for a, b in moon_spans(body):
            for p, q, limit in galileo.cut(a, b, [(*z, FIT_LOW_KM) for z in low(body)], FIT_NEAR_KM):
                fitted, worst = fit(moon(body).at, p, q, limit, shortest=2)
                stored += [(s, e, JUPITER, CALCULATED, c) for s, e, c in fitted]
                most = max(most, worst)
        print(f"{NAMES[body]:9} {len(passes(body)):4} passes, {len(low(body)):2} within {LOW_KM:,} km, {len(moon_spans(body)):4} spans, {len(stored):5} pieces, max error {most:.2f} km")
        tracks.append((body, stored))
    print("Corrections:")
    for c in corrections:
        print(f"  {c['date']}  {c['file']} moved {c['km']:,.2f} km onto {c['ontoFile']}, from {NAMES[c['ontoCenter']]}, over {c['days']:.1f} days {'after' if c['after'] else 'before'}")
    content = pack(tracks)
    print("Bytes per track: " + ", ".join(f"{'Juno' if body == JUNO else NAMES[body]} {8 + 292 * len(p):,}" for body, p in tracks))
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    if OUT:
        os.makedirs(OUT, exist_ok=True)
    with open(PATHS, "wb") as f:
        f.write(content)
    write_credits(parts, corrections, rows, near)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def write_credits(parts, corrections, rows, near):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        content = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in content:
            raise SystemExit(f"JUNO-CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = content[content.index(EVENT_HEADING):]
    named = sorted({open(cached(f), encoding="utf-8").read() for f in os.listdir(HORIZONS) if f.endswith(".source.txt")})
    plain = lambda t, digits=0: utc_text(t, digits)[:-1].replace("T", " ")
    listed, forecast, planned = ([r for r in rows if r[1] == f] for f in (PASSES, FORECAST_PASSES, PLAN_FILE))
    worst = lambda some, k: max(abs(r[k]) for r in some)
    inner = [c for c in corrections if c["days"] == ARC_DAYS and c["label"] == TRACKED]
    biggest = max(inner, key=lambda c: c["km"])
    when, theirs = next((when, height) for body, when, _, height, *_ in near if body == GANYMEDE)
    usual = closest(lambda t: from_jupiter(t) - got(moon_series(GANYMEDE)).at(t), GANYMEDE, when)[2]
    last, forecast_day = label_of(SOLUTIONS[-1]), made(FORECAST_FILE + ".lbl")
    run = re.search(r"/reconstruction/(RECON_OD\d+)", open(kernel(last), encoding="utf-8").read()).group(1)
    solid_to, onto_tracking = datetime.date.fromisoformat(TRACKING_END[:10]), next(c for c in corrections if c["file"] == FORECAST)
    lines = ["# Path of Juno: sources and credits", "",
             "`juno.paths` is made by `tools/missions/build_juno_paths.py`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "",
             "Credit: NASA/JPL-Caltech. The path, Jupiter's moons and the planets are from JPL Horizons; the lists of passes and the notes on each solution are from NASA's",
             "Navigation and Ancillary Information Facility (NAIF).", "",
             f"**Solid from launch to {plain(seconds(TRACKING_END))} UTC, the end of the tracking that JPL had used on {ASKED}. After that it is dashed: JPL's forecast of {in_words(forecast_day)}, then its plan.**", "",
             "Juno still flies. Each new version of the app can carry the solid part further.", "",
             "## Sources", "", "| From | Label | Part of JPL Horizons' path | From the center of |", "|---|---|---|---|"]
    shown = lambda s: ("solutions of the navigation team, one after the other" if s.label == TRACKED else f"`juno_pred_orbit`, JPL's {FORECAST}" if s.origin == FORECAST
                       else f"`{PLAN_FILE[:-4]}`, JPL's {PLAN}")
    lines += [f"| {text_of(s.start)} | {LABELS[s.label]} | {shown(s)} | {NAMES[s.center]} |" for k, s in enumerate(parts)
              if k == 0 or (shown(s), s.center) != (shown(parts[k - 1]), parts[k - 1].center)]
    lines += ["", f"The path starts at {plain(parts[0].start)} UTC, where JPL's does: seven minutes before Juno left the rocket's upper stage. It ends at {plain(parts[-1].end)} UTC, where",
              "JPL's plan does.", "",
              "## What JPL's notes say", "",
              f"- Horizons' notes on Juno (https://ssd.jpl.nasa.gov/horizons/, -61, revised {NOTES_REVISED}, asked on {ASKED}) list three parts, with start and stop:", ""]
    lines += [f"  - `{n}`" for n in NOTES]
    lines += ["", f"- The same notes say: \"{PREDICTION_NOTE}\" That does not fit their own list, where the files called \"rec\" run to {in_words(solid_to, False)}. The",
              f"  label of the last of these, `{last}`, says that it was made on {in_words(made(last))}, in the navigation team's folder \"reconstruction\", as",
              f"  `{run}`. {in_words(forecast_day, False)} is the day the forecast was made. So the label is followed here, and the path is solid to {in_words(solid_to, False)}.",
              f"- All {len(SOLUTIONS)} files before the forecast are from that folder, \"reconstruction\". NAIF calls them \"reconstructed\" and, at Jupiter, made for one orbit at a time, after it was",
              f"  flown ({SPK}aareadme.txt). Their labels do not say what they were fitted to. The first 7.7 hours of the path are from a solution of August 9,",
              "  2011, which is part of the first of these files.",
              f"- The forecast, `{FORECAST_FILE}`, was made on {in_words(forecast_day)}. So it does not rest on the tracking after that day: only its start is",
              f"  moved here, by {onto_tracking['km']:.2f} km, onto the end of the tracked part. The plan is the \"Juno extended mission trajectory\" of {made(PLAN_FILE + '.lbl'):%B %Y}, by its label.", "",
              "## Every pass of Jupiter", "", "The path, before it is stored as polynomials, against NASA's own times for the closest point of every orbit:", "",
              "| Passes | NASA's list | Time off, at most | Height of the farthest point before, off at most |", "|---|---|---|---|",
              f"| {listed[0][0]} to {listed[-1][0]} | `{PASSES}`, {LISTS_OF[PASSES]} | {worst(listed, 4):.1f} s | {worst(listed, 5):.2f} km |",
              f"| {forecast[0][0]} to {forecast[-1][0]} | `{FORECAST_PASSES}`, {LISTS_OF[FORECAST_PASSES]} | {worst(forecast, 4):.1f} s | {worst(forecast, 5):.2f} km |",
              f"| {planned[0][0]} to {planned[-1][0]} | label of `{PLAN_FILE}` | {worst(planned, 4):.1f} s | |", "",
              "NASA's times are to the second. It writes its lists anew after every pass, so these are the hashes of the copies used. All are from", SPK + " :", ""]
    lines += [f"- `{file}` `{sha}`" for file, sha in FILES.items()]
    lines += [f"- the {len(SOLUTIONS)} labels of the solutions, one after the other `{LABELS_SHA}`", "",
              "## Corrections", "",
              "Where one solution ends and the next begins, they do not quite meet. The end of the earlier one is moved onto the later one. Where the center changes, the",
              "Sun-centered piece is moved to meet the other one, using the planets the app uses. The forecast is moved onto the tracking, and the plan onto the forecast,",
              "which is newer. Each move fades to nothing over the days given.", "", "| Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|"]
    for c in corrections:
        if c not in inner:
            onto = c["ontoFile"] + (f", from {NAMES[c['ontoCenter']]}" if c["ontoCenter"] != SUN else "")
            lines.append(f"| {c['date']} | {c['file']} | {onto} | {c['km']:,.2f} km | {c['days']:.1f} days {'after' if c['after'] else 'before'} |")
    lines += ["", f"At Jupiter the solutions meet {len(inner)} times, each time far from the planet. The steps there are {min(c['km'] for c in inner):.2f} to {biggest['km']:.1f} km (the largest on",
              f"{biggest['date'][:10]}), and each is eased over the last day before it. `juno-reference.json` lists them.", "",
              f"Storing the path as polynomials moves it by up to {FIT_CRUISE_KM:.0f} km in cruise, {FIT_NEAR_KM:.0f} km at Jupiter, and {FIT_LOW_KM} km near Earth and within {LOW_KM:,} km of a big moon.", "",
              "## Closest approaches", "", "By the path here, joined. Heights are above the shapes the app has (AstroCore, from the IAU's report of 2015): for Jupiter the level where the",
              "pressure is 1 bar.", "", "| Body | Time, UTC | Path | Over latitude | Published | Difference | Where |", "|---|---|---|---|---|---|---|"]
    for body, when, km, height, latitude, figures in near:
        place = "" if latitude is None else f"{latitude:.1f}°"
        for figure, radius, where in figures:
            ours, _, off = galileo.compared(km, height, figure, radius)
            mark = "**" if abs(off) > 100 * CHECK_PUBLISHED else ""
            lines.append(f"| {NAMES[body]} | {plain(when, 1)} | {ours:,.1f} km {'up' if radius == '' else 'from the center'} | {place} | {figure:,} km | {mark}{off:+.2f}%{mark} | {where} |")
    lines += ["", "## Moons", "",
              "From JPL Horizons, every hour (Amalthea and Thebe every half hour), for every pass of Juno within " + f"{MOON_KM:,} km, and a day to each side, over which the app glides",
              "between them and its own orbit of the moon.", "",
              "The moons are where the navigation team had them when it worked out Juno's path, so that the distance of a pass is the measured one. Asked for Juno from a moon, Horizons takes",
              "the moon from the team's own files. Asked for the moon itself, it has JPL's usual one, a little way off. With that one Juno would pass Ganymede at " + f"{usual:,.0f} km and not {theirs:,.0f} km.", "",
              "| Moon | From JPL's usual one, during the passes |", "|---|---|"]
    lines += [f"| {NAMES[body]} | {f'{least:.1f} to {most:.1f} km' if most >= 0.05 else 'under 0.1 km'} |" for body, (least, most) in moon_shifts().items()]
    lines += ["", "Juno never comes nearer to Callisto than about " + f"{round(callisto(), -4):,.0f} km.", "", "Horizons named these sources:", ""]
    lines += [f"- {s}" for s in named]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


def reference():
    rng, rows, moons, events, groups = random.Random(SEED), [], [], [], {}
    parts, corrections = path()
    for s in parts:
        groups.setdefault((s.label, s.center), []).append(s)
    for (label, center), some in groups.items():
        # 20 dates for each, and one more in every stretch
        drawn = rng.choices(some, [s.end - s.start for s in some], k=RANDOM_DATES) + some
        dates = sorted(((float(round(rng.uniform(s.start + 60, s.end - 60))), k) for k, s in enumerate(drawn)))
        for first in range(0, len(dates), 40):
            chunk = dates[first:first + 40]
            km = base.horizons_at(JUNO, center, np.array([t for t, _ in chunk]))
            rows += [dict(id=JUNO, center=center, label=LABELS[label], source=drawn[k].origin, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2], movedKm=round(drawn[k].moved(t), 4))
                     for (t, k), p in zip(chunk, km.tolist())]
        print(f"{LABELS[label]}, from {NAMES[center]}: {len(dates)} dates", flush=True)
    for body in MOONS:
        spans = moon_spans(body)
        times = sorted(float(round(rng.uniform(a + 60, b - 60))) for a, b in rng.choices(spans, [b - a for a, b in spans], k=RANDOM_DATES))
        km = base.horizons_at(JUNO, JUPITER, np.array(times)) - base.horizons_at(JUNO, body, np.array(times))
        moons += [dict(id=body, center=JUPITER, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in zip(times, km.tolist())]
        print(f"{NAMES[body]}: {RANDOM_DATES} dates", flush=True)
    for body, when, km, height, latitude, figures in approaches(from_horizons):
        events.append(dict(craft=JUNO, body=body, name=NAMES[body], utc=utc_text(when, 1), jdTdb=jd_of(when), centerKm=round(km, 2), heightKm=height and round(height, 2),
                           latitudeDeg=latitude and round(latitude, 2), published=[dict(km=k, aboveRadiusKm=r if r != "" else None, isHeight=r is not None, where=w) for k, r, w in figures]))
    doc = dict(source="JPL Horizons API and NASA/NAIF's lists of Juno's passes; geometric, J2000 ecliptic, km, TDB; written by tools/missions/build_juno_paths.py",
               fetchedUtc=datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows: Horizons asked again, before any correction; movedKm: how far the corrections move the path at that time. moons: as the navigation team had them, Juno from Jupiter less Juno from the moon. passes: NASA's own times (UTC) of every pass of Jupiter, "
                     "and of the farthest point before it with its height above the 1-bar level. events: the closest approaches to the body's center, from Horizons; heightKm is "
                     "above AstroCore's shape of the body.",
               trackingEndUtc=utc_text(seconds(TRACKING_END), 3), endUtc=utc_text(seconds(END), 3), corrections=corrections, events=events,
               passes=[dict(number=n, utc=utc_text(near), jdTdb=jd_of(near), farthestUtc=far and utc_text(far), farthestJdTdb=far and jd_of(far), farthestHeightKm=height, file=file)
                       for n, far, height, near, file in nasas_passes()], rows=rows, moons=moons)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(rows)} dates, {len(moons)} of moons, {len(events)} closest approaches, {len(doc['passes'])} passes")


def check():
    tracks, doc, failed = read_paths(PATHS), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    size = os.path.getsize(PATHS)
    judge(size <= MAX_BYTES, f"file size {size:,} bytes, limit {MAX_BYTES:,}")
    judge(list(tracks) == [JUNO, *MOONS], f"{len(tracks)} tracks")
    track, app = tracks[JUNO], base.app_planets()
    judge(all(p[1] == q[0] for p, q in zip(track, track[1:])) and (track[0][0], track[-1][1]) == (jd_of(solutions()[0][0]), jd_of(seconds(END))),
          f"Juno: {len(track)} pieces, no gaps, {text_of(solutions()[0][0])} to {text_of(seconds(END))}")
    starts = [(p[0], p[3]) for k, p in enumerate(track) if k == 0 or p[3] != track[k - 1][3]]
    judge(starts == [(track[0][0], TRACKED), (jd_of(seconds(TRACKING_END)), PREDICTED)], ", ".join(f"{LABELS[l]} from {text_of(t_of(jd))}" for jd, l in starts))
    judge(all(p[2] == JUPITER for p in track if p[0] >= jd_of(seconds(AT_JUPITER))), "from Jupiter's center from the arrival on")
    step = max((float(np.linalg.norm(piece_at(q, q[0]) + app(q[2], q[0]) - piece_at(p, p[1]) - app(p[2], p[1]))), p[1]) for p, q in zip(track, track[1:]))
    judge(step[0] < CHECK_JOINT_KM, f"largest step between pieces, with the app's planets, {step[0]:.3f} km on {text_of(t_of(step[1]))}")
    for other in sorted(f for f in os.listdir(base.OUT) if f.endswith(".paths") and f != os.path.basename(PATHS)):      # a moon may have a track in several files, on other dates
        theirs = read_paths(os.path.join(base.OUT, other))
        both = [b for b in tracks if b in theirs]
        judge(all(q[1] < tracks[b][0][0] or tracks[b][-1][1] < q[0] for b in both for q in theirs[b]), f"no overlap with the {len(both)} moons of {other}")
    edges = np.array([p[0] for p in track])

    def stored(t):
        return np.array([piece_at(track[max(0, int(np.searchsorted(edges, jd_of(s), "right")) - 1)], jd_of(s)) for s in np.atleast_1d(t)])
    listed = [r for r in check_passes(stored) if r[1] == PASSES]
    judge(len(listed) == 89, f"all {len(listed)} passes in {PASSES} within {MAX_PASS_SECONDS} s and {MAX_PASS_KM} km")
    groups = {}
    for r in doc["rows"]:
        piece = next(p for p in track if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
        error, limit = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]])), {SUN: FIT_CRUISE_KM, JUPITER: FIT_NEAR_KM}.get(r["center"], FIT_LOW_KM)
        groups.setdefault((r["label"], f"from {NAMES[r['center']]}"), []).append((error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * limit))
    for key, errors in groups.items():
        kept = [e for e, moved, _ in errors if moved < 0.01]
        judge(all(ok for *_, ok in errors), f"{', '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.2f} km from the source"
                                            + (f"; {max(kept):,.2f} km in the {len(kept)} where no correction reaches" if kept else ""))
    worst = {}
    for r in doc["moons"]:
        error = float(np.linalg.norm(evaluate(tracks[r["id"]], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]]))
        worst[r["id"]] = max(worst.get(r["id"], 0), error)
    judge(all(e <= 1.5 * FIT_NEAR_KM for e in worst.values()), "from Horizons at most: " + ", ".join(f"{NAMES[b]} {e:.2f} km" for b, e in worst.items()))
    for e in doc["events"]:
        body = e["body"]
        position = lambda times: stored(times) - (np.array([evaluate(tracks[body], jd_of(t))[0] for t in times]) if body in MOONS else 0)
        when, km, height, _ = closest(position, body, t_of(e["jdTdb"]))
        judge(abs(km / e["centerKm"] - 1) < 0.001 and abs(when - t_of(e["jdTdb"])) < 2, f"{e['name']}: {km:,.2f} km from the center{f', {height:,.2f} km up' if height else ''}, at "
              f"{utc_text(when, 1)}; the source {e['centerKm']:,.2f} km at {e['utc']}")
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=fetch, build=build, reference=reference, check=check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]]()
