# Missions stage 4 part 2 results: the Veneras

**Date:** 2026-12-23. **On GitHub:** `main` at `e8eede7`, pushed 2026-12-23 after the owner tried it. Released as v1.7.0 on 2026-12-24. Part 2 of `2026-12-23-missions-stage4-early-planets.md`, built after you said "Build part 2".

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
| Venera 9 at the top of the air | 10.7 km/s, 20.5 degrees below level | 10.64 km/s, 20.3 degrees |
| Venera 10 | 10.7 km/s, 22.2 degrees | 10.67 km/s, 21.9 degrees |
| Venera 13 | 11.2 km/s, 18 to 21 degrees | 11.19 km/s, 19.5 degrees |
| Venera 14 | 11.2 km/s, 18 to 21 degrees | 11.04 km/s, 19.6 degrees |
| **Venera 7** | 11.5 km/s, **60 to 70 degrees** | 11.52 km/s, **50 degrees** |
| Where the braking ends (Venera 9) | 65 km up | 65 km up |
| Venera 9 turns away from its lander | 247.3 m/s | 248.3 m/s |
| Venera 10 turns away from its lander | 242.2 m/s | 243.0 m/s |
| Venera 9's burn into orbit | 922.7 m/s | **1,000 m/s** |
| Venera 10's burn into orbit | 976.5 m/s | 951 m/s |

- **The way to Venus is the weakest part: it may be off by up to 300,000 km.** On three craft whose paths are known, the same method was off by 22,000, 55,000 and 283,000 km, and that is no proven limit. The small course corrections are left out.
- **The landing places are known to about 150 km,** and the panel says so. Venera 7's is uncertain: the published angle of its entry would fit a place at least 1,500 km away.
- **The Sun stands where it should:** 54.3 degrees high at Venera 9's landing. A published account has 54.
- **Estimated, as I found no source:** when Venera 13 and 14 left Earth's orbit (90 minutes after the launch) and met the air (an hour before the landing), and the hour at which each lander was let go (exactly two days before the air).
- **Left out:** the mother ships of Venera 13 and 14, as you approved.

## What you saw, and I corrected

**1. The landers dropped almost straight down for 65 km.** You were right: that was wrong. I had left out the wind, and written that it carried them "some tens of km". It carried Venera 9 and 10 about **130 km** west.

- Why it is steep at all: the thick air stops the craft's forward flight within 40 seconds, 65 km up. From there it only sinks, for more than an hour.
- But the air itself moves. High up it races round Venus at 50 to 60 meters a second, some 200 km/h, and only the lowest 10 km are nearly still. The lander goes with it. So the fall is a long slant that ends almost straight down.
- The landers measured that wind themselves, by the shift of their radio signals, and the Soviet scientists published it in 1979 (NASA TM-75726). It is in the paths now: 129 km for Venera 9, 135 for Venera 10, and 96 for Venera 13
  and 14, which have the wind of Venera 12, as their own was not found. Venera 7 met hardly any wind: 1 km.
- A good sign that it is right: Venera 9 now meets the air at 20.3 degrees below level (published: 20.5), and Venera 10 at 21.9 (published: 22.2). Without the wind both were almost a degree off, and nothing was fitted to get there.

**2. After Venera 9's end Venus whirled.** Auto was hurrying to the year 2050, at three years a second. Now the clock stops at the end of the mission, with the message on the screen, as it does for Cassini. If you press Play it goes on, but
never quicker than 5 days a second, or than just before the end. The same was wrong for Venera 10 and both Vikings, and after Play for all the other missions that end.

## A small old mistake, found on the way and fixed

After a landing on the Moon, the app said that the clock had stopped "one lunar day (29.5 Earth days)" later. It stops one Earth day later, and now says so. It is SS-040 in the issues list.

## What the sources disagree about

Twelve new entries, 139 to 150, in `docs/research/scientific-inconsistencies.md`. The nicest: NASA's landing times for Venera 9 and 10 are 4:44 and 4:55 minutes later than the Soviet ones. That is exactly the time the
radio signal took to reach Earth.

## What the reviewer found, and I corrected

A fresh reviewer read everything, and found nothing wrong with the paths, the times or the signs. The most important:

- **Venera 14 lands about 890 km from Venera 13 in the app, and the message said 1,000.** NASA's history says 1,000, but its own two places are 891 km apart. The message now fits what you see.
- **One source says that both orbiters fell silent after about three months,** in January 1976. NASA's history has Venera 10 working until June. The app follows NASA, now says so, and the disagreement is written down.
- **Venera 7's place:** I had written that it may be "some hundred km off". The published angle of its entry would need a place at least 1,500 km away. The panel now says that.
- **Some checks were called more independent than they are.** The pages now say what they really show.
- **A test was missing** for the buttons of the two craft of Venera 9 and 10. It is there now, and passes.

## Checked, and not checked

- All 2,563 automatic tests pass. After your two finds the whole suite ran once: 2,560 passed, and three failed that still expected the old behavior. I corrected those three. After the push the whole suite ran again on a fresh copy from GitHub, and all passed. All five missions play from start to end by themselves; 95% of the frames take 10 ms or less, and the limit is 13.
- I looked at nine pictures drawn by the app itself, of Venera 7, 9, 10 and 14, two of them of the new, slanted fall of Venera 9.
- **Not checked by eye:** a picture of Venera 13, and any with **Feature names** on. No picture shows movement, so how it looks while it runs is for you to judge.
- When the view jumps from the lander to the orbiter at the very end, the orbiter's marker is missing for about half a second, while the view swings around.
