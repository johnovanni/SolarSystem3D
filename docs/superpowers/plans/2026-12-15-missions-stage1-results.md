# Missions stage 1 results: precise planets

**Date:** 2026-12-15. **Branches:** `precise-planets` in SolarSystem3D and in AstroCore, merged and pushed to GitHub on 2026-12-15.

## What changed

- The eight planets, Pluto and the Moon now use JPL Horizons positions from 1950 to 2050. Other years use the same formulas as before.
  During 1949 and 2050 they glide from one to the other.
- The positions are a new, optional library in AstroCore, `AstroCore.Ephemeris`. The other apps don't use it. The only change to
  what AstroCore already had is the clock fix below.
- The info panel's "Data source" says where the position comes from. The README's accuracy table is corrected.
- The release build will sign the new file, `AstroCore.Ephemeris.dll`.

## Measured

| Encounter day | Planet | Off by before | Off by now |
|---|---|---|---|
| 1965-07-15 (Mariner 4) | Mars | 36,342 km | 0.5 km |
| 1979-03-05 (Voyager 1) | Jupiter | 98,355 km | 1.0 km |
| 1980-11-12 (Voyager 1) | Saturn | 1,605,967 km | 3.9 km or less |
| 2005-01-14 (Huygens) | Saturn | 3,601,684 km | 3.9 km or less |
| 1986-01-24 (Voyager 2) | Uranus | 1,093,170 km | 2.7 km |
| 1989-08-25 (Voyager 2) | Neptune | 475,314 km | 1.3 km |
| 2015-07-14 (New Horizons) | Pluto | 553,915 km | 1.2 km |

- On 330 other dates (33 per body, none used to make the data), the worst error was 7.4 km. The limit was 100 km. A fresh reviewer
  checked 300 more against JPL and found 8.1 km at worst.
- **Speed:** a step of the Earth view took 3.6 ms on average, against 4.3 ms before (3 runs each).
- **Starting up:** about the same (4.4 to 5.1 s for the test run, both versions).
- **Size:** about 2.8 MB more when compressed, of the 20 MB allowed for the whole project.
- **Tests:** 177 pass in SolarSystem3D and 148 in AstroCore, with no build warnings.

## Try it

1. Pick **Saturn**, set the date to 1980-11-12 and look at "Data source" in the right panel.
2. Set the date to 2050-07-01: the source says the position is changing between the two models. Run time forward into 2051 and
   watch that nothing jumps.
3. Let time run at "1 year / s" from 1945 to 1955 in the Overview.

## Decisions for you

None are open. The one this stage raised is settled:

**The clock conversion in AstroCore is fixed (you approved it on 2026-12-15).** The app turns the clock's UTC into JPL's time scale with
`AstroTime` in AstroCore. Its formula for 1986 to 2005 was missing the last two terms of the published one. The final review found this; it
was there before this work, but the old planets' much larger errors hid it. The terms are restored, and from 1972 on the official leap
seconds are used. Starting from the UTC date on the clock:

| Date | Conversion was off by | Planet was off by | Now |
|---|---|---|---|
| 1986-01-24, Voyager 2 at Uranus | 12.4 s | Mercury 504 km, Uranus 86 km | Mercury 1.3 km, Uranus 2.6 km |
| 1989-08-25, Voyager 2 at Neptune | 4.2 s | Neptune 23 km | 0.6 km |
| 2015-04-15 | 2.0 s | Mercury 114 km | 0.7 km |

- Other apps get this only when they next update AstroCore, and would hardly notice: about 0.002° for the Moon, and 0.05° in how far Mars
  has turned, in 1986.
- Future leap seconds can't be known, so dates up to 2049 assume there are none.
- At New Year 2050 the conversion still steps by 24 seconds, because the formula for later years assumes a slower-turning Earth. It stepped
  by 21 seconds before. Earth moves about 700 km in that time. It can be smoothed out if you ever notice it.

Three more things to know:
- The line of a planet's orbit no longer closes exactly on the far side from the planet. Saturn's ends are up to 6 million km apart
  (0.45% of its distance from the Sun). Real orbits don't close either, but you could notice it if you zoom in there.
- "Semi-major axis", "Eccentricity" and the other orbit figures in the info panel still come from the approximate formulas. Only the
  position changed, and the panel says so.
- The Sun pictures still use the older Earth model to work out which side faces us. They were checked against it, and the difference
  (0.002°) is far too small to see.

## Not checked

- The real installer. Its size is estimated from the built files, because the installer program isn't on this computer.
- Signing the new file: that only runs on GitHub during a release.
- Running time through 1949 or 2050 by hand in the app. The tests check that the steps are smooth at both ends of each year.
- Moons other than ours still use their own formulas. Titan is about 0.5° off; the missions design fixes that in stage 3.

## Found along the way

SS-007 in the issues spreadsheet: the info panel can show a latitude of "-+0.000°" and lists the Moon's distance from Earth twice.
Both were there before this work.
