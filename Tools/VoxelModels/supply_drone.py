"""Supply drone: the friendly drone that brings every power-up, its rotor, and what it can carry: gun pods (twin shots),
a cross (health, an extra ship) and a ring (shield).

The gun pod is its own model because the drone carries two of them, and they disappear when they are taken (the ship
itself does not change). The rotor is its own model so it can spin. All three share the player's colours (cyan and white),
so the drone is never read as an enemy. The cross has the same slots in green: its palette also makes the health drone
green, by putting the health material on the same drone model.

Run from the project root with any Python 3 (Blender's bundled Python works):
    "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" Tools/VoxelModels/supply_drone.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from voxel_export import export  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
VOXEL_SIZE = 0.1
BODY, SHADE, DARK, CYAN, GLOW, WHITE = range(6)
PALETTE = [
    {"name": "body", "hex": "#D8E3EE", "emissive": False},
    {"name": "shade", "hex": "#96A6BA", "emissive": False},
    {"name": "dark", "hex": "#2A3350", "emissive": False},
    {"name": "cyan", "hex": "#1788B8", "emissive": False},
    {"name": "glow", "hex": "#35D6FF", "emissive": True},
    {"name": "white", "hex": "#DFFBFF", "emissive": True},
]

# Same slots as PALETTE: the drone's texture coordinates fit both.
HEALTH_PALETTE = [
    {"name": "body", "hex": "#1FC25E", "emissive": False},
    {"name": "shade", "hex": "#0E8A4A", "emissive": False},
    {"name": "dark", "hex": "#0B3B2A", "emissive": False},
    {"name": "cyan", "hex": "#7CF2A6", "emissive": False},
    {"name": "glow", "hex": "#4BFF8E", "emissive": True},
    {"name": "white", "hex": "#F0FFF4", "emissive": True},
]


def box(voxels, along, up, deep, slot):
    for z in range(along[0], along[1] + 1):
        for y in range(up[0], up[1] + 1):
            for x in range(deep[0], deep[1] + 1):
                voxels[(x, y, z)] = slot


def drone():
    """Without its rotors and pods. The pods hang at y = -2 and y = -6, the rotors sit at y = 9, z = -10 and 10."""
    v = {}
    box(v, (-5, 5), (3, 6), (-3, 3), BODY)
    box(v, (-6, 6), (4, 5), (-2, 2), SHADE)
    for side in (-4, 4):                                    # a light on both sides: the camera sees either
        box(v, (-3, 3), (4, 5), (side, side), GLOW)
    for end in (-1, 1):
        box(v, sorted((end * 6, end * 9)), (6, 6), (-1, 1), DARK)
        box(v, (end * 10 - 1, end * 10 + 1), (5, 8), (-1, 1), SHADE)
        box(v, (end * 4, end * 4), (-8, 2), (-2, -2), DARK)  # the arms that hold the pods, front and back
        box(v, (end * 4, end * 4), (-8, 2), (2, 2), DARK)
    return v


def rotor():
    v = {}
    box(v, (-5, 5), (0, 0), (0, 0), CYAN)
    box(v, (0, 0), (0, 0), (-5, 5), CYAN)
    return v


def gun_pod():
    v = {}
    box(v, (-6, 5), (-1, 1), (-1, 1), GLOW)
    box(v, (-2, 1), (-1, 1), (-1, 1), SHADE)                 # the clamp
    box(v, (4, 6), (0, 0), (0, 0), WHITE)
    box(v, (4, 5), (-1, 1), (-1, 1), WHITE)
    box(v, (-7, -7), (0, 0), (0, 0), WHITE)
    return v


def health_cross():
    """Hangs on a cable below the drone's arms: between them its shape was lost."""
    v = {}
    box(v, (0, 0), (5, 14), (0, 0), DARK)
    box(v, (-1, 1), (-4, 4), (-1, 1), WHITE)
    box(v, (-4, 4), (-1, 1), (-1, 1), WHITE)
    return v


def shield_ring():
    """A round shield in small: a ring round a bright core, on a cable like the cross."""
    v = {}
    box(v, (0, 0), (6, 14), (0, 0), DARK)
    for z in range(-5, 6):
        for y in range(-5, 6):
            if 3.6 <= (z * z + y * y) ** 0.5 <= 5.2:
                box(v, (z, z), (y, y), (-1, 1), GLOW)
    box(v, (-1, 1), (-1, 1), (-1, 1), WHITE)
    return v


if __name__ == "__main__":
    for name, model, palette, text in (
            ("SupplyDrone", drone(), PALETTE, "Brings the power-up."),
            ("DroneRotor", rotor(), PALETTE, "Spins."),
            ("GunPod", gun_pod(), PALETTE, "Carried by the drone: twin shots."),
            ("HealthCross", health_cross(), HEALTH_PALETTE, "Carried by the green drone: an extra ship."),
            ("ShieldRing", shield_ring(), PALETTE, "Carried by the drone: the shield.")):
        count, faces = export(name, model, palette, VOXEL_SIZE, os.path.join(ROOT, "Assets", "Art", "PowerUps", name),
                              os.path.join(ROOT, "ArtSource"), description=text)
        print(f"{name}: {count} voxels, {faces} faces")
