"""How far off a path worked out by moon_gravity.py is: the measurements of Task 5 of the plan of stage 3D, written to tools/missions/moon-method.json.

Run from the repository root:  tools/missions/.cache/venv/Scripts/python tools/missions/measure_moon_method.py

A  From a tracked place and speed, followed with no burn between, against the tracked path after 1 hour, 6 hours and a day.
B  The rounding of a report's row: each of its numbers moved by half its last printed digit, followed to the next row.
C  Apollo 11's and 13's tables from row to row where no burn lies between: the miss at the next row, and the gap where the two meet halfway.
D  Chang'e's way, tried on Chandrayaan-3: the orbit before the landing built from its published sizes, the landing site and the time the descent began, its tilt
   taken to cross the pole (a polar orbit, as published) through the site; against the tracked path over the day before.
"""
import json, os

import numpy as np
import spiceypy as sp

import build_moon_paths as bm
import moon_gravity as mg
from build_paths import seconds
from small_worlds import utc_text

OUT = os.path.join(os.path.dirname(__file__), "moon-method.json")
HOURS = (1, 6, 24, 48)


def km(a, b):
    return float(np.linalg.norm(np.asarray(a)[:3] - np.asarray(b)[:3]))


# ---- A

def tracked_horizons(chain, name, center):
    s = chain.sampled(name)
    return lambda t: np.r_[s.at([t])[0], (s.at([t + 0.5])[0] - s.at([t - 0.5])[0])]


def apollo15():
    path = os.path.join(mg.FOLDER, "apollo15-1.bsp")
    sp.furnsh(path)
    return lambda t: np.array(sp.spkgeo(-915, t, "ECLIPJ2000", 301)[0])


def case_a(name, at, start, center, hours=HOURS):
    t0 = seconds(start)
    s0 = at(t0)
    rows, state, t = [], s0, t0
    for h in hours:
        state = mg.follow(t, state, t0 + h * 3600, center)
        t = t0 + h * 3600
        rows.append(dict(hours=h, km=round(km(state, at(t)), 3), heightKm=round(float(np.linalg.norm(state[:3])) - 1737.4, 1)))
    print(f"A  {name:44} " + "  ".join(f"{r['hours']:>2} h {r['km']:9.3f} km" for r in rows), flush=True)
    return dict(case=name, start=start, center=center, after=rows)


def measure_a():
    g = bm.Grail()
    ebb = g.craft(g.EBB)
    moon_name = next(n for n, c, *_ in ebb.SAMPLES if c == 301)
    c3 = bm.Chandrayaan3().module()
    c3_name = next(n for n, c, *_ in c3.SAMPLES if c == 301)
    a2 = bm.Artemis2().orion()
    a2_name = next(n for n, c, *_ in a2.SAMPLES if c == 301)
    sp.furnsh(os.path.join(mg.FOLDER, "apollo15-1.bsp"))
    grail = tracked_horizons(ebb, moon_name, 301)
    return [case_a("Apollo 15 command module, about 110 km (NAIF, Konopliv)", apollo15(), "1971-07-30T21:00:00", mg.MOON, (1, 6, 24)),
            case_a("GRAIL Ebb, primary mission, about 55 km (JPL navigation)", grail, "2012-04-01T00:00:00", mg.MOON),
            case_a("GRAIL Ebb, between the missions, about 89 km", grail, "2012-06-01T00:00:00", mg.MOON),
            case_a("GRAIL Ebb, extended mission, about 23 km", grail, "2012-10-15T00:00:00", mg.MOON),
            case_a("Chandrayaan-3 module, about 150 km (ISRO/JPL)", tracked_horizons(c3, c3_name, 301), "2023-08-25T00:00:00", mg.MOON),
            case_a("Artemis II, around the far side (NASA/JPL)", tracked_horizons(a2, a2_name, 301), "2026-04-06T06:00:00", mg.MOON, (1, 6, 24))]


# ---- the Apollo rows (docs/research/2026-12-21-apollo-trajectory-notes.md, as transcribed there)

A11 = ("1969-07-16T13:32:00", 1735.40, [   # range zero; the landing site's radius, 937.04 n mi (TRW report of 1970, Table 7.11)
    ("MCC-1 cut", "E", "26:45:01.8", "6.00 N", "11.17 W", 109477.2, 5010.0, 76.88, 120.87),
    ("LOI ign", "M", "75:49:50.4", "1.57 S", "169.58 W", 86.7, 8250.0, -9.99, -62.80),
    ("LOI cut", "M", "75:55:48.0", "0.16 N", "167.13 E", 60.1, 5479.0, -0.20, -66.89),
    ("LOC ign", "M", "80:11:36.8", "0.02 S", "170.09 E", 61.8, 5477.3, -0.49, -66.55),
    ("LOC cut", "M", "80:11:53.5", "0.02 S", "169.16 E", 61.6, 5338.3, 0.32, -66.77),
    ("Undocking", "M", "100:12:00.0", "1.11 N", "116.21 E", 62.9, 5333.8, 0.16, -89.13),
    ("TEI cut", "M", "135:26:13.7", "0.50 N", "154.02 E", 58.1, 8589.0, 5.13, -62.60),
    ("MCC-2 ign", "E", "150:29:57.4", "13.16 S", "37.79 W", 169087.2, 4075.0, -80.34, 129.30),
    ("MCC-2 cut", "E", "150:30:07.4", "13.16 S", "37.83 W", 169080.6, 4074.0, -80.41, 129.30),
    ("CM/SM separation", "E", "194:49:12.7", "35.09 S", "122.54 E", 1778.3, 29615.5, -35.26, 69.27)])
A11_PAIRS = [("MCC-1 cut", "LOI ign"), ("LOI cut", "LOC ign"), ("LOC cut", "Undocking"), ("TEI cut", "MCC-2 ign"), ("MCC-2 cut", "CM/SM separation")]

A13 = ("1970-04-11T19:13:00", 1737.4, [   # no landing: the Moon's mean radius
    ("TLI", "E", "2:41:47.2", "8.92 S", "167.21 E", 182.45, 35538.4, 7.635, 59.318),
    ("MCC-1 ign", "E", "30:40:49.6", "22.93 N", "101.85 W", 121381.93, 4682.5, 77.464, 112.843),
    ("MCC-1 cut", "E", "30:40:53.1", "22.80 N", "101.86 W", 121385.43, 4685.6, 77.743, 112.751),
    ("MCC-2 ign", "E", "61:29:43.5", "20.85 N", "159.70 E", 188371.38, 3065.8, 79.364, 115.464),
    ("MCC-2 cut", "E", "61:30:17.7", "20.74 N", "159.56 E", 188393.19, 3093.2, 79.934, 116.54),
    ("TEI ign", "M", "79:27:39.0", "3.73 N", "65.46 E", 5465.26, 4547.7, 72.645, -116.308),
    ("TEI cut", "M", "79:32:02.8", "3.62 N", "64.77 E", 5658.68, 5020.2, 64.784, -117.886),
    ("MCC-3 ign", "E", "105:18:28.0", "19.63 N", "136.84 W", 152224.32, 4457.8, -79.673, 114.134),
    ("MCC-3 cut", "E", "105:18:42.0", "19.50 N", "136.90 W", 152215.52, 4456.6, -79.765, 114.242),
    ("MCC-4 ign", "E", "137:39:51.5", "11.35 N", "113.39 E", 37808.58, 10109.1, -72.369, 118.663)])
A13_PAIRS = [("MCC-1 cut", "MCC-2 ign"), ("MCC-2 cut", "TEI ign"), ("TEI cut", "MCC-3 ign"), ("MCC-3 cut", "MCC-4 ign")]


def row(table, name):
    zero, radius, rows = table
    r = next(x for x in rows if x[0] == name)
    t, state = mg.from_table(dict(get=r[2], lat=r[3], lon=r[4], alt_nmi=r[5], v_fps=r[6], fpa=r[7], hdg=r[8]),
                             mg.EARTH if r[1] == "E" else mg.MOON, zero, radius)
    return t, state, mg.EARTH if r[1] == "E" else mg.MOON


def moved(state, t, from_center, to_center):
    """A state from one center to another, J2000 ecliptic."""
    if from_center == to_center:
        return state
    d = sp.spkezr(str(from_center), t, "ECLIPJ2000", "NONE", str(to_center))[0]
    return state + d


def shoot(ta, sa, ca, tb, place_b, cb, tries=12):
    """The speed at the first row that takes the path from its place to the next row's place at that row's time, by Newton's method from the printed speed:
    (the speed, the change from the printed one in m/s), or (None, None) if it does not converge."""
    v = sa[3:].copy()
    for _ in range(tries):
        end = lambda w: moved(mg.follow(ta, np.r_[sa[:3], w], tb, ca), tb, ca, cb)[:3]
        miss = place_b[:3] - end(v)
        if np.linalg.norm(miss) < 0.01:
            return v, 1000 * float(np.linalg.norm(v - sa[3:]))
        h = 1e-5
        slopes = np.array([(end(v + h * e) - end(v - h * e)) / (2 * h) for e in np.eye(3)]).T
        v = v + np.linalg.solve(slopes, miss)
    return None, None


def pair(table, a, b, label):
    ta, sa, ca = row(table, a)
    tb, sb, cb = row(table, b)
    there = mg.follow(ta, sa, tb, ca)
    miss = km(moved(there, tb, ca, cb), sb)
    middle = (ta + tb) / 2
    forward = mg.follow(ta, sa, middle, ca)
    back = mg.follow(tb, sb, middle, cb)
    gap = km(forward, moved(back, middle, cb, ca))
    v, dv = shoot(ta, sa, ca, tb, sb, cb)
    end_dv = None
    if v is not None:  # and at the far end, how far the arriving speed is from the printed one
        end_dv = 1000 * float(np.linalg.norm(moved(mg.follow(ta, np.r_[sa[:3], v], tb, ca), tb, ca, cb)[3:] - sb[3:]))
    said = f"{dv:7.2f} m/s at the start, {end_dv:7.2f} m/s at the end" if v is not None else "does not converge"
    print(f"C  {label:9} {a:>16} -> {b:<16} {(tb - ta) / 3600:6.1f} h: misses the next row by {miss:9.1f} km; the two meet {gap:8.1f} km apart halfway; "
          f"through both places: {said}", flush=True)
    return dict(mission=label, start=a, end=b, hours=round((tb - ta) / 3600, 2), missKm=round(miss, 2), meetKm=round(gap, 2), center=int(ca),
                throughBothStartMs=None if dv is None else round(dv, 3), throughBothEndMs=None if end_dv is None else round(end_dv, 3))


def measure_c():
    return [pair(A11, a, b, "Apollo 11") for a, b in A11_PAIRS] + [pair(A13, a, b, "Apollo 13") for a, b in A13_PAIRS]


def measure_b():
    """Apollo 11, LOI cutoff to LOC ignition (4.3 hours): each number moved by half its last printed digit, both ways."""
    zero, radius, rows = A11
    base_row = next(x for x in rows if x[0] == "LOI cut")
    tb, sb, cb = row(A11, "LOC ign")
    t0, s0, c0 = row(A11, "LOI cut")
    reference = mg.follow(t0, s0, tb, c0)
    halves = dict(lat=0.005, lon=0.005, alt_nmi=0.05, v_fps=0.5, fpa=0.005, hdg=0.005)
    out = []
    for key, half in halves.items():
        worst = 0.0
        for sign in (-1, 1):
            r = dict(get=base_row[2], lat=base_row[3], lon=base_row[4], alt_nmi=base_row[5], v_fps=base_row[6], fpa=base_row[7], hdg=base_row[8])
            if key in ("lat", "lon"):
                value, side = r[key].split()
                r[key] = f"{float(value) + sign * half:.4f} {side}"
            else:
                r[key] += sign * half
            t, s = mg.from_table(r, mg.MOON, zero, radius)
            worst = max(worst, km(mg.follow(t, s, tb, mg.MOON), reference))
        out.append(dict(number=key, half=half, kmAtNextRow=round(worst, 2)))
        print(f"B  {key:8} +-{half}: {worst:8.2f} km at the next row (4.3 h)", flush=True)
    return out


# ---- D

def measure_d():
    """Chandrayaan-3's last orbit before the descent, from what a mission like Chang'e publishes."""
    c = bm.Chandrayaan3()
    lander = c.lander()
    name = next(n for n, cc, *_ in lander.SAMPLES if cc == 301)
    s = lander.sampled(name)
    at = lambda t: np.r_[s.at([t])[0], (s.at([t + 0.5])[0] - s.at([t - 0.5])[0])]
    descent = seconds("2023-08-23T12:15:00")          # TDB of 12:13:51 UTC, where the braking began (the path)
    landing = seconds(c.LANDED)
    site = bm.app_moon_site(*c.SITE, landing)
    pole = sp.pxform("MOON_ME", "ECLIPJ2000", landing)[:, 2]
    normal = np.cross(pole, site)
    normal /= np.linalg.norm(normal)
    true = at(descent)
    if np.dot(np.cross(true[:3], true[3:]), normal) < 0:   # which way round: north or south over the pole (published as a polar orbit; the way is assumed known)
        normal = -normal
    # the orbit: 25 by 134 km above the app's Moon (as published for Vikram's last orbit), perilune where the braking began, in the assumed plane
    rp, ra = mg.field()[1] - 0.6 + 25, mg.field()[1] - 0.6 + 134       # reference radius 1738.0 km; the app's ball is 1737.4
    a, e = (rp + ra) / 2, (ra - rp) / (ra + rp)
    gm = mg.field()[0]
    p_dir = true[:3] - np.dot(true[:3], normal) * normal
    p_dir /= np.linalg.norm(p_dir)
    v_dir = np.cross(normal, p_dir)
    state = np.r_[rp * p_dir, np.sqrt(gm * (1 + e) / rp) * v_dir]
    rows = []
    for h in (1, 6, 24):
        back = mg.follow(descent, state, descent - h * 3600, mg.MOON)
        rows.append(dict(hoursBefore=h, km=round(km(back, at(descent - h * 3600)), 1)))
    tilt = np.degrees(np.arccos(abs(np.dot(normal, np.cross(true[:3], true[3:]) / np.linalg.norm(np.cross(true[:3], true[3:]))))))
    print(f"D  plane off by {tilt:.2f} degrees; " + "  ".join(f"{r['hoursBefore']:>2} h before {r['km']:8.1f} km" for r in rows), flush=True)
    return dict(case="Chandrayaan-3's last orbit from sizes, site and time, polar plane through the site", planeOffDeg=round(float(tilt), 3), before=rows)


def measure_pole():
    """The heading at the Moon from Earth's pole of 1969 (IAU_EARTH, of date) instead of J2000's: Apollo 11's three pieces at the Moon, as in C."""
    orig = mg.from_table

    def of_date(row_, body, zero, radius=None):
        t, s = orig(row_, body, zero, radius)
        if body == mg.EARTH:
            return t, s
        q = mg.to_equator()
        p, v = q @ s[:3], q @ s[3:]
        up = p / np.linalg.norm(p)

        def basis(pole):
            e = np.cross(pole, up)
            e /= np.linalg.norm(e)
            return np.cross(up, e), e
        n0, e0 = basis(np.array([0, 0, 1.0]))
        n1, e1 = basis(sp.pxform("IAU_EARTH", "J2000", t)[:, 2])
        return t, np.r_[q.T @ p, q.T @ ((v @ up) * up + (v @ n0) * n1 + (v @ e0) * e1)]
    out = []
    try:
        mg.from_table = of_date
        for a, b in [("LOI cut", "LOC ign"), ("LOC cut", "Undocking"), ("TEI cut", "MCC-2 ign")]:
            r = pair(A11, a, b, "Apollo 11, 1969 pole")
            out.append(dict(start=a, end=b, missKm=r["missKm"], meetKm=r["meetKm"]))
    finally:
        mg.from_table = orig
    return out


def halving():
    """The steps: halving them moves a day in low orbit by how much."""
    t0, s0 = seconds("2012-06-01T00:00:00"), np.array([1790.0, 0, 0, 0, 0, 1.655])
    a = mg.follow(t0, s0, t0 + 86400, mg.MOON, 0.01)
    b = mg.follow(t0, s0, t0 + 86400, mg.MOON, 0.005)
    print(f"steps: halving them moves a day at 50 km by {1000 * km(a, b):.2f} m", flush=True)
    return round(1000 * km(a, b), 3)


if __name__ == "__main__":
    mg.load()
    doc = dict(made="tools/missions/measure_moon_method.py", halvingMeters=halving(), A=measure_a(), B=measure_b(), C=measure_c(), pole1969=measure_pole(), D=measure_d())
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1)
        f.write("\n")
    print("wrote", OUT)
