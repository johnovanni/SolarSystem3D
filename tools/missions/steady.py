"""Puts right the places where a chain of navigation solutions swings the craft from side to side (Artemis I and II, SS-034).

NASA's files of Orion in JPL Horizons are chains of solutions. Where one gives way to the next they are 1 to 90 km apart, and the file crosses over in some 10 to 45
minutes with an interpolation that overshoots to both sides, by up to 97 km. No engine did that: between the solutions the craft only fell. The path there is
worked out again: the craft is followed under gravity (moon_gravity.py) forward from the last good place and back from the next, and the one is eased into the other.

find lists the places: a push that gravity does not account for, sample by sample. An engine burn is one too, but its pushes add up to a change of speed, and those
of a swing cancel out: that is how the two are told apart. mend replaces the samples.
"""
import numpy as np
import spiceypy as sp

import moon_gravity as gravity

EARTH, MOON = 399, 301
PUSH = 0.5e-6                   # km/s2 beyond gravity that marks a sample (the median in the files is 0.0001 to 0.0005 mm/s2)
TOGETHER = 6                    # marked samples closer than this belong to one place
BESIDE = 5 * 60.0               # good samples left on each side, for the interpolation
EASE_KM_S = 0.005               # the crossing adds at most about this to the speed: 0.3 degrees of the way at 1 km/s


def ready():
    gravity.load.cache_clear()  # another tool's step may have cleared the toolkit's files
    gravity.load()


def smooth(u):
    u = np.clip(u, 0, 1)
    return u * u * (3 - 2 * u)


def pull(center, t, km):
    """Gravity at many places at once, km/s2, J2000 ecliptic: Earth with its J2, the Moon and the Sun as points."""
    where = lambda body: np.array([sp.spkpos(str(body), x, "ECLIPJ2000", "NONE", str(EARTH))[0] for x in t])
    size = lambda v: np.linalg.norm(v, axis=1)[:, None]
    moon, sun, pole = where(MOON), where(10), sp.pxform("IAU_EARTH", "ECLIPJ2000", float(t[0]))[:, 2]
    gm_moon = gravity.field()[0]
    p = km + moon if center == MOON else km
    r, z = size(p), (p @ pole)[:, None] / size(p)
    a = -gravity.GM_EARTH * p / r ** 3 - 1.5 * gravity.EARTH_J[2] * gravity.GM_EARTH * gravity.EARTH_KM ** 2 / r ** 5 * ((1 - 5 * z ** 2) * p + 2 * z * r * pole)
    a -= gm_moon * (p - moon) / size(p - moon) ** 3 + gravity.GM_SUN * (p - sun) / size(p - sun) ** 3
    if center == MOON:
        return a + gravity.GM_EARTH * moon / size(moon) ** 3 + gravity.GM_SUN * (moon - sun) / size(moon - sun) ** 3
    return a - gm_moon * moon / size(moon) ** 3 - gravity.GM_SUN * sun / size(sun) ** 3


def state(s, k):
    return np.r_[s.km[k], s.speed[k]]


def followed(s, center, i, j):
    """The craft at the samples i to j, under gravity from sample i (j may be before i): states in the order of time."""
    way, out = (1 if j > i else -1), [state(s, i)]
    for k in range(i + way, j + way, way):
        out.append(gravity.follow(s.t[k - way], out[-1], s.t[k], center))
    return np.array(out[::way])


def find(s, center):
    """The places where the samples are pushed otherwise than by gravity: dicts of the first and last sample, how far apart the solutions on the two sides are there
    (km), the change of speed that is left and the sum of all pushes (m/s)."""
    ready()
    h = s.step
    push = (s.speed[2:] - s.speed[:-2]) / (2 * h) - pull(center, s.t[1:-1], s.km[1:-1])
    size, groups = np.linalg.norm(push, axis=1), []
    for k in np.flatnonzero(size > PUSH):
        if groups and k - groups[-1][1] <= TOGETHER:
            groups[-1][1] = k
        else:
            groups.append([k, k])
    out = []
    for a, b in groups:
        i, j = max(0, a - 2), min(len(s.t) - 1, b + 4)
        end = followed(s, center, i, j)[-1]
        out.append(dict(first=i, last=j, start=float(s.t[i]), end=float(s.t[j]), km=float(np.linalg.norm(s.km[j] - end[:3])),
                        net=1000 * float(np.linalg.norm(s.speed[j] - end[3:])), all=1000 * h * float(size[a:b + 1].sum())))
    return out


def spans(places, wrong):
    """(start, end) in seconds for each place that 'wrong' says is a swing: as long as the crossing needs, and no nearer to the next place than BESIDE."""
    out = []
    for n, p in enumerate(places):
        if wrong(p):
            need = max(p["end"] - p["start"], 1.5 * p["km"] / EASE_KM_S)
            middle = (p["start"] + p["end"]) / 2
            low = places[n - 1]["end"] + BESIDE if n else -np.inf
            high = places[n + 1]["start"] - BESIDE if n + 1 < len(places) else np.inf
            a, b = max(low, min(p["start"], middle - need / 2)), min(high, max(p["end"], middle + need / 2))
            if a > p["start"] or b < p["end"]:
                raise SystemExit(f"steady: two places too close together: {p}")
            out.append((a, b))
    return out


def met_early(s, center, k, moment):
    """For a burn at 'moment', between the samples k and k + 1, where the solution before it was early or late in its orbit: the craft at sample k as the solution after the
    burn has its place, with the speed the solution before has where it passes closest to that place, a little earlier or later."""
    place = s.km[k + 1] - s.speed[k + 1] * (s.t[k + 1] - moment) - s.speed[k] * (moment - s.t[k])
    own, late = state(s, k), 0.0
    for _ in range(20):
        now = gravity.follow(s.t[k], own, s.t[k] + late, center) if late else own
        more = float((place - now[:3]) @ now[3:] / (now[3:] @ now[3:]))
        late += more
        if abs(more) < 1e-3:
            break
    return np.r_[place, now[3:]]


def mend(s, center, a, b, burn=None):
    """Replaces the samples between two moments by the craft followed under gravity from both, the one eased into the other. burn: the moment of one just after b,
    where the solutions meet: then the end is met_early's. Returns how far the two are apart at their closest (km), and the most the samples were moved."""
    ready()
    if burn is not None:
        k = int(np.searchsorted(s.t, burn)) - 1
        was = state(s, k)
        s.km[k], s.speed[k] = np.split(met_early(s, center, k, burn), 2)
        apart, moved = mend(s, center, a, s.t[k])
        return apart, max(moved, float(np.linalg.norm(s.km[k] - was[:3])))
    i, j = int(np.searchsorted(s.t, a - 1e-3)), int(np.searchsorted(s.t, b + 1e-3)) - 1
    if i < 1 or j > len(s.t) - 2 or j - i < 2:
        raise SystemExit("steady: a place at the end of the samples")
    ahead, back = followed(s, center, i, j), followed(s, center, j, i)
    u = (s.t[i:j + 1] - s.t[i]) / (s.t[j] - s.t[i])
    w, dw = smooth(u)[:, None], (6 * u * (1 - u) / (s.t[j] - s.t[i]))[:, None]
    km = (1 - w) * ahead[:, :3] + w * back[:, :3]
    speed = (1 - w) * ahead[:, 3:] + w * back[:, 3:] + dw * (back[:, :3] - ahead[:, :3])
    moved = float(np.linalg.norm(km - s.km[i:j + 1], axis=1).max())
    s.km[i:j + 1], s.speed[i:j + 1] = km, speed
    return float(np.linalg.norm(ahead[:, :3] - back[:, :3], axis=1).min()), moved
