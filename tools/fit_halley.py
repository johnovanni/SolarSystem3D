"""Fits one ellipse to the places of Halley's Comet in JPL Horizons from 1985 to 2063, for ChangingOrbit.OfHalley.

  python tools/fit_halley.py

Asks JPL once, prints the figures and how far each set is from JPL's places, in AU. Needs numpy.
"""
import json, urllib.parse, urllib.request
import numpy as np

D, K = np.pi / 180, 0.01720209895
CATALOG = [0.575, 0.9679, 162.19 * D, 59.10 * D, 112.24 * D, 2446469.97]  # JPL's Small-Body Database, epoch 1968
YEARS = ((1910, 1950), (1950, 1985), (1985, 1987), (1987, 2026), (2026, 2061), (2061, 2063), (2063, 2099))


def places():
    q = {'format': 'json', 'COMMAND': "'DES=1P;CAP<1990;'", 'EPHEM_TYPE': 'VECTORS', 'CENTER': "'500@10'", 'REF_PLANE': 'ECLIPTIC', 'REF_SYSTEM': 'J2000', 'OUT_UNITS': 'AU-D', 'CSV_FORMAT': 'YES',
         'OBJ_DATA': 'NO', 'VEC_TABLE': '1', 'START_TIME': "'1900-01-01'", 'STOP_TIME': "'2100-01-01'", 'STEP_SIZE': "'2999'"}
    request = urllib.request.Request('https://ssd.jpl.nasa.gov/api/horizons.api?' + urllib.parse.urlencode(q), headers={'User-Agent': 'SolarSystem3D-tools'})
    text = json.load(urllib.request.urlopen(request, timeout=90))['result']
    rows = [line.split(',') for line in text[text.index('$$SOE') + 5:text.index('$$EOE')].strip().splitlines()]
    return np.array([float(r[0]) for r in rows]), np.array([[float(x) for x in r[2:5]] for r in rows])


def at(p, t):
    q, e, i, node, w, tp = p
    a = q / (1 - e)
    m = (K * a ** -1.5 * (t - tp) + np.pi) % (2 * np.pi) - np.pi
    low, high = np.full_like(m, -np.pi), np.full_like(m, np.pi)
    for _ in range(60):
        half = (low + high) / 2
        under = half - e * np.sin(half) < m
        low, high = np.where(under, half, low), np.where(under, high, half)
    x, y = a * (np.cos(half) - e), a * np.sqrt(1 - e * e) * np.sin(half)
    cn, sn, cw, sw, ci, si = np.cos(node), np.sin(node), np.cos(w), np.sin(w), np.cos(i), np.sin(i)
    return np.stack([x * (cn * cw - sn * sw * ci) - y * (cn * sw + sn * cw * ci), x * (sn * cw + cn * sw * ci) - y * (sn * sw - cn * cw * ci), x * sw * si + y * cw * si], 1)


def main():
    t, jpl = places()
    year = 2000 + (t - 2451545) / 365.25

    def tell(name, p):
        off = np.linalg.norm(at(p, t) - jpl, axis=1)
        print(f'{name:12}', '  '.join(f'{a}-{b}: {off[(year >= a) & (year < b)].max():.3f}' for a, b in YEARS))

    tell('catalog', CATALOG)
    use = (year >= 1985) & (year < 2063)
    weight = 1 / np.linalg.norm(jpl[use], axis=1)[:, None]
    p = np.array(CATALOG)
    miss = lambda p: ((at(p, t[use]) - jpl[use]) * weight).ravel()
    for _ in range(25):
        now = miss(p)
        slope = np.stack([(miss(p + np.eye(6)[k] * h) - now) / h for k, h in enumerate([1e-6, 1e-7, 1e-6, 1e-6, 1e-6, 1e-4])], 1)
        p = p - np.linalg.lstsq(slope, now, rcond=None)[0]
    tell('fitted', p)
    print(f'q {p[0]:.5f}  e {p[1]:.6f}  i {p[2] / D:.4f}  node {p[3] / D:.4f}  w {p[4] / D:.4f}  perihelion {p[5]:.4f}')


if __name__ == '__main__': main()
