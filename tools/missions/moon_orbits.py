"""Many orbits round the Moon followed at once, for build_change_paths: moon_gravity's forces, some ten times faster.

moon_gravity follows one craft with four sums of the Moon's field per step. Here several craft (a path and the same path with its start a little changed, as Newton's method needs)
go together in one sum, and the step is Adams' method of the eighth order, with one sum per step. test_moon_orbits.py holds it against moon_gravity.follow.
"""
import numpy as np
import spiceypy as sp
import moon_gravity as mg

STEP = 30.0
ORDER = 8


def _weights(first):
    """Adams' weights: the integral over one step of the polynomial through ORDER accelerations, the newest at 'first' (0: the last known one; 1: the one just predicted)."""
    at = first - np.arange(ORDER, dtype=float)
    powers = np.vander(at, ORDER, increasing=True).T
    return np.linalg.solve(powers, 1.0 / np.arange(1, ORDER + 1))


PREDICT, CORRECT = _weights(0), _weights(1)


class Field:
    """The Moon's field to a degree, for many places at once."""
    def __init__(self, degree):
        before = mg.DEGREE
        mg.DEGREE = degree
        mg.field.cache_clear(), mg._recursion.cache_clear()
        self.gm, self.R, self.C, self.S = mg.field()
        self.diag, self.A, self.B, self.K, self.sub = mg._recursion()
        mg.DEGREE = before
        mg.field.cache_clear(), mg._recursion.cache_clear()
        self.N = degree
        self.m = np.arange(degree + 1)

    def pull(self, p):
        """km/s2 at places p (k, 3) in the Moon's principal axes: moon_gravity.field_accel, for each."""
        N, m = self.N, self.m
        r = np.sqrt((p * p).sum(1))
        flat = np.hypot(p[:, 0], p[:, 1])
        s, c, lon = p[:, 2] / r, flat / r, np.arctan2(p[:, 1], p[:, 0])
        k = len(p)
        P = np.zeros((k, N + 2, N + 2))
        d = np.arange(N + 2)
        P[:, d, d] = np.cumprod(self.diag * np.concatenate([np.ones((k, 1)), np.repeat(c[:, None], N + 1, 1)], 1), 1)
        sc = s[:, None]
        for n in range(1, N + 2):
            P[:, n, n - 1] = self.sub[n - 1] * s * P[:, n - 1, n - 1]
            if n >= 2:
                P[:, n, :n - 1] = self.A[n, :n - 1] * sc * P[:, n - 1, :n - 1] - self.B[n, :n - 1] * P[:, n - 2, :n - 1]
        dP = self.K[None, :N + 1, :N + 1] * P[:, :N + 1, 1:N + 2] - m[None, None, :] * (s / c)[:, None, None] * P[:, :N + 1, :N + 1]
        P = P[:, :N + 1, :N + 1]
        cos_m, sin_m = np.cos(m * lon[:, None])[:, None, :], np.sin(m * lon[:, None])[:, None, :]
        ratio = (self.R / r)[:, None] ** np.arange(N + 1)
        term, cross = self.C * cos_m + self.S * sin_m, self.C * sin_m - self.S * cos_m
        by_degree = (P * term).sum(2)
        du_dr = -self.gm / r ** 2 * ((np.arange(N + 1) + 1) * ratio * by_degree).sum(1)
        du_dlat = self.gm / r * (ratio * (np.tril(dP) * term).sum(2)).sum(1)
        du_dlon = -self.gm / r * (ratio * ((P * cross) @ m)).sum(1)
        cl, sl = p[:, 0] / flat, p[:, 1] / flat
        up = p / r[:, None]
        north = np.stack([-s * cl, -s * sl, c], 1)
        east = np.stack([-sl, cl, np.zeros(k)], 1)
        return du_dr[:, None] * up + (du_dlat / r)[:, None] * north + (du_dlon / (r * c))[:, None] * east


_fields = {}


def accelerations(degree):
    """accel(t, places (k, 3) from the Moon's center, J2000 equator) -> (k, 3), with Earth's and the Sun's pull as in moon_gravity.pull."""
    mg.load()
    if degree not in _fields:
        _fields[degree] = Field(degree)
    field = _fields[degree]

    def third(to_body, km, gm):
        to = to_body - km
        return gm * (to / np.sqrt((to * to).sum(1))[:, None] ** 3 - to_body / np.linalg.norm(to_body) ** 3)

    def accel(t, km):
        turn = sp.pxform("J2000", "MOON_PA", t)
        return field.pull(km @ turn.T) @ turn + third(mg._from(mg.MOON, mg.EARTH, t), km, mg.GM_EARTH) + third(mg._from(mg.MOON, mg.SUN, t), km, mg.GM_SUN)
    return accel


LEGENDRE = {2: (lambda s: (3 * s ** 2 - 1) / 2, lambda s: 3 * s), 3: (lambda s: (5 * s ** 3 - 3 * s) / 2, lambda s: (15 * s ** 2 - 3) / 2),
            4: (lambda s: (35 * s ** 4 - 30 * s ** 2 + 3) / 8, lambda s: (35 * s ** 3 - 15 * s) / 2)}


def earth_accelerations():
    """The same from Earth's center: Earth with its bulge (moon_gravity.zonal), the Moon as a point, and the Sun."""
    mg.load()
    gm_moon = mg.field()[0]

    def third(to_body, km, gm):
        to = to_body - km
        return gm * (to / np.sqrt((to * to).sum(1))[:, None] ** 3 - to_body / np.linalg.norm(to_body) ** 3)

    def accel(t, km):
        pole = sp.pxform("IAU_EARTH", "J2000", t)[:, 2]
        r = np.sqrt((km * km).sum(1))[:, None]
        up, s = km / r, (km @ pole)[:, None] / r
        a = -mg.GM_EARTH * up / r ** 2
        for n, j in mg.EARTH_J.items():
            P, slope = LEGENDRE[n]
            a = a + mg.GM_EARTH * j * mg.EARTH_KM ** n / r ** (n + 2) * ((n + 1) * P(s) * up - slope(s) * (pole - s * up))
        return a + third(mg._from(mg.EARTH, mg.MOON, t), km, gm_moon) + third(mg._from(mg.EARTH, mg.SUN, t), km, mg.GM_SUN)
    return accel


def follow(t0, states, t1, degree, step=STEP, center=mg.MOON):
    """States (k, 6) from the Moon's center (or Earth's), J2000 ecliptic, km and km/s, followed from t0 to t1, forward or back: (times, states (n, k, 6)) at every step."""
    q = mg.to_equator()
    states = np.atleast_2d(np.asarray(states, float))
    y = np.concatenate([states[:, :3] @ q.T, states[:, 3:] @ q.T], 1)
    accel = accelerations(degree) if center == mg.MOON else earth_accelerations()
    n = max(ORDER + 1, int(np.ceil(abs(t1 - t0) / step)))
    times = np.linspace(t0, t1, n + 1)
    h = (t1 - t0) / n
    slope = lambda t, y: np.concatenate([y[:, 3:], accel(t, y[:, :3])], 1)
    out = np.empty((n + 1, *y.shape))
    out[0] = y
    slopes = [slope(t0, y)]
    for i in range(ORDER - 1):                      # the first steps by Runge and Kutta's method, each in three parts
        for j in range(3):
            t, g = times[i] + j * h / 3, h / 3
            a = slope(t, y)
            b = slope(t + g / 2, y + g / 2 * a)
            c = slope(t + g / 2, y + g / 2 * b)
            y = y + g / 6 * (a + 2 * b + 2 * c + slope(t + g, y + g * c))
        out[i + 1] = y
        slopes.insert(0, slope(times[i + 1], y))
    past = np.array(slopes)
    for i in range(ORDER - 1, n):
        guess = y + h * np.tensordot(PREDICT, past, 1)
        new = slope(times[i + 1], guess)
        past = np.concatenate([new[None], past[:-1]])
        y = y + h * np.tensordot(CORRECT, past, 1)
        past[0, :, :3] = y[:, 3:]                   # the corrected speed; the pull at the corrected place differs from the predicted one's by far less than matters
        out[i + 1] = y
    return times, np.concatenate([out[..., :3] @ q, out[..., 3:] @ q], 2)
