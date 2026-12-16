# Moon maps: results

**Date:** 2026-12-16. **Branch:** `moon-maps`, with `moon-rotations` in AstroCore (additions only), merged and pushed to GitHub on 2026-12-16.

## What's new

- **Io, Europa, Ganymede, Callisto, Titan and Triton have real maps,** turned the right way for any date, with their official surface names
  ("Feature names"). They show in Explore and during the missions.
- **Voyager 2 has a stop at Ganymede** on its timeline, about 15 hours before Jupiter.
- **Close-up button:** near one of these moons, the panel on the right has "Close-up of Triton" (or Io, Titan, Ganymede). "Back to Voyager 2" returns.
- **Titan** is an orange ball of haze, as Voyager 1 saw it. Turn on Feature names to see its surface, which Cassini mapped later in infrared light.

## Try it

1. Missions, **Voyager 1**, then **Io** on the bar, then **Close-up of Io**. Let the clock run for a moment.
2. **Voyager 2**, **Triton**, **Close-up of Triton**. Then press **Back to Voyager 2**, go back five hours (−1h five times)
   and press Close-up again: that is the side in the famous photos.
3. Explore: type **Io** in the search box, choose it, and zoom in. Turn on **Feature names**. Do the same with Titan.

## How it was checked

| Check | Result |
|---|---|
| Rotation of each moon against JPL Horizons, three dates each | within 0.02 degrees |
| The point below the spacecraft in five real photos, against NASA's archive | within 0.1 degrees |
| Four real Voyager photos beside the maps: Io, Callisto, Ganymede, Triton | they match best where they should; turned by 2 degrees (Triton 5) the match is clearly worse, and mirrored there is none |
| Titan and Europa beside a photo | not done: Titan shows only haze, and I chose no Europa photo. Europa's craters and lines are where their names are |

The picture with the photos and maps side by side: `private\snapshots\moons\voyager-photos-and-our-maps.png`.

## Choices to check

1. **At the closest point the Voyagers mostly saw the moons' night sides.** If more than half of what the craft sees is dark, a close-up goes round to the sunlit
   side, and a note in the view says so for as long as that is true.
2. **Much of Triton's north is a plain color,** a third of the moon, with a note, as for Neptune. The far north was in winter darkness when Voyager 2 passed, and the
   rest was not seen well.
3. **Small black areas are left** near the poles of Europa, Ganymede and Callisto, each under 1% of the moon. The text on the right says so.
4. **The colors of Io, Ganymede and Triton are not what the eye would see.** They were made from infrared or ultraviolet light. The text says so.
   Europa and Callisto are black and white.
5. **The message at Io now says 18,800 km, not 18,700.** The app now uses Io's slightly flattened shape, and the height went from 18,748 to 18,753 km.
6. Callisto looks dark because it is: it is the darkest of these moons.

## Good to know

- The maps add about 7 MB to the app.
- With the Ganymede stop, the automatic speed takes about 20 seconds from Ganymede to Jupiter, so Voyager 2 now passes Jupiter about three times slower than before.
- With "Body size" at 100 or more, a close-up can be inside a planet that is drawn too large. A note in the view says how much too large they are.
- Io's volcanoes change it all the time. The map mixes pictures from 1979 and from Galileo, about 20 years later.

## Not checked

- A real mouse and keyboard, and how the close-up feels.
- How much memory the app uses with several moons' maps open at once: about 32 MB each, by arithmetic.
