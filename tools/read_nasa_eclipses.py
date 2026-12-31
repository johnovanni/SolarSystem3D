"""Makes tests/SolarSystem3D.Tests/Data/nasa-eclipses.tsv from four pages of NASA's eclipse web site, saved to a folder as SE1901-2000, SE2001-2100, LE1901-2000 and LE2001-2100 with any ending.

The pages: https://eclipse.gsfc.nasa.gov/SEcat5/SE1901-2000.html, SE2001-2100.html, https://eclipse.gsfc.nasa.gov/LEcat5/LE1901-2000.html, LE2001-2100.html
Usage: python -I tools/read_nasa_eclipses.py <folder> <output.tsv>
"""
import html, pathlib, re, sys

folder, out = map(pathlib.Path, sys.argv[1:3])
months = 'Jan Feb Mar Apr May Jun Jul Aug Sep Oct Nov Dec'.split()
rows = []
for page in sorted(folder.iterdir()):
    which = page.name[:2]
    if which not in ('SE', 'LE'):
        continue
    text = html.unescape(re.sub(r'<[^>]+>', '', page.read_text(encoding='latin-1')))
    for line in text.splitlines():
        m = re.match(r'\s*(\d{5})\s+(\d{4}) (\w{3}) (\d\d)\s+(\d\d:\d\d:\d\d)\s+-?\d+\s+-?\d+\s+\d+\s+(\S+)\s+(\S+)\s+(-?\d+\.\d+)(.*)', line)
        if not m or not 1950 <= int(m[2]) <= 2050:
            continue
        rest = m[9].split()
        lengths = rest[3:5] if which == 'LE' else ['-', '-']  # minutes that some of the Moon, and all of it, is in the full shadow
        rows.append((which, f'{m[2]}-{months.index(m[3]) + 1:02}-{m[4]} {m[5]}', m[6], m[8], *lengths))
rows.sort()
with out.open('w', encoding='utf-8', newline='\n') as f:
    f.write('# Eclipses 1950 to 2050 from the lists of F. Espenak and J. Meeus, NASA/GSFC (eclipse.gsfc.nasa.gov/SEcat5 and LEcat5), read 2026-12-30 (tools/read_nasa_eclipses.py). Greatest eclipse in terrestrial time; '
            'type (first letter: T total, A ring-shaped, H both, P partial, N half shadow only); gamma in radii of the Earth; for the Moon the minutes that it is in the full shadow at least in part, and all of it.\n')
    f.write('of\tgreatest\ttype\tgamma\tpartial\ttotal\n')
    for r in rows:
        f.write('\t'.join(r) + '\n')
print(len(rows), 'eclipses:', {k: sum(r[0] + r[2][0] == k for r in rows) for k in ('SET', 'SEA', 'SEH', 'SEP', 'LET', 'LEP', 'LEN')})
