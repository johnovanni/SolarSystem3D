# How far off a worked-out path is: the measurement for Apollo and Chang'e

**Date:** 2026-12-21. Task 5 of the plan for the Moon (`2026-12-21-missions-stage3d-moon.md`), corrected after the final review. **For you to decide** before part 2 (Apollo)
and part 3 (Chang'e) are built.

No tracked path of Apollo or Chang'e was published, so the app would work them out: a new tool (`tools/missions/moon_gravity.py`) follows a spacecraft from a known place
and speed under the pull of Earth, the Moon and the Sun. The Moon's pull is the uneven one that GRAIL itself measured, taken to degree 50. I tested how well that works in
four ways. Every number below is in `tools/missions/moon-method.json`.

## A. The tool itself: very good, but less so very low over the Moon

Starting from a tracked place and speed of a real craft, and comparing with its own tracked path later, with no burn known in between:

| Craft | Height | After 1 hour | 6 hours | 1 day | 2 days |
|---|---|---|---|---|---|
| Chandrayaan-3's module | about 160 km | 0.005 km | 0.02 km | 0.03 km | 0.06 km |
| GRAIL, June 2012 | about 90 km | 0.04 km | 0.3 km | 0.5 km | 0.7 km |
| GRAIL, April 2012 | about 55 km | 0.2 km | 0.7 km | 3.0 km | 4.1 km |
| GRAIL, October 2012 | about 23 km | 0.3 km | 0.1 km | **52 km** | 65 km |
| Apollo 15, NASA's two tracked days | about 110 km | 0.07 km | 5.5 km | **39 km** | — |
| Artemis II, around the far side | 26,000 to 57,000 km | 0.02 km | 0.5 km | 13 km | — |

Two of these are not yet explained. At 23 km the Moon's uneven pull is felt in finer detail than degree 50 gives, or GRAIL fired its engine that day to keep its height;
I have not told the two apart. Apollo 15's tracked file is joined from separately fitted pieces, and the craft may have burned in that day; started half a day later, the
same file gave 0.5 km after 6 hours. So: within a km or a few over a day down to about 50 km, and less sure below that. Apollo's lunar modules came down to about 15 km
only for an hour or two before landing.

## B. The Apollo reports' rounding: small

The reports print heights to a tenth of a nautical mile and speeds to a foot per second or so. Moving each number of one row (Apollo 11, the end of the burn into lunar
orbit) by half its last digit moves the place 4.3 hours later by at most **8 km**: 4 km from the height, 8 km from the speed, under 0.2 km from the rest. This is one
case, and a lucky one: 4.3 hours is almost exactly two orbits, where some errors come back to where they began.

## C. The Apollo reports against themselves: tens to hundreds of km

Each report has a table of the craft's place and speed at every burn and event. Following the craft from one row to the next, where no burn lies between, and back from
the next row, the two meet halfway:

- **around the Moon, 55 to 207 km apart** (Apollo 11, 4 and 20 hours between rows);
- **between Earth and the Moon, 77 to 832 km apart** (Apollo 11 and 13, 15 to 49 hours between rows): up to 0.2% of the distance to the Moon.

Followed only forward, the miss at the next row can be much larger where the path swings close past the Moon, which magnifies any error: 1,045 km on Apollo 11's way into
lunar orbit, and 10,855 km on Apollo 13's swing round the Moon.

**A finding on the way:** the reports measure the heading at the Moon from **Earth's** north, not the Moon's: their axes there were set by Earth's equator. Read the other
way, Apollo 11's coast home missed the next row by 25,207 km; read this way, by 538 km, and the figures above are with this reading. Earth's pole of 1969 instead of 2000
changes them by under 10 km and 1 m/s (measured).

**A better way to build:** a path can be made to pass through **both** rows' places exactly, if the speed at the first row is changed a little. Against printed speeds of
about 900 to 2,600 m/s at those rows, that took **0.4 to 10 m/s** on six of the nine pieces, 30 m/s on one (Apollo 11 in lunar orbit), and **294 m/s** on Apollo 13's
swing round the Moon. On three pieces (that swing, Apollo 11's 20 hours of orbits, and its way into lunar orbit) the path found arrives with a speed 300 to 2,000 m/s from
the printed one: another route to the same place. Those need the rows between, which part 2 will read in.

## D. Chang'e's way, tried on Chandrayaan-3: 6 to 17 km over the day before the landing

China publishes only times, orbit sizes and the landing site. Building Chandrayaan-3's last orbit that way (25 by 134 km, crossing the pole, through the landing site) puts
it **7 km** from its tracked path an hour before the braking began, 6 km six hours before, and **17 km** a day before. One caveat: I took the place where its braking began
from the tracked path. For Chang'e only the time of it is published, so its paths may be farther off: I would expect tens of km near the Moon and hundreds on the way.

## What I propose

**You decided on 2026-12-21: "Yes, those limits"**, and to build part 2 (Apollo) with them.

1. **Apollo:** each piece of path passes through every place the report's table gives, at its time. The start speed of a piece may differ from the printed one by
   **at most 30 m/s**; a piece that needs more gets the rows between, or else is drawn as two halves eased together. Drawn **dashed**, and the panel says: *"Worked
   out from the mission report's table of places and speeds. It passes through each of them; between them it may be off by up to about 200 km around the Moon and
   800 km on the way."*
2. **Chang'e:** fitted to the published times and orbit sizes, drawn **dashed**, and the panel says: *"Worked out from published times and orbit sizes, not tracked.
   Near the Moon it may be off by tens of km, on the way by hundreds."* Part 3 measures it again on Chang'e's own figures, and tells you if it is worse.
3. **Apollo 15's two tracked days** stay **solid**, as planned.

**Not checked:** the Apollo tables were read from scans by a research helper. The Apollo 11 and 13 rows used here come from the clearest pages (a text layer and a
legible image); part 2 checks every row it uses against the page image. The measurement used only Apollo 11 and 13. The two unexplained cases in A are open.
