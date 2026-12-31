"""Put THIRD-PARTY-NOTICES.txt together: the licenses of everything that is installed with the app.

  python tools/make_notices.py            writes the file
  python tools/make_notices.py --check    says whether the file is up to date

The texts come from the packages in NuGet's folder, in the versions that the app uses, from native/dawn/licenses, and from tools/notices, where the packages have none. Run it after a package or Dawn changes.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PACKAGES = Path.home() / ".nuget" / "packages"
OUT = ROOT / "THIRD-PARTY-NOTICES.txt"
APP = (ROOT / "src" / "SolarSystem3D.Desktop" / "SolarSystem3D.Desktop.csproj").read_text(encoding="utf-8-sig")
LINE = "-" * 100


def version(package: str) -> str:
    return re.search(rf'Include="{re.escape(package)}" Version="([^"]+)"', APP).group(1)


def needs(package: str, its_version: str, other: str) -> str:
    """The version of another package that a package asks for."""
    text = (PACKAGES / package.lower() / its_version / f"{package.lower()}.nuspec").read_text(encoding="utf-8-sig")
    return re.search(rf'id="{re.escape(other)}" version="\[?([^",\]]+)', text).group(1)


def of(package: str, its_version: str, *files: str) -> str:
    return "\n\n".join(read(PACKAGES / package.lower() / its_version / f) for f in files)


def read(path: Path) -> str:
    data = path.read_bytes()
    try:
        text = data.decode("utf-8-sig")
    except UnicodeDecodeError:
        text = data.decode("cp1252")
    return "\n".join(line.rstrip() for line in text.replace("\r\n", "\n").replace("\r", "\n").split("\n")).strip("\n\f ")


def dawn() -> str:
    folder = ROOT / "native" / "dawn" / "licenses"
    seen, parts = {}, []
    for path in sorted(folder.iterdir(), key=lambda p: (p.name != "Dawn.txt", p.name.lower())):
        text = read(path)
        name = re.sub(r"(_src)?(_LICENSE.*)?(\.txt)?$", "", path.name)
        if text in seen:
            seen[text].append(name)
            continue
        seen[text] = [name]
        parts.append(text)
    return "\n\n".join(f"--- {', '.join(dict.fromkeys(seen[t]))}\n\n{t}" for t in parts)


def make() -> str:
    avalonia, toolkit = version("Avalonia.Desktop"), version("CommunityToolkit.Mvvm")
    skia = needs("Avalonia.Skia", avalonia, "SkiaSharp")
    harfbuzz = needs("Avalonia.HarfBuzz", avalonia, "HarfBuzzSharp")
    angle = needs("Avalonia.Win32", avalonia, "Avalonia.Angle.Windows.Natives")
    microcom = needs("Avalonia", avalonia, "MicroCom.Runtime")
    dbus = needs("Avalonia.FreeDesktop", avalonia, "Tmds.DBus.Protocol")
    notices = ROOT / "tools" / "notices"
    parts = [
        ("AstroCore", "https://github.com/johnovanni/AstroCore", "MIT License", read(ROOT / "external" / "AstroCore" / "LICENSE")),
        (f"Avalonia {avalonia}", "https://avaloniaui.net/", "MIT License", read(notices / "avalonia.txt")),
        (f"ANGLE (Avalonia.Angle.Windows.Natives {angle})", "https://github.com/AvaloniaUI/angle", "BSD 3-Clause License", of("Avalonia.Angle.Windows.Natives", angle, "LICENSE")),
        (f"CommunityToolkit.Mvvm {toolkit}", "https://github.com/CommunityToolkit/dotnet", "MIT License", of("CommunityToolkit.Mvvm", toolkit, "License.md", "ThirdPartyNotices.txt")),
        ("The constellations of d3-celestial (their lines and borders, changed to fit)", "https://github.com/ofrohn/d3-celestial", "BSD 3-Clause License", read(notices / "d3-celestial.txt")),
        ("Dawn", "https://dawn.googlesource.com/dawn", "BSD 3-Clause License",
         "Dawn, and the projects that its source brings along. Not every one of them is in the library that this app uses.\n\n" + dawn()),
        (f"MicroCom.Runtime {microcom}", "https://github.com/kekekeks/MicroCom", "MIT License", read(notices / "microcom.txt")),
        (f"SkiaSharp {skia} and HarfBuzzSharp {harfbuzz}, with Skia and HarfBuzz", "https://github.com/dotnet/SkiaSharp", "MIT License; the parts below have their own",
         of("SkiaSharp", skia, "LICENSE.txt") + "\n\n" + of("SkiaSharp.NativeAssets.Win32", skia, "THIRD-PARTY-NOTICES.txt")),
        (f"Tmds.DBus.Protocol {dbus}", "https://github.com/tmds/Tmds.DBus", "MIT License", read(notices / "tmds-dbus.txt")),
        (".NET", "https://github.com/dotnet/runtime", "MIT License; the parts below have their own", read(notices / "dotnet.txt")),
    ]
    top = ("Qapow Solar System 3D: third-party notices\n==========================================\n\n"
           "The app includes the software and data below. Its licenses ask that their texts go along with copies of the software. Where the\n"
           "maps, the shapes and the paths of the spacecraft come from is said in the app, under About.\n\n"
           + "\n".join(f"- {name}" for name, *_ in parts) + "\n")
    return top + "".join(f"\n\n{LINE}\n{name}   ({url})\n{license}\n{LINE}\n\n{text}\n" for name, url, license, text in parts)


if __name__ == "__main__":
    text = make()
    if "--check" in sys.argv:
        same = OUT.exists() and OUT.read_text(encoding="utf-8-sig") == text
        print("up to date" if same else "THIRD-PARTY-NOTICES.txt is out of date: run tools/make_notices.py")
        sys.exit(0 if same else 1)
    OUT.write_bytes(b"\xef\xbb\xbf" + text.replace("\n", "\r\n").encode("utf-8"))
    print(f"{OUT.name}: {len(text):,} characters")
