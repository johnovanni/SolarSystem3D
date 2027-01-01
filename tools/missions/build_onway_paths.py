"""Makes the paths of the spacecraft that are still on their way, and of DART, from JPL Horizons: juice.paths, lucy.paths, psyche.paths, hera.paths and dart.paths
(DART with LICIACube), in src/SolarSystem3D.Core/Data/Embedded/Missions, and the top of each one's credits page.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_onway_paths.py MISSION fetch|build|reference|check       MISSION: juice, lucy, psyche, dart or hera (dart before hera)

fetch      downloads JPL Horizons' positions into tools/missions/.cache/ (files there are kept), and stops if Horizons' notes are not those this was written for
build      joins the pieces, compares the passes with the published ones, fits the path, and writes the .paths file and the credits down to the event sources
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those

Four of them still fly. Before each release: run fetch. If it stops, JPL has a newer path. Then TRACKED_TO, END, NOTES and the passes here need the new values, the folder
.cache/<mission>-horizons goes, and so do the predicted events, the sentence for "predicted" and the end note in Descriptions/<mission>.json.

Everything is as for BepiColombo (build_inner_paths.py): solid (Tracked) to the last tracking that the path was fitted to, dashed (Predicted) after that. Near a world the
path is counted from that world, an asteroid included, as the craft's own navigation has it.
"""
import copy, functools, os, re, sys, time, urllib.parse, urllib.request

import numpy as np

import build_cassini_paths as cassini
import build_paths as base
import build_moon_paths                        # so that the Moon is where the app has it
import small_worlds as sw
from build_inner_paths import HOUR, Akatsuki, Sliced
from build_paths import CALCULATED, DAY, EARTH, PREDICTED, SUN, TRACKED, seconds
from small_worlds import Place, utc, utc_text

MOON, VENUS, MARS, JUPITER, DEIMOS = 301, 299, 499, 599, 402
DINKINESH, DONALDJOHANSON, EURYBATES, POLYMELE, LEUCUS, ORUS, PATROCLUS, PSYCHE, DIDYMOS = (20152830, 20052246, 20003548, 20015094, 20011351, 20021900, 20000617, 20000016, 20065803)
DIMORPHOS, MENOETIUS = 120065803, 120000617    # their moons, by JPL's numbers
sw.WORLDS.update({DINKINESH: ("Dinkinesh", "152830;", 0.3595), DONALDJOHANSON: ("Donaldjohanson", "52246;", 2.0), EURYBATES: ("Eurybates", "3548;", 31.9), POLYMELE: ("Polymele", "15094;", 10.5),
                  LEUCUS: ("Leucus", "11351;", 17.1), ORUS: ("Orus", "21900;", 25.4), PATROCLUS: ("Patroclus", "617;", 56.5), PSYCHE: ("Psyche", "16;", 111.0),
                  DIDYMOS: ("Didymos", "65803;", 0.365)})
sw.NAMES.update({k: v[0] for k, v in sw.WORLDS.items()} | {DIMORPHOS: "Dimorphos", MENOETIUS: "Menoetius", JUPITER: "Jupiter", DEIMOS: "Deimos"})
# What Horizons calls the body itself where the asteroid's own number means the middle of it and its moon, or is not known there
AT = {EURYBATES: 920003548, POLYMELE: 920015094, PATROCLUS: 920000617, DIDYMOS: 920065803}


class OnWay(Akatsuki):
    """One craft, from one chain of solutions. PASSES: [(world, time of the closest approach in UTC, days to each side counted from the world, step in seconds, published figures)]."""
    NAME, ORBITS, BURNS, JOINED, OTHERS, WORLDS, MOONS = "", {}, [], [], [], [], []
    NOTES = ()                                  # what Horizons' notes on the craft say, with every run of spaces made one
    EARTH_DAYS, AFTER = 2, []                   # AFTER: windows more, [(center, from, to, step)]
    WORDS = ("JPL Horizons: the navigation team's path, fitted to tracking", "JPL Horizons: the navigation team's prediction")
    MOST_KM = {SUN: 1_000, EARTH: 20, MOON: 20, VENUS: 20, MARS: 20, JUPITER: 200}
    GM = {EARTH: 398_600.44, MOON: 4_902.8, VENUS: 324_858.59, MARS: 42_828.38}
    LEAST_JUMP_KM = 0.05                        # a smaller step between two solutions, in samples a minute apart or closer, is left to the interpolation
    DENSE, LEAST_SPEED = 60, 2e-4               # seconds; km/s: where the interpolated samples miss Horizons' own speed by more, as in burns and between solutions, they are taken every minute
    LIMIT = 1_500_000
    INTRO, AFTERWORDS = [], []

    def __init__(self, place=None):
        self.place = place or Place(self.key, self.LIMIT)
        self.place.tool = f"build_onway_paths.py {self.place.key}"

    @property
    def RAW(self):
        out = [("earth-0", EARTH, self.START, base_iso(seconds(self.START) + (self.EARTH_DAYS + 1) * DAY), 60)] if self.EARTH_DAYS else []
        for body, when, days, step, _ in self.PASSES:
            a, b = (base_iso(utc(when) + k * (days + 0.5) * DAY) for k in (-1, 1))
            out.append((f"pass-{sw.NAMES[body].lower()}-{when[:10]}", body, a, min(b, self.END), step))
        out += [(f"stay-{sw.NAMES[c].lower()}", c, a, b, step) for c, a, b, step in self.AFTER]
        return out + [("sun", SUN, self.START, self.END, HOUR)]

    @functools.cached_property
    def SAMPLES(self):
        """The same with more samples where they are needed, which come first."""
        windows = [(seconds(a), seconds(b)) for _, a, b in self.WINDOWS]
        dense = []
        for name, center, a, b, step in self.RAW:
            if step <= self.DENSE:
                continue
            t, off = self.sampled(name).speed_error()
            spans = []
            for s in t[off > self.LEAST_SPEED]:
                if center == SUN and any(x < s < y for x, y in windows):
                    continue
                first, last = max(s - 8 * step, seconds(a)), min(s + 8 * step, seconds(b))
                if spans and first <= spans[-1][1] + 8 * step:
                    spans[-1][1] = last
                else:
                    spans.append([first, last])
            dense += [(f"{name}-dense-{base_iso(x)[:13]}", center, base_iso(np.ceil(x)), base_iso(np.floor(y)), self.DENSE) for x, y in spans]
        return dense + self.RAW

    @functools.lru_cache
    def sliced(self, name):
        _, center, _, _, step = next(x for x in self.SAMPLES if x[0] == name)
        return Sliced(self.sampled(name), self.LEAST_JUMP_KM if step <= self.DENSE else 5.0, self.GM.get(center, 0.0))

    def source(self):
        return OnWay.Source(self)

    class Source(Akatsuki.Source):
        def edges(self):
            """Where a stretch must end: where a solution does, and where the finer samples begin and end; of those from the Sun only what lies outside the windows of the worlds."""
            m, out = self.mission, set()
            windows = [(c, seconds(a), seconds(b)) for c, a, b in m.WINDOWS]
            for name, center, a, b, step in m.SAMPLES:
                own = set(m.sliced(name).edges()) if step <= m.DENSE else set()
                if "-dense-" in name:
                    own |= {seconds(a), seconds(b)}
                inside = lambda t: next((c for c, x, y in windows if x < t < y), SUN)
                out |= {t for t in own if inside(t) == center}
            return sorted(out)

        def at(self, t, center, first, last):
            """By the first series from that center which has the middle of the stretch: no stretch goes from one series to another."""
            middle = (first + last) / 2
            for name, of, a, b, _ in self.mission.SAMPLES:
                if of == center and seconds(a) <= middle <= seconds(b):
                    return self.mission.sliced(name).at(t, middle, middle)
            raise SystemExit(f"No samples from {sw.NAMES[center]} at {base.text_of(middle)}")

    @property
    def WINDOWS(self):
        out = [(EARTH, self.START, base_iso(seconds(self.START) + self.EARTH_DAYS * DAY))] if self.EARTH_DAYS else []
        # shorter windows first: the Moon's lies within Earth's
        out += [(body, *(min(base_iso(utc(when) + k * days * DAY), self.END) for k in (-1, 1))) for body, when, days, *_ in sorted(self.PASSES, key=lambda p: p[2])]
        return out + [(c, a, b) for c, a, b, _ in self.AFTER]

    @property
    def EVENTS(self):
        return [(body, when, figures) for body, when, _, _, figures in self.PASSES]

    @functools.lru_cache
    def sampled(self, name):
        _, center, a, b, step = next((x for x in self.RAW if x[0] == name), None) or next(x for x in self.SAMPLES if x[0] == name)
        return self.place.exact_series(f"craft{-self.CRAFT}-{name}", self.CRAFT, AT.get(center, center), seconds(a), seconds(b), step, True)

    @functools.lru_cache
    def path(self):
        source, tracked = self.source(), seconds(self.TRACKED_TO)
        rows = [(seconds(self.START), source, TRACKED, self.WORDS[0])]
        if tracked < seconds(self.END):
            rows.append((tracked, source, PREDICTED, self.WORDS[1]))
        craft = sw.stretches(self.place, self.CRAFT, rows, [(c, seconds(a), seconds(b)) for c, a, b in self.WINDOWS], seconds(self.END))
        for k, part in enumerate(craft):        # of two predicted parts the later one, an older plan, is moved onto the earlier one
            part.rank = -k if part.label == PREDICTED else 0
        return craft, sw.join(craft, self.MOST_KM | {w: self.MOST_KM.get(w, 20) for w in sw.WORLDS})

    def all(self):
        return [self, *(other(self.place) for other in self.OTHERS)]

    def ask(self):
        """What Horizons says about the path today. Stops if that is not what this tool was written for."""
        url = base.API + "?" + urllib.parse.urlencode(dict(format="text", COMMAND=f"'{self.CRAFT}'", OBJ_DATA="YES", MAKE_EPHEM="NO"))
        plain = re.sub(r"\s+", " ", urllib.request.urlopen(urllib.request.Request(url, headers=base.AGENT), timeout=300).read().decode())
        time.sleep(1)
        gone = [n for n in self.NOTES if n not in plain]
        if gone:
            raise SystemExit(f"JPL Horizons' notes on {self.NAME} have changed: there may be a newer path. Read the top of this file. Not there any more: {gone}")
        print(f"Horizons' notes on {self.NAME}: " + "; ".join(self.NOTES), flush=True)

    def fetch(self):
        for craft in self.all():
            craft.ask()
            super(OnWay, craft).fetch()
        for body in self.WORLDS:
            self.place.world(body)
        for moon in self.MOONS:
            self.moon_series(moon)

    @functools.lru_cache
    def moon_series(self, moon):
        """Samples of a moon of an asteroid from that asteroid, for each of its windows: moon = (moon, its asteroid or planet, [(from, to)], step)"""
        body, world, spans, step = moon
        return [self.place.series(f"moon-{body}-{k}", body, AT.get(world, world), seconds(a), seconds(b), step) for k, (a, b) in enumerate(spans)]

    def moon_track(self, moon):
        body, world, spans, _ = moon
        pieces = []
        for (a, b), series in zip(spans, self.moon_series(moon)):
            got, worst = sw.fit(series.at, seconds(a), seconds(b), lambda km: min(0.05, max(0.002, 1e-4 * km)))
            pieces += [(s, e, world, TRACKED if b <= "2026" else PREDICTED, c) for s, e, c in got]
            print(f"{sw.NAMES[body]}, {a[:10]} to {b[:10]}: {len(got)} pieces, max error {1000 * worst:.1f} m")
        return body, pieces

    def build(self):
        crafts, stretches, corrections, found, tracks = self.all(), [], [], [], []
        for craft in crafts:
            path, moved = craft.path()
            print(f"{craft.NAME}:")
            for c in moved:
                print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
            found += sw.compare(craft.passes())
            tracks.append((craft.CRAFT, sw.fitted(path)))
            stretches, corrections = stretches + path, corrections + moved
        tracks += [sw.world_track(self.place, body) for body in self.WORLDS] + [self.moon_track(moon) for moon in self.MOONS]
        print("bytes: " + ", ".join(f"{t} {292 * len(p):,}" for t, p in tracks))
        sw.write(self.place, tracks)
        shown = [c for c in corrections if c["km"] >= 0.05]
        words = [f"{len(corrections) - len(shown)} more joins, of under 50 m, are not in the table: most are where samples an hour apart go over to samples a minute apart, in burns and where one",
                 "of the navigation team's solutions gives way to the next."]
        sw.credits(self.place, self.TITLE, self.INTRO, stretches, {}, shown, found, words + self.AFTERWORDS)

    def asked(self, t, center):
        """Where a new request to Horizons has the craft, for the references."""
        return base.horizons_at(str(self.CRAFT), AT.get(center, center), t)

    def reference(self):
        stretches, corrections, edges = [], [], []
        for craft in self.all():
            path, moved = craft.path()

            class Asked:
                file, mine = "JPL Horizons", craft          # kept here, as the places are asked for after the loop
                def edges(self):
                    return []
                def at(self, t, center, first, last):
                    return self.mine.asked(np.atleast_1d(np.asarray(t, float)), center)
            for x in path:
                x.reader = Asked()
            stretches, corrections, edges = stretches + path, corrections + moved, edges + craft.source().edges()
        moons = []
        for body, world, spans, _ in self.MOONS:
            for a, b in spans:
                t = np.round(np.linspace(seconds(a) + 60, seconds(b) - 60, 12))
                moons += [dict(id=body, center=world, jdTdb=base.jd_of(x), xKm=p[0], yKm=p[1], zKm=p[2]) for x, p in zip(t, base.horizons_at(body, AT.get(world, world), t).tolist())]
        sw.references(self.place, stretches, corrections, [], self.WORLDS, 20270101, dict(moons=moons) if moons else None)
        if edges:
            self.away_from_cuts()

    def check(self):
        judge, failed, tracks, doc = sw.check(self.place, None if self.key != "hera" else Dart().place.paths)
        for body, *_ in self.MOONS:
            worst = max(float(np.linalg.norm(base.evaluate(tracks[body], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]])) for r in doc["moons"] if r["id"] == body)
            judge(worst < 0.2, f"{sw.NAMES[body]}: worst {1000 * worst:.1f} m from Horizons")
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


def base_iso(t):
    return build_moon_paths.iso(t)


NOTE = "JPL Horizons' notes on the craft"


class Juice(OnWay):
    CRAFT, key, NAME, TITLE = -28, "juice", "JUICE", "Path of JUICE"
    START, TRACKED_TO, END = "2023-04-14T12:45:00", "2026-11-18T00:00:00", "2031-07-21T06:28:00"
    NOTES = ("juice_orbc_000120_230414_310721_v01 2023-Apr-14 2031-Jul-21", "November 18, with prediction thereafter.")
    PASSES = [(MOON, "2024-08-19T21:15:00", 0.35, 60, []),
              (EARTH, "2024-08-20T21:56:13.5", 2, 60, [(13_209.3, 0, NOTE, True)]),
              (VENUS, "2025-08-31T05:28:51", 2, 60, [(11_141.1, 0, NOTE, True)]),
              (EARTH, "2026-09-28T11:45:11.5", 2, 60, [(15_018.3, 0, NOTE, True)]),
              (EARTH, "2029-01-17T19:00:00", 2, 60, [])]
    AFTER = [(JUPITER, "2031-07-10T00:00:00", END, 120)]
    INTRO = ["Credit: ESA; ESA's flight dynamics team, by way of JPL Horizons.", "",
             "One path, Horizons' object -28, ESA's file `juice_orbc_000120_230414_310721_v01`: fitted to tracking to 2026-11-18 (**solid**), then ESA's prediction to 2031-07-21",
             "(**dashed**, Predicted), a few hours before JUICE is to pass Ganymede and fire its engine to go into orbit around Jupiter. ESA's plan for the years at Jupiter is not in",
             "Horizons."]


class Lucy(OnWay):
    CRAFT, key, NAME, TITLE = -49, "lucy", "Lucy", "Path of Lucy"
    START, TRACKED_TO, END = "2021-10-16T10:35:00", "2026-11-22T00:00:00", "2033-03-13T16:40:00"
    NOTES = ("Data fit through 2026-Nov-22, prediction thereafter", "lcy_211016_330313_260731_OD100-R-DSM3-P-TCM37a-P_v3 2021-Oct-16 2033-Mar-13")
    LIMIT = 2_000_000
    PASSES = [(EARTH, "2022-10-16T11:04:30", 2, 30, [(359.7, 6378.14, NOTE, False)]),
              (DINKINESH, "2023-11-01T16:54:41", 1, 60, [(430.6, 0, NOTE, True)]),
              (EARTH, "2024-12-13T04:15:45", 2, 30, [(356.4, 6378.14, NOTE, False)]),
              (DONALDJOHANSON, "2025-04-20T17:51:16", 1, 60, [(961.4, 0, NOTE, True)]),
              (EURYBATES, "2027-08-11T19:41:00", 2, 60, []), (POLYMELE, "2027-09-15T03:12:00", 2, 60, []), (LEUCUS, "2028-04-18T19:33:00", 2, 60, []),
              (ORUS, "2028-11-11T20:50:00", 2, 60, []), (EARTH, "2030-12-26T07:44:00", 2, 60, [(614.9, 6378.14, NOTE + ", from an older plan", False)]), (PATROCLUS, "2033-02-27T18:39:00", 2, 60, [])]
    WORLDS = [DINKINESH, DONALDJOHANSON, EURYBATES, POLYMELE, LEUCUS, ORUS, PATROCLUS]
    MOONS = [(MENOETIUS, PATROCLUS, (("2033-02-20T00:00:00", "2033-03-06T00:00:00"),), 1800)]
    INTRO = ["Credit: NASA/SwRI; KinetX's navigation team, by way of JPL Horizons.", "",
             "One path, Horizons' object -49, the file `lcy_211016_330313_260731_OD100-R-DSM3-P-TCM37a-P_v3`: fitted to tracking to 2026-11-22 (**solid**), then the team's prediction",
             "to 2033-03-13 (**dashed**, Predicted), two weeks after the last planned pass, of Patroclus and Menoetius.", "",
             "Patroclus and Menoetius go around each other. The path is counted from Patroclus itself, and Patroclus is where JPL has the middle of the two, 150 km away: so Lucy is right",
             "beside them, and the pair is up to that far from its place around the Sun."]


class Psyche(OnWay):
    CRAFT, key, NAME, TITLE = -255, "psyche", "Psyche", "Path of Psyche"
    START, TRACKED_TO, END = "2023-10-13T15:24:00", "2026-12-10T00:00:00", "2029-02-27T12:19:00"
    NOTES = ("December 10, prediction thereafter.", "psyche_rec_231013-231018_v1 2023-Oct-13 15:21 2023-Oct-16")
    PASSES = [(MARS, "2026-05-15T19:28:03", 2, 60, [(4_609, 3389.5, "NASA/JPL, after the flyby", True)])]
    WORLDS = [PSYCHE]
    MOST_KM = OnWay.MOST_KM | {SUN: 32_000}     # the plan of December 10 begins that far from the prediction of November
    INTRO = ["Credit: NASA/JPL-Caltech/ASU; the mission's navigation team, by way of JPL Horizons.", "",
             "One path, Horizons' object -255: the team's solutions, fitted to tracking to 2026-12-10 (**solid**), then its plan to 2029-02-27 (**dashed**, Predicted), when the craft is",
             "to be near the asteroid and its approach begins. The plan for the orbits around Psyche is not in Horizons.", "",
             "The electric engines push for months at a time, which bends the path all the way."]


class Licia(OnWay):
    CRAFT, key, NAME = -210, "dart", "LICIACube"
    START, TRACKED_TO, END = "2022-09-11T23:16:00", "2023-04-01T00:00:00", "2023-03-31T23:59:00"
    NOTES = ("licia_2022_254_2023_091_rec_v04 2022-Sep-11 23:15 2023-Apr-01 00:00",)
    EARTH_DAYS = 0
    PASSES = [(DIDYMOS, "2022-09-26T23:17:11", 1, 30, [])]
    WORDS = ("JPL Horizons: LICIACube's reconstructed path", "")


class Dart(OnWay):
    CRAFT, key, NAME, TITLE, OTHERS = -135, "dart", "DART", "Paths of DART and LICIACube", [Licia]
    START, TRACKED_TO, END = "2021-11-24T07:18:00", "2022-09-27T00:00:00", "2022-09-26T23:15:33.365"
    NOTES = ("dart_2022_269_2022_269_spc_v04 2022-Sep-26 23:14:45.3 2022 SEP 26 23:15:33.4",)
    PASSES = [(DIDYMOS, "2022-09-26T23:14:24.1", 1, 30, [])]
    WORLDS = [DIDYMOS]
    # Dimorphos for DART and LICIACube, and for Hera (hera.paths has no track of it: only one file may)
    MOONS = [(DIMORPHOS, DIDYMOS, (("2022-09-24T00:00:00", "2022-09-29T00:00:00"), ("2026-10-18T00:00:00", "2027-01-15T00:00:00")), 600)]
    WORDS = ("JPL Horizons: the final reconstruction of DART's path", "")
    INTRO = ["Credit: NASA/Johns Hopkins APL; JPL's navigation team, and for LICIACube ASI and JPL, by way of JPL Horizons.", "",
             "**DART** (-135): the final reconstruction, from the separation from the rocket to the impact on Dimorphos at 23:14:24.183 UTC on 2022-09-26. **LICIACube** (-210): its",
             "reconstruction, from 2022-09-11 23:15 TDB, when it left DART, to 2023-04-01. Both **solid** all the way."]

    # JPL joins a solution from DART's pictures to the main one, 48 seconds before the impact. It begins 7.6 km beside the main one and comes in 1.3 degrees from it, as if DART had turned
    # by 140 m/s. LICIACube, let go by DART two weeks before, flew within 0.01 degrees of the main one. So only the place and second of the impact are taken from the last solution: the main
    # one goes on to it, straight in the last five minutes, and moved by 1.95 km, of which 0.17 are across the path.
    LAST, LAST_FROM, STRAIGHT = "impact-dense-2s", "2022-09-26T23:05:00", 300.0

    @functools.cached_property
    def RAW(self):
        """The main solution's samples end with the last seconds of the other one in them, so the last minutes have a series of their own."""
        return [(self.LAST, DIDYMOS, self.LAST_FROM, self.END, 2)] + super().RAW

    def straight_on(self, t, main, hit):
        """main(t): the main solution's place. hit: the place of the impact, at the end."""
        t, end = np.asarray(t, float), seconds(self.END)
        last = end - self.STRAIGHT
        speed = (main([last]) - main([last - 120]))[0] / 120
        line = lambda x: main(np.minimum(x, last)) + np.outer(np.maximum(x - last, 0), speed)
        return line(t) + hit - line(np.array([end]))[0]

    @functools.lru_cache
    def sampled(self, name):
        if name != self.LAST:
            return super().sampled(name)
        out = copy.copy(self.place.exact_series(f"craft135-{name}", self.CRAFT, AT[DIDYMOS], seconds(self.LAST_FROM), seconds(self.END), 2, True))
        main = super().sampled(next(x[0] for x in super().RAW if x[1] == DIDYMOS))
        out.km = self.straight_on(out.t, main.at, out.km[-1])
        out.speed = np.gradient(out.km, out.step, axis=0)
        return out

    def asked(self, t, center):
        if center != DIDYMOS or t.min() < seconds(self.LAST_FROM):
            return super().asked(t, center)
        ask = lambda x: base.horizons_at(str(self.CRAFT), AT[DIDYMOS], np.atleast_1d(x))
        return self.straight_on(t, ask, ask(seconds(self.END))[0])


class Hera(OnWay):
    CRAFT, key, NAME, TITLE = -91, "hera", "Hera", "Path of Hera"
    START, TRACKED_TO, END = "2024-10-07T16:10:00", "2026-11-01T00:00:00", "2027-01-13T00:00:00"
    NOTES = ("hera_fsp_000106_241007_270113_v01 2024-Oct-07 16:10 2027-Jan-13 00:00", "Post-launch tracking-data based trajectory through 2026-Nov-01.")
    PASSES = [(MARS, "2025-03-12T12:51:00", 2, 60, [])]
    AFTER = [(DIDYMOS, "2026-10-20T00:00:00", END, 300)]
    MOONS = [(DEIMOS, MARS, (("2025-03-10T00:00:00", "2025-03-15T00:00:00"),), 300)]     # by the app's own orbit of Deimos the pass is 242 km, by JPL's 296
    INTRO = ["Credit: ESA; ESA's flight dynamics team, by way of JPL Horizons.", "",
             "One path, Horizons' object -91, ESA's file `hera_fsp_000106_241007_270113_v01`: fitted to tracking to 2026-11-01 (**solid**), then ESA's prediction to 2027-01-13",
             "(**dashed**, Predicted), ten weeks into the stay at Didymos.", "",
             "Deimos has a track from Horizons for five days around the flyby of Mars."]


MISSIONS = {m.key: m for m in (Juice, Lucy, Psyche, Dart, Hera)}

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in MISSIONS or sys.argv[2] not in ("fetch", "build", "reference", "check"):
        raise SystemExit(__doc__)
    getattr(MISSIONS[sys.argv[1]](), sys.argv[2])()
