"""OLD LOOK: replaced by enemies.py (dev log 13). Running this overwrites the new model with the old one.

Spitter: the enemy with three fixed barrels that stands on the base ring, or hangs upside down from a beacon.

The barrels show where its shots will go before it fires. The angles, pivot and length here must match SpitterTuning
(38 degrees, 0.65 m below the centre, 1.65 m). The model is the same from behind, so it can hang either way round.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/spitter.py
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402
from lancer import ACCENT, LAMP, PALETTE, PRIMARY, SECONDARY, STRUCTURE, mirrored  # noqa: E402,F401

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VOXEL_SIZE = 0.1
HEIGHT = 19                                       # voxels from the feet to the top of the middle barrel
BODY_RADII = [5.6, 6.2, 6.2, 5.8, 4.8, 3.2]       # one per row, from row 3 up
BARREL_ANGLES = (-38, 0, 38)


def box(voxels, across, up, deep, slot):
    for z in range(across[0], across[1] + 1):
        for y in range(up[0], up[1] + 1):
            for x in range(deep[0], deep[1] + 1):
                voxels[(x, y - HEIGHT // 2, z)] = slot


def build():
    voxels = {}
    box(voxels, (-5, 5), (1, 2), (-4, 4), STRUCTURE)
    for side in (-1, 1):
        for front in (-1, 1):
            box(voxels, mirrored(6, 8, side), (0, 1), mirrored(3, 5, front), STRUCTURE)
            box(voxels, mirrored(5, 7, side), (2, 3), mirrored(3, 4, front), STRUCTURE)
            box(voxels, mirrored(8, 8, side), (0, 0), mirrored(3, 5, front), SECONDARY)

    for i, radius in enumerate(BODY_RADII):
        row = 3 + i
        for x in range(-7, 8):
            for z in range(-7, 8):
                if x * x + z * z <= radius * radius:
                    voxels[(x, row - HEIGHT // 2, z)] = SECONDARY if row == 4 else PRIMARY

    for degrees in BARREL_ANGLES:
        a = math.radians(degrees)
        for i in range(28):
            t = 5 + i * 0.4
            for wide in (-1, 0, 1):
                for deep in (-1, 0, 1):
                    z = round(math.sin(a) * t + wide * math.cos(a))
                    y = round(2.5 + math.cos(a) * t - wide * math.sin(a))
                    tip = i >= 26 and wide == 0 and deep == 0
                    voxels[(deep, y - HEIGHT // 2, z)] = LAMP if tip else SECONDARY if i >= 23 else STRUCTURE

    for front in (-1, 1):                         # three eyes
        box(voxels, (-1, 1), (6, 6), mirrored(6, 6, front), LAMP)
        for side in (-1, 1):
            box(voxels, mirrored(4, 4, side), (6, 6), mirrored(5, 5, front), LAMP)
    return voxels


if __name__ == "__main__":
    model = build()
    rows = [y for _, y, _ in model]
    assert (min(rows), max(rows)) == (-(HEIGHT // 2), HEIGHT // 2), "the pivot must be the centre"
    count, faces = export("Spitter", model, PALETTE, VOXEL_SIZE,
                          os.path.join(ROOT, "Assets", "Art", "Enemies", "Spitter"),
                          os.path.join(ROOT, "ArtSource"), description="Three-barrel enemy on the ring or a beacon.")
    print(f"Spitter: {count} voxels, {faces} faces")
