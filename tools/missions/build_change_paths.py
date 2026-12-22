"""Chang'e 3, 4, 5 and 6: paths worked out from the times, places and orbit sizes that China's mission papers and space agency published.

    python tools/missions/build_change_paths.py change3 build     (about a minute)
    python tools/missions/build_change_paths.py change3 write     (the files again, from the answer that build kept in the cache)
    python tools/missions/build_change_paths.py change3 check

No tracked path of these missions was published. What was published is in tools/missions/change/<mission>.json, each figure with its source. The path is worked out from the end:

  1. The descent's start (place, height, speed) and the landing place, both at their published times, give the plane of the orbit round the Moon.
  2. From there the craft is followed back under gravity alone (moon_gravity: the Moon as GRAIL measured it, Earth and the Sun) to the burn that lowered the orbit, and on
     to the burn that caught it at the Moon. The speed before a burn is not published: it is the one that gives the published orbit, and has the craft where it must
     be when it was caught.
  3. The way out: the one coast that passes the Moon at the published height and time, and left Earth at the published time, height and tilt. Three figures of the arrival
     (where along the orbit, how fast, and how tilted) are solved for the three of the departure.
  4. The launch, the braking and the descent themselves are smooth curves between those.

All of it is Calculated (dashed). Stored from Earth's center, and from the Moon's within MOON_KM of it, as build_apollo_paths does.
"""
import json, os, pickle, sys, time
import numpy as np
import spiceypy as sp
import build_apollo_paths as ap
import build_inner_paths as inner
import build_moon_paths as moon_paths
import build_paths as base
import moon_gravity as mg
import moon_orbits as mo
import small_worlds as sw
from build_apollo_paths import EARTH, MOON, MOON_GROUND, GroundCurve, Powered, Samples, from_earth, moon_state, near_moon, to_earth
from build_paths import CALCULATED

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "change")
MOON_BALL = moon_paths.MOON_RADIUS_KM
STEP = 60.0                 # seconds between the places kept of a coast
PART = 0.027                # near the Moon this makes steps of 30 s: 1 m or so a day off steps of 11 s
WAY_DEGREE, ORBIT_DEGREE = 8, 50    # of the Moon's field: on the way, and in orbit
HOME_KM = 12_000            # on the way home a path is stored from Earth's center this far from the Moon: the app then takes only the orbits for its stay at the Moon
NEAR_HOURS = 16.0           # on the way, followed from the Moon's center for so long after or before the pass: to about 60,000 km
WAY_STEP = 120.0            # seconds between the places kept on the way, but near Earth
AIR_KM = 120.0


def _turn(axis, degrees):
    """The axes turned about one of them, as in Meeus: a matrix from the old axes to the new."""
    c, s = np.cos(np.radians(degrees)), np.sin(np.radians(degrees))
    return np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]]) if axis == 1 else np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]])


class AppEarth(ap.Ground):
    """Earth turned as the app turns it (AstroCore's EarthRotationModel: Meeus 21.2 and 12.4, UT1 taken as UTC). SPICE's IAU_EARTH, which the Apollo tool uses, is 0.07 to 0.08 degrees
    behind it: 6 to 9 km on the ground, more than a launch pad or a capsule's landing place may be off."""
    def fixed_to_inertial(self, t):
        mg.load()
        c = t / 86400 / 36525
        zeta, z, theta = 2306.2181 * c + 0.30188 * c ** 2 + 0.017998 * c ** 3, 2306.2181 * c + 1.09468 * c ** 2 + 0.018203 * c ** 3, 2004.3109 * c - 0.42665 * c ** 2 - 0.041833 * c ** 3
        precession = _turn(2, -z / 3600) @ _turn(1, theta / 3600) @ _turn(2, -zeta / 3600)
        d = (t - sp.deltet(t, "ET")) / 86400
        sidereal = 280.46061837 + 360.98564736629 * d + 0.000387933 * (d / 36525) ** 2 - (d / 36525) ** 3 / 38710000
        return mg.to_equator().T @ (_turn(2, sidereal) @ precession).T


EARTH_GROUND = AppEarth(EARTH, "", mg.EARTH_KM, mg.EARTH_FLATTENING, ap.EARTH_SPIN)


def way(t0, states, t1):
    """Several craft between the Moon and Earth, from Earth's center, followed from a pass of the Moon at t0 to t1, forward or back: the first NEAR_HOURS from the Moon's center,
    all together, and on from Earth's, one by one. Returns (times, states (n, k, 6)), every STEP or less near the Moon and every WAY_STEP on the way, until three hours from Earth, where it is not to be used."""
    turn = t0 + np.copysign(min(NEAR_HOURS * 3600, abs(t1 - t0)), t1 - t0)
    times, own = orbits(t0, states, turn, WAY_DEGREE)
    keep = np.r_[np.arange(0, len(times) - 1, 2), len(times) - 1]
    times, near = times[keep], own[keep] + np.array([moon_state(t) for t in times[keep]])[:, None, :]
    if abs(t1 - turn) < 1e-6:
        return times, near
    later, far = mo.follow(turn, near[-1], t1, 0, WAY_STEP, EARTH)
    return np.r_[times, later[1:]], np.concatenate([near, far[1:]])


def orbits(t0, states, t1, degree=ORBIT_DEGREE):
    """Several states near the Moon, from Earth's center, followed together (moon_orbits): (times, states from the Moon's center (n, k, 6))."""
    return mo.follow(t0, [from_earth(s, t0, MOON) for s in states], t1, degree)


def way_near_earth(t0, state, t1):
    """One craft's way (times, states), closer together in the last three hours near Earth, where it turns fast."""
    near = t1 + np.copysign(10800, t0 - t1)
    times, states = way(t0, [state], near)
    extra, more = mo.follow(near, states[-1], t1, 0, 5.0, EARTH)
    return np.r_[times, extra[6::6]], np.vstack([states[:, 0], more[6::6, 0]])


def cut(whole, first):
    """A way (times, states) without its first part, 'first' (from the same start): it starts where that ends."""
    times, states = whole
    t, s = first[0][-1], first[1][-1, 0]
    keep = np.sign(times[-1] - t) * (times - t) > 1
    return np.r_[t, times[keep]], np.vstack([s, states[keep]])


def fly_orbit(t0, state, t1, degree=ORBIT_DEGREE):
    """Times and states from Earth's center of one craft near the Moon, every STEP or less."""
    times, own = orbits(t0, [state], t1, degree)
    keep = np.r_[np.arange(0, len(times) - 1, 2), len(times) - 1]
    return times[keep], np.array([to_earth(own[k, 0], times[k], MOON) for k in keep])


class Coast:
    """A coast already followed: its places every STEP, cubic between them."""
    def __init__(self, times, states, names, way):
        self.samples = Samples(times, states)
        self.ta, self.tb, self.names, self.way = float(self.samples.t[0]), float(self.samples.t[-1]), names, way
        self.first, self.last = self.samples.s[0], self.samples.s[-1]

    def at(self, t):
        return self.samples.at(t)


# ---- the Moon's own terms

def unit(v):
    return np.asarray(v, float) / np.linalg.norm(v)


def moon_up(lat, lon, t):
    """The direction of a place on the Moon from its center, J2000 ecliptic."""
    return unit(from_earth(MOON_GROUND.place(lat, lon, t), t, MOON)[:3])


def orbit(state, t, center=MOON):
    """The orbit a state is on: lowest and highest above the ball, tilt to the body's equator, period, and the height now."""
    own = from_earth(state, t, center)
    gm, radius = (mg.field()[0], MOON_BALL) if center == MOON else (mg.GM_EARTH, mg.EARTH_KM)
    r, v = own[:3], own[3:]
    h, a = np.cross(r, v), 1 / (2 / np.linalg.norm(r) - v @ v / gm)
    e = np.linalg.norm(np.cross(v, h) / gm - unit(r))
    pole = (MOON_GROUND if center == MOON else EARTH_GROUND).fixed_to_inertial(t)[:, 2]
    return dict(lowKm=a * (1 - e) - radius, highKm=a * (1 + e) - radius, tilt=float(np.degrees(np.arccos(unit(h) @ pole))),
                periodMin=2 * np.pi * np.sqrt(a ** 3 / gm) / 60 if a > 0 else float("inf"), heightKm=np.linalg.norm(r) - radius, aKm=a, e=e)


def said(o):
    return f"{o['lowKm']:.1f} x {o['highKm']:.1f} km, tilt {o['tilt']:.2f}, {o['periodMin']:.1f} min, now {o['heightKm']:.1f} km up"


def heights(coast):
    """The lowest and highest a coast at the Moon goes, km above the ball."""
    r = [np.linalg.norm(s[:3] - moon_state(t)[:3]) - MOON_BALL for t, s in zip(coast.samples.t, coast.samples.s)]
    return min(r), max(r)


def descent_start(d, landing):
    """The state at the start of the powered descent: the published place, height above the landing site's ground, and speed, level, in the plane that also passes over the landing
    place at the landing. The speed is taken against the stars: followed back so, both craft come to the orbits published before it."""
    t, t1 = mg.et(d["utc"]), mg.et(landing["utc"])
    up, down = moon_up(d["lat"], d["lon"], t), moon_up(landing["lat"], landing["lon"], t1)
    along = np.cross(unit(np.cross(up, down)), up)
    r = MOON_BALL + d["siteHeightKm"] + d["heightKm"]
    return t, to_earth(np.r_[r * up, d["speedMs"] / 1000 * along], t, MOON)


def with_speed(state, t, speed, climb=0.0, turn=0.0):
    """The same place at the Moon with another speed: level but for 'climb', in the same plane but for 'turn' (km/s along the orbit's normal)."""
    own = from_earth(state, t, MOON)
    up, normal = unit(own[:3]), unit(np.cross(own[:3], own[3:]))
    return to_earth(np.r_[own[:3], speed * np.cross(normal, up) + climb * up + turn * normal], t, MOON)


def speed_for(state, t, mean_height):
    """The speed at a place of an orbit whose mean height above the ball is this."""
    r = np.linalg.norm(from_earth(state, t, MOON)[:3])
    return float(np.sqrt(mg.field()[0] * (2 / r - 1 / (MOON_BALL + mean_height))))


# ---- solving

def newton(misses, x, sides, most, done, title, tries=12):
    """Newton's method. misses(list of x) gives for each (its misses, what to print); it is asked for x and x with each part a little changed. 'done': how small each miss must be."""
    x, sides, most, done = (np.asarray(v, float) for v in (x, sides, most, done))
    for k in range(tries):
        (r, note), *others = misses([x] + [x + s for s in np.diag(sides)])
        print(f"    {title}, try {k + 1}: {note}", flush=True)
        if np.all(np.abs(r) <= done):
            return x
        slopes = np.array([(o[0] - r) / s for o, s in zip(others, sides)]).T
        dx = np.linalg.solve(slopes, -r)
        x = x + dx / max(1.0, np.abs(dx / most).max())
    raise SystemExit(f"{title}: no answer after {tries} tries: stop.")


def frame(normal):
    """Two directions in an orbit's plane: where it crosses Earth's equator's plane northward, and 90 degrees on. J2000 ecliptic."""
    q = mg.to_equator()
    n = q @ normal
    node = unit(np.cross([0, 0, 1.0], n))
    return q.T @ node, q.T @ np.cross(n, node)


def at_moon(t, normal, height, x):
    """The state nearest the Moon: x = (degrees round the orbit from its node, speed in km/s, degrees out of the plane)."""
    a, b = frame(normal)
    w, out = np.radians(x[0]), np.radians(x[2])
    up, along = a * np.cos(w) + b * np.sin(w), b * np.cos(w) - a * np.sin(w)
    return to_earth(np.r_[(MOON_BALL + height) * up, x[1] * (along * np.cos(out) + normal * np.sin(out))], t, MOON)


def earth_pass(state, t):
    """How a craft near Earth passes it, from a state some hours away: (seconds until it is nearest, its height then, the tilt to Earth's equator of date's pole of J2000)."""
    p, v, gm = state[:3], state[3:], mg.GM_EARTH
    h, r = np.cross(p, v), np.linalg.norm(p)
    a = 1 / (2 / r - v @ v / gm)
    e = float(np.sqrt(max(0.0, 1 - h @ h / (gm * a))))
    if a > 0:
        E = np.arctan2(p @ v / np.sqrt(gm * a), 1 - r / a)
        since = (E - e * np.sin(E)) / np.sqrt(gm / a ** 3)
    else:
        H = np.arcsinh(p @ v / (e * np.sqrt(-gm * a)))
        since = (e * np.sinh(H) - H) / np.sqrt(-gm / a ** 3)
    n = mg.to_equator() @ unit(h)
    return -since, a * (1 - e) - mg.EARTH_KM, float(np.degrees(np.arccos(n[2])))


def way_out_miss(t, normal, height, t_leave, low, tilt):
    """For newton: how far a coast to the Moon misses the published departure. It is followed back to three hours after it, and from there its orbit round Earth is read."""
    t1 = t_leave + 10800

    def misses(xs):
        out = []
        for x, s in zip(xs, way(t, [at_moon(t, normal, height, x) for x in xs], t1)[1][-1]):
            after, km, deg = earth_pass(s, t1)
            late = 10800 + after
            out.append((np.array([(np.sqrt(max(km + mg.EARTH_KM, 1.0)) - np.sqrt(low + mg.EARTH_KM)) / 80, np.radians(deg - tilt), late / 36000]),
                        f"round {x[0]:.3f} deg, {x[1]:.5f} km/s, {x[2]:+.3f} deg out of plane: {km:.1f} km over Earth, tilt {deg:.3f}, {late / 60:+.2f} min"))
        return out
    return misses


def place_miss(t0, state, t1, want_up, want_height, degree=ORBIT_DEGREE):
    """For newton, x = (speed, climb) in km/s at t0: how far the orbit followed to t1 is from a place there: round the orbit (radians), and in height (over 100 km)."""
    def misses(xs):
        ends = orbits(t0, [with_speed(state, t0, x[0], x[1]) for x in xs], t1, degree)[1][-1]
        out = []
        for x, own in zip(xs, ends):
            up, n = unit(own[:3]), unit(np.cross(own[:3], own[3:]))
            flat = unit(want_up - (want_up @ n) * n)
            angle, height = float(np.arctan2(np.cross(up, flat) @ n, up @ flat)), np.linalg.norm(own[:3]) - MOON_BALL
            out.append((np.array([angle, (height - want_height) / 100]),
                        f"{1000 * x[0]:.3f} m/s, climb {1000 * x[1]:+.3f}: {np.degrees(angle):+.3f} deg from the place, {height:.2f} km up"))
        return out
    return misses


# ---- the missions

def load_mission(key):
    with open(os.path.join(FOLDER, f"{key}.json"), encoding="utf-8") as f:
        return json.load(f)


def launch_curve(m, coast):
    """The launch: from the pad over the turning Earth to where the rocket let the craft go."""
    pad = m["launch"]
    t0 = mg.et(pad["utc"])
    ground = EARTH_GROUND.place(pad["lat"], pad["lon"], t0)
    curve = GroundCurve(t0, ground, coast.ta, coast.first, rising=True, ground=EARTH_GROUND)
    curve.names, curve.way = ("Lift-off", "On the way to the Moon"), "the launch: from the pad, smooth and over the turning Earth"
    normal = unit(np.cross(coast.first[:3], coast.first[3:]))
    off = float(np.degrees(np.arcsin(unit(ground[:3]) @ normal)))
    print(f"  launch: the pad was {off:+.2f} deg from the plane of the way out (published figures do not fix this: a check), "
          f"{np.degrees(np.arccos(unit(ground[:3]) @ unit(coast.first[:3]))):.0f} deg before the place it was let go", flush=True)
    return curve, off


def way_out(m, normal, height, start):
    """The coast from Earth to the Moon, nearest the Moon at the middle of the braking, and (degrees round, km/s, degrees out of plane)."""
    c, leave = m["capture"], m["departure"]
    t = (mg.et(c["startUtc"]) + mg.et(c["endUtc"])) / 2
    x = newton(way_out_miss(t, normal, height, mg.et(leave["utc"]), leave["lowKm"], leave["tilt"]), start, (0.006, 1e-5, 0.006), (7, 0.02, 7),
               (2e-6, 2e-6, 2e-6), "way out")
    return t, x


def lander(m):
    """Chang'e 3 and 4: one craft, launched, caught by the Moon, brought lower, and landed."""
    c = m["capture"]
    names = dict(out="On the way to the Moon", caught="In orbit round the Moon", low="In the lower orbit")
    landing = m["landing"]
    t_down, s_down = descent_start(m["descent"], landing)
    # back to the lowering burn, and through the corrections before it
    burns = [m["lowering"]] + m["corrections"][::-1]
    t_burn = mg.et(burns[0]["utc"])
    low = Coast(*fly_orbit(t_down, s_down, t_burn), ("The orbit lowered", "The descent begins"), "followed back from the descent's start, under gravity alone")
    print(f"  lower orbit, after its burn: {said(orbit(low.first, t_burn))}; before the descent {said(orbit(s_down, t_down))}", flush=True)
    coasts, state = [low], low.first
    for burn, before in zip(burns, burns[1:]):
        t0, t1 = mg.et(burn["utc"]), mg.et(before["utc"])
        s = with_speed(state, t0, speed_for(state, t0, burn["meanHeightBeforeKm"]), burn.get("climbBefore", 0.0))
        piece = Coast(*fly_orbit(t0, s, t1), (before["event"], burn["event"]), "followed back from the next burn, under gravity alone")
        print(f"  {before['event']} -> {burn['event']}: {said(orbit(piece.last, t0))}; heights {'%.0f to %.0f km' % heights(piece)}; "
              f"the burn after it {1000 * np.linalg.norm(state[3:] - piece.last[3:]):.1f} m/s", flush=True)
        coasts.insert(0, piece)
        state = piece.first
    # the orbit it was caught into: first roughly, for its plane, then exactly
    burn, t0 = burns[-1], mg.et(burns[-1]["utc"])
    t_mid, t_end = (mg.et(c["startUtc"]) + mg.et(c["endUtc"])) / 2, mg.et(c["endUtc"])
    x = np.array([speed_for(state, t0, burn["meanHeightBeforeKm"]), burn.get("climbBefore", 0.0)])
    guess, height = m["guess"], c["heightKm"]
    for again in range(2):
        own = orbits(t0, [with_speed(state, t0, *x)], t_mid)[1][-1, 0]
        normal = unit(np.cross(own[:3], own[3:]))
        _, guess = way_out(m, normal, height, guess)
        if again == 0:
            arrive = from_earth(at_moon(t_mid, normal, height, guess), t_mid, MOON)
            x = newton(place_miss(t0, state, t_mid, unit(arrive[:3]), height), x, (2e-5, 2e-4), (0.004, 0.02), (2e-4, 1e-3), "first orbit")
    # the arrival's place moved with the plane: once more, from where it now is
    arrive_state = at_moon(t_mid, normal, height, guess)
    x = newton(place_miss(t0, state, t_mid, unit(from_earth(arrive_state, t_mid, MOON)[:3]), height), x, (2e-5, 2e-4), (0.004, 0.02), (2e-5, 2e-4), "first orbit")
    first = Coast(*fly_orbit(t0, with_speed(state, t0, *x), t_end), (names["caught"], burn["event"]), "followed back from the next burn, under gravity alone; its speed there solved")
    print(f"  first orbit: {said(orbit(first.first, t_end))}; heights {'%.0f to %.0f km' % heights(first)}; the burn after it "
          f"{1000 * np.linalg.norm(state[3:] - first.last[3:]):.1f} m/s", flush=True)
    t_start, t_leave = mg.et(c["startUtc"]), mg.et(m["departure"]["utc"])
    out = Coast(*cut(way_near_earth(t_mid, arrive_state, t_leave), way(t_mid, [arrive_state], t_start)), (names["out"], "The braking begins"),
                "solved: under gravity alone from the published departure to the published arrival")
    braking = Powered(t_start, out.last, t_end, first.first, ("The braking begins", names["caught"]))
    braking.way = "the braking: smooth from the way out to the orbit"
    launch, off = launch_curve(m, out)
    down = GroundCurve(t_down, s_down, mg.et(landing["utc"]), MOON_GROUND.place(landing["lat"], landing["lon"], mg.et(landing["utc"])), rising=False, ground=MOON_GROUND)
    down.names, down.way = ("The descent begins", "Landing"), "the way down: smooth and over the turning Moon, to the landing place"
    print(f"  the braking begins {orbit(out.last, t_start)['heightKm']:.1f} km up, and takes {1000 * np.linalg.norm(first.first[3:] - way(t_mid, [arrive_state], t_end)[1][-1, 0, 3:]):.0f} m/s; "
          f"arrival {guess[2]:+.2f} deg out of the orbit's plane", flush=True)
    facts = [dict(what="The launch pad's distance from the plane of the way out", published="0 degrees", path=f"{abs(off):.1f} degrees", value=abs(off), source="where the pad is"),
             dict(what="How far out of the orbit's plane it came in", published="about 0 degrees (the braking was nearly all along the orbit)", path=f"{abs(guess[2]):.1f} degrees",
                  value=abs(float(guess[2])), source="reasoned")]
    return {m["craft"][0]["id"]: [[launch, out, braking, first, *coasts, down]]}, facts


# ---- the commands

def place_of(m):
    place = sw.Place(m["mission"], m.get("maxBytes", 700_000))
    place.tool = f"build_change_paths.py {m['mission']}"
    return place


def sampler(m):
    """Chang'e 5 and 6, which came back: change_sampler.py."""
    import change_sampler
    return change_sampler.sampler(m)


SOLVE = {"lander": lander, "sampler": sampler}


def solution_file(key):
    return os.path.join(base.CACHE, f"{key}-solution.pickle")


def state_of(path, t, side=0):
    """A path's place and speed at a time, from Earth's center: the speed from two places 5 s apart, both on one side of a burn if asked (-1 before it, 1 after)."""
    a, b = t + (side - 1) * 5, t + (side + 1) * 5
    p, q = path.from_earth(np.array([a, b]))
    middle = path.from_earth(np.array([(a + b) / 2]))[0]
    return np.r_[middle, (q - p) / (b - a)]


def compared(m, paths):
    """The published orbits and heights beside the path's own: [(craft, what is said of it, published, the path's, fed in or not, source)]."""
    out = []
    for o in m.get("orbits", []):
        t = mg.et(o["utc"])
        own = orbit(state_of(paths[o["craft"]], t), t)
        out.append(dict(kind="orbit", **o, path={k: round(float(own[k]), 2) for k in ("lowKm", "highKm", "tilt", "periodMin")}, jdTdb=base.jd_of(t)))
    for h in m.get("heights", []):
        t = mg.et(h["utc"])
        p = paths[h["craft"]].at(np.array([t]), MOON)[0]
        out.append(dict(kind="height", **h, path={"km": round(float(np.linalg.norm(p) - MOON_BALL), 2)}, jdTdb=base.jd_of(t)))
    return out


def left_moon(samples, t):
    """When a craft that leaves the Moon at t is HOME_KM from its center, to a second."""
    a, z = t, t + 86400.0
    while z - a > 1:
        mid = (a + z) / 2
        a, z = (mid, z) if np.linalg.norm(samples.at(np.array([mid]))[0]) < HOME_KM else (a, mid)
    return round(z)


def write(key):
    """The .paths file, its credits and the tests' reference, from the solution that 'solve' kept."""
    m = load_mission(key)
    place = place_of(m)
    flown, facts = pickle.load(open(solution_file(key), "rb"))
    if m.get("checks", {}).get("padSetTheTilt"):     # then the pad in the plane is no check
        facts = [f for f in facts if not f["what"].startswith("The launch pad")]
    tracks, paths, rows = [], {}, []
    for craft in m["craft"]:
        fitted = []
        for pieces in flown[craft["id"]]:
            for a, b in zip(pieces, pieces[1:]):
                gap = np.linalg.norm(a.at(np.array([a.tb]))[0] - b.at(np.array([b.ta]))[0])
                if abs(a.tb - b.ta) > 1e-3 or gap > 1:
                    raise SystemExit(f"{craft['name']}: {a.names[1]}: {gap:.3f} km and {b.ta - a.tb:.3f} s between two pieces: stop.")
            path = ap.Flown(m["title"], pieces)
            start, end = pieces[0].ta, pieces[-1].tb
            samples = type("FromMoon", (), {"at": lambda self, t, path=path: path.at(t, MOON)})()
            windows = [(MOON, a, b) for a, b in moon_paths.near_the_moon(samples, start, end)] + [(EARTH, start, end)]
            if craft["id"] == "main" and "home" in m:
                windows[-2] = (MOON, windows[-2][1], left_moon(samples, mg.et(m["home"]["burns"][-1]["endUtc"])))
            fitted += inner.fitted(sw.stretches(place, craft["naif"], [(start, path, CALCULATED, m["title"])], windows, end))
            for p in pieces:
                for t, name in ((p.ta, p.names[0]), (p.tb, p.names[1])):
                    center = MOON if near_moon(np.r_[p.at(np.array([t]))[0], 0, 0, 0], t) else EARTH
                    km = from_earth(np.r_[p.at(np.array([t]))[0], 0, 0, 0], t, center)[:3]
                    if not rows or rows[-1]["id"] != craft["naif"] or rows[-1]["event"] != name:
                        rows.append(dict(id=craft["naif"], event=name, center=center, jdTdb=base.jd_of(t), xKm=float(km[0]), yKm=float(km[1]), zKm=float(km[2])))
        paths[craft["id"]] = ap.Flown(m["title"], [p for pieces in flown[craft["id"]] for p in pieces])
        tracks.append((craft["naif"], fitted))
    sw.write(place, tracks)
    checks = compared(m, paths)
    write_credits(m, place, flown, facts, checks)
    doc = dict(source=f"written by tools/missions/{place.tool} write; places geometric, J2000 ecliptic, km, TDB, from the center named", rows=rows, checks=checks, facts=facts)
    with open(place.reference, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {place.reference}: {len(rows)} places, {len(checks)} published figures compared")


def write_credits(m, place, flown, facts, checks):
    heading = sw.EVENT_HEADING
    events = heading + "\n\nTo be added with the mission events.\n"
    if os.path.exists(place.credits):
        content = open(place.credits, encoding="utf-8").read()
        if heading not in content:
            raise SystemExit(f"{place.credits} has lost its '{heading}' heading; nothing written there.")
        events = content[content.index(heading):]
    names = {c["id"]: c["name"] for c in m["craft"]}
    lines = [f"# Paths of {m['title']}: sources and credits", "",
             f"`{place.key}.paths` is made by `tools/missions/{place.tool}` from `tools/missions/change/{m['mission']}.json`, and the tool also writes this page down to the event sources.",
             "Dates are UTC; China's own pages give Beijing time, eight hours ahead.", "",
             "**All of it is worked out (dashed).** No tracked path of it was published. What was published are times, places and orbit sizes, below. The path is followed under gravity alone",
             "(the Moon as GRAIL measured it, Earth and the Sun) from one published moment to the next, backward from the descent, with the speeds that were not published solved for so that it",
             "meets them. **Where along its orbit round the Moon it was between those moments is not known.**", "", *m["intro"], "",
             "## What was published, and what was used", "", "| Figure | Value | Used | Source |", "|---|---|---|---|"]
    lines += [f"| {f['what']} | {f['value']} | {f['used']} | {f['source']} |" for f in m["figures"]]
    lines += ["", "Sources:", ""] + [f"- **{k}**: {v}" for k, v in m["sources"].items()]
    lines += ["", "The whole files are kept outside git, as they are not free to copy: `docs/research/change-sources.md` lists each one's address, size, date and SHA-256.",
              "", "## The path beside the published figures", "", "\"Fed in\" figures were used to make the path, and only show that it does as asked. The others are checks.", "",
              "| Craft | When, UTC | What | Published | The path's | Fed in | Source |", "|---|---|---|---|---|---|---|"]
    for c in checks:
        if c["kind"] == "orbit":
            told = (f"{c['lowKm']:g} x {c['highKm']:g} km" if "highKm" in c else f"lowest {c['lowKm']:g} km") + (f", tilt {c['tilt']:g}" if c.get("tilt") else "") + (", by design" if c.get("nominal") else "")
            ours = f"{c['path']['lowKm']:.1f} x {c['path']['highKm']:.1f} km, tilt {c['path']['tilt']:.1f}, {c['path']['periodMin']:.0f} min"
        else:
            told, ours = f"{c['km']:g} km up", f"{c['path']['km']:.1f} km up"
        lines.append(f"| {names[c['craft']]} | {c['utc']} | {c['what']} | {told} | {ours} | {c['fedIn'] if isinstance(c['fedIn'], str) else 'yes' if c['fedIn'] else 'no'} | {c['source']} |")
    lines += [f"| {m['craft'][0]['name']} | | {f['what']} | {f['published']} | {f['path']} | no | {f['source']} |" for f in facts]
    lines += ["", "Heights are above a ball of 1,737.4 km, the Moon's mean radius, as the app draws it.", "", "## How each part was made", "", "| Craft | From | To | How |", "|---|---|---|---|"]
    for c in m["craft"]:
        for pieces in flown[c["id"]]:
            lines += [f"| {c['name']} | {p.names[0]} | {p.names[1]} | {p.way} |" for p in pieces]
    lines += ["", *m.get("notes", [])]
    with open(place.credits, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)
    print(f"wrote {place.credits}")


def solve(key):
    began = time.time()
    m = load_mission(key)
    answer = SOLVE[m["kind"]](m)
    with open(solution_file(key), "wb") as f:
        pickle.dump(answer, f)
    print(f"{time.time() - began:.0f} s", flush=True)


def build(key):
    solve(key)
    write(key)


def check(key):
    m = load_mission(key)
    place = place_of(m)
    tracks, doc = sw.read_paths(place.paths), json.load(open(place.reference, encoding="utf-8"))
    worst = 0.0
    for r in doc["rows"]:
        piece = min((p for p in tracks[r["id"]] if p[2] == r["center"]),
                    key=lambda p: 0 if p[0] <= r["jdTdb"] <= p[1] else min(abs(p[0] - r["jdTdb"]), abs(p[1] - r["jdTdb"])))
        km = float(np.linalg.norm(sw.piece_at(piece, min(max(r["jdTdb"], piece[0]), piece[1])) - [r["xKm"], r["yKm"], r["zKm"]]))
        worst = max(worst, km)
        print(f"{'ok   ' if km < 1 else 'WRONG'} {r['id']} {r['event']:40} {km:8.3f} km")
    print(f"size {os.path.getsize(place.paths):,} bytes; worst {worst:.3f} km")
    if worst >= 1:
        raise SystemExit("A place is over 1 km from the path.")


if __name__ == "__main__":
    COMMANDS = {"build": build, "solve": solve, "write": write, "check": check}
    if len(sys.argv) != 3 or sys.argv[2] not in COMMANDS:
        raise SystemExit(__doc__)
    COMMANDS[sys.argv[2]](sys.argv[1])
