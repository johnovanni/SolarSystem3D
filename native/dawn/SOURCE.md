# Where these files come from

Dawn, https://dawn.googlesource.com/dawn, commit `0538bada48babf48af3401c0a34706536fd46a3d` (branch `chromium/8154`, the one inside Chrome 159.0.8154.113).
Built on 2026-12-25 (US Central time) by GitHub's computers from Google's source with the recipe in [build.yml](build.yml), on the branch `build-dawn` of this repository:

| File | SHA-256 | Run |
|---|---|---|
| `win-x64/webgpu_dawn.dll` | `53ca8db882d9a467d46d64804fca580e1a4aa6f41d2e54114b7f03d697ba48ff` | [51888959676](https://github.com/johnovanni/SolarSystem3D/actions/runs/51888959676) |
| `webgpu.h` | `5e5999774f8438825362a29076db625755e846ceecd7df8f1053d97d577d0162` | 51888959676 |
| `osx-arm64/webgpu_dawn.dylib` | `0ef7cfa624946751a828080cb6b7cd83bd30a35d1b9e7e41ccceed3c5c4db68f` | [51900894455](https://github.com/johnovanni/SolarSystem3D/actions/runs/51900894455) |

- The Mac's build in the first run failed: it compiled too many files at once for the computer's memory. The recipe here is that of the second run, which differs only in how many files are compiled at once.
- The Mac's `webgpu.h` has the same text as this one, with other line endings (its SHA-256 is `44126360bbd35339b3b1ccb8ab5bdf21a4a1109bc05f086b179df5ea5a2734d0`).
- The options that each was built with are in `win-x64/options.txt` and `osx-arm64/options.txt`: Direct3D 11 only on Windows, Metal only on the Mac.
- The licenses of Dawn and of the parts it is built from are in `licenses`.

How to change them: [docs/dawn.md](../../docs/dawn.md).
