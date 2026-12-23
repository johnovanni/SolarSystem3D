# Apollo's splashdowns put right (SS-023): results

**Date:** 2026-12-22. **Branch:** `apollo-splashdowns`, merged into `main` and pushed to GitHub on 2026-12-22, as you asked ("push it when the tests pass"). You had not tried it yet. No release yet. After you said "Fix the splashdowns".

## What was wrong

The tool that makes Apollo's paths turned Earth with a rough formula from NASA's planet file, about 0.07 degrees behind the true turning. So the nine splashdowns were 7.3 to 8.6 km off, nearly all of it to the west.

It was more than the splashdowns. Every place the reports give over Earth was turned the same way:

- the launch pads of Apollo 8, 10, 11 and 13, about 7.5 km too far west;
- the way up, the departure for the Moon and the entry into the air;
- the course corrections far out, where 0.07 degrees is up to about 440 km.

## What it is now

| Mission | Splashdown off by, before | Now |
|---|---|---|
| Apollo 8 | 8.6 km | 1 m |
| Apollo 10 | 8.3 km | 2 m |
| Apollo 11 | 8.3 km | 2 m |
| Apollo 12 | 8.2 km | 3 m |
| Apollo 13 | 7.8 km | 7 m |
| Apollo 14 | 7.4 km | 12 m |
| Apollo 15 | 7.3 km | 11 m |
| Apollo 16 | 8.2 km | 1 m |
| Apollo 17 | 7.5 km | 4 m |

"Now" is the distance from the place that was published. The published places are themselves rounded, by up to about 1 km.

The four launch pads are within 14 m.

## Do the reports agree with the new paths?

Yes, mostly. Each way between Earth and the Moon joins a row over Earth to a row at the Moon, and gravity must carry the craft from one to the other. That was not used to find the fault.

- **15 of the 18 ways fit better.** Followed on from each end, the two halves of Apollo 8's way home now pass 76 km apart halfway, not 419; Apollo 11's 69, not 531; Apollo 12's 103, not 568; and Apollo 13's way out
  89, not 463.
- **Three fit worse:** Apollo 10's way out (339 km, not 227), Apollo 11's way out (351, not 140) and Apollo 17's way home (616, not 582). I do not know why. All are within the limits you approved.

They are in the list of scientific inconsistencies, item 119.

## What did not change

- Every place at the Moon that the paths go through: landings, lift-offs, impacts and rows.
- Chang'e's paths. Both tools now share one Earth, and it is the same for Chang'e as before.
- The app itself. Only Apollo's nine path files, their credits pages, the tool and the tests changed.

## Tests

- **New:** `ApolloOnEarthTests`, 40 checks of the splashdowns, the pads and 27 places over Earth, against the reports' printed places and the app's own Earth. All 40 failed before. The old tests compared the paths with the
  tool's own places, so they could not see the fault.
- **All tests:** 2,075 of 2,075 pass, in 13:50.

## Not checked

- Nobody has used the app by hand with the new paths. The app drew Apollo 11 and 17 coming down and Apollo 8's whole path, and they look right.
- The missions were not played from start to end again. Only the numbers in the path files changed, not how they are drawn.
- Why three ways fit gravity worse.
- `build_mars_paths.py` turns Earth by the same rough formula for the launch pads of the Mars missions whose way out is worked out from the launch. Those paths go around the Sun, where 8 km does not show, so I left it.
