"""Holds moon_orbits.follow against moon_gravity.follow: python tools/missions/test_moon_orbits.py"""
import time
import numpy as np
import moon_gravity as mg
import moon_orbits as mo

mg.load()
T = mg.et("2020-12-02 00:00:00")
v = np.sqrt(4902.8 / 1838.0)
for name, r, tilt in (("100 km, tilt 90", 1838.0, 90.0), ("15 km low end, tilt 44", 1752.5, 44.0)):
    i = np.radians(tilt)
    speed = np.sqrt(4902.8 * (2 / r - 1 / ((r + 1838.0) / 2)))
    s = np.array([r, 0, 0, 0, speed * np.cos(i), speed * np.sin(i)])
    for hours in (2.0, -2.0):
        t1 = T + hours * 3600
        a = time.time()
        slow = mg.follow(T, s, t1, mg.MOON, 0.005)
        b = time.time()
        fast = mo.follow(T, np.array([s, s + 1e-5, s - 1e-5]), t1, 50)[1][-1]
        c = time.time()
        km = np.linalg.norm(fast[0, :3] - slow[:3])
        print(f"{name}, {hours:+.0f} h: {1000 * km:.2f} m, {1e6 * np.linalg.norm(fast[0, 3:] - slow[3:]):.3f} mm/s apart; {b - a:.1f} s against {c - b:.1f} s for three")
        assert km < 0.02
s = np.array([60000.0, 0, 0, 0, 3.3, 0.5])
slow, fast = mg.follow(T, s, T + 86400, mg.EARTH, 0.005), mo.follow(T, s, T + 86400, 0, 120.0, mg.EARTH)[1][-1, 0]
print(f"a day from 60,000 km over Earth: {1000 * np.linalg.norm(fast[:3] - slow[:3]):.2f} m apart")
assert np.linalg.norm(fast[:3] - slow[:3]) < 0.02
s = np.array([6600.0, 0, 0, 0, 9.8, 4.7])
slow, fast = mg.follow(T, s, T + 10800, mg.EARTH, 0.005), mo.follow(T, s, T + 10800, 0, 5.0, mg.EARTH)[1][-1, 0]
print(f"three hours up from 220 km over Earth: {1000 * np.linalg.norm(fast[:3] - slow[:3]):.2f} m apart")
assert np.linalg.norm(fast[:3] - slow[:3]) < 0.1
print("ok")
