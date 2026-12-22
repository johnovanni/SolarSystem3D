"""Makes the paths of the Apollo missions (plan of stage 3D, part 2) from their mission reports' tables of places and speeds, in
src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each, and the rows used for the tests.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_apollo_paths.py MISSION build|check

MISSION    apollo8 (more follow, one step of the plan at a time)
build      works out the path from tools/missions/apollo/MISSION.json, fits it, and writes MISSION.paths, the top of MISSION-CREDITS.md and
           tests/SolarSystem3D.Tests/Data/Missions/MISSION-reference.json
check      compares the written file with the rows

No tracked path of an Apollo craft was published, but for two days of Apollo 15. Each report's table "Trajectory Parameters" gives the craft's place and speed at
every burn and event (moon_gravity.from_table reads a row). Between two rows:
- powered flight (the launch and every burn) is a smooth curve from one row's place and speed to the next's;
- a coast follows gravity (moon_gravity: Earth, the Moon as GRAIL measured it, and the Sun) through BOTH rows' places: the speed at the first row is changed so that
  the craft arrives at the second row's place at its time. The owner's limits, 2026-12-21 ("Yes, those limits", docs/superpowers/plans/2026-12-21-moon-method-results.md):
  that change may be at most LIMIT_MS, and so may the difference at the far end from the printed speed (else another route was found, as measurement C showed);
  otherwise the coast is drawn as two halves, one from each row, eased together, and they must meet within LIMIT_MOON_KM near the Moon, LIMIT_WAY_KM on the way.
  A coast over its limits stops the build with its rows named, so that a misread digit is found, not hidden.
Before the first row the craft rises from the launch pad, and after the last it comes down to the splashdown place, each on a smooth curve over the turning Earth.

A craft is stored from Earth's center, and from the Moon's within MOON_KM of it, as build_moon_paths does. All of it is Calculated (dashed).
"""
import datetime, functools, json, os, sys

import numpy as np
import spiceypy as sp

import build_moon_paths as moon_paths
import build_inner_paths as inner
import build_paths as base
import moon_gravity as mg
import small_worlds as sw
from build_paths import CALCULATED, EARTH, text_of

MOON = mg.MOON
MOON_KM = moon_paths.MOON_KM
FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "apollo")
LIMIT_MS = 30.0             # the most a coast's start speed may change, and its arrival differ from the printed speed, m/s
LIMIT_MOON_KM = 200.0       # the most two halves may meet apart within MOON_KM of the Moon
LIMIT_WAY_KM = 800.0        # and elsewhere
STEP = 60.0                 # seconds between the places kept of a coast; cubic between them, under a meter off
EASE_LEAST = 1800.0         # two halves are eased together over at least this many seconds
DAY = 86400.0


# ---- the app's clock

_toolkit_et = mg.et


def app_et(utc):
    """Seconds past J2000 TDB of a UTC time, as the app counts them. From 1972 the leap seconds, as NAIF's toolkit has them. Before 1972 the app takes TT - UTC to be
    Delta T (AstroCore's AstroTime.TtMinusUtcSeconds, Espenak and Meeus), about 40 s in 1969; the toolkit takes the 1972 value, 42.184 s. The year's true value was
    about 41.2 s, between them. What matters is to keep the app's clock: two seconds move the Moon 2 km, and a craft near Earth 15 km."""
    when = datetime.datetime.fromisoformat(utc.replace(" ", "T"))
    if when >= datetime.datetime(1972, 1, 1):
        return _toolkit_et(utc)
    year = when.year + (when.timetuple().tm_yday - 0.5) / 365.25
    if not 1961 <= year < 1986:
        raise SystemExit(f"{utc}: the app's Delta T for this year is not in the tool")
    t = year - 1975
    tt_minus_utc = 45.45 + 1.067 * t - t * t / 260 - t * t * t / 718
    mg.load()
    return sp.str2et(utc.replace("T", " ") + " TDB") + tt_minus_utc


mg.et = app_et      # moon_gravity.from_table counts a row's time from range zero by it


# ---- places and speeds from Earth's center, J2000 ecliptic, km and km/s

def moon_state(t):
    """The Moon's place and speed from Earth (DE440; the app's Moon is within 0.2 km of it, build_moon_paths)."""
    mg.load()
    return sp.spkezr("301", t, "ECLIPJ2000", "NONE", "399")[0]


def to_earth(state, t, center):
    return np.asarray(state, float) + (moon_state(t) if center == MOON else 0)


def from_earth(state, t, center):
    return np.asarray(state, float) - (moon_state(t) if center == MOON else 0)


def near_moon(state, t):
    return np.linalg.norm(state[:3] - moon_state(t)[:3]) < MOON_KM


def propagate(t0, state, t1):
    """A state from Earth's center moved from t0 to t1 under gravity alone, from the Moon's center while within MOON_KM of it, in steps of at most STEP * 10."""
    t, s = t0, np.asarray(state, float)
    while abs(t1 - t) > 1e-6:
        dt = np.copysign(min(abs(t1 - t), 10 * STEP), t1 - t)
        center = MOON if near_moon(s, t) else EARTH
        s = to_earth(mg.follow(t, from_earth(s, t, center), t + dt, center), t + dt, center)
        t += dt
    return s


def sampled(t0, state, t1):
    """Times and states from t0 to t1, every STEP or less, with the ends."""
    n = max(1, int(np.ceil(abs(t1 - t0) / STEP)))
    times = np.linspace(t0, t1, n + 1)
    states = [np.asarray(state, float)]
    for a, b in zip(times, times[1:]):
        center = MOON if near_moon(states[-1], a) else EARTH
        states.append(to_earth(mg.follow(a, from_earth(states[-1], a, center), b, center), b, center))
    return times, np.array(states)


def hermite(t, ta, pa, va, tb, pb, vb):
    """The cubic from place and speed at ta to place and speed at tb, at times t (an array)."""
    h = tb - ta
    u = ((np.atleast_1d(t) - ta) / h)[:, None]
    h00, h10, h01, h11 = 2 * u ** 3 - 3 * u ** 2 + 1, u ** 3 - 2 * u ** 2 + u, -2 * u ** 3 + 3 * u ** 2, u ** 3 - u ** 2
    return h00 * pa + h10 * h * va + h01 * pb + h11 * h * vb


class Samples:
    """A coast kept as places and speeds every STEP, cubic between them."""
    def __init__(self, times, states):
        self.t, self.s = np.asarray(times, float), np.asarray(states, float)
        if self.t[0] > self.t[-1]:
            self.t, self.s = self.t[::-1], self.s[::-1]

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        k = np.clip(np.searchsorted(self.t, t) - 1, 0, len(self.t) - 2)
        out = np.empty((len(t), 3))
        for j in np.unique(k):
            m = k == j
            a, b = self.s[j], self.s[j + 1]
            out[m] = hermite(t[m], self.t[j], a[:3], a[3:], self.t[j + 1], b[:3], b[3:])
        return out


def turns(t0, state, t1):
    """How many times a craft goes round the body it is nearest, followed from a state under gravity alone: the angle swept about Earth, or the Moon within MOON_KM."""
    times, states = sampled(t0, state, t1)
    centers = [MOON if near_moon(s, t) else EARTH for t, s in zip(times, states)]
    if len(set(centers)) > 1:
        return 0.0
    rel = np.array([from_earth(s, t, centers[0])[:3] for t, s in zip(times, states)])
    normal = np.cross(rel[0], rel[1])
    normal /= np.linalg.norm(normal)
    return float(sum(np.arctan2(np.cross(p, q) @ normal, p @ q) for p, q in zip(rel, rel[1:])) / (2 * np.pi))


def smooth(u):
    u = np.clip(u, 0, 1)
    return u * u * (3 - 2 * u)


# ---- the rows

def load_mission(key):
    with open(os.path.join(FOLDER, f"{key}.json"), encoding="utf-8") as f:
        return json.load(f)


def row_state(m, row):
    """(time, state from Earth's center, the row's own center) of a row."""
    body = MOON if row["body"] == "Moon" else EARTH
    t, s = mg.from_table(dict(get=row["get"], lat=row["lat"], lon=row["lon"], alt_nmi=row["alt_nmi"], v_fps=row["v_fps"], fpa=row["fpa"], hdg=row["hdg"]),
                         body, m["rangeZeroUtc"], m.get("siteRadiusKm"))
    return t, to_earth(s, t, body), body


def fixed_to_inertial(t):
    """The turn from Earth's own axes to the J2000 ecliptic at a time, and Earth's spin (rad/s) about its pole there."""
    mg.load()
    return mg.to_equator().T @ sp.pxform("IAU_EARTH", "J2000", t)


EARTH_SPIN = 7.2921159e-5


def on_ground(lat, lon, t):
    """A place on Earth's ellipsoid, from its center, J2000 ecliptic, km, with the speed it has from Earth's turning."""
    fixed = sp.georec(np.radians(lon), np.radians(lat), 0.0, mg.EARTH_KM, mg.EARTH_FLATTENING)
    turn = fixed_to_inertial(t)
    spin = np.cross([0, 0, EARTH_SPIN], fixed)
    return np.r_[turn @ fixed, turn @ spin]


class GroundCurve:
    """From a place on the ground to a state in flight, or back: over the turning Earth, the place goes along the great circle between the two points below and
    the height changes, each smoothly, never below the ground: the launch to the first row, and the entry to the splashdown."""
    def __init__(self, ta, sa, tb, sb, rising):
        self.ta, self.tb, self.rising = ta, tb, rising
        fa, fb = self.fixed(sa, ta), self.fixed(sb, tb)
        self.a, self.b = fa, fb
        ra, rb = np.linalg.norm(fa[:3]), np.linalg.norm(fb[:3])
        self.ua, self.ub = fa[:3] / ra, fb[:3] / rb
        self.angle = np.arccos(np.clip(self.ua @ self.ub, -1, 1))
        self.ha, self.hb = self.height(fa[:3]), self.height(fb[:3])
        # speeds along the ground and up at the end in flight
        flight = fb if rising else fa
        up = flight[:3] / np.linalg.norm(flight[:3])
        climb = flight[3:] @ up
        along = np.linalg.norm(flight[3:] - climb * up) / np.linalg.norm(flight[:3])   # rad/s
        span = tb - ta
        # the shapes: a power of the time, as steep at the flight end as the craft is there, flat at the ground end
        self.k_angle = max(1.0, along * span / max(self.angle, 1e-9))
        self.k_height = max(1.0, abs(climb) * span / max(abs(self.hb - self.ha), 1e-9))

    @staticmethod
    def fixed(state, t):
        turn = fixed_to_inertial(t).T
        p = turn @ state[:3]
        v = turn @ state[3:] - np.cross([0, 0, EARTH_SPIN], p)
        return np.r_[p, v]

    @staticmethod
    def height(p):
        return sp.recgeo(p, mg.EARTH_KM, mg.EARTH_FLATTENING)[2]

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        u = np.clip((t - self.ta) / (self.tb - self.ta), 0, 1)
        # rising: flat at the start (the ground), steep at the end; falling: steep at the start, flat at the end
        f = (lambda x, k: x ** k) if self.rising else (lambda x, k: 1 - (1 - x) ** k)
        go, rise = f(u, self.k_angle), f(u, self.k_height)
        out = np.empty((len(t), 3))
        axis = np.cross(self.ua, self.ub)
        axis = axis / np.linalg.norm(axis) if np.linalg.norm(axis) > 1e-12 else np.array([0, 0, 1.0])
        for j, (g, r, tj) in enumerate(zip(go, rise, t)):
            w = g * self.angle
            direction = self.ua * np.cos(w) + np.cross(axis, self.ua) * np.sin(w) + axis * (axis @ self.ua) * (1 - np.cos(w))
            h = self.ha + (self.hb - self.ha) * r
            lon, lat, _ = sp.recgeo(direction * 6378.0, mg.EARTH_KM, mg.EARTH_FLATTENING)
            fixed = sp.georec(lon, lat, h, mg.EARTH_KM, mg.EARTH_FLATTENING)
            out[j] = fixed_to_inertial(tj) @ fixed
        return out


# ---- a craft's path, piece by piece

class Coast:
    def __init__(self, ta, sa, tb, sb, names):
        self.ta, self.tb, self.names = ta, tb, names
        self.near = near_moon(sa, ta) or near_moon(sb, tb)
        middle = (ta + tb) / 2
        fwd, back = propagate(ta, sa, middle), propagate(tb, sb, middle)
        self.meet_km = float(np.linalg.norm(fwd[:3] - back[:3]))
        self.turns = turns(ta, sa, tb)
        # In orbit, round and round, each row's own speed is kept: two halves, eased where they come closest. Passing through both places would change the speed for
        # the whole coast and stretch every orbit (Apollo 8 after circularization: 62.9 by 58.3 n mi instead of the report's 60.7 by 59.7, for 5.4 m/s).
        v, start_ms, end_ms = (None, float("nan"), float("nan")) if self.turns > 1 else self.shoot(ta, sa, tb, sb)
        self.start_ms, self.end_ms = start_ms, end_ms
        if v is not None and start_ms <= LIMIT_MS and end_ms <= LIMIT_MS:
            self.way = "through both places"
            times, states = sampled(ta, np.r_[sa[:3], v], tb)
            self.samples = Samples(times, states)
            self.halves = None
            self.miss_km = float(np.linalg.norm(states[-1][:3] - sb[:3]))
        else:
            # Each half followed over the whole coast, one forward from its row and one back from the other; they are eased together around where they come
            # closest: a half traced back from a steep entry into Earth's air, or past the Moon, soon goes astray, and in the middle they would be far apart.
            self.samples = None
            self.halves = (Samples(*sampled(ta, sa, tb)), Samples(*sampled(tb, sb, ta)))
            t = np.linspace(ta, tb, 401)
            gaps = np.linalg.norm(self.halves[0].at(t) - self.halves[1].at(t), axis=1)
            k = int(np.argmin(gaps))
            self.meet_t, self.meet_km = float(t[k]), float(gaps[k])
            self.near = near_moon(np.r_[self.halves[0].at(self.meet_t)[0], 0, 0, 0], self.meet_t)
            width = max(EASE_LEAST, min(self.meet_t - ta, tb - self.meet_t, (tb - ta) / 4))
            self.ease = (max(ta, self.meet_t - width), min(tb, self.meet_t + width))
            if self.ease[1] - self.ease[0] < min(EASE_LEAST, tb - ta):
                self.ease = (ta, tb) if tb - ta <= EASE_LEAST else (self.ease[0], self.ease[0] + EASE_LEAST) if self.ease[0] + EASE_LEAST <= tb else (tb - EASE_LEAST, tb)
            limit = LIMIT_MOON_KM if self.near else LIMIT_WAY_KM
            if self.meet_km > limit:
                said = f"goes round {self.turns:.1f} times" if self.turns > 1 else "does not converge" if v is None else f"{start_ms:.1f} m/s at the start, {end_ms:.1f} at the end"
                raise SystemExit(f"{names[0]} -> {names[1]}: through both places {said}; the halves come no closer than {self.meet_km:.1f} km, over {limit:.0f} km: stop.")
            self.way = f"in orbit, {self.turns:.1f} times round: two halves eased together" if self.turns > 1 else "two halves eased together"
            self.miss_km = 0.0

    @staticmethod
    def shoot(ta, sa, tb, sb, tries=12):
        """The speed at the first row that takes the craft to the next row's place at its time, by Newton's method from the printed speed: (the speed, the change
        in m/s, the difference at the far end from the printed speed in m/s), or (None, inf, inf)."""
        v = sa[3:].copy()
        end = lambda w: propagate(ta, np.r_[sa[:3], w], tb)
        for _ in range(tries):
            got = end(v)
            miss = sb[:3] - got[:3]
            if np.linalg.norm(miss) < 0.01:
                return v, 1000 * float(np.linalg.norm(v - sa[3:])), 1000 * float(np.linalg.norm(got[3:] - sb[3:]))
            h = 1e-5
            slopes = np.array([(end(v + h * e)[:3] - end(v - h * e)[:3]) / (2 * h) for e in np.eye(3)]).T
            v = v + np.linalg.solve(slopes, miss)
            if np.linalg.norm(v - sa[3:]) > 3.0:      # km/s: lost
                break
        return None, float("inf"), float("inf")

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        if self.halves is None:
            return self.samples.at(t)
        w = smooth((t - self.ease[0]) / (self.ease[1] - self.ease[0]))[:, None]
        return (1 - w) * self.halves[0].at(t) + w * self.halves[1].at(t)


class Powered:
    """A burn, or the launch between its rows: the cubic from one row's place and speed to the next's."""
    def __init__(self, ta, sa, tb, sb, names):
        self.ta, self.sa, self.tb, self.sb, self.names = ta, sa, tb, sb, names
        self.way = "a burn: smooth from one row to the next"

    def at(self, t):
        return hermite(np.atleast_1d(t), self.ta, self.sa[:3], self.sa[3:], self.tb, self.sb[:3], self.sb[3:])


class Flown:
    """A craft's whole path, for small_worlds.stretches: at(t, center) from that center."""
    def __init__(self, title, pieces):
        self.file, self.pieces = title, pieces

    def edges(self):
        return [p.ta for p in self.pieces[1:]]

    def from_earth(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        out = np.empty((len(t), 3))
        starts = np.array([p.ta for p in self.pieces])
        k = np.clip(np.searchsorted(starts, t, side="right") - 1, 0, len(self.pieces) - 1)
        for j in np.unique(k):
            m = k == j
            out[m] = self.pieces[j].at(t[m])
        return out

    def at(self, t, center, first=None, last=None):
        t = np.atleast_1d(np.asarray(t, float))
        out = self.from_earth(t)
        if center == MOON:
            out = out - np.array([moon_state(x)[:3] for x in t])
        return out


def build_craft(m, craft):
    rows = [r for r in m["rows"] if r["craft"] == craft["id"] and r.get("use", True)]
    states = [row_state(m, r) for r in rows]
    pieces, log = [], []
    zero = mg.et(m["rangeZeroUtc"])
    if craft.get("fromLaunch"):
        pad = m["launchPad"]
        t0 = zero + m.get("liftoffSeconds", 0.0)
        ground = on_ground(pad["lat"], pad["lon"], t0)
        pieces.append(GroundCurve(t0, ground, states[0][0], states[0][1], rising=True))
        pieces[-1].names = ("Lift-off", rows[0]["event"])
        pieces[-1].way = "the launch: from the pad, smooth and over the turning Earth"
    for (ra, (ta, sa, _)), (rb, (tb, sb, _)) in zip(zip(rows, states), zip(rows[1:], states[1:])):
        names = (f"{ra['event']} ({ra['get']})", f"{rb['event']} ({rb['get']})")
        piece = Powered(ta, sa, tb, sb, names) if ra.get("next") == "powered" else Coast(ta, sa, tb, sb, names)
        pieces.append(piece)
        print(f"  {names[0]:42} -> {names[1]:42} {piece.way}" + (f": start {piece.start_ms:.2f} m/s, end {piece.end_ms:.2f} m/s, halves meet {piece.meet_km:.1f} km"
                                                                   if isinstance(piece, Coast) else ""), flush=True)
    if craft.get("toSplashdown"):
        splash = m["splashdown"]
        t1 = zero + mg.seconds_of(splash["get"])
        ground = on_ground(splash["lat"], splash["lon"], t1)
        piece = GroundCurve(states[-1][0], states[-1][1], t1, ground, rising=False)
        piece.ta, piece.names, piece.way = states[-1][0], (rows[-1]["event"], "Splashdown"), "the way down: smooth and over the turning Earth, to the splashdown"
        pieces.append(piece)
    return rows, states, pieces


# ---- the commands

def place_of(m):
    place = sw.Place(m["mission"], m.get("maxBytes", 600_000))
    place.tool = f"build_apollo_paths.py {m['mission']}"
    return place


def build(key):
    m = load_mission(key)
    place = place_of(m)
    tracks, reference, report = [], [], []
    for craft in m["craft"]:
        print(f"{craft['name']} ({craft['naif']}):", flush=True)
        rows, states, pieces = build_craft(m, craft)
        flown = Flown(m["report"], pieces)
        start, end = pieces[0].ta, pieces[-1].tb
        moon_samples = type("FromMoon", (), {"at": lambda self, t: flown.at(t, MOON)})()
        windows = [(MOON, a, b) for a, b in moon_paths.near_the_moon(moon_samples, start, end)] + [(EARTH, start, end)]
        stretches = sw.stretches(place, craft["naif"], [(start, flown, CALCULATED, m["report"])], windows, end)
        tracks.append((craft["naif"], inner.fitted(stretches)))
        for r, (t, s, center) in zip(rows, states):
            p = from_earth(s, t, center)[:3]
            reference.append(dict(id=craft["naif"], event=r["event"], get=r["get"], center=center, jdTdb=base.jd_of(t),
                                  xKm=float(p[0]), yKm=float(p[1]), zKm=float(p[2])))
        if craft.get("toSplashdown"):
            t = pieces[-1].tb
            p = pieces[-1].at(np.array([t]))[0]
            reference.append(dict(id=craft["naif"], event="Splashdown", get=m["splashdown"]["get"], center=EARTH, jdTdb=base.jd_of(t),
                                  xKm=float(p[0]), yKm=float(p[1]), zKm=float(p[2]), latitude=m["splashdown"]["lat"], longitude=m["splashdown"]["lon"]))
        report.append((craft, pieces))
    sw.write(place, tracks)
    write_credits(m, place, report)
    write_reference(m, place, reference, report)


def write_credits(m, place, report):
    heading = sw.EVENT_HEADING
    events = heading + "\n\nTo be added with the mission events.\n"
    if os.path.exists(place.credits):
        content = open(place.credits, encoding="utf-8").read()
        if heading not in content:
            raise SystemExit(f"{place.credits} has lost its '{heading}' heading; nothing written there.")
        events = content[content.index(heading):]
    lines = [f"# Paths of {m['title']}: sources and credits", "",
             f"`{place.key}.paths` is made by `tools/missions/{place.tool}` from `tools/missions/apollo/{m['mission']}.json`, and the tool also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "",
             f"Credit: NASA. {m['report']} ({m['url']}).", "", *m["intro"], "",
             "**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table \"Trajectory Parameters\" a coast follows",
             "gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most "
             f"{LIMIT_MS:.0f} m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must",
             f"be within {LIMIT_MOON_KM:.0f} km near the Moon and {LIMIT_WAY_KM:.0f} km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.",
             "\"Halves meet\" below is that least distance where the halves were used, and otherwise the distance between them halfway, for comparison.", "",
             f"It is stored from Earth's center, and from the Moon's within {MOON_KM:,} km of it.", "",
             "## The rows", "", "Each as printed; the page, and how it was read.", "",
             "| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |",
             "|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
    names = {c["id"]: c["name"] for c in m["craft"]}
    for r in m["rows"]:
        used = "yes" if r.get("use", True) else f"no: {r['why']}"
        lines.append(f"| {names[r['craft']]} | {r['event']} | {r['body']} | {r['get']} | {r['lat']} | {r['lon']} | {r['alt_nmi']:,} | {r['v_fps']:,} | {r['fpa']} | {r['hdg']} | "
                     f"{r['page']} | {r['read']} | {used} |")
    lines += ["", "## How each part was made", "", "| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves meet |", "|---|---|---|---|---|---|---|"]
    for craft, pieces in report:
        for p in pieces:
            if isinstance(p, Coast):
                start = f"{p.start_ms:.1f} m/s" if np.isfinite(p.start_ms) else "not tried (in orbit)" if p.turns > 1 else "does not converge"
                end = f"{p.end_ms:.1f} m/s" if np.isfinite(p.end_ms) else ""
                lines.append(f"| {craft['name']} | {p.names[0]} | {p.names[1]} | {p.way} | {start} | {end} | {p.meet_km:,.1f} km apart |")
            else:
                lines.append(f"| {craft['name']} | {p.names[0]} | {p.names[1]} | {p.way} | | | |")
    lines += ["", *m.get("notes", [])]
    with open(place.credits, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)
    print(f"wrote {place.credits}")


def write_reference(m, place, rows, report):
    coasts = [dict(craft=c["naif"], start=p.names[0], end=p.names[1], way=p.way, startMs=round(p.start_ms, 3) if np.isfinite(p.start_ms) else None,
                   endMs=round(p.end_ms, 3) if np.isfinite(p.end_ms) else None, meetKm=round(p.meet_km, 3), nearMoon=bool(p.near))
              for c, pieces in report for p in pieces if isinstance(p, Coast)]
    doc = dict(source=f"written by tools/missions/{place.tool} build; the places of the report's rows, geometric, J2000 ecliptic, km, TDB, from the row's own center",
               limits=dict(startMs=LIMIT_MS, moonKm=LIMIT_MOON_KM, wayKm=LIMIT_WAY_KM), rows=rows, coasts=coasts)
    with open(place.reference, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {place.reference}: {len(rows)} rows, {len(coasts)} coasts")


def check(key):
    m = load_mission(key)
    place = place_of(m)
    tracks, doc = sw.read_paths(place.paths), json.load(open(place.reference, encoding="utf-8"))
    worst = 0.0
    for r in doc["rows"]:
        track = tracks[r["id"]]
        piece = min((p for p in track if p[2] == r["center"]), key=lambda p: 0 if p[0] <= r["jdTdb"] <= p[1] else min(abs(p[0] - r["jdTdb"]), abs(p[1] - r["jdTdb"])))
        km = float(np.linalg.norm(sw.piece_at(piece, min(max(r["jdTdb"], piece[0]), piece[1])) - [r["xKm"], r["yKm"], r["zKm"]]))
        worst = max(worst, km)
        print(f"{'ok   ' if km < 1 else 'WRONG'} {r['id']} {r['event']:40} {r['get']:>12}  {km:8.3f} km from the row's place")
    print(f"size {os.path.getsize(place.paths):,} bytes; worst {worst:.3f} km")
    if worst >= 1:
        raise SystemExit("A row's place is over 1 km from the path.")


if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[2] not in ("build", "check"):
        raise SystemExit(__doc__)
    {"build": build, "check": check}[sys.argv[2]](sys.argv[1])
