# Missions stage 2 results: the Missions tab and the Voyagers

**Date:** 2026-12-15. **Branch (local only, nothing pushed):** `voyager-missions`.

## What's new

- A **Missions** tab with Voyager 1 and Voyager 2. Choosing one takes you to its launch and runs the clock.
- **Ride along** keeps the spacecraft in the middle, with the planet it is passing behind it. **Whole path** shows the path from the Sun.
- A bar under the view with the events, a message for each one, and an automatic speed that slows down for them.
- The path is **solid where it was fitted to radio tracking** and dashed where it was not. The panel on the right says which, and how good it is.
- **Leave mission** brings back the date, speed, selection and view from before.
- Everything is on the screen. Nothing uses sound.

## Try it

1. Open the **Missions** tab and press **Voyager 1**. Watch Earth fall away, then let it run to Jupiter (about a minute).
2. Press **Next event** until you get to **Saturn**. Turn the view with the mouse. Press **Ride along** to get the camera back.
3. Press **Whole path**, then **Now**.
4. Press **Voyager 2**, then **Neptune** on the bar.
5. Use the keyboard: Ctrl+Right, Ctrl+Left, Esc to close a message, Space to pause.
6. Type a date before 1977. The message says why the spacecraft is not shown.
7. Press **Leave mission**. Everything should be as it was.

## Faults you will notice

Most of what the first check found is fixed. These are left.

1. **Black areas on Uranus and Neptune.** The Hubble maps have no picture there, and Voyager 2 flew over exactly those areas. You chose to keep
   such areas black. A note in the view now says that they are not shadow. It also shows when the black part is on the far side.
2. **A wide dark band** sometimes crosses the view between the planets. It is a line of the grid that is drawn too thick.
3. **In the smallest window** the spacecraft's name covers Triton, and the message covers most of Io.
4. **Hyperion's orbit line has a hook,** and Titan's does not quite close, near the dates of the Saturn flybys. The moons themselves are in the right place then.
5. **"Moons in view"** at the bottom also counts moons just outside the view when their planet is in it. It did so before.

## Measured

| | Result | Limit |
|---|---|---|
| Voyager positions against NASA's files | within 1 km near planets, 8 km in cruise, on the dates checked; 280 km on the one day where two tracked files meet | 100 km; 10,000 km |
| Eleven flyby distances against published ones | within 0.15% | 1% |
| Pictures a second, clock running: Ride along at Jupiter | 69, and 70 without a mission (1% fewer) | 10% fewer |
| The same between planets | 69, and 73 without (6% fewer) | 10% fewer |
| The same, whole path, in 2026 | 71, and 73 without (3% fewer) | 10% fewer |
| The same, whole path, where it grows fastest | 66, and 73 without (10.3% fewer) | 10% fewer |
| Mission data | 0.6 MB | 1 MB |
| Size of the app, compressed | 0.6 MB more | |

- The last one is a hair over the limit. The view really moves all the time there, so every line must be drawn again.
- On the way from Jupiter to Io, neither is in view for 1.5 seconds while the camera turns. From Titan to Saturn it is 2.2 seconds, and from Neptune to Triton 2.6.
- The positions come from the tests and the tool. The speeds are averages of three runs each, on this computer.

## Choices to check

Tell me if you want any of these another way.

1. **Joining the path pieces.** NASA's pieces don't quite meet, so each approximate piece is eased into the tracked one beside it.
2. **Moons by date.** The 19 large moons use JPL's exact positions during the flybys, also when no mission is on.
3. **The camera keeps the planet in view** until you turn the view yourself.
4. **The path starts about an hour after launch,** where NASA's data start. The message gives the real launch time.
5. **Both missions end on January 1, 2050.** The clock stops there with a message.
6. Going to an event always returns to Ride along, also from Whole path.
7. The clock waits up to 1.5 seconds at an event until the camera gets there.
8. The bar is under the view, not over it, so the view is a little shorter during a mission.
9. The panel shows the nearest planet and the nearest main moon side by side.
10. The mouse wheel can now zoom out to 2,000 AU everywhere, not only during a mission. It was 500.
11. **The first view of a launch** is from the side, so that half of Earth is in sunlight. The spacecraft is beside Earth's dark edge.
12. **Between the planets the Sun is behind the spacecraft.** The camera turns there by itself when a planet falls away, unless you have turned the view.
13. **After you set a date,** Ride along aims the view again, even if you had turned it. The clock does not wait for the camera then.
14. **After you set a date,** the message is about the latest event by that date. If no event lies between the two dates, a message you closed stays closed.
15. **A moon that looks large** is drawn round and has its name, also in Explore. There are still no maps or colors of these moons.

## Not checked

- **A real mouse and keyboard.** Clicks, drags, the wheel and keys were tested with made-up input inside the app, not by hand.
- **How it feels:** whether the camera moves calmly, and whether the automatic speed is right.
- Pop-up notes under the mouse pointer, open lists, and the calendar: they would have shown on your screen.
- Panning with the right button, a touch screen, and screen readers.
- The whole mission from beginning to end in one go. Voyager 1 was watched for 80 seconds from launch and 50 seconds from Saturn,
  in pictures 10 seconds apart.
- The installer.

## Found along the way

- **SS-008 is fixed:** Tethys and a few other moons circled at the wrong speed.
- **SS-009 and SS-010 are open:** some small outer moons are in the wrong place. None of them is one that the Voyagers visited.
- **Tests could take over your keyboard for a few seconds.** The app's tests, and one of my check runs, did that a few times on
  December 15. They can't any more, and a test now watches for it.
