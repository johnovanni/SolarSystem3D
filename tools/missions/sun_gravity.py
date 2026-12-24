"""A spacecraft's path worked out between the planets, for the early missions whose paths were never archived: Mariner 4, the Vikings' cruise, the Veneras, Vega.

The craft falls under the pull of the Sun, Mercury to Saturn, Earth and the Moon, as points, with their places from JPL's DE440. The pressure of sunlight is left out.
It starts from an orbit that a report printed (orbit_state, table_state), or from dates and places alone (between). join finds the smallest changes of speed, on the known days of
the course corrections, that lead to a known place; entry finds the way in to a landing place. How well each does on known paths: measure_sun_method.py.

States are (km, km/s) from the Sun in the J2000 ecliptic, as the other tools have them; times are seconds past J2000 TDB.
"""
import os

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_paths as base

SUN, VENUS, EARTH, MOON, MARS = 10, 299, 399, 301, 4             # Mars's moons move its center by under a meter
DAY = 86400.0
GM = {SUN: 1.32712440041279419e11, 199: 22031.868551, VENUS: 324858.592, EARTH: 398600.435507, MOON: 4902.800118, MARS: 42828.375816, 5: 1.26712764100e8, 6: 3.79405848418e7}  # DE440, km3/s2
KERNELS = [os.path.join(cassini.KERNELS, cassini.LEAPS), os.path.join(cassini.KERNELS, cassini.SHAPES), os.path.join(base.CACHE, "mars-kernels", "de440s.bsp")]
ECLIPTIC = sp.pxform("J2000", "ECLIPJ2000", 0.0)                   # from the J2000 equator
VENUS_KM, VENUS_AIR_KM = 6051.8, 125.0
MARS_KM, MARS_J2, MARS_FLAT_WITHIN_KM = 3396.19, 1.95661e-3, 100_000        # its flattening turns the Viking orbits; as in build_mars_paths.py


def load():
    """Opens the toolkit's files that this needs. The other tools close them all when they open their own, so this looks each time."""
    have = {os.path.normcase(sp.kdata(k, "ALL")[0]) for k in range(sp.ktotal("ALL"))}
    for k in KERNELS:
        if os.path.normcase(k) not in have:
            sp.furnsh(k)
            cassini._loaded = "sun_gravity"          # so that the readers of other files know that theirs were closed


def et(utc):
    load()
    return sp.str2et(utc)


def date(t):
    load()
    return sp.et2utc(t, "ISOC", 0)


def body(b, t):
    """A planet, the Moon or the Sun: its state from the Sun."""
    return sp.spkgeo(b, t, "ECLIPJ2000", SUN)[0]


def pull(t, km):
    a = -GM[SUN] * km / np.linalg.norm(km) ** 3
    for b, gm in GM.items():
        if b != SUN:
            p = sp.spkgps(b, t, "ECLIPJ2000", SUN)[0]
            d = km - p
            a = a - gm * (d / np.linalg.norm(d) ** 3 + p / np.linalg.norm(p) ** 3)
            if b == MARS and np.linalg.norm(d) < MARS_FLAT_WITHIN_KM:
                far, north = np.linalg.norm(d), sp.pxform("IAU_MARS", "ECLIPJ2000", t)[:, 2]
                up = d @ north
                a = a - 1.5 * MARS_J2 * gm * MARS_KM ** 2 / far ** 5 * ((1 - 5 * (up / far) ** 2) * d + 2 * up * north)
    return a


# ---- following a craft: Dormand and Prince's steps of the fifth order, as long as the error allows

_C = [0, 1 / 5, 3 / 10, 4 / 5, 8 / 9, 1, 1]
_A = [np.array(r) for r in ([], [1 / 5], [3 / 40, 9 / 40], [44 / 45, -56 / 15, 32 / 9], [19372 / 6561, -25360 / 2187, 64448 / 6561, -212 / 729],
                            [9017 / 3168, -355 / 33, 46732 / 5247, 49 / 176, -5103 / 18656], [35 / 384, 0, 500 / 1113, 125 / 192, -2187 / 6784, 11 / 84])]
_E = np.array([71 / 57600, 0, -71 / 16695, 71 / 1920, -17253 / 339200, 22 / 525, -1 / 40])
_TOLERANCE = np.array([1e-4] * 3 + [1e-10] * 3)                    # km and km/s, for one step
LONGEST_STEP = DAY


class Path:
    """A craft followed from one time to another: places at any time between, on the curve of the fifth degree that has the place, speed and pull at both ends of a step."""
    file = "worked out by the tool"

    def __init__(self, t, states, rates):
        order = np.argsort(t)
        self.t, self.y, self.f = np.array(t)[order], np.array(states)[order], np.array(rates)[order]
        self.start, self.end = float(self.t[0]), float(self.t[-1])

    def states(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        if t.min() < self.start - 1.01 or t.max() > self.end + 1.01:
            raise SystemExit(f"The path runs from {date(self.start)} to {date(self.end)}, not to {date(t.min())} or {date(t.max())}")
        k = np.clip(np.searchsorted(self.t, t, side="right") - 1, 0, len(self.t) - 2)
        h = (self.t[k + 1] - self.t[k])[:, None]
        u = (t - self.t[k])[:, None] / h
        p0, p1, v0, v1 = self.y[k, :3], self.y[k + 1, :3], h * self.y[k, 3:], h * self.y[k + 1, 3:]
        a0, a1 = h * h * self.f[k, 3:], h * h * self.f[k + 1, 3:]
        c3, c4, c5 = (10 * (p1 - p0) - 6 * v0 - 4 * v1 - 1.5 * a0 + 0.5 * a1, -15 * (p1 - p0) + 8 * v0 + 7 * v1 + 1.5 * a0 - a1,
                      6 * (p1 - p0) - 3 * (v0 + v1) - 0.5 * (a0 - a1))
        km = p0 + u * (v0 + u * (a0 / 2 + u * (c3 + u * (c4 + u * c5))))
        return np.hstack([km, (v0 + u * (a0 + u * (3 * c3 + u * (4 * c4 + u * 5 * c5)))) / h])

    def at(self, t):
        return self.states(t)[:, :3]

    def state(self, t):
        return self.states([t])[0]


def fall(t0, state, t1, push=None):
    """Follows a craft from one time to another, forward or back. push(t): the acceleration of an engine, km/s2."""
    load()
    way = 1 if t1 > t0 else -1
    rate = lambda t, y: np.r_[y[3:], pull(t, y[:3]) + (push(t) if push else 0)]
    t, y, h = t0, np.array(state, float), 60.0
    times, states, rates = [t], [y], [rate(t, y)]
    while (t1 - t) * way > 1e-6:
        h = min(h, LONGEST_STEP, abs(t1 - t))
        k = [rates[-1]]
        for i in range(1, 7):
            k.append(rate(t + way * _C[i] * h, y + way * h * (_A[i] @ np.array(k))))
        error = float((np.abs(h * (_E @ np.array(k))) / _TOLERANCE).max())
        if error <= 1:
            t, y = t + way * h, y + way * h * (_A[6] @ np.array(k[:6]))
            times.append(t), states.append(y), rates.append(k[6])
        h *= min(5.0, max(0.2, 0.9 * (error + 1e-30) ** -0.2))
    return Path(times, states, rates)


def closest(path, b, start=None, end=None):
    """When a craft is nearest to a planet's center, and how far: (time, km)."""
    load()
    start, end = max(path.start, start or path.start), min(path.end, end or path.end)
    far = lambda t: float(np.linalg.norm(path.at([t])[0] - body(b, t)[:3]))
    times = np.linspace(start, end, 1500)
    k = int(np.argmin([far(t) for t in times]))
    low, high = times[max(k - 1, 0)], times[min(k + 1, len(times) - 1)]
    while high - low > 0.01:
        c, d = low + (high - low) / 3, high - (high - low) / 3
        low, high = (low, d) if far(c) < far(d) else (c, high)
    return low, far(low)


# ---- where a craft starts

def equator_of(t):
    """Rotation from Earth's mean equator and equinox of a date to the J2000 ecliptic (IAU 1976)."""
    c = t / DAY / 36525
    zeta, z, theta = (np.radians(p / 3600) for p in (2306.2181 * c + 0.30188 * c * c, 2306.2181 * c + 1.09468 * c * c, 2004.3109 * c - 0.42665 * c * c))
    to_date = np.array(sp.rotate(-z, 3)) @ np.array(sp.rotate(theta, 2)) @ np.array(sp.rotate(-zeta, 3))
    return ECLIPTIC @ to_date.T


def mars_equator(t):
    """Rotation from Mars's mean equator and equinox of a date, the 'MEQ' of the Viking reports, to the J2000 ecliptic. The first axis points where Mars's orbit rises
    through its equator. At the two separations it puts the reports' places within 26 km of the tracked orbits, 0.07 degrees."""
    load()
    north = sp.pxform("IAU_MARS", "ECLIPJ2000", t)[:, 2]
    s = body(MARS, t)
    first = np.cross(north, np.cross(s[:3], s[3:]))
    first /= np.linalg.norm(first)
    return np.array([first, np.cross(north, first), north]).T


VENUS_POLE_1970 = 273.0, 66.0            # right ascension and declination, Earth's equator of 1950: see venus_equator


def venus_equator(t):
    """Rotation from Venus's equator and equinox, as the Soviet paper on Venera 9 and 10 (NASA TM-75120) had them in 1975, to the J2000 ecliptic. The paper does not say which pole it used. This is the
    one in use from 1970 on. With it Venera 10's orbit holds the way it came in to 0.3 degrees, and its burn has the published size; with today's pole, 1.1 degrees away, it misses by 11."""
    load()
    ra, de = np.radians(VENUS_POLE_1970)
    north = sp.pxform("B1950", "ECLIPJ2000", 0) @ np.array([np.cos(de) * np.cos(ra), np.cos(de) * np.sin(ra), np.sin(de)])
    s = body(VENUS, t)
    first = np.cross(north, np.cross(s[:3], s[3:]))
    first /= np.linalg.norm(first)
    return np.array([first, np.cross(north, first), north]).T


FRAMES = {"equator 1950": lambda t: sp.pxform("B1950", "ECLIPJ2000", 0), "ecliptic 1950": lambda t: sp.pxform("ECLIPB1950", "ECLIPJ2000", 0),
          "equator of date": equator_of, "Mars": mars_equator, "Venus": venus_equator}


def orbit_state(center, rp, e, i, node, peri, t_peri, frame, t, seen=None):
    """From printed elements (km, degrees, a time) of an orbit around a center to the state from the Sun at a time. seen: the day of the frame, if it is not t."""
    load()
    m, s = FRAMES[frame](seen or t), sp.conics([rp, e, *np.radians([i, node, peri]), 0, t_peri, GM[center]], t)
    return np.r_[m @ s[:3], m @ s[3:]] + (body(center, t) if center != SUN else 0)


def table_state(t, radius, latitude, ascension, speed, angle, azimuth, frame="equator of date"):
    """From a row 'radius, latitude, right ascension, inertial speed, path angle, azimuth', all from Earth, to the state from the Sun."""
    load()
    la, ra, pa, az = np.radians([latitude, ascension, angle, azimuth])
    up = np.array([np.cos(la) * np.cos(ra), np.cos(la) * np.sin(ra), np.sin(la)])
    east = np.array([-np.sin(ra), np.cos(ra), 0])
    v = speed * (np.sin(pa) * up + np.cos(pa) * (np.cos(az) * np.cross(up, east) + np.sin(az) * east))
    m = FRAMES[frame](t)
    return np.r_[m @ (radius * up), m @ v] + body(EARTH, t)


def mariner4_past_mars(a=-2_209.2, e=6.9753, t=None):
    """Mariner 4's orbit past Mars, fitted to its tracking: TR 32-881, Table 4, 'Actual Mars-encounter orbit'. The report prints a = -22,092 km and e = 0.69753: the decimal points
    have slipped (docs/research/2026-12-23-early-planets-sources.md)."""
    when = et("1965-07-15T01:00:58.1")
    return orbit_state(MARS, 13_201 if e > 2 else -a * (e - 1), e, 58.186, 187.499, 289.321, when, "ecliptic 1950", t or when)


# ---- from place to place

def lambert(r1, r2, seconds, gm=GM[SUN]):
    """The speed at r1 of the ellipse around the Sun alone that reaches r2 after so many seconds, the way the planets go, in less than one turn."""
    a, b = np.linalg.norm(r1), np.linalg.norm(r2)
    angle = np.arccos(r1 @ r2 / a / b)
    if np.cross(r1, r2)[2] < 0:
        angle = 2 * np.pi - angle
    k = np.sin(angle) * np.sqrt(a * b / (1 - np.cos(angle)))
    low, high = -30.0, 4 * np.pi ** 2 - 1e-6
    for _ in range(200):
        z = (low + high) / 2
        r = np.sqrt(abs(z))
        c, s = ((1 - np.cos(r)) / z, (r - np.sin(r)) / r ** 3) if z > 1e-6 else ((np.cosh(r) - 1) / -z, (np.sinh(r) - r) / r ** 3) if z < -1e-6 else (1 / 2, 1 / 6)
        y = a + b + k * (z * s - 1) / np.sqrt(c)
        if y < 0 or ((y / c) ** 1.5 * s + k * np.sqrt(y)) / np.sqrt(gm) < seconds:
            low = z
        else:
            high = z
    return (r2 - (1 - y / a) * r1) / (k * np.sqrt(y / gm))


def between(center1, t1, center2, t2):
    """The ellipse from the center of one planet to the center of another, by their dates alone: the state at t1."""
    load()
    r1, r2 = body(center1, t1)[:3], body(center2, t2)[:3]
    return np.r_[r1, lambert(r1, r2, t2 - t1)]


class Chain:
    """Paths one after another."""
    file = Path.file

    def __init__(self, paths):
        self.paths, self.start, self.end = paths, paths[0].start, paths[-1].end

    def states(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        k = np.clip(np.searchsorted([p.start for p in self.paths], t, side="right") - 1, 0, None)
        out = np.empty((len(t), 6))
        for i in set(k):
            out[k == i] = self.paths[i].states(t[k == i])
        return out

    def at(self, t):
        return self.states(t)[:, :3]

    def state(self, t):
        return self.states([t])[0]


def join(t0, state, days, t1, km, within=0.01):
    """The smallest changes of speed (their squares together) at the times 'days' that lead the craft from a state to a place at t1. days may begin with t0.
    Returns the path and the changes, km/s."""
    def flown(burns):
        paths, t, y = [], t0, np.array(state, float)
        for day, burn, end in zip(days, burns, [*days[1:], t1]):
            if day > t:
                paths.append(fall(t, y, day))
                y = paths[-1].state(day)
            y = y + np.r_[np.zeros(3), burn]
            paths.append(fall(day, y, end))
            t, y = end, paths[-1].state(end)
        return paths, y[:3]
    burns = np.zeros((len(days), 3))
    for _ in range(12):
        paths, reached = flown(burns)
        miss = km - reached
        if np.linalg.norm(miss) < within:
            return Chain(paths), burns
        slopes, nudge = np.empty((3, burns.size)), 1e-6
        for i in range(burns.size):
            more = burns.copy()
            more.flat[i] += nudge
            slopes[:, i] = (flown(more)[1] - reached) / nudge
        # the smallest whole, not the smallest step: from the burns as they are, back to none and on to those that also cover the miss
        burns = (np.linalg.pinv(slopes) @ (miss + slopes @ burns.ravel())).reshape(burns.shape)
    raise SystemExit(f"No way found from {date(t0)} to {date(t1)}: {np.linalg.norm(miss):,.0f} km short")


def burn(t0, state0, t1, state1):
    """A long burn of an engine, from one state to another: the push changes evenly from its start to its end, as a craft that turns slowly and grows lighter makes it. There is
    just one such push that leads from the one state to the other. Returns (the path, the change of speed in km/s, the least and the greatest push in km/s2): how close the change comes
    to the published one tells how good the two states are."""
    long = t1 - t0
    flown = lambda x: fall(t0, state0, t1, lambda t: x[:3] + x[3:] * (2 * (t - t0) / long - 1))
    miss = lambda x: flown(x).state(t1) - state1
    x = np.zeros(6)
    x[:3] = -miss(x)[3:] / long
    for _ in range(20):
        m = miss(x)
        if np.linalg.norm(m[:3]) < 1e-3 and np.linalg.norm(m[3:]) < 1e-6:
            pushes = np.linalg.norm(x[:3] + np.outer(np.linspace(-1, 1, 2001), x[3:]), axis=1)
            return flown(x), float(pushes.mean() * long), float(pushes.min()), float(pushes.max())
        x = x - np.linalg.solve(np.array([(miss(x + h) - m) / 1e-7 for h in 1e-7 * np.eye(6)]).T, m)
    raise SystemExit(f"No burn found from {date(t0)} to {date(t1)}")


# ---- away from Earth

BAIKONUR = 46.0, 63.3                                              # latitude, east longitude


def departure(t, leaving, lifted, radius=6_578.0, tilt=51.5, pad=BAIKONUR):
    """The state from the Sun at the lowest point of the way out from an orbit around Earth, at time t, that ends with the speed 'leaving' (km/s, from Earth). Of the two orbits with this tilt that can
    lead there it is the one that passes over the launch pad at the time of the launch. Returns (state, how many degrees off the pad that orbit passes, and the other)."""
    load()
    size = float(np.linalg.norm(leaving))
    out, e = np.asarray(leaving) / size, 1 + radius * size * size / GM[EARTH]
    north = sp.pxform("IAU_EARTH", "ECLIPJ2000", t)[:, 2]
    side = np.cross(out, north)
    side /= np.linalg.norm(side)
    up = np.cross(side, out)
    c = np.clip(np.cos(np.radians(tilt)) / (north @ up), -1, 1)
    over = sp.pxform("IAU_EARTH", "ECLIPJ2000", lifted) @ sp.latrec(1, *np.radians(pad[::-1]))
    planes = sorted(((abs(float(np.degrees(np.arcsin(over @ h)))), tuple(h)) for h in (c * up + s * np.sqrt(1 - c * c) * side for s in (1, -1))))
    h, turn = np.array(planes[0][1]), np.arccos(-1 / e)
    low = np.cos(turn) * out - np.sin(turn) * np.cross(h, out)
    return np.r_[radius * low, np.sqrt(GM[EARTH] * (1 + e) / radius) * np.cross(h, low)] + body(EARTH, t), planes[0][0], planes[1][0]


# ---- the way in to a landing place

# Venus's air: height in km, density in kg/m3 (the Venus International Reference Atmosphere of 1985, rounded). Only the shape of the fall hangs on it, not where or when it ends.
VENUS_AIR = np.array([(0, 64.8), (5, 49.9), (10, 37.7), (15, 27.95), (20, 20.4), (25, 14.6), (30, 10.15), (35, 6.83), (40, 4.40), (45, 2.69), (50, 1.594), (55, 0.921), (60, 0.469), (65, 0.209), (70, 0.0839),
                      (75, 0.0325), (80, 0.0119), (85, 3.9e-3), (90, 1.15e-3), (95, 3.2e-4), (100, 7.9e-5), (110, 5e-6), (125, 1e-7)])


def venus_air(km):
    return np.exp(np.interp(km, VENUS_AIR[:, 0], np.log(VENUS_AIR[:, 1])))


def brake(speed, angle, load_kg, height=VENUS_AIR_KM, until=0.25):
    """A ball that meets the air of Venus: speed (km/s), degrees below level, kg for each square meter of its drag. Rows of (seconds, height in km, angle gone around Venus, speed), until it is slow,
    and the greatest braking in g."""
    def rate(y):
        r, _, down, along = y
        v = np.hypot(down, along)
        drag = 0.5 * venus_air(r - VENUS_KM) * v * v * 1000 / load_kg          # km/s2
        return np.array([down, along / r, along * along / r - GM[VENUS] / r ** 2 - drag * down / v, -down * along / r - drag * along / v])
    a, t, step, most = np.radians(angle), 0.0, 0.05, 0.0
    y = np.array([VENUS_KM + height, 0, -speed * np.sin(a), speed * np.cos(a)])
    rows = [(0.0, height, 0.0, speed)]
    while rows[-1][3] > until:
        k1 = rate(y)
        k2 = rate(y + step / 2 * k1)
        k3 = rate(y + step / 2 * k2)
        y = y + step / 6 * (k1 + 2 * k2 + 2 * k3 + rate(y + step * k3))
        t += step
        rows.append((t, y[0] - VENUS_KM, y[1], float(np.hypot(y[2], y[3]))))
        most = max(most, (rows[-2][3] - rows[-1][3]) / step / 9.80665e-3)
    return np.array(rows), most


def way_in(latitude, east, t, arriving, load_kg, height=VENUS_AIR_KM):
    """The entry into the air of Venus from which the craft, once slowed, is above its landing place: (speed, degrees below level, state from the center of Venus, the rows of brake, the greatest g)."""
    load()
    m = sp.pxform("IAU_VENUS", "ECLIPJ2000", t)
    site = m @ sp.latrec(1, *np.radians([east, latitude]))
    axis = np.cross(site, arriving) / np.linalg.norm(np.cross(site, arriving))
    back = 0.0
    for _ in range(40):
        over = site * np.cos(back) - np.cross(axis, site) * np.sin(back)
        _, lo, la = sp.reclat(m.T @ over)
        speed, angle, state = entry(VENUS, float(np.degrees(la)), float(np.degrees(lo)), t, arriving, VENUS_KM + height)
        rows, most = brake(speed, angle, load_kg, height)
        if abs(rows[-1, 2] - back) < 1e-9:
            return speed, angle, state, rows, most
        back = rows[-1, 2]
    raise SystemExit("No way in found")

def entry(planet, latitude, east, t, arriving, radius=VENUS_KM + VENUS_AIR_KM):
    """How a craft that comes from far off with the speed 'arriving' (km/s, from the planet) meets the top of the air straight above a landing place:
    (speed, degrees below level, state from the planet's center)."""
    load()
    up = sp.pxform({VENUS: "IAU_VENUS", MARS: "IAU_MARS"}[planet], "ECLIPJ2000", t) @ sp.latrec(1, *np.radians([east, latitude]))
    v = float(np.linalg.norm(arriving))
    back = -np.asarray(arriving) / v
    d = np.sqrt(GM[planet] / (radius * (1 + up @ back)) + v * v / 4)
    speed = -((d + v / 2) * back + (d - v / 2) * up)
    size = float(np.linalg.norm(speed))
    return size, float(np.degrees(np.arcsin(-(speed @ up) / size))), np.r_[radius * up, speed]
