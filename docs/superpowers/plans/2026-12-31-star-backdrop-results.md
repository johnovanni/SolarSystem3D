# The backdrop of stars: results

December 31, 2026. Branch `star-backdrop`. Built from the [design](../specs/2026-12-31-star-backdrop-design.html), which the owner approved.

## What the app now has
- **Stars, Milky Way and ecliptic,** a switch under Explore, off at the start: 2,849 stars down to magnitude 5.5, the Milky Way with the Magellanic Clouds and the Andromeda Galaxy, and the ecliptic as a dashed line with a mark every 30 degrees.
- **Constellations** and **Star names,** two more switches under it, and a slider **Star brightness**.
- **A click on a star** says its name, constellation, magnitude and distance, and that it is not in the Solar System.
- **The panel of each body** has the line "Seen from Earth", such as "In Taurus, 2.3° north of the ecliptic". It is there with the backdrop off too.
- **The stars are files** in AstroCore's new, optional part AstroCore.Stars. Another folder of files can take their place, also while the app runs. The app has no button for that yet.

## Checked against
| What | Result |
|---|---|
| Magnitudes of the 509 stars down to 4.0, Bright Star Catalogue | 0.105 apart (root mean square), after 19 corrections |
| 100 star names, the IAU's list of April 4, 2022 | the same |
| Constellation borders | every tested place is in one constellation only; all 88 are there, with their published sizes |
| Mars and the Moon on December 8, 2022, Jupiter and Saturn on December 21, 2020, Pluto in 2015, the Sun on two days | in the constellations where they were seen |
| Venus before Regulus on July 7, 1959; the days when Mars turned back in 2022 and 2023 | as published |
| Speed on this laptop, the whole Solar System in view, twice each by turns | 60.1 and 60.0 pictures a second without, 59.3 and 59.8 with everything on |

## Choices made while building
1. **The stars are larger and stronger than in the design** (1.6 to 3.4 dots wide at 50 to 95% strength, instead of 1 to 2.4 at 35 to 90%): beside the asteroids they were lost.
2. Their colors are half as strong as in nature. In its full color Aldebaran looked like an asteroid.
3. The Milky Way is pale and at 36% of its picture's strength; at full strength it covered everything.
4. Two stars closer than 60 seconds of arc are one, as for the eye.
5. Only 100 well-known stars have names.
6. A distance is left out when its uncertainty is over 20%, for example for Betelgeuse.
7. The brightest stars have the usual magnitudes, not those of the catalog (note 182 in [the list of mismatches](../../research/scientific-inconsistencies.md)).
8. NASA's picture has no Andromeda Galaxy; it is painted in at its place and size.
9. While a planet before the Sun is watched there are stars, but no lines and names.
10. On the ground by day the air hides the stars. With the air switched off they show.
11. The size of the stars follows the slider Marker size.
12. Stars move with the years, but no other small shift is counted (note 184).

## Terms of the data
The catalog SKY2000 claims no copyright in its description, but many of its values come from other catalogs with terms of their own, ESA's Hipparcos among them. For this free app the credit is given. **Before a game with these stars is sold, this should be looked into again.** The licenses and credits are in AstroCore (`CREDITS.md` of the star set), in THIRD-PARTY-NOTICES.txt and under About.

## Not checked
- The Mac copy was not started; only that the star files are in the right place in it.
- Clicks, switches and the panel were tested by program, not with a mouse on a real screen.
- The speed was measured in one view on this laptop only.
- The new note on the screen for a star set with a mistake was tested, but not looked at.

## Tests
The full run on 426aa5a took 26 minutes: 4,163 of 4,164 passed. The one that failed, `MissionPanelsTests.EveryNoteIsShown`, keeps a list of all notes on the screen, and the new note about the stars was not in it. The list was completed, and the test now also sees that this note is shown; the whole class passed afterwards (22 of 22). Nothing of the app changed after the full run. AstroCore's own 192 tests passed.
