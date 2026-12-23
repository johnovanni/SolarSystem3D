"""A spacecraft's path worked out under gravity near Earth and the Moon, for the missions whose paths were never published: Apollo and Chang'e (plan of stage 3D).

The pull of Earth (its center and its flattening, J2 to J4), of the Moon (GRAIL's field GRGM1200A, from NASA's PDS, to degree and order DEGREE, in the Moon's
principal axes as JPL's DE440 has them) and of the Sun. The places of the three come from DE440 by way of NAIF's toolkit. The steps are fourth-order Runge-Kutta,
as in build_mars_paths.fall, short enough that halving them moves the end by under 10 m (test_moon_gravity.py).

States are (km, km/s) in the J2000 ecliptic, as the other tools have them, from the center of Earth (399) or the Moon (301); times are seconds past J2000 TDB.

from_table reads a row of an Apollo mission report's "Trajectory Parameters": time from launch, latitude, longitude, height (nautical miles), speed (ft/s), the
angle of the path to the local horizon and its heading (degrees east of north), all "space-fixed": what the reports' own tables of definitions say. Its assumptions,
where the reports are silent, are in its notes.
"""
import functools, os

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_paths as base

EARTH, MOON, SUN = 399, 301, 10
DEGREE = 50
KM_PER_NMI, KM_PER_FOOT = 1.852, 0.0003048

GM_EARTH, GM_SUN = 398600.435436, 1.32712440041279419e11          # DE440
EARTH_KM, EARTH_FLATTENING = 6378.137, 1 / 298.257223563            # WGS84; the reports used Fischer's ellipsoid of 1960, within about 100 m of it
EARTH_J = {2: 1.0826359e-3, 3: -2.5324e-6, 4: -1.6198e-6}          # Earth's zonal terms (EGM2008, unnormalized)

FOLDER = os.path.join(base.CACHE, "moon-gravity")
FIELD = os.path.join(FOLDER, "gggrx_1200a_sha_head.tab")           # the first 1.5 MB of gggrx_1200a_sha.tab: degrees up to about 150
KERNELS = [os.path.join(cassini.KERNELS, cassini.LEAPS), os.path.join(base.CACHE, "mars-kernels", "de440s.bsp"),
           os.path.join(base.CACHE, "mars-kernels", "pck00011.tpc"), os.path.join(FOLDER, "moon_pa_de440_200625.bpc"), os.path.join(FOLDER, "moon_de440_250416.tf")]


@functools.lru_cache
def load():
    for k in KERNELS:
        sp.furnsh(k)
    return True


def et(utc):
    load()
    return sp.str2et(utc.replace("T", " ") + " UTC")


@functools.lru_cache
def field():
    """GRGM1200A to DEGREE: (GM, reference radius, C, S), fully normalized (geodesy 4-pi), in the Moon's principal axes."""
    lines = open(FIELD, encoding="ascii").read().splitlines()
    head = [float(x) for x in lines[0].split(",")[:2]]
    C, S = np.zeros((DEGREE + 1, DEGREE + 1)), np.zeros((DEGREE + 1, DEGREE + 1))
    for line in lines[1:]:
        parts = line.split(",")
        if len(parts) < 4:
            continue
        n, m = int(parts[0]), int(parts[1])
        if n > DEGREE:
            break
        C[n, m], S[n, m] = float(parts[2]), float(parts[3])
    C[0, 0] = 1.0
    return head[1], head[0], C, S


@functools.lru_cache
def _recursion():
    """The fixed numbers of the recursion, worked out once: the diagonal's factors, and a, b for P(n,m) = a s P(n-1,m) - b P(n-2,m), and k for the slope."""
    N = DEGREE + 1
    diag = np.ones(N + 1)
    diag[1] = np.sqrt(3.0)
    for m in range(2, N + 1):
        diag[m] = np.sqrt((2 * m + 1) / (2 * m))
    A, B, K = np.zeros((N + 1, N + 1)), np.zeros((N + 1, N + 1)), np.zeros((N + 1, N + 1))
    for n in range(2, N + 1):
        for m in range(0, n - 1):
            A[n, m] = np.sqrt((2 * n - 1) * (2 * n + 1) / ((n - m) * (n + m)))
            B[n, m] = np.sqrt((2 * n + 1) * (n + m - 1) * (n - m - 1) / ((n - m) * (n + m) * (2 * n - 3)))
    for n in range(0, N):
        for m in range(0, n + 1):
            K[n, m] = np.sqrt((n - m) * (n + m + 1) / (2.0 if m == 0 else 1.0))
    return diag, A, B, K, np.sqrt(2 * np.arange(N + 1) + 3.0)


def legendre(s, c):
    """Fully normalized associated Legendre functions of sin(latitude) s, with cos(latitude) c, and their slopes along the latitude, to DEGREE."""
    N = DEGREE
    diag, A, B, K, sub = _recursion()
    P = np.zeros((N + 2, N + 2))
    P[np.arange(N + 2), np.arange(N + 2)] = np.cumprod(diag * np.r_[1.0, np.full(N + 1, c)])
    for n in range(1, N + 2):
        P[n, n - 1] = sub[n - 1] * s * P[n - 1, n - 1]
        if n >= 2:
            P[n, :n - 1] = A[n, :n - 1] * s * P[n - 1, :n - 1] - B[n, :n - 1] * P[n - 2, :n - 1]
    m = np.arange(N + 1)
    dP = K[:N + 1, :N + 1] * P[:N + 1, 1:N + 2] - m[None, :] * (s / c) * P[:N + 1, :N + 1]
    return P[:N + 1, :N + 1], np.tril(dP)


def _sums(p):
    gm, R, C, S = field()
    r = np.linalg.norm(p)
    lat, lon = np.arcsin(p[2] / r), np.arctan2(p[1], p[0])
    P, dP = legendre(np.sin(lat), np.cos(lat))
    m = np.arange(DEGREE + 1)
    cos_m, sin_m = np.cos(m * lon), np.sin(m * lon)
    ratio = (R / r) ** np.arange(DEGREE + 1)
    term = C * cos_m + S * sin_m
    return gm, r, lat, lon, P, dP, m, term, ratio, C * sin_m - S * cos_m


def field_potential(p):
    """The Moon's potential at a place in its principal axes, km: GM/r (1 + the field's terms), km2/s2."""
    gm, r, lat, lon, P, dP, m, term, ratio, _ = _sums(p)
    return gm / r * (ratio[:, None] * P * term).sum()


def field_accel(p):
    """Its pull there, km/s2, in the same axes: the slope of field_potential."""
    gm, r, lat, lon, P, dP, m, term, ratio, cross = _sums(p)
    n = np.arange(DEGREE + 1)[:, None]
    du_dr = -gm / r ** 2 * ((n + 1) * ratio[:, None] * P * term).sum()
    du_dlat = gm / r * (ratio[:, None] * dP * term).sum()
    du_dlon = -gm / r * (ratio[:, None] * P * m[None, :] * cross).sum()
    up = np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)])
    north = np.array([-np.sin(lat) * np.cos(lon), -np.sin(lat) * np.sin(lon), np.cos(lat)])
    east = np.array([-np.sin(lon), np.cos(lon), 0.0])
    return du_dr * up + du_dlat / r * north + du_dlon / (r * np.cos(lat)) * east


ECLIPTIC = None


def to_equator():
    global ECLIPTIC
    if ECLIPTIC is None:
        load()
        ECLIPTIC = sp.pxform("ECLIPJ2000", "J2000", 0.0)
    return ECLIPTIC


def utc_days(t):
    """Days of UTC past J2000 at a time, as NAIF's toolkit counts them. build_apollo_paths puts the app's own count before 1972 in its place."""
    load()
    return (t - sp.deltet(t, "ET")) / 86400


def _turned(axis, degrees):
    """The axes turned about one of them, as in Meeus: a matrix from the old axes to the new."""
    c, s = np.cos(np.radians(degrees)), np.sin(np.radians(degrees))
    return np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]]) if axis == 1 else np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]])


def earth_turn(t):
    """The turn from the axes that turn with Earth to J2000's equator, as the app turns it (AstroCore's EarthRotationModel: precession and Greenwich mean sidereal time, Meeus
    21.2 and 12.4, UT1 taken as UTC). SPICE's IAU_EARTH, which the Apollo paths were first made with, is 0.07 to 0.08 degrees behind it: 7 to 9 km on the ground, and up to
    440 km for a row printed on the way to the Moon (SS-023, inconsistency 119)."""
    c = t / 86400 / 36525
    zeta, z, theta = 2306.2181 * c + 0.30188 * c ** 2 + 0.017998 * c ** 3, 2306.2181 * c + 1.09468 * c ** 2 + 0.018203 * c ** 3, 2004.3109 * c - 0.42665 * c ** 2 - 0.041833 * c ** 3
    precession = _turned(2, -z / 3600) @ _turned(1, theta / 3600) @ _turned(2, -zeta / 3600)
    d = utc_days(t)
    sidereal = 280.46061837 + 360.98564736629 * d + 0.000387933 * (d / 36525) ** 2 - (d / 36525) ** 3 / 38710000
    return (_turned(2, sidereal) @ precession).T


def _from(center, body, t):
    return sp.spkpos(str(body), t, "J2000", "NONE", str(center))[0]


def pull(center):
    """The acceleration of a craft from a center, J2000 equator, as a function of (time, km)."""
    load()
    other = MOON if center == EARTH else EARTH
    gm_other = field()[0] if other == MOON else GM_EARTH

    def third(d_body, km, gm):
        to = d_body - km
        return gm * (to / np.linalg.norm(to) ** 3 - d_body / np.linalg.norm(d_body) ** 3)

    def accel(t, km):
        if center == MOON:
            turn = sp.pxform("J2000", "MOON_PA", t)
            a = turn.T @ field_accel(turn @ km)
        else:
            pole = sp.pxform("IAU_EARTH", "J2000", t)[:, 2]
            r = np.linalg.norm(km)
            a = -GM_EARTH * km / r ** 3 + zonal(km, pole, r)
        return a + third(_from(center, other, t), km, gm_other) + third(_from(center, SUN, t), km, GM_SUN)
    return accel


def zonal(km, pole, r):
    """Earth's J2 to J4, km/s2: the gradient of -GM/r sum Jn (R/r)^n Pn(sin latitude)."""
    s = km @ pole / r
    up = km / r
    a = np.zeros(3)
    for n, j in EARTH_J.items():
        Pn = np.polynomial.legendre.Legendre.basis(n)
        dPn = Pn.deriv()
        f = GM_EARTH * j * EARTH_KM ** n / r ** (n + 2)
        a += f * ((n + 1) * Pn(s) * up - dPn(s) * (pole - s * up))
    return a


def fall(accel, t, state, end, part=0.01):
    """Moves (km, km/s) to another time, forward or back, by fourth-order Runge-Kutta: steps of 'part' of the time to go round the center at that distance and speed."""
    state = np.asarray(state, float)
    change = lambda t, y: np.r_[y[3:], accel(t, y[:3])]
    while abs(end - t) > 1e-6:
        step = np.copysign(min(abs(end - t), max(0.5, part * np.linalg.norm(state[:3]) / np.linalg.norm(state[3:]))), end - t)
        a = change(t, state)
        b = change(t + step / 2, state + step / 2 * a)
        c = change(t + step / 2, state + step / 2 * b)
        d = change(t + step, state + step * c)
        t, state = t + step, state + step / 6 * (a + 2 * b + 2 * c + d)
    return state


def follow(t0, state, t1, center, part=0.01):
    """A state (km, km/s, J2000 ecliptic, from 'center': EARTH or MOON) moved from t0 to t1 (seconds past J2000 TDB) under gravity alone."""
    q = to_equator()
    eq = np.r_[q @ state[:3], q @ state[3:]]
    out = fall(pull(center), t0, eq, t1, part)
    return np.r_[q.T @ out[:3], q.T @ out[3:]]


# ---- the rows of an Apollo report

def angle(text):
    """'9.98 N', '164.84 W', '11:59 S' (degrees:minutes): degrees, north and east positive."""
    value, side = text.split()
    deg = float(value.split(":")[0]) + float(value.split(":")[1]) / 60 if ":" in value else float(value)
    return -deg if side in ("S", "W") else deg


def seconds_of(get):
    h, m, s = get.split(":")
    return int(h) * 3600 + int(m) * 60 + float(s)


def from_table(row, body, range_zero_utc, site_radius_km=None, moon_north=False):
    """A report's row as (time, state): row has get ('h:mm:ss.s' from range zero), lat, lon, alt_nmi, v_fps, fpa, hdg.
    Assumed where the reports are silent: on Earth, the latitude is geodetic and the height is above the ellipsoid (WGS84 for Fischer's); its axes are earth_turn's.
    On the Moon, the latitude and longitude are on the Moon's own grid (MOON_ME, DE440) and the height is above a ball through the landing site (site_radius_km), as
    the reports define them. The speed and angles are space-fixed: the angle up from the plane square to the line from the center, the heading east of north in that
    plane. North is toward Earth's pole on Earth AND on the Moon: the reports' axes at the Moon were parallel to Earth's equator. Measured 2026-12-21 on Apollo 11
    (measure_moon_method.py): with the Moon's own north the coast home from the Moon misses the next row by 25,207 km, with Earth's by 538 km; and an orbit along the
    lunar equator, going west, has the heading of about -65 degrees that the tables print, not -90. Earth's pole of J2000 is taken; that of 1969 is 0.2 degrees off it.
    moon_north: at the Moon, north is the Moon's own pole instead (Apollo 16 and 17: measured 2026-12-21, a coast from Apollo 16's SIM door jettison to its lunar
    orbit insertion needs 0.3 m/s with the Moon's north and 62 m/s with Earth's)."""
    load()
    t = et(range_zero_utc) + seconds_of(row["get"])
    lat, lon, height = np.radians(angle(row["lat"])), np.radians(angle(row["lon"])), row["alt_nmi"] * KM_PER_NMI
    if body == EARTH:
        fixed, turn = sp.georec(lon, lat, height, EARTH_KM, EARTH_FLATTENING), earth_turn(t)
    else:
        r = (site_radius_km or 1737.4) + height
        fixed, turn = r * np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)]), sp.pxform("MOON_ME", "J2000", t)
    km = turn @ fixed
    up = km / np.linalg.norm(km)
    pole = np.array([0.0, 0.0, 1.0])  # Earth's (J2000), also at the Moon
    if moon_north and body != EARTH:
        pole = sp.pxform("MOON_ME", "J2000", t) @ pole
    east = np.cross(pole, up)
    east /= np.linalg.norm(east)
    north = np.cross(up, east)
    g, h = np.radians(row["fpa"]), np.radians(row["hdg"])
    v = row["v_fps"] * KM_PER_FOOT * (np.sin(g) * up + np.cos(g) * (np.cos(h) * north + np.sin(h) * east))
    q = to_equator()
    return t, np.r_[q.T @ km, q.T @ v]


def geodetic_height(km_ecliptic, t):
    """Height above Earth's ellipsoid of a place from its center, J2000 ecliptic, km."""
    load()
    fixed = earth_turn(t).T @ (to_equator() @ km_ecliptic)
    return sp.recgeo(fixed, EARTH_KM, EARTH_FLATTENING)[2]
