"""Beacon: a small hovering buoy that marks the top of the arena.

Dark steel body with two stubby arms, an antenna, and a warm lamp underneath. Its palette is shared with the base ring
(Cylinder Shooter > Arena > Add Arena Border To Open Scene), so both use one material: keep the slot order.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/beacon.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VOXEL_SIZE = 0.1
# Lighter than it looks in game: the scene's light is very dim.
STEEL, DARK, LIGHT, LAMP = range(4)      # the same order as RingSlot in ArenaRingLayout.cs
PALETTE = [
    {"name": "steel", "hex": "#A0A3B4", "emissive": False},
    {"name": "dark", "hex": "#777A8A", "emissive": False},
    {"name": "light", "hex": "#C4C7D6", "emissive": False},
    {"name": "lamp", "hex": "#FFB35C", "emissive": True},
]


def box(voxels, x, y, z, slot):
    for i in range(x[0], x[1] + 1):
        for j in range(y[0], y[1] + 1):
            for k in range(z[0], z[1] + 1):
                voxels[(i, j, k)] = slot


def build():
    v = {}
    box(v, (-2, 2), (0, 5), (-2, 2), STEEL)
    box(v, (-2, 2), (2, 3), (-4, 4), LIGHT)        # collar; +Z runs along the ring, so the arms show from the side
    box(v, (-1, 1), (2, 3), (-7, -5), DARK)
    box(v, (-1, 1), (2, 3), (5, 7), DARK)
    box(v, (0, 0), (6, 10), (0, 0), DARK)          # antenna
    box(v, (-1, 1), (-2, -1), (-1, 1), LAMP)
    return v


if __name__ == "__main__":
    count, faces = export("Beacon", build(), PALETTE, VOXEL_SIZE, os.path.join(ROOT, "Assets", "Art", "Arena"),
                          os.path.join(ROOT, "ArtSource"), description="Arena border buoy.")
    print(f"Beacon: {count} voxels, {faces} faces")
