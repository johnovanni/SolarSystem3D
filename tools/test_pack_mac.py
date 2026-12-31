"""python -m unittest tools/test_pack_mac.py, in the folder of the project."""
import importlib.util
import plistlib
import tarfile
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("pack_mac", HERE / "pack-mac.py")
pack_mac = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pack_mac)

LIBRARY = pack_mac.MACH_O + b"library"


class PackMac(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.out = Path(folder.name)
        self.published = self.out / "published"
        self.published.mkdir()
        for name, data in {"SolarSystem3D.App": pack_mac.MACH_O, "webgpu_dawn.dylib": LIBRARY, "libSkiaSharp.dylib": pack_mac.BOTH_KINDS + b"x",
                           "THIRD-PARTY-NOTICES.txt": b"notices", "SolarSystem3D.App.pdb": b"not for users", "Stars/real-sky/set.json": b"{}", "Stars/real-sky/stars.tsv": b"id"}.items():
            (self.published / name).parent.mkdir(parents=True, exist_ok=True)
            (self.published / name).write_bytes(data)

    def test_the_archive_has_all_and_the_rights(self):
        app = pack_mac.about_the_app()
        pack_mac.pack(self.published, self.out / "a.tar.gz")
        with tarfile.open(self.out / "a.tar.gz") as tar:
            files = {m.name: m for m in tar.getmembers() if m.isfile()}
            inside = f"{app['Product']}.app/Contents"
            self.assertEqual({f"{inside}/{n}" for n in ("Info.plist", "Resources/SolarSystem3D.icns", "Resources/THIRD-PARTY-NOTICES.txt", "Resources/Stars/real-sky/set.json", "Resources/Stars/real-sky/stars.tsv", "MacOS/SolarSystem3D.App", "MacOS/webgpu_dawn.dylib",
                                                        "MacOS/libSkiaSharp.dylib")}, set(files))
            for name, member in files.items():
                self.assertEqual(0o755 if "/MacOS/" in name else 0o644, member.mode, name)
            info = plistlib.loads(tar.extractfile(f"{inside}/Info.plist").read())
            self.assertEqual(b"icns", tar.extractfile(f"{inside}/Resources/{info['CFBundleIconFile']}").read(4))
        self.assertEqual((app["Version"], app["Product"], app["Copyright"], "SolarSystem3D.App", "26.0"),
                         (info["CFBundleShortVersionString"], info["CFBundleName"], info["NSHumanReadableCopyright"], info["CFBundleExecutable"], info["LSMinimumSystemVersion"]))

    def test_the_folder_is_the_same(self):
        pack_mac.pack(self.published, self.out / "A.app")
        self.assertEqual(LIBRARY, (self.out / "A.app/Contents/MacOS/webgpu_dawn.dylib").read_bytes())
        with self.assertRaises(SystemExit):
            pack_mac.pack(self.published, self.out / "A.app")

    def test_what_cannot_be_signed_is_refused(self):
        (self.published / "Avalonia.Base.dll").write_bytes(b"MZ")
        with self.assertRaisesRegex(SystemExit, "Avalonia.Base.dll"):
            pack_mac.pack(self.published, self.out / "a.tar.gz")

    def test_a_missing_part_is_named(self):
        (self.published / "webgpu_dawn.dylib").unlink()
        with self.assertRaisesRegex(SystemExit, "webgpu_dawn.dylib"):
            pack_mac.pack(self.published, self.out / "a.tar.gz")

    def test_missing_stars_are_named(self):
        (self.published / "Stars/real-sky/set.json").unlink()
        with self.assertRaisesRegex(SystemExit, "real-sky"):
            pack_mac.pack(self.published, self.out / "a.tar.gz")


if __name__ == "__main__":
    unittest.main()
