# Missions stage 4 part 3 results: Vega 1 and 2, and Halley's Comet

**Date:** 2026-12-24. **Where:** the local branch `missions-vega`, for you to try. Nothing is pushed or released. Part 3, the last, of `2026-12-23-missions-stage4-early-planets.md`, built after you said "Build part 3".

The Missions tab now has fifty-three missions, twelve of them at **Mercury and Venus**. New are the Soviet craft **Vega 1** and **Vega 2** (1984). Each left a lander and a balloon at Venus in June 1985, and flew on past Halley's Comet in March 1986.

## Better than planned: you can ride the balloons

You approved a message about the balloons, as I knew of no path for them. There is one: NASA keeps the places that twenty radio telescopes found for them. So each balloon is drawn, with a button of its own. Each drifted from the
night into the day, a third of the way around Venus.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Vega 1:** press **Start**, go to **Entering the atmosphere**, and let it run.
2. Go to **The balloon drifts** and press **Balloon**. Turn on **Feature names** to see the ground of Venus go by below.
3. Go to **Halley's Comet**. The nearest moment takes seconds: they pass at 79 km/s. The clock slows down for it.
4. **Whole path**, at the comet: from Earth to Venus, and on to the comet.
5. **Vega 2:** it lands by night, in the north of the highland Aphrodite.

## How good the paths are

Solid lines are fitted to real tracking: the 16 days around Venus, and the 42 hours in which the balloons were followed. The rest is dashed: worked out here, but at the comet from JPL's file.

| | Published | Vega 1 | Published | Vega 2 |
|---|---|---|---|---|
| Past Venus, height | 39,000 km | 39,117 km | not found | 24,484 km |
| Past Halley's Comet | 8,889 km | 8,886 km | 8,030 km | 8,065 km |
| Speed there | 79.2 km/s | 79.2 km/s | 76.8 km/s | 76.8 km/s |
| Angle into the air of Venus | 18.23 degrees | 18.5 | 19.08 degrees | 19.8 |
| Last correction, February 1986 | about 18 m/s | **28 m/s** | none needed | 1.4 m/s |
| The balloon, tracked part | | 10,418 km | | 9,987 km |

- **A check from Moscow.** NASA keeps two old Russian files with places of the craft around the Sun. I did not use them for the paths. Vega 2 agrees within 19,000 km on the whole way to the comet, and both within 5,000 km after it.
  Vega 1 is up to **212,000 km** off before the comet. I did not find out why.
- **The way to Venus is again the weakest part:** it may be off by up to 300,000 km, as for the Veneras. The dates of the two small course corrections there are my guess.
- **Estimated, as I found no source:** when each left Earth's orbit (90 minutes after the launch), and the hour of the burns after Venus and of the last contacts (noon; the days are published).
- **The landing places** are good to about 150 km, and the sources differ. Vega 2's balloon was first tracked 107 km from where its lander is said to have come down, too far for six minutes of wind. So the two paths are not joined there.

## Halley's Comet

- During a Vega mission the comet is where JPL has it. **In Explore nothing changed:** there it keeps the app's own simple orbit, which is 6.6 million km off in March 1986. JPL's better path could be used there too. That is your call.
- It is a plain ball. Its haze and tail are not shown.

## What the sources disagree about

Eleven new entries, 151 to 161, in `docs/research/scientific-inconsistencies.md`. The nicest: JPL's file of 1994 has the comet 9,000 km from where JPL has it today. That is as far as the Vegas passed from it. Craft and comet
were off together, so I moved the craft with the comet.

**One mistake of my own, corrected:** the plan read JPL's table of the orbits past Venus with the wrong north. The right one, that of the Earth's equator, makes Vega 2 need no last correction, just as JPL wrote.

## A small old fault, found on the way and fixed

**The names of two craft side by side covered each other.** The app only kept each of them clear of the craft that you ride with. The Vegas are the first with two others at the same place. It is SS-043 in the issues list.

## The review, and what was checked

Still to come.
