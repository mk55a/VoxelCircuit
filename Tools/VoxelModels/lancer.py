"""OLD LOOK: replaced by enemies.py (dev log 13). Running this overwrites the new model with the old one.

Lancer: the enemy that stands on the base ring and fires a constant beam upwards (look "Fork").

Two dark prongs hold the beam above a glowing lens; four clamps grip the ring. The front (+X) faces the camera and the
model is the same from behind. The pivot is the centre, so the feet are 1.05 m below it.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/lancer.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSET_DIR = os.path.join(ROOT, "Assets", "Art", "Enemies", "Lancer")
SOURCE_DIR = os.path.join(ROOT, "ArtSource")

VOXEL_SIZE = 0.1          # metres per voxel, same as the other enemies
HEIGHT = 21               # voxels from the feet to the prong tips
BODY_RADII = [4.2, 4.9, 5.3, 5.3, 5.3, 4.9, 4.2, 3.2]   # one per row, from row 3 up

# Palette C (enemy colours) plus a separate slot that glows: the lens and the eye.
PRIMARY, SECONDARY, STRUCTURE, ACCENT, LAMP = range(5)
PALETTE = [
    {"name": "primary", "hex": "#D62478", "emissive": False},
    {"name": "secondary", "hex": "#FF8028", "emissive": False},
    {"name": "structure", "hex": "#343246", "emissive": False},
    {"name": "accent", "hex": "#FFDC78", "emissive": False},
    {"name": "lamp", "hex": "#FFDC78", "emissive": True},
]


def box(voxels, across, up, deep, slot):
    """Inclusive ranges: across the screen (Z), up from the feet (Y), towards the camera (X)."""
    for z in range(across[0], across[1] + 1):
        for y in range(up[0], up[1] + 1):
            for x in range(deep[0], deep[1] + 1):
                voxels[(x, y - HEIGHT // 2, z)] = slot


def mirrored(low, high, side):
    return (low, high) if side > 0 else (-high, -low)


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
        for x in range(-6, 7):
            for z in range(-6, 7):
                if x * x + z * z <= radius * radius:
                    voxels[(x, row - HEIGHT // 2, z)] = SECONDARY if row in (5, 6) else PRIMARY

    for front in (-1, 1):                                                     # eye slit
        box(voxels, (-1, 1), (8, 8), mirrored(4, 4, front), LAMP)
    for side in (-1, 1):                                                      # prongs
        box(voxels, mirrored(4, 5, side), (9, 12), (-1, 1), STRUCTURE)
        box(voxels, mirrored(3, 4, side), (12, 18), (-1, 1), STRUCTURE)
        box(voxels, mirrored(5, 5, side), (12, 15), (-1, 1), PRIMARY)
        box(voxels, mirrored(3, 3, side), (18, 20), (-1, 1), SECONDARY)
        for row in (14, 17):
            box(voxels, mirrored(2, 2, side), (row, row), (0, 0), ACCENT)
    box(voxels, (-1, 1), (11, 12), (-1, 1), LAMP)                             # lens
    return voxels


if __name__ == "__main__":
    model = build()
    count, faces = export("Lancer", model, PALETTE, VOXEL_SIZE, ASSET_DIR, SOURCE_DIR,
                          description="Beam enemy on the base ring (look Fork).")
    print(f"Lancer: {count} voxels, {faces} faces -> {ASSET_DIR}")
