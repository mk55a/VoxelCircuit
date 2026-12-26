"""Fragments Chasers with a sleek front. x = forward, y = width, z = up."""
import math
from enemy_styles import rng, gunner_b, bomber_c
def ogive(x, x0, x1, r): return r * max(0, 1 - ((x - x0) / (x1 - x0)) ** 2) ** .8
def four(v, x, w, k, s):
    for p in ((x, w, k), (x, w, -k), (x, k, w), (x, -k, w)): v[p] = "V" if s == "U" and p[2] < 0 else "U" if s == "T" and p[2] < 0 else s
def disc(v, x, r, f):
    n = int(r) + 1
    for y in rng(-n, n):
        for z in rng(-n, n):
            if math.hypot(y, z) <= r: v[(x, y, z)] = f(y, z)
def body(z, r): return "T" if z > r * .45 else "V" if z < -r * .3 else "U"

def comet():
    """Long smooth bullet nose, a thin core, four plates that carry the nose's line backwards."""
    v = {}
    for x in rng(-1, 14):
        r = ogive(x, -3, 15.5, 4.6)
        disc(v, x, r, lambda y, z: "E" if x > 12 else "N" if x == -1 else body(z, r))
        if 0 < x < 10: four(v, x, 0, int(r), "E")                   # crease line
    for x in (-3, -2): disc(v, x, 3.0, lambda y, z: "L")
    for x in rng(-11, -4):
        disc(v, x, 2.4 - (-4 - x) * .12, lambda y, z: "L" if x == -11 else "N")
        k = 5 + (-4 - x) // 3
        for w in rng(-3, 3):
            if abs(w) <= 3 - (-4 - x) // 3: four(v, x, w, k, "E" if x == -4 else "T" if w == 0 else "U"); 
            if abs(w) <= 2 - (-4 - x) // 3: four(v, x, w, k - 1, "N")
    return v

def fender():
    """A slim nose between four teardrop fenders that float beside it."""
    v = {}
    for x in rng(-10, 14):
        r = ogive(x, -4, 15.5, 3.3) if x > -4 else 3.3 - (-4 - x) * .22
        disc(v, x, r, lambda y, z: "L" if x == -10 or x in (-4, -3) else "E" if x > 12 else "K" if x == -5 or x == -2 else "N" if x < -5 else body(z, r))
    for x in rng(-11, 7):                                           # teardrop: full at the front, thin at the back
        t = (x + 11) / 18; h = 2.5 * math.sin(math.pi * t ** 1.7) ** .7 if 0 < t < 1 else .4
        for k in rng(3, 9):
            for w in rng(-2, 2):
                if (abs(k - 6.2) / max(h, .5)) ** 2 + (w / 2.3) ** 2 > 1: continue
                four(v, x, w, k, "E" if x >= 5 else "N" if k < 5 else "T" if k >= 7 and w == 0 else "U")
    return v

def split():
    """The nose is two shells, above and below, with the light showing between them."""
    v = {}
    for x in rng(-10, 14):
        hi = 6.4 * max(0, 1 - ((x + 4) / 19) ** 2) ** .9 if x > -4 else 6.4 - (-4 - x) * .35
        w = 5.4 * max(0, 1 - ((x + 4) / 19) ** 2) ** .6 if x > -4 else 5.4 - (-4 - x) * .3
        for y in rng(-6, 6):
            for z in rng(-7, 7):
                q = (y / max(w, .4)) ** 2 + (z / max(hi, .4)) ** 2
                if q > 1: continue
                gap = 1 if x > -2 else 2
                if abs(z) < gap:
                    if x < 11 and abs(y) < w - 1.2: v[(x, y, z)] = "L" if x > -9 else "K"
                    continue
                if x in (-5, -4) and q > .5: continue               # the back halves hang loose
                v[(x, y, z)] = "E" if abs(z) == gap and q > .62 or x > 12 else "N" if x < -8 else "T" if z > hi * .6 else "U" if z > 0 else "V"
    return v

def wedge():
    """A true low front with lamps and a cabin. Has a top and a bottom, so it must not drill."""
    v = {}
    for x in rng(-5, 14):
        f = (14.6 - x) / 19.6
        top = -2 + 6.2 * f ** .62 if x > 3 else -2 + 6.2 * ((11.6) / 19.6) ** .62 + (1.5 * math.sin(math.pi * (3 - x) / 11) if x > -8 else 0)
        w = 6.6 * min(1, f * 2.6) ** .5
        for y in rng(-7, 7):
            if abs(y) > w: continue
            t = top - (abs(y) / 7) ** 2 * 1.6
            for z in rng(-3, 7):
                if z > t or z < (-3 if x < 11 else -2): continue
                s = "N" if z == -3 else "E" if z == -2 and x > 5 else "V" if z < -1 else "T" if z > t - 1 else "U"
                if -4 <= x <= 3 and z > t - 2.2 and z >= 2 and abs(y) < 5: s = "K"
                if 7 <= x <= 10 and 3 <= abs(y) and z > t - 1.3: s = "L"
                if -4 <= x <= 1 and abs(y) >= 5 and z in (-1, 0): s = "K"
                v[(x, y, z)] = s
    for x in (-7, -6):
        for y in rng(-4, 4):
            for z in rng(-2, 1): v[(x, y, z)] = "L"
    for x in rng(-12, -8):                                          # loose rear quarters and tail wing
        for y in rng(-7, 7):
            for z in rng(-3, 3):
                if z > 3 + (x + 8) * .3 or abs(y) < 2 or abs(z) == 3 and abs(y) > 5: continue
                v[(x, y, z)] = "L" if x == -12 and z == 0 else "N" if x == -12 or z == -3 else "T" if z >= 2 else "U" if z > -2 else "V"
    for x in rng(-13, -8):
        for y in rng(-7, 7): v[(x, y, 6)] = "E" if x == -8 or abs(y) == 7 else "U"
    return v

def comet():
    v = {}
    for x in rng(-2, 15):                                           # needle: rises gently from a point
        f = (15.6 - x) / 17.6; r = 4.3 * f ** .8
        disc(v, x, r, lambda y, z: "N" if x == -2 else "E" if x > 13 else body(z, r))
        if 1 < x < 9: four(v, x, 0, int(r), "E")
    for x in (-4, -3): disc(v, x, 2.6, lambda y, z: "L")
    for x in rng(-12, -5): disc(v, x, 2.3 - (-5 - x) * .1, lambda y, z: "L" if x == -12 else "K" if x == -5 else "N")
    for x in rng(-13, 1):                                           # long plates that lie along the nose's own line
        t = (1 - x) / 14; k = round(4.6 + 3.6 * t ** 1.3); w = round(2.6 * math.sin(math.pi * min(1, .12 + t * .95)) ** .8)
        for y in rng(-w, w):
            four(v, x, y, k, "E" if x > -1 else "T" if y == 0 else "U")
            if x < -1 and abs(y) < w: four(v, x, y, k - 1, "N")
    return v

def fender():
    v = {}
    for x in rng(-10, 15):
        r = 3.2 * ((15.6 - x) / 17.6) ** .75 if x > -2 else 3.0 - (-2 - x) * .16
        disc(v, x, r, lambda y, z: "L" if x == -10 or x in (-4, -3) else "E" if x > 13 else "K" if x == -5 or x == -2 else "N" if x < -5 else body(z, r))
    for x in rng(-13, 7):                                           # low in front, full over the "wheel", thin behind
        t = (7.6 - x) / 20.6; h = 2.3 * math.sin(math.pi * t ** .8) ** .8; c = 4.6 + 2.2 * min(1, t * 1.7) ** .8
        for k in rng(3, 9):
            for w in rng(-2, 2):
                if (abs(k - c) / max(h, .55)) ** 2 + (w / (1.0 + h * .55)) ** 2 > 1: continue
                four(v, x, w, k, "E" if x >= 5 else "N" if k < c - h * .5 else "T" if k >= c + h * .4 else "U")
    return v

def wedge():
    v = {}
    for x in rng(-5, 16):
        f = (16.6 - x) / 21.6
        top = -2.4 + 5.6 * f ** .85 + (1.7 * math.sin(math.pi * (4 - x) / 13) if -9 < x < 4 else 0)
        w = 6.8 * min(1, f * 2.0) ** .6
        for y in rng(-7, 7):
            if abs(y) > w: continue
            arch = 1.0 if 5 <= x <= 11 and abs(y) >= 5 else 0        # front fenders stand a little proud
            t = top - (abs(y) / 7) ** 2 * 1.4 + arch
            for z in rng(-3, 7):
                if z > max(t, -2.6) or z < (-3 if x < 12 else -2 if x < 15 else -2): continue
                s = "N" if z == -3 else "E" if z == -2 and x > 4 else "V" if z < -1 else "T" if z > t - 1 else "U"
                if -5 <= x <= 3 and z >= 2 and z > t - 2.4 and abs(y) < 6: s = "K" if x > -4 and not (abs(y) < 1 and x < 0) else "U"
                if 8 <= x <= 11 and abs(y) >= 4 and z > t - 1.1: s = "L"
                if -4 <= x <= 0 and abs(y) >= 5 and z <= 0 and z >= -2 + (x + 4) * .5: s = "K"
                v[(x, y, z)] = s
    for x in (-7, -6):
        for y in rng(-4, 4):
            for z in rng(-2, 1): v[(x, y, z)] = "L"
    for x in rng(-13, -8):
        for y in rng(-7, 7):
            for z in rng(-3, 3):
                if z > 3 + (x + 8) * .35 or abs(y) < 2 or abs(z) == 3 and abs(y) > 5: continue
                v[(x, y, z)] = "L" if x == -13 and z in (0, 1) else "N" if x == -13 or z == -3 else "T" if z >= 2 else "U" if z > -2 else "V"
    for x in rng(-14, -9):
        for y in rng(-7, 7): v[(x, y, 5 + (1 if x < -11 else 0))] = "E" if x in (-9, -11) or abs(y) == 7 else "U"
    return v
