"""OLD LOOK: replaced by enemies.py (dev log 13). Running this overwrites the new model with the old one.

Bomber: a voxel sea mine (look option B, "banded mine").

Round magenta body, an orange belt around the middle, dark horns with amber tips, and four small amber lamps above
the belt that glow (they blink while the mine is armed). Seen side-on in game: the belt reads as a horizontal band.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/bomber.py
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSET_DIR = os.path.join(ROOT, "Assets", "Art", "Enemies", "Bomber")
SOURCE_DIR = os.path.join(ROOT, "ArtSource")

VOXEL_SIZE = 0.1          # metres per voxel, same as the Chaser
BODY_RADIUS = 6.4         # in voxels: about 1.3 m across
BELT_HALF_HEIGHT = 1      # belt covers y = -1..1
HORN_LENGTH = 3           # voxels beyond the body surface, plus a tip

# Palette C (enemy colours) plus a separate emissive lamp slot so horn tips don't glow.
PRIMARY, SECONDARY, STRUCTURE, ACCENT, LAMP = range(5)
PALETTE = [
    {"name": "primary", "hex": "#D62478", "emissive": False},
    {"name": "secondary", "hex": "#FF8028", "emissive": False},
    {"name": "structure", "hex": "#343246", "emissive": False},
    {"name": "accent", "hex": "#FFDC78", "emissive": False},
    {"name": "lamp", "hex": "#FFDC78", "emissive": True},
]


def build():
    voxels = {}
    r = int(math.ceil(BODY_RADIUS))
    limit = BODY_RADIUS * BODY_RADIUS
    for x in range(-r, r + 1):
        for y in range(-r, r + 1):
            for z in range(-r, r + 1):
                if x * x + y * y + z * z <= limit:
                    voxels[(x, y, z)] = SECONDARY if abs(y) <= BELT_HALF_HEIGHT else PRIMARY

    # Horns: straight up and down, plus four each in the upper and lower half, turned 45 degrees around the
    # vertical so they sit between the lamps and read as diagonals from the side.
    directions = [(0, 1, 0), (0, -1, 0)]
    for vertical in (1, -1):
        for k in range(4):
            angle = math.radians(45 + 90 * k)
            directions.append((math.cos(angle) * 0.7071, vertical * 0.7071, math.sin(angle) * 0.7071))
    for d in directions:
        add_horn(voxels, d)

    # Lamps: a 2x2 amber patch on each side, just above the belt.
    for k in range(4):
        angle = math.radians(90 * k)
        nx, nz = math.cos(angle), math.sin(angle)
        for dy in (2, 3):
            for side in (-0.5, 0.5):
                tx, tz = -nz * side, nx * side
                surface = surface_point(voxels, (nx, 0.0, nz), dy, (tx, tz))
                if surface is not None:
                    voxels[surface] = LAMP
    return voxels


def add_horn(voxels, direction):
    dx, dy, dz = direction
    length = math.sqrt(dx * dx + dy * dy + dz * dz)
    dx, dy, dz = dx / length, dy / length, dz / length
    start = BODY_RADIUS - 1.0
    end = BODY_RADIUS + HORN_LENGTH
    path = []
    t = start
    while t <= end:
        cell = (round(dx * t), round(dy * t), round(dz * t))
        if path and cell != path[-1]:
            # Keep the horn face-connected: step one axis at a time so it never touches only at a corner
            # (which reads as separate dots from the side).
            prev = list(path[-1])
            for axis in range(3):
                if cell[axis] != prev[axis]:
                    prev[axis] = cell[axis]
                    if tuple(prev) != cell:
                        path.append(tuple(prev))
        if not path or cell != path[-1]:
            path.append(cell)
        t += 0.25
    # A plus-shaped shaft (chunky enough to read at gameplay distance), then a two-voxel amber tip.
    for cell in path[:-2]:
        for ox, oy, oz in ((0, 0, 0), (1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0), (0, -1, 0)):
            neighbour = (cell[0] + ox, cell[1] + oy, cell[2] + oz)
            if neighbour not in voxels:
                voxels[neighbour] = STRUCTURE
        voxels[cell] = STRUCTURE
    for cell in path[-2:]:
        voxels[cell] = ACCENT


def surface_point(voxels, normal, height, tangent_offset):
    """The outermost body voxel along a horizontal normal at a given height."""
    nx, _, nz = normal
    tx, tz = tangent_offset
    for t in range(int(BODY_RADIUS) + 2, 0, -1):
        cell = (round(nx * t + tx), height, round(nz * t + tz))
        if cell in voxels and voxels[cell] == PRIMARY:
            return cell
    return None


if __name__ == "__main__":
    model = build()
    count, faces = export("Bomber", model, PALETTE, VOXEL_SIZE, ASSET_DIR, SOURCE_DIR,
                          description="Sea mine, banded (option B).")
    print(f"Bomber: {count} voxels, {faces} faces -> {ASSET_DIR}")
