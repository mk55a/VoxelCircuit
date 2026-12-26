"""Concept renders: ring-mounted enemies (laser, spreader) and the ring platform, at the game's real scale."""
import bpy, math, random, sys, os
from mathutils import Matrix, Vector

OUT = sys.argv[sys.argv.index("--") + 1]
WHAT = sys.argv[sys.argv.index("--") + 2:]
ROOT = "D:/Personal/ResogunFeatures/"
R = 60.0
VOX = 0.1

HEX = dict(P="#D62478", S="#FF8028", D="#343246", A="#FFDC78", L="#FFDC78", W="#FFE9F4",
           STEEL="#4A4C58", STEEL2="#33343F", STEEL3="#6A6C78", AMBER="#FFB35C", HOT="#FF3C96")


def lin(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


_mats = {}


def mat(name, color, glow=0.0, ambient=0.28, alpha=1.0):
    key = (name, glow, ambient, alpha)
    if key in _mats:
        return _mats[key]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n = m.node_tree.nodes
    b = n["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = 1
    b.inputs["Specular IOR Level"].default_value = 0
    b.inputs["Emission Color"].default_value = (*color, 1)
    b.inputs["Emission Strength"].default_value = glow if glow else ambient
    b.inputs["Alpha"].default_value = alpha
    _mats[key] = m
    return m


def vmat(slot):
    if slot == "L":
        return mat("lamp", lin(HEX["L"]), glow=2.2)
    if slot == "HOT":
        return mat("hot", lin(HEX["HOT"]), glow=3.0)
    if slot == "AMBER":
        return mat("amber", lin(HEX["AMBER"]), glow=1.8)
    return mat(slot, lin(HEX[slot]), ambient=0.75 if slot in "PSDA" else 0.28)


F = [((1, 0, 0), [(1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)]),
     ((-1, 0, 0), [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)]),
     ((0, 1, 0), [(-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)]),
     ((0, -1, 0), [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]),
     ((0, 0, 1), [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)]),
     ((0, 0, -1), [(-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)])]


def voxel_mesh(name, voxels, size=VOX, gap=0.94):
    """Voxels keyed (x, y, z), z up. Cubes slightly shrunk over a dark core so the grid reads like the other sheets."""
    verts, faces, idx, slots = [], [], [], []
    for (x, y, z), slot in voxels.items():
        if slot not in slots:
            slots.append(slot)
        for nrm, corners in F:
            if (x + nrm[0], y + nrm[1], z + nrm[2]) in voxels:
                continue
            base = len(verts)
            for c in corners:
                k = [c[i] * (0.5 if nrm[i] else 0.5 * gap) for i in range(3)]
                verts.append(((x + k[0]) * size, (y + k[1]) * size, (z + k[2]) * size))
            faces.append((base, base + 1, base + 2, base + 3))
            idx.append(slots.index(slot))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    for s in slots:
        me.materials.append(vmat(s))
    me.polygons.foreach_set("material_index", idx)
    me.update()
    return me


def add(me, matrix, name="o"):
    o = bpy.data.objects.new(name, me)
    o.matrix_world = matrix
    bpy.context.scene.collection.objects.link(o)
    return o


# ---- enemies (z = 0 is the deck they stand on) ---------------------------------------------------------------

def box(v, x0, x1, y0, y1, z0, z1, s):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            for z in range(z0, z1 + 1):
                v[(x, y, z)] = s


def claw_base(v):
    """Four clamps that grip the ring, so it clearly belongs on it and can hang upside down too."""
    box(v, -5, 5, -4, 4, 1, 2, "D")
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(v, *sorted((sx * 6, sx * 8)), *sorted((sy * 3, sy * 5)), 0, 1, "D")
            box(v, *sorted((sx * 5, sx * 7)), *sorted((sy * 3, sy * 4)), 2, 3, "D")
            v[(sx * 8, sy * 5, 0)] = v[(sx * 8, sy * 4, 0)] = v[(sx * 8, sy * 3, 0)] = "S"


def lancer_fork():
    v = {}
    claw_base(v)
    for z in range(3, 11):
        r = [4.2, 4.9, 5.3, 5.3, 5.3, 4.9, 4.2, 3.2][z - 3]
        for x in range(-6, 7):
            for y in range(-6, 7):
                if x * x + y * y <= r * r:
                    v[(x, y, z)] = "S" if z in (5, 6) else "P"
    for a, b in ((0, -5), (-1, -5), (1, -5)):        # eye slit facing the camera
        v[(a, b, 8)] = "L"
    for sx in (-1, 1):                                # the two prongs that hold the beam
        box(v, *sorted((sx * 4, sx * 5)), -1, 1, 9, 12, "D")
        box(v, *sorted((sx * 3, sx * 4)), -1, 1, 12, 18, "D")
        box(v, *sorted((sx * 5, sx * 5)), -1, 1, 12, 15, "P")
        box(v, *sorted((sx * 3, sx * 3)), -1, 1, 18, 20, "S")
        v[(sx * 2, 0, 14)] = v[(sx * 2, 0, 17)] = "A"
    box(v, -1, 1, -1, 1, 11, 12, "L")
    return v


def lancer_bud():
    v = {}
    claw_base(v)
    for z in range(3, 8):
        r = [3.2, 3.6, 3.6, 3.2, 2.8][z - 3]
        for x in range(-5, 6):
            for y in range(-5, 6):
                if x * x + y * y <= r * r:
                    v[(x, y, z)] = "S" if z == 5 else "D"
    for k in range(6):                                # six petals opened around the lens
        a = math.radians(60 * k + 30)
        for i in range(12):
            rad = 2.5 + 4.6 * math.sin(min(1, i / 8) * math.pi / 2)
            for w in (-1.6, -0.8, 0, 0.8, 1.6):
                if abs(w) > 1.7 - max(0, i - 7) * 0.45:
                    continue
                x = math.cos(a) * rad - math.sin(a) * w
                y = math.sin(a) * rad + math.cos(a) * w
                v[(round(x), round(y), 7 + i)] = "A" if i == 11 else ("S" if i == 10 else "P")
    box(v, -2, 2, -2, 2, 8, 9, "D")
    box(v, -1, 1, -1, 1, 10, 12, "L")
    return v


def spitter():
    v = {}
    claw_base(v)
    for z in range(3, 9):
        r = [5.6, 6.2, 6.2, 5.8, 4.8, 3.2][z - 3]
        for x in range(-7, 8):
            for y in range(-7, 8):
                if x * x + y * y <= r * r:
                    v[(x, y, z)] = "S" if z == 4 else "P"
    for deg in (-38, 0, 38):                          # three fixed barrels: the fan is visible before it fires
        a = math.radians(deg)
        for i in range(0, 28):
            t = 5 + i * 0.4
            cx, cz = math.sin(a) * t, 2.5 + math.cos(a) * t
            for ox in (-1, 0, 1):
                for oy in (-1, 0, 1):
                    c = (round(cx + ox * math.cos(a)), oy, round(cz - ox * math.sin(a)))
                    v[c] = "L" if i >= 26 and ox == 0 and oy == 0 else ("S" if i >= 23 else "D")
    v[(-1, -6, 6)] = v[(0, -6, 6)] = v[(1, -6, 6)] = "L"
    v[(-4, -5, 6)] = v[(4, -5, 6)] = "L"
    return v


def obj_model(path, palette, emission, glow=2.0):
    """Unity OBJ (x negated, y up, +z forward) to z up, nose along +x."""
    vs, uvs, faces, fuv = [], [], [], []
    for l in open(ROOT + path):
        p = l.split()
        if not p:
            continue
        if p[0] == "v":
            x, y, z = map(float, p[1:4])
            vs.append((z, x, y))
        elif p[0] == "vt":
            uvs.append((float(p[1]), float(p[2])))
        elif p[0] == "f":
            q = [t.split("/") for t in p[1:]]
            faces.append([int(t[0]) - 1 for t in q])
            fuv.append([int(t[1]) - 1 for t in q])
    me = bpy.data.meshes.new(path)
    me.from_pydata(vs, [], faces)
    layer = me.uv_layers.new(name="UV")
    i = 0
    for q in fuv:
        for t in q:
            layer.data[i].uv = uvs[t]
            i += 1
    m = bpy.data.materials.new(path)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 1
    b.inputs["Specular IOR Level"].default_value = 0
    pal = nt.nodes.new("ShaderNodeTexImage")
    pal.image = bpy.data.images.load(ROOT + palette, check_existing=True)
    pal.interpolation = "Closest"
    emi = nt.nodes.new("ShaderNodeTexImage")
    emi.image = bpy.data.images.load(ROOT + emission, check_existing=True)
    emi.interpolation = "Closest"
    mix = nt.nodes.new("ShaderNodeVectorMath")
    mix.operation = "MULTIPLY_ADD"
    mix.inputs[1].default_value = (glow,) * 3
    nt.links.new(emi.outputs[0], mix.inputs[0])
    amb = nt.nodes.new("ShaderNodeVectorMath")
    amb.operation = "SCALE"
    amb.inputs["Scale"].default_value = 0.25 if "City" not in path else 0.05
    nt.links.new(pal.outputs[0], amb.inputs[0])
    nt.links.new(amb.outputs[0], mix.inputs[2])
    nt.links.new(pal.outputs[0], b.inputs["Base Color"])
    nt.links.new(mix.outputs[0], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = 1
    me.materials.append(m)
    me.update()
    return me


# ---- placing things on the ring -------------------------------------------------------------------------------

def on_ring(metres, height, tilt=0.0, radius=R, flip=False):
    """Metres right of screen centre. Local x = screen right, y = into the screen, z = up."""
    a = metres / R
    m = Matrix.Translation((math.sin(a) * radius, -math.cos(a) * radius, height)) @ Matrix.Rotation(a, 4, "Z")
    m = m @ Matrix.Rotation(-tilt, 4, "Y")
    return m @ Matrix.Rotation(math.pi, 4, "Y") if flip else m


def cube_mesh(name, sx, sy, sz, material):
    me = bpy.data.meshes.new(name)
    c = [(x * sx / 2, y * sy / 2, z * sz / 2) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    me.from_pydata(c, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    me.materials.append(material)
    me.update()
    return me


def ring_projector(z, up, hot=()):
    """Option A: the machine that projects the barrier. up = +1 bottom ring, -1 the same ring hung from above."""
    n = 240
    seg = 2 * math.pi * R / n
    deck = cube_mesh("deck", seg * 0.985, 2.6, 0.5, vmat("STEEL"))
    lip = cube_mesh("lip", seg * 0.985, 0.5, 0.9, vmat("STEEL2"))
    under = cube_mesh("under", seg * 1.01, 1.6, 0.7, vmat("STEEL2"))
    lamp = cube_mesh("lamp", seg * 0.34, 0.08, 0.14, vmat("AMBER"))
    hotlamp = cube_mesh("hotl", seg * 0.8, 0.08, 0.2, vmat("HOT"))
    socket = cube_mesh("socket", 1.5, 1.9, 0.12, vmat("STEEL3"))
    rib = cube_mesh("rib", 0.4, 3.0, 1.5, vmat("STEEL3"))
    if up < 0:                                        # the top ring sits behind the HUD, so it is much slimmer
        deck = cube_mesh("deck", seg * 0.985, 1.2, 0.3, vmat("STEEL"))
        lip = cube_mesh("lip", seg * 0.985, 0.3, 0.4, vmat("STEEL2"))
    for i in range(-n // 2, n // 2):
        d = i * seg
        isHot = any(abs(d - h) < seg * 0.75 for h in hot)
        add(deck, on_ring(d, z - up * 0.25))
        if up < 0:
            add(lip, on_ring(d, z + 0.2, radius=R + 0.7))
            add(hotlamp if isHot else lamp, on_ring(d, z + 0.2, radius=R + 0.88))
            continue
        add(lip, on_ring(d, z - up * 0.45, radius=R + 1.5))
        add(under, on_ring(d, z - up * 0.85))
        add(hotlamp if isHot else lamp, on_ring(d, z - up * 0.4, radius=R + 1.77))
        if i % 4 == 0:
            add(socket, on_ring(d, z + up * 0.03))
        if i % 8 == 4:
            add(rib, on_ring(d + seg / 2, z - up * 0.6))


def ring_rail(z, carts=()):
    """Option B: an elevated maglev line on pillars; the enemies ride it."""
    n = 240
    seg = 2 * math.pi * R / n
    beam = cube_mesh("beam", seg * 1.01, 1.1, 0.8, vmat("STEEL2"))
    rail = cube_mesh("rail", seg * 1.01, 0.22, 0.22, vmat("STEEL3"))
    strip = cube_mesh("strip", seg * 0.5, 0.06, 0.1, vmat("AMBER"))
    pillar = cube_mesh("pillar", 0.9, 0.9, 40, vmat("STEEL"))
    cap = cube_mesh("cap", 2.0, 2.2, 0.7, vmat("STEEL"))
    for i in range(-n // 2, n // 2):
        d = i * seg
        add(beam, on_ring(d, z - 0.62))
        add(rail, on_ring(d, z - 0.11, radius=R + 0.42))
        add(rail, on_ring(d, z - 0.11, radius=R - 0.42))
        add(strip, on_ring(d, z - 0.6, radius=R + 0.58))
        if i % 10 == 5:
            add(cap, on_ring(d, z - 1.35))
            add(pillar, on_ring(d, z - 21.6))


def beam(metres, z0, z1):
    h = z1 - z0
    core = cube_mesh("core", 0.16, 0.16, h, mat("core", (1, 0.75, 0.88), glow=5))
    halo = cube_mesh("halo", 0.42, 0.42, h, mat("halo", lin("#FF2E8C"), glow=1.6, alpha=0.55))
    add(core, on_ring(metres, (z0 + z1) / 2))
    add(halo, on_ring(metres, (z0 + z1) / 2))
    bit = cube_mesh("bit", 0.13, 0.13, 0.13, mat("bit", lin("#FF5CA8"), glow=3))
    rnd = random.Random(5)
    for _ in range(int(h * 5)):                       # loose voxels carried up by the beam
        add(bit, on_ring(metres + rnd.uniform(-0.45, 0.45), rnd.uniform(z0, z1), radius=R + rnd.uniform(-.3, .3)))


def shots(metres, z, up=1, reach=(3.0, 6.2, 9.4, 11.6)):
    for deg in (-38, 0, 38):
        a = math.radians(deg)
        for i, t in enumerate(reach):
            alpha = (1, 1, 0.75, 0.28)[i]
            s = 0.42 * (1, 1, 0.85, 0.6)[i]
            o = cube_mesh("shell", s, s, s, mat("shell", lin("#FF2E8C"), glow=2.4, alpha=alpha))
            c = cube_mesh("core", s * 0.5, s * 1.1, s * 0.5, mat("score", lin("#FFF2F8"), glow=5, alpha=alpha))
            m = on_ring(metres + math.sin(a) * t, z + up * math.cos(a) * t, tilt=math.radians(45))
            add(o, m)
            add(c, m)


def city(seed=4):
    kit = "Assets/Art/City/"
    pal, emi = kit + "City_Palette.png", kit + "City_Emission.png"
    g = {n: obj_model(kit + n + ".obj", pal, emi, glow=1.1) for n in
         ("Base_1x1", "Base_2x2", "Shaft_1x1_A", "Shaft_1x1_B", "Shaft_2x2_Banded", "Shaft_2x2_FinsB",
          "Setback_2x2_to_1x1", "Crown_1x1", "Crown_2x2")}
    rnd = random.Random(seed)
    placed = []
    tries = 0
    while len(placed) < 62 and tries < 4000:
        tries += 1
        a, d = rnd.uniform(0, 2 * math.pi), 53 * math.sqrt(rnd.random())
        x, y = d * math.cos(a), d * math.sin(a)
        if any((x - px) ** 2 + (y - py) ** 2 < 110 for px, py in placed):
            continue
        placed.append((x, y))
        z = -44.0
        big = rnd.random() < 0.6
        stack = ["Base_2x2" if big else "Base_1x1"]
        for _ in range(rnd.randint(2, 5)):
            stack.append(rnd.choice(["Shaft_2x2_Banded", "Shaft_2x2_FinsB"] if big else ["Shaft_1x1_A", "Shaft_1x1_B"]))
        stack.append("Crown_2x2" if big else "Crown_1x1")
        for n in stack:
            add(g[n], Matrix.Translation((x, y, z)))
            z += 8


def world(strength=1.0):
    w = bpy.data.worlds.new("w")
    bpy.context.scene.world = w
    w.use_nodes = True
    nt = w.node_tree
    bg = nt.nodes["Background"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.38
    ramp.color_ramp.elements[0].color = (*lin("#4A2A5C"), 1)
    ramp.color_ramp.elements[1].position = 0.72
    ramp.color_ramp.elements[1].color = (*lin("#17122B"), 1)
    mp = nt.nodes.new("ShaderNodeMapRange")
    mp.inputs[1].default_value, mp.inputs[2].default_value = -1, 1
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs[2], mp.inputs[0])
    nt.links.new(mp.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], bg.inputs[0])
    bg.inputs[1].default_value = strength


def sun(rot, energy, color=(1, 1, 1)):
    l = bpy.data.lights.new("sun", "SUN")
    l.energy, l.color = energy, color
    o = bpy.data.objects.new("sun", l)
    o.rotation_euler = [math.radians(v) for v in rot]
    bpy.context.scene.collection.objects.link(o)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear()
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE"
    s.view_settings.view_transform = "Standard"
    s.eevee.taa_render_samples = 24


def shoot(name, eye, target, fov=44, size=(1600, 900), ortho=None):
    s = bpy.context.scene
    c = bpy.data.cameras.new("c")
    c.sensor_fit = "VERTICAL"
    c.clip_end = 600
    if ortho:
        c.type, c.ortho_scale = "ORTHO", ortho
    else:
        c.angle = math.radians(fov)
    o = bpy.data.objects.new("c", c)
    o.location = eye
    o.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    s.collection.objects.link(o)
    s.camera = o
    s.render.resolution_x, s.render.resolution_y = size
    s.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)


# ---- pictures -------------------------------------------------------------------------------------------------

def sheet():
    for name, build in (("lancer_fork", lancer_fork), ("lancer_bud", lancer_bud), ("spitter", spitter)):
        reset()
        world(0.35)
        bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].links and \
            bpy.context.scene.world.node_tree.links.remove(bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].links[0])
        bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*lin("#101022"), 1)
        sun((40, 0, 25), 2.6)
        v = build()
        print(name, len(v), "voxels", [(min(c), max(c)) for c in zip(*v)])
        add(voxel_mesh(name, v), Matrix.Identity(4))
        shoot(name + "_side", (0, -20, 1.05), (0, 0, 1.05), size=(620, 620), ortho=2.7)
        shoot(name + "_quarter", (9, -13, 8), (0, 0, 0.95), size=(620, 620), ortho=2.9)


def flyers():
    ship = obj_model("Assets/Art/Ships/Kestrel/Kestrel.obj", "Assets/Art/Ships/Kestrel/Kestrel_Palette.png",
                     "Assets/Art/Ships/Kestrel/Kestrel_Emission.png")
    chaser = obj_model("Assets/Art/Enemies/Chaser/Chaser.obj", "Assets/Art/Enemies/Chaser/Chaser_Palette.png",
                       "Assets/Art/Enemies/Chaser/Chaser_Emission.png")
    return ship, chaser


FLIP = Matrix.Rotation(math.pi, 4, "Z")


def game():
    reset()
    world()
    sun((35, 0, 20), 2.4, (0.85, 0.88, 1))
    city()
    ring_projector(-7.0, 1, hot=(6.5, -9.5))
    ring_projector(7.0, -1)
    ship, chaser = flyers()
    add(ship, on_ring(-2.2, -1.2))
    for i in range(5):
        add(chaser, on_ring(3.4 + i * 2.3, 2.6 + 0.7 * math.sin(i * 1.1)) @ FLIP)
    add(voxel_mesh("lf", lancer_fork()), on_ring(6.5, -6.95))
    beam(6.5, -5.7, 6.9)
    add(voxel_mesh("sp", spitter()), on_ring(-9.5, -6.95))
    shots(-9.5, -6.6)
    cam = -1.2 * 0.6
    shoot("game", (0, -(R + 22), cam), (0, 0, cam))


def wide(option):
    reset()
    world()
    sun((35, 0, 20), 2.4, (0.85, 0.88, 1))
    city()
    ship, chaser = flyers()
    lf, sp = voxel_mesh("lf", lancer_fork()), voxel_mesh("sp", spitter())
    if option == "A":
        ring_projector(-7.0, 1, hot=(9, -14))
        ring_projector(7.0, -1, hot=(-4,))
        add(sp, on_ring(-4, 6.95, flip=True))
        shots(-4, 6.6, up=-1)
    else:
        ring_rail(-7.0)
        cart = cube_mesh("cart", 3.0, 1.9, 0.5, vmat("STEEL3"))
        for d in (9, -14):
            add(cart, on_ring(d, -6.8))
    lift = 0 if option == "A" else 0.4
    add(lf, on_ring(9, -6.95 + lift))
    beam(9, -5.7 + lift, 6.9)
    add(sp, on_ring(-14, -6.95 + lift))
    add(ship, on_ring(0.5, -0.5))
    for i in range(6):
        add(chaser, on_ring(13 + i * 2.3, 1.5 + 0.8 * math.sin(i)) @ FLIP)
    shoot("wide_" + option, (26, -(R + 46), 21), (3, -R + 14, -4), fov=40)


if "sheet" in WHAT: sheet()
if "game" in WHAT: game()
if "A" in WHAT: wide("A")
if "B" in WHAT: wide("B")
