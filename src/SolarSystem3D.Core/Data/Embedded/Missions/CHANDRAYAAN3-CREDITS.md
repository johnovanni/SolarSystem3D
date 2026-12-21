# Paths of Chandrayaan-3: Vikram and the propulsion module: sources and credits

`chandrayaan3.paths` is made by `tools/missions/build_moon_paths.py chandrayaan3`, which also writes this page down to the event sources.
Dates are TDB, about a minute ahead of UTC, unless marked UTC.

Credit: ISRO; ISRO's and JPL's navigation (ISRO/JPLNAV), by way of JPL Horizons (objects -158 and -169).

**Vikram** (-158), the lander, with the rover Pragyan inside: from 20 minutes after the launch to the touchdown, 12:33:16 UTC on 2023-08-23, where its
distance from the Moon's center stops falling and it moves only as the ground turns. **The propulsion module** (-169) rode with it, one stack, until they
parted on 2023-08-17 at about 07:10 UTC; its own path runs from there to 2023-11-10, when it left the Moon for an orbit around Earth.

Each is stored from Earth's center, and from the Moon's within 66,000 km of it. Horizons' path is a chain of the teams' solutions. Where one gives
way to the next more than 1 km away, the hour before is **dashed** (Calculated) and eased onto the next. Where they are more than
200 km apart, the one before is a forecast that had drifted (as Magellan's): it is kept while its drift, taken to grow evenly from its
start, is under that, and the rest is a hole, "in orbit, orbit not drawn". That happens only to the module, around the Moon in September and October.

## Sources

| Craft | From | Label | Source | From the center of |
|---|---|---|---|---|
| -158 | 2023-07-14 09:26 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Earth |
| -158 | 2023-07-20 09:11 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Earth |
| -158 | 2023-07-20 10:11 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Earth |
| -158 | 2023-07-25 09:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Earth |
| -158 | 2023-07-25 10:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Earth |
| -158 | 2023-08-04 20:39 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Moon |
| -158 | 2023-08-05 13:36 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Moon |
| -158 | 2023-08-05 14:36 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Moon |
| -158 | 2023-08-07 12:56 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Moon |
| -158 | 2023-08-07 13:56 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Moon |
| -158 | 2023-08-14 07:10 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Moon |
| -158 | 2023-08-14 08:10 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Moon |
| -158 | 2023-08-18 11:00 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Moon |
| -158 | 2023-08-18 12:00 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Moon |
| -158 | 2023-08-23 11:29 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet | Moon |
| -158 | 2023-08-23 12:29 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, Vikram | Moon |
| -169 | 2023-08-17 07:11 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-17 23:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-18 00:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-19 02:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-19 03:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-20 03:16 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-20 04:16 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-21 04:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-21 05:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-29 12:34 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-29 13:34 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-30 13:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-30 14:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-08-31 13:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-08-31 14:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-01 14:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-01 15:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-05 17:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-05 18:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-06 17:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-06 18:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-08 20:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-08 21:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-10 23:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-11 00:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-11 23:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-12 00:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-16 01:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-16 02:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-18 02:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-18 03:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-09-19 03:01 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-09-19 04:01 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-10-09 05:32 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-10-09 06:32 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-10-13 03:14 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-10-13 04:14 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-10-15 00:15 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-10-15 01:15 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |
| -169 | 2023-10-24 23:00 | Calculated | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet | Moon |
| -169 | 2023-10-25 00:00 | Tracked | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module | Moon |

## Files

| File | SHA-256 | What its own notes say |
|---|---|---|

## Joins

Near a world the path is from the center of that world, as the craft's own navigation had it, and the world is where JPL Horizons has it today. The path from the Sun is moved
to meet that, and so are parts that come from different solutions. Each move fades to nothing over the days given.

| Join | What was moved | Moved onto | Size | Fades over |
|---|---|---|---|---|
| 2023-07-20 10:11 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Earth | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Earth | 131 km | 0.0 days before |
| 2023-07-25 10:01 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Earth | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Earth | 1.1 km | 0.0 days before |
| 2023-08-04 20:39 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Earth | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 100 m | 1.0 days before |
| 2023-08-05 14:36 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 5.3 km | 0.0 days before |
| 2023-08-07 13:56 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 66.9 km | 0.0 days before |
| 2023-08-14 08:10 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 1.2 km | 0.0 days before |
| 2023-08-15 11:05 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 541 m | 0.6 days before |
| 2023-08-18 12:00 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 4.7 km | 0.0 days before |
| 2023-08-23 12:29 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | 4.9 km | 0.0 days before |
| 2023-08-23 12:34 | JPL Horizons: ISRO/JPLNAV navigation, Vikram, from Moon | the landing site, on the app's Moon, from Moon | 643 m | 0.0 days before |
| 2023-08-18 00:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 2.8 km | 0.0 days before |
| 2023-08-19 03:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 1.2 km | 0.0 days before |
| 2023-08-20 04:16 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 2.7 km | 0.0 days before |
| 2023-08-21 05:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 1.3 km | 0.0 days before |
| 2023-08-22 06:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 692 m | 0.5 days before |
| 2023-08-29 13:34 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 79.8 km | 0.0 days before |
| 2023-08-30 14:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 6.3 km | 0.0 days before |
| 2023-08-31 14:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 54.2 km | 0.0 days before |
| 2023-09-01 15:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 64.3 km | 0.0 days before |
| 2023-09-05 18:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 4.7 km | 0.0 days before |
| 2023-09-06 18:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 8.5 km | 0.0 days before |
| 2023-09-08 21:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 82.2 km | 0.0 days before |
| 2023-09-11 00:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 70.0 km | 0.0 days before |
| 2023-09-12 00:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 1.2 km | 0.0 days before |
| 2023-09-13 00:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 666 m | 0.5 days before |
| 2023-09-16 02:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 30.5 km | 0.0 days before |
| 2023-09-18 03:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 52.6 km | 0.0 days before |
| 2023-09-19 04:01 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 1.6 km | 0.0 days before |
| 2023-10-09 06:32 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 102 km | 0.0 days before |
| 2023-10-13 04:14 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 4.8 km | 0.0 days before |
| 2023-10-15 01:15 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 47.2 km | 0.0 days before |
| 2023-10-25 00:00 | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, joined where its solutions meet, from Moon | JPL Horizons: ISRO/JPLNAV navigation, the propulsion module, from Moon | 159 km | 0.0 days before |

Beside a world, 32 more joins were moved by 159 km at most; those of 10 m or less are not in the table.

## Where the worlds are

From JPL Horizons. Over the first and the last year of each track the app glides between it and its own orbit of the world. Horizons named these sources:

- Chandrayaan-3 (LANDER spacecraft) (-158) {source: chandrayaan-3_lander_mer}
- Chandrayaan-3P (ORBITER) (spacecraft) (-169) {source: chandrayaan-3_orbiter_me}

## Event sources

Read on 2026-12-21. Times are UTC. This part is kept by hand. "Horizons" is JPL Horizons' notes on -158 (revised 2023-08-23) and -169 (revised 2023-10-31); "ISRO" is
ISRO's page "Returns to home Earth: Chandrayaan-3 Propulsion Module moved from Lunar orbit to Earth's orbit",
https://www.isro.gov.in/Ch3_Propulsion_Module_moved_from_Lunar_orbit_to_Earth_orbit.html . "The path" is Horizons' path itself: a burn shows where the craft's
energy of motion around Earth or the Moon changes in minutes (tools/missions/build_moon_paths.py chandrayaan3; found 2026-12-21).

| Event | In the app | Page |
|---|---|---|
| Launch | 2023-07-14 09:25 | "Chandrayaan-3 was launched 2023-July-14 @ 09:05 UTC from Satish Dhawan Space Centre on Sriharikota Island, India on a GSLV-MK3 rocket" (LVM3 is its newer name): Horizons; "launched on July 14, 2023 on-board LVM3-M4": ISRO. The event is where the path starts. |
| Toward the Moon | 2023-07-31 18:43 | The path: five burns that raise the orbit around Earth (July 15: apogee 36,302 to 41,595 km; July 16, near apogee: perigee 176 to 225 km; July 18: apogee to 51,375 km; July 20: to 71,332 km; July 25: to 127,099 km), then the one toward the Moon from 18:32 to 18:53 UTC on July 31 (Aug. 1 in India). The event is its middle. The second was found by the final review. |
| Into orbit | 2023-08-05 13:57 | The path: the burn from 13:42 to 14:12 UTC, after which the craft is bound to the Moon. The event is its middle. |
| The two part | 2023-08-17 07:10 | The path: the two craft are within 60 m of each other (two versions of the same solution) until 07:08 UTC, and then draw apart. Their height then, 160.9 km above the app's Moon, is the path's. |
| The way down | 2023-08-23 12:13:51 | The path: the braking burn begins at 12:13:51, 29.9 km above the app's Moon; ISRO's "30 km" is widely published but not read on one of its pages. |
| Landing | 2023-08-23 12:33:16 | "Lunar soft-landing 2023-Aug-23 @ 12:32 UTC at coordinates -69.373 deg. (S), 32.319 deg. (E), site named Shiv Shakti Point": Horizons. The second is the path's: where its distance from the Moon's center stops falling and it moves only as the ground turns (1.6 m/s at 69 degrees south). "Farther south than any craft before" is widely published, not read on one page. "On August 23rd Vikram Lander made its historic touch down on Moon": ISRO. |
| Toward Earth | 2023-10-13 04:13:37 | "First maneuver was performed on October 9, 2023 to raise apolune altitude to 5112 km from 150 km ... The Trans-Earth injection (TEI) maneuver was performed on October 13, 2023", to keep its instrument SHAPE watching Earth: ISRO. The second is the path's: where its solutions meet, at the burn. |
| Leaves the Moon | 2023-11-10 06:57:50 | "propulsion module made four Moon fly-bys before departing Moon SOI on November 10": ISRO; "moved from lunar sphere of influence to Earth orbit on November 10, 2023": Horizons. The event is where Horizons' file ends, 65,868 km from the Moon. |

- ISRO's page on Vikram's hop of September 3, 2023 could not be read (it redirects), so the hop is not told. After the landing the path ends; Vikram's later place is the landing site.
