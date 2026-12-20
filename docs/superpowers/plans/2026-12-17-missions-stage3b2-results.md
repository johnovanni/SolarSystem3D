# Missions stage 3B2 results: Pioneer 10 and 11, Galileo, New Horizons and Juno

**Date:** 2026-12-19. **Branch:** `missions-outer-five`, on this computer only. Nothing is on GitHub until you have tried it.

With these five, the outer planets are finished. The Missions tab now has sixteen missions.

## What's new

- **Pioneer 10 and 11.** The first spacecraft at Jupiter and at Saturn.
- **Galileo and its probe.** Venus, Earth twice, the asteroids Gaspra and Ida, then eight years around Jupiter. The probe falls into Jupiter's clouds and
  sends data for an hour. Two buttons at the top of the panel choose which one you follow, as with Cassini and Huygens.
- **New Horizons.** Jupiter, Pluto and Charon, then little Arrokoth.
- **Juno.** Over Jupiter's poles again and again. It is still flying: press **Now** and you see where JPL's forecast has it today.
- **The asteroids on the way show with their names** around their event, even with "Asteroids" switched off on the Explore tab.
- **Whole path now shows dashed orbits too,** beside the solid ones.
- Everything is on the screen. Nothing uses sound.

## Try it

1. **Pioneer 11:** press **Next event** to **Saturn**. The line is solid there and dashed everywhere else.
2. **New Horizons:** go to **Pluto** and let it run. It passes Pluto and, 14 minutes later, Charon.
3. **Galileo:** go to **Release** and let it run. The view goes to the probe. Watch it hit Jupiter's air, open its parachute and sink below the cloud tops.
4. At **Arrival at Jupiter** the view goes back to Galileo. Press **Whole path** to see all its orbits. Press **Ride along** to come back.
5. **Juno:** press **Now**, then **Whole path**. Its orbits open like a fan, the solid ones and the dashed ones.
6. With Juno, type the date **1/1/2029**. The panel says why it isn't shown.
7. Try **Voyager 2**, **Cassini–Huygens** and **Perseverance**: they should work as before.

## What you will notice

1. **Galileo takes 25 minutes on Auto, Juno 23.** Galileo needs 11 to reach Jupiter and 14 there. Juno needs 2½ and 20. **Next event** skips ahead.
2. **The probe's last half hour is dark.** The Sun really set there at about 22:46, and the last data came at 23:06. The message says it is night. Below the cloud tops
   you see the marker but not its line, which is inside the globe.
3. **The asteroids are tiny dots or small plain balls.** They really were that small from there. Their real shapes are the work we set aside for group C.
4. **The speed bar no longer blames an event that is over.** In orbit it could say "slowed for ..." for weeks before or after a pass. Now it names an event only while that event slows the
   clock. This changes Cassini's text too. The speeds are the same.
5. **Before Cassini's launch the greyed Huygens button gives no reason any more.** It said "rides on Cassini" for dates when both were still on the ground.
6. **Cassini's line no longer freezes the window** for a moment three days after launch. That was about a third of a second (0.8 the first time) in v1.2.0.

7. **The marker can vanish for a fraction of a second** when a craft swings fast around a planet, as Juno does, because the camera is still on its way and the planet is in between. With Tianwen-1, just
   before its landing, it takes about 2½ seconds. That one was there before.
8. **In a narrow window (1000 pixels) Galileo's 18 events stand close together** on the timeline, and the ring around the current one is partly cut off. Only looks; I left it.

## What is solid, and what is dashed

| Mission | Solid | Dashed |
|---|---|---|
| Pioneer 10 | Nothing | All of it: "Approximate (old NASA files)", and "Predicted" from 1990 |
| Pioneer 11 | Saturn, August 20 to September 5, 1979 | The rest, as Pioneer 10 |
| Galileo | Launch to September 13, 2003 | The last 8 days |
| Galileo probe | Release to its last data | Nothing |
| New Horizons | Launch to July 20, 2026 | After that: JPL's forecast |
| Juno | Launch to November 30, 2026 | After that: JPL's forecast and plan, to September 2, 2028 |

## Where the plan was wrong, or changed

1. **The probe's fall.** I had told you that all of it was measured. NASA's table of it is a calculation, with a model of Jupiter's air from before the flight, and it ends 7.3 km too low.
   So the height comes from the probe's own sensors, and the place from its tracked entry and the wind measured from its signal. The panel says so.
2. **NASA's old Pioneer files contradict themselves.** Where their pieces meet they are up to 127,000 km apart (Pioneer 10, 1983) and 459,000 km (Pioneer 11, 1976). The dashed line is
   eased over each gap, so near eight of them it is more than 10,000 km from the file. The panel gives the largest gap.
3. **Juno's forecast** was made on November 23, 2026, not from tracking to November 30 as the plan said. The panel has the right date.
4. **Comet Shoemaker–Levy 9** hits Jupiter at 07:36 in the app. NASA's 08:06 is when it was seen from Earth. Galileo was nearer and saw it half an hour earlier.
5. **Some heights are not the published ones.** The app says Pioneer 11 at Saturn 20,700 km (21,000), Galileo at Europa 356 (351), at Callisto 131 (138) and at Amalthea 169 (160). Each is the path's own.
   At Europa and Callisto only the moon's size differs: ours is newer.
6. **Juno's moons** are where Juno's own navigators had them, up to 54 km from JPL's usual places. With the usual ones it would pass Ganymede 9 km too low.

## Choices to check

Tell me if you want any of these another way.

1. **Voyager 1 stays before Voyager 2** in the list, as in the plan, although Voyager 2 left 16 days earlier.
2. **Juno's whole path is seen square to its orbits.** From the usual side they all lie on one line and hide the dashed ones. Only Juno is affected.
3. **The asteroids' events are slow for half an hour each way.** With the three hours that moons get, Arrokoth left the view.
4. **Arrokoth's size** (a ball 19.9 km across) is from a paper of 2026 that other scientists have not yet checked. The older figure is 18.3 km.
5. **March to September 2007 of New Horizons** comes from another NASA file than planned, because only that one says it was fitted to tracking.
6. **After the probe's last data** its marker goes, the view stays on Jupiter, and the panel says what happened.
7. **The probe's end note** says that heat and pressure "silenced" it, not "destroyed" it. That is what JPL knew.

## Measured

| | Result | Limit |
|---|---|---|
| Paths against their sources | within 1 km near planets, moons and asteroids, where no join moves them | 100 km |
| The probe's height against its sensors | within 0.07 km, every 10 seconds | 1 km |
| Juno's 89 passes against NASA's list | within 0.5 second | 10 seconds |
| Mission data added | 2.1 MB | 5 MB |
| Fastest speed in orbit on Auto | 5 days a second | 5 days a second |
| Tests | all 1,458 pass: 1,075 core and 383 app | |

**Speed.** Every mission, old and new, was played from launch to end, with every frame timed (the app's own work, in the release build):

- The usual frame takes 1.2 to 3.9 ms, at most 1.2 times Voyager 2's flight. The limit was 1.5 times.
- 95 of 100 frames take under 9 ms. A screen needs one every 13 to 17 ms.
- **Single frames now and then take longer, up to 50 ms.** I had promised "never over 13 ms". That doesn't hold, for Voyager 2 neither. Mostly the computer was doing something else
  in that moment. You are unlikely to see it.
- After a mission's first second, nothing stops the window for over a tenth of a second.

## Sources that disagree

Twenty-nine new entries are in `docs/research/scientific-inconsistencies.md` (38 to 66). Two you may like:

- **NASA's page on New Horizons** gives its height over Pluto as 7,800 km in the text and 12,500 km under a picture. Somebody seems to have taken miles for kilometers.
- **How high Pioneer 11 passed over Saturn:** NASA itself has 20,900, 21,000 and 21,400 km. The tracked path gives 20,745.

## Not checked

- **A real mouse and keyboard on a real screen.** Both were tried with every mission, but with made-up input in a hidden window.
- **The last small fixes** (after the final review) were tested, but not reviewed a second time, to save your plan usage.
- **Speed in the real window with drawing,** or with the full asteroid catalog. The timing used a short one.
- **A real download of asteroids from JPL.** The swap was tested with the app's built-in catalogs.
- **Whether Juno's pass of December 16 went as forecast.** JPL's files have nothing after it yet.
- **The times of Juno's two passes of Io** on any page written after them. They are the path's own.
- **The installer.** There is no new version yet.
- Touch screens and screen readers.

## Pictures and records

- Pictures: `C:\repos\SolarSystem3D\private\snapshots\outer-five\` (the app drew them itself).
- Every decision made while building, and the small things left for later: `C:\repos\SolarSystem3D\private\build-records\2026-12-17-missions-stage3b2-outer-five\progress.md`.

## Added on December 19, after the owner tried it

- **Flashing dots and triangles beside the asteroids (SS-022), fixed.** Each passed asteroid was drawn a second time among the small dots, and that one was torn up close. The same
  fault in Explore, with any asteroid or comet in the middle of the view, is older and fixed too. The owner tried the fix: "it works".
- **Jupiter's poles are filled in** with Juno's pictures (Gerald Eichstädt and John Rogers, CC BY). They were black. The map's credits have the details.
