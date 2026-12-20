"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/rosetta.paths: Rosetta from launch to its end on comet 67P, its lander Philae from the release to its resting place, and
where the asteroids Steins and Lutetia and the comet are.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_rosetta_paths.py fetch|build|reference|check

fetch      downloads ESA's files from NAIF and the positions JPL Horizons has into tools/missions/.cache/ (files already there are kept)
build      checks the passes, the bounces and the resting place, joins the pieces, fits them, and writes rosetta.paths and the top of ROSETTA-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references

The parts that it shares with the other missions to small worlds are in small_worlds.py.
"""
import functools, os

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import small_worlds as sw
from build_paths import CALCULATED, DAY, EARTH, NAIF, PREDICTED, SUN, TRACKED, seconds
from small_worlds import APPROXIMATE, Place, Spk, utc, utc_text

ROSETTA, PHILAE, MARS, STEINS, LUTETIA, COMET = -226, -226800, 499, 20002867, 20000021, 1000012
place = Place("rosetta", 1_800_000)
place.labels[APPROXIMATE] = "Approximate (ESA's mission file)"
KERNELS = NAIF + "ROSETTA/kernels/"
CRUISE, EARTH_1, MARS_1, EARTH_2, EARTH_3 = (f"{n}_______________{v}.BSP" for n, v in (("ORHR", "00122"), ("ORER", "00031"), ("ORMR", "00052"), ("ORFR", "00067"), ("ORGR", "00096")))
STEINS_WAY, LUTETIA_WAY = "ORHO_______________00077.BSP", "ORHS_______________00109.BSP"
AT_COMET, COMET_WAY = "RORB_DV_257_03___T19_00345.BSP", "CORB_DV_257_03___T19_00345.BSP"
FALL, BOUNCES, RESTS = "LORB_SUN_J2000_SDL_V1_1.BSP", "LORB_C_G_FIXED_RBD_7_V2_0.BSP", "SPICE_PHILAE_CFF_SONC_V2_0.BSP"
FRAMES, SPIN, SPIN_THEN = "ROS_V38.TF", "CATT_DV_257_03_______00344.BC", "CATT_DV_145_02_______00216.BC"
SPK, CK, OLD_CK, FK = KERNELS + "spk/", KERNELS + "ck/", KERNELS + "ck/former_versions/", KERNELS + "fk/"
FILES = {
    CRUISE: (SPK, "0d9673ba5458da8c0e22fc474e95972218a6cd04d7f3c86cced51336e4f75376", 'From launch to the comet: "predicted and reconstructed cruise ephemeris". It does not say which part is which. Made on 2011-02-28.'),
    EARTH_1: (SPK, "5951829f2674edb97b5d9c67afbee6cc44f2cc69ec535b214a4aa03dcc1f90b6", '"Reconstructed ephemeris of 1st Earth flyby."'), MARS_1: (SPK, "cf47d9c4aa8cbfebac2b60086e2b47361dd491a350935f99d8790ed63d4a50f3", '"Reconstructed ephemeris of Mars flyby." Made on 2007-03-01, four days after it; what it has after that day is not used.'),
    EARTH_2: (SPK, "0f3d2dca70017f130380d46568486d338a355c801387469e401528da93864476", '"Predicted ephemeris of 2nd Earth flyby." It was made on 2008-02-19, three months after it.'), EARTH_3: (SPK, "0aa95e3a2015e646589b67dee1b27ee259167050b242447a98a656e3652246b8", '"Predicted ephemeris of 3rd Earth flyby." It was made on 2010-02-01, three months after it.'),
    STEINS_WAY: (SPK, "b6a8efa018b1eb22c9a7e96b0d908a5120aeb70c262eb627f0af0d8fab03bcd4", "Where the flight team had Steins."), LUTETIA_WAY: (SPK, "ff748caacf44fa1829ce5e415deb1e0115e7711c5b44b875cd0feae4aab4fce3", "Where the flight team had Lutetia."),
    AT_COMET: (SPK, "db44973cd562eed33830092466c4c2b5bde785dfd12985ab2e34bc5803c77524", "At the comet: see below."), COMET_WAY: (SPK, "245ef0d7142e7d9b8466e6ae37eb9a6dc5ba8521f4b9877ebf93deef4e1afda3", "Where the flight team had the comet, made with it."),
    FALL: (SPK, "33209e5d4d293cd36f4207728270049d6f7089b2c87a88ba4a0cf762fe72c868", 'Philae from its release to the first touch: "reconstructs the descent trajectory".'),
    BOUNCES: (SPK, "17e399207c8f3b1008e57e9de556ec277e131c2a5d288f84f049376a0cbbfcdc", 'Philae from touch to touch: "to date most reliable reconstruction".'), RESTS: (SPK, "d08e65b0c53b4cc63ab2bf17d799bd5582100c53ab024e36ef6bcf436c7c3b5b", 'Where Philae rests: "The position that this file provides is final."'),
    FRAMES: (FK, "0ae0efe386e897e280c5947ca1d8a2f0248c6d70529d2a01d6d3f04fe426eaed", ""), SPIN: (CK, "b4fab9936f22927da942b6ad953c0f038c38e495e0f238d1133013534e1467ea", "How the comet turned, by the flight team."), SPIN_THEN: (OLD_CK, "a3012a8dad9e2d1cb81f8d4d9d0e42255fec764870f4f4a8a2f943ed028bea9a", ""),
}


# The cruise file was made on February 28, 2011, so all after that day is a forecast. It is right to 903 km in 2014, where the tracking at the comet takes over.
MARS_FILE_MADE = "2007-03-01T16:00:00"         # it goes on to April 26, 2007, so the rest is a forecast, 632 km off at its end: the cruise file takes over
FORECAST_FROM, COMET_FROM = "2011-03-01T00:00:00", "2014-07-20T00:00:00"
PASSES = ((EARTH, "2005-03-04T22:09:14", 2), (MARS, "2007-02-25T01:57:59", 3), (EARTH, "2007-11-13T20:57:23", 3), (STEINS, "2008-09-05T18:38:20", 2), (EARTH, "2009-11-13T07:45:40", 3), (LUTETIA, "2010-07-10T15:44:55", 3))
CRASH = "2016-09-30T10:39:34"                     # by ESA's own reconstruction
sw._spans[COMET] = ("2012-01-01", "2018-01-01", DAY)
sw.LEAST_KM[PHILAE] = 0.001

STATUS = "https://sci.esa.int/web/rosetta/-/"
# body, around (UTC), [(published km, the radius to take off, where, whether it must agree within 1%)]
EVENTS = [(EARTH, PASSES[0][1], [(1954.74, 6378.14, "ESA: https://www.esa.int/Newsroom/Press_Releases/Rosetta_performs_ESA_s_closest-ever_Earth_fly-by", True)]),
          (MARS, PASSES[1][1], [(250.6, 3396.19, STATUS + "40724-rosetta-status-report-no-76", True)]),
          (EARTH, PASSES[2][1], [(5301, 6378.14, "planned: " + STATUS + "41758-rosetta-second-earth-swing-by", True)]),
          (STEINS, PASSES[3][1], [(800, 0, STATUS + "43369-rosetta-status-report-no-104", True)]),
          (EARTH, PASSES[4][1], [(2480, 6378.14, STATUS + "46261-preliminary-science-results-from-the-3rd-earth-swingby", True)]),
          (LUTETIA, PASSES[5][1], [(3162, 0, "navigation of July 5: " + STATUS + "47449-lutetia-flyby-navigation-campaign-up-to-7-july-2010", True)])]


class Esa:
    """A craft in one of ESA's files, which are made of thousands of parts. Most meet. Only where the next part begins somewhere else does this have an edge."""
    def __init__(self, file, craft, own, least_km, also=(), name=None):
        """own: what the places are read from, which must be in the files. least_km: the smallest jump that counts."""
        self.file, self.craft, self.own, self.least_km, self.also = name or file, craft, own, least_km, (file, *also)
        self.bounds = np.unique(np.concatenate([bounds_of(f) for f in self.also]))
        ends = [bounds_of(f)[[0, -1]] for f in self.also]
        self.span = max(e[0] for e in ends), min(e[1] for e in ends)

    def load(self):
        if Spk._open != self.also or cassini._loaded is not None:
            cassini.load()
            for f in self.also:
                sp.furnsh(os.path.join(place.kernels, f))
            Spk._open, cassini._loaded = self.also, None

    def state(self, t):
        return np.array(sp.spkgeo(self.craft, t, "ECLIPJ2000", self.own)[0])

    @functools.cached_property
    def jumps(self):
        """{when a jump begins: (when it is over, how far, the change of speed in m/s)}. The craft and the comet can jump up to 1 second apart."""
        self.load()
        inside = self.bounds[(self.bounds > self.span[0] + 1) & (self.bounds < self.span[1] - 5)]
        out = {}
        for g in np.split(inside, np.flatnonzero(np.diff(inside) > 3) + 1):
            a, b = g[0] - 0.5, g[-1] + 0.5
            s, e = self.state(a), self.state(b)
            km = float(np.linalg.norm(e[:3] - s[:3] - (b - a) * (s[3:] + e[3:]) / 2))
            if km > self.least_km:
                out[float(g[0])] = float(g[-1]), km, 1000 * float(np.linalg.norm(e[3:] - s[3:]))
        return out

    def edges(self):
        return sorted(self.jumps)

    def at(self, t, center, first, last):
        t = np.atleast_1d(np.asarray(t, float))
        low = max(first, self.span[0], self.jumps[first][0] if first in self.jumps else first) + 0.01
        high = min(last, self.span[1]) - 0.01
        self.load()
        out = np.empty((len(t), 3))
        for i, s in enumerate(t):
            inside = min(max(s, low), high)
            state = self.state(inside)
            out[i] = state[:3] + state[3:] * (s - inside)
        own = {2002867: STEINS, 2000021: LUTETIA}.get(self.own, self.own)
        return out if own == center else out + sw.from_sun(place, own, t) - sw.from_sun(place, center, t)


@functools.lru_cache
def bounds_of(file):
    """Where the parts of a file begin and end; in a type 19 file also those inside its segments."""
    handle = sp.dafopr(os.path.join(place.kernels, file))
    sp.dafbfs(handle)
    segments = []
    while sp.daffna():
        times, ids = sp.dafus(sp.dafgs(), 2, 6)
        segments.append((*times, *map(int, ids)))
    out = []
    for start, end, _, _, _, kind, _, last in segments:
        out += [start, end]
        if kind == 19:                               # at its end: n + 1 bounds, a directory, n + 1 pointers, a flag and n
            n = int(sp.dafgda(handle, last - 1, last)[1])
            first = last - 2 - n - n // 100 - (n + 1)
            for i in range(first, first + n + 1, 1000):
                out += list(np.atleast_1d(sp.dafgda(handle, i, min(i + 999, first + n))))
    sp.dafcls(handle)
    return np.unique(out)


class Bounces:
    """Philae from its first touch to its last, in the axes that turn with the comet, turned as the flight team had the comet."""
    file = BOUNCES

    def edges(self):
        return []

    def at(self, t, center, first, last):
        assert center == COMET
        return np.array([axes(s).T @ fixed(BOUNCES, s) for s in np.atleast_1d(t)])


def comet_files():
    """Philae's and the comet's files, and how the comet turned."""
    wanted = ("comet",)
    if Spk._open != wanted or cassini._loaded is not None:
        cassini.load()
        for f in (FRAMES, SPIN_THEN, SPIN):
            sp.furnsh(os.path.join(place.kernels, f))
        Spk._open, cassini._loaded = wanted, None


def axes(t):
    """From the J2000 ecliptic to the axes that turn with the comet."""
    comet_files()
    return np.array(sp.pxform("ECLIPJ2000", "67P/C-G_CK", t))


@functools.lru_cache
def segment_of(file):
    handle = sp.spklef(os.path.join(place.kernels, file))
    sp.dafbfs(handle)
    sp.daffna()
    times, _ = sp.dafus(sp.dafgs(), 2, 6)
    middle = (times[0] + times[1]) / 2
    segment, ident, _ = sp.spksfs(PHILAE, middle, 60)
    return segment, ident, float(times[0]), float(times[1])


def fixed(file, t):
    """Philae from the comet's center, in the axes that turn with it."""
    comet_files()
    segment, ident, first, last = segment_of(file)
    inside = min(max(t, first + 1e-3), last - 1e-3)
    state = np.array(sp.spkpvn(segment, ident, inside)[1])
    return state[:3] + state[3:] * (t - inside)


@functools.lru_cache
def sources():
    note = f"`{CRUISE}`"
    return dict(cruise=Esa(CRUISE, ROSETTA, SUN, 0.5), earth1=Esa(EARTH_1, ROSETTA, EARTH, 0.05), mars1=Esa(MARS_1, ROSETTA, MARS, 0.05), earth2=Esa(EARTH_2, ROSETTA, EARTH, 0.05), earth3=Esa(EARTH_3, ROSETTA, EARTH, 0.05),
                steins=Esa(CRUISE, ROSETTA, 2002867, 0.5, (STEINS_WAY,)), lutetia=Esa(CRUISE, ROSETTA, 2000021, 0.5, (LUTETIA_WAY,)),
                approach=Esa(AT_COMET, ROSETTA, SUN, 1), comet=Esa(AT_COMET, ROSETTA, COMET, 0.001, (COMET_WAY,)), fall=Esa(FALL, PHILAE, COMET, 0.001, (COMET_WAY,)), bounces=Bounces())


@functools.lru_cache
def path():
    s = sources()
    end, whole = utc(CRASH), f"`{CRUISE}`"
    windows = [(body, utc(at) - days * DAY, utc(at) + days * DAY) for body, at, days in PASSES] + [(COMET, seconds(COMET_FROM), end), (EARTH, s["cruise"].span[0], s["cruise"].span[0] + 3 * DAY)]
    steins, lutetia = windows[3], windows[5]
    rows = [(s["cruise"].span[0], s["cruise"], APPROXIMATE, whole)]
    def between(source, label, words, first, last, then=(APPROXIMATE, whole)):
        rows.extend([(first, source, label, words), (last, s["cruise"], *then)])
    between(s["earth1"], TRACKED, f"`{EARTH_1}`", *s["earth1"].span)
    between(s["mars1"], TRACKED, f"`{MARS_1}`", s["mars1"].span[0], seconds(MARS_FILE_MADE))
    between(s["earth2"], APPROXIMATE, f"`{EARTH_2}`", *s["earth2"].span)
    between(s["steins"], APPROXIMATE, f"`{CRUISE}` and `{STEINS_WAY}`", *steins[1:])
    between(s["earth3"], APPROXIMATE, f"`{EARTH_3}`", *s["earth3"].span)
    between(s["lutetia"], APPROXIMATE, f"`{CRUISE}` and `{LUTETIA_WAY}`", *lutetia[1:])
    rows += [(seconds(FORECAST_FROM), s["cruise"], PREDICTED, whole + ", its forecast"), (s["approach"].span[0], s["approach"], TRACKED, f"`{AT_COMET}`"), (seconds(COMET_FROM), s["comet"], TRACKED, f"`{AT_COMET}` and `{COMET_WAY}`")]
    rosetta = sw.stretches(place, ROSETTA, rows, windows, end)
    release, touch, rest = s["fall"].span[0], segment_of(BOUNCES)[2], segment_of(BOUNCES)[3]
    philae = sw.stretches(place, PHILAE, [(release, s["fall"], CALCULATED, f"`{FALL}` and `{COMET_WAY}`"), (touch, s["bounces"], TRACKED, f"`{BOUNCES}`")], [(COMET, release, rest)], rest)
    corrections = sw.join(rosetta, {SUN: 1500, COMET: 3, EARTH: 60, MARS: 60, STEINS: 60, LUTETIA: 60}) + sw.join(philae, {SUN: 0, COMET: 0.02})
    # Both end on the app's shape of the comet.
    for last, when, ground, fade in ((rosetta[-1], end, sites()["rosetta"][0], 3600), (philae[-1], rest, sites()["philae"][0], 300)):
        last.offsets.append((when, -1, fade, axes(when).T @ ground - last.source(np.array([when]))[0]))
    return rosetta + philae, corrections


@functools.lru_cache
def sites():
    """Where both rest in the app, on its shape of the comet, and by ESA's files, with the height of those above the shape, in km."""
    end = utc(CRASH)
    ends = axes(end) @ sources()["comet"].at(np.array([end]), COMET, end - 60, end)[0]
    rests = fixed(RESTS, utc("2014-11-13T00:00:00"))
    out = {"rosetta": (*sw.on_shape(COMET, ends), ends), "philae": (*sw.on_shape(COMET, rests), rests)}
    for name, (_, off, _) in out.items():
        if abs(off) > 0.02:
            raise SystemExit(f"{name} rests {1000 * off:.0f} m from the shape: stop.")
    return out


def passes():
    stretches, _ = path()
    return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in EVENTS]


def fetch():
    place.download(FILES)
    for body in (STEINS, LUTETIA, COMET):
        place.world(body)


def bounce_heights():
    """Philae above the app's shape from touch to touch, every 5 seconds, in meters, by ESA's file."""
    _, _, first, last = segment_of(BOUNCES)
    times = np.arange(first, last, 5)
    return times, np.array([1000 * sw.height(COMET, fixed(BOUNCES, t)) for t in times])


def build():
    approaches = sw.compare(passes())
    for name, (ground, off, own) in sites().items():
        _, lon, lat = sp.reclat(own)
        print(f"{name} rests at {ground.round(5).tolist()} km, {np.degrees(lat):.2f}, {np.degrees(lon) % 360:.2f} E; ESA's place is {1000 * off:+.1f} m from the shape")
    times, heights = bounce_heights()
    low, high = int(heights.argmin()), int(heights.argmax())
    print(f"Philae's bounces: {heights[low]:.1f} m at the lowest ({utc_text(times[low], 0)}), {heights[high]:.0f} m at the highest ({utc_text(times[high], 0)})")
    if heights[low] < -5:
        raise SystemExit("A bounce goes more than 5 m into the shape: stop.")
    stretches, corrections = path()
    for c in corrections:
        if c["km"] > (1 if c["center"] == SUN else 0.1):
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.1f} days {'after' if c['after'] else 'before'}")
    parts = {craft: [s for s in stretches if s.craft == craft] for craft in (ROSETTA, PHILAE)}
    sw.write(place, [(ROSETTA, sw.fitted(parts[ROSETTA])), (PHILAE, sw.fitted(parts[PHILAE]))] + [sw.world_track(place, body) for body in (STEINS, LUTETIA, COMET)])
    rosetta, philae = sites()["rosetta"], sites()["philae"]
    sw.credits(place, "Paths of Rosetta and Philae",
               ["Credit: ESA, its flight dynamics team at ESOC, and the ESA SPICE Service; Philae: CNES (SONC), DLR, and B. Grieger and the 7Dwarfs group. The files are from ESA's SPICE archive, at NAIF.", "",
                "**Solid** near Earth in 2005, near Mars in 2007, and from 2014 to the end, as ESA says that those files are reconstructed. The rest of the cruise file is \"predicted and reconstructed\", and it does not say",
                "which part is which, so it is dashed. It was made on February 28, 2011: from then on it is a forecast, through the years in which Rosetta slept. Philae's fall is dashed, as it is worked out from the release. Its",
                "bounces are solid: they are held to pictures of the lander and its shadow, to a print on the ground, and to the times that the lander felt."],
               stretches, FILES, corrections, approaches,
               ["## The jumps in ESA's files", "", "ESA explains them in the file: orbits are fitted to one batch of observations after another, and where two batches join, \"the orbital data are different within the uncertainty with which the",
                f"orbit can be determined\". The cruise file has {len(sources()['cruise'].jumps)} of more than 0.5 km, the largest of {max(j[1] for j in sources()['cruise'].jumps.values()):.0f} km. From the comet's center there are {len(sources()['comet'].jumps)} of more than 1 m since 2014. All are in the table",
                "of joins below 10 m or above: the earlier part is eased onto the later one.", "",
                "## On the comet", "", f"The app's shape is the one by Gaskell and others (SHAPES-CREDITS.md). ESA's place for the end of Rosetta is {1000 * abs(rosetta[1]):.0f} m below it, and that of Philae {1000 * abs(philae[1]):.0f} m below. Both rest on the shape, at the",
                f"nearest point: the last hour of Rosetta and the last five minutes of Philae are moved to end there. Between its touches Philae's path goes at most {-heights[low]:.0f} m into the shape, at {utc_text(times[low], 0)[11:19]}, where it hit",
                f"a cliff, and at most {heights[high]:.0f} m above the ground below it. The fall, worked out from the release, ends 10 seconds late and {1000 * next(c['km'] for c in corrections if c['craft'] == PHILAE):.0f} m from the first touch. It is eased onto that."])


def reference():
    stretches, corrections = path()
    times, heights = bounce_heights()
    extra = dict(sites={name: dict(km=ground.tolist(), esaKm=own.tolist()) for name, (ground, _, own) in sites().items()},
                 bounces=[dict(jdTdb=sw.jd_of(t), km=fixed(BOUNCES, t).tolist(), heightM=round(float(h), 2)) for t, h in list(zip(times, heights))[::12]],
                 turned=[dict(jdTdb=sw.jd_of(t), xAxis=axes(t)[0].tolist(), zAxis=axes(t)[2].tolist()) for t in (utc("2014-11-12T15:34:04"), utc("2014-11-12T17:31:17"), utc(CRASH))])
    sw.references(place, stretches, [c for c in corrections if c["km"] > 1], passes(), [STEINS, LUTETIA], 20261221, extra)


def check():
    judge, failed, *_ = sw.check(place)
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    sw.main(dict(fetch=fetch, build=build, reference=reference, check=check), __doc__)
