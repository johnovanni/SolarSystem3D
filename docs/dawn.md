# Dawn, the part that draws on the graphics card

The app (`src/SolarSystem3D.Desktop`) draws with [Dawn](https://dawn.googlesource.com/dawn), Google's implementation of WebGPU, the one inside Chrome. The app carries its own copy in
`native/dawn` and never uses Chrome's. That copy changes only when somebody follows this page.

## What is where

| Path | What it is |
|---|---|
| `native/dawn/win-x64/webgpu_dawn.dll`, `native/dawn/osx-arm64/webgpu_dawn.dylib` | The library, built by GitHub's computers from Dawn's source |
| `native/dawn/webgpu.h` | The description of every command, from the same build |
| `native/dawn/SOURCE.md` | The commit, the options, and the SHA-256 of each file |
| `native/dawn/build.yml` | The recipe. It ran as `.github/workflows/dawn.yml` on the branch `build-dawn` |
| `native/dawn/licenses/` | The licenses of Dawn and of what it is built from; they go with the app |
| `src/SolarSystem3D.Drawing/Dawn/` | Our bridge: the commands, structures and numbers that we use, in C# |

`native/dawn/Dawn.targets` puts the right library beside each program.

On Windows the app asks for Dawn's "core" level, which Dawn gives only to cards with Direct3D feature level 11.1 or higher (`SupportsFeatureLevel` in `src/dawn/native/d3d11/PhysicalDeviceD3D11.cpp`).

## When to change it

Only for a reason: a new Windows, macOS or graphics card that needs it, or a fault that a newer Dawn mends. Not because there is a newer one.

## How to change it

1. Choose a commit. Take the branch of the stable Chrome (`chromium/<number>`, the third number of Chrome's version), not the newest commit.
2. Make a branch `build-dawn` with nothing in it but the recipe as `.github/workflows/dawn.yml`, with the new `DAWN_COMMIT`. Pushing it starts the build: about 20 to 40 minutes for Windows, 10 for the Mac.
   It uses no secrets and publishes nothing.
3. Download the results of the run (`gh run download <run> -n dawn-win-x64`, `dawn-osx-arm64`, `dawn-licenses`, `dawn-source`), each into a new, empty folder. Compare each file with the `sums.txt` beside it.
   The two `webgpu.h` must have the same text (`diff --strip-trailing-cr`; the line endings differ).
4. Put the files into `native/dawn` and write the commit, the date and the sums into `SOURCE.md`.
5. Run the bridge's tests:

   ```bash
   dotnet test tests/SolarSystem3D.Drawing.Tests --filter "FullyQualifiedName~Dawn"
   ```

   They read `webgpu.h` and compare it with our bridge: every structure (size and the place of each field), every number, and the form of every command, and they look for each command in both libraries.
   A difference is named exactly. Mend the bridge until none is left.
6. Run all tests, `pwsh tools/Run-Tests.ps1`, and on both computers the self-check, `--check report.txt picture.png`. Look at the pictures.
7. Keep the new source archive beside the old one, outside this repository (155 MB).

## Where a new Dawn is most likely to differ

- **The nine special commands** that share a picture with the window, and their structures. They are Dawn's own and not part of the standard.
- **Choosing the card by its number** (Windows). The structure for this is described in a C++ header of Dawn only (`LUID`), so the comparison with `webgpu.h` cannot check it. `GraphicsCardTests` do: they open the
  card by its number, and Windows' own software card, which is found the same way.
