# Path of Mariner 2: sources and credits

`mariner2.paths` is made by `tools/missions/build_inner_paths.py mariner2`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: NASA/JPL-Caltech; John D. Anderson (JPL), by way of JPL Horizons.

One path, made by John D. Anderson from the Doppler tracking of the Venus encounter, the only tracking that is left: "Data between orbital injection at Earth and the
TCM are not included and are presumably lost", say Horizons' notes. The fit was integrated back to the course correction of September 4, 1962, where an instantaneous
burn of 467.5 m/s was worked out, and from there back to a parking orbit 118 km above Earth.

**Solid** over the eight days of the flyby, as the notes give no dates for the data that the fit used. **Dashed** (Calculated) before and after.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -2 | 1962-08-27 07:20 | Calculated | JPL Horizons: worked back from the fit to the encounter | Earth |
| -2 | 1962-08-29 00:00 | Calculated | JPL Horizons: worked back from the fit to the encounter | Sun |
| -2 | 1962-09-05 00:00 | Calculated | JPL Horizons: the fit to the encounter, integrated back to the burn | Sun |
| -2 | 1962-12-10 00:00 | Tracked | JPL Horizons: fitted to the Doppler tracking of the encounter | Venus |
| -2 | 1962-12-18 00:00 | Calculated | JPL Horizons: the fit to the encounter, integrated on | Sun |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 1962-08-29 00:00 | JPL Horizons: worked back from the fit to the encounter, from Sun | JPL Horizons: worked back from the fit to the encounter, from Earth | 2.0 km | 3.5 days after |
| 1962-12-10 00:00 | JPL Horizons: the fit to the encounter, integrated back to the burn, from Sun | JPL Horizons: fitted to the Doppler tracking of the encounter, from Venus | 1.1 km | 30.0 days before |
| 1962-12-18 00:00 | JPL Horizons: the fit to the encounter, integrated on, from Sun | JPL Horizons: fitted to the Doppler tracking of the encounter, from Venus | 977 m | 7.0 days after |

## Closest approaches

By the files, before any move.

| World | Time, UTC | In the files | Published | Difference | Where |
|---|---|---|---|---|---|
| Venus | 1962-12-14 19:54:37.4 | 34,897 km from the surface | 34,773 km | +0.36% | NASA's catalog of spacecraft (NSSDC), 1962-041A |
| Venus | 1962-12-14 19:54:37.4 | 34,897 km from the surface | 34,854 km | +0.12% | NASA's mission page, science.nasa.gov/mission/mariner-2 |

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- Mariner 2 (spacecraft) (-2) {source: mariner2_m2_620827_62123}

## Event sources

Read on 2026-12-20. Times are UTC, at the spacecraft. This part is kept by hand. "Horizons" is JPL Horizons' notes on -2; "NSSDC" is NASA's catalog of spacecraft,
https://nssdc.gsfc.nasa.gov/nmc/spacecraft/display.action?id=1962-041A ; "NASA" is https://science.nasa.gov/mission/mariner-2/ .

| Event | In the app | Page |
|---|---|---|
| Launch | 1962-08-27 07:20 | 06:53:14 UTC from Cape Canaveral: Horizons. The path starts at 07:20 TDB. "Data between orbital injection at Earth and the TCM are not included and are presumably lost": Horizons. |
| Course correction | 1962-09-05 00:00 | "A trajectory correction maneuver (TCM) was performed on September 4, 1962"; in the path an instantaneous burn of 467.5 m/s at 1962-09-05 00:00 TDB, "actual was ~34 minutes & ended a few minutes earlier": Horizons. NASA: "a course correction on Sept. 4, 1962". "The entire maneuver took approximately 34 minutes", a roll turn, a pitch turn and the motor's burn, begun at 22:49:42 UTC: Wikipedia (https://en.wikipedia.org/wiki/Mariner_2), quoting JPL's report. The 467.5 m/s is the change that makes the fitted path meet the parking orbit; the real change of speed was not found (see the scientific-inconsistencies list). |
| Venus | 1962-12-14 19:54:37 | The path's closest pass, 40,948 km from the center, 34,897 km above a ball of 6,051.8 km. Horizons: 1962-Dec-14 19:55:19 TDB. NSSDC: "34,773 km at 19:59:28 UT"; NASA: "21,660 miles (34,854 kilometers) at 19:59:28 UT". The 4 minutes are in docs/research/scientific-inconsistencies.md. "Far too hot for life": NASA, "found Venus to be inhospitable, and far hotter than expected". |
| The end | path to 1963-01-01 | "The last transmission from Mariner 2 was received on 3 January 1963 at 07:00 UT": NSSDC. "86.7 million kilometers from Earth": NASA. |

- "The first craft to reach another planet": NASA, "humanity's first successful planetary science mission"; Horizons, "the first spacecraft to successfully encounter another planet".
