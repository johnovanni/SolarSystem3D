# The missions move into files: results

Part 0 of `docs/superpowers/specs/2026-12-31-more-spacecraft-design.html`. Branch `more-spacecraft`. Agreed by the owner on 2026-12-31: first this, then thin the tests, then the new spacecraft.

## What changed

- Each of the 53 missions has a file, `src/SolarSystem3D.Core/Data/Embedded/Missions/Descriptions/<id>.json`; `missions.txt` gives their order, and `README.md` says what each field means.
- `MissionCatalog.cs` went from 1,681 lines to 44. `MissionFile.cs` reads a file and stops at any slip, with the file's name and what is wrong.
- The source notes that stood in the code are in the files, as `note`. The app does not show them.
- The facts panel no longer knows any mission by name: the special sentences of the Voyagers at Jupiter, Tianwen-1 and Pathfinder are in those missions' files (`accuracy`, `accuracyWhere`).
- The `.paths` files were not touched.

## How it was compared

A small tool wrote down what the program says, once with the old code and once with the new:

- every field of every mission, craft, event and landing place: 6,343 lines. One difference, meant: Tianwen-1's two sentences are now its own;
- the facts panel, messages and automatic speed of every craft at some 150 to 250 dates each, 240,443 lines: no difference.

## Choices made on the way, for review

1. **JSON**, as the program can read it without a new library, and people can read it too.
2. **One file for each mission**, and a list for the order, so that adding a mission touches no other mission's file.
3. **Times as words** ("6 hours", "1.5 days") instead of names of settings in the code. The README keeps the reasons for each.
4. **Full sentences in each file**, also where missions share one (Apollo's sentence on accuracy is in nine files). A file then says all there is; a change to a shared sentence has to be made in each.
5. **A mission's own copy of its main craft's landing, source and accuracy** is now always the same as the craft's. For the 14 Moon missions with a landing it used to be empty, and some others lacked the accuracy. The app does
   not read these copies. Twelve test files chose their missions by them or compared objects; they now say what they mean, and choose the same 13 landing missions as before (checked).
6. **The landing places as entered by hand stay in the tests** (`LandingSites.cs`), so that a slip in a file is noticed.

## Tests

All 4,242 pass, in 27:31 (76 more than before: the reading of the files, and the rules for each file). No test was removed.

## Cost

Reading the files takes about 65 thousandths of a second more at the start (110 instead of 45, measured three times each, in a build that is not prepared for quick starting).
