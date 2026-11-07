"""Chapter 7's Yellow Castle (book XII: the Winkies' castle, a handsome yellow palace, not a black tower), after ART-286 and ART-288:
bright yellow dressed stone in courses, corbels and battlements, buttresses on the outside, four square towers under pyramid roofs
of yellow tiles, a round-arched gate in the east wall with two oak leaves strapped in iron.

On Ch7Builder3's graybox: the yard's middle is Unity (-205, 0, 0), the origin here; walls 1 m thick and 7 m high round a yard 30 x 28,
the towers 4 x 4 on the corners, the gate 4 m wide and 5 m high in the east wall. Authored in east, north, up (right-handed); the
kit's frame is that turned half round (kit x = -east, kit y = -north), so Unity gets (east, up, north), unturned.
  SM_CastleWalls  Walls (curtain walls, gate arch, buttresses), Towers, TowerRoofs, GateLeafN, GateLeafS (each with its origin on
                  its hinge; they open into the yard, the north one with a positive turn about Unity y, the south one negative), Banners.
  SM_CastleWalls_v2  The same castle 30 m longer to the west for the maze (N-195, Chapter 7's order of 2026-11-07): the yard's west
                  face at east -45 (Unity x -250) instead of -15, the north and south walls run on with the same buttresses and
                  slits, the towers on the four new corners; the east wall, the gate and the banners as they are. Same origin.
  SM_CastleYardWest  PavingWest: the yard's flags over the new half, east -45 to -15 (Unity x -250 to -220), like Paving.
Run: blender -b --factory-startup --python ch7_castle.py -- [--out <folder>] [--sheet <folder>] [--only A,B]
"""
import os
import random
import sys
from math import atan2, cos, pi, radians, sin, sqrt, tau

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch8"))
import ch7_shapes  # the kit's paths
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ch7_shapes import MB, frame, tube, circle
# The Kansas houses' joinery helpers serve here too.
from ch8_kansas import around, box, oquad, shingle_plane, side_frame

SLOTS = ["C7_Stone_A", "C7_Stone_B", "C7_Stone_C", "C7_Mortar", "C7_Shadow", "C7_Tile", "C7_TileGold", "C7_GateWood", "C7_GateIron", "C7_Banner",
         "C7_Flag_A", "C7_Flag_B", "C7_Flag_C", "C7_Dust", "C7_Bark", "C7_LogEnd"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
# The look-dev's colours (linear); Ch7PropArt.cs has the same, over the sandstone picture.
LOOK = {"C7_Stone_A": (0.78, 0.6, 0.26), "C7_Stone_B": (0.86, 0.69, 0.32), "C7_Stone_C": (0.7, 0.53, 0.22), "C7_Mortar": (0.55, 0.45, 0.28),
        "C7_Shadow": (0.05, 0.04, 0.03), "C7_Tile": (0.95, 0.72, 0.12), "C7_TileGold": (1.0, 0.76, 0.3), "C7_GateWood": (0.36, 0.22, 0.12),
        "C7_GateIron": (0.07, 0.07, 0.075), "C7_Banner": (0.95, 0.74, 0.12), "C7_Flag_A": (0.55, 0.45, 0.3), "C7_Flag_B": (0.47, 0.39, 0.27), "C7_Flag_C": (0.62, 0.5, 0.3), "C7_Dust": (0.5, 0.42, 0.28),
        "C7_Bark": (0.24, 0.17, 0.11), "C7_LogEnd": (0.66, 0.5, 0.32)}
TONES = ("C7_Stone_A", "C7_Stone_A", "C7_Stone_B", "C7_Stone_C")

HALF_E, HALF_N = 15.0, 14.0     # the yard's half sizes
THICK = 1.0
WALK = 6.6                      # the wall walk, behind the parapet
TOP = 7.0                       # the parapet's top: the graybox's wall
GATE_HALF, GATE_SPRING = 2.0, 3.0
TOWER_HALF = 2.0
WEST_V2 = -45.0                 # SM_CastleWalls_v2: the yard's west face (Unity x -250)


def to_kit(e, n, u):
    return (-e, -n, u)


# ---------------------------------------------------------------- dressed stone

def stone_face(mb, x0, x1, z0, z1, mat, proud=0.035, ch=0.028, zt1=None, zb1=None):
    """One block's face in a wall's frame (face at y = 0 looking -y): a flat face standing `proud`, chamfered all round down to the
    joint at y = 0. zt1: its top at x1 when the top is cut along a slope (z1 is then the top at x0); zb1 likewise its bottom at x1."""
    zt1 = z1 if zt1 is None else zt1
    zb1 = z0 if zb1 is None else zb1
    if x1 - x0 < 2.5 * ch or min(z1 - z0, zt1 - zb1) < 2.5 * ch:
        f = -proud * 0.5
        q = [(x0, f, z0), (x1, f, zb1), (x1, f, zt1), (x0, f, z1)]
        oquad(mb, q, mat, (0, -1, 0))
        # Its edges back to the joint, so it is a thin stone and not a card standing off the wall.
        for k, n in zip(range(4), ((0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0))):
            a, b = q[k], q[(k + 1) % 4]
            oquad(mb, [a, b, (b[0], 0.0, b[2]), (a[0], 0.0, a[2])], mat, n)
        return
    i = [(x0 + ch, -proud, z0 + ch), (x1 - ch, -proud, zb1 + ch), (x1 - ch, -proud, zt1 - ch), (x0 + ch, -proud, z1 - ch)]
    o = [(x0, 0.0, z0), (x1, 0.0, zb1), (x1, 0.0, zt1), (x0, 0.0, z1)]
    oquad(mb, i, mat, (0, -1, 0))
    for k, n in zip(range(4), ((0, -1, -1), (1, -1, 0), (0, -1, 1), (-1, -1, 0))):
        oquad(mb, [o[k], o[(k + 1) % 4], i[(k + 1) % 4], i[k]], mat, n)


def pieces(x0, x1, z0, z1, holes):
    """The rectangle less the holes, as rectangles."""
    out = [(x0, x1, z0, z1)]
    for hx0, hx1, hz0, hz1 in holes:
        new = []
        for a, b, c, d in out:
            if hx1 <= a or hx0 >= b or hz1 <= c or hz0 >= d:
                new.append((a, b, c, d))
                continue
            if hx0 > a:
                new.append((a, hx0, c, d))
            if hx1 < b:
                new.append((hx1, b, c, d))
            if hz0 > c:
                new.append((max(a, hx0), min(b, hx1), c, hz0))
            if hz1 < d:
                new.append((max(a, hx0), min(b, hx1), hz1, d))
        out = new
    return [p for p in out if p[1] - p[0] > 1e-4 and p[3] - p[2] > 1e-4]


def ashlar(mb, rng, length, z0, z1, holes=(), skip=None, course=(0.34, 0.46), block=(0.55, 1.25), proud=0.035, top=None, mortar=True, open_too=(),
           tones=TONES, mortar_mat="C7_Mortar"):
    """Courses of dressed blocks over a wall's frame (x 0..length, face at y = 0 looking -y), a little proud, chamfered, in three tones
    of stone at random; the mortar behind them. holes (x0, x1, z0, z1) are left open; skip(x0, x1, z0, z1) leaves out a block (an
    arch's ring takes its place); top(x), if given, cuts the courses along a slope; open_too: more holes in the mortar only (an arch's
    square, its spandrels being made apart); tones and mortar_mat: the slots (Chapter 8's red castle has its own)."""
    if mortar:
        for a, b, c, d in pieces(0.0, length, z0, z1, list(holes) + list(open_too)):
            if top:
                oquad(mb, [(a, 0.002, c), (b, 0.002, c), (b, 0.002, min(d, top(b))), (a, 0.002, min(d, top(a)))], mortar_mat, (0, -1, 0))
            else:
                oquad(mb, [(a, 0.002, c), (b, 0.002, c), (b, 0.002, d), (a, 0.002, d)], mortar_mat, (0, -1, 0))
    z, k = z0, 0
    g = 0.004
    while z < z1 - 0.02:
        h = rng.uniform(*course)
        if z1 - (z + h) < 0.2:
            h = z1 - z
        zt = z + h
        x = -rng.uniform(0.2, 0.6) if k % 2 else -rng.uniform(0.0, 0.25)
        while x < length - 0.01:
            w = rng.uniform(*block)
            a, b = max(x, 0.0), min(x + w, length)
            if length - b < 0.25:
                b = length
            x = b
            if b - a < 0.05:
                continue
            for pa, pb, pc, pd in pieces(a, b, z, zt, holes):
                if skip and skip(pa, pb, pc, pd):
                    continue
                if top:
                    # Where the slope comes down below the course, the block is cut back to where it still stands a few cm
                    # tall; a block whose top end were under its bottom would turn into a bow tie through the roof.
                    lo = pc + 0.06
                    t0, t1 = top(pa), top(pb)
                    if max(t0, t1) <= lo:
                        continue
                    if t0 < lo:
                        pa += (pb - pa) * (lo - t0) / (t1 - t0)
                    elif t1 < lo:
                        pb -= (pb - pa) * (lo - t1) / (t0 - t1)
                    if pb - pa < 0.05:
                        continue
                    t0, t1 = top(pa), top(pb)
                    stone_face(mb, pa + g, pb - g, pc + g, min(pd, t0) - g, rng.choice(tones), proud, zt1=min(pd, t1) - g)
                else:
                    stone_face(mb, pa + g, pb - g, pc + g, pd - g, rng.choice(tones), proud + rng.uniform(-0.006, 0.006) * proud / 0.035)
        z, k = zt, k + 1


def block(mb, rng, x0, x1, y0, y1, z0, z1, mat=None, bevel=0.02):
    box(mb, x0, x1, y0, y1, z0, z1, mat or rng.choice(TONES), bevel)


def corbels(mb, rng, length, z, out, every=0.9):
    """A row of stepped corbels along a wall's frame under a projecting parapet: each two courses, the upper one further out."""
    n = max(1, round(length / every))
    for i in range(n):
        c = (i + 0.5) * length / n
        block(mb, rng, c - 0.17, c + 0.17, -out * 0.55, 0.0, z, z + 0.16)
        block(mb, rng, c - 0.17, c + 0.17, -out, 0.0, z + 0.16, z + 0.32)


def battlements(mb, rng, length, z, out, thick, high=0.7, merlon=0.9, crenel=0.55, x0=0.0):
    """Merlons along a parapet's top in a wall's frame: the parapet's outer face is at y = -out, its back at y = thick - out. x0: where
    they start, when the corner before it belongs to the side before (a tower's), whose last merlon and coping fill it."""
    n = max(1, round((length - x0 + crenel) / (merlon + crenel)))
    step = (length - x0 + crenel) / n
    for i in range(n):
        a = x0 + i * step
        b = min(length, a + step - crenel)
        mid = z + high * rng.uniform(0.48, 0.55)
        block(mb, rng, a, b, -out, thick - out, z, mid)
        block(mb, rng, a, b, -out, thick - out, mid, z + high)
        # The coping on each merlon, a little proud and weathered back; up to the corner's coping, not over it.
        c0 = thick - out + 0.053 if (i == 0 and x0 > 0.0) else a - 0.04
        box(mb, c0, b + 0.04, -out - 0.05, thick - out + 0.05, z + high, z + high + 0.08, rng.choice(TONES), 0.02)


def slit(mb, rng, cx, z0, w=0.18, h=1.15, depth=0.6):
    """An arrow slit in a wall's frame: the hole (left in the ashlar by the caller), its splayed sides and sill, the dark beyond, and an
    arched head stone over it."""
    x0, x1, z1 = cx - w / 2, cx + w / 2, z0 + h
    oquad(mb, [(x0 - 0.06, depth, z0), (x1 + 0.06, depth, z0), (x1 + 0.06, depth, z1), (x0 - 0.06, depth, z1)], "C7_Shadow", (0, -1, 0))
    for side, x in ((1, x0), (-1, x1)):
        oquad(mb, [(x, 0.0, z0), (x, 0.0, z1), (x + side * 0.06, depth, z1), (x + side * 0.06, depth, z0)], "C7_Stone_C", (side, 0, 0))
    oquad(mb, [(x0, 0.0, z0), (x1, 0.0, z0), (x1 + 0.06, depth, z0 + 0.12), (x0 - 0.06, depth, z0 + 0.12)], "C7_Stone_C", (0, -1, 1))
    oquad(mb, [(x0, 0.0, z1), (x1, 0.0, z1), (x1 + 0.06, depth, z1), (x0 - 0.06, depth, z1)], "C7_Stone_C", (0, 0, -1))
    stone_face(mb, cx - 0.32, cx + 0.32, z1, z1 + 0.34, rng.choice(TONES), 0.045)
    stone_face(mb, cx - 0.3, cx + 0.3, z0 - 0.2, z0, rng.choice(TONES), 0.045)
    # The head's round top, cut into the stone in shade.
    pts = [(cx + w / 2 * cos(pi * i / 8), -0.046, z1 + w / 2 * sin(pi * i / 8)) for i in range(9)]
    for i in range(8):
        oquad(mb, [(cx, -0.046, z1), pts[i], pts[i + 1]], "C7_Shadow", (0, -1, 0))


# ---------------------------------------------------------------- the curtain walls

def curtain(mb, rng, start, end, outer=True, gate=None, slits=(), buttresses=()):
    """One face of a curtain wall from start to end (east, north), walked with its face on the right. Outer faces carry the corbels,
    the parapet and its battlements; inner faces go up to the wall walk. gate: the arch's middle along the face."""
    fr, length = side_frame(start, end)
    mb.push(fr)
    holes, skip, arch = [], None, []
    if gate is not None:
        r_out = GATE_HALF + 0.62
        holes.append((gate - GATE_HALF, gate + GATE_HALF, 0.0, GATE_SPRING))
        arch.append((gate - r_out - 0.12, gate + r_out + 0.12, GATE_SPRING, GATE_SPRING + r_out + 0.12))

        def skip(a, b, c, d):
            if d <= GATE_SPRING - 0.01 or b < gate - r_out - 0.05 or a > gate + r_out + 0.05:
                return False
            nx = min(max(gate, a), b)
            nz = min(max(GATE_SPRING, c), d)
            return (nx - gate) ** 2 + (nz - GATE_SPRING) ** 2 < (r_out + 0.03) ** 2
    for cx in slits:
        holes.append((cx - 0.09, cx + 0.09, 3.3, 4.45))
    plinth = 0.9 if outer else 0.0
    if outer:
        # The battered plinth: two big courses stepped out, the upper weathered back to the wall.
        for a, b, c, d in pieces(0.0, length, 0.0, plinth, [h for h in holes if h[2] < plinth]):
            x = a
            while x < b - 0.02:
                w = min(b - x, rng.uniform(0.8, 1.5))
                block(mb, rng, x + 0.006, x + w - 0.006, -0.24, 0.0, -0.05, 0.48, bevel=0.03)
                block(mb, rng, x + 0.006, x + w - 0.006, -0.14, 0.0, 0.48, 0.8, bevel=0.03)
                # The weathering: a wedge from where the block's chamfer ends back into the wall's joint, closed at its ends.
                x0w, x1w, tone = x + 0.006, x + w - 0.006, rng.choice(TONES)
                oquad(mb, [(x0w, -0.11, 0.8), (x1w, -0.11, 0.8), (x1w, 0.0, plinth), (x0w, 0.0, plinth)], tone, (0, -1, 1))
                for xe, sx in ((x0w, -1), (x1w, 1)):
                    oquad(mb, [(xe, -0.11, 0.8), (xe, 0.0, 0.8), (xe, 0.0, plinth)], tone, (sx, 0, 0))
                x += w
        body = WALK - 0.6
        ashlar(mb, rng, length, plinth, body, holes, skip, open_too=arch)
        corbels(mb, rng, length, body, 0.28)
        # The parapet, on the corbels: its face 0.28 out, then the battlements.
        mb.push(lambda x, y, z: (x, y - 0.28, z))
        ashlar(mb, rng, length, body + 0.32, TOP, course=(0.34, 0.4))
        mb.pop()
        oquad(mb, [(0.0, -0.28, body + 0.32), (length, -0.28, body + 0.32), (length, 0.0, body + 0.32), (0.0, 0.0, body + 0.32)], "C7_Stone_C", (0, 0, -1))
        battlements(mb, rng, length, TOP, 0.28, 0.6)
        for cx in slits:
            slit(mb, rng, cx, 3.3)
    else:
        ashlar(mb, rng, length, 0.0, WALK, holes, skip, open_too=arch)
        # The parapet's back over the walk, and the walk's paving across the wall's top.
        mb.push(lambda x, y, z: (x, y + THICK - 0.32, z))
        ashlar(mb, rng, length, WALK, TOP, course=(0.18, 0.22))
        mb.pop()
        x = 0.0
        while x < length - 0.01:
            w = min(length - x, rng.uniform(0.6, 1.1))
            box(mb, x + 0.005, x + w - 0.005, 0.0, THICK - 0.32, WALK - 0.08, WALK, rng.choice(TONES), 0.012)
            x += w
    for bx in buttresses:
        buttress(mb, rng, bx)
    mb.pop()
    return length


def buttress(mb, rng, cx, w=1.0, base=1.3, tip=0.4, high=4.8):
    """A sloped buttress against a wall's outer face (its frame), in courses that step back as it rises, a sloped cap on top."""
    zs = 0.0
    k = 0
    while zs < high - 0.02:
        h = rng.uniform(0.38, 0.46)
        if high - (zs + h) < 0.2:
            h = high - zs
        d0 = base - (base - tip) * zs / high
        d1 = base - (base - tip) * (zs + h) / high
        mat = rng.choice(TONES)
        # Each course a block whose face leans back with the batter.
        x0, x1 = cx - w / 2, cx + w / 2
        oquad(mb, [(x0 + 0.02, -d0, zs), (x1 - 0.02, -d0, zs), (x1 - 0.02, -d1, zs + h - 0.006), (x0 + 0.02, -d1, zs + h - 0.006)], mat, (0, -1, 0.2))
        for side, x in ((-1, x0), (1, x1)):
            oquad(mb, [(x, -d0 + 0.02, zs), (x, 0.0, zs), (x, 0.0, zs + h - 0.006), (x, -d1 + 0.02, zs + h - 0.006)], mat, (side, 0, 0))
            oquad(mb, [(x, -d0 + 0.02, zs), (x - side * 0.02, -d0, zs), (x - side * 0.02, -d1, zs + h - 0.006), (x, -d1 + 0.02, zs + h - 0.006)], mat, (side, -1, 0))
        oquad(mb, [(x0, -d1 + 0.02, zs + h - 0.006), (x1, -d1 + 0.02, zs + h - 0.006), (x1, 0.0, zs + h - 0.006), (x0, 0.0, zs + h - 0.006)], "C7_Mortar", (0, 0, 1))
        zs += h
        k += 1
    # The cap: a stone sloping back into the wall.
    oquad(mb, [(cx - w / 2 - 0.05, -tip - 0.06, high), (cx + w / 2 + 0.05, -tip - 0.06, high), (cx + w / 2 + 0.05, 0.0, high + 0.55), (cx - w / 2 - 0.05, 0.0, high + 0.55)], rng.choice(TONES), (0, -1, 1))
    for side, x in ((-1, cx - w / 2 - 0.05), (1, cx + w / 2 + 0.05)):
        oquad(mb, [(x, -tip - 0.06, high - 0.12), (x, -tip - 0.06, high), (x, 0.0, high + 0.55), (x, 0.0, high - 0.12)], rng.choice(TONES), (side, 0, 0))
    oquad(mb, [(cx - w / 2 - 0.05, -tip - 0.06, high - 0.12), (cx + w / 2 + 0.05, -tip - 0.06, high - 0.12), (cx + w / 2 + 0.05, -tip - 0.06, high), (cx - w / 2 - 0.05, -tip - 0.06, high)], rng.choice(TONES), (0, -1, 0))


def gate_arch(mb, rng):
    """The gate through the east wall: its arch of wedge stones on both faces with a keystone, the round vault under it through the
    wall's thickness, the jambs below the spring, and the threshold."""
    r_in, r_out = GATE_HALF, GATE_HALF + 0.62
    for x_face, out in ((HALF_E + THICK, 1), (HALF_E, -1)):
        # In the east face's frame (outer, looking +east) or the inner one (looking west): the arch's middle at north = 0.
        if out > 0:
            fr = frame((x_face, -HALF_N, 0.0), (0.0, 0.0, 1.0), (0.0, 1.0, 0.0))
            cx = HALF_N
        else:
            fr = frame((x_face, HALF_N, 0.0), (0.0, 0.0, 1.0), (0.0, -1.0, 0.0))
            cx = HALF_N
        mb.push(fr)
        n = 15
        for i in range(n):
            a0, a1 = pi * i / n, pi * (i + 1) / n
            key = i == n // 2
            ro = r_out + (0.14 if key else 0.0)
            pr = 0.07 if key else 0.05
            mat = rng.choice(TONES)
            p = lambda a, r, y: (cx + r * cos(a), y, GATE_SPRING + r * sin(a))
            g = 0.006
            a0g, a1g = a0 + g / r_in, a1 - g / r_in
            face = [p(a0g, r_in + 0.02, -pr), p(a1g, r_in + 0.02, -pr), p(a1g, ro - 0.02, -pr), p(a0g, ro - 0.02, -pr)]
            oquad(mb, face, mat, (0, -1, 0))
            back = [p(a0g, r_in, 0.0), p(a1g, r_in, 0.0), p(a1g, ro, 0.0), p(a0g, ro, 0.0)]
            for k, nn in zip(range(4), ("in", "side1", "out", "side0")):
                q = [back[k], back[(k + 1) % 4], face[(k + 1) % 4], face[k]]
                c = Vector((cx, 0.0, GATE_SPRING))
                mid = (Vector(q[0]) + Vector(q[1])) / 2
                hint = (mid - c) * (1 if nn == "out" else -1 if nn == "in" else 0)
                if nn == "side0":
                    hint = Vector((sin(a0), 0.0, -cos(a0)))
                if nn == "side1":
                    hint = Vector((-sin(a1), 0.0, cos(a1)))
                hint.y = -0.3
                oquad(mb, q, mat, hint)
        # The spandrels behind the ring, in mortar, out to the ashlar.
        span = r_out + 0.12
        for side in (-1, 1):
            corner = (cx + side * span, 0.003, GATE_SPRING + span)
            arc = [(cx + r_out * cos(a), 0.003, GATE_SPRING + r_out * sin(a)) for a in [pi / 2 + side * (-pi / 2) * (1 - i / 10) for i in range(11)]]
            fan = [(cx + side * span, 0.003, GATE_SPRING)] + arc + [(cx, 0.003, GATE_SPRING + span)]
            for i in range(len(fan) - 1):
                oquad(mb, [corner, fan[i], fan[i + 1]], "C7_Mortar", (0, -1, 0))
        mb.pop()
    # The vault and the jambs through the wall: stones in rings, a little rough.
    n = 15
    for i in range(n):
        a0, a1 = pi * i / n, pi * (i + 1) / n
        for j, (y0, y1) in enumerate(((HALF_E, HALF_E + 0.5), (HALF_E + 0.5, HALF_E + THICK))):
            q = [(y0, r_in * cos(a0), GATE_SPRING + r_in * sin(a0)), (y1, r_in * cos(a0), GATE_SPRING + r_in * sin(a0)),
                 (y1, r_in * cos(a1), GATE_SPRING + r_in * sin(a1)), (y0, r_in * cos(a1), GATE_SPRING + r_in * sin(a1))]
            mid = (a0 + a1) / 2
            oquad(mb, q, rng.choice(TONES), (0, -cos(mid), -sin(mid)))
    for side in (-1, 1):
        z = 0.0
        while z < GATE_SPRING - 0.01:
            h = min(GATE_SPRING - z, rng.uniform(0.38, 0.5))
            for y0, y1 in ((HALF_E, HALF_E + 0.5), (HALF_E + 0.5, HALF_E + THICK)):
                oquad(mb, [(y0, side * r_in, z + 0.004), (y1, side * r_in, z + 0.004), (y1, side * r_in, z + h - 0.004), (y0, side * r_in, z + h - 0.004)], rng.choice(TONES), (0, -side, 0))
            oquad(mb, [(HALF_E, side * r_in, z), (HALF_E + THICK, side * r_in, z), (HALF_E + THICK, side * (r_in + 0.002), z + 0.004), (HALF_E, side * (r_in + 0.002), z + 0.004)], "C7_Mortar", (0, -side, 0))
            z += h
    # The threshold: two worn slabs.
    box(mb, HALF_E - 0.05, HALF_E + THICK + 0.1, -r_in, 0.0, -0.05, 0.06, rng.choice(TONES), 0.03)
    box(mb, HALF_E - 0.05, HALF_E + THICK + 0.1, 0.0, r_in, -0.05, 0.06, rng.choice(TONES), 0.03)


def long_wall(length):
    """Buttresses and slits along a north or south wall: the original castle's, or for a longer one evenly spaced the same way
    (a buttress about every 6.3 m from 5.5 m in, a slit in every other bay)."""
    if abs(length - 29.0) < 0.01:
        return (9.0, 22.0), (5.5, 12.0, 19.0, 25.5)
    n = int(round((length - 9.0) / 6.3)) + 1
    bs = [5.5 + i * (length - 9.0) / (n - 1) for i in range(n)]
    sl = [(bs[i] + bs[i + 1]) / 2 for i in range(0, n - 1, 2)]
    return tuple(sl), tuple(bs)


def walls_parts(west=None):
    rng = random.Random(286)
    walls = MB("Walls")
    walls.push(to_kit)
    he, hn, t = HALF_E, HALF_N, THICK
    hw = -(west if west is not None else -HALF_E)       # the west face's distance from the middle (15, or 45 for v2)
    th = TOWER_HALF
    # Outer faces, between the towers: north, west, south, east (with the gate); each walked with the outside on the right.
    sl, bs = long_wall((he + t - (th - 0.5)) - (-hw - t + (th - 0.5)))
    ln = curtain(walls, rng, (he + t - (th - 0.5), hn + t), (-hw - t + (th - 0.5), hn + t), slits=sl, buttresses=bs)
    curtain(walls, rng, (-hw - t, hn + t - (th - 0.5)), (-hw - t, -hn - t + (th - 0.5)), slits=(7.0, 18.0), buttresses=(3.5, 12.5, 21.5))
    curtain(walls, rng, (-hw - t + (th - 0.5), -hn - t), (he + t - (th - 0.5), -hn - t), slits=sl, buttresses=bs)
    east = (2 * (hn + t) - 2 * (th - 0.5))
    curtain(walls, rng, (he + t, -hn - t + (th - 0.5)), (he + t, hn + t - (th - 0.5)), gate=east / 2, slits=(4.0, east - 4.0), buttresses=(7.2, 9.6, east - 9.6, east - 7.2))
    # Inner faces, round the yard, the other way.
    curtain(walls, rng, (-hw + (th - 1.0), hn), (he - (th - 1.0), hn), outer=False)
    curtain(walls, rng, (he, hn - (th - 1.0)), (he, -hn + (th - 1.0)), outer=False, gate=hn - (th - 1.0))
    curtain(walls, rng, (he - (th - 1.0), -hn), (-hw + (th - 1.0), -hn), outer=False)
    curtain(walls, rng, (-hw, -hn + (th - 1.0)), (-hw, hn - (th - 1.0)), outer=False)
    gate_arch(walls, rng)
    walls.pop()
    return walls


# ---------------------------------------------------------------- the towers

T_BODY, T_TOP = 9.0, 10.1


def tower(mb, rng, ce, cn):
    th = TOWER_HALF
    for start, end in around(th, th):
        fr, length = side_frame((ce + start[0], cn + start[1]), (ce + end[0], cn + end[1]))
        mb.push(fr)
        # Its talus: a sloped plinth of big stones.
        mb.push(frame((0.0, -0.38, 0.0), (0.0, 0.38, 1.4), (1.0, 0.0, 0.0)))
        ashlar(mb, rng, length, 0.0, sqrt(1.4 ** 2 + 0.38 ** 2), course=(0.45, 0.55), block=(0.8, 1.4), mortar=True)
        mb.pop()
        ashlar(mb, rng, length, 1.4, T_BODY, holes=[(length / 2 - 0.09, length / 2 + 0.09, 4.0, 5.15), (length / 2 - 0.09, length / 2 + 0.09, 6.6, 7.75)])
        slit(mb, rng, length / 2, 4.0)
        slit(mb, rng, length / 2, 6.6)
        corbels(mb, rng, length, T_BODY, 0.3, every=0.75)
        mb.pop()
    # The talus's corners: two stones each, filling between the slopes of the faces either side.
    for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
        c = Vector((ce + sx * th, cn + sy * th, 1.4))
        a = Vector((ce + sx * (th + 0.38), cn + sy * th, 0.0))
        d = Vector((ce + sx * (th + 0.38), cn + sy * (th + 0.38), 0.0))
        b = Vector((ce + sx * th, cn + sy * (th + 0.38), 0.0))
        for q in ((a, d, c), (d, b, c)):
            oquad(mb, q, rng.choice(TONES), ((q[0] + q[1]) / 2 - Vector((ce, cn, 0.4))))
    # The parapet round the top, out on its corbels, as one band; then the battlements.
    for start, end in around(th + 0.3, th + 0.3):
        fr, length = side_frame((ce + start[0], cn + start[1]), (ce + end[0], cn + end[1]))
        mb.push(fr)
        ashlar(mb, rng, length, T_BODY + 0.32, T_TOP, course=(0.36, 0.42))
        oquad(mb, [(0.0, 0.0, T_BODY + 0.32), (length, 0.0, T_BODY + 0.32), (length - 0.3, 0.3, T_BODY + 0.32), (0.3, 0.3, T_BODY + 0.32)], "C7_Stone_C", (0, 0, -1))
        battlements(mb, rng, length, T_TOP, 0.0, 0.45, high=0.75, merlon=0.85, crenel=0.5, x0=0.45)
        mb.pop()
    # Inside the battlements, the roof's floor, dark under the roof.
    w = th + 0.3 - 0.45
    oquad(mb, [(ce - w, cn - w, T_TOP), (ce + w, cn - w, T_TOP), (ce + w, cn + w, T_TOP), (ce - w, cn + w, T_TOP)], "C7_Shadow", (0, 0, 1))


def tower_roof(mb, rng, ce, cn):
    """A pyramid of yellow glazed tiles on the merlons' tops, a little over them, a gold ball and spike on its point, gold knobs on its
    corners (ART-288)."""
    base = T_TOP + 0.83
    r = TOWER_HALF + 0.3 + 0.28
    apex = (ce, cn, base + 3.6)
    corners = [(ce + r, cn + r), (ce - r, cn + r), (ce - r, cn - r), (ce + r, cn - r)]
    for i in range(4):
        a = Vector((*corners[i], base))
        b = Vector((*corners[(i + 1) % 4], base))
        c = Vector(apex)
        mid = (a + b) / 2

        L, H = (b - a).length, (c - mid).length
        shingle_plane(mb, rng, a, b, a + (c - mid), "C7_Tile", exposure=0.16, under="C7_Mortar", span=lambda v, L=L, H=H: (0.5 * L * v / H, L - 0.5 * L * v / H))
        # The hip, a rounded ridge of tiles from the corner up.
        tube(mb, [tuple(a + Vector((0, 0, 0.06))), tuple(c + Vector((0, 0, 0.06)))], circle(0.085, 8), "C7_Tile")
        # Eaves board.
        oquad(mb, [tuple(a + Vector((0, 0, -0.12))), tuple(b + Vector((0, 0, -0.12))), tuple(b), tuple(a)], "C7_Tile", (mid - Vector((ce, cn, base))).normalized())
    for x, y in corners + [(ce, cn)]:
        z = base + (3.6 if (x, y) == (ce, cn) else 0.0)
        s = 1.0 if (x, y) == (ce, cn) else 0.55
        mb.push(frame((x, y, z), (0.0, 0.0, 1.0)))
        ec_kit.lathe(mb, ec_kit.P("C7_TileGold").to(0.0, 0.0).to(0.07 * s, 0.0).to(0.05 * s, 0.1 * s).to(0.13 * s, 0.24 * s).to(0.1 * s, 0.36 * s)
                     .to(0.03 * s, 0.42 * s).to(0.025 * s, 0.85 * s if s == 1.0 else 0.5 * s).to(0.0, 1.0 * s if s == 1.0 else 0.55 * s), 12)
        mb.pop()


def towers_parts(west=None):
    rng = random.Random(287)
    towers, roofs = MB("Towers"), MB("TowerRoofs")
    towers.push(to_kit)
    roofs.push(to_kit)
    for ce in (HALF_E + 0.5, (west if west is not None else -HALF_E) - 0.5):
        for cn in (HALF_N + 0.5, -HALF_N - 0.5):
            tower(towers, rng, ce, cn)
            tower_roof(roofs, rng, ce, cn)
    towers.pop()
    roofs.pop()
    return towers, roofs


# ---------------------------------------------------------------- the gate's leaves and the banners

def gate_leaf(rng, name, side):
    """One oak leaf of the gate, its top following the arch; vertical planks, three iron straps with their nails, a ring, braces
    behind. Its origin on its hinge, in the arch's jamb; side +1 north, -1 south. Closed, it fills its half of the arch."""
    mb = MB(name)
    hinge = (HALF_E + 0.42, side * (GATE_HALF - 0.04), 0.06)
    mb.push(to_kit)
    mb.push(frame(hinge, (0.0, 0.0, 1.0), (0.0, -side, 0.0)))
    W, T = GATE_HALF - 0.05, 0.11

    def top(x):
        # x along the leaf from its hinge to the meeting stile: 3 cm under the arch's soffit there (the arch's centre is the
        # gate's middle at the springing, its radius the gate's half width).
        d = GATE_HALF - 0.04 - x
        return GATE_SPRING - 0.03 + sqrt(max(0.0, GATE_HALF * GATE_HALF - d * d))
    n = 9
    for i in range(n):
        x0, x1 = W * i / n + 0.004, W * (i + 1) / n - 0.004
        # Each plank's top in four pieces along the curve, so none sags away from the arch.
        xs = [x0 + (x1 - x0) * j / 4 for j in range(5)]
        zs = [top(x) for x in xs]
        for y, s in ((-T / 2, -1), (T / 2, 1)):
            oquad(mb, [(x0, y, 0.0), (x1, y, 0.0)] + [(x, y, z) for x, z in zip(reversed(xs), reversed(zs))], "C7_GateWood", (0, s, 0))
        for j in range(4):
            oquad(mb, [(xs[j], -T / 2, zs[j]), (xs[j + 1], -T / 2, zs[j + 1]), (xs[j + 1], T / 2, zs[j + 1]), (xs[j], T / 2, zs[j])], "C7_GateWood", (0, 0, 1))
        oquad(mb, [(x0, -T / 2, 0.0), (x0, T / 2, 0.0), (x0, T / 2, zs[0]), (x0, -T / 2, zs[0])], "C7_GateWood", (-1, 0, 0))
        oquad(mb, [(x1, -T / 2, 0.0), (x1, T / 2, 0.0), (x1, T / 2, zs[-1]), (x1, -T / 2, zs[-1])], "C7_GateWood", (1, 0, 0))
    # The straps on the outside (east), with nail heads; the strap hinges' ends. The leaf's frame turns with its side, so the outside is
    # local +y for the north leaf and -y for the south one.
    so = side
    for z in (0.55, 1.75, 2.95):
        box(mb, 0.0, W - 0.08, so * T / 2, so * (T / 2 + 0.018), z, z + 0.11, "C7_GateIron", 0.004)
        for x in [0.12 + k * 0.23 for k in range(int((W - 0.25) / 0.23))]:
            mb.push(frame((x, so * (T / 2 + 0.018), z + 0.055), (0.0, so, 0.0)))
            ec_kit.lathe(mb, ec_kit.P("C7_GateIron").to(0.0, 0.0).to(0.022, 0.0).to(0.018, 0.012).to(0.0, 0.018), 6)
            mb.pop()
        box(mb, -0.05, 0.06, -T / 2 - 0.03, T / 2 + 0.03, z - 0.03, z + 0.14, "C7_GateIron", 0.01)
    # The ring.
    mb.push(frame((W - 0.32, so * (T / 2 + 0.03), 1.35), (0.0, so, 0.0)))
    ec_kit.lathe(mb, ec_kit.P("C7_GateIron").to(0.0, 0.0).to(0.07, 0.0).to(0.065, 0.02).to(0.0, 0.03), 12)
    mb.pop()
    from ch7_shapes import torus
    torus(mb, (W - 0.32, so * (T / 2 + 0.05), 1.22), (0.0, 1.0, 0.0), 0.13, 0.13, 0.016, "C7_GateIron", seg=16, sides=6)
    # Braces on the yard's side.
    for z0, z1 in ((0.3, 1.5), (1.6, 2.8)):
        # A millimetre off the planks, so its back and the ledges' backs, where its ends run under them, don't share a plane.
        tube(mb, [(0.15, -so * (T / 2 + 0.031), z0), (W - 0.2, -so * (T / 2 + 0.031), z1)], [(-0.07, -0.03), (0.07, -0.03), (0.07, 0.03), (-0.07, 0.03)], "C7_GateWood", hard=True, up=(0.0, 1.0, 0.0))
    # The ledges a little thicker than the braces, whose ends butt into them.
    for z in (0.2, 1.55, 2.85):
        box(mb, 0.05, W - 0.05, -so * T / 2, -so * (T / 2 + 0.075), z - 0.09, z + 0.09, "C7_GateWood", 0.01)
    mb.pop()
    mb.pop()
    return mb, (-hinge[0], -hinge[1], hinge[2])


def banners_parts():
    """Long yellow banners with swallowtails on iron rods: two on the towers either side of the gate, on their east faces (ART-286),
    two on the inner face of the east wall."""
    rng = random.Random(9)
    mb = MB("Banners")
    mb.push(to_kit)
    places = [(HALF_E + 0.5 + TOWER_HALF + 0.02, HALF_N + 0.5, 6.4, 1.0, 3.2), (HALF_E + 0.5 + TOWER_HALF + 0.02, -HALF_N - 0.5, 6.4, 1.0, 3.2)]
    for e, n, z, w, h in places:
        mb.push(frame((e, n, z), (0.0, 0.0, 1.0), (0.0, 1.0, 0.0)))
        tube(mb, [(-w / 2 - 0.12, -0.18, 0.0), (w / 2 + 0.12, -0.18, 0.0)], circle(0.02, 6), "C7_GateIron")
        for x in (-w / 2 - 0.12, w / 2 + 0.12):
            tube(mb, [(x, -0.18, 0.0), (x, 0.0, 0.0)], circle(0.015, 6), "C7_GateIron")
        # The cloth: gently waved, hanging from the rod, its foot cut in a swallowtail.
        cols, rows = 8, 14
        pts = {}
        for j in range(rows + 1):
            for i in range(cols + 1):
                u, v = i / cols, j / rows
                x = (u - 0.5) * w
                tail = 0.28 * (1.0 - abs(u - 0.5) * 2.0)
                zz = -v * (h - tail * (v > 0.85) * (v - 0.85) / 0.15)
                y = -0.17 + 0.03 * sin(u * tau * 1.5 + v * 2.0) + 0.015 * v
                pts[(i, j)] = (x, y, zz)
        for j in range(rows):
            for i in range(cols):
                q = [pts[(i, j)], pts[(i + 1, j)], pts[(i + 1, j + 1)], pts[(i, j + 1)]]
                oquad(mb, q, "C7_Banner", (0, -1, 0))
                oquad(mb, [(a, b + 0.004, c) for a, b, c in q], "C7_Banner", (0, 1, 0))
        mb.pop()
    mb.pop()
    return mb


def castle_parts(west=None):
    walls = walls_parts(west)
    towers, roofs = towers_parts(west)
    north, hn = gate_leaf(random.Random(1), "GateLeafN", 1)
    south, hs = gate_leaf(random.Random(2), "GateLeafS", -1)
    return [("Walls", walls, (0.0, 0.0, 0.0)), ("Towers", towers, (0.0, 0.0, 0.0)), ("TowerRoofs", roofs, (0.0, 0.0, 0.0)),
            ("GateLeafN", north, hn), ("GateLeafS", south, hs), ("Banners", banners_parts(), (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the yard

KITCHEN = (-7.2, 7.2, 4.8, 14.0)     # its footprint (east, north), where the yard is not paved
PILLARS = [(-8.0, -6.0), (-2.5, -1.5), (4.0, 1.0), (-5.0, -11.0), (12.0, -8.0)]
WOODPILE = (8.9, 8.6)


def flag(mb, x0, x1, y0, y1, z, h, mat, ch=0.025, tilt=(0.0, 0.0, 0.0, 0.0)):
    """A paving stone: its top `h` above z (each corner off by `tilt`, worn and settled), chamfered down to the joints."""
    i = [(x0 + ch, y0 + ch, z + h + tilt[0]), (x1 - ch, y0 + ch, z + h + tilt[1]), (x1 - ch, y1 - ch, z + h + tilt[2]), (x0 + ch, y1 - ch, z + h + tilt[3])]
    o = [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]
    oquad(mb, i, mat, (0, 0, 1))
    for k, n in zip(range(4), ((0, -1, 1), (1, 0, 1), (0, 1, 1), (-1, 0, 1))):
        oquad(mb, [o[k], o[(k + 1) % 4], i[(k + 1) % 4], i[k]], mat, n)


# N-237: the pit round the tall tree (Ch7Director.k_TreeAt, Unity (-217, 0, 10), so east -12, north 10 here) and the radius the
# flags are cut back to, 3 cm in under the kerb of 建模's SM_TreePit (its stones' outer faces at 1.50 to 1.54); the joints' dust
# stops at 1.40, under the stones too.
TREE_PIT = (-12.0, 10.0, 1.47, 1.40)


def flag_cut(mb, x0, x1, y0, y1, z, h, mat, ch, tilt, pit):
    """flag(), cut back to a circle round a pit: whole outside it, left out inside it, and where its circle crosses a stone the
    stone's top in a fine grid pulled out onto the circle and its chamfered sides kept where they lie outside."""
    ce, cn, R = pit[0], pit[1], pit[2]
    near = sqrt((min(max(ce, x0), x1) - ce) ** 2 + (min(max(cn, y0), y1) - cn) ** 2)
    far = max(sqrt((x - ce) ** 2 + (y - cn) ** 2) for x in (x0, x1) for y in (y0, y1))
    if near >= R:
        flag(mb, x0, x1, y0, y1, z, h, mat, ch, tilt)
        return
    if far <= R:
        return

    def out(x, y):
        d = sqrt((x - ce) ** 2 + (y - cn) ** 2)
        return (x, y) if d >= R else (ce + (x - ce) * R / max(d, 1e-6), cn + (y - cn) * R / max(d, 1e-6))

    def top(x, y):
        u, v = (x - x0 - ch) / (x1 - x0 - 2 * ch), (y - y0 - ch) / (y1 - y0 - 2 * ch)
        return z + h + tilt[0] * (1 - u) * (1 - v) + tilt[1] * u * (1 - v) + tilt[2] * u * v + tilt[3] * (1 - u) * v

    n = 16
    grid = []
    for b in range(n + 1):
        row = []
        for a in range(n + 1):
            x, y = x0 + ch + (x1 - x0 - 2 * ch) * a / n, y0 + ch + (y1 - y0 - 2 * ch) * b / n
            row.append((*out(x, y), top(x, y), sqrt((x - ce) ** 2 + (y - cn) ** 2) >= R))
        grid.append(row)
    for b in range(n):
        for a in range(n):
            q = [grid[b][a], grid[b][a + 1], grid[b + 1][a + 1], grid[b + 1][a]]
            if any(p[3] for p in q):
                oquad(mb, [p[:3] for p in q], mat, (0, 0, 1))
    i = [(x0 + ch, y0 + ch), (x1 - ch, y0 + ch), (x1 - ch, y1 - ch), (x0 + ch, y1 - ch)]
    o = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    for k, nrm in zip(range(4), ((0, -1, 1), (1, 0, 1), (0, 1, 1), (-1, 0, 1))):
        for s in range(n):
            t0, t1 = s / n, (s + 1) / n
            lerp = lambda p, q, t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)
            ob0, ob1 = lerp(o[k], o[(k + 1) % 4], t0), lerp(o[k], o[(k + 1) % 4], t1)
            if sqrt((ob0[0] - ce) ** 2 + (ob0[1] - cn) ** 2) < R or sqrt((ob1[0] - ce) ** 2 + (ob1[1] - cn) ** 2) < R:
                continue
            it0, it1 = lerp(i[k], i[(k + 1) % 4], t0), lerp(i[k], i[(k + 1) % 4], t1)
            oquad(mb, [(*ob0, z), (*ob1, z), (*out(*it1), top(*it1)), (*out(*it0), top(*it0))], mat, nrm)


def dust_round(mb, pit, half, z):
    """The joints' dust over the square round a pit, less the circle: quads from the square's edge in to the circle."""
    ce, cn, Rd = pit[0], pit[1], pit[3]
    k = 16
    edge = []
    for side in range(4):
        for j in range(k):
            t = -1.0 + 2.0 * j / k
            edge.append(((t, -1.0), (1.0, t), (-t, 1.0), (-1.0, -t))[side])
    for j in range(len(edge)):
        p0, p1 = edge[j], edge[(j + 1) % len(edge)]
        a0, a1 = atan2(p0[1], p0[0]), atan2(p1[1], p1[0])
        oquad(mb, [(ce + Rd * cos(a0), cn + Rd * sin(a0), z), (ce + half * p0[0], cn + half * p0[1], z), (ce + half * p1[0], cn + half * p1[1], z),
                   (ce + Rd * cos(a1), cn + Rd * sin(a1), z)], "C7_Dust", (0, 0, 1))


def paving(rng, e0=-HALF_E, e1=HALF_E, name="Paving", pits=()):
    """Flagstones over the yard in rows east to west, worn and a little uneven, the joints filled with dust (ART-288); none under
    the kitchen, which has its own floor, and cut back round any pit (N-237), the stones drawn from rng exactly as without it."""
    mb = MB(name)
    mb.push(to_kit)
    n0, n1 = -HALF_N, HALF_N
    # The dust in the joints, everywhere but under the kitchen (its own flags sit lower and it would come up through them) and in
    # the pits.
    sq = [(p[0] - p[2] - 0.1, p[0] + p[2] + 0.1, p[1] - p[2] - 0.1, p[1] + p[2] + 0.1) for p in pits]
    for a, b, c, d in pieces(e0, e1, n0, n1, [KITCHEN] + sq):
        oquad(mb, [(a, c, 0.02), (b, c, 0.02), (b, d, 0.02), (a, d, 0.02)], "C7_Dust", (0, 0, 1))
    for p in pits:
        dust_round(mb, p, p[2] + 0.1, 0.02)
    n = n0
    while n < n1 - 0.05:
        d = min(n1 - n, rng.uniform(0.45, 0.95))
        if n1 - (n + d) < 0.3:
            d = n1 - n
        e = e0 - rng.uniform(0.0, 0.5)
        while e < e1 - 0.02:
            w = rng.uniform(0.5, 1.3)
            a, b = max(e, e0), min(e + w, e1)
            e += w
            k0, k1, kn0, kn1 = KITCHEN
            for pa, pb, pc, pd in pieces(a, b, n, n + d, [(k0, k1, kn0, kn1)]):
                if pb - pa < 0.08 or pd - pc < 0.08:
                    continue
                g = rng.uniform(0.006, 0.016)
                z, h = rng.uniform(-0.01, 0.004), rng.uniform(0.04, 0.065)
                mat = rng.choice(("C7_Flag_A", "C7_Flag_A", "C7_Flag_B", "C7_Flag_C"))
                ch = rng.uniform(0.02, 0.04)
                tilt = tuple(rng.uniform(-0.008, 0.008) for _ in range(4))
                if pits:
                    near = [p for p in pits if sqrt((min(max(p[0], pa), pb) - p[0]) ** 2 + (min(max(p[1], pc), pd) - p[1]) ** 2) < p[2]]
                    if near:
                        flag_cut(mb, pa + g, pb - g, pc + g, pd - g, z, h, mat, ch, tilt, near[0])
                        continue
                flag(mb, pa + g, pb - g, pc + g, pd - g, z, h, mat, ch=ch, tilt=tilt)
        n += d
    mb.pop()
    return mb


def pillar(mb, rng, ce, cn, half=0.45, high=4.0):
    """One of the yard's stone posts (cover from her eye): a moulded base, dressed courses, a cap."""
    box(mb, ce - half - 0.12, ce + half + 0.12, cn - half - 0.12, cn + half + 0.12, 0.0, 0.32, rng.choice(TONES), 0.04)
    box(mb, ce - half - 0.06, ce + half + 0.06, cn - half - 0.06, cn + half + 0.06, 0.32, 0.45, rng.choice(TONES), 0.03)
    for start, end in around(half, half):
        fr, length = side_frame((ce + start[0], cn + start[1]), (ce + end[0], cn + end[1]))
        mb.push(fr)
        ashlar(mb, rng, length, 0.45, high - 0.3, course=(0.36, 0.48), block=(0.9, 0.9))
        mb.pop()
    box(mb, ce - half - 0.03, ce + half + 0.03, cn - half - 0.03, cn + half + 0.03, high - 0.3, high - 0.18, rng.choice(TONES), 0.02)
    box(mb, ce - half - 0.1, ce + half + 0.1, cn - half - 0.1, cn + half + 0.1, high - 0.18, high, rng.choice(TONES), 0.03)
    oquad(mb, [(ce - half, cn - half, high - 0.3), (ce + half, cn - half, high - 0.3), (ce + half, cn + half, high - 0.3), (ce - half, cn + half, high - 0.3)], "C7_Mortar", (0, 0, 1))


def woodpile(rng):
    """The wood for the kitchen fire, stacked against the kitchen's east wall: split logs, their ends pale, bark on their backs."""
    mb = MB("WoodPile")
    mb.push(to_kit)
    e, n = WOODPILE
    for layer in range(5):
        z = 0.06 + layer * 0.17
        count = 7 - (layer // 2)
        for i in range(count):
            nn = n - 1.1 + (i + 0.5) * 2.2 / count + rng.uniform(-0.03, 0.03) + (0.08 if layer % 2 else 0.0)
            r = rng.uniform(0.07, 0.095)
            length = rng.uniform(0.62, 0.78)
            sides = 7
            ring = [(r * cos(tau * k / sides) * rng.uniform(0.85, 1.1), r * sin(tau * k / sides) * rng.uniform(0.85, 1.1)) for k in range(sides)]
            p0 = (e - length / 2 + rng.uniform(-0.04, 0.04), nn, z + r)
            p1 = (e + length / 2 + rng.uniform(-0.04, 0.04), nn + rng.uniform(-0.03, 0.03), z + r + rng.uniform(-0.02, 0.02))
            tube(mb, [p0, p1], ring, "C7_Bark", cap_mat="C7_LogEnd")
    # Two posts and a plank roof keep it dry.
    def roof_at(x):
        return 1.3 + 0.23 * (x - (e - 0.62)) / 1.22
    for nn in (n - 1.25, n + 1.25):
        for x in (e - 0.55, e + 0.47):
            box(mb, x - 0.05, x + 0.05, nn - 0.05, nn + 0.05, 0.0, roof_at(x) + 0.01, "C7_GateWood", 0.01)
    for i in range(6):
        a, b = n - 1.35 + i * 2.7 / 6, n - 1.35 + (i + 1) * 2.7 / 6 - 0.01
        lo = [(e - 0.62, a, 1.3), (e - 0.62, b, 1.3), (e + 0.6, b, 1.53), (e + 0.6, a, 1.53)]
        hi = [(x, y, z + 0.03) for x, y, z in lo]
        oquad(mb, hi, "C7_GateWood", (-0.2, 0, 1))
        oquad(mb, lo, "C7_GateWood", (0.2, 0, -1))
        for k, nrm in zip(range(4), ((-1, 0, 0), (0, 1, 0), (1, 0, 0), (0, -1, 0))):
            oquad(mb, [lo[k], lo[(k + 1) % 4], hi[(k + 1) % 4], hi[k]], "C7_GateWood", nrm)
    mb.pop()
    return mb


def yard_parts():
    rng = random.Random(288)
    posts = MB("Pillars")
    posts.push(to_kit)
    for ce, cn in PILLARS:
        pillar(posts, rng, ce, cn)
    posts.pop()
    return [("Paving", paving(rng, pits=[TREE_PIT]), (0.0, 0.0, 0.0)), ("Pillars", posts, (0.0, 0.0, 0.0)), ("WoodPile", woodpile(rng), (0.0, 0.0, 0.0))]


def yard_west_parts():
    """The new half's flags (v2), the same stones laid the same way; the maze stands on them."""
    return [("PavingWest", paving(random.Random(289), WEST_V2, -HALF_E, "PavingWest"), (0.0, 0.0, 0.0))]


PARTS = {"SM_CastleWalls": (castle_parts, 2.0), "SM_CastleYard": (yard_parts, 1.0),
         "SM_CastleWalls_v2": (lambda: castle_parts(WEST_V2), 2.0), "SM_CastleYardWest": (yard_west_parts, 1.0)}


# ---------------------------------------------------------------- build, look, export

def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*LOOK.get(name, (0.5, 0.5, 0.5)), 1)
        b.inputs["Roughness"].default_value = 0.35 if name in ("C7_Tile", "C7_TileGold") else 0.85
        b.inputs["Metallic"].default_value = 0.8 if name == "C7_TileGold" else 0.0
        out.append(m)
    return out


def build(part):
    B.clean_scene()
    mats = materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        if tuple(at) != (0.0, 0.0, 0.0):
            for v in ob.data.vertices:
                v.co -= Vector(at)
            ob.location = at
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


def K(e, n, u):
    return to_kit(e, n, u)


VIEWS = {"SM_CastleWalls": [("east", K(48.0, -6.0, 2.0), K(10.0, 0.0, 5.5)), ("concept", K(60.0, 0.0, 6.0), K(0.0, 0.0, 4.5)), ("gate", K(24.0, -4.0, 1.7), K(15.5, 0.0, 3.2)),
                            ("tower", K(26.0, 22.0, 4.0), K(16.0, 15.0, 8.5)), ("above", K(-2.0, -46.0, 38.0), K(0.0, 0.0, 0.0)), ("yard", K(13.0, -1.0, 1.7), K(-6.0, 6.0, 3.0)),
                            ("top", K(18.5, 10.0, 12.5), K(15.5, 14.5, 11.0))],
         "SM_CastleYard": [("from_gate", K(14.0, -1.5, 1.7), K(-4.0, 2.0, 1.0)), ("above", K(0.0, -30.0, 26.0), K(0.0, 0.0, 0.0)), ("pile", K(12.5, 4.5, 1.6), K(8.9, 8.6, 0.6)),
                           ("pillar", K(-0.5, -4.5, 1.6), K(-2.5, -1.5, 2.0))],
         "SM_CastleWalls_v2": [("east", K(48.0, -6.0, 2.0), K(10.0, 0.0, 5.5)), ("above", K(-15.0, -75.0, 60.0), K(-15.0, 0.0, 0.0)), ("west", K(-90.0, 8.0, 6.0), K(-46.0, 0.0, 4.0)),
                               ("north", K(-15.0, 60.0, 8.0), K(-15.0, 15.0, 4.0)), ("inside_west", K(-5.0, -2.0, 1.7), K(-45.0, 4.0, 3.0)), ("nw_tower", K(-58.0, 26.0, 4.0), K(-45.5, 14.5, 8.5))],
         "SM_CastleYardWest": [("above", K(-30.0, -32.0, 26.0), K(-30.0, 0.0, 0.0)), ("seam", K(-12.0, -3.0, 1.6), K(-18.0, 1.0, 0.0))]}


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=300, location=(0.0, 0.0, 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.42, 0.36, 0.14, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.25, 0.45, 0.9), horizon=(0.75, 0.82, 0.9), strength=1.0)
    B.sun(azimuth_deg=300, elevation_deg=38, energy=3.6)
    for tag, eye, target in VIEWS[part]:
        B.camera(eye, target, 35.0)
        B.render(f"{folder}/{part}_{tag}.png", 960, 560, 24)


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    B.sky_world(strength=1.0)
    for ob in obs:
        bake_ao(ob, samples=24, distance=PARTS[part][1])
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    path = os.path.join(out, part + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", colors_type="SRGB", prioritize_active_color=True)
    print(part, round(os.path.getsize(path) / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    for part in PARTS:
        if only and part not in only:
            continue
        obs = build(part)
        if "--sheet" in args:
            shoot(obs, args[args.index("--sheet") + 1], part)
        if "--out" in args:
            export(obs, args[args.index("--out") + 1], part)
