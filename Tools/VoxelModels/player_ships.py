"""The player's ships: Shard (dark blue arrowhead) and Beetle (dark metal hauler with green streaks).

Built in the axes forward, sideways (mirrored), up, and turned into Unity's axes at the end. Both are 29 cubes long and
2.2 m, the size of the first ship (Kestrel), so the boost gauge, the shield and the hit area fit all of them: that is
why their cubes are smaller than the enemies' 0.1 m.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/player_ships.py
Then in Unity: Cylinder Shooter > Player > Set Up Ship Designs.
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VOXEL_SIZE = 0.076        # metres: 29 cubes = 2.2 m

# T, U, V, B: light, middle, shadow and belly. E: edge lines or streaks. N: nozzle. G, H: glass. O: engine. R: rust.
SHARD = dict(T="#5F9BE0", U="#3F78C4", V="#2B569A", B="#1C3768", E="#E6F0FA", N="#1A2030", G="#101C2C", H="#A6D4EC",
             O="#BFE4FF")
BEETLE = dict(T="#8D9290", U="#717674", V="#565B5B", B="#393D40", E="#74B552", N="#25282C", G="#121C22", H="#8FB4BE",
              O="#BFE4FF", R="#7A5640")


def noise(x, y, z):
    """0 to 99, always the same for a cube: worn paint and mixed plates without random numbers."""
    return ((x * 73856093) ^ (abs(y) * 19349663) ^ (z * 83492791)) % 100


def shard():
    """A flat-sided arrowhead with two canted fins."""
    v = {}
    def put(x, y, z, s): v[(x, y, z)] = v[(x, -y, z)] = s
    N = 14
    def ht(x): return (N - x) * 0.33 if x > -3 else 5.6 - (-3 - x) * 0.36
    def wide(x): return min(9.4, (N - x) * 0.47)
    for x in range(-11, N):
        lo = min(2.4, (N - x) * 0.18)
        for y in range(0, 11):
            for z in range(-3, 7):
                lim = ht(x) if z >= 0 else lo
                if abs(z) / max(lim, .3) + y / max(wide(x), .3) > 1.02: continue
                if x < -7 and (y % 5) > (x + 12): continue
                # Three flat planes: light on top, middle on the flank, dark below.
                put(x, y, z, "B" if z < 0 else "U" if z == 0 else "T" if y <= 1 or z >= ht(x) - 1.2 and y < 3 else "U" if (x + y) % 9 else "V")
    for x in range(-11, N):
        y = max((q[1] for q in v if q[0] == x and q[2] == 0), default=None)
        if y is not None: put(x, y, 0, "E")
    for x in range(-1, 8):                                          # canopy
        t = max(q[2] for q in v if q[0] == x and q[1] == 0)
        put(x, 0, t, "H" if x in (4, 5) else "G")
        for y in (1,):
            zz = max((q[2] for q in v if q[0] == x and q[1] == y), default=None)
            if zz: put(x, y, zz, "G")
    for z in range(2, 9):                                           # twin fins, pale front edge
        x1 = -4 - int((z - 2) * 1.15)
        for x in range(-12 - (z - 2) // 2, x1): put(x, 3 + (z - 2) // 2, z, "E" if x == x1 - 1 or z == 8 else "V" if z % 3 else "U")
    for x in (-12, -11):
        for y in range(0, 3):
            for z in (0, 1): put(x, y, z, "O" if x == -12 and y < 2 else "N")
    return v


def beetle():
    """A hauler under three overlapping shell plates, with cargo drums below and two side engines."""
    v = {}
    def put(x, y, z, s): v[(x, y, z)] = v[(x, -y, z)] = s
    def metal(x, y, z):
        k = noise(x, y, z); return "V" if k < 14 else "T" if k > 66 else "U"
    def box(x0, x1, y0, y1, z0, z1, s):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                for z in range(z0, z1 + 1): put(x, y, z, s)
    box(-10, 8, 0, 3, -2, 1, "B"); box(7, 10, 0, 2, -2, 1, "V")
    for i, (x0, x1, r) in enumerate(((-12, -5, 6.8), (-6, 1, 6.4), (0, 6, 5.5))):
        for x in range(x0, x1 + 1):
            f = r - 0.42 * max(0, x - x0) - (1 if x == x0 else 0)
            for y in range(0, 9):
                for z in range(0, 9):
                    d = (y * y * 0.95 + z * z) ** .5
                    if not f - 1.7 < d <= f: continue
                    s = "V" if x == x0 else metal(x, y, z)
                    # Green streaks: a swept slash on the middle plate, a thin one on the rear, chips on the front.
                    if i == 1 and (x - z) in (-6, -5, -4): s = "E"
                    if i == 0 and (x - z) == -12: s = "E"
                    if i == 2 and z in (3,) and x > 0: s = "E"
                    if s == "E" and noise(x, y, z) < 16: s = "V"        # worn paint
                    put(x, y, z, s)
    for x in range(7, 13):                                          # head with a visor under a green brow
        for y in range(0, 4):
            for z in range(-1, 5):
                if (x - 7) * 0.55 + max(0, z - 1) * 0.8 + y * 0.4 < 4.0:
                    put(x, y, z, "G" if z in (1, 2) and x > 8 else "E" if z == 3 and x > 8 else metal(x, y, z))
    put(11, 0, 2, "H"); put(10, 1, 2, "H")
    for cx in (-7, -2, 3):                                          # cargo drums
        for x in range(cx - 2, cx + 2):
            for y in range(1, 5):
                for z in range(-5, -1):
                    if (y - 2.5) ** 2 + (z + 3) ** 2 < 5.2: put(x, y, z, "R" if cx == -2 else "E" if x == cx and cx == 3 else "V" if x == cx - 2 else "U")
    for x in range(-15, -10):                                       # side engines
        for y in range(1, 6):
            for z in range(-2, 4):
                q = (y - 3) ** 2 + (z - 1) ** 2
                if q <= 5.5: put(x, y, z, "O" if x == -15 and q < 2.5 else "N" if x < -13 else "B")
    box(8, 13, 3, 3, -2, -2, "V")
    return v


# Which row is the middle: the shock cone sits 0.1 m below it, so the Shard's nose has to be about there.
MIDDLE_ROW = dict(Shard=2, Beetle=0)


def middle(values):
    return (max(values) + min(values)) // 2


if __name__ == "__main__":
    for name, build, colours in (("Shard", shard, SHARD), ("Beetle", beetle, BEETLE)):
        cubes = build()
        slots = list(colours)
        forward = middle([c[0] for c in cubes])
        up = MIDDLE_ROW[name]
        voxels = {(y, z - up, x - forward): slots.index(slot) for (x, y, z), slot in cubes.items()}
        palette = [{"name": slot, "hex": colours[slot], "emissive": False} for slot in slots]
        count, faces = export(name, voxels, palette, VOXEL_SIZE,
                              os.path.join(ROOT, "Assets", "Art", "Ships", name), os.path.join(ROOT, "ArtSource"))
        size = [(max(c[i] for c in voxels) - min(c[i] for c in voxels) + 1) * VOXEL_SIZE for i in (2, 1, 0)]
        engine = [c for c, s in voxels.items() if slots[s] == "O"]
        print(f"{name}: {count} cubes, {faces} faces, {size[0]:.2f} m long, {size[1]:.2f} high, {size[2]:.2f} wide. "
              f"Nozzle: y {sum(c[1] for c in engine) / len(engine) * VOXEL_SIZE:.3f}, "
              f"z {(min(c[2] for c in engine) - 0.5) * VOXEL_SIZE:.3f}")
        side = max(c[0] for c in voxels)
        print("  widest cubes:", sorted(((c[2] - 0.5) * VOXEL_SIZE, c[1] * VOXEL_SIZE) for c in voxels if c[0] == side)[:3],
              "x", round(side * VOXEL_SIZE, 3))
