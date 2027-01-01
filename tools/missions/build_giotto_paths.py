"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/giotto.paths: Giotto from its departure from Earth to the end of its operations, and Comet Grigg-Skjellerup.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_giotto_paths.py fetch|build|reference|check

fetch      as in build_early_paths.py
build      works the path out, checks it against the reports, joins the pieces, fits them, and writes giotto.paths and the top of GIOTTO-CREDITS.md
reference  writes the reference positions for the tests
check      compares the written file with those references

Two parts of ESA's own tracking are public: twelve days around Halley's Comet (NAIF's file) and the state at Comet Grigg-Skjellerup (one line of ESOC's file, as printed below). The years between
are worked out by sun_gravity.py, as for the other early missions: a craft falls under the Sun, the planets and the Moon, and at the known course corrections its speed changes by the least that
makes the ends meet.
"""
import functools, sys

import numpy as np
import spiceypy as sp

import small_worlds as sw
import sun_gravity as sg
from build_early_paths import HALLEY, Beside, Flown, elements, seen_moves
from build_inner_paths import longest
from build_paths import CALCULATED, DAY, EARTH, NAIF, SUN, TRACKED, text_of
from small_worlds import Place, utc, utc_text

GRIGG = 1000034
sw.WORLDS[GRIGG] = ("Grigg-Skjellerup", "DES=26P;CAP<1993;", 1.3)
sw.NAMES[GRIGG] = "Grigg-Skjellerup"
sw._spans[GRIGG] = ("1990-07-01", "1994-07-01", DAY / 4)       # the app glides to its own orbit over the first and the last year
EARTH_KM, KOUROU = 6_378.14, (5.24, 307.23)


class Giotto:
    CRAFT, key = -78, "giotto"
    SPK = "giotto_19860305_19860317.bsp"
    FILES = {SPK: (NAIF + "GIOTTO/kernels/spk/", "6275c7c08c09835ea97ed4157874a7fccf44798e5fc12d58b76ba960666fe4ce", "Giotto, Halley's Comet and Earth, March 5 to 16, 1986, from ESOC's tracking"),
             "giotto_19860305_19860317.cmt": (NAIF + "GIOTTO/kernels/spk/", "d09d24bf4c0235fe33d066ef4507939bf7d54391d297ca4da7539c2a6f589203", "How it was made, and ESOC's note on it")}
    LIFTED, LEAVES = "1985-07-02T11:23:16", "1985-07-03T19:24:00"
    CORRECTS = "1985-08-26T12:00:00"                        # the day only is known
    FILE_FROM, FILE_TO = "1986-03-05T01:00:00", "1986-03-16T22:00:00"
    # The camera's own figures for the closest approach: Curdt et al. 1988, by way of ESOC's note. The file, made before them, has 629 km at 00:02:59.5.
    HALLEY_AT, HALLEY_KM = "1986-03-14T00:03:01.840", 596.0
    RETURNS = "1986-03-21T12:00:00"                         # three burns between March 17 and April 2; the days are not known
    AIMS = "1990-04-01T12:00:00"                            # between its waking on February 19 and the flyby; not known either
    EARTH_AT, EARTH_UP_KM = "1990-07-02T10:01:18", 22_730.0
    TRIMS = "1992-05-22T12:00:00"
    LAST_TRIM, LAST_TRIM_MPS = "1992-07-08T16:41:00", 1.9793            # the middle of it, less the 12 minutes of the signal
    # ESOC's file of July 1992, at the closest approach: from the middle of the Solar System, in the equator of 1950; Giotto, its speed, and the Sun
    GRIGG_AT, GRIGG_KM = "1992-07-10T15:18:43.600", 200.0
    GRIGG_STATE = (-142124192.2, -37003540.06, -31707947.71, 10.784293, -26.534798, -10.865080)
    GRIGG_SUN = (366295.7289, 470474.2983, 190813.8597)
    TRACKED_TO = "1992-07-14T00:00:00"
    BURNS = [("1992-07-21T14:00:10", 33.3246, 120.25, 16.21), ("1992-07-23T12:13:00", 3.1508, 121.98, 15.89), ("1992-07-23T14:14:00", 1.6322, 121.98, 15.89)]
    END = "1992-07-23T15:00:00"

    def __init__(self):
        self.place = Place(self.key, 400_000)
        self.place.tool = "build_giotto_paths.py"

    def fetch(self):
        self.place.download(self.FILES)
        for comet in (HALLEY, GRIGG):
            self.place.world(comet)

    # ---- the two parts from the tracking

    @functools.lru_cache
    def at_halley(self):
        """The file, moved beside the comet by a fixed amount so that the closest approach is the camera's."""
        beside, t = Beside(self.place, self.SPK, self.CRAFT, HALLEY), utc(self.HALLEY_AT)
        beside.load()
        rel = lambda x: np.array(sp.spkgeo(self.CRAFT, x, "ECLIPJ2000", HALLEY)[0])
        s = rel(t)
        t0 = t - float(s[:3] @ s[3:] / (s[3:] @ s[3:]))
        s = rel(t0)
        self.file_pass = (t0, float(np.linalg.norm(s[:3])))
        shift = s[:3] * (self.HALLEY_KM / self.file_pass[1]) - s[3:] * (t - t0) - s[:3]
        sun = sw.from_sun(self.place, HALLEY, [t])[0]
        self.sunward = float(np.degrees(np.arccos(s[:3] @ -sun / np.linalg.norm(s[:3]) / np.linalg.norm(sun))))
        return Moved(beside, shift)

    @functools.lru_cache
    def at_grigg(self):
        """(the state at the pass, where ESOC has it from JPL's comet: time, km; and how far it was moved)."""
        sg.load()
        m, t = sp.pxform("B1950", "ECLIPJ2000", 0), utc(self.GRIGG_AT)
        s = np.array(self.GRIGG_STATE)
        s[:3] -= self.GRIGG_SUN
        # the Sun's own speed, about a hundredth of a km/s, is not in the printed line
        sun = sp.spkgeo(SUN, t, "ECLIPJ2000", 0)[0]
        state = np.r_[m @ s[:3], m @ s[3:] - sun[3:]]
        comet = lambda x: sw.from_sun(self.place, GRIGG, [x])[0]
        speed = (comet(t + 60) - comet(t - 60)) / 120
        rel, v = state[:3] - comet(t), state[3:] - speed
        off = float(-(rel @ v) / (v @ v))
        miss = rel + v * off
        km = float(np.linalg.norm(miss))
        # nearest at the published second and 200 km off, on the side where ESOC's path has it from JPL's comet
        moved = comet(t) + miss * self.GRIGG_KM / km - state[:3]
        self.grigg = dict(off=off, km=km, moved=float(np.linalg.norm(moved)), speed=float(np.linalg.norm(v)),
                          sun=float(np.degrees(np.arccos(miss @ -comet(t) / km / np.linalg.norm(comet(t))))))
        return np.r_[state[:3] + moved, state[3:]]

    # ---- the years between

    @staticmethod
    def axis(ra, dec):
        """A direction in the equator of 1950, on the ecliptic of 2000."""
        return sp.pxform("B1950", "ECLIPJ2000", 0) @ sp.latrec(1, *np.radians([ra, dec]))

    @functools.lru_cache
    def out(self):
        """From Earth to the file: (paths, the speed on leaving, the correction in m/s, degrees off the pad)."""
        t0, tc, t1, lifted = utc(self.LEAVES), utc(self.CORRECTS), utc(self.FILE_FROM), utc(self.LIFTED)
        goal = self.at_halley().state(t1)
        back = sg.fall(t1, goal, tc)
        ecliptic = lambda ra, dec: sp.pxform("J2000", "ECLIPJ2000", 0) @ sp.latrec(1, *np.radians([ra, dec]))
        first = lambda v: sg.departure(t0, v, lifted, 6_576.6, 7.0, KOUROU)
        v = newton(lambda v: sg.fall(t0, first(v)[0], tc).state(tc)[:3] - back.state(tc)[:3], 3.42 * ecliptic(240, -3.4), 1e-6, 0.01)
        state, pad, other = first(v)
        way = sg.fall(t0, state, tc)
        return (way, back), float(np.linalg.norm(v)), 1000 * (back.state(tc) - way.state(tc))[3:], (pad, other)

    def past_earth(self, x):
        """The state nearest to Earth, by two angles for where, one for which way, and the speed far from Earth."""
        r, gm = self.EARTH_UP_KM + EARTH_KM, sg.GM[EARTH]
        up = sp.latrec(1, x[0], x[1])
        east = np.cross([0, 0, 1.0], up)
        east /= np.linalg.norm(east)
        way = np.cos(x[2]) * east + np.sin(x[2]) * np.cross(up, east)
        return np.r_[r * up, np.sqrt(x[3] ** 2 + 2 * gm / r) * way] + sg.body(EARTH, utc(self.EARTH_AT))

    @functools.lru_cache
    def between(self):
        """From Halley by way of Earth to Grigg-Skjellerup: ([paths], {burn: m/s}). The flyby is at the published time and height; the burns are the smallest (their squares together) that lead through it."""
        sg.load()
        t86, t90a, t90, t92, tlast = map(utc, (self.RETURNS, self.AIMS, self.EARTH_AT, self.TRIMS, self.LAST_TRIM))
        tg = utc(self.GRIGG_AT)
        after = sg.fall(utc(self.FILE_TO), self.at_halley().state(utc(self.FILE_TO)), t86)
        here = after.state(t86)
        beside = sg.fall(tg, self.at_grigg(), tlast)
        pushed = beside.state(tlast)
        # the sign of the last trim is not in the log; the one that leaves less for May is taken
        found = []
        for sign in (1, -1):
            before = pushed - np.r_[np.zeros(3), sign * self.LAST_TRIM_MPS / 1000 * self.axis(107.39, 22.07)]
            on = sg.fall(tlast, before, t92)
            found.append(self.solve(here, on, t86, t90a, t90, t92) + (on, sign))
        best = min(found, key=lambda f: f[1]["May 22, 1992"])
        (one, two, out), sizes, x, on, sign = best
        sizes["the other way"] = max(found, key=lambda f: f[1]["May 22, 1992"])[1]["May 22, 1992"]
        return after, one, two, out, on, beside, sizes, sign, x

    def solve(self, here, on, t86, t90a, t90, t92):
        ecliptic = lambda ra, dec: sp.pxform("J2000", "ECLIPJ2000", 0) @ sp.latrec(1, *np.radians([ra, dec]))
        coming, going = ecliptic(242, -4), ecliptic(295, 37)
        up = coming - going
        up /= np.linalg.norm(up)
        way = coming + going
        way /= np.linalg.norm(way)
        up = -up if np.dot(up, going - coming) > 0 else up
        east = np.cross([0, 0, 1.0], up)
        east /= np.linalg.norm(east)
        x = np.array([np.arctan2(up[1], up[0]), np.arcsin(up[2]), np.arctan2(way @ np.cross(up, east), way @ east), 3.52, 0, 0, 0])

        def flown(x):
            low = self.past_earth(x[:4])
            two = sg.fall(t90, low, t90a)
            s = two.state(t90a)
            one = sg.fall(t90a, s - np.r_[np.zeros(3), x[4:]], t86)
            out = sg.fall(t90, low, t92)
            return one, two, out, np.r_[one.state(t86)[:3] - here[:3], out.state(t92)[:3] - on.state(t92)[:3]], np.r_[one.state(t86)[3:] - here[3:], x[4:], on.state(t92)[3:] - out.state(t92)[3:]]

        for turn in range(40):
            one, two, out, miss, burns = flown(x)
            # Nudges that move the far ends by hundreds of km: smaller ones drown in the rounding of the steps. Near the end the slopes hardly change and are kept.
            if turn < 4:
                nudges = np.array([1e-6] * 3 + [1e-5] + [1e-5] * 3)
                slopes = [flown(x + d) for d in np.diag(nudges)]
                a = np.array([(s[3] - miss) / n for s, n in zip(slopes, nudges)]).T
                b = np.array([(s[4] - burns) / n for s, n in zip(slopes, nudges)]).T
            # the smallest burns under the condition that both places are met
            step0 = np.linalg.lstsq(a / 1e6, -miss / 1e6, rcond=None)[0]
            free = np.linalg.svd(a / 1e6 * np.array([1, 1, 1, 1, 1, 1, 1]))[2][-1:].T
            step = step0 + free @ np.linalg.lstsq(b @ free, -(burns + b @ step0), rcond=None)[0]
            print(f"    {turn}: {np.linalg.norm(miss[:3]):14,.1f} {np.linalg.norm(miss[3:]):14,.1f} km; burns {[round(1000 * float(np.linalg.norm(burns[k:k + 3])), 2) for k in (0, 3, 6)]} m/s", flush=True)
            if np.linalg.norm(miss) < 1 and np.abs(step[3:]).max() < 1e-5:    # the joins take up what is left
                break
            x = x + step * min(1, 0.05 / np.abs(step[:3]).max(), 0.3 / np.abs(step[3:]).max())
        else:
            raise SystemExit("No way by Earth found")
        size = lambda v: 1000 * float(np.linalg.norm(v))
        return (one, two, out), {"March 1986": size(burns[:3]), "spring 1990": size(burns[3:6]), "May 22, 1992": size(burns[6:])}, x

    @functools.lru_cache
    def last(self):
        """After the comet: the burns of July 1992 against the axis of the log, as that alone gives the period of 411.3 days."""
        t, state, paths = utc(self.GRIGG_AT), self.at_grigg(), []
        for when, mps, ra, dec in self.BURNS:
            paths.append(sg.fall(t, state, utc(when)))
            t = utc(when)
            state = paths[-1].state(t) - np.r_[np.zeros(3), mps / 1000 * self.axis(ra, dec)]
        paths.append(sg.fall(t, state, utc(self.END) + 60))
        a = elements(state, t, sg.GM[SUN], "ecliptic 1950")[0]
        self.days = float(2 * np.pi * np.sqrt(a ** 3 / sg.GM[SUN]) / DAY)
        return paths

    def flown(self, path):
        """A path worked out; beside the comet it is counted from where Horizons has the comet, as ESOC's state was."""
        place, out = self.place, Flown(path)
        by_planet = out.at
        out.at = lambda t, center, first, last: by_planet(t, SUN, first, last) - sw.from_sun(place, center, np.atleast_1d(t)) if center == GRIGG else by_planet(t, center, first, last)
        return out

    @functools.lru_cache
    def path(self):
        (way, back), *_ = self.out()
        after, one, two, out, on, beside, *_ = self.between()
        rest = self.last()
        halley, earth, grigg = utc(self.HALLEY_AT), utc(self.EARTH_AT), utc(self.GRIGG_AT)
        begins = utc(self.LEAVES) + 60
        rows = [(begins, self.flown(sg.Chain([way, back])), CALCULATED, "worked out: from Earth to the comet"),
                (utc(self.FILE_FROM), self.at_halley(), TRACKED, f"`{self.SPK}`, moved with the comet"),
                (utc(self.FILE_TO), self.flown(sg.Chain([after, one, two])), CALCULATED, "worked out: from the comet back to Earth"),
                (earth, self.flown(sg.Chain([out, on])), CALCULATED, "worked out: from Earth to the second comet"),
                (utc(self.LAST_TRIM), self.flown(sg.Chain([beside, rest[0]])), TRACKED, "ESOC's state at the comet, followed under gravity"),
                (utc(self.TRACKED_TO), self.flown(sg.Chain(rest)), CALCULATED, "worked out: to the last burns")]
        windows = [(EARTH, begins, begins + 3 * DAY), (HALLEY, halley - DAY, halley + DAY), (EARTH, earth - 3 * DAY, earth + 3 * DAY), (GRIGG, grigg - DAY, grigg + DAY)]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, utc(self.END) + 60)
        return craft, sw.join(craft, {SUN: 300, EARTH: 1, HALLEY: 1, GRIGG: 1})

    @functools.lru_cache
    def passes(self):
        craft, _ = self.path()
        return [(HALLEY, *sw.closest(craft, HALLEY, self.HALLEY_AT, 12), [(self.HALLEY_KM, 0, "the camera's figure, Curdt et al. 1988", True)]),
                (EARTH, *sw.closest(craft, EARTH, "1990-07-02T12:00:00", 24), [(self.EARTH_UP_KM, EARTH_KM, "ESA", True)]),
                (GRIGG, *sw.closest(craft, GRIGG, self.GRIGG_AT, 12), [(self.GRIGG_KM, 0, "ESA: about 200 km", True)])]

    def build(self):
        craft, moves = self.path()
        (_, leaves, correction, (pad, other)), (*_, sizes, sign, x) = self.out(), self.between()
        km = lambda v: float(np.linalg.norm(v))
        print(f"  leaves Earth at {leaves:.3f} km/s (found before: 3.42); Kourou {pad:.1f} degrees off its plane ({other:.1f} the other way); correction of August 26, 1985: {km(correction):.1f} m/s")
        print(f"  file's own pass: {utc_text(self.file_pass[0], 1)}, {self.file_pass[1]:.1f} km; {self.sunward:.0f} degrees from the Sun; moved by {km(self.at_halley().shift):.0f} km")
        print(f"  burns {sizes}; the trim of July 8 {'along' if sign > 0 else 'against'} the axis; past Earth at {x[3]:.3f} km/s")
        print(f"  Grigg-Skjellerup: {self.grigg}; then a year of {self.days:.1f} days (published 411.3)")
        seen_moves(moves)
        found = sw.compare(self.passes())
        pieces = []
        for s in craft:
            near = 0.1 if s.center in (HALLEY, GRIGG) else None
            got, worst = longest(s.at, s.start, s.end, (lambda _: near) if near else functools.partial(sw.limit_at, s.center), 0.05)
            pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
            print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin[:60]:60} from {sw.NAMES[s.center]:9} {len(got):4} pieces, max error {1000 * worst:8.1f} m", flush=True)
        sw.write(self.place, [(self.CRAFT, pieces), sw.world_track(self.place, GRIGG)])
        g, when = self.grigg, lambda t: utc_text(t, 1)[:-1].replace("T", " ")
        sw.credits(self.place, "Path of Giotto",
                   ["Credit: ESA (ESOC, flight dynamics: T. Morley); NASA/JPL-Caltech (NAIF, and the comets' orbits). The rest is worked out for this app.", "",
                    "**Solid**: twelve days around Halley's Comet and six around Comet Grigg-Skjellerup, from ESOC's tracking. **Dashed** (Calculated): everything else. ESA's files of those years were not found."],
                   craft, self.FILES, moves, found,
                   ["## At Halley's Comet", "",
                    f"NAIF's file was made from positions that ESOC worked out in March 1986. It passes the comet {self.file_pass[1]:.0f} km off at {when(self.file_pass[0])} UTC. ESOC's own note, kept with the file, gives a better",
                    "figure from the pictures of Giotto's camera (Curdt et al. 1988, Astronomy and Astrophysics 191, L1): **596 km, give or take 2, at 00:03:01.84 UTC**. The path is moved beside the comet by",
                    f"{km(self.at_halley().shift):.0f} km, the same all through, so that it passes as the camera found. The comet is where JPL has it today, some 200 km from where ESOC had it then; the craft keeps its place beside it.", "",
                    "## From Earth to the comet", "",
                    f"Giotto left its orbit around Earth on July 3, 1985, at 19:24 UTC (JPL TDA Progress Report 42-87, https://ipnpr.jpl.nasa.gov/progress_report/42-87/87Y.PDF ). Followed back from the file, it leaves at",
                    f"{leaves:.2f} km/s, and the plane in which it leaves passes {pad:.1f} degrees from Kourou at the launch, which was not put in. One course correction is taken, on August 26, 1985, of {km(correction):.1f} m/s. That there was one",
                    "that day is known (The Space Review, https://www.thespacereview.com/article/1798/2 ), its size is not.", "",
                    "## Back to Earth, and on to Grigg-Skjellerup", "",
                    "ESA gives the flyby of July 2, 1990, as 22,730 km above Earth (https://www.esa.int/Science_Exploration/Space_Science/Giotto_overview ), and Gunter's Space Page the time, 10:01:18 UTC. The path goes",
                    "through that point. The burns that lead there and on are the smallest that do (their squares together). The days of the first two were not found; those here are guesses.", "",
                    "| | Here | Published |", "|---|---|---|",
                    f"| March 1986, toward Earth | {sizes['March 1986']:.0f} m/s | about 110 m/s, as planned before (ESA SP-1066) |",
                    f"| Spring 1990, before the flyby | {sizes['spring 1990']:.1f} m/s | not found |",
                    f"| May 22, 1992 | {sizes['May 22, 1992']:.1f} m/s | not found |", "",
                    "Some pages have 16,300 km for the height of 1990. That is 22,730 km less Earth's radius: a slip. From 16,300 km Earth would have bent the path by 72 degrees, and the two orbits need 64.", "",
                    "## At Comet Grigg-Skjellerup", "",
                    "ESOC's file of July 1992 is in the archive of the magnetometer (T. Morley; NASA Planetary Data System, GIO-C-MAG-4-RDR-GRIGG-SKJELL-V1.0, document/ephemris). Only the place and speed at the closest",
                    f"approach were taken from it. From JPL's comet of today they pass {g['km']:,.0f} km off. How near Giotto really came is not well known: ESOC's file has 15 km, ESA gives about 200 km or 100 to 200, by the brightness",
                    f"that it met. Here it is **200 km at 15:18:43.6 UTC**, for which the path was moved by {g['moved']:,.0f} km. On which side it passed is not agreed either. The signal reached Earth 12 minutes later.", "",
                    f"The last burns, of July 21 and 23, are from ESOC's log in the same archive, against the axis that it lists. That gives a year of {self.days:.1f} days; ESOC's Working Paper 468 has 411.3. The path ends with the last of",
                    "them, on July 23, 1992, when ESA ended the mission; the hour is an estimate. ESA worked out that Giotto passed Earth once more on July 1, 1999, some 220,000 km off. Nobody saw it."])

    def reference(self):
        craft, moves = self.path()
        *_, sizes, sign, x = self.between()
        sw.references(self.place, craft, moves, self.passes(), [GRIGG], 19850056, dict(burnsMps=sizes, lastYearDays=self.last() and self.days, leavesKmPerSecond=self.out()[1]), dates=40)

    def check(self):
        judge, failed, _, doc = sw.check(self.place, self.place.paths.replace("giotto.paths", "vega1.paths"))           # Halley's Comet is in Vega 1's file
        judge(abs(doc["lastYearDays"] - 411.3) < 0.5, f"the last year: {doc['lastYearDays']:.1f} days, published 411.3")
        judge(80 < doc["burnsMps"]["March 1986"] < 130, f"the burns: {doc['burnsMps']}")
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


class Moved:
    """A path beside a comet, moved by a fixed amount."""
    def __init__(self, beside, shift):
        self.beside, self.shift, self.file = beside, shift, beside.file

    def edges(self):
        return []

    def at(self, t, center, first, last):
        return self.beside.at(t, center, first, last) + self.shift

    def state(self, t):
        return self.beside.state(t) + np.r_[self.shift, np.zeros(3)]


def newton(miss, x, nudge, within):
    for _ in range(25):
        m = miss(x)
        if np.linalg.norm(m) < within:
            return x
        x = x - np.linalg.solve(np.array([(miss(x + h) - m) / nudge for h in nudge * np.eye(len(x))]).T, m)
    raise SystemExit(f"Not found: still {np.linalg.norm(m):,.1f} km off")


if __name__ == "__main__":
    if len(sys.argv) < 2 or not {"fetch", "build", "reference", "check"}.issuperset(sys.argv[1:]):
        raise SystemExit(__doc__)
    giotto = Giotto()
    for command in sys.argv[1:]:
        getattr(giotto, command)()
