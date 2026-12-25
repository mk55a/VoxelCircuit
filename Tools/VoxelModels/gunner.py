"""OLD LOOK: replaced by enemies.py (dev log 13). Running this overwrites the new model with the old one.

Gunner: the flying enemy that turns to face the player and fires bursts. An armoured eye with one heavy barrel.

It turns all the way round, so the model is the same upside down and from behind. Forward is +Z. The barrel tip is
1.15 m in front of the centre: this must match GunnerTuning.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/gunner.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402
from lancer import LAMP, PALETTE, PRIMARY, SECONDARY, STRUCTURE  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VOXEL_SIZE = 0.1
LENGTH = 11          # voxels from the centre to the tip and to the tail
BODY_BACK = -3       # the eye's centre, behind the pivot
RADIUS = 6.3


def build():
    voxels = {}
    for x in range(-7, 8):
        for y in range(-7, 8):
            for z in range(-7, 8):
                if x * x * 1.5 + y * y + z * z > RADIUS * RADIUS:
                    continue
                slot = PRIMARY
                if abs(y) >= 5 or z <= -5:
                    slot = STRUCTURE                                    # armour above, below and behind
                elif abs(y) <= 1 and 0 <= z <= 3 and abs(x) >= 3:
                    slot = LAMP                                         # the eye on each side, looking forward
                elif z == -2:
                    slot = SECONDARY
                voxels[(x, y, z + BODY_BACK)] = slot

    for z in range(3, LENGTH + 1):                                      # barrel
        wide = 2 if z in (8, 9, 10) else 1
        for x in range(-wide, wide + 1):
            for y in range(-wide, wide + 1):
                if abs(x) + abs(y) > wide + 1:
                    continue
                tip = z == LENGTH and x == 0 and y == 0
                voxels[(x, y, z)] = LAMP if tip else SECONDARY if z >= 10 else STRUCTURE

    for side in (-1, 1):                                                # swept fins
        for i in range(6):
            for z in range(-6 - i, -3 - i + (1 if i < 3 else 0)):
                if z < -LENGTH:
                    continue
                for x in (-1, 0, 1):
                    voxels[(x, side * (5 + i), z)] = SECONDARY if i == 5 else STRUCTURE
    return voxels


if __name__ == "__main__":
    model = build()
    for axis in range(3):
        values = [v[axis] for v in model]
        assert min(values) == -max(values), "the pivot must be the centre"
    count, faces = export("Gunner", model, PALETTE, VOXEL_SIZE,
                          os.path.join(ROOT, "Assets", "Art", "Enemies", "Gunner"),
                          os.path.join(ROOT, "ArtSource"), description="Flying enemy that aims and fires bursts.")
    print(f"Gunner: {count} voxels, {faces} faces")
