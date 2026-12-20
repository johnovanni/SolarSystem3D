# Shapes of the small worlds

`build_shapes.py` makes `src/SolarSystem3D.Core/Data/Embedded/Shapes/shapes.bin`: the measured shapes of thirteen asteroids, moons and a comet, and how comet 67P turned.
The app doesn't need it at run time. Sources and credits are in `SHAPES-CREDITS.md` beside the file, and the format is described at the top of the script.

It runs in the venv of `tools/missions` (see the README there):

```
tools/missions/.cache/venv/Scripts/python tools/shapes/build_shapes.py fetch       # about 30 MB into tools/shapes/.cache, which git ignores
tools/missions/.cache/venv/Scripts/python tools/shapes/build_shapes.py build       # about 9 minutes
tools/missions/.cache/venv/Scripts/python tools/shapes/build_shapes.py reference   # the references for the tests; needs NEAR's files, see tools/missions
```
