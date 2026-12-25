"""The five enemies in their second look (dev log 13). One idea: what bursts, rams or cuts is made of loose pieces round
a bright core (Bomber, Chaser, Lancer); what shoots is a fat shell of plates with a barrel (Gunner, Spitter).

Shapes are written with x = forward, y = across (towards the camera), z = up, and turned into Unity's axes when exported.
Cubes are 7.6 cm, like the player's ships (the Chaser's 6.6 cm). The sizes have to fit the game:
- Chaser: at most 1.8 m long, the distance between two of them in a formation.
- Bomber: clearly less than 1.8 m each way, or a row of them turns into a wall.
- Gunner: barrel tip 1.15 m in front of the centre (GunnerTuning).
- Lancer: feet 1.026 m below the centre, light 0.25 m above it (LancerTuning).
- Spitter: feet 0.95 m below the centre, barrels 1.65 m long at 0 and 38 degrees from 0.65 m below it (SpitterTuning).

Run from the project root with any Python 3 (Blender's bundled Python works), then let Unity import, then run
Cylinder Shooter > Enemies > Set Up Enemy Looks:
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/enemies.py
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VOXEL_SIZE = 0.076
# The Chaser is 13% smaller than it was drawn, so that it looks nimble (owner). Same shape, smaller cubes.
CUBE_SIZES = {"Chaser": 0.066}

# T light, U main, V shaded, E pale edge, N structure, K gap, S orange, L lamp (glows).
COLOURS = {"T": "#FF62AE", "U": "#D62478", "V": "#A01B5E", "E": "#FFD0E2", "N": "#343246", "K": "#1E1C2A", "S": "#FF8028",
           "L": "#FFDC78"}
SLOTS = list(COLOURS)
PALETTE = [{"name": n, "hex": COLOURS[n], "emissive": n == "L"} for n in SLOTS]


def span(low, high):
    return range(low, high + 1)


def shade(up, light=0.45, dark=0.3):
    """Flat light from above: light top, main middle, dark underside."""
    return "T" if up > light else "V" if up < -dark else "U"


def plates(voxels, profile, seams):
    """A shell of rings along x (radius per x), with an orange groove at each seam."""
    for x, radius in profile.items():
        for y in span(-9, 9):
            for z in span(-9, 9):
                distance = math.hypot(y, z)
                if distance > radius or (x in seams and distance > radius - 1):
                    continue
                voxels[(x, y, z)] = "S" if x in seams else shade(z / max(radius, 1), 0.45, 0.45)


def chaser():
    """A low sports-car wedge; the rear end and the tail wing float behind a bright core. Has a top and a bottom."""
    voxels = {}
    for x in span(-4, 11):
        front = (11.6 - x) / 16.6
        top = -2.4 + 5.6 * front ** 0.85 + (1.7 * math.sin(math.pi * (3 - x) / 10) if -7 < x < 3 else 0)
        wide = 6.8 * min(1, front * 2.0) ** 0.6
        for y in span(-7, 7):
            if abs(y) > wide:
                continue
            fender = 1.0 if 3 <= x <= 7 and abs(y) >= 5 else 0
            surface = top - (abs(y) / 7) ** 2 * 1.4 + fender
            for z in span(-3 if x < 8 else -2, 7):
                if z > max(surface, -2.6):
                    continue
                slot = ("N" if z == -3 else "E" if z == -2 and x > 2 else "V" if z < -1
                        else "T" if z > surface - 1 and x > 2 and abs(y) < 5 else "U")
                if -3 <= x <= 2 and z >= 2 and z > surface - 2.4 and abs(y) < 6:
                    slot = "K"                                              # cabin glass
                if 5 <= x <= 7 and abs(y) >= 4 and z > surface - 1.1:
                    slot = "L"                                              # headlamps
                if -3 <= x <= 0 and abs(y) >= 5 and -2 + (x + 3) * 0.5 <= z <= 0:
                    slot = "K"                                              # side intakes
                voxels[(x, y, z)] = slot
    for x in (-6, -5):
        for y in span(-4, 4):
            for z in span(-2, 1):
                voxels[(x, y, z)] = "L"
    for x in span(-11, -7):
        for y in span(-7, 7):
            for z in span(-3, 3):
                if z > 3 + (x + 7) * 0.35 or abs(y) < 2 or abs(z) == 3 and abs(y) > 5:
                    continue
                voxels[(x, y, z)] = ("L" if x == -11 and z in (0, 1) else "N" if x == -11 or z == -3
                                     else "U" if z > -2 else "V")
    for x in span(-11, -7):
        for y in span(-7, 7):
            voxels[(x, y, 6 if x < -9 else 5)] = "N" if abs(y) == 7 else "E" if x == -7 else "U"
    return {(x, y, z - 1): slot for (x, y, z), slot in voxels.items()}      # so that it rolls round its middle


def gunner():
    """A fat hornet: shell plates, an eye on each side, wing cases up and down. Looks the same upside down."""
    voxels = {}
    plates(voxels, {x: 8.2 * max(0, 1 - ((x + 4) / 9.2) ** 2) ** 0.5 for x in span(-13, 4)}, (-9, -5, -1))
    for x in span(3, 15):
        radius = 3.1 if x < 6 else 2.1 if x < 12 else 2.9
        for y in span(-3, 3):
            for z in span(-3, 3):
                if math.hypot(y, z) <= radius:
                    voxels[(x, y, z)] = ("L" if x == 15 and abs(y) + abs(z) < 2 else "S" if x > 12
                                         else "N" if x % 3 else "K")
    for x in span(-1, 3):
        for z in span(-2, 2):
            for side in (-1, 1):
                skin = [y for y in span(1, 9) if (x, side * y, z) in voxels]
                if skin and max(skin) > 4:
                    voxels[(x, side * max(skin), z)] = "L"
    for up in span(7, 13):
        front = -2 - int((up - 7) * 1.1)
        for x in range(-1 - up, front + 1):
            for y in (-1, 0, 1):
                voxels[(x, y, up)] = voxels[(x, y, -up)] = "E" if x == front else "N"
    return voxels


def bomber():
    """A cube caught bursting: eight corners blown apart round a bright core."""
    voxels = {}
    for x in span(-7, 7):
        for y in span(-7, 7):
            for z in span(-8, 8):
                ax, ay, az = abs(x), abs(y), abs(z)
                if ax >= 2 and ay >= 2 and az >= 2 and ax + ay + az >= 9 and ax + ay + az * 0.8 <= 17:
                    edges = (ax == 7) + (ay == 7) + (az == 8)
                    voxels[(x, y, z)] = ("N" if ax == 2 or ay == 2 or az == 2 else "E" if edges >= 2
                                         else "S" if ax + ay + az * 0.8 > 15.6
                                         else "V" if z < 0 else "T" if az > 6 else "U")
                elif math.sqrt(x * x + y * y + z * z) <= 3.4:
                    voxels[(x, y, z)] = "L"
    return voxels


def lancer():
    """Loose blades standing round a floating light: the beam leaves between them."""
    voxels = {}
    for x in span(-9, 9):                                                   # four feet
        for y in span(-6, 6):
            for z in span(-13, -9):
                ax, ay = abs(x), abs(y)
                if ax >= 4 + (-9 - z) * 0.6 and ay >= 2 and ax + ay <= 10 + (-9 - z) * 0.8:
                    voxels[(x, y, z)] = "S" if z == -13 and ax >= 8 else "N"
    for z in span(-10, -2):                                                 # body: a cup, split by a bright ring
        radius = 6.4 - abs(z + 6) * 0.35
        for x in span(-8, 8):
            for y in span(-8, 8):
                distance = abs(x) + abs(y) * 0.9 if max(abs(x), abs(y)) < radius * 0.8 else math.hypot(x, y) * 1.15
                if distance > radius + 1.6 or z == -2 and math.hypot(x, y) < 3.6:
                    continue
                if z == -6:
                    if distance <= radius + 0.4:
                        voxels[(x, y, z)] = "L"
                    continue
                voxels[(x, y, z)] = "E" if z == -2 else "T" if z > -5 else "U" if z > -8 else "V"
    for x in span(-4, 4):                                                   # the light, hanging free above the cup
        for y in span(-4, 4):
            for z in span(-1, 7):
                if abs(x) + abs(y) + abs(z - 3) <= 4:
                    voxels[(x, y, z)] = "L"
    for z in span(-1, 13):                                                  # two blades, each in two pieces
        if z in (5, 6):
            continue
        inner = 6 if z < 5 else 5
        outer = 9 - max(0, z - 7) * 0.55 if z > 6 else 8 + min(1, (z + 1) * 0.5)
        deep = 3 if z < 9 else 2 if z < 12 else 1
        for x in span(inner, 9):
            for y in span(-deep, deep):
                if x > outer:
                    continue
                slot = "N" if x == inner else "E" if z == 13 or x + 1 > outer and z > 6 else "T" if z > 6 else "U"
                voxels[(x, y, z)] = voxels[(-x, y, z)] = slot
    return voxels


def spitter():
    """The Gunner's family sitting down: a dome of shell plates, bent legs and three ribbed barrels."""
    voxels = {}
    for x in span(-8, 8):
        for y in span(-7, 7):
            for z in span(-9, 1):
                size = (x / 8.4) ** 2 + (y / 7.0) ** 2 + ((z + 6) / (6.4 if z > -6 else 3.4)) ** 2
                if size > 1:
                    continue
                seam = abs(x) in (3, 6)
                if seam and size > 0.78:
                    continue
                voxels[(x, y, z)] = "S" if seam else shade((z + 5) / 6, 0.4, 0.2)
    for x, half in ((0, 1), (-4, 0), (4, 0), (-5, 0), (5, 0)):              # eyes, front and back
        for wide in span(-half, half):
            for z in (-5, -4):
                for side in (-1, 1):
                    skin = [y for y in span(1, 8) if (x + wide, side * y, z) in voxels]
                    if skin:
                        voxels[(x + wide, side * max(skin), z)] = "L"
    for side in (-1, 1):                                                    # bent legs
        for front in (-1, 1):
            for x, z in ((7, -7), (8, -6), (9, -6), (10, -7), (11, -8), (11, -9), (12, -10), (12, -11), (12, -12)):
                for y in (3, 4):
                    for thick in (0, 1):
                        voxels[(side * (x - thick), front * y, z)] = "S" if z == -12 else "N"
    for degrees in (-38, 0, 38):
        a = math.radians(degrees)
        for x in span(-16, 16):
            for y in span(-3, 3):
                for z in span(-9, 12):
                    along = x * math.sin(a) + (z + 8.55) * math.cos(a)
                    across = math.hypot(x * math.cos(a) - (z + 8.55) * math.sin(a), y)
                    muzzle = along > 17.6
                    if not 6 < along <= 21.7 or across > (2.75 if muzzle else 1.8):
                        continue
                    if (x, y, z) in voxels and along < 10:
                        continue
                    voxels[(x, y, z)] = ("L" if along > 20.6 and across < 1.2 else "S" if muzzle
                                         else "K" if int(along) % 3 == 0 else "N")
    return voxels


ENEMIES = {
    "Chaser": (chaser, "Wedge with loose rear pieces."),
    "Gunner": (gunner, "Shell plates and one barrel."),
    "Bomber": (bomber, "A cube caught bursting."),
    "Lancer": (lancer, "Loose blades round a floating light."),
    "Spitter": (spitter, "Shell dome with three barrels."),
}


def to_unity(voxels):
    return {(y, z, x): SLOTS.index(slot) for (x, y, z), slot in voxels.items()}


if __name__ == "__main__":
    from voxel_export import export
    root = sys.argv[1] if len(sys.argv) > 1 else ROOT
    for name, (build, description) in ENEMIES.items():
        count, faces = export(name, to_unity(build()), PALETTE, CUBE_SIZES.get(name, VOXEL_SIZE),
                              os.path.join(root, "Assets", "Art", "Enemies", name), os.path.join(root, "ArtSource"),
                              description=description)
        print(f"{name}: {count} cubes, {faces} faces")
