# Stage 6: results

Plan: `2026-12-28-graphics-rebuild-stage6.md`.

## Task 1: which test of the new app has taken over

"Ported" tests are in `tests/SolarSystem3D.Desktop.Tests/AsIn181Tests.cs`, under the same name if no other is given. Each was seen to fail with its behavior broken on purpose, but for two: `ThePanelScrollsFromTheKeyboard` (Avalonia does that) and `AfterTheEndTheViewOfCassiniIsAtSaturn`.

**Two faults of the new app came to light and are mended:** when the clock stopped by itself for a landing, a box that one was typing in lost the keyboard, and the rest of the typing worked as shortcuts; and when Huygens' button turned gray, the keyboard was lost instead of going to Cassini's.

| Old test | Now |
|---|---|
| MissionWindowTests: AWindowThatOpensAndClosesIsNoticed | Goes: WPF test tools only (`WindowWatch`) |
| MissionWindowTests: TheOwnersCatalogsAreOutOfReach | Goes: the new tests give each window its own catalog store (`SceneContentTests.BuiltIn`) |
| MissionWindowTests: WithoutAMissionThereIsOnlyTheTab | MissionPanelsTests.TheListHasAllMissionsAndFindsThem |
| MissionWindowTests: DuringAMission | MissionPanelsTests.DuringAMission |
| MissionWindowTests: ANarrowBarNamesOnlyTheLastAndTheNextEvent | MissionPanelsTests.AllMissionTextCanBeReadAndNothingCoversTheCraft |
| MissionWindowTests: AMoonThatIsPassedIsNamedAndRound | NamesAndPickingTests.MoonsAsteroidsAndCometsAreNamedWhenAskedFor, SceneContentTests.TheMoonsInViewAreThoseOfTheOldApp |
| MissionWindowTests: AMoonOutOfViewStaysSimple | Goes: how fine a WPF mesh is; a globe is now drawn by the graphics card |
| MissionWindowTests: NoGestureFitsEverythingOrFlattensTheView | Goes: three gestures of HelixToolkit |
| MissionWindowTests: OneMoonIsNotCalledMoons | Ported |
| MissionWindowTests: MissingPartsOfAMapAreExplained | GlobeMapsTests.WhereAMapHasNoPictureIsSaid, MissionPanelsTests.EveryNoteIsShown |
| MissionWindowTests: TheNoteIsWholeForALandedCraftAndInOrbit | MissionPanelsTests.EveryNoteIsShown |
| MissionWindowTests: PlanetsDrawnTooLargeAreExplained | MissionPanelsTests.EveryNoteIsShown |
| MissionWindowTests: TheNoteComesWhenTheMissingPartShowsAndDoesNotFlicker | Ported |
| MissionWindowTests: ACloseUpIsExplained | MissionPanelsTests.EveryNoteIsShown |
| MissionWindowTests: TheCatalogKnowsWhichMapsHaveBlackAreas | Ported |
| MissionWindowTests: ExploreIsAsItWasAfterSwitchingTabs | Ported |
| MissionWindowTests: TheSpeedBoxOffersAutoOnlyDuringAMission | MissionPanelsTests.AutoIsInTheSpeedBoxOnlyDuringAMission |
| MissionWindowTests: AllMissionTextCanBeRead | MissionPanelsTests.AllMissionTextCanBeReadAndNothingCoversTheCraft |
| MissionWindowTests: NothingCoversTheCraftTheCubeOrTheBar | MissionPanelsTests.AllMissionTextCanBeReadAndNothingCoversTheCraft |
| MissionWindowTests: InTheWholePathNothingCoversTheCraftOrItsName | MissionPanelsTests.InTheWholePathNothingCoversTheCraft |
| MissionWindowTests: InTheWholePathTheWheelGoesOutAndComesBack | Ported |
| MissionWindowTests: TheBarKeepsItsHeight | MissionPanelsTests.TheBarKeepsItsHeight |
| MissionWindowTests: TheRoomForMessagesIsEnough | MissionPanelsTests.TheRoomForMessagesIsEnough |
| MissionWindowTests: TheMarksAreEvenlySpacedAndTellThemselvesApartByShape | MissionPanelsTests.TheMarksTellThemselvesApartByShape |
| MissionWindowTests: SpaceAndEnterPressTheMissionButtonWithTheFocus | MissionPanelsTests.SpaceAndEnterPressTheMissionButtonWithTheFocus |
| MissionWindowTests: AfterAClickSpacePlaysAndPauses | MissionPanelsTests.AClickStartsTheMissionAndOnlyItSaysSo, ExploreTests.AClickOnTheirControlsIsNoneOnThePictureAndGivesTheKeyboardBack |
| MissionWindowTests: SpaceElsewhereStillPlaysAndPauses | ControllerTests.KeysPlayTurnAndShowTheOverview, ExploreTests.SpaceChangesACheckBox |
| MissionWindowTests: CtrlArrowsStepThroughTheEventsAndEscapeClosesTheMessage | MissionPanelsTests.TheArrowsStepThroughTheEventsAndEscapeClosesTheMessage |
| MissionWindowTests: WhatTheKeysMean | ControllerTests.KeysPlayTurnAndShowTheOverview, ExploreTests.InTheSearchTheKeysAreLetters, AsIn181Tests.SpacePlaysFromTheClosedSpeedBox |
| MissionWindowTests: TheTabKeyGoesFromLeftToRight | ExploreTests.TheTabKeyGoesFromLeftToRightAndAllHaveNames |
| MissionWindowTests: AtTheLastEventTheFocusGoesToPrevious | Ported: AtTheLastEventTheKeyboardGoesToPrevious |
| MissionWindowTests: TheFocusCanBeSeenOnEveryNewControl | Ported: WhichButtonHasTheKeyboardCanBeSeen |
| MissionWindowTests: ThePanelScrollsFromTheKeyboard | Ported |
| MissionWindowTests: AfterTheStopTheSpaceBarPlays | Ported: WhenTheClockStopsByItselfSpacePlaysAndABoxKeepsTheKeyboard |
| MissionWindowTests: SpacePlaysFromTheClosedSpeedBox | Ported |
| MissionWindowTests: TheStopLeavesTheKeyboardInABoxThatIsTypedIn | Ported: WhenTheClockStopsByItselfSpacePlaysAndABoxKeepsTheKeyboard (it failed: a fault of the new app, mended) |
| MissionWindowTests: TheListScrollsAndEverythingInItCanBeReached | ExploreTests.InASmallWindowEverythingCanBeReached |
| MissionWindowTests: TheButtonsAndTheFirstFactsAreInViewWithoutScrolling | Ported |
| MissionWindowTests: EveryNewControlHasANameAndTheMessageIsAPoliteLiveRegion | MissionPanelsTests.AScreenReaderIsToldTheMessage |
| MissionWindowTests: TheCraftButtonsWorkFromTheKeyboard | Ported: TheButtonsOfTwoCraftWorkFromTheKeyboard (it failed: a fault of the new app, mended) |
| MissionWindowTests: CassiniHuygensWithTheMouseAndTheKeyboard | Ported: TheButtonsOfTwoCraftWorkFromTheKeyboard, AfterTheEndTheViewOfCassiniIsAtSaturn; the ground: Desktop.MissionTests LandingsHereTests.NoDragTakesTheCameraUnderAnyGround |
| MissionWindowTests: AfterTheEndTheViewOfCassiniStaysOnSaturn | Ported: AfterTheEndTheViewOfCassiniIsAtSaturn |
| MissionWindowTests: TheCraftPanelFitsInEachState | Ported: TheButtonsAndTheFirstFactsAreInViewWithoutScrolling (nothing is cut off, at every event) |
| OuterFiveWindowTests: EveryMissionStartsWithTheKeyboardAndWithTheMouse | Ported: EveryMissionStartsFromTheListAndLeavesAllAsItWas; the mouse: MissionPanelsTests.AClickStartsTheMissionAndOnlyItSaysSo |
| OuterFiveWindowTests: GalileoAndItsProbeWithTheMouseAndTheKeyboard | Ported: LeavingGalileoFromEveryState, TheButtonsOfTwoCraftWorkFromTheKeyboard |
| OuterFiveWindowTests: LeavingGalileoFromEveryState | Ported |
| OuterFiveWindowTests: NowWithJunoAndNewHorizons | Ported |
| OuterFiveWindowTests: TheCatalogsLoadedAgainDuringAFlyby | ControllerTests.NewCatalogsLeaveARideAsItIs |
| ShapeSceneTests: ThePanelSaysWhatIsNotShown | SmallWorldsTests.TheShapeRowSaysWhatThisAppDoesNotDraw |
| ShapeSceneTests: AWorldWithAShapeIsDrawnWithIt | SmallWorldsTests.EveryWorldWithAMeasuredShapeHasItWhenItIsLargeEnough |
| ShapeSceneTests: GoingToItShowsItLarge | SmallWorldsTests.EveryWorldWithAMeasuredShapeHasItWhenItIsLargeEnough, ExploreTests.TheSearchFindsAndGoesThere |
| ShapeSceneTests: TheSunlitSideIsBright | ShapeTests.InTheOpenItIsAsBrightAsAGlobe, PlacesAreDarkWhereTheShapeIsBeforeTheSun |
| ShapeSceneTests: ItTurnsWithTheClock | SmallWorldsTests.AWorldThatTurnsTooFastToShowHoldsStillAndThenCatchesUp, ADateThatIsSetShowsItAsItWasThen |
| ShapeSceneTests: ItIsADotUntilItIsLargeEnough | SmallWorldsTests.EveryWorldWithAMeasuredShapeHasItWhenItIsLargeEnough |
| ShapeSceneTests: PicturesToCompareWithPhotos | Goes: made pictures to look at; `--snapshot` does that |
| ShapeSceneTests: LargerBodiesKeepTheCameraOutside | SmallWorldsTests.ItIsDrawnLargerWithBodySizeAndTheEyeStaysOutsideItsFarthestHill |
| PlayThroughTests: PlayedToItsEnd | Desktop.MissionTests PlayThroughTests.PlayedToItsEnd |
| PlayThroughTests: RidingAtSpeedsChosenByHand | MissionPictureTests.ThePathStaysAtTheCraft, LineTests.APathFromTheSunToNeptuneRunsThroughTheCraft: craft, line and view have one origin now, so they cannot move beside each other |
| PathGapTests: all 2 | Goes: the depth steps of WPF; LineTests.PiecesThatMeetAreOneLineAndOthersLeaveAGap |
| AsteroidDotTests: all 2 | SceneContentTests.EverySmallBodyHasOneDotAtMost, AnAsteroidInTheMiddleIsExactlyThere, MissionPictureTests.AnAsteroidThatIsPassedShows (the torn triangles were WPF's) |
| OrbitLineTests: all 2 | Ported: TheOrbitsAreRound |
| NamesNoteTests: ThereIsANameOrASentence | Ported: NearTheGroundThereIsANameOrASentence |
| MoonsInViewTests: AreThoseOfTheFile | SceneContentTests.TheMoonsInViewAreThoseOfTheOldApp, with the same file |
| StraightDownTests: all 2 | ViewCameraTests.StraightFromThePoleThereIsAPicture, ViewCubeTests.AClickLooksFromThatSideAndAnotherFromTheOpposite |
| ArrowKeyTests: all 2 | ControllerTests.DraggingStopsAFlight, AGestureTakesTheCameraOfAMission; the new app has no arrow keys that turn |
| SnapshotWindowTests: all 4 | SnapshotTests (7); the window is made without focus and off the screen, as before |
| MemoryTests: GoingFromMissionToMissionKeepsNothing | Ported |
| MemoryTests: WhatATestUsedIsLetGoWhenItIsOver | Goes: WPF test windows |
| MemoryTests: AClosedWindowIsLetGoDuringTheTest | Goes: WPF test windows |
| ThinLinesTests: all 9 | Goes: the WPF line class; LineTests (width, edges, places) for the new one |
| RingRendererTests: all 30 | RingTests (11), PlanetRingsTests (3), ControllerTests.HowRingsAreDrawnIsSaidAfterASecondAndTakenBackAfterOne; the rest paints WPF pictures piece by piece, which the new app does not |
| ProjectorTests: ABallThatShowsInThePictureIsInView | ViewCameraTests.ABallIsSeenAsSoonAsAPartOfItCanBe |

`TestApp`, `TestWindow` and `WindowWatch` serve these tests and go with them.

## Tasks 2 to 5: what went, the name, and the check

- **The crash code and the app of version 1 are gone**, and GlobeCore is no longer linked: only that app drew with it. GlobeCore itself is unchanged.
- **The first full run after the move** (2026-12-28, 10:21, commit 0cb033a): 3,698 tests, 3,690 passed, in 32:42. The eight that failed all have a limit in milliseconds. Other programs used the computer at the time (six of its eight threads during the last parts). One by one afterward all passed but two, which were just over: a picture near Saturn 8.3 ms (limit 8), and Galileo's cruise 2.04 times Voyager's (limit 2).
- **Those two against 9804fe7, in turn:** Saturn, seven pairs: the middle value 8.4 ms now, 8.5 ms then. Galileo: 1.68 to 1.78 times now, 1.63 to 1.72 then. Nothing became slower that could be measured.
- **The check** (`--check`) ends after 90 seconds at the latest, not 60 as planned: with the computer fully in use the first picture came about 25 seconds after the start, and it waited for 30. The report also says when the first picture came. Alone: about 10 seconds.
- **105 MB less** for Windows: the files for debugging Skia and HarfBuzz were in the package. It is 161 MB now, before the installer packs it.
- **Links of the About window** were all opened on 2026-12-28. OSIRIS-REx's own site no longer answers, so its lines lead to NASA's page. The site of the names of features (planetarynames.wr.usgs.gov) had an expired certificate that day; it is linked only in `CREDITS.md`.

## Tasks 6 to 8: what could not be tried here

- **The installer's script** was never compiled: Inno Setup is not on this computer. What the script asks of the program was tried: the published program gives 0 and its report, and with a damaged `webgpu_dawn.dll` 1 and "A file of this app cannot be used: webgpu_dawn.dll. ...".
- **`sign.sh` and `release.yml`** were only read, by a YAML reader and `bash -n`. The first real run is the pull request (task 12).
- **The Mac's application** is packed in a new form: .NET's own libraries are inside the program, and beside it are only the four that Apple's signature covers one by one. That form has not run on a Mac yet.
- **Direct3D 11.1**, not 11, is what the app needs: Dawn gives its "core" level only to such cards (read in its source at our commit).
- **The icon of the Mac** is drawn anew by `tools/make_icon.py` after the old one, which was only 256 dots wide.

## Task 9: orbit lines

- **SS-062, the Moon:** its line is the real path from half a month before to half a month after. On 36 dates of three years the ends were up to 3.1% of the distance (12,000 km) apart. Now each place gives way by a share of that gap that grows with the third power of its distance in time. Within 36 degrees of the Moon the line is off by at most 0.016% of the distance from its real path, and by at most 0.89% on the far side.
- **SS-016, Hyperion and Titan:** mended before, together with SS-060 (9d26c02).
- **SS-015 and SS-048** were faults of WPF's drawing and are closed.

## Task 11: the gate

- **Every control of 1.8.1** is in the new app: the buttons, boxes, switches and sliders of both were listed from their source and compared (67 names then, 90 now). Only names for screen readers differ.

### The review of the whole branch

A fresh reviewer read it on 2026-12-28 (at 4ae0f46). Nothing critical. Mended:

1. **The installer could wait forever** if a driver hung after the check had written its answer: the watch ended the program only without an answer. Now it ends it 10 seconds after the answer too, without asking the driver's libraries. The release program, made to hang on purpose, ended after its answer with the right code.
2. One file of 1.8.1 was not in the list of old files; its name has .NET's version in it, so that line is a pattern now.
3. Old files are deleted only if version 1 is in the folder.
4. An error outside the check's own steps is told as the reason, and catalogs that cannot be read open no message there.
5. `sign.sh`, `release.yml` and `Test-Installer.ps1`: what went wrong is printed; the test waits for the end of the uninstaller, and really tests the desktop icon without the box.

Left as it is: whether the Mac's program needs more than `allow-jit`. The unsigned trial on GitHub runs with the same hardened runtime, so task 12 answers it.

Seen by the reviewer in code older than this stage, not looked into: a picture of the Sun is checked only by its first bytes; after a failed reload of the catalogs the status still says "Loading"; an empty answer of JPL would be saved as an empty catalog.

### The last test runs

- **0244fcc**, on a quiet computer: 3,723 tests, 3,722 passed, in 22:07; all with a time limit passed. The one that failed was right: the new About button made the bar at the bottom 3 units higher, and in the smallest window the longest messages were not seen whole. Mended in 659d003.
- **659d003**, the version of the copies in `artifacts/stage6a`: 3,723 tests, 3,722 passed, in 21:09. The one that failed was `NoViewStopsThePicture` for Chang'e 6: 1,224 ms for one picture, limit 1,000. It had failed in the first run of the day too (1,073 ms) and passed in the second. Alone that picture takes 200 ms, once, when Whole path is first pressed; the next slowest of the eight Moon missions measured is 76 ms. The test ran beside ten other test processes. It is now called `NoViewStalls` and runs alone with the other timed tests, with the same limit. The app was not changed.

## After the first try: SS-074 to SS-077

Reported on `artifacts/stage6a` on 2026-12-28, and mended together.

- **SS-074, SS-075, paths after a landing.** A path over the turning ground turned with it for a day after the splashdown, and NEAR's spiral turned with Eros. Riding along, the path now goes five minutes after the touchdown, the impact or the splashdown. A mark with the name stays. For the eight craft that struck the Moon or Mercury and have no landing in the catalog, the place is worked out from the end of the path (`Spacecraft.StruckAt`). In the whole path nothing turns: it is drawn as it was flown.
- **SS-076, the splashdowns.** The nine Apollo command modules are landings now, as the capsules of Chang'e 5 and 6: at the places of the mission reports, with the view from above. Before, the view of the launch, from the side of the launch site, was used for the return too. The missions have one more event, "Into the air", and end a day after the splashdown. Apollo 8, 10 and 11 came down before sunrise, so there the sea is dark. Artemis I and II have no such place: their paths end 360 and about 750 km up. The words on Artemis II say San Diego now, as NASA does, not Baja California.
- **SS-077, no spots on the Sun.** Helioviewer's newest picture was two days old, and only one within a day was shown. Now its newest is shown, up to a week old, if it has none newer; the caption gives the date and says so. The picture lies on the Sun's own longitudes, so its spots go on with the Sun. Compared by eye with NASA's own picture of 2026-12-28 22:15 UTC, the spots were where that has them, but for the group that came round the edge since. NASA's page as a second source was looked at and left: its pictures are colored and have writing on them.
- **Found on the way:** `.gitignore` kept `docs/releases` out of git, and `release.yml` stops without the notes there. The first full run found that the new view of a return had changed the flybys of Earth too (Juno, Galileo and others); those are as in 1.8.1 again. The test that going through the missions keeps no memory failed by scatter: in three pairs of runs, the code of 66df9b7 and this one kept the same. It makes three more rounds now before it says so.

- **e4b6437**, the version of the copies in `artifacts/stage6b`: 3,848 tests, all passed, in 22:26.

## The first builds on GitHub

Both from 3963fbb.

- **2026-12-28, pull request 4, unsigned** (run 52433801471): passed. Windows: 1.8.1 installed; an installer whose program cannot draw stopped and left all 422 files as they were; updated to 2.0.0 with all 234 files in place and the old ones gone; three pictures drawn by the installed app; uninstalled. The Mac: started, drew with Metal. Its picture of Huygens came out 640 x 400, not 1000 x 640; the window of `--snapshot` probably shrinks on that computer's small screen (not proven).
- **2026-12-29, by hand, signed** (run 52616122048): passed. Windows: eight files of the app and the installer signed through Azure, both signatures valid, and the same tests of the installer passed again. The Mac: signed with the owner's Developer ID certificate; Apple's check took 21 minutes and said Accepted; the ticket is in the app, and Gatekeeper's own test says "accepted, Notarized Developer ID". The signed app started, drew with Metal at 59 pictures a second, and made its pictures. So `allow-jit` is the only right that the Mac's program needs.

The owner then tried the files of the signed run on their own Mac and PC (2026-12-29): both work.

GitHub packs every download of a run into a zip of its own, so on the run's page `SolarSystem3D-win-x64.zip` and `SolarSystem3D-mac.zip` are zips inside a zip. A release has the files themselves, without that wrapping. The app's folder holds no archive.
