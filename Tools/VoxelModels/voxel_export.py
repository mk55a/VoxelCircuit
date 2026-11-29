"""Shared exporter for VoxelCircuit voxel models.

Takes a set of voxels (integer grid coordinates in Unity local space, +X right, +Y up, +Z forward) and writes the
same files as the Chaser and Kestrel models:

- <Name>.obj / <Name>.mtl   merged mesh with hidden faces removed. X is negated because Unity's OBJ importer flips
                            X back. One material, UVs point at the centre of each palette slot.
- <Name>_Palette.png        8 px per palette slot, 8 px tall.
- <Name>_Emission.png       same layout; emissive slots keep their colour, others are black.
- <Name>_Voxels.json        per-cube data read by VoxelShape for debris (Unity local space, metres).
- <Name>.vox                editable MagicaVoxel file (Z up) in ArtSource/.
- <Name>_Preview.png        side view (as the game camera sees it), in ArtSource/.

Pure standard library (zlib + struct), so it runs on any Python 3, including the one bundled with Blender.
"""

import json
import os
import struct
import zlib

SLOT_PX = 8

# Six cube faces: (normal, four corner offsets in counter-clockwise order seen from outside, i.e. the right-hand
# rule gives the normal). Offsets are in units of half a voxel around the cube centre.
_FACES = [
    ((1, 0, 0), [(1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)]),
    ((-1, 0, 0), [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)]),
    ((0, 1, 0), [(-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)]),
    ((0, -1, 0), [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]),
    ((0, 0, 1), [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)]),
    ((0, 0, -1), [(-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)]),
]


def hex_rgb(value):
    value = value.lstrip("#")
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4))


def _png(path, width, height, pixels):
    """pixels: list of rows, each a list of (r, g, b) tuples."""
    raw = b"".join(b"\x00" + bytes(c for px in row for c in px) for row in pixels)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        f.write(chunk(b"IEND", b""))


def _fmt(value):
    return f"{value:.4f}"


def export(name, voxels, palette, voxel_size, asset_dir, source_dir, description=""):
    """
    voxels:  dict {(x, y, z): slot index} in integer grid units, Unity local space, centred on the pivot.
    palette: list of {"name", "hex", "emissive"} (emissive palette slots glow through the emission map).
    """
    os.makedirs(asset_dir, exist_ok=True)
    os.makedirs(source_dir, exist_ok=True)
    slots = len(palette)
    width = slots * SLOT_PX

    # Mesh: one quad per exposed face, four unique vertices per quad (matches the existing models).
    vertices, faces, normals = [], [], []
    normal_index = {}
    for (x, y, z), slot in sorted(voxels.items()):
        for normal, corners in _FACES:
            if (x + normal[0], y + normal[1], z + normal[2]) in voxels:
                continue  # hidden face
            obj_normal = (-normal[0], normal[1], normal[2])  # X negated for Unity's importer
            if obj_normal not in normal_index:
                normal_index[obj_normal] = len(normals) + 1
                normals.append(obj_normal)
            first = len(vertices) + 1
            ordered = list(reversed(corners))  # negating X mirrors the quad, so reverse to keep it facing out
            for cx, cy, cz in ordered:
                vertices.append(((-(x + cx * 0.5)) * voxel_size, (y + cy * 0.5) * voxel_size,
                                 (z + cz * 0.5) * voxel_size))
            faces.append((first, slot + 1, normal_index[obj_normal]))

    with open(os.path.join(asset_dir, f"{name}.obj"), "w", newline="\n") as f:
        f.write(f"# {name} voxel model - {len(voxels)} voxels, {len(faces)} faces. +Z forward, +Y up, metres.")
        if description:
            f.write(f" {description}")
        f.write(f"\nmtllib {name}.mtl\no {name}\n")
        for vx, vy, vz in vertices:
            f.write(f"v {_fmt(vx)} {_fmt(vy)} {_fmt(vz)}\n")
        for i in range(slots):
            f.write(f"vt {(i + 0.5) / slots:.5f} 0.50000\n")
        for nx, ny, nz in normals:
            f.write(f"vn {nx} {ny} {nz}\n")
        f.write(f"usemtl {name}\n")
        for first, uv, n in faces:
            f.write("f " + " ".join(f"{first + k}/{uv}/{n}" for k in range(4)) + "\n")

    with open(os.path.join(asset_dir, f"{name}.mtl"), "w", newline="\n") as f:
        f.write(f"newmtl {name}\nKd 1 1 1\nmap_Kd {name}_Palette.png\n")

    colours = [hex_rgb(p["hex"]) for p in palette]
    row = [colours[i // SLOT_PX] for i in range(width)]
    _png(os.path.join(asset_dir, f"{name}_Palette.png"), width, SLOT_PX, [row] * SLOT_PX)
    glow = [colours[i // SLOT_PX] if palette[i // SLOT_PX]["emissive"] else (0, 0, 0) for i in range(width)]
    _png(os.path.join(asset_dir, f"{name}_Emission.png"), width, SLOT_PX, [glow] * SLOT_PX)

    data = {
        "name": name,
        "voxelSize": voxel_size,
        "axes": "Unity local space: +Z forward, +Y up, X width; positions are cube centres in metres",
        "palette": palette,
        "voxels": [{"p": [round(x * voxel_size, 4), round(y * voxel_size, 4), round(z * voxel_size, 4)], "c": c}
                   for (x, y, z), c in sorted(voxels.items(), key=lambda item: (item[0][2], item[0][0], item[0][1]))],
    }
    with open(os.path.join(asset_dir, f"{name}_Voxels.json"), "w", newline="\n") as f:
        json.dump(data, f, separators=(",", ":"))

    _write_vox(os.path.join(source_dir, f"{name}.vox"), voxels, colours)
    _write_preview(os.path.join(source_dir, f"{name}_Preview.png"), voxels, colours)
    return len(voxels), len(faces)


def _write_vox(path, voxels, colours):
    """MagicaVoxel .vox (version 150). MagicaVoxel is Z-up: Unity (x, y, z) -> vox (x, z, y)."""
    xs = [p[0] for p in voxels]
    ys = [p[1] for p in voxels]
    zs = [p[2] for p in voxels]
    ox, oy, oz = min(xs), min(ys), min(zs)
    size = (max(xs) - ox + 1, max(zs) - oz + 1, max(ys) - oy + 1)
    xyzi = struct.pack("<I", len(voxels)) + b"".join(
        struct.pack("<BBBB", x - ox, z - oz, y - oy, slot + 1) for (x, y, z), slot in voxels.items())
    rgba = b"".join(struct.pack("<BBBB", *colours[i], 255) if i < len(colours) else b"\x00\x00\x00\xff"
                    for i in range(256))

    def chunk(kind, content, children=b""):
        return kind + struct.pack("<II", len(content), len(children)) + content + children

    children = chunk(b"SIZE", struct.pack("<III", *size)) + chunk(b"XYZI", xyzi) + chunk(b"RGBA", rgba)
    with open(path, "wb") as f:
        f.write(b"VOX " + struct.pack("<I", 150) + chunk(b"MAIN", b"", children))


def _write_preview(path, voxels, colours, scale=12):
    """Side view as the game camera sees it: looking along -X, screen-right = +Z, screen-up = +Y."""
    zs = [p[2] for p in voxels]
    ys = [p[1] for p in voxels]
    z0, z1, y0, y1 = min(zs), max(zs), min(ys), max(ys)
    w, h = (z1 - z0 + 3) * scale, (y1 - y0 + 3) * scale
    background = (40, 40, 48)
    nearest = {}
    for (x, y, z), slot in voxels.items():
        if (y, z) not in nearest or x > nearest[(y, z)][0]:
            nearest[(y, z)] = (x, slot)
    pixels = [[background] * w for _ in range(h)]
    for (y, z), (_, slot) in nearest.items():
        px, py = (z - z0 + 1) * scale, (y1 - y + 1) * scale
        for yy in range(py, py + scale - 1):
            for xx in range(px, px + scale - 1):
                pixels[yy][xx] = colours[slot]
    _png(path, w, h, pixels)
