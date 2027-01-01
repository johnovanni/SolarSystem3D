"""The way down of an Apollo command module, from the entry interface (400,000 feet) to the splashdown, over the turning Earth (SS-095): used by build_apollo_paths.py.

No path of an entry was published. The reports print the place, speed and direction at the entry interface, and when the drogues and the main parachutes opened; NASA SP-4029 prints the capsule's
weight and its lift over drag. So the capsule is followed down through the air: gravity, drag, and its lift, which it steered by rolling. How it rolled was not printed: it is taken as three
steady parts of the lift upward, the first until it has passed the greatest drag, and one to the side, found so that it is 24,000 feet up over its splashdown place when the drogues open, and is
slowed by the most g that was printed. From there it sinks straight down on its parachutes, each at the steady speed in the air's density that brings it down in the time printed.
"""
import numpy as np

FOOT, POUND, G0 = 0.0003048, 0.45359237, 9.80665        # km, kg, m/s2
GM, J2, EQUATOR, FLATTENING = 398600.4418, 1.0826359e-3, 6378.137, 1 / 298.257223563
SPIN = np.array([0, 0, 7.2921159e-5])
AREA = np.pi / 4 * 3.912 ** 2                            # m2: the heat shield, 12 feet 10 inches across
DROGUES_KM, MAINS_KM = 24_000 * FOOT, 11_000 * FOOT
FIRST_S, SECOND, ROLL_S = 90.0, 0.43, 10.0               # when the first part of the lift ends, in seconds, and the second, as a part of the way to the drogues; how long the roll to the next takes
OPENING_S = 3.0                                          # how fast a parachute slows it to its steady speed
# the US Standard Atmosphere, 1976: height in km, density in kg/m3
AIR = np.array([(0, 1.225), (5, .73643), (10, .41351), (15, .19476), (20, .088910), (25, .040084), (30, .018410), (35, .0084634), (40, .0039957), (45, .0019663), (50, .0010269),
                (55, 5.6810e-4), (60, 3.0968e-4), (65, 1.6321e-4), (70, 8.2829e-5), (75, 3.9921e-5), (80, 1.8458e-5), (85, 8.2196e-6), (90, 3.416e-6), (95, 1.393e-6), (100, 5.604e-7),
                (105, 2.325e-7), (110, 9.708e-8), (115, 4.289e-8), (120, 2.222e-8), (150, 2.076e-9)])


def density(km):
    return np.exp(np.interp(km, AIR[:, 0], np.log(AIR[:, 1])))


def drag_coefficient(speed_ms):
    """About 1.28 far above the speed of sound, and less below it."""
    return np.interp(speed_ms, [200, 500], [0.9, 1.28])


def length(a):
    return np.sqrt(np.einsum("...i,...i", a, a))


def height(p):
    """Height above the ellipsoid, km: near enough for the air (within 1 m below 130 km)."""
    r = length(p)
    s2 = (p[..., 2] / r) ** 2
    return r - EQUATOR * (1 - FLATTENING * s2 * (1 + 1.5 * FLATTENING * (1 - s2)))


def pull(p):
    r = length(p)
    z2, k = (p[..., 2] / r) ** 2, 1.5 * J2 * (EQUATOR / r) ** 2
    return (-GM / r ** 3)[..., None] * p * np.stack([1 + k * (1 - 5 * z2), 1 + k * (1 - 5 * z2), 1 + k * (3 - 5 * z2)], -1)


def push(p, v, kilos, up, right_lift):
    """What the air does, km/s2, to capsules at p with the speed v over the turning Earth. Their lift, upward and to the right, is over the drag."""
    speed = length(v)
    drag = 0.5 * density(height(p)) * (1000 * speed) ** 2 * drag_coefficient(1000 * speed) * AREA / kilos / 1000
    along = v / speed[..., None]
    right = np.cross(along, p)
    right /= length(right)[..., None]
    return drag[..., None] * (-along + up[..., None] * np.cross(right, along) + right_lift[..., None] * right)


def fall(p, v, seconds, kilos, lifts, step=1.0):
    """Followed in the axes that turn with Earth, for as many ways to steer as there are rows in lifts (three parts upward and one to the right, over the drag). Gives the times, the places and
    speeds (time first), and the greatest push of the air in g of each."""
    lifts = np.atleast_2d(np.asarray(lifts, float))
    p, v = np.tile(p, (len(lifts), 1)), np.tile(v, (len(lifts), 1))

    def accel(p, v, t):
        first, second = np.clip((np.array([FIRST_S, SECOND * seconds]) - t) / ROLL_S + 0.5, 0, 1)
        a = push(p, v, kilos, first * lifts[:, 0] + (1 - first) * (second * lifts[:, 1] + (1 - second) * lifts[:, 2]), lifts[:, 3])
        return pull(p) - 2 * np.cross(SPIN, v) - np.cross(SPIN, np.cross(SPIN, p)) + a, length(a)
    n = int(np.ceil(seconds / step))
    h, ps, vs, most = seconds / n, [p], [v], np.zeros(len(lifts))
    for k in range(n):
        t = k * h
        a1, g = accel(p, v, t)
        a2, _ = accel(p + h / 2 * v, v + h / 2 * a1, t + h / 2)
        a3, _ = accel(p + h / 2 * v + h * h / 4 * a1, v + h / 2 * a2, t + h / 2)
        a4, _ = accel(p + h * v + h * h / 2 * a2, v + h * a3, t + h)
        p, v = p + h * v + h * h / 6 * (a1 + a2 + a3), v + h / 6 * (a1 + 2 * a2 + 2 * a3 + a4)
        most = np.maximum(most, g)
        ps.append(p), vs.append(v)
    return np.linspace(0, seconds, n + 1), np.array(ps), np.array(vs), most * 1000 / G0


def steered(p, v, over, seconds, kilos, lift_over_drag, most_g, rounds=40):
    """The steering that brings it from p, v to the place `over` (km, 24,000 feet up) in the seconds given, slowed by the most g printed: least squares from many starts at once.
    Gives the lift upward in its three parts and the lift to the right, as parts of the whole lift, and what is left: km east, north and up, and g."""
    up = over / length(over)
    east = np.cross([0, 0, 1.0], up)
    east /= length(east)
    north = np.cross(up, east)
    weights = np.array([1, 1, 10, 10.0])

    def miss(x, step):
        _, ps, _, g = fall(p, v, seconds, kilos, lift_over_drag * x, step)
        d = ps[-1] - over
        return np.stack([d @ east, d @ north, d @ up, g - most_g], -1) * weights
    x = np.array([(a, b, c, 0.0) for a in (.2, .55, .9) for b in (-.3, .1, .5) for c in (-.2, .3, .7)])
    step_s = 2.0                                          # coarse from all the starts, and then from the best one in steps of a second, as the path is made
    damping, e = np.full(len(x), 1e-3), miss(x, step_s)
    for turn in range(rounds):
        moved = (x[:, None] + 1e-4 * np.eye(4)).reshape(-1, 4)
        slopes = np.swapaxes((miss(moved, step_s).reshape(len(x), 4, 4) - e[:, None]) / 1e-4, 1, 2)
        square = np.swapaxes(slopes, 1, 2) @ slopes
        square += np.eye(4) * (damping[:, None] * (np.einsum("kii->ki", square) + 1e-9))[:, None]
        step = np.linalg.solve(square, -(np.swapaxes(slopes, 1, 2) @ e[..., None]))[..., 0]
        tried = np.clip(x + np.clip(step, -.3, .3), -1, 1)
        f = miss(tried, step_s)
        better = (f * f).sum(1) < (e * e).sum(1)
        x, e, damping = np.where(better[:, None], tried, x), np.where(better[:, None], f, e), np.where(better, damping / 5, damping * 8)
        if (e * e).sum(1).min() < 1e-6 or step_s == 2.0 and turn > rounds - 15:
            if step_s == 1.0:
                break
            x, step_s = x[[int(np.argmin((e * e).sum(1)))]], 1.0
            damping, e = np.full(1, 1e-3), miss(x, step_s)
    best = int(np.argmin((e * e).sum(1)))
    return x[best], e[best] / weights


def under_parachutes(from_km, speed_kms, to_km, seconds, step=0.05):
    """Straight down on parachutes, from a height at a speed, to another in the seconds given: (times, heights). They slow it in OPENING_S or so to the steady speed of the density around it, which
    is found so that it arrives in time."""
    n = int(np.ceil(seconds / step))
    h = seconds / n

    def sink(at_sea):
        km, speed, out = from_km, speed_kms, [from_km]
        for _ in range(n):
            steady = at_sea * np.sqrt(AIR[0, 1] / density(km))
            speed = steady + (speed - steady) * np.exp(-h / OPENING_S)
            km -= speed * h
            out.append(km)
        return np.array(out)
    low, high = 0.001, 0.3
    for _ in range(40):
        middle = (low + high) / 2
        low, high = (middle, high) if sink(middle)[-1] > to_km else (low, middle)
    heights = sink((low + high) / 2)
    return np.linspace(0, seconds, n + 1), heights + (to_km - heights[-1]) * np.linspace(0, 1, n + 1)
