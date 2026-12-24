"""Measures how good the paths of sun_gravity.py are, on craft whose paths are known, and writes tools/missions/sun-method.json: the numbers of
docs/research/2026-12-23-early-planets-sources.md and of the credits. Run from the repository root:  tools/missions/.cache/venv/Scripts/python tools/missions/measure_sun_method.py"""
import functools, json, os

import numpy as np

import build_paths as base
import sun_gravity as sg
from sun_gravity import DAY, EARTH, MARS, SUN, VENUS

OUT = os.path.join(base.ROOT, "tools", "missions", "sun-method.json")
# JPL Publication 78-38, "Viking Navigation" (1979), Table 4, page 32, the columns "Post-midcourse": epoch, periapsis radius (km), e, tilt, node, argument (degrees), days past periapsis.
# Two last digits of Viking 2's are broken in the scan: 150.58? and 0.2481?. Only 0.24818 fits the semimajor axis in the same column (200.291), and of the 150.581 to 150.584 that are left the last comes nearest to the pass of Mars on page 156
VIKING = {"viking1": ("1975-08-27T19:59:12", 149.779e6, 0.25008, 4.48, 146.72, 198.68, -10.0076, "1976-06-19T22:54"),
          "viking2": ("1975-09-19T16:59:12", 150.584e6, 0.24818, 2.92, 165.83, 184.97, 5.6439, "1976-08-07T11:45")}
# TR 32-881, Table 2, "Pre-encounter (post-midcourse)", 1964-12-05 16:09:25 GMT: radius, latitude, right ascension, inertial speed, path angle, azimuth
MARINER4_CORRECTED = ("1964-12-05T16:09:25", 2_022_402, 15.678090, 142.85406, 3.1515691, 89.557318, 47.958569)
# (name, file, craft, target, launch, arrival)
KNOWN = [("Phoenix", "mars", -84, MARS, "2007-08-04T09:26:34", "2008-05-25T23:38:24"), ("Opportunity", "mars", -253, MARS, "2003-07-08T03:18", "2004-01-25T04:54:21"),
         ("Perseverance", "mars", -168, MARS, "2020-07-30T11:50", "2021-02-18T20:43:49"), ("InSight", "mars", -189, MARS, "2018-05-05T11:05", "2018-11-26T19:44:52"),
         ("Curiosity", "mars", -76, MARS, "2011-11-26T15:02", "2012-08-06T05:17:57"), ("Akatsuki", "akatsuki", -5, VENUS, "2010-05-20T21:58", "2010-12-06T23:49"),
         ("Mariner 2", "mariner2", -2, VENUS, "1962-08-27T06:53", "1962-12-14T19:59"), ("Venus Express", None, None, VENUS, "2005-11-09T03:33", "2006-04-11T07:10")]
# (name, launch, entry, latitude, east longitude of the landing, the published angle: NTRS 20120006657; Venera 9 and 10: NASA TM-75120)
LANDERS = [("Venera 7", "1970-08-17T05:38", "1970-12-15T04:59", -5, 351, 65), ("Venera 9", "1975-06-08T02:38", "1975-10-22T03:53:50", 31.01, 290.64, 20.5),
           ("Venera 10", "1975-06-14T03:00", "1975-10-25T03:55:33", 15.42, 291.51, 22.2), ("Venera 13", "1981-10-30T06:04", "1982-03-01T02:55", -7.55, 303.69, 19.5),
           ("Venera 14", "1981-11-04T05:31", "1982-03-05T05:53", -13.055, 310.19, 19.5), ("Vega 1", "1984-12-15T09:16", "1985-06-11T02:06", 8.1, 176.7, 18.2),
           ("Vega 2", "1984-12-21T09:14", "1985-06-15T02:06", -7.2, 179.4, 19.1)]


@functools.lru_cache
def printed_viking(name):
    epoch, rp, e, tilt, node, peri, days, arrival = VIKING[name]
    t, there = sg.et(epoch), sg.et(arrival)
    path = sg.fall(t, sg.orbit_state(SUN, rp, e, tilt, node, peri, t - days * DAY, "ecliptic 1950", t), there + 10 * DAY)
    return sg.closest(path, MARS, there - 10 * DAY)


@functools.lru_cache
def printed_mariner4():
    t = sg.et(MARINER4_CORRECTED[0])
    path = sg.fall(t, sg.table_state(t, *MARINER4_CORRECTED[1:]), sg.et("1965-07-25"))
    return sg.closest(path, MARS, sg.et("1965-07-05"))


def mariner4_before_mars(a, e):
    """The orbit around the Sun that leads to an orbit past Mars, on 1965-03-01: (a, e, tilt to the ecliptic of 1950)."""
    import spiceypy as sp
    when, then = sg.et("1965-07-15T01:00:58.1"), sg.et("1965-03-01")
    s = sg.fall(when, sg.mariner4_past_mars(a, e), then).state(then)
    m = sg.FRAMES["ecliptic 1950"](0).T
    q = sp.oscelt(np.r_[m @ s[:3], m @ s[3:]], then, sg.GM[SUN])
    return q[0] / (1 - q[1]), q[1], float(np.degrees(q[2]))


def known_path(file, craft):
    """A path that the app has, or Venus Express from JPL Horizons (J2000 equator): places from the Sun at a time."""
    if file is None:
        rows = [line.split(",") for line in open(os.path.join(base.CACHE, "early-sources", "venus-express-horizons.txt")) if line[:3] in ("243", "244", "245")]
        t = (np.array([float(r[0]) for r in rows]) - 2451545) * DAY
        km = np.array([[float(x) for x in r[2:5]] for r in rows]) @ sg.ECLIPTIC.T
        return t, km
    track, app = base.read_paths(os.path.join(base.OUT, f"{file}.paths"))[craft], base.app_planets()
    return track, app


@functools.lru_cache
def dates_alone():
    """The ellipse by the dates alone against the known path: {name: (worst km, part of the way)}, leaving out the first and the last day."""
    found = {}
    for name, file, craft, target, launch, arrival in KNOWN:
        t0, t1 = sg.et(launch), sg.et(arrival)
        state = sg.between(EARTH, t0, target, t1)
        if file is None:
            t, true = known_path(file, craft)
            inside = (t > t0 + DAY) & (t < t1 - DAY)
            t, true = t[inside], true[inside]
        else:
            track, app = known_path(file, craft)
            t = np.linspace(t0 + DAY, t1 - DAY, 150)
            true = []
            for s in t:
                km, piece = base.evaluate(track, base.jd_of(s))
                true.append(km + app(piece[2], base.jd_of(s)))
            true = np.array(true)
        sun_only = np.array([sg.sp.prop2b(sg.GM[SUN], state, s - t0)[:3] for s in t])
        worst = float(np.linalg.norm(sun_only - true, axis=1).max())
        found[name] = (worst, worst / float(np.linalg.norm(np.diff(true, axis=0), axis=1).sum()))
    return found


@functools.lru_cache
def one_fall():
    """One fall from the place a day after the launch to that a day before the arrival, under all the planets' pull and with no course correction, against the known path: {name: (worst km, part of
    the way)}, for the craft that went to Venus. So the Veneras' way there is worked out."""
    found = {}
    for name, file, craft, target, launch, arrival in KNOWN:
        if target != VENUS:
            continue
        t0, t1 = sg.et(launch) + DAY, sg.et(arrival) - DAY
        if file is None:
            t, true = known_path(file, craft)
            inside = (t >= t0) & (t <= t1)
            t, true = t[inside], true[inside]
        else:
            track, app = known_path(file, craft)
            t, true = np.linspace(t0, t1, 150), []
            for s in t:
                km, piece = base.evaluate(track, base.jd_of(s))
                true.append(km + app(piece[2], base.jd_of(s)))
            true = np.array(true)
        way, _ = sg.join(t[0], np.r_[true[0], sg.lambert(true[0], true[-1], t[-1] - t[0])], [t[0]], t[-1], true[-1], 1)
        worst = float(np.linalg.norm(way.at(t) - true, axis=1).max())
        found[name] = (worst, worst / float(np.linalg.norm(np.diff(true, axis=0), axis=1).sum()))
    return found


@functools.lru_cache
def entries():
    """{name: (speed, angle, published angle)} at the top of the air of Venus."""
    found = {}
    for name, launch, when, latitude, east, published in LANDERS:
        t0, t1 = sg.et(launch), sg.et(when)
        arriving = sg.sp.prop2b(sg.GM[SUN], sg.between(EARTH, t0, VENUS, t1), t1 - t0)[3:] - sg.body(VENUS, t1)[3:]
        speed, angle, _ = sg.entry(VENUS, latitude, east, t1, arriving)
        found[name] = (speed, angle, published)
    return found


def main():
    doc = dict(source="written by tools/missions/measure_sun_method.py")
    for name in VIKING:
        when, far = printed_viking(name)
        doc[name] = dict(whenUtc=sg.date(when), kmFromMars=round(far))
    when, far = printed_mariner4()
    doc["mariner4FromItsCorrection"] = dict(whenUtc=sg.date(when), kmFromMars=round(far))
    a, e, tilt = mariner4_before_mars(-2_209.2, 6.9753)
    doc["mariner4BeforeMars"] = dict(aKm=round(a), e=round(e, 5), tiltDeg=round(tilt, 4), table3=dict(aKm=190_929_830, e=0.22750, tiltDeg=0.1257))
    doc["datesAlone"] = {n: dict(worstKm=round(km), percentOfTheWay=round(100 * part, 3)) for n, (km, part) in dates_alone().items()}
    doc["oneFall"] = {n: dict(worstKm=100 * round(km / 100), percentOfTheWay=round(100 * part, 3)) for n, (km, part) in one_fall().items()}
    doc["entries"] = {n: dict(kmPerSecond=round(s, 2), degrees=round(d, 1), published=p) for n, (s, d, p) in entries().items()}
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1)
        f.write("\n")
    print(json.dumps(doc, indent=1))


if __name__ == "__main__":
    main()
