# The end of a mission: one path, and it stays

**Date:** 2026-12-22 and 23. **Branch:** `missions-end`, tried by you ("It works, push it"), merged into `main` and pushed to GitHub on 2026-12-23; released as v1.6.0.

You found both on Apollo 8 and Apollo 11: "Apollo 8 loses the flight path to splashdown, which is different than Apollo 11's flight path to splashdown", and "Apollo 11 should only have one by splashdown".

## What was wrong

1. **The path disappeared when the clock stopped at the end** (SS-028). After a craft's end, its path was kept only while another craft of the mission was still somewhere. Apollo 11 has Eagle, standing on the
   Moon. Apollo 8 flew alone. A test of all 43 missions found the same on Apollo 13, Artemis I, Artemis II, Galileo, GRAIL and Magellan.
2. **The way out was still drawn at the splashdown** (SS-029). Near Earth the app drew the whole trip: the launch, the orbits of Earth, the way out and the way home.

## What it does now

- **The last path stays** for every craft that ends at a planet or moon.
- **Riding along on the way home from the Moon, only the way home is drawn.** It begins at the craft's last close pass of the Moon. This is so for the thirteen missions that come home: Apollo 8 and 10 to 17, Artemis I
  and II, and Chang'e 5 and 6.
- **Whole path** still shows everything.
- **Two missions show a second craft's line, because it was really in flight then:** Aquarius beside Odyssey (Apollo 13), and Snoopy's ascent stage far away on its way around the Sun (Apollo 10).

## Try it

Close Solar System 3D first if it is open. Then:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Apollo 8:** go to **Home** and let it play until the clock stops. Its path stays.
2. **Apollo 11:** the same. One path, the way home. Then press **Whole path**: the way out and the way home.
3. **Apollo 13:** go to **Home**. Aquarius comes down beside Odyssey.

## Tests

- **New:** `MissionEndSceneTests` (43 missions at their end, and 13 ways home) and `WayHomeTests` (10). They failed before where the faults were.
- **All tests:** 2,141 of 2,141 passed, in 12 minutes.
- **The first full run had two failures.** One was a fault in this fix: just after Apollo 10's splashdown, the line of Snoopy's ascent stage went back to its whole trip from the Moon. It is fixed. The other was an
  older test of Galileo's probe that expected no line after the end; the app already kept that line, so the test now checks that it stays as it was.

## Not checked

- Nobody has used the app by hand with this. The app drew Apollo 8, 10 and 11 at the splashdown, and Apollo 11's whole path, and they look right.
- The missions were not played from start to end again.
- A mission seen from the Sun (Mariner 2, Hayabusa2), or one that landed, still loses its path if you go on past the mission's end by hand. At the end itself, where the clock stops, the path is there.

# Second round: the way to the Moon, and the way off

You tried the endings ("That looks fixed") and found two more: "Before orbiting the moon, each Apollo spacecraft shows a curly path but the moon itself isn't visible in the screen", and "After leaving the moon, with
the Speed set to Auto, there is a point where the craft appears to stop moving and the moon stops shrinking."

## What was wrong

1. **The curly path** (SS-030). The curls were the orbits of the Moon still to come. Seen from Earth they are stretched into loops along the Moon's way, far from where the Moon is on that date.
2. **The craft that stops** (SS-031). The app holds a craft still while its orbits go by too quickly to see. It took the way home for one more orbit of 2 hours. Apollo 17 was held at 18,468 km from the Moon and
   then crept to 40,318 km, while it was really at 20,137 to 62,194 km; then it jumped. The same happened on Apollo 8, 10, 11, 12, 14, 15 and 16, and on Dawn leaving Vesta; with the clock running backward also on
   GRAIL and MESSENGER.

## What it does now

- **Riding along, the path ahead ends where the craft reaches the Moon.** Near the Moon the path is seen from the Moon, with its orbits around it, as before. This is so for the eight Apollos that orbited the Moon, GRAIL,
  Chandrayaan-3 and Chang'e 3 to 6. **Whole path** still shows everything.
- **A craft on its way to an orbit, or away from one, is never held.**

## For you to decide

On the way out the view keeps Earth behind the craft. The Moon comes into view only 66,000 km from it. The view could turn to the Moon sooner, for example halfway. Not done.

## Try it

1. **Apollo 17, Launch:** let it play on Auto. No curls on the way out. Near the Moon the view turns to it.
2. **Apollo 17, Toward home:** let it play on Auto. The craft keeps going, and the Moon keeps shrinking.

## Tests

- **New:** `LeavingOrbitTests` (every mission with a stay in orbit, leaving it, and coming to it backward) and `WayToTheMoonSceneTests` (17). They failed before the fix, except the two that play the way home in the app,
  which were written after it.
- **All tests:** 2,184 of 2,184 passed, in 14 minutes.

## Not checked

- Nobody has used the app by hand with this. The app drew Apollo 17 at the moment of your first picture, and the curls are gone.
- The missions were not played from start to end, and the speed of the pictures was not measured again.

# Third round: the five missing launches

You found: "Apollo 17 appears to launch from South America". Then: "Add the launches".

## What was wrong (SS-032)

The mission reports of Apollo 12, 14, 15, 16 and 17 print no launch and no orbit of Earth. Their paths began at the end of the burn toward the Moon, 2.5 to 3.3 hours after the lift-off, and the event there was called Launch.

## What it does now

- **All nine Apollos start on their launch pad in Florida, at their lift-off.** They climb, go round Earth one and a half to two times, and leave for the Moon.
- **"Toward the Moon" is an event of its own** on these five, as on the others: over the Pacific (12, 15), Australia (14, 16) and the Caribbean Sea (17).
- From the burn on, nothing changed in the paths.

## Where the numbers are from

NASA's flight evaluation report of each Saturn V: AS-507, AS-509, AS-510, AS-511 and AS-512. Each was printed for the rocket's makers and has what the mission reports leave out. The 35 pages that were read are in
`docs/research/apollo-reports/`, with where they came from in its `README.md`. The whole reports are in `private/apollo-reports/`.

## How well it fits

| Check | Result |
|---|---|
| The pad | within 14 m |
| Where the first and second stage were let go, and where each came into orbit | within 0.001 degrees and 0.1 km of the places printed |
| The middle of the climb, against a height the paths do not use | 3.4 to 5.1 km too high |
| After its orbits of Earth, before the last is eased in | 0.7 to 2.3 km from the place printed |

**The stage was pushed by its own vent.** Under gravity alone it came out 69 to 113 km off after its orbits. The third stage let hydrogen gas out backward all the time, to keep its fuel settled. That small push, about a
ten-thousandth of its weight on the ground, explains it (inconsistency 121).

**Two NASA reports do not quite agree** on when Apollo 14 and 16 left for the Moon: by 1.3 and 0.4 seconds (inconsistency 122).

## Try it

1. **Apollo 17, Launch:** it rises from Florida, at night, and goes round Earth twice.
2. **Apollo 17, Next event:** the burn toward the Moon, over the Caribbean Sea.
3. **Apollo 12, 14, 15 or 16, Launch:** the same, by day.

## Also changed

- **All nine Apollo launches play more slowly**, like Chang'e's. At the old pace Apollo 17 went behind Earth less than a second after its launch.
- In a small window a craft's name could touch the corner of the direction cube, by less than a fifth of a pixel. It now keeps two pixels off.

## Tests

- **New:** the five pads, 15 printed places and heights, the middle of the climb, the orbits of Earth, and the times of the launch and the burn (`ApolloOnEarthTests`). They failed before the change.
- **All tests:** 2,223 of 2,223 passed, in 13 minutes. Two runs before that found the pace, the name at the cube, and a message one line too tall for Apollo 12; all put right.
- After the burn every row and every coast of the five paths is the same as before.

## Not checked

- Nobody has used the app by hand with this. The app drew Apollo 14, 15 and 17 at four moments. The play from a launch to the burn was run by tests, not watched.
- The numbers were read from the page pictures by eye, by R. Claude alone. Printed meters and feet, and actual and nominal figures, agree with each other.
- The thin air's drag on the orbits of Earth was not worked out by itself.

# Fourth round: where is the Moon?

You tried the launches ("Apollo 17 clearly lifted off from Florida") and the way home ("No hesitation"). Then, on Apollo 17 and Artemis II on their way out: "The flight path is changing due to the moon's gravity.
Where is the moon? Why didn't it move into the frame?"

## What was wrong (SS-033)

- **The Moon was behind the camera.** Riding along, Earth was kept behind the craft until 66,000 km from the Moon. Your pictures are at 91,000 and 110,000 km.
- **The path bent at an empty place.** Seen from Earth, it leads to where the Moon will be when the craft gets there. In your Apollo 17 picture that is 24 hours later, and the Moon still has 84,000 km to go to that
  place. For Artemis II it is 32 hours and 111,000 km. So the bend is the Moon's pull, as you said, but the Moon was not there yet.

## What it does now

- **Halfway there, the view turns to the Moon and stays on it.** Halfway is where the craft becomes nearer to the Moon than to Earth, about 200,000 km from it for Apollo.
- **From there on the path is seen from the Moon**, so it leads to the Moon. The label at the bottom left says so.
- This is so for all 18 craft that fly to the Moon: the nine Apollos, both of GRAIL's, Chang'e 3 to 6, Chandrayaan-3, and Artemis I and II.
- **Artemis I's wide orbit of the Moon** is now seen from the Moon too. It is up to 94,000 km out, so it was seen from Earth before.
- The way home is as it was.

## Try it

1. **Apollo 17, Toward the Moon:** let it play on Auto. After about a day the view turns to the Moon. The Moon looks dark, as the craft came toward its night side.
2. **Artemis II, Toward the Moon:** the same, with a sunlit Moon.
3. **Artemis I, Past the Moon:** let it play. The wide orbit goes round the Moon.

## Tests

- **New:** `HalfwayToTheMoonTests` (14) and 20 more in `WayToTheMoonSceneTests`. 30 of these 34 failed before the change; the other four check what had to stay as it was.
- **All tests:** 2,257 of 2,257 passed, in 15 minutes.

## Not checked

- Nobody has used the app by hand with this. The app drew your two moments and Artemis I farthest from Earth, and the Moon is there in all three.
- Played on Auto by the tests, the Moon is in view from 170,000 km (Apollo 17) and 181,000 km (Artemis II), as the view needs a few seconds to turn.

# Fifth round: is it a course correction?

You tried the view of the Moon ("Much better, at least for Artemis II"). Then, on Artemis II on April 5, 2026: "But what is happening here? Course correction? Looks like a problem between predicted and table values.
Another similar change occurs shortly after this one."

## What it was (SS-034)

You were right: it was not a course correction, but two sets of values that do not agree.

- **NASA's file is a chain of 15 solutions.** Each is a best fit to the tracking of its time. Where one gives way to the next, the file swings to both sides for some minutes, by up to 97 km.
- **One solution is off to the side.** From 04:30 to 15:00 on April 5 it is 17 to 86 km from the ones before and after it, which agree with each other. The night before, the crew had flown Orion by hand for 41 minutes,
  firing its thrusters. That solution looks like one made without that push. This is my reading; the file does not say so.
- **The app made it worse.** It carried the swing on to join the pieces, and drew a zigzag 818 km wide. The second change you saw was most likely the swing right after it, at 15:01 to 15:08.
- **The real course correction** came about 12 hours later, at 03:03 UTC on April 6. It was a small one, about 3 m/s. It is still in the path.

## What it does now

- **Orion flies on under gravity** between the solutions that agree. Those parts are dashed, and the panel says "Calculated".
- **Artemis I had the same.** Its largest was a step of 260 km on November 24, 2022. They are all out.

## The Apollos had something like it (SS-035)

I looked for the same thing on every flight to the Moon. At their small course corrections, the Apollos went to one side at once.

| Flight | The largest step | Why |
|---|---|---|
| Apollo 13 | 680 km in 34 seconds, and 520 and 650 km at two more burns | The report seems to mix two kinds of latitude, 0.12 degrees apart |
| Apollo 16 | 353 km in 22 seconds | Longitudes printed in whole minutes, and one angle that seems a misprint |
| Apollo 17 | 62 km in 2 seconds | Rounding: 0.01 degrees is 40 km out there |
| The others | 38 km or less | Rounding |

Now each such burn has one place: the one printed at its end, or for that burn of Apollo 16's the one at its start. For Apollo 13 and 16 those are the ones that fit gravity better;
for the others it hardly matters. The burns themselves are still there.

In orbit around the Moon their short burns (2 to 47 seconds) had the same fault, smaller: steps of up to about 8 km. They have one place now too.

# Sixth round: all the missions

You asked: "Please check all the missions for this issue." So I checked every craft of all 43 missions, 70 craft, along their whole paths. The check asks at each moment: did the craft change its speed in a way that
neither gravity nor an engine explains?

## What was wrong (SS-036 and SS-037)

| Mission | What it did | Why | Now |
|---|---|---|---|
| Cassini, around Saturn | It darted aside at some 55 moments between 2004 and 2017. The worst: 118 km on July 17, 2004, and 62 km on September 3, 2004 | JPL's path is a chain of solutions, and the app drew a curve through the step from one to the next | All 151 steps over 50 m are spread out over the time before them, at 2 m/s or less |
| GRAIL (Ebb and Flow) | Some 25 sharp corners in their orbits of the Moon, up to 15 degrees, and dashed hours | **The app's fault:** its samples were 5 minutes apart, and it took the engine burns for steps of up to 25 km | Samples every minute. The real steps are 0.5 to 1.9 km, and the burns are drawn as burns |
| Chandrayaan-3 | The propulsion module turned corners of up to 2.5 degrees at eight places, and Vikram's way down was bent by 5 km in its last minutes | Solutions 30 to 160 km apart, joined within one hour. On the way down, the same fault as GRAIL's | Followed under gravity from before and from after. The way down is sampled every 10 seconds |
| Dawn | It swung aside on September 13, 2012, 50,000 km from Vesta, and in its last orbits of Ceres it was up to 5 km off | Two steps (41 and 15 km) within an hour and a half; samples too far apart at Ceres | The steps are spread over days. Samples every 2 minutes at Ceres |
| Akatsuki | At the lowest point of about 35 of its orbits of Venus it shifted by a few km | **The app's fault,** as GRAIL's: the fast turn there was taken for a step | 118 such false steps are gone. The real burn of December 20, 2015 stays |
| Chang'e 5 and 6 | Their long burns began and ended up to 80 m/s to the wrong side | The app eased one coast into the other, which pushes the wrong way at first | Drawn as a nearly steady push |
| Apollo 8 | At the end of its burn for the Moon it darted some 85 km ahead within 10 seconds | **A misprint in the mission report:** 143.02 degrees west. NASA's later table has 143.92 | Read as 143.92. Gravity then takes it to the table's next row almost exactly (1.9 m/s off, instead of 134) |
| All the Apollos | Small steps, mostly under 10 km, at short burns in orbit around the Moon | As at the course corrections: two rounded places for one short burn. For Apollo 17's change of plane the app had left out a small burn before it (12 km) | One place for the start and the end of each |
| Artemis I and II | One small swing each was left (November 28, 2022, and April 4, 2026) | As before | Followed under gravity |

## What is real, and stays

- **Engine burns, landings and parachutes.** They are sharp, and should be.
- **Close passes:** Cassini at Titan, the flights past planets, and OSIRIS-APEX when Apophis passes Earth in 2029.
- **The other missions** had no such swing: the Voyagers, Pioneers, New Horizons, Galileo, Juno, the Mars landers, Magellan, Mariner 2, MESSENGER, BepiColombo, NEAR, Rosetta, Hayabusa2, OSIRIS-REx and Chang'e 3 and 4.

## Try it

1. **Artemis II, Toward the Moon:** set the time to 2026-04-05 14:00 and let it play. The path should run on smoothly to the Moon.
2. **Apollo 13:** let it play through the three days. It should not jump aside anywhere.
3. **Cassini:** set the time to 2004-07-17 11:30 and let it play slowly past 12:00. It should fly straight on.
4. **GRAIL:** set the time to 2011-12-31 21:00, when Ebb goes into orbit. The path should bend smoothly.

## Tests

All 2,276 tests pass (December 23, 2026; 15 minutes). Two of them are new and go along every path of every craft: one looks for swings to one side and back, one for corners where two parts of a path
meet. They led me to the places in the table above, and now find none. The rebuilt paths were also compared again with their sources (JPL Horizons, JPL's files, or the tables in the Apollo reports): all agree.

## Not checked

- Nobody has used the app by hand with this. The app drew three moments as pictures (yours on Artemis II, Cassini on July 17, 2004, and Ebb going into orbit), and they look right. The other places were
  checked by numbers only, not by eye.
- **How smoothly it plays was checked afterwards,** before the release: the twenty new or changed missions, played from start to end. Nineteen pass. Akatsuki's cruise is at 1.71 times Voyager 2's
  frame time (limit 1.5; 9.8 ms for 95 in 100 frames, limit 13), as it was before these changes (1.68 to 1.76 in part 2).
- NASA's pages on the hand flying and on the correction burn were read only as search results, not opened.
- Where Orion really was between 04:30 and 15:00 on April 5 is not published. The dashed path is a calculation.
