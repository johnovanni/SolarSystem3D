"""Packs a published SolarSystem3D.Desktop as a Mac application, on any computer.

    dotnet publish src/SolarSystem3D.Desktop -c Release -r osx-arm64 --self-contained -o out/mac
    python tools/pack-mac.py out/mac 2.0.0 out/SolarSystem3D-mac.tar.gz

On the Mac: double-click the archive, then open the application. It is signed for this computer only ("ad hoc") by the programs that built its parts and has no
certificate from Apple, so the first time macOS asks: System Settings, Privacy & Security, Open Anyway.
"""
import io
import os
import re
import sys
import tarfile
import time

NAME = "Solar System 3D"
PROGRAM = "SolarSystem3D.Desktop"
IDENTIFIER = "com.qapow.solarsystem3d"
OLDEST_MACOS = "26.0"


def plist(version: str) -> bytes:
    keys = {"CFBundleName": NAME, "CFBundleDisplayName": NAME, "CFBundleIdentifier": IDENTIFIER, "CFBundleExecutable": PROGRAM, "CFBundlePackageType": "APPL",
            "CFBundleShortVersionString": version, "CFBundleVersion": version, "LSMinimumSystemVersion": OLDEST_MACOS, "LSApplicationCategoryType": "public.app-category.education"}
    rows = "".join(f"<key>{k}</key><string>{v}</string>\n" for k, v in keys.items())
    return ('<?xml version="1.0" encoding="UTF-8"?>\n<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">\n'
            f'<plist version="1.0"><dict>\n{rows}<key>NSHighResolutionCapable</key><true/>\n</dict></plist>\n').encode()


def pack(folder: str, version: str, archive: str) -> None:
    if not re.fullmatch(r"\d+(\.\d+){1,2}", version):
        sys.exit(f"{version} is not a version such as 2.0.0.")
    for needed in (PROGRAM, "webgpu_dawn.dylib"):
        if not os.path.isfile(os.path.join(folder, needed)):
            sys.exit(f"{folder} has no {needed}: publish for osx-arm64 first.")
    os.makedirs(os.path.dirname(os.path.abspath(archive)), exist_ok=True)
    with tarfile.open(archive, "w:gz") as tar:
        def put(name: str, data: bytes | None = None, mode: int = 0o755) -> None:
            info = tarfile.TarInfo(name)
            info.mode, info.mtime = mode, int(time.time())
            if data is None:
                info.type = tarfile.DIRTYPE
            else:
                info.size = len(data)
            tar.addfile(info, None if data is None else io.BytesIO(data))

        contents = f"{NAME}.app/Contents"
        for name in (f"{NAME}.app", contents, f"{contents}/MacOS"):
            put(name)
        put(f"{contents}/Info.plist", plist(version), 0o644)
        for at, folders, files in os.walk(folder):
            folders.sort()
            inside = os.path.relpath(at, folder).replace("\\", "/")
            base = f"{contents}/MacOS" + ("" if inside == "." else f"/{inside}")
            if inside != ".":
                put(base)
            for file in sorted(files):
                if file.endswith(".pdb"):
                    continue
                with open(os.path.join(at, file), "rb") as data:
                    put(f"{base}/{file}", data.read(), 0o755 if file == PROGRAM or file.endswith(".dylib") else 0o644)
    print(f"{archive}: {os.path.getsize(archive) / 1e6:.0f} MB")


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    pack(*sys.argv[1:])
