# Missions stage 3D part 3 results: Chang'e

**Date:** 2026-12-22. **Branch:** `missions-change`, tried by you ("It works, push it"), merged into `main` and pushed to GitHub on 2026-12-22; released as v1.6.0 on 2026-12-23. Part 3 of the plan for the Moon (`2026-12-21-missions-stage3d-moon.md`), built after you said
"Start Chang'e", within the limits you approved on 2026-12-21.

The Missions tab now has forty-three missions, seventeen of them under **"The Moon"**. New are China's four landers: **Chang'e 3, 4, 5 and 6**.

## What's new

- **Chang'e 3** (2013): China's first landing on the Moon, with the rover Yutu.
- **Chang'e 4** (2018 to 2019): the first landing ever on the Moon's far side.
- **Chang'e 5** (2020): samples from the Moon, the first since 1976. Three craft, with a button each: the main craft, the lander and the ascent stage. The capsule skips off the air and
  lands in Inner Mongolia.
- **Chang'e 6** (2024): the same, from the far side, which nobody had done.
- Everything is on the screen. Nothing uses sound.

## Try it

Start the app from a terminal, so that it lives on if Claude restarts:

```powershell
explorer.exe "C:\repos\SolarSystem3D\src\SolarSystem3D.App\bin\Release\net10.0-windows\SolarSystem3D.App.exe"
```

1. **Chang'e 4:** press **Start**, go to **The way down**, and watch it land in Von Kármán.
2. **Chang'e 5:**
   1. Go to **Lift-off**, then **Docking**.
   2. Go to **The capsule is let go**, and let it run to **Home**: down into the air, up again, and down for good.
3. **Chang'e 6:** go to **Into orbit** and press **Whole path** to see its orbits at the Moon. Then go to **Landing** and **Lift-off**.
4. **Search:** type **china**. It finds these four with Tianwen-1.

## How good the paths are

No tracked path of these craft was published. All four are worked out, and **dashed**. The panel says, in the words you approved: "Worked out from published times and orbit sizes, not
tracked. Near the Moon it may be off by tens of km, on the way by hundreds."

I measured them again on China's own figures. These were **not** used to make the paths, so they are a fair check, and a test measures them on the app's own paths:

| Mission | Figure | Published | This path |
|---|---|---|---|
| Chang'e 3 | High point of its orbit before the landing | 100 km | 99.3 km |
| Chang'e 4 | High point of its orbit before the landing | 90 km | 91.7 km |
| Chang'e 4 | Height where it began to brake | 129 km | 128.6 km |
| Chang'e 5 | Tilt of its orbit | about 44° | 43.65° |
| Chang'e 5 | Heading at the lift-off from the Moon | 100.66° | 101.2° |
| Chang'e 5 | Where the empty ascent stage struck | about 0° east | 0.2° west |
| Chang'e 5 | From the air to the landing place | 6,515 km | 6,566 km |
| Chang'e 6 | Tilt of its orbit | about 137° | 137.8° |
| Chang'e 6 | Where the capsule was let go | over the South Atlantic | 27.9° S, 4.9° E: the South Atlantic |

**Where it is worse than the panel's first sentence:** *where along its orbit* a craft was, between two published moments, is not known. There it can be off by much more than tens of km,
up to the other side of the Moon in the weeks when nothing was published. The panel says that this is not known.

**Chang'e 6 is less sure than the others.** Much of what it did was never published. I took that from Chang'e 5, its twin, or set it so that what was published comes out. The table in
`CHANGE6-CREDITS.md` says which is which.

- Its second and third braking are drawn at times of my own, so they are not in the list of events. The third is 20 days before the lander parts, as a plan in the press had it. The path
  then comes in 6° out of the plane of its orbit, which a real flight would avoid. With a shorter wait it would be 0.9°, so the real wait may have been shorter. I kept to the published plan.
- Its panel says so too: "Much of what Chang'e 6 did was not published, and is drawn as Chang'e 5 did it, or as fits what was."
- The exact landing place in Inner Mongolia is not published: the capsule is drawn where Chang'e 5's came down, in the same
  district, and the panel says that the exact place was not published.
- What became of its ascent stage is published only as a plan, so its path ends at the docking.

## Things the sources disagree on

Nine new entries, 112 to 120, in `docs/research/scientific-inconsistencies.md`. Three of them:

- **Chang'e 6 "over the Atlantic".** The newspapers have the capsule meet the air there, 26 minutes before it landed in Inner Mongolia. That is over 11,000 km, too far for 26 minutes.
  From the times it was near Oman.
- **Chang'e 5's round orbit** is published as 200 km up. Its own published times need about 183 km. I kept the times.
- **Chang'e 4's longitude** is printed as west for east in one paper.

## Where the documents came from

`docs/research/change-sources.md` lists every page and paper: its address, size, date and fingerprint (SHA-256). **The files themselves are not in git.** NASA's reports are free to copy, but
these papers belong to their publishers. Your copies are in `private\change-sources`.

Most are in Chinese. I read them with the help of machine translation; no Chinese speaker has checked my reading.

## Found by the owner

- **After an ascent stage struck the Moon, the view drifted away** until the Moon and Earth were tiny, and rushed back at the next event. The craft stayed at one place beside the Sun while the
  Moon went on. Now the view stays 5,000 to 9,000 km from the Moon until the next event. Apollo 12, 14, 15 and 17 did it too, in v1.5.0, and are put right here. The same goes for any craft whose
  path ended at a planet or moon, if you set a date after its end. In your issues list as **SS-025**.

- **At the same impact every flight path went,** the orbiter's too. Now Chang'e 5's own orbit stays, thin, and the stage's last path stays to the place it struck. That path turns with the Moon's
  ground, about 13 degrees a day, so its end stays on the right place, and after some days it no longer lies along the orbiter's. The same for Apollo 12, 14, 15 and 17, and for Galileo after its
  probe is lost. In your issues list as **SS-027**.
- **Chang'e 5 going behind the Moon after the impact is right,** and not changed. The stage is gone, and the orbiter goes on round the Moon about every two hours until it leaves for home. The view
  stays at the Moon, as the plan asks: "the view stays on something visible".

## Found on the way

- **Apollo comes down 6 to 8 km too far west in the sea.** This is in v1.5.0. The tool that made Apollo's paths turned Earth by a rough formula. Found by a new test on Chang'e 5, where it is
  put right. It is in your issues list as **SS-023**; put right afterwards (`2026-12-22-apollo-splashdowns-results.md`).
- **The whole path at the Moon was seen from too far away**, about 930,000 km for Apollo 17: at the end of its stay the app measured from Earth instead of the Moon. Put right, so **Whole
  path** now stands nearer for the Apollo missions while they are at the Moon.
- **The panel's height on the Moon can be a few km less than the published one** (Chang'e 3: "About 15 km up" in the message, about 12 in the panel), as the app's Moon is a smooth ball and the
  real landing places lie below it. It was so before. In your issues list as **SS-024**, not changed.
- **The panel goes over to a landing once.** For days before their landings these craft dip to 15 km above the Moon on every turn, and the panel changed each time (51 times for Chang'e 3).
  Now it changes on the last turn. The Apollo landers follow the same rule.
- **Chang'e 5 at the Moon was first seen from 1.3 million km**, as the app took its launch for its landing on Earth. Put right.

## The fresh review

One fresh reviewer read all of part 3: nothing critical, six important points, seven minor. All six are fixed, and four of the minor ones. Left: the height above (SS-024); Chang'e 5's
round orbit, 156 x 210 km where 200 is published, which its credits say; and one loose test of where the camera looks.

## Checks

- **All tests, after the owner's two finds were fixed:** 2,035 of 2,035 pass (13 minutes on several cores). One older test was changed on the way: it held Cassini's place after its end still in space,
  and now asks that it goes on with Saturn, exactly.
- **Played through again after that, alone:** Chang'e 5, Apollo 12, Apollo 17 and Galileo pass.
- **Speed tests,** alone on a quiet computer: 9 of 9.
- **Each of the four missions played from start to end,** alone: all passed in the afternoon. The first time three of the four had something wrong, or seemed to:
  - **Chang'e 6 stuttered** at about 10 pictures a second at the launch and on the way home. Its 400 orbits were worked out again for every picture, because it goes to the Moon and also lands on
    Earth. Now each picture takes 4.5 thousandths of a second instead of 103. Chang'e 5 had the same fault, less badly.
  - **Chang'e 3's clock** ran 17 seconds past its end. Put right.
  - **Chang'e 6 still pauses once,** 0.1 to 0.35 seconds, about a second after the mission starts, when all its orbits are laid out for the first time. On a slow or warm computer its play-through fails
    on that, or passes the speed limit by a little. In your issues list as **SS-026**, not changed.
  - **Chang'e 4** had one slow picture at the launch, on a computer still warm from the tests. It did not come back.
- **Pictures** drawn by the app itself: the way to the Moon, the orbits, landings and docking. They look right.

## What I did not check

- **I have not used the app by hand.** Everything was checked by tests and by pictures the app drew. Your tries were the first with real clicks, and found the two faults above.
- **The other 39 missions** were not played through again. The tests cover them, but the changed rules (when the panel goes over to a landing, and how the whole path at the Moon is framed)
  also touch the Apollo missions, and in theory Chandrayaan-3.
- **Many Chinese figures** were read by machine translation, as said above.
- **The installer** was not built or tried with these four.
- One test, `PathGapTests`, failed once in some fifty runs before this part, for a reason I never found. It has not failed since.
