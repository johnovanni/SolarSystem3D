"""Tests of moon_gravity.py. Run from the repository root:  tools/missions/.cache/venv/Scripts/python tools/missions/test_moon_gravity.py"""
import sys

import numpy as np

import moon_gravity as mg

failed = []


def check(ok, text):
    print(("ok    " if ok else "WRONG ") + text)
    if not ok:
        failed.append(text)


def test_round_orbit_closes():
    """About a lone point mass, a circular orbit closes on itself within 10 m after ten turns."""
    gm, r = 4902.8, 1800.0
    v = np.sqrt(gm / r)
    period = 2 * np.pi * r / v
    end = mg.fall(lambda t, km: -gm * km / np.linalg.norm(km) ** 3, 0.0, np.array([r, 0, 0, 0, v, 0]), 10 * period)
    check(np.linalg.norm(end[:3] - [r, 0, 0]) < 0.01, f"a round orbit closes after ten turns: {1000 * np.linalg.norm(end[:3] - [r, 0, 0]):.2f} m")


def test_there_and_back():
    """Followed under the full forces for a day and back, a low lunar orbit returns within 10 m."""
    t0 = mg.et("2012-06-01T00:00:00")
    state = np.array([1790.0, 0, 0, 0, 0, 1.655])
    there = mg.follow(t0, state, t0 + 86400, mg.MOON)
    back = mg.follow(t0 + 86400, there, t0, mg.MOON)
    check(np.linalg.norm(back[:3] - state[:3]) < 0.01, f"a day there and back: {1000 * np.linalg.norm(back[:3] - state[:3]):.2f} m")


def test_harmonics_match_the_potential():
    """The acceleration of the field is the gradient of its potential (numerically, to 1e-9 of it), near a pole too."""
    for lat in (10.0, 60.0, 89.9):
        p = 1790.0 * np.array([np.cos(np.radians(lat)) * np.cos(1.0), np.cos(np.radians(lat)) * np.sin(1.0), np.sin(np.radians(lat))])
        a = mg.field_accel(p)
        h = 1e-3
        grad = np.array([(mg.field_potential(p + h * e) - mg.field_potential(p - h * e)) / (2 * h) for e in np.eye(3)])
        check(np.linalg.norm(a - grad) < 1e-9 * np.linalg.norm(a) + 1e-14, f"the field's pull is its slope at {lat} degrees: {np.linalg.norm(a - grad):.2e} of {np.linalg.norm(a):.2e}")


def test_a_table_row():
    """Apollo 11's trans-lunar injection row: the state has the row's speed and height exactly."""
    row = dict(get="2:50:13.2", lat="9.98 N", lon="164.84 W", alt_nmi=180.6, v_fps=35546, fpa=7.37, hdg=60.07)
    t, state = mg.from_table(row, mg.EARTH, "1969-07-16T13:32:00")
    check(abs(np.linalg.norm(state[3:]) - 35546 * 0.0003048) < 1e-9, f"speed {np.linalg.norm(state[3:]):.6f} km/s")
    lat, lon = np.radians(9.98), np.radians(-164.84)
    height = mg.geodetic_height(state[:3], t)
    check(abs(height - 180.6 * 1.852) < 0.001, f"height {height:.4f} km")


if __name__ == "__main__":
    test_round_orbit_closes()
    test_harmonics_match_the_potential()
    test_a_table_row()
    test_there_and_back()
    sys.exit(1 if failed else 0)
