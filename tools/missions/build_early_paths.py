"""Makes the paths of the early missions to Mars and Venus in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_early_paths.py MISSION fetch|build|reference|check

MISSION    mariner4 (more follow, one step of the plan at a time)
fetch      downloads the files from NAIF and keeps them in tools/missions/.cache/ (files already there are kept)
build      works the path out, checks it against the reports, joins the pieces, fits them, and writes MISSION.paths and the top of MISSION-CREDITS.md
reference  writes the reference positions for the tests
check      compares the written file with those references

These paths were never archived whole. What is missing is worked out from the numbers that JPL printed, by sun_gravity.py: a craft falls under the Sun, the planets and the Moon, and at
the known course corrections its speed changes by the least that makes both ends meet. The pages are in docs/research/early-planet-reports/, the study in
docs/research/2026-12-23-early-planets-sources.md. What this shares with other missions (joining, fitting, writing) is in small_worlds.py.
"""
import functools, os, sys

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_mars_paths as mars
import small_worlds as sw
import sun_gravity as sg
from build_inner_paths import fitted, longest
from build_paths import CALCULATED, EARTH, NAIF, SUN, TRACKED, text_of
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

MISSIONS = {m.key: m for m in (Mariner4(), *VIKINGS)}

if __name__ == "__main__":
    if len(sys.argv) < 3 or sys.argv[1] not in MISSIONS or not {"fetch", "build", "reference", "check"}.issuperset(sys.argv[2:]):
        raise SystemExit(__doc__)
    for command in sys.argv[2:]:
        getattr(MISSIONS[sys.argv[1]], command)()
