# Missions stage 4 part 1 results: Mariner 4 and the Vikings

**Date:** 2026-12-23. **Branch:** `missions-early-planets` (local, not pushed). Part 1 of `2026-12-23-missions-stage4-early-planets.md`, built after you said "Build part 1".

The Missions tab now has forty-six missions, eleven of them at **Mars**. New are **Mariner 4**, **Viking 1** and **Viking 2**.

## What's new

- **Mariner 4** (1964 to 1967): the first close pictures of Mars. The sentence you remembered from NOVA is in the message "The pictures are in".
- **Viking 1** and **Viking 2** (1975 to 1982): two craft each, with a button for each. Follow the orbiter, or ride the lander down to the ground.
- Everything is on the screen. Nothing uses sound.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Mariner 4:** press **Start**, go to **Past Mars**, and then to **The pictures are in**.
2. **Viking 1:** go to **Into orbit**, then **The lander separates**, and let it run to **Landing**.
3. **Viking 1 again:** go to **The orbiter is shut down**. Its orbit is not drawn in those last months, and the panel says why.
4. **Viking 2:** press **Whole path** after **Into orbit** to see how its orbit was turned and tilted.

## How good the paths are

| | Published | This path | Was it used? |
|---|---|---|---|
| Mariner 4's distance from Earth on October 1, 1965 | 307,415,414 km | 307,501,079 km | no |
| Mariner 4's distance from the Sun that day | 233,262,008 km | 233,419,422 km | no |
| Viking 1's burn into orbit | 1,097.3 m/s | 1,096.2 m/s | no |
| Viking 2's burn into orbit | 1,100.8 m/s | 1,102.1 m/s | no |
| Viking 1's lander: the burn that lets it fall | 156.3 m/s | 159.3 m/s | no |
| Viking 2's lander: the same | 156.1 m/s | 165.9 m/s | no |
| Viking 1's first full orbits | 24.66 h, 1,513 km | 24.66 h, 1,511 km | the tracking, not these numbers |
| Viking 2's orbit on October 25, 1977 | 24 h, 300 km | 23.98 h, 297 km | the tracking, not these numbers |

**Solid:** Mariner 4 for eight days around Mars, and the Viking orbits, fitted to the tracking by JPL. **Dashed:** the way to Mars, the burns, and the landers' way down.

- **The way to Mars is the weakest part.** The printed numbers have four to six figures. To meet the next printed orbit, Viking 1 needed small pushes of up to 57 m/s where the real ones were up to 60, and
  40 m/s at the start that is only rounding.
- **The tracked Viking orbits do not all meet.** Next to a change of orbit the file runs on past it, by up to 6,749 km. The app changes over where the two orbits cross. On September 30, 1976, Viking 2's
  still miss each other by 148 km there, and are eased together.
- **The way down** is a smooth curve through seven measured points. Around the opening of the parachute it is up to about 4 km off the measured height.

## A fault found on the way, and fixed

On a picture of Viking 1's separation there was no path at all. The cause was older than the Vikings: when the view jumped from far off to a craft while the clock stood still, the lines near the craft could be
cut away and stay away. It is fixed, with a test that failed before. It is SS-039 in the issues list.

## What the sources disagree about

Nine new entries, 130 to 138, in `docs/research/scientific-inconsistencies.md`. The most interesting: two slipped decimal points in JPL's own report on Mariner 4, a likely misprint in the Viking report, which the size of
the burn gives away, and that today's zero of longitude on Mars rests on Viking 1's lander.

## What was not checked

- **By eye, on a real screen: nothing yet.** That is yours. I looked at pictures that the app made of itself, one moment at a time, and played each mission to its end in a test.
- **The hours of some events** are not published: the first soil, the shut-downs and the last contacts are drawn at noon of the day.
- **Viking 1's orbiter from December 1978 to August 1980:** I found no tracked orbit.
- **NOVA's sentence:** the words are from you; I found no transcript to compare them with.
- **NSSDC's pages against the originals they quote:** where it stands alone against NASA and JPL, I did not find out why.
