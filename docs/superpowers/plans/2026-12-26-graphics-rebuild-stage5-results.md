# Graphics rebuild, stage 5: results

Plan: `2026-12-26-graphics-rebuild-stage5.md`. Branch `graphics-rebuild`. Part 1: the owner tried it ("It works", 2026-12-27) and it was pushed that day; not merged into main.

# Part 1: Deep space (2026-12-26)

## What is there now

Thirteen missions run on the new app: Pioneer 10 and 11, Voyager 1 and 2, New Horizons, Juno, Mariner 2 and 4, Magellan, MESSENGER, Akatsuki, BepiColombo and Dawn.

- **The Missions tab** beside Explore, with its search. The missions of parts 2 and 3 are listed too, gray, and say "Comes in part 2" or "Comes in part 3".
- **Riding along and the whole path**, the time lapse in long orbits, the closing in on a flyby, the slow-down at events: all as in 1.8.1. The code that moves the camera and finds the lines is now shared by both apps.
- **The path**: thick where the craft has been, thin where it goes, dashed where many years pass, and hidden by the worlds before it.
- **The bar of events, the messages, the facts of the craft, all ten notes, the close-up of a moon.** With the clock bar they fit into windows down to 640 x 400; there the bar has only its marks and buttons.
- **Keys**: Ctrl+Left and Ctrl+Right (Command on a Mac) for the events, Escape closes the message.
- **Pictures from the command line** with `--mission`, `--craft` and `--whole-path`, and missions in the file of the last steps.
- SS-017 is mended in both apps: an arrow key now stops a long flight of the camera.

## Checked against 1.8.1

- **174 views**: every event of the 13 missions, riding along and with the whole path. The place of the camera, the way it looks, what is in the middle and four of the notes were written down with the code of 1.8.1,
  and both apps now show the same, to one part in a million.
- The old app's own tests of missions run on the new app too, from the same files.
- **Four pairs of pictures**, looked at: Voyager 2 at Neptune, Juno at Jupiter, Dawn at Ceres, BepiColombo's whole path. They agree, but the new app's picture is wider when its panels are closed. They showed three
  faults of the new app that no test had found, all mended:
  - the arrows on "Previous event" and "Next event" were not to be seen;
  - the year stood a line too low under a name that just fitted;
  - the note "Parts of Ceres are missing from the map" was left out. The black strips are thin, and the small copy of the map, in which the app looked for them, had lost most of them. It now looks in the full map.

## Played through

Every mission from its launch to its end on Auto, in the released build with nothing else running: 117 minutes on the clock on the wall, 210,000 pictures. Every event was reached, without an error, and the craft was marked whenever
nothing was before it, but for a second or two in some flights of the camera to another view (Magellan has five of them, by the same code as in 1.8.1).

- The app's own work for a picture: in every mission half of them within 0.3 to 0.9 ms, 95 of 100 within 0.5 to 5.1 ms. The limits were 13 ms for 95 of 100, and 100 ms for the slowest.
- The slowest single picture took 45 ms (MESSENGER, August 2008). That is without the graphics card's own work.

## Tests and review

- All tests of both apps: 3,627, of which 3,626 passed, in 26 minutes. The one that failed had found that the tabs "Explore" and "Missions" had no names for screen readers. That is mended.
- After the two corrections named here, all tests of the new app again: 663 of 663 passed, in 10 minutes. The corrections are in the new app only.
- A fresh reviewer read all of part 1 and found one important fault: "Download latest from NASA/JPL" during a ride put the Sun in the middle in place of the craft. It is mended, with a test. New tests also have each
  gesture (drag, slide, two fingers, arrow key, cube) take the camera from a mission.

Small things that the review found and that are left as they are for now:

- "Back to Voyager 1" is only in the Facts panel, and that panel is closed in a window narrower than 1000.
- With Body size above 1 the camera can be inside a planet for some seconds near a flyby, or until the next event if one has turned the picture oneself.
- The file of the last steps does not say when another craft of the same mission is followed.
- In a very low window the path gets at most half of the height under a message, not the 0.6 that a line of the code asks for.
- Tests: the whole path is not checked against the cube and the corner buttons, and none loses the graphics card with a mission on.

## Found by the owner

- **Pluto's small moons on dented orbits** (2026-12-27, SS-060, New Horizons). Version 1.8.1 has the same. The line went through the places of a moon within half a turn before and after the date: JPL's for some days, then the
  app's own, which do not meet; and JPL's are counted from Pluto, which itself swings 2,100 km about its common center with Charon. Now the line is the orbit that the moon is on at that date, from JPL's place and speed. For
  the four small moons it is a circle about the common center of Pluto and Charon.
- All 26 moons that JPL has near a flyby were checked: their lines are closed and within 0.3% of JPL's places (Hyperion 0.5%, Pluto's small moons 2%). Before, the gap was up to 19% of the distance (Hyperion).
- The same gap was in the lines of 317 of the 460 moons on any day, mostly far ones whose orbits turn within a few dozen years. Those lines are closed too.
- The second purple line near Pluto is right: it is Sedna's orbit, 940 AU away, behind Pluto by chance.
- All tests of both apps after this: 3,661 of 3,661 passed, in 24 minutes.
- Left: the Moon's own line does not quite close on its far side (1.6% of the distance, SS-062), and outside the flyby the four small moons go round Pluto and not the common center (SS-061).

- **Juno still said "Earth, October 9, 2013" just before Jupiter in July 2016** (2026-12-27, SS-063). Version 1.8.1 does the same when a mission is played from its launch: its messages fit the date only on a date set by hand, after a
  craft button and in reverse. Now, also forward, the message of an event gives way to "Next: Arrival at Jupiter" once there was time to read it and the event is no longer near. All 53 missions were played through for it.

## Not checked

- **The Mac.** Only Windows was tried here.
- What Narrator and VoiceOver say, touch, and 150 to 200% scaling with the new panels.
- Only four of the ten notes (path, orbits, depth, body size) are in the comparison of the 174 views. The others have tests of their own.
