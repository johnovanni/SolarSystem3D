"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/cassini.paths: Cassini from launch to its end in Saturn, and Huygens to the ground of Titan.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_cassini_paths.py fetch|build|reference|check

fetch      downloads NASA's files, the Huygens tables, and the positions JPL Horizons has, into tools/missions/.cache/ (files there are kept)
build      joins the pieces, sets Huygens on its landing place, fits them, and writes cassini.paths and the top of CASSINI-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references, with the landing place and with the app's own planets

The file format is described in build_paths.py, whose parts are used here. All times inside are seconds past J2000 TDB.
Places on Titan and heights above Saturn use the rotations and radii of AstroCore, so the tool and the app agree.
"""
import array, copy, functools, hashlib, json, os, random, re, sys, time, urllib.parse, urllib.request

import numpy as np
import spiceypy as sp

import build_paths as base
from build_paths import (AGENT, CALCULATED, DAY, EARTH, EVENT_HEADING, NAIF, ROOT, SUN, TRACKED, evaluate, fit, jd_of, pack, piece_at,
                         read_paths, seconds, t_of, text_of)

KERNELS, HORIZONS = os.path.join(base.CACHE, "cassini-kernels"), os.path.join(base.CACHE, "cassini-horizons")
PATHS, CREDITS = os.path.join(base.OUT, "cassini.paths"), os.path.join(base.OUT, "CASSINI-CREDITS.md")
REFERENCE = os.path.join(os.path.dirname(base.REFERENCE), "cassini-reference.json")
ASTROCORE = os.path.join(ROOT, "external", "AstroCore", "src", "AstroCore", "Bodies")

CASSINI, HUYGENS = -82, -150
VENUS, JUPITER, SATURN, TITAN, PHOEBE = 299, 599, 699, 606, 609
LABELS = base.LABELS
CRAFT = {CASSINI: "Cassini", HUYGENS: "Huygens"}
NAMES = {SUN: "Sun", VENUS: "Venus", EARTH: "Earth", JUPITER: "Jupiter", SATURN: "Saturn", 601: "Mimas", 602: "Enceladus", 603: "Tethys",
         604: "Dione", 605: "Rhea", TITAN: "Titan", 607: "Hyperion", 608: "Iapetus", PHOEBE: "Phoebe"}
MOONS = [601, 602, 603, 604, 605, TITAN, 607, 608, PHOEBE]
MOON_KM = {TITAN: 100_000}                   # a moon gets a track for every pass of Cassini within this, or 50,000 km
OTHER_MOON_KM, MOON_DAYS = 50_000, 1
HUYGENS_TITAN = ("2004-12-24", "2005-01-16")   # Titan's track also covers Huygens' flight and the days around it (TDB)

PDS_SPK = "pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/"
OPS_SPK = "CASSINI/kernels/spk/"
DTWG = "https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/"
LAUNCH, INNER, OUTER = "co_1997288_97318_launch_v1.bsp", "co_1997319_99311_i_cru_v1.bsp", "co_1999312_01066_o_cru_v1.bsp"
APPROACH, COAST = "041014R_SCPSE_01066_04199.bsp", "050214R_SCPSE_04336_05015.bsp"
ENTRY_TABLE, DESCENT_TABLE, OLD_TITAN = "HUY_DTWG_ENTRY_EME2000_POS.TAB", "HUY_DTWG_DESCENT_POS.TAB", "050214_PCK.TXT"
LEAPS, SHAPES, HORIZONS_SOURCE = "naif0012.tls", "pck00011.tpc", "JPL Horizons"
# file: where it is, SHA-256, what its own notes say (None for files that only describe another one)
DOWNLOADS = {
    LEAPS: (NAIF + "generic_kernels/lsk/", "678e32bdb5a744117a467cd9601cd6b373f0e9bc9bbde1371d5eee39600a039b", None),
    SHAPES: (NAIF + "generic_kernels/pck/", "3dff7b1dbeceaa01f25467767d3fa25816051c85d162d1edf04acb310ee28bb1", None),
    LAUNCH: (NAIF + PDS_SPK, "b4758f013b20189a75cad7d99458bd98a31c0b2a5bf7723fc5134480500694ea",
             '`PRODUCT_VERSION_TYPE = ACTUAL`. Its notes: "created by merging regular reconstructed SPK files"; '
             '"contained only reconstructed trajectories". Made from 000331R_SK_LP0_V1P32, whose notes say "Final, archival trajectory '
             'reconstruction for Cassini for the period from Launch to Venus 1" (March 31, 2000).'),
    "co_1997288_97318_launch_v1.lbl": (NAIF + PDS_SPK, "431ed2c97dd5e3a196679560d78e33fdb930914ece7d2fe9eb97051767dbf8b2", None),
    INNER: (NAIF + PDS_SPK, "45fc9a410c08f607f365241d0ae2fdee6773ffe6881624079fac010766843a58",
            "`PRODUCT_VERSION_TYPE = ACTUAL`; as the launch file. Made from four reconstructions, by the merge log inside it: "
            '000331R_SK_LP0_V1P32; 000331RB_SK_V1P32_V2P12 (Venus 1 to Venus 2); 000331R_SK_V2P12_EP15 ("Final, archival trajectory '
            'reconstruction ... Venus 2 to Earth"); and 010420R_SCPSE_EP1_JP83 ("Final, archival trajectory reconstruction for Cassini for '
            'the period from Earth flyby plus one day to Jupiter plus 83 days", April 20, 2001).'),
    "co_1997319_99311_i_cru_v1.lbl": (NAIF + PDS_SPK, "6cae3ba19185e26e7670908b0d68c31505dd6c743751291e11403a119dce5735", None),
    OUTER: (NAIF + PDS_SPK, "d7ce174e8e46732b91580ae0ba6d3a2a05bb3213e09946993044abcab66eea50",
            "`PRODUCT_VERSION_TYPE = ACTUAL`. Made from 010420R_SCPSE_EP1_JP83 alone, with its reconstructed data arc "
            '"19 AUGUST 1999 02:04:30 UTC" to "23 MARCH 2001 04:10:30 UTC".'),
    "co_1999312_01066_o_cru_v1.lbl": (NAIF + PDS_SPK, "d9475f23702977c499a501c50b8ecbefad37c9a04c3ce94c2c92e3dc563d0b18", None),
    APPROACH: (NAIF + PDS_SPK, "2447d3ae4fb4ae19ef169b86a8515b84ce3aedf12abcb6c29c3a41a93cdf071d",
               '`PRODUCT_VERSION_TYPE = "RECONSTRUCTION"` (NAV team, 2004-10-14); "Post-Jupiter Through Saturn Approach Reconstruction"; '
               'reconstructed data arc "28 February 2001 19:50 ET" to "12 August 2004 22:10 ET"; the orbit insertion burn modeled ("altered SOI '
               'model - fixed duration at AACS\' value"). Planets: "Based on DE410; updated in OD solution"; moons: "Based on sat178".'),
    "041014R_SCPSE_01066_04199.lbl": (NAIF + PDS_SPK, "1423a9dfe67042cca5d1cc1b9b327c446ac9968086c786faf89323d28f9b8afc", None),
    "041014R_SCPSE_01066_04199.bsp.lbl": (NAIF + OPS_SPK, "a19981abbdba300bcf15373c9ba2fd1e0bb67f7742a133eac0f131a0e8a83de7", None),
    COAST: (NAIF + PDS_SPK, "4c13a20e1efd17a38d36d036628268032181c78d0bfd72959803ff3c129ad161",
            '`PRODUCT_VERSION_TYPE = "RECONSTRUCTION"` (NAV team, February 14, 2005); "Ta + Apo to Tc + 2 Reconstruction Delivery". The probe '
            '(-150) from 2004-11-24 to "2005 JAN 14 09:06:56.706" ET; "2-way Doppler and Range through 16-JAN-2005 09:55"; '
            '"4 WA Probe opnavs" and "2 NA Probe opnavs"; "Separation modeled as an impulsive maneuver".'),
    "050214R_SCPSE_04336_05015.lbl": (NAIF + PDS_SPK, "59f03f089b41c2b5b9d55ce86704ad2bc258f6a9799652c8c74b0c2e5053397b", None),
    "050214R_SCPSE_04336_05015.bsp.lbl": (NAIF + OPS_SPK, "8b309f91206110a1ee06eae8548acf294b41369ab1b918a13747c7a320d225f4", None),
    ENTRY_TABLE: (DTWG + "DATA/", "5ec4dc69cce5774a8f1c4650f28ed35cfc797ff72f27037d18415794865d3d49",
                  '"Reconstructed probe position during entry in Inertial EME2000 cartesian coordinates", "Titan centered" (DTWG team, '
                  "B. Kazeminejad, 2006-03-27). Data set HP-SSA-DTWG-6-TRAJECTORY-V1.0."),
    "HUY_DTWG_ENTRY_EME2000_POS.LBL": (DTWG + "DATA/", "136c5485aaa46c88ee7aa8fe64edd79018ce5b1d6437059aa7d35f4fa1bcf610", None),
    DESCENT_TABLE: (DTWG + "DATA/", "51a138950d221ce14b7cb827a95563380da67afed2bb5199b082ea89f0c9ab66",
                    '"Reconstructed probe position during descent in Titan fixed spherical coordinates": altitude "with respect to the reference '
                    'sphere of 2575 km from planet center", "west longitude", latitude (DTWG team, 2006-07-10).'),
    "HUY_DTWG_DESCENT_POS.LBL": (DTWG + "DATA/", "22465cf9aeb52c63027100e9f43e26b97fca98af19a5c68f2ee8fc3c8856635f", None),
    OLD_TITAN: (DTWG + "GEOMETRY/", "bb653685c49734f38696975a4275843a8e503d6fbcd99df9869dbe232170b779",
                "The rotation of Titan the tables were made with: pole RA 36.41 - 0.036T + 2.66 sin S7, Dec 83.94 - 0.004T - 0.30 cos S7, "
                "W = 189.64 + 22.5769768d - 2.64 sin S7 (IAU 2000), radius 2575 km."),
    "DATASET.CAT": (DTWG + "CATALOG/", "364603b913a0d9eef835b5fa827442304ab1292cda4bb7c631bd2727356c30ef", None)}

# Where each source of Cassini's path starts (TDB, the nearest change of segment in NASA's files), its file, and what that part was made from
SOURCES = [(None, LAUNCH, "000331R_SK_LP0_V1P32"), ("1997-11-15T00:00:00", INNER, "000331R_SK_LP0_V1P32"),
           ("1998-05-28T21:23:04", INNER, "000331RB_SK_V1P32_V2P12"), ("1999-07-06T16:01:04", INNER, "000331R_SK_V2P12_EP15"),
           ("1999-08-19T02:00:00", INNER, "010420R_SCPSE_EP1_JP83"), ("1999-11-08T00:00:00", OUTER, "010420R_SCPSE_EP1_JP83"),
           ("2001-03-07T12:00:00", APPROACH, "041014R_SCPSE_01066_04199"), ("2004-07-01T14:00:00", HORIZONS_SOURCE, "180628RU_SCPSE_04183_17258")]
CASSINI_END = "2017-09-15T10:32:00"          # UTC: the last signal, at Saturn
# Where the path is stored from a planet's center (TDB). The first days are from Earth's.
WINDOWS = [(VENUS, "1998-04-24", "1998-04-28"), (VENUS, "1999-06-22", "1999-06-26"), (EARTH, "1999-08-16", "1999-08-19T02:00:00"),
           (JUPITER, "2000-12-01", "2001-01-31"), (SATURN, "2004-06-01", None)]
EARTH_DAYS, EASE_DAYS = 3, 30
SEPARATION = "2004-12-25T02:00:00"           # UTC; Huygens' path starts here, where it leaves Cassini in NASA's file
LANDING = (-10.573, 167.665)                 # planetocentric latitude and east longitude on today's map of Titan (EGU2015-162-2)
DESCENT_KM, LOW_KM = 150.0, 1500.0           # the move onto the landing place starts here; below this the path is fitted more closely
MAX_SITE_KM, MAX_SOLID_KM, MAX_TOUCHDOWN_KM = 2.0, 1_000, 1.0
FIT_CRUISE_KM, FIT_NEAR_KM, FIT_LOW_KM = 10.0, 1.0, 0.1
CHECK_JOINT_KM, CHECK_SITE_KM, CHECK_PUBLISHED, MAX_BYTES = 50.0, 1.0, 0.01, 3_000_000
RANDOM_DATES, SEED = 20, 20261217
# Closest approaches whose published height the sources do not meet within 1%: (body, around) and where the disagreement is written down
KNOWN = {}

# JPL Horizons: Cassini from Saturn every 10 minutes, and every 20 seconds where that is not enough; the moons every hour
COARSE_STEP, DENSE_STEP, END_STEP, MOON_STEP, CHUNK = 600, 20, 10, 3600, 40_000
FLAG_KMS, DENSE_MARGIN = 5e-5, 3600          # speed that 10-minute samples miss by more than this (km/s) gets samples every 20 s, an hour around
TOUR_START, MOON_START, MOON_END = "2004-07-01T14:00:00", "2004-05-29", "2017-09-18"

# Closest approaches in the plan's events table: craft, body, around (UTC), published height km, where it is published, and whether the
# events table states the distance (then the height must be met within 1%). Heights are above the body's IAU shape in pck00011, at the point
# below the craft: a sphere for Venus, the 1-bar ellipsoids of Jupiter and Saturn, Earth's ellipsoid, three axes for Phoebe, Titan, Enceladus.
EVENTS = [(CASSINI, VENUS, "1998-04-26T13:45", 284, "PDS MISSION.CAT (https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/CATALOG/MISSION.CAT)", True),
          (CASSINI, VENUS, "1999-06-24T20:30", 603, "NASA, 602.6 km at 20:29:55 UTC as quoted in a search; "
           "https://solarsystem.nasa.gov/news/12190/cassini-completes-second-venus-flyby has about 600 km", True),
          (CASSINI, EARTH, "1999-08-18T03:28", 1171, "https://www.jpl.nasa.gov/news/cassini-successfully-completes-flyby-of-earth/", True),
          (CASSINI, JUPITER, "2000-12-30T10:05", 9_700_000,
           "https://science.nasa.gov/missions/cassini/cassini-celebrates-10-years-since-jupiter-encounter/ (from the cloud tops)", True),
          (CASSINI, PHOEBE, "2004-06-11T19:33", 2068, "https://www.jpl.nasa.gov/news/cassini-makes-close-observations-of-phoebe/", False),
          (CASSINI, SATURN, "2004-07-01T02:38", 19_980,
           "https://science.nasa.gov/resource/saturn-arrival-a-guide-to-saturn-orbit-insertion/ (above the cloud tops)", False),
          (CASSINI, TITAN, "2004-10-26T15:30", 1174, "https://science.nasa.gov/missions/cassini/titan-flyby-a-t-a-oct-26-2004/", True),
          (CASSINI, 602, "2005-07-14T19:55", 175, "https://www.jpl.nasa.gov/images/pia07723-enceladus-the-plot-thickens/", False),
          (CASSINI, TITAN, "2006-07-22T00:25", 950, "https://science.nasa.gov/missions/cassini/titan-flyby-t-16-july-22-2006-utc/", False),
          (CASSINI, 602, "2015-10-28T15:22", 49, "https://www.jpl.nasa.gov/news/deepest-ever-dive-through-enceladus-plume-completed/", True),
          (CASSINI, TITAN, "2017-04-22T06:08", 979, "https://www.jpl.nasa.gov/news/cassini-completes-final-and-fateful-titan-flyby/", False),
          (CASSINI, SATURN, "2017-04-26T09:03", 3000,
           "https://www.jpl.nasa.gov/news/nasa-spacecraft-dives-between-saturn-and-its-rings/ (about 3,000 km from the cloud tops)", False)]


# ---- times

def utc(text):
    leaps()
    return sp.str2et(text)


def utc_text(t, digits=0):
    leaps()
    return sp.et2utc(t, "ISOC", digits) + "Z"


def t_text(t):
    """A TDB time as Horizons reads it, to the millisecond."""
    return (base.datetime.datetime(2000, 1, 1, 12) + base.datetime.timedelta(seconds=float(t))).strftime("%Y-%m-%d %H:%M:%S.%f")[:-3]


# ---- NASA's files, through SPICE

_loaded = None


def leaps():
    if _loaded is None:
        load()


def load(*files):
    """Makes these the only files SPICE has open, with the leap seconds, and today's shapes and rotations of the bodies (not with the
    old rotation of Titan, which would mix with them)."""
    global _loaded
    if _loaded == files:
        return
    sp.kclear()
    sp.furnsh(os.path.join(KERNELS, LEAPS))
    if OLD_TITAN not in files:
        sp.furnsh(os.path.join(KERNELS, SHAPES))
    for file in files:
        sp.furnsh(os.path.join(KERNELS, file))
    _loaded = files


@functools.lru_cache
def span_of(file, body):
    window = sp.spkcov(os.path.join(KERNELS, file), body)
    return window[0], window[-1]


@functools.lru_cache
def segment_edges(file, body):
    """Every start and end of the file's segments for a body."""
    handle = sp.dafopr(os.path.join(KERNELS, file))
    sp.dafbfs(handle)
    edges = set()
    while sp.daffna():
        times, ids = sp.dafus(sp.dafgs(), 2, 6)
        if ids[0] == body:
            edges |= {times[0], times[1]}
    sp.dafcls(handle)
    return sorted(edges)


def native(file, body, center, t, first, last):
    """Straight from NASA's file, from the center as the file has it. Within a millisecond of the ends of a part, where the file goes
    over to another solution, it carries the position on at the speed it had."""
    load(file)
    out = np.empty((len(t), 3))
    for i, s in enumerate(np.atleast_1d(t)):
        if not first - 0.01 <= s <= last + 0.01:
            raise SystemExit(f"{file} is not used at {text_of(s)}")
        inside = min(max(s, first + 0.001), last - 0.001)
        state = sp.spkgeo(body, inside, "ECLIPJ2000", center)[0]
        out[i] = state[:3] + state[3:] * (s - inside)
    return out


TO_ECLIPTIC = sp.pxform("J2000", "ECLIPJ2000", 0.0)


# ---- rotations and shapes, read from AstroCore

def app_rotation(name):
    """The numbers of a body's rotation, read from AstroCore's own source: three polynomials and the periodic terms."""
    text = open(os.path.join(ASTROCORE, "IauRotationElements.cs"), encoding="utf-8").read()
    text = text[text.index(f"IauRotationElements {name} {{"):]
    text = text[:text.index("]);")].replace(" / DaysPerCentury", "/36525")
    numbers = lambda kind: [[float(a) / (float(b) if b else 1) for a, _, b in re.findall(r"(-?[\d.]+)(/([\d.]+))?", line)]
                            for line in re.findall(kind + r"\((.*?)\)", text)]
    polynomials, terms = numbers("new Polynomial"), np.array(numbers("new PeriodicTerm")).reshape(-1, 6)
    if len(polynomials) != 3 or len(terms):
        raise SystemExit(f"AstroCore's rotation of {name} is not written as this tool expects.")
    return polynomials


def app_radii(name):
    """Equatorial and polar radius in km, from AstroCore's own source."""
    text = open(os.path.join(ASTROCORE, "BodyConstants.cs"), encoding="utf-8").read()
    found = re.search(rf'"{name.lower()}" => \(([\d.]+), ([\d.]+)\)', text)
    return float(found.group(1)), float(found.group(2))


ROTATIONS = {TITAN: app_rotation("Titan"), SATURN: app_rotation("Saturn")}
RADII = {TITAN: app_radii("Titan"), SATURN: app_radii("Saturn")}


def axes(pole_ra, pole_dec, spin):
    """Rotation from the J2000 ecliptic to axes given by a pole and a prime meridian (degrees, IAU way)."""
    return sp.eul2m(*np.radians([spin, 90 - pole_dec, 90 + pole_ra]), 3, 1, 3) @ TO_ECLIPTIC.T


def body_axes(body, t):
    """Rotation from the J2000 ecliptic to the ground of Titan or Saturn, as AstroCore turns it."""
    (alpha, delta, w), d = ROTATIONS[body], t / DAY
    value = lambda p, x: p[0] + p[1] * x + p[2] * x * x
    return axes(value(alpha, d / 36525), value(delta, d / 36525), value(w, d))


def height(body, t, km):
    """Height above the body's ellipsoid, from its center in the J2000 ecliptic."""
    equator, pole = RADII[body]
    return float(sp.recgeo(body_axes(body, t) @ km, equator, (equator - pole) / equator)[2])


def on_ground(latitude, longitude, body=TITAN):
    """A place on the ellipsoid, from planetocentric latitude and east longitude, in axes that turn with the body."""
    equator, pole = RADII[body]
    latitude, longitude = np.radians([latitude, longitude])
    radius = equator * pole / np.hypot(pole * np.cos(latitude), equator * np.sin(latitude))
    return radius * np.array([np.cos(latitude) * np.cos(longitude), np.cos(latitude) * np.sin(longitude), np.sin(latitude)])


def passing(level, position, km, start, end):
    """When a path comes down through a height (level gives the height of a time and position). Higher at the start, lower at the end."""
    if not level(start, position(start)) > km > level(end, position(end)):
        raise SystemExit(f"The path does not come down through {km} km between {text_of(start)} and {text_of(end)}")
    while end - start > 1e-4:
        middle = (start + end) / 2
        start, end = (middle, end) if level(middle, position(middle)) > km else (start, middle)
    return end


# ---- positions at even steps, from Horizons

class Samples:
    """Ten-point Lagrange interpolation of evenly spaced positions. Near the ends it uses the outermost ten samples."""
    def __init__(self, data):
        self.t, self.km, self.speed = t_of(data[:, 0]), data[:, 1:4], data[:, 4:7] if data.shape[1] > 4 else None
        self.start, self.end, self.step = self.t[0], self.t[-1], (self.t[-1] - self.t[0]) / (len(self.t) - 1)
        if np.abs(self.t - (self.start + self.step * np.arange(len(self.t)))).max() > 2e-3:
            raise SystemExit("Horizons' samples are not evenly spaced")

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        if t.min() < self.start - 1.01 or t.max() > self.end + 1.01:
            raise SystemExit(f"No samples at {text_of(t.min())} to {text_of(t.max())}")
        u = (t - self.start) / self.step
        first = np.clip(np.floor(u).astype(int) - 4, 0, len(self.km) - 10)
        u, out = u - first, 0
        for i in range(10):
            out = out + np.prod([(u - j) / (i - j) for j in range(10) if j != i], axis=0)[:, None] * self.km[first + i]
        return out

    def speed_error(self):
        """How far the speed of the interpolated path is from Horizons' own speed, at each sample: (times, km/s)."""
        inner = np.arange(5, len(self.t) - 5)
        t, h = self.t[inner], 0.05 * self.step
        return t, np.linalg.norm((self.at(t + h) - self.at(t - h)) / (2 * h) - self.speed[inner], axis=1)


class Mosaic:
    """Several series of samples: at each time the finest one that holds it in its inside, else the finest that holds it at all."""
    def __init__(self, parts):
        self.parts = sorted(parts, key=lambda p: (p.step, p.start))
        self.starts, self.ends = np.array([p.start for p in self.parts]), np.array([p.end for p in self.parts])
        self.inside = 4.5 * np.array([p.step for p in self.parts])

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        if len(t) > 5000:
            return np.vstack([self.at(t[k:k + 5000]) for k in range(0, len(t), 5000)])
        chosen = np.full(len(t), -1)
        for margin in (self.inside, np.full(len(self.parts), -1.01)):
            holds = (self.starts + margin <= t[:, None]) & (t[:, None] <= self.ends - margin)
            chosen = np.where((chosen < 0) & holds.any(axis=1), np.argmax(holds, axis=1), chosen)
        if (chosen < 0).any():
            raise SystemExit(f"No samples at {text_of(t[chosen < 0][0])}")
        out = np.empty((len(t), 3))
        for k in np.unique(chosen):
            out[chosen == k] = self.parts[k].at(t[chosen == k])
        return out


def horizons(body, center, start, end, steps, speed):
    """One Horizons vector request: rows of [jd, x, y, z(, vx, vy, vz)] in km and km/s, J2000 ecliptic, TDB, evenly spaced."""
    query = dict(format="text", COMMAND=f"'{body}'", CENTER=f"'500@{center}'", EPHEM_TYPE="VECTORS", VEC_TABLE="'2'" if speed else "'1'",
                 REF_PLANE="'ECLIPTIC'", REF_SYSTEM="'ICRF'", OUT_UNITS="'KM-S'", CSV_FORMAT="YES", OBJ_DATA="NO",
                 START_TIME=f"'{t_text(start)}'", STOP_TIME=f"'{t_text(end)}'", STEP_SIZE=f"'{steps}'")
    for attempt in range(6):
        try:
            text = urllib.request.urlopen(urllib.request.Request(base.API + "?" + urllib.parse.urlencode(query), headers=AGENT),
                                          timeout=600).read().decode()
            break
        except OSError as e:
            print(f"  Horizons: {e}; trying again", flush=True)
            time.sleep(10 * (attempt + 1))
    else:
        raise SystemExit("Horizons does not answer")
    time.sleep(1)
    if "$$SOE" not in text:
        raise SystemExit(f"Horizons gave no data for {body}: {text[-600:]}")
    head, rest = text.split("$$SOE")
    for need in ("Ecliptic of J2000.0", "KM-S", "TDB", "GEOMETRIC"):
        if need not in head:
            raise SystemExit(f"Horizons header for {body} lacks '{need}'")
    columns = 7 if speed else 4
    rows = np.array([[float(r[0])] + [float(x) for x in r[2:columns + 1]] for r in (l.split(",") for l in rest.split("$$EOE")[0].strip().splitlines())])
    if len(rows) != steps + 1 or abs(t_of(rows[0, 0]) - start) > 2e-3 or abs(t_of(rows[-1, 0]) - end) > 2e-3:
        raise SystemExit(f"Horizons did not give the times asked for ({body} from {t_text(start)})")
    source = re.sub(r"\s+", " ", re.search(r"Target body name:\s*(.*)", head).group(1)).strip()
    return rows, source


def series_file(name):
    return os.path.join(HORIZONS, name + ".f64")


def fetch_series(name, body, center, start, end, step, speed):
    """Fetches evenly spaced positions once, in pieces Horizons accepts, and keeps them in the cache."""
    path = series_file(name)
    if not os.path.exists(path):
        steps, rows = round((end - start) / step), []
        for first in range(0, steps, CHUNK):
            got, source = horizons(body, center, start + first * step, start + min(first + CHUNK, steps) * step, min(CHUNK, steps - first), speed)
            rows.append(got if not rows else got[1:])
            print(f"  {name}: {t_text(start + first * step)}, {len(got)} samples", flush=True)
        with open(path + ".part", "wb") as f:
            array.array("d", np.vstack(rows).ravel().tolist()).tofile(f)
        os.replace(path + ".part", path)
        with open(path[:-4] + ".source.txt", "w", encoding="utf-8") as f:
            f.write(source)
    return series(name, speed)


@functools.lru_cache(maxsize=None)
def series(name, speed):
    return Samples(np.fromfile(series_file(name)).reshape(-1, 7 if speed else 4))


def tour_times():
    """Start and end, TDB, of the part of Cassini's path that comes from Horizons."""
    return seconds(TOUR_START), utc(CASSINI_END)


def coarse_and_extras():
    """The names and spans of Horizons' series of Cassini that do not depend on the others: every 10 minutes, the first two hours, the last
    hour and a half, and every 20 seconds from the end of the 10-minute samples to there."""
    start, end = tour_times()
    return [("cassini-coarse", start + COARSE_STEP, end - 9000, COARSE_STEP), ("cassini-start", start + 1, start + 7201, DENSE_STEP),
            ("cassini-end", end - 5400, end + 60, END_STEP),
            ("cassini-bridge", end - 12600, end - 3600, DENSE_STEP)]


def dense_windows(coarse):
    """Where the 10-minute samples miss Horizons' own speed by more than FLAG_KMS: an hour to each side, on a 20-second grid, joined when close."""
    t, error = coarse.speed_error()
    windows = []
    for s in t[error > FLAG_KMS]:
        a, b = s - DENSE_MARGIN, s + DENSE_MARGIN
        if windows and a <= windows[-1][1] + 2 * DENSE_MARGIN:
            windows[-1][1] = b
        else:
            windows.append([a, b])
    return [(a, a + DENSE_STEP * np.ceil((b - a) / DENSE_STEP)) for a, b in windows]


# Horizons' path is a chain of the navigation team's solutions, and where one gives way to the next it steps aside, by up to 118.5 km, within one of the 20-second
# samples: interpolated as it was, Cassini went there and back at up to 6 km/s to one side (SS-036). LEAST_STEP_KM: smaller steps are left as they are.
LEAST_STEP_KM, STEP_EASE_KM_S = 0.05, 0.002


def take_out_steps(parts, near, ease, finest):
    """Takes steps between two solutions out of series of samples that overlap, in place: before each the path is moved onto the solution after it, by a move that grows
    smoothly from nothing and adds at most 'ease' (km/s) to the speed. near: the steps to look for, seconds, or None for all over LEAST_STEP_KM. Only series sampled every
    'finest' seconds or oftener tell of steps, for there no solution misses what the speeds at the two ends of a sample's time make of it by over a few meters.
    Returns [(time, km, seconds)]."""
    steps = {}
    for s in parts:
        if s.step > finest + 1:
            continue
        miss = s.km[1:] - s.km[:-1] - (s.speed[1:] + s.speed[:-1]) / 2 * s.step
        for k in np.flatnonzero(np.linalg.norm(miss, axis=1) > LEAST_STEP_KM):
            t = float(s.t[k]) + s.step / 2
            if not any(abs(t - x) < 60 for x in steps) and (near is None or any(abs(t - x) < 1800 for x in near)):
                steps[t] = miss[k]
    out = []
    for t, km in sorted(steps.items()):
        size = float(np.linalg.norm(km))
        over = max(600.0, 1.5 * size / ease)
        for s in parts:
            u = (s.t - (t - over)) / over
            here = (u > 0) & (u < 1)
            s.km[here] += (u * u * (3 - 2 * u))[here][:, None] * km
            s.speed[here] += (6 * u * (1 - u) / over)[here][:, None] * km
        out.append((t, size, over))
    return out


@functools.lru_cache
def tour_and_steps():
    """Cassini from Saturn after 2004-07-01 14:00 TDB, from all of Horizons' series, and the steps taken out of it."""
    parts = [series(name, True) for name, *_ in coarse_and_extras()]
    parts += [series(f"cassini-dense-{a:.0f}", True) for a, b in dense_windows(parts[0])]
    parts = [copy.deepcopy(s) for s in parts]           # the series themselves stay as Horizons gave them: dense_windows goes by them
    steps = take_out_steps(parts, None, STEP_EASE_KM_S, DENSE_STEP)
    return Mosaic(parts), steps


def tour():
    return tour_and_steps()[0]


@functools.lru_cache
def moon(body):
    return series(f"moon-{body}", False)


# ---- the Huygens tables

@functools.lru_cache
def table_rows(name):
    """The rows of a DTWG table: (ET, km from Titan's center in the J2000 ecliptic). The descent table is turned into space with the
    rotation of Titan it was made with."""
    rows = np.loadtxt(os.path.join(KERNELS, name), usecols=(0, 3, 4, 5) if name == ENTRY_TABLE else (0, 4, 5, 6))
    if name == ENTRY_TABLE:
        return rows[:, 0], rows[:, 1:] @ TO_ECLIPTIC.T
    load(OLD_TITAN)
    return rows[:, 0], np.array([sp.pxform("IAU_TITAN", "ECLIPJ2000", t) @ sp.latrec(2575 + up, np.radians(-west), np.radians(latitude))
                                 for t, up, west, latitude in rows])


class Table:
    """Four-point Lagrange interpolation between the rows of a table."""
    def __init__(self, name):
        self.t, self.km = table_rows(name)
        self.start, self.end = self.t[0], self.t[-1]

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        if t.min() < self.start - 1e-3 or t.max() > self.end + 1e-3:
            raise SystemExit(f"The table does not reach {text_of(t.min())} to {text_of(t.max())}")
        first = np.clip(np.searchsorted(self.t, t) - 2, 0, len(self.t) - 4)
        out = 0
        for i in range(4):
            w = np.prod([(t - self.t[first + j]) / (self.t[first + i] - self.t[first + j]) for j in range(4) if j != i], axis=0)
            out = out + w[:, None] * self.km[first + i]
        return out


# ---- the paths

_app = None


def app_planet(body, t):
    """A planet from the Sun, as the app has it (AstroCore's own file), in km."""
    global _app
    _app = _app or base.app_planets()
    return np.array([_app(body, jd_of(s)) for s in np.atleast_1d(t)])


def center_from_sun(center, t):
    if center == SUN:
        return 0
    if center == TITAN:
        return moon(TITAN).at(t) + app_planet(SATURN, t)
    return app_planet(center, t)


class Stretch(base.Stretch):
    """Part of a path with one source, label and center, and the corrections that join it to its neighbors."""
    def __init__(self, craft, start, end, file, origin, center, source):
        super().__init__(craft, start, end, file, TRACKED, center)
        self.origin, self.source = origin, source

    def from_sun(self, t):
        return self.at(t) + center_from_sun(self.center, t)

    def moved(self, t):
        """How far the corrections move the path at a time."""
        return float(np.linalg.norm(self.at(t) - self.source(np.atleast_1d(t))))


@functools.lru_cache
def source_starts():
    """The start of each of Cassini's sources, TDB: the change of segment in NASA's files nearest to the time in SOURCES."""
    load()
    starts = [span_of(LAUNCH, CASSINI)[0]]
    for (when, file, _), (_, before, _) in zip(SOURCES[1:], SOURCES):
        if file == HORIZONS_SOURCE:                  # where Horizons goes over from its forecast to the reconstruction
            starts.append(seconds(when))
            continue
        edges =[e for f in (before, file) if f != HORIZONS_SOURCE for e in segment_edges(f, CASSINI)]
        nearest = min(edges, key=lambda e: abs(e - seconds(when)))
        if abs(nearest - seconds(when)) > 2:
            raise SystemExit(f"No change of segment near {when} in {before} or {file}")
        starts.append(nearest)
    return starts + [utc(CASSINI_END)]


def cassini():
    starts = source_starts()
    snap = lambda t: min(starts, key=lambda s: abs(s - t)) if min(abs(s - t) for s in starts) < 2 else t     # a window that ends where a source does
    windows = [(EARTH, starts[0], starts[0] + EARTH_DAYS * DAY)] + [(p, snap(seconds(a)), snap(seconds(b)) if b else starts[-1]) for p, a, b in WINDOWS]
    out = []
    for (_, file, origin), a, b in zip(SOURCES, starts, starts[1:]):
        cuts = sorted({a, b} | {t for _, s, e in windows for t in (s, e) if a < t < b})
        for s, e in zip(cuts, cuts[1:]):
            center = next((p for p, ws, we in windows if ws <= s and e <= we), SUN)
            if file == HORIZONS_SOURCE:
                source = lambda t: tour().at(t)
            else:
                source = functools.partial(lambda file, center, a, b, t: native(file, CASSINI, center, t, a, b), file, center, a, b)
            out.append(Stretch(CASSINI, s, e, file, origin, center, source))
    return out


def huygens():
    """Huygens from its separation to touchdown, and the corrections that set it on the landing place."""
    separation, entry = utc(SEPARATION), span_of(COAST, HUYGENS)[1]
    first, second = Table(ENTRY_TABLE), Table(DESCENT_TABLE)
    if abs(first.start - entry) > 1e-3:
        raise SystemExit(f"The entry table starts {first.start - entry:.3f} s from the end of {COAST}")
    path = [Stretch(HUYGENS, separation, entry, COAST, COAST[:-4], TITAN, lambda t: native(COAST, HUYGENS, TITAN, t, separation, entry)),
            Stretch(HUYGENS, entry, first.end, ENTRY_TABLE, ENTRY_TABLE, TITAN, first.at),
            Stretch(HUYGENS, first.end, second.end, DESCENT_TABLE, DESCENT_TABLE, TITAN, second.at)]
    return path, land(path)


def site_check():
    """Step 2: the last row of the descent, turned into space with the old rotation of Titan, then onto AstroCore's. Returns the place
    (latitude, east longitude) and its distance along the ground from the published one."""
    times, km = table_rows(DESCENT_TABLE)
    ground = body_axes(TITAN, times[-1]) @ km[-1]
    _, longitude, latitude = sp.reclat(ground)
    place = (float(np.degrees(latitude)), float(np.degrees(longitude)) % 360)
    away = float(np.linalg.norm(ground)) * sp.vsep(ground, on_ground(*LANDING))
    print(f"Huygens' touchdown in the table, on AstroCore's Titan: {-place[0]:.4f} S, {place[1]:.4f} E ({360 - place[1]:.4f} W); "
          f"{away:.3f} km along the ground from {-LANDING[0]} S, {LANDING[1]} E")
    if away > MAX_TOUCHDOWN_KM:
        raise SystemExit(f"Over {MAX_TOUCHDOWN_KM} km: stop.")
    return place, away


def land(path):
    """Step 3: moves the end of the descent onto the landing place on Titan's ellipsoid, nothing at 150 km up and all of it at touchdown.
    Returns what was corrected, and when Huygens passes 150 km."""
    coast, first, last = path
    down = last.end
    level = lambda t, km: height(TITAN, t, km)
    above = passing(level, lambda t: first.source(np.array([t]))[0], DESCENT_KM, first.start, first.end)
    km = body_axes(TITAN, down).T @ on_ground(*LANDING) - last.source(np.array([down]))[0]
    size = float(np.linalg.norm(km))
    for s in (first, last):
        s.offsets.append((down, -1, down - above, km))
    found = dict(craft=HUYGENS, jdTdb=jd_of(down), date=text_of(down), label=TRACKED, onto=None, km=size, days=(down - above) / DAY,
                 after=False, file=f"{ENTRY_TABLE} and {DESCENT_TABLE}", ontoFile="landing place", ontoCenter=TITAN)
    print(f"Huygens is moved {size:.3f} km onto the landing place at touchdown, from {DESCENT_KM:.0f} km up ({utc_text(above, 1)})")
    if size > MAX_SITE_KM:
        raise SystemExit(f"Over the {MAX_SITE_KM} km limit for the landing: stop.")
    return found, above


def join(path):
    """Moves stretches so that they meet. A Sun-centered one bends to a planet-centered one; otherwise an earlier one to a later one.
    Returns what was corrected, and every jump where a source meets the next."""
    found, jumps = [], []
    for a, b in zip(path, path[1:]):
        t = a.end
        bent, kept = ((a, b) if a.center == SUN else (b, a)) if (a.center == SUN) != (b.center == SUN) else (a, b)
        km = (kept.from_sun(t) - bent.from_sun(t))[0]
        size = float(np.linalg.norm(km))
        if a.origin != b.origin or a.file != b.file:
            jumps.append(dict(craft=a.craft, date=text_of(t), jdTdb=jd_of(t), before=f"{a.file} ({a.origin})", after=f"{b.file} ({b.origin})", km=size))
        if size < 1e-2:
            continue
        fade = min(EASE_DAYS * DAY, (bent.end - bent.start) / 2)
        bent.offsets.append((t, 1 if bent is b else -1, fade, km))
        found.append(dict(craft=bent.craft, jdTdb=jd_of(t), date=text_of(t), label=TRACKED, onto=TRACKED, km=size, days=fade / DAY, after=bent is b,
                          file=f"{bent.file} ({bent.origin})" if bent.file != bent.origin else bent.file,
                          ontoFile=f"{kept.file} ({kept.origin})" if kept.file != kept.origin else kept.file, ontoCenter=kept.center))
        if size > MAX_SOLID_KM:
            raise SystemExit(f"{found[-1]}: over the {MAX_SOLID_KM:,} km limit for a tracked piece: stop.")
    return found, jumps


@functools.lru_cache
def paths():
    """Both craft with their stretches, all corrections, the jumps between sources, and when Huygens passes 150 km."""
    path, (lift, above) = huygens()
    out, corrections, jumps = {CASSINI: cassini(), HUYGENS: path}, [], []
    for craft, stretches in out.items():
        found, between = join(stretches)
        corrections += found
        jumps += between
    return out, corrections + [lift, leave(out)], jumps, above


def leave(stretches):
    """Moves the start of Huygens' coast onto Cassini as stored, so that it comes out of Cassini at the separation. In NASA's file the two are
    at the same place then; the app has Cassini from Horizons and Titan from Horizons, which are a few km from that file's."""
    coast, t = stretches[HUYGENS][0], stretches[HUYGENS][0].start
    carrier = next(s for s in stretches[CASSINI] if s.start <= t <= s.end)
    km = (carrier.from_sun(t) - coast.from_sun(t))[0]
    fade = min(EASE_DAYS * DAY, (coast.end - coast.start) / 2)
    coast.offsets.append((t, 1, fade, km))
    found = dict(craft=HUYGENS, jdTdb=jd_of(t), date=text_of(t), label=TRACKED, onto=TRACKED, km=float(np.linalg.norm(km)), days=fade / DAY, after=True,
                 file=coast.file, ontoFile=f"Cassini at the separation ({carrier.origin})", ontoCenter=SATURN)
    if found["km"] > MAX_SOLID_KM:
        raise SystemExit(f"{found}: over the {MAX_SOLID_KM:,} km limit for a tracked piece: stop.")
    return found


def saturn_centered(t):
    """Cassini from Saturn, as its sources have it, for any time after 2004-06-01."""
    stretches = [s for s in paths()[0][CASSINI] if s.center == SATURN]
    if t.min() < stretches[0].start or t.max() > stretches[-1].end:
        raise SystemExit(f"Cassini is not stored from Saturn at {text_of(t.min())} to {text_of(t.max())}")
    out = np.empty((len(t), 3))
    for s in stretches:
        take = (t >= s.start) & (t <= s.end)
        if take.any():
            out[take] = s.source(t[take])
    return out


@functools.lru_cache
def passes():
    """Every pass of Cassini within a moon's distance: {moon: [(first, last)]} in TDB, found every 10 minutes."""
    start, end = seconds(WINDOWS[-1][1]), paths()[0][CASSINI][-1].end
    t = np.arange(start, end, COARSE_STEP)
    craft, found = saturn_centered(t), {}
    for body in MOONS:
        near = np.linalg.norm(craft - moon(body).at(t), axis=1) < MOON_KM.get(body, OTHER_MOON_KM)
        edges = np.flatnonzero(np.diff(np.r_[0, near.astype(int), 0]))
        found[body] = [(t[max(a - 1, 0)], t[min(b, len(t) - 1)]) for a, b in zip(edges[::2], edges[1::2])]
    return found


def moon_spans(body):
    """The spans of a moon's track: each pass and a day to each side, joined where they meet; for Titan also Huygens' days."""
    spans = sorted([(a - MOON_DAYS * DAY, b + MOON_DAYS * DAY) for a, b in passes()[body]]
                   + ([tuple(map(seconds, HUYGENS_TITAN))] if body == TITAN else []))
    out = []
    for a, b in spans:
        if out and a <= out[-1][1]:
            out[-1] = (out[-1][0], max(out[-1][1], b))
        else:
            out.append((a, b))
    return out


@functools.lru_cache
def titan_zones():
    """When Cassini is within 1,500 km of Titan's ground: [(start, end)], found to the second around every pass within 20,000 km."""
    zones = []
    for a, b in passes()[TITAN]:
        t = np.arange(a, b, COARSE_STEP)
        far = np.linalg.norm(saturn_centered(t) - moon(TITAN).at(t), axis=1)
        k = int(np.argmin(far))
        if far[k] > 20_000:
            continue
        fine = np.arange(max(t[k] - 3 * 3600, seconds(WINDOWS[-1][1])), min(t[k] + 3 * 3600, paths()[0][CASSINI][-1].end), 1.0)
        away = saturn_centered(fine) - moon(TITAN).at(fine)
        close = np.flatnonzero(np.linalg.norm(away, axis=1) < RADII[TITAN][0] + LOW_KM + 10)
        low = [i for i in close if height(TITAN, fine[i], away[i]) < LOW_KM]
        if len(low):
            zones.append((fine[low[0]] - 1, fine[low[-1]] + 1))
    return zones


def limit_parts(stretch):
    """The stretch, cut where it comes within 1,500 km of Titan's ground: [(start, end, limit of the fit in km)]."""
    if stretch.center == SUN:
        return [(stretch.start, stretch.end, FIT_CRUISE_KM)]
    if stretch.center == TITAN:
        position, level = lambda t: stretch.at(t)[0], lambda t, km: height(TITAN, t, km)
        if level(stretch.start, position(stretch.start)) <= LOW_KM:
            return [(stretch.start, stretch.end, FIT_LOW_KM)]
        low = passing(level, position, LOW_KM, stretch.start, stretch.end)
        return [(stretch.start, low, FIT_NEAR_KM), (low, stretch.end, FIT_LOW_KM)]
    if stretch.center != SATURN:
        return [(stretch.start, stretch.end, FIT_NEAR_KM)]
    cuts, at = [], stretch.start
    for a, b in titan_zones():
        a, b = max(a, stretch.start), min(b, stretch.end)
        if a < b:
            cuts += [(at, a, FIT_NEAR_KM), (a, b, FIT_LOW_KM)]
            at = b
    return [(a, b, k) for a, b, k in cuts + [(at, stretch.end, FIT_NEAR_KM)] if b > a]


# ---- the commands

def fetch():
    os.makedirs(KERNELS, exist_ok=True)
    os.makedirs(HORIZONS, exist_ok=True)
    for file, (folder, sha, _) in DOWNLOADS.items():
        path = os.path.join(KERNELS, file)
        for attempt in range(8):                     # the PDS Atmospheres server drops connections often
            if os.path.exists(path):
                break
            try:
                with urllib.request.urlopen(urllib.request.Request(folder + file, headers=AGENT), timeout=600) as r, open(path + ".part", "wb") as f:
                    f.write(r.read())
                os.replace(path + ".part", path)
            except OSError as e:
                print(f"  {file}: {e}; trying again", flush=True)
                time.sleep(5 * (attempt + 1))
            time.sleep(1)
        if hashlib.sha256(open(path, "rb").read()).hexdigest() != sha:
            raise SystemExit(f"{file} is not the file this tool was written for (its SHA-256 differs). Read its notes again.")
        print(f"{file}: {os.path.getsize(path):,} bytes")
    for name, start, end, step in coarse_and_extras():
        fetch_series(name, CASSINI, SATURN, start, end, step, True)
    windows = dense_windows(series("cassini-coarse", True))
    print(f"{len(windows)} stretches of Cassini's path need samples every {DENSE_STEP} s", flush=True)
    for a, b in windows:
        fetch_series(f"cassini-dense-{a:.0f}", CASSINI, SATURN, a, b, DENSE_STEP, True)
    for body in MOONS:
        fetch_series(f"moon-{body}", body, SATURN, seconds(MOON_START), seconds(MOON_END), MOON_STEP, False)
    worst = max((s.speed_error()[1].max(), s.start) for s in tour().parts if s.step == DENSE_STEP)
    print(f"Horizons' series are complete. The 20-second samples miss Horizons' speed by at most {1e6 * worst[0]:.1f} mm/s ({text_of(worst[1])} series)")


def cassini_end():
    """Step 4: Cassini's height above Saturn's 1-bar level and its speed, every minute of its last 10. Stops if the speed falls."""
    end = utc(CASSINI_END)
    last = series("cassini-end", True)
    rows = []
    for t in np.arange(end - 600, end + 1, 60.0):
        k = int(np.argmin(np.abs(last.t - t)))
        if abs(last.t[k] - t) > 1e-3:
            raise SystemExit("The last samples are not on whole minutes")
        rows.append((utc_text(t), height(SATURN, t, last.km[k]), float(np.linalg.norm(last.speed[k]))))
        print(f"  Cassini {rows[-1][0]}: {rows[-1][1]:,.0f} km above Saturn's 1-bar level, {rows[-1][2]:.3f} km/s from Saturn")
    inside = (last.t >= end - 600) & (last.t <= end)
    speeds = np.linalg.norm(last.speed[inside], axis=1)
    if (np.diff(speeds) < 0).any():
        raise SystemExit(f"Cassini's speed falls at {text_of(last.t[inside][np.argmax(np.diff(speeds) < 0)])}, before the end: stop.")
    return rows


def build():
    place, away = site_check()
    end_rows = cassini_end()
    stretches, corrections, jumps, above = paths()
    tracks = []
    for craft, path in stretches.items():
        pieces = []
        for s in path:
            for a, b, limit in limit_parts(s):
                got, worst = fit(s.at, a, b, limit, shortest=2)
                pieces += [(p, q, s.center, s.label, c) for p, q, c in got]
                if limit < FIT_NEAR_KM or b - a > DAY:
                    print(f"{CRAFT[craft]:8} {text_of(a)} to {text_of(b)}  {s.origin[:28]:28} from {NAMES[s.center]:7} "
                          f"{len(got):5} pieces, max error {worst:.3f} km (limit {limit})", flush=True)
        tracks.append((craft, pieces))
        print(f"{CRAFT[craft]}: {len(pieces)} pieces")
    for body in MOONS:
        pieces, most = [], 0.0
        for a, b in moon_spans(body):
            got, worst = fit(lambda t: moon(body).at(t), a, b, FIT_NEAR_KM)
            pieces += [(s, e, SATURN, CALCULATED, c) for s, e, c in got]
            most = max(most, worst)
        print(f"{NAMES[body]:10} {len(passes()[body]):4} passes, {len(moon_spans(body)):4} spans, {len(pieces):5} pieces, max error {most:.2f} km")
        tracks.append((body, pieces))
    print("Jumps where one source meets the next, before any correction:")
    for j in jumps:
        print(f"  {CRAFT[j['craft']]} {j['date']}  {j['before']} to {j['after']}: {j['km']:,.3f} km")
    print("Corrections:")
    for c in corrections:
        print("  " + correction_text(c))
    content = pack(tracks)
    sizes = {CRAFT.get(body, NAMES.get(body)): 12 + 8 + sum(28 + 24 * (len(p[4].T[0])) for p in pieces) for body, pieces in tracks}
    print("Bytes per track: " + ", ".join(f"{k} {v:,}" for k, v in sizes.items()))
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    with open(PATHS, "wb") as f:
        f.write(content)
    write_credits(stretches, corrections, jumps, above, place, away, end_rows)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def correction_text(c):
    size = f"{c['days']:.1f} days" if c["days"] >= 1 else f"{c['days'] * 1440:.1f} minutes"
    return (f"{CRAFT[c['craft']]} {c['date']}  {c['file']} moved {c['km']:,.3f} km onto {c['ontoFile']}, fading over the {size} "
            f"{'after' if c['after'] else 'before'}")


def write_credits(stretches, corrections, jumps, above, place, away, end_rows):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        old = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in old:
            raise SystemExit(f"CASSINI-CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = old[old.index(EVENT_HEADING):]
    entry_start, entry_end = table_rows(ENTRY_TABLE)[0][[0, -1]]
    lift = next(c for c in corrections if c["onto"] is None)
    sources = sorted({open(os.path.join(HORIZONS, f), encoding="utf-8").read() for f in os.listdir(HORIZONS) if f.endswith(".source.txt")})
    windows = dense_windows(series("cassini-coarse", True))
    flyby = utc(next(e[2] for e in EVENTS if e[1] == PHOEBE))
    load(APPROACH)
    phoebe = float(np.linalg.norm(sp.spkgps(PHOEBE, flyby, "ECLIPJ2000", SATURN)[0] - moon(PHOEBE).at(flyby)[0]))
    lines = ["# Paths of Cassini and Huygens: sources and credits", "",
             "`cassini.paths` is made by `tools/missions/build_cassini_paths.py`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "",
             "Credit: NASA/JPL-Caltech, ESA. Cassini's path from NASA's Navigation and Ancillary Information Facility (NAIF) and JPL Horizons;",
             "Huygens' entry and descent from the Huygens Descent Trajectory Working Group (DTWG; B. Kazeminejad and others), in NASA's",
             "Planetary Data System (Atmospheres node).", "",
             "**Both paths are solid: every part is fitted to real tracking.**", "",
             "## Sources", "", "| Craft | From | Source | Made from | From the center of |", "|---|---|---|---|---|"]
    for craft, path in stretches.items():
        lines += [f"| {CRAFT[craft]} | {text_of(s.start)} | `{s.file}` | {s.origin if s.origin != s.file else ''} | {NAMES[s.center]} |" for s in path]
    lines += ["", f"Cassini's path ends at {CASSINI_END.replace('T', ' ')} UTC, its last signal, at Saturn. Huygens' path starts at its separation from Cassini,",
              f"{SEPARATION.replace('T', ' ')} UTC, and ends at touchdown, {utc_text(stretches[HUYGENS][-1].end, 3)[:-1].replace('T', ' ')} UTC. Before the separation Huygens rides on Cassini.", "",
              "## NASA's and the DTWG's files", "", "| File | Where | What its own notes say |", "|---|---|---|"]
    lines += [f"| `{file}` | {folder} | {notes} |" for file, (folder, _, notes) in DOWNLOADS.items() if notes]
    lines += ["", "The three cruise files are NAIF's merges for the Planetary Data System. Their notes name the reconstructions (\"R\") they were made from,",
              "so they are used, and the four R files themselves are not needed. NAIF's spkinfo.txt names only three R files for",
              "`co_1997319_99311_i_cru_v1.bsp`; the merge log inside the file also has 000331R_SK_V2P12_EP15, for 1999-07-06 to 1999-08-19, and its",
              "segments change there.", "",
              "SHA-256 of each file, with the labels that describe them:", ""]
    lines += [f"- `{folder}{file}` `{sha}`" for file, (folder, sha, _) in DOWNLOADS.items()]
    lines += ["", "## JPL Horizons", "",
              "From 2004-07-01 14:00 TDB on, Cassini's path is JPL Horizons' (https://ssd.jpl.nasa.gov/horizons/), geometric, J2000 ecliptic, from Saturn's",
              "center. There Horizons uses the navigation team's uniform reconstruction of the whole tour, 180628RU_SCPSE_04183_17258, fitted to",
              "tracking after the mission ended. NAIF archived it but does not use it in its own lists: some science teams found it \"not better than",
              "the reconstruction done during operations\" (https://naif.jpl.nasa.gov/pub/naif/pds/data/co-s_j_e_v-spice-6-v1.0/cosp_1000/data/spk/spkinfo.txt).",
              f"It was asked for every {COARSE_STEP // 60} minutes, and every {DENSE_STEP} seconds in the {len(windows)} stretches, an hour to each side, where",
              f"the 10-minute samples missed Horizons' own speed by more than {1000 * FLAG_KMS:.2f} m/s: close passes of Titan, and burns. Horizons named these sources:", ""]
    lines += [f"- {s}" for s in sources]
    lines += ["", "The moons are Horizons' too, every hour, from Saturn's center, during every pass of Cassini within 100,000 km of Titan or 50,000 km of",
              "another moon, a day to each side, and for Titan also from 2004-12-24 to 2005-01-16, Huygens' days. Elsewhere the app uses its own",
              "orbit of each moon.", "",
              "## Huygens", "",
              f"**Coast.** From the separation to the top of the atmosphere the path is the navigation team's reconstruction, `{COAST}`. It ends at",
              f"{utc_text(entry_start, 3)[:-1].replace('T', ' ')} UTC, where the DTWG's tables begin.", "",
              f"**Entry.** From there to {utc_text(entry_end, 3)[:-1].replace('T', ' ')} UTC: the DTWG's table of positions from Titan's center on Earth's J2000 equator (`{ENTRY_TABLE}`).",
              "Its label says it stops at 09:28:13.522 and the plan said 09:28:15.8; its last row is the time given here.", "",
              f"**Descent.** From there to touchdown: the DTWG's table of height above a sphere of 2,575 km, west longitude and latitude (`{DESCENT_TABLE}`).",
              f"It is turned into space with the rotation of Titan it was made with (`{OLD_TITAN}`, the IAU numbers of 2000).", "",
              "The data set's own description warns: the reconstruction of the descent \"is not coherent with the altitude profile retrieved from the",
              "Huygens radar altimeter\" (https://atmos.nmsu.edu/PDS/data/hpdtwg_0001/CATALOG/DATASET.CAT). Its heights may be off by more than their",
              "stated uncertainty. The DTWG revised its reconstruction in 2010 (version 2.0, with Titan's new pole), in ESA's archive; that archive now asks",
              "for a login, and it was not used.", "",
              "**Landing place.** The app's Titan turns with today's rotation (IAU 2009 and 2015, from AstroCore). On it, Huygens' place is",
              f"{-LANDING[0]}° S, {LANDING[1]}° E (192.335° W), from Atkinson, Kazeminejad and Lebreton (2011), \"Titan's new pole: Implications for the Huygens",
              "entry and descent trajectory and landing coordinates\", Adv. Space Res. 47(9):1622-1632, doi:10.1016/j.asr.2011.01.019, as given in",
              "https://meetingorganizer.copernicus.org/EGU2015/EGU2015-162-2.pdf . The published uncertainty is about 10 km.",
              f"The table's last row, turned into space with the old rotation and back onto today's, is at {-place[0]:.4f}° S, {place[1]:.4f}° E,",
              f"{away:.2f} km along the ground from that place. On the older map the same spot is 10.2507° S, 192.3247° W, about 14 km north.", "",
              f"**Meeting the ground.** The end of the descent is moved onto the landing place on Titan's ellipsoid ({RADII[TITAN][0]} km at the equator,",
              f"{RADII[TITAN][1]} km at the poles, as in AstroCore), nothing at {DESCENT_KM:.0f} km up ({utc_text(above, 1)[11:-1]} UTC) and all of it at touchdown:",
              f"{lift['km']:.3f} km.", "",
              "## Cassini's last minutes", "", "From Horizons. Height above Saturn's 1-bar level (60,268 km at the equator, 54,364 km at the poles), and speed from Saturn's center.", "",
              "| UTC | Height | Speed |", "|---|---|---|"]
    lines += [f"| {w[11:19]} | {h:,.0f} km | {v:.3f} km/s |" for w, h, v in end_rows]
    lines += ["", "Horizons' path goes on after this, through Saturn and out again, which never happened. NASA: loss of signal at 10:32 UTC at Saturn",
              "(Horizons' notes on Cassini).", "",
              "## Jumps between sources", "", "Where one source of a path meets the next, before any correction:", "",
              "| Craft | Where | Before | After | Jump |", "|---|---|---|---|---|"]
    lines += [f"| {CRAFT[j['craft']]} | {j['date']} | `{j['before']}` | `{j['after']}` | {j['km']:,.3f} km |" for j in jumps]
    lines += ["", "## Corrections", "",
              "The pieces come from different files, made with different planet positions, so they don't quite meet. Each correction below moves the",
              "end of one piece onto its neighbor, or onto the landing place, and fades to nothing over the time given. A Sun-centered piece is moved to",
              "meet a planet-centered one, using the planets the app uses; otherwise the earlier piece is moved to meet the later one.", "",
              "| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|---|"]
    for c in corrections:
        onto = c["ontoFile"] if c["onto"] is None else f"`{c['ontoFile']}`, from {NAMES[c['ontoCenter']]}"
        fades = f"{c['days']:.1f} days" if c["days"] >= 1 else f"{c['days'] * 1440:.1f} minutes"
        lines.append(f"| {CRAFT[c['craft']]} | {c['date']} | `{c['file']}` | {onto} | {c['km']:,.{0 if c['km'] >= 100 else 3}f} km | {fades} {'after' if c['after'] else 'before'} |")
    steps = tour_and_steps()[1]
    lines += ["", "## Steps taken out", "",
              f"Around Saturn, Horizons' path is a chain of the navigation team's solutions. Where one gives way to the next, the craft steps aside within 20 seconds: at {len(steps)} places by",
              f"over {1000 * LEAST_STEP_KM:.0f} m. No engine did that. The path before each is moved onto the solution after it, by a move that grows smoothly from nothing and adds at most",
              f"{1000 * STEP_EASE_KM_S:.0f} m/s to the speed. Those over 1 km:", "", "| UTC | Step | Spread over |", "|---|---|---|"]
    lines += [f"| {utc_text(t, 0)} | {km:.1f} km | {over / 3600:.1f} hours before |" for t, km, over in steps if km > 1]
    lines += ["", f"Storing the path as polynomials moves it by up to {FIT_CRUISE_KM:.0f} km in cruise, {FIT_NEAR_KM:.0f} km near planets and moons, and",
              f"{FIT_LOW_KM} km within {LOW_KM:,.0f} km of Titan's ground.", "",
              "## Planets and moons", "", "Each of NASA's files brings its own planets and moons, and Cassini's path near a planet is taken from them. Where a path changes",
              "between the Sun and a planet, the app's own planets (AstroCore's, fitted to JPL Horizons within about 9 km) are used to join the two.", "",
              f"The app's moons come from Horizons (above). Near Phoebe, Cassini's path is `{APPROACH}`, whose own Phoebe is {phoebe:.0f} km from",
              "Horizons' at the closest approach. So the app's distance from Phoebe differs from that file's by a few km; `build_cassini_paths.py check`",
              "prints both."]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


# ---- reference and check

def horizons_at(body, center, times):
    """Positions at exactly these times, asked for one by one, so they don't depend on the sampled series."""
    return base.horizons_at(body, center, np.array(times, float))


def above(body, t, km):
    """Height above the body's IAU shape (pck00011) at the point below the craft, and that point's planetocentric latitude and east longitude.
    km is from the body's center, J2000 ecliptic."""
    if _loaded is None or OLD_TITAN in _loaded:
        load()
    fixed = sp.pxform("ECLIPJ2000", f"IAU_{NAMES[body].upper()}", t) @ km
    point, height = sp.nearpt(fixed, *sp.bodvcd(body, "RADII", 3)[1])
    _, longitude, latitude = sp.reclat(point)
    return float(height), float(np.degrees(latitude)), float(np.degrees(longitude)) % 360


def lowest(position, body, around):
    """The closest approach: the time of the least height above the body's shape, the height, the distance from the center, and the place below."""
    when, height = base.closest(lambda times: np.array([above(body, t, p)[0] for t, p in zip(times, position(times))]), around)
    km = position(np.array([when]))[0]
    _, latitude, longitude = above(body, when, km)
    return when, height, float(np.linalg.norm(km)), latitude, longitude


def event_source(craft, body, around):
    """Cassini from the body's center, as the original source has it: Cassini's own file and its planets and moons, or Horizons' Cassini."""
    if around >= tour_times()[0]:
        first = round(around) // 60 * 60 - 3600
        rows, _ = horizons(craft, body, first, first + 7200, 720, False)
        return Samples(rows).at
    starts = source_starts()
    k = max(i for i, s in enumerate(starts[:-1]) if s <= around)
    return lambda t: native(SOURCES[k][1], craft, body, t, starts[k], starts[k + 1])


def reference():
    rng, rows, descents, moons, events = random.Random(SEED), [], [], [], []
    stretches, corrections, jumps, above = paths()

    def row(s, t, km):
        return dict(id=s.craft, center=s.center, label=LABELS[s.label], source=s.origin, jdTdb=jd_of(t), xKm=float(km[0]), yKm=float(km[1]),
                    zKm=float(km[2]), movedKm=round(s.moved(t), 4))

    for craft, path in stretches.items():
        wanted = {}
        for s in path:
            wanted.setdefault((s.file, s.center != SUN), []).append(s)
        for (file, near), parts in wanted.items():
            chosen = {}
            for _ in range(RANDOM_DATES):
                s = rng.choices(parts, [p.end - p.start for p in parts])[0]
                if file in (ENTRY_TABLE, DESCENT_TABLE):              # the table's own rows
                    times, _ = table_rows(file)
                    chosen.setdefault(s, []).append(float(rng.choice(times[(times > s.start) & (times < s.end)])))
                else:
                    chosen.setdefault(s, []).append(float(round(rng.uniform(s.start + 60, s.end - 60))))
            for s, times in chosen.items():
                if file == HORIZONS_SOURCE:                          # Horizons is asked again, so these don't depend on the samples
                    km = horizons_at(craft, s.center, times)
                elif file in (ENTRY_TABLE, DESCENT_TABLE):
                    all_times, all_km = table_rows(file)
                    km = np.array([all_km[np.argmin(np.abs(all_times - t))] for t in times])
                else:
                    km = s.source(np.array(times))
                rows += [row(s, t, p) for t, p in sorted(zip(times, km.tolist()))]
            print(f"{CRAFT[craft]}, {file}, {'near a planet or moon' if near else 'cruise'}: {RANDOM_DATES} dates", flush=True)
    path = stretches[HUYGENS]
    for s in path[1:]:                                               # every minute of the tables, and touchdown
        times, km = table_rows(s.file)
        inside = (times >= s.start) & (times < s.end)
        for t, p in list(zip(times[inside], km[inside]))[::60]:
            descents.append(row(s, t, p))
    times, km = table_rows(DESCENT_TABLE)
    descents.append(row(path[-1], times[-1], km[-1]))
    for body in MOONS:
        parts, times = moon_spans(body), []
        for _ in range(RANDOM_DATES):
            a, b = rng.choices(parts, [b - a for a, b in parts])[0]
            times.append(float(round(rng.uniform(a + 60, b - 60))))
        km = horizons_at(body, SATURN, times)
        moons += [dict(id=body, center=SATURN, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in sorted(zip(times, km.tolist()))]
        print(f"{NAMES[body]}: {RANDOM_DATES} dates", flush=True)
    for craft, body, around, published, where, stated in EVENTS:
        when, height, km, latitude, longitude = lowest(event_source(craft, body, utc(around)), body, utc(around))
        events.append(dict(craft=craft, body=body, name=NAMES[body], utc=utc_text(when), jdTdb=jd_of(when), heightKm=round(height, 3), centerKm=round(km, 3),
                           latitudeDeg=round(latitude, 3), eastLongitudeDeg=round(longitude, 3), radiiKm=[float(r) for r in sp.bodvcd(body, "RADII", 3)[1]],
                           publishedKm=published, publishedSource=where, statedInEvents=stated, knownDisagreement=KNOWN.get((body, around))))
        print(f"{CRAFT[craft]} at {NAMES[body]}: {height:,.2f} km up at {utc_text(when)}, over {latitude:.2f}, {longitude:.2f} E (published {published:,} km)", flush=True)
    place, away = site_check()
    down = path[-1].end
    doc = dict(source="NASA/NAIF SPK files, the DTWG's Huygens tables (NASA PDS), and the JPL Horizons API; geometric, J2000 ecliptic, km, TDB; "
                      "written by tools/missions/build_cassini_paths.py",
               fetchedUtc=base.datetime.datetime.now(base.datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows and descents: the original sources, before any correction; movedKm: how far the corrections move the path at that time. "
                     "rows: 20 random dates per source, craft, and cruise or near a planet or moon. descents: Huygens' tables every 60 rows (a minute) "
                     "from the entry interface, and touchdown, from Titan's center. events: closest approaches in the plan's events table, from the "
                     "original source: the least height above the body's IAU shape (pck00011 radiiKm), with the planetocentric place below; "
                     "publishedKm is the published height. landing: planetocentric, on Titan's ellipsoid in AstroCore's rotation.",
               landing=dict(id=HUYGENS, latitudeDeg=LANDING[0], longitudeEastDeg=LANDING[1], touchdownUtc=utc_text(down, 3), touchdownJdTdb=jd_of(down),
                            passes150KmUtc=utc_text(above, 1), passes150KmJdTdb=jd_of(above), tableLatitudeDeg=place[0], tableLongitudeEastDeg=place[1],
                            tableKmFromPlace=away, separationUtc=SEPARATION + "Z", separationJdTdb=jd_of(utc(SEPARATION))),
               cassiniEndUtc=CASSINI_END + "Z", cassiniEndJdTdb=jd_of(utc(CASSINI_END)),
               corrections=corrections, jumps=jumps, events=events, descents=descents, rows=rows, moons=moons)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(rows)} dates, {len(descents)} in the descent, {len(moons)} of moons, {len(events)} closest approaches")


def check():
    tracks, doc, failed = read_paths(PATHS), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    judge(os.path.getsize(PATHS) <= MAX_BYTES, f"file size {os.path.getsize(PATHS):,} bytes, limit {MAX_BYTES:,}")
    judge(list(tracks) == [CASSINI, HUYGENS] + MOONS, f"{len(tracks)} tracks")
    app = base.app_planets()
    moon_at = lambda body, jd: evaluate(tracks[body], jd)[0]
    for craft, name in CRAFT.items():
        track = tracks[craft]
        judge(all(p[1] == q[0] for p, q in zip(track, track[1:])) and all(p[3] == TRACKED for p in track), f"{name}: {len(track)} pieces, no gaps, all Tracked")
        worst = (0.0, 0.0)
        for p, q in zip(track, track[1:]):
            where = lambda piece: piece_at(piece, q[0]) + (moon_at(TITAN, q[0]) + app(SATURN, q[0]) if piece[2] == TITAN else app(piece[2], q[0]))
            worst = max(worst, (float(np.linalg.norm(where(q) - where(p))), p[1]))
        judge(worst[0] < CHECK_JOINT_KM, f"{name}: largest step between pieces, with the app's planets, {worst[0]:.3f} km on {text_of(t_of(worst[1]))}")
    judge(abs(t_of(tracks[CASSINI][-1][1]) - utc(CASSINI_END)) < 1e-3, f"Cassini ends at {utc_text(t_of(tracks[CASSINI][-1][1]))}")
    judge(abs(tracks[HUYGENS][0][0] - doc["landing"]["separationJdTdb"]) < 1e-9, f"Huygens starts at {utc_text(t_of(tracks[HUYGENS][0][0]), 1)}")
    for body in MOONS:
        judge(all(p[1] <= q[0] for p, q in zip(tracks[body], tracks[body][1:])) and all(p[2] == SATURN and p[3] == CALCULATED for p in tracks[body]),
              f"{NAMES[body]}: {len(tracks[body])} pieces in order, from Saturn, Calculated")
    titan = tracks[TITAN]
    judge(any(p[0] <= jd_of(seconds(HUYGENS_TITAN[0])) for p in titan) and any(p[1] >= jd_of(seconds(HUYGENS_TITAN[1])) for p in titan),
          "Titan's track covers Huygens' days")

    landing, down = doc["landing"], tracks[HUYGENS][-1][1]
    ground = body_axes(TITAN, t_of(down)) @ piece_at(tracks[HUYGENS][-1], down)
    radius, longitude, latitude = sp.reclat(ground)
    apart, up = radius * sp.vsep(ground, on_ground(*LANDING)), height(TITAN, t_of(down), piece_at(tracks[HUYGENS][-1], down))
    judge(down == landing["touchdownJdTdb"] and apart < 0.01 and abs(up) < 0.01,
          f"Huygens lands at {np.degrees(latitude):.4f}, {np.degrees(longitude) % 360:.4f} at {landing['touchdownUtc']}, {1000 * apart:.1f} m along the ground "
          f"from the place and {1000 * up:.1f} m up")
    position = lambda t: evaluate(tracks[HUYGENS], jd_of(t))[0]
    entry = passing(lambda t, km: height(TITAN, t, km), position, DESCENT_KM, t_of(landing["passes150KmJdTdb"]) - 60, t_of(down))
    judge(abs(entry - t_of(landing["passes150KmJdTdb"])) < 1, f"Huygens passes 150 km at {utc_text(entry, 1)}, the sources at {landing['passes150KmUtc']}")
    low = min(height(TITAN, t, position(t)) for t in np.arange(entry, t_of(down), 1.0))
    judge(low > -2 * FIT_LOW_KM, f"Huygens is never lower than {1000 * low:.0f} m on the way down")

    groups = {}
    for kind in ("rows", "descents"):
        for r in doc[kind]:
            piece = next(p for p in tracks[r["id"]] if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
            error = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]]))
            near = r["center"] != SUN
            limit = FIT_LOW_KM if kind == "descents" else FIT_NEAR_KM if near else FIT_CRUISE_KM
            key = (CRAFT[r["id"]], r["source"], "descent" if kind == "descents" else "near a planet or moon" if near else "cruise")
            groups.setdefault(key, []).append((error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * limit))
    for key, errors in groups.items():
        kept = [e for e, moved, _ in errors if moved < 0.01]
        judge(all(ok for *_, ok in errors), f"{', '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.3f} km from the source"
              + (f"; {max(kept):,.3f} km in the {len(kept)} where no correction reaches" if kept and len(kept) < len(errors) else ""))
    worst = {}
    for r in doc["moons"]:
        error = float(np.linalg.norm(moon_at(r["id"], r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]]))
        worst[r["id"]] = max(worst.get(r["id"], 0), error)
    for body, error in worst.items():
        judge(error <= 2 * FIT_NEAR_KM, f"{NAMES[body]}: worst {error:.3f} km from Horizons on {RANDOM_DATES} dates")

    for e in doc["events"]:
        craft, body = e["craft"], e["body"]

        def position(times):
            out = []
            for t in times:
                p, piece = evaluate(tracks[craft], jd_of(t))
                if body in tracks:
                    p = p - moon_at(body, jd_of(t))
                elif piece[2] != body:
                    raise SystemExit(f"Cassini at {NAMES[body]} is not stored from its center.")
                out.append(p)
            return np.array(out)
        when, km_up, _, latitude, longitude = lowest(position, body, t_of(e["jdTdb"]))
        published = abs(km_up / e["publishedKm"] - 1)
        text = (f"Cassini at {e['name']}: {km_up:,.2f} km up at {utc_text(when)} over {latitude:.2f}, {longitude:.2f} E; the source {e['heightKm']:,.2f} km at "
                f"{e['utc']}; published {e['publishedKm']:,} km, {100 * published:.2f}% off")
        same = abs(km_up / e["heightKm"] - 1) <= 0.01 and abs(when - t_of(e["jdTdb"])) <= 60
        if not e["statedInEvents"]:
            judge(same, text + " (the events table states no distance)")
        elif published > CHECK_PUBLISHED and e["knownDisagreement"]:
            judge(same, text + f" (LISTED DISAGREEMENT: {e['knownDisagreement']})")
        else:
            judge(same and published <= CHECK_PUBLISHED, text)
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=fetch, build=build, reference=reference, check=check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]]()
