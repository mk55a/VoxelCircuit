"""Living drones: every one is built from parts that move on their own (dev log 15). x = forward, y = across, z = up.
Each function returns {part: cubes}, every part round its own pivot."""
import math
def rng(a, b): return range(a, b + 1)
def tube(v, x, r, f, inner=-1):
    for y in rng(-7, 7):
        for z in rng(-7, 7):
            d = math.hypot(y, z)
            if inner < d <= r: v[(x, y, z)] = f(y, z)

def watcher():
    """A quad drone: an eyeball floating in a ring, four engine pods. No front or back: the eye turns, the body tilts."""
    body, eye, pod = {}, {}, {}
    for x in rng(-7, 7):
        for z in rng(-7, 7):
            d = math.hypot(x, z)
            if 4.7 < d <= 6.6:
                for y in rng(-2, 2):
                    if d > 5.8 and abs(y) == 2: continue
                    body[(x, y, z)] = "N" if d <= 5.4 else "S" if abs(x) <= 1 and abs(z) > 5 else "E" if abs(y) == 2 else "T" if abs(y) == 1 else "U"
    for s in (-1, 1):
        for x in rng(6, 9):
            for y in rng(-1, 1): body[(s * x, y, 1)] = body[(s * x, y, 0)] = "N"
    for x in rng(-4, 4):
        for y in rng(-4, 4):
            for z in rng(-4, 4):
                r = math.sqrt(x * x + y * y + z * z)
                if r <= 3.7: eye[(x, y, z)] = "L" if x >= 1.6 and math.hypot(y * .55, z) <= 2.3 else "K" if x >= .4 else "N"
    for z in rng(-3, 3):
        for x in rng(-3, 3):
            for y in rng(-4, 4):
                r = 2.5 if abs(z) < 3 else 1.7
                if math.hypot(x, y * .62) <= r: pod[(x, y, z)] = "L" if z == -3 else "N" if z == -2 else "E" if z == 3 else "T" if z > 0 else "U"
    return {"body": body, "eye": eye, "pod": pod}

def hound():
    """A head with one eye and three loose pieces that trail behind it, like a dog on a scent."""
    head, a, b, t = {}, {}, {}, {}
    for x in rng(-4, 6):
        r = 4.3 if x < 2 else 4.3 - (x - 1) * .42
        tube(head, x, r, lambda y, z: "N" if x == -4 else "E" if x == 6 else "T" if abs(z) > 2 else "U", 2.6 if x > 1 else -1)
    for x in rng(2, 5): tube(head, x, 2.3 if x < 5 else 1.6, lambda y, z: "L")
    for x in rng(-2, 1):
        for y in (-4, 4):
            for z in rng(-1, 1): head[(x, y, z)] = "L" if x > -1 else "K"
    for v, n, r in ((a, 2, 3.5), (b, 2, 2.7)):
        for x in rng(-n, n): tube(v, x, r - (abs(x) == n) * .7, lambda y, z: "N" if x == -n else "E" if x == n else "L" if x == 0 and abs(z) <= 1 else "T" if abs(z) > 1.5 else "U")
    for x in rng(-5, 2): tube(t, x, max(0, 2.1 + (x - 2) * .24), lambda y, z: "L" if x < -3 else "E" if x == 2 else "U")
    return {"head": head, "seg1": a, "seg2": b, "tail": t}

def falcon():
    """A racing drone: slim body, one eye, four fins on hinges. Folded when it sprints, spread wide when it brakes."""
    body, fin = {}, {}
    for x in rng(-6, 8):
        r = 2.6 if -3 <= x <= 4 else 2.1 if x > 4 else 1.7
        tube(body, x, r if x < 8 else 1.2, lambda y, z: "L" if x >= 6 or x == -6 else "N" if x in (5, -5) else "S" if x == -1 else "T" if abs(y) + abs(z) < 3 else "U")
    for x in rng(-10, 0):                                     # hinge at the origin, blade along -x, wide in z
        w = 2 if -8 <= x <= -3 else 1
        for y in rng(-w, w):
            for z in (0, 1):
                if z and (abs(y) == w or x > -2 or x < -8): continue
                fin[(x, y, z)] = "E" if x <= -9 or abs(y) == w and x < -5 else "N" if x == 0 else "T" if z else "U"
    return {"body": body, "fin": fin}
ALL = {"Watcher": watcher, "Hound": hound, "Falcon": falcon}
