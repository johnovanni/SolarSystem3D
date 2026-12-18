"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/newhorizons.paths: New Horizons from launch to 2050, Jupiter's and Pluto's moons, and Arrokoth.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_newhorizons_paths.py fetch|build|reference|check

fetch      downloads seven of NASA's files, and the positions JPL Horizons has, into tools/missions/.cache/ (files already there are kept)
build      checks the passes of Pluto and Arrokoth, joins the pieces, fits them, and writes newhorizons.paths and the top of NEWHORIZONS-CREDITS.md
reference  writes the reference positions for the tests, from the original files and new Horizons requests
check      compares the written file with those references and with the app's own planets

The file format is described in build_paths.py. Its parts and those of build_cassini_paths.py and build_pioneer_paths.py are used here. All times inside
are seconds past J2000 TDB.
"""
import functools, json, os, random, sys

import numpy as np

import build_cassini_paths as cassini
import build_paths as base
import build_pioneer_paths as pioneer
from build_paths import (CALCULATED, DAY, EARTH, END, EVENT_HEADING, NAIF, PREDICTED, SUN, TRACKED, evaluate, fit, jd_of, pack, piece_at, read_paths,
                         seconds, t_of, text_of)

KERNELS, HORIZONS = os.path.join(base.CACHE, "newhorizons-kernels"), os.path.join(base.CACHE, "newhorizons-horizons")
PATHS, CREDITS = os.path.join(base.OUT, "newhorizons.paths"), os.path.join(base.OUT, "NEWHORIZONS-CREDITS.md")
REFERENCE = os.path.join(os.path.dirname(base.REFERENCE), "newhorizons-reference.json")
utc, utc_text = cassini.utc, cassini.utc_text

CRAFT, JUPITER, PLUTO, CHARON, ARROKOTH = -98, 599, 999, 901, 20486958
LABELS = base.LABELS
NAMES = base.NAMES | {PLUTO: "Pluto", CHARON: "Charon", 902: "Nix", 903: "Hydra", 904: "Kerberos", 905: "Styx", ARROKOTH: "Arrokoth"}
MOONS = {JUPITER: [501, 502, 503, 504], PLUTO: [901, 902, 903, 904, 905]}
# The moons' tracks (TDB). The app glides over a day at each end between its own orbit and JPL's, so JPL's counts alone a day inside: wherever the path
# is stored from the planet (WINDOWS).
MOON_SPANS = {JUPITER: ("2007-02-20", "2007-03-08"), PLUTO: ("2015-07-01", "2015-07-28")}

SPK = NAIF + "pds/data/nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/spk/"
E2J, AFTER_JUPITER, OD077, OD117 = "nh_recon_e2j_v1.bsp", "nh_pred_od077.bsp", "nh_recon_od077_v01.bsp", "nh_recon_od117_v01.bsp"
OD122, OD147, OD161 = "nh_recon_pluto_od122_v01.bsp", "nh_recon_arrokoth_od147_v01.bsp", "nh_pred_alleph_od161.bsp"
ARCHIVE = "JPL Horizons"
FILES = {                                    # SHA-256, and what the file's own notes say
    E2J: ("cf8e3713785f04f62380eda1c44c706420c6d39314d86e9e709451b9c458b4ab",
          '"generated from a navigation solution using radio metric tracking data over the span of the trajectory". Uncertainty, 3-D and 1 sigma: '
          '200 km for "Cruise 1", from Earth to Jupiter, and 10,000 km for "Cruise 2", from Jupiter on. See the note below the table.'),
    AFTER_JUPITER: ("28a68c63c443d4b6d285aa2465326624e08cc389f81aacdd3af3fdbc02ffad0c",
                    'Navigation solution 77: "reconstructed before DCO; predict after DCO", with "a tracking DCO of August 20, 2013 15:26 UTC". See the note '
                    'below the table.'),
    OD077: ("a7304b7c7e6f6e5179cf3fb834b9390cca1934f5274db7761c8d23b7e9fe3da5",
            'Cut from navigation solution 77 before the end of its tracking, August 20, 2013: "a de facto reconstructed SPK".'),
    OD117: ("add442ff6bb4b043b518e0ef1249aab65f70a10f91cd33994e241190b8dbcd4e",
            'Cut from navigation solution 117 before the end of its tracking, July 19, 2015: "a de facto reconstructed SPK".'),
    OD122: ("9c4186d6e444a55ebad769569ebe3640fc8bf5e1eb3f1766c249ae0379ecc434",
            'Navigation solution 122, with tracking to September 27, 2015, where the file ends. Its pass of Pluto is uncertain by 3 to 4 km across and '
            '0.6 seconds along (1 sigma).'),
    OD147: ("3595162b808bfd7e98c9871c538de98b660b905d5ec341191e09c16e59e12ce0",
            'Navigation solution 147, "Pluto to Ulitma Thule Reconstruction" (their spelling), with tracking to February 14, 2019, where the file ends. Its '
            'pass of Arrokoth is uncertain by 0.1 to 0.2 km across and 0.02 seconds along (1 sigma).'),
    OD161: ("02c39b765987ac5332d09c3aa5abdeb162d48241d301b21f3aa818e77025b63a",
            'To 2021-10-01 navigation solution 157, with tracking to June 1, 2022; then solution 161, with tracking to January 25, 2024, 02:47:53.')}
GENERIC = [cassini.LEAPS, cassini.SHAPES]    # kept with Cassini's files, where its functions look for them

# The path: from this time (TDB) on, this source, this label. If one of the segments in NASA's file starts within two seconds of that, from its start.
TRACKING_END = "2026-07-20T19:11:55"         # "tracking data cut-off July 20, 2026 19:11:55 TDB": Horizons' notes on -98
TO_HORIZONS = "2024-01-25T00:00:00"          # just before the tracking in NASA's last file ends
WITHIN_OD161 = "2021-10-01T00:01:09"         # where NASA's last file goes over from solution 157 to 161
NEW_SOLUTION = "2024-06-05T06:00:00"         # where Horizons goes over from solution 165 to 166, found from its positions (its notes: 05:58)
SOURCES = [("2006-01-19T19:51:18", E2J, TRACKED), ("2007-03-19T00:00:00", AFTER_JUPITER, TRACKED), ("2007-09-07T05:00:00", OD077, TRACKED),
           ("2012-05-01T13:47:11", OD117, TRACKED), ("2014-12-08T05:13:17", OD122, TRACKED), ("2015-09-27T06:13:44", OD147, TRACKED),
           ("2019-02-07T00:00:00", OD161, TRACKED), (WITHIN_OD161, OD161, TRACKED), (TO_HORIZONS, ARCHIVE, TRACKED), (NEW_SOLUTION, ARCHIVE, TRACKED), (TRACKING_END, ARCHIVE, PREDICTED)]
ORIGINS = {"2019-02-07T00:00:00": "solution 157", WITHIN_OD161: "solution 161", TO_HORIZONS: "solution 165", NEW_SOLUTION: "solution 166",
           TRACKING_END: "solution 166"}         # where one file holds two
HORIZONS_PIECES = [(TO_HORIZONS, NEW_SOLUTION), (NEW_SOLUTION, END)]      # each is one solution, and gets its own samples
NO_PLANETS = [E2J, AFTER_JUPITER]                 # these hold the craft alone, from whatever center it was near
# Where the path is stored from a planet's, or Arrokoth's, center (TDB). It is also stored from Earth for as long as NASA's file counts from there.
WINDOWS = [(JUPITER, "2007-02-21", "2007-03-07"), (PLUTO, "2015-07-02", "2015-07-27"), (ARROKOTH, "2018-12-25", "2019-01-08")]
SYSTEM_SPAN = ("2007-01-28", "2007-03-31")   # while those two files count from the center of Jupiter and its moons together

# Arrokoth: the New Horizons team's solution lasts for the years given. Outside them, JPL's own orbit from telescopes, moved to meet it.
TEAM_SPAN, TRACK_SPAN, ARROKOTH_STEP = ("1994-01-01", "2034-01-01"), ("1949-01-01", "2051-01-01"), 5 * DAY
TEAM, TELESCOPES = "2486958", "486958;"

FIT_CRUISE_KM, FIT_NEAR_KM, FIT_SMALL_KM = 10.0, 1.0, 0.1
MAX_SPEED_ERROR = 2e-5                       # km/s, between Horizons' own speed and that of the interpolated samples
CHECK_JOINT_KM, CHECK_PUBLISHED, MAX_BYTES = 50.0, 0.01, 2_000_000
RANDOM_DATES, SEED = 20, 20261219

# The closest approaches: body, around (UTC), and every published distance found: km, whether from the surface, and where it is.
# The first one for Pluto and for Arrokoth stops the build if it is over 1% off.
RADII = {JUPITER: 71_492, PLUTO: 1188.3, CHARON: 606.0, ARROKOTH: None}
HORIZONS_NOTES, NASA_PAGE = "JPL Horizons, notes on {}", "https://science.nasa.gov/mission/new-horizons/"
APL_PAGE = "https://pluto.jhuapl.edu/Mission/The-Path-to-Pluto-and-Beyond.php"
TEAM_OVERVIEW = "Mission overview in NASA's Planetary Data System, https://pdssbn.astro.umd.edu/holdings/pds4-nh_documents-v1.0/mission/documents/nh_mission_overview.pdf"
STERN_2015 = "Stern et al. (2015), Science 350, aad1815, https://arxiv.org/abs/1510.07704"
EVENTS = [(JUPITER, "2007-02-28T05:43:40", [(2_304_500, False, HORIZONS_NOTES.format("-98")), (2_300_000, False, APL_PAGE + " (does not say from where)"),
                                            (2_287_744, False, "\"32 Jupiter radii\": " + TEAM_OVERVIEW)]),
          (PLUTO, "2015-07-14T11:48:30", [(13_691, False, STERN_2015), (13_674, False, TEAM_OVERVIEW), (12_500, True, APL_PAGE), (7_800, True, NASA_PAGE)]),
          (CHARON, "2015-07-14T12:02:20", [(29_428, False, TEAM_OVERVIEW), (28_800, True, f"{NASA_PAGE} and {APL_PAGE}")]),
          (ARROKOTH, "2019-01-01T05:33:22", [(3_537.7, False, HORIZONS_NOTES.format("2486958")), (3_500, False, NASA_PAGE + " (does not say from where)"),
                                             (3_500, False, "Horizons, notes on -98; \"~3500 km\", https://arxiv.org/abs/1901.02578")])]


# ---- the sources

def cached(name):
    """Where Cassini's functions keep a series: a full path takes the place of their own folder."""
    return os.path.join(HORIZONS, name)


def wider(name, body, center, start, end, step):
    """What cassini.fetch_series wants, past both ends by six steps, so that the interpolation is as good there."""
    return cached(name), body, center, start - 6 * step, end + 6 * step, step, False


def around_jupiter(body, center):
    return wider(f"{body}@{center}", body, center, *map(seconds, SYSTEM_SPAN), 1800)


def moon_series():
    for planet, moons in MOONS.items():
        for moon in moons:
            yield moon, planet, wider(f"{moon}@{planet}", moon, planet, *map(seconds, MOON_SPANS[planet]), 900)


def arrokoth_parts():
    """Arrokoth from the Sun: (start, end, which solution). The telescopes' solution comes before and after the team's."""
    days = [seconds(d) for d in (TRACK_SPAN[0], *TEAM_SPAN, TRACK_SPAN[1])]
    return list(zip(days, days[1:], (TELESCOPES, TEAM, TELESCOPES)))


def arrokoth_series(start, end, body):
    """A step past both ends: the team's solution starts only eight days before 1994 and ends a week into 2034."""
    steps = int(np.ceil((end - start) / ARROKOTH_STEP)) + 1
    return cached(f"arrokoth-{body.strip(';')}-{jd_of(start):.0f}"), body, SUN, start - ARROKOTH_STEP, start + steps * ARROKOTH_STEP, ARROKOTH_STEP, False


def craft_series():
    """Horizons' New Horizons from the Sun, every 12 hours. They stay a second inside, as the next solution may be many km away."""
    for start, end in HORIZONS_PIECES:
        a, b = seconds(start) + 1, seconds(end) - 1
        yield cached(f"craft-{a:.0f}"), CRAFT, SUN, a, b, (b - a) / np.ceil((b - a) / 43_200), True


def got(wanted):
    return cassini.series(wanted[0], wanted[-1])


@functools.lru_cache
def arrokoth():
    """Arrokoth's path from the Sun in its three parts, and how far each outer one is moved to meet the team's. A move fades over all its years."""
    parts = []
    for a, b, body in arrokoth_parts():
        parts.append(base.Stretch(ARROKOTH, a, b, body, CALCULATED, SUN))
        parts[-1].source = got(arrokoth_series(a, b, body)).at
    before, team, after = parts
    moves = []
    for outer, t, way in ((before, team.start, -1), (after, team.end, 1)):
        km = (team.at(t) - outer.at(t))[0]
        outer.offsets.append((t, way, outer.end - outer.start, km))
        moves.append(float(np.linalg.norm(km)))
    return parts, moves


def arrokoth_at(t):
    parts, _ = arrokoth()
    return np.vstack([next(p for p in parts if p.start <= s <= p.end).at(s) for s in np.atleast_1d(np.asarray(t, float))])


def edges(file):
    return cassini.segment_edges(os.path.join(KERNELS, file), CRAFT)


def system_start():
    return edges(E2J)[-2]                    # where its last segment, from Jupiter's system, starts


def system_end():
    return edges(AFTER_JUPITER)[1]                # where its first one, from there too, ends


def from_file(file, center, start, end, t, exact=False):
    """The craft from NASA's file. Where the file counts from Jupiter and its moons together, and holds no planets, Horizons has Jupiter's place.
    exact asks Horizons for just these times, so that the result does not depend on the samples."""
    path = os.path.join(KERNELS, file)
    if file not in NO_PLANETS or end <= system_start() or start >= system_end():
        return cassini.native(path, CRAFT, 2_486_958 if center == ARROKOTH else center, t, start, end)
    system = JUPITER // 100
    place = (lambda body, c: base.horizons_at(body, c, np.array(t, float))) if exact else (lambda body, c: got(around_jupiter(body, c)).at(t))
    from_system = cassini.native(path, CRAFT, system, t, start, end)
    return from_system + place(system, SUN) if center == SUN else from_system - place(center, system)


# ---- the path

class Stretch(cassini.Stretch):
    def __init__(self, start, end, file, origin, label, center):
        if file == ARCHIVE:
            source = got(next(s for s in craft_series() if s[3] - 2 <= start and end <= s[4] + 2)).at
        else:
            source = functools.partial(from_file, file, center, start, end)
        super().__init__(CRAFT, start, end, file, origin, center, source)
        self.label = label

    def from_sun(self, t):
        return self.at(t) + (arrokoth_at(t) if self.center == ARROKOTH else cassini.center_from_sun(self.center, t))


@functools.lru_cache
def source_starts():
    cassini.load()
    starts = []
    for when, file, _ in SOURCES:
        t = seconds(when)
        nearest = t if file == ARCHIVE else min(edges(file), key=lambda e: abs(e - t))
        starts.append(nearest if abs(nearest - t) < 2 else t)
    return starts + [seconds(END)]


def windows():
    return [(EARTH, source_starts()[0], edges(E2J)[1])] + [(c, seconds(a), seconds(b)) for c, a, b in WINDOWS]


def stretches():
    starts, out = source_starts(), []
    ends = [t for _, *both in windows() for t in both] + [system_start(), system_end()]
    for (when, file, label), a, b in zip(SOURCES, starts, starts[1:]):
        cuts = sorted({a, b} | {t for t in ends if a < t < b})
        for s, e in zip(cuts, cuts[1:]):
            center = next((c for c, ws, we in windows() if ws <= s and e <= we), SUN)
            out.append(Stretch(s, e, file, ORIGINS.get(when, file), label, center))
    return out


@functools.lru_cache
def paths():
    """The stretches, joined, and what was corrected to join them (by cassini.join: a Sun-centered piece bends, otherwise the earlier one)."""
    path = stretches()
    corrections, _ = cassini.join(path)
    forecast = next(s for s in path if s.label == PREDICTED)
    if any(c["jdTdb"] == jd_of(forecast.start) for c in corrections) or forecast.offsets:
        raise SystemExit("The forecast does not start where the tracking ends: stop.")
    return path, corrections


# ---- the commands

def fetch():
    for folder in (KERNELS, HORIZONS, cassini.KERNELS):
        os.makedirs(folder, exist_ok=True)
    for file, (sha, _) in FILES.items():
        pioneer.download(SPK + file, os.path.join(KERNELS, file), sha)
    for file in GENERIC:
        folder, sha, _ = cassini.DOWNLOADS[file]
        pioneer.download(folder + file, os.path.join(cassini.KERNELS, file), sha)
    for wanted in craft_series():
        _, error = cassini.fetch_series(*wanted).speed_error()
        print(f"New Horizons from {text_of(wanted[3])}: the samples miss Horizons' own speed by at most {1e6 * error.max():.2f} mm/s")
        if error.max() > MAX_SPEED_ERROR:
            raise SystemExit("They are too far apart: stop.")
    for wanted in [around_jupiter(JUPITER // 100, SUN), around_jupiter(JUPITER, JUPITER // 100), *(w for *_, w in moon_series()),
                   *(arrokoth_series(*p) for p in arrokoth_parts())]:
        cassini.fetch_series(*wanted)
    print("Horizons' series are complete.")


def closest(body, around):
    """The closest approach to a body's center by NASA's file, before any correction: (time, km). Jupiter and Charon are where Horizons has them, as in
    the app; Pluto and Arrokoth are where the file itself has them."""
    center = PLUTO if body == CHARON else body
    _, start, end = next(w for w in windows() if w[0] == center)
    file = next(f for (_, f, _), a, b in zip(SOURCES, source_starts(), source_starts()[1:]) if a <= start and end <= b)
    moon = got(next(w for m, _, w in moon_series() if m == body)).at if body == CHARON else lambda t: 0
    return base.closest(lambda t: np.linalg.norm(from_file(file, center, start, end, t) - moon(t), axis=1), utc(around))


def compared(body, km, published, surface):
    """The distance the published figure is about, and how far that figure is from it, in percent."""
    ours = km - RADII[body] if surface else km
    return ours, round(100 * (ours / published - 1), 2) + 0.0        # + 0.0: never "-0.00"


def passes():
    """Step 1: the closest approaches. Stops if Pluto's or Arrokoth's is over 1% from the first published one."""
    out = []
    for body, around, figures in EVENTS:
        when, km = closest(body, around)
        print(f"{NAMES[body]}: {km:,.1f} km from the center at {utc_text(when, 1)}")
        for k, (published, surface, where) in enumerate(figures):
            ours, off = compared(body, km, published, surface)
            print(f"    {ours:,.0f} km from the {'surface' if surface else 'center'}; published {published:,} km, {off:+.2f}% ({where})")
            if k == 0 and body in (PLUTO, ARROKOTH) and abs(off) > 100 * CHECK_PUBLISHED:
                raise SystemExit("Over 1% from the published distance: stop.")
        out.append((body, when, km, figures))
    return out


def limit_of(center):
    return {SUN: FIT_CRUISE_KM, PLUTO: FIT_SMALL_KM, ARROKOTH: FIT_SMALL_KM}.get(center, FIT_NEAR_KM)


def build():
    found = passes()
    path, corrections = paths()
    pieces = []
    for s in path:
        fitted, worst = fit(s.at, s.start, s.end, limit_of(s.center), shortest=60)
        pieces += [(a, b, s.center, s.label, c) for a, b, c in fitted]
        print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin:32} {LABELS[s.label]:10} from {NAMES[s.center]:8} {len(fitted):4} pieces, "
              f"max error {worst:.2f} km", flush=True)
    tracks = [(CRAFT, pieces)]
    for moon, planet, wanted in moon_series():
        fitted, worst = fit(got(wanted).at, *map(seconds, MOON_SPANS[planet]), FIT_NEAR_KM)
        tracks.append((moon, [(s, e, planet, CALCULATED, c) for s, e, c in fitted]))
        print(f"{NAMES[moon]:10} {len(fitted):4} pieces, max error {worst:.2f} km")
    parts, moves = arrokoth()
    fitted = [piece for p in parts for piece in fit(p.at, p.start, p.end, FIT_CRUISE_KM)[0]]
    tracks.append((ARROKOTH, [(s, e, SUN, CALCULATED, c) for s, e, c in fitted]))
    print(f"Arrokoth   {len(fitted):4} pieces; the telescopes' orbit moved {moves[0]:,.0f} km in 1994 and {moves[1]:,.0f} km in 2034")
    print("Corrections:")
    for c in corrections:
        print(f"  {c['date']}  {c['file']} moved {c['km']:,.2f} km onto {c['ontoFile']}, from {NAMES[c['ontoCenter']]}, over {c['days']:.1f} days "
              f"{'after' if c['after'] else 'before'}")
    content = pack(tracks)
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    with open(PATHS, "wb") as f:
        f.write(content)
    write_credits(path, corrections, found, moves)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def write_credits(path, corrections, found, moves):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        content = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in content:
            raise SystemExit(f"NEWHORIZONS-CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = content[content.index(EVENT_HEADING):]
    named = sorted({open(os.path.join(HORIZONS, f), encoding="utf-8").read() for f in os.listdir(HORIZONS) if f.endswith(".source.txt")})
    size = lambda km: f"{km:,.{0 if km >= 100 else 1}f} km"
    at_pluto = max(c["km"] for c in corrections if c["ontoCenter"] == PLUTO)
    lines = ["# Path of New Horizons: sources and credits", "",
             "`newhorizons.paths` is made by `tools/missions/build_newhorizons_paths.py`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "",
             "Credit: NASA/JPL-Caltech, Johns Hopkins University Applied Physics Laboratory, Southwest Research Institute, and the navigation team at KinetX.",
             "The files are from NASA's Planetary Data System, at NAIF; planets, moons and Arrokoth are from JPL Horizons.", "",
             f"**Solid from launch to {text_of(seconds(TRACKING_END))}, when the tracking in this path ends. After that the path is JPL's forecast, and dashed.**", "",
             "## Sources", "", "| From | Label | Source | From the center of |", "|---|---|---|---|"]
    lines += [f"| {text_of(s.start)} | {LABELS[s.label]} | {s.file if s.file == ARCHIVE else '`' + s.file + '`'}{', ' + s.origin if s.origin != s.file else ''} | {NAMES[s.center]} |" for s in path]
    lines += ["", f"The path starts at {utc_text(path[0].start)[:-1].replace('T', ' ')} UTC, where NASA's file does, and ends on {END}.", "",
              "## NASA's path files", "", f"From {SPK}", "", "| File | What its own notes say |", "|---|---|"]
    lines += [f"| `{file}` | {words} |" for file, (_, words) in FILES.items()]
    after_jupiter = next(c["km"] for c in corrections if c["ontoFile"] == AFTER_JUPITER and c["file"] == E2J)
    lines += ["", f"**`{E2J}`** is used to {text_of(source_starts()[1])[:10]}, so 10,000 km is its own figure for the last 19 days. But where the next file takes over, with six more",
              f"years of tracking behind it, the two have the craft {after_jupiter:.0f} km apart.", "",
              f"**`{AFTER_JUPITER}`** has \"pred\" in its name because it runs on past its tracking, to 2015. It is used for {text_of(source_starts()[1])[:10]} to {text_of(source_starts()[2])[:10]} only, long before",
              f"that ended. `{OD077}` is the same solution without the part after its tracking, and starts where this ends. NASA's folder also has",
              "`nh_recon_j2sep07_prelimv1.bsp` for these months, a \"preliminary reconstructed trajectory\" good to 150 km (1 sigma). Its notes do not say that it is fitted to",
              "tracking, so it is not used. It has the craft 0.2 to 15 km from where this file does, on the five dates compared (2026-12-18).", "",
              f"**`{OD161}`** has \"pred\" in its name because it runs on past its tracking. Only the part before that is used.", "",
              "**JPL Horizons** (https://ssd.jpl.nasa.gov/horizons/, notes on -98 revised 2026-09-01) joins navigation solutions too, with \"tracking data cut-off",
              "July 20, 2026 19:11:55 TDB\". It goes over from solution 165 to 166 on 2024-06-05. Its notes do not say when the tracking of 165 ended. Solution 164",
              "(`nh_pred_alleph_od164.bsp`, in the same folder) has tracking to April 18, 2025, so the later 165 should have all of the months used here behind it.", "",
              "SHA-256 of each file:", ""]
    lines += [f"- `{file}` `{sha}`" for file, (sha, _) in FILES.items()]
    lines += ["", "## Corrections", "",
              "The pieces come from different solutions, made with different planet positions, so they don't quite meet. Where the center changes, the Sun-centered",
              "piece is moved to meet the other, which stays as its file has it. Otherwise the earlier one is moved to meet the later one. Each move fades to nothing",
              f"over the days given. From {text_of(system_start())[:10]} to {text_of(system_end())[:10]} the first two files count from Jupiter and its moons together and hold no planets; Horizons",
              "has Jupiter's place there.", "", "| Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|"]
    for c in corrections:
        onto = c["ontoFile"] + (f", from {NAMES[c['ontoCenter']]}" if c["ontoCenter"] != SUN else "")
        lines.append(f"| {c['date']} | {c['file']} | {onto} | {size(c['km'])} | {c['days']:.1f} days {'after' if c['after'] else 'before'} |")
    lines += ["", f"The moves at Pluto, up to {size(at_pluto)}, come from Pluto itself: the team's Pluto of 2015 is about that far from JPL's newer one, which the app has.",
              f"Storing the path as polynomials moves it by up to {FIT_CRUISE_KM:.0f} km in cruise, {FIT_NEAR_KM:.0f} km at Earth and Jupiter, and {FIT_SMALL_KM} km at Pluto and Arrokoth.", "",
              "## Closest approaches", "",
              f"By the files, before any correction. Radii: Jupiter {RADII[JUPITER]:,} km at the equator, Pluto {RADII[PLUTO]} km, Charon {RADII[CHARON]:.0f} km (NAIF's `pck00011.tpc`).", "",
              "| Body | Time, UTC | In the files | Published | Difference | Where |", "|---|---|---|---|---|---|"]
    for body, when, km, figures in found:
        for published, surface, where in figures:
            ours, off = compared(body, km, published, surface)
            mark = "**" if abs(off) > 100 * CHECK_PUBLISHED else ""
            lines.append(f"| {NAMES[body]} | {utc_text(when, 1)[:-1].replace('T', ' ')} | {ours:,.0f} km from the {'surface' if surface else 'center'} | {published:,} km | "
                         f"{mark}{off:+.2f}%{mark} | {where} |")
    lines += ["", "## Arrokoth", "",
              f"From {TEAM_SPAN[0]} to {TEAM_SPAN[1]} its path is the New Horizons team's (\"NavSBE_2014MU69_od159\", in Horizons as 2486958): the one the craft's path",
              f"goes with. Outside those years it is JPL's orbit from telescopes (486958), moved to meet the team's: by {moves[0]:,.0f} km in 1994 and {moves[1]:,.0f} km in 2034. The",
              f"moves fade over all the years to {TRACK_SPAN[0]} and {TRACK_SPAN[1]}. Over the first and last year the app glides between this path and its own orbit of Arrokoth.", "",
              "## Planets and moons", "", "From JPL Horizons, every 15 minutes, from the planet's center: " + "; ".join(
                  f"{', '.join(NAMES[m] for m in moons)} from {MOON_SPANS[p][0]} to {MOON_SPANS[p][1]}" for p, moons in MOONS.items())
              + ". Over the first and last day of each span the app glides between them and its own orbit of the moon.", "", "Horizons named these sources:", ""]
    lines += [f"- {s}" for s in named]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


def reference():
    rng, rows, moons, events, groups = random.Random(SEED), [], [], [], {}
    path, corrections = paths()
    for s in path:
        groups.setdefault((s.label, s.center), []).append(s)
    for (label, center), parts in groups.items():
        chosen = {}
        # 20 dates for each label and center, and in cruise one more in every stretch
        drawn = [rng.choices(parts, [p.end - p.start for p in parts])[0] for _ in range(RANDOM_DATES)] + (parts if center == SUN else [])
        for s in drawn:
            chosen.setdefault(s, []).append(float(round(rng.uniform(s.start + 60, s.end - 60))))
        for s, times in chosen.items():
            if s.file == ARCHIVE:
                km = base.horizons_at(CRAFT, SUN, np.array(times))
            else:
                km = from_file(s.file, s.center, s.start, s.end, np.array(times), exact=True)
            rows += [dict(id=CRAFT, center=s.center, label=LABELS[label], source=s.origin, jdTdb=jd_of(t), xKm=float(p[0]), yKm=float(p[1]),
                          zKm=float(p[2]), movedKm=round(s.moved(t), 4)) for t, p in sorted(zip(times, km.tolist()))]
        print(f"{LABELS[label]}, from {NAMES[center]}: {sum(map(len, chosen.values()))} dates", flush=True)
    targets = [(m, p, *map(seconds, MOON_SPANS[p]), m) for p, ids in MOONS.items() for m in ids] + [(ARROKOTH, SUN, *map(seconds, TEAM_SPAN), TEAM)]
    for body, center, a, b, name in targets:
        times = [float(round(rng.uniform(a + 60, b - 60))) for _ in range(RANDOM_DATES)]
        km = base.horizons_at(name, center, np.array(times))
        moons += [dict(id=body, center=center, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in sorted(zip(times, km.tolist()))]
        print(f"{NAMES[body]}: {RANDOM_DATES} dates", flush=True)
    first, last = map(seconds, MOON_SPANS[PLUTO])      # Pluto itself has no track: the app's own planets have it
    times = [first + k * (last - first) / 4 for k in range(5)]
    pluto = [dict(jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in zip(times, base.horizons_at(PLUTO, SUN, np.array(times)).tolist())]
    for body, around, figures in EVENTS:
        when, km = closest(body, around)
        events.append(dict(craft=CRAFT, body=body, name=NAMES[body], utc=utc_text(when, 1), jdTdb=jd_of(when), centerKm=round(km, 1),
                           published=[dict(km=p, fromSurface=s, where=w) for p, s, w in figures]))
    doc = dict(source="NASA's New Horizons SPK files (PDS) and the JPL Horizons API; geometric, J2000 ecliptic, km, TDB; "
                      "written by tools/missions/build_newhorizons_paths.py",
               fetchedUtc=base.datetime.datetime.now(base.datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows: the original sources, before any correction; movedKm: how far the corrections move the path at that time. moons: also Arrokoth "
                     "from the Sun, in the years of the team's solution. pluto: Pluto's center from the Sun. events: the closest approaches to the body's center, from the original sources.",
               corrections=corrections, events=events, rows=rows, moons=moons, pluto=pluto)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(rows)} dates, {len(moons)} of moons and Arrokoth, {len(events)} closest approaches")


def check():
    tracks, doc, failed = read_paths(PATHS), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    size = os.path.getsize(PATHS)
    judge(size <= MAX_BYTES, f"file size {size:,} bytes, limit {MAX_BYTES:,}")
    judge(list(tracks) == [CRAFT, *MOONS[JUPITER], *MOONS[PLUTO], ARROKOTH], f"{len(tracks)} tracks")
    for name, track, start, end in (("New Horizons", tracks[CRAFT], source_starts()[0], seconds(END)), ("Arrokoth", tracks[ARROKOTH], *map(seconds, TRACK_SPAN))):
        judge(all(p[1] == q[0] for p, q in zip(track, track[1:])) and (track[0][0], track[-1][1]) == (jd_of(start), jd_of(end)),
              f"{name}: {len(track)} pieces, no gaps, {text_of(start)} to {text_of(end)}")
    track, app = tracks[CRAFT], base.app_planets()
    starts = [(p[0], p[3]) for k, p in enumerate(track) if k == 0 or p[3] != track[k - 1][3]]
    judge(starts == [(jd_of(source_starts()[0]), TRACKED), (jd_of(seconds(TRACKING_END)), PREDICTED)],
          ", ".join(f"{LABELS[l]} from {text_of(t_of(jd))}" for jd, l in starts))
    place = lambda body, jd: evaluate(tracks[ARROKOTH], jd)[0] if body == ARROKOTH else app(body, jd)
    worst = max((float(np.linalg.norm(piece_at(q, q[0]) + place(q[2], q[0]) - piece_at(p, p[1]) - place(p[2], p[1]))), p[1]) for p, q in zip(track, track[1:]))
    judge(worst[0] < CHECK_JOINT_KM, f"largest step between pieces, with the app's planets and Arrokoth, {worst[0]:.2f} km on {text_of(t_of(worst[1]))}")
    for other in ("voyager.paths", "cassini.paths", "pioneer.paths"):    # a moon may have a track in several files, on dates that do not overlap
        theirs = read_paths(os.path.join(base.OUT, other))
        both = [m for m in MOONS[JUPITER] if m in theirs]
        judge(all(p[1] < q[0] or q[1] < p[0] for m in both for p in tracks[m] for q in theirs[m]), f"no overlap with the {len(both)} moons of {other}")
    groups = {}
    for r in doc["rows"]:
        piece = next(p for p in track if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
        error = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]]))
        groups.setdefault((r["label"], NAMES[r["center"]]), []).append((error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * limit_of(r["center"])))
    for key, errors in groups.items():
        kept = [e for e, moved, _ in errors if moved < 0.01]
        judge(all(ok for *_, ok in errors), f"{', from '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.2f} km from the source"
                                            + (f"; {max(kept):,.2f} km in the {len(kept)} where no correction reaches" if kept else ""))
    worst = {}
    for r in doc["moons"]:
        error = float(np.linalg.norm(evaluate(tracks[r["id"]], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]]))
        worst[r["id"]] = max(worst.get(r["id"], 0), error)
    near = max(e for m, e in worst.items() if m != ARROKOTH)
    judge(near <= 2 * FIT_NEAR_KM and worst[ARROKOTH] <= 1.5 * FIT_CRUISE_KM, f"moons: worst {near:.2f} km from Horizons; Arrokoth {worst[ARROKOTH]:.2f} km")
    worst = max(float(np.linalg.norm(app(PLUTO, r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]])) for r in doc["pluto"])
    judge(worst <= 2 * FIT_NEAR_KM, f"the app's own Pluto in July 2015: at most {worst:.2f} km from Horizons")
    for e in doc["events"]:
        moon = tracks[CHARON] if e["body"] == CHARON else None
        distance = lambda times: np.array([np.linalg.norm(evaluate(track, jd_of(t))[0] - (evaluate(moon, jd_of(t))[0] if moon else 0)) for t in times])
        when, km = base.closest(distance, t_of(e["jdTdb"]))
        judge(abs(km - e["centerKm"]) < 2 * FIT_NEAR_KM and abs(when - t_of(e["jdTdb"])) < 5,
              f"{e['name']}: {km:,.1f} km from the center at {utc_text(when, 1)}; the source {e['centerKm']:,.1f} km")
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=fetch, build=build, reference=reference, check=check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]]()
