"""Makes the Mac's application out of a published SolarSystem3D.Desktop, on any computer.

    dotnet publish src/SolarSystem3D.Desktop -c Release -r osx-arm64 --self-contained -o out/mac
    python tools/pack-mac.py out/mac out/SolarSystem3D-mac.tar.gz                      to try it: signed for one computer only
    python tools/pack-mac.py out/mac "out/Qapow Solar System 3D.app"                   on a Mac, for packaging/mac/sign.sh

Name and version are those in Directory.Build.props. The program is one file, because everything in Contents/MacOS has to be a program or a library that can be signed:
the libraries of .NET are inside it, and the texts and the star sets go to Contents/Resources.

An archive to try is signed "ad hoc" by the programs that built its parts and has no certificate from Apple, so the first time macOS asks:
System Settings, Privacy & Security, Open Anyway.
"""
import io
import os
import sys
import tarfile
import time
import xml.etree.ElementTree as ET
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
PROGRAM = "SolarSystem3D.App"
IDENTIFIER = "com.qapow.solarsystem3d"
OLDEST_MACOS = "26.0"
ICON = "SolarSystem3D.icns"
TEXTS = ("THIRD-PARTY-NOTICES.txt",)
STARS = "Stars/"  # the star sets, which AstroCore.Stars also looks for in Contents/Resources
NEEDED_STARS = "Stars/real-sky/set.json"
MACH_O = b"\xcf\xfa\xed\xfe"  # how a program or library for a 64-bit Mac begins
BOTH_KINDS = b"\xca\xfe\xba\xbe"  # one for Apple's and Intel's chips together


def about_the_app() -> dict[str, str]:
    properties = {e.tag: (e.text or "").strip() for group in ET.parse(ROOT / "Directory.Build.props").getroot().iter("PropertyGroup") for e in group}
    return {k: properties[k] for k in ("Version", "Product", "Copyright")}


def plist(app: dict[str, str]) -> bytes:
    keys = {"CFBundleName": app["Product"], "CFBundleDisplayName": app["Product"], "CFBundleIdentifier": IDENTIFIER, "CFBundleExecutable": PROGRAM, "CFBundlePackageType": "APPL",
            "CFBundleInfoDictionaryVersion": "6.0", "CFBundleShortVersionString": app["Version"], "CFBundleVersion": app["Version"], "CFBundleIconFile": ICON,
            "LSMinimumSystemVersion": OLDEST_MACOS, "LSApplicationCategoryType": "public.app-category.education", "NSHumanReadableCopyright": app["Copyright"]}
    rows = "".join(f"<key>{k}</key><string>{escape(v)}</string>\n" for k, v in keys.items())
    return ('<?xml version="1.0" encoding="UTF-8"?>\n<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">\n'
            f'<plist version="1.0"><dict>\n{rows}<key>NSHighResolutionCapable</key><true/>\n</dict></plist>\n').encode()


def contents(published: Path) -> dict[str, tuple[bytes, int]]:
    """Every file of the application by its place in it, with what it holds and who may start it."""
    for needed in (PROGRAM, "webgpu_dawn.dylib", NEEDED_STARS, *TEXTS):
        if not (published / needed).is_file():
            sys.exit(f"{published} has no {needed}: publish for osx-arm64 first.")
    files = {"Contents/Info.plist": (plist(about_the_app()), 0o644),
             f"Contents/Resources/{ICON}": ((ROOT / "src/SolarSystem3D.Desktop/Assets" / ICON).read_bytes(), 0o644)}
    for file in sorted(p for p in published.rglob("*") if p.is_file() and p.suffix not in (".pdb", ".dSYM")):
        name, data = file.relative_to(published).as_posix(), file.read_bytes()
        if name in TEXTS or name.startswith(STARS):
            files[f"Contents/Resources/{name}"] = (data, 0o644)
        elif data[:4] in (MACH_O, BOTH_KINDS):
            files[f"Contents/MacOS/{name}"] = (data, 0o755)
        else:
            sys.exit(f"{name} is neither a program nor a library for the Mac, so Apple's signature cannot cover it where it is.")
    return files


def pack(published: Path, target: Path) -> None:
    files = contents(published)
    if target.suffix == ".app":
        if target.exists():
            sys.exit(f"{target} is there already.")
        for name, (data, mode) in files.items():
            (target / name).parent.mkdir(parents=True, exist_ok=True)
            (target / name).write_bytes(data)
            (target / name).chmod(mode)
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    whole = f"{about_the_app()['Product']}.app"
    folders = sorted({str(p.as_posix()) for name in files for p in Path(whole, name).parents if str(p) != "."})
    with tarfile.open(target, "w:gz") as tar:
        for name, data, mode in [(f, None, 0o755) for f in folders] + [(f"{whole}/{n}", d, m) for n, (d, m) in files.items()]:
            info = tarfile.TarInfo(name)
            info.mode, info.mtime = mode, int(time.time())
            info.type, info.size = (tarfile.DIRTYPE, 0) if data is None else (tarfile.REGTYPE, len(data))
            tar.addfile(info, None if data is None else io.BytesIO(data))
    print(f"{target}: {target.stat().st_size / 1e6:.0f} MB")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    pack(Path(sys.argv[1]), Path(sys.argv[2]))
