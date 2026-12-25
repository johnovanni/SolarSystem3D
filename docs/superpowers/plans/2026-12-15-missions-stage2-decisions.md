# Missions stage 2: decisions made for the owner, and small faults left for later

The results and the choices worth trying are in `2026-12-15-missions-stage2-results.md`. This is the full record behind them: what was decided
without asking, why, and what it costs if the decision was wrong. Any of them can be changed.

## Decisions

### What you see and do

| Decision | Why | If it was wrong |
|---|---|---|
| Each flight between events takes about 20 seconds and each event about 30. The whole mission takes 7 to 7.5 minutes. | The design says so. The plan's shorter limit was an arithmetic slip. | The pace is easy to change. |
| The launch is slowed for 6 hours on each side, not 10 days. | Otherwise Earth is a dot within seconds. | The first stretch is longer than it needs to be. |
| The Launch event is where NASA's path starts, about an hour after liftoff. The message gives the real launch time. | There are no path data before that. | Nothing. |
| Going to an event always switches to Ride along. | The design says "go there". | One line to change. |
| The clock waits up to 1.5 seconds at an event, and the camera eases toward a planet. | It keeps the camera calm. | It can feel slow. |
| "Previous event" goes one event further back while the latest one is still running. | Otherwise it could never step back while the clock runs. | Nothing. |
| Turning the wheel during a camera flight changes where the flight ends. The camera is taken back at the start and end of the path. | The view always shows something meaningful. | You may want the wheel to stop the flight. |
| After you set a date, the message is about the latest event by then, or, since 2026-12-25 (SS-050), about the next one if the latest is not near, and Ride along aims the view again. | The text must be true for the date shown. | A view you had turned is lost when you set a date. |
| A craft button tells about that craft only: its latest event, or what comes next for it (2026-12-25, SS-050). It stays so for dates set after that, until an event comes. A craft without events of its own, such as GRAIL's Flow, has the mission's. | While Huygens lands, Cassini's message was "Titan", from months before. | Nothing. |
| In reverse, an event's message stays long enough to read (3 seconds, and 3 words a second), and then "Next:" with the event's name takes its place (2026-12-25, SS-050). | Going back from Jupiter, the message "Jupiter" stayed until the launch, a year and a half earlier. | One number to change. |
| "Slowed for" goes away once the speed is back to half of normal. | It said "slowed for the photo" ten months later. | Nothing. |
| The panel shows the nearest planet and the nearest main moon side by side. | At Jupiter, Io was nearer than Jupiter. | Nothing. |
| "Nearest planet" uses only recognized dwarf planets, not Quaoar or Sedna. | They are not officially dwarf planets. | One list to change. |
| The bar is under the 3D view, not over it. | It would cover the view cube. | The view is about 135 pixels shorter during a mission. |
| In the smallest window the bar names only the latest and the next event. | Eight names don't fit. | Nothing; the full names show under the mouse pointer. |
| The missing parts of Saturn, Uranus and Neptune are filled, as you asked on December 16: Saturn from Hubble's 2022 map, Uranus from Hubble's 2015 map and Voyager 2's photos, Neptune with a plain color and a note. | You chose black for the globes first, and then asked for this. | Jupiter's poles and Pluto's south are still black, with a note. |
| On Uranus the older pictures are matched in color to the newest one, and Voyager's photos give only the average color at each latitude. | The three are up to 40 years apart. East-west detail in the photos is mostly marks of the camera. | Uranus's south pole is probably a little paler than shown. |
| With "Body size" above 1 the planets stay enlarged, and a note says so. | The slider keeps working. | The spacecraft can be inside a planet, with a note beside it. |
| The two Jupiter flybys are solid, "Tracked". | Their author describes such fits, and the distances match published ones within 3 km. JPL's files don't say it themselves. You agreed on December 16. | Two stretches must become dashed. A small change. |
| Three hidden shortcuts of the 3D view are off: Ctrl+Shift+E, Ctrl+Shift+O, and a double click of the middle button. | They could leave the view in a wrong place. The help never listed them. | If you used one, press Home instead. |

### Accuracy

| Decision | Why | If it was wrong |
|---|---|---|
| Heights above planets use each planet's flattened shape. | The plan used the radius at the equator, which made Voyager 2's height over Neptune about 400 km too small. | A wrong number on screen. |
| The 19 visited moons use JPL's positions during the flybys, and move back to the app's own orbits over one day outside them. The plan said 18; its list had 19. | The spacecraft must pass them at the right distance. | Nothing. |
| A visited moon's orbit line can include dates inside a flyby. | It follows from the rule above. | It gives Hyperion's line a hook (SS-016). |
| Moon data carry the internal label "calculated". | The label is never shown. | Nothing. |
| The speed fault of Tethys and four other moons (SS-008) was fixed in this stage. | Voyager 1 and 2 pass Tethys. | The stage grew by one small task. |
| The other misplaced outer moons (SS-009, SS-010) wait. | The Voyagers visited none of them. | They stay wrong, as before. |

### How it is built

| Decision | Why | If it was wrong |
|---|---|---|
| The app draws its own lines and dots, also in Explore. | The 3D toolkit made over 20,000 shapes again at every camera move. Nothing else met the speed limit. It also removed a wide dark band. | Lines in Explore could look different. Two files to undo. |
| A few thin orbit lines may look broken during a close flyby, while the view moves. | At most about 1.3% of the line is missing. The cure would cut off near things in Explore. | It looks a little untidy. The spacecraft's own path was fixed. |
| A craft's path may have no gaps in time; a moon's data may. | Moons are only needed during the flybys. | Nothing. |
| Dashes are made for the camera's position. | They must look like dashes from every distance. | Nothing. |
| An asteroid that was selected is found again by its ID after the list is loaded again. | Its place in the list can change. | Nothing. |
| A new test project for the app. | Clock and window tests need the app itself. | One more small project to keep. |
| Comparing flyby distances with published ones, and the list of event sources, moved to a later task. | They belong together. | Nothing. |
| Test runs and pictures are made off the screen. | You were using this computer. | The real mouse and keyboard were not tried. |
| Small wording and truth faults were fixed right away instead of later. | You would have met them. | Nothing. |

One decision was **taken back:** I had accepted 10.3% fewer pictures a second in 2032 as the worst case. It was not the worst date. The speed was
then improved, and every place measured is now inside the 10% limit.

## Small faults left for later

**In the issues spreadsheet:** SS-007, SS-009, SS-010, and SS-013 to SS-018.

**You might see:**
- In some Whole path views the line runs through the spacecraft's name (Voyager 2 in 1981).
- In the smallest window the name covers Triton, and the message covers Io and the top of Earth at launch.
- Running backward past the launch, the Launch message can flash for an instant.
- Turning the wheel many times during a gentle camera flight can make it quicker than intended.
- If you hold a mouse button just as the clock reaches the start or end of the path, the closing view is skipped.
- A dashed stretch seen almost from its end can be mostly gap.
- Zoomed in very close to the spacecraft, small gaps in its path can come back while the view moves.
- Moons have no maps or true colors. Titan is gray.
- A tap with two fingers on a touch screen still fits everything into the view.
- Display settings that you change during a mission stay changed after you leave it.
- The speed text says "auto" also while the clock is paused.
- Pictures made with `--snapshot` can be taken a moment before the thin lines are drawn exactly.

**Only in the code and tests:**
- The comparison with NASA's files samples only some of the joints between path pieces, and the tool checks its label dates against its own table.
- The flyby test checks distances from the center but not the heights.
- The halfway point of the moons' one-day change is not tested, and that code makes a little more garbage than needed.
- The moon-fitting tool still has the old fault of SS-008 in one branch that is not used now (add to SS-009).
- The limits for Calypso, Methone and S/2025 U 1 are tight.
- The gap between dashes can fall to 2.65 pixels if the camera stops after a very small move, and a comment in `PathLines.cs` should say that
  narrow gaps can show just outside the marker.
- One message test does not check the last message. One function is used only by tests. The launch view has no Core test, and a spacecraft that
  leaves straight along the sunlight is not tested; that matters for stage 3.
- The two tests for the note about black areas were written together with the change, so they were never seen failing.
- `MissionSceneTests.cs` is long and should be split.
- The test for gaps in the spacecraft's path draws the path alone. It should draw the whole view, as you see it.
