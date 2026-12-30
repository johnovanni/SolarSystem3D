# Graphics rebuild, stage 5: results

Plan: `2026-12-26-graphics-rebuild-stage5.md`. Branch `graphics-rebuild`. Part 1: the owner tried it ("It works", 2026-12-27) and it was pushed that day; not merged into main.
Part 2: built 2026-12-27; the owner tried it ("It works") and it was pushed that day; not merged into main.
Part 3: built 2026-12-27 in local commits; waits for the owner's try.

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

# Part 2: Landings and small worlds (2026-12-27)

## What is there now

Twenty-three more missions run on the new app, 36 of the 53: Cassini and Huygens, Viking 1 and 2, Mars Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance and Tianwen-1, Venera 7, 9, 10, 13 and 14, Galileo and
its probe, NEAR, Rosetta and Philae, Hayabusa2 and MASCOT, OSIRIS-REx and its capsule, Vega 1 and 2 with their landers and balloons. The 17 missions to the Moon are listed, gray, and say "Comes in part 3".

- **A pin** marks the landing place while a craft comes down, and where it stands afterwards. It is hidden beyond the edge of the globe, and on Eros, 67P and Ryugu behind the measured hills.
- **Names keep to their side**: that of a craft coming down stays clear of the way ahead of it.
- **Galileo's probe** can be seen as long as the clouds above it can.
- **With Body size above 1** the app's own push of the camera out of an enlarged world was taken for a move of the user's, and the mission let go of the camera (seen at Titan). That is mended.
- The status line counts the moon whose ground fills the picture: over Titan it said "0 moons in view".

## Three messages, true in both apps

Both apps show the same messages, and only the new one draws shadows, and a haze about Halley's Comet.

- Philae: "The app draws no shadows." is gone. In the new app Philae now lies in the shade of its cliff.
- Vega 1 at Halley: "The comet's tail is not shown.", no longer "its haze and tail": the new app draws the haze from nearer by.
- Rosetta at 67P keeps "Its haze and tail are not shown.", though the plan would have changed it: 67P has no haze in the new app either.

## Checked against 1.8.1

- **546 views**: every event of all 36 missions, riding along and with the whole path, written down with the code of 1.8.1. Both apps show the same, to one part in a million.
- **Five pairs of pictures**, looked at: Huygens over Titan, Curiosity coming down, Venera 9 on the ground, Philae on 67P, Vega 1 at Halley. They agree.
- The map of Ceres: at the published place of the crater Occator are its bright spots.

## Found while building

- **Philae with the whole path stopped the picture for most of a minute** (SS-064), and MASCOT for shorter. Version 1.8.1 has the same. Seen from the Sun, their hours at the small world were cut into 262,144 pieces, made anew for each
  picture while the camera moved. Now they are a part of the way round the Sun, as the longer stays already were. A new test goes over every event, craft and view of the 36 missions, so that no picture takes long.

## Played through

All 36 missions from launch to end on Auto, in the released build with nothing else running: 295 minutes on the clock on the wall, 530,743 pictures. Every event was reached, without an error.

- The app's own work for a picture: in every mission half of them within 0.3 to 0.8 ms, 95 of 100 within 0.4 to 5.3 ms. The limits were 13 ms for 95 of 100, and 100 ms for the slowest.
- The slowest single picture took 47 ms (Rosetta, August 2004). That is without the graphics card's own work. It was measured just before the review's corrections, which are too small to change it.

## Review

A fresh reviewer read all of part 2 and found one important fault and eight small ones. Mended, each with a test:

- With a message or the view cube over a body and all about it, its name could be written far from it, over empty space. Now it is left out.
- With the moons switched off, the pin for Huygens stood in empty space without Titan.
- The message of Vega 1 at Halley was not true once one had gone near the comet.
- Two tests proved too little: the view cube on Eros, and the names of several craft.

Left as they are for now:

- At the landing of the OSIRIS-REx capsule the camera can be dragged to 50 km above Earth. Below 100 km the blue air goes out at once. The air seen from inside is a task of part 3.
- After a lander's last date, the camera can be taken under the ground by hand. Version 1.8.1 has the same.
- With Body size above 1, zooming in at a flyby can take the camera into the planet. Version 1.8.1 has the same.
- Two tests are weaker than their names say: no map is really read in the one of maps near the ground, and with Body size 3 a missing pin is let pass.

## Tests

- All tests of both apps: 4,010, of which 4,007 passed, in 31 minutes. The three others are one test at three window sizes, that nothing covers the craft in the whole path. It still expected the number of views of part 1's
  13 missions. With that put right it passes for all 36. Only the test was changed.

## Not checked

- **The Mac.** Only Windows was tried here.
- What Narrator and VoiceOver say, touch, and 150 to 200% scaling.
- The graphics card lost, or the window minimized, in the middle of one of these missions: that was only read in the code.

# Part 3: The Moon (2026-12-27)

## What is there now

All 53 missions run on the new app. New are the 17 to the Moon: Apollo 8 and 10 to 17, GRAIL, Chang'e 3 to 6, Chandrayaan-3, Artemis I and II. Nothing is gray in the list anymore.

- **Earth's air from inside.** It is 100 km thick. An eye below that sees the sky above it and the haze before the ground, by the same calculation as from outside. When the camera comes into it, the picture does not jump. In a mission the
  camera gets inside only by hand, near a launch or a landing on Earth: turned down to the horizon, or with the wheel.
- **Heights on the Moon** (SS-024) say what they count from: "Height above the Moon's average surface". The app's Moon is a smooth ball, and the true landing places are up to about 6 km below that.

## Checked against 1.8.1

- **858 views**: every event of all 53 missions (429), riding along and with the whole path, written down with the code of 1.8.1. Both apps show the same, but for one that was wrong in 1.8.1: Chang'e 3 at its launch (below).
- **Five pairs of pictures**, looked at: Eagle coming down, Columbia's and Chang'e 5's return, Artemis II before its splashdown, GRAIL's whole path. They agree.
- **All controls** of the missions in 1.8.1 are in the new app: the search, the mission's button, Ride along, Whole path, Leave mission, Close-up, Back to the craft, the buttons of the craft, the marks of the events, Previous and Next event,
  Close, Auto in the speed box, and all ten notes.

## Found while building

- **Chang'e 3 was hidden at its launch** (SS-065), in 1.8.1 as well. The camera stood aside until the craft showed past the edge of a round Earth. The true Earth is flattened, and Chang'e 3 was just behind its edge.
- **A dark hairline at Earth's horizon**, one or two dots wide, seen from a little above 100 km. It was there since stage 2.
- **A gap between an event's name and its year** (SS-066) with Apollo 13 in a window 1400 wide.

## Played through

All 53 missions from launch to end on Auto, in the released build with nothing else running: 395 minutes on the clock on the wall, 711,412 pictures. Every event was reached, without an error.

- The app's own work for a picture: in every mission half of them within 0.3 to 0.9 ms, 95 of 100 within 0.5 to 4.6 ms. The limits were 13 ms for 95 of 100, and 100 ms for the slowest.
- The slowest single picture took 55 ms (Apollo 12). That is without the graphics card's own work.
- **Chang'e 6 just after its launch** (SS-026): the pause does not occur here. Its first second takes 1.5 ms a picture at most, its slowest picture 11 ms.
- The wrong mission name for `--snapshot` that ended 1.8.1 (SS-038) gets a plain message here.

## Memory

The plan allowed 200 MB more after all 53 missions than after the first. **That is not met, and it was the wrong measure**: the first mission needs none of the large maps, and the app keeps up to eight of them on purpose, 43 MB each.
What counts is that it levels off, and it does.

- About 500 MB after the first mission, 950 MB after all 53, 1,080 MB at most in three rounds of all 53. What lies outside .NET was 556, 608 and 616 MB after the rounds, what .NET really held 148, 150 and 158 MB.
- With longer stays at each event it was 1,560 MB at most.
- 45 lost graphics cards in a row, and 18 windows opened and closed, leave nothing behind: after the first few it stays within 25 MB, and 40 MB for the windows.

## An hour of random missions

445 missions, about 4,400 random steps (clicks, drags, the wheel, dates, speeds, other sizes of the window, hidden and shown again), 15 windows, 111,008 pictures, with Windows' memory checks on, as for SS-058. The graphics card was taken away 74 times.

- No crash, no damaged memory (22,201 checks), no error, no lost picture; after each loss the lines of the mission were back.
- After a lost card the picture stood still for 2 to 6 seconds, up to 15 while the computer was also busy with tests. Else the longest wait was 0.8 seconds, when a mission was started.
- Memory: 820 to 1,430 MB from minute to minute, 1,543 MB at the very end. Its low points outside .NET went up by some 100 MB in the hour. The missions, the lost cards and the windows, each measured alone, level off; so it may be
  the memory checks themselves, but that was not shown.
- It ran before the review's two corrections.

## Review

A fresh reviewer read all of part 3 and ran experiments of its own. Nothing critical, one important finding, eight small ones. Mended at once:

- **A drag could take the camera deep under the ground** (SS-067), up to 2,700 km, near any world that the craft does not land on: in nearly every orbit, at launches and flybys. In 1.8.1 as well. The camera now stays 50 km above the ground
  there too, also with planets drawn too large. Checked at every event of all 53 missions.
- **The sky in a wrong color** for a camera between 100.0 and 100.65 km high that looks up.
- Two wrong statements in this document, two old comments.

Left as they are, all in tests: the one that nothing covers the craft in the whole path looks at no date in flight for 12 of the missions to Mars and Venus; the mended view of Chang'e 3 is compared with nothing;
that the sky covers no ground below the horizon was tried by the reviewer, but no test in the repo does it.

## Tests

All tests of both apps: 4,330, all passed, in 38 minutes. (After part 2: 4,010.)

## Found by the owner

The owner tried part 3 on Windows and on the Mac on December 27, 2026, and reported one issue.

- **Magellan: the view and the message jumped about in August 1993** (SS-068). Version 1.8.1 does the same. The path has holes where the navigation team's forecast had drifted from the true path: four that begin in July and August 1993, of 10 minutes to a year. In a hole the view goes to Venus and the message says why no marker shows. At a day a second the view went to and fro between Magellan and Venus five times in 3.4 seconds, the message came and went with it, and in the first hole it still said "Next: The end".
- Now the view stays at Venus for at least 6 seconds, and longer if the next hole is less than 6 seconds ahead; the message stays with it. An event, a date set by hand, Ride along, or another craft takes the view to the craft at once.
- The message now says "Magellan is in orbit. Where the app has no tracked orbit for it, no marker shows.", as it also stays up between two holes, where the marker does show. An event's message is no longer cut short by a hole.
- Checked with a new test that plays over the holes of Magellan (1990, 1993, 1994) and of Chandrayaan-3's module, forward, in reverse, and at three set speeds. All ten cases failed before the fix. The full suite after it: 4,357 of 4,357 passed, in 39:06.

The next day, with the copies that had this fix, the owner reported another.

- **Magellan's orbit was drawn as a stick with sharp corners, or through Venus** (SS-070), from September 15, 1990 on. Version 1.8.1 has the same code. The line of a craft in orbit goes from one farthest point to another, two orbits on, and is halved until its pieces are short. The two ends and the middle of those two orbits are at nearly the same place: under 10 km apart in all, they were taken for one short piece, and only two straight lines to the craft were left. The marker and the facts were right.
- Of sampled orbits, seen from the body, it was so in all 62 of Magellan's first mapping cycle, 46 of 61 of MESSENGER's, 24 of 78 of Vikram's, 9 of 61 of each GRAIL craft's, 12 of 190 of Chandrayaan-3's module's, and one each of MPO's and Endeavour's.
- Now a piece that is more than half an orbit is always cut in two. A new test compares the line of every craft with a long stay with its path; eight failed for this before the fix. Hayabusa2's line leaves out one small move while it hovers, 110 m in 5 hours: another matter, left as it is. The full suite after it: 4,398 of 4,398 passed, in 39:16.

And then the last one of part 3.

- **MESSENGER's last path was still drawn years after it fell onto Mercury** (SS-071). Version 1.8.1 has the same code: since 1.6.0 the last path stayed for good, so that it does not go at the moment where the clock stops. Now it stays for one day after the craft's end and then goes, with the note "Path shown as seen from Mercury"; the whole path still shows it at any date. The same for all 42 craft whose path ends at a planet or moon, also those that did not crash. A lander's path stays with the lander, as before.
- A new test for each of the 42, which all failed before the fix. The full run after it: 4,438 of 4,440. The two others are speed tests (Earth 10.3 ms, Saturn 9.7 ms, limit 8), which start no mission. In 12 runs each, in turns with the version before the fix, both versions were now and then over the limit (that version up to 11.0 ms), and the last three runs of the new one passed. Something else used the processor meanwhile.

## Not checked

- **The Mac**, by the tests: they run on Windows only. (The owner tried part 3 there, before the fixes of SS-068 and SS-070.)
- What Narrator and VoiceOver say, touch, and 150 to 200% scaling.
- The window minimized in the middle of a mission. (It was hidden and shown again, which is much the same to the app.)
