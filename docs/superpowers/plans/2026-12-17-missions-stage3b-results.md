# Missions stage 3B results: Cassini and Huygens

**Date:** 2026-12-17. **Branch:** `missions-cassini`, on this computer only. Nothing is pushed. You tried it on 2026-12-17: "Looks good."

## What's new

- **Cassini–Huygens** on the Missions tab, under "Outer planets" after the two Voyagers. It runs from the launch on October 15, 1997, to Cassini's
  last signal from inside Saturn's atmosphere at 10:32 UTC on September 15, 2017.
- **Two craft in one mission.** At the top of the panel are two buttons, **Cassini** and **Huygens**. The one you follow has a ✓ and a border.
  Until December 25, 2004, Huygens rides on Cassini, so its button is greyed and says so beside it: "Huygens rides on Cassini until December 25, 2004."
- **The view follows the craft each event belongs to.** The timeline says whose event it is: "Huygens: Landing", "Cassini: Enceladus".
  When the clock comes near an event of the other craft, the view moves over to it before the closest pass.
- **Huygens' landing on Titan,** seen from the side, as on Mars: the entry 1,250 km up at 6 km/s, the parachute, two and a half hours down, and the
  touchdown between Adiri and Shangri-La at 11:38 UTC on January 14, 2005. The marker then stays on Titan's ground while Titan turns.
  The clock runs one Titan day (16 Earth days) and stops, with a message.
- **Cassini's 13 years at Saturn.** On Ride along you see the orbit it is on and the one before. **Whole path** shows all 294 orbits around Saturn at once.
- **On Titan the panel shows** "Landed on Titan, a moon of Saturn", the place to three decimals as published (10.573° S, 167.665° E), and the local time
  by the Sun ("a Titan day is 16 Earth days").
- Everything is on the screen. Nothing uses sound.

## Try it

1. Open the **Missions** tab and press **Cassini–Huygens**. Let it run. Launch to Saturn takes about 6 minutes; Venus, Earth and Jupiter go by on the way.
2. At **Separation** (Next event) the view goes to Huygens. Watch it coast to Titan and come down. From the separation to the touchdown takes about 2½ minutes.
3. Turn on **Feature names** at the landing: Titan's haze gives way to its infrared map, and the marker sits between the names Adiri and Shangri-La.
4. After the stop, press **Play** (space bar). The view goes to Cassini in time for **Enceladus**, where the geysers were found.
5. Press **Whole path** while at Saturn to see all the orbits. Press **Ride along** to come back.
6. Type the date **3/15/2012**. Cassini and Saturn are there at once.
7. Press **Cassini** and **Huygens** to switch between them. The speed changes smoothly.
8. Near the separation, press **◀◀**: Huygens goes back into Cassini and the view goes with it.
9. Press **Next event** to **The end**, then **Leave mission**. Try **Voyager 2** and **Perseverance**: they should work exactly as before.

## What you will notice

1. **From Saturn arrival to Cassini's end takes about 27 minutes on Auto,** not the 17 I told you. I counted only the top speed (5 days a second) and
   forgot the 14 events that slow the clock on the way. I left the speeds as they are.
2. **Titan's day goes by in about 25 seconds** on the ground. The speed bar says "15.5 hours a second".
3. **Following Cassini just after the landing,** Huygens' thin descent line is drawn where it really flew in space, so its end is not at the marker on the
   turning ground. All flyby lines are drawn that way. It shows only in the orbit or two around the landing.
4. **During the descent, Cassini's thin path turns with Titan's ground,** like Huygens' own line. Before I fixed it, it swept across the view.
5. **The "Landing place" label sits partly under the note at the bottom left** at the entry. It is still readable.
6. **A short pause, up to about half a second, soon after the mission starts.** The app then prepares Cassini's 13 years at Saturn once, as seen
   from the Sun, so the flight between the planets runs smoothly.

**Fixed after your first try (2026-12-17):** during the flight between the planets every frame took about 300 ms in the test build, because
Cassini's whole path, with its 294 orbits around Saturn, was drawn again at every frame. Now that part is made once: a frame takes 6 to 11 ms
(Voyager 2: 6), and the line is the same to within a third of a pixel. Your first try closed by itself because the app had been started from
Claude's terminal and Claude restarted at 5:04 PM; it was not a crash.

## What is solid, and what is dashed

Both craft are **solid**: their paths are fitted to tracking.

- **Cassini:** NASA/JPL's path files (NAIF archive) to Saturn, then JPL Horizons, to the last signal.
- **Huygens:** the coast is fitted to Cassini's radio tracking and optical navigation pictures of the probe. The descent is the Huygens team's 2007
  reconstruction from the probe's own sensors. Its heights do not quite match the probe's radar altimeter; the panel says so.

## Measured

| | Result | Limit |
|---|---|---|
| Paths against their sources | within 100 km near planets and moons, 10,000 km in cruise; Huygens' descent within 0.1 km of every row | the same |
| Huygens' landing marker | within 1 km of 10.573° S, 167.665° E at touchdown, a day later and ten years later (0.78 km at touchdown) | 1 km |
| Closest approaches against NASA's published ones | Venus 0.08% and 0.07%, Earth 0.36%, Jupiter 0.24%, Titan Ta 0.03%, Enceladus E21 0.48% | 1% |
| Voyager 1 and 2 and the eight Mars missions | 400 saved positions, states, speeds and texts, and 44 saved camera views, the same as before | |
| Fastest speed in orbit on Auto | 5 days a second | 5 days a second |
| A Titan day on the ground on Auto | 24.7 seconds | at least 24 |
| Mission data | 1.5 MB | 3 MB |
| Tests | 938 core and 342 app tests pass | |

**Three published heights don't match the tracked path:** the arrival at Saturn (2.8%), the first Grand Finale dive (1.7%) and Enceladus E2
(5.3%). The panel uses the path's own value. All three are in `docs/research/scientific-inconsistencies.md`.

**Speed** (the app's own work per picture, milliseconds; your screen takes a picture every 13.3):

| | With the mission | Same date, without it | Limit 10% |
|---|---|---|---|
| Huygens entering the atmosphere | 9.3 | 12.6 | holds |
| Whole path at Saturn, 2012 | 10.9 | 18.1 | holds |
| Riding along with Cassini, 2012 | 13.6 | 12.2: +11% over three runs; −4% leaving out the first, cold run | about at the limit |

**In the flight between the planets the 10% limit is not met.** In the test build a frame takes 5.9 ms in 1998, 10.7 in 2002 and 6.2 in
May 2004, against 2.8 to 4.2 for the same view with the mission's lines hidden. That is 1.8 to 2.5 times as much. Voyager 2 is over the limit too. The
pictures are still ready before a screen needs them (every 13.3 ms), but drawing in the real window was not timed.

The "without" views in the table use another camera, so these are rough. Measured the fair way (the same view with the mission's lines shown and hidden), riding along in
2012 costs between −4% and +10%. Before the fix it cost +30%, because Cassini's two orbits were drawn again at every picture.

## Choices to check

Tell me if you want any of these another way. The first group is from the plan you approved.

1. Group B is split: Cassini–Huygens now, then the Pioneers, Galileo with its probe, New Horizons and Juno.
2. Cassini ends at its last signal (10:32 UTC), not where JPL's path file ends.
3. Huygens' descent is the Huygens team's reconstruction, not JPL's prediction, which lands 14 minutes early.
4. After the landing the clock runs one Titan day (16 Earth days) and stops.
5. On Ride along, the orbit Cassini is on and the one before are drawn; Whole path draws all of them.

These came up while building:

6. **Arrival to the end takes about 27 minutes** (see "What you will notice").
7. **A "long stay" in orbit is over 365 days,** not the plan's 60. With 60 the Voyagers would have slowed down at Saturn, Uranus and Neptune, and they must
   stay exactly as before.
8. **Huygens' start is moved 7 km onto Cassini at the separation,** fading out over 10 days, so the probe doesn't jump out of the spacecraft. The two
   sources (Cassini's file and Huygens' file) disagree by that much.
9. **The landing place is "Between Adiri and Shangri-La"** (NASA's words), not the plan's "Adiri region".
10. **The landing message says Titan's map is infrared,** not "radar" as my plan said. The map in the app is the infrared mosaic.
11. **The camera at touchdown is 500 km from Huygens,** about 255 km above the ground, as on Mars.
12. **The view moves to the other craft as the clock enters its event's slow time,** about 15 seconds before the closest pass. If you set a date or press a
    craft button already inside that time, the switch comes at the event itself, and the camera can arrive just after the closest pass.
13. **Switching craft by button changes the speed smoothly over a second.** Going from Cassini after its end to Huygens on the ground slows down at once,
    so Titan's day doesn't flicker.
14. **Cassini's launch message says the path starts 43 minutes later;** the text before the launch says 09:27 UTC, 44 minutes, because it counts the first
    whole minute, as for the Voyagers.
15. **With Body size above 1,** a marker inside an enlarged planet or moon is now hidden, for every mission, Voyagers and Mars included. At Body size 1 nothing
    changed.
16. After Cassini's end the panel shows only its end note.
17. Two new snapshot options for checking: `--craft huygens` and `--body-size`.

## Sources that disagree

Fifteen new entries are in `docs/research/scientific-inconsistencies.md` (23 to 37): the three heights above and twelve places where NASA, ESA, JPL and the
papers give different figures (the launch time, Titan's first flyby, Huygens' entry height and touchdown, the landing place, and others). The most
interesting: the Huygens team's descent heights and the probe's own radar altimeter differ, and nobody has fully explained why.

My own research notes had one error: the entry table ends at 09:28:04.999, not 09:28:15.815. It is corrected.

## Not checked

- **A real mouse and keyboard on a real screen.** Clicks, drags, the wheel and keys were tested with made-up input in a hidden window, and the pictures were
  looked at one by one. You have since run it yourself.
- **Speed in the real window with drawing,** on another computer, or in a larger window. The measurements time the app's own work only.
- **Whether riding along stays under 10%** on every run: the three-run average was +11%, because of the first, cold run.
- **Huygens' local time at touchdown** (09:46 by the Sun) against a published value. I found none.
- Following Cassini on Titan days after the landing was not pictured.
- A screen wider than 2,040 pixels (the timeline's wide layout).
- Touch screens and screen readers. The spoken names are set and tested, but no screen reader was run.
- The installer.

**Extra downloads:** building Cassini's path fetched about 200 MB of JPL text, kept in a cache folder that git ignores. It is not in the app.

## Pictures

`C:\repos\SolarSystem3D\private\snapshots\cassini\` (the app drew them itself).
