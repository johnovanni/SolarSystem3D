"""Keeps the pages of the JPL reports that the early planetary missions were read from, in docs/research/early-planet-reports/, with an index, and the whole reports
in private/early-planet-reports/, which git does not keep. As keep_report_pages.py, which does it for Apollo. Run from the repository root, with Python that has
pypdfium2 and Pillow:  python tools/missions/keep_early_report_pages.py
A report with a copyright notice (copyright=...) has its pages in the private folder too: the index names them and says where the report is to be had.
The reports are downloaded by hand from the addresses below into tools/missions/.cache/early-sources/."""
import os, re

import keep_report_pages as pages

pages.SOURCE = os.path.join(pages.ROOT, "tools", "missions", ".cache", "early-sources")
pages.KEPT = os.path.join(pages.ROOT, "docs", "research", "early-planet-reports")
pages.WHOLE = os.path.join(pages.ROOT, "private", "early-planet-reports")

REPORTS = [
    dict(mission="mariner4", title="Mariner 4", reportFile="jpl-tr-32-881.pdf", url="https://ntrs.nasa.gov/api/citations/19660026657/downloads/19660026657.pdf",
         report="Mariner Mars 1964 Project Report: Mission Operations, JPL Technical Report 32-881, June 15, 1966", copyright="1966, Jet Propulsion Laboratory, California Institute of Technology", sourcePages=[
             dict(page=15, what="the launch, 1964-11-28 14:22:01.309 GMT, and the climb"),
             dict(page=17, what="Table 2, the state at injection and after the course correction, from Earth: where the cruise starts"),
             dict(page=19, what="Table 3, the orbits around the Sun before and after the correction: the check on the cruise"),
             dict(page=20, what="Table 4, the orbit past Mars fitted to the tracking (two decimal points misprinted: a is -2,209.2 km, not -22,092, and e 6.9753, not 0.69753)")]),
    dict(mission="viking", title="Viking 1 and 2", reportFile="jpl-78-38.pdf", url="https://ntrs.nasa.gov/api/citations/19800012912/downloads/19800012912.pdf",
         report="Viking Navigation, JPL Publication 78-38, W. J. O'Neil and others, November 15, 1979", sourcePages=[
             dict(page=58, what="Table 3, the orbits away from Earth, after the Centaur let go"),
             dict(page=59, what="Table 4, the orbits around the Sun, before and after the first course correction"),
             dict(page=64, what="Table 5, the orbits past Mars before the burn, and when the corrections and the burns were"),
             dict(page=65, what="Table 6, orbiter 1's orbits, from the first"),
             dict(page=71, what="Table 7, orbiter 2's orbits, from the first"),
             dict(page=74, what="Table 8, when the engines fired to trim the orbits: the check on where the tracked orbits are joined"),
             dict(page=183, what="Table 2 of its chapter, the corrections, their size, and where each led"),
             dict(page=194, what="Tables 6 and 7 of its chapter, the burns into orbit: start, length and size"),
             dict(page=261, what="the landers let go: the time for Viking 2, 247/19:19:29"),
             dict(page=266, what="Table 9, the landers' way down, reconstructed: separation, burn, entry"),
             dict(page=282, what="Table 16, lander 1 through the air: times, heights and places"),
             dict(page=283, what="Table 17, lander 2 through the air: times, heights and places")])]


def main():
    lines = ["# The early planetary missions' report pages", "",
             "The pages of JPL's reports that the paths of Mariner 4 and Viking 1 and 2 were read from (tools/missions/build_early_paths.py), kept so that every number can be",
             "checked against its page. The digits were read from these pages by eye, enlarged. What disagrees is in docs/research/scientific-inconsistencies.md. The reports were",
             "made for NASA by the Jet Propulsion Laboratory and are given out by NASA's technical reports server; the pages here are from a report without a copyright notice. Written by tools/missions/keep_early_report_pages.py.", ""]
    kept = pages.KEPT
    for r in REPORTS:
        pages.KEPT = pages.WHOLE if "copyright" in r else kept
        section = pages.keep(r)
        if "copyright" in r:
            section = [re.sub(r"^- \[(.*?)\]\(.*?\)", r"- \1", line) for line in section]
            section.insert(3, f"Copyright {r['copyright']}: its pages are not in the repository, only what was read from each. The whole report can be downloaded from the address above.")
        lines += section + [""]
    pages.KEPT = kept
    pages.write_index(lines, "private/early-planet-reports/")


if __name__ == "__main__":
    main()
