"""Mends what is wrong or missing in satellites.tsv: names, sizes, and how three moons of Saturn move.

  python tools/mend_satellites.py src/SolarSystem3D.Core/Data/Embedded/satellites.tsv

Run it after build_catalogs.py and calibrate_satellites.py. Running it twice changes nothing more.
"""
import re, sys

# JPL's table of mean elements (ssd.jpl.nasa.gov/sats/elem, read 2026-12-26) has these two misspelled. JPL Horizons has them right.
NAMES = {'519': 'Megaclite', '558': 'Philophrosyne'}

# Mean radii in km that JPL's table (ssd.jpl.nasa.gov/sats/phys_par) lacks. "~": reckoned from the moon's brightness, with a guess of how dark its ground is; the app says "(estimate)".
RADII = {}
# Uranus: measured in Voyager 2's pictures by Karkoschka (2001, Icarus 151, 69), as listed by French and Showalter (2012, Icarus 220, 911), table 1. JPL Horizons
# still has the first ones of 1986, which are 17 to 38% smaller, except for Puck (77).
RADII.update({'706': '21', '707': '23', '708': '27', '709': '41', '710': '35', '711': '53', '712': '70', '713': '36', '714': '45', '715': '81'})
# The same table: Showalter and Lissauer (2006, Science 311, 973) for Cupid, Mab and Perdita. No picture shows their size.
RADII.update({'727': '~9', '726': '~12', '725': '~13'})
# S/2025 U 1: about 10 km across if it is as dark as its neighbors (NASA, 2025-08-19).
RADII.update({'75052': '~5'})
# Saturn: Hedman et al. (2020, arXiv 1912.09192), table 1, after Thomas and Helfenstein.
RADII.update({'613': '12.3', '614': '9.5', '632': '1.45', '633': '2.23', '634': '1.53', '653': '0.33'})
# Daphnis: the mean of 4.6 x 4.5 x 2.8 km; Anthe: 0.5 km. Both IAU 2015, on JPL Horizons.
RADII.update({'635': '3.9', '649': '0.5'})
# S/2009 S 2, a lump in Saturn's B ring that was announced in 2026: no size was found. S/2009 S 1, the other one there, is 0.3 to 0.4 km across.
RADII.update({'65304': '~0.2'})
# Neptune: Showalter et al. (2019, Nature 566, 350): about 17 km, if it is as dark as its neighbors.
RADII.update({'814': '~17'})

# Three moons that calibrate_satellites.py could not fit. It then took 360 degrees / period as the rate of the mean anomaly, though the app also turns the
# orbit itself, so they gained up to 62 degrees a year. Here the anomaly, the axis and the node together make one turn in JPL's period. The mean anomaly at the epoch is
# fitted to about 800 places from JPL Horizons, 1990 to 2050 (Polydeuces) or 2060. What is left is their own swing: Helene and Polydeuces go to and fro
# about a place 60 degrees before and behind Dione, by up to 17 and 32 degrees; Hyperion, held by Titan, by up to 15.
# Hyperion's axis turns backward: JPL's table gives the time for one turn (20.843 years), and only Horizons shows which way. So it is negative here.
MOTION = {'612': {'M_fit_deg': 144.463}, '634': {'M_fit_deg': 207.427}, '607': {'M_fit_deg': None, 'w_deg': None, 'Papsis_yr': '-20.843'}}
MOTION['607'].update(M_fit_deg=56.5417, w_deg='145.9')


def mend(path):
    text = open(path, encoding='utf-8', newline='').read()
    end = '\r\n' if '\r\n' in text else '\n'
    lines = text.split(end)
    head = next(k for k, l in enumerate(lines) if not l.startswith('#'))
    column = {name: k for k, name in enumerate(lines[head].split('\t'))}
    note = '; mended by tools/mend_satellites.py'
    if note not in lines[0]: lines[0] += note
    for k in range(head + 1, len(lines)):
        c = lines[k].split('\t')
        if len(c) < len(column): continue
        moon = c[0]
        if moon in NAMES: c[column['name']] = NAMES[moon]
        if moon in RADII: c[column['radius_km']] = RADII[moon]
        if moon in MOTION:
            for name, value in MOTION[moon].items(): c[column[name]] = value if isinstance(value, str) else f'{value:.5f}'
            year = 365.25
            apsis, node = 360 / (float(c[column['Papsis_yr']]) * year), -360 / (float(c[column['Pnode_yr']]) * year)
            c[column['n_fit_deg_d']] = f"{360 / float(c[column['P_days']]) - apsis - node:.9f}"
        lines[k] = '\t'.join(c)
    open(path, 'w', encoding='utf-8', newline='').write(end.join(lines))


if __name__ == '__main__': mend(sys.argv[1])
