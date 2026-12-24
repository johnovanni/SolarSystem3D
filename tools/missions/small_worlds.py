"""What the tools of the five missions to small worlds share (build_near_paths.py and the others): where the worlds are, reading a path from NASA's, ESA's or
JAXA's files or from JPL Horizons, joining and fitting it, and writing the .paths file, its credits and the references for the tests.

A craft near a small world is stored from that world's center, as its own navigation had it. The world is where JPL Horizons has it today. So the craft is
where it was beside the world, though the two sources may have the world itself some km apart. The path from the Sun bends to meet that.

The file format is described in build_paths.py. All times inside are seconds past J2000 TDB, and all places km in the J2000 ecliptic.
"""
import functools, hashlib, json, os, random, subprocess, sys

import numpy as np
import spiceypy as sp

import build_cassini_paths as cassini
import build_paths as base
from build_paths import DAY, EARTH, EVENT_HEADING, NAIF, PREDICTED, SUN, TRACKED, CALCULATED, evaluate, jd_of, pack, piece_at, read_paths, seconds, t_of, text_of

APPROXIMATE = base.APPROXIMATE
utc, utc_text = cassini.utc, cassini.utc_text
AGENT = "SolarSystem3D-tools"
LABELS = base.LABELS

# id: name, what Horizons calls it, the radius of a ball of the same size in km
WORLDS = {20000253: ("Mathilde", "253;", 25.08), 20000433: ("Eros", "433;", 8.427), 20002867: ("Steins", "2867;", 2.631), 20000021: ("Lutetia", "21;", 49.17),
          1000012: ("comet 67P", "90000703", 1.647), 20162173: ("Ryugu", "162173;", 0.4491), 20098943: ("Torifune", "98943;", 0.2325),
          20101955: ("Bennu", "101955;", 0.2446), 20099942: ("Apophis", "99942;", 0.17), 20000004: ("Vesta", "4;", 261.46), 20000001: ("Ceres", "1;", 469.7), 1000036: ("Halley's Comet", "90000030", 5.5)}
NAMES = base.NAMES | {499: "Mars"} | {k: v[0] for k, v in WORLDS.items()}
TRACK_SPAN, TRACK_STEP = ("1949-01-01", "2051-01-01"), 5 * DAY        # the app glides to its own orbit over the first and the last year

FIT_CRUISE_KM, FIT_PLANET_KM = 10.0, 1.0
NEAR_PART, NEAR_LEAST_KM = 1e-4, 0.005       # near a small world the fit is this part of the distance, and no finer than that
LEAST_KM = {}                                # craft: finer than that, for one that touches the ground and goes on
EASE_SUN_DAYS, EASE_NEAR_DAYS = 30, 1        # a move fades over this
CHECK_PUBLISHED = 0.01


class Place:
    """One mission's folders and files."""
    def __init__(self, key, max_bytes):
        self.key, self.max_bytes = key, max_bytes
        self.labels = list(LABELS)           # as the credits name them: the second one says that it is JPL's
        self.kernels = os.path.join(base.CACHE, f"{key}-kernels")
        self.horizons = os.path.join(base.CACHE, f"{key}-horizons")
        self.paths = os.path.join(base.OUT, f"{key}.paths")
        self.credits = os.path.join(base.OUT, f"{key.upper()}-CREDITS.md")
        self.reference = os.path.join(os.path.dirname(base.REFERENCE), f"{key}-reference.json")
        for folder in (self.kernels, self.horizons, cassini.KERNELS):
            os.makedirs(folder, exist_ok=True)

    def download(self, files):
        """files: {name: (folder, sha256 or None, words)}. Files already there are kept."""
        for name, (folder, sha, *_) in files.items():
            path = os.path.join(self.kernels, name)
            if not os.path.exists(path):
                subprocess.run(["curl", "-sSf", "-A", AGENT, "-o", path + ".part", folder + name], check=True)
                os.replace(path + ".part", path)
            got = sha_of(path)
            print(f"{name}  {os.path.getsize(path):,} bytes  {got}{'' if sha else '   <- not yet in the tool'}", flush=True)
            if sha and got != sha:
                raise SystemExit(f"{name} is not the file it was: stop.")
        for name in (cassini.LEAPS, cassini.SHAPES):
            if not os.path.exists(os.path.join(cassini.KERNELS, name)):
                folder, *_ = cassini.DOWNLOADS[name]
                subprocess.run(["curl", "-sSf", "-A", AGENT, "-o", os.path.join(cassini.KERNELS, name), folder + name], check=True)

    def series(self, name, body, center, start, end, step, speed=False):
        """Evenly spaced positions from Horizons, kept in this mission's folder, a few steps past both ends. The step is shortened to fit."""
        a, b = start - 6 * step, end + 6 * step
        return cassini.fetch_series(os.path.join(self.horizons, name), body, center, a, b, (b - a) / np.ceil((b - a) / step), speed)

    def exact_series(self, name, body, center, start, end, step, speed=False):
        """The same from the first moment to the last and not past them, as another solution begins there."""
        return cassini.fetch_series(os.path.join(self.horizons, name), body, center, start, end, (end - start) / np.ceil((end - start) / step), speed)

    def world(self, body):
        return own_series[body]() if body in own_series else world_series(self, body)

    def sources_named(self):
        return sorted({open(os.path.join(self.horizons, f), encoding="utf-8").read() for f in os.listdir(self.horizons) if f.endswith(".source.txt")})


def sha_of(path):
    digest = hashlib.sha256()
    with open(path, "rb") as f:
        while block := f.read(1 << 20):
            digest.update(block)
    return digest.hexdigest()


# ---- where the worlds are

own_series = {}                              # body: what gives its series, for a world that needs finer steps somewhere
_spans = {}                                  # for a world whose track is not from 1949 to 2051: (start, end, step)


@functools.lru_cache
def world_series(place, body):
    a, b, step = _spans.get(body, (*TRACK_SPAN, TRACK_STEP))
    return place.series(f"world-{body}", WORLDS[body][1], SUN, seconds(a), seconds(b), step)


def track_span(body):
    a, b, _ = _spans.get(body, (*TRACK_SPAN, TRACK_STEP))
    return seconds(a), seconds(b)


def from_sun(place, body, t):
    """A world, a planet or the Sun itself from the Sun, as the app has it."""
    if body == SUN:
        return np.zeros((len(np.atleast_1d(t)), 3))
    return place.world(body).at(t) if body in WORLDS else cassini.app_planet(body, t)


# ---- the ground, by the app's own shapes (tools/shapes)

@functools.lru_cache
def shapes():
    sys.path.insert(0, os.path.join(base.ROOT, "tools", "shapes"))
    import build_shapes
    return build_shapes, build_shapes.written()


def on_shape(body, km, nearest=400):
    """The point of a world's surface nearest to a place in the axes that turn with the world, and how far it is, in km: negative for a place under the ground."""
    tools, written = shapes()
    v, t = written[body]
    near = np.argsort(((v[t].mean(axis=1) - km) ** 2).sum(axis=1))[:nearest]
    a, b, c = (v[t[near, i]] for i in range(3))
    p = np.repeat(km[None], len(near), axis=0)
    points = tools.nearest_on_triangles(p, a, b, c)
    k = int(np.linalg.norm(points - p, axis=1).argmin())
    normal = np.cross(b[k] - a[k], c[k] - a[k])
    return points[k], float(np.linalg.norm(points[k] - km) * np.sign((km - a[k]) @ normal))


def height(body, km):
    return on_shape(body, km)[1]


# ---- reading a craft's path

class Spk:
    """A craft in a file for NASA's toolkit: from whatever the file counts it from at the time. Where two parts of a file overlap, the later one in it counts."""
    _open = None

    def __init__(self, place, file, craft, centers=None, also=()):
        """centers: what the file's own numbers for its centers are in the app, such as {2000433: 20000433}."""
        self.place, self.file, self.craft, self.centers, self.also = place, file, craft, centers or {}, also
        self.parts = []
        handle = sp.dafopr(os.path.join(place.kernels, file))
        sp.dafbfs(handle)
        while sp.daffna():
            times, ids = sp.dafus(sp.dafgs(), 2, 6)
            if ids[0] == craft:
                self.parts.append((times[0], times[1], int(ids[1])))
        sp.dafcls(handle)
        if not self.parts:
            raise SystemExit(f"{file} has nothing on {craft}")

    @property
    def span(self):
        return min(p[0] for p in self.parts), max(p[1] for p in self.parts)

    def edges(self):
        """Where the file goes over from one part to another."""
        return sorted({t for p in self.parts for t in p[:2]})

    def part_at(self, t):
        for k in range(len(self.parts) - 1, -1, -1):
            if self.parts[k][0] - 0.01 <= t <= self.parts[k][1] + 0.01:
                return k
        raise SystemExit(f"{self.file} does not cover {text_of(t)}")

    def load(self):
        wanted = (self.file, *self.also)
        if Spk._open != wanted or cassini._loaded is not None:
            cassini.load()
            for f in wanted:
                sp.furnsh(os.path.join(self.place.kernels, f))
            Spk._open, cassini._loaded = wanted, None

    def at(self, t, center, first, last):
        """From a center, between two times that lie in one part of the file."""
        t = np.atleast_1d(np.asarray(t, float))
        k = self.part_at((first + last) / 2)
        a, b, own = self.parts[k]
        self.load()
        out = np.empty((len(t), 3))
        for i, s in enumerate(t):
            inside = min(max(s, max(a, first) + 1e-3), min(b, last) - 1e-3)
            state = sp.spkgeo(self.craft, inside, "ECLIPJ2000", own)[0]
            out[i] = state[:3] + state[3:] * (s - inside)
        own = self.centers.get(own, own)
        return out if own == center else out + from_sun(self.place, own, t) - from_sun(self.place, center, t)


class Archive:
    """A craft in JPL Horizons, sampled from one center or several."""
    file = "JPL Horizons"

    def __init__(self, place, samples):
        """samples: {center: what to take the places from that center from, with .at(t)}"""
        self.place, self.samples = place, samples

    def edges(self):
        return []

    def at(self, t, center, first, last):
        t = np.atleast_1d(np.asarray(t, float))
        if center in self.samples:
            return self.samples[center].at(t)
        own, samples = next(iter(self.samples.items()))
        return samples.at(t) + from_sun(self.place, own, t) - from_sun(self.place, center, t)


class Stretch(base.Stretch):
    """Part of a path with one source, label and center, and the moves that join it to its neighbors."""
    def __init__(self, place, craft, start, end, source, origin, label, center):
        super().__init__(craft, start, end, source.file, label, center)
        self.place, self.origin, self.reader = place, origin, source
        self.rank = getattr(source, "rank", 0)              # of two neighbors with the same label the one with the lower rank is moved

    def source(self, t):
        return self.reader.at(t, self.center, self.start, self.end)

    def from_sun(self, t):
        t = np.atleast_1d(np.asarray(t, float))
        return self.at(t) + from_sun(self.place, self.center, t)

    def moved(self, t):
        return float(np.linalg.norm(self.at(t) - self.source(np.atleast_1d(t))))


def stretches(place, craft, rows, windows, end):
    """rows: (start, source, label, words for the credits), in order. windows: (center, start, end) where the path is stored from a world's center."""
    starts = [r[0] for r in rows] + [end]
    out = []
    for (_, source, label, origin), a, b in zip(rows, starts, starts[1:]):
        cuts = sorted({a, b} | {t for _, s, e in windows for t in (s, e) if a < t < b} | {t for t in source.edges() if a + 1 < t < b - 1})
        for s, e in zip(cuts, cuts[1:]):
            center = next((c for c, ws, we in windows if ws <= s + 1 and e <= we + 1), SUN)
            out.append(Stretch(place, craft, s, e, source, origin, label, center))
    return out


def join(path, most_km):
    """Moves neighbors onto each other. What is counted from the Sun bends to meet what is counted from a world, and a dashed part to meet a solid one; otherwise the
    earlier one moves. most_km: {center: the most a move may be}, for what is moved; None for the Sun."""
    found = []
    for a, b in zip(path, path[1:]):
        t = a.end
        solid = lambda s: s.label == TRACKED
        if (a.center == SUN) != (b.center == SUN):
            bent, kept = (a, b) if a.center == SUN else (b, a)
        elif solid(a) != solid(b):
            bent, kept = (b, a) if solid(a) else (a, b)
        elif a.rank != b.rank:
            bent, kept = (b, a) if a.rank > b.rank else (a, b)
        else:
            bent, kept = a, b
        km = (kept.from_sun(t) - bent.from_sun(t))[0]
        size = float(np.linalg.norm(km))
        if size < 1e-6:
            continue
        fade = min((EASE_SUN_DAYS if bent.center == SUN else EASE_NEAR_DAYS) * DAY, (bent.end - bent.start) / 2)
        bent.offsets.append((t, 1 if bent is b else -1, fade, km))
        found.append(dict(craft=bent.craft, jdTdb=jd_of(t), date=text_of(t), km=size, days=fade / DAY, after=bent is b, file=bent.origin, ontoFile=kept.origin,
                          center=bent.center, ontoCenter=kept.center))
        limit = most_km.get(bent.center, most_km[SUN])
        if size > limit:
            raise SystemExit(f"{found[-1]}: over {limit} km: stop.")
    return found


# ---- fitting

def limit_at(center, km, craft=0):
    """How closely to fit a piece whose nearest point is this far from its center."""
    if center == SUN:
        return FIT_CRUISE_KM
    return min(FIT_PLANET_KM, max(LEAST_KM.get(craft, NEAR_LEAST_KM), NEAR_PART * km)) if center in WORLDS else FIT_PLANET_KM


def fit(position, start, end, limit, shortest=0.5):
    """As build_paths.fit, with a limit that depends on the piece: limit(the least distance from the center in it)."""
    todo, done, worst = [(start, end)], [], 0.0
    while todo:
        a, b = todo.pop()
        middle, half = (a + b) / 2, (b - a) / 2
        nodes = middle + half * base.NODES
        nodes[0], nodes[-1] = a, b
        coefficients = base.TO_COEFFICIENTS @ position(nodes)
        true = position(middle + half * base.TEST)
        error = np.linalg.norm(base.TEST_BASIS @ coefficients - true, axis=1).max()
        if error > limit(np.linalg.norm(true, axis=1).min()):
            if 2 * half < shortest:
                raise SystemExit(f"Can't fit {text_of(a)}: the source jumps there ({error:.3f} km)")
            todo += [(middle, b), (a, middle)]
        else:
            done.append((a, b, coefficients))
            worst = max(worst, error)
    return done, worst


def fitted(path):
    pieces = []
    for s in path:
        got, worst = fit(s.at, s.start, s.end, functools.partial(limit_at, s.center, craft=s.craft))
        pieces += [(a, b, s.center, s.label, c) for a, b, c in got]
        print(f"{text_of(s.start)} to {text_of(s.end)}  {s.origin:42} {LABELS[s.label]:10} from {NAMES[s.center]:9} {len(got):5} pieces, max error {1000 * worst:8.1f} m", flush=True)
    return pieces


def world_track(place, body):
    got, worst = fit(place.world(body).at, *track_span(body), lambda _: FIT_CRUISE_KM)
    print(f"{NAMES[body]:9} {len(got):5} pieces, max error {worst:.2f} km")
    return body, [(s, e, SUN, CALCULATED, c) for s, e, c in got]


def write(place, tracks):
    content = pack(tracks)
    if len(content) > place.max_bytes:
        raise SystemExit(f"{len(content):,} bytes is over the limit of {place.max_bytes:,}; nothing written.")
    with open(place.paths, "wb") as f:
        f.write(content)
    print(f"wrote {place.paths}: {len(content):,} bytes")


# ---- closest approaches

def closest(path, body, around, hours=12):
    """The closest approach to a world's or a planet's center, by the source before any move: (time, km)."""
    t = utc(around)
    s = next(s for s in path if s.center == body and s.start <= t <= s.end)
    a, b = max(s.start, t - hours * 3600), min(s.end, t + hours * 3600)
    times = np.linspace(a, b, 4001)
    k = int(np.linalg.norm(s.source(times), axis=1).argmin())
    low, high = times[max(0, k - 1)], times[min(len(times) - 1, k + 1)]
    far = lambda x: float(np.linalg.norm(s.source(np.array([x]))[0]))
    while high - low > 1e-3:
        c, d = low + (high - low) / 3, high - (high - low) / 3
        low, high = (low, d) if far(c) < far(d) else (c, high)
    return (low + high) / 2, far((low + high) / 2)


def compare(found):
    """found: [(body, time, km from the center, [(published km, the radius to take off or 0, where, must agree)])]. Prints, and stops where it must agree within 1% and does not."""
    rows = []
    for body, when, km, figures in found:
        print(f"{NAMES[body]}: {km:,.3f} km from the center at {utc_text(when, 1)}")
        for published, radius, where, must in figures:
            ours = km - radius
            off = 100 * (ours / published - 1)
            print(f"    {ours:,.2f} km from the {'surface' if radius else 'center'}; published {published:,} km, {off:+.2f}% ({where})")
            rows.append((NAMES[body], when, ours, "surface" if radius else "center", published, off, where))
            if must and abs(off) > 100 * CHECK_PUBLISHED:
                raise SystemExit("Over 1% from the published distance: stop.")
    return rows


# ---- credits

def credits(place, title, intro, path, files, corrections, approaches, after=()):
    """Writes everything above the event sources, which are kept by hand."""
    events = EVENT_HEADING + "\n\nTo be added with the mission events.\n"
    if os.path.exists(place.credits):
        content = open(place.credits, encoding="utf-8").read()
        if EVENT_HEADING not in content:
            raise SystemExit(f"{place.credits} has lost its '{EVENT_HEADING}' heading; nothing written there.")
        events = content[content.index(EVENT_HEADING):]
    size = lambda km: f"{km:,.0f} km" if km >= 100 else f"{km:.1f} km" if km >= 1 else f"{1000 * km:.0f} m"
    lines = [f"# {title}: sources and credits", "", f"`{place.key}.paths` is made by `tools/missions/{getattr(place, 'tool', f'build_{place.key}_paths.py')}`, which also writes this page down to the event sources.",
             "Dates are TDB, about a minute ahead of UTC, unless marked UTC.", "", *intro, "", "## Sources", "", "| Craft | From | Label | Source | From the center of |", "|---|---|---|---|---|"]
    last = None
    for s in path:
        now = (s.craft, s.label, s.origin, s.center)
        if now != last:
            lines.append(f"| {s.craft} | {text_of(s.start)} | {place.labels[s.label]} | {s.origin} | {NAMES[s.center]} |")
        last = now
    lines += ["", "## Files", "", "| File | SHA-256 | What its own notes say |", "|---|---|---|"]
    lines += [f"| {folder}{name} | `{sha or sha_of(os.path.join(place.kernels, name))}` | {words} |" for name, (folder, sha, words) in files.items() if words]
    near = [c for c in corrections if c["center"] != SUN]
    lines += ["", "## Joins", "",
              "Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved",
              "to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.", "",
              "| Join | What was moved | Moved onto | Size | Fades over |", "|---|---|---|---|---|"]
    lines += [f"| {c['date']} | {c['file']}, from {NAMES[c['center']]} | {c['ontoFile']}, from {NAMES[c['ontoCenter']]} | {size(c['km'])} | {c['days']:.1f} days {'after' if c['after'] else 'before'} |"
              for c in corrections if c["center"] == SUN or c["km"] > 0.01]
    if near:
        lines += ["", f"Beside a world, {len(near)} more joins were moved by {size(max(c['km'] for c in near))} at most; those of 10 m or less are not in the table."]
    if approaches:
        lines += ["", "## Closest approaches", "", "By the files, before any move.", "", "| World | Time, UTC | In the files | Published | Difference | Where |", "|---|---|---|---|---|---|"]
        lines += [f"| {name} | {utc_text(when, 1)[:-1].replace('T', ' ')} | {ours:,.{0 if ours >= 100 else 2}f} km from the {what} | {published:,} km | {off:+.2f}% | {where} |"
                  for name, when, ours, what, published, off, where in approaches]
    lines += ["", *after] if after else []
    lines += ["", "## Where the worlds are", "", "From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world." + (" Horizons named these sources:" if (named := place.sources_named()) else "")]
    lines += ["", *(f"- {s}" for s in named)] if named else []
    with open(place.credits, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n\n" + events)


# ---- references for the tests

def references(place, path, corrections, approaches, worlds, seed, extra=None, dates=20):
    """The craft at random dates straight from the sources, the worlds from new requests to Horizons, and the closest approaches."""
    rng, rows, groups = random.Random(seed), [], {}
    for s in path:
        groups.setdefault((s.craft, s.label, s.center), []).append(s)
    for (craft, label, center), parts in groups.items():
        for s in rng.choices(parts, [p.end - p.start for p in parts], k=dates):
            t = float(round(rng.uniform(s.start, s.end), 3))
            p = s.source(np.array([t]))[0]
            rows.append(dict(id=craft, center=center, label=LABELS[label], source=s.origin, jdTdb=jd_of(t), xKm=float(p[0]), yKm=float(p[1]), zKm=float(p[2]),
                             movedKm=round(s.moved(t), 5)))
    rows.sort(key=lambda r: (r["id"], r["jdTdb"]))
    bodies = []
    for body in worlds:
        a, b = track_span(body)
        times = sorted(float(round(rng.uniform(a + 366 * DAY, b - 366 * DAY))) for _ in range(dates))
        km = base.horizons_at(WORLDS[body][1], SUN, np.array(times))
        bodies += [dict(id=body, center=SUN, jdTdb=jd_of(t), xKm=p[0], yKm=p[1], zKm=p[2]) for t, p in zip(times, km.tolist())]
        print(f"{NAMES[body]}: {dates} dates", flush=True)
    doc = dict(source=f"written by tools/missions/{getattr(place, 'tool', f'build_{place.key}_paths.py')} reference; geometric, J2000 ecliptic, km, TDB",
               notes="rows: the original sources, before any move; movedKm: how far the joins move the path then. worlds: JPL Horizons. events: the closest approaches to the center, from the sources.",
               corrections=corrections, rows=rows, worlds=bodies,
               events=[dict(body=b, name=NAMES[b], utc=utc_text(when, 1), jdTdb=jd_of(when), centerKm=round(km, 4)) for b, when, km, _ in approaches], **(extra or {}))
    with open(place.reference, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print(f"wrote {place.reference}: {len(rows)} dates, {len(bodies)} of worlds, {len(approaches)} closest approaches")


def check(place, also=None):
    """The written file against the references, read back by the format alone. also: another mission's file that has a world this one needs."""
    tracks, doc, failed = read_paths(place.paths), json.load(open(place.reference, encoding="utf-8")), []
    if also:
        tracks |= {body: track for body, track in read_paths(also).items() if body in WORLDS}

    def judge(ok, text):
        print(("ok    " if ok else "WRONG ") + text)
        if not ok:
            failed.append(text)

    size = os.path.getsize(place.paths)
    judge(size <= place.max_bytes, f"file size {size:,} bytes, limit {place.max_bytes:,}")
    place_of = lambda body, jd: 0 if body == SUN else evaluate(tracks[body], jd)[0] if body in tracks else cassini.app_planet(body, np.array([t_of(jd)]))[0]
    for body, track in tracks.items():
        gaps = [(p, q) for p, q in zip(track, track[1:]) if p[1] != q[0]]
        steps = [float(np.linalg.norm(piece_at(q, q[0]) + place_of(q[2], q[0]) - piece_at(p, p[1]) - place_of(p[2], p[1]))) for p, q in zip(track, track[1:]) if p[1] == q[0]]
        near = [s for s, p, q in zip(steps, track, track[1:]) if p[2] == q[2] and p[2] in WORLDS]
        judge(max(steps, default=0) < 30, f"{NAMES.get(body, body)}: {len(track)} pieces, {len(gaps)} gaps, {text_of(t_of(track[0][0]))} to {text_of(t_of(track[-1][1]))}; largest step "
                                          f"{max(steps, default=0):.2f} km, beside a small world {1000 * max(near, default=0):.2f} m")
        judge(max(near, default=0) < 0.02, "    no step beside a small world over 20 m")
    groups = {}
    for r in doc["rows"]:
        piece = next(p for p in tracks[r["id"]] if p[0] <= r["jdTdb"] <= p[1] and p[2] == r["center"] and LABELS[p[3]] == r["label"])
        want = np.array([r["xKm"], r["yKm"], r["zKm"]])
        error = float(np.linalg.norm(piece_at(piece, r["jdTdb"]) - want))
        groups.setdefault((r["id"], r["label"], NAMES[r["center"]]), []).append((error, r["movedKm"], abs(error - r["movedKm"]) <= 1.5 * limit_at(r["center"], float(np.linalg.norm(want)), r["id"])))
    for key, errors in groups.items():
        kept = [e for e, moved, _ in errors if moved < 1e-4]
        judge(all(ok for *_, ok in errors), f"{key[0]}, {key[1]}, from {key[2]}: {len(errors)} dates, worst {max(errors)[0]:,.4f} km from the source"
                                            + (f"; {max(kept):,.4f} km in the {len(kept)} where no move reaches" if kept else ""))
    worst = {}
    for r in doc["worlds"]:
        error = float(np.linalg.norm(evaluate(tracks[r["id"]], r["jdTdb"])[0] - [r["xKm"], r["yKm"], r["zKm"]]))
        worst[r["id"]] = max(worst.get(r["id"], 0), error)
    for body, error in worst.items():
        judge(error <= 1.5 * FIT_CRUISE_KM, f"{NAMES[body]}: worst {error:.2f} km from Horizons")
    return judge, failed, tracks, doc


def main(commands, usage):
    if len(sys.argv) != 2 or sys.argv[1] not in commands:
        raise SystemExit(usage)
    commands[sys.argv[1]]()
