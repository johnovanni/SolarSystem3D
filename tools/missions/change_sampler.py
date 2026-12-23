"""Chang'e 5 and 6 for build_change_paths: an orbiter with a return capsule, a lander, and an ascent stage that brings the samples back to it.

Worked out from the end of each part, as build_change_paths says, with these steps more:

  1. The orbit's plane is the one that passes over the landing place both at the landing and, two days later, at the lift-off: the Moon turns under it in between.
  2. The landing and the published orbits before it, followed back, give the lander's way to the orbiter; and that orbit, followed back, the burns that caught the craft at the Moon.
  3. The ascent stage goes up in that plane, and through its published orbits. Where the orbiter was when it was given over to its own guidance (50 km behind and 10 km under)
     fixes what its phasing burns did.
  4. The way home: the one coast that leaves the Moon at the published time and meets the air at the published time, angle and tilt. The landing place is not fed in.
"""
import numpy as np
import spiceypy as sp
import build_apollo_paths as ap
import build_change_paths as b
import moon_gravity as mg
import moon_orbits as mo
from build_apollo_paths import EARTH, MOON, MOON_GROUND, GroundCurve, hermite, moon_state
from build_change_paths import EARTH_GROUND, Coast, MOON_BALL, at_moon, fly_orbit, from_earth, moon_up, newton, orbit, orbits, place_miss, said, speed_for, to_earth, unit, way, way_near_earth, with_speed

DEGREE = 30     # of the Moon's field, for orbits 200 km up


def coast(t0, state, t1, names, way_, degree=DEGREE):
    return Coast(*fly_orbit(t0, state, t1, degree), names, way_)


def end(t0, state, t1, degree=DEGREE):
    """The state at t1 of a craft near the Moon, from Earth's center."""
    return to_earth(orbits(t0, [state], t1, degree)[1][-1, 0], t1, MOON)


def normal_of(state, t):
    own = from_earth(state, t, MOON)
    return unit(np.cross(own[:3], own[3:]))


def angle_round(a, c, normal):
    """From direction a to direction c round an orbit with this normal, degrees, -180 to 180."""
    flat = lambda v: unit(v - (v @ normal) * normal)
    a, c = flat(a), flat(c)
    return float(np.degrees(np.arctan2(np.cross(a, c) @ normal, a @ c)))


def turned(v, axis, degrees):
    w = np.radians(degrees)
    return v * np.cos(w) + np.cross(axis, v) * np.sin(w) + axis * (axis @ v) * (1 - np.cos(w))


def in_orbit(t, up, normal, height, low, high, climbing):
    """The state over a direction, at a height of the orbit low x high (km above the ball) in a plane; level where the height is outside the orbit's."""
    gm, r = mg.field()[0], MOON_BALL + height
    rp, ra = MOON_BALL + low, MOON_BALL + high
    a = (rp + ra) / 2
    speed, h = np.sqrt(gm * (2 / r - 1 / a)), np.sqrt(gm * 2 * rp * ra / (rp + ra))
    along = min(speed, h / r)
    climb = np.sqrt(max(0.0, speed ** 2 - along ** 2)) * (1 if climbing else -1)
    up = unit(up - (up @ normal) * normal)
    return to_earth(np.r_[r * up, along * np.cross(normal, up) + climb * up], t, MOON)


class Blend:
    """A long burn: the coast before it, followed on through it, and added to it a cubic that takes it to the place and speed of the coast after it: nearly a steady push. (To ease
    the one coast into the other instead pushed the craft the wrong way at first and too far at the end, by up to 80 m/s: SS-037.)"""
    def __init__(self, before, after, names, way_):
        self.before, self.after, self.ta, self.tb, self.names, self.way = before, after, before.ta, before.tb, names, way_

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        apart = lambda x: (self.after.at(np.array([x])) - self.before.at(np.array([x])))[0]
        nothing, end = np.zeros(3), apart(self.tb)
        return self.before.at(t) + hermite(t, self.ta, nothing, nothing, self.tb, end, end - apart(self.tb - 1.0))


def plane(m):
    """The orbit's plane at the landing: over the landing place then and at the lift-off, at the published height. Returns its normal and its tilt to the Moon's equator."""
    land = m["landing"]
    t0, t1 = mg.et(land["utc"]), mg.et(m["liftOff"]["utc"])
    up, later = moon_up(land["lat"], land["lon"], t0), moon_up(land["lat"], land["lon"], t1)
    pole = MOON_GROUND.fixed_to_inertial(t0)[:, 2]
    east = unit(np.cross(pole, up))
    north = np.cross(up, east)
    r = MOON_BALL + m["parking"]["heightKm"]

    def misses(xs):
        states = []
        for x in xs:
            along = east * np.cos(x[0]) + north * np.sin(x[0])
            states.append(to_earth(np.r_[r * up, np.sqrt(mg.field()[0] / r) * along], t0, MOON))
        ends = orbits(t0, states, t1, DEGREE)[1][-1]
        out = []
        for x, s, own in zip(xs, states, ends):
            off = float(np.arcsin(unit(np.cross(own[:3], own[3:])) @ later))
            out.append((np.array([off]), f"heading {90 - np.degrees(x[0]):.3f} deg at the landing: tilt {orbit(s, t0)['tilt']:.3f}, {np.degrees(off):+.3f} deg from the place at the lift-off"))
            self_[tuple(x)] = (unit(np.cross(up, east * np.cos(x[0]) + north * np.sin(x[0]))), own)
        return out
    self_ = {}
    x = newton(misses, [np.radians(90 - m["headingGuess"])], [1e-3], [0.1], [1e-6], "plane")
    normal, own = self_[tuple(x)]
    n1, up1 = unit(np.cross(own[:3], own[3:])), later
    pole1 = MOON_GROUND.fixed_to_inertial(t1)[:, 2]
    e1 = unit(np.cross(pole1, up1))
    along = np.cross(n1, up1)
    heading = float(np.degrees(np.arctan2(along @ e1, along @ np.cross(up1, e1)))) % 360
    tilt = float(np.degrees(np.arccos(normal @ pole)))
    j2000 = float(np.degrees(np.arccos((mg.to_equator() @ n1)[2])))
    print(f"  the plane over the site at both times: tilt {tilt:.2f} deg to the Moon's equator, {j2000:.2f} to Earth's (J2000); heading at the lift-off {heading:.2f} deg", flush=True)
    return normal, dict(tilt=tilt, j2000=j2000, heading=heading)


# ---- pieces

def piece(t, state, ta, tb, names, way_, degree=DEGREE):
    """The coast through a state at t, from ta to tb: t may be before, between or after them."""
    if ta <= t <= tb:
        parts = [fly_orbit(t, state, ta, degree) if t - ta > 1e-6 else None, fly_orbit(t, state, tb, degree) if tb - t > 1e-6 else None]
        times = np.concatenate([parts[0][0][::-1][:-1] if parts[0] else [], [t], parts[1][0][1:] if parts[1] else []])
        states = np.concatenate([p for p in (parts[0][1][::-1][:-1] if parts[0] else None, [state], parts[1][1][1:] if parts[1] else None) if p is not None])
        return Coast(times, states, names, way_)
    near, far = (ta, tb) if t < ta else (tb, ta)
    return Coast(*fly_orbit(near, end(t, state, near, degree), far, degree), names, way_)


class Beside:
    """The orbiter coming up to the ascent stage: that craft's own place, and the way from it to the orbiter (along the orbit, up, across; km), smooth between published distances."""
    def __init__(self, target, knots, names, way_):
        self.target, self.knots, self.ta, self.tb, self.names, self.way = target, knots, knots[0][0], knots[-1][0], names, way_

    def at(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        out = self.target.at(t)
        for j, x in enumerate(t):
            k = min(max(int(np.searchsorted([q[0] for q in self.knots], x)) - 1, 0), len(self.knots) - 2)
            (ta, pa, va), (tb, pb, vb) = self.knots[k], self.knots[k + 1]
            out[j] += axes(self.target, x).T @ hermite(x, ta, np.array(pa), np.array(va), tb, np.array(pb), np.array(vb))[0]
        return out


def axes(coast_, t):
    """Along the orbit, up, and across, of a craft on a coast (rows), J2000 ecliptic."""
    a = min(max(t, coast_.ta + 5), coast_.tb - 5)
    p, q = (coast_.at(np.array([x]))[0] - moon_state(x)[:3] for x in (a - 5, a + 5))
    up = unit(coast_.at(np.array([t]))[0] - moon_state(t)[:3])
    across = unit(np.cross(p, q))
    return np.array([np.cross(across, up), up, across])


def slopes(x, y):
    """The slopes of a smooth curve through the knots that never overshoots them (Fritsch and Carlson's rule)."""
    x, y = np.asarray(x, float), np.asarray(y, float)
    d = np.diff(y) / np.diff(x)
    s = np.r_[d[0], [0 if a * c <= 0 else 2 * a * c / (a + c) for a, c in zip(d, d[1:])], d[-1]]
    return s


class SkipEntry:
    """The capsule's way through the air: dips, comes out, falls in again, and hangs from its parachute, over the turning Earth, along the great circle to the landing place.
    'profile': (seconds from the entry, height in km, speed over the ground in km/s), from the figure and numbers published."""
    def __init__(self, ta, state, tb, lat, lon, profile):
        self.ta, self.tb = ta, tb
        g = EARTH_GROUND
        turn = g.fixed_to_inertial(ta).T
        p = turn @ state[:3]
        v = turn @ state[3:] - np.cross([0, 0, g.spin], p)
        self.ua, self.ub = unit(p), unit(sp.georec(np.radians(lon), np.radians(lat), 0.0, g.radius, g.flattening))
        self.axis = unit(np.cross(self.ua, self.ub))
        self.angle = float(np.arccos(self.ua @ self.ub))
        flat = v - (v @ self.ua) * self.ua
        along = np.cross(self.axis, self.ua)
        self.aside = float(np.arctan2(flat @ self.axis, flat @ along))      # the heading's angle from the great circle at the entry
        x = np.array([q[0] for q in profile] + [tb - ta])
        self.x, self.h = x, np.array([q[1] for q in profile] + [0.0])
        self.h[0] = g.height_of(state[:3], ta)
        self.sh = slopes(x, self.h)
        self.sh[0] = v @ self.ua
        speed = np.array([q[2] for q in profile] + [0.0])
        speed[0] = np.linalg.norm(flat)
        rate = speed / (mg.EARTH_KM + self.h)
        # the angle gone at each knot, and a factor (none at the entry) that has it end at the landing place
        gone = lambda k: np.r_[0, np.cumsum(np.diff(x) * ((rate * k)[:-1] + (rate * k)[1:]) / 2)]
        full = lambda f: np.r_[1.0, np.full(len(x) - 1, f)]
        lo, hi = 0.2, 3.0
        for _ in range(60):
            f = (lo + hi) / 2
            lo, hi = (f, hi) if gone(full(f))[-1] < self.angle else (lo, f)
        self.factor, self.g, self.sg = f, gone(full(f)), rate * full(f)
        self.names, self.way = ("Into the air", "Landing"), "through the air: smooth between the published heights, over the turning Earth, to the landing place"
        self.rangeKm = self.angle * mg.EARTH_KM

    def at(self, t):
        out = np.empty((len(np.atleast_1d(t)), 3))
        g = EARTH_GROUND
        for j, tj in enumerate(np.atleast_1d(np.asarray(t, float))):
            s = min(max(tj - self.ta, 0.0), self.tb - self.ta)
            k = min(max(int(np.searchsorted(self.x, s)) - 1, 0), len(self.x) - 2)
            cubic = lambda y, m: float(hermite(s, self.x[k], np.array([y[k]]), np.array([m[k]]), self.x[k + 1], np.array([y[k + 1]]), np.array([m[k + 1]]))[0, 0])
            w, h = cubic(self.g, self.sg), cubic(self.h, self.sh)
            u = w / self.angle
            side = np.tan(self.aside) * self.angle * u * (1 - u) ** 2
            d = turned(self.ua, self.axis, np.degrees(w)) * np.cos(side) + self.axis * np.sin(side)
            lon, lat, _ = sp.recgeo(d * g.radius, g.radius, g.flattening)
            out[j] = g.fixed_to_inertial(tj) @ sp.georec(lon, lat, h, g.radius, g.flattening)
        return out


# ---- solving

def ellipse_back(t1, up, normal, height, t0, turns):
    """The long orbit whose lowest point is over a direction at t1 at a height, and again at t0, so many turns before (or after): its state at t1, just at the lowest point."""
    gm, r = mg.field()[0], MOON_BALL + height
    a = np.cbrt(gm * (abs(t1 - t0) / turns / (2 * np.pi)) ** 2)
    up = unit(up - (up @ normal) * normal)
    make = lambda v: to_earth(np.r_[r * up, v * np.cross(normal, up)], t1, MOON)

    def misses(xs):
        out = []
        for x, own in zip(xs, orbits(t1, [make(x[0]) for x in xs], t0, DEGREE)[1][-1]):
            p, v = own[:3], own[3:]
            rr, a_ = np.linalg.norm(p), 1 / (2 / np.linalg.norm(p) - v @ v / gm)
            e = np.sqrt(max(0.0, 1 - np.linalg.norm(np.cross(p, v)) ** 2 / (gm * a_)))
            E = np.arctan2(p @ v / np.sqrt(gm * a_), 1 - rr / a_)
            M = float(E - e * np.sin(E))
            out.append((np.array([M]), f"{x[0]:.6f} km/s: {np.degrees(M):+.3f} deg from its lowest point then, which is {a_ * (1 - e) - MOON_BALL:.1f} km up"))
        return out
    v = newton(misses, [np.sqrt(gm * (2 / r - 1 / a))], [2e-6], [0.01], [1e-6], f"orbit of {abs(t1 - t0) / turns / 3600:.2f} h")[0]
    return make(v)


def place_3d(t0, state, t1, target):
    """For newton, x = (speed, climb, turn) in km/s at t0: how far the orbit followed to t1 is from a place there, round, up (over 100 km) and across."""
    want = from_earth(target, t1, MOON)
    up, n, r = unit(want[:3]), unit(np.cross(want[:3], want[3:])), np.linalg.norm(want[:3])

    def misses(xs):
        out = []
        for x, own in zip(xs, orbits(t0, [with_speed(state, t0, *x) for x in xs], t1, DEGREE)[1][-1]):
            d = unit(own[:3])
            angle, off = float(np.arctan2(np.cross(up, d) @ n, up @ d)), float(np.arcsin(d @ n))
            out.append((np.array([angle, (np.linalg.norm(own[:3]) - r) / 100, off]),
                        f"{1000 * x[0]:.2f} m/s, climb {1000 * x[1]:+.2f}, turn {1000 * x[2]:+.2f}: {np.degrees(angle):+.3f} deg round, {np.linalg.norm(own[:3]) - r:+.2f} km up, {np.degrees(off):+.4f} deg across"))
        return out
    return misses


def earth_entry(state, t):
    """How a craft coming to Earth meets the air, from a state some hours before: (seconds until it is AIR_KM up, its angle there in degrees, below level negative, the tilt to J2000's equator)."""
    p, v, gm = state[:3], state[3:], mg.GM_EARTH
    after, low, tilt = b.earth_pass(state, t)
    a = 1 / (2 / np.linalg.norm(p) - v @ v / gm)
    rp, r = low + mg.EARTH_KM, mg.EARTH_KM + b.AIR_KM
    e = 1 - rp / a
    if rp >= r:
        return after, 0.0, tilt, low
    if a > 0:
        E = np.arccos((1 - r / a) / e)
        since = (E - e * np.sin(E)) * np.sqrt(a ** 3 / gm)
    else:
        H = np.arccosh((1 - r / a) / e)
        since = (e * np.sinh(H) - H) * np.sqrt(-a ** 3 / gm)
    speed, h = np.sqrt(gm * (2 / r - 1 / a)), np.sqrt(gm * a * (1 - e * e))
    return after - since, -float(np.degrees(np.arccos(min(1.0, h / (r * speed))))), tilt, low


def way_home_miss(t, normal, height, home):
    """For newton: how far a coast from the Moon misses the published entry. x as at_moon's. The lowest point it aims at is that of the published angle."""
    t1 = mg.et(home["entryUtc"]) - 10800

    def misses(xs):
        out = []
        for x, s in zip(xs, way(t, [at_moon(t, normal, height, x) for x in xs], t1)[1][-1]):
            after, angle, tilt, low = earth_entry(s, t1)
            gm, r = mg.GM_EARTH, mg.EARTH_KM + b.AIR_KM
            a = 1 / (2 / np.linalg.norm(s[:3]) - s[3:] @ s[3:] / gm)
            h = r * np.sqrt(gm * (2 / r - 1 / a)) * np.cos(np.radians(home["angle"]))
            want = h * h / gm / (1 + np.sqrt(max(0.0, 1 - h * h / (gm * a))))
            late = after - 10800
            out.append((np.array([(np.sqrt(max(low + mg.EARTH_KM, 1.0)) - np.sqrt(want)) / 80, np.radians(tilt - home["tilt"]), late / 36000]),
                        f"round {x[0]:.3f} deg, {x[1]:.5f} km/s, {x[2]:+.3f} deg out of plane: lowest {low:.0f} km, enters at {angle:.3f} deg, tilt {tilt:.3f}, {late / 60:+.2f} min"))
        return out
    return misses


# ---- the mission

# what a slow step does not depend on: the inputs of the steps after it
LATER = {"plane": ("liftOff", "docking", "ascentLeaves", "phasing", "home"), "coming": ("liftOff", "docking", "ascentLeaves", "phasing", "home"), "rising": ("home",)}


def keep(m, name, value):
    """Solutions of the slow steps, kept in the cache while the rest is worked on: each is made again when its inputs change."""
    import hashlib, json, os, pickle
    import build_paths as base
    file = os.path.join(base.CACHE, f"{m['mission']}-steps.pickle")
    words = ("figures", "sources", "notes", "intro", "orbits", "heights", "checks") + LATER.get(name, ())
    key = hashlib.sha256(json.dumps({k: v for k, v in m.items() if k not in words}, sort_keys=True).encode()).hexdigest()
    kept = pickle.load(open(file, "rb")) if os.path.exists(file) else {}
    keys = kept.setdefault("keys", {})
    if name not in kept or keys.get(name) != key:
        kept[name], keys[name] = value(), key
        pickle.dump(kept, open(file, "wb"))
    else:
        print(f"  ({name}: kept from the last run)", flush=True)
    return kept[name]


def middle(burn):
    return (mg.et(burn["startUtc"]) + mg.et(burn["endUtc"])) / 2


def coming(m, normal):
    """From the launch to the landing: the lander's states at its burns, the orbiter's until they part, and the arrival."""
    land, d, park = m["landing"], m["descent"], m["parking"]
    t_down, t_land, t_part = mg.et(d["utc"]), mg.et(land["utc"]), mg.et(m["separation"]["utc"])
    up = turned(moon_up(land["lat"], land["lon"], t_land), normal, -d["degreesBefore"])
    down = in_orbit(t_down, up, normal, d["heightKm"] + d["siteHeightKm"], d["heightKm"] + d["siteHeightKm"], park["heightKm"], True)
    last = orbit(down, t_down)
    t2 = t_down - (d["turnsBefore"]) * last["periodMin"] * 60
    t1 = t2 - m["lowering"]["hoursBetween"] * 3600
    low = end(t_down, down, t2)
    s2 = with_speed(low, t2, speed_for(low, t2, sum(m["lowering"]["firstOrbitKm"]) / 2))
    first = end(t2, s2, t1)
    print(f"  the lander: before the descent {said(last)}\n    after its second lowering burn, at {sp.et2utc(t2, 'ISOC', 0)}: {said(orbit(low, t2))}\n"
          f"    after its first, at {sp.et2utc(t1, 'ISOC', 0)}: {said(orbit(first, t1))}", flush=True)
    # the burns that caught it, from the last to the first
    burns = m["brakings"]
    tb = [middle(c) for c in burns]
    x = np.array([speed_for(first, t1, park["heightKm"]), 0.0])
    guess, height, leave = np.array(m["guess"], float), park["heightKm"], m["departure"]
    up_last = None
    for again in range(3):
        before = with_speed(first, t1, *x)
        there = end(t1, before, tb[-1])
        n = normal_of(there, tb[-1])
        if up_last is None:
            up_last = unit(from_earth(at_moon(tb[0], n, height, guess), tb[0], MOON)[:3])
        for _ in range(6):
            chain, up_k, n_k, h_k = [], up_last, n, height
            for k in range(len(tb) - 1, 0, -1):
                s = ellipse_back(tb[k], up_k, n_k, h_k, tb[k - 1], burns[k]["turnsBefore"])
                e = end(tb[k], s, tb[k - 1])
                own = from_earth(e, tb[k - 1], MOON)
                chain.insert(0, (s, e))
                up_k, n_k, h_k = unit(own[:3]), normal_of(e, tb[k - 1]), np.linalg.norm(own[:3]) - MOON_BALL
            guess = newton(b.way_out_miss(tb[0], n_k, h_k, mg.et(leave["utc"]), leave["lowKm"], leave["tilt"]), guess, (0.006, 1e-5, 0.006), (7, 0.02, 7), (2e-6, 2e-6, 2e-6), "way out")
            arrive = at_moon(tb[0], n_k, h_k, guess)
            off = angle_round(up_k, from_earth(arrive, tb[0], MOON)[:3], n_k)
            print(f"  the arrival is {off:+.4f} deg round from the first long orbit's lowest point, {h_k:.1f} km up", flush=True)
            up_last = turned(unit(up_last - (up_last @ n) * n), n, off)
            if abs(off) < 0.002:
                break
        flat = angle_round(from_earth(there, tb[-1], MOON)[:3], up_last, n)
        print(f"  the round orbit is {-flat:+.2f} deg from where the last braking was", flush=True)
        x = newton(place_miss(t1, first, tb[-1], up_last, height, DEGREE), x, (2e-5, 2e-4), (0.006, 0.02), (2e-5, 2e-4), "round orbit")
        if abs(flat) < 0.05 and again:
            break
    return dict(down=(t_down, down), low=(t2, low), first=(t1, s2, first), before=with_speed(first, t1, *x), part=(t_part, end(t1, with_speed(first, t1, *x), t_part)),
                chain=chain, arrive=arrive, guess=guess, tb=tb)


def rising(m, part, plane_at_lift):
    """From the lift-off to the docking: the ascent stage's orbits, and the orbiter's way to it."""
    land, up_, dock = m["landing"], m["liftOff"], m["docking"]
    t_lift, t_in = mg.et(up_["utc"]), mg.et(up_["inOrbitUtc"])
    n = plane_at_lift
    place = turned(moon_up(land["lat"], land["lon"], t_lift), n, up_["degreesAfter"])
    low, high = up_["orbitKm"]
    s = in_orbit(t_in, place, n, low, low, high, True)
    legs, t = [], t_in
    print(f"  the ascent stage: {said(orbit(s, t))}", flush=True)
    for burn in up_["burns"]:
        low, high = burn["orbitKm"]
        a, z = mg.et(burn["fromUtc"]), mg.et(burn["toUtc"])
        times, own = orbits(t, [s], z, DEGREE)
        r = np.linalg.norm(own[:, 0, :3], axis=1) - MOON_BALL
        inside = np.flatnonzero(times >= a)
        # where the new orbit can be entered with the least change of speed: at each moment of the hour, the new orbit in the same plane, rising or falling
        best = None
        for k in inside[::2]:
            here = to_earth(own[k, 0], times[k], MOON)
            for climbing in (True, False):
                new = in_orbit(times[k], unit(own[k, 0, :3]), unit(np.cross(own[k, 0, :3], own[k, 0, 3:])), r[k], low, high, climbing)
                got = orbit(new, times[k])
                miss = abs(got["lowKm"] - low) + abs(got["highKm"] - high)
                cost = 1000 * np.linalg.norm(new[3:] - here[3:]) + 5 * miss
                if best is None or cost < best[0]:
                    best = (cost, times[k], here, new, miss)
        cost, tk, here, new, miss = best
        legs.append((t, s, tk))
        print(f"    burn at {sp.et2utc(tk, 'ISOC', 0)}, {np.linalg.norm(new[3:] - here[3:]) * 1000:.1f} m/s: {said(orbit(new, tk))}", flush=True)
        t, s = tk, new
    t_hand, t_dock, t_go = mg.et(dock["handoverUtc"]), mg.et(dock["utc"]), mg.et(m["ascentLeaves"]["utc"])
    hand = end(t, s, t_hand)
    legs.append((t, s, t_dock))
    print(f"  given over to the orbiter's own guidance: {said(orbit(hand, t_hand))}", flush=True)
    # the orbiter: so far behind and under, on an orbit of the same shape
    own = from_earth(hand, t_hand, MOON)
    r = np.linalg.norm(own[:3])
    nn, ratio = unit(np.cross(own[:3], own[3:])), (r - dock["underKm"]) / r
    back = -np.degrees(dock["behindKm"] / r)
    orb = to_earth(np.r_[turned(own[:3], nn, back) * ratio, turned(own[3:], nn, back) / np.sqrt(ratio)], t_hand, MOON)
    ph = m["phasing"]
    t1, t4 = mg.et(ph["fromUtc"]), mg.et(ph["toUtc"])
    s4 = end(t_hand, orb, t4)
    t_part, s_part = part
    s1 = end(t_part, s_part, t1)
    print(f"  the orbiter before its phasing burns: {said(orbit(s1, t1))}; after them: {said(orbit(s4, t4))}, tilt to Earth's equator (J2000) "
          f"{np.degrees(np.arccos((mg.to_equator() @ normal_of(s4, t4))[2])):.2f}", flush=True)
    x = newton(place_3d(t1, s1, t4, s4), [np.linalg.norm(from_earth(s1, t1, MOON)[3:]) + ph.get("guessKmPerS", 0.0), 0.0, 0.0], (2e-5, 2e-4, 2e-4), (0.006, 0.02, 0.02), (2e-5, 2e-4, 2e-5), "phasing")
    s1b = with_speed(s1, t1, *x)
    print(f"  phasing orbit: {said(orbit(s1b, t1))}; burns of {1000 * np.linalg.norm(s1b[3:] - s1[3:]):.1f} and {1000 * np.linalg.norm(end(t1, s1b, t4)[3:] - s4[3:]):.1f} m/s", flush=True)
    docked = end(t, s, t_dock)
    return dict(lift=(t_lift, t_in), legs=legs, orb=(t_hand, orb), phasing=(t1, s1b, t4, s4), docked=(t_dock, docked), go=(t_go, end(t_dock, docked, t_go)))


def going(m, docked_at_go, first_guess=None):
    """From the ascent stage's leaving to the way home: the waiting orbit, the long orbit, and the coast to the published entry.

    The waiting orbit is solved in one thing only, its speed at the start: it must be under the place of the first burn for home at that time. Its height there is what the Moon's
    uneven gravity makes of it, and the long orbit starts at that height. Asking for 200 km exactly would need a burn that nobody published."""
    t_go, s_go = docked_at_go
    h = m["home"]
    b1, b2 = h["burns"]
    t1, t2 = middle(b1), middle(b2)
    speed = np.array([np.linalg.norm(from_earth(s_go, t_go, MOON)[3:])])
    guess = np.array(h["guess"] if first_guess is None else first_guess, float)
    there = end(t_go, s_go, t1)
    n2, low = normal_of(there, t1), h["lowKm"]
    for again in range(6):
        n1, height = normal_of(there, t1), np.linalg.norm(from_earth(there, t1, MOON)[:3]) - MOON_BALL
        for _ in range(4):
            guess = newton(way_home_miss(t2, n2, low, h), guess, (0.006, 1e-5, 0.006), (7, 0.02, 7), (2e-6, 2e-6, 2e-6), "way home")
            leave = at_moon(t2, n2, low, guess)
            long_ = ellipse_back(t2, unit(from_earth(leave, t2, MOON)[:3]), n2, low, t1, b2["turnsBefore"])
            start = end(t2, long_, t1)
            own = from_earth(start, t1, MOON)
            off, up_ = n1 - normal_of(start, t1), height - (np.linalg.norm(own[:3]) - MOON_BALL)
            if np.degrees(np.linalg.norm(off)) < 0.002 and abs(up_) < 0.1:
                break
            n2, low = unit(n2 + off), low + up_
        flat = angle_round(from_earth(there, t1, MOON)[:3], own[:3], n1)
        print(f"  the waiting orbit is {flat:+.3f} deg short of where the first burn for home was, {height:.1f} km up; the long orbit: {said(orbit(long_, t2))}, at its start {said(orbit(start, t1))}", flush=True)
        if abs(flat) < 0.02 and np.degrees(np.linalg.norm(off)) < 0.01 and abs(up_) < 0.3:
            break
        both = place_miss(t_go, s_go, t1, unit(own[:3]), 0.0, DEGREE)
        speed = newton(lambda xs: [(r[:1], note) for r, note in both([np.array([x[0], 0.0]) for x in xs])], speed, [2e-6], [0.004], [2e-5], "waiting orbit")
        there = end(t_go, with_speed(s_go, t_go, speed[0], 0.0), t1)
    else:
        raise SystemExit("the waiting orbit and the way home do not meet: stop.")
    return dict(wait=(t_go, with_speed(s_go, t_go, speed[0], 0.0), t1), long=(t1, start, t2, long_), leave=(t2, leave), guess=guess)


def falling(m, go):
    """The empty ascent stage: let go, and brought down on the Moon at the published time. How fast it was let go decides where round its orbit the last burn finds it."""
    t_go, s_go = go
    f = m["ascentLeaves"]
    t_burn, t_hit = mg.et(f["lastBurnUtc"]), mg.et(f["impactUtc"])
    v0 = np.linalg.norm(from_earth(s_go, t_go, MOON)[3:])
    want = moon_up(f["lat"], f["lon"], t_hit)

    def path(x):
        s = with_speed(s_go, t_go, v0 + x[0])
        a = end(t_go, s, t_burn)
        down = with_speed(a, t_burn, np.linalg.norm(from_earth(a, t_burn, MOON)[3:]) + x[1], float(unit(from_earth(a, t_burn, MOON)[:3]) @ from_earth(a, t_burn, MOON)[3:]))
        return s, a, down, from_earth(end(t_burn, down, t_hit), t_hit, MOON)

    def misses(xs):
        out = []
        for x in xs:
            own = path(x)[3]
            n = unit(np.cross(own[:3], own[3:]))
            angle = -angle_round(own[:3], want, n)
            height = np.linalg.norm(own[:3]) - MOON_BALL
            out.append((np.array([np.radians(angle), height / 1000]), f"let go {1000 * x[0]:+.2f} m/s, last burn {1000 * x[1]:+.1f} m/s: {angle:+.2f} deg round from the place, {height:.2f} km up"))
        return out
    x = newton(misses, [0.0, -0.06], (2e-5, 1e-4), (0.006, 0.03), (2e-4, 1e-6), "impact")
    s, a, down, own = path(x)
    fixed = MOON_GROUND.fixed_to_inertial(t_hit).T @ unit(own[:3])
    lat, lon = float(np.degrees(np.arcsin(fixed[2]))), float(np.degrees(np.arctan2(fixed[1], fixed[0])))
    print(f"  the ascent stage strikes at {lat:.1f}, {lon:.1f}; let go {1000 * x[0]:+.2f} m/s", flush=True)
    return dict(free=(t_go, s, t_burn), down=(t_burn, down, t_hit), at=(lat, lon))


def air(m, leave):
    """The moment and state 120 km up, coming home; and when it passed the height at which the capsule was let go."""
    t2, s2 = leave
    h = m["home"]
    te = mg.et(h["entryUtc"])
    times, states = way(t2, [s2], te - 10800)
    times, states = mo.follow(te - 10800, states[-1], te + 60, 0, 5.0, EARTH)
    up = np.array([EARTH_GROUND.height_of(s[0, :3], t) for t, s in zip(times, states)])
    at = lambda km: float(np.interp(-km, -up, times))
    t = at(b.AIR_KM)
    k = int(np.argmin(np.abs(times - t)))
    state = mg.follow(times[k], states[k, 0], t, EARTH, 0.001) if abs(times[k] - t) > 1e-3 else states[k, 0]
    return t, state, at(h["capsuleKm"])


def sampler(m):
    """Chang'e 5 and 6: ({craft id: [pieces, ...]}, facts)."""
    ids = [c["id"] for c in m["craft"]]
    normal, facts0 = keep(m, "plane", lambda: plane(m))
    came = keep(m, "coming", lambda: coming(m, normal))
    t_land, t_lift = mg.et(m["landing"]["utc"]), mg.et(m["liftOff"]["utc"])
    r = MOON_BALL + m["parking"]["heightKm"]
    up = moon_up(m["landing"]["lat"], m["landing"]["lon"], t_land)
    over = end(t_land, to_earth(np.r_[r * up, np.sqrt(mg.field()[0] / r) * np.cross(normal, up)], t_land, MOON), t_lift)
    rose = keep(m, "rising", lambda: rising(m, came["part"], normal_of(over, t_lift)))
    fell = keep(m, "falling", lambda: falling(m, rose["go"])) if "impactUtc" in m["ascentLeaves"] else None   # Chang'e 6's end is not published
    home = keep(m, "going", lambda: going(m, rose["go"]))
    t_air, s_air, t_capsule = air(m, home["leave"])
    gravity = "followed under gravity alone"

    # ---- the main craft: the orbiter with the capsule
    main, burns, tb, chain = [], m["brakings"], came["tb"], came["chain"]
    spans = [(mg.et(c["startUtc"]), mg.et(c["endUtc"])) for c in burns]
    whole = way_near_earth(tb[0], came["arrive"], mg.et(m["departure"]["utc"]))
    out = Coast(*b.cut(whole, way(tb[0], [came["arrive"]], spans[0][0])), ("On the way to the Moon", "The braking begins"), "solved: under gravity alone from the published departure to the published arrival")
    launch, off = b.launch_curve(m, out)
    main += [launch, out]
    t_first, s_first = came["first"][0], came["before"]
    t_part, s_part = came["part"]
    after_ = [(tb[k + 1], chain[k][0]) for k in range(len(chain))] + [(t_first, s_first)]   # the orbit after each braking, by a state on it
    before_ = [(tb[0], came["arrive"])] + after_[:-1]
    stops = [s[0] for s in spans[1:]] + [t_part]
    for k, (ta, tz) in enumerate(spans):
        last = k == len(spans) - 1
        name = "In the round orbit" if last else ("In the long orbit" if k == 0 else "In a shorter orbit")
        nth = "" if k == 0 else (" the second time" if k == 1 else " the third time")
        main.append(Blend(piece(*before_[k], ta, tz, ("", ""), ""), piece(*after_[k], ta, tz, ("", ""), ""), ("The braking begins" + nth, name), "the braking: smooth from the coast before it to the coast after it"))
        main.append(piece(*after_[k], tz, stops[k], (name, "The lander separates" if last else "The braking begins" + (" the second time" if k == 0 else " the third time")),
                          gravity + (", back from the lander's first lowering burn; its speed there solved" if last else "; its size solved from the two brakings' times")))
    t1, s1b, t4, s4 = rose["phasing"]
    t_hand, orb = rose["orb"]
    t_dock, s_dock = rose["docked"]
    t_go, s_go = rose["go"]
    main += [piece(t_part, s_part, t_part, t1, ("The lander separates", "The first phasing burn"), gravity),
             piece(t1, s1b, t1, t4, ("The first phasing burn", "The last phasing burn"), m["phasing"].get("why", "one coast for the four published phasing burns, whose sizes are not published: solved so that the orbiter is where it must be at the meeting")),
             piece(t4, s4, t4, t_hand, ("The last phasing burn", "The approach begins"), gravity + ", back from the approach")]
    t, s, z = rose["legs"][-1]
    target = piece(t, s, t, t_dock, ("The fourth burn", "Docking"), gravity)
    near = Coast(*fly_orbit(t_hand, orb, t_hand + 120, DEGREE), ("", ""), "")
    beside = lambda x: axes(target, x) @ (near.at(np.array([x]))[0] - target.at(np.array([x]))[0])
    p0, v0 = beside(t_hand), (beside(t_hand + 60) - beside(t_hand)) / 60
    knots = [(t_hand, p0, v0)] + [(mg.et(q["utc"]), np.array([-q["km"], 0.0, 0.0]), np.zeros(3)) for q in m["docking"]["holds"]] + [(t_dock, np.zeros(3), np.zeros(3))]
    main.append(Beside(target, knots, ("The approach begins", "Docking"), "beside the ascent stage: smooth between the published distances"))
    main.append(piece(t_dock, s_dock, t_dock, t_go, ("Docking", "The ascent stage leaves"), gravity))
    b1, b2 = [(mg.et(q["startUtc"]), mg.et(q["endUtc"])) for q in m["home"]["burns"]]
    t_1, start, t_2, long_ = home["long"]
    t_w, s_w, _ = home["wait"]
    main.append(piece(t_w, s_w, t_w, b1[0], ("The ascent stage leaves", "The first burn for home"), gravity + "; its speed solved so that it is where the burn for home must be"))
    main.append(Blend(piece(t_w, s_w, *b1, ("", ""), ""), piece(t_2, long_, *b1, ("", ""), ""), ("The first burn for home", "In a long orbit again"), "the burn: smooth from the coast before it to the coast after it"))
    main.append(piece(t_2, long_, b1[1], b2[0], ("In a long orbit again", "The second burn for home"), gravity + "; its size solved from the two burns' times"))
    s_leave = home["leave"][1]
    main.append(Blend(piece(t_2, long_, *b2, ("", ""), ""), piece(t_2, s_leave, *b2, ("", ""), ""), ("The second burn for home", "On the way home"), "the burn: smooth from the coast before it to the coast after it"))
    main.append(Coast(*b.cut(way_near_earth(t_2, s_leave, t_air), way(t_2, [s_leave], b2[1])), ("On the way home", "Into the air"), "solved: under gravity alone from the published departure to the published entry"))
    h = m["home"]
    skip = SkipEntry(t_air, s_air, mg.et(h["landing"]["utc"]), h["landing"]["lat"], h["landing"]["lon"], h["profile"])
    main.append(skip)

    # ---- the lander
    land = m["landing"]
    t_down, s_down = came["down"]
    t2, low = came["low"]
    tf, s2 = came["first"][0], came["first"][1]
    down = GroundCurve(t_down, s_down, t_land, MOON_GROUND.place(land["lat"], land["lon"], t_land), rising=False, ground=MOON_GROUND)
    down.names, down.way = ("The descent begins", "Landing"), "the way down: smooth and over the turning Moon, to the landing place"
    lander = [piece(tf, s_first, t_part, tf, ("The lander separates", "The first lowering burn"), gravity + ", back from the next burn"),
              piece(t2, s2, tf, t2, ("The first lowering burn", "The second lowering burn"), gravity + ", back from the next burn"),
              piece(t_down, s_down, t2, t_down, ("The second lowering burn", "The descent begins"), gravity + ", back from the descent's start"), down]

    # ---- the ascent stage
    t_in = rose["lift"][1]
    legs = rose["legs"]
    rise = GroundCurve(t_lift, MOON_GROUND.place(land["lat"], land["lon"], t_lift), t_in, legs[0][1], rising=True, ground=MOON_GROUND)
    rise.names, rise.way = ("Lift-off from the Moon", "In orbit"), "the lift-off: smooth and over the turning Moon, to the published orbit"
    word = ["In orbit", "The first burn", "The second burn", "The third burn", "The fourth burn", "Docking"]
    ascent = [rise] + [piece(t, s, t, z, (word[k], word[k + 1]), gravity) for k, (t, s, z) in enumerate(legs)]
    freed = []
    if fell:
        ta, sa, tz = fell["free"]
        td, sd, th = fell["down"]
        freed = [piece(ta, sa, ta, tz, ("The ascent stage leaves", "The last burn"), gravity + "; how fast it was let go is solved"),
                 piece(td, sd, td, th, ("The last burn", "Impact on the Moon"), gravity + "; the burn solved for the published time")]

    s0 = way(tb[0], [came["arrive"]], spans[0][0])[1][-1, 0]
    clock = lambda t: sp.et2utc(t, "ISOC", 0).replace("T", " ")
    want = m["checks"]
    j2 = float(np.degrees(np.arccos((mg.to_equator() @ normal_of(s4, t4))[2])))
    facts = [dict(what="The launch pad's distance from the plane of the way out", published="0 degrees", path=f"{abs(off):.1f} degrees", value=abs(off), source="where the pad is"),
             dict(what="How far out of the orbit's plane it came in", published="about 0 degrees", path=f"{abs(came['guess'][2]):.1f} degrees", value=abs(float(came["guess"][2])), source="reasoned", **want.get("outOfPlane", {})),
             dict(what="The height where the first braking began", unit="km", value=orbit(s0, spans[0][0])["heightKm"], **want["brakingKm"]) if "brakingKm" in want else None,
             dict(what="The orbit's tilt to the Moon's equator at the landing", unit="degrees", value=facts0["tilt"], **want["tilt"]) if "tilt" in want else None,
             dict(what="The orbiter's tilt to Earth's equator (J2000), after its phasing burns", unit="degrees", value=j2, **want["j2000"]) if "j2000" in want else None,
             dict(what="The ascent stage's heading at the lift-off", unit="degrees", value=facts0["heading"], **want["heading"]) if "heading" in want else None,
             dict(what="How far east or west of the published place the empty ascent stage strikes", unit="degrees", value=(fell["at"][1] - m["ascentLeaves"]["lon"] + 180) % 360 - 180, **want["impact"]) if "impact" in want else None,
             dict(what="How long before the entry it passed the height where the capsule was let go", unit="minutes", value=(t_air - t_capsule) / 60, **want["capsule"]) if "capsule" in want else None,
             dict(what="The way from the entry to the landing place, over the ground", unit="km", value=skip.rangeKm, **want["range"]) if "range" in want else None,
             dict(what="The landing place's distance to the side of where it was heading at the entry", unit="degrees", value=abs(np.degrees(skip.aside)), **want["aside"]) if "aside" in want else None]
    facts = [f for f in facts if f]
    for f in facts:
        f["value"] = round(float(f["value"]), 3)
        if "unit" in f:
            f["path"] = f"{f['value']:.4g} {f['unit']}"
        print(f"  CHECK {f['what']}: {f['path']}, published {f['published']}", flush=True)
    print(f"  the entry at {clock(t_air)}; the capsule let go at {clock(t_capsule)}; its speed through the air changed by a factor {skip.factor:.3f} to reach the place", flush=True)
    return {ids[0]: [main], ids[1]: [lander], ids[2]: [ascent] + ([freed] if freed else [])}, facts
