"""Makes src/SolarSystem3D.Core/Data/Embedded/Shapes/shapes.bin: the measured shapes of eighteen small worlds, and how comet 67P turned.

Run from the repository root, in the venv of tools/missions (see README.md here):
    python tools/shapes/build_shapes.py fetch|build|reference|halley
    python tools/shapes/build_shapes.py build Mathilde        # only the shapes named, and the others as they are in the written file

fetch      downloads the shapes, and the files that say how each world turns, into tools/shapes/.cache/ (files already there are kept)
build      reads each shape, reduces it, checks it, and writes shapes.bin
reference  writes tests/SolarSystem3D.Tests/Data/shapes-reference.json: spins and heights worked out with NASA's toolkit
halley     prints the two starting angles of the tumbling of Halley's Comet, from where its long axis pointed and over which side of it Vega 2 stood

File format, little-endian:
    8 bytes "SS3DSHP1"; int32 number of shapes
    per shape: int32 the world's id in JPL's catalogs; int32 corners; int32 triangles; float64 greatest radius, km
        x, y, z of each corner as int16: parts of the greatest radius, where 32767 is all of it
        three uint16 corner numbers to a triangle, counterclockwise seen from outside
    int32 number of spin tables; per table: int32 id; int32 dates
        per date: float64 TT Julian date; float64 pole RA, pole Dec, and the angle W of the prime meridian, in degrees (W not cut back to 360)
    32 bytes: SHA-256 of everything before
A shape is in the axes that turn with the world: +z the pole of its spin figures in SmallWorldCatalog.cs, +x its zero of longitude.
"""
import hashlib, heapq, json, os, struct, subprocess, sys

import numpy as np
import spiceypy as sp

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CACHE = os.path.join(ROOT, "tools", "shapes", ".cache", "downloads")
OUT = os.path.join(ROOT, "src", "SolarSystem3D.Core", "Data", "Embedded", "Shapes", "shapes.bin")
REFERENCE = os.path.join(ROOT, "tests", "SolarSystem3D.Tests", "Data", "shapes-reference.json")
AGENT = "SolarSystem3D-tools"

NAIF, PSI = "https://naif.jpl.nasa.gov/pub/naif/", "https://sbnarchive.psi.edu/pds4/non_mission/"
UMD = "https://pdssbn.astro.umd.edu/holdings/pds4-nh_derived:arrokoth_shapemodel_porter2024-v1.0/"
DART = NAIF + "pds/pds4/dart/dart_spice/spice_kernels/"
ROSETTA, THOMAS = NAIF + "ROSETTA/kernels/", PSI + "ast-sat.thomas.shape-models_V1_0/data/"
STOOKE = PSI + "small_bodies.stooke.shape-models/data/"
HYB2, ORX = NAIF + "pds/pds4/hyb2/hyb2_spice/spice_kernels/", NAIF + "ORX/kernels/"
NEAR, NH = NAIF + "pds/data/near-a-spice-6-v1.0/nearsp_1000/data/", NAIF + "pds/data/nh-j_p_ss-spice-6-v1.0/nhsp_1000/data/"

FILES = {                                                                   # folder, SHA-256
    "ROS_CG_K024_OSPCLPS_N_V2.BDS": (ROSETTA + "dsk/", "de782c579dcb5c3a4504fe62187489b0bd5654c2f32d5d05f92ceffd85d1ad2a"),
    "ROS_LU_K012_OSPCLAM_N_V1.BDS": (ROSETTA + "dsk/", "9c04ef58b7b22cbdd868a13b24237788508bfa9b5ba089e6697ca48ac6f33c88"),
    "ROS_ST_K020_OSPCLAM_N_V1.BDS": (ROSETTA + "dsk/", "dc4053e80d64e015a86aa9708ed104024f0e6470984656c68dbf65aee9900a38"),
    "ROS_LUTETIA_RSOC_V03.TPC": (ROSETTA + "pck/", "b4d42ae56a08391ff72c7d6ac3a9f6f2c6ecddcdf3f081c862f0919e23ce0b6f"),
    "ROS_LUTETIA_RSOC_V03.TF": (ROSETTA + "fk/", "88b7ad6e1bc04dd6ebca124c771c2780d6f33c348acd0f8aa914cca428056346"),
    "ROS_STEINS_V05.TPC": (ROSETTA + "pck/", "cfdc8738633af838008c6f67c23019c5179c4fc7888a5653f06b7a3dfbc846c1"),
    "ROS_V38.TF": (ROSETTA + "fk/", "0ae0efe386e897e280c5947ca1d8a2f0248c6d70529d2a01d6d3f04fe426eaed"),
    "CATT_DV_145_02_______00216.BC": (ROSETTA + "ck/former_versions/", "a3012a8dad9e2d1cb81f8d4d9d0e42255fec764870f4f4a8a2f943ed028bea9a"),
    "CATT_DV_223_02_______00302.BC": (ROSETTA + "ck/former_versions/", "437cbabbea74fc8cbff0bcb25a7e5850f84b274dac7598e97a515fa5d97fbbf5"),
    "CATT_DV_257_03_______00344.BC": (ROSETTA + "ck/", "b4fab9936f22927da942b6ad953c0f038c38e495e0f238d1133013534e1467ea"),
    "ryugu_shape_sfm_50k_v20200815.bds": (HYB2 + "dsk/", "236bf8bdc329ffcb8af5012de42ec939e1bd79e76c85c53669ae82b67d70473d"),
    "ryugu_v10.tpc": (HYB2 + "pck/", "5c06e668bbc96fdd1c7a5e027543a5b8f8b70d75bc2dbb5e171b24389d0db10c"),
    "bennu_g_06370mm_alt_obj_0000n00000_v021.bds": (ORX + "dsk/", "310b2178416f7c74d7556421f6057f1d9a0a1c35dd0e1a22445aa5b374ba9fbe"),
    "bennu_v17.tpc": (ORX + "pck/", "cdb4bc04f2869d32503db87bddd5a9ab8ea59b6ae91a39cd144e5d9e93339a0a"),
    "dawn_vesta_grv_icq0128_v1.bds": (NAIF + "DAWN/kernels/dsk/", "c7f75ea3d2ea671e76ff5e523b5f648c1e12360b5a37912d2a7522e0273fe4ad"),
    "dawn_vesta_grv221108_v1.tpc": (NAIF + "DAWN/kernels/pck/", "bb17489f6d933124b502a3a9a5e3491a0d94ab34bb06a7addfa760bd8c681278"),
    "dawn_ceres_v06.tpc": (NAIF + "DAWN/kernels/pck/", "61464a051cd0d5e374d7778fe41edc0e2199a7bf8db0a61435c03d21e344c799"),
    "pck00011.tpc": (NAIF + "generic_kernels/pck/", "3dff7b1dbeceaa01f25467767d3fa25816051c85d162d1edf04acb310ee28bb1"),
    "naif0012.tls": (NAIF + "generic_kernels/lsk/", "678e32bdb5a744117a467cd9601cd6b373f0e9bc9bbde1371d5eee39600a039b"),
    "ver64q.tab": (PSI + "gaskell.ast-eros.shape-model_V1_1/data/vertex/", "de97008ff2c865039a51aa29ec13441ac3c87bd5cb27879091cb488c74fcb6dd"),
    "erosatt_1999304_2001151.bpc": (NEAR + "pck/", "26e4bc6ae54d711955b3fb300f2865c1d202ab8bd052472803519c2b1221abd2"),
    "phobos_ver64q.tab": (PSI + "gaskell.phobos.shape-model/data/", "b054bd2e53057f8d52286483a1b78cef1f6de802d7ca6b6d9310ca287dae2f2b"),
    "951gaspra.tab": (THOMAS, "ec751b328485ad20e9625395d7634e7f75c7167c615357b03cb8c94d3d6590b0"),
    "243ida.tab": (THOMAS, "44a3a6752ce6bd34a4796485144429dc3d7cd9d2c7a6409636348f30876c95df"),
    "253mathilde.tab": (THOMAS, "0b4acb5a2bc47697b9bb4d7c1e2a6a42e330bda3b241c10da2376c2a19ebae66"),
    "253mathimg.tab": (THOMAS, "f0ad2894719b09efbcde47e27074fcdc68f3afddd7b852d920ea26d2e357b6b0"),
    "m2deimos.tab": (THOMAS, "9a4dbc132c7546acb2ef26a386d306f155519f0988c8052acb2276ddeb7ca2fd"),
    "1682q1halley.tab": (STOOKE, "e9437ac850060a4c527d1045e028ac28f58bfe0386fc1da0bf50405b8128b824"),
    "arrokoth_porter_2024_v01.obj": (UMD, "be05f22df9c985d4bcaa87d2b62a761c100aa02750433d3cf03dc0c5f529f3b5"),
    "didymos_g_09309mm_spc_0000n00000_v003.bds": (DART + "dsk/", "be3f50cdbbe2dfdf7f16f23d40df8972044adf45ce13e821db0b79205a93ccac"),
    "dimorphos_g_01940mm_spc_0000n00000_v004.bds": (DART + "dsk/", "dce2cb662822448f6e765e6cfa568e0024af627e13eb7c9c44c55008a8b4b1e9"),
    "didymos_system_15.tpc": (DART + "pck/", "c36bf56a5f93cb1f4ddc1eb09623a628b82ac225bb08e86c8a34c03cf7355600"),
    "lcy_donj_k548_iso20m_v10.bds": (NAIF + "LUCY/kernels/dsk/", "4de93b1d1e7a8d75dd551330b562924af47153a08caee0c3b4ee30f35e393f72"),
    "donaldjohanson_v12.tpc": (NAIF + "LUCY/kernels/pck/", "c45817cad95c54e2a4c8c59d0b7944418b68e2b52409a1485d128afbc9da1021"),
    "psyche_shepard2021_k003_v1.bds": (NAIF + "PSYCHE/kernels/dsk/", "b1d71a82b68d299413886575cde90e6846fa1f573909b9b41b71eaa54f976349"),
    "psyche_v01.tpc": (NAIF + "PSYCHE/kernels/pck/", "db3022d92851b6a1cf61e9fb0204f98a4977a49c92268f94a4d13f3ece7dad56"),
    "nh_arrokoth_002.tpc": (NH + "pck/", "9ef74786e707926f215f0e94e61981bf29ea35c8ed1206be575465edb1dbe1b1"),
}

COMET, COMET_FRAME = 1000012, "67P/C-G_CK"
SMALL, LARGE = 12_000, 25_000                                               # the most triangles


# ---- reading

def at(name):
    return os.path.join(CACHE, name)


def from_dsk(name):
    handle = sp.dasopr(at(name))
    segment = sp.dlabfs(handle)
    corners, plates = sp.dskz02(handle, segment)
    v = np.vstack([sp.dskv02(handle, segment, s, min(5000, corners - s + 1)) for s in range(1, corners + 1, 5000)])
    t = np.vstack([sp.dskp02(handle, segment, s, min(5000, plates - s + 1)) for s in range(1, plates + 1, 5000)]) - 1
    sp.dascls(handle)
    return v, t


def from_gaskell(name):
    """Corner and triangle tables; the corners on the edges of the six faces are in the file more than once."""
    rows = open(at(name)).read().split("\n")
    corners, plates = map(int, rows[0].split())
    v = np.array([r.split()[1:] for r in rows[1:corners + 1]], float)
    return v, np.array([r.split()[1:] for r in rows[corners + 1:corners + plates + 1]], int) - 1


def filled(grid, lats, lons, unseen):
    """Mathilde's table has one and the same radius wherever NEAR saw nothing, also in single cells among seen ground, where it would stand up as a spike. There the ground is made to run
    smoothly between the measured places, and little by little back to that radius far from them: the smallest sum of squared slopes, with a weak pull to it."""
    r = np.array([[grid[a, o] for o in lons] for a in lats])
    known = r != unseen
    step, pull = np.radians(lats[1] - lats[0]), 8.0                           # the pull wins from about 20 degrees off
    east = 1 / np.maximum(np.cos(np.radians(lats)), 0.5 * step)[:, None] ** 2
    out = r.copy()
    for _ in range(20_000):
        padded = np.vstack([out[:1].mean(keepdims=True) * np.ones((1, len(lons))), out, out[-1:].mean(keepdims=True) * np.ones((1, len(lons)))])
        new = (padded[:-2] + padded[2:] + east * (np.roll(out, 1, 1) + np.roll(out, -1, 1)) + pull * step ** 2 * unseen) / (2 + 2 * east + pull * step ** 2)
        change = np.abs(np.where(known, 0, new - out)).max()
        out = np.where(known, out, new)
        if change < 1e-5:
            break
    for pole in (0, -1):
        out[pole] = out[pole].mean()
    print(f"    {known.mean():.0%} of the table is measured; the rest is filled in")
    return {(a, o): out[i, j] for i, a in enumerate(lats) for j, o in enumerate(lons)}


def from_grid(name, west, unseen=None, longitude_first=False):
    """A radius every few degrees. The longitudes count WEST on Gaspra and Mathilde and EAST on Ida, Deimos and Halley, by the labels of the files. Halley's has the longitude before the latitude."""
    latitude, longitude, radius = np.loadtxt(at(name)).T
    if longitude_first:
        latitude, longitude = longitude, latitude
    keep = longitude < 360
    grid = {(round(a, 3), round(o, 3)): r for a, o, r in zip(latitude[keep], longitude[keep], radius[keep])}
    lats, lons = sorted({k[0] for k in grid}), sorted({k[1] for k in grid})
    if unseen is not None:
        grid = filled(grid, lats, lons, unseen)
    if west:
        lons = [lons[0]] + lons[:0:-1]                                      # so that they still run eastward
    v, ring = [[0, 0, -grid[-90.0, lons[0]]]], []
    for a in lats[1:-1]:
        ring.append([len(v) + k for k in range(len(lons))])
        for o in lons:
            east, r = np.radians(-o if west else o), grid[a, o]
            v.append([r * np.cos(np.radians(a)) * np.cos(east), r * np.cos(np.radians(a)) * np.sin(east), r * np.sin(np.radians(a))])
    v.append([0, 0, grid[90.0, lons[0]]])
    n, t = len(lons), []
    for k in range(n):
        t.append((0, ring[0][(k + 1) % n], ring[0][k]))
        t.append((len(v) - 1, ring[-1][k], ring[-1][(k + 1) % n]))
    for low, high in zip(ring, ring[1:]):
        for k in range(n):
            a, b, c, d = low[k], low[(k + 1) % n], high[(k + 1) % n], high[k]
            t += [(a, b, c), (a, c, d)]
    return np.array(v, float), np.array(t)


def from_obj(name):
    v, t = [], []
    for line in open(at(name), encoding="utf-8"):
        if line.startswith("v "):
            v.append(line.split()[1:4])
        elif line.startswith("f "):
            t.append([c.split("/")[0] for c in line.split()[1:4]])
    return np.array(v, float), np.array(t, int) - 1


def welded(v, t):
    """Corners at one place become one, and triangles that close up to nothing go."""
    _, first, same = np.unique(np.round(v / np.abs(v).max(), 9), axis=0, return_index=True, return_inverse=True)
    t = same.reshape(-1)[t]
    t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 2] != t[:, 0])]
    used = np.unique(t)
    number = np.full(len(first), -1)
    number[used] = np.arange(len(used))
    return v[first[used]], number[t]


def volume(v, t):
    a, b, c = (v[t[:, k]] for k in range(3))
    return float(np.einsum("ij,ij->i", a, np.cross(b, c)).sum() / 6)


def check_closed(name, t):
    """Every side of a triangle is also a side of exactly one other, which runs along it the other way."""
    sides = np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]])
    there = {tuple(s) for s in sides.tolist()}
    if len(there) != len(sides) or any((b, a) not in there for a, b in there):
        raise SystemExit(f"{name}: the surface is not closed: stop.")


# ---- fewer triangles

def reduce(v, t, most):
    """Garland and Heckbert's way (1997): the side whose loss moves the surface least goes first. A side stays if its loss would fold the surface over."""
    v, faces = [np.array(p) for p in v], [list(f) for f in t.tolist()]
    alive, left = [True] * len(faces), len(faces)
    around = [set() for _ in v]
    quadric = np.zeros((len(v), 4, 4))
    for k, f in enumerate(faces):
        a, b, c = (v[i] for i in f)
        n = np.cross(b - a, c - a)
        area = np.linalg.norm(n)
        n = n / area
        plane = np.append(n, -n @ a)
        for i in f:
            quadric[i] += area * np.outer(plane, plane)
            around[i].add(k)

    def neighbors(i):
        return {j for k in around[i] for j in faces[k]} - {i}

    def best(i, j):
        q = quadric[i] + quadric[j]
        middle = (v[i] + v[j]) / 2
        a, b = q[:3, :3], -q[:3, 3]
        places = [v[i], v[j], middle]
        if np.linalg.det(a) > 1e-9 * max(np.trace(a) / 3, 1e-300) ** 3:
            p = np.linalg.solve(a, b)
            if np.linalg.norm(p - middle) < 2 * np.linalg.norm(v[i] - v[j]):
                places.insert(0, p)
        costs = [float(np.append(p, 1) @ q @ np.append(p, 1)) for p in places]
        k = int(np.argmin(costs))
        # a little for the length, so that long thin triangles do not win on flat ground
        return costs[k] + 1e-9 * np.trace(a) * float((v[i] - v[j]) @ (v[i] - v[j])), places[k]

    age = [0] * len(v)
    heap = []

    def push(i, j):
        cost, place = best(i, j)
        heapq.heappush(heap, (cost, min(i, j), max(i, j), age[i] + age[j], tuple(place)))

    for i in range(len(v)):
        for j in neighbors(i):
            if i < j:
                push(i, j)
    while left > most and heap:
        _, i, j, when, place = heapq.heappop(heap)
        if when != age[i] + age[j] or not around[i] or not around[j]:
            continue
        shared = around[i] & around[j]
        if len(shared) != 2 or len(neighbors(i) & neighbors(j)) != 2:
            continue
        place = np.array(place)
        folds = False
        for i1 in (i, j):
            for k in around[i1] - shared:
                old = [v[c] for c in faces[k]]
                new = [place if c == i1 else v[c] for c in faces[k]]
                n0, n1 = np.cross(old[1] - old[0], old[2] - old[0]), np.cross(new[1] - new[0], new[2] - new[0])
                if n0 @ n1 < 0.3 * np.linalg.norm(n0) * np.linalg.norm(n1) or np.linalg.norm(n1) == 0:
                    folds = True
        if folds:
            continue
        for k in shared:
            alive[k] = False
            for c in faces[k]:
                around[c].discard(k)
        left -= 2
        for k in around[j]:
            faces[k][faces[k].index(j)] = i
            around[i].add(k)
        around[j] = set()
        v[i] = place
        quadric[i] += quadric[j]
        near = neighbors(i)
        age[i] += 1_000_000                                                 # every price of a side at i is out of date
        for n in near:
            push(i, n)
    t = np.array([f for f, ok in zip(faces, alive) if ok])
    used = np.unique(t)
    number = np.full(len(v), -1)
    number[used] = np.arange(len(used))
    return np.array([v[i] for i in used]), number[t]


def to_triangles(p, a, b, c):
    """Distance from points to one triangle each: arrays of the same length."""
    return np.linalg.norm(p - nearest_on_triangles(p, a, b, c), axis=-1)


def nearest_on_triangles(p, a, b, c):
    """The nearest point of one triangle to each point (Ericson, Real-Time Collision Detection, 5.1.5)."""
    ab, ac, ap = b - a, c - a, p - a
    dot = lambda x, y: np.einsum("...i,...i->...", x, y)
    d1, d2 = dot(ab, ap), dot(ac, ap)
    bp, cp = p - b, p - c
    d3, d4, d5, d6 = dot(ab, bp), dot(ac, bp), dot(ab, cp), dot(ac, cp)
    va, vb, vc = d3 * d6 - d5 * d4, d5 * d2 - d1 * d6, d1 * d4 - d3 * d2
    with np.errstate(divide="ignore", invalid="ignore"):
        total = va + vb + vc
        q = a + ab * (vb / total)[..., None] + ac * (vc / total)[..., None]
        for where, value in [((va <= 0) & (d4 - d3 >= 0) & (d5 - d6 >= 0), b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)))[..., None]),
                             ((vb <= 0) & (d2 >= 0) & (d6 <= 0), a + ac * (d2 / (d2 - d6))[..., None]), ((d6 >= 0) & (d5 <= d6), c),
                             ((vc <= 0) & (d1 >= 0) & (d3 <= 0), a + ab * (d1 / (d1 - d3))[..., None]), ((d3 >= 0) & (d4 <= d3), b),
                             ((d1 <= 0) & (d2 <= 0), a)]:
            q = np.where(where[..., None], value, q)
    return q


def distance(points, v, t, nearest=60):
    """Distance in km from each point to a surface, among the triangles with the nearest middles."""
    middles, out = v[t].mean(axis=1), []
    for s in range(0, len(points), 1000):
        p = points[s:s + 1000]
        d = (p * p).sum(1)[:, None] - 2 * p @ middles.T + (middles * middles).sum(1)[None]
        k = np.argpartition(d, min(nearest, len(t) - 1), axis=1)[:, :nearest]
        a, b, c = (v[t[k, i]] for i in range(3))
        out.append(to_triangles(p[:, None, :], a, b, c).min(axis=1))
    return np.concatenate(out)


# ---- the worlds: id, name, how to read it, the most triangles (published volumes are in ShapeTests.cs)

WORLDS = [
    (COMET, "67P", lambda: from_dsk("ROS_CG_K024_OSPCLPS_N_V2.BDS"), LARGE),
    (20000433, "Eros", lambda: from_gaskell("ver64q.tab"), LARGE),
    (20162173, "Ryugu", lambda: from_dsk("ryugu_shape_sfm_50k_v20200815.bds"), SMALL),
    (20101955, "Bennu", lambda: from_dsk("bennu_g_06370mm_alt_obj_0000n00000_v021.bds"), SMALL),
    (20000004, "Vesta", lambda: from_dsk("dawn_vesta_grv_icq0128_v1.bds"), SMALL),
    (20000021, "Lutetia", lambda: from_dsk("ROS_LU_K012_OSPCLAM_N_V1.BDS"), SMALL),
    (20002867, "Steins", lambda: from_dsk("ROS_ST_K020_OSPCLAM_N_V1.BDS"), SMALL),
    (20000253, "Mathilde", lambda: from_grid("253mathilde.tab", west=True, unseen=26.5), SMALL),
    (20000951, "Gaspra", lambda: from_grid("951gaspra.tab", west=True), SMALL),
    (20000243, "Ida", lambda: from_grid("243ida.tab", west=False), SMALL),
    (20486958, "Arrokoth", lambda: from_obj("arrokoth_porter_2024_v01.obj"), SMALL),
    (401, "Phobos", lambda: from_gaskell("phobos_ver64q.tab"), SMALL),
    (402, "Deimos", lambda: from_grid("m2deimos.tab", west=False), SMALL),
    (20065803, "Didymos", lambda: from_dsk("didymos_g_09309mm_spc_0000n00000_v003.bds"), SMALL),
    (120065803, "Dimorphos", lambda: from_dsk("dimorphos_g_01940mm_spc_0000n00000_v004.bds"), SMALL),
    (20052246, "Donaldjohanson", lambda: from_dsk("lcy_donj_k548_iso20m_v10.bds"), SMALL),
    (20000016, "Psyche", lambda: from_dsk("psyche_shepard2021_k003_v1.bds"), SMALL),
    (1000036, "Halley", lambda: from_grid("1682q1halley.tab", west=False, longitude_first=True), SMALL),
]


# ---- how the comet turned

def comet_kernels():
    sp.kclear()
    sp.furnsh([at(f) for f in ("naif0012.tls", "ROS_V38.TF", "CATT_DV_145_02_______00216.BC", "CATT_DV_223_02_______00302.BC", "CATT_DV_257_03_______00344.BC")])


def angles(matrix):
    w, d, r = sp.m2eul(matrix, 3, 1, 3)
    return np.degrees(r) - 90, 90 - np.degrees(d), np.degrees(w)


def comet_table(tolerance=0.01, step=900.0):
    """Dates between which the comet turns evenly, so that no axis is ever more than the tolerance (degrees) from the flight team's table."""
    comet_kernels()
    times = np.arange(sp.str2et("2014-01-01T00:10"), sp.str2et("2016-10-05"), step)
    rows = np.array([angles(sp.pxform("J2000", COMET_FRAME, t)) for t in times])
    rows = np.degrees(np.unwrap(np.radians(rows), axis=0))
    sin_dec, cos_dec = np.sin(np.radians(rows[:, 1])), np.cos(np.radians(rows[:, 1]))
    knots, todo = {0, len(times) - 1}, [(0, len(times) - 1)]
    while todo:                                                             # split where the straight line is worst, until none is too far off
        a, b = todo.pop()
        if b - a < 2:
            continue
        s = np.arange(a, b + 1)
        off = rows[a] + (rows[b] - rows[a]) * ((s - a) / (b - a))[:, None] - rows[s]
        error = np.sqrt((off[:, 0] * cos_dec[s]) ** 2 + off[:, 1] ** 2 + (off[:, 2] + off[:, 0] * sin_dec[s]) ** 2)
        k = int(error.argmax())
        if error[k] > tolerance:
            knots.add(a + k)
            todo += [(a, a + k), (a + k, b)]
    keep = sorted(knots)
    print(f"67P's spin: {len(keep):,} dates of {len(times):,}")
    return [(2451545.0 + times[k] / 86400, *rows[k]) for k in keep]


# ---- the commands

def fetch():
    os.makedirs(CACHE, exist_ok=True)
    for name, (folder, sha) in FILES.items():
        if not os.path.exists(at(name)):
            subprocess.run(["curl", "-sSf", "-A", AGENT, "-o", at(name), folder + name], check=True)
        got = hashlib.sha256(open(at(name), "rb").read()).hexdigest()
        print(f"{name}  {os.path.getsize(at(name)):,} bytes  {got}")
        if sha and got != sha:
            raise SystemExit(f"{name} is not the file it was: stop.")


def shape(world):
    """(corners, triangles) as the source has them, and reduced."""
    _, name, read, most = world
    v, t = welded(*read())
    if volume(v, t) < 0:
        raise SystemExit(f"{name} is inside out: stop.")
    check_closed(name, t)
    return (v, t), (reduce(v, t, most) if len(t) > most else (v, t))


def build():
    out = [b"SS3DSHP1", struct.pack("<i", len(WORLDS))]
    old = written() if sys.argv[2:] else {}
    for world in WORLDS:
        if old and world[1] not in sys.argv[2:]:
            v, t = old[world[0]]
            greatest = _greatest[world[0]]
            out += [struct.pack("<iiid", world[0], len(v), len(t), greatest), np.round(v / greatest * 32767).astype("<i2").tobytes(), t.astype("<u2").tobytes()]
            continue
        (v0, t0), (v, t) = shape(world)
        greatest = float(np.linalg.norm(v, axis=1).max())
        parts = np.round(v / greatest * 32767).astype("<i2")
        back = parts / 32767 * greatest
        check_closed(world[1], t)
        worst = max(distance(v0, back, t).max(), distance(back, v0, t0).max())
        mean = distance(v0, back, t).mean()
        print(f"{world[1]:9} {len(t0):7,} -> {len(t):6,} triangles; volume {volume(v0, t0):,.5g} -> {volume(back, t):,.5g} km3 ({100 * (volume(back, t) / volume(v0, t0) - 1):+.3f}%), "
              f"greatest radius {greatest:.4f} km; off the source by {1000 * worst:.1f} m at most, {1000 * mean:.1f} m on average", flush=True)
        out += [struct.pack("<iiid", world[0], len(v), len(t), greatest), parts.tobytes(), t.astype("<u2").tobytes()]
    table = comet_table()
    out += [struct.pack("<iii", 1, COMET, len(table))] + [struct.pack("<4d", *row) for row in table]
    content = b"".join(out)
    content += hashlib.sha256(content).digest()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "wb") as f:
        f.write(content)
    print(f"wrote {OUT}: {len(content):,} bytes")


_greatest = {}


def written():
    """The shapes in the written file: {id: (corners, triangles)}."""
    content = open(OUT, "rb").read()
    count, pos, shapes = struct.unpack_from("<i", content, 8)[0], 12, {}
    for _ in range(count):
        body, corners, triangles, greatest = struct.unpack_from("<iiid", content, pos)
        pos += 20
        _greatest[body] = greatest
        v = np.frombuffer(content, "<i2", 3 * corners, pos).reshape(-1, 3) / 32767 * greatest
        pos += 6 * corners
        shapes[body] = v, np.frombuffer(content, "<u2", 3 * triangles, pos).reshape(-1, 3).astype(int)
        pos += 6 * triangles
    return shapes


NEAR_KERNELS = os.path.join(ROOT, "tools", "missions", ".cache", "near-kernels")    # fetched by tools/missions/build_near_paths.py


def mathilde():
    """No page gives Mathilde's pole. P. Thomas's table says for every picture over which place of the asteroid the craft and the Sun stood, and NEAR's path
    says in which directions they were: together that is how Mathilde was turned. Returns its pole, W at J2000, and the pictures."""
    sp.kclear()
    sp.furnsh([at("naif0012.tls")] + [os.path.join(NEAR_KERNELS, f) for f in ("de403s.bsp", "math9749.bsp", "near_cruise_nav_v1.bsp")])
    rows = np.array([line.split()[:6] for line in open(at("253mathimg.tab"))], float)
    unit = lambda la, lo: np.array([np.cos(np.radians(la)) * np.cos(np.radians(lo)), np.cos(np.radians(la)) * np.sin(np.radians(lo)), np.sin(np.radians(la))])
    start = sp.str2et("1997-06-27T12:40:00")
    times = start + np.arange(0, 3600, 1.0)
    craft = np.array([sp.spkgps(-93, t, "J2000", 2000253)[0] for t in times])
    sun = sp.spkgps(10, start + 1800, "J2000", 2000253)[0]
    sun /= np.linalg.norm(sun)
    far = np.linalg.norm(craft, axis=1)
    craft /= far[:, None]
    phase = np.degrees(np.arccos(craft @ sun))
    pairs, pictures = [], []
    for _, lat, west, sun_lat, sun_west, km in rows:                        # the second by its distance and the angle between craft and Sun
        here, there = unit(lat, -west), unit(sun_lat, -sun_west)
        k = int(np.argmin(((far - km) / km * 57) ** 2 + (phase - np.degrees(np.arccos(here @ there))) ** 2))
        pairs += [(craft[k], here), (sun, there)]
        pictures.append((times[k], craft[k], lat, -west))
    u, _, w = np.linalg.svd(sum(np.outer(a, b) for a, b in pairs))
    turn = u @ np.diag([1, 1, np.linalg.det(u @ w)]) @ w                    # from Mathilde's axes to J2000
    off = [np.degrees(np.arccos(min(1, (turn @ b) @ a))) for a, b in pairs]
    ra, dec, angle = angles(np.ascontiguousarray(turn.T))
    rate = 360 / 17.406                                                     # degrees a day, from telescopes: Mottola et al. 1995
    print(f"Mathilde: pole RA {ra % 360:.3f}, Dec {dec:.3f}; W {(angle - rate * (start + 900) / 86400) % 360:.3f} at J2000 and {rate:.5f} a day; "
          f"the pictures agree within {max(off):.2f} degrees, {np.mean(off):.2f} on average")
    return pictures


def halley():
    """The two angles of TumblingSpin for Halley's Comet on 1986-03-09, as Vega 2 passed. SHAPES-CREDITS.md has the source of every figure."""
    unit = lambda lo, la: np.array([np.cos(np.radians(la)) * np.cos(np.radians(lo)), np.cos(np.radians(la)) * np.sin(np.radians(lo)), np.sin(np.radians(la))])
    about = lambda axis, deg: sp.rotate(-np.radians(deg), axis)              # turns a vector, where the toolkit turns the axes
    fixed = sp.pxform("B1950", "J2000", 0) @ unit(6.2, -60.7)
    ra, dec = np.degrees(np.arctan2(fixed[1], fixed[0])) % 360, np.degrees(np.arcsin(fixed[2]))
    frame = about(3, 90 + ra) @ about(1, 90 - dec)
    axis = frame.T @ unit(314, -7)
    round_ = np.degrees(np.arctan2(axis[0], -axis[1])) % 360
    body = frame @ about(3, round_) @ about(1, 66)
    vega = body.T @ unit(85.4, 35.1)                                        # from the comet to Vega 2, 1.5 seconds before it was nearest, by the app's path
    roll = (np.degrees(np.arctan2(vega[1], vega[0])) - 270) % 360
    print(f"fixed direction RA {ra:.2f}, Dec {dec:.2f}; {np.degrees(np.arccos(axis[2])):.1f} degrees from it to the long axis (66 published); round {round_:.2f}, roll {roll:.2f}")


FLIP = np.diag([1.0, -1.0, -1.0])                                           # Ida's shape has its north where the IAU now has the south


def spin_frames():
    """Per world: the kernels to load, and a function from the time (TDB seconds) to the matrix from J2000 (equatorial) to the axes of its shape."""
    iau = lambda body: lambda t: sp.tipbod("J2000", body, t)
    return {
        20000433: (["erosatt_1999304_2001151.bpc"], iau(2000433), ("2000-02-01", "2001-02-12")),
        20162173: (["ryugu_v10.tpc"], iau(2162173), ("2014-01-01", "2027-01-01")),
        20101955: (["bennu_v17.tpc"], iau(2101955), ("2016-01-01", "2030-01-01")),
        20000004: (["dawn_vesta_grv221108_v1.tpc"], iau(2000004), ("2007-01-01", "2030-01-01")),
        20000001: (["dawn_ceres_v06.tpc"], iau(2000001), ("2007-01-01", "2030-01-01")),
        20000021: (["ROS_V38.TF", "ROS_LUTETIA_RSOC_V03.TPC", "ROS_LUTETIA_RSOC_V03.TF"], lambda t: sp.pxform("J2000", "ROS_LUTETIA", t), ("2004-01-01", "2030-01-01")),
        20002867: (["ROS_STEINS_V05.TPC"], iau(2002867), ("2004-01-01", "2030-01-01")),
        20000951: (["pck00011.tpc"], iau(9511010), ("1990-01-01", "2030-01-01")),
        20000243: (["pck00011.tpc"], lambda t: FLIP @ sp.tipbod("J2000", 2431010, t), ("1990-01-01", "2030-01-01")),
        20486958: (["nh_arrokoth_002.tpc"], iau(2486958), ("2006-01-01", "2030-01-01")),
        20065803: (["didymos_system_15.tpc"], iau(920065803), ("2021-11-24", "2027-06-01")),
        120065803: (["didymos_system_15.tpc"], iau(120065803), ("2021-11-24", "2022-09-26")),      # the file holds to the impact only
        20052246: (["donaldjohanson_v12.tpc"], iau(20052246), ("2021-10-16", "2027-01-01")),
        20000016: (["psyche_v01.tpc"], iau(2000016), ("2023-10-13", "2031-01-01")),
        401: (["pck00011.tpc"], iau(401), ("1960-01-01", "2050-01-01")),
        402: (["pck00011.tpc"], iau(402), ("1960-01-01", "2050-01-01")),
        COMET: (None, lambda t: sp.pxform("J2000", COMET_FRAME, t), ("2014-01-02", "2016-10-04")),
    }


def reference():
    rng = np.random.default_rng(20261220)
    spins = []
    for body, (files, matrix, span) in spin_frames().items():
        if files is None:
            comet_kernels()
        else:
            sp.kclear()
            sp.furnsh([at("naif0012.tls")] + [at(f) for f in files])
        a, b = map(sp.str2et, span)
        times = sorted(rng.uniform(a, b, 20).tolist()) + ([sp.str2et("2014-11-12T15:34:04"), sp.str2et("2014-11-12T17:31:17")] if body == COMET else [])
        for t in times:
            m = sp.mxmt(sp.pxform("J2000", "ECLIPJ2000", t), matrix(t))     # the world's axes to the ecliptic
            spins.append(dict(id=body, jdTdb=2451545.0 + t / 86400, axes=[float(x) for x in np.asarray(m).T.reshape(-1)]))  # x axis, y axis, z axis
    # The comet: where the line to its center meets the ground, by NASA's toolkit on its own file, and how high points are, worked out on the same file.
    handle = sp.dasopr(at("ROS_CG_K024_OSPCLPS_N_V2.BDS"))
    segment, (v, t) = sp.dlabfs(handle), from_dsk("ROS_CG_K024_OSPCLPS_N_V2.BDS")
    ground, heights = [], []
    while len(ground) < 200:
        d = rng.normal(size=3)
        d /= np.linalg.norm(d)
        hit = sp.dskx02(handle, segment, 10 * d, -d)
        if hit[2]:
            ground.append(dict(direction=d.tolist(), radiusKm=float(np.linalg.norm(hit[1]))))
            p = d * np.linalg.norm(hit[1]) + d * rng.choice([0.002, 0.02, 0.2, 2, 10]) * rng.uniform(0.5, 1)
            heights.append(dict(km=p.tolist(), heightKm=float(distance(p[None], v, t, nearest=3000)[0])))
    sp.dascls(handle)
    to_ecliptic = sp.pxform("J2000", "ECLIPJ2000", 0)
    pictures = [dict(jdTdb=2451545.0 + t / 86400, direction=(to_ecliptic @ d).tolist(), latitude=la, eastLongitude=lo) for t, d, la, lo in mathilde()]
    volumes = [dict(id=w[0], km3=volume(*welded(*w[2]()))) for w in WORLDS]
    with open(REFERENCE, "w", encoding="utf-8", newline="\n") as f:
        json.dump(dict(madeBy="tools/shapes/build_shapes.py reference", spins=spins, cometGround=ground, cometHeights=heights, mathildePictures=pictures, sourceVolumes=volumes), f, indent=0)
        f.write("\n")
    print(f"wrote {REFERENCE}: {len(spins)} spins, {len(ground)} places on the comet")


if __name__ == "__main__":
    {"fetch": fetch, "build": build, "reference": reference, "halley": halley}[sys.argv[1]]()
