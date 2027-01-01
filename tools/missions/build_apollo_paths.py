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
- the parking orbit of Apollo 12 and 14 to 17 ("next": "vented") follows gravity and the steady push of the S-IVB's hydrogen vent (Vented).
Rows of the Saturn V flight evaluation reports ("guidance") are places and speeds along the rocket's own guidance axes (guidance_state).
Before the first row the craft rises from the launch pad on a smooth curve over the turning Earth. After the last, the entry interface, it falls through the air, steered so that it is over its
splashdown place when its drogues open, and then sinks straight down on its parachutes (apollo_entry.py; "wayDown" has the times, the weight, the lift and the most g, as printed).

A craft is stored from Earth's center, and from the Moon's within MOON_KM of it, as build_moon_paths does. All of it is Calculated (dashed), but where a craft has
"tracked" (Apollo 15's command module, NAIF's apollo15-1.bsp): there the tracked path is taken as it is and is Tracked (solid), and the coasts on either side are
aimed at its ends, through both places, so that the joins are exact.
"""
import datetime, functools, json, os, sys

import numpy as np
import spiceypy as sp

import apollo_entry as air
import build_moon_paths as moon_paths
import build_inner_paths as inner
import build_paths as base
import moon_gravity as mg
import small_worlds as sw
from build_paths import CALCULATED, EARTH, TRACKED, text_of

MOON = mg.MOON
MOON_KM = moon_paths.MOON_KM
FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "apollo")
LIMIT_MS = 30.0             # the most a coast's start speed may change, and its arrival differ from the printed speed, m/s
LIMIT_MOON_KM = 200.0       # the most two halves may meet apart within MOON_KM of the Moon
LIMIT_WAY_KM = 800.0        # and elsewhere
STEP = 60.0                 # seconds between the places kept of a coast; cubic between them, under a meter off
EASE_LEAST = 1800.0
VENT_MOST = 1.5e-6          # km/s2: the most push of the S-IVB's vent that a parking orbit may need (the reports' graphs show 0.0003 to 0.0016 m/s2)
VENT_MISS_KM = 5.0          # and the most that the orbit with it may miss the printed place at its end
GROUND_LEAST_KM = 1727.0    # the Moon's lowest ground is about 1,728.6 km from its center (LOLA, in the South Pole-Aitken basin); a coast may not go below         # two halves are eased together over at least this many seconds
DAY = 86400.0


# ---- the app's clock

_toolkit_et, _toolkit_utc_days = mg.et, mg.utc_days
LEAP_SECONDS_BEGIN, J2000 = datetime.datetime(1972, 1, 1), datetime.datetime(2000, 1, 1, 12)


def app_et(utc):
    """Seconds past J2000 TDB of a UTC time, as the app counts them. From 1972 the leap seconds, as NAIF's toolkit has them. Before 1972 the app takes TT - UTC to be
    Delta T (AstroCore's AstroTime.TtMinusUtcSeconds, Espenak and Meeus), about 40 s in 1969; the toolkit takes the 1972 value, 42.184 s. The year's true value was
    about 41.2 s, between them. What matters is to keep the app's clock: two seconds move the Moon 2 km, and a craft near Earth 15 km."""
    when = datetime.datetime.fromisoformat(utc.replace(" ", "T"))
    if when >= LEAP_SECONDS_BEGIN:
        return _toolkit_et(utc)
    mg.load()
    return sp.str2et(utc.replace("T", " ") + " TDB") + app_tt_minus_utc(when)


def app_tt_minus_utc(when):
    """The app's Delta T, for a date before 1972."""
    year = when.year + (when.timetuple().tm_yday - 0.5) / 365.25
    if not 1961 <= year < 1986:
        raise SystemExit(f"{when}: the app's Delta T for this year is not in the tool")
    t = year - 1975
    return 45.45 + 1.067 * t - t * t / 260 - t * t * t / 718


def app_utc_days(t):
    """Days of UTC past J2000 at a time: app_et the other way. Two seconds turn Earth by nearly 1 km."""
    days = _toolkit_utc_days(t)
    when = J2000 + datetime.timedelta(days=days)
    return days if when >= LEAP_SECONDS_BEGIN else (t - app_tt_minus_utc(when)) / DAY


mg.et = app_et      # moon_gravity.from_table counts a row's time from range zero by it
mg.utc_days = app_utc_days      # and turns Earth by it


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


def pushed(t0, state, t1, push):
    """As sampled, with a steady push along the way the craft goes, km/s2: given at the middle of each step."""
    n = max(1, int(np.ceil(abs(t1 - t0) / STEP)))
    times = np.linspace(t0, t1, n + 1)
    states = [np.asarray(state, float)]
    for a, b in zip(times, times[1:]):
        middle = (a + b) / 2
        s = mg.follow(a, states[-1], middle, EARTH)
        s = np.r_[s[:3], s[3:] * (1 + push * (b - a) / np.linalg.norm(s[3:]))]
        states.append(mg.follow(middle, s, b, EARTH))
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
    """(time, state from Earth's center, the row's own center) of a row. A row's heights at the Moon count from the mission's "siteRadiusKm", or from its own
    "heightsFromKm" where the table joins a solution that counted them from elsewhere (Apollo 10's last rows, from the Moon's mean radius as then used)."""
    body = MOON if row["body"] == "Moon" else EARTH
    t, s = mg.from_table(dict(get=row["get"], lat=row["lat"], lon=row["lon"], alt_nmi=row["alt_nmi"], v_fps=row["v_fps"], fpa=row.get("fpaUsed", row["fpa"]), hdg=row["hdg"]),
                         body, m["rangeZeroUtc"], row.get("heightsFromKm", m.get("siteRadiusKm")), row.get("north", m.get("moonNorth")) == "moon")
    if body == EARTH and m.get("earthHeightsFrom") == "launchPad":
        # Apollo 13's table: "Altitude above launch pad": from Earth's center, the pad's distance from it and the height, not the height above the ellipsoid
        pad = m["launchPad"]
        r = np.linalg.norm(sp.georec(np.radians(pad["lon"]), np.radians(pad["lat"]), 0.0, mg.EARTH_KM, mg.EARTH_FLATTENING)) + row["alt_nmi"] * mg.KM_PER_NMI
        s = np.r_[s[:3] * r / np.linalg.norm(s[:3]), s[3:]]
    return t, to_earth(s, t, body), body


def guidance_state(m, row):
    """(time, state from Earth's center, EARTH) of a row that a Saturn V flight evaluation report prints along the rocket's guidance axes, PACSS-13: from Earth's center,
    x along the vertical (square to the ellipsoid) of the launch pad, z level toward the launch azimuth, y = z cross x, all three held still in space from the
    guidance reference release, some 17 s before range zero. Proved 2026-12-22: the insertions turned so are within 0.001 degrees of the places that the same reports
    print as latitude and longitude, in place and in heading, for all five flights."""
    zero, axes, pad = mg.et(m["rangeZeroUtc"]), m["guidanceAxes"], m["launchPad"]
    lat, lon, azimuth = np.radians([pad["lat"], pad["lon"], axes["azimuth"]])
    up = np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)])
    east = np.array([-np.sin(lon), np.cos(lon), 0.0])
    z = np.cos(azimuth) * np.cross(up, east) + np.sin(azimuth) * east
    turn = mg.to_equator().T @ mg.earth_turn(zero + axes["referenceRelease"]) @ np.c_[up, np.cross(z, up), z]
    own = row["guidance"]
    return zero + mg.seconds_of(row["get"]), np.r_[turn @ np.array(own["m"]) / 1000, turn @ np.array(own["ms"]) / 1000], EARTH


EARTH_SPIN = 7.2921159e-5
MOON_SPIN = np.radians(13.17635815) / DAY   # IAU (pck00011), as AstroCore turns the Moon


class Ground:
    """A body's ground as the app has it: Earth's ellipsoid, turned as moon_gravity.earth_turn says, or the app's Moon, a ball of 1,737.4 km turned as AstroCore turns it (IAU, pck00011)."""
    def __init__(self, center, frame, radius, flattening, spin):
        self.center, self.frame, self.radius, self.flattening, self.spin = center, frame, radius, flattening, spin

    def fixed_to_inertial(self, t):
        """The turn from the body's own axes to the J2000 ecliptic at a time."""
        mg.load()
        if self.center == EARTH:
            return mg.to_equator().T @ mg.earth_turn(t)
        sp.furnsh(os.path.join(base.CACHE, "mars-kernels", "pck00011.tpc"))
        return mg.to_equator().T @ sp.pxform(self.frame, "J2000", t)

    def height_of(self, km_from_earth, t):
        """Height above the ground of a place from Earth's center."""
        own = from_earth(np.r_[km_from_earth, 0, 0, 0], t, self.center)[:3]
        return sp.recgeo(self.fixed_to_inertial(t).T @ own, self.radius, self.flattening)[2]

    def place(self, lat, lon, t):
        """A place on the ground, from Earth's center, J2000 ecliptic, km, with the speed it has from the body's turning."""
        fixed = sp.georec(np.radians(lon), np.radians(lat), 0.0, self.radius, self.flattening)
        turn = self.fixed_to_inertial(t)
        return to_earth(np.r_[turn @ fixed, turn @ np.cross([0, 0, self.spin], fixed)], t, self.center)


EARTH_GROUND = Ground(EARTH, None, mg.EARTH_KM, mg.EARTH_FLATTENING, EARTH_SPIN)
ENTRY_KM = 400_000 * mg.KM_PER_FOOT    # the reports' entry interface
MOON_GROUND = Ground(MOON, "IAU_MOON", moon_paths.MOON_RADIUS_KM, 0.0, MOON_SPIN)


def on_ground(lat, lon, t):
    return EARTH_GROUND.place(lat, lon, t)


class GroundCurve:
    """From a place on the ground to a state in flight, or back: over the turning body, the place goes along the great circle between the two points below and
    the height changes, each smoothly, never below the ground: the launch to the first row and the entry to the splashdown, and on the Moon the way down from
    the powered descent and the lift-off to the ascent stage's orbit. States are from Earth's center."""
    def __init__(self, ta, sa, tb, sb, rising, ground=EARTH_GROUND):
        self.ta, self.tb, self.rising, self.ground = ta, tb, rising, ground
        fa, fb = self.fixed(sa, ta), self.fixed(sb, tb)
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

    def fixed(self, state, t):
        """A state from Earth's center as seen on the turning body, from its center."""
        own = from_earth(state, t, self.ground.center)
        turn = self.ground.fixed_to_inertial(t).T
        p = turn @ own[:3]
        return np.r_[p, turn @ own[3:] - np.cross([0, 0, self.ground.spin], p)]

    def height(self, p):
        return sp.recgeo(p, self.ground.radius, self.ground.flattening)[2]

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        u = np.clip((t - self.ta) / (self.tb - self.ta), 0, 1)
        # rising: flat at the start (the ground), steep at the end; falling: steep at the start, flat at the end
        f = (lambda x, k: x ** k) if self.rising else (lambda x, k: 1 - (1 - x) ** k)
        go, rise = f(u, self.k_angle), f(u, self.k_height)
        out = np.empty((len(t), 3))
        axis = np.cross(self.ua, self.ub)
        axis = axis / np.linalg.norm(axis) if np.linalg.norm(axis) > 1e-12 else np.array([0, 0, 1.0])
        g = self.ground
        for j, (a, r, tj) in enumerate(zip(go, rise, t)):
            w = a * self.angle
            direction = self.ua * np.cos(w) + np.cross(axis, self.ua) * np.sin(w) + axis * (axis @ self.ua) * (1 - np.cos(w))
            h = self.ha + (self.hb - self.ha) * r
            lon, lat, _ = sp.recgeo(direction * g.radius, g.radius, g.flattening)
            p = g.fixed_to_inertial(tj) @ sp.georec(lon, lat, h, g.radius, g.flattening)
            out[j] = p + (moon_state(tj)[:3] if g.center == MOON else 0)
        return out


class Falling:
    """The way down through the air, from the entry interface to the opening of the drogues (apollo_entry.steered)."""
    def __init__(self, ta, sa, tb, place, down):
        self.ta, self.tb = ta, tb
        turn = EARTH_GROUND.fixed_to_inertial(ta).T
        p = turn @ sa[:3]
        v = turn @ sa[3:] - np.cross([0, 0, EARTH_SPIN], p)
        over = sp.georec(np.radians(place["lon"]), np.radians(place["lat"]), air.DROGUES_KM, mg.EARTH_KM, mg.EARTH_FLATTENING)
        kilos, lift = down["weightLb"] * air.POUND, down["liftOverDrag"]
        steering, left = air.steered(p, v, over, tb - ta, kilos, lift, down["mostG"])
        if np.linalg.norm(left[:3]) > 0.05 or abs(left[3]) > 0.1 or np.hypot(np.abs(steering[:3]).max(), steering[3]) > 1.02:
            raise SystemExit(f"The way down does not reach the splashdown place: {left} left, with the lift {steering}: stop.")
        times, ps, vs, _ = air.fall(p, v, tb - ta, kilos, lift * steering)
        self.t, self.p, self.v = ta + times, ps[:, 0], vs[:, 0]
        heights = air.height(self.p)
        dip = int(np.argmax(np.diff(heights) > 0))
        self.way = (f"falling through the air, steered over its splashdown place: down to {heights[dip]:.0f} km after {times[dip]:.0f} s, up again to {heights[dip:].max():.0f} km, and the drogues at "
                    f"{heights[-1]:.1f} km; slowed by up to {down['mostG'] + left[3]:.2f} g")

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        k = np.clip(np.searchsorted(self.t, t) - 1, 0, len(self.t) - 2)
        own = np.array([hermite(x, self.t[j], self.p[j], self.v[j], self.t[j + 1], self.p[j + 1], self.v[j + 1])[0] for x, j in zip(t, k)])
        return np.array([EARTH_GROUND.fixed_to_inertial(x) @ q for x, q in zip(t, own)])


class Sinking:
    """Straight down on parachutes over the splashdown place, from where and as fast as the piece before it ended (apollo_entry.under_parachutes). What is left of its speed over the ground fades as
    the parachutes open, and the few meters that it drifts by then are taken back within 40 seconds."""
    def __init__(self, ta, tb, place, from_km, to_km, down_kms, drift_kms, way):
        self.ta, self.tb, self.way, self.place, self.drift = ta, tb, way, place, np.asarray(drift_kms, float)
        self.seconds, self.heights = air.under_parachutes(from_km, down_kms, to_km, tb - ta)
        self.end_kms = (self.heights[-2] - self.heights[-1]) / (self.seconds[-1] - self.seconds[-2])

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        out = np.empty((len(t), 3))
        for j, x in enumerate(t):
            s = np.clip(x - self.ta, 0, self.seconds[-1])
            p = sp.georec(np.radians(self.place["lon"]), np.radians(self.place["lat"]), np.interp(s, self.seconds, self.heights), mg.EARTH_KM, mg.EARTH_FLATTENING)
            drifted = self.drift * air.OPENING_S * (1 - np.exp(-s / air.OPENING_S) - smooth(s / 40.0))
            out[j] = EARTH_GROUND.fixed_to_inertial(x) @ (p + drifted)
        return out


def way_down(m, t0, s0, name):
    """The pieces from the entry interface to the splashdown."""
    zero, place, down = mg.et(m["rangeZeroUtc"]), m["splashdown"], m["wayDown"]
    drogues, mains, sea = (zero + mg.seconds_of(x) for x in (down["drogues"], down["mains"], place["get"]))
    falling = Falling(t0, s0, drogues, place, down)
    lat, lon = np.radians([place["lat"], place["lon"]])
    up = np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)])
    v = falling.v[-1]
    first = Sinking(drogues, mains, place, air.DROGUES_KM, air.MAINS_KM, -(v @ up), v - (v @ up) * up, "straight down on the two drogue parachutes, opened 24,000 feet up")
    last = Sinking(mains, sea, place, air.MAINS_KM, 0.0, first.end_kms, np.zeros(3), "straight down on the main parachutes, opened 11,000 feet up, to the splashdown")
    last.way += f": {1000 * last.end_kms:.1f} m/s at the sea"
    falling.names, first.names, last.names = (name, "Drogue parachutes"), ("Drogue parachutes", "Main parachutes"), ("Main parachutes", "Splashdown")
    return [falling, first, last]


# ---- a craft's path, piece by piece

class Coast:
    """A coast between two rows, within the owner's limits: through both places, or two halves. In orbit, round and round, the halves come first, as they keep each
    row's own speed: passing through both places changes the speed for the whole coast and stretches every orbit (Apollo 8 after circularization: 62.9 by 58.3 n mi
    instead of the report's 60.7 by 59.7, for 5.4 m/s). Elsewhere the path through both places comes first. Whichever is not within its limits gives way to the other;
    if neither is, the build stops."""
    def __init__(self, ta, sa, tb, sb, names):
        self.ta, self.tb, self.names = ta, tb, names
        self.sa, self.sb = sa, sb
        middle = (ta + tb) / 2
        fwd, back = propagate(ta, sa, middle), propagate(tb, sb, middle)
        self.meet_km = float(np.linalg.norm(fwd[:3] - back[:3]))
        self.near = near_moon(sa, ta) or near_moon(sb, tb)
        self.turns = turns(ta, sa, tb)
        self.start_ms = self.end_ms = float("nan")
        tried = []
        for way in (("halves", "through") if self.turns > 1 else ("through", "halves")):
            said = self.through() if way == "through" else self.two_halves()
            if said is None:
                said = self.under_the_moon()
            if said is None:
                return
            tried.append(said)
        raise SystemExit(f"{names[0]} -> {names[1]}: {'; '.join(tried)}: stop.")

    def through(self):
        v, start_ms, end_ms = self.shoot(self.ta, self.sa, self.tb, self.sb)
        self.start_ms, self.end_ms = start_ms, end_ms
        if v is None or start_ms > LIMIT_MS or end_ms > LIMIT_MS:
            return "through both places " + ("does not converge" if v is None else f"needs {start_ms:.1f} m/s at the start and {end_ms:.1f} at the end")
        self.way = f"in orbit, {self.turns:.1f} times round: through both places" if self.turns > 1 else "through both places"
        times, states = sampled(self.ta, np.r_[self.sa[:3], v], self.tb)
        self.samples, self.halves = Samples(times, states), None
        self.miss_km = float(np.linalg.norm(states[-1][:3] - self.sb[:3]))
        return None

    def two_halves(self):
        # Each half followed over the whole coast, one forward from its row and one back from the other; they are eased together around where they come
        # closest: a half traced back from a steep entry into Earth's air, or past the Moon, soon goes astray, and in the middle they would be far apart.
        ta, tb = self.ta, self.tb
        halves = (Samples(*sampled(ta, self.sa, tb)), Samples(*sampled(tb, self.sb, ta)))
        t = np.linspace(ta, tb, 401)
        gaps = np.linalg.norm(halves[0].at(t) - halves[1].at(t), axis=1)
        k = int(np.argmin(gaps))
        meet_t = float(t[k])
        width = max(EASE_LEAST, min(meet_t - ta, tb - meet_t, (tb - ta) / 4))
        ease = (max(ta, meet_t - width), min(tb, meet_t + width))
        if ease[1] - ease[0] < min(EASE_LEAST, tb - ta):
            ease = (ta, tb) if tb - ta <= EASE_LEAST else (ease[0], ease[0] + EASE_LEAST) if ease[0] + EASE_LEAST <= tb else (tb - EASE_LEAST, tb)
        # the limit is on the largest gap where the two are eased together, where the drawn path may be that far from either: two orbits on different planes or at
        # different places cross somewhere, and their closest point says nothing (the final review of stage 3D part 2, C1: Apollo 14's insertion coast came within
        # 5.9 km at one moment and was 3,051 km apart where eased)
        inside = (t >= ease[0]) & (t <= ease[1])
        meet_km = float(gaps[inside].max())
        near = near_moon(np.r_[halves[0].at(meet_t)[0], 0, 0, 0], meet_t)
        limit = LIMIT_MOON_KM if near else LIMIT_WAY_KM
        if meet_km > limit:
            return f"the two halves are up to {meet_km:.1f} km apart where they are eased together, over {limit:.0f} km"
        self.halves, self.samples, self.meet_t, self.meet_km, self.near, self.ease = halves, None, meet_t, meet_km, near, ease
        self.way = f"in orbit, {self.turns:.1f} times round: two halves eased together" if self.turns > 1 else "two halves eased together"
        self.miss_km = 0.0
        return None

    def under_the_moon(self):
        """None, or how a coast goes below the Moon's lowest ground (GROUND_LEAST_KM from its center): a blend of halves on two planes cuts the chord (the final
        review of stage 3D part 2, C2: Apollo 14's Kitty Hawk 103 km under the Moon)."""
        t = np.arange(self.ta, self.tb, STEP)
        if not len(t):
            return None
        least = min(np.linalg.norm(p - moon_state(x)[:3]) for x, p in zip(t, self.at(t)))
        self.least_moon_km = float(least)
        if least < GROUND_LEAST_KM:
            return f"drawn so, it comes {least:,.1f} km from the Moon's center, under its lowest ground ({GROUND_LEAST_KM:,.0f} km)"
        return None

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


class Vented(Coast):
    """The parking orbit of a Saturn V's third stage, whose hydrogen tank was vented backward all the time to keep the fuel settled: gravity, and one steady push along
    the way it goes, found so that the stage is as far along at the next row as it is printed. Gravity alone leaves it 69 to 113 km ahead there and 10 to 15 km too low
    (Apollo 12 and 14 to 17); the push, 0.7 to 0.9 mm/s2, sets both right. The reports draw it as it was, stronger at first (0.0016 to 0.0004 m/s2, Apollo 15). What is
    left, under 3 km, is eased in between the path followed on from the first row and that followed back from the second."""
    def __init__(self, ta, sa, tb, sb, names):
        self.ta, self.sa, self.tb, self.sb, self.names, self.near = ta, sa, tb, sb, names, False
        self.turns = turns(ta, sa, tb)
        self.start_ms = self.end_ms = float("nan")
        along = sb[3:] / np.linalg.norm(sb[3:])
        miss = lambda push: pushed(ta, sa, tb, push)[1][-1] - sb
        (a, ma), (b, mb) = (0.0, miss(0.0)), (1e-6, miss(1e-6))
        self.alone_km = float(np.linalg.norm(ma[:3]))
        for _ in range(6):
            if abs(mb[:3] @ along) < 0.01:
                break
            a, ma, b = b, mb, b - (mb[:3] @ along) * (b - a) / ((mb - ma)[:3] @ along)
            mb = miss(b)
        self.push, self.miss_km, miss_ms = b, float(np.linalg.norm(mb[:3])), 1000 * float(np.linalg.norm(mb[3:]))
        if not 0 < self.push < VENT_MOST or self.miss_km > VENT_MISS_KM:
            raise SystemExit(f"{names[0]} -> {names[1]}: a push of {1e6 * self.push:.2f} mm/s2 arrives {self.miss_km:.1f} km off: stop.")
        self.halves = (Samples(*pushed(ta, sa, tb, self.push)), Samples(*pushed(tb, sb, ta, self.push)))
        self.samples, self.ease = None, (ta + (tb - ta) / 4, tb - (tb - ta) / 4)
        t = np.linspace(*self.ease, 201)
        self.meet_km = float(np.linalg.norm(self.halves[0].at(t) - self.halves[1].at(t), axis=1).max())
        self.way = (f"in the parking orbit, {self.turns:.1f} times round: gravity and a steady push of {1e6 * self.push:.2f} mm/s2 from the vent, arriving {self.miss_km:.1f} km and "
                    f"{miss_ms:.1f} m/s from the row ({self.alone_km:.0f} km under gravity alone); two halves eased together")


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


def crew_of(row):
    return [row["craft"]] if isinstance(row["craft"], str) else row["craft"]


def rows_of(m, craft_id):
    """A craft's rows in order: those printed for it, and those of the whole stack while it was part of one (a row may name several craft)."""
    return [r for r in m["rows"] if craft_id in crew_of(r) and r.get("use", True)]


def state_at(m, row, built):
    """(time, state from Earth's center, center) of a row: as printed, or, for a moment the table has no row for ("stateOf"), the other craft's own place and speed
    then, from its path: the ascent stage cast off from the command module."""
    if "burnFrom" in row:
        # the end of a burn with no row (Apollo 12's first plane change): the ignition's place and speed, coasted for the burn's time, and the report's change of
        # speed across the orbit (a plane change), to the side that brings the craft nearer the craft's next row ("aimAt")
        source = next(r for r in m["rows"] if r["event"] == row["burnFrom"])
        ts, ss, center = state_at(m, source, built)
        t = mg.et(m["rangeZeroUtc"]) + mg.seconds_of(row["get"])
        coast = propagate(ts, ss, t)
        own = from_earth(coast, t, center)
        dv = row["dvFps"] * mg.KM_PER_FOOT
        if row.get("direction") in ("along", "toward"):
            # a burn along the way the craft goes: the speed gained, and half of it times the burn's length gained in place
            along = own[3:] / np.linalg.norm(own[3:])
            end = np.r_[coast[:3] + 0.5 * dv * (t - ts) * along, coast[3:] + dv * along]
            if row["direction"] == "toward":
                # and its speed at the end the one that takes the craft to the next row's place at its time (Apollo 14's transearth injection, whose rows are
                # unusable): the burn's result read from where the craft went next; its change of speed is printed against the report's as a check
                aim = next(r for r in m["rows"] if r["event"] == row["aimAt"])
                ta, sa, _ = row_state(m, aim)
                v, _, arrival_ms = Coast.shoot(t, end, ta, sa)
                if v is None:
                    raise SystemExit(f"{row['event']}: no speed takes the craft to {aim['event']}: stop.")
                print(f"  {row['event']}: the change of speed {1000 * np.linalg.norm(v - coast[3:]):.1f} m/s (the report's {1000 * dv:.1f}); "
                      f"arriving {arrival_ms:.1f} m/s from {aim['event']}'s printed speed", flush=True)
                end = np.r_[end[:3], v]
            return t, end, EARTH
        across = np.cross(own[:3], own[3:])
        across /= np.linalg.norm(across)
        aim = next(r for r in m["rows"] if r["event"] == row["aimAt"])
        ta, sa, _ = row_state(m, aim)
        best = min((np.r_[coast[:3], coast[3:] + side * dv * across] for side in (1, -1)), key=lambda s: np.linalg.norm(propagate(t, s, ta)[:3] - sa[:3]))
        return t, best, EARTH
    if "followedFrom" in row:
        # a moment with no row, in a coast: the craft followed there from a row under gravity alone (the parking orbit's insertion, back from the next burn)
        source = next(r for r in m["rows"] if r["event"] == row["followedFrom"])
        ts, ss, _ = state_at(m, source, built)
        t = mg.et(m["rangeZeroUtc"]) + mg.seconds_of(row["get"])
        return t, propagate(ts, ss, t), EARTH
    if "guidance" in row:
        return guidance_state(m, row)
    if "stateOf" not in row:
        return row_state(m, row)
    t = mg.et(m["rangeZeroUtc"]) + mg.seconds_of(row["get"])
    p = built[row["stateOf"]].from_earth(np.array([t - 0.5, t, t + 0.5]))
    return t, np.r_[p[1], p[2] - p[0]], EARTH


class FromHorizons:
    """A piece taken whole from JPL Horizons, from Earth's center."""
    def __init__(self, place, name, spec):
        self.spec = spec
        self.series = place.exact_series(name, spec["id"], EARTH, base.seconds(spec["fromTdb"]), base.seconds(spec["toTdb"]), 60.0, True)
        self.ta, self.tb = float(self.series.start), float(self.series.end)
        self.way = f"JPL Horizons, object {spec['id']}: {spec['origin']}"
        self.names = (f"Horizons {spec['fromTdb']} TDB", f"{spec['toTdb']} TDB")

    def start_state(self):
        return np.r_[self.series.km[0], self.series.speed[0]]

    def at(self, t):
        return self.series.at(np.clip(np.atleast_1d(t), self.ta, self.tb))


class Tracked:
    """A stretch of a tracked path in a file for NASA's toolkit, from Earth's center: one part of the file's cover (between its gaps). The file counts its own
    seconds from UTC as its notes say ("fileEtMinusUtc": apollo15-1.bsp's begin at 1971 JUL 30 01:00:41.672 ET for 01:00 UTC, with the leap seconds of 1996); the
    app counts them by Delta T (app_et). A UTC time is looked up in the file at the file's count of it."""
    def __init__(self, spec, ta_file, tb_file):
        self.spec, self.body = spec, spec["naif"]
        utc = lambda e: sp.timout(e - spec["fileEtMinusUtc"], "YYYY-MM-DDTHR:MN:SC.### ::TDB")
        middle = (ta_file + tb_file) / 2
        self.shift = middle - app_et(utc(middle))       # the file's count minus the app's, for the same UTC
        self.ta, self.tb = ta_file - self.shift, tb_file - self.shift
        self.way = f"tracked: {spec['source']}"
        self.names = (f"tracked from {utc(ta_file)[:16].replace('T', ' ')} UTC", f"to {utc(tb_file)[:16].replace('T', ' ')} UTC")

    @staticmethod
    def of(m, craft):
        spec = craft["tracked"]
        path = os.path.join(base.CACHE, f"{m['mission']}-kernels", spec["file"])
        mg.load()
        sp.furnsh(path)
        cover = sp.spkcov(path, spec["naif"])
        windows = [sp.wnfetd(cover, k) for k in range(sp.wncard(cover))]
        out = [Tracked(spec, a + 0.01, b - 0.01) for a, b in windows]
        zero = mg.et(m["rangeZeroUtc"])
        for w in out:
            w.path = path
            for cut in spec.get("cutAt", []):
                # a burn the file's fit does not have (apollo15-1.bsp coasts on through the circularization): the file is used up to its ignition
                t = zero + mg.seconds_of(cut["get"])
                if w.ta < t < w.tb:
                    w.tb, w.names = t, (w.names[0], f"{cut['event']} ({cut['get']})")
        return out

    def state(self, t):
        try:
            own = sp.spkgeo(self.body, t + self.shift, "ECLIPJ2000", MOON)[0]
        except sp.stypes.SpiceyError:       # another tool's step cleared the toolkit's files
            mg.load()
            sp.furnsh(self.path)
            own = sp.spkgeo(self.body, t + self.shift, "ECLIPJ2000", MOON)[0]
        return own + moon_state(t)

    def at(self, t):
        return np.array([self.state(x)[:3] for x in np.atleast_1d(np.asarray(t, float))])


FAR_OUT_NMI, SHORT_S = 1_000, 60


def one_place(rows, states):
    """A burn far out, FAR_OUT_NMI and more above Earth or the Moon (the midcourse corrections, the separation maneuvers, Apollo 13's burn for home), and one of up to
    SHORT_S in orbit around the Moon (the changes of orbit, the rendezvous), is short, and the table has a place for its start and one for its end. They are rounded (0.01 degrees, or a minute of arc: 60 and 100 km
    near the Moon), and drawn as they are the craft went that far aside within the burn. Apollo 13's went 520 to 680 km aside at three burns: the latitude at the start is
    that of the ground below, geodetic, and 0.13 degrees over the one at the end, the craft's own. With the end's place the coasts before and after fit gravity within
    2 m/s, with the start's they are 4 to 12 m/s off (SS-035, inconsistency 124). So one place is used for both: the end's, carried back over the burn, or the
    start's, carried forward, where the row says so ("burnPlace"). Returns the states, and by the index of the first row how far apart the two were, km."""
    states, moved = list(states), {}
    for k, (ra, rb) in enumerate(zip(rows, rows[1:])):
        (ta, sa, ca), (tb, sb, cb) = states[k], states[k + 1]
        short = ra.get("body") == rb.get("body") == "Moon" and tb - ta <= SHORT_S
        if ra.get("next") != "powered" or not short and min(ra.get("alt_nmi", 0), rb.get("alt_nmi", 0)) < FAR_OUT_NMI:
            continue
        way = (sa[3:] + sb[3:]) / 2 * (tb - ta)
        moved[k] = float(np.linalg.norm(sb[:3] - way - sa[:3]))
        if ra.get("burnPlace") == "start":
            states[k + 1] = (tb, np.r_[sa[:3] + way, sb[3:]], cb)
        else:
            states[k] = (ta, np.r_[sb[:3] - way, sa[3:]], ca)
    return states, moved


def build_craft(m, craft, built, place):
    """The craft's path as parts that join end to end, with a gap between parts where it is docked with another craft."""
    rows = rows_of(m, craft["id"])
    states, moved = one_place(rows, [state_at(m, r, built) for r in rows])
    tracked = Tracked.of(m, craft) if craft.get("tracked") else []
    parts, pieces = [], []
    zero = mg.et(m["rangeZeroUtc"])
    if craft.get("liftsOffFrom"):
        site = craft["liftsOffFrom"]
        t0 = zero + mg.seconds_of(site["get"])
        pieces.append(GroundCurve(t0, MOON_GROUND.place(site["lat"], site["lon"], t0), states[0][0], states[0][1], rising=True, ground=MOON_GROUND))
        pieces[-1].names = ("Lift-off", rows[0]["event"])
        pieces[-1].way = "the lift-off: from its landing place, smooth and over the turning Moon"
    if craft.get("fromLaunch"):
        pad = m["launchPad"]
        t0 = zero + m.get("liftoffSeconds", 0.0)
        ground = on_ground(pad["lat"], pad["lon"], t0)
        pieces.append(GroundCurve(t0, ground, states[0][0], states[0][1], rising=True))
        pieces[-1].names = ("Lift-off", rows[0]["event"])
        pieces[-1].way = "the launch: from the pad, smooth and over the turning Earth"
    for k_row, ((ra, (ta, sa, _)), (rb, (tb, sb, _))) in enumerate(zip(zip(rows, states), zip(rows[1:], states[1:]))):
        names = (f"{ra['event']} ({ra['get']})", f"{rb['event']} ({rb['get']})")
        how = ra.get("next")
        how = how.get(craft["id"]) if isinstance(how, dict) else how      # a row shared by two craft may go on differently for each
        if how == "docked":
            print(f"  {names[0]:42} -> {names[1]:42} docked: no path of its own", flush=True)
            parts.append(pieces)
            pieces = []
            continue
        inside = [w for w in tracked if ta < w.ta and w.tb < tb]
        if inside and how != "powered":
            # the tracked stretches between these rows: coasts aimed at their ends, and each taken as it is
            ends = [(ta, sa, names[0])]
            for w in inside:
                ends.append((w.ta, w.state(w.ta), w.names[0]))
                ends.append((w.tb, w.state(w.tb), w.names[1]))
            ends.append((tb, sb, names[1]))
            for k in range(0, len(ends), 2):
                (t0, s0, n0), (t1, s1, n1) = ends[k], ends[k + 1]
                piece = Coast(t0, s0, t1, s1, (n0, n1))
                pieces.append(piece)
                print(f"  {n0:42} -> {n1:42} {piece.way}: start {piece.start_ms:.2f} m/s, end {piece.end_ms:.2f} m/s, halves apart {piece.meet_km:.1f} km", flush=True)
                if k // 2 < len(inside):
                    pieces.append(inside[k // 2])
                    print(f"  {inside[k // 2].names[0]:42} -> {inside[k // 2].names[1]:42} {inside[k // 2].way}", flush=True)
            continue
        piece = {"powered": Powered, "vented": Vented}.get(how, Coast)(ta, sa, tb, sb, names)
        if k_row in moved:
            which = "start" if ra.get("burnPlace") == "start" else "end"
            piece.way = f"a burn: smooth, both ends placed by the row at its {which} (the two rows' places are {moved[k_row]:.1f} km apart, less the way flown)"
        pieces.append(piece)
        print(f"  {names[0]:42} -> {names[1]:42} {piece.way}" + (f": start {piece.start_ms:.2f} m/s, end {piece.end_ms:.2f} m/s, halves apart {piece.meet_km:.1f} km"
                                                                   if isinstance(piece, Coast) else ""), flush=True)
    if craft.get("horizons"):
        tail = FromHorizons(place, f"{craft['id']}-horizons", craft["horizons"])
        names = (f"{rows[-1]['event']} ({rows[-1]['get']})", tail.names[0])
        join = Coast(states[-1][0], states[-1][1], tail.ta, tail.start_state(), names)
        print(f"  {names[0]:42} -> {names[1]:42} {join.way}: start {join.start_ms:.2f} m/s, end {join.end_ms:.2f} m/s, halves apart {join.meet_km:.1f} km", flush=True)
        pieces += [join, tail]
    if craft.get("landsAt"):
        site = craft["landsAt"]
        t1 = zero + mg.seconds_of(site["get"])
        piece = GroundCurve(states[-1][0], states[-1][1], t1, MOON_GROUND.place(site["lat"], site["lon"], t1), rising=False, ground=MOON_GROUND)
        piece.names, piece.way = (rows[-1]["event"], "Landing"), "the way down: smooth and over the turning Moon, to the landing place"
        pieces.append(piece)
    if craft.get("untilEntry"):
        # followed on under gravity until it meets Earth's air, 400,000 feet up (Apollo 13's lunar module, cast off before the entry)
        t0, s0 = states[-1][0], states[-1][1]
        t1 = t0
        while EARTH_GROUND.height_of(propagate(t0, s0, t1 + 60)[:3], t1 + 60) > ENTRY_KM:
            t1 += 60
        a, b = t1, t1 + 60
        while b - a > 0.1:
            c = (a + b) / 2
            a, b = (c, b) if EARTH_GROUND.height_of(propagate(t0, s0, c)[:3], c) > ENTRY_KM else (a, c)
        piece = Coast.__new__(Coast)
        piece.ta, piece.tb, piece.names, piece.near, piece.turns = t0, a, (rows[-1]["event"], "Entry"), False, 0.0
        piece.samples, piece.halves, piece.start_ms, piece.end_ms, piece.meet_km = Samples(*sampled(t0, s0, a)), None, float("nan"), float("nan"), 0.0
        piece.way = "followed on under gravity alone to Earth's air, 400,000 feet up"
        pieces.append(piece)
    if craft.get("toSplashdown"):
        pieces += way_down(m, states[-1][0], states[-1][1], rows[-1]["event"])
    parts.append(pieces)
    return rows, states, [p for p in parts if p]


# ---- the commands

def place_of(m):
    place = sw.Place(m["mission"], m.get("maxBytes", 600_000))
    place.tool = f"build_apollo_paths.py {m['mission']}"
    return place


def build(key):
    m = load_mission(key)
    place = place_of(m)
    tracks, reference, report, built = [], [], [], {}
    for craft in m["craft"]:
        print(f"{craft['name']} ({craft['naif']}):", flush=True)
        rows, states, parts = build_craft(m, craft, built, place)
        fitted = []
        for pieces in parts:
            flown = Flown(m["report"], pieces)
            start, end = pieces[0].ta, pieces[-1].tb
            moon_samples = type("FromMoon", (), {"at": lambda self, t, flown=flown: flown.at(t, MOON)})()
            windows = [(MOON, a, b) for a, b in moon_paths.near_the_moon(moon_samples, start, end)] + [(EARTH, start, end)]
            labels = [(start, flown, CALCULATED, m["report"])]
            for p in pieces:
                if isinstance(p, Tracked):
                    labels += [(p.ta, flown, TRACKED, p.spec["source"]), (p.tb, flown, CALCULATED, m["report"])]
            labels = [x for x in labels if x[0] < end - 1]
            stretches = sw.stretches(place, craft["naif"], labels, windows, end)
            fitted += inner.fitted(stretches)
        built[craft["id"]] = Flown(m["report"], [p for pieces in parts for p in pieces])
        tracks.append((craft["naif"], fitted))
        for r, (t, s, center) in zip(rows, states):
            center = MOON if r.get("body") == "Moon" else EARTH      # a made-up row is kept from its own body, as the printed ones
            p = from_earth(s, t, center)[:3]
            reference.append(dict(id=craft["naif"], event=r["event"], get=r["get"], center=center, jdTdb=base.jd_of(t),
                                  xKm=float(p[0]), yKm=float(p[1]), zKm=float(p[2])))
        for key, piece, t in (("liftsOffFrom", parts[0][0], parts[0][0].ta), ("landsAt", parts[-1][-1], parts[-1][-1].tb)):
            if craft.get(key):
                p = from_earth(np.r_[piece.at(np.array([t]))[0], 0, 0, 0], t, MOON)[:3]
                reference.append(dict(id=craft["naif"], event="Lift-off" if key == "liftsOffFrom" else "Landing", get=craft[key]["get"], center=MOON, jdTdb=base.jd_of(t),
                                      xKm=float(p[0]), yKm=float(p[1]), zKm=float(p[2]), latitude=craft[key]["lat"], longitude=craft[key]["lon"]))
        if craft.get("toSplashdown"):
            t = parts[-1][-1].tb
            p = parts[-1][-1].at(np.array([t]))[0]
            reference.append(dict(id=craft["naif"], event="Splashdown", get=m["splashdown"]["get"], center=EARTH, jdTdb=base.jd_of(t),
                                  xKm=float(p[0]), yKm=float(p[1]), zKm=float(p[2]), latitude=m["splashdown"]["lat"], longitude=m["splashdown"]["lon"]))
        report.append((craft, [p for pieces in parts for p in pieces]))
    unused = []
    for r in m["rows"]:
        if r.get("use", True) or "lat" not in r:
            continue
        t, s, _ = row_state(m, r)
        for cid in crew_of(r):
            flown = built[cid]
            if flown.pieces[0].ta <= t <= flown.pieces[-1].tb:
                unused.append((r, cid, float(np.linalg.norm(flown.from_earth(np.array([t]))[0] - s[:3]))))
    for r, cid, km in unused:
        print(f"  not used: {r['event']} ({r['get']}), {cid}: the path passes {km:,.1f} km from its place", flush=True)
    sw.write(place, tracks)
    write_credits(m, place, report, unused)
    write_reference(m, place, reference, report)


def write_credits(m, place, report, unused=()):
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
             *([f"**All of it is calculated (dashed),** but {', '.join(c['name'] for c in m['craft'] if c.get('tracked'))} where it was tracked (solid): "
                f"{'; '.join(c['tracked']['source'] for c in m['craft'] if c.get('tracked'))}. There the tracked path is taken as it is, and the coasts on either side are aimed",
                "at its ends, through both places, so that they join it exactly. Elsewhere, between two rows of the report's table \"Trajectory Parameters\" a coast follows"]
              if any(c.get("tracked") for c in m["craft"]) else
               ["**All of it is calculated (dashed):** no tracked path of it was published. Between two rows of the report's table \"Trajectory Parameters\" a coast follows"]),
             "gravity (Earth, the Moon as GRAIL measured it, and the Sun) through both rows' places, its start speed changed by at most "
             f"{LIMIT_MS:.0f} m/s; or, where that does not work, it is drawn as two halves, one followed on from each row, eased together around where they come closest, which must",
             f"be within {LIMIT_MOON_KM:.0f} km near the Moon and {LIMIT_WAY_KM:.0f} km on the way (the limits the owner approved on 2026-12-21). A burn is a smooth curve from its first row to its last.",
             "\"Halves apart\" below is the largest distance between the two halves where they are eased together, where the halves were used, and otherwise the distance between them halfway, for comparison.", "",
             f"It is stored from Earth's center, and from the Moon's within {MOON_KM:,} km of it.", "",
             "## The rows", "", "Each as printed; the page, and how it was read.", "",
             "| Craft | Event | Ref. body | Time from launch | Latitude | Longitude | Height, n mi | Speed, ft/s | Path angle | Heading | Page | Read | Used |",
             "|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
    names = {c["id"]: c["name"] for c in m["craft"]}
    for r in m["rows"]:
        used = "yes" if r.get("use", True) else f"no: {r['why']}"
        if "lat" not in r:      # a moment with no printed row: its source says how its place was found
            lines.append(f"| {', '.join(names[c] for c in crew_of(r))} | {r['event']} | {r['body']} | {r['get']} | | | | | | | {r['page']} | {r['read']} | {used} |")
            continue
        lines.append(f"| {', '.join(names[c] for c in crew_of(r))} | {r['event']} | {r['body']} | {r['get']} | {r['lat']} | {r['lon']} | {r['alt_nmi']:,} | {r['v_fps']:,} | {r['fpa']} | {r['hdg']} | "
                     f"{r['page']} | {r['read']} | {used} |")
    guided = [r for r in m["rows"] if "guidance" in r]
    if guided:
        axes = m["guidanceAxes"]
        lines += ["", f"The rows along the rocket's guidance axes (PACSS-13), from Earth's center: x up at the launch pad, z level toward {axes['azimuth']} degrees east of north, y = z cross x, held "
                      f"still in space from {axes['referenceRelease']} s ({axes['source']}). Places in m, speeds in m/s:", "",
                  "| Event | x | y | z | Speed x | Speed y | Speed z |", "|---|---|---|---|---|---|---|"]
        lines += [f"| {r['event']} ({r['get']}) | " + " | ".join(f"{v:,}" for v in (*r["guidance"]["m"], *r["guidance"]["ms"])) + " |" for r in guided]
    lines += ["", "## How each part was made", "", "| Craft | From | To | How | Start speed changed | Arrival off the printed speed | Halves apart |", "|---|---|---|---|---|---|---|"]
    for craft, pieces in report:
        for p in pieces:
            if isinstance(p, Coast):
                start = "" if isinstance(p, Vented) else f"{p.start_ms:.1f} m/s" if np.isfinite(p.start_ms) else "not tried (in orbit)" if p.turns > 1 else "does not converge"
                end = f"{p.end_ms:.1f} m/s" if np.isfinite(p.end_ms) else ""
                lines.append(f"| {craft['name']} | {p.names[0]} | {p.names[1]} | {p.way} | {start} | {end} | {p.meet_km:,.1f} km apart |")
            else:
                lines.append(f"| {craft['name']} | {p.names[0]} | {p.names[1]} | {p.way} | | | |")
    if "wayDown" in m:
        down = m["wayDown"]
        lines += ["", f"The way down from the entry interface is calculated too (tools/missions/apollo_entry.py): gravity, the drag of the air (US Standard Atmosphere, 1976), and the lift with which the capsule steered. "
                      f"How it rolled was not printed, so that is found: it is over its splashdown place, 24,000 feet up, when the drogues open at {down['drogues']}, slowed by at most {down['mostG']} g, as printed. "
                      f"The main parachutes open at {down['mains']}, 11,000 feet up; there it sinks straight down. Its weight, {down['weightLb']:,} pounds, and its lift over drag, {down['liftOverDrag']}, are as "
                      f"printed. Sources: {down['source']}."]
    if unused:
        lines += ["", "Rows not used, and how far the path passes from them:", ""]
        lines += [f"- {r['event']} ({r['get']}), {names[cid]}: {km:,.1f} km" for r, cid, km in unused]
    lines += ["", *m.get("notes", [])]
    with open(place.credits, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)
    print(f"wrote {place.credits}")


def write_reference(m, place, rows, report):
    coasts = [dict(craft=c["naif"], start=p.names[0], end=p.names[1], way=p.way, startMs=round(p.start_ms, 3) if np.isfinite(p.start_ms) else None,
                   endMs=round(p.end_ms, 3) if np.isfinite(p.end_ms) else None, meetKm=round(p.meet_km, 3), nearMoon=bool(p.near))
              for c, pieces in report for p in pieces if isinstance(p, Coast)]
    # places of a tracked file, every two hours, from the Moon's center: the test compares the written path with the file itself
    tracked = [dict(craft=c["naif"], jdTdb=base.jd_of(t), **dict(zip(("xKm", "yKm", "zKm"), map(float, from_earth(p.state(t), t, MOON)[:3]))))
               for c, pieces in report for p in pieces if isinstance(p, Tracked) for t in np.arange(p.ta + 60, p.tb - 60, 7200.0)]
    doc = dict(source=f"written by tools/missions/{place.tool} build; the places of the report's rows, geometric, J2000 ecliptic, km, TDB, from the row's own center",
               limits=dict(startMs=LIMIT_MS, moonKm=LIMIT_MOON_KM, wayKm=LIMIT_WAY_KM), rows=rows, coasts=coasts, tracked=tracked)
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
