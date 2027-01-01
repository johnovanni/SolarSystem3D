# The missions' files

One file for each mission, `<id>.json`, and `missions.txt`, which gives their order in the app's list. To add a mission: write its file, put its id into `missions.txt`, and add its path
(a `.paths` file in the folder above, made by a tool in `tools/missions`). No program code is needed, unless it lands on a planet or
moon that the app has no facts about yet (`GroundFacts`).

The app reads the files when it starts and guesses nothing. A misspelled field, a date that does not exist or a craft that the mission has not stops it, and the tests before it
(`MissionFileTests`, `MissionCatalogTests`), with the name of the file and what is wrong. Leave out a field that does not apply.

Dates are UTC, as `1969-07-20 20:17` or `1969-07-20 20:17:39.9`. A body is its JPL Horizons number: 399 Earth, 301 the Moon, 499 Mars.
A `note` is for whoever reads the file, mostly where a fact is from. The app does not show it. The sources themselves are in the `*-CREDITS.md` files of the folder above.

## The mission

| Field | What it is |
|---|---|
| `id` | The name of the file |
| `name`, `group`, `operator` | As in the list: the heading it stands under, and who flew it |
| `launch` | The real launch. The path, and so the first event, may start later |
| `end` | Where the clock stops, if not at the end of the first craft |
| `searchWords` | What the search also finds, beside names, places and events |
| `craft` | Its spacecraft. The view follows the first one at the start |
| `events` | In order of date. The first is the launch |

## A craft

| Field | What it is |
|---|---|
| `id`, `name` | For the events and the buttons |
| `inSentence`, `inTimeline` | What to call it at the start of a sentence, and in the timeline, if not by its name |
| `path` | The number of its path in the `.paths` files |
| `source` | Where its path is from, for the facts |
| `accuracy` | Its own sentence on how good the path is, for each label that needs one: `tracked`, `approximate`, `predicted`, `calculated`, `trackedByVolunteers`, `oldArchive`. A `predicted` path needs one: the usual sentence is true for the Voyagers only |
| `accuracyNote` | What to add after that sentence |
| `accuracyWhere` | A sentence for a part that the label does not tell apart: `trackedNearJupiter` (Voyagers), `calculatedDescent` (in the air: Tianwen-1, Pathfinder) |
| `pathNames` | Its own name for a label |
| `end` | Until when it is shown. Without it, until 2050 |
| `endNote`, `gapNote` | What is said after its path has ended without a landing, and while its orbit is not drawn |
| `carriedBy`, `docksWith` | The craft it rides on before its own path starts, and the one it is docked with in a gap of its path |
| `landing` | Where it came down |

## A landing

| Field | What it is |
|---|---|
| `body`, `latitude`, `eastLongitude` | The place, in degrees, seen from the body's center (planetocentric) |
| `mapLatitude` | On Earth (body 399) in place of `latitude`: as on a map and as published, which is up to 0.19 degrees (21 km) from the latitude seen from Earth's center |
| `touchdown`, `place` | When, and the name of the place |
| `decimals` | How many decimals of the place are shown: as many as were published. Without it, 2 |
| `hasGround` | `false` in Jupiter's air |
| `isPublished`, `isPlaceKnown` | `false` if no exact place was published, and if the place drawn is a stand-in |
| `isAtSea` | `true` for a splashdown |
| `placeWord`, `placeNote` | Where the published place is itself not good to 1 km: "approximate", and how well it is known |
| `bodyFixedKm` | On a small world: the place on its measured shape, in km from its center, in the axes that turn with it |

## An event

| Field | What it is |
|---|---|
| `name`, `utc`, `message` | The message is one or two plain sentences, under 160 characters |
| `slowEitherSide` | The automatic speed is slow from this long before the event to this long after it: `20 minutes`, `1.5 days`. Without it, the clock only passes |
| `slowedFor` | What the speed bar says it is slowed for |
| `body` | The body that is passed |
| `craft` | The craft it belongs to, if not the first |

How long it is slow has been, until now:

| Time | For |
|---|---|
| 6 hours | The launch: long enough to watch Earth fall away. A close pass of the Moon, which grows and shrinks over a day |
| 30 minutes | A launch whose path starts on the pad and goes round Earth first: at the usual pace the craft would swing behind Earth in a second. An asteroid passed close by: it stays in view all the way past |
| 1.5 days | A planet |
| 3 hours | A moon |
| 2 hours | An asteroid passed slowly, thousands of km away, as NEAR passed Eros |
| 12 hours | Coming into orbit round a small world, at a walking pace, or round the Moon |
| 10 minutes | A landing. Halley's Comet, passed at 79 km/s |
| 5 minutes | Meeting the air |
| 20 minutes | Venera 9's and 10's burn into orbit, 45 minutes before their landers meet the air. Philae's release |
| 1 hour | A separation, a docking, a burn, the end |
| 1 day | An equinox, a photo, the day of a comet |
| 10 days | Something of which only the day is known: the clock then goes to noon |
