# The rings of the four outer planets: results

**Date:** 2026-12-24. **Where:** on GitHub main. Built after you said "Yes, build the rings with your picks", and pushed on 2026-12-24 after your try: "It works, push it", "They look very good". Not in a release yet.

Jupiter, Saturn, Uranus and Neptune now all have their rings.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Saturn today:** under **Go to**, press **Saturn** and zoom in with the mouse wheel. Look for the planet's shadow across the rings behind it.
2. **Saturn's other side:** drag the view to go under and over the rings. On the side without sunlight the bright B ring turns nearly black, and the thinner rings shine through. Cassini saw it that way.
3. **Cassini–Huygens,** at **Arrival at Saturn** (2004): it arrives on the unlit side.
4. **Saturn in August 2009:** the Sun stands level with the rings, and they go dark.
5. **Uranus:** thin gray circles. The orbits of its small moons lie close by and are brighter. Untick **Moons (when zoomed in)** under **Orbits** to see the rings alone.
6. **Voyager 2 at Neptune** (1989): five faint rings. The outermost has short bright pieces, the arcs. Set the date to today, and the two leading arcs are gone, as they really are.
7. **Jupiter:** a wide, thin disk of dust. Look back toward the Sun, and it brightens.
8. **Galileo at Amalthea** (2002): the sky turns a little gray there. The craft is inside one of the faint dust rings, which is drawn brighter than it is. A note says so.

Click a planet: its facts on the right now list its **Rings**, and what is not drawn.

## What is true, and what is drawn for the eye

| Planet | True | Drawn for the eye |
|---|---|---|
| Saturn | The gaps and how much light each part lets through, every 10 km, measured by Cassini | The tint, and how bright each ring is |
| Uranus | Places, tilts of the ovals and their slow turning | Brighter than they are, and at least one dot wide; a note says so |
| Jupiter | Places, and that dust shines when seen against the Sun | Far brighter than it is; a note says so |
| Neptune | Places, and where the arcs are | Far brighter than it is; a note says so |

- **Left out,** as too faint: Saturn's D, G and E rings, Uranus's Zeta, Nu and Mu rings, and the dust along Galatea's path at Neptune.
- **Saturn's F ring** is drawn as faint as it looks, so it is hard to find.
- **Shadows:** all four planets now cast their shadow on their rings, not only Saturn as planned.
- **Not shown:** the shadows of moons on the rings, and the spokes in Saturn's B ring.
- **Neptune's arcs** may be out of place by about a degree. They are up to 10 degrees long.

## What a second reader found

A fresh reviewer read all of the new code. It found nothing that could crash the app, but five things that looked wrong close up. All are fixed:

- **One angle for the whole ring:** the ring was painted as if every part were seen from the same height. Now every spot has its own angle, which matters when a spacecraft flies close by.
- **Glittering:** fine lines could still flicker where the rings run aslant on the screen.
- **The F ring** broke into pieces near the camera.
- **Pan** stood 137 km out of its place in its gap. Now it is in the middle.
- **Uranus:** the note did not say that the rings are drawn brighter than they are. Now it does.

## Does it still run smoothly?

At first the rings slowed the app too much, so I made them cheaper to draw. Your limits did not change: 95 of 100 pictures under 13 ms, no part over 1.5 times Voyager 2's cruise, and no stall over 100 ms.

| Mission, whole flight | Slowest part, first version | Slowest part now | 95 of 100 pictures now |
|---|---|---|---|
| Cassini–Huygens | 1.75 times | 1.26 times (the end) | under 8.2 ms |
| Galileo | 1.53 times | 1.15 times (Amalthea) | under 8.5 ms |
| Voyager 2 | 1.48 times | 1.12 times (Saturn) | under 9.4 ms |

- **The rings do cost a little.** In v1.7.0, without them, Cassini's slowest part was 1.14 times.
- **The computer's heat matters.** The same part can come out 0.2 or 0.3 higher in another run, so these are not exact.
- **What was given up:** while the camera moves, colors may be up to 2 steps of 255 old. From afar, they may be up to 4 steps off the exact formulas. When the camera stands still, they are painted for where it is.
- **The other five missions out there pass too.** Their slowest parts: Voyager 1 1.14 times, Juno 1.08, Pioneer 11 1.06, New Horizons 1.03, Pioneer 10 1.02.
- The note at Amalthea was added after Cassini, Galileo and Voyager 2 were timed. The other five were timed with it.

## Tests

All 2,795 tests passed on 2026-12-24, in 14 and a half minutes. 46 of them are about how the rings are drawn.

## Not checked

- I looked at pictures that the app made of itself, not at your real screen while it moves. Please watch for flicker and for seams in the rings.
- The missions that do not go to the outer planets were not timed again.
- How bright the rings of Jupiter, Uranus and Neptune look is my choice, not a measurement.

## What the sources disagree about

Two new entries, 164 and 165, in `docs/research/scientific-inconsistencies.md`: how far from round Uranus's Gamma ring is (two sources differ ten times), and which of Neptune's arcs is called Égalité 1.
