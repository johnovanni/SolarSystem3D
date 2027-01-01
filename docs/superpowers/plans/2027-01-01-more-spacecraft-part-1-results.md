# More spacecraft, part 1: results

January 1, 2027. Branch `more-spacecraft`. Built from the [design](../specs/2026-12-31-more-spacecraft-design.html), which the owner approved.

## What the app now has
- **Seven more missions, sixty in all:** Europa Clipper and JUICE under "Outer planets"; Lucy, Psyche, DART with LICIACube, Hera, and Giotto under "Asteroids and comets". Five of them still fly. The part of a path that is still to come is
  dashed and called a forecast.
- **The worlds that they meet:** Didymos and its moon Dimorphos, Dinkinesh, Donaldjohanson, Eurybates, Polymele, Leucus, Orus, Patroclus with Menoetius, Psyche, and Comet Grigg-Skjellerup. Didymos, Dimorphos, Donaldjohanson and Psyche have
  their measured shapes.
- **Search finds stars and constellations** (SS-091), and the button turns the view to them.
- **Two marks among the stars** (SS-092): a ring with a cross where the Sun is going, the solar apex, in Hercules; and a ring where it comes from, the antapex, in Lepus.
- **Galileo's cruise is drawn as quickly as Voyager 2's** (SS-093).

## Checked against
| What | Result |
|---|---|
| Every path | compared with positions asked for anew from JPL Horizons, or for Giotto with ESA's file |
| Flybys already made | Europa Clipper: Mars 885 km up (NASA 884), Earth 3,225 (3,228). JUICE: the Moon, Earth, Venus and Earth. Lucy: Earth twice, Dinkinesh, Donaldjohanson. Hera: Mars. Psyche: Mars. All within 1% of the published heights |
| Europa Clipper's plan | 53 passes of Europa, 24 km up at the lowest (NASA: 49 for science, and about 25 km) |
| DART | hits Dimorphos at the published second, and LICIACube passes as published |
| Giotto | 596 km from Halley's Comet, 22,730 km over Earth, 200 km from Comet Grigg-Skjellerup; 411.5 days a turn after Earth (ESA 411.3); leaves in a plane 0.1° from Kourou, which was not put in |

Where sources disagree is in notes 186 to 202 of [the list of mismatches](../../research/scientific-inconsistencies.md).

## Choices made while building
1. **DART's last five minutes.** JPL's path changes direction by 1.3° for the last 48 seconds. LICIACube's path shows that the direction before that was right, so the app flies it straight on to the published place and second of the impact.
2. **Giotto.** ESA's tracking is public only for twelve days at Halley's Comet and one moment at the second comet. Between them the path is worked out, and dashed. The days of two of its burns are guesses.
3. **Comet Grigg-Skjellerup is passed at 200 km.** ESA's pages have 100 to 200 km, and its file 15 km.
4. **Hera arrives on November 4, 2026.** ESA only says early November.
5. **The solar apex is that of Schönrich and others (2010)**, 18 km/s against the stars near the Sun. Older books have a point up to 20° away.
6. **The camera comes nearer at four tiny worlds** (Dinkinesh, Didymos, Dimorphos and Comet Grigg-Skjellerup), which are passed at hundreds of km and would be only a dot.
7. **Worlds without a measured shape are balls of rock,** the comet as well. It was bright blue, as the dots of comets are.
8. **Giotto's dashes lie over each other** where it flew the same orbit five times. Before that they filled each other's gaps, and the path looked tracked.
9. **The orbits of the worlds that craft visit close.** The planets change them, so after a turn the two ends did not meet, by up to a fifth of the distance for a Trojan. They are brought together on the far side; near the world the line is its
   real path. Apophis stays open after 2029, as Earth then gives it another orbit.
10. **Deimos has JPL's place on the days when Hera passes it.** With it Hera passes at 296 km, as ESA had foreseen; with the app's own orbit of Deimos it was 242 km. The facts name Deimos only within 7,000 km, where Phobos, which has no such track, cannot be nearer.
11. Queta, the moon of Eurybates, and the small moon of Polymele are not drawn; the messages say so.
12. The message of Europa Clipper says "by the plan" for everything from 2030 on. The plan at Jupiter is that of before the launch.
13. **Lucy's whole path is framed by how far out it goes.** It passes only Earth among the planets, and its view was as narrow as Earth's orbit until it had flown out.
14. Deimos, 12 km across, is only a dot with its name when Hera passes it at 300 km: the camera stays 2,000 km behind a craft at moons.
15. **The speed test allows one thousandth of a second more than Voyager 2's picture takes.** At under 2 ms a picture the ratio alone jumped from run to run.

## Before each release
The five craft that still fly get new paths: run `fetch` of their tools, which stop if JPL has a newer one (`tools/missions/README.md`).

## Tests
The full run took 28 minutes: 4,563 of 4,564 passed, the speed and memory tests among them. The one that failed showed that the orbit line of Deimos did not close during Hera's pass, as Mars had no pull listed for it. After that was mended, the
core tests (2,985) and the 60 window tests of Hera and the Mars missions passed; the other window tests were not run again.

An earlier run had found that Hera's pass of Deimos was given as 400 km. It is 296 km: JPL had been asked once a minute, and Hera flies 530 km in that time.

## Not checked
- The seven missions were looked at in single pictures on Windows, not while playing, and not on a Mac.
- Search was tested, but not tried by hand.
- The days of two of Giotto's burns: no published date was found.
