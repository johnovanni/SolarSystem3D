"""Makes the paths of the early missions to Mars and Venus in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_early_paths.py MISSION fetch|build|reference|check

MISSION    mariner4, viking1, viking2, venera7, venera9, venera10, venera13, venera14, vega1 or vega2
fetch      downloads the files from NAIF and keeps them in tools/missions/.cache/ (files already there are kept)
build      works the path out, checks it against the reports, joins the pieces, fits them, and writes MISSION.paths and the top of MISSION-CREDITS.md
reference  writes the reference positions for the tests
check      compares the written file with those references

These paths were never archived whole. What is missing is worked out from the numbers that JPL printed, by sun_gravity.py: a craft falls under the Sun, the planets and the Moon, and at
the known course corrections its speed changes by the least that makes both ends meet. The pages are in docs/research/early-planet-reports/, the study in
docs/research/2026-12-23-early-planets-sources.md. What this shares with other missions (joining, fitting, writing) is in small_worlds.py.
"""
import functools, json, os, sys

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_mars_paths as mars
import small_worlds as sw
import sun_gravity as sg
from build_inner_paths import fitted, longest
from build_paths import CALCULATED, EARTH, NAIF, SUN, TRACKED, jd_of, piece_at, text_of
from small_worlds import Place, Spk, utc, utc_text

MARS = 499
DAY = 86400.0


class Flown:
    """A path worked out by sun_gravity.py, read from the Sun, Earth or Mars. Beside a planet it is as far from the planet as it was worked out."""
    file = "worked out"

    def __init__(self, path):
        self.path = path

    def edges(self):
        return []

    def at(self, t, center, first, last):
        t = np.atleast_1d(np.asarray(t, float))
        km = self.path.at(t)
        if center == SUN:
            return km
        sg.load()
        return km - np.array([sg.body(sg.MARS if center == MARS else center, s)[:3] for s in t])


def elements(state, t, gm, frame):
    """(a, e, tilt, node, argument of periapsis), km and degrees, of a state from the center, in the frame of a report."""
    m = sg.FRAMES[frame](t).T
    q = sp.oscelt(np.r_[m @ state[:3], m @ state[3:]], t, gm)
    return q[0] / (1 - q[1]), q[1], *np.degrees(q[2:5])


def seen_moves(corrections):
    for c in corrections:
        print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")


# ---- Mariner 4 (NASA, 1964)

class Mariner4:
    """JPL Technical Report 32-881. Its number is the app's own (1964-077), as NAIF has none."""
    CRAFT, key = -64077, "mariner4"
    # Table 2, page 6: radius, latitude, right ascension, inertial speed, path angle, azimuth, from Earth, in its equator and equinox of date
    INJECTED = ("1964-11-28T15:07:57", 6_872.9574, -28.130141, 20.742333, 11.206585, 12.650441, 90.421969)
    CORRECTED = ("1964-12-05T16:09:25", 2_022_402, 15.678090, 142.85406, 3.1515691, 89.557318, 47.958569)
    # Table 3, page 8, around the Sun: a (km), e, tilt to the ecliptic, node
    TABLE_3 = {"before": (190_929_830, 0.22750, 0.1257), "after": (200_588_100, 0.17322, 2.5437)}
    # The path starts two seconds after the Agena's second cutoff (15:04:27.7). NASA's history and NSSDC have the last contact on December 21, 1967.
    START, EARTH_TO, MARS_FROM, PASS, MARS_TO, END = ("1964-11-28T15:04:30", "1964-12-01T00:00:00", "1965-07-11T00:00:00", "1965-07-15T01:00:58.1", "1965-07-19T00:00:00",
                                                      "1967-12-21T23:59:00")
    EVENTS = [(MARS, PASS, [(13_201, 0, "JPL TR 32-881, Table 4", True), (9_846, 3_389.5, "NASA: 6,118 miles", True)])]
    place = Place(key, 60_000)
    place.tool = "build_early_paths.py mariner4"

    def fetch(self):
        print("Nothing to download: the path is worked out from the numbers above.")

    @functools.lru_cache
    def flown(self):
        """(to the correction, from it to Mars, past Mars and on), and the changes of speed in m/s."""
        t0, tc = utc(self.INJECTED[0]), utc(self.CORRECTED[0])
        first, second = sg.table_state(t0, *self.INJECTED[1:]), sg.table_state(tc, *self.CORRECTED[1:])
        passed, near = utc(self.PASS), utc(self.MARS_FROM)
        past = sg.mariner4_past_mars()
        before, after = sg.fall(passed, past, near - DAY), sg.fall(passed, past, utc(self.END) + 60)
        out, at_injection = sg.join(t0, first, [t0], tc, second[:3])
        cruise, at_correction = sg.join(tc, second, [tc], near, before.state(near)[:3])
        climb = sg.fall(t0, first + np.r_[np.zeros(3), at_injection[0]], utc(self.START) - 1)
        burn = 1000 * (second[3:] + at_correction[0] - out.state(tc)[3:])
        size = lambda v: float(np.linalg.norm(v))
        changes = dict(injection=1000 * size(at_injection), burn=size(burn), more=1000 * size(at_correction), arrival=1000 * size(before.state(near)[3:] - cruise.state(near)[3:]))
        return sg.Chain([climb, out]), cruise, sg.Chain([before, after]), changes

    @functools.lru_cache
    def path(self):
        out, cruise, mars, _ = self.flown()
        rows = [(utc(self.START), Flown(out), CALCULATED, "worked out from the state at injection (TR 32-881, Table 2)"),
                (utc(self.CORRECTED[0]), Flown(cruise), CALCULATED, "worked out from the state after the correction (Table 2) to the orbit past Mars (Table 4)"),
                (utc(self.MARS_FROM), Flown(mars), TRACKED, "the orbit past Mars, fitted to the tracking (TR 32-881, Table 4)"),
                (utc(self.MARS_TO), Flown(mars), CALCULATED, "the orbit past Mars, followed on")]
        windows = [(EARTH, utc(self.START), utc(self.EARTH_TO)), (MARS, utc(self.MARS_FROM), utc(self.MARS_TO))]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, utc(self.END))
        return craft, sw.join(craft, {SUN: 100, EARTH: 1, MARS: 1})

    def around_the_sun(self):
        """The orbits before and after Mars, as Table 3 has them."""
        _, cruise, mars, _ = self.flown()
        found = {}
        for name, path, day in (("before", cruise, "1965-03-01"), ("after", mars, "1966-01-01")):
            t = utc(day)
            found[name] = elements(path.state(t), t, sg.GM[SUN], "ecliptic 1950")
            a, e, tilt = self.TABLE_3[name]
            print(f"{name} Mars: a {found[name][0]:,.0f} km (report {a:,}), e {found[name][1]:.5f} ({e}), tilt {found[name][2]:.4f} ({tilt})")
        return found

    def build(self):
        stretches, corrections = self.path()
        approaches = sw.compare([(b, *sw.closest(stretches, b, around), figures) for b, around, figures in self.EVENTS])
        self.around_the_sun()
        changes = self.flown()[3]
        print({k: round(v, 2) for k, v in changes.items()})
        if changes["injection"] > 10 or changes["more"] > 2 or abs(changes["burn"] / 16.70 - 1) > 0.05 or changes["arrival"] > 20:
            raise SystemExit("The printed states do not lead to each other: stop.")
        seen_moves(corrections)
        sw.write(self.place, [(self.CRAFT, fitted(stretches))])
        sw.credits(self.place, "Path of Mariner 4",
                   ["Credit: NASA/JPL-Caltech. Worked out for this app from the numbers in \"Mariner Mars 1964 Project Report: Mission Operations\", JPL Technical Report 32-881, June 15, 1966:",
                    "https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf . No file of the path was kept by NASA's archives.", "",
                    "**Solid** from July 11 to 19, 1965: the orbit past Mars that JPL fitted to the tracking (Table 4: 13,201 km from the center at 01:00:58.1 UTC on July 15). The table's decimal",
                    "points have slipped in two places: it prints a = -22,092 km and e = 0.69753, which would be no flyby at all. With -2,209.2 km and 6.9753 it gives the closest distance of the",
                    "same table, and the orbits around the Sun of Table 3.", "",
                    "**Dashed** (Calculated) before and after. The path starts from JPL's place and speed at injection, and from those after the course correction of December 5, 1964 (Table 2). JPL's",
                    "numbers hold together: followed for seven months with nothing changed, the second passes Mars within 4,000 km and two and a half hours of the real pass. To make the ends meet, the",
                    f"speed was changed by {changes['injection']:.1f} m/s at the injection and {changes['more']:.1f} m/s at the correction, which then comes out as {changes['burn']:.1f} m/s (published: 16.70); where the solid line begins the two",
                    f"differ by {changes['arrival']:.0f} m/s. On the way the path may be off by some ten thousand km. After Mars the same orbit is followed on to the last day that NASA heard Mariner 4."],
                   stretches, {}, corrections, approaches,
                   after=["## Around the Sun", "", "The path against Table 3 of the report, which was not used to make it.", "", "| | a, km | e | tilt to the ecliptic |", "|---|---|---|---|",
                          *[f"| {n} Mars, {who} | {v[0]:,.0f} | {v[1]:.5f} | {v[2]:.3f}° |" for n, f in self.around_the_sun().items() for who, v in (("the path", f), ("Table 3", self.TABLE_3[n]))]])

    def reference(self):
        stretches, corrections = self.path()
        found = [(b, *sw.closest(stretches, b, around), None) for b, around, _ in self.EVENTS]
        report = {n: dict(aKm=a, e=e, tiltDeg=i) for n, (a, e, i) in self.TABLE_3.items()}
        sw.references(self.place, stretches, corrections, found, [], 20261223, dict(table3=report))

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


# ---- Viking 1 and Viking 2 (NASA, 1975)

class Down:
    """A lander's fall through the air: a smooth curve through the heights and places that the report worked out from the lander's own measurements, in axes that turn with Mars."""
    file = "worked out"

    def __init__(self, coast, start, points, site):
        """coast: the fall before it. points: (time, height, latitude, west longitude) of the report, from the first after the start to the touchdown. site: (latitude, east longitude) today."""
        self.down = points[-1][0]
        place = lambda t: self.on_mars(t, coast.at(t, MARS, t, t)[0])
        first, slope = place(start), (place(start) - place(start - 1))
        table = np.array([(t, h, la, -w) for t, h, la, w in points])
        table[:, 3] = first[2] + (table[:, 3] - first[2] + 180) % 360 - 180
        moved = np.array([-table[-1, 1], site[0] - table[-1, 2], (site[1] - table[-1, 3] + 180) % 360 - 180])     # the report's ground and grid of 1976 onto the app's
        begun = first - (table[0, 1:] + moved)          # and what is left of that where the coast ends
        table[:, 1:] += moved
        rows = [(start, *first), *map(tuple, table[1:])]
        self.offset = moved, begun
        self.curves = [mars.curve([(r[0], r[k + 1]) for r in rows], slope[k], 0.0) for k in range(3)]

    @staticmethod
    def on_mars(t, km):
        """(height, latitude, east longitude) on the app's Mars: its rotation, and latitudes from its center."""
        p = mars.mars_axes(t) @ km
        la, lo = np.arcsin(p[2] / np.linalg.norm(p)), np.arctan2(p[1], p[0])
        return np.array([np.linalg.norm(p) - Down.ground(la), *np.degrees([la, lo])])

    @staticmethod
    def ground(la):
        return mars.EQUATOR_KM * mars.POLE_KM / np.hypot(mars.POLE_KM * np.cos(la), mars.EQUATOR_KM * np.sin(la))

    def edges(self):
        return []

    def at(self, t, center, first, last):
        out = []
        for s in np.atleast_1d(np.asarray(t, float)):
            h, la, lo = (float(c(s)) for c in self.curves)
            la, lo = np.radians([la, lo])
            out.append(mars.mars_axes(s).T @ ((self.ground(la) + h) * np.array([np.cos(la) * np.cos(lo), np.cos(la) * np.sin(lo), np.sin(la)])))
        return np.array(out)


class Still:
    """Not a path: it only tells the app that the craft was still in orbit until then, where its orbit is not known. The app never shows a craft on it."""
    file = "none"

    def __init__(self, km):
        self.km = km

    def edges(self):
        return []

    def at(self, t, center, first, last):
        return np.repeat(self.km[None], len(np.atleast_1d(t)), axis=0)


class Viking:
    """The numbers are from "Viking Navigation", JPL Publication 78-38 (1979); its pages are in docs/research/early-planet-reports/."""
    FOLDER = NAIF + "VIKING/kernels/spk/"
    TRIM_KM = 15                                  # parts of the file that are further apart than this are looked into
    ORBITER_KM, LANDER_KM = 0.1, 0.02            # how closely the paths beside Mars are fitted

    def __init__(self, number, **facts):
        self.number, self.key = number, f"viking{number}"
        self.__dict__.update(facts)
        self.TRACKING = f"`{self.FILE}`: the orbit fitted to the tracking (A. S. Konopliv, JPL, 1995)"
        self.place = Place(self.key, 6_000_000)
        self.place.tool = f"build_early_paths.py {self.key}"
        self.orbiter = Spk(self.place, self.FILE, self.CRAFT, {sg.MARS: MARS}) if os.path.exists(os.path.join(self.place.kernels, self.FILE)) else None

    def fetch(self):
        self.place.download({name: (self.FOLDER, sha, "") for name, sha in self.SHA.items()})

    @functools.lru_cache
    def seams(self):
        """Where one part of the orbiter's file does not go over into the next. The file is a string of orbits, and most were carried on past a trim of the orbit, or begun
        before it, by hours: the two orbits then cross at the trim. There, and not where the file goes over, the path changes from the one to the other: the orbit that is missing
        is followed under gravity up to the crossing. Rows for the path, and what was found: (time in the file, km apart there, time of the crossing or None, km apart there)."""
        n, parts, one = np.linalg.norm, sorted(self.orbiter.parts), lambda t: sp.spkgeo(self.CRAFT, t, "ECLIPJ2000", sg.MARS)[0]
        self.orbiter.load()
        found, rows, seen = [], [], []
        for p, q in zip(parts, parts[1:]):
            hole = q[0] > p[1] + 60
            t0, t1 = (p[1] if hole else q[0]) - 0.01, q[0] + 0.01
            s0, s1 = one(t0), one(t1)
            km = n(s0[:3] + 0.02 * s0[3:] - s1[:3])
            if hole or km > self.TRIM_KM:
                back, on = np.arange(max(t1 - 3 * DAY, p[0] + 60), t0, 60.0), np.arange(t1 + 1, min(t1 + 3 * DAY, q[1] - 60), 60.0)
                found.append((hole, t0, t1, s0, s1, km, back, on, [one(x)[:3] for x in back], [one(x)[:3] for x in on]))
        sg.load()
        from_mars = lambda path, ts: path.at(ts) - np.array([sg.body(sg.MARS, x)[:3] for x in ts])
        for hole, t0, t1, s0, s1, km, back, on, before, after in found:
            start, stop = s0 + sg.body(sg.MARS, t0), s1 + sg.body(sg.MARS, t1)
            if hole:
                ts = np.linspace(t0, t1, int((t1 - t0) / 20))
                one_way, other = sg.fall(t0, start, t1), sg.fall(t1, stop, t0)
                far = n(one_way.at(ts) - other.at(ts), axis=1)
                k = int(far.argmin())
                km, t, least = float(far[-1]), float(np.clip(ts[k], t0 + 60, t1 - 60)), float(far[k])
                rows += [(t0, Flown(one_way), CALCULATED, "the orbit before a hole in the file, followed on"), (t, Flown(other), CALCULATED, "the orbit after a hole in the file, followed back"),
                         (t1, self.orbiter, TRACKED, self.TRACKING)]
            else:
                other, one_way = sg.fall(t1, stop, back[0]), sg.fall(t0, start, on[-1])
                far = np.r_[n(from_mars(other, back) - before, axis=1), n(from_mars(one_way, on) - after, axis=1)]
                k = int(far.argmin())
                t, least = float(np.r_[back, on][k]), float(far[k])
                if least > km / 3:                                   # no crossing: only the drift of the fits
                    t = None
                elif t < t0:
                    rows += [(t, Flown(other), CALCULATED, "the orbit after a trim, followed back to it"), (t1, self.orbiter, TRACKED, self.TRACKING)]
                else:
                    rows += [(t0, Flown(one_way), CALCULATED, "the orbit before a trim, followed on to it"), (t, self.orbiter, TRACKED, self.TRACKING)]
            seen.append((t1, float(km), t, least))
        return rows, seen

    def tracked(self, t):
        """The orbiter's state in its file, from the Sun."""
        self.orbiter.load()
        state = sp.spkgeo(self.CRAFT, t, "ECLIPJ2000", sg.MARS)[0]
        sg.load()
        return state + sg.body(sg.MARS, t)

    @functools.lru_cache
    def cruise(self):
        """From Earth to the moment the engine fires at Mars, and the changes of speed in m/s, ours and the report's."""
        size = lambda v: 1000 * float(np.linalg.norm(v))
        when, rp, e, tilt, node, peri, after = self.INJECTED
        t0 = utc(when)
        s0 = sg.orbit_state(EARTH, rp, e, tilt, node, peri, t0 - after, "equator 1950", t0)
        when, rp, e, tilt, node, peri, days = self.CORRECTED
        tc = utc(when)
        sc = sg.orbit_state(SUN, rp, e, tilt, node, peri, tc - days * DAY, "ecliptic 1950", tc)
        fires = utc(self.FIRES)
        late, changes = [], {}
        for day, (rp, e, tilt, node, peri, t_peri) in self.APPROACH:
            p = utc(t_peri)
            late.append((utc(day), sg.fall(p, sg.orbit_state(sg.MARS, rp, e, tilt, node, peri, p, "Mars", p), utc(day) - DAY)))
        out, first = sg.join(t0, s0, [t0], tc, sc[:3])
        way, second = sg.join(tc, sc, [tc], late[0][0], late[0][1].state(late[0][0])[:3])
        changes["at the injection"] = size(first[0]), 0
        changes[f"{self.CORRECTED[0][:10]}, the first correction"] = size(sc[3:] + second[0] - out.state(tc)[3:]), self.FIRST_MPS
        paths = [out, way]
        for (day, orbit), after, published in zip(late, [*late[1:], None], self.LATE_MPS):
            state = orbit.state(day)
            if after:
                path, more = sg.join(day, state, [day], after[0], after[1].state(after[0])[:3])
                state = path.state(day + 1e-3)
            else:
                path = sg.fall(day, state, fires)
            changes[f"{utc_text(day)[:10]}, a late correction"] = size(state[3:] - paths[-1].state(day)[3:]), published
            paths.append(path)
        return paths, changes

    @functools.lru_cache
    def into_orbit(self):
        """The long burn at Mars, and what comes between it and the tracked orbit."""
        paths, changes = self.cruise()
        fires, begins = utc(self.FIRES), self.orbiter.span[0] + 0.01
        done = fires + self.BURN_SECONDS
        before = paths[-1].state(fires)
        if self.FIRST_ORBIT is None:             # the file begins as the burn ends
            path, change, *push = sg.burn(fires, before, begins, self.tracked(begins))
            after = []
        else:                                    # two days and a trim before the file begins: the report's orbit, moved a little so that it meets the tracked one at the trim
            trim = utc(self.TRIM)
            back = sg.fall(begins, self.tracked(begins), trim)
            want = back.state(trim)
            rp, e, tilt, node, peri, t_peri = self.FIRST_ORBIT

            def orbit(x):
                p = utc(t_peri) + x[0]
                return sg.orbit_state(sg.MARS, rp + x[1], e, tilt, node + x[2], peri, p, "Mars", p), p
            at_trim = lambda x: (lambda s, p: sg.fall(p, s, trim).state(trim) if abs(p - trim) > 1e-3 else s)(*orbit(x))
            x = np.array([-40.0, 0.0, 0.0])
            for _ in range(8):
                miss = at_trim(x)[:3] - want[:3]
                if np.linalg.norm(miss) < 1e-3:
                    break
                x = x - np.linalg.solve(np.array([(at_trim(x + h)[:3] - at_trim(x - h)[:3]) / (2 * h.max()) for h in np.diag([0.5, 0.5, 0.001])]).T, miss)
            print(f"  the first orbit: moved {x[0]:.1f} s, {x[1]:.2f} km and {x[2]:.3f} degrees from the report's, to meet the tracked one at the trim")
            state, p = orbit(x)
            first = sg.Chain([sg.fall(p, state, done), sg.fall(p, state, max(trim, p + 1))])
            changes["1976-06-21, the first trim"] = 1000 * float(np.linalg.norm(want[3:] - first.state(trim)[3:])), 0
            path, change, *push = sg.burn(fires, before, done, first.state(done))
            after = [(done, first, "the report's first orbit (78-38, Table 6)"), (trim, back, "the first tracked orbit, followed back to the trim")]
        changes["the burn into orbit"] = 1000 * change, self.BURN_MPS
        print(f"  the push of the burn into orbit: {1e6 * push[0]:.0f} to {1e6 * push[1]:.0f} mm/s2")
        return [(fires, path, "worked out: the burn into orbit, from the one orbit to the other"), *after]

    @functools.lru_cache
    def way_down(self):
        """The lander's path: from the orbiter's tracked place to the state that the report has at the top of the air, and down. (rows for stretches, the facts)"""
        go = utc(self.PARTS)
        after, radius, latitude, west, speed, angle, azimuth = self.ENTRY
        rows = [(go + t, h, la, w) for t, h, la, w in self.AIR]
        enters, thick, down = go + after, rows[0][0], rows[-1][0]
        la, lo = np.radians([latitude + self.SITE[0] - rows[-1][2], -west + self.SITE[1] + rows[-1][3]])          # the grid of 1976 onto today's, by the landing place
        up, east = np.array([np.cos(la) * np.cos(lo), np.cos(la) * np.sin(lo), np.sin(la)]), np.array([-np.sin(lo), np.cos(lo), 0])
        pa, az = np.radians([angle, azimuth])
        m = mars.mars_axes(enters).T
        sg.load()
        state = np.r_[m @ (radius * up), m @ (speed * (np.sin(pa) * up + np.cos(pa) * (np.cos(az) * np.cross(up, east) + np.sin(az) * east)))] + sg.body(sg.MARS, enters)
        fires, stops = go + self.DEORBIT[0], go + self.DEORBIT[1]
        beside, back, on = sg.fall(go, self.tracked(go), fires), sg.fall(enters, state, stops), sg.fall(enters, state, thick)
        push, change, *_ = sg.burn(fires, beside.state(fires), stops, back.state(stops))
        coast = Flown(sg.Chain([beside, push, back, on]))
        fall = Down(coast, thick, rows, self.SITE)
        apart = min((float(np.linalg.norm(back.at([t])[0] - sg.fall(go, self.tracked(go), stops).at([t])[0])), t) for t in [stops])
        facts = dict(apart=apart[0], change=1000 * change, off=fall.offset, thick=Down.on_mars(thick, coast.at(thick, MARS, 0, 0)[0]))
        return [(go, coast, CALCULATED, "falls beside the orbiter, from its tracked place"), (fires, coast, CALCULATED, "worked out: the burn that leaves the orbit"),
                (stops, coast, CALCULATED, "the report's state at the top of the air, followed back"), (thick, fall, CALCULATED, "the report's heights and places on the way down (78-38, Tables 16 and 17)")], down, facts

    @functools.lru_cache
    def path(self):
        (out, way, *late), _ = self.cruise()
        rows = [(utc(self.INJECTED[0]), Flown(out), CALCULATED, "worked out from the orbit at injection (78-38, Table 3)"),
                (utc(self.CORRECTED[0]), Flown(way), CALCULATED, "worked out from the orbit after the first correction (78-38, Table 4)")]
        rows += [(utc(day), Flown(path), CALCULATED, "the orbit past Mars, from the approach (78-38, Table 5)") for (day, _), path in zip(self.APPROACH, late)]
        rows += [(start, Flown(path), CALCULATED, words) for start, path, words in self.into_orbit()]
        begins, ends = self.orbiter.span[0] + 0.01, self.orbiter.span[1] - 0.01
        rows.append((begins, self.orbiter, TRACKED, self.TRACKING))
        rows += self.seams()[0]
        windows = [(EARTH, rows[0][0], rows[0][0] + 3 * DAY), (MARS, utc(self.MARS_FROM), ends)]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, ends)
        craft = [s for s in craft if s.end - s.start > 1]
        corrections = sw.join(craft, {SUN: 500, EARTH: 5, MARS: self.SEAM_KM})
        if self.SHUT:
            t = utc(self.SHUT)
            craft.append(sw.Stretch(self.place, self.CRAFT, t, t + 60, Still(craft[-1].at(np.array([ends]))[0]), "none: it only marks how long the orbiter worked", CALCULATED, MARS))
        down_rows, down, _ = self.way_down()
        lander = [sw.Stretch(self.place, self.LANDER, a[0], b, a[1], a[3], a[2], MARS) for a, b in zip(down_rows, [r[0] for r in down_rows[1:]] + [down])]
        return craft, lander, corrections, sw.join(lander, {SUN: 1, MARS: 1})

    def fit(self, path, least):
        pieces = []
        for s in path:
            got, worst = longest(s.at, s.start, s.end, (lambda _: least) if s.center == MARS else functools.partial(sw.limit_at, s.center), 1.0)
            pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
            if s.label != TRACKED or worst > least:
                print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin[:60]:60} {len(got):5} pieces, max error {1000 * worst:8.1f} m", flush=True)
        return pieces

    def build(self):
        craft, lander, corrections, landing = self.path()
        for name, (ours, published) in self.cruise()[1].items():
            print(f"  {name}: {ours:,.1f} m/s" + (f"; the report {published:,.1f}" if published else ""))
        for t, km, at, least in self.seams()[1]:
            print(f"  the file at {text_of(t)}: {km:,.1f} km apart; " + (f"the orbits cross at {text_of(at)}, {least:.1f} km apart" if at else f"no crossing (at best {least:.1f} km): eased"))
        facts = self.way_down()[2]
        print(f"  the lander's burn: {facts['change']:.1f} m/s, the report {self.DEORBIT[2]}; moved onto today's ground and grid by {facts['off'][0]} (km, degrees), and at 78 km {facts['off'][1]}")
        big = sorted(corrections, key=lambda c: -c["km"])
        seen_moves([*[c for c in corrections if c["center"] != MARS], *landing, *[c for c in big if c["center"] == MARS][:12]])
        orbiter, lander_pieces = self.fit(craft, self.ORBITER_KM), self.fit(lander, self.LANDER_KM)
        print(len(orbiter), "pieces for the orbiter,", len(lander_pieces), "for the lander")
        sw.write(self.place, [(self.CRAFT, orbiter), (self.LANDER, lander_pieces)])
        self.credits(craft, lander, corrections, facts)

    def credits(self, craft, lander, corrections, facts):
        found = self.seams()[1]
        speeds = [f"| {name} | {ours:,.1f} m/s | " + (f"{published:,.1f} m/s |" if published else "not given |") for name, (ours, published) in self.cruise()[1].items()]
        crossed = [f"| {text_of(t)} | {km:,.1f} km | " + (f"{text_of(at)} | {least:.1f} km |" if at else f"nowhere much nearer | {least:.1f} km at best |") for t, km, at, least in found]
        after = [
            "## The way to Mars, and into orbit", "",
            "No file has the way there. It is **worked out** (dashed) from the orbits that JPL printed after the mission, to four to six figures: the one leaving Earth (Table 3), the one around the Sun",
            "after the first course correction (Table 4), and those past Mars after each later one (Table 5). `sun_gravity.py` follows the craft under the pull of the Sun, the planets and the Moon,",
            "with the smallest changes of speed that lead from each printed orbit to the next. They hold the craft's real corrections and the rounding of the printed figures together:", "",
            "| Change of speed | Here | Published |", "|---|---|---|", *speeds, "",
            "Most of the first two rows is rounding: Table 4 gives angles to 0.01 degrees, which is 26,000 km at the Earth's distance from the Sun, and the days between the two orbits turn that into tens of m/s.", "",
            f"**How far off it may be.** Followed to Mars with nothing adjusted, Table 4's orbit passes {self.PASSES[0]} km from the center of Mars at {self.PASSES[1]} UTC on the day of arrival. JPL's own forecast after the",
            f"same correction (page 156) was {self.PASSES[2]} km at {self.PASSES[3]}. So take the way to Mars as good to some ten thousand km. Within the last days it is much better, from the orbits of Table 5.", "",
            "The burn into orbit pushes evenly from the orbit before it to the orbit after it, for as long as the report says. " + ("Its size came out as published, but that is no check here: it helped to choose the"
            if self.FIRST_ORBIT else "Its size was not put in, so that it comes out as published is a check"),
            "orbit after it (below)." if self.FIRST_ORBIT else "on both orbits.", "",
            *(["The hour of the orbit in Table 4 is smudged in the scan: 18:59 or 19:59. With 19:59:12 the orbit meets the others four times as closely, so that is used.", "",
               "The first orbit around Mars, for two days until the first trim, is Table 6's, revolution 2. That table has no eccentricity, and Table 7 on page 167 gives it to three figures, 0.833. With 0.8332",
               "at the lowest point, its highest point comes within half a minute of the time in Table 6, and the burn has the published size, so 0.8332 is used. (The period in the table, 42.35 hours, would give",
               "0.8327 for a simple ellipse. Mars is flattened, so the numbers of one orbit differ a little between its highest and its lowest point.) The orbit was moved by under a minute, 1.4 km and",
               "0.17 degrees, to meet the tracked orbit at the trim.", ""] if self.FIRST_ORBIT else
              ["Two last digits of the orbit in Table 4 are broken in the scan: the least distance from the Sun, 150.58?, and the eccentricity, 0.2481?. The third number in the column is 200.291 million km for",
               "half the long axis (of its last digit only the lower part is left, where a 1 stands). That fits 0.24818 and not 0.24813, and leaves 150.581 to 150.584 for the distance. Of these 150.584 leads",
               "nearest to JPL's own forecast at Mars, so that is used.", ""]),
            "## The tracked orbit and its trims", "",
            f"NAIF's file is a string of {len(self.orbiter.parts)} orbits, each fitted to the tracking of about a day or more. Next to a trim of the orbit, most were carried on past it, or begun before it, by hours,",
            f"and there one orbit does not meet the next. The app changes over where the two orbits come nearest to each other, and follows the missing hours under the pull of Mars and the Sun",
            f"(dashed). The report lists when the engine fired up to September 30, 1976 (page 47), and those times were not used: {self.trims(found)}",
            f"Wherever two orbits were more than {self.TRIM_KM} km apart:", "",
            "| Where the file changes over | Apart there | Where the orbits come nearest | Apart there |", "|---|---|---|---|", *crossed, "",
            f"What is left is eased over a day at most. The path is kept within {1000 * self.ORBITER_KM:.0f} m of its source.", "",
            *(["The file ends on 1978-12-25. The orbiter worked until 1980-08-07, in an orbit whose elements were not found: until then it is in orbit, and its orbit is not drawn. The last minute in",
               "the file, after 1980-08-07, is no path: it only tells the app how long the orbiter worked, and is never shown.", ""] if self.SHUT else []),
            "## The way down", "",
            "The lander's path is **worked out** (dashed) from JPL's reconstruction of the flight: the time of the separation, the state at the top of the air, and the heights and places of Tables 16 and",
            "17, from the lander's own gyroscopes, radar and pressure gauges. It falls from there in a smooth curve through the last five of the six points that the report has, from 78 km up to the ground. At the",
            "first of them the fall from the top of the air is " f"{abs(facts['off'][1][0]):.1f} km off the report's height, and the curve starts where the fall is. The report's Mars of 1976 had its ground and its grid a little",
            f"elsewhere: the heights are moved by {facts['off'][0][0]:.1f} km, the latitudes by {facts['off'][0][1]:.3f} and the east longitudes by {facts['off'][0][2]:.3f} degrees, so that the end is on the lander's place, which cameras in orbit have found since.",
            f"The burn that takes the lander out of orbit comes out at {facts['change']:.1f} m/s; the report has {self.DEORBIT[2]:.1f}. When it began was not found: {self.DEORBIT[0] // 60} minutes after the separation is an estimate.",
        ]
        sw.credits(self.place, f"Paths of Viking {self.number}'s orbiter and lander",
                   ["Credit: NASA/JPL; A. S. Konopliv (JPL), who fitted the orbits to the tracking again in 1995, by way of NASA's Navigation and Ancillary Information Facility (NAIF).", "",
                    '"The report" is **W. J. O\'Neil and others, "Viking Navigation", JPL Publication 78-38 (1979)**, https://ntrs.nasa.gov/citations/19800012912 . The pages used are in',
                    "`docs/research/early-planet-reports/`."],
                   [*craft, *lander], {self.FILE: (self.FOLDER, self.SHA[self.FILE], "Viking orbiter ephemeris, Konopliv, 1995"),
                                       f"vl{self.number}.bsp": (self.FOLDER, self.SHA[f"vl{self.number}.bsp"], "The lander's place on Mars; used as a check only")}, corrections, [], after)

    def trims(self, found):
        """The engine's times in the report against where the orbits come nearest: a sentence for the credits."""
        t = [x[2] for x in found if x[2]]
        off = [(name, min(abs(utc(name) - x) for x in t) / 60) for name in self.TRIMS]
        met = [(name, m) for name, m in off if m < 10]
        last = utc("1976-10-01T00:00:00")
        more = [text_of(x) for x in t if x < last and min(abs(utc(name) - x) for name in self.TRIMS) > 600]
        return (f"{len(met)} of the {len(off)} are where two orbits come nearest, within {(lambda k: 'a minute' if k <= 1 else f'{k} minutes')(max(round(m) for _, m in met))}; at the others the file's orbits are less than {self.TRIM_KM} km apart. "
                + (f"On {' and '.join(more)} the orbits come near with no firing in the list." if more else ""))

    def naif_place(self):
        """The lander's place in NAIF's own file: (latitude, east longitude) on today's grid. Today's is laid so that Viking 1's lander is at 47.95137 W (IAU, 2015); on the older one the
        file has that lander at 311.7359 E. So Viking 1's longitude agrees by the way the grid is laid, and only its latitude and Viking 2's place are a check."""
        named = Spk(self.place, f"vl{self.number}.bsp", self.LANDER)
        t = utc(self.PARTS) + DAY                       # before the file is loaded: it loads the leap seconds, and puts away the rest
        named.load()
        km = sp.spkgeo(self.LANDER, t, "IAU_MARS", 499)[0][:3]
        la, lo = np.degrees([np.arcsin(km[2] / np.linalg.norm(km)), np.arctan2(km[1], km[0])])
        return float(la), float(lo + 312.04863 - 311.7359) % 360

    def reference(self):
        craft, lander, corrections, _ = self.path()
        (la, lo), down = self.naif_place(), self.way_down()[1]
        sw.references(self.place, [*(s for s in craft if s.reader.file != "none"), *lander], corrections, [], [], 19750820 + self.number,
                      dict(landing=dict(utc=utc_text(down, 1), latitudeDeg=la, eastLongitudeDeg=lo), orbits=self.orbits()), dates=200)

    def orbits(self):
        """The orbit at the dates for which NASA published it."""
        out = []
        for when, hours, low, tilt in self.PUBLISHED:
            t = utc(when)
            state = self.tracked(t)
            state = state - sg.body(sg.MARS, t)
            a, e, i, *_ = elements(state, t, sg.GM[sg.MARS], "Mars")
            out.append(dict(utc=when, hours=2 * np.pi * np.sqrt(a ** 3 / sg.GM[sg.MARS]) / 3600, lowKm=a * (1 - e) - sg.MARS_KM, tiltDeg=i, published=[hours, low, tilt]))
        return out

    def check(self):
        judge, failed, tracks, doc = sw.check(self.place)
        for o in doc["orbits"]:
            hours, low, tilt = o["published"]
            judge((hours is None or abs(o["hours"] - hours) < 0.1) and (low is None or abs(o["lowKm"] - low) < 25) and (tilt is None or abs(o["tiltDeg"] - tilt) < 1),
                  f"{o['utc'][:10]}: {o['hours']:.2f} h, lowest {o['lowKm']:,.0f} km, tilt {o['tiltDeg']:.1f}; NASA has {hours} h, {low} km, {tilt}")
        la, lo = self.naif_place()
        off = 59.3 * np.hypot(la - self.SITE[0], (lo - self.SITE[1] + 180) % 360 - 180)
        judge(off < 1, f"the lander's place in NAIF's file: {la:.3f} N, {lo % 360:.3f} E, {off:.2f} km from the app's")
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


VIKINGS = [
    Viking(1, CRAFT=-27, LANDER=-327, FILE="vo1_rcon.bsp",
           SHA={"vo1_rcon.bsp": "30f62e1bb7a1546c82fab0dd192d5706b528747397716448a53d8d131d542a31", "vl1.bsp": "d6a82a13b66234df85960abaa267070fdb04ad4591c6db9636674b581a695c70"},
           # Table 3: the orbit away from Earth, in its equator and equinox of 1950: time, least distance, e, tilt, node, argument of periapsis, seconds since periapsis
           INJECTED=("1975-08-20T21:52:43.4", 6_561.0, 1.3482, 29.29, 104.48, -159.71, 136.9),
           # Table 4: around the Sun after the first correction, ecliptic of 1950: the same, with days since perihelion. The hour is smudged: with 18:59 the orbit misses Mars's by four times as much
           CORRECTED=("1975-08-27T19:59:12", 149.779e6, 0.25008, 4.48, 146.72, 198.68, -10.0076), FIRST_MPS=4.684,
           # Table 5: the orbits past Mars, in Mars's equator and equinox of date, each from the correction before it
           APPROACH=[("1976-06-10T11:00:00", (5_510.5, 1.9175, 38.44, 132.18, 12.98, "1976-06-19T20:37:50")), ("1976-06-15T14:00:00", (5_561.6, 1.8856, 38.01, 129.87, 15.38, "1976-06-19T22:54:09"))],
           LATE_MPS=(50.540, 60.142), MARS_FROM="1976-06-16T00:00:00", FIRES="1976-06-19T22:20:43", BURN_SECONDS=2_269, BURN_MPS=1_097.27,
           # Table 6, revolution 2, which has no e; Table 7 on page 167 has 0.833. 0.8332 has its highest point within half a minute of the table's, and makes the burn the size that was published
           FIRST_ORBIT=(4_907.19, 0.8332, 37.87, 129.796, 39.7596, "1976-06-21T17:28:15"), TRIM="1976-06-21T17:27:40",
           PASSES=("14,800", "16:45", "5,200", "16:28"), TRIMS=[f"1976-{x}:00" for x in ("07-09T00:40", "07-14T07:12", "08-03T03:00", "09-11T19:04", "09-20T22:15", "09-24T15:10")],
           SEAM_KM=150, SHUT="1980-08-08T00:00:00",
           # NSSDC: (date, hours, lowest point in km, tilt)
           PUBLISHED=[("1976-06-23T00:00:00", 24.66, 1513, 37.9), ("1977-03-13T00:00:00", None, 300, None)],
           PARTS="1976-07-20T08:32:15", DEORBIT=(420, 1_760, 156.310), ENTRY=(11_513, 3_635.41, 12.503, 62.151, 4.60989, -16.995, 54.145), SITE=(22.269, 312.049),
           AIR=[(11_652, 78.3, 18.286, 54.072), (11_707, 32.2, 20.447, 50.747), (11_760, 25.8, 21.376, 49.260), (11_943, 4.3, 22.208, 47.932), (12_005, -0.09, 22.224, 47.928), (12_050.8, -1.5, 22.228, 47.931)]),
    Viking(2, CRAFT=-30, LANDER=-330, FILE="vo2_rcon.bsp",
           SHA={"vo2_rcon.bsp": "e55d25483ddef3b9919a0aaa38d55a86f5d0e734b0a89c65276dc527e8abdb9a", "vl2.bsp": "c038d3e463e03aa40c2cc7a2efb5533be7bbf409ed81b676640070544349d883"},
           INJECTED=("1975-09-09T19:12:24.0", 6_557.1, 1.2474, 29.31, 83.56, -148.66, 130.9),
           # Two last digits are broken in the scan: see measure_sun_method.py
           CORRECTED=("1975-09-19T16:59:12", 150.584e6, 0.24818, 2.92, 165.83, 184.97, 5.6439), FIRST_MPS=8.108,
           APPROACH=[("1976-07-28T01:00:00", (5_050.7, 1.8190, 55.18, 36.52, 81.98, "1976-08-07T11:45:05"))],
           LATE_MPS=(9.223,), MARS_FROM="1976-08-03T00:00:00", FIRES="1976-08-07T11:29:52", BURN_SECONDS=2_375, BURN_MPS=1_100.81, FIRST_ORBIT=None,
           PASSES=("16,700", "12:32", "10,600", "12:18"), TRIMS=[f"1976-{x}:00" for x in ("08-09T17:16", "08-14T08:31", "08-25T17:48", "08-27T20:26", "09-29T04:33", "09-30T21:08")],
           SEAM_KM=150, SHUT=None,
           PUBLISHED=[("1976-08-11T00:00:00", 27.3, 1499, 55.2), ("1976-10-03T00:00:00", None, None, 75), ("1976-12-23T00:00:00", None, 778, 80), ("1977-10-25T00:00:00", 24.0, 300, None)],
           PARTS="1976-09-03T19:19:29", DEORBIT=(420, 1_757, 156.086), ENTRY=(11_357, 3_628.77, 36.476, 243.131, 4.61216, -17.084, 44.754), SITE=(47.668, 134.280),
           AIR=[(11_495, 77.69, 43.258, 233.944), (11_553, 29.80, 45.791, 229.507), (11_606, 24.71, 46.758, 227.597), (11_791.8, 3.12, 47.638, 225.715), (11_856, -1.23, 47.647, 225.683), (11_900.87, -2.8, 47.646, 225.680)]),
]

# ---- the Veneras

class AirFall:
    """A lander's fall through the air of Venus. First the braking, worked out from the drag (sun_gravity.brake); then slow, straight down, as fast as the thickness of the air allows, on the parachutes and
    after them without. How long each part takes is as published. All the way down from there the wind carries it west, the way Venus turns, as fast as it blows at each height."""
    file = "worked out"
    CATCHES = 20.0                               # the wind takes hold in this many seconds

    def __init__(self, enters, state, rows, down, site, loose, wind):
        """state: at the top of the air, from the center of Venus. rows: of sg.brake. site: (latitude, east longitude). wind: (height in km, m/s to the west), upward. loose: (height in km where the parachutes are let go, seconds before the
        landing or None, the speed at the ground in m/s), or None for a craft on its parachute to the end, or the heights that were measured: [(seconds after the entry, km)], the last one the landing."""
        self.enters, self.down = enters, down
        self.first = self.axes(enters) @ state[:3] / np.linalg.norm(state[:3])
        slow = rows[-1]
        self.slow = float(slow[0]), float(slow[1])

        def falls(top, low):
            """(heights, the time to each at 1 m/s at the ground): the speed goes with one over the root of the air's density."""
            h = np.linspace(top, low, 41)
            each = 1000 * np.sqrt(sg.venus_air((h[1:] + h[:-1]) / 2) / sg.venus_air(0)) * -np.diff(h)
            return h, np.r_[0, np.cumsum(each)]
        left, points = down - enters - slow[0], [(r[0], r[1]) for r in rows[:-1:5]]
        if isinstance(loose, list):
            loose = [p for p in loose if p[0] > slow[0] + 6]
            points = [*points, (float(slow[0]), float(slow[1])), *loose] if points[-1][0] < slow[0] else [*points, *loose]
            (a, high), (b, low) = loose[-2:]
            self.speeds = 1000 * (slow[1] - high) / (a - slow[0]), 1000 * (high - low) / (b - a), b - a
        elif loose:
            km, before, speed = loose
            h, s = falls(km, 0)
            before = before or s[-1] / speed
            up, su = falls(slow[1], km)
            points += [*zip(slow[0] + su * (left - before) / su[-1], up), *zip(down - enters - before + s[1:] * before / s[-1], h[1:])]
            self.speeds = 1000 * (slow[1] - km) / (left - before), s[-1] / before, before
        else:
            h, s = falls(slow[1], 0)
            points += [*zip(slow[0] + s * left / s[-1], h)]
            self.speeds = 1000 * slow[1] / left, s[-1] / left, left
        self.height = mars.curve(points, first=(rows[1][1] - rows[0][1]) / (rows[1][0] - rows[0][0]), last=-self.speeds[1] / 1000)
        self.ends = slow[0] + 60
        # the wind: how far around the axis of Venus it has carried the lander, in radians
        t = np.append(np.arange(slow[0], down - enters, 2.0), down - enters)
        h = np.array([float(self.height(u)) for u in t])
        blows = np.interp(h, *np.array(wind, float).T) / 1000 * np.clip((t - slow[0]) / self.CATCHES, 0, 1)
        each = blows / ((sg.VENUS_KM + h) * np.cos(np.radians(site[0])))
        west = np.r_[0, np.cumsum((each[1:] + each[:-1]) / 2 * np.diff(t))]
        self.blown = mars.curve(list(zip(t, west)), first=0.0, last=each[-1])
        self.west, self.drift, self.blows = float(west[-1]), float(np.sum((blows[1:] + blows[:-1]) / 2 * np.diff(t))), 1000 * float(blows.max())
        over = sp.latrec(1, *(np.radians([site[1], site[0]]) + [self.west, 0]))
        axis = np.cross(self.first, over)
        self.gone = float(np.arctan2(np.linalg.norm(axis), self.first @ over))
        self.across = np.cross(axis / np.linalg.norm(axis), self.first)
        turns = [(r[0], r[2] * self.gone / slow[2]) for r in rows[::5]]
        self.angle = mars.curve([*turns, (slow[0] + 60, self.gone * (1 + 1e-9))] if turns[-1][0] < slow[0] + 59 else turns, first=rows[1][2] / rows[1][0], last=0.0)

    @staticmethod
    def axes(t):
        return sp.pxform("ECLIPJ2000", "IAU_VENUS", t)

    def edges(self):
        return []

    def at(self, t, center, first, last):
        sg.load()
        out = []
        for s in np.atleast_1d(np.asarray(t, float)):
            u = s - self.enters
            a = float(self.angle(min(u, self.ends)))
            west = float(self.blown(u)) if u > self.slow[0] else 0.0
            out.append(self.axes(s).T @ sp.rotate(west, 3) @ ((sg.VENUS_KM + float(self.height(u))) * (np.cos(a) * self.first + np.sin(a) * self.across)))
        return np.array(out)


# The wind of Venus by height, to the west: (km, m/s), read off the graphs of V. V. Kerzhanovich and others, "Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the
# Atmosphere of Venus", NASA TM-75726 (1979), https://ntrs.nasa.gov/citations/19800014751 , to about 2 m/s. They measured it from the shift of the landers' radio signals. Above and below its graph the last figure holds.
WIND_9_10 = [(0, 1), (8, 1), (10, 5), (14, 13), (18.5, 22), (20, 25), (25, 34.5), (27, 39), (30, 44.5), (32, 49.5), (34, 52), (35, 54.5), (37, 57), (40, 57), (45, 56), (50, 54), (55.3, 49)]   # Figure 4, curve 2
WIND_12 = [(0, 1), (8, 5), (9.3, 9.5), (11, 14), (13.5, 21), (15, 25), (16, 30), (17.5, 35), (20, 39), (22, 39), (24, 41.5), (28, 44), (32.5, 48), (38, 47), (44, 46), (46, 48), (50, 53), (55, 57), (57.5, 57), (59, 54),
           (61, 52), (63, 48), (67, 51)]                                                                                                                                                       # Figure 4, dots
WIND_7 = [(0, 0), (33, 0), (38.5, 4), (44.5, -8), (49, -1), (51.8, 13.5), (61.4, 75.5)]                                                                                                            # Figure 6, B7: a small graph, to about 5 m/s


class Venera:
    """Worked out from Earth to the ground: from the published times and the landing place, and for Venera 9 and 10 from the orbits that their flight controllers printed (NASA TM-75120)."""
    PARTS = 2 * DAY                              # the lander is let go this long before it meets the air
    BURN_SECONDS, ENGINE_DOWN = 160, -25.0       # the burn into orbit: how long is worked out from the engine's push and the craft's mass; its angle to the horizon is the middle of the paper's
    NEAR_KM, AIR_KM = 0.1, 0.02                  # how closely the paths beside Venus are fitted
    ORBIT = TIMES = None
    # Said of Venera 9 and 10, and other for the rest
    SPEED, MOST, SLOWED = "10.7 km/s", "150 to 170 g", "65 km up"
    BLEW = "It is the wind that Venera 9 and 10 measured themselves, by the shift of their radio signals (Figure 4, curve 2, to about 2 m/s)."
    DOWN = "on its parachutes to 50 km, and then without them for 55 minutes, as published."
    PLACE = ""

    def __init__(self, number, **facts):
        self.number, self.key = number, f"venera{number}"
        self.__dict__.update(facts)
        self.place = Place(self.key, 6_000_000)
        self.place.tool = f"build_early_paths.py {self.key}"

    def fetch(self):
        self.place.download({})

    @functools.lru_cache
    def cruise(self):
        """One fall from Earth to the top of the air of Venus: (path, state at the top of the air, facts). The small course corrections on the way are not in it."""
        sg.load()
        t0, te = utc(self.INJECTED), utc(self.ENTERS)
        ts = te - self.PARTS
        lifted = utc(self.LIFTED)
        s = sg.between(EARTH, t0, sg.VENUS, te)
        leaving = s[3:] - sg.body(EARTH, t0)[3:]
        arriving = sp.prop2b(sg.GM[SUN], s, te - t0)[3:] - sg.body(sg.VENUS, te)[3:]
        flown = lambda x: sg.fall(t0, sg.departure(t0, x, lifted)[0], ts)
        east = 0.0
        for _ in range(12):
            # it is slow east of its landing place, by as much as the wind then carries it west
            speed, angle, state, rows, most = sg.way_in(self.SITE[0], self.SITE[1] + east, te, arriving, self.LOAD_KG, self.TOP_KM)
            blown = float(np.degrees(AirFall(te, state, rows, utc(self.LANDED), self.SITE, self.LOOSE, self.WIND).west))
            settled, east = abs(blown - east) < 1e-7, blown
            last = sg.fall(te, state + sg.body(sg.VENUS, te), ts)
            want = last.state(ts)
            for _ in range(10):
                path = flown(leaving)
                miss = path.state(ts)[:3] - want[:3]
                if np.linalg.norm(miss) < 0.05:
                    break
                leaving = leaving - np.linalg.solve(np.array([(flown(leaving + h).state(ts)[:3] - miss - want[:3]) / 1e-5 for h in 1e-5 * np.eye(3)]).T, miss)
            off = path.state(ts)[3:] - want[3:]
            if np.linalg.norm(off) < 1e-6 and settled:
                break
            arriving = arriving + off
        else:
            raise SystemExit("No way to Venus found")
        _, pad, other = sg.departure(t0, leaving, lifted)
        # where the way in would pass the center of Venus without its pull, in the paper's axes (page 4), with the first one the other way round
        q = last.state(te - 1.5 * DAY) - sg.body(sg.VENUS, te - 1.5 * DAY)
        r, v, gm = q[:3], q[3:], sg.GM[sg.VENUS]
        h = np.cross(r, v)
        e = np.cross(v, h) / gm - r / np.linalg.norm(r)
        size, h1 = np.linalg.norm(e), h / np.linalg.norm(h)
        inward = (e / size + np.sqrt(size ** 2 - 1) * np.cross(h1, e / size)) / size
        aside = np.linalg.norm(h) / np.sqrt(v @ v - 2 * gm / np.linalg.norm(r)) * np.cross(inward, h1)
        eta = np.cross(inward, -sg.body(sg.VENUS, te)[:3])
        eta /= np.linalg.norm(eta)
        facts = dict(aim=(-float(aside @ np.cross(inward, eta)), float(aside @ eta)), speed=speed, angle=angle, most=most, slow=rows[-1], pad=pad, other=other, along=float(np.degrees(rows[-1][2])) * np.pi / 180 * sg.VENUS_KM, leaves=float(np.linalg.norm(leaving)))
        return sg.Chain([path, last]), state, rows, facts

    @functools.lru_cache
    def fall(self):
        _, state, rows, _ = self.cruise()
        return AirFall(utc(self.ENTERS), state, rows, utc(self.LANDED), self.SITE, self.LOOSE, self.WIND)

    @functools.lru_cache
    def into_orbit(self):
        """The turn away from the lander, the pass of Venus, the burn into orbit and the printed orbit after it: (rows, facts)."""
        way, *_ = self.cruise()
        a, e, tilt, node, peri, low = self.ORBIT
        low, ts, end = utc(low), utc(self.ENTERS) - self.PARTS, utc(self.ORBIT_END)
        printed = sg.orbit_state(sg.VENUS, a * (1 - e), e, tilt, node, peri, low, "Venus", low)
        near = sg.Chain([sg.fall(low, printed, low - 1800), sg.fall(low, printed, low + 3600)])
        start = way.state(ts)
        venus = lambda t: sg.body(sg.VENUS, t)
        around = np.cross((printed - venus(low))[:3], (printed - venus(low))[3:])
        around /= np.linalg.norm(around)
        guess = [None]

        def turned(t):
            """The turn at ts that leads to the orbit's place at t."""
            goal = near.state(t)
            if guess[0] is None:
                r1, r2 = (start - venus(ts))[:3], (goal - venus(t))[:3]
                x = r1 / np.linalg.norm(r1)
                m = np.array([x, np.cross(around, x), around])
                guess[0] = m.T @ sg.lambert(m @ r1, m @ r2, t - ts, sg.GM[sg.VENUS]) - (start - venus(ts))[3:]
            path, burns = None, guess[0]
            fly = lambda b: sg.fall(ts, start + np.r_[np.zeros(3), b], t)
            for _ in range(10):
                path = fly(burns)
                miss = path.state(t)[:3] - goal[:3]
                if np.linalg.norm(miss) < 0.01:
                    break
                burns = burns - np.linalg.solve(np.array([(fly(burns + h).state(t)[:3] - miss - goal[:3]) / 1e-5 for h in 1e-5 * np.eye(3)]).T, miss)
            guess[0] = burns
            push = goal[3:] - path.state(t)[3:]
            up = (goal - venus(t))[:3]
            return path, burns, push, float(np.degrees(np.arcsin(-(push @ up) / np.linalg.norm(push) / np.linalg.norm(up))))
        first, last = low + 240, low + 480                   # its engine points further down the sooner it burns
        for _ in range(8):
            middle = (first + last) / 2
            path, turn, push, down = turned(middle)
            first, last = (middle, last) if down < self.ENGINE_DOWN else (first, middle)
        t0, t1 = middle - self.BURN_SECONDS / 2, middle + self.BURN_SECONDS / 2
        burn, change, *_ = sg.burn(t0, path.state(t0), t1, near.state(t1))
        orbit = sg.fall(t1, near.state(t1), end)
        r, v = (path.state(ts + 60) - venus(ts + 60))[:3], (path.state(ts + 60) - venus(ts + 60))[3:]
        in_air = np.degrees(np.arcsin(abs(around @ (v / np.linalg.norm(v)))))
        facts = dict(turn=1000 * float(np.linalg.norm(turn)), push=1000 * float(np.linalg.norm(push)), change=1000 * change, middle=middle, after=(middle - low) / 60, off=float(in_air))
        return [(ts, Flown(path), CALCULATED, "worked out: turned away from the lander, past the other side of Venus"), (t0, Flown(burn), CALCULATED, "worked out: the burn into orbit"),
                (t1, Flown(orbit), CALCULATED, "the orbit that the flight controllers printed (TM-75120), followed on")], facts

    @functools.lru_cache
    def path(self):
        way, *_ = self.cruise()
        fall, enters, down = self.fall(), utc(self.ENTERS), utc(self.LANDED)
        begins, ts = utc(self.INJECTED), enters - self.PARTS
        out, last = way.paths                    # they were made to meet within some hundred meters; join does the rest
        coast = (Flown(last), CALCULATED, "worked out: the last two days of that fall")
        begin = (begins, Flown(out), CALCULATED, "worked out: one fall from Earth to the top of the air of Venus")
        air = (enters, fall, CALCULATED, "worked out: the fall through the air")
        windows = lambda until: [(EARTH, begins, begins + 3 * DAY), (sg.VENUS, ts - DAY, until)]
        limits = {SUN: 200, EARTH: 1, sg.VENUS: 1}
        if not self.ORBIT:
            craft = sw.stretches(self.place, self.CRAFT, [begin, (ts, *coast), air], windows(down), down)
            return craft, [], sw.join(craft, limits)
        end = utc(self.ORBIT_END)
        craft = sw.stretches(self.place, self.CRAFT, [begin, *self.into_orbit()[0]], windows(end), end)
        lander = sw.stretches(self.place, self.LANDER, [(ts, *coast), air], [(sg.VENUS, ts, down)], down)
        return craft, lander, sw.join(craft, limits) + sw.join(lander, limits)

    def fit(self, path):
        pieces = []
        for s in path:
            near = self.AIR_KM if isinstance(s.reader, AirFall) else self.NEAR_KM
            got, worst = longest(s.at, s.start, s.end, (lambda _: near) if s.center == sg.VENUS else functools.partial(sw.limit_at, s.center), 0.05)
            pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
            print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin[:70]:70} {len(got):5} pieces, max error {1000 * worst:8.1f} m", flush=True)
        return pieces

    def build(self):
        craft, lander, corrections = self.path()
        facts, fall = self.cruise()[3], self.fall()
        print(f"  leaves Earth at {facts['leaves']:.3f} km/s; Baikonur lies {facts['pad']:.1f} degrees off its orbit at the launch (the other way round: {facts['other']:.1f})")
        print(f"  meets the air at {facts['speed']:.2f} km/s, {facts['angle']:.1f} degrees below level, published {self.ANGLE}; at most {facts['most']:.0f} g; slow after {facts['slow'][0]:.0f} s, {facts['slow'][1]:.1f} km up, {facts['along']:.0f} km on")
        print(f"  the wind carries it {fall.drift:.0f} km west; first {fall.speeds[0]:.0f} m/s; the last {fall.speeds[2] / 60:.1f} minutes reach the ground at {fall.speeds[1]:.1f} m/s")
        if self.ORBIT:
            o = self.into_orbit()[1]
            print(f"  passes beside the center by {facts['aim'][0]:,.0f} and {facts['aim'][1]:,.0f} km, planned {self.AIM}")
            print(f"  turns away by {o['turn']:.1f} m/s, published {self.TURN_MPS}; into orbit {o['push']:.1f} (long burn {o['change']:.1f}), published {self.BURN_MPS}; {o['after']:.1f} minutes after the lowest point; way in {o['off']:.1f} degrees off its plane")
        seen_moves(corrections)
        tracks = [(self.CRAFT, self.fit(craft))] + ([(self.LANDER, self.fit(lander))] if lander else [])
        sw.write(self.place, tracks)
        self.credits(craft, lander, corrections)

    def credits(self, craft, lander, corrections):
        facts, fall, n = self.cruise()[3], self.fall(), self.number
        done = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "sun-method.json"), encoding="utf-8"))["oneFall"]
        intro = [f"Everything here is **worked out** (dashed). The Soviet Union never published the tracking of Venera {n}, and neither NAIF nor JPL Horizons has its path."]
        if self.ORBIT:
            intro += ["", f'"The paper" is **S. K. Abramovich and others, "Trajectory and Guidance Parameters in Flight Control of the Venera 9 and Venera 10 Spacecraft", NASA TM-75120 (1977)**, a translation from',
                      "Kosmicheskiye Issledovaniya 14 (1976), 667-673, by the people who steered both craft: https://ntrs.nasa.gov/citations/19770020229 . Its times are Moscow time, three hours ahead of UTC."]
        sentences = [
            "## The way to Venus", "",
            f"One fall from an orbit around Earth to the top of the air of Venus, under the pull of the Sun, the planets and the Moon (`sun_gravity.py`). It leaves Earth 200 km up at {self.INJECTED.replace('T', ' ')} UTC and",
            f"meets the air at {self.ENTERS.replace('T', ' ')} UTC, where it must be to come down at the landing place. " + (self.TIMES if self.TIMES else "Both times are from the paper."),
            f"Nothing else is put in. Two things then come out by themselves: the plane in which it leaves Earth, tilted by 51.5 degrees, passes {facts['pad']:.1f} degrees from Baikonur at the moment of the launch",
            f"(the other plane that could lead there: {facts['other']:.0f}), and it meets the air as below.", "",
            "The craft corrected its course twice on the way, by some m/s. Those are left out. **How far off it may be:** the same method, on three craft whose paths to Venus are known, started and ended at their known places, was off by at most",
            ", ".join(f"{km['worstKm']:,} km ({name})" for name, km in done.items()) + ". The ends of a Venera's own path are known less well, so this is no proven limit.", "",
            "## The entry and the fall", "",
            "| | Here | Published |", "|---|---|---|",
            f"| Speed at the top of the air | {facts['speed']:.2f} km/s | {self.SPEED} |", f"| Below level | {facts['angle']:.1f} degrees | {self.ANGLE} degrees |",
            f"| Greatest braking | {facts['most']:.0f} g | {self.MOST} |", f"| Slowed to 250 m/s | {facts['slow'][1]:.0f} km up, after {facts['slow'][0]:.0f} s | {self.SLOWED} |", "",
            f"The braking is worked out from the drag of a ball of {self.LOAD_KG} kg for each square meter (NTRS 20120006657, which also has the published figures) in the air of Venus. After it the lander comes down as fast",
            "as the thickness of the air allows: " + self.DOWN, f"At the ground this fall has {fall.speeds[1]:.1f} m/s.", "",
            f"All the way down the wind carries it west, the way Venus turns: by **{fall.drift:.0f} km**, with {fall.blows:.0f} m/s at most. " + self.BLEW, "From V. V. Kerzhanovich and others, \"Venera-11 and Venera-12: Preliminary Estimates for the Wind Speed and Turbulence in the Atmosphere of Venus\", NASA TM-75726 (1979), a translation:",
            "https://ntrs.nasa.gov/citations/19800014751 . The figures are read off its graph by eye, and only the wind along the lines of latitude is in it.", "",
            "## The landing place", "",
            f"NASA's history of 2018: {abs(self.SITE[0]):g} {'N' if self.SITE[0] > 0 else 'S'}, {self.SITE[1]:g} E. " + self.PLACE]
        if self.ORBIT:
            o = self.into_orbit()[1]
            sentences += ["", "## The orbit around Venus", "",
                          "The paper prints the orbit as it was at the first passage of its ascending node. It is followed from there under the pull of Venus and the Sun. Checks that were not put in:", "",
                          "| | Here | The paper |", "|---|---|---|",
                          f"| Where the way in would pass the center of Venus without its pull | {facts['aim'][0]:,.0f} and {facts['aim'][1]:,.0f} km | {self.AIM[0]:,} and {self.AIM[1]:,} km (planned) |",
                          f"| Angle between the way in and the plane of the orbit (it also speaks for the choice of the pole, below) | {o['off']:.1f} degrees | none, by plan |",
                          f"| The turn away from the lander, two days before | {o['turn']:.1f} m/s | {self.TURN_MPS} m/s |", f"| The burn into orbit | {o['push']:.0f} m/s | {self.BURN_MPS} m/s |", "",
                          f"The burn begins {o['after'] - self.BURN_SECONDS / 120:.0f} minutes after the lowest point of the later orbit, where the engine points 25 degrees below the horizon: the paper has 20 to 30. How long it burned was not found; {self.BURN_SECONDS} s",
                          f"is worked out from the push of the engine and the mass of the craft. Over its {(utc(self.ORBIT_END) - utc(self.ORBIT[5])) / (2 * np.pi * np.sqrt(self.ORBIT[0] ** 3 / 324_858.6)):.0f} turns the tilt, the node, the direction and the height of the lowest point change as in the paper's Figure 5.", "",
                          "The paper counts its angles from the equator of Venus and does not say which pole it used. Here it is the one in use from 1970 on, 273.0 degrees right ascension and 66.0 declination (1950). No page",
                          "with those two figures was found: they are from memory, and the checks above are what speaks for them. With today's pole, 1.1 degrees away, the way in would be 11 to 15 degrees off the plane.", "",
                          self.ENDED]
        sw.credits(self.place, f"Path of Venera {n}" if not lander else f"Paths of Venera {n}'s orbiter and lander", intro, [*craft, *lander], {}, corrections, [], sentences)

    def reference(self):
        craft, lander, corrections = self.path()
        facts = self.cruise()[3]
        extra = dict(landing=dict(utc=utc_text(utc(self.LANDED), 1), latitudeDeg=self.SITE[0], eastLongitudeDeg=self.SITE[1]),
                     entry=dict(utc=utc_text(utc(self.ENTERS), 1), kmPerSecond=facts["speed"], degrees=facts["angle"], published=self.ANGLE))
        if self.ORBIT:
            o = self.into_orbit()[1]
            extra["burns"] = dict(turnMps=o["turn"], turnPublished=self.TURN_MPS, orbitMps=o["push"], orbitPublished=self.BURN_MPS)
        sw.references(self.place, [*craft, *lander], corrections, [], [], 19700000 + self.number, extra, dates=60)

    def check(self):
        judge, failed, tracks, doc = sw.check(self.place)
        t = utc(self.LANDED)
        sg.load()
        km = AirFall.axes(t) @ piece_at(tracks[self.LANDER if self.ORBIT else self.CRAFT][-1], jd_of(t))
        off = np.linalg.norm(km - sg.VENUS_KM * sp.latrec(1, *np.radians([self.SITE[1], self.SITE[0]])))
        judge(off < 0.1, f"the path ends {off:.3f} km from the landing place")
        if self.ORBIT:
            b = doc["burns"]
            judge(abs(b["turnMps"] - b["turnPublished"]) < 5 and abs(b["orbitMps"] - b["orbitPublished"]) < 100, f"the burns: {b}")
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


BLEW_12 = "It is the wind that Venera 12 measured in December 1978, also by day and near the equator (Figure 4, dots, to about 2 m/s). This craft's own was measured too, but its figures were not found."
PLACE_1975 = ("It is known to about 150 km. The paper has {}, on the map of Venus of 1975, whose pole and count of longitude are not today's. Its times are the times at Venus. NASA's are later by exactly the time that "
              "the signal took to Earth, and its history says that the Soviet Union announced only when the signal came.")
PLACE_2018 = "It is known to about 150 km, as for the other landers. A Soviet review of 1982 (NASA TM-77198) has it within half a degree."
VENERAS = [
    # The landing places are NASA's (Siddiqi, "Beyond Earth", 2018). TOP_KM: where the entry is counted. LOAD_KG: for each square meter of drag (NTRS 20120006657).
    Venera(7, CRAFT=-1907, LIFTED="1970-08-17T05:38:22", INJECTED="1970-08-17T07:03:00", ENTERS="1970-12-15T04:58:38", LANDED="1970-12-15T05:34:10", SITE=(-5.0, 351.0), WIND=WIND_7, BLEW="It is the wind that Venera 7 measured itself, by the shift of its radio signal: almost none below 50 km (Figure 6, a small graph, to about 5 m/s).", TOP_KM=135.0, LOAD_KG=677,
           ANGLE="60 to 70", LOOSE=None, SPEED="11.5 km/s (11.2 in the engineers' list)", MOST="422 to 452 g", SLOWED="about 60 km up",
           TIMES="The entry is NASA's, 135 km up, and the fourth stage fired from 06:59 to 07:03 UTC (RussianSpaceWeb). The landing is NASA's 05:34:10; Wikipedia has 05:37:10. The parachute opened at 04:59:10 and the fall on it took 35 minutes, which gives the first.",
           DOWN="on its parachute, which possibly tore: the lander struck the ground at 16.5 m/s. When it tore is not known, so that is left out.",
           PLACE="It was found from the lander's signal alone, on the night side, and is uncertain: from there the angle of the entry comes out at 50 degrees. For the published 60 the place would have to be at least 1,500 km away. The angle may be what is wrong: Russian Wikipedia has a greatest braking of 350 g, which goes with about 50 degrees."),
    # Moscow time less three hours, from TM-75120. ORBIT: half the long axis, e, tilt, node, argument of the lowest point, its time
    Venera(9, CRAFT=-1909, LANDER=-190901, LIFTED="1975-06-08T02:38:00", INJECTED="1975-06-08T04:12:00", ENTERS="1975-10-22T03:53:50", LANDED="1975-10-22T05:08:23", SITE=(31.01, 290.64), WIND=WIND_9_10, TOP_KM=125.0,
           LOAD_KG=367, ANGLE="20.5", LOOSE=(50.0, 55 * 60, None), ORBIT=(62_894, 0.8792, 34 + 10 / 60, 76 + 25 / 60, 314 + 35 / 60, "1975-10-22T03:01:17"), ORBIT_END="1976-03-22T12:01:00",
           TURN_MPS=247.3, BURN_MPS=922.7, AIM=(17_900, 12_500), PLACE=PLACE_1975.format("31.7 N, 290.83 E"),
           ENDED="On March 22, 1976, the Soviet Union announced that the orbiter had done its work (NASA's history). The last contact was not found, so the path ends that day."),
    Venera(10, CRAFT=-1910, LANDER=-191001, LIFTED="1975-06-14T03:00:31", INJECTED="1975-06-14T04:30:06", ENTERS="1975-10-25T03:55:33", LANDED="1975-10-25T05:12:11", SITE=(15.42, 291.51), WIND=WIND_9_10, TOP_KM=125.0,
           LOAD_KG=367, ANGLE="22.2", LOOSE=(50.0, 55 * 60, None), ORBIT=(63_825, 0.8791, 29.5, 107 + 5 / 60, 278 + 10 / 60, "1975-10-25T03:02:19"), ORBIT_END="1976-06-01T12:01:00",
           TURN_MPS=242.2, BURN_MPS=976.5, AIM=(19_300, 8_250), PLACE=PLACE_1975.format("16.03 N, 291.0 E"),
           ENDED="It sent data until at least June 1976 (NASA's history). The last contact was not found, so the path ends on June 1."),
    # When these two left the orbit around Earth, and the second in which they met the air, were not found: 90 minutes after the launch, as Venera 9 and 10, and an hour before the landing
    Venera(13, CRAFT=-1913, LIFTED="1981-10-30T06:04:00", INJECTED="1981-10-30T07:34:00", ENTERS="1982-03-01T02:57:21", LANDED="1982-03-01T03:57:21", SITE=(-7.55, 303.69), WIND=WIND_12, BLEW=BLEW_12, TOP_KM=125.0, LOAD_KG=387,
           ANGLE="18 to 21", LOOSE=(47.0, None, 7.5), SPEED="11.2 km/s", MOST="138 to 167 g", SLOWED="parachute opened 63.5 km up (Venera 14)",
           TIMES="The landing is as published, by the arrival of the signal on Earth if it is as with Venera 9; then it came some four minutes earlier. The times 90 minutes after the launch, for leaving Earth, and an hour before the landing, for the entry, are estimates.",
           DOWN="on its parachute to 47 km, and then without it, so that it reaches the ground at the published 7.5 m/s.", PLACE=PLACE_2018),
    Venera(14, CRAFT=-1914, LIFTED="1981-11-04T05:31:00", INJECTED="1981-11-04T07:01:00", ENTERS="1982-03-05T06:00:11", LANDED="1982-03-05T07:00:11", SITE=(-13.055, 310.19), WIND=WIND_12, BLEW=BLEW_12, TOP_KM=125.0, LOAD_KG=387,
           ANGLE="18 to 21", LOOSE=(47.0, None, 7.5), SPEED="11.2 km/s", MOST="138 to 167 g", SLOWED="parachute opened 63.5 km up (Venera 14)",
           TIMES="The landing is as published, by the arrival of the signal on Earth if it is as with Venera 9; then it came some four minutes earlier. The times 90 minutes after the launch, for leaving Earth, and an hour before the landing, for the entry, are estimates.",
           DOWN="on its parachute to 47 km, and then without it, so that it reaches the ground at the published 7.5 m/s.", PLACE=PLACE_2018),
]


# ---- the Vegas

HALLEY = 1000036
sw._spans[HALLEY] = ("1983-12-01", "1988-04-01", DAY / 4)      # the app glides to its own orbit over the first and the last year


class Beside:
    """A craft in a file for NASA's toolkit that has a comet too: as far from the comet as the file has it, and the comet where JPL Horizons has it today."""
    def __init__(self, place, file, craft, comet):
        self.place, self.file, self.craft, self.comet = place, file, craft, comet

    def edges(self):
        return []

    def load(self):
        Spk(self.place, self.file, self.craft).load()

    def at(self, t, center, first, last):
        t = np.atleast_1d(np.asarray(t, float))
        self.load()
        km = np.array([sp.spkgps(self.craft, s, "ECLIPJ2000", self.comet)[0] for s in t])
        return km if center == self.comet else km + sw.from_sun(self.place, self.comet, t) - sw.from_sun(self.place, center, t)

    def state(self, t):
        """From the Sun, km and km/s."""
        a, b, c = self.at([t - 60, t, t + 60], SUN, None, None)
        self.load()
        beside = sp.spkgeo(self.craft, t, "ECLIPJ2000", self.comet)[0][3:]
        x, y = sw.from_sun(self.place, self.comet, [t - 60, t + 60])
        return np.r_[b, beside + (y - x) / 120]


EASES, PAST = 1800, 60          # seconds


class Balloon:
    """A balloon in the air of Venus: places by latitude, east longitude and distance from the center of Venus, on a smooth curve between them."""
    file = "worked out"

    def __init__(self, rows, file="worked out", first=(None, None, None)):
        """rows: (time, latitude, east longitude in degrees and with no jump at 360, km from the center); first: how fast each of the three goes at the start"""
        self.file, self.rows = file, rows
        t = [r[0] - rows[0][0] for r in rows]
        self.curves = [mars.curve(list(zip(t, x)), first=v) for x, v in zip(list(zip(*rows))[1:], first)]

    def edges(self):
        return []

    def at(self, t, center, first, last):
        sg.load()
        t = np.atleast_1d(np.asarray(t, float))
        la, lo, km = (np.array([float(c(s - self.rows[0][0])) for s in t]) for c in self.curves)
        return np.array([AirFall.axes(s).T @ sp.latrec(r, *np.radians([o, a])) for s, a, o, r in zip(t, la, lo, km)])


class Vega(Venera):
    """The lander and the balloon as for a Venera, from the published times and places; the craft from JPL's orbit past Venus, fitted to the tracking, and from the comet back."""
    ARCHIVE = "https://atmos.nmsu.edu/PDS/data/vega_5001/"
    SPK = "vega.1-17.04.1984.bsp"
    FILES = {SPK: ("https://naif.jpl.nasa.gov/pub/naif/VEGA/kernels/spk/", "08eea588b29bea247b0005d4b0f22d9c70d2fecb5605f674943a59769de0c3e2", "Both craft, Halley's Comet and the planets, March 1 to 17, 1986. Integrated by Don Yeomans (JPL) from starting places that Mike A'Hearn gave; made in 1994"),
             "vg1bl_rdr.dat": (ARCHIVE + "data/", "1fdfe4320e802ed63d9b24ee27ebecbee41a5b1cc16b9446c98e985751b44001", "Vega 1's balloon: places by radio telescopes on Earth, and its own readings"),
             "vg2bl_rdr.dat": (ARCHIVE + "data/", "a933a0e510857b8db09c0ede90be1a4ce556c0dde463a93b895e353dbbbf48b6", "Vega 2's balloon, likewise"),
             "vg2lr.dat": (ARCHIVE + "data/", "f838b875b915f6cc8a6e00507795033efc4d4fc5182dec5a9855752c3ca976cd", "Vega 2's lander: pressure, temperature and the height worked out from them")}
    TOP_KM, LOAD_KG, OPENS = 125.0, 412, 38.0    # OPENS: the parachute, this long after the entry
    COMET_FROM, FILE_TO = "1986-03-01T12:01:00", "1986-03-16T12:00:00"
    LOOSE_AFTER = 535.0                          # the parachute is let go this long after it opened (both, by the Soviet table)

    def __init__(self, number, **facts):
        self.number, self.key = number, f"vega{number}"
        self.__dict__.update(facts)
        self.place = Place(self.key, 6_000_000)
        self.place.tool = f"build_early_paths.py {self.key}"

    def fetch(self):
        self.place.download(self.FILES)
        self.place.world(HALLEY)

    def light(self, t):
        """How long the signal takes to Earth, in seconds."""
        sg.load()
        return float(np.linalg.norm(sg.body(sg.VENUS, t)[:3] - sg.body(EARTH, t)[:3])) / 299_792.458

    @functools.lru_cache
    def heights(self):
        """What Vega 2's lander measured, on this lander's own times: [(seconds after the entry, km)]."""
        rows = np.loadtxt(os.path.join(self.place.kernels, "vg2lr.dat"))[:, [1, 4]]
        t, km = rows[:, 0], rows[:, 1] / 1000
        lands = int(np.argmax(km < 0.01))          # the rows after it are from the ground
        ends = float(t[lands])
        left = utc(self.LANDED) - utc(self.ENTERS) - self.OPENS
        self.stretch = (left - self.LOOSE_AFTER) / (ends - self.LOOSE_AFTER)
        own = np.where(t < self.LOOSE_AFTER, t, self.LOOSE_AFTER + (t - self.LOOSE_AFTER) * self.stretch)
        take = range(0, lands - 4, 8)
        return [(float(self.OPENS + own[k]), float(km[k])) for k in take] + [(self.OPENS + left, 0.0)]

    @functools.lru_cache
    def past_venus(self):
        """JPL's orbit past Venus: (path from two days before to the burn after it, the state at its epoch, the time, the lowest point)."""
        epoch, a, e, i, node, peri, mean = self.TABLE
        ep = utc(epoch)
        sg.load()
        own = sp.conics([a * (1 - e), e, *np.radians([i, node, peri, mean]), ep, sg.GM[sg.VENUS]], ep)
        # the plane of the sky: its axis points from Venus to Earth, and the node is counted from the north of Earth's equator of 1950
        z = (sg.body(EARTH, ep) - sg.body(sg.VENUS, ep))[:3]
        z /= np.linalg.norm(z)
        east = np.cross(sp.pxform("B1950", "ECLIPJ2000", 0)[:, 2], z)
        x = np.cross(z, east / np.linalg.norm(east))
        m = np.array([x, np.cross(z, x), z]).T
        state = np.r_[m @ own[:3], m @ own[3:]] + sg.body(sg.VENUS, ep)
        path = sg.Chain([sg.fall(ep, state, utc(self.ENTERS) - self.PARTS), sg.fall(ep, state, utc(self.BURNS))])
        return path, state, ep, sg.closest(sg.Chain([sg.fall(ep, state, ep - 3600), sg.fall(ep, state, ep + 7200)]), sg.VENUS)

    @functools.lru_cache
    def cruise(self):
        """(the way from Earth, the lander's last two days), the state at the top of the air, rows, facts."""
        t0, te, lifted, (first, second) = utc(self.INJECTED), utc(self.ENTERS), utc(self.LIFTED), map(utc, self.CORRECTS)
        ts = te - self.PARTS
        bus = self.past_venus()[0].state(ts)
        arriving, east = (bus - sg.body(sg.VENUS, ts))[3:], 0.0
        for _ in range(20):
            speed, angle, state, rows, most = sg.way_in(self.SITE[0], self.SITE[1] + east, te, arriving, self.LOAD_KG, self.TOP_KM)
            blown = float(np.degrees(AirFall(te, state, rows, utc(self.LANDED), self.SITE, self.heights(), self.WIND).west))
            settled, east = abs(blown - east) < 1e-7, blown
            last = sg.fall(te, state + sg.body(sg.VENUS, te), ts)
            miss = bus[:3] - last.state(ts)[:3]
            if np.linalg.norm(miss) < 0.01 and settled:
                break
            arriving = arriving - miss / (te - ts)
        else:
            raise SystemExit("No way to the landing place found")
        begins = last.state(ts)
        turn = 1000 * float(np.linalg.norm(bus[3:] - begins[3:]))
        # from Earth: with the two course corrections as small as they can be (their squares together) that lead onto the lander's way, followed back to the day of the second
        after = sg.fall(ts, begins, second)
        goal = after.state(second)
        s = sg.between(EARTH, t0, sg.VENUS, te)
        x = np.r_[s[3:] - sg.body(EARTH, t0)[3:], 0, 0, 0]

        def flown(x):
            out = sg.fall(t0, sg.departure(t0, x[:3], lifted)[0], first)
            on = sg.fall(first, out.state(first) + np.r_[np.zeros(3), x[3:]], second)
            return out, on, on.state(second) - goal
        for _ in range(25):
            out, on, off = flown(x)
            slopes = np.array([(flown(x + h)[2] - off) / 1e-6 for h in 1e-6 * np.eye(6)]).T
            step = np.linalg.lstsq(np.r_[slopes, np.c_[np.zeros((3, 3)), np.eye(3)]], -np.r_[off, x[3:]], rcond=None)[0]
            if np.linalg.norm(off[:3]) < 0.05 and np.linalg.norm(step) < 1e-6:
                break
            x = x + step
        else:
            raise SystemExit(f"No way from Earth found: {np.linalg.norm(off[:3]):,.0f} km short")
        leaving = x[:3]
        _, pad, other = sg.departure(t0, leaving, lifted)
        facts = dict(speed=speed, angle=angle, most=most, slow=rows[-1], pad=pad, other=other, along=float(rows[-1][2]) * sg.VENUS_KM, leaves=float(np.linalg.norm(leaving)), turn=turn,
                     corrects=(1000 * float(np.linalg.norm(x[3:])), 1000 * float(np.linalg.norm(off[3:]))))
        return (out, on, after, last), state, rows, facts

    @functools.lru_cache
    def fall(self):
        _, state, rows, _ = self.cruise()
        return AirFall(utc(self.ENTERS), state, rows, utc(self.LANDED), self.SITE, self.heights(), self.WIND)

    @functools.lru_cache
    def to_comet(self):
        """After Venus: (the path from the first burn to the file, the path after the file, the burns in m/s)."""
        beside = Beside(self.place, self.SPK, self.CRAFT, HALLEY)
        t0, t1, t2 = utc(self.BURNS), utc(self.COMET_FROM), utc(self.FILE_TO)
        there, out = beside.state(t1), beside.state(t2)
        sg.load()
        start = self.past_venus()[0].state(t0)
        size = lambda v: 1000 * float(np.linalg.norm(v))
        if self.BURNS_LATE:
            t = utc(self.BURNS_LATE)
            last = sg.fall(t1, there, t)
            way, burns = sg.join(t0, start, [t0], t, last.state(t)[:3])
            paths, sizes = [*way.paths, last], (size(burns[0]), size(last.state(t)[3:] - way.state(t)[3:]))
        else:
            way, burns = sg.join(t0, start, [t0], t1, there[:3])
            paths, sizes = way.paths, (size(burns[0]), size(there[3:] - way.state(t1)[3:]))
        return sg.Chain(paths), sg.fall(t2, out, utc(self.ENDS) + PAST), sizes

    @functools.lru_cache
    def drift(self):
        """The balloon: (tracked, the rest to the last signal, facts). The archive's times are those of the signal's arrival."""
        d = np.loadtxt(os.path.join(self.place.kernels, f"vg{self.number}bl_rdr.dat"))
        d = d[(d[:, 10] > 0) & (d[:, 12] > 0) & (d[:, 14] > 0)]
        zero = utc(self.TABLE[0][:10] + "T00:00:00")
        rows = [(zero + r[0] - self.light(zero + r[0]), float(np.degrees(r[11])), float(np.degrees(r[13])), float(r[9])) for r in d]
        ends = zero + self.LAST_HEARD - self.light(zero + self.LAST_HEARD)
        long = rows[-1][0] - rows[0][0]
        each = (rows[-1][2] - rows[0][2]) / long * np.cos(np.radians(np.mean([r[1] for r in rows]))) / np.cos(np.radians(rows[-1][1]))
        # on at the mean speed, eased from the speed at the last place within half an hour or so; and a minute past the last signal, so that the balloon is there when it comes
        speed, mean = [(b - a) / (rows[-1][0] - rows[-2][0]) for a, b in zip(rows[-2][1:], rows[-1][1:])], (0, each, 0)
        eased = lambda s: [x + m * s + (v - m) * EASES * (1 - np.exp(-s / EASES)) for x, v, m in zip(rows[-1][1:], speed, mean)]
        tail = [(rows[-1][0] + s, *eased(s)) for s in np.linspace(0, ends - rows[-1][0], 60)]
        past = (ends + PAST, *eased(ends + PAST - rows[-1][0]))
        km = lambda rs: sum(float(np.linalg.norm(sp.latrec(b[3], *np.radians([b[2], b[1]])) - sp.latrec(a[3], *np.radians([a[2], a[1]])))) for a, b in zip(rs, rs[1:]))
        gap = max((b[0] - a[0]) / 3600 for a, b in zip(rows, rows[1:]))
        return Balloon(rows, f"vg{self.number}bl_rdr.dat"), Balloon([*tail, past], first=speed), dict(places=len(rows), km=km(rows), hours=long / 3600, mps=1000 * km(rows) / long, more=km(tail), gap=gap, first=rows[0], last=rows[-1], end=tail[-1])

    @functools.lru_cache
    def path(self):
        (out, on, after, last), *_ = self.cruise()
        beside, (way, away, _), (seen, rest, facts) = Beside(self.place, self.SPK, self.CRAFT, HALLEY), self.to_comet(), self.drift()
        begins, (first, second), enters, down, end = utc(self.INJECTED), map(utc, self.CORRECTS), utc(self.ENTERS), utc(self.LANDED), utc(self.ENDS) + PAST
        ts, comet = enters - self.PARTS, utc(self.HALLEY_AT)
        windows = [(EARTH, begins, begins + 3 * DAY), (sg.VENUS, ts - DAY, ts + 7 * DAY), (HALLEY, comet - DAY, comet + DAY)]
        craft = sw.stretches(self.place, self.CRAFT, [
            (begins, Flown(out), CALCULATED, "worked out: from Earth to the first course correction"), (first, Flown(on), CALCULATED, "worked out: to the second course correction"),
            (second, Flown(after), CALCULATED, "worked out: to where the lander is let go"),
            (ts, Flown(self.past_venus()[0]), TRACKED, "JPL's orbit past Venus (TDA 42-93, Table 3), followed under gravity"), (utc(self.BURNS), Flown(way), CALCULATED, "worked out: from Venus to the comet"),
            (utc(self.COMET_FROM), beside, CALCULATED, "NAIF's file, moved with the comet"), (utc(self.FILE_TO), Flown(away), CALCULATED, "worked out: from the end of that file")], windows, end)
        lander = sw.stretches(self.place, self.LANDER, [(ts, Flown(last), CALCULATED, "worked out: the last two days before the landing"), (enters, self.fall(), CALCULATED, "worked out: the fall through the air")],
                              [(sg.VENUS, ts, down)], down)
        balloon = sw.stretches(self.place, self.BALLOON, [(facts["first"][0], seen, TRACKED, f"`vg{self.number}bl_rdr.dat`: tracked by radio telescopes"),
                                                          (facts["last"][0], rest, CALCULATED, "worked out: on at its mean speed to the last signal")], [(sg.VENUS, 0 * DAY - 1e12, 1e12)], facts["end"][0] + PAST)
        limits = {SUN: 200, EARTH: 1, sg.VENUS: 1, HALLEY: 1}
        return craft, [*lander, *balloon], sw.join(craft, limits) + sw.join(lander, limits) + sw.join(balloon, limits)

    def fit(self, path):
        pieces = []
        for s in path:
            near = {sg.VENUS: self.AIR_KM if isinstance(s.reader, AirFall) else self.NEAR_KM, HALLEY: 0.1}.get(s.center)
            got, worst = longest(s.at, s.start, s.end, (lambda _: near) if near else functools.partial(sw.limit_at, s.center), 0.05)
            pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
            print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin[:70]:70} {len(got):5} pieces, max error {1000 * worst:8.1f} m", flush=True)
        return pieces

    @functools.lru_cache
    def passes(self):
        craft, *_ = self.path()
        return [(HALLEY, *sw.closest(craft, HALLEY, self.HALLEY_AT), [(self.HALLEY_KM, 0, "Beyond Earth, 2018", True)])]

    def build(self):
        craft, others, corrections = self.path()
        facts, fall, (low, km), sizes, drift = self.cruise()[3], self.fall(), self.past_venus()[3], self.to_comet()[2], self.drift()[2]
        print(f"  leaves Earth at {facts['leaves']:.3f} km/s; Baikonur lies {facts['pad']:.1f} degrees off its orbit at the launch (the other way round: {facts['other']:.1f}); two course corrections, of {facts['corrects'][0]:.1f} and {facts['corrects'][1]:.1f} m/s")
        print(f"  meets the air at {facts['speed']:.2f} km/s, {facts['angle']:.1f} degrees below level, published {self.ANGLE}; at most {facts['most']:.0f} g, published {self.MOST}; slow after {facts['slow'][0]:.0f} s, {facts['slow'][1]:.1f} km up; heights stretched by {self.stretch:.4f}")
        print(f"  the craft turns away by {facts['turn']:.1f} m/s, passes Venus {km - sg.VENUS_KM:,.0f} km up at {utc_text(low, 0)}, and burns {sizes[0]:.1f} m/s, then {sizes[1]:.1f}")
        print(f"  the wind carries the lander {fall.drift:.0f} km west; it reaches the ground at {fall.speeds[1]:.1f} m/s")
        print(f"  balloon: {drift['places']} places, {drift['km']:,.0f} km in {drift['hours']:.1f} h, {drift['mps']:.1f} m/s, longest gap {drift['gap']:.1f} h; then {drift['more']:,.0f} km to {drift['end'][1]:.1f}, {drift['end'][2]:.1f} E")
        seen_moves(corrections)
        self.approaches = sw.compare(self.passes())
        tracks = [(self.CRAFT, self.fit(craft))] + [(k, self.fit([s for s in others if s.craft == k])) for k in (self.LANDER, self.BALLOON)]
        if self.number == 1:                     # the comet is the same for both craft, and a track of a world may be in one file only on the same dates
            tracks.append(sw.world_track(self.place, HALLEY))
        sw.write(self.place, tracks)
        self.credits(craft, others, corrections)

    def credits(self, craft, others, corrections):
        facts, fall, (low, km), sizes, drift, n = self.cruise()[3], self.fall(), self.past_venus()[3], self.to_comet()[2], self.drift()[2], self.number
        place = lambda la, lo: f"{abs(la):.2f} {'N' if la > 0 else 'S'}, {lo:.2f} E"
        measured = "This lander measured them by the pressure of the air (the archive)" if n == 2 else "They are those of Vega 2's lander, the same craft four days later, by the pressure of the air (the archive); Vega 1's own were not found"
        intro = ["The solid parts are the 16 days around Venus and the drift of the balloon. Both were fitted to the tracking. The rest is **worked out** (dashed).", "",
                 '"42-93" is **J. Ellis and T. McElrath, JPL TDA Progress Report 42-93 (1988)**, https://ipnpr.jpl.nasa.gov/progress_report/42-93/93Y.html : the orbits of both craft past Venus, from Soviet range and Doppler',
                 'measurements and NASA\'s radio telescopes. "42-87" is **the same team\'s "VEGA Pathfinder Navigation for Giotto Halley Encounter" (1986)**, https://ntrs.nasa.gov/citations/19870005923 . "The Soviet report" is **NASA',
                 "TM-88516**, a translation of Pis'ma v Astronomicheskii Zhurnal 12, no. 1 (1986), https://ntrs.nasa.gov/citations/19870009888 ; its times are Moscow time, three hours ahead of UTC, at the arrival of the signal on Earth.",
                 f'"The archive" is **R. D. Lorenz, D. Crisp and L. Huber (2020), VEGA1/VEGA2-V-2/3-VENUS-V1.0, NASA Planetary Data System**, {self.ARCHIVE} .']
        late = (f"| February 10, 1986 | {sizes[1]:.0f} m/s | about 18 m/s (42-87) |" if self.BURNS_LATE else f"| None: what is left over on March 1, 1986 | {sizes[1]:.1f} m/s | none was needed (42-87) |")
        after = [
            "## Past Venus", "",
            f"42-93 prints the orbit past Venus to seven figures, good to {self.GOOD}. It holds from two days before Venus to 14 days after, when no engine fired. Followed under gravity it passes **{km - sg.VENUS_KM:,.0f} km above Venus at",
            f"{utc_text(low, 0)[:-1].replace('T', ' ')} UTC**.", "",
            "The paper gives its angles on the plane of the sky and does not say from which north they are counted. It was found by trying: counted from the north of Earth's equator, little is left for the last correction, as JPL wrote.",
            "The angle at which the lander meets the air played no part in that, and agrees:", "",
            "| | Here | Published |", "|---|---|---|",
            f"| {self.BURNS[:10]}, toward the comet | {sizes[0]:.0f} m/s | the day only |", late, f"| The angle at which the lander meets the air | {facts['angle']:.1f} degrees | {self.ANGLE} degrees |", "",
            f"Counted from the north of the ecliptic, the second row would be {80 if self.BURNS_LATE else 100} m/s, and Vega 1's lander would meet the air at 21.8 degrees. That it is the equator of 1950, and not of 2000, is taken from the age of the paper: it changes the burns by less than 3 m/s.", "",
            "## From Earth to Venus", "",
            f"The path starts 90 minutes after the launch, an estimate for when the craft left its orbit around Earth. The plane in which it leaves then passes {facts['pad']:.1f} degrees from Baikonur at the moment of the launch, which was not",
            f"put in. Two course corrections were made on the way. Their dates and sizes were not found. Here they are on {self.CORRECTS[0][:10]} and {self.CORRECTS[1][:10]}, days chosen because small ones are enough there: {facts['corrects'][0]:.0f} and {facts['corrects'][1]:.0f} m/s.",
            f"Two days before Venus the lander is let go, and the craft turns away from it by {facts['turn']:.0f} m/s.", "",
            "## The lander", "",
            "| | Here | Published |", "|---|---|---|",
            f"| Speed at the top of the air | {facts['speed']:.2f} km/s | {self.SPEED} |", f"| Below level | {facts['angle']:.1f} degrees | {self.ANGLE} degrees |", f"| Greatest braking | {facts['most']:.0f} g | {self.MOST} |",
            f"| Slow, and on the parachute | {facts['slow'][1]:.0f} km up, after {facts['slow'][0]:.0f} s | 64 km, after 38 s |", "",
            "The angles and the braking are from NTRS 20120006657. The times are the Soviet report's, less the time that the signal took: " + f"{self.light(utc(self.LANDED)):.0f} s. The entry is taken 38 s before the parachute opened, as in its Figure 2; the archive's text has 15 s.",
            f"From there on the heights are measured ones. {measured}. They are stretched by {100 * (self.stretch - 1):+.1f}% in time after the parachute was let go, to end at the published time.", "",
            f"The wind carries the lander **{fall.drift:.0f} km** west on the way down. From 53 km up it is the wind that its own balloon met, and below it is what Venera 9 and 10 measured (NASA TM-75726). This lander's own was measured, but its figures were not found.", "",
            f"**The landing place** is the archive's, {place(*self.SITE)}. {self.PLACE}", "",
            "## The balloon", "",
            f"Twenty radio telescopes around the world tracked it. The archive has its place {drift['places']} times, first at {place(drift['first'][1], drift['first'][2])} and last at {place(drift['last'][1], drift['last'][2])}: **{drift['km']:,.0f} km in {drift['hours']:.1f} hours**, {drift['mps']:.0f} m/s, 52 to 55 km up.",
            f"Between them the path is a smooth curve; the longest time without a place is {drift['gap']:.1f} hours. The archive says of the landers' times that they are those of the reception on Earth (dataset.cat, vega_host.cat). Of the balloons' it does not say so,",
            f"and they are taken for that too. The heights come partly from a model of the balloon (dataset.cat). After the last place it goes on (dashed), eased into its mean speed within about half an hour, to its last signal, {drift['more']:,.0f} km farther. The path begins at the first place and not at the lander: {self.LEFT}.", "",
            "## To the comet, and past it", "",
            "After the burn it is one fall under gravity to the first day of NAIF's file" + (", with the last correction on the way." if self.BURNS_LATE else ".") + " In that file the comet is 8,700 to 9,100 km from where JPL has it today, and the planets are not 20 km off (Jupiter 400). So the starting places",
            "of the comet and the craft were off together, and the craft is kept as far from the comet as the file has it, with the comet where JPL has it today. It passes the comet's center as below. After the file it falls on under gravity",
            f"to the day of the last contact, {self.ENDS[:10]}. The hour of that is not published: noon is an estimate.", "",
            "## Checked against Russian files, which were not used", "",
            "NAIF keeps two old files from the Space Research Institute in Moscow with places of the craft around the Sun (https://naif.jpl.nasa.gov/pub/naif/VEGA/misc/ducma/ , vega1_tr.res and ducma.res), in the plane of their own orbits, so the distance from",
            self.RUSSIAN + " (Checked by VegaTests.)"]
        sw.credits(self.place, f"Paths of Vega {n}, its lander and its balloon", intro, [*craft, *others], self.FILES, corrections, self.approaches, after)

    def reference(self):
        craft, others, corrections = self.path()
        facts, (low, km), sizes, drift = self.cruise()[3], self.past_venus()[3], self.to_comet()[2], self.drift()[2]
        extra = dict(landing=dict(utc=utc_text(utc(self.LANDED), 1), latitudeDeg=self.SITE[0], eastLongitudeDeg=self.SITE[1]),
                     entry=dict(utc=utc_text(utc(self.ENTERS), 1), kmPerSecond=facts["speed"], degrees=facts["angle"], published=float(self.ANGLE)),
                     venus=dict(utc=utc_text(low, 1), heightKm=km - sg.VENUS_KM), burnsMps=sizes,
                     balloon=[dict(utc=utc_text(t, 1), latitudeDeg=la, eastLongitudeDeg=lo % 360, heightKm=r - sg.VENUS_KM) for t, la, lo, r in self.drift()[0].rows])
        sw.references(self.place, [*craft, *others], corrections, self.passes(), [HALLEY] if self.number == 1 else [], 19840000 + self.number, extra, dates=40)

    def check(self):
        judge, failed, tracks, doc = sw.check(self.place, None if self.number == 1 else VEGAS[0].place.paths)      # the comet is in Vega 1's file
        t = utc(self.LANDED)
        sg.load()
        km = AirFall.axes(t) @ piece_at(tracks[self.LANDER][-1], jd_of(t))
        off = np.linalg.norm(km - sg.VENUS_KM * sp.latrec(1, *np.radians([self.SITE[1], self.SITE[0]])))
        judge(off < 0.1, f"the path ends {off:.3f} km from the landing place")
        judge(abs(doc["entry"]["degrees"] - doc["entry"]["published"]) < 1, f"the entry: {doc['entry']}")
        judge(doc["burnsMps"][1] < (30 if self.BURNS_LATE else 5), f"the burns: {doc['burnsMps']}")
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


# The wind: what Venera 9 and 10 measured, and from 50 km up what this craft's own balloon did
VEGAS = [
    Vega(1, CRAFT=-66, LANDER=-6601, BALLOON=-6602, LIFTED="1984-12-15T09:16:24", INJECTED="1984-12-15T10:46:24", CORRECTS=("1985-03-10T12:00:00", "1985-05-28T12:00:00"), ENTERS="1985-06-11T02:00:04", LANDED="1985-06-11T03:02:59", SITE=(8.10, 175.85),
         WIND=[*WIND_9_10[:-2], (53, 69), (66, 69)], ANGLE="18.23", MOST="130 g", TABLE=("1985-06-11T02:00:00", -29_521.75, 2.530010, 107.2224, 84.24727, 166.9286, -10.69728),
         BURNS="1985-06-25T12:00:00", BURNS_LATE="1986-02-10T12:00:00", GOOD="4 km and 5 cm/s", LEFT="the Soviet report has the balloon let go 11 and a half minutes earlier, 61 km up. The archive has the last signal come from 8.1 N, 68.8 E, some 270 km from where this path ends",
         RUSSIAN="the Sun can be compared. From July to November 1985 this path is 55,000 to 212,000 km off (10 dates), and from April to May 1986, after the comet, at most 4,000 km (3 dates). Why it is so much farther off before the comet than Vega 2's was not found.",
         PLACE="NASA's history has 8.1 N, 176.7 E and the Soviet report 8.1 N, 176.9 E. The archive's fits the first tracked place of the balloon.", HALLEY_AT="1986-03-06T07:20:06", HALLEY_KM=8_889, ENDS="1987-01-30T12:00:00", LAST_HEARD=48 * 3600 + 38 * 60 + 1),
    Vega(2, CRAFT=-67, LANDER=-6701, BALLOON=-6702, LIFTED="1984-12-21T09:13:52", INJECTED="1984-12-21T10:43:52", CORRECTS=("1985-01-21T12:00:00", "1985-06-09T12:00:00"), ENTERS="1985-06-15T01:59:42", LANDED="1985-06-15T03:00:47", SITE=(-7.14, 177.67),
         WIND=[*WIND_9_10[:-2], (53, 66), (66, 66)], ANGLE="19.08", SPEED="10.8 km/s", MOST="139 g", TABLE=("1985-06-15T02:00:00", -27_461.66, 2.111951, 90.98203, 49.66605, 166.4388, -16.22563),
         BURNS="1985-06-29T12:00:00", BURNS_LATE=None, GOOD="6 km and 32 cm/s", LEFT="it is 107 km north of the landing place, more than any wind could have blown the balloon in the 11 and a half minutes since it was let go. The published landing places are up to 230 km apart",
         RUSSIAN="the Sun can be compared. This path is at most 19,000 km off from July to November 1985 (5 dates), and at most 5,000 km from April to June 1986, after the comet (3 dates).",
         PLACE="NASA's history has 7.2 S, 179.4 E and the Soviet report 7.5 S, 179.8 E. The archive's lies nearest to the first tracked place of the balloon.", HALLEY_AT="1986-03-09T07:20:00", HALLEY_KM=8_030, ENDS="1987-03-24T12:00:00", LAST_HEARD=48 * 3600 + 38 * 60 + 1),
]


MISSIONS = {m.key: m for m in (Mariner4(), *VIKINGS, *VENERAS, *VEGAS)}

if __name__ == "__main__":
    if len(sys.argv) < 3 or sys.argv[1] not in MISSIONS or not {"fetch", "build", "reference", "check"}.issuperset(sys.argv[2:]):
        raise SystemExit(__doc__)
    for command in sys.argv[2:]:
        getattr(MISSIONS[sys.argv[1]], command)()
