"""Fits the orbits of the outer moons, and of Pluto's four small ones, to JPL Horizons, and writes them into satellites.tsv.

  python tools/fetch_moon_places.py src/SolarSystem3D.Core/Data/Embedded/satellites.tsv <folder>
  python tools/fit_outer_moons.py src/SolarSystem3D.Core/Data/Embedded/satellites.tsv <folder>

The model is that of KeplerOrbit.ForSatellite: an ellipse whose node and long axis turn evenly. All nine figures are fitted to the places from 1950 to 2050. The Sun pulls hard at these moons, so
what is left is up to some tens of degrees for a few of them. Columns: a, e, w, i, node, Papsis, Pnode, M_fit and n_fit are fitted; M and P stay as in JPL's table, except the period where that
contradicts Horizons by more than 5%. Writes a report beside the places. Needs numpy.
"""
import os, sys
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
from multiprocessing import Pool
import numpy as np

D = np.pi / 180
TAU = 2 * np.pi
EPS = 23.4392911 * D
PLUTO = (132.993, -6.163)


def frame(ra, dec):
    a, d = ra * D, dec * D
    pole = np.array([np.cos(d) * np.cos(a), np.cos(d) * np.sin(a), np.sin(d)])
    node = np.array([-np.sin(a), np.cos(a), 0])
    c = np.stack([node, np.cross(pole, node), pole], 1)
    x = np.array([[1, 0, 0], [0, np.cos(EPS), np.sin(EPS)], [0, -np.sin(EPS), np.cos(EPS)]])
    return x @ c


def anomaly(m, e):
    m = (m + np.pi) % TAU - np.pi
    x = m + e * np.sin(m) / (1 - np.sin(m + e) + np.sin(m))
    for _ in range(12): x = x - (x - e * np.sin(x) - m) / (1 - e * np.cos(x))
    return x


def at(p, dt):
    """p: a, e, i, node, w, M, n, node rate, w rate."""
    a, e, i, node, w, m, n, dnode, dw = p
    x = anomaly(m + n * dt, e)
    u, v = a * (np.cos(x) - e), a * np.sqrt(1 - e * e) * np.sin(x)
    node, w = node + dnode * dt, w + dw * dt
    cn, sn, cw, sw, ci, si = np.cos(node), np.sin(node), np.cos(w), np.sin(w), np.cos(i), np.sin(i)
    return np.stack([u * (cn * cw - sn * sw * ci) - v * (cn * sw + sn * cw * ci), u * (sn * cw + cn * sw * ci) - v * (sn * sw - cn * cw * ci), u * sw * si + v * cw * si], -1)


def slope(t, angle):
    """Even turning: the start and the rate of an angle that is known at some dates only, by trying rates."""
    rates = np.linspace(-TAU / 1500, TAU / 1500, 6001)
    sums = np.exp(1j * (angle[None, :] - rates[:, None] * t[None, :])).mean(1)
    k = np.abs(sums).argmax()
    return np.angle(sums[k]), rates[k]


def first(dt, x, period, low=0.8, high=1.25):
    """A first set of figures from the places alone: the plane and the ellipse of one turn after another."""
    r = np.linalg.norm(x, axis=1)
    pieces = max(14, int(np.ceil(1.05 * period / (dt[1] - dt[0]))))
    when, node = [], []
    for k in range(0, len(dt) - pieces, max(1, pieces // 3)):
        s = slice(k, k + pieces)
        normal = np.linalg.svd(x[s] / r[s, None])[2][2]
        when.append(dt[s].mean()); node.append(normal)  # which way round it goes is found below
    normals = np.array(node)
    for k in range(1, len(normals)):
        if normals[k] @ normals[k - 1] < 0: normals[k] = -normals[k]
    best = None
    for sign in (1, -1):
        i = np.arccos(np.clip(sign * normals[:, 2], -1, 1)); nodes = np.arctan2(sign * normals[:, 0], -sign * normals[:, 1])
        axis, ecc, size, w0 = [], [], [], np.array(when)
        for j, k in enumerate(range(0, len(dt) - pieces, max(1, pieces // 3))):
            s = slice(k, k + pieces)
            cn, sn, ci, si = np.cos(nodes[j]), np.sin(nodes[j]), np.cos(i[j]), np.sin(i[j])
            u = x[s] @ np.array([cn, sn, 0]); v = x[s] @ np.array([-sn * ci, cn * ci, si])
            th = np.arctan2(v, u)
            A, B, C = np.linalg.lstsq(np.stack([np.ones_like(th), np.cos(th), np.sin(th)], 1), 1 / np.hypot(u, v), rcond=None)[0]
            e = min(np.hypot(B, C) / A, 0.95); ecc.append(e); axis.append(np.arctan2(C, B)); size.append(1 / A / (1 - e * e))
        node0, dnode = slope(w0, nodes); ax0, dax = slope(w0, np.array(axis))
        e, a, inc = np.median(ecc), np.median(size), np.median(i)
        # the mean anomaly at each date, and the rate that fits it best near the period
        n1, w1 = node0 + dnode * dt, ax0 + dax * dt
        u = x[:, 0] * np.cos(n1) + x[:, 1] * np.sin(n1); v = (-x[:, 0] * np.sin(n1) + x[:, 1] * np.cos(n1)) * np.cos(inc) + x[:, 2] * np.sin(inc)
        nu = np.arctan2(v, u) - w1
        E = 2 * np.arctan(np.sqrt((1 - e) / (1 + e)) * np.tan(nu / 2)); M = E - e * np.sin(E)
        rates = TAU / period * np.linspace(low, high, 40001)
        sums = np.concatenate([np.exp(1j * (M[None, ::3] - q[:, None] * dt[None, ::3])).mean(1) for q in np.array_split(rates, 40)])
        k = np.abs(sums).argmax()
        if best is None or np.abs(sums[k]) > best[0]: best = (np.abs(sums[k]), [a, e, inc, node0, ax0, np.angle(sums[k]), rates[k], dnode, dax])
    return np.array(best[1])


def refine(p, dt, x):
    r = np.linalg.norm(x, axis=1)[:, None]
    span = np.abs(dt).max()
    steps = np.array([p[0] * 1e-6, 1e-6, 1e-6, 1e-6, 1e-6, 1e-6, 1e-6 / span, 1e-6 / span, 1e-6 / span])
    miss = lambda p: ((at(p, dt) - x) / r).ravel()
    now, damp = miss(p), 1e-3
    for _ in range(80):
        J = np.stack([(miss(p + np.eye(9)[k] * steps[k]) - now) / steps[k] for k in range(9)], 1) * (steps * 1e6)
        H, g = J.T @ J, J.T @ now
        for _ in range(8):
            q = p - np.linalg.solve(H + damp * np.diag(np.diag(H) + 1e-12), g) * steps * 1e6
            q[1] = np.clip(q[1], 1e-6, 0.95)
            then = miss(q)
            if then @ then < now @ now: break
            damp *= 6
        else: break
        done = now @ now - then @ then < 1e-9 * (now @ now)
        p, now, damp = q, then, damp / 4
        if done: break
    return p, now @ now


def off(p, dt, x):
    y = at(p, dt)
    c = np.linalg.norm(np.cross(y, x), axis=1); return np.degrees(np.arctan2(c, (y * x).sum(1)))


def as_in_app(r, retrograde_axis_backward=False):
    f = lambda k: float(r[k] or 0)
    rate = lambda years: TAU / (years * 365.25) if years else 0.0
    dnode, dw = -rate(f('Pnode_yr')), rate(f('Papsis_yr'))
    if f('i_deg') > 90: dnode, dw = -dnode, -dw if retrograde_axis_backward else dw
    return np.array([f('a_km'), f('e'), f('i_deg') * D, f('node_deg') * D, f('w_deg') * D, f('M_fit_deg') * D, f('n_fit_deg_d') * D, dnode, dw])


def fitted(job):
    """The figures for one moon, and its line of the report."""
    r, file = job
    data = np.loadtxt(file)
    dt, x = data[:, 0] - float(r['epoch_jd']), data[:, 1:]
    if r['frame'].lower() == 'equatorial': x = x @ frame(*PLUTO)
    elif r['frame'].lower() == 'laplace': x = x @ frame(float(r['pole_ra']), float(r['pole_dec']))
    use = data[:, 0] < 2469807.5
    old, period = as_in_app(r, True), float(r['P_days'])
    starts = [as_in_app(r)]
    if r['planet'] != 'Pluto': starts.append(first(dt[use], x[use], period))
    found = [refine(s, dt[use], x[use]) for s in starts]
    p, miss = min(found, key=lambda f: f[1])
    if np.sqrt(miss / use.sum()) > 0.35 and r['planet'] != 'Pluto':  # JPL's table and Horizons do not agree about it
        found += [refine(first(dt[use], x[use], period * k, 0.75, 1.35), dt[use], x[use]) for k in (0.6, 1, 1.7, 2.6)]
        p, miss = min(found, key=lambda f: f[1])
    was, now, later = off(old, dt[use], x[use]), off(p, dt[use], x[use]), off(p, dt, x)
    retro = p[2] > np.pi / 2
    turn = TAU / (p[6] + p[8] + (-p[7] if retro else p[7]))
    line = (f"{r['id']}\t{r['planet']}\t{r['name']}\t{np.sqrt((was ** 2).mean()):.2f}\t{was.max():.1f}\t{np.sqrt((now ** 2).mean()):.2f}\t{now.max():.1f}\t{later.max():.1f}"
            f"\t{r['P_days']}\t{turn:.3f}\t{p[1]:.3f}\t{p[2] / D:.1f}\t{np.sqrt(miss / use.sum()):.3f}")
    years = lambda rate: f'{TAU / rate / 365.25:.3f}' if abs(rate) > 1e-12 else ''
    new = dict(a_km=f'{p[0]:.0f}.', e=f'{p[1]:.4f}', i_deg=f'{p[2] / D:.3f}', node_deg=f'{p[3] / D % 360:.3f}', w_deg=f'{p[4] / D % 360:.3f}', Papsis_yr=years(p[8]),
               Pnode_yr=years(p[7] if retro else -p[7]), M_fit_deg=f'{p[5] / D % 360:.5f}', n_fit_deg_d=f'{p[6] / D:.9f}')
    if abs(period / turn - 1) > 0.05: new['P_days'] = f'{turn:.2f}'
    return r['id'], new, line


def main(table, folder, write=True):
    lines = open(table, encoding='utf8', newline='').read().split('\n')
    end = '\r' if lines[1].endswith('\r') else ''
    header = lines[1].rstrip('\r').split('\t')
    rows = {k: dict(zip(header, l.rstrip('\r').split('\t'))) for k, l in enumerate(lines) if k > 1 and l.count('\t') == len(header) - 1}
    jobs = [(r, os.path.join(folder, r['id'] + '.txt')) for r in rows.values()]
    jobs = [j for j in jobs if os.path.exists(j[1])]
    with Pool(max(1, (os.cpu_count() or 2) - 2)) as pool: found = {i: (new, line) for i, new, line in pool.imap_unordered(fitted, jobs)}
    with open(os.path.join(folder, 'report.tsv'), 'w', encoding='utf8') as report:
        print('id\tplanet\tname\told rms\told max\tnew rms\tnew max\tto 2100\tJPL period\tfitted\te\ti\tmiss', file=report)
        for r, _ in jobs: print(found[r['id']][1], file=report)
    if not write: return
    for k, r in rows.items():
        if r['id'] in found: lines[k] = '\t'.join({**r, **found[r['id']][0]}[h] for h in header) + end
    note = '; outer moons fitted by tools/fit_outer_moons.py'
    if note not in lines[0]: lines[0] = lines[0].rstrip('\r') + note + end
    open(table, 'w', encoding='utf8', newline='').write('\n'.join(lines))


if __name__ == '__main__': main(*sys.argv[1:3], write='--try' not in sys.argv)
