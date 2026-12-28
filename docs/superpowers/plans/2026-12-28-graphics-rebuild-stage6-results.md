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
