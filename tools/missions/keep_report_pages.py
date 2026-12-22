"""Keeps the pages of the Apollo mission reports that the paths were read from, in the repository, with an index, and the whole reports in private/.

Run from the repository root, with Python that has pypdfium2 and Pillow (python -m pip install --user pypdfium2):
    python tools/missions/keep_report_pages.py

For each tools/missions/apollo/MISSION.json with "sourcePages" (and "reportFile", its name in tools/missions/.cache/apollo-reports/), each page is drawn
in grey at 3x and written to docs/research/apollo-reports/MISSION/page-NNN.png; a web page ("reportFile" ending in .htm) is copied as it is. The index,
docs/research/apollo-reports/README.md, says what each page gave. The whole report is copied to private/apollo-reports/, which git does not keep. The reports
are works of the US government (NASA), in the public domain; a contractor's report made for NASA and published by it ("otherDocuments") is kept the same way.
"""
import glob, json, os, shutil

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SOURCE = os.path.join(ROOT, "tools", "missions", ".cache", "apollo-reports")
KEPT = os.path.join(ROOT, "docs", "research", "apollo-reports")
WHOLE = os.path.join(ROOT, "private", "apollo-reports")


def keep(m):
    import pypdfium2 as pdfium
    folder = os.path.join(KEPT, m["mission"])
    os.makedirs(folder, exist_ok=True)
    os.makedirs(WHOLE, exist_ok=True)
    path = os.path.join(SOURCE, m["reportFile"])
    shutil.copy2(path, os.path.join(WHOLE, f"{m['mission']}-{os.path.basename(path)}"))
    lines = [f"## {m['title']}", "", f"{m['report']}: {m['url']}", ""]
    if path.endswith(".htm"):
        shutil.copy2(path, os.path.join(folder, os.path.basename(path)))
        for p in m["sourcePages"]:
            # a table printed as a picture on the web page (Apollo 15): the picture is kept as it is
            name = p.get("file", os.path.basename(path))
            if "file" in p:
                shutil.copy2(os.path.join(os.path.dirname(path), name), os.path.join(folder, name))
            lines.append(f"- [{name}]({m['mission']}/{name}): {p['what']}")
        return lines
    pdf = pdfium.PdfDocument(path)
    for p in m["sourcePages"]:
        name = f"page-{p['page']:03d}.png"
        pdf[p["page"] - 1].render(scale=3.0, grayscale=True).to_pil().convert("L").save(os.path.join(folder, name), optimize=True)
        lines.append(f"- [PDF page {p['page']}]({m['mission']}/{name}): {p['what']}")
    for doc in m.get("otherDocuments", []):
        # another document that set a misprinted figure right (Apollo 10: Boeing's postflight trajectory of the Saturn V), its pages kept the same way
        other = pdfium.PdfDocument(os.path.join(SOURCE, doc["file"]))
        shutil.copy2(os.path.join(SOURCE, doc["file"]), os.path.join(WHOLE, f"{m['mission']}-{os.path.basename(doc['file'])}"))
        lines += ["", f"{doc['title']}: {doc['url']}", ""]
        for p in doc["pages"]:
            name = f"{doc['prefix']}-page-{p['page']:03d}.png"
            other[p["page"] - 1].render(scale=3.0, grayscale=True).to_pil().convert("L").save(os.path.join(folder, name), optimize=True)
            lines.append(f"- [PDF page {p['page']}]({m['mission']}/{name}): {p['what']}")
    return lines


def main():
    sections = []
    for f in sorted(glob.glob(os.path.join(ROOT, "tools", "missions", "apollo", "*.json")), key=lambda f: int("".join(c for c in os.path.basename(f) if c.isdigit()) or 0)):
        m = json.load(open(f, encoding="utf-8"))
        if m.get("sourcePages"):
            sections += keep(m) + [""]
            print(f"{m['mission']}: {len(m['sourcePages'])} pages")
    head = ["# The Apollo mission reports' pages", "",
            "The pages of NASA's Apollo mission reports that the app's Apollo paths were read from (tools/missions/apollo/*.json), kept so that every number",
            "can be checked against its page. Each table row's digits were read from these images by eye, at 3x to 5x; where a row is not used, its",
            "mission's credits page (src/SolarSystem3D.Core/Data/Embedded/Missions/APOLLO*-CREDITS.md) says why, and docs/research/scientific-inconsistencies.md",
            "lists what disagrees. The reports are works of the US government (NASA), in the public domain. The whole reports are kept outside git, in",
            "private/apollo-reports/. Written by tools/missions/keep_report_pages.py.", ""]
    with open(os.path.join(KEPT, "README.md"), "w", encoding="utf-8", newline="\n") as out:
        out.write("\n".join(head + sections))


if __name__ == "__main__":
    main()
