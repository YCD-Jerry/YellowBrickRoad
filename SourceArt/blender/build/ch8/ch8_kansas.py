"""Chapter 8's Kansas (book XXIV): "the new farm-house Uncle Henry built after the cyclone had carried away the old one", the barn
where he is milking the cows, and the barnyard's fence. Newer and sturdier than the prologue's one-room house (house_build.py),
built by the same man: plain and square, but painted, on a stone footing, with a gable over the door, shutters and a stoop.

Sizes and places are Ch8Builder's graybox (BuildCh8Kansas); origins on the ground, fronts to the south (kit +y = Unity -z):
  SM_NewFarmhouse  at K(0, 0): 8 x 7, walls to 3.1 m, ridge 5.2 m, chimney to 6.3 m. Objects House; Door (origin on its hinge,
                   Unity x -0.48; it swings in with a negative turn about Unity y); WindowGlass (every pane, for the lit swap).
                   The stoop's steps end at Unity z -5.26, just short of Ch8's HomeDoor spot (z -5.3).
  SM_Barn          at K(19, 6): 9 x 7, a gambrel roof 6.5 m high, cupola to 8 m; its gable and sliding doors face the barnyard.
  SM_BarnFence     at K(19, 6) too: the barnyard's three runs, the gap to the west towards the house.
Kit z is up; kit (x, y, z) is Unity (-x, z, -y).
Run: blender -b --factory-startup --python ch8_kansas.py -- [--out <folder>] [--sheet <folder>] [--maps <folder>] [--only A,B]
"""
import os
import random
import sys
from math import cos, pi, radians, sin, tan, tau

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ch7_shapes  # the kit's paths
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ch7_shapes import MB, cuboid, frame, tube, circle

SLOTS = ["K8_Clapboard", "K8_Trim", "K8_Shingle", "K8_Stone", "K8_Brick", "K8_Door", "K8_Glass", "K8_Inside", "K8_Deck", "K8_Iron",
         "K8_Tin", "K8_BarnRed", "K8_BarnTrim", "K8_Fence", "K8_Hay", "K8_Dark"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
# The look-dev's colours (linear); Ch8PropArt.cs has the same.
LOOK = {"K8_Clapboard": (0.7, 0.67, 0.6), "K8_Trim": (0.8, 0.78, 0.72), "K8_Shingle": (0.3, 0.27, 0.24), "K8_Stone": (0.42, 0.39, 0.34),
        "K8_Brick": (0.42, 0.17, 0.11), "K8_Door": (0.16, 0.25, 0.19), "K8_Glass": (0.05, 0.06, 0.07), "K8_Inside": (0.05, 0.045, 0.04),
        "K8_Deck": (0.5, 0.42, 0.32), "K8_Iron": (0.06, 0.06, 0.06), "K8_Tin": (0.36, 0.37, 0.37), "K8_BarnRed": (0.36, 0.11, 0.07),
        "K8_BarnTrim": (0.7, 0.68, 0.62), "K8_Fence": (0.42, 0.38, 0.33), "K8_Hay": (0.52, 0.42, 0.22), "K8_Dark": (0.02, 0.018, 0.016)}
GRAINED = {"K8_Clapboard", "K8_Trim", "K8_Shingle", "K8_Deck", "K8_Door", "K8_BarnRed", "K8_BarnTrim", "K8_Fence"}


def quad(mb, pts, mat):
    mb.face([mb.v(*p) for p in pts], mat)


def oquad(mb, pts, mat, n):
    """A flat polygon turned to face along n (in the same frame as its points)."""
    p = [Vector(q) for q in pts]
    if (p[1] - p[0]).cross(p[2] - p[0]).dot(Vector(n)) < 0:
        pts = list(reversed(pts))
    mb.face([mb.v(*q) for q in pts], mat)


def box(mb, x0, x1, y0, y1, z0, z1, mat, bevel=0.0):
    """cuboid() with its corners in any order."""
    (x0, x1), (y0, y1), (z0, z1) = sorted((x0, x1)), sorted((y0, y1)), sorted((z0, z1))
    cuboid(mb, x0, x1, y0, y1, z0, z1, mat, min(bevel, 0.45 * min(x1 - x0, y1 - y0, z1 - z0)))


def slab(mb, x0, x1, y0, y1, z0, zt0, zt1, mat):
    """A board standing in a wall's frame, its top cut along a roof line, from zt0 over x0 to zt1 over x1."""
    oquad(mb, [(x0, y0, z0), (x1, y0, z0), (x1, y0, zt1), (x0, y0, zt0)], mat, (0, -1, 0))
    oquad(mb, [(x0, y1, z0), (x1, y1, z0), (x1, y1, zt1), (x0, y1, zt0)], mat, (0, 1, 0))
    oquad(mb, [(x0, y0, z0), (x0, y1, z0), (x0, y1, zt0), (x0, y0, zt0)], mat, (-1, 0, 0))
    oquad(mb, [(x1, y0, z0), (x1, y1, z0), (x1, y1, zt1), (x1, y0, zt1)], mat, (1, 0, 0))
    oquad(mb, [(x0, y0, zt0), (x1, y0, zt1), (x1, y1, zt1), (x0, y1, zt0)], mat, (0, 0, 1))


def gable_backing(mb, cx, half_at, z0, z1, holes, mat, y=0.0):
    """A board behind a gable in a wall's frame (facing -y), from z0 up to z1, half_at(z) wide each side of cx, with holes
    (x0, x1, z0, z1) left open for the windows in it."""
    cuts = sorted({z0, z1} | {h for hole in holes for h in hole[2:] if z0 < h < z1})
    for za, zb in zip(cuts, cuts[1:]):
        ha, hb = half_at(za), half_at(zb)
        pieces = [((cx - ha, cx - hb), (cx + ha, cx + hb))]
        for hx0, hx1, hz0, hz1 in holes:
            if hz0 <= za and hz1 >= zb:
                new = []
                for (la, lb), (ra, rb) in pieces:
                    if hx0 > max(la, lb):
                        new.append(((la, lb), (hx0, hx0)))
                    if hx1 < min(ra, rb):
                        new.append(((hx1, hx1), (ra, rb)))
                pieces = new
        for (la, lb), (ra, rb) in pieces:
            pts = [(la, y, za), (ra, y, za), (rb, y, zb), (lb, y, zb)]
            if abs(rb - lb) < 1e-4:
                pts = pts[:3]
            oquad(mb, pts, mat, (0, -1, 0))


def barge(mb, eave, apex, outward, mat, depth=0.2, over=0.06, thick=0.05):
    """A barge board in a gable's plane, from the eave up to the apex, where it is cut plumb to meet its fellow; its face looks
    `outward`, it stands `over` above the roof line and hangs `depth` below it."""
    e, a, o = Vector(eave), Vector(apex), Vector(outward).normalized()
    d = (a - e).normalized()
    up = o.cross(d)
    if up.z < 0:
        up = -up
    h = a - e
    h.z = 0.0
    run = h.length
    h.normalize()

    def plumb(k):
        return e + up * k + d * ((run - k * up.dot(h)) / d.dot(h))
    pts = [e - up * depth, e + up * over, plumb(over), plumb(-depth)]
    back = [p - o * thick for p in pts]
    oquad(mb, pts, mat, o)
    oquad(mb, back, mat, -o)
    for (i, j), n in zip(((0, 1), (1, 2), (2, 3), (3, 0)), (-d, up, h, -up)):
        oquad(mb, [pts[i], pts[j], back[j], back[i]], mat, n)


def cut(z0, z1, holes):
    """The parts of [z0, z1] outside the holes (z ranges)."""
    segs = [(z0, z1)]
    for h0, h1 in holes:
        new = []
        for a, b in segs:
            if h1 <= a or h0 >= b:
                new.append((a, b))
                continue
            if h0 > a:
                new.append((a, h0))
            if h1 < b:
                new.append((h1, b))
        segs = new
    return segs


# ---------------------------------------------------------------- walls of lapped boards, round their openings

def clapboard_wall(mb, rng, length, height, openings, mat, reveal=0.165, z0=0.0, gable=None):
    """A wall in its own frame: x along it (0..length), z up from z0, its face at y = 0 looking -y. Courses of lapped boards, each a
    tilted board with its lower edge standing proud, broken round each opening (x0, x1, z0, z1). gable: (peak x, peak z, z where the
    slopes start) cuts the courses at the roof's slopes, with a board behind so that the cut ends show nothing through."""
    if gable:
        px, pz, zs = gable
        gable_backing(mb, px, lambda zz: (pz - zz) / (pz - zs) * px, zs, pz, [o for o in openings if o[2] >= zs - 0.2], "K8_Trim", y=0.002)
    z = z0
    while z < height - 0.01:
        top = min(z + reveal, height)
        if gable and z >= gable[1]:
            break
        spans = [(0.0, length)]
        for ox0, ox1, oz0, oz1 in openings:
            if z < oz1 and top > oz0:
                new = []
                for a, b in spans:
                    if ox1 <= a or ox0 >= b:
                        new.append((a, b))
                        continue
                    if ox0 > a:
                        new.append((a, ox0))
                    if ox1 < b:
                        new.append((ox1, b))
                spans = new
        for a, b in spans:
            if gable:
                px, pz, zs = gable
                if top > zs:
                    half = (pz - top) / (pz - zs) * px
                    a, b = max(a, px - half), min(b, px + half)
                    if b - a < 0.05:
                        continue
            proud = 0.024 + rng.uniform(-0.002, 0.002)
            sag = rng.uniform(-0.0015, 0.0015)
            # Face, from the proud lower edge up to the flush top; the lower lip; the ends.
            oquad(mb, [(a, -proud, z), (b, -proud + sag, z), (b, -0.004, top), (a, -0.004, top)], mat, (0, -1, 0))
            oquad(mb, [(a, 0.0, z), (b, 0.0, z), (b, -proud + sag, z), (a, -proud, z)], mat, (0, 0, -1))
            oquad(mb, [(a, 0.0, z), (a, -proud, z), (a, -0.004, top), (a, 0.0, top)], mat, (-1, 0, 0))
            oquad(mb, [(b, -proud + sag, z), (b, 0.0, z), (b, 0.0, top), (b, -0.004, top)], mat, (1, 0, 0))
        z = top


def trim_frame(mb, x0, x1, z0, z1, mat, w=0.1, proud=0.035, sill=True, head=True):
    """Casing round an opening in a wall's frame (face at y = 0, looking -y), with a sill and a head cap."""
    box(mb, x0 - w, x0, -proud, 0.0, z0, z1, mat, 0.004)
    box(mb, x1, x1 + w, -proud, 0.0, z0, z1, mat, 0.004)
    box(mb, x0 - w, x1 + w, -proud, 0.0, z1, z1 + w, mat, 0.004)
    if head:
        box(mb, x0 - w - 0.03, x1 + w + 0.03, -proud - 0.03, 0.0, z1 + w, z1 + w + 0.035, mat, 0.006)
    if sill:
        box(mb, x0 - w - 0.04, x1 + w + 0.04, -proud - 0.05, 0.0, z0 - 0.045, z0, mat, 0.006)
        box(mb, x0 - w, x1 + w, -proud, 0.0, z0 - 0.12, z0 - 0.045, mat, 0.004)


def reveal_box(mb, x0, x1, z0, z1, depth, mat):
    """The opening's sides into the wall."""
    oquad(mb, [(x0, 0.0, z0), (x0, 0.0, z1), (x0, depth, z1), (x0, depth, z0)], mat, (1, 0, 0))
    oquad(mb, [(x1, 0.0, z1), (x1, 0.0, z0), (x1, depth, z0), (x1, depth, z1)], mat, (-1, 0, 0))
    oquad(mb, [(x0, 0.0, z1), (x1, 0.0, z1), (x1, depth, z1), (x0, depth, z1)], mat, (0, 0, -1))
    oquad(mb, [(x1, 0.0, z0), (x0, 0.0, z0), (x0, depth, z0), (x1, depth, z0)], mat, (0, 0, 1))


def sash_window(mb, glass, x0, x1, z0, z1, depth=0.09, frame_mat="K8_Trim", panes=(2, 2)):
    """Two sashes, the top one outside the bottom, each with its muntins; the panes go on `glass` (a separate builder)."""
    mid = (z0 + z1) / 2
    for zz0, zz1, y in ((mid - 0.02, z1, depth - 0.02), (z0, mid + 0.02, depth + 0.02)):
        f = 0.045
        box(mb, x0, x1, y - 0.02, y + 0.02, zz0, zz0 + f, frame_mat, 0.003)
        box(mb, x0, x1, y - 0.02, y + 0.02, zz1 - f, zz1, frame_mat, 0.003)
        box(mb, x0, x0 + f, y - 0.02, y + 0.02, zz0 + f, zz1 - f, frame_mat, 0.003)
        box(mb, x1 - f, x1, y - 0.02, y + 0.02, zz0 + f, zz1 - f, frame_mat, 0.003)
        for c in range(1, panes[0]):
            xm = x0 + (x1 - x0) * c / panes[0]
            box(mb, xm - 0.012, xm + 0.012, y - 0.014, y + 0.014, zz0 + f, zz1 - f, frame_mat, 0.002)
        oquad(glass, [(x0 + f, y, zz0 + f), (x1 - f, y, zz0 + f), (x1 - f, y, zz1 - f), (x0 + f, y, zz1 - f)], "K8_Glass", (0, -1, 0))
    # Behind the glass, the dark of the room.
    oquad(mb, [(x0, depth + 0.12, z0), (x1, depth + 0.12, z0), (x1, depth + 0.12, z1), (x0, depth + 0.12, z1)], "K8_Inside", (0, -1, 0))


def shutter_pair(mb, x0, x1, z0, z1, mat="K8_Door", trim=0.1):
    """Louvred shutters, folded back beside a window's casing, standing a little off the clapboards."""
    sw = (x1 - x0) / 2 + 0.02
    y0, y1 = -0.075, -0.04
    st, rl = 0.055, 0.07
    zm = (z0 + z1) / 2
    for a in (x0 - trim - 0.025 - sw, x1 + trim + 0.025):
        b = a + sw
        box(mb, a, a + st, y0, y1, z0, z1, mat, 0.004)
        box(mb, b - st, b, y0, y1, z0, z1, mat, 0.004)
        for r0, r1 in ((z0, z0 + rl), (zm - rl / 2, zm + rl / 2), (z1 - rl, z1)):
            box(mb, a + st, b - st, y0 + 0.004, y1 - 0.004, r0, r1, mat, 0.003)
        oquad(mb, [(a + st, -0.045, z0), (b - st, -0.045, z0), (b - st, -0.045, z1), (a + st, -0.045, z1)], "K8_Dark", (0, -1, 0))
        for p0, p1 in ((z0 + rl, zm - rl / 2), (zm + rl / 2, z1 - rl)):
            k = int((p1 - p0) / 0.042)
            for i in range(k):
                zz = p0 + (i + 0.5) * (p1 - p0) / k
                pts = [(a + st, -0.07, zz - 0.02), (b - st, -0.07, zz - 0.02), (b - st, -0.049, zz + 0.02), (a + st, -0.049, zz + 0.02)]
                oquad(mb, pts, mat, (0, -1, 2))
                oquad(mb, [(u, v + 0.003, w) for u, v, w in pts], mat, (0, 1, -2))


def scale_gable(mb, rng, cx, half, z0, mat, opening=None, hole=None, exposure=0.125, width=0.15, ext=0.06):
    """Fish-scale shingles over a 45-degree gable in a wall's frame (face at y = 0, looking -y), centred on cx from z0 up; each row
    tucks under the next, so the round butts show the row beneath between them. No shingles in `hole`, no board behind in `opening`."""
    peak = z0 + half
    gable_backing(mb, cx, lambda zz: peak - zz, z0, peak, [opening] if opening else [], "K8_Trim")
    z, r = z0, 0
    while True:
        top = z + exposure
        hw = peak - top
        if hw < 0.05:
            break
        x = cx - hw - (width * 0.5 if r % 2 else 0.0)
        while x < cx + hw - 0.02:
            a, b = max(x, cx - hw), min(x + width, cx + hw)
            inside = hole and b > hole[0] and a < hole[1] and top + ext > hole[2] and z < hole[3]
            if b - a > 0.03 and not inside:
                p = 0.018 + rng.uniform(-0.002, 0.002)
                zb = z

                def y(zz):
                    return -p + (zz - zb) / (exposure + ext) * (p - 0.002)
                if b - a > width * 0.9:
                    w = b - a
                    butt = [(a, z + 0.05), (a + w * 0.2, z + 0.014), ((a + b) / 2, z), (b - w * 0.2, z + 0.014), (b, z + 0.05)]
                else:
                    butt = [(a, z), (b, z)]
                oquad(mb, [(u, y(v), v) for u, v in butt] + [(b, y(top + ext), top + ext), (a, y(top + ext), top + ext)], mat, (0, -1, 0))
                for (u0, v0), (u1, v1) in zip(butt, butt[1:]):
                    oquad(mb, [(u0, 0.0, v0), (u1, 0.0, v1), (u1, y(v1), v1), (u0, y(v0), v0)], mat, (v1 - v0, 0, -(u1 - u0)))
            x += width
        z, r = top, r + 1


# ---------------------------------------------------------------- roofs of wooden shingles

def shingle_plane(mb, rng, a, b, c, mat, exposure=0.17, overhang=0.04, keep=None, under=None):
    """Shingles over the parallelogram from edge a-b (the eave) up to c (a's side, at the top): rows from the eave up, each butt
    proud of the row above, staggered, random widths, a little out of line; the deck under them, and under that (`under`) the
    boards one sees from below. keep(point) leaves out what another roof covers: then the deck is laid in cells too."""
    a, b, c = Vector(a), Vector(b), Vector(c)
    along, up = b - a, c - a
    L, H = along.length, up.length
    ex, ey = along.normalized(), up.normalized()
    n = ex.cross(ey).normalized()
    if n.z < 0:
        n = -n
    deck = 0.025

    def P(u, v, t=0.0):
        return a + ex * u + ey * v + n * t
    ok = (lambda u, v: keep(P(u, v))) if keep else (lambda u, v: True)
    nu = max(1, round(L / 0.5)) if keep else 1
    nv = max(1, round(H / exposure)) if keep else 1
    for i in range(nu):
        for j in range(nv):
            u0, u1, v0, v1 = L * i / nu, L * (i + 1) / nu, H * j / nv, H * (j + 1) / nv
            if not ok((u0 + u1) / 2, (v0 + v1) / 2):
                continue
            oquad(mb, [P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)], mat, n)
            if under:
                oquad(mb, [P(u0, v0, -0.02), P(u1, v0, -0.02), P(u1, v1, -0.02), P(u0, v1, -0.02)], under, -n)
    r = 0
    while r * exposure < H - 0.02:
        s0 = r * exposure - (overhang if r == 0 else 0.0)
        s1 = min(H, (r + 1.15) * exposure)
        x = -rng.uniform(0.0, 0.2)
        while x < L:
            x1 = min(x + rng.uniform(0.11, 0.3), L)
            x0, x = x, max(x, 0.0)
            if x1 - x > 0.03 and ok((x + x1) / 2, (r + 0.5) * exposure):
                g = 0.008 if x0 == x else 0.0
                t0 = deck + 0.011 + 0.003 * (r % 2) + rng.uniform(-0.002, 0.004)
                t1 = deck + 0.001
                k = rng.uniform(-0.01, 0.01)
                oquad(mb, [P(x + g, s0 + k, t0), P(x1, s0 - k, t0), P(x1, s1, t1), P(x + g, s1, t1)], mat, n)
                oquad(mb, [P(x + g, s0 + k, deck), P(x1, s0 - k, deck), P(x1, s0 - k, t0), P(x + g, s0 + k, t0)], mat, -ey)
                if r == 0:
                    oquad(mb, [P(x + g, s0 + k, deck), P(x1, s0 - k, deck), P(x1, 0.0, deck), P(x + g, 0.0, deck)], mat, -n)
            x = x1
        r += 1
    return n


def brick_stack(mb, rng, cx, cy, w, d, z0, z1, mat):
    """A chimney of bricks, each course one brick high, the mortar lines cut in; a cap course on top, the flue dark."""
    course = 0.068
    box(mb, cx - w / 2 + 0.008, cx + w / 2 - 0.008, cy - d / 2 + 0.008, cy + d / 2 - 0.008, z0, z1, "K8_Stone")
    z, k = z0, 0
    while z < z1 - 0.01:
        top = min(z1, z + course)
        off = 0.1 if k % 2 else 0.0
        for side in range(4):
            length = w if side % 2 == 0 else d
            u = -length / 2 - off
            while u < length / 2:
                u0, u1 = max(u, -length / 2), min(u + 0.2, length / 2)
                if u1 - u0 > 0.02:
                    if side == 0:
                        box(mb, cx + u0 + 0.005, cx + u1 - 0.005, cy + d / 2, cy + d / 2 + 0.012, z + 0.006, top - 0.006, mat, 0.002)
                    elif side == 2:
                        box(mb, cx + u0 + 0.005, cx + u1 - 0.005, cy - d / 2 - 0.012, cy - d / 2, z + 0.006, top - 0.006, mat, 0.002)
                    elif side == 1:
                        box(mb, cx + w / 2, cx + w / 2 + 0.012, cy + u0 + 0.005, cy + u1 - 0.005, z + 0.006, top - 0.006, mat, 0.002)
                    else:
                        box(mb, cx - w / 2 - 0.012, cx - w / 2, cy + u0 + 0.005, cy + u1 - 0.005, z + 0.006, top - 0.006, mat, 0.002)
                u = u1
        z, k = top, k + 1
    box(mb, cx - w / 2 - 0.05, cx + w / 2 + 0.05, cy - d / 2 - 0.05, cy + d / 2 + 0.05, z1, z1 + 0.09, mat, 0.008)
    oquad(mb, [(cx - w / 2 + 0.08, cy - d / 2 + 0.08, z1 + 0.091), (cx + w / 2 - 0.08, cy - d / 2 + 0.08, z1 + 0.091),
               (cx + w / 2 - 0.08, cy + d / 2 - 0.08, z1 + 0.091), (cx - w / 2 + 0.08, cy + d / 2 - 0.08, z1 + 0.091)], "K8_Dark", (0, 0, 1))


def fieldstone(mb, rng, length, z0, z1, mat, depth=0.3):
    """A footing of rough fieldstones laid in courses, in a wall's frame (x along, its face at y = 0 looking -y), the core behind."""
    z = z0
    while z < z1 - 0.02:
        h = min(z1 - z, rng.uniform(0.12, 0.2))
        x = -0.04
        while x < length + 0.04 - 0.02:
            w = min(length + 0.04 - x, rng.uniform(0.22, 0.5))
            p = rng.uniform(0.03, 0.05)
            box(mb, x + 0.008, x + w - 0.008, -p, 0.0, z + 0.008, z + h - 0.008, mat, min(0.018, p * 0.4))
            x += w
        z += h
    box(mb, 0.0, length, 0.0, depth, z0, z1, mat)


def around(hx, hy):
    """A rectangle's sides walked with the outside on the right (clockwise from above), so each side's frame looks out along -y."""
    return [((hx, hy), (-hx, hy)), ((-hx, hy), (-hx, -hy)), ((-hx, -hy), (hx, -hy)), ((hx, -hy), (hx, hy))]


def side_frame(start, end):
    a, b = Vector((*start, 0.0)), Vector((*end, 0.0))
    return frame(tuple(a), (0.0, 0.0, 1.0), tuple((b - a).normalized())), (b - a).length


# ---------------------------------------------------------------- the farmhouse

HX, HY = 4.0, 3.5          # the body's half width and depth
FLOOR = 0.42               # on its stone footing
PLATE = 3.1                # top of the walls
PITCH = radians(31.0)
T = tan(PITCH)
EAVE_OUT, RAKE_OUT = 0.38, 0.3
RIDGE = PLATE + HY * T
RUN = HY + EAVE_OUT
EAVE_Z = PLATE - EAVE_OUT * T
LIFT = 0.06                # the roof planes over the rafters' line
DOOR_W, DOOR_H = 1.0, 2.12
WIN_W, WIN_H, SILL = 0.9, 1.34, FLOOR + 0.62
CG, CG_OUT, CG_FRONT = 1.5, 0.2, 0.35      # the gable over the door: half width, its eaves, its overhang in front
STOOP = 1.2


def main_z(y):
    return RIDGE + LIFT - abs(y) * T


def cross_z(x):
    return PLATE + LIFT + CG - abs(x)


def wall(mb, glass, rng, start, end, windows, door=None, gable=None, shutters=(), height=PLATE, cross=False):
    """One side of the house, walked with the outside on the right: its clapboards, water table, casings, sashes and shutters."""
    fr, length = side_frame(start, end)
    mb.push(fr)
    glass.push(fr)
    # The clapboards stop 2 cm in under the casings, so that their cut ends never lie in a casing's own faces.
    under = [(x0 - 0.02, x1 + 0.02, z0, z1) for x0, x1, z0, z1 in list(windows) + ([door] if door else [])]
    clapboard_wall(mb, rng, length, height, under, "K8_Clapboard", z0=FLOOR + 0.12, gable=gable)
    for a, b in ([(-0.02, door[0] - 0.1), (door[1] + 0.1, length + 0.02)] if door else [(-0.02, length + 0.02)]):
        box(mb, a, b, -0.04, 0.0, FLOOR, FLOOR + 0.12, "K8_Trim", 0.006)
    for i, (x0, x1, z0, z1) in enumerate(windows):
        trim_frame(mb, x0, x1, z0, z1, "K8_Trim")
        reveal_box(mb, x0, x1, z0, z1, 0.1, "K8_Trim")
        sash_window(mb, glass, x0, x1, z0, z1, panes=(2, 2) if x1 - x0 > 0.7 else (1, 1))
        if i in shutters:
            shutter_pair(mb, x0, x1, z0, z1)
    if door:
        x0, x1, z0, z1 = door
        trim_frame(mb, x0, x1, z0, z1, "K8_Trim", sill=False)
        reveal_box(mb, x0, x1, z0, z1, 0.14, "K8_Trim")
    if cross:
        # The gable over the door, in fish-scale shingles, with its own little window.
        cx = length / 2
        gw = (cx - 0.25, cx + 0.25, PLATE + LIFT + 0.14, PLATE + LIFT + 0.86)
        scale_gable(mb, rng, cx, CG, PLATE + LIFT, "K8_Clapboard", opening=gw, hole=(gw[0] - 0.14, gw[1] + 0.14, gw[2] - 0.18, gw[3] + 0.15))
        trim_frame(mb, *gw, "K8_Trim", w=0.09)
        reveal_box(mb, *gw, 0.1, "K8_Trim")
        sash_window(mb, glass, *gw, panes=(1, 1))
    glass.pop()
    mb.pop()


def farmhouse_parts():
    rng = random.Random(24)
    house, glass, door = MB("House"), MB("WindowGlass"), MB("Door")
    # The stone footing under the walls, a little proud of them.
    for start, end in around(HX, HY):
        fr, length = side_frame(start, end)
        house.push(fr)
        fieldstone(house, rng, length, -0.02, FLOOR, "K8_Stone")
        house.pop()
    # Walls: the front (door, two windows and the gable over the door), the back (two windows), the gable ends (one window and one
    # in the gable). Window places are along each side as it is walked.
    pair = [(HX - 2.45 - WIN_W / 2, HX - 2.45 + WIN_W / 2), (HX + 2.45 - WIN_W / 2, HX + 2.45 + WIN_W / 2)]
    two = [(a, b, SILL, SILL + WIN_H) for a, b in pair]
    wall(house, glass, rng, (HX, HY), (-HX, HY), two, door=(HX - DOOR_W / 2, HX + DOOR_W / 2, FLOOR, FLOOR + DOOR_H), shutters=(0, 1), cross=True)
    wall(house, glass, rng, (-HX, -HY), (HX, -HY), two, shutters=(0, 1))
    ends = [(HY - WIN_W / 2, HY + WIN_W / 2, SILL, SILL + WIN_H), (HY - 0.3, HY + 0.3, PLATE + 0.55, PLATE + 1.15)]
    for start, end in (((HX, -HY), (HX, HY)), ((-HX, HY), (-HX, -HY))):
        wall(house, glass, rng, start, end, ends, gable=(HY, RIDGE + LIFT - 0.02, PLATE), shutters=(0,), height=RIDGE + LIFT)
    # Corner boards, and the frieze under the eaves (across the front, under the gable too).
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(house, sx * (HX + 0.048), sx * (HX - 0.07), sy * (HY + 0.048), sy * (HY - 0.07), FLOOR, PLATE + LIFT, "K8_Trim", 0.006)
        box(house, -HX - 0.04, HX + 0.04, sx * (HY + 0.045), sx * (HY - 0.04), PLATE - 0.22, PLATE + LIFT, "K8_Trim", 0.004)
    # The inside: dark, so that the door and the windows look into a room.
    ix, iy, top = HX - 0.2, HY - 0.2, PLATE - 0.15
    oquad(house, [(-ix, -iy, FLOOR), (ix, -iy, FLOOR), (ix, iy, FLOOR), (-ix, iy, FLOOR)], "K8_Inside", (0, 0, 1))
    oquad(house, [(-ix, -iy, top), (ix, -iy, top), (ix, iy, top), (-ix, iy, top)], "K8_Inside", (0, 0, -1))
    for (x0, y0), (x1, y1) in around(ix, iy):
        oquad(house, [(x0, y0, FLOOR), (x1, y1, FLOOR), (x1, y1, top), (x0, y0, top)], "K8_Inside", (-(x0 + x1), -(y0 + y1), 0))

    # The roof: two slopes of shingles; the gable over the door cuts into the front one, a tin valley each side where they meet.
    def front_keep(p):
        return not (abs(p.x) < CG + CG_OUT + 0.02 and p.z < cross_z(p.x) + 0.03 and p.y > 0.6)

    def cross_keep(p):
        return p.y > RUN or p.z > main_z(p.y) - 0.01
    for sy in (1, -1):
        a = (-HX - RAKE_OUT, sy * RUN, EAVE_Z + LIFT)
        b = (HX + RAKE_OUT, sy * RUN, EAVE_Z + LIFT)
        shingle_plane(house, rng, a, b, (-HX - RAKE_OUT, 0.0, RIDGE + LIFT), "K8_Shingle", keep=front_keep if sy > 0 else None, under="K8_Trim")
        # Fascia along the eave, broken by the gable over the door.
        runs = [(-HX - RAKE_OUT + 0.02, -CG - CG_OUT), (CG + CG_OUT, HX + RAKE_OUT - 0.02)] if sy > 0 else [(-HX - RAKE_OUT + 0.02, HX + RAKE_OUT - 0.02)]
        for x0, x1 in runs:
            box(house, x0, x1, sy * RUN, sy * (RUN - 0.03), EAVE_Z + LIFT - 0.16, EAVE_Z + LIFT + 0.03, "K8_Trim", 0.004)
        for sx in (-1, 1):
            barge(house, (sx * (HX + RAKE_OUT), sy * (RUN + 0.02), EAVE_Z + LIFT - 0.012), (sx * (HX + RAKE_OUT), 0.0, RIDGE + LIFT), (sx, 0, 0), "K8_Trim")
    for sx in (-1, 1):
        ea = (sx * (CG + CG_OUT), HY + CG_FRONT, PLATE + LIFT - CG_OUT)
        shingle_plane(house, rng, ea, (sx * (CG + CG_OUT), 0.7, PLATE + LIFT - CG_OUT), (0.0, HY + CG_FRONT, PLATE + LIFT + CG), "K8_Shingle", keep=cross_keep, under="K8_Trim")
        barge(house, (sx * (CG + CG_OUT + 0.02), HY + CG_FRONT, PLATE + LIFT - CG_OUT - 0.02), (0.0, HY + CG_FRONT, PLATE + LIFT + CG), (0, 1, 0), "K8_Trim", depth=0.18)
        # The valley: where the two roofs meet, from the front eave up to where the little ridge runs into the big roof.
        v0 = Vector((sx * (CG + CG_OUT), HY + CG_OUT / T, PLATE + LIFT - CG_OUT))
        v1 = Vector((0.0, HY - CG / T, PLATE + LIFT + CG))
        line = v1 - v0
        for nn, toward in ((Vector((0.0, sin(PITCH), cos(PITCH))), Vector((sx, 0.0, 0.0))), (Vector((sx * 0.7071, 0.0, 0.7071)), Vector((0.0, 1.0, 0.0)))):
            d = nn.cross(line).normalized()
            if d.dot(toward) < 0:
                d = -d
            lift = nn * 0.048
            oquad(house, [v0 + lift, v1 + lift, v1 + lift + d * 0.17, v0 + lift + d * 0.17], "K8_Tin", nn)
    ridge = [(-0.17, -0.09), (0.17, -0.09), (0.17, -0.072), (0.0, 0.03), (-0.17, -0.072)]
    tube(house, [(-HX - RAKE_OUT + 0.025, 0.0, RIDGE + LIFT + 0.04), (HX + RAKE_OUT - 0.025, 0.0, RIDGE + LIFT + 0.04)], ridge, "K8_Shingle", hard=True, up=(0.0, 0.0, 1.0))
    small = [(-0.14, -0.15), (0.14, -0.15), (0.14, -0.11), (0.0, 0.03), (-0.14, -0.11)]
    tube(house, [(0.0, HY + CG_FRONT - 0.025, PLATE + LIFT + CG + 0.04), (0.0, HY - CG / T - 0.05, PLATE + LIFT + CG + 0.04)], small, "K8_Shingle", hard=True, up=(0.0, 0.0, 1.0))
    # The chimney, through the roof near the east end (Unity +x), for the kitchen stove.
    brick_stack(house, rng, -2.3, -0.2, 0.56, 0.56, RIDGE - 0.6, RIDGE + 1.05, "K8_Brick")
    # The stoop: a plank deck at the floor's height on stone, two steps, and a little roof over the door on two posts.
    sx0, sx1, sy0, sy1 = -1.3, 1.3, HY, HY + STOOP
    box(house, sx0, sx1, sy0, sy1, 0.0, FLOOR - 0.06, "K8_Stone")
    for i in range(int((sx1 - sx0) / 0.145) + 1):
        x = sx0 + i * 0.145
        if x + 0.141 > sx1 + 0.001:
            break
        box(house, x + 0.004, x + 0.141, sy0, sy1 + 0.04, FLOOR - 0.06, FLOOR - 0.012 + rng.uniform(-0.003, 0.002), "K8_Deck", 0.004)
    box(house, -0.56, 0.56, HY - 0.14, HY + 0.05, FLOOR - 0.012, FLOOR + 0.02, "K8_Deck", 0.006)
    for y0, y1, z1 in ((sy1, sy1 + 0.28, FLOOR - 0.14), (sy1 + 0.28, sy1 + 0.56, FLOOR - 0.28)):
        box(house, -0.8, 0.8, y0, y1 + 0.03, z1 - 0.045, z1, "K8_Deck", 0.006)
        box(house, -0.8, -0.74, y0, y1, 0.0, z1 - 0.045, "K8_Deck", 0.004)
        box(house, 0.74, 0.8, y0, y1, 0.0, z1 - 0.045, "K8_Deck", 0.004)
        box(house, -0.74, 0.74, y1 - 0.02, y1, 0.0, z1 - 0.045, "K8_Deck", 0.003)
    roof_wall, roof_front, front = 2.82, 2.5, sy1 + 0.25
    py = sy1 - 0.1
    beam = roof_wall - (py - HY) / (front - HY) * (roof_wall - roof_front)
    for sx in (-1, 1):
        px = sx * 1.22
        box(house, px - 0.055, px + 0.055, py - 0.055, py + 0.055, FLOOR - 0.012, beam - 0.14, "K8_Trim", 0.012)
        box(house, px - 0.075, px + 0.075, py - 0.075, py + 0.075, FLOOR - 0.012, FLOOR + 0.12, "K8_Trim", 0.006)
        box(house, px - 0.07, px + 0.07, py - 0.07, py + 0.07, beam - 0.3, beam - 0.25, "K8_Trim", 0.006)
        tube(house, [(px - sx * 0.05, py, beam - 0.42), (px - sx * 0.38, py, beam - 0.15)], [(-0.02, -0.03), (0.02, -0.03), (0.02, 0.03), (-0.02, 0.03)], "K8_Trim", hard=True, up=(0.0, 1.0, 0.0))
    box(house, -1.42, 1.42, py - 0.07, py + 0.07, beam - 0.14, beam, "K8_Trim", 0.006)
    shingle_plane(house, rng, (-1.5, front, roof_front), (1.5, front, roof_front), (-1.5, HY + 0.045, roof_wall), "K8_Shingle", exposure=0.15, under="K8_Trim")
    box(house, -1.48, 1.48, front - 0.03, front + 0.01, roof_front - 0.14, roof_front + 0.035, "K8_Trim", 0.004)
    for sx in (-1, 1):
        barge(house, (sx * 1.5, front + 0.01, roof_front), (sx * 1.5, HY + 0.045, roof_wall), (sx, 0, 0), "K8_Trim", depth=0.12, thick=0.035)
    # The door: four panels and a china knob; origin on its hinge, the west side (kit +x, Unity -x).
    hinge = (DOOR_W / 2 - 0.02, HY - 0.07, FLOOR)
    door.push(frame(hinge, (0.0, 0.0, 1.0), (-1.0, 0.0, 0.0)))
    W, H, TH = DOOR_W - 0.04, DOOR_H - 0.02, 0.045
    st, rail = 0.12, 0.13
    box(door, 0.0, st, -TH / 2, TH / 2, 0.0, H, "K8_Door", 0.004)
    box(door, W - st, W, -TH / 2, TH / 2, 0.0, H, "K8_Door", 0.004)
    for z0, z1 in ((0.0, 0.22), (0.92, 0.92 + rail), (H - rail, H)):
        box(door, st, W - st, -TH / 2, TH / 2, z0, z1, "K8_Door", 0.004)
    for z0, z1 in ((0.22, 0.92), (0.92 + rail, H - rail)):
        box(door, W / 2 - 0.05, W / 2 + 0.05, -TH / 2, TH / 2, z0, z1, "K8_Door", 0.004)
    for x0, x1 in ((st, W / 2 - 0.05), (W / 2 + 0.05, W - st)):
        for z0, z1 in ((0.22, 0.92), (0.92 + rail, H - rail)):
            box(door, x0, x1, -TH / 2 + 0.012, TH / 2 - 0.012, z0, z1, "K8_Door", 0.01)
    for side in (-1, 1):
        door.push(frame((W - 0.09, side * (TH / 2 + 0.004), 0.98), (0.0, side, 0.0), (1.0, 0.0, 0.0)))
        ec_kit.lathe(door, ec_kit.P("K8_Trim").to(0.0, 0.0).to(0.012, 0.0).to(0.01, 0.04).to(0.026, 0.06).to(0.024, 0.075).to(0.0, 0.08), 14)
        door.pop()
        box(door, W - 0.12, W - 0.06, side * TH / 2, side * (TH / 2 + 0.004), 0.86, 1.1, "K8_Iron", 0.002)
    for z in (0.25, H - 0.3):
        box(door, -0.01, 0.1, TH / 2, TH / 2 + 0.004, z, z + 0.1, "K8_Iron", 0.002)
    door.pop()
    return [("House", house, (0.0, 0.0, 0.0)), ("Door", door, hinge), ("WindowGlass", glass, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the barn and the barnyard

BX, BY = 4.5, 3.5
BASE = 0.15
B_EAVE, B_BREAK_X, B_BREAK_Z, B_RIDGE = 3.4, 2.85, 5.25, 6.5
B_OVER = 0.3


def gambrel_z(x):
    """The roof line over the gable at x (kit), 0 in the middle."""
    x = abs(x)
    if x >= B_BREAK_X:
        return B_EAVE + (BX - x) / (BX - B_BREAK_X) * (B_BREAK_Z - B_EAVE)
    return B_BREAK_Z + (B_BREAK_X - x) / B_BREAK_X * (B_RIDGE - B_BREAK_Z)


def board_and_batten(mb, rng, length, profile, openings, mat, batten="K8_BarnRed", board=0.24):
    """Upright boards across a wall's frame (face at y = 0 looking -y), each from the footing up to the roof line profile(x), cut along
    it; battens over the joints; dark behind, for the cracks. openings: (x0, x1, z0, z1)."""
    openings = [(ox0 - 0.02, ox1 + 0.02, oz0 - 0.02, oz1 + 0.02) for ox0, ox1, oz0, oz1 in openings]
    edges = sorted(e for o in openings for e in o[:2])

    def holes(x0, x1):
        return [(oz0, oz1) for ox0, ox1, oz0, oz1 in openings if x1 > ox0 + 1e-4 and x0 < ox1 - 1e-4]
    x = 0.0
    while x < length - 0.01:
        b = min(length, x + board + rng.uniform(-0.03, 0.03))
        if length - b < 0.08:
            b = length
        b = next((e for e in edges if x + 0.02 < e < b - 0.02), b)
        roof = min(profile(x), profile(b))
        for z0, z1 in cut(BASE, roof + 1.0, holes(x, b)):
            if z1 > roof:
                slab(mb, x + 0.003, b - 0.003, -0.022, 0.0, z0, profile(x + 0.003), profile(b - 0.003), mat)
                oquad(mb, [(x, 0.004, z0), (b, 0.004, z0), (b, 0.004, profile(b)), (x, 0.004, profile(x))], "K8_Dark", (0, -1, 0))
            else:
                box(mb, x + 0.003, b - 0.003, -0.022, 0.0, z0, z1, mat, 0.002)
                oquad(mb, [(x, 0.004, z0), (b, 0.004, z0), (b, 0.004, z1), (x, 0.004, z1)], "K8_Dark", (0, -1, 0))
        if b < length:
            top = min(profile(b - 0.03), profile(b + 0.03)) - 0.02
            trimmed = [(oz0 - 0.12, oz1 + 0.14) for ox0, ox1, oz0, oz1 in openings if b + 0.15 > ox0 and b - 0.15 < ox1]
            for z0, z1 in cut(BASE, top, trimmed):
                box(mb, b - 0.03, b + 0.03, -0.042, -0.022, z0, z1, batten, 0.004)
        x = b


def barn_parts():
    rng = random.Random(19)
    barn, glass = MB("Barn"), MB("BarnGlass")
    for start, end in around(BX, BY):
        fr, length = side_frame(start, end)
        barn.push(fr)
        fieldstone(barn, rng, length, -0.02, BASE, "K8_Stone", depth=0.25)
        barn.pop()
    dw, dh = 1.65, 3.0
    # The front gable (over the barnyard): its two sliding doors, one pushed half open on its track, the hay door above under its hood.
    fr, length = side_frame((BX, BY), (-BX, BY))
    barn.push(fr)
    cx = length / 2
    board_and_batten(barn, rng, length, lambda u: gambrel_z(u - cx) - 0.02, [(cx - dw, cx + dw, BASE, BASE + dh), (cx - 0.65, cx + 0.65, 3.85, 5.1)], "K8_BarnRed")
    trim_frame(barn, cx - dw, cx + dw, BASE, BASE + dh, "K8_BarnTrim", w=0.12, sill=False)
    reveal_box(barn, cx - dw, cx + dw, BASE, BASE + dh, 0.03, "K8_BarnRed")
    gap = 1.15
    for xa in (cx - dw - gap, cx):
        xb = xa + dw
        n = int(dw / 0.2)
        for i in range(n):
            box(barn, xa + i * dw / n + 0.004, xa + (i + 1) * dw / n - 0.004, -0.095, -0.065, BASE + 0.03, BASE + dh - 0.02, "K8_BarnRed", 0.003)
        for z0 in (BASE + 0.05, BASE + dh / 2 - 0.08, BASE + dh - 0.2):
            box(barn, xa + 0.14, xb - 0.14, -0.125, -0.095, z0, z0 + 0.16, "K8_BarnTrim", 0.005)
        box(barn, xa + 0.02, xa + 0.14, -0.125, -0.095, BASE + 0.05, BASE + dh - 0.04, "K8_BarnTrim", 0.005)
        box(barn, xb - 0.14, xb - 0.02, -0.125, -0.095, BASE + 0.05, BASE + dh - 0.04, "K8_BarnTrim", 0.005)
        for v0, v1 in ((BASE + 0.21, BASE + dh / 2 - 0.08), (BASE + dh / 2 + 0.08, BASE + dh - 0.2)):
            tube(barn, [(xa + 0.14, -0.11, v0), (xb - 0.14, -0.11, v1)], [(-0.065, -0.015), (0.065, -0.015), (0.065, 0.015), (-0.065, 0.015)], "K8_BarnTrim", hard=True, up=(0.0, 1.0, 0.0))
        for wx in (xa + 0.25, xb - 0.25):
            box(barn, wx - 0.04, wx + 0.04, -0.15, -0.125, BASE + dh - 0.12, BASE + dh + 0.06, "K8_Iron", 0.004)
        hx = xb - 0.08 if xa < cx else xa + 0.08
        tube(barn, [(hx, -0.13, 1.3), (hx, -0.17, 1.38), (hx, -0.17, 1.62), (hx, -0.13, 1.7)], circle(0.012, 6), "K8_Iron")
    box(barn, cx - dw - gap - 0.15, cx + dw + 0.15, -0.16, -0.03, BASE + dh + 0.04, BASE + dh + 0.12, "K8_Iron", 0.006)
    # In through the open half: the dim barn, straw on its floor.
    ux0, ux1, d, zt = cx - dw + 0.05, cx + dw - 0.05, 2.4, BASE + dh + 0.25
    oquad(barn, [(ux0, 0.03, BASE + 0.01), (ux1, 0.03, BASE + 0.01), (ux1, d, BASE + 0.01), (ux0, d, BASE + 0.01)], "K8_Hay", (0, 0, 1))
    oquad(barn, [(ux0, d, BASE), (ux1, d, BASE), (ux1, d, zt), (ux0, d, zt)], "K8_Dark", (0, -1, 0))
    oquad(barn, [(ux0, 0.03, BASE), (ux0, d, BASE), (ux0, d, zt), (ux0, 0.03, zt)], "K8_Dark", (1, 0, 0))
    oquad(barn, [(ux1, 0.03, BASE), (ux1, d, BASE), (ux1, d, zt), (ux1, 0.03, zt)], "K8_Dark", (-1, 0, 0))
    oquad(barn, [(ux0, 0.03, zt), (ux1, 0.03, zt), (ux1, d, zt), (ux0, d, zt)], "K8_Dark", (0, 0, -1))
    # The hay door, swung open back towards the wall, and the beam with its pulley over it.
    trim_frame(barn, cx - 0.65, cx + 0.65, 3.85, 5.1, "K8_BarnTrim", w=0.1, sill=True, head=False)
    reveal_box(barn, cx - 0.65, cx + 0.65, 3.85, 5.1, 0.25, "K8_BarnRed")
    barn.push(frame((cx - 0.76, -0.05, 3.85), (0.0, 0.0, 1.0), (cos(radians(-150.0)), sin(radians(-150.0)), 0.0)))
    for i in range(6):
        box(barn, i * 0.216 + 0.003, (i + 1) * 0.216 - 0.003, -0.03, 0.0, 0.02, 1.23, "K8_BarnRed", 0.003)
    box(barn, 0.02, 1.28, -0.055, -0.03, 0.55, 0.7, "K8_BarnTrim", 0.004)
    barn.pop()
    oquad(barn, [(cx - 0.65, 0.25, 3.85), (cx + 0.65, 0.25, 3.85), (cx + 0.65, 0.25, 5.1), (cx - 0.65, 0.25, 5.1)], "K8_Dark", (0, -1, 0))
    oquad(barn, [(cx - 0.65, 0.0, 3.86), (cx + 0.65, 0.0, 3.86), (cx + 0.65, 0.25, 3.86), (cx - 0.65, 0.25, 3.86)], "K8_Hay", (0, 0, 1))
    box(barn, cx - 0.09, cx + 0.09, -1.15, 0.2, B_RIDGE - 0.32, B_RIDGE - 0.14, "K8_BarnTrim", 0.01)
    barn.push(frame((cx, -1.0, B_RIDGE - 0.42), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0)))
    ec_kit.lathe(barn, ec_kit.P("K8_Iron").to(0.0, -0.025).to(0.08, -0.025).to(0.08, 0.025).to(0.0, 0.025), 16)
    barn.pop()
    tube(barn, [(cx, -1.0, B_RIDGE - 0.32), (cx, -0.985, B_RIDGE - 1.6), (cx + 0.03, -0.96, B_RIDGE - 1.95)], circle(0.009, 5), "K8_Fence")
    barn.pop()
    # The back gable: boards, a small door, a closed hay door.
    fr, length = side_frame((-BX, -BY), (BX, -BY))
    barn.push(fr)
    board_and_batten(barn, rng, length, lambda u: gambrel_z(u - length / 2) - 0.02, [], "K8_BarnRed")
    for x0, x1, z0, z1, boards in ((2.2, 3.2, BASE, BASE + 2.1, 5), (length / 2 - 0.6, length / 2 + 0.6, 3.9, 5.0, 6)):
        trim_frame(barn, x0, x1, z0, z1, "K8_BarnTrim", w=0.1, sill=False)
        for i in range(boards):
            box(barn, x0 + i * (x1 - x0) / boards + 0.003, x0 + (i + 1) * (x1 - x0) / boards - 0.003, -0.07, -0.045, z0 + 0.01, z1 - 0.01, "K8_BarnRed", 0.003)
        for zz in (z0 + 0.12, z1 - 0.26):
            box(barn, x0 + 0.03, x1 - 0.03, -0.095, -0.07, zz, zz + 0.14, "K8_BarnTrim", 0.004)
        tube(barn, [(x0 + 0.1, -0.082, z0 + 0.3), (x1 - 0.1, -0.082, z1 - 0.3)], [(-0.06, -0.012), (0.06, -0.012), (0.06, 0.012), (-0.06, 0.012)], "K8_BarnTrim", hard=True, up=(0.0, 1.0, 0.0))
    box(barn, 3.02, 3.08, -0.12, -0.095, BASE + 0.95, BASE + 1.15, "K8_Iron", 0.003)
    barn.pop()
    # The sides: two small windows each, the frieze under the eaves.
    for start, end in (((-BX, BY), (-BX, -BY)), ((BX, -BY), (BX, BY))):
        fr, length = side_frame(start, end)
        barn.push(fr)
        glass.push(fr)
        wins = [(1.4, 2.2, 1.6, 2.35), (4.8, 5.6, 1.6, 2.35)]
        board_and_batten(barn, rng, length, lambda u: B_EAVE + 0.05, wins, "K8_BarnRed")
        for w in wins:
            trim_frame(barn, *w, "K8_BarnTrim", w=0.09)
            reveal_box(barn, *w, 0.06, "K8_BarnTrim")
            sash_window(barn, glass, *w, depth=0.05, frame_mat="K8_BarnTrim", panes=(2, 1))
        box(barn, -0.05, length + 0.05, -0.07, 0.0, B_EAVE - 0.26, B_EAVE, "K8_BarnTrim", 0.004)
        glass.pop()
        barn.pop()
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(barn, sx * (BX + 0.05), sx * (BX - 0.08), sy * (BY + 0.05), sy * (BY - 0.08), BASE, B_EAVE, "K8_BarnTrim", 0.006)
    # The gambrel roof: four slopes of shingles front to back, overhanging the gables; fascia at the eaves; the ridge; the rakes.
    ex = BX + 0.25
    for sx in (1, -1):
        lo = (sx * ex, BY + B_OVER, B_EAVE - 0.15)
        brk = (sx * B_BREAK_X, BY + B_OVER, B_BREAK_Z + 0.04)
        shingle_plane(barn, rng, lo, (sx * ex, -BY - B_OVER, B_EAVE - 0.15), brk, "K8_Shingle", under="K8_Fence")
        shingle_plane(barn, rng, brk, (sx * B_BREAK_X, -BY - B_OVER, B_BREAK_Z + 0.04), (0.0, BY + B_OVER, B_RIDGE + 0.06), "K8_Shingle", under="K8_Fence")
        box(barn, sx * (ex - 0.03), sx * ex, -BY - B_OVER, BY + B_OVER, B_EAVE - 0.33, B_EAVE - 0.15 + 0.035, "K8_BarnTrim", 0.004)
    tube(barn, [(0.0, -BY - B_OVER - 0.01, B_RIDGE + 0.1), (0.0, BY + B_OVER + 0.01, B_RIDGE + 0.1)], [(-0.15, -0.1), (0.15, -0.1), (0.15, -0.065), (0.0, 0.0), (-0.15, -0.065)], "K8_Shingle", hard=True, up=(0.0, 0.0, 1.0))
    for y in (BY + B_OVER, -BY - B_OVER):
        pts = [(-ex, y, B_EAVE - 0.2), (-B_BREAK_X, y, B_BREAK_Z - 0.02), (0.0, y, B_RIDGE), (B_BREAK_X, y, B_BREAK_Z - 0.02), (ex, y, B_EAVE - 0.2)]
        tube(barn, pts, [(-0.12, -0.03), (0.06, -0.03), (0.06, 0.03), (-0.12, 0.03)], "K8_BarnTrim", hard=True, up=(0.0, 1.0, 0.0))
    # The cupola on the ridge, louvred for the hay's air, a weathervane on it.
    box(barn, -0.45, 0.45, -0.45, 0.45, B_RIDGE - 0.2, B_RIDGE + 0.6, "K8_BarnTrim", 0.01)
    for k in range(4):
        ang = k * pi / 2
        barn.push(frame((0.45 * cos(ang), 0.45 * sin(ang), 0.0), (0.0, 0.0, 1.0), (-sin(ang), cos(ang), 0.0)))
        oquad(barn, [(-0.3, 0.02, B_RIDGE + 0.05), (0.3, 0.02, B_RIDGE + 0.05), (0.3, 0.02, B_RIDGE + 0.5), (-0.3, 0.02, B_RIDGE + 0.5)], "K8_Dark", (0, -1, 0))
        for i in range(6):
            z = B_RIDGE + 0.09 + i * 0.07
            box(barn, -0.3, 0.3, -0.035, 0.01, z - 0.012, z + 0.012, "K8_BarnTrim", 0.003)
        box(barn, -0.36, -0.3, -0.04, 0.0, B_RIDGE + 0.02, B_RIDGE + 0.55, "K8_BarnTrim", 0.004)
        box(barn, 0.3, 0.36, -0.04, 0.0, B_RIDGE + 0.02, B_RIDGE + 0.55, "K8_BarnTrim", 0.004)
        barn.pop()
    for i in range(4):
        a0, a1 = pi / 4 + i * pi / 2, pi / 4 + (i + 1) * pi / 2
        r = 0.6 * 1.4142
        barn.face([barn.v(r * cos(a0), r * sin(a0), B_RIDGE + 0.6), barn.v(r * cos(a1), r * sin(a1), B_RIDGE + 0.6), barn.v(0.0, 0.0, B_RIDGE + 1.0)], "K8_Shingle")
        oquad(barn, [(r * cos(a0), r * sin(a0), B_RIDGE + 0.6), (r * cos(a1), r * sin(a1), B_RIDGE + 0.6), (0.0, 0.0, B_RIDGE + 0.6)], "K8_BarnTrim", (0, 0, -1))
    tube(barn, [(0.0, 0.0, B_RIDGE + 0.98), (0.0, 0.0, B_RIDGE + 1.6)], circle(0.012, 6), "K8_Iron")
    for axis in ((1.0, 0.0), (0.0, 1.0)):
        tube(barn, [(-0.18 * axis[0], -0.18 * axis[1], B_RIDGE + 1.3), (0.18 * axis[0], 0.18 * axis[1], B_RIDGE + 1.3)], circle(0.006, 5), "K8_Iron")
    tube(barn, [(-0.32, 0.0, B_RIDGE + 1.48), (0.3, 0.0, B_RIDGE + 1.48)], circle(0.008, 5), "K8_Iron")
    for sgn in (1, -1):
        oquad(barn, [(0.3, sgn * 0.003, B_RIDGE + 1.43), (0.42, sgn * 0.003, B_RIDGE + 1.48), (0.3, sgn * 0.003, B_RIDGE + 1.53)], "K8_Iron", (0, sgn, 0))
        oquad(barn, [(-0.36, sgn * 0.003, B_RIDGE + 1.4), (-0.24, sgn * 0.003, B_RIDGE + 1.45), (-0.24, sgn * 0.003, B_RIDGE + 1.56), (-0.36, sgn * 0.003, B_RIDGE + 1.6)], "K8_Iron", (0, sgn, 0))
    return [("Barn", barn, (0.0, 0.0, 0.0)), ("BarnGlass", glass, (0.0, 0.0, 0.0))]


def fence_parts():
    """The barnyard's fence: rough posts and three split rails, in the barn's frame (kit), the runs Ch8Builder's graybox has."""
    rng = random.Random(8)
    mb = MB("BarnFence")
    runs = [((-6.0, 14.0), (6.0, 14.0)), ((-6.0, 14.0), (-6.0, 4.0)), ((6.0, 8.0), (6.0, 4.0))]
    for (x0, y0), (x1, y1) in runs:
        a, b = Vector((x0, y0, 0.0)), Vector((x1, y1, 0.0))
        n = max(1, round((b - a).length / 2.2))
        posts = [a.lerp(b, i / n) + Vector((rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), 0.0)) for i in range(n + 1)]
        for p in posts:
            h = rng.uniform(1.12, 1.24)
            lean = Vector((rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03), 0.0))
            ring = [(0.065 * cos(tau * k / 7) * rng.uniform(0.85, 1.1), 0.065 * sin(tau * k / 7) * rng.uniform(0.85, 1.1)) for k in range(7)]
            tube(mb, [tuple(p - Vector((0.0, 0.0, 0.1))), tuple(p + lean * 0.5 + Vector((0.0, 0.0, h * 0.5))), tuple(p + lean + Vector((0.0, 0.0, h)))], ring, "K8_Fence")
        for i in range(n):
            for z in (0.36, 0.7, 1.02):
                p0 = posts[i] + Vector((0.0, 0.0, z + rng.uniform(-0.03, 0.03)))
                p1 = posts[i + 1] + Vector((0.0, 0.0, z + rng.uniform(-0.03, 0.03)))
                side = (p1 - p0).cross(Vector((0.0, 0.0, 1.0))).normalized() * 0.075
                mid = (p0 + p1) / 2 - Vector((0.0, 0.0, rng.uniform(0.0, 0.025)))
                tube(mb, [tuple(p0 + side - (p1 - p0).normalized() * 0.1), tuple(mid + side), tuple(p1 + side + (p1 - p0).normalized() * 0.1)],
                     [(-0.045, -0.04), (0.05, -0.035), (0.0, 0.05)], "K8_Fence", hard=True)
    return [("BarnFence", mb, (0.0, 0.0, 0.0))]


PARTS = {"SM_NewFarmhouse": (farmhouse_parts, 1.2), "SM_Barn": (barn_parts, 1.4), "SM_BarnFence": (fence_parts, 0.3)}


# ---------------------------------------------------------------- build, look, export

def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*LOOK.get(name, (0.5, 0.5, 0.5)), 1)
        b.inputs["Roughness"].default_value = 0.15 if name == "K8_Glass" else 0.45 if name == "K8_Tin" else 0.8
        out.append(m)
    return out


def box_uv(ob):
    """Wood in metres along each piece's length, so that the grain runs along the boards."""
    slots = [m.name for m in ob.data.materials]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        if slots[f.material_index] not in GRAINED:
            continue
        co = [v.co for v in f.verts]
        size = [max(c[i] for c in co) - min(c[i] for c in co) for i in range(3)]
        n = [abs(c) for c in f.normal]
        flat = n.index(max(n))
        rest = [i for i in range(3) if i != flat]
        u_axis = max(rest, key=lambda i: size[i])
        v_axis = next(i for i in rest if i != u_axis)
        for loop in f.loops:
            loop[uv].uv = (loop.vert.co[u_axis], loop.vert.co[v_axis])
    bm.to_mesh(ob.data)
    bm.free()


def build(part):
    B.clean_scene()
    mats = materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        # Origins where they belong (a door on its hinge).
        if tuple(at) != (0.0, 0.0, 0.0):
            for v in ob.data.vertices:
                v.co -= Vector(at)
            ob.location = at
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


VIEWS = {"SM_NewFarmhouse": [("front", (-4.0, 15.0, 1.7), (0.0, 0.0, 2.4)), ("q", (9.0, 11.0, 2.2), (0.0, 0.0, 2.6)), ("door", (-1.8, 8.0, 1.6), (0.0, 3.6, 1.8)),
                             ("gable", (2.2, 7.5, 2.2), (0.0, 3.5, 3.9)), ("back", (8.0, -12.0, 4.0), (0.0, 0.0, 2.6)), ("high", (-12.0, 9.0, 9.0), (0.0, 0.0, 3.0))],
         "SM_Barn": [("front", (-5.0, 16.0, 1.8), (0.0, 0.0, 3.4)), ("q", (10.0, 12.0, 2.5), (0.0, 0.0, 3.2)), ("door", (1.5, 8.0, 1.6), (0.3, 3.5, 1.7)),
                     ("back", (-9.0, -12.0, 4.0), (0.0, 0.0, 3.0)), ("top", (6.0, 9.0, 9.5), (0.0, 0.0, 6.2))],
         "SM_BarnFence": [("yard", (10.0, 20.0, 4.0), (0.0, 9.0, 0.5)), ("near", (-3.0, 17.0, 1.6), (0.0, 14.0, 0.7))]}


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0.0, 0.0, 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.3, 0.28, 0.2, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.42, 0.5, 0.66), horizon=(0.95, 0.78, 0.58), strength=1.0)
    B.sun(azimuth_deg=235, elevation_deg=22, energy=3.0)
    for tag, eye, target in VIEWS[part]:
        B.camera(eye, target, 35.0)
        B.render(f"{folder}/{part}_{tag}.png", 760, 560, 24)


WOOD = os.path.join(HERE, "..", "..", "..", "..", "Assets", "_Project", "Art", "Environment", "Ch0", "Textures", "T_WoodGrain.png")


def maps(out):
    """Two greys from the prologue's wood grain, for the materials to tint: T_K8_PaintGrain (paint over boards, the grain barely
    through) and T_K8_Weathered (bare boards gone grey in the weather)."""
    import numpy as np
    os.makedirs(out, exist_ok=True)
    src = bpy.data.images.load(os.path.abspath(WOOD))
    w, h = src.size
    px = np.array(src.pixels[:], dtype=np.float32).reshape(h, w, 4)
    grey = px[..., :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    grey /= grey.mean()
    for name, contrast, mean in (("T_K8_PaintGrain", 0.22, 0.93), ("T_K8_Weathered", 0.7, 0.82)):
        v = np.clip(mean * (1.0 + (grey - 1.0) * contrast), 0.0, 1.0)
        rgba = np.dstack([v, v, v, np.ones_like(v)]).astype(np.float32)
        img = bpy.data.images.new(name, w, h)
        img.pixels.foreach_set(rgba.ravel())
        img.filepath_raw = os.path.join(out, name + ".png")
        img.file_format = "PNG"
        img.save()
        print(name, "mean", round(float(v.mean()), 3), "range", round(float(v.min()), 3), round(float(v.max()), 3))


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    B.sky_world(strength=1.0)
    for ob in obs:
        box_uv(ob)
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
        obs = build(part)
        if "--sheet" in args:
            shoot(obs, args[args.index("--sheet") + 1], part)
        if "--out" in args:
            export(obs, args[args.index("--out") + 1], part)
