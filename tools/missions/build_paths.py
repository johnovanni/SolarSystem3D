"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/voyager.paths from NASA's Voyager files and JPL Horizons.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_paths.py fetch|build|reference|check

fetch      downloads NASA's files, and the planets and moons from Horizons, into tools/missions/.cache/
           (files already there are kept)
build      joins the pieces, fits them, and writes the .paths file and the top part of CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written .paths file with those references and with the app's own planets

File format, little-endian:
    8 bytes "SS3DPTH1"; int32 track count
    per track: int32 NAIF id (-31 Voyager 1, -32 Voyager 2, or a moon); int32 piece count; then per piece:
        float64 start JD; float64 end JD (TDB)
        int32 center id (10 Sun, 399 Earth, 599, 699, 799, 899; a planet's own center, not its system's)
        int32 label (0 Tracked, 1 Approximate, 2 Predicted, 3 Calculated, 4 Tracked by volunteers, 5 old NASA files); int32 degree
        x, y, z: degree+1 float64 Chebyshev coefficients each   (km, J2000 ecliptic)
    32 bytes: SHA-256 of everything before
Within a piece, time runs from -1 at its start to +1 at its end. The pieces of a track are in time order. A spacecraft's
track has no gaps. A moon's track covers only the flyby windows (and a day around them), so it may have gaps between
them. Moons carry label 3: they come from JPL's moon ephemerides, not from tracking a spacecraft.
build_mars_paths.py writes mars.paths in the same format and uses parts of this file. There, Tianwen-1 has a gap: its months in orbit.
"""
import array, datetime, hashlib, json, os, random, re, struct, sys, time, urllib.parse, urllib.request

import numpy as np
import spiceypy as sp

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CACHE = os.path.join(ROOT, "tools", "missions", ".cache")
KERNELS, HORIZONS = os.path.join(CACHE, "kernels"), os.path.join(CACHE, "horizons")
CORRECTIONS = os.path.join(CACHE, "corrections.json")
OUT = os.path.join(ROOT, "src", "SolarSystem3D.Core", "Data", "Embedded", "Missions")
PATHS, CREDITS = os.path.join(OUT, "voyager.paths"), os.path.join(OUT, "CREDITS.md")
REFERENCE = os.path.join(ROOT, "tests", "SolarSystem3D.Tests", "Data", "Missions", "voyager-reference.json")
APP_PLANETS = os.path.join(ROOT, "external", "AstroCore", "src", "AstroCore.Ephemeris", "Data", "planets-1949-2051.eph")
API = "https://ssd.jpl.nasa.gov/api/horizons.api"
NAIF = "https://naif.jpl.nasa.gov/pub/naif/"
AGENT = {"User-Agent": "SolarSystem3D-tools"}
LEAPS = "naif0012.tls"

TRACKED, APPROXIMATE, PREDICTED, CALCULATED = range(4)
LABELS = ["Tracked", "Approximate (JPL design path)", "Predicted", "Calculated"]
SUN, EARTH, DAY = 10, 399, 86400.0
CRAFT = {-31: "Voyager 1", -32: "Voyager 2"}
NAMES = {10: "Sun", 399: "Earth", 599: "Jupiter", 699: "Saturn", 799: "Uranus", 899: "Neptune",
         501: "Io", 502: "Europa", 503: "Ganymede", 504: "Callisto", 505: "Amalthea",
         601: "Mimas", 602: "Enceladus", 603: "Tethys", 604: "Dione", 605: "Rhea", 606: "Titan", 607: "Hyperion",
         608: "Iapetus", 701: "Ariel", 702: "Umbriel", 703: "Titania", 704: "Oberon", 705: "Miranda", 801: "Triton"}
MOONS = {599: [501, 502, 503, 504, 505], 699: [601, 602, 603, 604, 605, 606, 607, 608],
         799: [701, 702, 703, 704, 705], 899: [801]}

# Each craft's path: from this date (TDB) on, this file, this label. None: where the file itself starts.
V1_DESIGN, V2_DESIGN = "Voyager_1.a54206u_V0.2_merged.bsp", "Voyager_2.m05016u.merged.bsp"
SOURCES = {
    -31: [(None, V1_DESIGN, APPROXIMATE), ("1979-02-01", "vgr1_jup230.bsp", TRACKED), ("1979-03-19", V1_DESIGN, APPROXIMATE),
          ("1980-08-07", "vgr1_sat337.bsp", TRACKED), ("1980-11-20", V1_DESIGN, APPROXIMATE),
          ("1981-01-01", "vgr1.x2100.bsp", TRACKED), ("1992-04-24", "vgr1.x2100.bsp", PREDICTED)],
    -32: [(None, V2_DESIGN, APPROXIMATE), ("1979-06-04T17:00", "vgr2_jup230.bsp", TRACKED), ("1979-07-21", V2_DESIGN, APPROXIMATE),
          ("1981-06-08", "vgr2_sat337.bsp", TRACKED), ("1981-09-22", V2_DESIGN, APPROXIMATE),
          ("1985-08-22", "vgr2.ura182.bsp", TRACKED), ("1986-02-14", V2_DESIGN, APPROXIMATE),
          ("1988-11-13", "vgr2_nep097.bsp", TRACKED), ("1989-10-01", "vgr2.x2100.bsp", TRACKED),
          ("1992-10-30", "vgr2.x2100.bsp", PREDICTED)]}
END = "2050-01-01"
# Where a path is stored from a planet's center. Everything else is Sun-centered, after EARTH_DAYS from Earth's center.
WINDOWS = {-31: [(599, "1979-02-01", "1979-03-19"), (699, "1980-10-07", "1980-11-20")],
           -32: [(599, "1979-06-04T17:00", "1979-07-21"), (699, "1981-07-05", "1981-09-22"),
                 (799, "1985-12-15", "1986-02-14"), (899, "1989-07-01", "1989-10-01")]}
EARTH_DAYS, MOON_DAYS = 3, 1

EASE_DAYS = 30                               # a correction fades over this, or half the piece if shorter
MAX_CORRECTION = {TRACKED: 1_000, PREDICTED: 1_000, APPROXIMATE: 70_000}                # km; more than this stops the build
DEGREE, FIT_NEAR_KM, FIT_CRUISE_KM = 10, 1.0, 10.0
CHECK_NEAR_KM, CHECK_CRUISE_KM, CHECK_JOINT_KM, MAX_BYTES = 2.0, 1_000.0, 50.0, 1_000_000
GRID_SECONDS, GRID_MARGIN_DAYS = 1800, 2     # sampling of the Horizons positions, and how far past a window they go
RANDOM_DATES, SEED = 20, 20261215

# craft, body, UTC, km from center, body radius: the values this data must reproduce, within 1% and 1 minute
FLYBYS = [(-31, 599, "1979-03-05T12:04", 348_892, 71492), (-31, 501, "1979-03-05T15:13", 20_570, 1822),
          (-31, 606, "1980-11-12T05:40", 6_503, 2575), (-31, 699, "1980-11-12T23:46", 184_141, 60268),
          (-32, 599, "1979-07-09T22:29", 721_673, 71492), (-32, 503, "1979-07-09T07:14", 62_127, 2631),
          (-32, 699, "1981-08-26T03:24", 161_126, 60268), (-32, 799, "1986-01-24T17:59", 107_153, 25559),
          (-32, 705, "1986-01-24T17:03", 28_243, 236), (-32, 899, "1989-08-25T03:56", 29_246, 24764),
          (-32, 801, "1989-08-25T09:10", 39_734, 1353)]

# For CREDITS.md: NASA's date for the file, SHA-256, what its own notes say, and how far that goes.
FILES = {
    V1_DESIGN: ("2015-01-21", "47c6f2be03668b50a1efb5f96978a2b68b2b501dae6f585841b1569baa3f4311",
                '"patched conic mission-design type trajectory", "providing a rough accuracy". Planets: DE118. Last updated 1987.'),
    "vgr1_jup230.bsp": ("2012-02-13", "e1ea3f72f19b15508bc45979771a36a97d02f33056b76867d444304cb82205c9",
                        "Nothing about how it was made, only the dates it covers. See the note below the table."),
    "vgr1_sat337.bsp": ("2012-02-13", "f451f9f095bc4ad175cde701367cbf1ccc061dd706ad0008cda75fd939d94efa",
                        '"created from a fit to the Voyager Doppler, range, optical, and Saturn ring occultation data". Planets: DE421.'),
    "vgr1.x2100.bsp": ("2022-08-21", "aa8f37673b5ef60296d210566d01cc49f7b32711f37003393c3327616c9fc6d0",
                       '"generated by fitting data from the Saturn encounter through 1992 April and extending it". '
                       "Last data point 1992-04-24. Planets: DE440."),
    V2_DESIGN: ("2015-01-21", "ce66cba12cf77bf3a1097f44142ef978f46656788ed08f9052238a102ed2e706",
                '"patched conic mission-design type trajectory", "providing a rough accuracy". Planets: DE118.'),
    "vgr2_jup230.bsp": ("2012-02-13", "9c00be3c83915f6c1fd8448d9266420e3c462e9d78e4c32b17145dac81529d5a",
                        "As vgr1_jup230.bsp."),
    "vgr2_sat337.bsp": ("2012-02-13", "1d15debf7bdc6c6ba4c0462b5f4f6af85ddf9948735f434792a1c41418bb39a8", "As vgr1_sat337.bsp."),
    "vgr2.ura182.bsp": ("2025-02-06", "22d012ab426273ffb22710238cfe4f7d0c63850225cc9e46b1f5aa40308cd880",
                        '"the file used in the processing of the Voyager 2 radiometric and optical data". Planets: DE442.'),
    "vgr2_nep097.bsp": ("2022-08-30", "1aee50e5e4a5253c660d06f7359eb4dac2fe4a5dab5fdc821d2b868469bdc473",
                        '"the file used in the processing of the Voyager 2 radiometric and optical data". Planets: DE440.'),
    "vgr2.x2100.bsp": ("2022-08-21", "391f5361773322e2242fb1c81578aeb1fbf9134c3878b2f325e9b8b5f46ad7cb",
                       '"generated by fitting data", from the Neptune encounter "through 1992 October and extending it". '
                       "Last data point 1992-10-30. Planets: DE440."),
}
EVENT_HEADING = "## Event sources"


# ---- times: seconds past J2000 TDB inside the tool, Julian dates TDB in the files

def seconds(text):
    return (datetime.datetime.fromisoformat(text) - datetime.datetime(2000, 1, 1, 12)).total_seconds()


def jd_of(t):
    return 2451545.0 + t / DAY


def t_of(jd):
    return (jd - 2451545.0) * DAY


def text_of(t):
    return (datetime.datetime(2000, 1, 1, 12) + datetime.timedelta(seconds=round(t))).strftime("%Y-%m-%d %H:%M")


_loaded = None                               # the one NASA file SPICE has open, besides the leap seconds


def leap_seconds():
    global _loaded
    _loaded = None
    sp.kclear()
    sp.furnsh(os.path.join(KERNELS, LEAPS))


# ---- JPL Horizons

def horizons(body, center, **span):
    """One Horizons vector request: (header text, rows of [jd, x, y, z] in km, J2000 ecliptic, TDB)."""
    query = dict(format="text", COMMAND=f"'{body}'", CENTER=f"'500@{center}'", EPHEM_TYPE="VECTORS", VEC_TABLE="'1'",
                 REF_PLANE="'ECLIPTIC'", REF_SYSTEM="'ICRF'", OUT_UNITS="'KM-S'", CSV_FORMAT="YES", OBJ_DATA="NO", **span)
    for left in (2, 1, 0):                   # a dropped connection is tried again after half a minute, twice
        try:
            text = urllib.request.urlopen(urllib.request.Request(API + "?" + urllib.parse.urlencode(query), headers=AGENT),
                                          timeout=300).read().decode()
            break
        except ConnectionError:
            if not left:
                raise
            time.sleep(30)
    time.sleep(1)
    if "$$SOE" not in text:
        raise SystemExit(f"Horizons gave no data for {body}: {text[-600:]}")
    head, rest = text.split("$$SOE")
    for need in ("Ecliptic of J2000.0", "KM-S", "TDB", "GEOMETRIC"):
        if need not in head:
            raise SystemExit(f"Horizons header for {body} lacks '{need}'")
    rows = [l.split(",") for l in rest.split("$$EOE")[0].strip().splitlines()]
    return head, np.array([[float(r[0]), float(r[2]), float(r[3]), float(r[4])] for r in rows])


def horizons_at(body, center, times):
    """Positions at exactly these times, asked for one by one, so they don't depend on the sampled series."""
    if len(times) > 40:                            # a longer list than about 60 is too long an address for the server
        return np.vstack([horizons_at(body, center, times[k:k + 40]) for k in range(0, len(times), 40)])
    order = np.argsort(times)
    wanted = np.array([jd_of(times[k]) for k in order])
    _, got = horizons(body, center, TLIST="'" + " ".join(f"{jd:.9f}" for jd in wanted) + "'")
    if len(got) != len(wanted) or np.abs(got[:, 0] - wanted).max() > 1e-8:
        raise SystemExit(f"Horizons did not return the dates asked for ({body})")
    out = np.empty((len(times), 3))
    out[order] = got[:, 1:]
    return out


def spans():
    """Every Horizons series needed: (body, center, first day, last day)."""
    days = lambda a, b: (datetime.date.fromisoformat(a[:10]) - datetime.timedelta(days=GRID_MARGIN_DAYS),
                         datetime.date.fromisoformat(b[:10]) + datetime.timedelta(days=GRID_MARGIN_DAYS + 1))
    for craft, windows in WINDOWS.items():
        for planet, a, b in windows:
            yield planet, planet // 100, *days(a, b)       # the planet from its system's barycenter
            yield planet, SUN, *days(a, b)
            for moon in MOONS[planet]:
                yield moon, planet, *days(a, b)
    for craft, day in ((-31, "1977-09-08"), (-32, "1977-08-23")):
        yield EARTH, SUN, *days(day, day)


def series_path(body, center, first):
    return os.path.join(HORIZONS, f"{body}@{center}-{first}.f64")


class Series:
    """A body's position from evenly spaced Horizons samples, by 10-point Lagrange interpolation."""
    def __init__(self, body, center, first):
        data = np.fromfile(series_path(body, center, first)).reshape(-1, 4)
        self.start, self.y = seconds(str(first)), data[:, 1:]
        if np.abs(data[:, 0] - jd_of(self.start + GRID_SECONDS * np.arange(len(data)))).max() > 2e-9:
            raise SystemExit(f"{body}@{center}: samples are not evenly spaced")
        self.end = self.start + GRID_SECONDS * (len(data) - 1)

    def covers(self, t):
        return self.start + 5 * GRID_SECONDS <= np.min(t) and np.max(t) <= self.end - 5 * GRID_SECONDS

    def at(self, t):
        u = (np.asarray(t) - self.start) / GRID_SECONDS
        k = np.floor(u).astype(int) - 4
        u = u - k
        out = 0
        for i in range(10):
            w = np.prod([(u - j) / (i - j) for j in range(10) if j != i], axis=0)
            out = out + w[:, None] * self.y[k + i]
        return out


_series = {}


def body_at(body, center, t):
    t = np.atleast_1d(t)
    if not _series:
        for b, c, first, _ in spans():
            _series.setdefault((b, c), []).append(Series(b, c, first))
    for s in _series[body, center]:
        if s.covers(t):
            return s.at(t)
    raise SystemExit(f"No Horizons samples of {body}@{center} at {text_of(t[0])}")


# ---- NASA's files

def load(file):
    global _loaded
    if _loaded != file:
        leap_seconds()
        sp.furnsh(os.path.join(KERNELS, file))
        _loaded = file


def native(craft, file, center, t):
    """Straight from NASA's file, with the planets that came in it. Raises if the file can't connect the two."""
    load(file)
    first, last = file_span(craft, file)
    out = np.empty((len(t), 3))
    for i, s in enumerate(t):
        if not first - 0.01 <= s <= last + 0.01:         # 0.01 s: rounding in NASA's own start and end times
            raise SystemExit(f"{file} does not cover {text_of(s)}")
        out[i] = sp.spkgps(craft, min(max(s, first), last), "ECLIPJ2000", center)[0]
    return out


def file_span(craft, file):
    window = sp.spkcov(os.path.join(KERNELS, file), craft)
    return window[0], window[-1]


def sun_centered_until(craft, file, a, b):
    """Where this file stops giving a Sun-centered path by itself (it changes to a planet and holds no planets)."""
    load(file)
    handle = sp.spklef(os.path.join(KERNELS, file))
    sp.dafbfs(handle)
    segments = []
    while sp.daffna():
        times, ids = sp.dafus(sp.dafgs(), 2, 6)
        segments.append((ids[0], ids[1], times[0], times[1]))
    if any(target == SUN for target, *_ in segments):
        return b
    changes = [start for target, center, start, _ in segments if target == craft and center != SUN and a < start < b]
    return min(changes) if changes else b


# ---- joining

class Stretch:
    """Part of a path with one file, label and center, and the corrections that join it to its neighbors."""
    def __init__(self, craft, start, end, file, label, center, via=None):
        self.craft, self.start, self.end, self.file, self.label, self.center = craft, start, end, file, label, center
        self.via = via                  # a planet: Sun-centered by way of that planet's center, because the file has no Sun
        self.last = end                 # the latest time to ask the file for
        self.offsets = []               # (time of the join, +1 fades forward or -1 backward, seconds it fades over, km vector)

    def source(self, t):
        if self.center == SUN and self.via is None or self.center == EARTH:
            return native(self.craft, self.file, self.center, np.minimum(t, self.last))
        planet = self.via or self.center
        from_planet = native(self.craft, self.file, planet // 100, t) - body_at(planet, planet // 100, t)
        return from_planet + body_at(planet, SUN, t) if self.via else from_planet

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        out = self.source(t)
        for join, way, fade, km in self.offsets:
            u = np.clip(way * (t - join) / fade, 0, 1)
            out = out + (1 - u * u * (3 - 2 * u))[:, None] * km
        return out

    def from_sun(self, t):
        return self.at(t) + (0 if self.center == SUN else body_at(self.center, SUN, t))

    @property
    def fixed(self):
        """Paths kept as the source has them. The Sun-centered neighbor bends instead."""
        return self.center != SUN or self.via is not None


def stretches(craft):
    rows = SOURCES[craft]
    begin = file_span(craft, rows[0][1])[0]
    starts = [begin if a is None else seconds(a) for a, _, _ in rows] + [seconds(END)]
    windows = [(EARTH, begin, begin + EARTH_DAYS * DAY)] + [(p, seconds(a), seconds(b)) for p, a, b in WINDOWS[craft]]
    out = []
    for (_, file, label), a, b in zip(rows, starts, starts[1:]):
        cuts = sorted({a, b} | {t for _, s, e in windows for t in (s, e) if a < t < b})
        for s, e in zip(cuts, cuts[1:]):
            center = next((p for p, ws, we in windows if ws <= s and e <= we), SUN)
            stop = sun_centered_until(craft, file, s, e) if center == SUN else e
            out.append(Stretch(craft, s, stop, file, label, center))
            if stop < e:
                out[-1].last = stop - 0.001       # at the change itself the file already answers from the planet
                planet = next(p for p, ws, _ in windows if ws == e)
                out.append(Stretch(craft, stop, e, file, label, SUN, via=planet))
    return out


def join(path):
    """Moves each bending stretch onto its fixed or tracked neighbor. Returns what was corrected."""
    found = []
    for a, b in zip(path, path[1:]):
        t = a.end
        if a.fixed and b.fixed:
            km = np.linalg.norm(a.from_sun(t) - b.from_sun(t))
            if km > 0.1:
                raise SystemExit(f"{CRAFT[a.craft]}: two fixed pieces differ by {km:.1f} km at {text_of(t)}")
            continue
        if a.fixed or b.fixed:
            bent, kept = (b, a) if a.fixed else (a, b)
        else:                                          # both Sun-centered: an approximate piece bends to the other one
            bent, kept = (a, b) if a.label == APPROXIMATE else (b, a)
        km = (kept.from_sun(t) - bent.from_sun(t))[0]          # measured at the piece's end, where no other correction reaches
        size = float(np.linalg.norm(km))
        if size < 1e-3:
            continue
        fade = min(EASE_DAYS * DAY, (bent.end - bent.start) / 2)
        bent.offsets.append((t, 1 if bent is b else -1, fade, km))
        found.append(dict(craft=bent.craft, jdTdb=jd_of(t), date=text_of(t), label=bent.label, onto=kept.label, km=size,
                          days=fade / DAY, after=bent is b, file=bent.file, ontoFile=kept.file,
                          ontoCenter=SUN if kept.via else kept.center))
        if size > MAX_CORRECTION[bent.label]:
            raise SystemExit(f"{found[-1]}: over the {MAX_CORRECTION[bent.label]:,} km limit for this label")
    return found


# ---- fitting

NODES = np.cos(np.pi * np.arange(DEGREE, -1, -1) / DEGREE)     # both ends are nodes, so neighboring pieces meet exactly
TO_COEFFICIENTS = np.linalg.inv(np.polynomial.chebyshev.chebvander(NODES, DEGREE))
TEST = np.linspace(-1, 1, 41)
TEST_BASIS = np.polynomial.chebyshev.chebvander(TEST, DEGREE)


def fit(position, start, end, limit, shortest=600):
    """Halves the span until each piece is within the limit. Returns [(start, end, coefficients)] and the worst error.
    Stops if that takes a piece below the shortest span, in seconds."""
    todo, done, worst = [(start, end)], [], 0.0
    while todo:
        a, b = todo.pop()
        middle, half = (a + b) / 2, (b - a) / 2
        nodes = middle + half * NODES
        nodes[0], nodes[-1] = a, b
        coefficients = TO_COEFFICIENTS @ position(nodes)
        error = np.linalg.norm(TEST_BASIS @ coefficients - position(middle + half * TEST), axis=1).max()
        if error > limit:
            if 2 * half < shortest:
                raise SystemExit(f"Can't fit {text_of(a)} within {limit} km: the source jumps there")
            todo += [(middle, b), (a, middle)]
        else:
            done.append((a, b, coefficients))
            worst = max(worst, error)
    return done, worst


def pack(tracks):
    content = b"SS3DPTH1" + struct.pack("<i", len(tracks))
    for body, pieces in tracks:
        content += struct.pack("<ii", body, len(pieces))
        for a, b, center, label, coefficients in pieces:
            content += struct.pack("<ddiii", jd_of(a), jd_of(b), center, label, DEGREE) + coefficients.T.astype("<f8").tobytes()
    return content + hashlib.sha256(content).digest()


def moon_spans(planet):
    return sorted((seconds(a) - MOON_DAYS * DAY, seconds(b) + MOON_DAYS * DAY)
                  for windows in WINDOWS.values() for p, a, b in windows if p == planet)


# ---- the commands

def fetch():
    os.makedirs(KERNELS, exist_ok=True)
    os.makedirs(HORIZONS, exist_ok=True)
    for file in [LEAPS, *FILES]:
        path = os.path.join(KERNELS, file)
        if not os.path.exists(path):
            url = NAIF + ("generic_kernels/lsk/" if file == LEAPS else "VOYAGER/kernels/spk/") + file
            with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=300) as r, open(path + ".part", "wb") as f:
                f.write(r.read())
            os.replace(path + ".part", path)
            time.sleep(1)
        if file in FILES and hashlib.sha256(open(path, "rb").read()).hexdigest() != FILES[file][1]:
            raise SystemExit(f"{file} is not the file this tool was written for (its SHA-256 differs). Read its notes again.")
        print(f"{file}: {os.path.getsize(path):,} bytes")
    for body, center, first, last in spans():
        path = series_path(body, center, first)
        if os.path.exists(path):
            continue
        head, rows = horizons(body, center, START_TIME=f"'{first}'", STOP_TIME=f"'{last}'", STEP_SIZE=f"'{GRID_SECONDS // 60}m'")
        source = re.sub(r"\s+", " ", re.search(r"Target body name:\s*(.*)", head).group(1)).strip()
        with open(path[:-4] + ".source.txt", "w", encoding="utf-8") as f:
            f.write(source)
        with open(path + ".part", "wb") as f:
            array.array("d", rows.ravel().tolist()).tofile(f)
        os.replace(path + ".part", path)
        print(f"{first} to {last}: {len(rows)} samples, {source}, from {center}", flush=True)


def build():
    tracks, corrections = [], []
    for craft, name in CRAFT.items():
        path = stretches(craft)
        corrections += join(path)
        pieces = []
        for s in path:
            limit = FIT_CRUISE_KM if s.center == SUN else FIT_NEAR_KM
            got, worst = fit(s.at, s.start, s.end, limit)
            pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
            print(f"{name} {text_of(s.start)} to {text_of(s.end)}  {LABELS[s.label]:30} from {NAMES[s.center]:8} "
                  f"{len(got):4} pieces, max error {worst:.2f} km", flush=True)
        tracks.append((craft, pieces))
    for planet, moons in MOONS.items():
        for moon in moons:
            pieces, most = [], 0.0
            for a, b in moon_spans(planet):
                got, worst = fit(lambda t: body_at(moon, planet, t), a, b, FIT_NEAR_KM)
                pieces += [(s, e, planet, CALCULATED, c) for s, e, c in got]
                most = max(most, worst)
            print(f"{NAMES[moon]:10} {len(pieces):4} pieces, max error {most:.2f} km")
            tracks.append((moon, pieces))
    print("Corrections:")
    for c in corrections:
        print("  " + correction_text(c))
    content = pack(tracks)
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    os.makedirs(OUT, exist_ok=True)
    with open(PATHS, "wb") as f:
        f.write(content)
    with open(CORRECTIONS, "w", encoding="utf-8") as f:
        json.dump(corrections, f, indent=1)
    write_credits(corrections)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def correction_text(c):
    return (f"{CRAFT[c['craft']]} {c['date']}  {LABELS[c['label']]} piece moved {c['km']:,.1f} km, fading over the "
            f"{c['days']:.1f} days {'after' if c['after'] else 'before'}")


def write_credits(corrections):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        old = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in old:
            raise SystemExit(f"CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = old[old.index(EVENT_HEADING):]
    sources = sorted({open(os.path.join(HORIZONS, f), encoding="utf-8").read() for f in os.listdir(HORIZONS) if f.endswith(".source.txt")})
    lines = ["# Voyager paths: sources and credits", "",
             "`voyager.paths` is made by `tools/missions/build_paths.py`, which also writes this page down to the event sources.",
             "All dates here are TDB.", "", "Credit: NASA/JPL-Caltech. Paths from NASA's Navigation and Ancillary Information Facility (NAIF);",
             "planets and moons from JPL Horizons.", "", "## NASA's path files", "",
             f"From {NAIF}VOYAGER/kernels/spk/", "", "| File | Date | Used for | What its own notes say |", "|---|---|---|---|"]
    for file, (date, _, words) in FILES.items():
        uses = sorted({f"{CRAFT[c]}, {LABELS[l]}" for c, rows in SOURCES.items() for _, f, l in rows if f == file})
        lines.append(f"| `{file}` | {date} | {'; '.join(uses)} | {words} |")
    lines += ["", "**The two Jupiter files are labeled Tracked by inference.** Their notes are silent. Their author's abstract on this work",
              "(R. A. Jacobson, *The Orbits of the Regular Jovian Satellites*, EPSC2014-73) says the fit of the moons' orbits also",
              "determines the spacecraft's paths again, from data that include spacecraft tracking. It cites his paper on the Pioneer and",
              "Voyager Jupiter encounters (AAS 02-157, 2002). The abstract does not name these files. AAS 02-157 itself was not read.",
              "There is also evidence in the files themselves (looked for on 2026-12-16): jumps in the push on the spacecraft, where its thrusters fired.",
              "Voyager 1's has one of 0.39 m/s on 1979-02-21 03:58 UTC and Voyager 2's one of 1.13 m/s on 1979-06-27 19:08 UTC. NASA's mission bulletins No. 35",
              "and 44 of 1979 have course corrections planned for February 20 (Pacific time) and made on June 27",
              "(http://planetary.s3.amazonaws.com/voyager_msb/VoyagerMSB35.PDF, VoyagerMSB44.PDF). JPL's design paths do not have these two, so the Jupiter files",
              "follow what was flown more closely than the design does. Both Voyager 2 files have the long burn of 76 minutes and 13.0 m/s that began about two hours",
              "after the closest approach to Jupiter (1979-07-10 00:38 UTC; bulletin No. 47).",
              "",
              "SHA-256 of each file:", ""]
    lines += [f"- `{file}` `{sha}`" for file, (_, sha, _) in FILES.items()]
    lines += ["", "## Labels", "", "| Craft | From | Label | File |", "|---|---|---|---|"]
    for craft, rows in SOURCES.items():
        for a, file, label in rows:
            start = text_of(file_span(craft, file)[0] if a is None else seconds(a))
            lines.append(f"| {CRAFT[craft]} | {start} | {LABELS[label]} | `{file}` |")
    lines += ["", f"The last piece of each ends on {END}. The first starts about an hour after launch, where NASA's file starts.", "",
              "## Corrections", "",
              "The pieces come from different files, made with different planet positions, so they don't quite meet. Each correction",
              "below moves the end of one piece onto its neighbor and fades to nothing over the days given.", "",
              "Two other things move positions a little. Storing the path as polynomials moves it by up to 1 km near planets and 10 km",
              "in cruise. And in the last hours before the Saturn windows, where NASA's files already count from Saturn, the Sun-centered",
              "path goes by way of Horizons' Saturn.",
              "", "| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|---|"]
    for c in corrections:
        onto = f"{LABELS[c['onto']]} (`{c['ontoFile']}`)" + (f", from {NAMES[c['ontoCenter']]}" if c["ontoCenter"] != SUN else "")
        lines.append(f"| {CRAFT[c['craft']]} | {c['date']} | {LABELS[c['label']]} (`{c['file']}`) | {onto} | {c['km']:,.{0 if c['km'] >= 100 else 1}f} km | "
                     f"{c['days']:.1f} days {'after' if c['after'] else 'before'} |")
    lines += ["", "Tracked pieces are moved only to meet another tracked piece, where the center changes. The path from the planet is kept as",
              "its file has it, and the Sun-centered part is moved to meet it. They differ by a few kilometers because each file used the",
              "planet positions of its day, and the app uses today's. At Voyager 2's join on 1989-10-01 the difference is larger because",
              "two separate fits to tracking meet there: they disagree by that much.", "",
              "The size of a correction also shows how far off an approximate piece is where it meets a tracked one. In between, its",
              "error is not known.", "",
              "JPL Horizons' own Voyager positions follow the design files until 1981 (Voyager 1) and Neptune (Voyager 2), so they differ",
              "from the tracked pieces used here: by 400 to 600 km at Jupiter and Saturn (checked on 2026-12-15).", "",
              "## Planets and moons", "",
              "JPL Horizons (https://ssd.jpl.nasa.gov/horizons/), geometric positions, J2000 ecliptic, every 30 minutes in the flyby",
              "windows. Horizons named these sources:", ""]
    lines += [f"- {s}" for s in sources]
    lines += ["", "**Triton** comes from a newer solution (NEP098) than the one Voyager 2's path past Neptune was made with (NEP097, in",
              "`vgr2_nep097.bsp`). The two put Triton 39 to 159 km apart from July to October 1989, and 63 km apart at the closest pass. So",
              "the app's closest distance from Triton's center is 39,734 km, and NASA's file by itself gives 39,783 km, 49 km more. The",
              "distance to Triton that the app shows is uncertain by about that much."]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


def closest(distance, around):
    """Time and size of the smallest distance within 40 minutes of a time."""
    t = np.linspace(around - 2400, around + 2400, 481)
    for step in (1.0, 0.1):
        best = t[np.argmin(distance(t))]
        t = np.arange(best - 12 * step, best + 12.01 * step, step)
    best = t[np.argmin(distance(t))]
    return best, float(distance(np.array([best]))[0])


def reference():
    rng, rows, flybys, moons = random.Random(SEED), [], [], []
    for craft, name in CRAFT.items():
        wanted = {}                                     # (label, near a planet): the stretches to draw times from
        for s in stretches(craft):
            if s.via is None:                           # those hours can't be had from the file alone
                wanted.setdefault((s.label, s.center != SUN), []).append(s)
        for (label, near), parts in sorted(wanted.items()):
            chosen = {}
            for _ in range(RANDOM_DATES):
                s = rng.choices(parts, [p.end - p.start for p in parts])[0]
                chosen.setdefault(s, []).append(round(rng.uniform(s.start + 60, s.end - 60)))
            for s, times in chosen.items():
                system = s.center // 100 if near and s.center != EARTH else s.center
                km = native(craft, s.file, system, np.array(times, float))
                if system != s.center:
                    km = km - horizons_at(s.center, system, times)
                rows += [dict(id=craft, center=s.center, label=LABELS[label], jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2])
                         for t, p in sorted(zip(times, km.tolist()))]
            print(f"{name}, {LABELS[label]}, {'near a planet' if near else 'cruise'}: {RANDOM_DATES} dates", flush=True)
    for planet, ids in MOONS.items():
        for moon in ids:
            parts = moon_spans(planet)
            times = []
            for _ in range(RANDOM_DATES):
                a, b = rng.choices(parts, [b - a for a, b in parts])[0]
                times.append(round(rng.uniform(a + 60, b - 60)))
            km = horizons_at(moon, planet, times)
            moons += [dict(id=moon, center=planet, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in sorted(zip(times, km.tolist()))]
            print(f"{NAMES[moon]}: {RANDOM_DATES} dates", flush=True)
    for craft, body, utc, km, radius in FLYBYS:
        system, file = body // 100, next(f for a, f, l in reversed(SOURCES[craft]) if a and seconds(a) < seconds(utc))
        leap_seconds()
        around = sp.str2et(utc)
        first = round(around) // 60 * 60 - 3600
        _, samples = horizons(body, system, START_TIME=f"'{text_of(first)}'", STOP_TIME=f"'{text_of(first + 7200)}'", STEP_SIZE="'1m'")
        axes = [np.polynomial.Chebyshev.fit(t_of(samples[:, 0]), samples[:, k], 12) for k in (1, 2, 3)]      # a smooth two hours
        when, got = closest(lambda t: np.linalg.norm(native(craft, file, system, t) - np.stack([p(t) for p in axes], 1), axis=1), around)
        if abs(got / km - 1) > 0.01 or abs(when - around) > 60:
            raise SystemExit(f"{CRAFT[craft]} at {NAMES[body]}: {got:,.0f} km at {sp.et2utc(when, 'ISOC', 0)}, not the {km:,} km at {utc} in the table")
        flybys.append(dict(craft=craft, body=body, name=NAMES[body], utc=sp.et2utc(when, "ISOC", 0), jdTdb=jd_of(when),
                           centerKm=round(got, 1), surfaceKm=round(got - radius, 1), radiusKm=radius))
        print(f"{CRAFT[craft]} at {NAMES[body]}: {got:,.0f} km at {flybys[-1]['utc']} UTC", flush=True)
    doc = dict(source="NASA/NAIF Voyager SPK files and the JPL Horizons API, geometric, J2000 ecliptic, km, TDB; "
                      "written by tools/missions/build_paths.py",
               fetchedUtc=datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows: the original files, before any correction. corrections: where voyager.paths was moved, and how far. "
                     "surfaceKm: centerKm minus radiusKm; for planets that is the equatorial radius.",
               flybys=flybys, corrections=json.load(open(CORRECTIONS, encoding="utf-8")), rows=rows, moons=moons)
    os.makedirs(os.path.dirname(REFERENCE), exist_ok=True)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1)
        f.write("\n")


def read_paths(file=PATHS):
    """The written file, read back by the format alone: {id: [(start JD, end JD, center, label, coefficients)]}."""
    content = open(file, "rb").read()
    if content[:8] != b"SS3DPTH1" or hashlib.sha256(content[:-32]).digest() != content[-32:]:
        raise SystemExit("The .paths file is damaged.")
    count, at, tracks = struct.unpack_from("<i", content, 8)[0], 12, {}
    for _ in range(count):
        body, pieces = struct.unpack_from("<ii", content, at)
        at += 8
        tracks[body] = []
        for _ in range(pieces):
            a, b, center, label, degree = struct.unpack_from("<ddiii", content, at)
            at += 28
            tracks[body].append((a, b, center, label, np.frombuffer(content, "<f8", 3 * (degree + 1), at).reshape(3, degree + 1)))
            at += 24 * (degree + 1)
    if at != len(content) - 32:
        raise SystemExit("The .paths file's length is wrong.")
    return tracks


def evaluate(track, jd):
    piece = next(p for p in track if p[0] <= jd <= p[1])
    return piece_at(piece, jd), piece


def piece_at(piece, jd):
    a, b, _, _, c = piece
    return np.polynomial.chebyshev.chebval((2 * jd - a - b) / (b - a), c.T)


def app_planets():
    """AstroCore's own planet file, as the app reads it: position from the Sun in km."""
    content = open(APP_PLANETS, "rb").read()
    count, at = struct.unpack_from("<i", content, 8)[0], 12
    heads = [struct.unpack_from("<iiddii", content, at + 32 * k) for k in range(count)]
    at += 32 * count
    data = {}
    for body, _, start, length, pieces, degree in heads:
        kind = np.dtype([("c0", "<f8"), ("c", "<f4", (degree,))])
        data[body] = (start, length, np.frombuffer(content, kind, pieces * 3, at).reshape(pieces, 3))
        at += pieces * 3 * kind.itemsize

    def position(body, jd):
        if body == SUN:
            return np.zeros(3)
        start, length, pieces = data[body]
        k = int((jd - start) // length)
        s = 2 * (jd - start - k * length) / length - 1
        return np.array([np.polynomial.chebyshev.chebval(s, [a["c0"], *a["c"].astype(float)]) for a in pieces[k]])
    return position


def check():
    tracks, doc, failed = read_paths(), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    size = os.path.getsize(PATHS)
    judge(size <= MAX_BYTES, f"file size {size:,} bytes, limit {MAX_BYTES:,}")
    for craft, name in CRAFT.items():
        track = tracks[craft]
        judge(all(p[1] == q[0] for p, q in zip(track, track[1:])), f"{name}: {len(track)} pieces, no gaps")
        bounds = [(p[0], p[3]) for k, p in enumerate(track) if k == 0 or p[3] != track[k - 1][3]]
        want = []
        for a, _, label in SOURCES[craft]:
            if not want or want[-1][1] != label:
                want.append((track[0][0] if a is None else jd_of(seconds(a)), label))
        judge(bounds == want and track[-1][1] == jd_of(seconds(END)), f"{name}: {len(want)} labels start on the dates in the table")
        planet, worst = app_planets(), (0, 0)
        for p, q in zip(track, track[1:]):
            before, after = piece_at(p, p[1]) + planet(p[2], p[1]), piece_at(q, q[0]) + planet(q[2], q[0])
            worst = max(worst, (float(np.linalg.norm(after - before)), p[1]))
        judge(worst[0] < CHECK_JOINT_KM, f"{name}: largest step between pieces, with the app's planets, {worst[0]:.2f} km "
                                         f"on {text_of(t_of(worst[1]))} (limit {CHECK_JOINT_KM:.0f})")
    for moon in [m for ids in MOONS.values() for m in ids]:
        judge(all(p[1] <= q[0] for p, q in zip(tracks[moon], tracks[moon][1:])), f"{NAMES[moon]}: {len(tracks[moon])} pieces in order")

    groups = {}
    for row in doc["rows"]:
        got, piece = evaluate(tracks[row["id"]], row["jdTdb"])
        if piece[2] != row["center"] or LABELS[piece[3]] != row["label"]:
            raise SystemExit(f"Wrong center or label at {row}")
        error = float(np.linalg.norm(got - [row["xKm"], row["yKm"], row["zKm"]]))
        near = row["center"] != SUN
        moved = sum(c["km"] for c in doc["corrections"] if c["craft"] == row["id"] and LABELS[c["label"]] == row["label"]
                    and 0 <= (row["jdTdb"] - c["jdTdb"]) * (1 if c["after"] else -1) <= c["days"])
        key = (CRAFT[row["id"]], row["label"], "near a planet" if near else "cruise")
        limit = CHECK_NEAR_KM if near else CHECK_CRUISE_KM + (moved if row["label"] == LABELS[APPROXIMATE] else 0)
        groups.setdefault(key + ("where corrected" if moved else "as the source has it",), []).append((error, limit))
    for key, errors in sorted(groups.items()):
        judge(all(e <= l for e, l in errors), f"{', '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.2f} km from NASA's file")
    worst = {}
    for row in doc["moons"]:
        error = float(np.linalg.norm(evaluate(tracks[row["id"]], row["jdTdb"])[0] - [row["xKm"], row["yKm"], row["zKm"]]))
        worst[row["id"]] = max(worst.get(row["id"], 0), error)
    for moon, error in worst.items():
        judge(error <= CHECK_NEAR_KM, f"{NAMES[moon]}: worst {error:.2f} km")

    leap_seconds()
    for (craft, body, utc, km, radius), original in zip(FLYBYS, doc["flybys"]):
        around = sp.str2et(utc)

        def distance(times):
            out = []
            for t in times:
                p, piece = evaluate(tracks[craft], jd_of(t))
                if piece[2] != body // 100 * 100 + 99:
                    raise SystemExit("A flyby is not stored from its planet.")
                out.append(np.linalg.norm(p - (evaluate(tracks[body], jd_of(t))[0] if body in tracks else 0)))
            return np.array(out)
        when, got = closest(distance, around)
        judge(abs(got / km - 1) <= 0.01 and abs(when - around) <= 60,
              f"{CRAFT[craft]} at {NAMES[body]}: {got:,.0f} km from center, {got - radius:,.0f} km from surface, {sp.et2utc(when, 'ISOC', 0)} UTC "
              f"(table {km:,} km, {utc}; original file {original['centerKm']:,.0f} km)")
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=fetch, build=build, reference=reference, check=check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]]()
