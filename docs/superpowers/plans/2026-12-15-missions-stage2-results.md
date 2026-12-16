# Missions stage 2 results: the Missions tab and the Voyagers

**Date:** 2026-12-15. **Branch (local only, nothing pushed):** `voyager-missions`.

## What's new

- A **Missions** tab with Voyager 1 and Voyager 2. Choosing one takes you to its launch and runs the clock.
- **Ride along** keeps the spacecraft in the middle, with the planet it is passing behind it. **Whole path** shows the path from the Sun.
- A bar under the view with the events, a message for each one, and an automatic speed that slows down for them.
- The path is **solid where it was fitted to radio tracking** and dashed where it was not. The panel on the right says which, and how good it is.
  One exception: at Jupiter it is solid, but JPL's files don't say how they were made (see choice 18).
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

1. **Black areas on Saturn.** The Hubble map has no picture of the far north and of a band behind the rings. A note in the view says so when they are
   a clear part of what you see (5% or more). Real shadow is black too, and the note does not say which is which.
   **Uranus and Neptune have no black areas any more** (December 16). Uranus's south now comes from Hubble's 2015 map and, around the pole, from Voyager 2's
   own photos of January 1986. Neptune's far north is a plain blue, because there is no good picture of it, and a note in the view says so.
2. **Very close to a planet, a few thin lines look broken or too thick.** While the view moves, you can see it at Jupiter, in an orbit line at the lower right,
   and at Saturn, Uranus and Neptune. Distances get rounded when something very near and something very far are in one view. It happened before too,
   but it is now more common while the view moves. A tenth of a second after the view stops, the lines are drawn again and most are whole.
   The spacecraft's own path does not break: a solid line always looks solid. That was measured at eight flybys, with the view moving.
3. **In the smallest window** (1000 pixels wide) the spacecraft's name covers Triton, and the message covers most of Io and, at launch, the top of Earth.
   The bar at the top is cut off before Play, the steps forward and the Speed box, so you can't choose Auto with the mouse there. Space still plays and
   pauses. The bar was cut off before this stage too.
4. **Hyperion's orbit line has a hook,** and Titan's does not quite close, near the dates of the Saturn flybys. The moons themselves are in the right place then.
5. **"Moons in view"** at the bottom counts too many. It can count all moons of a planet, also those outside the view. When you pass Io it says 108,
   but you see only Io. It counted this way before.
6. **With "Body size" above 1 the spacecraft can be inside a planet,** and its path goes in at one side and comes out at the other. The slider still works during a
   mission, and a note in the view now says how much too large the planets are.

## Measured

| | Result | Limit |
|---|---|---|
| Voyager positions against NASA's files | within 1 km near planets, 8 km in cruise, on the dates checked; up to 280 km in October 1989, where two tracked files meet | 100 km; 10,000 km |
| Eleven flyby distances against published ones | within 0.15% | 1% |
| Mission data | 0.6 MB | 1 MB |
| Size of the app, compressed | 0.6 MB more | |

**Speed, with the clock running.** The limit is 10% fewer pictures a second than without a mission.

| | Pictures a second | Without a mission | Fewer | Processor time per picture, with and without |
|---|---|---|---|---|
| Whole path, Voyager 1, October 1981 (near its fastest growth) | 70.3 | 73.2 | 4.0% | 10.5 and 7.9 ms |
| Whole path, Voyager 2, March 1985 (near its fastest growth) | 71.6 | 73.2 | 2.2% | 9.0 and 7.3 ms |
| Whole path, Voyager 2, August 1992 | 69.3 | 70.7 | 2.0% | 10.0 and 8.8 ms |
| Whole path, Voyager 1, December 2032 | 72.6 | 72.7 | 0.2% | 7.7 and 8.3 ms |
| Ride along, Voyager 1, launch | 74.1 | 74.6 | 0.7% | 8.3 and 8.8 ms |
| Ride along, Voyager 1, June 1982 | 72.6 | 73.6 | 1.3% | 8.2 and 8.1 ms |
| Ride along, Voyager 2, August 1992 | 70.8 | 72.5 | 2.4% | 9.6 and 7.7 ms |
| Ride along, Voyager 1, Jupiter | 74.3 | 74.7 | 0.6% | 7.2 and 6.2 ms |
| Ride along, Voyager 1, Saturn | 70.5 | 74.5 | 5.4% | 11.3 and 7.5 ms |
| Ride along, Voyager 2, Saturn (the largest drop) | 69.6 | 73.7 | 5.5% | 11.6 and 8.7 ms |
| Ride along, Voyager 2, Uranus | 71.2 | 72.9 | 2.3% | 10.3 and 8.3 ms |
| Ride along, Voyager 2, Neptune | 70.7 | 74.1 | 4.5% | 9.5 and 6.7 ms |

- **Your screen shows at most 75 pictures a second, and that hides part of the cost.** The processor time shows it better: near Saturn, Uranus and
  Neptune a mission takes about 25 to 60% more of it. On a slower computer the pictures could drop by more than 10%.
- The whole path grows fastest in late August 1981 for Voyager 1, about a fifth faster than in October, and in late February 1985 for Voyager 2.
  Those very days were not measured.
- The numbers change by a few percent from run to run. Each is the average of four runs on this computer, with no other work of mine running.
- Voyager 2 at Saturn and Uranus were measured with the finished app, the other rows before the last two small changes to the drawing.
- On the way from Jupiter to Io, neither is in view for 1.5 seconds while the camera turns. From Titan to Saturn it is 2.2 seconds, and from Neptune to Triton 2.6.
- The positions come from the tests and the tool.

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
14. **After you set a date,** the message is about the latest event by that date, also when you come back from after the end of the path.
    If no event lies between the two dates, a message you closed stays closed.
15. **A moon that looks large** is drawn round and has its name, also in Explore. There are still no maps or colors of these moons.
16. **All lines and dots are now drawn in a quicker way,** also in Explore. They look the same when the view is still. While it moves slowly, they can be
    up to a twentieth too thick or too thin, which is less than a pixel, and a few more thin lines look broken (fault 2).
17. **Three hidden shortcuts of the 3D view are off:** Ctrl+Shift+E, Ctrl+Shift+O, and a double click of the middle mouse button. They were never in the app's help,
    and they could leave the view in a wrong place.
18. **Jupiter's two flybys are drawn solid, "Tracked",** although JPL's files don't say how they were made. Their author describes fitting such paths to radio
    tracking, but doesn't name these files. The distances to Jupiter, Io and Ganymede match the published ones within 3 km. I can make these two parts dashed
    if you prefer.

## Not checked

- **A real mouse and keyboard.** Clicks, drags, the wheel and keys were tested with made-up input inside the app, not by hand.
- **How it feels:** whether the camera moves calmly, and whether the automatic speed is right.
- **Speed** in a larger window, on another computer, and while you turn or zoom the view yourself. After the last changes to the drawing it was measured
  again only for Voyager 2 at Saturn and Uranus.
- The app with a large asteroid catalog (50,000 to 200,000). Only the drawing of the dots was tried, without the app.
- Pop-up notes under the mouse pointer, open lists, and the calendar: they would have shown on your screen.
- Panning with the right button, a touch screen, and screen readers. On a touch screen, a tap with two fingers should still fit everything into the
  view, which can leave it in a wrong place.
- The whole mission from beginning to end in one go. Voyager 1 was watched for 80 seconds from launch and 50 seconds from Saturn,
  in pictures 10 seconds apart.
- The installer.

## Found along the way

- **SS-008 is fixed:** Tethys and a few other moons circled at the wrong speed.
- **SS-009 and SS-010 are open:** some small outer moons are in the wrong place. None of them is one that the Voyagers visited.
- **Tests could take over your keyboard for a few seconds.** The app's tests, and one of my check runs, did that a few times on
  December 15. They can't any more, and a test now watches for it.
