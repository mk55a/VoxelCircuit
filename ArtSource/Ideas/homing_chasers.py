# Sketches for the homing Chaser (dev log 15). Needs only rng(a, b), which counts from a to b, both included.
"""Homing drones: the same from all four sides, so they have no top. x = forward."""
import math
def rng(a, b): return range(a, b + 1)
def shade(z, r): return "T" if z > r * .5 else "V" if z < -r * .4 else "U"
def disc(v, x, r, f):
    for y in rng(-6, 6):
        for z in rng(-6, 6):
            if math.hypot(y, z) <= r: v[(x, y, z)] = f(y, z)
def four(v, x, w, k, s):
    for p in ((x, w, k), (x, w, -k), (x, k, w), (x, -k, w)): v[p] = s
def needle():
    """Slim homing dart: long point, bright collar, four small loose fins."""
    v = {}
    for x in rng(-3, 10):
        r = 2.6 * ((10.8 - x) / 13.8) ** .7
        disc(v, x, r, lambda y, z: "E" if x > 8 else "N" if x == -3 else shade(z, r))
    for x in (-5, -4): disc(v, x, 1.6, lambda y, z: "L")
    for x in rng(-9, -6): disc(v, x, 2.3 if x > -9 else 1.6, lambda y, z: "L" if x == -9 else "N" if x == -6 else shade(z, 2.3))
    for x in rng(-10, -3):
        for k in rng(3, 5):
            if -10 + (5 - k) <= x <= -3 - (k - 3) * 2: four(v, x, 0, k, "E" if x == -3 - (k - 3) * 2 else "U")
    return v
def seeker():
    """Drone with an eye: a round lamp for a nose, held by four short jaws; the body tapers to the back."""
    v = {}
    for x in rng(3, 8): disc(v, x, 2.7 if 4 <= x <= 6 else 2.2 if x in (3, 7) else 1.2, lambda y, z: "L")
    for x in rng(-9, 1):
        r = 3.6 * ((x + 11.5) / 12.5) ** .6
        disc(v, x, r, lambda y, z: "N" if x == 1 else "S" if x == -3 else "L" if x == -9 else shade(z, r))
    for x in rng(0, 8):
        k = 4 if x < 6 else 3
        for w in (-1, 0, 1):
            if x > 6 and w: continue
            four(v, x, w, k, "E" if x >= 7 else "N" if x == 0 else "U")
    for x in rng(-10, -5): four(v, x, 0, 4 if x < -7 else 3, "U" if x > -10 else "E")
    return v
def spearhead():
    """Four loose blades that close to a point round a burning core."""
    v = {}
    for x in rng(-9, 10):
        t = (x + 9) / 19; k = 4.6 * math.sin(math.pi * min(1, .28 + t * .72)) ** .8 if x < 9 else 0
        w = 1 if -6 <= x <= 3 else 0
        for a in rng(-w, w): 
            q = round(k) - (1 if a else 0)
            four(v, x, a, max(q, 1) if x < 9 else 0, "E" if x > 6 or x == -9 else "T" if not a and x > -3 else "U")
            if q > 2 and x < 5 and not a: four(v, x, a, q - 1, "N")
    for x in rng(-5, 4):
        r = 2.0 * math.sin(math.pi * (x + 6) / 11.5) ** .6
        for y in rng(-2, 2):
            for z in rng(-2, 2):
                if math.hypot(y, z) <= r and (x, y, z) not in v: v[(x, y, z)] = "L"
    for x in rng(-8, -7): disc(v, x, 1.2, lambda y, z: "L" if x == -8 else "N")
    return v
def shuttle():
    """Short and quick: a cone, a gap of light, and a ring of four plates that steers it."""
    v = {}
    for x in rng(0, 9):
        r = 3.4 * ((9.7 - x) / 9.7) ** .8
        disc(v, x, r, lambda y, z: "E" if x > 7 else "N" if x == 0 else shade(z, r))
    for x in rng(-6, -1): disc(v, x, 1.5, lambda y, z: "L" if x in (-1, -2, -6) else "N")
    for x in rng(-8, -3):
        for w in rng(-2, 2):
            for k in (4,): 
                if abs(w) + max(0, -6 - x) <= 2: four(v, x, w, k, "E" if x == -3 else "S" if x == -5 else "U")
    return v
STY = [("needle", needle), ("seeker", seeker), ("spearhead", spearhead), ("shuttle", shuttle)]
