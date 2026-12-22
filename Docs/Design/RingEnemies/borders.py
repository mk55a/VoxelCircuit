"""Border mock-ups: one heavy ring below, three light ways to mark the top limit. Uses concept.py's builders."""
import bpy, math, random, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from concept import *
import concept as C

TOP = 6.9
PALE = lin("#D6E4FF")   # cool white: amber reads as windows, cyan is the player, magenta the enemy


def sky():
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True
    nt = w.node_tree
    t = nt.nodes.new("ShaderNodeTexEnvironment")
    t.image = bpy.data.images.load(ROOT + "Assets/Art/Environment/Sky_LowCloud_Pano.png")
    nt.links.new(t.outputs[0], nt.nodes["Background"].inputs[0])


def fog():
    """Mist by distance and by depth below the ring, so the city sinks into cloud and the far side fades."""
    for m in bpy.data.materials:
        if not m.use_nodes or m.name.startswith("edge"):
            continue
        nt = m.node_tree; N = nt.nodes
        out = next((n for n in N if n.type == "OUTPUT_MATERIAL"), None)
        if not out or not out.inputs[0].links: continue
        src = out.inputs[0].links[0].from_socket
        cam, geo, sep = N.new("ShaderNodeCameraData"), N.new("ShaderNodeNewGeometry"), N.new("ShaderNodeSeparateXYZ")
        nt.links.new(geo.outputs["Position"], sep.inputs[0])
        def rng(s, a, b, c, d):
            r = N.new("ShaderNodeMapRange"); nt.links.new(s, r.inputs[0])
            for i, v in enumerate((a, b, c, d)): r.inputs[i + 1].default_value = v
            return r.outputs[0]
        d = rng(cam.outputs["View Distance"], 30, 150, 0, 0.82)
        h = rng(sep.outputs[2], -9, -30, 0, 0.97)
        mx = N.new("ShaderNodeMath"); mx.operation = "MAXIMUM"
        nt.links.new(d, mx.inputs[0]); nt.links.new(h, mx.inputs[1])
        e = N.new("ShaderNodeEmission"); e.inputs[0].default_value = (*lin("#43294F"), 1)
        mix = N.new("ShaderNodeMixShader")
        nt.links.new(mx.outputs[0], mix.inputs[0]); nt.links.new(src, mix.inputs[1])
        nt.links.new(e.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], out.inputs[0])


def edge_mat(alpha, glow=1.6, color=PALE):
    m = mat("edge", color, glow=glow, alpha=round(alpha, 2))
    m.surface_render_method = "BLENDED"
    return m


def base_ring(hot=()):
    """The one solid thing: open deck of plates on two rails, with legs that vanish into the mist."""
    z, n = -7.0, 240
    seg = 2 * math.pi * R / n
    rnd = random.Random(3)
    plate = [cube_mesh("plate", seg * 0.96, w, 0.35, vmat(s)) for w, s in ((2.2, "STEEL"), (1.9, "STEEL2"), (2.2, "STEEL3"))]
    rail = cube_mesh("rail", seg * 1.01, 0.4, 0.75, vmat("STEEL2"))
    lamp, hotl = cube_mesh("lamp", 0.45, 0.08, 0.13, vmat("AMBER")), cube_mesh("hotl", seg * .8, 0.08, 0.2, vmat("HOT"))
    leg, foot = cube_mesh("leg", 1.2, 1.2, 40, vmat("STEEL2")), cube_mesh("foot", 3.4, 2.6, 1.1, vmat("STEEL"))
    vent = cube_mesh("vent", 0.8, 0.9, 0.3, vmat("STEEL3"))
    for i in range(-n // 2, n // 2):
        d = i * seg
        is_hot = any(abs(d - h) < seg * .75 for h in hot)
        add(rail, on_ring(d, z - .45, radius=R + 1.1)); add(rail, on_ring(d, z - .45, radius=R - 1.1))
        if rnd.random() > .14 or is_hot: add(rnd.choice(plate), on_ring(d, z - .18))
        if is_hot: add(hotl, on_ring(d, z - .42, radius=R + 1.34))
        elif i % 2 == 0: add(lamp, on_ring(d, z - .42, radius=R + 1.34))
        if rnd.random() < .12: add(vent, on_ring(d, z - .95))
        if i % 15 == 7: add(foot, on_ring(d, z - 1.3)); add(leg, on_ring(d, z - 21.8))


def top_dissolve(ship_d):
    """1: the barrier's own edge. Solid-ish at the limit, breaking into loose voxels above it."""
    rnd = random.Random(8); cell = 0.32
    for i in range(int(-34 / cell), int(34 / cell)):
        d = i * cell
        near = max(0, 1 - abs(d - ship_d) / 9)
        fade = max(0, 1 - abs(d) / 34)
        for row in range(6):
            if rnd.random() > (0.62, .34, .2, .11, .06, .03)[row]: continue
            a = (0.16 + 0.5 * near) * fade * (1 - row * .12)
            if a < .03: continue
            add(cube_mesh("v", cell * .8, .1, cell * (.3 if row == 0 else .55), edge_mat(round(a, 1) or .06)), on_ring(d, TOP + row * cell))


BEACON_GAP = 2 * math.pi * R / 32


def beacon():
    v = {}
    box(v, -4, 4, -2, 2, 2, 3, "STEEL3"); box(v, -2, 2, -2, 2, 0, 5, "STEEL"); box(v, -1, 1, -1, 1, -2, -1, "AMBER")
    box(v, -7, -5, -1, 1, 2, 3, "STEEL2"); box(v, 5, 7, -1, 1, 2, 3, "STEEL2"); box(v, 0, 0, 0, 0, 6, 10, "STEEL2")
    return v


def top_beacons(ship_d, offset=2.6):
    """2: hovering marker buoys, far apart, with a faint dotted line between them."""
    me = voxel_mesh("beacon", beacon())
    for i in range(-16, 16):
        add(me, on_ring(i * BEACON_GAP + offset, TOP + .2))
    for i in range(-60, 60):
        d = i * .75
        a = (0.10 + .4 * max(0, 1 - abs(d - ship_d) / 7)) * max(0, 1 - abs(d) / 40)
        if a > .03: add(cube_mesh("dash", .2, .06, .06, edge_mat(round(a, 1) or .05)), on_ring(d, TOP))


def frame_mesh(c, material):
    me = bpy.data.meshes.new("frame"); o, i = c * .45, c * .37
    v = [(x * k, 0, z * k) for k in (o, i) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    me.from_pydata(v, [], [(j, (j + 1) % 4, 4 + (j + 1) % 4, 4 + j) for j in range(4)])
    me.materials.append(material); me.update()
    return me


def field_patch(ship_d, ship_h, limit=TOP, reach=4.3):
    """3: invisible until the ship gets close, then a patch of voxel cells lights up over it."""
    cell = .5; rnd = random.Random(2)
    for i in range(-12, 13):
        for row in range(0, 5):
            d, z = round(ship_d / cell) * cell + i * cell, limit + row * cell
            r = math.hypot((d - ship_d) * .8, (z - ship_h) * 1.35)
            a = max(0, 1 - r / reach) 
            if a < .05: continue
            add(frame_mesh(cell, edge_mat(round(a * .9, 1) or .05, 1.3)), on_ring(d, z))
            if rnd.random() < .22: add(cube_mesh("cell", cell * .7, .04, cell * .7, edge_mat(round(a * .5, 1) or .05, 1.1)), on_ring(d, z))


def scene(top, ship_d=-2.2, ship_h=2.2):
    reset(); sky(); sun((35, 0, 20), 2.2, (.85, .88, 1)); city()
    base_ring(hot=(6.5, -9.5)); ship, chaser = flyers()
    add(ship, on_ring(ship_d, ship_h))
    for i in range(5): add(chaser, on_ring(9 + i * 2.3, .4 + .7 * math.sin(i * 1.1)) @ FLIP)
    add(voxel_mesh("lf", lancer_fork()), on_ring(6.5, -6.95)); beam(6.5, -5.7, TOP - .1)
    sp = voxel_mesh("sp", spitter())
    if top == 1: top_dissolve(ship_d)
    if top in (2, 4): top_beacons(ship_d)
    if top in (3, 4): field_patch(ship_d, ship_h)
    if top in (2, 4):
        add(sp, on_ring(2.6 - BEACON_GAP, TOP - .05, flip=True)); shots(2.6 - BEACON_GAP, TOP - .4, up=-1, reach=(2.6, 5, 7.4, 9.5))
    else:
        add(sp, on_ring(-9.5, -6.95)); shots(-9.5, -6.6, reach=(2.6, 5, 7.4, 9.5))


for w in WHAT:
    if w.startswith("t"):
        k = int(w[1]); h = 5.4 if k in (3, 4) else 2.0
        scene(k, ship_h=h); fog(); shoot("top" + w[1], (0, -(R + 22), h * .6), (0, 0, h * .6))
    if w == "vast":
        scene(4, ship_h=5.0); fog(); shoot("vast", (34, -(R + 62), 15), (4, -20, -2), fov=44)
