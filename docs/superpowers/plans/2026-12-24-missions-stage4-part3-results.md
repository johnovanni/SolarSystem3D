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
| Angle into the air of Venus | 18.23 degrees | 18.4 | 19.08 degrees | 19.7 |
| Last correction, February 1986 | about 18 m/s | **28 m/s** | none needed | 1.4 m/s |
| The balloon, tracked part | | 10,418 km | | 9,987 km |

- **A check from Moscow.** NASA keeps two old Russian files with places of the craft around the Sun. I did not use them for the paths. Only the distance from the Sun can be compared. Vega 2's agrees within 19,000 km on five dates from July to November 1985, and both craft's within 5,000 km on three dates after the comet.
  Vega 1's is up to **212,000 km** off on ten dates before the comet. I did not find out why. Nothing was found to compare from November 1985 to March 1986.
- **The way to Venus is again the weakest part:** it may be off by up to 300,000 km, as for the Veneras. The dates of the two small course corrections there are my guess.
- **Estimated, as I found no source:** when each left Earth's orbit (90 minutes after the launch), and the hour of the burns after Venus and of the last contacts (noon; the days are published).
- **The landing places:** the sources differ, by up to 110 km for Vega 1 and 230 km for Vega 2, and the app says so. Vega 2's balloon was first tracked 107 km from where its lander is said to have come down, too far for 11 and a half minutes of wind. So the two paths are not joined there.

## Halley's Comet

- During a Vega mission the comet is where JPL has it. **In Explore nothing changed:** there it keeps the app's own simple orbit, which is 6.6 million km off in March 1986. JPL's better path could be used there too. That is your call.
- It is a plain ball. Its haze and tail are not shown.

## What the sources disagree about

Thirteen new entries, 151 to 163, in `docs/research/scientific-inconsistencies.md`. The nicest: JPL's file of 1994 has the comet 9,000 km from where JPL has it today. That is as far as the Vegas passed from it. Craft and comet
were off together, so I moved the craft with the comet.

**One mistake of my own, corrected:** the plan read JPL's table of the orbits past Venus with the wrong north. The right one, that of the Earth's equator, makes Vega 2 need no last correction, just as JPL wrote.

## A small old fault, found on the way and fixed

**The names of two craft side by side covered each other.** The app only kept each of them clear of the craft that you ride with. The Vegas are the first with two others at the same place. It is SS-043 in the issues list.

## What you found when you tried it, and what I did

You played both Vegas on December 24 and saw the same three faults in each. All three were real, and all are fixed.

1. **"Feature names" did not bring the radar map of Venus** (SS-045). The message on the way down says to turn it on to see the ground as Magellan mapped it, and the ground stayed plain, however long you waited, until the camera drew back at the next event. The app loads a
   map only while its globe is in view, and it judged that by the middle of the globe. Near the ground the middle is far outside the picture. Now it asks whether any part of the globe is in view. Titan had the same fault with Huygens; Earth, Mars and Jupiter kept a
   small, blurred map near the ground, and are sharp now.
   The Vegas and Venera 7 come down at night, where the map was too dark to see: 18 of 255. A radar brings its own light, so the radar map of Venus now shows on the night side too, about a quarter as bright as by day. (I first made it half as bright, and you could hardly tell day from night.) The other maps are pictures taken in sunlight and stay dark at night.
   I first took your report to be about the names themselves, and added a line at the bottom left for when none is in view: "None of the names on Venus is in view. The nearest is Rusalka Planitia." Your picture showed me what you meant. The line is still there.
2. **The lander covered Venus** (SS-046). Where the planet looks no larger than the marker, the marker of a craft left behind is not shown, and the planet has its name again.
3. **The balloon shone through Venus** (SS-047). A rule meant for place names let a planet hide nothing that is less than 1% of its radius above the ground, which is 60 km at Venus. The balloon flies at 53 km. The Moon had the same fault with the ascent stages of
   Apollo 14 and Chang'e 5 and 6. A new test looks for it in all 24 missions with several craft.

You also had me merge the fix for the memory of the tests (SS-044): the tests now let go of the windows they close. With everything together all 2,726 tests pass in 15 minutes, and the largest test process takes 1.6 GB, where it had reached 10.5 GB. Not done: the
timed play-throughs, which I did not repeat.

## The review, and what was checked

A fresh reviewer read the whole change and found nothing that breaks the app, but **17 points, most of them facts or claims that I had wrong.** I checked each in the sources, and all are corrected. The ones worth knowing:

- Vega 1's lander **could** study the ground. Only its drill had failed. My message had said otherwise.
- The balloons were let go 11 and a half minutes before their first tracked place, not six.
- 467 °C where Vega 1 landed was worked out from a model, not measured. The app says "about" now.
- I had credited three figures to the wrong source.
- After leaving a Vega mission, the drawn orbit of Halley's Comet could stay in the mission's place if the orbits of all numbered comets were on. Fixed, with a test.

Two more that I found myself:

- **The view swung to and fro at Venus.** Playing Vega 1 to its end showed it turn from the lander to the balloon and back within seconds. It stays with each long enough now, and a test watches that for all 24 missions with several craft.
- The panel said that both landing places are known to about 150 km, which is not so for Vega 2.

| What | Result |
|---|---|
| All tests | 2,677 passed, in 15 minutes. One more, on memory, was added after that and passes |
| Every mission played to its end, in the app's own scene | 52 of 53 pass, both Vegas among them. Akatsuki's cruise is over a limit, see below |
| Pictures from the app, looked at | 7: Venus, the balloon, the lander on the ground, the comet, the whole path |

**Is there a memory leak? Not in the app.** You asked this when the play-through took 4.3 GB. I had played the missions one after another in a single process, and the tests keep every window that they close: two for each mission. The app has only one window.
Going through all missions four times in one window, it held 118 MB after each round. A new test watches that. The fault in the tests is no. SS-044 in the issues list, still open.

**Akatsuki** fails as it has in each part since it was added: on the years of its cruise each picture takes 1.6 to 1.9 times as long as on Voyager 2's, where my limit is 1.5. I timed it twice with the version from before part 3 and twice with this one: 9.9 and 9.8 ms before, 10.0 and
9.5 ms now, for 95 of 100 pictures. So part 3 did not slow it. At 30 pictures a second there are 33 ms for each.

**Not checked:**

- How it looks in motion to the eye. The tests measure it, but nobody has watched it. That is the part for you to try.
- Why Vega 1's path is up to 212,000 km off the Russian file before the comet. I found no answer.
- The archive does not say outright that the balloons' times are those on Earth. If they were those at Venus, the balloons' paths would be about six minutes early.
- One older test of the paths' lines (`PathGapTests`) failed once with an empty picture while the computer was almost out of memory, and passed each time since. I think that memory was the cause, perhaps by SS-044, but have not proven it.
