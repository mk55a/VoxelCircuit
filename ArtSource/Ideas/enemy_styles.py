"""Enemy style ideas. x = forward, y = width (mirrored), z = up. Cubes 7.6 cm like the player's ships."""
import math
PAL = dict(T="#FF62AE", U="#D62478", V="#A01B5E", B="#5C1642", E="#FFD0E2", N="#343246", K="#1E1C2A", S="#FF8028", L="#FFDC78")
def hsh(x, y, z): return ((x * 73856093) ^ (abs(y) * 19349663) ^ (abs(z) * 83492791)) % 100
def rng(a, b): return range(a, b + 1)

# ---- A: Splinters: flat blades, the Shard's language in pink
def chaser_a():
    v = {}
    for x in rng(-12, 12):
        r = (12.6 - x) * .27 if x > -4 else 4.4 - (-4 - x) * .36
        for y in rng(-9, 9):
            for z in rng(-9, 9):
                d = abs(y) + abs(z)
                if d <= r: v[(x, y, z)] = "L" if x == -12 else "K" if x < -9 else "E" if x > 9 else "T" if z > 0 and d >= r - 1 else "U" if z >= 0 else "V"
    for k in rng(2, 8):                                             # four swept blades
        x1 = 3 - int((k - 2) * 1.35); x0 = -7 - int((k - 2) * .8)
        for x in range(x0, x1 + 1):
            s = "E" if x == x1 or k == 8 else "N" if x == x0 else "U" if (x + k) % 5 else "V"
            for p in ((x, 0, k), (x, 0, -k), (x, k, 0), (x, -k, 0)): v[p] = s
    return v
def gunner_a():
    v = {}
    for x in rng(-14, 15):
        for z in rng(-13, 13):
            for y in rng(-5, 5):
                outer = (x + 1) / 14.5; q = abs(z) / 13.2             # crescent that opens forward
                front = -8 + 1.42 * abs(z) + (0 if abs(z) > 4 else 5); back = -14 + .062 * z * z
                if not back <= x <= front + 1: continue
                if abs(y) > 4.4 - abs(z) * .3: continue
                if x > 13 - (abs(z) - 13) * 2: continue
                v[(x, y, z)] = "E" if x > front - .6 and abs(z) > 4 else "N" if x < back + 2 else "T" if z > 0 and abs(y) < 2 else "U" if z >= 0 or abs(z) > 8 else "V"
    for x in rng(-2, 13):
        r = 1.9 if x < 9 else 2.7
        for y in rng(-2, 2):
            for z in rng(-2, 2):
                if abs(y) + abs(z) <= r: v[(x, y, z)] = "S" if x > 10 else "N"
    for x in rng(-6, -2):
        for y in rng(-5, 5):
            for z in rng(-2, 2):
                if (x, y, z) in v or abs(y) <= 4: v[(x, y, z)] = "L" if abs(y) >= 3 and abs(z) <= 1 and x > -6 else v.get((x, y, z), "N")
    v[(13, 0, 0)] = "L"; return v
def bomber_a():
    v = {}
    for x in rng(-9, 9):
        for y in rng(-9, 9):
            for z in rng(-12, 12):
                d = abs(x) / 9 + abs(y) / 9 + abs(z) / 12.5
                if d > 1: continue
                if z == 0: s = "L" if d > .72 else "K"
                elif d < .74: s = "K"
                elif abs(x) == abs(y) or x == 0 and abs(z) > 8: s = "E" if abs(z) > 7 else "S"
                else: s = ("T" if (x > 0) == (y > 0) else "U") if z > 0 else "V"
                if abs(z) == 1: 
                    if d > .72: continue
                v[(x, y, z)] = s
    return v

# ---- B: Hive: shell plates over a glowing inside
def ring_plates(v, profile, seams):
    for x, r in profile.items():
        for y in rng(-9, 9):
            for z in rng(-13, 13):
                d = math.hypot(y, z)
                if d > r: continue
                seam = x in seams
                if seam and d > r - 1: continue
                v[(x, y, z)] = "S" if seam else "T" if z > r * .45 else "V" if z < -r * .45 else "U"
def chaser_b():
    v = {}; prof = {}
    for i, (x0, x1, r0) in enumerate(((3, 8, 5.2), (-1, 3, 6.2), (-5, -1, 5.2), (-9, -5, 4.0), (-12, -9, 2.6))):
        for x in rng(x0, x1): prof[x] = max(prof.get(x, 0), r0 - (.35 * (x1 - x) if i else .1 * abs(x - 5)))
    ring_plates(v, prof, (3, -1, -5, -9))
    for x in rng(6, 9):
        for y in rng(-3, 3):
            for z in rng(-3, 3):
                if math.hypot(y, z) < 3.2: v[(x, y, z)] = "L" if x == 7 else "K" if x == 6 else v.pop((x, y, z), None)
    v = {p: s for p, s in v.items() if s}
    for i in range(6):                                              # four mandibles closing in front
        x = 7 + i; k = round(4.6 - .13 * i * i)
        for p in ((x, 0, k), (x, 0, -k), (x, k, 0), (x, -k, 0)):
            y, z = p[1:]; v[p] = "E" if i > 3 else "N"
            if i < 4: v[(x, y + (1 if y > 0 else -1 if y < 0 else 0), z + (1 if z > 0 else -1 if z < 0 else 0))] = "N"
    return v
def gunner_b():
    v = {}
    prof = {x: 8.2 * (max(0, 1 - ((x + 4) / 9.2) ** 2)) ** .5 for x in rng(-13, 4)}
    ring_plates(v, prof, (-9, -5, -1))
    for x in rng(3, 14):
        r = 3.1 if x < 6 else 2.1 if x < 11 else 2.9
        for y in rng(-3, 3):
            for z in rng(-3, 3):
                if math.hypot(y, z) <= r: v[(x, y, z)] = "L" if x == 14 and abs(y) + abs(z) < 2 else "S" if x > 11 else "N" if x % 3 else "K"
    for x in rng(-1, 3):                                            # eyes on each side
        for y in rng(-9, 9):
            for z in rng(-2, 2):
                if (x, y, z) in v and (x, y + (1 if y > 0 else -1), z) not in v and abs(y) > 4: v[(x, y, z)] = "L"
    for k in rng(7, 13):                                            # wing cases up and down
        for x in range(-6 - (k - 7) * 1, 0 - int((k - 7) * 1.1) + 1):
            for y in (-1, 0, 1): v[(x - 2, y, k)] = v[(x - 2, y, -k)] = "E" if x == 0 - int((k - 7) * 1.1) else "N"
    return v
def bomber_b():
    v = {}
    for x in rng(-9, 9):                                            # a rolled-up shell: plates turn round the middle
        for y in rng(-7, 7):
            for z in rng(-11, 11):
                d = math.hypot(x * 1.18, z); a = (math.degrees(math.atan2(z, x)) + 360) % 60
                r = (10.8 - a * .035) * (1 - (y / 8.6) ** 2) ** .5
                if d > r: continue
                if a > 52: 
                    if d > r - 1.5: continue
                    s = "S"
                elif abs(y) >= 6: s = "N"
                else: s = "T" if a < 9 else "U" if a < 34 else "V"
                if abs(y) >= 5 and d < 3.4: s = "L" if d < 2.4 else "K"
                v[(x, y, z)] = s
    for i in range(6):                                              # spines where the plates meet
        a = math.radians(60 * i + 4)
        for k in (10, 11, 12): v[(round(math.cos(a) * k / 1.18), 0, round(math.sin(a) * k))] = "E" if k == 12 else "N"
    return v

# ---- C: Fragments: loose pieces that hang round a bright core
def chaser_c():
    v = {}
    for x in rng(3, 12):                                            # floating tip
        r = (12.8 - x) * .5
        for y in rng(-5, 5):
            for z in rng(-5, 5):
                if max(abs(y), abs(z)) <= r and abs(y) + abs(z) <= r * 1.5: v[(x, y, z)] = "E" if x > 10 else "V" if z < 0 else "T" if z > r - 1.2 else "U"
    for x in rng(-3, 1):                                            # core
        for y in rng(-2, 2):
            for z in rng(-2, 2):
                if abs(x + 1) + abs(y) + abs(z) <= 4: v[(x, y, z)] = "L"
    for x in rng(-7, 0):                                            # four plates round the core
        for k in rng(5, 8):
            for w in rng(-3, 3):
                if k > 8 - max(0, x + 2) * 1.2 or abs(w) > 3 - (k - 5) * .5 or k < 5 + max(0, -5 - x): continue
                s = "N" if k == 5 else "E" if x == 0 or k == 8 and x > -4 else "U"
                for p in ((x, w, k), (x, w, -k), (x, k, w), (x, -k, w)): v[p] = "V" if s == "U" and p[2] < 0 else s
    for x in rng(-12, -6):
        r = 1.6 + (x + 12) * .22
        for y in rng(-3, 3):
            for z in rng(-3, 3):
                if abs(y) + abs(z) <= r: v[(x, y, z)] = "N" if x < -9 else "U"
    return v
def gunner_c():
    v = {}
    for x in rng(-13, 13):                                          # a broken ring
        for z in rng(-13, 13):
            d = math.hypot(x, z); a = (math.degrees(math.atan2(z, x)) + 360) % 360
            if 8.4 < d <= 13.2:
                q = min((abs((a - m + 180) % 360 - 180) for m in (0, 72, 288, 144, 216)))
                if q * math.pi / 180 * d < 1.7: continue
                for y in rng(-3, 3):
                    if abs(y) == 3 and (d > 12 or d < 9.4): continue
                    v[(x, y, z)] = "N" if d < 9.6 else "E" if d > 12.2 and x > 0 else "T" if z > 3 else "U" if z > -4 else "V"
    for x in rng(-5, 5):
        for y in rng(-5, 5):
            for z in rng(-5, 5):
                d = math.sqrt(x * x + y * y + z * z)
                if d <= 4.9: v[(x, y, z)] = "L" if abs(y) >= 3 and x > -1 and abs(z) <= 1 else "K" if x > 3 else "U" if z >= 0 else "V"
    for x in rng(7, 15):
        for y in rng(-2, 2):
            for z in rng(-2, 2):
                if abs(y) + abs(z) <= (2 if x < 12 else 3): v[(x, y, z)] = "S" if x > 12 else "N"
    return v
def bomber_c():
    v = {}
    for x in rng(-9, 9):                                            # eight corners blown apart, core between
        for y in rng(-9, 9):
            for z in rng(-11, 11):
                ax, ay, az = abs(x), abs(y), abs(z)
                if ax >= 2 and ay >= 2 and az >= 3 and ax + ay + az * .8 <= 22 and ax + ay + az >= 11:
                    v[(x, y, z)] = "N" if ax == 2 or ay == 2 or az == 3 else "E" if (ax == 9) + (ay == 9) + (az == 11) >= 2 else "S" if ax + ay + az * .8 > 20.6 else "T" if z > 0 and az > 8 else "U" if z > 0 else "V"
                elif math.sqrt(x * x + y * y + z * z) <= 4.3: v[(x, y, z)] = "L"
    return v
STYLES = [("a", (chaser_a, gunner_a, bomber_a)), ("b", (chaser_b, gunner_b, bomber_b)), ("c", (chaser_c, gunner_c, bomber_c))]
