# Mission path tool

`build_paths.py` makes `src/SolarSystem3D.Core/Data/Embedded/Missions/voyager.paths`: the paths of Voyager 1 and 2, and the 19 moons of the
planets they passed during the flybys. The app never runs it; only this tool uses the network.

```
python -m venv tools/missions/.cache/venv
tools/missions/.cache/venv/Scripts/python -m pip install -r tools/missions/requirements.txt
tools/missions/.cache/venv/Scripts/python tools/missions/build_paths.py fetch      # then build, reference, check
```

- **fetch** downloads NASA's Voyager files (SPK) and, from the [JPL Horizons API](https://ssd-api.jpl.nasa.gov/doc/horizons.html), the planets and
  moons every 30 minutes in the flyby windows. They are kept in `.cache/` (git-ignored). It stops if a NASA file has changed.
- **build** cuts each path at every change of file, label or center, joins the pieces, and fits them with polynomials of degree 10: within 1 km
  near planets and 10 km in cruise. It prints every correction, and stops if one is over 1,000 km in a tracked or predicted piece, or over
  70,000 km in an approximate one. It also writes `CREDITS.md` beside the data, down to the "Event sources" heading; that part is kept.
- **reference** writes `voyager-reference.json` for the tests: random dates straight from NASA's files (20 in cruise and 20 near planets for each
  label and craft), 20 per moon, and the flybys.
- **check** reads the written file back and compares it with those, with the table of flybys, and with the planets the app uses.

The file format is described at the top of the script. A spacecraft's track has no gaps. A moon's track may have gaps between flyby windows.

## How the pieces are joined

Near a planet, the path is stored from the planet's own center. NASA's files give it from the center of the planet and its moons together, so
Horizons' position of the planet from that point is taken off. Where the center changes to the Sun, the Sun-centered side is moved to meet the planet
side, using the planet positions the app uses. An approximate piece is moved to meet a tracked one, never the other way round. Each move fades out
over 30 days, or half the piece if that is shorter. Only the position is matched, so the speed changes by up to 15 m/s at a join.

The two Saturn files hold no planets. In the last hours before the Saturn window, where they already count from Saturn, the Sun-centered path goes by
way of Horizons' Saturn.

## Result (2026-12-15)

| | Worst error |
|---|---|
| Tracked, near planets | 0.79 km on the reference dates (limit 2) |
| Tracked, in cruise | 7.31 km on the reference dates (limit 1,000); 279.8 km where two tracked files meet on 1989-10-01, fading out over the next 30 days |
| Moons | 0.89 km on the reference dates (limit 2) |
| Flybys | all 11 within 0.1% in distance and 40 seconds in time of the table in the script |
| Step between pieces, with the app's planets | 5.79 km (limit 50) |

The file is 587,132 bytes; about 420,000 of them are the moons. The corrections are listed in `CREDITS.md`.
