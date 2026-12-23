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
