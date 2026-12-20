"""Makes the paths of the missions to Mercury and Venus in src/SolarSystem3D.Core/Data/Embedded/Missions/: one file and one credits page for each.

Run from the repository root, in the venv described in README.md:
    python tools/missions/build_inner_paths.py MISSION fetch|build|reference|check

MISSION    mariner2 (more follow, one step of the plan at a time)
fetch      asks JPL Horizons for the positions and keeps them in tools/missions/.cache/ (files already there are kept)
build      checks the passes, joins the pieces, fits them, and writes MISSION.paths and the top of MISSION-CREDITS.md
reference  writes the reference positions for the tests, from new Horizons requests
check      compares the written file with those references

What it shares with the missions to small worlds (reading, joining, fitting, writing) is in small_worlds.py; the planets are where the app has them.
"""
import functools, sys

import numpy as np

import build_paths as base
import small_worlds as sw
from build_paths import CALCULATED, EARTH, SUN, TRACKED, seconds
from small_worlds import Place, utc_text

MERCURY, VENUS = 199, 299
sw.NAMES.update({MERCURY: "Mercury", VENUS: "Venus"})
HOUR = 3600


# ---- Mariner 2 (NASA, 1962)

class Mariner2:
    """From JPL Horizons, object -2: John D. Anderson's path, fitted to the Doppler data of the Venus encounter, integrated backward to the course correction of
    September 1962, where an instantaneous burn was worked out, and on back to Earth. The data from the launch to that correction are lost."""
    CRAFT, key = -2, "mariner2"
    START, TCM, END = "1962-08-27T07:20:00", "1962-09-05T00:00:00", "1963-01-01T00:00:00"
    # Where the path is fitted to the tracking of the encounter: the eight days of the flyby, as the notes give no dates (see the ledger).
    FIT_FROM, FIT_TO = "1962-12-10T00:00:00", "1962-12-18T00:00:00"
    EARTH_TO = "1962-08-29T00:00:00"
    # (name, center, from, to, step in seconds). The burn at TCM was instantaneous: no series runs across it.
    SAMPLES = [("earth", EARTH, START, EARTH_TO, 120), ("sun-1", SUN, "1962-08-28T00:00:00", TCM, HOUR), ("sun-2", SUN, TCM, END, 6 * HOUR),
               ("venus", VENUS, FIT_FROM, FIT_TO, 120)]
    WINDOWS = [(EARTH, START, EARTH_TO), (VENUS, FIT_FROM, FIT_TO)]
    EVENTS = [(VENUS, "1962-12-14T19:55:19", [(34_773, 6051.8, "NASA's catalog of spacecraft (NSSDC), 1962-041A", True),
                                               (34_854, 6051.8, "NASA's mission page, science.nasa.gov/mission/mariner-2", True)])]
    place = Place(key, 300_000)
    place.tool = "build_inner_paths.py mariner2"

    @functools.lru_cache
    def sampled(self, name):
        _, center, a, b, step = next(s for s in self.SAMPLES if s[0] == name)
        return self.place.exact_series(f"craft-{name}", self.CRAFT, center, seconds(a), seconds(b), step)

    def source(self, *names):
        """The craft from the series of these names: one for each center."""
        return sw.Archive(self.place, {next(s for s in self.SAMPLES if s[0] == n)[1]: self.sampled(n) for n in names})

    @functools.lru_cache
    def path(self):
        before, after = self.source("earth", "sun-1"), self.source("sun-2", "venus")
        rows = [(seconds(self.START), before, CALCULATED, "JPL Horizons: worked back from the fit to the encounter"),
                (seconds(self.TCM), after, CALCULATED, "JPL Horizons: the fit to the encounter, integrated back to the burn"),
                (seconds(self.FIT_FROM), after, TRACKED, "JPL Horizons: fitted to the Doppler tracking of the encounter"),
                (seconds(self.FIT_TO), after, CALCULATED, "JPL Horizons: the fit to the encounter, integrated on")]
        windows = [(c, seconds(a), seconds(b)) for c, a, b in self.WINDOWS]
        craft = sw.stretches(self.place, self.CRAFT, rows, windows, seconds(self.END))
        # Neighbors of one center and one source meet exactly; only the change of center at Earth is joined. Nothing is moved across the burn.
        corrections = sw.join(craft, {SUN: 100, EARTH: 1, VENUS: 1})
        return craft, corrections

    def passes(self):
        stretches, _ = self.path()
        return [(body, *sw.closest(stretches, body, around), figures) for body, around, figures in self.EVENTS]

    def fetch(self):
        for name, *_ in self.SAMPLES:
            print(f"{name}: {len(self.sampled(name).t)} places", flush=True)

    def build(self):
        approaches = sw.compare(self.passes())
        stretches, corrections = self.path()
        for c in corrections:
            print(f"  {c['date']}  {c['file']} moved {c['km']:.3f} km onto {c['ontoFile']}, over {c['days']:.2f} days {'after' if c['after'] else 'before'}, from {sw.NAMES[c['center']]}")
        sw.write(self.place, [(self.CRAFT, sw.fitted(stretches))])
        sw.credits(self.place, "Path of Mariner 2",
                   ["Credit: NASA/JPL-Caltech; John D. Anderson (JPL), by way of JPL Horizons.", "",
                    "One path, made by John D. Anderson from the Doppler tracking of the Venus encounter, the only tracking that is left: \"Data between orbital injection at Earth and the",
                    "TCM are not included and are presumably lost\", say Horizons' notes. The fit was integrated back to the course correction of September 4, 1962, where an instantaneous",
                    "burn of 467.5 m/s was worked out, and from there back to a parking orbit 118 km above Earth.", "",
                    "**Solid** over the eight days of the flyby, as the notes give no dates for the data that the fit used. **Dashed** (Calculated) before and after."],
                   stretches, {}, corrections, approaches)

    def reference(self):
        stretches, corrections = self.path()
        craft = str(self.CRAFT)
        # The closest pass from the samples, before the readers ask Horizons date by date.
        found = [(body, *sw.closest(stretches, body, around)) for body, around, _ in self.EVENTS]

        class Asked:
            file = "JPL Horizons"
            def edges(self):
                return []
            def at(self, t, center, first, last):
                return base.horizons_at(craft, center, np.atleast_1d(np.asarray(t, float)))
        for s in stretches:
            s.reader = Asked()
        sw.references(self.place, stretches, corrections, [], [], 20261220, dict(venus=dict(utc=utc_text(found[0][1], 1), centerKm=found[0][2])))

    def check(self):
        _, failed, *_ = sw.check(self.place)
        if failed:
            raise SystemExit(f"{len(failed)} checks failed.")


MISSIONS = {m.key: m for m in (Mariner2(),)}

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in MISSIONS or sys.argv[2] not in ("fetch", "build", "reference", "check"):
        raise SystemExit(__doc__)
    getattr(MISSIONS[sys.argv[1]], sys.argv[2])()
