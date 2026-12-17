# Missions stage 3A results: the Mars landers

**Date:** 2026-12-16. **Branch:** `missions-mars`, merged and pushed to GitHub on 2026-12-16.

## What's new

- **Eight Mars missions** on the Missions tab, from launch to the ground: Mars Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight,
  China's Tianwen-1 with its Zhurong rover, and Perseverance.
- **You watch each landing from the side.** The craft comes in, curves down and touches the ground at a pin marked "Landing place".
  The camera comes closer as the craft does.
- **The marker then stays at the landing place** while Mars turns. The clock runs through one Mars day and night and stops, with a message.
- On the way down the panel shows the height, the distance left and the speed over the ground. After the landing it shows the local time on Mars there.
- You can type a place or a word in "Find a mission": *Gale*, *rover*, *China*.
- Everything is on the screen. Nothing uses sound.

## Try it

1. Open the **Missions** tab and press **Curiosity**. Let it run: launch to landing takes about a minute and a half.
2. Watch the landing, then the day and night on Mars. The clock stops after one Mars day.
3. Press **Phoenix**, then **Next event** until **Landing**. It has the best view: ice near the north pole.
4. Press **Tianwen-1**. The line changes from solid to dashed. Step through its events with **Next event**.
5. During a landing, turn the wheel to come closer. Press **Ride along** to get the camera back.
6. At a landing, press **◀◀** to run time backwards. The craft goes back up the way it came.
7. Press **Whole path** to see the flight from Earth to Mars.
8. Press **Voyager 1**. It should work exactly as before. Then press **Leave mission**.

## What you will notice

1. **The ground is soft close up.** Mars's map has about 5 km to a dot, and the camera comes to 500 km.
2. **Pathfinder landed before dawn,** so the ground is nearly black. The path and the pin are clear.
3. **After Zhurong's landing the view rolls by 86 degrees** to put north at the top, over about 6 seconds. The others roll 41 degrees or less, Curiosity 3.
4. **With Tianwen-1 in orbit there is no marker** from February 10 to May 14, 2021. No tracked orbit is in the app, and it doesn't invent one.
5. **In the smallest window** (1000 pixels wide) the bar at the top still cuts off Play and the Speed box. The space bar plays and pauses.
6. **Pathfinder's speed in its first days is much too low,** because Earth's pull is left out of the calculated start. The panel says so.

## What is solid, and what is dashed

| Mission | Solid | Dashed |
|---|---|---|
| Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance | All of it. The descents come from the craft's own sensors | Nothing |
| Pathfinder | February 1997 to 9 km above the ground | The first two months, 49 seconds before the descent, and the last two minutes |
| Tianwen-1 | July to November 5, 2020 (tracked by volunteers) | From then on |

**Better than the plan:**
- **Pathfinder's descent** is now mostly the real one. NASA has published what the probe measured on the way down.
- **Zhurong's descent** has its real shape. China's engineers published the height and speed in open papers. It flies almost level for a minute and a half and then
  comes down steeply. The line stays dashed, because nobody has published the positions themselves.

## Measured

| | Result | Limit |
|---|---|---|
| Paths against their sources | within 1 km near planets and 10 km in cruise, on the dates checked | 100 km; 10,000 km |
| Landing places against the published ones | the marker is on them | 1 km |
| Pathfinder's calculated start: the same method on six other missions | off by 0.02% to 0.08% of the path | 0.3% |
| Local time on Mars for Curiosity, Perseverance and the Ingenuity helicopter | 15:03, 15:53 and 12:33, as NASA has | |
| Voyager 1 and 2 | their data is unchanged to the last bit; 40 saved positions and 6 saved views are the same | |
| Mission data | 0.07 MB for all eight | 1 MB |

**Speed.** The middle of three runs each, in milliseconds per picture. Your screen takes a picture every 13.3.

| Perseverance | With the mission | Same date, without it |
|---|---|---|
| Entering the atmosphere | 8.0 | 6.1 |
| On the ground | 6.9 | 7.0 |
| Whole path | 4.5 | 3.7 |

A mission costs up to about 2 ms per picture. That is more than the plan's 10%, except on the ground, but the pictures are still ready well before your screen
needs them. Single runs differ by 1 to 2 ms, so read the rows with care. On a slower computer it could show.

## Choices to check

Tell me if you want any of these another way. The first seven are in the plan you approved.

1. Four groups, Mars first.
2. Tianwen-1's last three months to Mars are dashed, as they are a forecast.
3. Its arrival uses a position that the probe itself radioed home.
4. The last part of each descent is lifted by 2 to 5 km, because the app's Mars is smooth and the real ground there is lower.
5. After a landing the clock runs one Mars day and stops.
6. The rovers' drives are not drawn.
7. The other paths start when NASA's files do, half an hour to an hour and a half after launch.

These came up while building:

8. **The camera comes closer during a landing,** to 500 km. The plan had a fixed 1,500 km, and the last minutes were too small to see.
9. **The last part of the path is drawn over the turning ground,** so that it ends at the landing place. A note in the view says so. Seen from the stars it would
   end about 100 km to the side, because Mars turns during the seven minutes.
10. **Tianwen-1's arrival in orbit is not slowed down for.** The marker disappears there, and slowing would make the flight half a minute longer.
11. **Curiosity climbs 1.3 km for a moment on the way down.** It really did climb, by 0.5 km. Lifting its path (choice 4) adds the rest.
12. **The list has Mars first,** then the outer planets.
13. **With "Body size" above 1,** the note no longer says that the spacecraft can look inside a planet when no spacecraft is shown. That is the only Voyager text that changed.
14. **You can't drag the view below the ground at a landing.** It stops about 50 km up. Before that, a short drag made Mars disappear.
15. **Pathfinder's calculated start leaves out Earth's pull.** The path is within the limit, but its speed in the first days is much too low. The panel says so.
16. **The camera looks north at a landing** where it can, so that the view hardly rolls afterward.
17. **Phoenix's touchdown is 23:38:24 UTC,** from NASA's descent file and the time its signal arrived. NASA's own page has 23:38:38.
18. **An old fault is fixed here too:** after looking straight down with the cube in the corner, going to a planet and dragging, the whole view went blank.

## Sources that disagree

Seven new entries are in `docs/research/scientific-inconsistencies.md` (16 to 22). The most interesting: JPL's public copy of Perseverance's landing
is 15 km from where the rover landed, while NASA's archive has it right.

## Not checked

- **A real mouse and keyboard,** and how a landing feels while it moves. Clicks, drags, the wheel and keys were tested with made-up input, and the pictures were looked at one by one.
- **A whole mission on a real screen.** Each one was run from beginning to end and back off the screen, but nobody has watched one.
- Speed on another computer, or in a larger window.
- Touch screens and screen readers.
- The positions of Zhurong's descent against a published path, because there is none.
- The installer.

## Pictures

`C:\repos\SolarSystem3D\private\snapshots\mars\` (the app drew them itself; the newest are in `final`).
