# The end of a mission: one path, and it stays

**Date:** 2026-12-22. **Branch:** `missions-end`, on this computer only: nothing is pushed.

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
