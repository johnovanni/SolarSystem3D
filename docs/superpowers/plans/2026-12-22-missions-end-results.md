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
