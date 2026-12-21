# How far off a worked-out path is: the measurement for Apollo and Chang'e

**Date:** 2026-12-21. Task 5 of the plan for the Moon (`2026-12-21-missions-stage3d-moon.md`). **For you to decide** before part 2 (Apollo) and part 3 (Chang'e) are built.

No tracked path of Apollo or Chang'e was published, so the app would work them out: a new tool (`tools/missions/moon_gravity.py`) follows a spacecraft from a known place
and speed under the pull of Earth, the Moon and the Sun. The Moon's pull is the uneven one that GRAIL itself measured. I tested how well that works in four ways. The full
numbers are in `tools/missions/moon-method.json`.

## A. The tool itself: very good

Starting from a tracked place and speed of a real craft, and comparing with its tracked path later:

| Craft | After 1 hour | After 6 hours | After a day |
|---|---|---|---|
| Apollo 15, 110 km above the Moon (NASA's two tracked days) | 0.02 km | 0.5 km | — |
| GRAIL, 50 km above the Moon | 0.04 km | 0.3 km | 0.5 km |
| Chandrayaan-3's module, about 150 km up | 0.005 km | 0.02 km | 0.03 km |
| Artemis II, around the far side of the Moon | 0.02 km | 0.5 km | 13 km |

So the gravity is right. Any error in Apollo's and Chang'e's paths comes from what they start from.

## B. The Apollo reports' rounding: small

The reports print heights to a tenth of a nautical mile and speeds to a foot per second or so. Moving each number by half its last digit moves the place 4 hours later
by at most **8 km** in orbit around the Moon.

## C. The Apollo reports against themselves: tens to hundreds of km

Each report has a table of the craft's place and speed at every burn and event. Following the craft from one row to the next, where no burn lies between, shows how
well the rows agree:

- **Around the Moon,** the path from one row and the path back from the next meet **55 to 207 km** apart (Apollo 11, 4 to 20 hours apart).
- **Between Earth and the Moon,** they meet **77 to 832 km** apart (Apollo 11 and 13, 15 to 49 hours apart). That is up to 0.2% of the distance to the Moon.
- **A finding on the way:** the reports measure the heading at the Moon from **Earth's** north, not the Moon's: their axes there were set by Earth's equator. Read the
  other way, the paths missed by up to 25,000 km. Read this way, every one fits as above.
- **A better way to build:** a path can be made to pass through **both** rows' places exactly, if the speed at the first row is changed a little. That took
  **0.4 to 10 m/s** on most pieces, and 30 m/s on one, against speeds of 1,600 to 11,000 m/s. A few long pieces (20 hours of orbits, or a swing past the Moon) need
  the rows between them, which part 2 will read in.

## D. Chang'e's way, tried on Chandrayaan-3: about 20 km near the landing

China publishes only times, orbit sizes and the landing site. Building Chandrayaan-3's last orbit that way (25 by 134 km, crossing the pole, through the landing site)
puts it **7 to 17 km** from its tracked path over the day before the landing. One caveat: I took the place where its braking began from the tracked path. For Chang'e
only the time of it is published, so its paths may be farther off: I would expect tens of km near the Moon and hundreds on the way.

## What I propose

1. **Apollo:** each piece of path passes through every place the report's table gives, at its time. The start speed of a piece may differ from the printed one by
   **at most 30 m/s**; a piece that needs more gets the rows between, or else is drawn as two halves eased together. Drawn **dashed**, and the panel says: *"Worked
   out from the mission report's table of places and speeds. It passes through each of them; between them it may be off by up to about 200 km around the Moon and
   800 km on the way."*
2. **Chang'e:** fitted to the published times and orbit sizes, drawn **dashed**, and the panel says: *"Worked out from published times and orbit sizes, not tracked.
   Near the Moon it may be off by tens of km, on the way by hundreds."* Part 3 measures it again on Chang'e's own figures, and tells you if it is worse.
3. **Apollo 15's two tracked days** stay **solid**, as planned.

**Not checked:** the Apollo tables were read from scans by a research helper. The Apollo 11 and 13 rows used here come from the clearest pages (a text layer and a
legible image); part 2 checks every row it uses against the page image. The measurement used only Apollo 11 and 13.
