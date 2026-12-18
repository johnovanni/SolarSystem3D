"""Makes src/SolarSystem3D.Core/Data/Embedded/Missions/pioneer.paths: Pioneer 10 and 11 from just after launch to 2050, and the moons they passed.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_pioneer_paths.py fetch|build|reference|check

fetch      downloads NASA's file of Pioneer 11 at Saturn, and the positions JPL Horizons has, into tools/missions/.cache/ (files there are kept)
build      joins the pieces, fits them, and writes pioneer.paths and the top of PIONEER-CREDITS.md
reference  writes the reference positions for the tests, from the original file and new Horizons requests
check      compares the written file with those references and with the app's own planets

The file format is described in build_paths.py. Its parts and those of build_cassini_paths.py are used here. All times inside are seconds past J2000 TDB.
"""
import functools, hashlib, json, os, random, sys, time, urllib.request

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_paths as base
from build_paths import (AGENT, CALCULATED, DAY, EARTH, END, EVENT_HEADING, NAIF, PREDICTED, SUN, TRACKED, evaluate, fit, jd_of, pack,
                         piece_at, read_paths, seconds, t_of, text_of)

KERNELS, HORIZONS = os.path.join(base.CACHE, "pioneer-kernels"), os.path.join(base.CACHE, "pioneer-horizons")
PATHS, CREDITS = os.path.join(base.OUT, "pioneer.paths"), os.path.join(base.OUT, "PIONEER-CREDITS.md")
REFERENCE = os.path.join(os.path.dirname(base.REFERENCE), "pioneer-reference.json")

P10, P11 = -23, -24
JUPITER, SATURN = 599, 699
CRAFT = {P10: "Pioneer 10", P11: "Pioneer 11"}
LAUNCH = {P10: "1972-03-03T01:49", P11: "1973-04-06T02:11"}     # UTC: Horizons' notes on each craft
OLD_ARCHIVE = 5
LABELS = base.LABELS + ["Tracked by volunteers, unofficial", "Approximate (old NASA files)"]
NAMES = base.NAMES | cassini.NAMES
JUPITER_MOONS, SATURN_MOONS = [501, 502, 503, 504, 505], [601, 602, 603, 604, 605, 606, 607, 608, 609]
# The moons' tracks (TDB). The app glides over a day at each end between its own orbit and JPL's, so JPL's counts alone a day inside: wherever
# the path is stored from the planet (WINDOWS).
MOON_SPANS = {JUPITER: [("1973-11-07", "1973-12-31"), ("1974-11-05", "1974-12-31")], SATURN: [("1979-08-02", "1979-09-30")]}
MOONS = {m: p for p, moons in ((JUPITER, JUPITER_MOONS), (SATURN, SATURN_MOONS)) for m in moons}

SATURN_FILE, ARCHIVE = "p11_sat336.bsp", "JPL Horizons"
SATURN_SHA = "e7687cfd0bf04088cfd2e692cfe6330535e922555d6de9733cb1723ab55ed9d5"
SATURN_URL = NAIF + "PIONEER11/kernels/spk/" + SATURN_FILE
GENERIC = [cassini.LEAPS, cassini.SHAPES]    # kept with Cassini's files, where its functions look for them

# JPL Horizons' paths are merges of seven and ten pieces, which do not meet, and an extension to 2050. Each starts at the time given (TDB, to the
# millisecond). These are the pieces' names in NAIF's copies of the same merges (p10-a.bsp and p11-a.bsp, which end where the extension starts and are the
# same to 2 cm on every date tried). Pioneer 11's solid part has its own file.
EXTENSION = "extension to 2050"
PIECES = {
    P10: [("1972-03-03T02:04:42.185", "PN10A"), ("1972-03-24T11:30:42.185", "PN10B"), ("1972-09-19T22:00:49.605", "PN10C"), ("1973-04-24T15:00:00.000", "PN10D"),
          ("1973-11-24T02:00:00.000", "PN10E"), ("1973-12-24T00:00:00.000", "PN10F"), ("1983-06-12T00:00:53.184", "PN10G"),
          ("1990-01-02T00:00:57.183", EXTENSION)],
    P11: [("1973-04-06T02:25:44.185", "PN11A"), ("1973-04-11T15:00:44.185", "PN11AB"), ("1974-04-19T17:00:45.184", "PN11C"), ("1974-11-23T05:00:45.182", "PN11D"),
          ("1974-12-09T05:00:45.183", "PN11E"), ("1976-05-26T07:19:47.185", "PN11FE"), ("1978-07-13T00:00:49.183", "PN11G"), ("1979-08-20T12:00:00.000", SATURN_FILE),
          ("1979-09-05T00:00:00.000", "PN11H"), ("1979-11-01T00:00:50.182", "PN11I"), ("1984-12-31T00:00:54.183", "PN11J"), ("1990-01-02T00:00:57.183", EXTENSION)]}
# Where the path is stored from a planet's center (TDB): for the first days the archive's own change from Earth to the Sun, else about four weeks either side of
# the pass. Near a planet the app draws only this part of the path, so at Saturn the dashed sides show beside the solid part. (On 1973-12-31, 1974-12-31 and
# 1979-09-30 Horizons changes the planet's own place by 0.1 to 1.2 km: the windows end before that.)
WINDOWS = {P10: [(EARTH, "1972-03-03T02:04:42.185", "1972-03-06T05:04:47.187"), (JUPITER, "1973-11-08", "1973-12-30")],
           P11: [(EARTH, "1973-04-06T02:25:44.185", "1973-04-09T03:55:06.852"), (JUPITER, "1974-11-06", "1974-12-30"), (SATURN, "1979-08-03", "1979-09-29")]}

EASE_DAYS, QUIET_DAYS = 30, 1.5              # a correction fades over this, but leaves this much on each side of a closest approach as the source has it
MAX_PUSH_KMS = 0.05                          # a large one fades over longer, so that it changes the speed by at most this
MAX_DASHED_KM = 500_000                      # more than this stops the build; a solid piece may not be moved at all
FIT_CRUISE_KM, FIT_NEAR_KM = 10.0, 1.0
MAX_SPEED_ERROR = 2e-5                       # km/s, between Horizons' own speed and that of the interpolated samples
SATURN_PASS, SATURN_PASS_SECONDS = "1979-09-01T16:30:33.4", 5        # UTC: NAIF's time for this file (its aareadme.txt), and how far off stops the build
CHECK_JOINT_KM, CHECK_PUBLISHED, MAX_BYTES = 50.0, 0.01, 2_000_000
RANDOM_DATES, SEED = 20, 20261218

# The closest approaches: craft, body, around (UTC), published height km and where. Heights are above the planet's 1-bar ellipsoid (pck00011).
EVENTS = [(P10, JUPITER, "1973-12-04T02:25", 130_354, "https://science.nasa.gov/mission/pioneer-10/ (does not say from where)"),
          (P11, JUPITER, "1974-12-03T05:21", 42_500, "https://science.nasa.gov/mission/pioneer-11/ (from the cloud tops)"),
          (P11, SATURN, "1979-09-01T16:30", 20_900, "https://science.nasa.gov/mission/pioneer-11/ (does not say from where)")]


# ---- the sources

utc, utc_text, native = cassini.utc, cassini.utc_text, cassini.native


def cached(name):
    """Where Cassini's functions keep a series: a full path takes the place of their own folder."""
    return os.path.join(HORIZONS, name)


def pass_of(craft, planet):
    return next(utc(around) for c, p, around, *_ in EVENTS if (c, p) == (craft, planet))


def wanted(craft, start, end, center):
    """Horizons' series of a craft for a stretch: (name, start, end, step). They stay a second inside, as the next piece may be thousands of km away."""
    a, b = start + 1, end - 1
    parts = [(a, b, {SUN: 43_200, EARTH: 300}.get(center, 1800))]
    if center == EARTH:
        parts.append((a, a + 43_200, 20))
    elif center == SUN and start < seconds(WINDOWS[craft][0][2]) + DAY:
        parts.append((a, min(b, a + 40 * DAY), 3600))
    elif center != SUN and start < pass_of(craft, center) < end:
        parts.append((max(a, pass_of(craft, center) - DAY), min(b, pass_of(craft, center) + DAY), 30))
    if parts[-1][:2] == (a, b):
        parts = parts[-1:]                       # the finer series covers it all
    for first, last, step in parts:
        yield cached(f"{craft}@{center}-{first:.0f}-{step}"), first, last, (last - first) / np.ceil((last - first) / step)


@functools.lru_cache(maxsize=None)
def archive(craft, start, end, center):
    """A stretch of the archive's path, from Horizons' samples."""
    parts = [cassini.series(name, True) for name, *_ in wanted(craft, start, end, center)]
    return cassini.Mosaic(parts)


def grid(body, center, start, end, step=1800):
    """Horizons' series of a planet or moon: past the ends by six steps, so that the interpolation is as good there."""
    return cached(f"{body}@{center}-{start:.0f}"), start - 6 * step, end + 6 * step, step


def moon_series():
    for moon, planet in MOONS.items():
        for a, b in MOON_SPANS[planet]:
            yield moon, planet, grid(moon, planet, seconds(a), seconds(b), 900)


def saturn_span():
    k = next(i for i, (_, name) in enumerate(PIECES[P11]) if name == SATURN_FILE)
    return seconds(PIECES[P11][k][0]), seconds(PIECES[P11][k + 1][0])


def tracked(t):
    """Pioneer 11 from Saturn's center, by the file fitted to tracking. The file counts from the center of Saturn and its moons together."""
    first, last = saturn_span()
    from_system = native(os.path.join(KERNELS, SATURN_FILE), P11, SATURN // 100, t, first, last)
    return from_system - cassini.series(grid(SATURN, SATURN // 100, first, last)[0], False).at(t)


# ---- the paths

class Stretch(cassini.Stretch):
    def __init__(self, craft, start, end, origin, label, center):
        solid = origin == SATURN_FILE
        super().__init__(craft, start, end, SATURN_FILE if solid else ARCHIVE, origin, center,
                         tracked if solid else lambda t: archive(craft, start, end, center).at(t))
        self.label = label


def stretches(craft):
    starts = [seconds(a) for a, _ in PIECES[craft]] + [seconds(END)]
    windows, out = [(c, seconds(a), seconds(b)) for c, a, b in WINDOWS[craft]], []
    for (_, origin), a, b in zip(PIECES[craft], starts, starts[1:]):
        label = {SATURN_FILE: TRACKED, EXTENSION: PREDICTED}.get(origin, OLD_ARCHIVE)
        cuts = sorted({a, b} | {t for _, *ends in windows for t in ends if a < t < b})
        for s, e in zip(cuts, cuts[1:]):
            out.append(Stretch(craft, s, e, origin, label, next((c for c, ws, we in windows if ws <= s and e <= we), SUN)))
    return out


def join(path):
    """Moves stretches so that they meet. A dashed one bends to the solid one, a Sun-centered one to a planet-centered one, and otherwise the earlier
    one to the later one: each piece of the archive starts anew, so it is most likely the end of the one before that has drifted (see drift_after_saturn).
    Returns what was corrected. Stops if the solid part would have to move."""
    found = []
    for a, b in zip(path, path[1:]):
        t = a.end
        if (a.label == TRACKED) != (b.label == TRACKED):
            bent, kept = (b, a) if a.label == TRACKED else (a, b)
        elif (a.center == SUN) != (b.center == SUN):
            bent, kept = (a, b) if a.center == SUN else (b, a)
        else:
            bent, kept = a, b
        km = (kept.from_sun(t) - bent.from_sun(t))[0]
        size = float(np.linalg.norm(km))
        if size < 1e-2:
            continue
        after = bent is b
        fade = min(max(EASE_DAYS * DAY, 1.5 * size / MAX_PUSH_KMS), (bent.end - bent.start) / 2)
        for near in [pass_of(c, p) for c, p, *_ in EVENTS if c == bent.craft and bent.start < pass_of(c, p) < bent.end]:
            fade = min(fade, abs(t - near) - QUIET_DAYS * DAY)
        if fade <= 0 or size > MAX_DASHED_KM or bent.label == TRACKED:
            raise SystemExit(f"{CRAFT[bent.craft]}, {text_of(t)}: {LABELS[bent.label]} would have to move {size:,.1f} km: stop.")
        bent.offsets.append((t, 1 if after else -1, fade, km))
        found.append(dict(craft=bent.craft, jdTdb=jd_of(t), date=text_of(t), label=bent.label, onto=kept.label, km=size, days=fade / DAY, after=after,
                          file=bent.origin, ontoFile=kept.origin, ontoCenter=kept.center))
    return found


@functools.lru_cache
def paths():
    out = {craft: stretches(craft) for craft in CRAFT}
    return out, [c for path in out.values() for c in join(path)]


# ---- the commands

def download(url, path, sha):
    if not os.path.exists(path):
        with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=300) as r, open(path + ".part", "wb") as f:
            f.write(r.read())
        os.replace(path + ".part", path)
        time.sleep(1)
    if hashlib.sha256(open(path, "rb").read()).hexdigest() != sha:
        raise SystemExit(f"{path} is not the file this tool was written for (its SHA-256 differs). Read its notes again.")
    print(f"{os.path.basename(path)}: {os.path.getsize(path):,} bytes")


def fetch():
    for folder in (KERNELS, HORIZONS, cassini.KERNELS):
        os.makedirs(folder, exist_ok=True)
    download(SATURN_URL, os.path.join(KERNELS, SATURN_FILE), SATURN_SHA)
    for file in GENERIC:
        folder, sha, _ = cassini.DOWNLOADS[file]
        download(folder + file, os.path.join(cassini.KERNELS, file), sha)
    worst = (0.0, "")
    for craft in CRAFT:
        for s in stretches(craft):
            if s.label == TRACKED:
                continue
            for name, start, end, step in wanted(craft, s.start, s.end, s.center):
                cassini.fetch_series(name, craft, s.center, start, end, step, True)
            parts = sorted(archive(craft, s.start, s.end, s.center).parts, key=lambda p: p.step)
            for k, part in enumerate(parts):         # where a finer series does not take its place
                t, error = part.speed_error()
                alone = np.all([(t < p.start) | (t > p.end) for p in parts[:k]], axis=0) if k else np.full(len(t), True)
                if alone.any():
                    worst = max(worst, (float(error[alone].max()), f"{CRAFT[craft]} at {text_of(t[alone][np.argmax(error[alone])])}, every {part.step:.0f} s"))
    print(f"The samples miss Horizons' own speed by at most {1e6 * worst[0]:.1f} mm/s ({worst[1]})")
    if worst[0] > MAX_SPEED_ERROR:
        raise SystemExit("They are too far apart there: stop.")
    for body, center, (name, start, end, step) in [(SATURN, SATURN // 100, grid(SATURN, SATURN // 100, *saturn_span())), *moon_series()]:
        cassini.fetch_series(name, body, center, start, end, step, False)
    print("Horizons' series are complete.")


def saturn_pass():
    """Step 1: the time of Pioneer 11's closest approach to Saturn's center in the solid part. Stops if it is not NAIF's."""
    when, km = base.closest(lambda t: np.linalg.norm(tracked(t), axis=1), utc(SATURN_PASS))
    print(f"Pioneer 11 is closest to Saturn's center at {utc_text(when, 1)}, {km:,.1f} km (NAIF: {SATURN_PASS}Z)")
    if abs(when - utc(SATURN_PASS)) > SATURN_PASS_SECONDS:
        raise SystemExit(f"Over {SATURN_PASS_SECONDS} s from NAIF's time: stop.")
    return when, km


def old_at_saturn(closest_time):
    """The archive's path against the solid one: the least and the most it is away, km, every six hours while that lasts, and how many seconds earlier it is closest."""
    first, last = saturn_span()
    t = np.arange(first + 60, last - 60, 21_600)
    rows, _ = cassini.horizons(P11, SATURN, t[0], t[-1], len(t) - 1, False)
    apart = np.linalg.norm(rows[:, 1:4] - tracked(t), axis=1)
    around = utc(SATURN_PASS)
    rows, _ = cassini.horizons(P11, SATURN, around - 3600, around + 3600, 720, False)
    when, _ = base.closest(lambda t: np.linalg.norm(cassini.Samples(rows).at(t), axis=1), around)
    return float(apart.min()), float(apart.max()), closest_time - when


def drift_after_saturn(path):
    """A check on which side of a join is off, at the one after Saturn. Where the solid part ends, it is some way from the old piece, in place and in speed. Carried
    on in a straight line to the next join, does that difference point to where the next piece starts? Returns that join, the difference, the jump (km), and the
    angle between them (degrees). All before any move."""
    k = next(i for i, s in enumerate(path) if s.label == TRACKED)
    solid, old, last, following = path[k], path[k + 1], path[k + 2], path[k + 3]
    if not old.origin == last.origin != following.origin:
        raise SystemExit("The pieces after Saturn are not those this check was written for.")
    t, h = solid.end, 600.0
    raw = lambda s, *times: s.source(np.array(times))
    (a, b, c), (d, e, f) = raw(solid, t - 2 * h, t - h, t), raw(old, t, t + h, t + 2 * h)
    speed = (3 * c - 4 * b + a) / (2 * h) - (4 * e - 3 * d - f) / (2 * h)        # to second order, as each is known on one side only
    carried = c - d + speed * (last.end - t)
    jump = (raw(following, last.end) - raw(last, last.end))[0]                  # both from the Sun
    angle = np.degrees(np.arccos(carried @ jump / np.linalg.norm(carried) / np.linalg.norm(jump)))
    return last.end, float(np.linalg.norm(carried)), float(np.linalg.norm(jump)), float(angle)


def build():
    closest = saturn_pass()
    old = old_at_saturn(closest[0])
    print(f"The archive's path at Saturn is {old[0]:,.0f} to {old[1]:,.0f} km from the solid one, and closest {old[2]:.0f} s earlier")
    every, corrections = paths()
    drift = drift_after_saturn(every[P11])
    print(f"The solid path's lead on the old piece, carried on to {text_of(drift[0])}: {drift[1]:,.0f} km, {drift[2]:,.0f} km needed, {drift[3]:.1f} degrees apart")
    tracks = []
    for craft, path in every.items():
        pieces = []
        for s in path:
            limit = FIT_CRUISE_KM if s.center == SUN else FIT_NEAR_KM
            got, worst = fit(s.at, s.start, s.end, limit, shortest=60)
            pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
            print(f"{CRAFT[craft]} {text_of(s.start)} to {text_of(s.end)}  {s.origin:14} {LABELS[s.label]:28} from {NAMES[s.center]:8} "
                  f"{len(got):4} pieces, max error {worst:.2f} km", flush=True)
        tracks.append((craft, pieces))
    found = {}
    for moon, planet, (name, *_) in moon_series():
        found.setdefault(moon, []).append(name)
    for moon, planet in MOONS.items():
        pieces, most = [], 0.0
        for name, (a, b) in zip(found[moon], MOON_SPANS[planet]):
            got, worst = fit(cassini.series(name, False).at, seconds(a), seconds(b), FIT_NEAR_KM)
            pieces += [(s, e, planet, CALCULATED, c) for s, e, c in got]
            most = max(most, worst)
        print(f"{NAMES[moon]:10} {len(pieces):4} pieces, max error {most:.2f} km")
        tracks.append((moon, pieces))
    print("Corrections:")
    for c in corrections:
        print("  " + correction_text(c))
    content = pack(tracks)
    if len(content) > MAX_BYTES:
        raise SystemExit(f"{len(content):,} bytes is over the limit; nothing written.")
    with open(PATHS, "wb") as f:
        f.write(content)
    write_credits(every, corrections, closest, old, drift)
    print(f"wrote {PATHS}: {len(content):,} bytes")


def correction_text(c):
    return (f"{CRAFT[c['craft']]} {c['date']}  {c['file']} moved {c['km']:,.1f} km onto {c['ontoFile']}"
            f"{', from ' + NAMES[c['ontoCenter']] if c['ontoCenter'] != SUN else ''}, fading over the {c['days']:.1f} days {'after' if c['after'] else 'before'}")


def write_credits(every, corrections, closest, old, drift):
    """Rewrites everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(CREDITS):
        content = open(CREDITS, encoding="utf-8").read()
        if EVENT_HEADING not in content:
            raise SystemExit(f"PIONEER-CREDITS.md has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = content[content.index(EVENT_HEADING):]
    sources = sorted({open(os.path.join(HORIZONS, f), encoding="utf-8").read() for f in os.listdir(HORIZONS) if f.endswith(".source.txt")})
    largest = {craft: max((c for c in corrections if c["craft"] == craft), key=lambda c: c["km"]) for craft in CRAFT}
    top, late = largest[P11], {craft: (path[0].start - utc(LAUNCH[craft])) / 60 for craft, path in every.items()}
    if top["date"][:10] != "1976-05-26":
        raise SystemExit("The largest gap is another one now: the words about it below do not fit.")
    lines = ["# Paths of Pioneer 10 and 11: sources and credits", "",
             "`pioneer.paths` is made by `tools/missions/build_pioneer_paths.py`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "",
             "Credit: NASA/JPL-Caltech. The paths, planets and moons from JPL Horizons; Pioneer 11 at Saturn from NASA's Navigation and Ancillary",
             "Information Facility (NAIF).", "",
             "**Only Pioneer 11's pass of Saturn is solid: it is fitted to radio tracking. All the rest is dashed.**", "",
             "## Sources", "", "| Craft | From | Label | Piece | From the center of |", "|---|---|---|---|---|"]
    for craft, path in every.items():
        lines += [f"| {CRAFT[craft]} | {text_of(s.start)} | {LABELS[s.label]} | {s.origin} | {NAMES[s.center]} |" for s in path]
    lines += ["", f"Both paths end on {END}. They start {late[P10]:.0f} and {late[P11]:.0f} minutes after the launch, where NASA's files do.", "",
              "**NASA's old files (\"PN10...\", \"PN11...\").** The positions are JPL Horizons' (https://ssd.jpl.nasa.gov/horizons/), geometric, J2000 ecliptic.",
              "Horizons' notes on both craft say that the circumstances of the regeneration of these files \"are not well known\", and that the path \"is suitable",
              "for general historical purposes\". NAIF has the same merges to 1990 (`p10-a.bsp`, `p11-a.bsp`), with the note \"Reconstruction for archival",
              "purposes, but with uncertain pedigree\". They name the pieces and the times where one ends and the next begins. On every date tried the",
              "two agree within 2 cm.", "",
              f"**After {text_of(every[P10][-1].start)[:10]}** the old files end, and Horizons goes on to 2050 with an extension that its notes do not describe. It is labeled Predicted.", "",
              f"**Pioneer 11 at Saturn:** `{SATURN_FILE}`, {SATURN_URL}", f"SHA-256 `{SATURN_SHA}`.",
              "Its own notes (R. A. Jacobson, JPL, 2010-07-21): \"Smoothed Pioneer 11 trajectory for the Saturn encounter\", \"created from a fit to Doppler data\".",
              f"It is used as it is, moved by nothing. Closest to Saturn's center at {utc_text(closest[0], 1)[:-1].replace('T', ' ')} UTC, {closest[1]:,.0f} km; NAIF's notes have",
              f"{SATURN_PASS.replace('T', ' ')} UTC. The old path is {old[0]:,.0f} to {old[1]:,.0f} km from it there, and passes {old[2]:.0f} seconds earlier.", "",
              "## The old pieces do not meet", "",
              "Each piece starts anew, often at a course correction or near a planet, and the one before it ends somewhere else. The largest gap is",
              f"Pioneer 11's on {top['date'][:10]}, {top['km']:,.0f} km. NASA says it changed course then (https://science.nasa.gov/mission/pioneer-11/), and also in 1975:",
              "\"Additional maneuvers were executed in 1975 and 1976\" (Pioneer Saturn Encounter, https://www.gutenberg.org/files/55695/55695-0.txt). The old piece has",
              "no change of speed in 1975, so it seems to leave that correction out. JPL does not say so; that is worked out here from the file.", "",
              "Most likely it is the end of the earlier piece that has drifted. Nobody says so, but one join can be checked: the one of " + text_of(drift[0])[:10] + ", eight weeks after",
              f"the solid part ends. At that end the solid path and the old piece differ, in place and in speed. Carried on in a straight line to the join, that",
              f"difference comes to about {round(drift[1], -3):,.0f} km, {drift[3]:.0f} degrees from the direction of the jump, which is {drift[2]:,.0f} km. So there it is the earlier piece that is off.", "",
              "So the end of the earlier piece is moved onto the start of the later one, and the move fades to nothing going back in time. The other moves are of",
              f"a Sun-centered piece onto a planet-centered one, using the planets the app has, and of the dashed pieces onto the solid one. A move fades over {EASE_DAYS}",
              f"days, or longer if it would change the speed by more than {1000 * MAX_PUSH_KMS:.0f} m/s, but over half the piece at most. It leaves {QUIET_DAYS} days on each side of a closest",
              "approach as the source has it.", "",
              "| Craft | Join | Piece that was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|---|"]
    lines += [f"| {CRAFT[c['craft']]} | {c['date']} | {c['file']} | {c['ontoFile']}{', from ' + NAMES[c['ontoCenter']] if c['ontoCenter'] != SUN else ''} | {c['km']:,.{0 if c['km'] >= 100 else 1}f} km | "
              f"{c['days']:.1f} days {'after' if c['after'] else 'before'} |" for c in corrections]
    lines += ["", f"The sizes also show how good the old files are. Where one piece meets the next, they differ by up to {largest[P10]['km']:,.0f} km for Pioneer 10 and {top['km']:,.0f} km for",
              "Pioneer 11. In between, the error is not known. Storing the path as polynomials moves it by up to 1 km near planets and 10 km in cruise.", "",
              "## Moons", "", "From JPL Horizons, every 15 minutes, from the planet's center: " + "; ".join(
                  f"{', '.join(NAMES[m] for m in MOONS if MOONS[m] == planet)} from " + " and ".join(f"{a} to {b}" for a, b in spans) for planet, spans in MOON_SPANS.items())
              + ". Over the first and last day of each span the app glides between them and its own orbit of the moon.", "", "Horizons named these sources:", ""]
    lines += [f"- {s}" for s in sources]
    with open(CREDITS, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


def event_source(craft, body, around):
    """A craft from a planet's center, as the original source has it."""
    if body == SATURN:
        return tracked
    rows, _ = cassini.horizons(craft, body, around - 3600, around + 3600, 720, False)
    return cassini.Samples(rows).at


def reference():
    rng, rows, moons, events = random.Random(SEED), [], [], []
    every, corrections = paths()
    for craft, path in every.items():
        wanted_dates = {}
        for s in path:
            wanted_dates.setdefault((s.label, s.center != SUN), []).append(s)
        for (label, near), parts in wanted_dates.items():
            chosen = {}
            for _ in range(RANDOM_DATES):
                s = rng.choices(parts, [p.end - p.start for p in parts])[0]
                chosen.setdefault(s, []).append(float(round(rng.uniform(s.start + 60, s.end - 60))))
            for s, times in chosen.items():
                if label == TRACKED:
                    km = native(os.path.join(KERNELS, SATURN_FILE), craft, SATURN // 100, np.array(times), s.start, s.end)
                    km = km - base.horizons_at(SATURN, SATURN // 100, np.array(times))
                else:                                    # Horizons is asked again, so these don't depend on the samples
                    km = base.horizons_at(craft, s.center, np.array(times))
                rows += [dict(id=craft, center=s.center, label=LABELS[label], source=s.origin, jdTdb=jd_of(t), xKm=float(p[0]), yKm=float(p[1]),
                              zKm=float(p[2]), movedKm=round(s.moved(t), 4)) for t, p in sorted(zip(times, km.tolist()))]
            print(f"{CRAFT[craft]}, {LABELS[label]}, {'near a planet' if near else 'cruise'}: {RANDOM_DATES} dates", flush=True)
    for moon, planet in MOONS.items():
        times = []
        for _ in range(RANDOM_DATES):
            a, b = rng.choice(MOON_SPANS[planet])
            times.append(float(round(rng.uniform(seconds(a) + 60, seconds(b) - 60))))
        km = base.horizons_at(moon, planet, np.array(times))
        moons += [dict(id=moon, center=planet, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in sorted(zip(times, km.tolist()))]
        print(f"{NAMES[moon]}: {RANDOM_DATES} dates", flush=True)
    for craft, body, around, published, where in EVENTS:
        position = event_source(craft, body, utc(around))
        when, height, km, latitude, longitude = cassini.lowest(position, body, utc(around))
        nearest, center = base.closest(lambda t: np.linalg.norm(position(t), axis=1), utc(around))
        events.append(dict(craft=craft, body=body, name=NAMES[body], utc=utc_text(when), jdTdb=jd_of(when), heightKm=round(height, 1),
                           centerUtc=utc_text(nearest, 1), centerJdTdb=jd_of(nearest), centerKm=round(center, 1), latitudeDeg=round(latitude, 2),
                           publishedKm=published, publishedSource=where))
        print(f"{CRAFT[craft]} at {NAMES[body]}: {height:,.0f} km up at {utc_text(when)}, over latitude {latitude:.1f}; {center:,.0f} km from the center at "
              f"{events[-1]['centerUtc']} (published {published:,} km)", flush=True)
    doc = dict(source="JPL Horizons and NASA/NAIF p11_sat336.bsp; geometric, J2000 ecliptic, km, TDB; written by tools/missions/build_pioneer_paths.py",
               fetchedUtc=base.datetime.datetime.now(base.datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
               notes="rows: the original sources, before any correction; movedKm: how far the corrections move the path at that time. events: the closest "
                     "approaches, from the original source: heightKm is the least height above the planet's 1-bar ellipsoid (pck00011), with its time; centerKm "
                     "is the least distance from the planet's center, with its own time.",
               corrections=corrections, events=events, rows=rows, moons=moons)
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(rows)} dates, {len(moons)} of moons, {len(events)} closest approaches")


def check():
    tracks, doc, failed = read_paths(PATHS), json.load(open(REFERENCE, encoding="utf-8")), []

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    size = os.path.getsize(PATHS)
    judge(size <= MAX_BYTES, f"file size {size:,} bytes, limit {MAX_BYTES:,}")
    judge(list(tracks) == list(CRAFT) + list(MOONS), f"{len(tracks)} tracks")
    app = base.app_planets()
    for craft, name in CRAFT.items():
        track = tracks[craft]
        judge(all(p[1] == q[0] for p, q in zip(track, track[1:])) and track[-1][1] == jd_of(seconds(END)), f"{name}: {len(track)} pieces, no gaps, to {END}")
        starts = [(p[0], p[3]) for k, p in enumerate(track) if k == 0 or p[3] != track[k - 1][3]]
        first, last = (jd_of(t) for t in saturn_span())
        begin, carried = (jd_of(seconds(PIECES[craft][k][0])) for k in (0, -1))
        judge(starts == [(begin, OLD_ARCHIVE), *([(first, TRACKED), (last, OLD_ARCHIVE)] if craft == P11 else []), (carried, PREDICTED)],
              f"{name}: " + ", ".join(f"{LABELS[l]} from {text_of(t_of(jd))}" for jd, l in starts))
        worst = max((float(np.linalg.norm(piece_at(q, q[0]) + app(q[2], q[0]) - piece_at(p, p[1]) - app(p[2], p[1]))), p[1]) for p, q in zip(track, track[1:]))
        judge(worst[0] < CHECK_JOINT_KM, f"{name}: largest step between pieces, with the app's planets, {worst[0]:.2f} km on {text_of(t_of(worst[1]))}")
    for other in ("voyager.paths", "cassini.paths"):     # a moon may have a track in several files, on dates that do not overlap
        theirs = read_paths(os.path.join(base.OUT, other))
        both = [m for m in MOONS if m in theirs]
        judge(all(p[1] < q[0] or q[1] < p[0] for m in both for p in tracks[m] for q in theirs[m]), f"no overlap with the {len(both)} moons of {other}")
    groups = {}
    for r in doc["rows"]:
        piece = next(p for p in tracks[r["id"]] if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
        error = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - [r["xKm"], r["yKm"], r["zKm"]]))
        near = r["center"] != SUN
        groups.setdefault((CRAFT[r["id"]], r["label"], "near a planet" if near else "cruise"), []).append(
            (error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * (FIT_NEAR_KM if near else FIT_CRUISE_KM)))
    for key, errors in groups.items():
        kept = [e for e, moved, _ in errors if moved < 0.01]
        judge(all(ok for *_, ok in errors), f"{', '.join(key)}: {len(errors)} dates, worst {max(errors)[0]:,.2f} km from the source; "
                                            f"{max(kept):,.2f} km in the {len(kept)} where no correction reaches")
    worst = {}
    for r in doc["moons"]:
        error = float(np.linalg.norm(evaluate(tracks[r["id"]], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]]))
        worst[r["id"]] = max(worst.get(r["id"], 0), error)
    judge(max(worst.values()) <= 2 * FIT_NEAR_KM, f"moons: worst {max(worst.values()):.2f} km from Horizons")
    for e in doc["events"]:
        position = lambda times: np.array([evaluate(tracks[e["craft"]], jd_of(t))[0] for t in times])
        when, height, *_ = cassini.lowest(position, e["body"], t_of(e["jdTdb"]))
        off = height / e["publishedKm"] - 1
        judge(abs(height - e["heightKm"]) < 2 * FIT_NEAR_KM and abs(when - t_of(e["jdTdb"])) < 5,
              f"{CRAFT[e['craft']]} at {e['name']}: {height:,.0f} km up at {utc_text(when)}; the source {e['heightKm']:,.0f} km; published {e['publishedKm']:,} km, "
              f"{100 * off:+.2f}%{' (over 1%: see the credits)' if abs(off) > CHECK_PUBLISHED else ''}")
    if failed:
        raise SystemExit(f"{len(failed)} checks failed.")


if __name__ == "__main__":
    commands = dict(fetch=fetch, build=build, reference=reference, check=check)
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(__doc__)
    commands[sys.argv[1]]()
