"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/galileo.paths: Galileo from launch to its end in Jupiter, its probe to its last data, Jupiter's
moons during the passes, and the asteroids Gaspra and Ida.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_galileo_paths.py fetch|build|reference|check

With the environment variable GALILEO_OUT set to a folder, the three files it writes go there, to try something out.

fetch      downloads NASA's path files and the probe's tables, and the positions JPL Horizons has, into tools/missions/.cache/ (files there are kept)
build      checks the passes and the probe's fall, joins the pieces, fits them, and writes galileo.paths and the top of GALILEO-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references and with the app's own planets

The file format is described in build_paths.py. Its parts and those of build_cassini_paths.py and build_pioneer_paths.py are used here. All times inside
are seconds past J2000 TDB. Heights are above the shapes that AstroCore has, as in the app; for Jupiter that is the level where the pressure is 1 bar.
"""
import functools, json, os, random, re, sys

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_paths as base
import build_pioneer_paths as pioneer
from build_paths import (CALCULATED, DAY, EARTH, EVENT_HEADING, NAIF, PREDICTED, SUN, TRACKED, evaluate, fit, jd_of, pack, piece_at, read_paths, seconds,
                         t_of, text_of)

KERNELS, HORIZONS = os.path.join(base.CACHE, "galileo-kernels"), os.path.join(base.CACHE, "galileo-horizons")
OUT = os.environ.get("GALILEO_OUT")
PATHS, CREDITS = os.path.join(OUT or base.OUT, "galileo.paths"), os.path.join(OUT or base.OUT, "GALILEO-CREDITS.md")
REFERENCE = os.path.join(OUT or os.path.dirname(base.REFERENCE), "galileo-reference.json")
utc, utc_text = cassini.utc, cassini.utc_text

GALILEO, PROBE = -77, -344
VENUS, JUPITER, IO, EUROPA, GANYMEDE, CALLISTO, AMALTHEA, GASPRA, IDA = 299, 599, 501, 502, 503, 504, 505, 20000951, 20000243
CRAFT = {GALILEO: "Galileo", PROBE: "Galileo probe"}
LABELS = base.LABELS
NAMES = base.NAMES | {VENUS: "Venus", GASPRA: "Gaspra", IDA: "Ida"}

SPK = NAIF + "GLL/kernels/spk/"
PDS = "https://atmos.nmsu.edu/PDS/data/gp_0001/data/"
CRUISE, TOUR, NEWEST, LAST, COAST = "s970311a.bsp", "s980326a.bsp", "gll_951120_021126_raj2021.bsp", "s030916a.bsp", "s960730a.bsp"
FALL, ENTRY_TABLE, DESCENT_TABLE, WIND = "probetrj.tab", "upperatm.tab", "descent.tab", "wind.tab"
SENSORS = "probe tables"                     # the fall: the place from the first and the last, the height from the other two
FILES = {                                    # where, SHA-256, and what its own notes say (None for labels)
    CRUISE: (SPK, "61b3f580258208dd9774b013fec5fdc6da2cefe6d1416ed5e15a220bea8d1367",
             'Navigation team, 1997-03-11: "This file is a reconstruction of the Galileo interplanetary mission only". Every one of its 29 parts is called '
             '"Reconstruction", with the dates of the tracking behind it ("Based on OD observations from ... to ...", Doppler and pictures).'),
    CRUISE + ".lbl": (SPK, "cf6d2a7c9685e707a95f07b229c49015b22e3eea2e31bca66d7e96705b6d2c30", None),
    TOUR: (SPK, "b4eec42c21557be440b313ea146e6ea3dc00ad7a65b7a7c197a458c0c9c8920f",
           'Navigation team, 1998-03-26: "a compilation of reconstructed trajectory segments". The part used is "Reconstruction, Initial orbiter trajectory, '
           'OD126", "the same solution that the final probe reconstruction" has.'),
    TOUR + ".lbl": (SPK, "b493c2edc66061cd442d16a4123e1c8ac2e196617e848d31a46227a04a215593", None),
    NEWEST: (SPK, "96a6cb71efe84b2869e45adb75707413b9712b6e4ce86783431581d9c19d5579",
             '"This file contains reconstructed Galileo trajectory determined by Robert A. Jacobson, Solar System Dynamics group, in 2021" (JPL memorandum '
             '392R-21-002, "The Reconstruction of the Galileo Tour"). With DE440 and the moons of JUP365, so it goes with the planets and moons as known now. It '
             "does not name the data it was fitted to."),
    NEWEST + ".lbl": (SPK, "baa643a447d0aaf8c73d233522e4d0bf50f6ae4f9d046730efbf91974642d737", None),
    LAST: (SPK, "7be3579c1535e7eb76335cdd57e424ab291d5a7aa26b11e5d05da3bd878fd8c5",
           'Navigation team, 2003-09-16. To 2003-09-13 13:58:55.818 UTC "Reconstruction for beginning of orbit 35", OD333. After that "Predict reference trajectory '
           'T-030916 to Jupiter impact".'),
    LAST + ".lbl": (SPK, "228b8dd9bbea6c82545d589c16f74874edf4481b8b2cc79cab4fb1e4d7729c80", None),
    COAST: (SPK, "1ec42df2a16dc1c51ed369a570a969f1f7b06a95c2ed0e36132f44ea7e64f633",
            'Navigation team, 1996-08-05: "the final reconstruction for the probe exo-atmospheric trajectory (probe release to probe entry)", from solution OD126, '
            '"which includes the probe entry time as determined by the Probe Engineering Team as an observational data point".'),
    COAST + ".lbl": (SPK, "6ae8893f9d41ff15c38a2fd35e25e4bf90795e42cdd263cfe857620f4ac15214", None),
    FALL: (PDS + "dwe/", "624837bae8eebc3973d26982ba3b3f95b92237b31af21a3f20f8a345741649c8",
           'Doppler Wind Experiment: "trajectory data for the Galileo Probe during its descent into Jupiter\'s atmosphere", every second, in "Jupiter-centered EME50" '
           '(the equator of 1950); "OD126 with 53 sec late parachute". It is a calculation, by the program ATMINT (1996-11-08), from the tracked entry and '
           'a model of the air made before the flight ("Jovian atmosphere model Orton III nominal"). Used for the place over Jupiter, not for the height.'),
    "probetrj.lbl": (PDS + "dwe/", "1ad7cfd5856efe93697c14a4ae6de1fa29b28f51d704bc758dd204561b1afc5e", None),
    ENTRY_TABLE: (PDS + "asi/", "26841499aef14990d9a38a212fd9fe7ef1e3572cece4204e47d5496e506ae7de",
                  "Atmospheric Structure Instrument, the entry: height, speed and place every 0.6 seconds, by the probe's accelerometers. Used for the height."),
    "upperatm.lbl": (PDS + "asi/", "34b102a712d956b7fc4010b2435c29d0c61aa8a880283bf45f3df32be277757a", None),
    DESCENT_TABLE: (PDS + "asi/", "85cb03e024e4c26342545abad4b19ed960400e29137bfd5bb8f8701bcdd70d79",
                    'The same instrument, under the parachute: height from pressure and temperature. "Not a list of measured points", but a profile "which fits the data". '
                    "Used for the height, and its last row is the last data."),
    "descent.lbl": (PDS + "asi/", "10b6554397c91ea215645fbd368b8db1697d953167e4526757bca58891bb4acf", None),
    WIND: (PDS + "dwe/", "0413c0eda8fd536ba324790d67e08bf8742ddc0399dec49a8b276e17f985af89",
           "Doppler Wind Experiment: the wind along the probe's latitude, every 0.7 seconds, from the shift of its radio signal (D. H. Atkinson, 1999-04-26). Used for how far it "
           "carried the probe."),
    "wind.lbl": (PDS + "dwe/", "99dc91b2e36b0354fcb65d6bd08151df826132e1f944e38392a9d4af83ebb9e1", None)}
GENERIC = [cassini.LEAPS, cassini.SHAPES]    # kept with Cassini's files, where its functions look for them
WIND_NOTES = "https://pds.nasa.gov/data/gp-j-asi-3-entry-v1.0/gp_0001/CATALOG/DWEDS.CAT"

# Galileo's path: from this time (TDB) on, this file.
SOURCES = [(None, CRUISE), ("1995-07-01", TOUR), ("1995-11-21", NEWEST), ("2002-11-26T08:00:00", LAST)]
FORECAST = "2003-09-13T14:00:00"             # TDB: where the last file goes over to its "Predict" part
END_UTC = "2003-09-21T18:57:00"              # Galileo's end in Jupiter
# Where the path is stored from a planet's center (TDB). The first days are from Earth's. Gaspra's and Ida's windows are a day to each side of the pass.
EARTH_DAYS, ASTEROID_DAYS = 3, 1
WINDOWS = [(VENUS, "1990-02-08", "1990-02-12"), (EARTH, "1990-12-06", "1990-12-11"), (EARTH, "1992-12-05", "1992-12-11")]
AT_JUPITER = SOURCES[2][0]                   # from here on both craft are stored from Jupiter's center, until the end

# The asteroids: Horizons' name, the number of the navigation team's own one in the cruise file, and the pass (UTC, distance in km) by that file's label
ASTEROIDS = {GASPRA: ("951;", 9511010, "1991-10-29T22:36:46.07", 1600.79), IDA: ("243;", 2431010, "1993-08-28T16:52:04.66", 2391.94)}
TRACK_SPAN, ASTEROID_STEP = ("1949-01-01", "2051-01-01"), 5 * DAY
MAX_SHIFT_KM, MAX_PASS_OFF = 500, 0.001      # more than this stops the build: an asteroid's shift, and the pass in the file against its own label

MINOR_FRAME_0 = "1995-12-07T22:07:30.265"    # UTC at the probe, by DWEDS.CAT: the zero of the sensor tables' clock. See sensors()
LOST_LOCK = "1995-12-07T23:06:09"            # UTC at Galileo, by the same: the published end of the signal
MAX_LAST_DATA_SECONDS = 10                   # the last row of the descent table counts, unless the published time is further off than this

# The moons have a track for every pass of Galileo within this distance, and a day to each side, over which the app glides between its own orbit and JPL's
MOON_KM = {IO: 300_000, EUROPA: 300_000, GANYMEDE: 300_000, CALLISTO: 300_000, AMALTHEA: 10_000}
MOON_STEP, MOON_SPAN, MOON_DAYS = {AMALTHEA: 1800}, ("1995-11-18", "2003-09-25"), 1

EASE_DAYS, ARC_DAYS, SHIFT_DAYS = 30, 1, 5   # a move fades over this; between two parts of the newest reconstruction; and at an asteroid
MAX_SOLID_KM = 1_000
FIT_CRUISE_KM, FIT_NEAR_KM, FIT_LOW_KM = 10.0, 1.0, 0.1
LOW_KM = 1_500                               # within this of a moon's ground the path and the moon are fitted more closely
CHECK_JOINT_KM, CHECK_PUBLISHED, MAX_BYTES = 50.0, 0.01, 2_000_000
RANDOM_DATES, SEED = 20, 20261220

# The closest approaches: body, around (UTC), and every published figure found: km, the radius it was counted from (None: the body's center; "": a height, the
# radius not said), and where it is. The navigation team's heights are above their own radii, so they are compared from the center.
NAV = "navigation team, label of {}"
NASA_PAGE, CATALOG = "https://science.nasa.gov/mission/galileo/", "mission catalog in NASA's Planetary Data System, https://pds-ppi.igpp.ucla.edu/volume/GOMW_5002/EXTRAS/CATALOG_FILES/GALILEO_MISSION_DESC_MSN.TXT"
JPL = "https://www.jpl.nasa.gov/news/"
EVENTS = [(VENUS, "1990-02-10T05:58:48", [(16_123.2, 6051.8, NAV.format(CRUISE)), (16_000, "", NASA_PAGE)]),
          (EARTH, "1990-12-08T20:34:35", [(959.95, "", NAV.format(CRUISE)), (960, "", NASA_PAGE)]),
          (GASPRA, "1991-10-29T22:36:46", [(1_600.79, None, NAV.format(CRUISE)), (1_601, None, NASA_PAGE)]),
          (EARTH, "1992-12-08T15:09:25", [(303.10, "", NAV.format(CRUISE)), (303, "", NASA_PAGE)]),
          (IDA, "1993-08-28T16:52:05", [(2_391.94, None, NAV.format(CRUISE)), (2_400, None, "https://science.nasa.gov/solar-system/asteroids/243-ida")]),
          (IO, "1995-12-07T17:45:58", [(897.33, 1821.3, NAV.format(TOUR)), (900, "", NASA_PAGE)]),
          (GANYMEDE, "1996-06-27T06:29:07", [(835.022, 2634.0, NAV.format(TOUR)), (838, "", "Kivelson et al. (1996), Nature 384, 537, https://www.nature.com/nature/journal/v384/n6609/abs/384537a0.html ; "
                                                                                                         + CATALOG)]),
          (EUROPA, "2000-01-03T17:59:43", [(351.077, 1565.0, NAV.format("s000131a.bsp")), (351, "", JPL + "galileo-findings-boost-idea-of-other-worldly-ocean/"), (360, "", CATALOG)]),
          (CALLISTO, "2001-05-25T11:23:58", [(137.90, 2403.0, NAV.format(LAST)), (138, "", JPL + "galileo-succeeds-in-its-closest-flyby-of-a-jovian-moon/")]),
          (IO, "2002-01-17T14:08:28", [(101.510, 1821.3, NAV.format(LAST)), (102, "", JPL + "galileo-millennium-mission-status-5/")]),
          (AMALTHEA, "2002-11-05T06:18:41", [(163.0, 86.2, NAV.format(LAST) + " (give or take 11.7 km)"), (160, "", JPL + "featherweight-jupiter-moon-is-likely-a-jumble-of-pieces/"),
                                             (914, "", CATALOG)])]
MUST_AGREE = (GASPRA, IDA)                   # over 1% off stops the build


# ---- shapes and heights

def radii(body):
    return cassini.app_radii(NAMES[body]) if body != AMALTHEA else (83.5, 83.5)      # its mean radius, from the app's satellites.tsv


def above(body, t, km):
    """Height above the body's shape in AstroCore, and the planetocentric latitude and west longitude there. km is from its center, J2000 ecliptic."""
    utc(END_UTC)                                 # makes sure that SPICE has the rotations
    fixed = sp.pxform("ECLIPJ2000", f"IAU_{NAMES[body].upper()}", float(t)) @ km
    equator, pole = radii(body)
    _, longitude, latitude = sp.reclat(fixed)
    return float(sp.recgeo(fixed, equator, (equator - pole) / equator)[2]), float(np.degrees(latitude)), float(np.degrees(-longitude)) % 360


# ---- the sources

def kernel(file):
    return os.path.join(KERNELS, file)


def cached(name):
    """Where Cassini's functions keep a series: a full path takes the place of their own folder."""
    return os.path.join(HORIZONS, name)


def moon_series(body):
    step = MOON_STEP.get(body, 3600)
    return cached(f"moon-{body}"), body, JUPITER, seconds(MOON_SPAN[0]), seconds(MOON_SPAN[1]), step, False


def asteroid_series(body):
    """A few steps past both ends, so that the interpolation is as good there."""
    a, b = map(seconds, TRACK_SPAN)
    steps = np.ceil((b - a) / ASTEROID_STEP) + 12
    return cached(f"asteroid-{body}"), ASTEROIDS[body][0], SUN, a - 6 * ASTEROID_STEP, a + (steps - 6) * ASTEROID_STEP, ASTEROID_STEP, False


def got(wanted):
    return cassini.series(wanted[0], wanted[-1])


def moon(body):
    return got(moon_series(body))


@functools.lru_cache(maxsize=None)
def solutions(file):
    """The solutions in NASA's file for Galileo, one after the other: (start, end, name). Segments with one name that meet are one solution, stored from
    another center; those of the newest reconstruction all have the same name, and each is one."""
    handle, rows = sp.dafopr(kernel(file)), []
    sp.dafbfs(handle)
    while sp.daffna():
        times, ids = sp.dafus(sp.dafgs(), 2, 6)
        if ids[0] == GALILEO:
            rows.append((times[0], times[1], sp.dafgn().strip()))
    sp.dafcls(handle)
    out = []
    for a, b, name in sorted(rows):
        if out and out[-1][2] == name and file != NEWEST:
            out[-1] = (out[-1][0], b, name)
        else:
            out.append((a, b, name))
    return out


def solution_name(file, name):
    """What to call it in the lists: the solution's number, as in the file's label."""
    found = re.search(r"od-?(\d+a?)", name, re.I)
    return f"OD{found.group(1).upper()}" if found else "injection to Venus" if "longarc" in name else "2021"


@functools.lru_cache(maxsize=None)
def own_asteroid(body):
    """The span of the cruise file that counts from its own asteroid, and how far that asteroid is from the one the solution was made with, at each end.
    The file holds a slightly older version of the asteroid than the solutions: where the center changes to it and back, Galileo's place from the Sun jumps by
    73 to 117 km. The jumps at both ends are nearly the same, so in between they are drawn straight."""
    cassini.load(kernel(CRUISE))
    handle, spans = sp.dafopr(kernel(CRUISE)), []
    sp.dafbfs(handle)
    while sp.daffna():
        times, ids = sp.dafus(sp.dafgs(), 2, 6)
        if ids[0] == GALILEO and ids[1] == ASTEROIDS[body][1]:
            spans += [times[0], times[1]]
    sp.dafcls(handle)
    cassini.load(kernel(CRUISE))

    def jump(t, h=0.02):
        before, after = (sp.spkgeo(GALILEO, t + d, "ECLIPJ2000", SUN)[0] for d in (-h, h))
        return after[:3] - h * after[3:] - before[:3] - h * before[3:]
    start, end = min(spans), max(spans)
    return start, end, -jump(start), jump(end)


def to_solution(body, t):
    """What to add to the file's own asteroid, and to Galileo counted from it, to have them from the Sun as in the solution."""
    start, end, first, last = own_asteroid(body)
    part = np.clip((np.asarray(t) - start) / (end - start), 0, 1)[:, None]
    return np.where(((start <= t) & (t <= end))[:, None], first + (last - first) * part, 0)


def from_file(file, center, start, end, t):
    """Galileo from NASA's file. start and end are those of the solution."""
    t = np.atleast_1d(np.asarray(t, float))
    known = {VENUS: 2} | {body: number for body, (_, number, *_) in ASTEROIDS.items()}          # the file has Venus as its system's center
    km = cassini.native(kernel(file), GALILEO, known.get(center, center), t, start, end)
    return km + sum(to_solution(body, t) for body in ASTEROIDS) if file == CRUISE and center == SUN else km


@functools.lru_cache
def fall():
    """The probe's table: seconds after the entry, its height above the 1-bar level by the table, and km from Jupiter's center, J2000 ecliptic."""
    lines = open(kernel(FALL), encoding="ascii").read().split("\n")
    rows = np.array([[float(v) for v in " ".join(lines[k:k + 6]).split()] for k in range(0, len(lines) - 5, 6)])
    return rows[:, 0], rows[:, 1], rows[:, 2:5] @ sp.pxform("B1950", "ECLIPJ2000", 0.0).T


def entry():
    """The table's own zero, "1995, 341, 220544.9531" E.T."""
    return seconds("1995-12-07T22:05:44.953100")


@functools.lru_cache
def sensors():
    """The probe's height above the 1-bar level by its own sensors: seconds after the entry, and km. Two tables, whose clock starts at "minor frame 0". Here that
    is the moment that puts the probe at the height of the entry at the time of the entry; NASA's notes have it 0.3 seconds later. Between the tables there are
    19 seconds, around the opening of the parachute: a smooth curve that leaves the first as fast as it fell there and joins the second at its speed.
    Returns also the seconds of minor frame 0, and the two ends of that gap."""
    up, down = np.loadtxt(kernel(ENTRY_TABLE)), np.loadtxt(kernel(DESCENT_TABLE))
    zero = -float(np.interp(-fall()[1][0], -up[:, 1], up[:, 0]))
    (a, high), (b, low) = (up[-1, 0], up[-1, 1]), down[0, :2]
    first, last = (np.polyfit(t[:5] - t[2], h[:5], 1)[0] * (b - a) for t, h in ((up[-5:, 0], up[-5:, 1]), (down[:, 0], down[:, 1])))
    u = np.arange(1, np.floor(b - a)) / (b - a)
    between = (high * (1 + 2 * u) * (1 - u) ** 2 + low * (3 - 2 * u) * u ** 2 + first * u * (1 - u) ** 2 - last * (1 - u) * u ** 2)
    times, heights = np.r_[up[:, 0], a + u * (b - a), down[:, 0]] + zero, np.r_[up[:, 1], between, down[:, 1]]
    return times, heights, zero, (a + zero, b + zero)


class Heights(cassini.Table):
    """The sensors' height at any time: four-point Lagrange interpolation between their rows."""
    def __init__(self):
        rows, heights, *_ = sensors()
        self.t, self.km = entry() + rows, heights[:, None]
        self.start, self.end = self.t[0], self.t[-1]


def last_data():
    """The last row of the sensors' second table."""
    return entry() + sensors()[0][-1]


@functools.lru_cache
def winds():
    """The wind measured by the probe's signal: seconds after the entry, m/s, and km gone with it. It blows east, the way Jupiter turns. The table runs from 227 to
    3,589 seconds. From the opening of the parachute until then its first value is used, and after it, to the last data, its last one."""
    table = np.loadtxt(kernel(WIND))
    times = np.r_[sensors()[2], table[:, 0], last_data() - entry()]
    speeds = np.r_[table[0, 4], table[:, 4], table[-1, 4]]
    return times, speeds, np.r_[0, np.cumsum(np.diff(times) * (speeds[1:] + speeds[:-1]) / 2)] / 1000


def drift(s):
    """How far east the wind has carried the probe by some seconds after the entry, km."""
    times, _, gone = winds()
    return float(np.interp(s, times, gone))


class Falling(cassini.Table):
    """The probe's fall: over the planet where the calculated table has it and the wind has carried it, at the height that its sensors give."""
    def __init__(self):
        rows, _, km = fall()
        kept = rows <= last_data() - entry() + 5
        self.t, heights = entry() + rows[kept], Heights()
        # Beyond the last data both are carried on, so that the interpolation is as good there.
        sinking, blown = (heights.at(heights.end) - heights.at(heights.end - 10))[0, 0] / 10, winds()[1][-1] / 1000
        over = np.maximum(0, self.t - heights.end)
        self.km = np.array([at_height(t, p, float(heights.at(min(t, heights.end))[0, 0]) + sinking * o, drift(t - entry()) + blown * o)
                            for t, p, o in zip(self.t, km[kept], over)])
        self.start, self.end = self.t[0], self.t[-1]


def at_height(t, km, height, east):
    """The place straight above or below a place at Jupiter, at a height above the 1-bar level, moved some km to the east."""
    utc(END_UTC)
    to_planet, (equator, pole) = sp.pxform("ECLIPJ2000", "IAU_JUPITER", float(t)), radii(JUPITER)
    fixed = to_planet @ km
    longitude, latitude, _ = sp.recgeo(fixed, equator, (equator - pole) / equator)
    return to_planet.T @ sp.georec(longitude + east / np.hypot(*fixed[:2]), latitude, height, equator, (equator - pole) / equator)


# ---- the paths

class Stretch(cassini.Stretch):
    def __init__(self, craft, start, end, file, origin, center, source, label=TRACKED):
        super().__init__(craft, start, end, file, origin, center, source)
        self.label = label

    def from_sun(self, t):
        return self.at(t) + (got(asteroid_series(self.center)).at(t) if self.center in ASTEROIDS else cassini.center_from_sun(self.center, t))


def start_of(file):
    return next(solutions(f)[0][0] if a is None else seconds(a) for a, f in SOURCES if f == file)


def windows():
    begin, end = start_of(CRUISE), utc(END_UTC)
    around = [(body, utc(when) - ASTEROID_DAYS * DAY, utc(when) + ASTEROID_DAYS * DAY) for body, (_, _, when, _) in ASTEROIDS.items()]
    return [(EARTH, begin, begin + EARTH_DAYS * DAY), *((c, seconds(a), seconds(b)) for c, a, b in WINDOWS), *around, (JUPITER, seconds(AT_JUPITER), end)]


def galileo():
    out, end = [], utc(END_UTC)
    files = [(start_of(f), f) for _, f in SOURCES]
    for (begin, file), (stop, _) in zip(files, files[1:] + [(end, None)]):
        at = begin
        for first, last, name in solutions(file):
            if last <= begin + 0.01 or at >= stop:
                continue
            to = min(last, stop) if stop - last > 0.01 else stop      # where NASA's files end a few milliseconds early
            cuts = sorted({at, to} | {t for _, *ends in windows() for t in ends if at < t < to} | ({seconds(FORECAST)} if at < seconds(FORECAST) < to else set()))
            for s, e in zip(cuts, cuts[1:]):
                center = next((c for c, ws, we in windows() if ws <= s and e <= we), SUN)
                out.append(Stretch(GALILEO, s, e, file, solution_name(file, name), center, functools.partial(from_file, file, center, first, last),
                                   PREDICTED if s >= seconds(FORECAST) else TRACKED))
            at = to
    return out


def probe():
    release = cassini.span_of(kernel(COAST), PROBE)[0]
    part = lambda a, b, center: Stretch(PROBE, a, b, COAST, "OD126", center, lambda t: cassini.native(kernel(COAST), PROBE, center, t, release, entry() + 10))
    return [part(release, seconds(AT_JUPITER), SUN), part(seconds(AT_JUPITER), entry(), JUPITER),
            Stretch(PROBE, entry(), last_data(), SENSORS, SENSORS, JUPITER, Falling().at)]


def join(path):
    """Moves stretches so that they meet. A Sun-centered one bends to the other; otherwise the earlier one bends to the later one, but the newest
    reconstruction stays where an older file follows it. Returns what was corrected."""
    found = []
    for a, b in zip(path, path[1:]):
        t = a.end
        if (a.center == SUN) != (b.center == SUN):
            bent, kept = (a, b) if a.center == SUN else (b, a)
        else:
            bent, kept = (b, a) if a.file == NEWEST and b.file != NEWEST else (a, b)
        km = (kept.from_sun(t) - bent.from_sun(t))[0]
        size = float(np.linalg.norm(km))
        if size < 1e-2:
            continue
        limit = SHIFT_DAYS if kept.center in ASTEROIDS else ARC_DAYS if bent.file == kept.file == NEWEST else EASE_DAYS
        fade = min(limit * DAY, (bent.end - bent.start) / 2)
        bent.offsets.append((t, 1 if bent is b else -1, fade, km))
        found.append(moved(bent, kept, t, size, fade, bent is b))
    return found


def moved(bent, kept, t, size, fade, after, onto=None):
    if size > (MAX_SHIFT_KM if kept.center in ASTEROIDS else MAX_SOLID_KM):
        raise SystemExit(f"{CRAFT[bent.craft]}, {text_of(t)}: {bent.origin} would have to move {size:,.1f} km: stop.")
    name = lambda s: f"{s.file} ({s.origin})" if s.origin != s.file else s.file
    return dict(craft=bent.craft, jdTdb=jd_of(t), date=text_of(t), label=bent.label, onto=kept.label, km=size, days=fade / DAY, after=after,
                file=name(bent), ontoFile=onto or name(kept), ontoCenter=kept.center)


@functools.lru_cache
def paths():
    """Both craft with their stretches, and what was corrected to join them."""
    out = {GALILEO: galileo(), PROBE: probe()}
    corrections = [c for path in out.values() for c in join(path)]
    coast = out[PROBE][0]                        # the probe comes out of Galileo at the release
    carrier = next(s for s in out[GALILEO] if s.start <= coast.start <= s.end)
    km = (carrier.from_sun(coast.start) - coast.from_sun(coast.start))[0]
    coast.offsets.append((coast.start, 1, EASE_DAYS * DAY, km))
    corrections.append(moved(coast, carrier, coast.start, float(np.linalg.norm(km)), EASE_DAYS * DAY, True, "Galileo at the release"))
    forecast = next(s for s in out[GALILEO] if s.label == PREDICTED)
    if forecast.offsets:
        raise SystemExit("The forecast does not start where the reconstruction ends: stop.")
    return out, corrections


def from_jupiter(t):
    """Galileo from Jupiter, joined, for any times of its stay there."""
    out = np.empty((len(t), 3))
    for s in paths()[0][GALILEO]:
        take = (t >= s.start) & (t <= s.end)
        if s.center == JUPITER and take.any():
            out[take] = s.at(t[take])
    return out


def runs(t, inside):
    """Where a condition holds, as [(first, last)], a sample wider on each side."""
    edges = np.flatnonzero(np.diff(np.r_[0, inside.astype(int), 0]))
    return [(float(t[max(a - 1, 0)]), float(t[min(b, len(t) - 1)])) for a, b in zip(edges[::2], edges[1::2])]


@functools.lru_cache
def stay():
    """Every 10 minutes at Jupiter: the times and Galileo's place."""
    t = np.append(np.arange(seconds(AT_JUPITER), utc(END_UTC), 600.0), utc(END_UTC))
    return t, from_jupiter(t)


@functools.lru_cache(maxsize=None)
def passes(body):
    t, craft = stay()
    return runs(t, np.linalg.norm(craft - moon(body).at(t), axis=1) < MOON_KM[body])


@functools.lru_cache(maxsize=None)
def low(body):
    """When Galileo is within 1,500 km of a moon's ground, to the second."""
    out = []
    for a, b in passes(body):
        t = np.arange(a, b + 1, 600.0)
        if np.linalg.norm(from_jupiter(t) - moon(body).at(t), axis=1).min() < 30_000:
            t = np.arange(a, b, 1.0)
            out += runs(t, np.linalg.norm(from_jupiter(t) - moon(body).at(t), axis=1) < radii(body)[0] + LOW_KM)
    return out


def moon_spans(body):
    out = []
    for a, b in passes(body):
        a, b = a - MOON_DAYS * DAY, b + MOON_DAYS * DAY
        if out and a <= out[-1][1]:
            out[-1] = (out[-1][0], b)
        else:
            out.append((a, b))
    return out


def cut(start, end, zones, usual):
    """A span cut where zones with other limits are: [(start, end, limit)]. zones: [(start, end, limit)], which do not overlap."""
    out, at = [], start
    for a, b, limit in sorted(zones):
        a, b = max(a, start), min(b, end)
        if a < b:
            out += [(at, a, usual), (a, b, limit)]
            at = b
    return [(a, b, limit) for a, b, limit in out + [(at, end, usual)] if b > a]


def limit_parts(s):
    if s.craft == PROBE:
        if s.center == SUN:
            return [(s.start, s.end, FIT_CRUISE_KM)]
        return [(s.start, s.end, FIT_LOW_KM)] if s.file == SENSORS else cut(s.start, s.end, [(entry() - 600, entry(), FIT_LOW_KM)], FIT_NEAR_KM)
    if s.center in ASTEROIDS:
        return [(s.start, s.end, FIT_LOW_KM)]
    if s.center != JUPITER:
        return [(s.start, s.end, FIT_CRUISE_KM if s.center == SUN else FIT_LOW_KM)]
    return cut(s.start, s.end, [(a, b, FIT_LOW_KM) for body in MOON_KM for a, b in low(body)], FIT_NEAR_KM)


# ---- the checks before the build

def shifts():
    """How far JPL's asteroid is from the navigation team's at the pass, and the pass itself by the file: {body: (shift km, time, distance)}."""
    out = {}
    for body, (_, number, when, published) in ASTEROIDS.items():
        a, b, *_ = own_asteroid(body)
        at, km = base.closest(lambda t: np.linalg.norm(cassini.native(kernel(CRUISE), GALILEO, number, t, a, b), axis=1), utc(when))
        here = np.array([at])
        theirs = cassini.native(kernel(CRUISE), number, SUN, here, a, b) + to_solution(body, here)
        shift = float(np.linalg.norm(got(asteroid_series(body)).at(here) - theirs))
        print(f"{NAMES[body]}: {km:,.2f} km at {utc_text(at, 2)} by the file, {published:,} km at {when} by its label; JPL's {NAMES[body]} is {shift:.0f} km from the file's")
        if abs(km / published - 1) > MAX_PASS_OFF or shift > MAX_SHIFT_KM:
            raise SystemExit("Over the limit: stop.")
        out[body] = (shift, at, km)
    return out


def fall_checks():
    """The probe's fall: dict with rows of (seconds after the entry, height here, the height calculated in the other table, latitude, west longitude, and from the
    sensors in the entry latitude and longitude), and what the credits say about the place."""
    rows, theirs, km = fall()
    up, zero, gap = np.loadtxt(kernel(ENTRY_TABLE)), sensors()[2], sensors()[3]
    place = np.array([above(JUPITER, entry() + s, p) for s, p in zip(rows[:3700], km)])
    path, out = Falling(), []
    for s in (0, 30, 60, 90, 120, 150, 165, 200, 300, 600, 1200, 1800, 2400, 3000, 3600, last_data() - entry()):
        height, latitude, west = above(JUPITER, entry() + s, path.at(entry() + s)[0])
        # The sensors' longitudes count from where the meridian was at the entry: what Jupiter has turned since is added.
        own = [float(np.interp(s - zero, up[:, 0], up[:, 10])), float(np.interp(s - zero, up[:, 0], up[:, 11])) + 870.536 / DAY * s] if s <= gap[0] else [None, None]
        out.append((float(s), height, float(np.interp(s, rows, theirs)), latitude, west, *own))
        print(f"  {s:7.1f} s: {height:8.2f} km, calculated {out[-1][2]:8.2f} km; latitude {latitude:.3f}, west longitude {west:.3f}"
              + (f"; by the sensors {own[0]:.3f}, {own[1]:.3f}" if own[0] else ""))
    far = np.radians(1) * np.linalg.norm(km[200]) * np.cos(np.radians(place[200, 1]))          # km in a degree of longitude there
    at = lambda s: float(np.interp(s, rows[:3700], place[:, 2]))
    found = dict(rows=out, gap=gap, zero=zero, own=float(np.abs(theirs[:3700] - place[:, 0]).max()), last=theirs[int(np.argmin(np.abs(rows - out[-1][0])))],
                 drift=drift(out[-1][0]), winds=winds()[1], ends=(drift(winds()[0][1]), drift(winds()[0][-1]) - drift(winds()[0][-2])),
                 blowing=winds()[0][[1, -2]],
                 late=(at(166 - 53) - at(166)) * far, after=abs(at(170) - at(3680)) * far, kmOfDegree=far,
                 clock=utc(MINOR_FRAME_0) - entry() - zero, lock=last_data() - utc(LOST_LOCK))
    print(f"The sensors' clock starts {zero:.2f} s after the entry, {found['clock']:.2f} s before NASA's time for it; their tables leave out {gap[0]:.1f} to {gap[1]:.1f} s")
    print(f"In the calculated table the probe moves {found['late']:.0f} km east over the planet in the 53 s before the parachute, and {found['after']:.1f} km after it. "
          f"The wind carries it {found['drift']:.0f} km east")
    print(f"The last data: {utc_text(last_data(), 1)}; Galileo lost the signal at {LOST_LOCK}Z, {found['lock']:.1f} s before")
    if abs(found["lock"]) > MAX_LAST_DATA_SECONDS:
        raise SystemExit("The published time is too far off: use it.")
    return found


def file_at(t):
    return next(f for (a, f) in reversed([(start_of(f), f) for _, f in SOURCES]) if a <= t)


def event_source(body, around):
    """Galileo from a body's center by the original file, with the planets and moons in that file."""
    file = file_at(around)
    first, last, _ = next(s for s in solutions(file) if s[0] <= around <= s[1])
    return functools.partial(from_file, file, body, first, last)


def closest(position, body, around):
    """The least distance from the body's center: time, km, height above its shape, latitude."""
    when, km = base.closest(lambda t: np.linalg.norm(position(t), axis=1), around)
    return (when, km, None, None) if body in ASTEROIDS else (when, km, *above(body, when, position(np.array([when]))[0])[:2])


def compared(km, height, figure, radius):
    """The distance that a published figure is about, and how far ours is from it, in percent."""
    ours, theirs = (height, figure) if radius == "" else (km, figure + (radius or 0))
    return ours, theirs, round(100 * (ours / theirs - 1), 2) + 0.0


def approaches():
    out = []
    for body, around, figures in EVENTS:
        around = utc(around)
        when, km, height, latitude = closest(event_source(body, around), body, around)
        print(f"{NAMES[body]}: {km:,.1f} km from the center{f', {height:,.1f} km up' if height else ''}, at {utc_text(when, 1)}")
        for figure, radius, where in figures:
            ours, theirs, off = compared(km, height, figure, radius)
            print(f"    {ours:,.1f} km {'up' if radius == '' else 'from the center'}; published {theirs:,.1f}, {off:+.2f}% ({where})")
            if body in MUST_AGREE and abs(off) > 100 * CHECK_PUBLISHED:
                raise SystemExit("Over 1% from the published distance: stop.")
        out.append((body, when, km, height, latitude, figures))
    return out


def last_minutes():
    end, rows = utc(END_UTC), []
    path = paths()[0][GALILEO][-1]
    for t in (end - 3600, end - 600, end - 60, end):
        km = path.at(t)[0]
        rows.append((utc_text(t), above(JUPITER, t, km)[0], float(np.linalg.norm(path.at(t)[0] - path.at(t - 1)[0]))))
        print(f"  Galileo {rows[-1][0]}: {rows[-1][1]:,.0f} km above the 1-bar level, {rows[-1][2]:.1f} km/s")
    return rows


# ---- the commands

def fetch():
    for folder in (KERNELS, HORIZONS, cassini.KERNELS):
        os.makedirs(folder, exist_ok=True)
    for file, (folder, sha, _) in FILES.items():
        pioneer.download(folder + file, kernel(file), sha)
    for file in GENERIC:
        folder, sha, _ = cassini.DOWNLOADS[file]
        pioneer.download(folder + file, os.path.join(cassini.KERNELS, file), sha)
    for wanted in [*map(asteroid_series, ASTEROIDS), *map(moon_series, MOON_KM)]:
        cassini.fetch_series(*wanted)
    print("Horizons' series are complete.")


def build():
    found, checks = shifts(), fall_checks()
    near = approaches()
    every, corrections = paths()
    end_rows = last_minutes()
    tracks = []
    for craft, path in every.items():
        pieces = []
        for s in path:
            count, most = 0, 0.0
            for a, b, limit in limit_parts(s):
                fitted, worst = fit(s.at, a, b, limit, shortest=2)
                pieces += [(p, q, s.center, s.label, c) for p, q, c in fitted]
                count, most = count + len(fitted), max(most, worst)
            print(f"{CRAFT[craft]:13} {text_of(s.start)} to {text_of(s.end)}  {s.file[:14]:14} {s.origin[:20]:20} {LABELS[s.label]:9} from {NAMES[s.center]:8} {count:5} pieces, "
                  f"max error {most:.2f} km", flush=True)
        tracks.append((craft, pieces))
    for body in MOON_KM:
        pieces, most = [], 0.0
        for a, b in moon_spans(body):
            for p, q, limit in cut(a, b, [(*z, FIT_LOW_KM) for z in low(body)], FIT_NEAR_KM):
                fitted, worst = fit(moon(body).at, p, q, limit, shortest=2)
                pieces += [(s, e, JUPITER, CALCULATED, c) for s, e, c in fitted]
                most = max(most, worst)
        print(f"{NAMES[body]:13} {len(passes(body)):4} passes, {len(low(body)):3} within {LOW_KM:,} km, {len(moon_spans(body)):4} spans, {len(pieces):5} pieces, max error {most:.2f} km")
        tracks.append((body, pieces))
    for body in ASTEROIDS:
        fitted, worst = fit(got(asteroid_series(body)).at, *map(seconds, TRACK_SPAN), FIT_CRUISE_KM)
        tracks.append((body, [(s, e, SUN, CALCULATED, c) for s, e, c in fitted]))
        print(f"{NAMES[body]:13} {len(fitted):5} pieces, max error {worst:.2f} km")
    print("Corrections:")
    for c in corrections:
        print(f"  {CRAFT[c['craft']]} {c['date']}  {c['file']} moved {c['km']:,.2f} km onto {c['ontoFile']}, from {NAMES[c['ontoCenter']]}, over {c['days']:.1f} days "
              f"{'after' if c['after'] else 'before'}")
    content = pack(tracks)
    print("Bytes per track: " + ", ".join(f"{(CRAFT | NAMES)[body]} {8 + 292 * len(pieces):,}" for body, pieces in tracks))
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    with open(PATHS, "wb") as f:
        f.write(content)
    write_credits(every, corrections, found, checks, near, end_rows)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def write_credits(every, corrections, found, checks, near, end_rows):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        content = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in content:
            raise SystemExit(f"GALILEO-CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = content[content.index(EVENT_HEADING):]
    named = sorted({open(os.path.join(HORIZONS, f), encoding="utf-8").read() for f in os.listdir(HORIZONS) if f.endswith(".source.txt")})
    plain = lambda t, digits=0: utc_text(t, digits)[:-1].replace("T", " ")
    size = lambda km: f"{km:,.{0 if km >= 100 else 1}f} km"
    solid, rows = [c for c in corrections if c["file"].startswith(NEWEST)], checks["rows"]
    entry_rows = [r for r in rows if r[5] is not None]
    at_entry = next(c for c in corrections if c["craft"] == PROBE and c["ontoFile"] == SENSORS)
    largest = max(corrections, key=lambda c: c["km"])
    lines = ["# Paths of Galileo and its probe: sources and credits", "",
             "`galileo.paths` is made by `tools/missions/build_galileo_paths.py`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "",
             "Credit: NASA/JPL-Caltech. The paths from NASA's Navigation and Ancillary Information Facility (NAIF); the probe's fall from NASA's Planetary Data System",
             "(Atmospheres node); moons and asteroids from JPL Horizons.", "",
             f"**Galileo's path is solid from the launch to {plain(seconds(FORECAST))} UTC: every part is a reconstruction. The last eight days are the navigation team's",
             "forecast, and dashed. The probe's path is solid from the release to its last data.**", "",
             "## Sources", "", "| Craft | From | Label | File | Solution | From the center of |", "|---|---|---|---|---|---|"]
    for craft, path in every.items():
        kept = [s for k, s in enumerate(path) if k == 0 or (s.file, s.center, s.label) != (path[k - 1].file, path[k - 1].center, path[k - 1].label) or (s.file in (CRUISE, LAST) and s.origin != path[k - 1].origin)]
        lines += [f"| {CRAFT[craft]} | {text_of(s.start)} | {LABELS[s.label]} | `{s.file}` | {s.origin if s.origin != s.file else ''} | {NAMES[s.center]} |" for s in kept]
    lines += ["", f"Galileo's path starts at {plain(every[GALILEO][0].start)} UTC, where NASA's file does: at the end of the upper stage's burns, 8.6 hours after the Space",
              f"Shuttle lifted off. It ends at {END_UTC.replace('T', ' ')} UTC, in Jupiter. The probe's starts at the release, {plain(every[PROBE][0].start, 1)} UTC, and ends with its last",
              f"data, {plain(last_data(), 1)} UTC. Before the release it rides on Galileo.", "",
              "## NASA's files", "", "| File | What its own notes say |", "|---|---|"]
    lines += [f"| `{file}` | {notes} |" for file, (_, _, notes) in FILES.items() if notes]
    lines += ["", f"JPL Horizons' notes on Galileo say \"Data fit: 1989 to Aug 12, 2002, baseline predicts thereafter\". The label of `{LAST}` is more exact: it names the", "solutions behind each part to "
              f"{plain(seconds(FORECAST))} UTC, and calls each of them a reconstruction. So those months are solid here.", "",
              "SHA-256 of each file:", ""]
    lines += [f"- `{folder}{file}` `{sha}`" for file, (folder, sha, _) in FILES.items()]
    lines += ["", "## Corrections", "",
              "The pieces come from different solutions, made with different planet positions, so they don't quite meet. A Sun-centered piece is moved to meet a",
              "planet-centered one, using the planets the app uses; otherwise the earlier piece is moved to meet the later one, but the reconstruction of 2021 is kept as it",
              f"is where an older file follows it. Each move fades to nothing over the days given. The largest is {size(largest['km'])}, on {largest['date'][:10]}.", "",
              "| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|---|"]
    for c in corrections:
        if c in solid and c["ontoFile"] == c["file"]:
            continue
        onto = c["ontoFile"] + (f", from {NAMES[c['ontoCenter']]}" if c["ontoCenter"] != SUN else "")
        lines.append(f"| {CRAFT[c['craft']]} | {c['date']} | {c['file']} | {onto} | {size(c['km'])} | {c['days']:.1f} days {'after' if c['after'] else 'before'} |")
    inner = [c for c in solid if c["ontoFile"] == c["file"]]
    lines += ["", f"The reconstruction of 2021 has {len(solutions(NEWEST))} parts, which differ by up to {max(c['km'] for c in inner):.1f} km where they meet. Each of those {len(inner)} steps is eased over the",
              f"last day before it; `galileo-reference.json` lists them.", "",
              f"Storing the path as polynomials moves it by up to {FIT_CRUISE_KM:.0f} km in cruise, {FIT_NEAR_KM:.0f} km at Jupiter, and {FIT_LOW_KM} km near",
              f"Earth, Venus, Gaspra and Ida, within {LOW_KM:,} km of a moon, and in the probe's fall.", "",
              "## Gaspra and Ida", "",
              "The navigation team solved for the asteroid's place too, with pictures from Galileo. So the craft's path from a day before the pass to a day after it is",
              "taken from the team's own asteroid, and laid around the asteroid where JPL Horizons has it now. The distance is then the measured one. JPL Horizons itself",
              "puts the old path beside its newer asteroid, and so has 1,652 km for Gaspra and 2,596 km for Ida.", "",
              f"| Asteroid | Closest, UTC | Distance | JPL's asteroid from the team's | That shift fades over |", "|---|---|---|---|---|"]
    lines += [f"| {NAMES[b]} | {plain(at, 1)} | {km:,.1f} km from the center | {shift:.0f} km | {SHIFT_DAYS} days on each side |" for b, (shift, at, km) in found.items()]
    jumps = [np.linalg.norm(j) for b in ASTEROIDS for j in own_asteroid(b)[2:]]
    lines += ["", f"The asteroids in `{CRUISE}` are not quite those of the solutions: where the file goes over to counting from them and back, Galileo's place from the Sun jumps by",
              f"{min(jumps):.0f} to {max(jumps):.0f} km. At both ends of a span the jump is nearly the same, so it is taken off, drawn straight in between.", "",
              f"Their own tracks are JPL's, from the Sun, every 5 days from {TRACK_SPAN[0]} to {TRACK_SPAN[1]}. Over the first and last year the app glides between them and its own orbits.", "",
              "## The probe", "",
              f"**Coast.** `{COAST}`, from the release to the entry, 450 km above the 1-bar level.", "",
              f"**Entry and fall.** From {plain(entry(), 1)} UTC the height comes from the probe's own sensors (`{ENTRY_TABLE}`, then `{DESCENT_TABLE}`), and the place over Jupiter from",
              f"`{FALL}`. The coast is moved {at_entry['km']:.2f} km to meet it. The axes of `{FALL}` are those of 1950, turned to J2000 with SPICE's \"B1950\"; its own heights are within",
              f"{checks['own']:.2f} km of those above the app's Jupiter.", "",
              f"**The sensors' clock** starts at \"minor frame 0\". It is taken to be {checks['zero']:.2f} seconds after the entry, which puts the probe at the height of the entry at that time. NASA's notes",
              f"have it at {MINOR_FRAME_0[11:]} UTC, {checks['clock']:.1f} seconds later ({WIND_NOTES}).",
              f"Between the two tables there are {checks['gap'][1] - checks['gap'][0]:.0f} seconds, from {checks['gap'][0]:.0f} to {checks['gap'][1]:.0f} seconds after the entry, as the parachute opens. A smooth curve joins them.", "",
              f"**`{FALL}` is a calculation.** It starts from the tracked entry, with a model of Jupiter's air made before the flight and the parachute opening 53 seconds late, as it did. Its heights",
              "are not used. This is how they compare:", "",
              "| Seconds after the entry | Height, sensors (used) | Height, calculated | Apart |", "|---|---|---|---|"]
    lines += [f"| {s:,.0f} | {height:,.1f} km | {other:,.1f} km | {other - height:+.1f} km |" for s, height, other, *_ in rows]
    most = lambda a, b, size: max(abs(r[a] - r[b]) for r in entry_rows) * size
    lines += ["", "**How good is the place over Jupiter?**", "",
              f"- *To the opening of the parachute* it can be checked with the sensors: they agree within {most(3, 5, np.radians(1) * radii(JUPITER)[0]):.0f} km north to south and {most(4, 6, checks['kmOfDegree']):.0f} km east to west, about as fine as",
              f"  the figures in their table. (The longitudes in `{ENTRY_TABLE}` leave out that Jupiter turns, 1.66 degrees by its end. The label does not mention it.)",
              f"- *The late parachute* hardly matters to the place. In the 53 seconds before it opened the probe moved {checks['late']:.0f} km east over the planet, and that is in the table.",
              f"- *The model of the air* matters even less from then on: the probe hangs on its parachute and moves {checks['after']:.1f} km over the planet in an hour.",
              f"- *The wind* is not in `{FALL}`, and is added here. The same experiment measured it from the radio signal (`{WIND}`, against the seconds after the entry): {checks['winds'][0]:.0f} m/s at first,",
              f"  {checks['winds'].max():.0f} m/s at most and {checks['winds'][-1]:.0f} m/s at the end. It blew east, the way Jupiter turns: \"prograde\", Atkinson, Pollack and Seiff (1998),",
              "  https://agupubs.onlinelibrary.wiley.com/doi/abs/10.1029/98JE00060 . Added up along the probe's latitude, it carried the probe",
              f"  {checks['drift']:.0f} km, {checks['drift'] / checks['kmOfDegree']:.2f} degree of longitude, by the last data. The table runs from {checks['blowing'][0]:.0f} to {checks['blowing'][1]:,.0f} seconds after the entry. From the opening of the parachute until then",
              f"  its first value is used ({checks['ends'][0]:.0f} km), and from then to the last data its last one ({checks['ends'][1]:.0f} km). No published longitude for the end of the fall was found to compare with.", "",
              f"**The last data** is the last row of `{DESCENT_TABLE}`, 3,523.7 seconds after minor frame 0: {-rows[-1][1]:.1f} km below the 1-bar level. NASA's notes have Galileo losing the signal at",
              f"{LOST_LOCK[11:]} UTC, {checks['lock']:.0f} seconds earlier. JPL says that the probe measured \"throughout 156 kilometers of the descent\" under its parachute",
              "(https://www.jpl.nasa.gov/news/galileo-probe-suggests-planetary-science-reappraisal/), and the sensors' heights give the same: from 23 km above the 1-bar level.", "",
              "## Closest approaches", "",
              "By the files, with the planets and moons in them, before any correction. Heights are above the shapes the app has (AstroCore, from the IAU's report of 2015).",
              "The navigation team counted heights from radii of their own, so their figures are compared from the center.", "",
              "| Body | Time, UTC | In the files | Published | Difference | Where |", "|---|---|---|---|---|---|"]
    for body, when, km, height, latitude, figures in near:
        for figure, radius, where in figures:
            ours, theirs, off = compared(km, height, figure, radius)
            mark = "**" if abs(off) > 100 * CHECK_PUBLISHED else ""
            said = f"{theirs:,.1f} km ({figure:,} km above {radius:,} km)" if radius else f"{figure:,} km"
            lines.append(f"| {NAMES[body]} | {plain(when, 1)} | {ours:,.1f} km {'up' if radius == '' else 'from the center'} | {said} | {mark}{off:+.2f}%{mark} | {where} |")
    lines += ["", "## Galileo's last minutes", "", "Height above the 1-bar level, and speed from Jupiter's center, by the forecast.", "", "| UTC | Height | Speed |", "|---|---|---|"]
    lines += [f"| {w[:-1].replace('T', ' ')} | {h:,.0f} km | {v:.1f} km/s |" for w, h, v in end_rows]
    lines += ["", "## Moons", "", "From JPL Horizons, every hour (Amalthea every half hour), from Jupiter's center, for every pass of Galileo within " +
              f"{MOON_KM[IO]:,} km of the four big moons and {MOON_KM[AMALTHEA]:,} km", "of Amalthea, and a day to each side, over which the app glides between them and its own orbit of the moon.", "", "Horizons named these sources:", ""]
    lines += [f"- {s}" for s in named]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


def reference():
    rng, rows, moons, events, groups = random.Random(SEED), [], [], [], {}
    every, corrections = paths()
    for path in every.values():
        for s in path:
            if s.file != SENSORS:
                groups.setdefault((s.craft, s.file, s.label, s.center), []).append(s)

    def row(s, t, km):
        return dict(id=s.craft, center=s.center, label=LABELS[s.label], source=f"{s.file} ({s.origin})" if s.origin != s.file else s.file, jdTdb=jd_of(t), xKm=float(km[0]),
                    yKm=float(km[1]), zKm=float(km[2]), movedKm=round(s.moved(t), 4))
    for (craft, file, label, center), parts in groups.items():
        chosen = {}
        # 20 dates for each, and in cruise one more in every stretch
        for s in [rng.choices(parts, [p.end - p.start for p in parts])[0] for _ in range(RANDOM_DATES)] + (parts if center == SUN else []):
            chosen.setdefault(s, []).append(float(round(rng.uniform(s.start + 60, s.end - 60))))
        for s, times in chosen.items():
            rows += [row(s, t, p) for t, p in sorted(zip(times, s.source(np.array(times)).tolist()))]
        print(f"{CRAFT[craft]}, {file}, {LABELS[label]}, from {NAMES[center]}: {sum(map(len, chosen.values()))} dates", flush=True)
    falling, (times, _, km), by_sensors, checks = every[PROBE][-1], fall(), sensors(), fall_checks()
    descents = []
    for s in range(0, int(falling.end - entry()) + 1, 10):      # what the tables say: the calculated one for the place, the sensors' rows on either side for the height
        _, latitude, west = above(JUPITER, entry() + s, km[int(np.argmin(np.abs(times - s)))])
        bridged = by_sensors[3][0] < s < by_sensors[3][1]
        at = km[int(np.argmin(np.abs(times - s)))]
        west -= float(np.degrees(drift(s) / (np.linalg.norm(at) * np.cos(np.radians(latitude)))))
        descents.append(dict(seconds=s, jdTdb=jd_of(entry() + s), sensorsKm=None if bridged else round(float(np.interp(s, by_sensors[0], by_sensors[1])), 3),
                             latitudeDeg=round(latitude, 4), westLongitudeDeg=round(west, 4), windKm=round(drift(s), 1)))
    for body in MOON_KM:
        parts = moon_spans(body)
        drawn = [rng.choices(parts, [b - a for a, b in parts])[0] for _ in range(RANDOM_DATES)]
        times = [float(round(rng.uniform(a + 60, b - 60))) for a, b in drawn]
        km = base.horizons_at(body, JUPITER, np.array(times))
        moons += [dict(id=body, center=JUPITER, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in sorted(zip(times, km.tolist()))]
        print(f"{NAMES[body]}: {RANDOM_DATES} dates", flush=True)
    for body, (name, *_) in ASTEROIDS.items():
        a, b = map(seconds, TRACK_SPAN)
        times = [float(round(rng.uniform(a + 60, b - 60))) for _ in range(RANDOM_DATES)]
        km = base.horizons_at(name, SUN, np.array(times))
        moons += [dict(id=body, center=SUN, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in sorted(zip(times, km.tolist()))]
        print(f"{NAMES[body]}: {RANDOM_DATES} dates", flush=True)
    for body, when, km, height, latitude, figures in approaches():
        events.append(dict(craft=GALILEO, body=body, name=NAMES[body], utc=utc_text(when, 1), jdTdb=jd_of(when), centerKm=round(km, 2), heightKm=height and round(height, 2),
                           latitudeDeg=latitude and round(latitude, 2), published=[dict(km=k, aboveRadiusKm=r if r != "" else None, isHeight=r is not None, where=w) for k, r, w in figures]))
    doc = dict(source="NASA/NAIF Galileo SPK files, the probe's tables (NASA PDS) and the JPL Horizons API; geometric, J2000 ecliptic, km, TDB; "
                      "written by tools/missions/build_galileo_paths.py",
               fetchedUtc=base.datetime.datetime.now(base.datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows: the original sources, before any correction; movedKm: how far the corrections move the path at that time. descents: the probe's fall every 10 seconds, straight "
                     "from the tables: its height above the 1-bar level by its sensors (none in the 19 seconds between their tables), and planetocentric latitude and west longitude (System III) by the calculated table, with the windKm that the measured wind had carried it to the east. moons: also Gaspra and Ida, from the Sun. events: the closest approaches to the body's center, from the original files; "
                     "heightKm is above AstroCore's shape of the body.",
               probe=dict(releaseUtc=utc_text(every[PROBE][0].start, 3), entryUtc=utc_text(entry(), 3), lastDataUtc=utc_text(last_data(), 3), lostSignalUtc=LOST_LOCK + "Z",
                          lastHeightKm=round(checks["rows"][-1][1], 2), lastLatitudeDeg=round(checks["rows"][-1][3], 3),
                          lastWestLongitudeDeg=round(checks["rows"][-1][4], 3), windKm=round(checks["drift"], 1)),
               endUtc=END_UTC + "Z", corrections=corrections, events=events, descents=descents, rows=rows, moons=moons)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(rows)} dates, {len(descents)} in the fall, {len(moons)} of moons and asteroids, {len(events)} closest approaches")


def check():
    tracks, doc, failed = read_paths(PATHS), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    bytes_ = os.path.getsize(PATHS)
    judge(bytes_ <= MAX_BYTES, f"file size {bytes_:,} bytes, limit {MAX_BYTES:,}")
    judge(list(tracks) == [GALILEO, PROBE, *MOON_KM, *ASTEROIDS], f"{len(tracks)} tracks")
    app = base.app_planets()
    place = lambda body, jd: evaluate(tracks[body], jd)[0] if body in ASTEROIDS else app(body, jd)
    spans = {GALILEO: (start_of(CRUISE), utc(END_UTC)), PROBE: (cassini.span_of(kernel(COAST), PROBE)[0], last_data()), **{b: tuple(map(seconds, TRACK_SPAN)) for b in ASTEROIDS}}
    for body, (start, end) in spans.items():
        track = tracks[body]
        judge(all(p[1] == q[0] for p, q in zip(track, track[1:])) and (track[0][0], track[-1][1]) == (jd_of(start), jd_of(end)),
              f"{(CRAFT | NAMES)[body]}: {len(track)} pieces, no gaps, {utc_text(start, 1)} to {utc_text(end, 1)}")
    labels = lambda track: [(p[0], p[3]) for k, p in enumerate(track) if k == 0 or p[3] != track[k - 1][3]]
    judge(labels(tracks[GALILEO]) == [(jd_of(start_of(CRUISE)), TRACKED), (jd_of(seconds(FORECAST)), PREDICTED)] and all(p[3] == TRACKED for p in tracks[PROBE]),
          f"Galileo is Tracked to {text_of(seconds(FORECAST))}, then Predicted; the probe Tracked")
    for craft, name in CRAFT.items():
        worst = max((float(np.linalg.norm(piece_at(q, q[0]) + place(q[2], q[0]) - piece_at(p, p[1]) - place(p[2], p[1]))), p[1]) for p, q in zip(tracks[craft], tracks[craft][1:]))
        judge(worst[0] < CHECK_JOINT_KM, f"{name}: largest step between pieces, with the app's planets and asteroids, {worst[0]:.3f} km on {text_of(t_of(worst[1]))}")
    release = t_of(tracks[PROBE][0][0])
    apart = np.linalg.norm(evaluate(tracks[PROBE], jd_of(release))[0] - evaluate(tracks[GALILEO], jd_of(release))[0])
    judge(apart < 2 * FIT_CRUISE_KM, f"the probe leaves Galileo {apart:.3f} km from it")
    for other in sorted(f for f in os.listdir(base.OUT) if f.endswith(".paths") and f != os.path.basename(PATHS)):      # on dates that do not overlap
        theirs = read_paths(os.path.join(base.OUT, other))
        both = [b for b in tracks if b in theirs]
        judge(all(p[1] < q[0] or q[1] < p[0] for b in both for p in (tracks[b][0], tracks[b][-1]) for q in theirs[b])
              and all(not (p[0] < q[1] and q[0] < p[1]) for b in both for p in tracks[b] for q in theirs[b][:1] + theirs[b][-1:]), f"no overlap with the {len(both)} moons of {other}")
    groups = {}
    for r in doc["rows"]:
        piece = next(p for p in tracks[r["id"]] if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
        error, limit = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]])), {SUN: FIT_CRUISE_KM, JUPITER: FIT_NEAR_KM}.get(r["center"], FIT_LOW_KM)
        groups.setdefault((CRAFT[r["id"]], r["label"], f"from {NAMES[r['center']]}", f"limit {limit}"), []).append((error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * limit))
    for key, errors in groups.items():
        kept = [e for e, off, _ in errors if off < 0.01]
        judge(all(ok for *_, ok in errors), f"{', '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.2f} km from the source"
                                            + (f"; {max(kept):,.2f} km in the {len(kept)} where no correction reaches" if kept else ""))
    off = []
    for r in doc["descents"]:
        height, latitude, west = above(JUPITER, t_of(r["jdTdb"]), evaluate(tracks[PROBE], r["jdTdb"])[0])
        off.append((0 if r["sensorsKm"] is None else abs(height - r["sensorsKm"]), max(abs(latitude - r["latitudeDeg"]), abs(west - r["westLongitudeDeg"])) * np.radians(1) * radii(JUPITER)[0]))
    judge(max(h for h, _ in off) < 1 and max(p for _, p in off) < 1, f"the fall, every 10 s: at most {max(h for h, _ in off):.3f} km from the sensors' height and {max(p for _, p in off):.3f} km from the calculated place with the wind")
    worst = {}
    for r in doc["moons"]:
        error = float(np.linalg.norm(evaluate(tracks[r["id"]], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]]))
        worst[r["id"]] = max(worst.get(r["id"], 0), error)
    judge(all(e <= 1.5 * (FIT_CRUISE_KM if b in ASTEROIDS else FIT_NEAR_KM) for b, e in worst.items()), "from Horizons at most: " + ", ".join(f"{NAMES[b]} {e:.2f} km" for b, e in worst.items()))
    for e in doc["events"]:
        body, track = e["body"], tracks[GALILEO]

        def position(times):
            return np.array([evaluate(track, jd_of(t))[0] - (evaluate(tracks[body], jd_of(t))[0] if body in MOON_KM else 0) for t in times])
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
