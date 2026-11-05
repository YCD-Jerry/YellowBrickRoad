"""Chapter 8's Quadling castle (book XIX, XXIII; concept ART-293): Glinda's castle on the edge of the desert, everything red. Red
dressed stone in courses, cream stone for the trim (plinths, string courses, a blind arcade under the cornice, quoins, the portal),
two square towers before the front with arcaded tops under gold domes, banners. Inside, the hall: polished red marble, a cream dado
with red lozenges, pilasters, an arcaded frieze, a coffered ceiling, banners and torches, and at its north end the throne of rubies
("Glinda sat upon a throne of rubies") on a dais before a niche of quilted crimson. West of the hall, through a round arch, the
terrace over the desert: red marble slabs, a pierced balustrade on piers with gold finials, a retaining wall down to the sand.

On Ch8Builder's graybox (BuildCh8Quadling), all at Ch8Layout.Q(0, 0), turned 0: the hall's walls 0.6 thick round x -8..8, z 0..16,
8 high; the door south (x -2..2, 4 high), the arch west (z 4.4..8.4, 4.5 high); towers 3 x 3, 13 high, at (-9, -1) and (9, -1); the
terrace floor x -23..-7, z -4..18 with its rail 0.4 m in from its west, south and north edges; the desert 2.5 m below. Authored in
east, north, up (Unity x, z, y); the kit's frame is that turned half round (kit x = -east, kit y = -north), so Unity gets it unturned.
Floors are 2.5 cm over the ground, so that they never lie in its plane.
  SM_GlindaCastle   Castle (walls inside and out, towers, portal, arch, banners), DoorL, DoorR (origins on their hinges, inside the
                    wall; they open into the hall, DoorL with a negative turn about Unity y, DoorR positive)
  SM_GlindaHall     Hall (floor, carpet, dado, pilasters, frieze, cornice, ceiling, the niche's frame and its quilting, banners,
                    torch stands), Flames (the torches' fire, glowing)
  SM_GlindaThrone   Dais and Throne; origin on the hall's floor level under the throne, at Q(0, 14.6), where the graybox has it
  SM_GlindaTerrace  Terrace (floor, balustrade, piers and finials, retaining wall)
Run: blender -b --factory-startup --python ch8_glinda.py -- [--out <folder>] [--sheet <folder>] [--only A,B] [--maps <folder>]
"""
import math
import os
import random
import sys
from math import atan2, cos, pi, radians, sin, sqrt, tau

import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ec_kit import P, lathe, _strips, arch, wall_with_hole, sweep
from ch7_shapes import MB, frame, tube, circle, ball, brilliant, cabochon, bezel
from ch7_castle import stone_face, pieces, ashlar
from ch8_kansas import box, oquad, side_frame

SLOTS = ["G8_Stone_A", "G8_Stone_B", "G8_Stone_C", "G8_Mortar", "G8_Trim", "G8_Recess", "G8_Marble_A", "G8_Marble_B", "G8_Inlay", "G8_Ruby",
         "G8_Gold", "G8_Carpet", "G8_Banner", "G8_Velvet", "G8_Door", "G8_Roof", "G8_Coffer", "G8_Flame", "G8_Dark", "G8_Iron"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
# The look-dev's colours (linear); Ch8PropArt.cs has the same.
LOOK = {"G8_Stone_A": (0.48, 0.065, 0.045), "G8_Stone_B": (0.55, 0.085, 0.055), "G8_Stone_C": (0.42, 0.055, 0.04), "G8_Mortar": (0.42, 0.19, 0.13),
        "G8_Trim": (0.8, 0.66, 0.48), "G8_Recess": (0.22, 0.035, 0.028), "G8_Marble_A": (0.42, 0.06, 0.05), "G8_Marble_B": (0.36, 0.05, 0.042),
        "G8_Inlay": (0.78, 0.63, 0.45), "G8_Ruby": (0.32, 0.004, 0.02), "G8_Gold": (0.95, 0.66, 0.25), "G8_Carpet": (0.34, 0.018, 0.022),
        "G8_Banner": (0.42, 0.03, 0.03), "G8_Velvet": (0.26, 0.012, 0.018), "G8_Door": (0.36, 0.045, 0.032), "G8_Roof": (0.24, 0.06, 0.04),
        "G8_Coffer": (0.3, 0.05, 0.04), "G8_Flame": (1.0, 0.55, 0.15), "G8_Dark": (0.03, 0.01, 0.01), "G8_Iron": (0.06, 0.06, 0.06)}
TONES = ("G8_Stone_A", "G8_Stone_A", "G8_Stone_B", "G8_Stone_C")
TRIM, GOLD, RUBY = "G8_Trim", "G8_Gold", "G8_Ruby"

FL = 0.025                      # floors over the ground
# The hall: walls 0.6 thick on the lines x = +-8, z = 0 and 16.
HE0, HE1, HN0, HN1 = -8.3, 8.3, -0.3, 16.3          # outer faces
IE0, IE1, IN0, IN1 = -7.7, 7.7, 0.3, 15.7           # inner faces
DOOR_HALF, DOOR_H = 2.0, 4.0
ARCH_N0, ARCH_N1, ARCH_SPRING = 4.4, 8.4, 2.5        # the west arch, round, its top at 4.5
ARCH_C, ARCH_R = 6.4, 2.0
PLINTH, STRING0, STRING1, FRIEZE1, TOP, ROOF = 0.55, 6.3, 6.55, 7.75, 8.72, 8.55
# The towers: 3 x 3, 13 high, before the front corners.
TOWERS = [(-9.0, -1.0), (9.0, -1.0)]
T_HALF, T_TOP = 1.5, 13.0
T_PLINTH, T_STRING, T_BELL1 = PLINTH, 10.2, 12.25
# The terrace.
TE0, TE1, TN0, TN1 = -23.0, -7.0, -4.0, 18.0
RAIL_IN = 0.4                   # the rail's middle in from the edge
RAIL_HALF = 0.2
DESERT = -3.0                   # the retaining wall goes down to here, under the sand's top


def to_kit(e, n, u):
    return (-e, -n, u)


def rng_for(name):
    return random.Random(sum(ord(c) for c in name) * 7919)


# ---------------------------------------------------------------- general shapes

def wspace(mb, out=0.0):
    """In a wall's frame (x along, face at y = 0 looking -y): wall space, u along, v up, w out of the face."""
    mb.push(lambda u, v, w: (u, -(w + out), v))


def path_sweep(mb, path, prof, closed=False, caps=(False, False)):
    """A profile (r out to the right of the path, z) swept along a polyline in plan, mitred at its corners. Walk a building's outside
    counter-clockwise, a room's inside clockwise; r < 0 goes back into the wall."""
    n = len(path)
    pts = [Vector((p[0], p[1])) for p in path]
    mit = []
    for i in range(n):
        ns = []
        if closed or i > 0:
            d = (pts[i] - pts[i - 1]).normalized()
            ns.append(Vector((d.y, -d.x)))
        if closed or i < n - 1:
            d = (pts[(i + 1) % n] - pts[i]).normalized()
            ns.append(Vector((d.y, -d.x)))
        m = ns[0] + ns[-1]
        mit.append(m / m.dot(ns[0]) if len(ns) == 2 else ns[0])
    for mat, prof_pts in _strips(prof):
        for i in range(n if closed else n - 1):
            i1 = (i + 1) % n
            rows = [(mb.v(pts[i].x + mit[i].x * r, pts[i].y + mit[i].y * r, z), mb.v(pts[i1].x + mit[i1].x * r, pts[i1].y + mit[i1].y * r, z)) for r, z in prof_pts]
            for a, b in zip(rows, rows[1:]):
                mb.face([a[0], a[1], b[1], b[0]], mat, smooth=True)
    if closed:
        return
    items = prof.items if isinstance(prof, P) else prof
    outline = [it for it in items if isinstance(it, tuple)]
    mat = next(it for it in items if isinstance(it, str))
    if outline[0][0] != 0.0:
        outline = [(0.0, outline[0][1])] + outline
    if outline[-1][0] != 0.0:
        outline = outline + [(0.0, outline[-1][1])]
    for i, want, d in ((0, caps[0], pts[0] - pts[1]), (n - 1, caps[1], pts[n - 1] - pts[n - 2])):
        if want:
            poly = [(pts[i].x + mit[i].x * r, pts[i].y + mit[i].y * r, z) for r, z in outline]
            fan(mb, poly, mat, (d.x, d.y, 0.0))


def run(mb, x0, x1, prof, caps=True):
    """A profile (out, z) along a wall's frame from x0 to x1, ends cut square and closed."""
    for mat, pts in _strips(prof):
        rows = [(mb.v(x0, -o, z), mb.v(x1, -o, z)) for o, z in pts]
        for a, b in zip(rows, rows[1:]):
            mb.face([a[0], a[1], b[1], b[0]], mat, smooth=True)
    if caps:
        outline = [(o, z) for item in (prof.items if isinstance(prof, P) else prof) if isinstance(item, tuple) for o, z in [item]]
        mat = next(i for i in (prof.items if isinstance(prof, P) else prof) if isinstance(i, str))
        if outline[0][0] != 0.0:
            outline = [(0.0, outline[0][1])] + outline
        if outline[-1][0] != 0.0:
            outline = outline + [(0.0, outline[-1][1])]
        for x, sx in ((x0, -1), (x1, 1)):
            poly = [(x, -o, z) for o, z in outline]
            fan(mb, poly, mat, (sx, 0, 0))


def fan(mb, poly, mat, hint):
    """A flat polygon, cut into triangles by ear clipping so that a concave one stays right in any engine."""
    pts = [Vector(p) for p in poly]
    h = Vector(hint).normalized()
    # Project on the plane across the hint.
    ax = Vector((1, 0, 0)) if abs(h.x) < 0.9 else Vector((0, 1, 0))
    u = (ax - h * ax.dot(h)).normalized()
    v = h.cross(u)
    q = [(p.dot(u), p.dot(v)) for p in pts]
    idx = list(range(len(q)))
    area = sum(q[i][0] * q[(i + 1) % len(q)][1] - q[(i + 1) % len(q)][0] * q[i][1] for i in range(len(q)))
    if area < 0:
        idx.reverse()
    tris = []
    guard = 0
    while len(idx) > 3 and guard < 2000:
        guard += 1
        for k in range(len(idx)):
            a, b, c = idx[k - 1], idx[k], idx[(k + 1) % len(idx)]
            ax_, ay_ = q[a]
            bx, by = q[b]
            cx, cy = q[c]
            cr = (bx - ax_) * (cy - ay_) - (by - ay_) * (cx - ax_)
            if cr <= 1e-12:
                continue
            inside = False
            for o in idx:
                if o in (a, b, c):
                    continue
                px, py = q[o]
                d1 = (bx - ax_) * (py - ay_) - (by - ay_) * (px - ax_)
                d2 = (cx - bx) * (py - by) - (cy - by) * (px - bx)
                d3 = (ax_ - cx) * (py - cy) - (ay_ - cy) * (px - cx)
                if d1 > -1e-12 and d2 > -1e-12 and d3 > -1e-12:
                    inside = True
                    break
            if not inside:
                tris.append((a, b, c))
                idx.pop(k)
                break
        else:
            break
    if len(idx) == 3:
        tris.append(tuple(idx))
    for a, b, c in tris:
        oquad(mb, [poly[a], poly[b], poly[c]], mat, hint)


def lozenge(mb, u, v, rw, rh, w0, proud, stone=RUBY, rim=0.03, rim_mat=GOLD):
    """A lozenge stone on a face in wall space, cut with a table and crown facets, in a stepped gold rim."""
    ring = [(u, v - rh), (u + rw, v), (u, v + rh), (u - rw, v)]
    ring = ec_kit._dense(ring, 2)
    a = [mb.v(p[0], p[1], w0 + proud * 0.35) for p in ring]
    b = [mb.v(u + (p[0] - u) * 0.55, v + (p[1] - v) * 0.55, w0 + proud) for p in ring]
    n = len(ring)
    for i in range(n):
        j = (i + 1) % n
        mb.face([a[i], a[j], b[j], b[i]], stone)
    mb.face(list(b), stone)
    if rim > 0:
        sweep(mb, ring, [(0.0, w0 + proud * 0.35), (0.0, w0 + proud * 0.5), (rim, w0 + proud * 0.5), (rim * 1.6, w0)], rim_mat, smooth=False)


def blind_arcade(mb, x0, x1, v0, v1, cell, arch_w, sill, spring, top, proud, depth, panel=TRIM, back="G8_Recess", edge=None):
    """A band of wall space (u x0..x1, v v0..v1) standing `proud`, with a row of round-headed recesses `depth` deep, red at the back."""
    n = max(1, round((x1 - x0) / cell))
    c = (x1 - x0) / n
    for i in range(n):
        u0, u1 = x0 + i * c, x0 + (i + 1) * c
        cu = (u0 + u1) / 2
        hole = arch(arch_w, sill, spring, top, kind="round", n=6, cu=cu)
        mb.push(lambda u, v, w: (u, v, w + proud))
        wall_with_hole(mb, u0, u1, v0, v1, hole, panel)
        rim = [mb.v(p[0], p[1], 0.0) for p in hole]
        bk = [mb.v(p[0], p[1], -depth) for p in hole]
        for k in range(len(hole)):
            j = (k + 1) % len(hole)
            mb.face([rim[k], rim[j], bk[j], bk[k]], panel)
        fan(mb, [(p[0], p[1], -depth) for p in hole], back, (0, 0, 1))
        mb.pop()
    # The band's foot back to the wall (its head is under the cornice); `edge` its extent, so that two faces' feet never overlap at a corner.
    if proud > 0:
        e0, e1 = edge or (x0, x1)
        oquad(mb, [(e0, v0, 0.0), (e1, v0, 0.0), (e1, v0, proud), (e0, v0, proud)], panel, (0, -1, 0))


def banner(mb, rng, cx, top, w, length, out, emblem=True):
    """A banner in a wall's frame (face at y = 0 looking -y): red cloth with a gold border, a lozenge on it, its foot cut to a point;
    hung from a gold rod on two brackets `out` from the wall."""
    y = -out
    # Rod and its ball ends; brackets back into the wall.
    tube(mb, [(cx - w / 2 - 0.16, y, top), (cx + w / 2 + 0.16, y, top)], circle(0.028, 10), GOLD, up=(0.0, -1.0, 0.0))
    for s in (-1, 1):
        ball(mb, (cx + s * (w / 2 + 0.2), y, top), 0.055, GOLD, n=12, rings=8)
        tube(mb, [(cx + s * (w / 2 - 0.08), -0.002, top + 0.06), (cx + s * (w / 2 - 0.08), y + 0.02, top + 0.01)], circle(0.016, 8), GOLD, up=(0.0, 0.0, 1.0))
        box(mb, cx + s * (w / 2 - 0.08) - 0.05, cx + s * (w / 2 - 0.08) + 0.05, -0.055, 0.0, top + 0.0, top + 0.12, GOLD, 0.008)
    # The cloth: a grid from the rod down, rippled a little, the foot a shallow point.
    nx, nz = 8, 14
    point = 0.32
    phase = rng.uniform(0, tau)
    zt = top - 0.012            # the cloth's head, wrapped on the rod

    def hang(s, k):
        # Off the rod's line: none at the head, 3.5 cm down the cloth with a ripple growing as it falls.
        f = min(1.0, k / 1.5)
        return f * 0.035 + 0.035 * sin(phase + s * tau * 1.5) * (k / nz) ** 0.6

    def at(i, k, dy=0.0):
        s = i / nx
        x = cx - w / 2 + w * s
        foot = top - 0.08 - length + point * abs(2 * s - 1)
        z = zt + (foot - zt) * k / nz
        return (x, y + hang(s, k) + dy, z)
    for side, dy in (("front", -0.004), ("back", 0.004)):
        grid = [[mb.v(*at(i, k, dy)) for k in range(nz + 1)] for i in range(nx + 1)]
        for i in range(nx):
            for k in range(nz):
                q = [grid[i][k], grid[i + 1][k], grid[i + 1][k + 1], grid[i][k + 1]]
                mb.face(q[::-1] if side == "front" else q, "G8_Banner", smooth=True)
    # Gold border down the sides and along the foot, and the lozenge: just before the cloth's front.
    bw = 0.06

    def on_cloth(x, z, dy):
        s = (x - (cx - w / 2)) / w
        k = (zt - z) / (zt - (top - 0.08 - length + point * abs(2 * s - 1))) * nz
        return (x, y + hang(s, k) + dy, z)
    for s in (-1, 1):
        x_out, x_in = cx + s * (w / 2 - 0.035), cx + s * (w / 2 - 0.035 - bw)
        z_end = top - 0.08 - length + point + 0.06 + bw
        zs = [top - 0.14 + (z_end - (top - 0.14)) * t / 8 for t in range(9)]
        for za, zb in zip(zs, zs[1:]):
            q = [on_cloth(x_out, za, -0.012), on_cloth(x_in, za, -0.012), on_cloth(x_in, zb, -0.012), on_cloth(x_out, zb, -0.012)]
            oquad(mb, q, GOLD, (0, -1, 0))
    for half in (-1, 1):
        for t in range(6):
            s0, s1 = t / 6, (t + 1) / 6
            xa, xb = cx + half * (w / 2 - 0.035) * (1 - s0), cx + half * (w / 2 - 0.035) * (1 - s1)
            za = top - 0.08 - length + point * (1 - s0) + 0.06
            zb = top - 0.08 - length + point * (1 - s1) + 0.06
            q = [on_cloth(xa, za, -0.012), on_cloth(xb, zb, -0.012), on_cloth(xb, zb + bw, -0.012), on_cloth(xa, za + bw, -0.012)]
            oquad(mb, q, GOLD, (0, -1, 0))
    if emblem:
        zc = top - 0.08 - length * 0.42
        c = on_cloth(cx, zc, -0.014)
        mb.push(lambda u, v, w_: (u, c[1] - w_, v))
        lozenge(mb, cx, zc, w * 0.2, w * 0.36, 0.0, 0.02, stone=GOLD, rim=0.0)
        mb.pop()
        for dz in (0.55, -0.6):
            c2 = on_cloth(cx, zc + dz, -0.014)
            mb.push(lambda u, v, w_, c2=c2: (u, c2[1] - w_, v))
            lozenge(mb, cx, zc + dz, w * 0.07, w * 0.12, 0.0, 0.01, stone=GOLD, rim=0.0)
            mb.pop()


# ---------------------------------------------------------------- the castle's walls

def quoins(mb, rng, length, end, z0, z1, first_long, course=0.5, long=0.75, short=0.42, proud=0.045):
    """Cream quoins at one end of a wall's frame (end = 0 or length): courses alternately long and short along this face, the long one
    running on past the corner over the other face's short one; the gap a short one leaves is filled with red stone. At a corner the
    face that ends there and the face that starts there take opposite first_long, so they alternate."""
    z, k = z0, 0
    while z < z1 - 0.05:
        h = min(course, z1 - z)
        is_long = (k % 2 == 0) == first_long
        w = long if is_long else short
        over = proud if is_long else 0.0
        a, b = (length - w + 0.004, length + over) if end else (-over, w - 0.004)
        box(mb, a, b, -proud, 0.0, z + 0.005, z + h - 0.005, TRIM, 0.012)
        if not is_long:
            fa, fb = (length - long, length - w) if end else (w, long)
            stone_face(mb, fa + 0.004, fb - 0.004, z + 0.005, z + h - 0.005, rng.choice(TONES), 0.035)
        z += h
        k += 1


def exterior_faces(mb, rng):
    """The main block's outside: ashlar between the plinth and the string course, the portal's hole, the arch, the north quoins."""
    faces = [((-7.5, HN0), (7.5, HN0), "S"), ((HE1, 0.5), (HE1, HN1), "E"), ((HE1, HN1), (HE0, HN1), "N"), ((HE0, HN1), (HE0, 0.5), "W")]
    for start, end, tag in faces:
        fr, length = side_frame(start, end)
        mb.push(fr)
        holes, skip, open_too = [], None, []
        if tag == "S":
            cx = 7.5
            holes += [(cx - 2.95, cx + 2.95, 0.0, 4.55), (cx - 3.0, cx + 3.0, 4.55, 5.27)]
            ped = lambda x, z: abs(x - cx) < 2.88 and z < 5.27 + 0.85 * (1 - abs(x - cx) / 2.88)

            def skip(a, b, c, d):
                return ped((a + b) / 2, (c + d) / 2) and ped(a, d) and ped(b, d)
        if tag == "W":
            holes += arch_holes(HN1 - ARCH_C)
        if tag in ("E", "W", "N"):
            # The north corners' quoins take the ends of the east and west faces' far end, the north face's both.
            if tag == "E":
                holes.append((length - 0.75, length, PLINTH, STRING0))
            elif tag == "W":
                holes.append((0.0, 0.75, PLINTH, STRING0))
            else:
                holes += [(0.0, 0.75, PLINTH, STRING0), (length - 0.75, length, PLINTH, STRING0)]
        ashlar(mb, rng, length, PLINTH, STRING0, holes, skip, course=(0.44, 0.56), block=(0.8, 1.6), open_too=open_too, tones=TONES, mortar_mat="G8_Mortar")
        if tag == "E":
            quoins(mb, rng, length, 1, PLINTH, STRING0, False)
        elif tag == "W":
            quoins(mb, rng, length, 0, PLINTH, STRING0, True)
        elif tag == "N":
            quoins(mb, rng, length, 0, PLINTH, STRING0, True)
            quoins(mb, rng, length, 1, PLINTH, STRING0, False)
        if tag == "W":
            ring_mortar(mb, HN1 - ARCH_C)
        # The blind arcade under the cornice, its band running 3 cm past the corners so that the two faces meet.
        wspace(mb)
        a0 = -0.03 if tag in ("E", "W", "N") else 0.0
        a1 = length + (0.03 if tag in ("E", "W", "N") else 0.0)
        if tag == "E":
            a0 = 0.0
        if tag == "W":
            a1 = length
        edge = (a0, a1) if tag == "N" else (0.0, length)
        blind_arcade(mb, a0, a1, STRING1, FRIEZE1, 1.05, 0.52, STRING1 + 0.16, STRING1 + 0.72, STRING1 + 0.98, 0.03, 0.09, edge=edge)
        mb.pop()
        mb.pop()


JAMBS = [(0.0, 0.5, 0.6), (0.5, 1.0, 0.42), (1.0, 1.5, 0.6), (1.5, 2.0, 0.42), (2.0, ARCH_SPRING, 0.6)]


def arch_holes(cx):
    """Where the ashlar stops round the arch (its wall's frame): beside each jamb course its own width, and over the spring a stack of
    10 cm slabs inside a circle that the ring (0.6 wide) covers, so that the stones end in steps under it."""
    out = [(cx - ARCH_R - w, cx + ARCH_R + w, z0, z1) for z0, z1, w in JAMBS]
    r = ARCH_R + 0.48
    z = 0.0
    while z < r - 0.01:
        z1 = min(r, z + 0.1)
        half = sqrt(max(0.0, r * r - z * z))
        out.append((cx - half, cx + half, ARCH_SPRING + z, ARCH_SPRING + z1))
        z = z1
    return out


def ring_mortar(mb, cx):
    """Mortar behind the arch's ring, so that its joints show nothing through (its wall's frame)."""
    r0, r1 = ARCH_R, ARCH_R + 0.62
    n = 24
    for i in range(n):
        a0, a1 = pi * i / n, pi * (i + 1) / n
        q = [(cx + r0 * cos(a0), 0.003, ARCH_SPRING + r0 * sin(a0)), (cx + r1 * cos(a0), 0.003, ARCH_SPRING + r1 * sin(a0)),
             (cx + r1 * cos(a1), 0.003, ARCH_SPRING + r1 * sin(a1)), (cx + r0 * cos(a1), 0.003, ARCH_SPRING + r0 * sin(a1))]
        oquad(mb, q, "G8_Mortar", (0, -1, 0))


def arch_ring(mb, rng, cx, proud=0.16):
    """The west arch's cream ring of wedge stones with a keystone, and its jambs below the spring, on one face (its wall's frame)."""
    r_in, r_out = ARCH_R, ARCH_R + 0.6
    n = 13
    for i in range(n):
        a0, a1 = pi * i / n, pi * (i + 1) / n
        key = i == n // 2
        ro = r_out + (0.16 if key else 0.0)
        pr = proud + (0.03 if key else 0.0)
        g = 0.005
        a0g, a1g = a0 + g / r_in, a1 - g / r_in
        p = lambda a, r, y: (cx + r * cos(a), y, ARCH_SPRING + r * sin(a))
        face = [p(a0g, r_in + 0.02, -pr), p(a1g, r_in + 0.02, -pr), p(a1g, ro - 0.02, -pr), p(a0g, ro - 0.02, -pr)]
        oquad(mb, face, TRIM, (0, -1, 0))
        back = [p(a0g, r_in, 0.0), p(a1g, r_in, 0.0), p(a1g, ro, 0.0), p(a0g, ro, 0.0)]
        for k in range(4):
            q = [back[k], back[(k + 1) % 4], face[(k + 1) % 4], face[k]]
            c = Vector((cx, 0.0, ARCH_SPRING))
            mid = (Vector(q[0]) + Vector(q[1])) / 2
            hint = (mid - c) * (1 if k == 2 else -1 if k == 0 else 0)
            if k == 3:
                hint = Vector((sin(a0), 0.0, -cos(a0)))
            if k == 1:
                hint = Vector((-sin(a1), 0.0, cos(a1)))
            hint.y = -0.3
            oquad(mb, q, TRIM, hint)
    # Jambs: courses of cream blocks either side, below the spring, their inner faces the opening's.
    for side in (-1, 1):
        for z0, z1, w in JAMBS:
            x_in = cx + side * r_in
            a, b = sorted((x_in, x_in + side * w))
            box(mb, a, b, -proud, 0.0, z0 + 0.004, z1 - 0.004, TRIM, 0.02)


def interior_faces(mb, rng):
    """The hall's inside walls: ashlar from the floor to over the frieze's foot (the dado hides the foot of it, but not where it stops
    short of the door's frame, the arch's jambs and the niche's frame), with the door, the arch and the niche."""
    faces = [((IE1, IN0), (IE0, IN0), "S"), ((IE0, IN0), (IE0, IN1), "W"), ((IE0, IN1), (IE1, IN1), "N"), ((IE1, IN1), (IE1, IN0), "E")]
    for start, end, tag in faces:
        fr, length = side_frame(start, end)
        mb.push(fr)
        holes, skip, open_too = [], None, []
        if tag == "S":
            cx = IE1
            holes.append((cx - DOOR_HALF - 0.4, cx + DOOR_HALF + 0.4, 0.0, DOOR_H + 0.4))
        if tag == "W":
            holes += arch_holes(ARCH_C - IN0)
        if tag == "N":
            cx = -IE0
            holes.append((cx - NICHE_HALF - 0.45, cx + NICHE_HALF + 0.45, 0.0, NICHE_TOP + 0.55))
        ashlar(mb, rng, length, 0.0, 6.7, holes, skip, course=(0.5, 0.62), block=(0.9, 1.7), proud=0.014, open_too=open_too, tones=TONES, mortar_mat="G8_Mortar")
        if tag == "W":
            ring_mortar(mb, ARCH_C - IN0)
            arch_ring(mb, rng, ARCH_C - IN0, proud=0.1)
        mb.pop()


NICHE_HALF, NICHE_TOP, NICHE_DEPTH = 1.6, 4.8, 0.18


def openings(mb, rng):
    """Through the walls: the door's jambs and soffit and its threshold, the arch's jambs, vault and threshold, the niche's reveals."""
    # Door: cream through the wall.
    for s in (-1, 1):
        x = s * DOOR_HALF
        oquad(mb, [(x, HN0, FL), (x, IN0, FL), (x, IN0, DOOR_H), (x, HN0, DOOR_H)], TRIM, (-s, 0, 0))
    oquad(mb, [(-DOOR_HALF, HN0, DOOR_H), (DOOR_HALF, HN0, DOOR_H), (DOOR_HALF, IN0, DOOR_H), (-DOOR_HALF, IN0, DOOR_H)], TRIM, (0, 0, -1))
    box(mb, -DOOR_HALF, DOOR_HALF, HN0 - 0.25, IN0, 0.0, FL, TRIM, 0.01)
    # Arch: jambs to the spring, the vault over, a threshold.
    for n_, s in ((ARCH_N0, 1), (ARCH_N1, -1)):
        oquad(mb, [(HE0, n_, FL), (IE0, n_, FL), (IE0, n_, ARCH_SPRING), (HE0, n_, ARCH_SPRING)], TRIM, (0, s, 0))
    k = 16
    for i in range(k):
        a0, a1 = pi * i / k, pi * (i + 1) / k
        q = [(HE0, ARCH_C + ARCH_R * cos(a0), ARCH_SPRING + ARCH_R * sin(a0)), (IE0, ARCH_C + ARCH_R * cos(a0), ARCH_SPRING + ARCH_R * sin(a0)),
             (IE0, ARCH_C + ARCH_R * cos(a1), ARCH_SPRING + ARCH_R * sin(a1)), (HE0, ARCH_C + ARCH_R * cos(a1), ARCH_SPRING + ARCH_R * sin(a1))]
        mid = (a0 + a1) / 2
        oquad(mb, q, TRIM, (0, -cos(mid), -sin(mid)))
    box(mb, HE0, IE0, ARCH_N0, ARCH_N1, 0.0, FL, TRIM, 0.01)
    # Niche: its sides and head into the north wall; the hall's quilting is its back.
    for s in (-1, 1):
        x = s * NICHE_HALF
        oquad(mb, [(x, IN1, FL), (x, IN1 + NICHE_DEPTH, FL), (x, IN1 + NICHE_DEPTH, NICHE_TOP), (x, IN1, NICHE_TOP)], TRIM, (-s, 0, 0))
    oquad(mb, [(-NICHE_HALF, IN1, NICHE_TOP), (NICHE_HALF, IN1, NICHE_TOP), (NICHE_HALF, IN1 + NICHE_DEPTH, NICHE_TOP), (-NICHE_HALF, IN1 + NICHE_DEPTH, NICHE_TOP)], TRIM, (0, 0, -1))


def block_mouldings(mb):
    """The main block's plinth, string course and crowning cornice, mitred round its corners, stopping at the towers, the portal and
    the arch; the roof inside the parapet."""
    west = [(HE0, ARCH_N0 - 0.6), (HE0, 0.5), (-10.5, 0.5), (-10.5, -2.5), (-7.5, -2.5), (-7.5, HN0), (-2.98, HN0)]
    east = [(2.98, HN0), (7.5, HN0), (7.5, -2.5), (10.5, -2.5), (10.5, 0.5), (HE1, 0.5), (HE1, HN1), (HE0, HN1), (HE0, ARCH_N1 + 0.6)]
    plinth = P(TRIM).to(0.14, 0.0).to(0.14, PLINTH - 0.12).brk().to(0.0, PLINTH)
    for path in (west, east):
        path_sweep(mb, path, plinth)
    string = P(TRIM).to(0.0, STRING0).brk().to(0.1, STRING0 + 0.06).brk().to(0.1, STRING1 - 0.05).brk().to(0.0, STRING1)
    cornice = P(TRIM).to(0.03, FRIEZE1).brk().cove(0.2, 0.28).out(0.03).brk().up(0.1).brk().ogee(0.14, 0.24).up(0.1).brk().to(0.47, TOP).brk().to(-0.6, TOP).brk().to(-0.6, ROOF)
    for path in ([(-7.5, HN0), (7.5, HN0)], [(HE1, 0.5), (HE1, HN1), (HE0, HN1), (HE0, 0.5)]):
        path_sweep(mb, path, string)
        path_sweep(mb, path, cornice)
    # The roof, round the towers' corners.
    for a, b, c, d in ((-7.5, 7.5, IN0, IN1), (7.5, IE1, 0.5, IN1), (IE0, -7.5, 0.5, IN1)):
        oquad(mb, [(a, c, ROOF), (b, c, ROOF), (b, d, ROOF), (a, d, ROOF)], "G8_Roof", (0, 0, 1))


def portal(mb, rng):
    """The door's cream portal on the south face (its wall's frame, x = east + 7.5): pilasters with bases and capitals, an entablature,
    a pointed pediment with a ruby in gold, the threshold step."""
    cx = 7.5
    for s in (-1, 1):
        x_in = cx + s * DOOR_HALF
        a, b = sorted((x_in, x_in + s * 0.95))
        box(mb, a, b, -0.24, 0.0, 0.46, 4.44, TRIM, 0.02)
        box(mb, a - 0.06, b + 0.06, -0.31, 0.01, 0.0, 0.42, TRIM, 0.025)
        box(mb, a - 0.04, b + 0.04, -0.28, 0.01, 0.42, 0.5, TRIM, 0.015)
        box(mb, a - 0.05, b + 0.05, -0.3, 0.01, 4.4, 4.55, TRIM, 0.015)
        # A sunk panel down each pilaster with a ruby lozenge at its middle.
        mid = (a + b) / 2
        wspace(mb, 0.24)
        lozenge(mb, mid, 2.4, 0.12, 0.26, 0.0, 0.05)
        for zz in (1.2, 3.6):
            lozenge(mb, mid, zz, 0.06, 0.12, 0.0, 0.03)
        mb.pop()
    box(mb, cx - DOOR_HALF, cx + DOOR_HALF, -0.18, 0.0, DOOR_H, 4.55, TRIM, 0.012)
    # Entablature: a band over the door, its cornice.
    x0, x1 = cx - DOOR_HALF - 1.0, cx + DOOR_HALF + 1.0
    box(mb, x0, x1, -0.3, 0.0, 4.55, 5.02, TRIM, 0.015)
    run(mb, x0 - 0.05, x1 + 0.05, P(TRIM).to(0.3, 5.02).brk().to(0.36, 5.06).brk().to(0.36, 5.16).brk().ovolo(0.06, 0.08, 3).up(0.03).brk().to(0.0, 5.27))
    # Pediment: tympanum, raking cornices, a ruby in a gold lozenge.
    base, apex, half = 5.27, 6.22, 3.0
    tri = [(cx - half + 0.12, -0.22, base), (cx + half - 0.12, -0.22, base), (cx, -0.22, apex - 0.1)]
    oquad(mb, tri, TRIM, (0, -1, 0))
    for sd in (-1, 1):
        oquad(mb, [(cx + sd * (half - 0.12), -0.22, base), (cx + sd * (half - 0.12), 0.0, base), (cx, 0.0, apex - 0.1), (cx, -0.22, apex - 0.1)], TRIM, (sd * 0.3, 0, 1))
    prof = [(0.0, -0.06), (0.3, -0.06), (0.33, -0.02), (0.33, 0.07), (0.28, 0.12), (0.0, 0.12)]
    rake(mb, (cx - half - 0.05, base - 0.02), (cx, apex - 0.1), prof, cx - half - 0.05, cx)
    rake(mb, (cx, apex - 0.1), (cx + half + 0.05, base - 0.02), prof, cx, cx + half + 0.05)
    wspace(mb, 0.22)
    lozenge(mb, cx, base + 0.38, 0.28, 0.3, 0.0, 0.07, rim=0.05)
    mb.pop()


def rake(mb, a, b, prof, x0, x1):
    """A moulding along a sloping line in a wall's frame (a to b in x, z, left to right), its profile (out, h) with h square to the
    slope, cut at both ends by upright planes x = x0 and x = x1 (so two rakes meet mitred under an apex)."""
    d = Vector((b[0] - a[0], b[1] - a[1])).normalized()
    nv = Vector((-d.y, d.x))
    if nv.y < 0:
        nv = -nv

    def at(X, o, h):
        xl = X - nv.x * h
        z = a[1] + (xl - a[0]) * d.y / d.x + nv.y * h
        return (X, -o, z)
    for k in range(len(prof) - 1):
        (o0, h0), (o1, h1) = prof[k], prof[k + 1]
        q = [at(x0, o0, h0), at(x1, o0, h0), at(x1, o1, h1), at(x0, o1, h1)]
        nn = (h1 - h0, -(o1 - o0))       # the profile's outward normal in (out, h)
        oquad(mb, q, TRIM, (nn[1] * nv.x, -nn[0], nn[1] * nv.y))


def tower(mb, rng, ce, cn):
    """One tower: plinth, red ashlar with cream quoins, tall cream-framed panels with rubies on its outer faces, a string course, an
    arcaded top stage, the cornice, a drum and a gold dome. Faces that the main block hides are left out below its roof."""
    e0, e1, n0, n1 = ce - T_HALF, ce + T_HALF, cn - T_HALF, cn + T_HALF
    side = 1 if ce > 0 else -1
    plan = [(e0, n0), (e1, n0), (e1, n1), (e0, n1)]
    faces = [((e0, n0), (e1, n0), "S"), ((e1, n0), (e1, n1), "E"), ((e1, n1), (e0, n1), "N"), ((e0, n1), (e0, n0), "W")]
    outer_side = "E" if side > 0 else "W"
    for start, end, tag in faces:
        fr, length = side_frame(start, end)
        mb.push(fr)
        # Where the block covers this face: the inner side face north of the block's front, the north face over the block.
        hidden = None
        if tag == ("W" if side > 0 else "E"):
            # walked south on the west face (x = n1 - n), north on the east face (x = n - n0)
            hidden = (0.0, n1 - HN0) if tag == "W" else (HN0 - n0, length)
        if tag == "N":
            hidden = (e1 - HE1, length) if side > 0 else (0.0, e1 - HE0)
        holes = [(0.0, 0.62, T_PLINTH, T_STRING), (length - 0.62, length, T_PLINTH, T_STRING)]
        panel = tag in ("S", outer_side)
        if panel:
            holes.append((length / 2 - 0.72, length / 2 + 0.72, 1.7, 9.55))
        if hidden:
            holes.append((hidden[0], hidden[1], 0.0, ROOF))
        ashlar(mb, rng, length, T_PLINTH, T_STRING, holes, course=(0.44, 0.56), block=(0.7, 1.3), tones=TONES, mortar_mat="G8_Mortar")
        for end_ in (0, 1):
            x_c = end_ * length
            covered = hidden is not None and hidden[0] - 0.01 <= x_c <= hidden[1] + 0.01
            tower_quoins(mb, rng, length, end_, ROOF if covered else T_PLINTH, T_STRING, end_ == 0)
        if panel:
            tall_panel(mb, rng, length / 2)
        # The top stage: two round-headed recesses between cream piers.
        wspace(mb)
        blind_arcade(mb, 0.0, length, T_STRING + 0.25, T_BELL1, 1.5, 0.66, T_STRING + 0.45, T_STRING + 1.25, T_STRING + 1.58, 0.0, 0.22)
        mb.pop()
        mb.pop()
    string = P(TRIM).to(0.0, T_STRING).brk().to(0.12, T_STRING + 0.07).brk().to(0.12, T_STRING + 0.2).brk().to(0.0, T_STRING + 0.25)
    path_sweep(mb, plan, string, closed=True)
    cornice = P(TRIM).to(0.0, T_BELL1).brk().cove(0.22, 0.3).out(0.03).brk().up(0.1).brk().ogee(0.16, 0.22).up(0.1).brk().to(0.55, T_TOP).brk().to(-0.2, T_TOP)
    path_sweep(mb, plan, cornice, closed=True)
    oquad(mb, [(e0 + 0.2, n0 + 0.2, T_TOP), (e1 - 0.2, n0 + 0.2, T_TOP), (e1 - 0.2, n1 - 0.2, T_TOP), (e0 + 0.2, n1 - 0.2, T_TOP)], TRIM, (0, 0, 1))
    # Drum and dome.
    p = P(TRIM).to(0.95, T_TOP).up(0.08).brk().to(0.85, T_TOP + 0.12).up(0.32).brk().ovolo(0.08, 0.08, 3).to(0.7, T_TOP + 0.6).brk()
    lathe(mb, p, 24, ce, cn)
    dome = P(GOLD).to(0.7, T_TOP + 0.6)
    for i in range(1, 13):
        t = i / 12
        r = 0.72 * (1.0 + 0.18 * sin(pi * min(1.0, t * 1.6))) * max(0.0, 1 - t ** 1.7) ** 0.8
        dome.to(max(r, 0.06), T_TOP + 0.6 + 1.25 * t)
    dome.brk().to(0.06, T_TOP + 1.95).torus(0.07, 0.12, 4).to(0.035, T_TOP + 2.1).to(0.0, T_TOP + 2.55)
    lathe(mb, dome, 24, ce, cn)
    ball(mb, (ce, cn, T_TOP + 2.2), 0.09, GOLD, n=12, rings=8)


def tower_quoins(mb, rng, length, end, z0, z1, first):
    quoins(mb, rng, length, end, z0, z1, first, course=0.48, long=0.62, short=0.36, proud=0.05)


def tall_panel(mb, rng, cx):
    """A tall cream frame on a tower's face with a red field sunk in it, a long ruby lozenge at its middle and small ones above and below."""
    x0, x1, z0, z1 = cx - 0.72, cx + 0.72, 1.7, 9.55
    fw = 0.17
    # The frame: four cream boxes, mitre-free (the sides run through, the head and sill between them).
    box(mb, x0, x0 + fw, -0.08, 0.0, z0, z1, TRIM, 0.015)
    box(mb, x1 - fw, x1, -0.08, 0.0, z0, z1, TRIM, 0.015)
    box(mb, x0 + fw, x1 - fw, -0.08, 0.0, z0, z0 + fw, TRIM, 0.015)
    box(mb, x0 + fw, x1 - fw, -0.08, 0.0, z1 - fw, z1, TRIM, 0.015)
    oquad(mb, [(x0 + fw, 0.04, z0 + fw), (x1 - fw, 0.04, z0 + fw), (x1 - fw, 0.04, z1 - fw), (x0 + fw, 0.04, z1 - fw)], "G8_Stone_C", (0, -1, 0))
    for x in (x0 + fw, x1 - fw):
        oquad(mb, [(x, 0.0, z0 + fw), (x, 0.04, z0 + fw), (x, 0.04, z1 - fw), (x, 0.0, z1 - fw)], "G8_Stone_C", (1 if x < cx else -1, 0, 0))
    for z, s in ((z0 + fw, 1), (z1 - fw, -1)):
        oquad(mb, [(x0 + fw, 0.0, z), (x1 - fw, 0.0, z), (x1 - fw, 0.04, z), (x0 + fw, 0.04, z)], "G8_Stone_C", (0, 0, s))
    mid = (z0 + z1) / 2
    wspace(mb, -0.04)
    lozenge(mb, cx, mid, 0.26, 1.15, 0.0, 0.07, rim=0.04)
    for dz in (-2.4, 2.4):
        lozenge(mb, cx, mid + dz, 0.12, 0.34, 0.0, 0.05)
    mb.pop()


def door_leaf(name, s):
    """One of the two red doors, closed, inside the wall (s = -1 the west one), its origin on its hinge at the leaf's inner face:
    panelled in gold mouldings on both faces, a ruby lozenge in gold and a ring to pull outside."""
    mb = MB(name)
    mb.push(lambda e, n, u: to_kit(e, n, u))
    he = s * (DOOR_HALF - 0.02)
    n_out, n_in = 0.14, 0.24
    w = DOOR_HALF - 0.025
    h = DOOR_H - 0.03
    E = lambda x: he - s * x            # x from the hinge toward the middle
    a, b = sorted((E(0.0), E(w)))
    box(mb, a, b, n_out, n_in, FL + 0.005, h, "G8_Door", 0.012)
    for face_n, sg in ((n_out, -1), (n_in, 1)):
        for z0, z1 in ((0.45, 1.85), (2.1, h - 0.32)):
            pa, pb = 0.24, w - 0.24
            for xa, xb, za, zb in ((pa, pb, z0, z0 + 0.06), (pa, pb, z1 - 0.06, z1), (pa, pa + 0.06, z0 + 0.06, z1 - 0.06), (pb - 0.06, pb, z0 + 0.06, z1 - 0.06)):
                ea, eb = sorted((E(xa), E(xb)))
                box(mb, ea, eb, face_n, face_n + sg * 0.018, za, zb, GOLD, 0.006)
    # Outside: a ruby lozenge in the upper panel, a ring near the meeting edge.
    mb.push(lambda u, v, w_: (u, n_out - w_, v))
    lozenge(mb, E(w / 2), (2.1 + h - 0.32) / 2, 0.18, 0.3, 0.0, 0.05)
    mb.pop()
    ex = E(w - 0.3)
    tube(mb, [(ex, n_out + 0.002, 1.32), (ex, n_out - 0.03, 1.32)], circle(0.05, 12), GOLD, up=(0.0, 0.0, 1.0))
    ring_pts = [(ex + 0.1 * sin(t), n_out - 0.045, 1.22 - 0.1 * cos(t)) for t in [tau * i / 16 for i in range(16)]]
    tube(mb, ring_pts, circle(0.014, 8), GOLD, closed=True)
    mb.pop()
    return (name, mb, to_kit(he, n_in, FL))


def castle_parts():
    rng = rng_for("castle")
    mb = MB("Castle")
    mb.push(lambda e, n, u: to_kit(e, n, u))
    exterior_faces(mb, rng)
    interior_faces(mb, rng)
    openings(mb, rng)
    block_mouldings(mb)
    # The west arch's ring on the terrace's face.
    fr, length = side_frame((HE0, HN1), (HE0, 0.5))
    mb.push(fr)
    arch_ring(mb, rng, HN1 - ARCH_C)
    for xn in (HN1 - 2.05, HN1 - 10.75):
        banner(mb, rng, xn, 6.05, 1.3, 3.1, 0.16)
    mb.pop()
    fr, length = side_frame((-7.5, HN0), (7.5, HN0))
    mb.push(fr)
    portal(mb, rng)
    for xe in (7.5 - 5.25, 7.5 + 5.25):
        banner(mb, rng, xe, 6.05, 1.3, 3.1, 0.16)
    mb.pop()
    for ce, cn in TOWERS:
        tower(mb, rng, ce, cn)
    mb.pop()
    parts = [("Castle", mb, (0.0, 0.0, 0.0))]
    for name, sd in (("DoorL", -1), ("DoorR", 1)):
        parts.append(door_leaf(name, sd))
    return parts


# ---------------------------------------------------------------- the hall

INNER = {"S": ((IE1, IN0), (IE0, IN0)), "W": ((IE0, IN0), (IE0, IN1)), "N": ((IE0, IN1), (IE1, IN1)), "E": ((IE1, IN1), (IE1, IN0))}


def along(tag, e, n):
    """A point's place along an inner wall's frame (walked with the room on the right)."""
    return {"S": IE1 - e, "W": n - IN0, "N": e - IE0, "E": IN1 - n}[tag]


def hall_floor(mb, rng):
    """Polished red marble: a cream border round the walls, square slabs with cream lines between them; each slab its own piece of the
    marble picture. The dais and the carpet lie on it."""
    b = 0.3
    x0, x1, y0, y1 = IE0 + b, IE1 - b, IN0 + b, IN1 - b
    lw = 0.04
    nx = 12
    pitch = (x1 - x0) / nx
    ny = round((y1 - y0) / pitch)
    py = (y1 - y0) / ny
    # The border: four strips, the south and north ones the full width.
    for a, c, d, e in ((IE0, IE1, IN0, y0), (IE0, IE1, y1, IN1), (IE0, x0, y0, y1), (x1, IE1, y0, y1)):
        oquad(mb, [(a, d, FL), (c, d, FL), (c, e, FL), (a, e, FL)], "G8_Inlay", (0, 0, 1))
    xs = [x0 + i * pitch for i in range(nx + 1)]
    ys = [y0 + j * py for j in range(ny + 1)]
    for i in range(nx):
        for j in range(ny):
            a, c = xs[i] + (lw / 2 if i > 0 else 0.0), xs[i + 1] - (lw / 2 if i < nx - 1 else 0.0)
            d, e = ys[j] + (lw / 2 if j > 0 else 0.0), ys[j + 1] - (lw / 2 if j < ny - 1 else 0.0)
            ox, oy = rng.uniform(0, 8), rng.uniform(0, 8)
            q = [(a, d), (c, d), (c, e), (a, e)]
            idx = [mb.v(x, y, FL) for x, y in q]
            mb.face(idx, rng.choice(("G8_Marble_A", "G8_Marble_A", "G8_Marble_B")), uv=[(-x + ox, -y + oy) for x, y in q])
    # The lines: the east-west ones whole, the north-south ones between them.
    for j in range(1, ny):
        oquad(mb, [(x0, ys[j] - lw / 2, FL), (x1, ys[j] - lw / 2, FL), (x1, ys[j] + lw / 2, FL), (x0, ys[j] + lw / 2, FL)], "G8_Inlay", (0, 0, 1))
    for i in range(1, nx):
        for j in range(ny):
            d = ys[j] + (lw / 2 if j > 0 else 0.0)
            e = ys[j + 1] - (lw / 2 if j < ny - 1 else 0.0)
            oquad(mb, [(xs[i] - lw / 2, d, FL), (xs[i] + lw / 2, d, FL), (xs[i] + lw / 2, e, FL), (xs[i] - lw / 2, e, FL)], "G8_Inlay", (0, 0, 1))


CARPET = (-1.2, 1.2, 0.45, 13.54)
DAIS_N = 13.55


def carpet(mb, rng):
    """The red carpet from the door to the dais: a thin slab, a gold stripe down each side, gold lozenges down its middle."""
    a, b, c, d = CARPET
    t = FL + 0.01
    for x in (a, b):
        oquad(mb, [(x, c, FL), (x, d, FL), (x, d, t), (x, c, t)], "G8_Carpet", (1 if x > 0 else -1, 0, 0))
    for y in (c, d):
        oquad(mb, [(a, y, FL), (b, y, FL), (b, y, t), (a, y, t)], "G8_Carpet", (0, 1 if y > c else -1, 0))
    edges = [a, a + 0.08, a + 0.13, b - 0.13, b - 0.08, b]
    mats = ["G8_Carpet", GOLD, "G8_Carpet", GOLD, "G8_Carpet"]
    for (x0, x1), m in zip(zip(edges, edges[1:]), mats):
        oquad(mb, [(x0, c, t), (x1, c, t), (x1, d, t), (x0, d, t)], m, (0, 0, 1))
    n = 8
    for k in range(n):
        y = c + (d - c) * (k + 0.5) / n
        lozenge_flat(mb, 0.0, y, t + 0.002, 0.42, 0.62, 0.035, GOLD)
        lozenge_flat(mb, 0.0, y, t + 0.002, 0.12, 0.18, 0.0, GOLD)


def lozenge_flat(mb, cx, cy, z, rw, rh, line, mat):
    """A lozenge lying flat at height z: an outline `line` wide, or filled when line is 0."""
    outer = [(cx, cy - rh), (cx + rw, cy), (cx, cy + rh), (cx - rw, cy)]
    if line <= 0:
        oquad(mb, [(x, y, z) for x, y in outer], mat, (0, 0, 1))
        return
    k = line / sqrt(rw * rw + rh * rh) * 2
    inner = [(cx + (x - cx) * (1 - k), cy + (y - cy) * (1 - k), z) for x, y in outer]
    outer = [(x, y, z) for x, y in outer]
    for i in range(4):
        j = (i + 1) % 4
        oquad(mb, [outer[i], outer[j], inner[j], inner[i]], mat, (0, 0, 1))


DADO_TOP = 1.06


def dado(mb, rng):
    """A cream dado round the hall with a red marble lozenge every so often, stopping at the door's frame, the arch's jambs and the niche's
    frame, its ends closed."""
    prof = P(TRIM).to(0.09, FL).to(0.09, 0.14).brk().to(0.06, 0.18).brk().to(0.06, 0.9).brk().ovolo(0.045, 0.05, 3).up(0.04).brk().to(0.0, DADO_TOP)
    runs = [[(-2.5, IN0), (IE0, IN0), (IE0, ARCH_N0 - 0.7)], [(IE0, ARCH_N1 + 0.7), (IE0, IN1), (-2.2, IN1)], [(2.2, IN1), (IE1, IN1), (IE1, IN0), (2.5, IN0)]]
    for path in runs:
        path_sweep(mb, path, prof, caps=(True, True))
    # The lozenges, on the dado's face, between pilasters.
    for tag, (start, end) in INNER.items():
        fr, length = side_frame(start, end)
        mb.push(fr)
        wspace(mb, 0.06)
        x = 0.9
        while x < length - 0.8:
            if not blocked(tag, x, 0.32):
                lozenge(mb, x, 0.54, 0.13, 0.2, 0.0, 0.012, stone="G8_Marble_A", rim=0.0)
            x += 1.15
        mb.pop()
        mb.pop()


PILASTERS = {"S": ["start", 2.95, -2.95, "end"], "N": ["start", 5.6, -5.6, "end"], "W": [3.1, 9.7, 12.7], "E": [3.1, 6.4, 9.7, 12.7]}


def pilaster_xs(tag):
    """Each pilaster's middle along its wall's frame; a corner one stands from the corner, 0.6 wide."""
    out = []
    length = side_frame(*INNER[tag])[1]
    for p in PILASTERS[tag]:
        if p == "start":
            out.append(0.3)
        elif p == "end":
            out.append(length - 0.3)
        elif tag in ("S", "N"):
            out.append(along(tag, p, 0.0))
        else:
            out.append(along(tag, 0.0, p))
    return sorted(set(round(x, 3) for x in out))


def blocked(tag, x, half):
    """Whether something stands on this wall within half of x: a pilaster, the door's frame, the arch, the niche's frame, a banner."""
    for c in pilaster_xs(tag):
        if abs(x - c) < half + 0.4:
            return True
    if tag == "S" and abs(x - along("S", 0.0, 0.0)) < DOOR_HALF + 0.45 + half:
        return True
    if tag == "W" and abs(x - along("W", 0.0, ARCH_C)) < ARCH_R + 0.7 + half:
        return True
    if tag == "N" and abs(x - along("N", 0.0, 0.0)) < 2.1 + half:
        return True
    return False


def pilaster(mb, x, corner=0):
    """A cream pilaster in an inner wall's frame: a moulded base, a plain shaft, a capital under the frieze. corner = -1 / 1: it stands
    against the corner at its start / end, its base not running past it."""
    def span(h):
        a, b = x - h, x + h
        if corner < 0:
            a = max(a, 0.0)
        if corner > 0:
            b = min(b, x + 0.3)
        return a, b
    a, b = span(0.38)
    box(mb, a, b, -0.22, 0.0, FL, 0.32, TRIM, 0.02)
    a, b = span(0.34)
    box(mb, a, b, -0.19, 0.0, 0.32, 0.42, TRIM, 0.015)
    a, b = span(0.3)
    box(mb, a, b, -0.14, 0.0, 0.42, 6.1, TRIM, 0.02)
    a, b = span(0.34)
    box(mb, a, b, -0.19, 0.0, 6.1, 6.25, TRIM, 0.015)
    a, b = span(0.38)
    box(mb, a, b, -0.22, 0.0, 6.25, 6.42, TRIM, 0.02)


def hall_walls(mb, rng):
    for tag, (start, end) in INNER.items():
        fr, length = side_frame(start, end)
        mb.push(fr)
        for x in pilaster_xs(tag):
            corner = -1 if x < 0.31 else 1 if x > length - 0.31 else 0
            if tag in ("W", "E") and corner:
                continue
            pilaster(mb, x, corner)
        wspace(mb)
        edge = (0.04, length - 0.04) if tag in ("S", "N") else (0.0, length)
        blind_arcade(mb, 0.0, length, 6.45, 7.45, 0.95, 0.46, 6.58, 7.06, 7.29, 0.04, 0.1, edge=edge)
        mb.pop()
        if tag == "S":
            door_frame_inside(mb, along("S", 0.0, 0.0))
        if tag == "N":
            niche_frame(mb, rng, along("N", 0.0, 0.0))
            for e in (-3.5, 3.5):
                banner(mb, rng, along("N", e, 0.0), 6.1, 1.2, 3.0, 0.14)
        if tag == "E":
            for n in (4.75, 8.05):
                banner(mb, rng, along("E", 0.0, n), 6.1, 1.2, 3.0, 0.14)
        mb.pop()
    cornice = P(TRIM).to(0.04, 7.45).brk().ovolo(0.05, 0.06, 3).up(0.05).brk().cove(0.3, 0.38, 6).to(0.45, 8.0)
    path_sweep(mb, [(IE0, IN0), (IE0, IN1), (IE1, IN1), (IE1, IN0)], cornice, closed=True)


def door_frame_inside(mb, cx):
    """The door's cream frame on the hall's side: jambs and head, a small cornice."""
    for s in (-1, 1):
        a, b = sorted((cx + s * DOOR_HALF, cx + s * (DOOR_HALF + 0.4)))
        box(mb, a, b, -0.09, 0.0, FL, DOOR_H + 0.4, TRIM, 0.012)
    box(mb, cx - DOOR_HALF, cx + DOOR_HALF, -0.09, 0.0, DOOR_H, DOOR_H + 0.4, TRIM, 0.012)
    run(mb, cx - DOOR_HALF - 0.48, cx + DOOR_HALF + 0.48, P(TRIM).to(0.09, DOOR_H + 0.4).brk().ovolo(0.06, 0.06, 3).up(0.05).brk().to(0.0, DOOR_H + 0.55))


def niche_frame(mb, rng, cx):
    """The niche's cream frame behind the throne: jambs, a lintel and cornice, a pointed pediment with a ruby."""
    for s in (-1, 1):
        a, b = sorted((cx + s * NICHE_HALF, cx + s * (NICHE_HALF + 0.45)))
        box(mb, a, b, -0.12, 0.0, FL, NICHE_TOP, TRIM, 0.015)
        mid = (a + b) / 2
        wspace(mb, 0.12)
        for zz in (1.6, 3.4):
            lozenge(mb, mid, zz, 0.08, 0.16, 0.0, 0.035)
        mb.pop()
    x0, x1 = cx - NICHE_HALF - 0.45, cx + NICHE_HALF + 0.45
    box(mb, x0, x1, -0.14, 0.0, NICHE_TOP, NICHE_TOP + 0.42, TRIM, 0.015)
    run(mb, x0 - 0.04, x1 + 0.04, P(TRIM).to(0.14, NICHE_TOP + 0.42).brk().to(0.2, NICHE_TOP + 0.45).brk().to(0.2, NICHE_TOP + 0.52).brk().ovolo(0.05, 0.06, 3).up(0.02).brk().to(0.0, NICHE_TOP + 0.62))
    base, apex, half = NICHE_TOP + 0.62, NICHE_TOP + 1.38, 2.05
    tri = [(cx - half + 0.1, -0.16, base), (cx + half - 0.1, -0.16, base), (cx, -0.16, apex - 0.08)]
    oquad(mb, tri, TRIM, (0, -1, 0))
    for sd in (-1, 1):
        oquad(mb, [(cx + sd * (half - 0.1), -0.16, base), (cx + sd * (half - 0.1), 0.0, base), (cx, 0.0, apex - 0.08), (cx, -0.16, apex - 0.08)], TRIM, (sd * 0.3, 0, 1))
    prof = [(0.0, -0.05), (0.22, -0.05), (0.25, -0.02), (0.25, 0.06), (0.21, 0.1), (0.0, 0.1)]
    rake(mb, (cx - half - 0.04, base - 0.02), (cx, apex - 0.08), prof, cx - half - 0.04, cx)
    rake(mb, (cx, apex - 0.08), (cx + half + 0.04, base - 0.02), prof, cx, cx + half + 0.04)
    wspace(mb, 0.16)
    lozenge(mb, cx, base + 0.3, 0.22, 0.24, 0.0, 0.06, rim=0.04)
    mb.pop()


def quilting(mb):
    """The niche's back: crimson velvet quilted in lozenges, a gold button where the seams cross."""
    e0, e1, z0, z1 = -NICHE_HALF, NICHE_HALF, FL, NICHE_TOP
    back = IN1 + NICHE_DEPTH
    cw, ch = 0.4, 0.52
    step = 0.05
    nx = int(round((e1 - e0) / step))
    nz = int(round((z1 - z0) / step))

    def puff(e, z):
        s_ = (e - e0) / cw + (z - z0) / ch
        t_ = (e - e0) / cw - (z - z0) / ch
        ss = s_ - math.floor(s_) - 0.5
        tt = t_ - math.floor(t_) - 0.5
        edge = min(1.0, (e - e0) / 0.1, (e1 - e) / 0.1, (z - z0) / 0.1, (z1 - z) / 0.1)
        return 0.045 * cos(pi * ss) * cos(pi * tt) * max(0.0, edge)
    grid = [[mb.v(e0 + (e1 - e0) * i / nx, back - 0.004 - puff(e0 + (e1 - e0) * i / nx, z0 + (z1 - z0) * k / nz), z0 + (z1 - z0) * k / nz) for k in range(nz + 1)] for i in range(nx + 1)]
    for i in range(nx):
        for k in range(nz):
            mb.face([grid[i][k], grid[i + 1][k], grid[i + 1][k + 1], grid[i][k + 1]], "G8_Velvet", smooth=True)
    # Buttons where the seams cross: lattice points (s, t integers) inside the panel.
    for a in range(-14, 15):
        for b in range(-14, 15):
            u_, v_ = (a + b) / 2, (a - b) / 2
            e = e0 + u_ * cw
            z = z0 + v_ * ch
            if e0 + 0.06 < e < e1 - 0.06 and z0 + 0.06 < z < z1 - 0.06:
                ball(mb, (e, back - 0.01, z), 0.022, GOLD, n=8, rings=5)


def ceiling(mb, rng):
    """A coffered ceiling: the plane at 8 m, cream beams in a grid under it (the north-south ones whole, the east-west ones between
    them), a gold boss in each coffer."""
    top = 8.0
    oquad(mb, [(IE0, IN0, top), (IE1, IN0, top), (IE1, IN1, top), (IE0, IN1, top)], "G8_Coffer", (0, 0, -1))
    m = 0.45
    k = 6
    es = [IE0 + m + (IE1 - IE0 - 2 * m) * i / k for i in range(k + 1)]
    ns = [IN0 + m + (IN1 - IN0 - 2 * m) * j / k for j in range(k + 1)]
    bw, bd = 0.15, 0.24
    for e in es[1:-1]:
        box(mb, e - bw, e + bw, IN0 + m, IN1 - m, top - bd, top, TRIM, 0.015)
    cuts = [IE0 + m] + es[1:-1] + [IE1 - m]
    for n in ns[1:-1]:
        for a, b in zip(cuts, cuts[1:]):
            a2 = a + (bw if a > IE0 + m + 0.01 else 0.0)
            b2 = b - (bw if b < IE1 - m - 0.01 else 0.0)
            box(mb, a2, b2, n - bw, n + bw, top - bd + 0.02, top, TRIM, 0.015)
    for i in range(k):
        for j in range(k):
            ce, cn = (es[i] + es[i + 1]) / 2, (ns[j] + ns[j + 1]) / 2
            p = P(GOLD).to(0.0, top - 0.11).brk().to(0.05, top - 0.1).ovolo(0.07, 0.05, 3).to(0.16, top - 0.03).to(0.17, top)
            lathe(mb, p, 12, ce, cn)


TORCHES = [(-4.6, 14.85), (4.6, 14.85)]


def torch_stand(mb, ce, cn):
    """A cream pedestal, eight-sided, with a gold bowl of coals on it."""
    p = P(TRIM).to(0.3, FL).up(0.12).brk().to(0.24, FL + 0.17).brk().to(0.18, 0.3).up(0.62).brk().to(0.22, 0.98).up(0.06).brk().to(0.26, 1.08).up(0.04).brk().to(0.0, 1.12)
    lathe(mb, p, 8, ce, cn, flat=True, apothem=True)
    bowl = P(GOLD).to(0.08, 1.12).to(0.12, 1.16).ovolo(0.16, 0.18, 4).to(0.3, 1.38).brk().torus(0.025, 0.04, 3).to(0.27, 1.4).brk().to(0.25, 1.36)
    lathe(mb, bowl, 20, ce, cn)
    lathe(mb, P("G8_Dark").to(0.25, 1.36).to(0.0, 1.355), 20, ce, cn)


def flame(name, ce, cn, rng):
    """The fire in a torch's bowl: three tongues, glowing; origin at its foot."""
    mb = MB(name)
    mb.push(lambda e, n, u: to_kit(e, n, u))
    for k, (dx, dy, h, r) in enumerate(((0.0, 0.0, 0.55, 0.13), (0.09, 0.05, 0.36, 0.08), (-0.08, -0.04, 0.4, 0.085))):
        p = P("G8_Flame").to(0.0, 1.355)
        for i in range(1, 8):
            t = i / 8
            p.to(r * sin(pi * min(1.0, t * 1.4)) ** 0.7 * (1 - t) ** 0.6 + 0.004 * (1 - t), 1.355 + h * t)
        p.to(0.0, 1.355 + h + 0.03)
        lathe(mb, p, 10, ce + dx, cn + dy)
    mb.pop()
    return (name, mb, to_kit(ce, cn, 1.355))


def hall_parts():
    rng = rng_for("hall")
    mb = MB("Hall")
    mb.push(lambda e, n, u: to_kit(e, n, u))
    hall_floor(mb, rng)
    carpet(mb, rng)
    dado(mb, rng)
    hall_walls(mb, rng)
    quilting(mb)
    ceiling(mb, rng)
    for ce, cn in TORCHES:
        torch_stand(mb, ce, cn)
    mb.pop()
    parts = [("Hall", mb, (0.0, 0.0, 0.0))]
    for (ce, cn), name in zip(TORCHES, ("FlameW", "FlameE")):
        parts.append(flame(name, ce, cn, rng))
    return parts


# ---------------------------------------------------------------- the throne of rubies

THRONE_N = 14.6
STEP1, STEP2 = FL + 0.15, FL + 0.3


def dais(mb):
    """Two cream marble steps before the niche, the second running into it; a red runner up them from the hall's carpet to the throne."""
    box(mb, -2.5, 2.5, DAIS_N, IN1 + 0.05, 0.0, STEP1, TRIM, 0.012)
    box(mb, -2.0, 2.0, DAIS_N + 0.3, IN1 + NICHE_DEPTH + 0.02, STEP1 - 0.01, STEP2, TRIM, 0.012)
    # The runner, folded over the steps' noses: a gold edge each side.
    o = 0.006
    path = [(DAIS_N - o, FL + 0.01), (DAIS_N - o, STEP1 + o), (DAIS_N + 0.3 - o, STEP1 + o), (DAIS_N + 0.3 - o, STEP2 + o), (14.2, STEP2 + o)]
    bands = [(-0.9, -0.84, GOLD), (-0.84, 0.84, "G8_Carpet"), (0.84, 0.9, GOLD)]
    for e0, e1, m in bands:
        for (n0, z0), (n1, z1) in zip(path, path[1:]):
            hint = (0, 0, 1) if abs(z1 - z0) < 1e-6 else (0, -1, 0)
            oquad(mb, [(e0, n0, z0), (e1, n0, z0), (e1, n1, z1), (e0, n1, z1)], m, hint)
    for e, sx in ((-0.9, -1), (0.9, 1)):
        for (n0, z0), (n1, z1) in zip(path, path[1:]):
            if abs(z1 - z0) < 1e-6:
                base = STEP1 if n1 <= DAIS_N + 0.3 else STEP2
                oquad(mb, [(e, n0, base + 0.0005), (e, n1, base + 0.0005), (e, n1, z1), (e, n0, z0)], "G8_Carpet", (sx, 0, 0))


def gold_band(mb, e0, e1, n0, n1, z0, z1, out=0.012):
    """A thin gold band round a block's sides, mitred at its corners."""
    path_sweep(mb, [(e0, n0), (e1, n0), (e1, n1), (e0, n1)], P(GOLD).to(0.0, z0).brk().to(out, z0).brk().to(out, z1).brk().to(0.0, z1), closed=True)


def ruby_block(mb, e0, e1, n0, n1, z0, z1, cut=0.035):
    """A block cut from ruby: its edges taken off broad, each facet flat."""
    box(mb, e0, e1, n0, n1, z0, z1, RUBY, cut)


def throne(mb):
    """The throne of rubies (book XXIII): a plinth on gold feet, a deep seat, arms ending in round stones in gold, a tall back between two
    posts with gold domes, its field set all over with lozenge-cut rubies in gold, a pointed crest with a great ruby at its head. Faces
    south, down the hall; its seat 0.52 over the dais."""
    c = THRONE_N
    z = STEP2
    # Feet and plinth.
    for e in (-0.84, 0.84):
        for n in (c - 0.47, c + 0.47):
            lathe(mb, P(GOLD).to(0.0, z).to(0.06, z + 0.005).ovolo(0.025, 0.04, 3).to(0.07, z + 0.07).to(0.05, z + 0.085).to(0.0, z + 0.09), 12, e, n)
    zp0, zp1 = z + 0.08, z + 0.24
    ruby_block(mb, -0.95, 0.95, c - 0.55, c + 0.55, zp0, zp1, 0.04)
    gold_band(mb, -0.952, 0.952, c - 0.552, c + 0.552, zp0 + 0.012, zp0 + 0.04)
    gold_band(mb, -0.952, 0.952, c - 0.552, c + 0.552, zp1 - 0.04, zp1 - 0.012)
    # Seat: a deep block, a ruby lozenge in gold on its front between two round stones.
    zs = z + 0.52
    ruby_block(mb, -0.64, 0.64, c - 0.5, c + 0.53, zp1, zs, 0.035)
    mb.push(lambda u, v, w: (u, c - 0.5 - w, v))
    lozenge(mb, 0.0, (zp1 + zs) / 2, 0.24, 0.1, 0.0, 0.05, rim=0.025)
    mb.pop()
    for e in (-0.42, 0.42):
        bezel(mb, (e, c - 0.5, (zp1 + zs) / 2), (0.0, -1.0, 0.0), 0.045, 0.02, GOLD)
        cabochon(mb, (e, c - 0.51, (zp1 + zs) / 2), (0.0, -1.0, 0.0), 0.045, RUBY, tall=0.55)
    # Arms: ruby posts, a gold cap, a great round stone in gold on each front, a gold ball on the front corner.
    za = z + 0.92
    for s in (-1, 1):
        a, b = sorted((s * 0.64, s * 0.96))
        ruby_block(mb, a, b, c - 0.53, c + 0.55, zp1, za, 0.04)
        box(mb, a - 0.02, b + 0.02, c - 0.56, c + 0.35, za, za + 0.035, GOLD, 0.01)
        mid = (a + b) / 2
        bezel(mb, (mid, c - 0.53, z + 0.62), (0.0, -1.0, 0.0), 0.085, 0.03, GOLD)
        brilliant(mb, (mid, c - 0.545, z + 0.62), (0.0, -1.0, 0.0), 0.083, RUBY)
        lathe(mb, P(GOLD).to(0.035, za + 0.035).up(0.03).brk().to(0.0, za + 0.07), 10, mid, c - 0.44)
        ball(mb, (mid, c - 0.44, za + 0.13), 0.07, GOLD, n=14, rings=9)
    # The back: two posts with gold domes, the panel between them up to a pointed crest.
    nb0, nb1 = c + 0.37, c + 0.53
    zb0, zbs, zbt = zs, z + 2.15, z + 2.95
    for s in (-1, 1):
        a, b = sorted((s * 0.64, s * 0.86))
        ruby_block(mb, a, b, nb0 - 0.02, nb1 + 0.02, za, zbs + 0.1, 0.035)
        mid = (a + b) / 2
        box(mb, a - 0.02, b + 0.02, nb0 - 0.04, nb1 + 0.04, zbs + 0.1, zbs + 0.14, GOLD, 0.01)
        dome = P(GOLD).to(0.09, zbs + 0.14).up(0.03).brk()
        for i in range(1, 9):
            t = i / 8
            dome.to(max(0.012, 0.1 * (1 + 0.25 * sin(pi * min(1.0, t * 1.5))) * (1 - t ** 1.6) ** 0.8), zbs + 0.17 + 0.2 * t)
        dome.to(0.0, zbs + 0.45)
        lathe(mb, dome, 16, mid, (nb0 + nb1) / 2)
    outline = arch(1.28, zb0, zbs, zbt, kind="lancet", n=10)
    back_panel(mb, outline, nb0, nb1)
    # The field: lozenge rubies in gold, in a diamond lattice, inside the panel's border.
    mb.push(lambda u, v, w: (u, nb0 - w, v))
    rw, rh = 0.075, 0.105
    k = 0
    zz = zb0 + 0.16
    while zz < zbt - 0.25:
        offs = 0.0 if k % 2 == 0 else 0.13
        x = -0.52 + offs
        while x < 0.53:
            if inside_outline(outline, x, zz, 0.12):
                lozenge(mb, x, zz, rw, rh, 0.0, 0.035, rim=0.018)
            x += 0.26
        zz += 0.13
        k += 1
    mb.pop()
    # The crest's head: a great cabochon in a gold bezel, a gold spike over it.
    top = (0.0, nb0 - 0.01, zbt - 0.2)
    bezel(mb, top, (0.0, -1.0, 0.0), 0.12, 0.04, GOLD, n=20)
    cabochon(mb, (0.0, nb0 - 0.03, zbt - 0.2), (0.0, -1.0, 0.0), 0.118, RUBY, tall=0.6, n=24)
    lathe(mb, P(GOLD).to(0.05, zbt - 0.02).up(0.02).brk().to(0.025, zbt + 0.04).to(0.0, zbt + 0.22), 10, 0.0, (nb0 + nb1) / 2)


def inside_outline(outline, x, z, margin):
    """Whether (x, z) is inside a closed outline by at least margin (by its distance to the edges)."""
    n = len(outline)
    inside = False
    for i in range(n):
        (x0, z0), (x1, z1) = outline[i], outline[(i + 1) % n]
        if (z0 > z) != (z1 > z) and x < x0 + (z - z0) * (x1 - x0) / (z1 - z0):
            inside = not inside
    if not inside:
        return False
    for i in range(n):
        (x0, z0), (x1, z1) = outline[i], outline[(i + 1) % n]
        dx, dz = x1 - x0, z1 - z0
        t = max(0.0, min(1.0, ((x - x0) * dx + (z - z0) * dz) / (dx * dx + dz * dz or 1.0)))
        if (x - x0 - t * dx) ** 2 + (z - z0 - t * dz) ** 2 < margin * margin:
            return False
    return True


def back_panel(mb, outline, n0, n1):
    """The throne's back: a ruby slab of the outline's shape (e, z) from n0 to n1, a gold frame swept round its front edge."""
    front = [(x, n0, zz) for x, zz in outline]
    rear = [(x, n1, zz) for x, zz in outline]
    fan(mb, front, RUBY, (0, -1, 0))
    fan(mb, rear, RUBY, (0, 1, 0))
    m = len(outline)
    for i in range(m):
        j = (i + 1) % m
        (x0, z0), (x1, z1) = outline[i], outline[j]
        oquad(mb, [front[i], front[j], rear[j], rear[i]], RUBY, (z1 - z0, 0, -(x1 - x0)))
    # A gold frame on the front, just inside the edge (outline is counter-clockwise in (e, z); the sweep's offset goes out of it).
    mb.push(lambda u, v, w: (u, n0 - w, v))
    sweep(mb, outline, [(-0.07, 0.0), (-0.07, 0.022), (-0.055, 0.03), (-0.01, 0.03), (0.0, 0.02), (0.0, 0.0)], GOLD, closed=True, smooth=False)
    mb.pop()


def throne_parts():
    dmb = MB("Dais")
    dmb.push(lambda e, n, u: to_kit(e, n, u))
    dais(dmb)
    dmb.pop()
    tmb = MB("Throne")
    tmb.push(lambda e, n, u: to_kit(e, n, u))
    throne(tmb)
    tmb.pop()
    at = to_kit(0.0, THRONE_N, 0.0)
    return [("Dais", dmb, at), ("Throne", tmb, at)]


# ---------------------------------------------------------------- the terrace

RAIL_W, RAIL_S, RAIL_N = -22.6, -3.8, 17.8       # the graybox's rails' middle lines
RAIL_E = -7.6                                     # where the south and north runs end, by the ground
PIER = 0.31


def terrace_floor(mb, rng):
    """Red marble slabs with cream lines, a cream border along the open sides, and a great lozenge inlaid in the middle; nothing where
    the castle stands."""
    bw = 0.8
    w0, s0, n1 = TE0 + bw, TN0 + bw, TN1 - bw
    # Border along the three open sides (the south and north ones to the ground).
    for a, c, d, e in ((TE0, TE1, TN0, s0), (TE0, TE1, n1, TN1), (TE0, w0, s0, n1)):
        oquad(mb, [(a, d, FL), (c, d, FL), (c, e, FL), (a, e, FL)], "G8_Inlay", (0, 0, 1))
    lw = 0.05

    def slabs(x0, x1, y0, y1, nx, ny):
        xs = [x0 + (x1 - x0) * i / nx for i in range(nx + 1)]
        ys = [y0 + (y1 - y0) * j / ny for j in range(ny + 1)]
        for i in range(nx):
            for j in range(ny):
                a = xs[i] + (lw / 2 if i > 0 else 0.0)
                c = xs[i + 1] - (lw / 2 if i < nx - 1 else 0.0)
                d = ys[j] + (lw / 2 if j > 0 else 0.0)
                e = ys[j + 1] - (lw / 2 if j < ny - 1 else 0.0)
                ox, oy = rng.uniform(0, 8), rng.uniform(0, 8)
                q = [(a, d), (c, d), (c, e), (a, e)]
                mb.face([mb.v(x, y, FL) for x, y in q], rng.choice(("G8_Marble_A", "G8_Marble_A", "G8_Marble_B")), uv=[(-x + ox, -y + oy) for x, y in q])
        for j in range(1, ny):
            oquad(mb, [(x0, ys[j] - lw / 2, FL), (x1, ys[j] - lw / 2, FL), (x1, ys[j] + lw / 2, FL), (x0, ys[j] + lw / 2, FL)], "G8_Inlay", (0, 0, 1))
        for i in range(1, nx):
            for j in range(ny):
                d = ys[j] + (lw / 2 if j > 0 else 0.0)
                e = ys[j + 1] - (lw / 2 if j < ny - 1 else 0.0)
                oquad(mb, [(xs[i] - lw / 2, d, FL), (xs[i] + lw / 2, d, FL), (xs[i] + lw / 2, e, FL), (xs[i] - lw / 2, e, FL)], "G8_Inlay", (0, 0, 1))
    slabs(w0, HE0, s0, n1, 7, 10)
    # The strip between the castle's west face and the ground, south and north of it, a cream line on the castle's line.
    oquad(mb, [(HE0, s0, FL), (HE0 + lw, s0, FL), (HE0 + lw, HN0, FL), (HE0, HN0, FL)], "G8_Inlay", (0, 0, 1))
    oquad(mb, [(HE0, HN1, FL), (HE0 + lw, HN1, FL), (HE0 + lw, n1, FL), (HE0, n1, FL)], "G8_Inlay", (0, 0, 1))
    slabs(HE0 + lw, TE1, s0, HN0, 1, 1)
    slabs(HE0 + lw, TE1, HN1, n1, 1, 1)
    # The lozenge in the middle: two outlines and a heart, a little over the slabs.
    ce, cn = (w0 + HE0) / 2, (s0 + n1) / 2
    lozenge_flat(mb, ce, cn, FL + 0.002, 2.1, 3.1, 0.09, "G8_Inlay")
    lozenge_flat(mb, ce, cn, FL + 0.002, 1.5, 2.2, 0.06, "G8_Inlay")
    lozenge_flat(mb, ce, cn, FL + 0.002, 0.36, 0.52, 0.0, "G8_Inlay")


def retaining_wall(mb, rng):
    """The terrace's sides down to the sand: red ashlar, cream quoins at its two outer corners, a cream band at the top."""
    faces = [((TE1, TN1), (TE0, TN1), "N"), ((TE0, TN1), (TE0, TN0), "W"), ((TE0, TN0), (TE1, TN0), "S")]
    for start, end, tag in faces:
        fr, length = side_frame(start, end)
        mb.push(fr)
        holes = []
        if tag in ("N", "W"):
            holes.append((length - 0.75, length, DESERT, -0.3))
        if tag in ("W", "S"):
            holes.append((0.0, 0.75, DESERT, -0.3))
        ashlar(mb, rng, length, DESERT, -0.3, holes, course=(0.44, 0.56), block=(0.8, 1.6), tones=TONES, mortar_mat="G8_Mortar")
        if tag in ("N", "W"):
            quoins(mb, rng, length, 1, DESERT, -0.3, False)
        if tag in ("W", "S"):
            quoins(mb, rng, length, 0, DESERT, -0.3, True)
        mb.pop()
    band = P(TRIM).to(0.0, -0.32).brk().to(0.12, -0.27).brk().to(0.12, -0.04).brk().to(0.03, FL).brk().to(0.0, FL)
    path_sweep(mb, [(TE1, TN1), (TE0, TN1), (TE0, TN0), (TE1, TN0)], band)
    # Its ends by the ground: closed, red.
    for n0, n1 in ((TN0, TN0 + 0.6), (TN1 - 0.6, TN1)):
        oquad(mb, [(TE1, n0, DESERT), (TE1, n1, DESERT), (TE1, n1, FL), (TE1, n0, FL)], "G8_Stone_C", (1, 0, 0))


def balustrade_run(mb, rng, start, end, piers, first_pier=True):
    """A balustrade along a rail line from start to end (east, north), piers at the given distances along it: between them a cream base,
    a red panel pierced with round-headed openings, a cream coping."""
    fr, length = side_frame(start, end)
    mb.push(fr)
    for a, b in zip(piers, piers[1:]):
        x0, x1 = a + PIER - 0.02, b - PIER + 0.02
        box(mb, x0, x1, -0.23, 0.23, 0.004, 0.22, TRIM, 0.02)
        box(mb, x0, x1, -0.25, 0.25, 0.86, 1.0, TRIM, 0.025)
        pierced_panel(mb, x0, x1, 0.22, 0.86, 0.17)
    for i, x in enumerate(piers):
        if i == 0 and not first_pier:
            continue
        # A corner pier's panels on its two outer faces; the others' on both long faces.
        faces = ["-y", "+y"]
        if first_pier and i == 0:
            faces = ["-y", "-x"]
        elif first_pier and i == len(piers) - 1:
            faces = ["-y", "+x"]
        elif i == len(piers) - 1:
            faces = ["-y", "+y", "+x"]
        pier(mb, rng, x, faces)
    mb.pop()


def pierced_panel(mb, x0, x1, z0, z1, half):
    """A red panel from x0 to x1 in its run's frame, `half` either side of the line, with a row of round-headed openings through it."""
    n = max(1, round((x1 - x0) / 0.48))
    c = (x1 - x0) / n
    for i in range(n):
        u0, u1 = x0 + i * c, x0 + (i + 1) * c
        cu = (u0 + u1) / 2
        hole = arch(0.26, z0 + 0.1, z0 + 0.38, z0 + 0.51, kind="round", n=6, cu=cu)
        # The outer face (y = -half, looking -y) and the inner one, mirrored so that both read the hole counter-clockwise.
        mb.push(lambda u, v, w: (u, -(w + half), v))
        wall_with_hole(mb, u0, u1, z0, z1, hole, "G8_Stone_B")
        mb.pop()
        L = x0 + x1
        mb.push(lambda u, v, w, L=L: (L - u, w + half, v))
        wall_with_hole(mb, L - u1, L - u0, z0, z1, [(L - x, z) for x, z in reversed(hole)], "G8_Stone_B")
        mb.pop()
        m = len(hole)
        for k in range(m):
            j = (k + 1) % m
            (xa, za), (xb, zb) = hole[k], hole[j]
            oquad(mb, [(xa, -half, za), (xb, -half, zb), (xb, half, zb), (xa, half, za)], TRIM, (-(zb - za), 0, xb - xa))


def pier(mb, rng, x, faces):
    """A cream pier, a red panel with a ruby on each of the given faces (-y, +y across its run, -x, +x along it), a cap and a gold finial."""
    box(mb, x - PIER, x + PIER, -PIER, PIER, 0.1, 1.2, TRIM, 0.02)
    box(mb, x - PIER - 0.04, x + PIER + 0.04, -PIER - 0.04, PIER + 0.04, 0.0, 0.18, TRIM, 0.02)
    box(mb, x - PIER - 0.05, x + PIER + 0.05, -PIER - 0.05, PIER + 0.05, 1.2, 1.3, TRIM, 0.02)
    box(mb, x - 0.16, x + 0.16, -0.16, 0.16, 1.3, 1.36, TRIM, 0.012)
    frames = {"-y": ((1, 0), (0, -1)), "+y": ((-1, 0), (0, 1)), "+x": ((0, 1), (1, 0)), "-x": ((0, -1), (-1, 0))}
    for f in faces:
        (tx, ty), (nx_, ny_) = frames[f]
        # Face space: u along the face, v up, w out of it (u x v = w).
        mb.push(lambda u, v, w, tx=tx, ty=ty, nx_=nx_, ny_=ny_: (x + u * tx + (PIER + w) * nx_, u * ty + (PIER + w) * ny_, v))
        t = 0.008
        oquad(mb, [(-0.17, 0.32, t), (0.17, 0.32, t), (0.17, 1.02, t), (-0.17, 1.02, t)], "G8_Stone_B", (0, 0, 1))
        oquad(mb, [(-0.17, 0.32, 0.0), (0.17, 0.32, 0.0), (0.17, 0.32, t), (-0.17, 0.32, t)], "G8_Stone_B", (0, -1, 0))
        oquad(mb, [(-0.17, 1.02, 0.0), (0.17, 1.02, 0.0), (0.17, 1.02, t), (-0.17, 1.02, t)], "G8_Stone_B", (0, 1, 0))
        oquad(mb, [(-0.17, 0.32, 0.0), (-0.17, 1.02, 0.0), (-0.17, 1.02, t), (-0.17, 0.32, t)], "G8_Stone_B", (-1, 0, 0))
        oquad(mb, [(0.17, 0.32, 0.0), (0.17, 1.02, 0.0), (0.17, 1.02, t), (0.17, 0.32, t)], "G8_Stone_B", (1, 0, 0))
        lozenge(mb, 0.0, 0.67, 0.07, 0.15, t, 0.03, rim=0.016)
        mb.pop()
    p = P(GOLD).to(0.1, 1.36).up(0.03).brk().to(0.05, 1.42).to(0.045, 1.47).brk()
    for i in range(1, 9):
        a = pi * i / 8
        p.to(0.11 * sin(a) + 0.03 * (1 - i / 8), 1.47 + 0.11 * (1 - cos(a)))
    p.brk().to(0.02, 1.71).to(0.0, 1.9)
    lathe(mb, p, 14, x, 0.0)


def terrace_parts():
    rng = rng_for("terrace")
    mb = MB("Terrace")
    mb.push(lambda e, n, u: to_kit(e, n, u))
    terrace_floor(mb, rng)
    retaining_wall(mb, rng)
    # West: corner to corner, piers every 3.6 m. South and north: from the corner to the ground, every 3.75 m.
    w_len = RAIL_N - RAIL_S
    balustrade_run(mb, rng, (RAIL_W, RAIL_N), (RAIL_W, RAIL_S), [w_len * k / 6 for k in range(7)])
    s_len = RAIL_E - RAIL_W
    # The corner piers are the west run's.
    balustrade_run(mb, rng, (RAIL_W, RAIL_S), (RAIL_E, RAIL_S), [s_len * k / 4 for k in range(5)], first_pier=False)
    balustrade_run(mb, rng, (RAIL_W, RAIL_N), (RAIL_E, RAIL_N), [s_len * k / 4 for k in range(5)], first_pier=False)
    mb.pop()
    return [("Terrace", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- build, look, export

PARTS = {"SM_GlindaCastle": (castle_parts, 2.5), "SM_GlindaHall": (hall_parts, 2.0), "SM_GlindaThrone": (throne_parts, 0.8), "SM_GlindaTerrace": (terrace_parts, 2.0)}


def maps(out):
    """T_G8_Marble: veined marble, grey (mean about 0.85) for the floors' reds to tint; it tiles both ways. Veins: a few thin dark
    lines wandering on a warped diagonal, a fainter web of fine ones, soft clouds."""
    os.makedirs(out, exist_ok=True)
    n = 1024
    y, x = np.mgrid[0:n, 0:n].astype(np.float64) / n
    rng = np.random.default_rng(31)

    def fbm(octaves, base, amp):
        f = np.zeros((n, n))
        a = amp
        for o in range(octaves):
            k = base * 2 ** o
            for _ in range(4):
                fx, fy = rng.integers(-k, k + 1, 2)
                if fx == 0 and fy == 0:
                    fx = k
                f += a * np.cos(tau * (fx * x + fy * y) + rng.uniform(0, tau))
            a *= 0.55
        return f
    warp = fbm(5, 1, 0.22)
    big = np.abs(np.sin(tau * (1 * x + 2 * y) + 6.0 * warp))
    fine = np.abs(np.sin(tau * (3 * x - 2 * y) + 9.0 * fbm(5, 2, 0.2)))
    cloud = fbm(4, 2, 0.05)
    v = 0.9 + cloud - 0.32 * np.exp(-(big / 0.035) ** 2) - 0.1 * np.exp(-(fine / 0.02) ** 2)
    v = np.clip(v, 0.0, 1.0).astype(np.float32)
    rgba = np.dstack([v, v, v, np.ones_like(v)]).astype(np.float32)
    img = bpy.data.images.new("T_G8_Marble", n, n)
    img.pixels.foreach_set(rgba[::-1].ravel())
    img.filepath_raw = os.path.join(out, "T_G8_Marble.png")
    img.file_format = "PNG"
    img.save()
    print("T_G8_Marble mean", float(v.mean()))


# What else stands round a part in its review shots.
CONTEXT = {"SM_GlindaHall": ["SM_GlindaCastle"], "SM_GlindaThrone": ["SM_GlindaCastle", "SM_GlindaHall"], "SM_GlindaTerrace": ["SM_GlindaCastle"]}


def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*LOOK.get(name, (0.5, 0.5, 0.5)), 1)
        b.inputs["Roughness"].default_value = {"G8_Gold": 0.3, "G8_Ruby": 0.05, "G8_Marble_A": 0.15, "G8_Marble_B": 0.15, "G8_Inlay": 0.2}.get(name, 0.8)
        b.inputs["Metallic"].default_value = 1.0 if name == "G8_Gold" else 0.2 if name == "G8_Ruby" else 0.0
        if name == "G8_Flame":
            b.inputs["Emission Color"].default_value = (1.0, 0.55, 0.15, 1)
            b.inputs["Emission Strength"].default_value = 6.0
        out.append(m)
    return out


def build(part, clean=True):
    if clean:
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


VIEWS = {"SM_GlindaCastle": [("concept", K(0.0, -46.0, 4.0), K(0.0, 4.0, 6.0)), ("front", K(-14.0, -22.0, 2.0), K(0.0, 0.0, 5.0)), ("portal", K(3.0, -9.0, 1.7), K(0.0, -0.3, 3.5)),
                             ("tower", K(-14.0, -7.0, 2.0), K(-9.0, -1.0, 8.0)), ("west", K(-20.0, 3.0, 1.7), K(-8.3, 6.4, 3.5)), ("back", K(18.0, 30.0, 6.0), K(0.0, 8.0, 4.0)),
                             ("above", K(-20.0, -30.0, 30.0), K(0.0, 6.0, 4.0)), ("top", K(-6.0, -6.0, 14.0), K(-9.0, -1.0, 12.0)), ("inside", K(5.0, 2.0, 1.7), K(-4.0, 12.0, 3.0))],
         "SM_GlindaHall": [("concept", K(0.0, 2.0, 1.7), K(0.0, 15.0, 2.8)), ("niche", K(1.5, 10.0, 1.7), K(0.0, 15.7, 2.6)), ("west", K(4.0, 9.0, 1.7), K(-7.7, 6.4, 3.0)),
                           ("ceiling", K(0.0, 3.0, 1.6), K(0.0, 9.0, 8.0)), ("corner", K(-4.0, 12.0, 1.7), K(-7.7, 15.7, 4.0)), ("door", K(2.0, 10.0, 1.7), K(0.0, 0.3, 3.0)),
                           ("torch", K(-2.8, 12.6, 1.6), K(-4.6, 14.85, 1.3))],
         "SM_GlindaThrone": [("front", K(0.0, 10.0, 1.6), K(0.0, 14.6, 1.6)), ("q", K(2.6, 11.6, 1.7), K(0.0, 14.6, 1.4)), ("seat", K(-1.2, 12.8, 1.4), K(0.0, 14.4, 0.9)),
                             ("crest", K(0.4, 12.9, 2.2), K(0.0, 14.97, 2.6)), ("side", K(3.5, 14.0, 1.5), K(0.0, 14.7, 1.4)), ("far", K(0.0, 4.0, 1.7), K(0.0, 14.6, 2.0))],
         "SM_GlindaTerrace": [("concept", K(-10.0, 7.0, 1.7), K(-23.0, 7.0, 0.8)), ("rail", K(-19.5, 2.0, 1.6), K(-22.6, 4.5, 0.7)), ("corner", K(-18.0, 13.0, 1.7), K(-22.6, 17.8, 0.6)),
                              ("desert", K(-36.0, -12.0, 1.0), K(-16.0, 4.0, -0.5)), ("above", K(-4.0, -12.0, 14.0), K(-15.0, 7.0, 0.0)), ("arch", K(-17.0, 6.4, 1.7), K(-8.3, 6.4, 2.5)),
                              ("south", K(-10.0, -12.0, 1.0), K(-14.0, -4.0, 0.0))]}


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=300, location=(0.0, 0.0, -2.5 if part == "SM_GlindaTerrace" else 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.45, 0.16, 0.1, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.25, 0.45, 0.9), horizon=(0.85, 0.75, 0.6), strength=1.0)
    B.sun(azimuth_deg=230, elevation_deg=32, energy=3.6)
    if part != "SM_GlindaCastle":
        # Inside: a soft light under the ceiling, as the torches and the open arch would give.
        ld = bpy.data.lights.new("HallFill", "AREA")
        ld.energy, ld.size = 2600.0, 9.0
        lo = bpy.data.objects.new("HallFill", ld)
        lo.location = K(0.0, 8.0, 7.6)
        bpy.context.scene.collection.objects.link(lo)
    only = os.environ.get("G8_VIEWS")
    for tag, eye, target in VIEWS[part]:
        if only and tag not in only.split(","):
            continue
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
    if "--maps" in args:
        maps(args[args.index("--maps") + 1])
    for part in PARTS:
        if only and part not in only:
            continue
        if "--out" in args:
            export(build(part), args[args.index("--out") + 1], part)
        if "--sheet" in args:
            obs = build(part)
            for extra in CONTEXT.get(part, []):
                build(extra, clean=False)
            shoot(obs, args[args.index("--sheet") + 1], part)
