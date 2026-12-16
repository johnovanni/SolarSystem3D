"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/mars.paths: eight missions from launch to the ground of Mars.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_mars_paths.py fetch|build|reference|check

fetch      downloads NASA's files, and the positions JPL Horizons has, into tools/missions/.cache/ (files there are kept)
build      joins the pieces, sets the ends on the landing places, fits them, and writes mars.paths and the top of MARS-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references, with the landing places and with the app's own planets

The file format is described in build_paths.py, whose parts are used here. All times inside are seconds past J2000 TDB.
Heights are above Mars's IAU ellipsoid. Places on Mars use the rotation of AstroCore, so the tool and the app agree.
"""
import array, functools, hashlib, json, os, random, re, sys, time, urllib.request

import numpy as np
import spiceypy as sp

import build_paths as base
from build_paths import (AGENT, CALCULATED, DAY, EARTH, EVENT_HEADING, MAX_BYTES, NAIF, PREDICTED, ROOT, SUN, TRACKED,
                         evaluate, fit, horizons, horizons_at, jd_of, pack, piece_at, read_paths, seconds, t_of, text_of)

KERNELS, HORIZONS = os.path.join(base.CACHE, "mars-kernels"), os.path.join(base.CACHE, "mars-horizons")
PATHS, CREDITS = os.path.join(base.OUT, "mars.paths"), os.path.join(base.OUT, "MARS-CREDITS.md")
REFERENCE = os.path.join(os.path.dirname(base.REFERENCE), "mars-reference.json")
ROTATION = os.path.join(ROOT, "external", "AstroCore", "src", "AstroCore", "Bodies", "IauRotationElements.cs")

MARS, VOLUNTEERS = 499, 4                    # for Tianwen-1 the credits say what the volunteers measured, and what the probe radioed
LABELS = base.LABELS + ["Tracked by volunteers, unofficial"]
SOLID = (TRACKED, VOLUNTEERS)
NAMES = {SUN: "Sun", EARTH: "Earth", MARS: "Mars"}
EQUATOR_KM, POLE_KM = 3396.19, 3376.20       # Mars's IAU ellipsoid
GM_MARS, J2_MARS, GM_SUN = 42828.37362, 1.95545e-3, 132712440041.94
ENTRY_KM, LOW_KM = 125.0, 1000.0             # where a descent begins, and below which the path is fitted more closely
EARTH_DAYS, MARS_DAYS, EASE_DAYS = 3, 5, 30
MAX_SOLID_KM, MAX_SITE_KM, MAX_DASHED_KM, MAX_TOUCHDOWN_SECONDS = 1_000, 10, 10_000, 60
MAX_MEASURED_GAP_KM = 30                     # Pathfinder's measured descent against JPL's path
# The speed at which Pathfinder's straight line ends, in km/s. It was measured at 68 m/s under its parachute near the ground.
# It can't end at 65 m/s here: its line is 8.4 km long, and 65 m/s for all of its 135 seconds is already 8.8 km.
END_SPEED, MAX_BRAKING_G = 0.055, 16           # 16 g is the hardest the air braked Pathfinder, about 70 s after entry
PATHFINDER_RADAR = (28.7, 1.6)               # seconds before landing and km up, when its radar found the ground (edler_ds.htm)
FIT_CRUISE_KM, FIT_NEAR_KM, FIT_LOW_KM = 10.0, 1.0, 0.1
CHECK_JOINT_KM, CHECK_SITE_KM, CHECK_CALCULATED = 50.0, 1.0, 0.003
RANDOM_DATES, SEED = 20, 20261216

PATHFINDER, SPIRIT, OPPORTUNITY, PHOENIX, CURIOSITY, INSIGHT, PERSEVERANCE, TIANWEN = -530, -254, -253, -84, -76, -189, -168, -9901491

_notes = "the notes inside NAIF's file "
_lander = NAIF + "{}/kernels/spk/{}"
_ode = "https://ode.rsl.wustl.edu/mars/pagehelp/Content/Missions_Instruments/Landing_Sites.htm"
_horizons = "https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='{}'&OBJ_DATA='YES'&MAKE_EPHEM='NO'"
# name, planetocentric latitude, east longitude (today's grid), touchdown UTC, place, source of the place, source of the time, remark
LANDINGS = {
    PATHFINDER: ("Pathfinder", 19.095, 326.747, "1997-07-04T16:56:55", "Ares Vallis", _ode,
                 "https://pds.nasa.gov/data/mpfl-m-imp-2-edr-v1.0/mpim_0002/document/mission.htm",
                 "JPL Horizons has 326.476 degrees, on the older grid. Today's grid is turned by 0.271 degrees (176.630 in place of 176.901 for "
                 "Mars's prime meridian in NAIF's files pck00008.tpc and pck00007.tpc)."),
    SPIRIT: ("Spirit", -14.5692, 175.4729, "2004-01-04T04:25:32", "Gusev Crater", _ode, _horizons.format(SPIRIT),
             "From pictures. The place found by radio is 0.4 km away."),
    OPPORTUNITY: ("Opportunity", -1.9462, 354.4734, "2004-01-25T04:54:21", "Eagle Crater, Meridiani Planum", _ode, _horizons.format(OPPORTUNITY),
                  "From pictures. The place found by radio is 0.1 km away."),
    PHOENIX: ("Phoenix", 68.2184, 234.2487, "2008-05-25T23:38:24", "Green Valley, Vastitas Borealis",
              _lander.format("PHOENIX", "phx_ls_ops080526_iau2000_v1.bsp"), "https://www.planetary.org/articles/1452",
              "23:53:44 as received on Earth, 15 minutes 20 seconds later. In NAIF's descent file it also stops at 23:38:24. "
              "NASA's mission page has 23:38:38."),
    CURIOSITY: ("Curiosity", -4.5895, 137.4417, "2012-08-06T05:17:57", "Gale Crater",
                _lander.format("MSL", "msl_ls_ops120808_iau2000_v1.bsp"), _lander.format("MSL", "msl_edl_v01.bsp"),
                "The official touchdown in NAIF's file is 05:17:57.3. JPL Horizons' page has 05:17:56."),
    INSIGHT: ("InSight", 4.5024, 135.6234, "2018-11-26T19:44:52", "Elysium Planitia",
              _lander.format("INSIGHT", "insight_ls_ops181206_iau2000_v1.bsp"), _horizons.format(INSIGHT),
              "Golombek and others (2020) have the same place: https://pmc.ncbi.nlm.nih.gov/articles/PMC7583488"),
    PERSEVERANCE: ("Perseverance", 18.4446, 77.4509, "2021-02-18T20:43:49", "Jezero Crater",
                   _lander.format("MARS2020", "m2020_ls_ops210303_iau2000_v1.bsp"), _lander.format("MARS2020", "m2020_edl_v01.bsp"),
                   "The official touchdown in NAIF's file is 20:43:48.8."),
    TIANWEN: ("Tianwen-1", 25.066, 109.925, "2021-05-14T23:17:51", "Utopia Planitia", "https://link.springer.com/article/10.1038/s41550-021-01519-5",
              "https://www.sciopen.com/article/10.34133/2021/9846185",
              "The place was measured in a picture from orbit; Wang and others (2022) found the same place within 50 m. Touchdown is 537 seconds after the entry "
              "at 23:08:54 UTC, both from Huang and others (2021). China's announcement has 7:18 a.m. in Beijing.")}

# The same two landing places found by radio, from the same list as those from pictures
RADIO_PLACES = {SPIRIT: (-14.571892, 175.47848), OPPORTUNITY: (-1.9483, 354.47417)}

# NASA's path files: cruise file and the planets to use with it, as its notes say (None: they are inside); body and file of the descent.
FILES = {
    SPIRIT: ("mer2_cruise.bsp", None, -254, "mer2_edl_rcb_v1.bsp"), OPPORTUNITY: ("mer1_cruise.bsp", None, -253, "mer1_edl_rcb_v1.bsp"),
    PHOENIX: ("phx_cruise.bsp", None, -84, "phx_edl_rec_traj.bsp"), CURIOSITY: ("msl_cruise_v1.bsp", "de425s.bsp", -76031, "msl_edl_v01.bsp"),
    INSIGHT: ("insight_cru_ops_v1.bsp", "de430s.bsp", -189, "insight_edl_rec_v1.bsp"),
    PERSEVERANCE: ("m2020_cruise_od138_v1.bsp", "de438s.bsp", -168031, "m2020_edl_v01.bsp")}
# Where a cruise file goes over to JPL's next solution so near Earth that the step of a few km shows (TDB). Later ones are under 4 km, in cruise.
NEAR_EARTH_SEAMS = {PHOENIX: "2007-08-04T15:05", INSIGHT: "2018-05-05T21:00"}
LEAPS, PLANETS, MARS_PCK = "naif0012.tls", "de440s.bsp", "pck00011.tpc"
# file: folder at NAIF (or a full address), SHA-256, what its own notes say (path files only)
DOWNLOADS = {
    LEAPS: ("generic_kernels/lsk/", "678e32bdb5a744117a467cd9601cd6b373f0e9bc9bbde1371d5eee39600a039b", None),
    MARS_PCK: ("generic_kernels/pck/", "3dff7b1dbeceaa01f25467767d3fa25816051c85d162d1edf04acb310ee28bb1", None),
    PLANETS: ("generic_kernels/spk/planets/", "c1c7feeab882263fc493a9d5a5b2ddd71b54826cdf65d8d17a76126b260a49f2", None),
    "edl_ddr.tab": ("https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/edl_ddr/",
                    "9e150ded3cdde2acde1858723fd6b6eed0b5154fd2c470b7e5d19fee77154275", None),
    "de425s.bsp": ("MSL/kernels/spk/", "afe71e1a93392fd73d2abaab5410892705ffaedab3addc9f0f05ce635fcdb4fd", None),
    "de430s.bsp": ("INSIGHT/kernels/spk/", "488970e63ddc0537964431da007336005be0a79ad36b041471b8a043f6457787", None),
    "de438s.bsp": ("MARS2020/kernels/spk/", "b8e8ecfccdb180a739af71216e417cc80c54d30a44caf324972f6128478d77ad", None),
    "mer2_cruise.bsp": ("MER/kernels/spk/", "2a72f2d159fd4c7f57cc4ea5029f40daac0a70ca055ec0cb41e352de71998e93",
                        '"the final reconstructed cruise trajectory", merged from 6 "OD solutions" (orbit determination). Planets: DE410.'),
    "mer2_edl_rcb_v1.bsp": ("MER/kernels/spk/", "a2ab44f81318b644de18c249d7f17097e6ff080cc055cf6b68afa8a2cc0cd822",
                            'The descent "determined by Robert C. Blanchard" in a "Trajectory and Atmosphere Reconstruction", changed "to match the altimetry '
                            'and other data" of the descent. About 1.5 km from the cruise file and 100 m from the landing place.'),
    "mer1_cruise.bsp": ("MER/kernels/spk/", "bd3f16e19939db58d7485f75dee56a5fddc496c1a2459746fefbd3cb7cc15b77", "As mer2_cruise.bsp, from 7 solutions."),
    "mer1_edl_rcb_v1.bsp": ("MER/kernels/spk/", "1f2632351fddf716cb8feecee290b28724155e6b883c149943a447b8742a7c13", "As mer2_edl_rcb_v1.bsp."),
    "phx_cruise.bsp": ("PHOENIX/kernels/spk/", "86f57104b0e19ce3a1fde526beb60d70f9b74817f7617bc486709d37a1afe95d",
                       'Made "by merging reconstructed SPK files produced during Cruise phase". Planets: DE421.'),
    "phx_edl_rec_traj.bsp": ("PHOENIX/kernels/spk/", "4e67f5bb7e1bed539404785313c0384fbd6fdb05ab70d8c2c2399cd61b1f3584",
                             '"Reconstructed Solution": a "200-Hz blended trajectory" of one path from the last orbit fit downward and one from the '
                             "ground upward. The downward one misses the touchdown point by 710 m."),
    "msl_cruise_v1.bsp": ("MSL/kernels/spk/", "8c54f48c6cc7d6b5aeb34ab58eaf71c47cef341c48797eb2361b74d9da8ed810",
                          '"obtained by fitting DSN tracking data": distance, speed ("Doppler") and direction ("DDOR"). Planets: DE425.'),
    "msl_edl_v01.bsp": ("MSL/kernels/spk/", "9c501eac6dffd1d1527d0061071549115cc9d0069f0668db6e314e3b3331ff27",
                        '"the final reconstructed Entry Descent Landing (EDL) trajectory", from the motion sensor on board, worked back from the '
                        "touchdown point. About 950 m from the cruise file at its start."),
    "insight_cru_ops_v1.bsp": ("INSIGHT/kernels/spk/", "d60e41b516fa56da57f070eb69b9a9abcea83a176017b04983ff6a9cb483a450",
                               '"the reconstructed cruise trajectory", merged from six made "during the cruise orbit determination process". Planets: DE430.'),
    "insight_edl_rec_v1.bsp": ("INSIGHT/kernels/spk/", "66ab891a47edb327af90489fe7cd42232e64b8e6707fc651d254c85b36349f32",
                               '"the reconstructed trajectory" of the descent, worked back from "the observed landing location" with data from the '
                               "motion sensor on board."),
    "m2020_cruise_od138_v1.bsp": ("MARS2020/kernels/spk/", "f425717d997524ad703e94ce7ccc3328a20c3bddf142b1fba989d1653f78ab88",
                                  '"the final reconstructed cruise trajectory"; od138 is the number of the orbit determination. Planets: DE438.'),
    "m2020_edl_v01.bsp": ("MARS2020/kernels/spk/", "4082f5d2fc2c2c9e71db08ce0882e0ece07895b0f99c8429537505f57517f013",
                          "As msl_edl_v01.bsp. About 200 m from the cruise file at its start.")}

# What the app does not get from NASA's files
LAUNCHES = {PATHFINDER: ("1996-12-04T06:58:00", 28.5, -80.6), SPIRIT: ("2003-06-10T17:58:47", 28.5, -80.6),       # UTC, launch pad
            OPPORTUNITY: ("2003-07-08T03:18:15", 28.5, -80.6), PHOENIX: ("2007-08-04T09:26:34", 28.5, -80.6),
            CURIOSITY: ("2011-11-26T15:02:00", 28.5, -80.6), INSIGHT: ("2018-05-05T11:05:00", 34.6, -120.6),
            PERSEVERANCE: ("2020-07-30T11:50:00", 28.5, -80.6)}
PATHFINDER_START, PATHFINDER_LAST = "1997-02-04T02:31", "1997-07-04T16:51:59"      # TDB; after this Horizons jumps to the ground
# Pathfinder's measured descent, and what its description (edlddrds.htm beside it) says about the numbers in it:
MEASURED, MEASURED_NOTES = "edl_ddr.tab", "https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/document/edlddrds.htm"
MEASURED_CLOCK = (1246725418.0, "1997-07-04T16:36:50.172")        # the better setting of the probe's clock, 1.5 s earlier than the times in the label
MEASURED_LABEL_START = "1997-07-04T16:51:46.440"                 # the time in the label for the first line
MEASURED_GROUND_KM = 3389.72                                     # heights are above the landing place, this far from Mars's center
OLD_GRID = ((317.681, -0.108), (52.886, -0.061), (176.901, 350.8919830))       # Mars's rotation of the time, from NAIF's pck00007.tpc
GRID_2000 = ((317.68143, -0.1061), (52.88650, -0.0609), (176.630, 350.89198226))  # the IAU's numbers of 2000, as in pck00008 to pck00010
# The starting position printed in the description: time, km from the center, latitude, longitude, and the uncertainty of the last three (1 sigma)
PRINTED_START = ("1997-07-04T16:51:12.28", 3597.2, 23.0, 343.67, 1.7, 0.04, 0.01)
TIANWEN_START, TIANWEN_PREDICTED, TIANWEN_COAST = "2020-07-23T06:00", "2020-11-05", "2021-02-05"                       # TDB
# Where Horizons goes over to the volunteers' next solution, at each course correction (TDB, found to the second on 2026-12-16)
TIANWEN_SEAMS = ["2020-08-01T23:01:30", "2020-09-20T15:00:06", "2020-10-09T15:03:24", "2020-10-28T13:58:42"]
TIANWEN_ARRIVAL, TIANWEN_LAST_HOUR = "2021-02-10T12:00:00", "2021-05-14T22:18:00"                                     # UTC
# Positions the probe radioed, in km and km/s: from the Sun on Earth's J2000 equator, then from Mars on Mars's own equator
RADIOED_CRUISE = ("2021-02-07T23:23:03.7441", [18791639.655712113, 211029173.8782428, 96492674.05965108,
                                               -21.108400067542537, 4.768376820024702, 1.8445381918644286])
RADIOED_FRAME = ("2021-02-08T22:14:25.0493", [-345203.0840200648, 103420.7793506239, -15761.456419116437,
                                              2.409386271990221, -0.7794198288828312, 0.12118319008153547])
RADIOED_DESCENT = ("2021-05-14T18:05:05.3488", [-11595.144052430613, 28659.661376768046, 7505.676626430642,
                                                0.4178937743887875, -1.0526128217616113, 0.2591276959995332])
MAX_FRAME_KM = 200

# Zhurong's descent, read from figures that China's engineers published. Seconds after its entry, and km above the landing place, along the line for
# the height in figure 9a of Huang and others (2021, https://www.sciopen.com/article/10.34133/2021/9846185). Two changes: the line jumps up by 1.3 km
# at 298 s, where the radar corrected the height, and one point in between takes the place of the jump; and the last four points are from the
# text of Huang and others (2022, https://link.springer.com/article/10.1007/s42064-021-0118-9): waiting 100 m up, then 1.5 m/s from 20 m up.
ZHURONG_ENTRY, ZHURONG_FIGURES = "2021-05-14T23:08:54", "figures of Zhurong's descent"
ZHURONG_HEIGHTS = [(20, 103.49), (40, 85.39), (60, 68.87), (75, 57.37), (90, 46.72), (100, 40.56), (110, 35.60), (120, 31.88), (134, 28.46), (150, 26.20),
                   (165, 24.82), (180, 23.87), (200, 22.64), (220, 21.05), (239, 19.17), (260, 16.36), (279, 13.21), (298, 11.80), (340, 8.76), (360, 7.20),
                   (380, 5.71), (400, 4.30), (420, 3.03), (447, 1.44), (460, 0.91), (480, 0.44), (505, 0.11), (511, 0.10), (524, 0.02), (530.5, 0.01), (537, 0.0)]
# Speed in m/s at a height in km, along the red line in figure 5a of Wei and others (2022, https://link.springer.com/article/10.1007/s42064-021-0116-y)
ZHURONG_SPEEDS = [(12.5, 395), (14, 440), (16, 505), (18, 595), (20, 725), (21, 829), (22, 994), (23, 1245), (24, 1583), (26, 2158), (28, 2731), (30, 3153),
                  (32, 3519), (34, 3813), (36, 4036), (40, 4345), (43, 4508), (46, 4627), (50, 4698), (60, 4810), (122, 4775)]
ZHURONG_NEAR_GROUND, ZHURONG_FIT_KM = 505, (0.005, 0.0002)      # from this second on it is stored within 20 cm, because it moves only 1.5 m a second
ZHURONG_PARACHUTE, PARACHUTE_SECONDS = 279, 12    # it opens; then the speed along the ground falls by 1/e in this time: Mach 1.8 to 0.5 in 20 s
MAX_SPEED_SHIFT_KM, MAX_HEIGHT_OFF_KM = 1.0, 1.5
# For the check: the same line at these moments, as drawn, with its jump
ZHURONG_CHECKS = [(30, 94.23), (60, 68.87), (68, 62.65), (120, 31.88), (180, 23.87), (240, 19.06), (279, 13.21), (297, 11.46), (299, 12.73), (310, 11.87),
                  (325, 10.03), (400, 4.30), (447, 1.44), (470, 0.63), (500, 0.15)]


# ---- NASA's files, through SPICE

_loaded = None


def load(*files):
    """Makes these the only files SPICE has open, with the leap seconds and the axes described in the files' own notes."""
    global _loaded
    if _loaded == files:
        return
    sp.kclear()
    sp.furnsh(os.path.join(KERNELS, LEAPS))
    for file in files:
        sp.furnsh(os.path.join(KERNELS, file))
        if file.endswith(".bsp"):
            definition = frame_in_notes(os.path.join(KERNELS, file))
            if definition:
                sp.lmpool(definition)
    _loaded = files


@functools.lru_cache
def frame_in_notes(path):
    """Three of the descent files use axes of their own, and define them in their notes. SPICE does not read them there by itself."""
    handle = sp.spklef(path)
    _, notes, _ = sp.dafec(handle, 2000, 1000)
    block, wanted, inside = [], [], False
    for line in notes:
        if "\\begindata" in line or "\\begintext" in line:
            wanted += block if any("TKFRAME" in l for l in block) else []
            block, inside = [], "\\begindata" in line
        elif inside:
            # The Spirit and Opportunity files name the frame itself as its center, which SPICE refuses. Only Mars makes sense there.
            block.append(re.sub(r"(FRAME_-\d+_CENTER\s*=).*", r"\1 499", line.strip()))
    return wanted


def utc(text):
    load(PLANETS)
    return sp.utc2et(text)


def utc_text(t, digits=0):
    load(PLANETS)
    return sp.et2utc(t, "ISOC", digits) + "Z"


@functools.lru_cache
def span_of(file, body):
    window = sp.spkcov(os.path.join(KERNELS, file), body)
    return window[0], window[-1]


def native(files, body, center, t):
    """Straight from NASA's file. After the end of a descent file (at most a second) the craft stays where it is on Mars."""
    load(*files)
    first, last = span_of(files[-1], body)
    out = np.empty((len(t), 3))
    for i, s in enumerate(t):
        if not first - 0.01 <= s <= last + (MAX_TOUCHDOWN_SECONDS if center == MARS else 0.01):
            raise SystemExit(f"{files[-1]} does not cover {text_of(s)}")
        out[i] = sp.spkgps(body, min(max(s, first), last), "ECLIPJ2000", center)[0]
        if s > last + 0.01:
            out[i] = mars_axes(s).T @ mars_axes(last) @ out[i]
    return out


def planet(body, center, t):
    """The planets of JPL's DE440, which Horizons uses too. Mars's center is within a meter of where Mars and its moons balance (4)."""
    load(PLANETS)
    number = {MARS: 4}
    return np.array([sp.spkgps(number.get(body, body), s, "ECLIPJ2000", number.get(center, center))[0] for s in np.atleast_1d(t)])


# ---- Mars: its rotation as in AstroCore, its ellipsoid, the landing places

def app_rotation():
    """The numbers of Mars's rotation, read from AstroCore's own source."""
    text = open(ROTATION, encoding="utf-8").read()
    text = text[text.index("IauRotationElements Mars {"):]
    text = text[:text.index("]);")].replace(" / DaysPerCentury", "/36525")
    numbers = lambda kind: [[float(a) / (float(b) if b else 1) for a, _, b in re.findall(r"(-?[\d.]+)(/([\d.]+))?", line)]
                            for line in re.findall(kind + r"\((.*?)\)", text)]
    polynomials, terms = numbers("new Polynomial"), np.array(numbers("new PeriodicTerm"))
    if len(polynomials) != 3 or terms.shape != (16, 6):
        raise SystemExit("AstroCore's rotation of Mars is not written as this tool expects.")
    return polynomials, terms


_rotation = app_rotation()
TO_ECLIPTIC = sp.pxform("J2000", "ECLIPJ2000", 0.0)


def axes(pole_ra, pole_dec, spin):
    """Rotation from the J2000 ecliptic to axes given by a pole and a prime meridian (degrees, IAU way)."""
    return sp.eul2m(*np.radians([spin, 90 - pole_dec, 90 + pole_ra]), 3, 1, 3) @ TO_ECLIPTIC.T


def grid_axes(grid, t):
    """Rotation from the J2000 ecliptic to the ground of Mars, by an older set of numbers."""
    return axes(*(first + rate * t / DAY / (1 if k == 2 else 36525) for k, (first, rate) in enumerate(grid)))


def mars_axes(t):
    """Rotation from the J2000 ecliptic to the ground of Mars."""
    (alpha, delta, w), terms = _rotation
    d = t / DAY
    angle = np.radians(terms[:, 3] + terms[:, 4] * d + terms[:, 5] * d * d)
    value = lambda p, x: p[0] + p[1] * x + p[2] * x * x
    return axes(value(alpha, d / 36525) + terms[:, 0] @ np.sin(angle), value(delta, d / 36525) + terms[:, 1] @ np.cos(angle),
                value(w, d) + terms[:, 2] @ np.sin(angle))


def on_ground(craft):
    """The landing place on Mars's ellipsoid, in axes that turn with Mars."""
    latitude, longitude = np.radians(LANDINGS[craft][1:3])
    radius = EQUATOR_KM * POLE_KM / np.hypot(POLE_KM * np.cos(latitude), EQUATOR_KM * np.sin(latitude))
    return radius * np.array([np.cos(latitude) * np.cos(longitude), np.cos(latitude) * np.sin(longitude), np.sin(latitude)])


def height(t, km):
    """Height above Mars's ellipsoid."""
    return float(sp.recgeo(mars_axes(t) @ km, EQUATOR_KM, (EQUATOR_KM - POLE_KM) / EQUATOR_KM)[2])


def passing(position, km, start, end):
    """When a path comes down through a height. It must be higher at the start and lower at the end."""
    if not height(start, position(start)) > km > height(end, position(end)):
        raise SystemExit(f"The path does not come down through {km} km between {text_of(start)} and {text_of(end)}")
    while end - start > 1e-4:
        middle = (start + end) / 2
        start, end = (middle, end) if height(middle, position(middle)) > km else (start, middle)
    return end


# ---- positions at even steps, from Horizons or calculated

class Samples:
    """Ten-point Lagrange interpolation. Near the ends it uses the outermost ten samples."""
    def __init__(self, start, step, km):
        self.start, self.step, self.km, self.end = start, step, km, start + step * (len(km) - 1)

    def at(self, t):
        t = np.atleast_1d(t)
        if t.min() < self.start - 1.01 or t.max() > self.end + 1.01:
            raise SystemExit(f"No samples at {text_of(t.min())} to {text_of(t.max())}")
        u = (t - self.start) / self.step
        first = np.clip(np.floor(u).astype(int) - 4, 0, len(self.km) - 10)
        u, out = u - first, 0
        for i in range(10):
            out = out + np.prod([(u - j) / (i - j) for j in range(10) if j != i], axis=0)[:, None] * self.km[first + i]
        return out

    def state(self, t):
        return np.r_[self.at(t)[0], (self.at(t + 1) - self.at(t - 1))[0] / 2]


def horizons_series():
    """Every series needed from Horizons: name, craft, center, start and end in TDB, number of steps."""
    mars, pathfinder_end = t_text(seconds(PATHFINDER_LAST) - MARS_DAYS * DAY), PATHFINDER_LAST
    yield "pathfinder-cruise", PATHFINDER, SUN, PATHFINDER_START, mars, 7000
    yield "pathfinder-mars", PATHFINDER, MARS, mars, pathfinder_end, 7200
    earth = t_text(seconds(TIANWEN_START) + EARTH_DAYS * DAY)
    yield "tianwen-earth", TIANWEN, EARTH, TIANWEN_START, earth, 4320
    starts, ends = [earth, *TIANWEN_SEAMS], [t_text(seconds(s) - 1) for s in TIANWEN_SEAMS] + [t_text(seconds(TIANWEN_COAST))]
    for k, (a, b) in enumerate(zip(starts, ends)):
        yield f"tianwen-{k + 1}", TIANWEN, SUN, a, b, round((seconds(b) - seconds(a)) / 1800)


def t_text(t):
    return (base.datetime.datetime(2000, 1, 1, 12) + base.datetime.timedelta(seconds=round(t))).isoformat()


def samples(name):
    _, _, _, start, end, steps = next(s for s in horizons_series() if s[0] == name)
    data = np.fromfile(os.path.join(HORIZONS, name + ".f64")).reshape(-1, 4)
    step = (seconds(end) - seconds(start)) / steps
    if len(data) != steps + 1 or np.abs(data[:, 0] - jd_of(seconds(start) + step * np.arange(steps + 1))).max() > 2e-8:
        raise SystemExit(f"{name}: the samples are not at the times asked for")
    return Samples(seconds(start), step, data[:, 1:])


def sun_gravity(t, km):
    return -GM_SUN * km / np.linalg.norm(km) ** 3


def mars_gravity(t, km):
    """Mars with its flattening, and the pull of the Sun."""
    far, north, sun = np.linalg.norm(km), mars_axes(t)[2], sp.spkgps(SUN, t, "ECLIPJ2000", 4)[0]
    up, away = km @ north, sun - km
    flat = 1.5 * J2_MARS * GM_MARS * EQUATOR_KM ** 2 / far ** 5 * ((1 - 5 * (up / far) ** 2) * km + 2 * up * north)
    return -GM_MARS * km / far ** 3 - flat + GM_SUN * (away / np.linalg.norm(away) ** 3 - sun / np.linalg.norm(sun) ** 3)


def fall(gravity, t, state, end):
    """Moves a position and speed to another time, forward or back, under gravity alone (fourth-order Runge-Kutta)."""
    load(PLANETS)
    change = lambda t, y: np.r_[y[3:], gravity(t, y[:3])]
    while abs(end - t) > 1e-6:
        step = np.copysign(min(abs(end - t), max(1.0, 0.005 * np.linalg.norm(state[:3]) / np.linalg.norm(state[3:]))), end - t)
        a = change(t, state)
        b = change(t + step / 2, state + step / 2 * a)
        c = change(t + step / 2, state + step / 2 * b)
        d = change(t + step, state + step * c)
        t, state = t + step, state + step / 6 * (a + 2 * b + 2 * c + d)
    return state


def coast(gravity, t, state, start, end, step):
    state, steps = fall(gravity, t, state, start), int(np.ceil((end - start) / step))
    step, km = (end - start) / steps, [state[:3]]
    for k in range(steps):
        state = fall(gravity, start + k * step, state, start + (k + 1) * step)
        km.append(state[:3])
    return Samples(start, step, np.array(km))


def from_launch(craft, end, state):
    """Path around the Sun from the launch pad to a later position. The speed at launch is what makes it arrive there.
    Only the Sun's gravity counts, so it leaves out Earth's pull and the course corrections."""
    when, latitude, longitude = LAUNCHES[craft]
    launch = utc(when)
    load(MARS_PCK)
    pad = sp.pxform("IAU_EARTH", "ECLIPJ2000", launch) @ sp.georec(*np.radians([longitude, latitude]), 0, 6378.137, 1 / 298.257)
    start = planet(EARTH, SUN, launch)[0] + pad
    speed = fall(sun_gravity, end, state, launch)[3:]
    for _ in range(20):
        arrived = lambda v: fall(sun_gravity, launch, np.r_[start, v], end)[:3]
        miss = state[:3] - arrived(speed)
        if np.linalg.norm(miss) < 1e-3:
            return coast(sun_gravity, launch, np.r_[start, speed], launch, end, 3600)
        slopes = np.array([(arrived(speed + nudge) - arrived(speed - nudge)) / 0.02 for nudge in 0.01 * np.eye(3)]).T
        speed = speed + np.linalg.solve(slopes, miss)
    raise SystemExit(f"{LANDINGS[craft][0]}: found no path from the launch to {text_of(end)}")


def curve(points, first=None, last=None):
    """A smooth curve through points, with no overshoot between them (Fritsch and Carlson's cubic). The slopes at the ends can be given."""
    x, y = np.array(points, float).T
    step, slope = np.diff(x), np.diff(y) / np.diff(x)
    with np.errstate(divide="ignore", invalid="ignore"):
        inside = np.where(slope[:-1] * slope[1:] > 0, 3 * (step[:-1] + step[1:]) / ((2 * step[1:] + step[:-1]) / slope[:-1] + (step[1:] + 2 * step[:-1]) / slope[1:]), 0)
    m = np.r_[slope[0] if first is None else first, inside, slope[-1] if last is None else last]

    def at(t):
        k = np.clip(np.searchsorted(x, t, side="right") - 1, 0, len(step) - 1)
        u, h = (t - x[k]) / step[k], step[k]
        return ((1 + 2 * u) * (1 - u) ** 2 * y[k] + u * (1 - u) ** 2 * h * m[k] + u * u * (3 - 2 * u) * y[k + 1] + u * u * (u - 1) * h * m[k + 1])
    return at


def zhurong(start, before):
    """Zhurong's descent from 125 km up: height from its flight data, distance along the ground from its speeds, along the shortest way to the landing place.
    Returns position against time, and by how many km the heights in the figure of speeds were moved so that the distance comes out right."""
    zero, end, ground = utc(ZHURONG_ENTRY), utc(LANDINGS[TIANWEN][3]), on_ground(TIANWEN)
    base_km, t = np.linalg.norm(ground), np.linspace(start, end, 5401)
    seen = lambda t: mars_axes(t) @ before(t)[0]
    far = lambda t: float(np.linalg.norm(seen(t)))
    way = float(sp.vsep(seen(start), ground))                                  # the angle to go, seen from the middle of Mars
    up = curve([(start - zero, far(start) - base_km), *ZHURONG_HEIGHTS], first=far(start + 0.5) - far(start - 0.5))
    heights, speeds = up(t - zero), curve(ZHURONG_SPEEDS)
    falling = np.gradient(heights, t)

    def along(shift):
        """Angle gone along the ground, for every moment."""
        speed = speeds(np.clip(heights - shift, *np.array(ZHURONG_SPEEDS)[[0, -1], 0])) / 1000
        flat, opened = np.sqrt(np.maximum(speed ** 2 - falling ** 2, 0)), t - zero > ZHURONG_PARACHUTE
        flat[opened] = flat[~opened][-1] * np.exp(-(t[opened] - zero - ZHURONG_PARACHUTE) / PARACHUTE_SECONDS)
        rate = flat / (base_km + heights)
        return np.r_[0, np.cumsum((rate[1:] + rate[:-1]) / 2 * np.diff(t))]

    low, high = -MAX_SPEED_SHIFT_KM, MAX_SPEED_SHIFT_KM
    if not along(low)[-1] > way > along(high)[-1]:
        raise SystemExit("Zhurong: the speeds do not lead to the landing place.")
    while high - low > 1e-9:
        middle = (low + high) / 2
        low, high = (middle, high) if along(middle)[-1] > way else (low, middle)
    gone = along(low)
    plain = float(along(0)[-1] * base_km)
    print(f"Zhurong: {plain:.0f} km along the ground by the speeds as read, {way * base_km:.0f} km to the landing place; heights of the speeds moved {low:.2f} km")
    first = seen(start) / far(start)
    side = np.cross(np.cross(first, ground), first)
    side /= np.linalg.norm(side)

    def position(when):
        out = []
        for s in np.atleast_1d(when):
            angle = np.interp(s, t, gone) * way / gone[-1]
            out.append(mars_axes(s).T @ ((base_km + float(up(s - zero))) * (np.cos(angle) * first + np.sin(angle) * side)))
        return np.array(out)
    return position, plain, way * base_km, low


def straight(craft, start, before):
    """A straight line to the landing place, seen by somebody who turns with Mars. It starts at the speed the path had before it and
    slows down to END_SPEED. The slowing-down is a simple curve, not measured: after the part u of the time the craft has done the part
    e u + (1 - e) (1 - (1 - u)^n) of the way, where e is what the end speed alone would cover in the whole time."""
    end, ground = utc(LANDINGS[craft][3]), on_ground(craft)
    seen = lambda t: mars_axes(t) @ before(t)[0]
    above, speed = seen(start), np.linalg.norm(seen(start) - seen(start - 5)) / 5
    length = np.linalg.norm(ground - above)
    e = float(END_SPEED * (end - start) / length)
    n = float((speed * (end - start) / length - e) / (1 - e))
    braking = 1000 * (1 - e) * n * (n - 1) * length / (end - start) ** 2 / 9.81
    print(f"{LANDINGS[craft][0]}: straight for {length:.1f} km in {end - start:.1f} s, from {1000 * speed:.0f} to {1000 * END_SPEED:.0f} m/s, "
          f"e = {e:.3f}, n = {n:.2f}, braking at most {braking:.1f} g")
    if not (0 < e < 1 < n and braking <= MAX_BRAKING_G):
        raise SystemExit("No curve fits these speeds, or it brakes too hard.")

    def way(t):
        left = max(0.0, (end - t) / (end - start))
        return e * (1 - left) + (1 - e) * (1 - left ** n)
    return lambda t: np.array([mars_axes(s).T @ (above + (ground - above) * way(s)) for s in np.atleast_1d(t)])


def measured(label_times=False, todays_grid=False):
    """Pathfinder's descent, worked out at NASA from the push its sensors measured: start, end, and position from Mars's center.
    The two choices are for the credits, which say how far off the other ways to read the table would be."""
    table = np.loadtxt(os.path.join(KERNELS, MEASURED), delimiter=",", usecols=(0, 2, 3, 4))       # clock, height, latitude, longitude
    count, when = MEASURED_CLOCK
    times = utc(MEASURED_LABEL_START) + table[:, 0] - table[0, 0] if label_times else utc(when) + table[:, 0] - count

    def position(t):
        out = []
        for s in np.atleast_1d(t):
            up, latitude, longitude = (np.interp(s, times, table[:, k]) for k in (1, 2, 3))
            turn = mars_axes(s) if todays_grid else grid_axes(OLD_GRID, s)
            out.append(turn.T @ sp.latrec(MEASURED_GROUND_KM + up, *np.radians([longitude, latitude])))
        return np.array(out)
    return times[0], times[-1], position


def radioed(vector, of_date=True):
    """A position and speed radioed by Tianwen-1 from Mars, turned to the J2000 ecliptic. Its axes are Mars's equator, with x where that
    crosses Earth's J2000 equator. They fit when taken for the day itself, with the IAU's numbers of 2000."""
    when, numbers = vector
    t = utc(when)
    centuries = t / DAY / 36525 if of_date else 0
    turn = axes(*(first + rate * centuries for first, rate in GRID_2000[:2]), 0).T
    return t, np.r_[turn @ numbers[:3], turn @ numbers[3:]]


# ---- the paths

class Stretch(base.Stretch):
    """Part of a path with one source, label and center, and the corrections that join it to its neighbors."""
    def __init__(self, craft, start, end, file, label, center, source):
        super().__init__(craft, start, end, file, label, center)
        self.source = source

    def from_sun(self, t):
        return self.at(t) + (0 if self.center == SUN else planet(self.center, SUN, t))

    @property
    def solid(self):
        return self.label in SOLID

    def moved(self, t):
        """How far the corrections move the path at a time."""
        return float(np.linalg.norm(self.at(t) - self.source(np.atleast_1d(t))))


def nasa(craft):
    cruise, planets, body, descent = FILES[craft]
    files = [planets, cruise] if planets else [cruise]
    start, entry, down = span_of(cruise, craft)[0], span_of(descent, body)[0], utc(LANDINGS[craft][3])
    if abs(span_of(descent, body)[1] - down) > MAX_TOUCHDOWN_SECONDS:
        raise SystemExit(f"{descent} ends more than {MAX_TOUCHDOWN_SECONDS} s from the published touchdown")
    leave, near = start + EARTH_DAYS * DAY, down - MARS_DAYS * DAY
    part = lambda a, b, center, naif: Stretch(craft, a, b, cruise, TRACKED, center, lambda t: native(files, craft, naif, t))
    seam = seconds(NEAR_EARTH_SEAMS[craft]) if craft in NEAR_EARTH_SEAMS else None
    first = [part(start, leave, EARTH, EARTH)]
    if seam:                                               # a millisecond to each side, because the file has both solutions at the seam itself
        first = [Stretch(craft, start, seam, cruise, TRACKED, EARTH, lambda t: native(files, craft, EARTH, np.minimum(t, seam - 0.001))),
                 Stretch(craft, seam, leave, cruise, TRACKED, EARTH, lambda t: native(files, craft, EARTH, np.maximum(t, seam + 0.001)))]
    last = Stretch(craft, entry, down, descent, TRACKED, MARS, lambda t: native([descent], body, MARS, t))
    return first + [part(leave, near, SUN, SUN), part(near, entry, MARS, 4),
            last], *land(last, down, last.source(np.array([down]))[0])


def pathfinder():
    craft, cruise, near = PATHFINDER, samples("pathfinder-cruise"), samples("pathfinder-mars")
    made = from_launch(craft, cruise.start, cruise.state(cruise.start))
    leave = made.start + EARTH_DAYS * DAY
    start, end, position = measured()
    falling = coast(mars_gravity, near.end, near.state(near.end), near.end, start, 1)
    gap = float(np.linalg.norm(position(start)[0] - falling.at(start)[0]))
    print(f"Pathfinder: the measured descent starts {gap:.1f} km from JPL's path")
    if gap > MAX_MEASURED_GAP_KM:
        raise SystemExit(f"Over {MAX_MEASURED_GAP_KM} km")
    descent = Stretch(craft, start, end, MEASURED, TRACKED, MARS, position)
    ground = on_ground(craft)
    lift = land(descent, utc(LANDINGS[craft][3]), mars_axes(utc(LANDINGS[craft][3])).T @ (ground * MEASURED_GROUND_KM / np.linalg.norm(ground)))
    return [Stretch(craft, made.start, leave, "calculated from the launch", CALCULATED, EARTH, lambda t: made.at(t) - planet(EARTH, SUN, t)),
            Stretch(craft, leave, cruise.start, "calculated from the launch", CALCULATED, SUN, made.at),
            Stretch(craft, cruise.start, near.start, "JPL Horizons", TRACKED, SUN, cruise.at),
            Stretch(craft, near.start, near.end, "JPL Horizons", TRACKED, MARS, near.at),
            Stretch(craft, near.end, start, "coasting", CALCULATED, MARS, falling.at), descent,
            Stretch(craft, end, utc(LANDINGS[craft][3]), "straight line", CALCULATED, MARS, straight(craft, end, descent.at))], *lift


def tianwen():
    craft, earth = TIANWEN, samples("tianwen-earth")
    out = [Stretch(craft, earth.start, earth.end, "JPL Horizons", VOLUNTEERS, EARTH, earth.at)]
    starts = [earth.end, *map(seconds, TIANWEN_SEAMS)]
    predicted, near = seconds(TIANWEN_PREDICTED), seconds(TIANWEN_COAST)
    for k, (a, b) in enumerate(zip(starts, starts[1:] + [predicted])):
        out.append(Stretch(craft, a, b, "JPL Horizons", VOLUNTEERS, SUN, samples(f"tianwen-{k + 1}").at))
    out.append(Stretch(craft, predicted, near, "JPL Horizons", PREDICTED, SUN, out[-1].source))
    arriving = arrival()
    out.append(Stretch(craft, near, arriving.end, "coasting", CALCULATED, MARS, arriving.at))
    t, state = radioed(RADIOED_DESCENT)
    start, down = utc(TIANWEN_LAST_HOUR), utc(LANDINGS[craft][3])
    falling = coast(mars_gravity, t, state, start, start + 3300, 30)
    entry = passing(lambda t: falling.at(t)[0], ENTRY_KM, falling.start, falling.end)
    return out + [Stretch(craft, start, entry, "coasting", CALCULATED, MARS, falling.at),
                  Stretch(craft, entry, down, ZHURONG_FIGURES, CALCULATED, MARS, zhurong(entry, falling.at)[0])], None, entry


def arrival():
    """Tianwen-1's last days before Mars, from the position it radioed on February 7."""
    when, numbers = RADIOED_CRUISE
    t = utc(when)
    state = np.r_[TO_ECLIPTIC @ numbers[:3], TO_ECLIPTIC @ numbers[3:]] - sp.spkgeo(4, t, "ECLIPJ2000", SUN)[0]
    return coast(mars_gravity, t, state, seconds(TIANWEN_COAST), utc(TIANWEN_ARRIVAL), 60)


def frame_test():
    """Tianwen-1's Mars-centered axes, tried on a position that the coasted path reaches too. Returns km apart with the axes of the day and of 2000."""
    off = []
    for of_date in (True, False):
        t, state = radioed(RADIOED_FRAME, of_date)
        off.append(float(np.linalg.norm(arrival().at(t)[0] - state[:3])))
    print(f"Tianwen-1's axes: {off[0]:.1f} km from the coasted path with Mars's equator of the day, {off[1]:.1f} km with that of 2000")
    if off[0] > MAX_FRAME_KM:
        raise SystemExit(f"Over {MAX_FRAME_KM} km: the descent can't be taken from the radioed position.")
    return off


def land(descent, down, real):
    """Moves a descent so that it ends on the app's ground: nothing at 125 km up, all of it at touchdown. "real" is where the craft came down,
    from Mars's center. Returns what was corrected, and when the craft passes 125 km."""
    entry = passing(lambda t: descent.at(t)[0], ENTRY_KM, descent.start, descent.end)
    km = mars_axes(down).T @ on_ground(descent.craft) - real
    size = float(np.linalg.norm(km))
    descent.offsets.append((down, -1, down - entry, km))
    found = dict(craft=descent.craft, jdTdb=jd_of(down), date=text_of(down), label=descent.label, onto=None, km=size, days=(down - entry) / DAY,
                 after=False, file=descent.file, ontoFile="landing place", ontoCenter=MARS)
    if size > MAX_SITE_KM:
        raise SystemExit(f"{found}: over the {MAX_SITE_KM} km limit for a landing")
    return found, entry


def join(path):
    """Moves stretches so that they meet. Returns what was corrected.
    A dashed stretch bends to a solid one. Otherwise a Sun-centered one bends to a planet-centered one, and an earlier one to a later one."""
    found = []
    for a, b in zip(path, path[1:]):
        t = a.end
        if t < b.start:                                # Tianwen-1 in orbit
            continue
        if a.solid != b.solid:
            bent, kept = (b, a) if a.solid else (a, b)
        elif (a.center == SUN) != (b.center == SUN):
            bent, kept = (a, b) if a.center == SUN else (b, a)
        else:
            bent, kept = a, b
        km = (kept.from_sun(t) - bent.from_sun(t))[0]
        size = float(np.linalg.norm(km))
        if size < 1e-2:
            continue
        fade = min(EASE_DAYS * DAY, (bent.end - bent.start) / 2)
        bent.offsets.append((t, 1 if bent is b else -1, fade, km))
        found.append(dict(craft=bent.craft, jdTdb=jd_of(t), date=text_of(t), label=bent.label, onto=kept.label, km=size, days=fade / DAY,
                          after=bent is b, file=bent.file, ontoFile=kept.file, ontoCenter=kept.center))
        limit = MAX_SOLID_KM if bent.solid else MAX_DASHED_KM
        if size > limit:
            raise SystemExit(f"{found[-1]}: over the {limit:,} km limit for this label")
    return found


def paths():
    """Every craft with its stretches, all corrections, and when each descent passes 125 km."""
    out, corrections, entries = {}, [], {}
    for craft in LANDINGS:
        out[craft], lift, entries[craft] = pathfinder() if craft == PATHFINDER else tianwen() if craft == TIANWEN else nasa(craft)
        corrections += join(out[craft]) + ([lift] if lift else [])
    return out, corrections, entries


def seconds_down(path, entry):
    """Every second from 125 km up, and the touchdown."""
    return np.r_[np.arange(entry, path[-1].end - 1e-3, 1.0), path[-1].end]


def climb(heights):
    """The most a craft goes up again after it has been lower, in meters."""
    return 1000 * float((np.array(heights) - np.minimum.accumulate(heights)).max())


def climbs(path, entry):
    """That climb on the path, and on its source before it is moved onto the app's ground."""
    piece, moments = lambda t: [s for s in path if s.start <= t][-1], seconds_down(path, entry)
    return (climb([height(t, piece(t).at(t)[0]) for t in moments]),
            climb([height(t, piece(t).source(np.array([t]))[0]) for t in moments]))


def limit_parts(stretch):
    """The stretch, cut where it comes within 1,000 km of Mars's ground: [(start, end, limit of the fit in km)]."""
    if stretch.center != MARS:
        return [(stretch.start, stretch.end, FIT_CRUISE_KM if stretch.center == SUN else FIT_NEAR_KM)]
    position = lambda t: stretch.at(t)[0]
    if stretch.file == ZHURONG_FIGURES:
        near = utc(ZHURONG_ENTRY) + ZHURONG_NEAR_GROUND
        return [(stretch.start, near, ZHURONG_FIT_KM[0]), (near, stretch.end, ZHURONG_FIT_KM[1])]
    if height(stretch.start, position(stretch.start)) <= LOW_KM:
        return [(stretch.start, stretch.end, FIT_LOW_KM)]
    if height(stretch.end, position(stretch.end)) >= LOW_KM:
        return [(stretch.start, stretch.end, FIT_NEAR_KM)]
    low = passing(position, LOW_KM, stretch.start, stretch.end)
    return [(stretch.start, low, FIT_NEAR_KM), (low, stretch.end, FIT_LOW_KM)]


# ---- the commands

def fetch():
    os.makedirs(KERNELS, exist_ok=True)
    os.makedirs(HORIZONS, exist_ok=True)
    for file, (folder, sha, _) in DOWNLOADS.items():
        path = os.path.join(KERNELS, file)
        if not os.path.exists(path):
            with urllib.request.urlopen(urllib.request.Request((NAIF if folder[:4] != "http" else "") + folder + file, headers=AGENT), timeout=300) as r, open(path + ".part", "wb") as f:
                f.write(r.read())
            os.replace(path + ".part", path)
            time.sleep(1)
        if hashlib.sha256(open(path, "rb").read()).hexdigest() != sha:
            raise SystemExit(f"{file} is not the file this tool was written for (its SHA-256 differs). Read its notes again.")
        print(f"{file}: {os.path.getsize(path):,} bytes")
    for name, craft, center, start, end, steps in horizons_series():
        path = os.path.join(HORIZONS, name + ".f64")
        if not os.path.exists(path):
            _, rows = horizons(craft, center, START_TIME=f"'{start}'", STOP_TIME=f"'{end}'", STEP_SIZE=f"'{steps}'")
            with open(path + ".part", "wb") as f:
                array.array("d", rows.ravel().tolist()).tofile(f)
            os.replace(path + ".part", path)
        samples(name)
        print(f"{name}: {steps + 1} samples from {start} to {end} TDB")


def test_calculation():
    """The calculated start of Pathfinder's path, tried on the six missions whose real start is known: worst error as a part of the path's length."""
    days, errors = seconds(PATHFINDER_START) - utc(LAUNCHES[PATHFINDER][0]), {}
    for craft in FILES:
        stretches, *_ = nasa(craft)
        real = lambda t: native([f for f in (FILES[craft][1], FILES[craft][0]) if f], craft, SUN, np.atleast_1d(t))
        end = utc(LAUNCHES[craft][0]) + days
        made = from_launch(craft, end, np.r_[real(end)[0], (real(end + 1) - real(end - 1))[0] / 2])
        times = np.linspace(stretches[0].start, end, 500)
        track, error = real(times), np.linalg.norm(real(times) - made.at(times), axis=1).max()
        errors[craft] = (float(error), float(error / np.linalg.norm(np.diff(track, axis=0), axis=1).sum()))
        print(f"Calculated start tried on {LANDINGS[craft][0]}: worst {errors[craft][0]:,.0f} km, {100 * errors[craft][1]:.3f}% of the path")
        if errors[craft][1] > CHECK_CALCULATED:
            raise SystemExit(f"Over {100 * CHECK_CALCULATED}%")
    return errors


def build():
    errors, frames = test_calculation(), frame_test()
    stretches, corrections, entries = paths()
    tracks = []
    for craft, path in stretches.items():
        pieces = []
        for s in path:
            for a, b, limit in limit_parts(s):
                got, worst = fit(s.at, a, b, limit, shortest=2)
                pieces += [(p, q, s.center, s.label, c) for p, q, c in got]
                print(f"{LANDINGS[craft][0]:12} {text_of(a)} to {text_of(b)}  {LABELS[s.label]:33} from {NAMES[s.center]:5} "
                      f"{len(got):4} pieces, max error {worst:.3f} km", flush=True)
        tracks.append((craft, pieces))
    print("Corrections:")
    for c in corrections:
        print("  " + correction_text(c))
    for craft, t in entries.items():
        print(f"{LANDINGS[craft][0]} passes {ENTRY_KM:.0f} km at {utc_text(t)}, {(stretches[craft][-1].end - t) / 60:.1f} minutes before touchdown")
    content = pack(tracks)
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    with open(PATHS, "wb") as f:
        f.write(content)
    write_credits(stretches, corrections, entries, errors, frames)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def correction_text(c):
    size = f"{c['days']:.1f} days" if c["days"] >= 1 else f"{c['days'] * 1440:.1f} minutes"
    return (f"{LANDINGS[c['craft']][0]} {c['date']}  {LABELS[c['label']]} piece ({c['file']}) moved {c['km']:,.2f} km onto "
            f"{c['ontoFile']}, fading over the {size} {'after' if c['after'] else 'before'}")


def credit_facts(stretches):
    """The numbers in the text of the credits, worked out again each time. Stops where the text itself says more than they do."""
    facts, near = {}, samples("pathfinder-mars")
    real = lambda t: (near.at(t) if t <= near.end else stretches[PATHFINDER][-3].source(np.array([t])))[0]
    falling = coast(mars_gravity, near.end, near.state(near.end), near.end, near.end + 60, 1)
    start, end, position = measured()
    facts["clock"] = utc(MEASURED_LABEL_START) - start
    for label_times in (False, True):
        for todays_grid in (False, True):
            first, _, place = measured(label_times, todays_grid)
            facts[label_times, todays_grid] = float(np.linalg.norm(place(first)[0] - falling.at(first)[0]))
    facts["top"], facts["bottom"] = (float(np.linalg.norm(position(t)[0])) - MEASURED_GROUND_KM for t in (start, end))
    facts["jpl_end"] = height(near.end, near.at(near.end)[0])
    when, far, latitude, longitude, *_ = PRINTED_START
    facts["printed"] = float(np.linalg.norm(grid_axes(OLD_GRID, utc(when)).T @ sp.latrec(far, *np.radians([longitude, latitude])) - real(utc(when))))
    east = [float(np.degrees(sp.reclat(grid_axes(OLD_GRID, t) @ position(t)[0])[1])) % 360 for t in (end - 1, end)]
    if not east[1] < east[0] < LANDINGS[PATHFINDER][2]:
        raise SystemExit("Pathfinder's table, on today's grid, does not end past the landing place and moving away.")
    ends, grids, drops = [], [], []
    for craft in LANDINGS:
        s, down = stretches[craft][-1], utc(LANDINGS[craft][3])
        if craft in FILES:
            ground = mars_axes(down) @ s.source(np.array([down]))[0]
            ends.append(float(np.linalg.norm(ground)) * sp.vsep(ground, on_ground(craft)))
            drops.append(-height(down, s.source(np.array([down]))[0]))
            grids.append(float(np.linalg.norm((grid_axes(GRID_2000, down).T - mars_axes(down).T) @ on_ground(craft))))
    drops.append(float(np.linalg.norm(on_ground(PATHFINDER))) - MEASURED_GROUND_KM)
    facts.update(ends=max(ends), grids=max(grids), least=min(drops), most=max(drops))
    for craft, (latitude, longitude) in RADIO_PLACES.items():
        away = 3394 * sp.vsep(*(sp.latrec(1, *np.radians([b, a])) for a, b in ((latitude, longitude), LANDINGS[craft][1:3])))
        if f" {away:.1f} km away" not in LANDINGS[craft][7]:
            raise SystemExit(f"{LANDINGS[craft][0]}: the place found by radio is {away:.2f} km away, not what the remark says")
    facts["late"] = [(stretches[craft][0].start - utc(LAUNCHES[craft][0])) / 60 for craft in FILES]
    return facts


def write_credits(stretches, corrections, entries, errors, frames):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        old = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in old:
            raise SystemExit(f"MARS-CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = old[old.index(EVENT_HEADING):]
    name = lambda craft: LANDINGS[craft][0]
    coasted, descent, last = stretches[PATHFINDER][-3:]
    pathfinder_gap = next(c["km"] for c in corrections if c["craft"] == PATHFINDER and c["file"] == coasted.file)
    pathfinder_up, pathfinder_left = np.linalg.norm(descent.source(np.array([descent.end]))[0]) - MEASURED_GROUND_KM, last.end - last.start
    falling = stretches[TIANWEN][-2]
    _, zhurong_km, zhurong_way, zhurong_shift = zhurong(falling.end, falling.at)
    radar = last.end - PATHFINDER_RADAR[0]
    radar_up, facts = height(radar, last.at(radar)[0]), credit_facts(stretches)
    def day(text):
        date = base.datetime.date.fromisoformat(text)
        return f"{date:%B} {date.day}, {date.year}"

    rises = {craft: climbs(stretches[craft], entries[craft]) for craft in (CURIOSITY, PERSEVERANCE)}
    moment = lambda vector: vector[0].replace("T", " ") + " UTC"
    solid = sum(path[-1].solid or path[-2].solid for path in stretches.values())
    almost = 100 * max(part for _, part in errors.values())
    lines = ["# Paths to Mars: sources and credits", "",
             "`mars.paths` is made by `tools/missions/build_mars_paths.py`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC. Heights are above Mars's smooth shape (the IAU ellipsoid,",
             f"{EQUATOR_KM:,.2f} km at the equator and {POLE_KM:,.2f} km at the poles), which is also the app's Mars.", "",
             "Credit: NASA/JPL-Caltech. Paths from NASA's Navigation and Ancillary Information Facility (NAIF) and JPL Horizons.",
             "Tianwen-1: volunteers received the positions that the probe radioed, and calculated its path from them: Daniel Estévez",
             "(https://destevez.net/tag/tianwen/), AMSAT-DL with the 20 m dish at Bochum, Germany, Paul Marsh, r00t.cz and others.",
             "The path of the first nine days is by Bill Gray (https://www.projectpluto.com/pluto/mpecs/tianwea.htm).", "",
             "**A solid line was fitted to real tracking. Everything else is dashed.** "
             f"In {['no', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight'][solid]} descents the solid line goes on near Mars with",
             "measurements on board, joined to the tracked path.", "",
             "**Tianwen-1 is an exception.** No official path from China was found for its flight to Mars (its descent was published). Only the first nine days, to August 1, 2020, are a fit to what volunteers",
             "measured: where they saw the probe in their telescopes. After that, the solid line rests on positions and speeds that the probe itself radioed to",
             "Earth. Volunteers received them and calculated the path from there. Those numbers come from China's own tracking, or from its plan for a burn.",
             "See \"Where Tianwen-1's path comes from\" below.", "",
             "## NASA's path files", "", f"From {NAIF}", "", "| File | Used for | What its own notes say |", "|---|---|---|"]
    uses = {file: name(craft) for craft, (cruise, _, _, descent) in FILES.items() for file in (cruise, descent)}
    lines += [f"| `{file}` | {uses[file]}, Tracked | {notes} |" for file, (_, _, notes) in DOWNLOADS.items() if notes]
    lines += ["", "Curiosity's and Perseverance's descents follow the motion sensor on board, about a meter from the middle of the rover.", "",
              "SHA-256 of each file, with the planets, leap seconds and the rotation of Mars that go with them:", ""]
    lines += [f"- `{folder}{file}` `{sha}`" for file, (folder, sha, _) in DOWNLOADS.items()]
    lines += ["", "## Labels", "", "| Craft | From | Label | From the center of | Source |", "|---|---|---|---|---|"]
    for craft, path in stretches.items():
        lines += [f"| {name(craft)} | {text_of(s.start)} | {LABELS[s.label]} | {NAMES[s.center]} | {s.file} |" for s in path]
    lines += ["", f"Each path ends at touchdown. The six from NASA's files start when the files do, {min(facts['late']):.0f} to {max(facts['late']):.0f} minutes after launch.",
              f"Tianwen-1 has no path from {TIANWEN_ARRIVAL[:10]} to {TIANWEN_LAST_HOUR[:10]}, when it was in orbit around Mars.", "",
              "JPL Horizons says of its Pathfinder path: \"Final trajectory reconstruction from nav team up to landing\". (It stops before the descent.)", "",
              "## Where Tianwen-1's path comes from", "",
              "JPL Horizons has it from the volunteers, and calls it \"UNOFFICIAL\".", "",
              "- **July 23 to August 1, 2020.** Bill Gray's fit to positions that volunteers measured with telescopes.",
              f"- **August 1 to {day(TIANWEN_PREDICTED)}.** The probe radioed its own position and speed every 32 seconds. The volunteers took those numbers and calculated onward.",
              "  Daniel Estévez says they are \"estimated on ground by the Chinese DSN using ranging measurements\" (DSN: its network of ground stations;",
              "  https://destevez.net/2020/07/tracking-tianwen-1s-orbit-to-mars/). Just after a burn they may come from the plan and not from the result, as",
              "  he says of the one of August 1 (https://destevez.net/2020/08/tianwen-1-tcm-1/). After those of October 9 and 28 the numbers changed some days",
              "  later, once China had measured the new path, and his final paths use the changed ones (https://destevez.net/2020/10/tianwen-1-dsm-final-trajectory/,",
              "  https://destevez.net/2020/11/tianwen-1-tcm3-final-trajectory/).",
              f"- **From {day(TIANWEN_PREDICTED)} on** the line is dashed. The next section says what it is.", "",
              "**License.** The data in Daniel Estévez's repository https://github.com/daniestevez/jupyter_notebooks, where his calculations for Tianwen-1 are,",
              "are under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/), \"to the extent where this is possible\". The positions used here were copied from",
              "his blog posts. The pages of his blog that were read state no license. What was changed: the positions were turned to other axes; the path was",
              "calculated onward from them, joined, moved by the corrections below, and stored as polynomials.", "",
              "## What is calculated", "",
              f"**Pathfinder's first two months.** JPL Horizons has Pathfinder only from {PATHFINDER_START[:10]}. The path before that goes from the launch pad",
              f"({LAUNCHES[PATHFINDER][0][:16].replace('T', ' ')} UTC) to JPL's first position, under the Sun's gravity alone. It leaves out Earth's pull and the course",
              "corrections. The same calculation, made for the six missions whose real start is known, was wrong by at most:", "",
              "| " + " | ".join(name(c) for c in errors) + " |", "|" + "---|" * len(errors),
              "| " + " | ".join(f"{km:,.0f} km, {100 * part:.3f}%" for km, part in errors.values()) + " |", "",
              f"The percentage is of the path's length. So Pathfinder's dashed start is probably about as close, within about {np.ceil(10 * almost) / 10:.1f}%. It is not measured.", "",
              f"**Pathfinder's last kilometers.** The measured descent (next section) ends {pathfinder_up:.1f} km up, {pathfinder_left:.0f} seconds before touchdown. From there the",
              "path is a straight line to the landing place, seen from the ground of Mars. It starts at the craft's own speed and slows down to",
              f"{1000 * END_SPEED:.0f} m/s. **The slowing-down is a simple curve, not measured.** The real craft came down by parachute, at 68 m/s when its radar found the",
              f"ground {PATHFINDER_RADAR[1]} km down, and at 61 m/s when its rockets fired 98 m up",
              "(https://pds.nasa.gov/data/mpfl-m-asimet-4-ddr-edl-v1.0/mpam_0001/document/edler_ds.htm). The curve is a little slower because the app's smooth",
              f"ground is higher than the real one, which leaves less way to fall. {PATHFINDER_RADAR[0]} seconds before landing the craft was {PATHFINDER_RADAR[1]} km up; here it is {radar_up:.1f} km.", "",
              f"Also calculated: the {coasted.end - coasted.start:.0f} seconds between JPL's last position, {facts['jpl_end']:.0f} km up, and the start of the measured descent.", "",
              f"**Tianwen-1's last days before Mars.** JPL's copy of the volunteers' path is a forecast after {day(TIANWEN_PREDICTED)}: it has no course",
              f"corrections after that. From {TIANWEN_COAST} the path is coasted, both ways, from the position the probe radioed home on",
              f"{moment(RADIOED_CRUISE)} (https://destevez.net/2021/02/tianwen-1-mars-centric-state-vectors/), to {TIANWEN_ARRIVAL[:16].replace('T', ' ')} UTC.",
              "It leaves out the course correction of 2021-02-05 12:00 UTC, about 0.64 m/s (https://destevez.net/?p=9609), and the burn that put the",
              "probe in orbit, from 11:52 UTC on February 10 (https://www.chinadaily.com.cn/a/202102/10/WS6023d925a31024ad0baa8a92.html).", "",
              f"**Tianwen-1's landing.** The last hour is coasted from the position radioed on {moment(RADIOED_DESCENT)}. That position was probably",
              "planned, not measured: the page says it \"most likely corresponds to a pre-programmed expected trajectory rather than the actual results of the",
              "burn\" (https://destevez.net/2021/05/tianwen-1-landing/). But it fits the real flight. China's engineers published that the lander entered the",
              f"atmosphere at {ZHURONG_ENTRY[11:]} UTC; this path passes {ENTRY_KM:.0f} km at {utc_text(entries[TIANWEN], 1)[11:-1]}.", "",
              "From there the shape of the descent is real, but the line stays dashed, because the positions themselves were not found published. They are put together here:", "",
              "- **Height.** Read from the line of the flight data in figure 9a of Huang and others (2021). The line jumps up by 1.3 km 298 seconds after the entry,",
              f"  where the radar corrected the height; here the craft goes smoothly between the two. So the height is within {MAX_HEIGHT_OFF_KM} km of the published one. The last",
              "  32 seconds follow the text of Huang and others (2022): waiting 100 m up, and 1.5 m/s at the end.",
              f"- **Distance along the ground.** From the speeds in figure 5a of Wei and others (2022), which were read from a picture. They lead to {zhurong_km:.0f} km; the",
              f"  landing place is {zhurong_way:.0f} km from where the descent starts. Moving the heights in that figure by {abs(zhurong_shift):.1f} km makes the two agree. It is probably good to about 10 km.",
              f"  After the parachute opens, the speed along the ground is not read from a figure. It is assumed to fade, by a factor of 2.7 every {PARACHUTE_SECONDS} seconds,",
              "  which takes it from Mach 1.8 to about 0.5 in the 20 seconds that the papers give. The 2.7 km that the craft drifted sideways in the last 10 km are left out.",
              "- **Direction.** The shortest way to the landing place. The real craft turned a little to both sides.",
              "- **Time.** Touchdown is 537 seconds after the entry: 279 to the parachute, 168 under it and 90 on the engine. Wei and others (2022) say 510 seconds. The app",
              "  uses 537, because Huang and others (2021) have it in their text and in both figures of the height, and Rao and others (2022) have it too. And 510 seconds",
              "  would be 7:17 a.m. in Beijing, where 7:18 was announced.", "",
              "The papers:", "",
              "- Huang and others (2021), \"The Tianwen-1 Guidance, Navigation, and Control for Mars Entry, Descent, and Landing\",",
              "  https://www.sciopen.com/article/10.34133/2021/9846185 . CC BY 4.0.",
              "- Wei and others (2022), \"Tianwen-1 Mars entry vehicle trajectory and atmosphere reconstruction preliminary analysis\",",
              "  https://link.springer.com/article/10.1007/s42064-021-0116-y . CC BY 4.0.",
              "- Huang and others (2022), \"Powered-descent landing GNC system design and flight results for Tianwen-1 mission\",",
              "  https://link.springer.com/article/10.1007/s42064-021-0118-9 . CC BY 4.0.",
              "- Wang and others (2022), \"Landing site positioning and descent trajectory reconstruction of Tianwen-1 on Mars\",",
              "  https://link.springer.com/article/10.1007/s42064-021-0121-1 . CC BY 4.0. Read to check the landing place and the last 10 km; nothing in the path is from it.",
              "- Rao and others (2022), \"Design and implementation of the Mars entry, descent, and landing system for the Tianwen-1 mission\" (in Chinese),",
              "  https://doi.org/10.1360/SST-2021-0548 . Read to check the times, which agree; nothing in the path is from it. No license was seen in it.", "",
              "What was changed: curves were read from the figures, made smooth, and turned into positions. The license is at https://creativecommons.org/licenses/by/4.0/ .", "",
              "The probe gives its radioed positions on axes of its own, which are not documented. With Mars's equator of the day",
              f"as the axes (IAU 2000 numbers), the one of {moment(RADIOED_FRAME)} is {frames[0]:.0f} km from the coasted path. With the equator of 2000,",
              f"which the volunteers used, it is {frames[1]:.0f} km off. So the app uses the equator of the day.", "",
              "## Pathfinder's measured descent", "",
              f"From {facts['top']:.0f} km to {facts['bottom']:.0f} km above the landing place the path is NASA's own reconstruction, in the Planetary Data System:",
              f"`{DOWNLOADS[MEASURED][0]}{MEASURED}`. It was worked out from the push measured by the sensors on",
              "board, starting from a position and speed that the navigation team had fitted to tracking. So it is of the same kind as the other six descents.",
              f"What its description ({MEASURED_NOTES}) says, and how it is used:", "",
              f"- **Time.** The times in its label are {facts['clock']:.1f} seconds late: the description gives a better setting of the probe's clock, which \"has not been",
              "  incorporated\" in the file. It is used here.",
              "- **Place.** Latitude from Mars's center. Longitude to the east on the map grid of 1997, as its landing place (326.48°) shows. On today's grid the",
              "  craft would have been past the landing place already, and still moving away.",
              f"- **Height** above the landing place, which it puts {MEASURED_GROUND_KM} km from Mars's center.",
              f"- **Accuracy.** It gives none for the path. For the starting position it gives (1 sigma) {PRINTED_START[4]} km in height and {PRINTED_START[5]}° and "
              f"{PRINTED_START[6]}° in place, about {np.radians(PRINTED_START[5]) * PRINTED_START[1]:.1f}",
              f"  and {np.radians(PRINTED_START[6]) * PRINTED_START[1] * np.cos(np.radians(PRINTED_START[2])):.1f} km. The place printed there ({PRINTED_START[2]:.0f}° N, {PRINTED_START[3]}° E) is {facts['printed']:.0f} km from JPL's path at that moment. The table itself fits JPL's path.",
              f"- **Check.** Read this way, it starts {pathfinder_gap:.1f} km from JPL's path, coasted to the same moment. The other ways to read it:",
              f"  {facts[True, False]:.1f} km with the label's times, {facts[False, True]:.1f} km with today's grid, and {facts[True, True]:.1f} km with both. The last is slightly closer, but the "
              "distance alone",
              "  does not decide it. The grid follows from the landing place, and the time from the note about the clock.",
              f"  Neither solid path is moved for this. The dashed {coasted.end - coasted.start:.0f} seconds between them bend to meet the measured descent.", "",
              "## Landing places", "",
              "Latitude from Mars's center, longitude to the east, on today's map grid (IAU 2000 and later).", "",
              "| Craft | Place | Latitude | Longitude | Touchdown, UTC | Passes 125 km, UTC | Moved at touchdown |", "|---|---|---|---|---|---|---|"]
    moved = {c["craft"]: f"{c['km']:.1f} km" for c in corrections if c["onto"] is None}
    for craft, (title, latitude, longitude, when, place, *_) in LANDINGS.items():
        lines.append(f"| {title} | {place} | {latitude}° | {longitude}° | {when.replace('T', ' ')} | {utc_text(entries[craft])[:-1].replace('T', ' ')} | "
                     f"{moved.get(craft, 'made to end there')} |")
    lines += ["", f"**Moved at touchdown.** The app's Mars is smooth, and the real ground where the solid descents end is {facts['least']:.1f} to {facts['most']:.1f} km lower. So the end of each solid descent",
              "is moved onto the app's ground, nothing at 125 km up and all of it at touchdown. Nearly all of the move is upward: along the ground",
              f"NASA's files end within {np.ceil(100 * facts['ends']) / 100:.2f} km of the places in the table. Pathfinder's is moved by the height of the app's ground above the real one, and",
              "its last kilometers then go from there to the place.",
              f"The move also makes two of them climb more on the way: Curiosity rises by {rises[CURIOSITY][0] / 1000:.1f} km in the app, where it really rose by {rises[CURIOSITY][1] / 1000:.1f} km,",
              f"and Perseverance by {rises[PERSEVERANCE][0] / 1000:.2f} km, really {rises[PERSEVERANCE][1] / 1000:.2f} km.", "", "Sources:", ""]
    for title, *_, source, clock, remark in LANDINGS.values():
        lines.append(f"- **{title}.** Place: {source} . Time: {clock} . {remark}")
    lines += ["", "The place and time for Phoenix, Curiosity, InSight and Perseverance come from the notes and numbers inside NAIF's files where a file is named.",
              f"The places are from grids a little older than the one the app turns Mars with (IAU 2015). The two differ by up to {facts['grids']:.2f} km on the ground.", "",
              "## Corrections", "",
              "The pieces come from different files, made with different planet positions, so they don't quite meet. Each correction",
              "below moves the end of one piece onto its neighbor, or onto the landing place, and fades to nothing over the time given.", "",
              "| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|---|"]
    for c in corrections:
        onto = c["ontoFile"] if c["onto"] is None else f"{LABELS[c['onto']]} ({c['ontoFile']}), from {NAMES[c['ontoCenter']]}"
        fades = f"{c['days']:.1f} days" if c["days"] >= 1 else f"{c['days'] * 1440:.1f} minutes"
        lines.append(f"| {name(c['craft'])} | {c['date']} | {LABELS[c['label']]} ({c['file']}) | {onto} | {c['km']:,.{0 if c['km'] >= 100 else 2}f} km | "
                     f"{fades} {'after' if c['after'] else 'before'} |")
    lines += ["", "A solid piece is moved only to meet another solid piece or the ground. Tianwen-1's solid pieces meet at its course corrections, where",
              "the volunteers started a new solution; the earlier one is moved, because it rests on older positions.", "",
              f"Storing the path as polynomials moves it by up to {FIT_CRUISE_KM:.0f} km in cruise, {FIT_NEAR_KM:.0f} km near planets, and {FIT_LOW_KM} km below {LOW_KM:,.0f} km from Mars.", "",
              "## Planets", "", "JPL's DE440, the same planets as JPL Horizons (https://ssd.jpl.nasa.gov/horizons/). Pathfinder's and Tianwen-1's positions were",
              "asked from Horizons on 2026-12-16."]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


def reference():
    rng, rows, descents, landings = random.Random(SEED), [], [], []
    stretches, corrections, entries = paths()

    def row(s, t, km):
        return dict(id=s.craft, center=s.center, label=LABELS[s.label], jdTdb=jd_of(t), xKm=float(km[0]), yKm=float(km[1]), zKm=float(km[2]),
                    movedKm=round(s.moved(t), 4))

    for craft, path in stretches.items():
        wanted = {}
        for s in path:
            wanted.setdefault((s.label, s.center != SUN), []).append(s)
        for (label, near), parts in sorted(wanted.items()):
            chosen = {}
            for _ in range(RANDOM_DATES):
                s = rng.choices(parts, [p.end - p.start for p in parts])[0]
                chosen.setdefault(s, []).append(float(round(rng.uniform(s.start + 2, s.end - 2))))
            for s, times in chosen.items():                  # Horizons is asked again, so these don't depend on the samples
                km = horizons_at(craft, s.center, times) if s.file == "JPL Horizons" else s.source(np.array(times))
                rows += [row(s, t, p) for t, p in sorted(zip(times, km.tolist()))]
            print(f"{LANDINGS[craft][0]}, {LABELS[label]}, {'near a planet' if near else 'cruise'}: {RANDOM_DATES} dates", flush=True)
        first, down = entries[craft], path[-1].end
        for t in [first, *(down - 60 * k for k in range(int((down - first) // 60), 0, -1)), down]:
            s = [s for s in path if s.start <= t][-1]
            descents.append(row(s, t, s.source(np.array([t]))[0]))
        title, latitude, longitude, when, place, source, clock, remark = LANDINGS[craft]
        landings.append(dict(id=craft, name=title, latitudeDeg=latitude, longitudeEastDeg=longitude, touchdownUtc=when + "Z", touchdownJdTdb=jd_of(down),
                             secondsPublished=True, entryUtc=utc_text(first, 1), entryJdTdb=jd_of(first), place=place,
                             placeSource=source, timeSource=clock, remark=remark))
    doc = dict(source="NASA/NAIF SPK files, the JPL Horizons API, and calculated pieces, geometric, J2000 ecliptic, km, TDB; "
                      "written by tools/missions/build_mars_paths.py",
               fetchedUtc=base.datetime.datetime.now(base.datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows and descents: the original sources, before any correction; movedKm: how far the corrections move the path at that time. "
                     "descents: 125 km up, every whole minute before touchdown, and touchdown. landings: planetocentric latitude, on Mars's IAU "
                     "ellipsoid (3396.19 km, 3376.20 km); entry is 125 km above it, going down. corrections: where mars.paths was moved, and how "
                     "far; onto null is the landing place. The Calculated rows come from the tool's own calculation. Tianwen-1's solid path rests on volunteers' "
                     "telescope positions to 2020-08-01, and after that on positions the probe radioed, from China's own tracking or plans. Its descent is "
                     "Calculated: height and speed were read from figures of its flight data, published by Huang and others (2021) and Wei and others (2022).",
               landings=landings, corrections=corrections, descents=descents, rows=rows)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(rows)} dates, {len(descents)} in the descents")


def check():
    tracks, doc, failed = read_paths(PATHS), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    judge(os.path.getsize(PATHS) <= MAX_BYTES, f"file size {os.path.getsize(PATHS):,} bytes, limit {MAX_BYTES:,}")
    judge(list(tracks) == list(LANDINGS), f"{len(tracks)} tracks")
    app = base.app_planets()
    for landing in doc["landings"]:
        craft, name = landing["id"], landing["name"]
        track = tracks[craft]
        gaps = [(p[1], q[0]) for p, q in zip(track, track[1:]) if p[1] != q[0]]
        want = [tuple(map(jd_of, (utc(TIANWEN_ARRIVAL), utc(TIANWEN_LAST_HOUR))))] if craft == TIANWEN else []
        judge(gaps == want, f"{name}: {len(track)} pieces, {'one gap, in orbit' if want else 'no gaps'}")
        worst = (0.0, 0.0)
        for p, q in zip(track, track[1:]):
            if p[1] == q[0]:
                step = piece_at(q, q[0]) + app(q[2], q[0]) - piece_at(p, p[1]) - app(p[2], p[1])
                worst = max(worst, (float(np.linalg.norm(step)), p[1]))
        judge(worst[0] < CHECK_JOINT_KM, f"{name}: largest step between pieces, with the app's planets, {worst[0]:.2f} km on {text_of(t_of(worst[1]))}")

        down, position = landing["touchdownJdTdb"], lambda t: evaluate(track, jd_of(t))[0]
        judge(track[-1][1] == down and abs(t_of(down) - utc(landing["touchdownUtc"][:-1])) < 1e-3, f"{name}: ends at touchdown, {landing['touchdownUtc']}")
        ground = mars_axes(t_of(down)) @ piece_at(track[-1], down)
        radius, longitude, latitude = sp.reclat(ground)
        published = sp.latrec(1, *np.radians([landing["longitudeEastDeg"], landing["latitudeDeg"]]))
        apart, up = radius * sp.vsep(ground, published), height(t_of(down), piece_at(track[-1], down))
        judge(apart < CHECK_SITE_KM and abs(up) < 2 * FIT_LOW_KM,
              f"{name}: lands at {np.degrees(latitude):.4f}, {np.degrees(longitude) % 360:.4f}, {1000 * apart:.0f} m along the ground from the published "
              f"place and {1000 * up:.0f} m up")
        load(MARS_PCK)
        other = sp.mxv(sp.pxform("ECLIPJ2000", "IAU_MARS", t_of(down)), piece_at(track[-1], down))
        judge(np.linalg.norm(other - ground) < 0.01, f"{name}: AstroCore's and NAIF's rotation of Mars (pck00011) differ by {1e5 * np.linalg.norm(other - ground):.2f} cm there")
        entry = passing(position, ENTRY_KM, t_of(landing["entryJdTdb"]) - 60, t_of(down))
        judge(abs(entry - t_of(landing["entryJdTdb"])) < 1, f"{name}: passes 125 km at {utc_text(entry, 1)}, the sources at {landing['entryUtc']}")
        low = min(height(t, position(t)) for t in np.arange(entry, t_of(down), 1.0))
        judge(low > -2 * FIT_LOW_KM, f"{name}: never lower than {1000 * low:.0f} m on the way down")

    groups = {}
    for kind in ("rows", "descents"):
        for r in doc[kind]:
            piece = next(p for p in tracks[r["id"]] if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
            km = np.array([r["xKm"], r["yKm"], r["zKm"]])
            error = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - km))
            near = r["center"] != SUN
            limit = FIT_LOW_KM if kind == "descents" else FIT_NEAR_KM if near else FIT_CRUISE_KM
            key = (LANDINGS[r["id"]][0], r["label"], "descent" if kind == "descents" else "near a planet" if near else "cruise")
            groups.setdefault(key, []).append((error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * limit))
    for key, errors in groups.items():
        kept = [e for e, moved, _ in errors if moved < 0.01]
        judge(all(ok for *_, ok in errors), f"{', '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.2f} km from the source"
              + (f"; {max(kept):,.2f} km in the {len(kept)} where no correction reaches" if kept and len(kept) < len(errors) else ""))

    arriving = np.array([s for s in np.arange(utc(TIANWEN_ARRIVAL) - 3600, utc(TIANWEN_ARRIVAL), 10.0)])
    closest = min(np.linalg.norm(evaluate(tracks[TIANWEN], jd_of(t))[0]) for t in arriving)
    judge(abs(closest - 3776) < 5, f"Tianwen-1 reaches Mars: {closest:,.0f} km from its center, {closest - EQUATOR_KM:.0f} km up")
    def arrival_speed(craft):
        down = utc(LANDINGS[craft][3])
        seen = [mars_axes(t) @ evaluate(tracks[craft], jd_of(t))[0] for t in (down - 1.5, down - 0.5)]
        return float(np.linalg.norm(seen[1] - seen[0]))

    down, up = utc(LANDINGS[PATHFINDER][3]), lambda t: height(t, evaluate(tracks[PATHFINDER], jd_of(t))[0])
    judge(abs(arrival_speed(PATHFINDER) / END_SPEED - 1) < 0.02, f"Pathfinder: comes to the ground at {1000 * arrival_speed(PATHFINDER):.0f} m/s; "
          + ", ".join(f"{up(down - s):.2f} km up {s} s before" for s in (60, 30, 10)))
    before, real = PATHFINDER_RADAR
    judge(abs(up(down - before) - real) < 0.5, f"Pathfinder: {up(down - before):.2f} km up {before} s before touchdown; its radar had {real} km")

    zero, end, base_km = utc(ZHURONG_ENTRY), utc(LANDINGS[TIANWEN][3]), np.linalg.norm(on_ground(TIANWEN))
    seen = lambda t: mars_axes(t) @ evaluate(tracks[TIANWEN], jd_of(t))[0]
    above = lambda seconds: float(np.linalg.norm(seen(zero + seconds))) - base_km
    off = [(abs(above(s) - km), s) for s, km in ZHURONG_CHECKS]
    judge(max(off)[0] <= MAX_HEIGHT_OFF_KM, f"Zhurong: height within {max(off)[0]:.2f} km of the published line at {len(off)} moments, furthest {max(off)[1]} s after the entry")
    judge(12 <= above(ZHURONG_PARACHUTE) <= 14, f"Zhurong: {above(ZHURONG_PARACHUTE):.1f} km up when the parachute opens, {utc_text(zero + ZHURONG_PARACHUTE)}")
    entry = next(p[0] for p, q in zip(tracks[TIANWEN][::-1], tracks[TIANWEN][-2::-1]) if q[0] < jd_of(zero) <= p[0])
    first, last = (next(p for p in tracks[TIANWEN] if p[k] == entry) for k in (1, 0))
    jump = float(np.linalg.norm(piece_at(first, entry) - piece_at(last, entry)))
    speeds = [float(np.linalg.norm(seen(t + 0.5) - seen(t))) * 2 for t in (t_of(entry) - 0.51, t_of(entry) + 0.01)]
    judge(jump < 0.01 and abs(speeds[1] / speeds[0] - 1) < 0.05, f"Zhurong: at 125 km up the path moves by {1000 * jump:.0f} m and its speed goes from {speeds[0]:.2f} to {speeds[1]:.2f} km/s")
    moments = np.arange(t_of(entry) + 1, end - 0.5, 1.0)
    places = np.array([seen(t) for t in moments])
    speed = np.linalg.norm(np.diff(places, axis=0), axis=1)
    braking = float(np.abs(np.diff(speed)).max()) * 1000 / 9.81
    judge(braking < 9, f"Zhurong: its speed never changes by more than {braking:.1f} g from one second to the next (the parachute was measured at 8.6 g)")
    judge(0.0012 <= arrival_speed(TIANWEN) <= 0.0018, f"Zhurong: comes to the ground at {1000 * arrival_speed(TIANWEN):.1f} m/s; "
          + ", ".join(f"{1000 * above(end - zero - s):.0f} m up {s} s before" for s in (60, 30, 10)))

    stretches, _, entries = paths()
    for craft, path in stretches.items():
        meant, source = climbs(path, entries[craft])
        stored = climb([height(t, evaluate(tracks[craft], jd_of(t))[0]) for t in seconds_down(path, entries[craft])])
        loose = 0.3 if craft == TIANWEN else 1000 * FIT_LOW_KM / 2         # the storing can add a little
        text = f"{LANDINGS[craft][0]}: climbs by {stored:.1f} m at most on the way down, {meant:.1f} m before storing"
        if path[-1].solid:
            text += f", {source:.0f} m in NASA's file"
        judge(stored <= meant + loose, text)
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=fetch, build=build, reference=reference, check=check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]]()
