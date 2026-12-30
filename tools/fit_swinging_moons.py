"""Fits the orbits of Io, Europa, Mimas, Tethys and Titan to JPL Horizons, 1950 to 2050, and writes them into satellites.tsv.

  python tools/fit_swinging_moons.py src/SolarSystem3D.Core/Data/Embedded/satellites.tsv [Horizons ids, or all]

Mimas and Tethys pull at each other (two turns of Tethys take as long as four of Mimas), and each swings slowly ahead of its even motion and behind it: Mimas by some 44 degrees in about 70 years. So these two
get three more figures: swing_deg, swing_yr and swing_phase_deg, for a mean anomaly of M + n t + swing sin(phase + 360 t / swing_yr). For Titan JPL's table has the long axis of the orbit in another direction
than Horizons has it, and it is only fitted anew. Io and Europa pull at each other and at Ganymede in step, which turns the long axes of their orbits backward; JPL's table gives only how long a turn takes. The model is that of KeplerOrbit.ForSatellite; the plane that JPL's table gives stays. Needs numpy and the internet.
"""
import json, sys, urllib.parse, urllib.request
import numpy as np
from fit_outer_moons import D, TAU, at, frame

AU = 149597870.7
YEAR = 365.25
SWINGS = {'501': None, '502': None, '601': (-43.6, 70.6), '603': (2.1, 70.6), '606': None}
NEW = ['swing_deg', 'swing_yr', 'swing_phase_deg']


def places(moon):
    q = {'format': 'json', 'COMMAND': f"'{moon}'", 'OBJ_DATA': 'NO', 'EPHEM_TYPE': 'VECTORS', 'CENTER': f"'500@{moon[0]}99'", 'REF_PLANE': 'ECLIPTIC', 'START_TIME': '1950-01-01', 'STOP_TIME': '2050-01-01',
         'STEP_SIZE': '1201', 'VEC_TABLE': '1', 'OUT_UNITS': 'AU-D', 'CSV_FORMAT': 'YES'}
    request = urllib.request.Request('https://ssd.jpl.nasa.gov/api/horizons.api?' + urllib.parse.urlencode(q), headers={'User-Agent': 'SolarSystem3D-tools'})
    text = json.load(urllib.request.urlopen(request, timeout=60))['result']
    rows = [line.split(',') for line in text.split('$$SOE')[1].split('$$EOE')[0].strip().splitlines()]
    return np.array([float(r[0]) for r in rows]), np.array([[float(v) for v in r[2:5]] for r in rows])


def model(p, dt):
    """p: a, e, i, node, w, M, n, node rate, w rate, and for a moon that swings: sine part, cosine part, turns of the swing a day."""
    swing = p[9] * np.sin(p[11] * dt) + p[10] * np.cos(p[11] * dt) if len(p) > 9 else 0
    return at([*p[:5], p[5] + swing, *p[6:9]], dt)


def fit(p, dt, x):
    size = np.array([p[0], 1, 1, 1, 1, 1, 1 / 36525, 1 / 36525, 1 / 36525, 1, 1, 1 / 36525][:len(p)])
    p, damping = np.array(p, float), 1e-3
    miss = (model(p, dt) - x).ravel()
    for _ in range(300):
        J = np.stack([((model(p + 1e-6 * size * (np.arange(len(p)) == k), dt) - x).ravel() - miss) / 1e-6 for k in range(len(p))], 1)
        A, b = J.T @ J, J.T @ miss
        step = -np.linalg.solve(A + damping * np.diag(np.diag(A)), b) * size
        new = (model(p + step, dt) - x).ravel()
        if new @ new < miss @ miss and abs((p + step)[0] / size[0] - 1) < 0.1 and abs((p + step)[1]) < 0.2:  # not off to an orbit that is none of this moon's
            done = miss @ miss - new @ new < 1e-12 * (miss @ miss)
            p, miss, damping = p + step, new, max(damping / 5, 1e-12)
            if done: break
        else:
            damping *= 5
            if damping > 1e9: break
    return p


def main(path, only):
    text = open(path, encoding='utf8', newline='').read()
    end = '\r\n' if '\r\n' in text else '\n'
    lines = text.rstrip('\r\n').split(end)
    header = lines[1].split('\t')
    if 'swing_deg' not in header: header += NEW
    lines[1] = '\t'.join(header)
    said = '; Io, Europa, Mimas, Tethys and Titan fitted by tools/fit_swinging_moons.py'
    if said not in lines[0]: lines[0] = lines[0].split('; Mimas, Tethys and Titan fitted')[0] + said
    for k, line in enumerate(lines[2:], 2):
        moon = line.split('\t')[0]
        if moon not in (only or SWINGS): continue
        r = dict(zip(header, line.split('\t')))
        jd, x = places(moon)
        dt = jd - float(r['epoch_jd'])
        x = x @ frame(float(r['pole_ra']), float(r['pole_dec']))
        g = lambda name: float(r[name])
        start = [g('a_km') / AU, max(g('e'), 1e-3), max(g('i_deg'), 0.05) * D, g('node_deg') * D, g('w_deg') * D, g('M_fit_deg') * D, g('n_fit_deg_d') * D, -TAU / ((g('Pnode_yr') or 7.4) * YEAR), TAU / (g('Papsis_yr') * YEAR) if g('Papsis_yr') else 0]
        best = None
        for direction in np.arange(0, 360, 90) * D:  # the long axis from four directions, the swing from four phases, and the axis turning either way
            for phase, turns in [(ph, 1) for ph in np.arange(0, 360, 90) * D] if SWINGS[moon] else [(0, 1), (0, -1)]:
                p = list(start)
                p[8], p[6] = p[8] * turns, p[6] + p[8] * (1 - turns)
                if not g('Pnode_yr'): p[8] -= p[7]  # the axis is counted from the node, which stood still in the table
                p[4], p[5] = p[4] + direction, p[5] - direction
                if SWINGS[moon]:
                    amount, years = SWINGS[moon]
                    rate = TAU / (years * YEAR)
                    p += [amount * D * np.cos(phase), amount * D * np.sin(phase), rate]
                    # The even motion that goes with this swing, by the angles left over
                    q = model(p, dt)
                    left = np.unwrap(np.arctan2(x[:, 1], x[:, 0]) - np.arctan2(q[:, 1], q[:, 0]))
                    slope, first = np.polyfit(dt, left, 1)
                    p[5], p[6] = p[5] + first, p[6] + slope
                p = fit(p, dt, x)
                miss = np.linalg.norm(model(p, dt) - x, axis=1) / p[0] / D
                if best is None or miss @ miss < best[1] @ best[1]: best = p, miss
        p, miss = best
        if p[1] < 0: p[1], p[4], p[5] = -p[1], p[4] + np.pi, p[5] + np.pi
        if p[2] < 0: p[2], p[3], p[4] = -p[2], p[3] + np.pi, p[4] + np.pi
        assert np.allclose(np.linalg.norm(model(p, dt) - x, axis=1) / p[0] / D, miss, atol=1e-6)
        if p[1] < 1e-4: p[1], p[4], p[5], p[6], p[8] = 0, 0, p[5] + p[4], p[6] + p[8], 1e-30  # a circle has no long axis
        print(f"{r['name']}: middle {np.median(miss):.2f}, worst {miss.max():.2f} degrees; a {p[0] * AU:.0f} km, e {p[1]:.5f}, i {p[2] / D:.3f}, long axis once in {TAU / p[8] / YEAR:.6g} years, node in {-TAU / p[7] / YEAR:.3f}")
        r |= {'a_km': f'{p[0] * AU:.0f}.', 'e': f'{p[1]:.5f}', 'i_deg': f'{p[2] / D:.3f}', 'node_deg': f'{p[3] / D % 360:.2f}', 'w_deg': f'{p[4] / D % 360:.2f}', 'Papsis_yr': f'{TAU / p[8] / YEAR:.7f}' if p[1] else '0.000',
              'Pnode_yr': f'{-TAU / p[7] / YEAR:.7f}', 'M_fit_deg': f'{p[5] / D % 360:.5f}', 'n_fit_deg_d': f'{p[6] / D:.9f}'}
        if SWINGS[moon]:
            swing, phase, years = np.hypot(p[9], p[10]) / D, np.arctan2(p[10], p[9]) / D % 360, TAU / p[11] / YEAR
            r |= dict(zip(NEW, (f'{swing:.3f}', f'{years:.3f}', f'{phase:.2f}')))
            print(f'  swing {swing:.2f} degrees in {years:.2f} years, phase {phase:.1f}')
        lines[k] = '\t'.join(r.get(h, '') for h in header).rstrip('\t')
    open(path, 'w', encoding='utf8', newline='').write(end.join(lines) + end)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
