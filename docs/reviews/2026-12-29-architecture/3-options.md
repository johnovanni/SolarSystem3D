# Architecture review of version 2.0.0: options for what comes next

This goes through your plans and wishes one by one: what is ready, what is missing, and what I would do. The numbers in brackets, such as (6.4), are sections of [the findings](2-findings.md). *Small*, *medium* and *large* are explained there too.

## 1. All plans at a glance

| Plan | How ready the app is | Missing | Size |
|---|---|---|---|
| Thin orbit lines for visited asteroids and comets (SS-078) | Ready | Nothing | Small |
| Maps for Charon and the mid-sized moons | Ready | The turning of these moons in AstroCore (an addition), and good maps | Small for each |
| Eclipse shadows | Nearly | A shadow in the painter of the globes. Add the rings' shadow on their planet at the same time (3.3) | Medium |
| Real stars | Nearly | A star catalog with a license that fits, and a new painter | Medium |
| More missions like those we have (Mariners, ESA, to the Sun, on their way) | Ready | For each: the path, its sources, its tests | Medium for a group |
| Craft around the Earth (Sputnik, early crewed flights, telescopes) | Not yet | A new kind of mission (6.4) | Medium for a trial |
| Missions that users make | Not yet | See part 2 | Large |
| A headset version | Not yet | See part 3 | Large, after a trial |
| Space combat games | The engine only | See part 4 | Large, an app of its own |
| EarthWatch3D for the Mac | The engine, and the packing for the Mac | A new window; its calculations can stay | Large |

## 2. Missions that users make

Steps, each useful by itself:

1. Make the hidden rules open (6.2). Small.
2. A craft brings its own path, instead of the fixed store (6.3). Medium.
3. Missions as data files, the same format for ours and theirs (6.1). Medium.
4. The calculation of a flight, in C#: from here to there, leaving on this day and arriving on that one. Today it exists only in our Python tools (`tools/missions/sun_gravity.py`, `moon_gravity.py`), which made the paths of the Veneras and Vegas. Medium.
5. A panel to plan with. Medium.

**The first useful version** would be: choose two planets and a departure date, see the path and the travel time, and fly it.

## 3. A headset version

What helps already: the drawing engine knows no window, and the shaders accept the off-center pictures that a headset needs. What is missing:

- one picture for each eye, from a small "eye" description instead of the whole camera (6.7);
- one owner of the camera (6.6);
- the parts without a window in a place of their own (6.8);
- names and markers painted by the engine, not by the window (6.7);
- the connection to the headset. We have not tried it at all.

Speed is the open question: a headset wants two pictures 90 times a second, which leaves 11 milliseconds for both. The rings alone took about 7 milliseconds for one picture on this computer's graphics card.

**I recommend:** no preparation now. First a small trial program, once there is a headset to try it on: Earth, the Moon and Saturn, seen with two eyes. It will show which of these points matter.

## 4. Space combat games

- **An app of its own**, not a part of SolarSystem3D. It would use the drawing engine and AstroCore.
- **The craft must be new.** Ours follow a finished path, and the camera and the automatic speed look ahead along it. A ship that someone steers has no finished path. Stretching our craft to do both would spoil both.
- **New in the engine:** many ships at once, explosions, and a painter that the game itself brings along (6.7).
- **Other star systems** would be another model beside this one. The Sun is built into this one as its fixed middle, and that should stay.

**I recommend:** let the first version of a game show what it needs, and only then change the engine.

## 5. Shared libraries ("Cores and Engines")

### A SpaceNavigationCore?

| Option | For | Against |
|---|---|---|
| A new library now | A clear name and place | One more library to keep in step in each app, and nobody to use it yet but SolarSystem3D |
| **Grow AstroCore (my pick)** | It is small and clean, and already has time, directions, orbits and JPL's positions | It becomes a little larger |
| Leave everything here | No work | Each app goes on writing its own |

Add now: the conversion from the astronomers' time to UTC, the common constants, and JPL's distances of the Sun and Moon. Add later, when a second app needs them: the comets' orbits, and the flight calculation of part 2. If that part grows large, it can become SpaceNavigationCore then, with real contents.

### The drawing engine as a library?

| Option | For | Against |
|---|---|---|
| Now | It would be ready | Nobody would use it, so we would be guessing what others need. Each change here would take two steps |
| **When the second app starts (my pick)** | That app shows what is needed | A medium piece of work at that moment |
| Never | No work | Copies that drift apart |

Until then one rule is enough: nothing new in the engine may need more of Core than today.

### Where does our own Dawn come from?

SolarSystem3D has its own copy of the two Dawn libraries in `native/dawn` (15 MB), and the new repository DawnBuild has the same files with the recipe.

| Option | For | Against |
|---|---|---|
| **Keep the copy here, and let the instructions point to DawnBuild (my pick)** | The app can be built from its own repository alone, also without a network and in ten years | The same 15 MB in two places |
| Download it from DawnBuild at each build | One place | Each build needs the network and that repository |

**The C# bridge to Dawn** should stay with the drawing engine and move with it. It is made to fit the engine. DawnBuild is a recipe that runs once in a long while.

### How do apps share a library?

Keep what we have (Git submodules: each app names the exact version it uses). One large repository would mix three kinds of licenses, and packages would add a publishing step to each small change. What is missing is only a check before each release: does an app lag behind, and do the libraries' own tests pass?

## 6. The order that I suggest

| Step | What | Size | Why then |
|---|---|---|---|
| 1 | **Repairs and checks:** the comets' dates, the answers from JPL, the tests on GitHub, the upgrade test, the signature check, the quick test run, the tidying | Several small ones | Everything after it gets safer and quicker |
| 2 | **The small things you have already chosen:** the orbit lines (SS-078); the moons' corrections: the outer moons that drift (SS-009), four oddities in the list of moons (SS-010) and Pluto's small moons (SS-061); then the maps for Charon and the other moons | Small ones | You see them at once |
| 3 | **Shadows:** eclipses, and the rings on their planets | Medium | |
| 4 | **Stars** | Medium | They bring the "guest painter" that other apps need too (6.7) |
| 5 | **The next group of missions.** Before it: one file for each group, the open rules, and the notes and speed taken out of `MissionsViewModel` (6.1, 6.2, 6.5) | Medium | That work pays off with each mission |
| 6 | **A trial with Sputnik** | Medium | It opens the way to crewed flights and telescopes |
| 7 | **One large project:** missions that users make, the headset, a game, or EarthWatch3D for the Mac | Large | You choose, and its preparations come with it |

Steps 2 to 4 are what you approved for the time after 2.0. The order inside them is only a suggestion.
