# Missions stage 4 part 2 results: the Veneras

**Date:** 2026-12-23. **Branch:** `missions-early-planets` (local, not pushed). Part 2 of `2026-12-23-missions-stage4-early-planets.md`, built after you said "Build part 2".

The Missions tab now has fifty-one missions, ten of them at **Mercury and Venus**. New are five Soviet craft that landed on Venus: **Venera 7, 9, 10, 13** and **14**.

## What's new

- **Venera 7** (1970): the first craft to send data from the ground of another planet.
- **Venera 9** and **Venera 10** (1975): two craft each, with a button for each. The landers sent the first pictures from the ground of another planet. The orbiters were the first craft in orbit around Venus.
- **Venera 13** and **Venera 14** (1982): the first color pictures from the ground of Venus.
- Everything is on the screen. Nothing uses sound.

## Better than planned: the orbits are drawn

You approved that the orbits of Venera 9 and 10 would *not* be drawn, as I had not found which way they pointed. I have found it since: the people who steered both craft printed their orbits in a paper of 1976, and NASA
translated it (TM-75120). So the orbits are drawn, dashed.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Venera 9:** press **Start**, go to **Into orbit**, and let it run. The lander meets the air 45 minutes later. Press **Lander** to ride it down to the first picture.
2. Turn on **Feature names** there: the plain ball becomes the ground, as Magellan's radar mapped it.
3. **Venera 9 again:** press **Whole path** after **Into orbit** to see its long orbit, two days for one turn.
4. **Venera 7:** it lands in the dark. **Venera 13** and **14** land by day.

## How good the paths are

No tracked path of any Venera was ever published. **Everything here is dashed: I worked it out.** What came out, against published numbers that I did not put in:

| | Published | This path |
|---|---|---|
| Venera 9 at the top of the air | 10.7 km/s, 20.5 degrees below level | 10.64 km/s, 19.7 degrees |
| Venera 10 | 10.7 km/s, 22.2 degrees | 10.67 km/s, 21.3 degrees |
| Venera 13 | 11.2 km/s, 18 to 21 degrees | 11.19 km/s, 19.1 degrees |
| Venera 14 | 11.2 km/s, 18 to 21 degrees | 11.04 km/s, 19.2 degrees |
| **Venera 7** | 11.5 km/s, **60 to 70 degrees** | 11.52 km/s, **50 degrees** |
| Where the braking ends (Venera 9) | 65 km up | 65 km up |
| The Sun's height at the landings of Venera 9 and 10 | 54 and 59 degrees | 54.3 and 59.4 degrees |
| Venera 9 turns away from its lander | 247.3 m/s | 248.6 m/s |
| Venera 10 turns away from its lander | 242.2 m/s | 243.3 m/s |
| Venera 9's burn into orbit | 922.7 m/s | **999 m/s** |
| Venera 10's burn into orbit | 976.5 m/s | 951 m/s |

- **The way to Venus is the weakest part: it may be off by up to 300,000 km.** On three craft whose paths are known, the same method was off by 22,000, 55,000 and 283,000 km. The small course corrections are left out.
- **The landing places are known to about 150 km,** and the panel says so. Venera 7's is uncertain: the angle of its entry does not fit it.
- **Estimated, as I found no source:** when Venera 13 and 14 left Earth's orbit (90 minutes after the launch) and met the air (an hour before the landing), and the hour at which each lander was let go (exactly two days before the air).
- **Left out:** the wind on Venus, which carried the landers some tens of km, and the mother ships of Venera 13 and 14, as you approved.

## A small old mistake, found on the way and fixed

After a landing on the Moon, the app said that the clock had stopped "one lunar day (29.5 Earth days)" later. It stops one Earth day later, and now says so. It is SS-040 in the issues list.

## What the sources disagree about

Twelve new entries, 139 to 150, in `docs/research/scientific-inconsistencies.md`. The nicest: NASA's landing times for Venera 9 and 10 are 4:44 and 4:55 minutes later than the Soviet ones. That is exactly the time the
radio signal took to reach Earth.
