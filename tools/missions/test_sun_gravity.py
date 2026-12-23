"""Tests of sun_gravity.py. Run from the repository root:  tools/missions/.cache/venv/Scripts/python tools/missions/test_sun_gravity.py"""
import sys

import numpy as np

import measure_sun_method as measure
import sun_gravity as sg

failed = []


def check(ok, text):
    print(("ok    " if ok else "WRONG ") + text)
    if not ok:
        failed.append(text)


def test_there_and_back():
    """Followed for 200 days past Mars and back, a craft is again where it was, within 1 km; and it is on its path at the times between the steps."""
    t0 = sg.et("1965-07-15T01:00:58.1")
    state = sg.mariner4_past_mars()
    there = sg.fall(t0, state, t0 + 100 * sg.DAY)
    back = sg.fall(there.end, there.state(there.end), t0)
    check(np.linalg.norm(back.state(t0)[:3] - state[:3]) < 1, f"100 days there and back: {np.linalg.norm(back.state(t0)[:3] - state[:3]):.4f} km")
    t = t0 + 12_345.0
    short = sg.fall(t0, state, t).state(t)[:3]
    check(np.linalg.norm(there.at([t])[0] - short) < 0.05, f"between the steps: {np.linalg.norm(there.at([t])[0] - short):.4f} km")


def test_viking_reaches_mars():
    """Table 4 of JPL 78-38, printed to 4 to 6 figures and followed for ten months: past Mars within half an hour and 10,000 km of where JPL had each going after its first correction. (The report,
    page 156: at 16:28 and 12:18, aimed 9,296 and 15,598 km beside the center; the pull of Mars brings those down to 5,200 and 10,600 km.)"""
    for name, then, km in (("viking1", "1976-06-19T16:28", 5_200), ("viking2", "1976-08-07T12:18", 10_600)):
        when, far = measure.printed_viking(name)
        check(abs(when - sg.et(then)) < 1800 and abs(far - km) < 10_000, f"{name} passes {far:,.0f} km from the center of Mars at {sg.date(when)}; JPL had {km:,} at {then[-5:]}")


def test_mariner4_from_its_correction():
    """JPL's place and speed of 1964-12-05, followed for seven months with nothing adjusted: past Mars within 5,000 km and three hours of the real pass."""
    when, far = measure.printed_mariner4()
    check(abs(when - sg.et("1965-07-15T01:00:58")) < 3 * 3600 and abs(far - 13_201) < 5_000, f"Mariner 4 passes {far:,.0f} km from the center of Mars at {sg.date(when)}")


def test_mariner4_table_4_gives_table_3():
    """With the decimal points put back, the orbit past Mars (Table 4 of TR 32-881) leads to the orbit around the Sun that the same report prints (Table 3)."""
    a, e, tilt = measure.mariner4_before_mars(a=-2_209.2, e=6.9753)
    check(abs(a / 190_929_830 - 1) < 0.002 and abs(e - 0.22750) < 0.0015 and abs(tilt - 0.1257) < 0.01, f"corrected: a {a:,.0f} km, e {e:.5f}, tilt {tilt:.4f} degrees")


def test_mariner4_as_printed_does_not():
    """As printed (a = -22,092 km, e = 0.69753, which is no flyby; 1.69753 is the least that would be one) it does not: nobody should 'correct' it back."""
    a, e, tilt = measure.mariner4_before_mars(a=-22_092, e=1.69753)
    check(abs(a / 190_929_830 - 1) > 0.01 or abs(e - 0.22750) > 0.01, f"as printed: a {a:,.0f} km, e {e:.5f}, tilt {tilt:.4f} degrees")


def test_dates_alone_within_limit():
    """An ellipse from planet to planet by the dates alone, against eight known paths: the design's limit is 0.3% of the way."""
    for name, (km, part) in measure.dates_alone().items():
        check(part < 0.003, f"{name}: worst {km:,.0f} km, {100 * part:.2f}% of its way")


def test_entry_angles():
    """The dates and the landing place alone give the angle at which each lander met the air of Venus."""
    for name, (speed, angle, published) in measure.entries().items():
        if name == "Venera 7":  # its place is uncertain; see the page of sources
            continue
        check(abs(angle - published) < 4, f"{name}: {speed:.2f} km/s, {angle:.1f} degrees below level; published {published}")


def test_join_finds_the_burns():
    """The smallest changes of speed at given days that lead from a start to a place: they do lead there, and one alone is the only one that does."""
    t0, state = sg.et("1965-01-01"), sg.fall(sg.et("1965-07-15T01:00:58.1"), sg.mariner4_past_mars(), sg.et("1965-01-01")).state(sg.et("1965-01-01"))
    day, end = t0 + 20 * sg.DAY, t0 + 120 * sg.DAY
    burn = np.array([0.010, -0.004, 0.002])
    pushed = sg.fall(t0, state, day).state(day)
    target = sg.fall(day, pushed + np.r_[np.zeros(3), burn], end).state(end)[:3]
    path, burns = sg.join(t0, state, [day], end, target)
    check(np.linalg.norm(burns[0] - burn) < 1e-7 and np.linalg.norm(path.at([end])[0] - target) < 0.1, f"one burn found again: {1000 * burns[0]} m/s")
    path, burns = sg.join(t0, state, [day, day + 40 * sg.DAY], end, target)
    check(np.linalg.norm(path.at([end])[0] - target) < 0.1 and np.linalg.norm(np.ravel(burns)) <= np.linalg.norm(burn) + 1e-9, f"two burns, no larger together: {1000 * np.array(burns)} m/s")


def test_burn_finds_the_push():
    """A steady push at Mars, flown and then asked for from its two ends: the same change of speed comes back."""
    sg.load()
    t0, t1 = sg.et("1976-06-19T22:21"), sg.et("1976-06-19T22:31")
    start, push = sg.body(sg.MARS, t0) + [8000.0, 0.0, 500.0, 0.0, 3.2, 0.3], np.array([1e-4, -4.5e-4, -1e-4])
    end = sg.fall(t0, start, t1, lambda t: push).state(t1)
    path, change, least, most = sg.burn(t0, start, t1, end)
    known = float(np.linalg.norm(push)) * (t1 - t0)
    check(abs(change - known) < 1e-6 and most - least < 1e-8, f"a burn found again: {1000 * change:.4f} m/s of {1000 * known:.4f}")
    check(np.linalg.norm(path.state(t1)[:3] - end[:3]) < 0.01, "and it ends where it should")


if __name__ == "__main__":
    for name, test in list(globals().items()):
        if name.startswith("test_"):
            test()
    sys.exit(1 if failed else 0)
