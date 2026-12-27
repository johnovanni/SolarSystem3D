# Graphics rebuild, stage 4: results

Date: 2026-12-26. Plan: `2026-12-26-graphics-rebuild-stage4.md`. Branch `graphics-rebuild`, pushed on 2026-12-26 (f2d29e8), not merged.

## What is there now

- **Explore**, on the left: the search, the go-to buttons, every switch and slider of 1.8.1 (its missions come with stage 5), the legend, the catalogs.
  - The search puts first what is meant: an asteroid's own number (16 is Psyche), then a whole name (Halley is the comet and not asteroid 2688), then beginnings, then the rest. Enter goes there.
  - It says when nothing is found, and when only the first 60 are shown.
- **Facts**, on the right: all that 1.8.1 tells of an object, and the keys.
- Two buttons in the upper corners of the picture open and close the panels. In a window narrower than 1,000 at most one is open.
- **The view cube**, lower right: a click on a side, or X, Y and N, looks from there; again looks from the opposite side.
- **Keys for a MacBook** (SS-051): H for the overview, + and − for the zoom, Ctrl+F or Command+F for the search. Home, Page Up and Page Down still work.
- **A file of the last steps**, for the crash that is not explained (SS-058). One file for each run in `%LOCALAPPDATA%\SolarSystem3D\Steps`, on a Mac `~/Library/Application Support/SolarSystem3D/Steps`; the newest 10
  stay, at most 1 MB each. Each line is on its way at once, so it is there also if the app dies the next moment.
  - In it: versions, the graphics card, screens; with times: what is selected and centered on, switches, clock, clicks and drags in short, errors, and every 30 seconds the memory and the pictures a second.
  - Not in it: what is typed, and the name of the user's folder. It is sent nowhere.
  - After a run that did not end as it should, the next start says so once and can show the file. That is also so after the computer was switched off or the app was stopped in the Task Manager.
- Small faults: SS-007 (latitude "-+0.000°", the Moon's distance twice, light time "0.0 min"), SS-014 (moons in view), SS-018 (body size 1.5 read as 2). SS-013 (cut-off bar) was solved with stage 1's bar.

## Found on the way

- **The cube's own tip lay over the cube** and took the clicks. It is now beside it.
- **Tests of the window were slow by design of the test window:** without a screen Avalonia draws one picture after the other before a click is over, about 0.65 s for each click or key. The tests now say themselves when
  it is time for a picture. One test still lets Avalonia do it.
- A fresh reader looked through all changes: no critical fault, five important ones, all mended: lines for debugging that I had left in a test, the search before the catalogs are loaded, its note after other catalogs, the
  order of the search for numbers, and a crash that would never have been told if the app was started again at once. Of the eight smaller ones all but the parts under "Not checked" are mended.

## Speed

Saturn at 700,000 km, one month a second, 1918 x 910 dots, by turns, alone on the computer: 46 and 51 pictures a second; the copy of stage 3 made 59 and 47. The two are alike within what one run differs from another.

## Not checked

- **The Mac:** the owner said of stage 4 on 2026-12-26 that it works. Whether that was on the Mac too was not said.
- **Logging off, or an installer that closes the app:** whether the file then ends as it should. If not, the next start would say once that the app did not end well.
- **Real touch** on the panels, 150 to 200% scaling, several screens, and what Narrator and VoiceOver say.
- The search in the largest catalog in the window itself. To sort out 200,000 names takes 0.18 s in the slow build for tests; the released build is quicker.
- That the file tells enough about the crash: it has not come again.

## Tests

3,368 tests in 18.6 minutes: 3,363 passed. The other five were tests to correct, not faults of the app: one took the time while all else ran beside it (it now runs alone with the other timed ones), three did not expect that a
second message now waits for the first, and one drag was too quick for its limit now that the test window no longer slows it down. After the correction they pass; the app was not changed in between.

## Tried in the real app

The Windows copy was started, stopped by force, and started again: the file of the first run was complete, the next start said so once, and after a normal close the file ends with ENDED.
