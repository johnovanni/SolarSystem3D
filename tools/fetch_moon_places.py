"""Fetches the places of the outer moons from JPL Horizons, for fit_outer_moons.py.

  python tools/fetch_moon_places.py <satellites.tsv> <folder>

One file for each moon: Julian date (TDB) and x, y, z in km, J2000 ecliptic, from the middle of its planet; for Pluto's four small moons from the common center of
Pluto and Charon. 1,500 places from 1950 to 2100, or as much of that as JPL has. A moon whose file is there already is left out, so that a broken run can go on.
"""
import json, os, re, sys, time, urllib.parse, urllib.request

CENTER = {'Mars': '499', 'Jupiter': '599', 'Saturn': '699', 'Uranus': '799', 'Neptune': '899', 'Pluto': '9'}  # 9: the common center
FROM, TO, PIECES = 2433282.5, 2488069.5, 1499  # not a whole number of days apart, see SS-008


def ask(moon, planet, start, stop):
    q = {'format': 'json', 'COMMAND': f"'{moon}'", 'EPHEM_TYPE': 'VECTORS', 'CENTER': f"'500@{CENTER[planet]}'", 'REF_PLANE': 'ECLIPTIC', 'REF_SYSTEM': 'J2000',
         'START_TIME': f"'JD{start}'", 'STOP_TIME': f"'JD{stop}'", 'STEP_SIZE': f"'{PIECES}'", 'VEC_TABLE': '1', 'OUT_UNITS': 'KM-D', 'CSV_FORMAT': 'YES', 'TIME_TYPE': 'TDB', 'OBJ_DATA': 'NO'}
    url = 'https://ssd.jpl.nasa.gov/api/horizons.api?' + urllib.parse.urlencode(q)
    return json.load(urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'SolarSystem3D-tools'}), timeout=90))['result']


def places(moon, planet):
    start, stop = FROM, TO
    for attempt in range(6):
        try: text = ask(moon, planet, start, stop)
        except OSError:
            time.sleep(5)
            continue
        if '$$SOE' in text: return text[text.index('$$SOE') + 5:text.index('$$EOE')].strip().splitlines()
        # "No ephemeris for target ... prior to A.D. 1980-JAN-01 00:00:00.0000 TDB" or "after ..."
        limit = re.search(r'(prior to|after) A\.D\. (\d{4})-(\w{3})-(\d\d)', text)
        if not limit: return text
        month = 'JAN FEB MAR APR MAY JUN JUL AUG SEP OCT NOV DEC'.split().index(limit[3].upper()) + 1
        y, m, d = int(limit[2]), month, int(limit[4])
        jd = 367 * y - 7 * (y + (m + 9) // 12) // 4 + 275 * m // 9 + d + 1721013.5
        if limit[1] == 'prior to': start = jd + 2
        else: stop = jd - 2
    return 'no answer'


def main(table, folder):
    os.makedirs(folder, exist_ok=True)
    rows = [l.split('\t') for l in open(table, encoding='utf8').read().splitlines() if not l.startswith(('#', 'id\t'))]
    wanted = {r[0]: r[1] for r in rows if r[0] != '301' and (r[3] == 'ecliptic' or float(r[9]) > 90 or r[0] in ('902', '903', '904', '905'))}
    for k, (moon, planet) in enumerate(wanted.items()):
        file = os.path.join(folder, moon + '.txt')
        if os.path.exists(file): continue
        found = places(moon, planet)
        if isinstance(found, str): print(moon, 'FAILED', found[-300:].replace('\n', ' '), flush=True)
        else:
            with open(file + '.part', 'w') as out:
                for line in found:
                    c = [x.strip() for x in line.split(',')]
                    print(c[0], c[2], c[3], c[4], file=out)
            os.replace(file + '.part', file)
        if k % 25 == 0: print(k, 'of', len(wanted), flush=True)
        time.sleep(0.2)
    print('done')


if __name__ == '__main__': main(*sys.argv[1:])
