# Where the rings come from

## Saturn's profile: `rings.bin`

How opaque the rings are every 10 km from 74,000 to 137,200 km, made by `tools/rings/build_rings.py` from two measurements by the Ultraviolet Imaging Spectrograph
of NASA's Cassini. It watched a star flicker behind the rings.

| Star | Date | File at NASA's Ring-Moon Systems Node |
|---|---|---|
| Beta Centauri | 2008, day 188 | [UVIS_HSP_2008_188_BETCEN_I_TAU10KM](https://pds-rings.seti.org/holdings/volumes/COUVIS_8xxx/COUVIS_8001/data/UVIS_HSP_2008_188_BETCEN_I_TAU10KM.TAB) |
| Alpha Arae | 2008, day 92 | [UVIS_HSP_2008_092_ALPARA_E_TAU10KM](https://pds-rings.seti.org/holdings/volumes/COUVIS_8xxx/COUVIS_8001/data/UVIS_HSP_2008_092_ALPARA_E_TAU10KM.TAB) |

Beta Centauri is used everywhere but from 131,000 to 133,890 km, where its table has a hole. Alpha Arae fills that. The method is described by Colwell et al. (2010), *Astronomical Journal* 140, 1569.

## The table: `RingCatalog.cs`

| Planet | Places and widths | Sources |
|---|---|---|
| Jupiter | from the node's table | [Ring-Moon Systems Node](https://pds-rings.seti.org/jupiter/jupiter_rings_table.html) |
| Saturn | from the node's table | [Ring-Moon Systems Node](https://pds-rings.seti.org/saturn/saturn_rings_table.html) |
| Uranus | orbits of the rings from table 5; widths from the node's table | [French et al. (2024)](https://arxiv.org/abs/2401.04634); [Ring-Moon Systems Node](https://pds-rings.seti.org/uranus/uranus_rings_table.html) |
| Neptune | rings from the node's table; motion and fading of the arcs from the papers | [Ring-Moon Systems Node](https://pds-rings.seti.org/neptune/neptune_rings_table.html); [de Pater et al. (2018)](https://arxiv.org/abs/1906.11728); [Souami et al. (2022)](https://arxiv.org/abs/2110.12669) |

How Jupiter's dust brightens as you look toward the Sun is read off figure 4 of Throop et al. (2004), *Icarus* 172, 59.

## What is chosen, not measured

- The tints. Saturn's rings and Jupiter's are known to be reddish, and the exact shade here is chosen. So is Neptune's.
- How much light the particles in each of Saturn's rings send back, so that the rings compare as they do in pictures. The A ring's 0.36 is a little below the published 0.4 to 0.6: with more it looked too like the B ring.
- How opaque the B ring is where no light of the star came through. There the table has only a least value, and the app uses its largest, 9.5.
- How Saturn's rings darken as you look toward the Sun: as if each particle were an evenly lit ball, but never below a tenth of full brightness.
- How bright the rings of Jupiter and Neptune are on the screen. In truth they would be almost invisible, and the app says so. Jupiter's are the fainter of the two, above all its two wide outer rings, which would else lie over the sky like a gray sheet.
- That Neptune's rings brighten toward the Sun as Jupiter's do. That is measured for Jupiter only.
- Uranus's rings on the screen. On the lit side each is as bright as a solid sheet of its dark stuff, up to seven times brighter than it would look; on the other side it keeps at least a quarter of that. Each is drawn at least one dot wide. Otherwise they could not be found, and the app says so.
- How bright Neptune's arcs are, and that they are drawn two and a half dots wide. Their lengths are the rounded longitudes of 1989 that Wikipedia's page on the rings of Neptune gives; they were not found in a paper, but for Fraternité's (9.6 degrees).
- The width of Saturn's F ring (30 km), which in truth has several strands that change.
- How Jupiter's rings are cut into even parts, and the width of the Arago ring at Neptune.

## Left out

Saturn's D, G and E rings, Uranus's Zeta, Nu and Mu rings, and the dust along Galatea's path at Neptune: all too faint.
