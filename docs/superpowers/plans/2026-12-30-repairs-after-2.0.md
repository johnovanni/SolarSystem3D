# Repairs, checks and small things after 2.0

December 30, 2026. Branch `repairs-after-2.0`. From the [architecture review](../../reviews/2026-12-29-architecture/1-summary.md); the owner said yes to the round of repairs and checks, with the small things chosen before.

**Rule:** nothing is pushed until the owner has tried it. Each fault gets a test that fails first.

## 1. Repairs
- **SS-079** Comets: the panel gives the day of the perihelion only. Halley gets the elements of 1986 from JPL Horizons, also when a catalog was downloaded.
- **SS-080** An answer from JPL with far too few rows is refused and the old catalog stays; the panel says what went wrong, also if reading the new one fails.
- **Tidying:** one way from the astronomers' time to UTC; the card is given back if opening it fails; program parts that nothing uses.

## 2. Checks
- GitHub: the tests of Core and Presentation on Windows and on a Mac, for each pull request and each push to main.
- Release: the upgrade from 1.8.1 as well as from the latest; every file of ours must be signed, found by looking and not from a list; the newest building blocks.
- Test runner: `-Quick` for daily work; the slowest test ("played to its end") divided by missions.

## 3. Moons
- **SS-009, SS-010** The axis of a backward orbit turns forward. All 392 outer moons and Phoebe fitted anew to JPL Horizons.
- **SS-061** Pluto's four small moons go round the common center of Pluto and Charon.

## 4. Lines
- **SS-078** During a mission: a thin line for the orbit of each asteroid and comet that it goes to.

## 5. Maps
- An estimate of the newest maps for as many bodies as there are, for the owner to choose from.
- Charon and the mid-sized moons, with maps whose terms allow it.

## Left for later
The rings' shadow (with the eclipse shadows), the heliopause (SS-082), and the larger changes of the review.
