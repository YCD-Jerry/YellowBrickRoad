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

SLOTS = ["K8_Clapboard", "K8_Trim", "K8_Shingle", "K8_Stone", "K8_Door", "K8_Glass", "K8_Inside", "K8_Deck", "K8_Iron",
         "K8_Tin", "K8_BarnRed", "K8_BarnTrim", "K8_Fence", "K8_Dark"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
# The look-dev's colours (linear); Ch8PropArt.cs has the same.
LOOK = {"K8_Clapboard": (0.78, 0.7, 0.53), "K8_Trim": (0.3, 0.115, 0.032), "K8_Shingle": (0.2, 0.14, 0.095), "K8_Stone": (0.3, 0.26, 0.2),
        "K8_Door": (0.26, 0.06, 0.028), "K8_Glass": (0.05, 0.06, 0.07), "K8_Inside": (0.05, 0.045, 0.04),
        "K8_Deck": (0.36, 0.22, 0.11), "K8_Iron": (0.06, 0.06, 0.06), "K8_Tin": (0.36, 0.37, 0.37), "K8_BarnRed": (0.28, 0.05, 0.025),
        "K8_BarnTrim": (0.3, 0.115, 0.032), "K8_Fence": (0.24, 0.14, 0.07), "K8_Dark": (0.02, 0.018, 0.016)}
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
    # Their backs 2 mm off the wall's plane, where boards have theirs.
    back = -0.002
    box(mb, x0 - w, x0, -proud, back, z0, z1, mat, 0.004)
    box(mb, x1, x1 + w, -proud, back, z0, z1, mat, 0.004)
    box(mb, x0 - w, x1 + w, -proud, back, z1, z1 + w, mat, 0.004)
    if head:
        box(mb, x0 - w - 0.03, x1 + w + 0.03, -proud - 0.03, back, z1 + w, z1 + w + 0.035, mat, 0.006)
    if sill:
        box(mb, x0 - w - 0.04, x1 + w + 0.04, -proud - 0.05, back, z0 - 0.045, z0, mat, 0.006)
        box(mb, x0 - w, x1 + w, -proud, back, z0 - 0.12, z0 - 0.045, mat, 0.004)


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
    # Behind the glass, the dark of the room: a card 2 mm before the inside walls (0.2 m in), where the reveal ends.
    oquad(mb, [(x0, 0.198, z0), (x1, 0.198, z0), (x1, 0.198, z1), (x0, 0.198, z1)], "K8_Inside", (0, -1, 0))


# ---------------------------------------------------------------- roofs of wooden shingles

def shingle_plane(mb, rng, a, b, c, mat, exposure=0.17, overhang=0.04, keep=None, under=None, span=None):
    """Shingles over the parallelogram from edge a-b (the eave) up to c (a's side, at the top): rows from the eave up, each butt
    proud of the row above, staggered, random widths, a little out of line; the deck under them, and under that (`under`) the
    boards one sees from below. keep(point) leaves out what another roof covers: then the deck is laid in cells too. span(v) -> (u0, u1)
    narrows the rows (a triangle's sides): each row's shingles are cut to the span at their tops, the deck follows it."""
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
    nv = max(1, round(H / exposure)) if keep or span else 1
    if span:
        for j in range(nv):
            v0, v1 = H * j / nv, H * (j + 1) / nv
            (a0, b0), (a1, b1) = span(v0), span(v1)
            oquad(mb, [P(a0, v0), P(b0, v0), P(b1, v1), P(a1, v1)], mat, n)
            if under:
                oquad(mb, [P(a0, v0, -0.02), P(b0, v0, -0.02), P(b1, v1, -0.02), P(a1, v1, -0.02)], under, -n)
        nu = nv = 0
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
        lo, hi = span(min(H, s1)) if span else (0.0, L)
        if hi - lo < 0.04:
            break
        x = lo - rng.uniform(0.0, 0.2)
        while x < hi:
            x1 = min(x + rng.uniform(0.11, 0.3), hi)
            x0, x = x, max(x, lo)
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


def fieldstone(mb, rng, length, z0, z1, mat, depth=0.3):
    """A footing of rough fieldstones laid in courses, in a wall's frame (x along, its face at y = 0 looking -y), the core behind."""
    # Each side's first stone wraps the corner it starts from, its last stops at the next side's line, and its core leaves the
    # corner it runs into to the next side's: no two stones or cores share a face at a corner.
    z = z0
    while z < z1 - 0.02:
        h = min(z1 - z, rng.uniform(0.12, 0.2))
        x = -0.04
        while x < length - 0.02:
            w = min(length - x, rng.uniform(0.22, 0.5))
            p = rng.uniform(0.03, 0.05)
            box(mb, x + 0.008, x + w - 0.008, -p, 0.0, z + 0.008, z + h - 0.008, mat, min(0.018, p * 0.4))
            x += w
        z += h
    box(mb, 0.0, length - depth, 0.0, depth, z0, z1 - 0.003, mat)


def around(hx, hy):
    """A rectangle's sides walked with the outside on the right (clockwise from above), so each side's frame looks out along -y."""
    return [((hx, hy), (-hx, hy)), ((-hx, hy), (-hx, -hy)), ((-hx, -hy), (hx, -hy)), ((hx, -hy), (hx, hy))]


def side_frame(start, end):
    a, b = Vector((*start, 0.0)), Vector((*end, 0.0))
    return frame(tuple(a), (0.0, 0.0, 1.0), tuple((b - a).normalized())), (b - a).length


# ---------------------------------------------------------------- framing that shows (ART-294)

def gable_timbers(mb, cx, apex, base, mat="K8_Trim", half=None):
    """The framing that shows over the boards of a gable, in its wall's frame (face at y = 0, looking -y): a tie beam across at the
    plate, a king post up under the ridge, two braces from the beam to the post."""
    half = half or cx
    y0, y1 = -0.075, -0.012
    box(mb, cx - half + 0.06, cx + half - 0.06, y0, y1, base - 0.06, base + 0.1, mat, 0.008)
    top = apex - 0.1
    box(mb, cx - 0.07, cx + 0.07, y0, y1, base + 0.1, top, mat, 0.008)
    for s in (-1, 1):
        foot = (cx + s * half * 0.62, (y0 + y1) / 2, base + 0.1)
        head = (cx + s * 0.07, (y0 + y1) / 2, base + 0.1 + (top - base - 0.1) * 0.55)
        tube(mb, [foot, head], [(-0.06, -0.0315), (0.06, -0.0315), (0.06, 0.0315), (-0.06, 0.0315)], mat, hard=True, up=(0.0, 1.0, 0.0))


def rafter_tails(mb, sy, y_wall, y_eave, under_z, xs, mat, depth=0.13, width=0.07):
    """The rafters' ends under an eave on side sy (kit y's sign): from inside the wall out to the eave, cut plumb, their tops under
    the roof's boards (under_z(|y|): the boards' underside)."""
    for x in xs:
        x0, x1 = x - width / 2, x + width / 2
        yi, yo = sy * y_wall, sy * y_eave
        ti, to = under_z(y_wall) - 0.004, under_z(y_eave) - 0.004
        top = [(x0, yi, ti), (x1, yi, ti), (x1, yo, to), (x0, yo, to)]
        bot = [(px, py, pz - depth) for px, py, pz in top]
        oquad(mb, bot, mat, (0, 0, -1))
        oquad(mb, top, mat, (0, 0, 1))
        oquad(mb, [top[0], top[3], bot[3], bot[0]], mat, (-1, 0, 0))
        oquad(mb, [top[1], top[2], bot[2], bot[1]], mat, (1, 0, 0))
        oquad(mb, [top[2], top[3], bot[3], bot[2]], mat, (0, sy, 0))


def eave_board(mb, sy, x0, x1, y_eave, deck_z, under_z, mat):
    """A slim board along the eave's edge, closing the gap between the roof's deck and the boards under it."""
    box(mb, x0, x1, sy * (y_eave - 0.03), sy * y_eave, under_z - 0.05, deck_z - 0.003, mat, 0.004)


# ---------------------------------------------------------------- the farmhouse (ART-294)

HX, HY = 4.0, 3.5          # the body's half width and depth
FLOOR = 0.3                # on its low stone footing
PLATE = 3.0                # top of the walls
PITCH = radians(33.0)
T = tan(PITCH)
EAVE_OUT, RAKE_OUT = 0.42, 0.32
RIDGE = PLATE + HY * T
RUN = HY + EAVE_OUT
EAVE_Z = PLATE - EAVE_OUT * T
LIFT = 0.08                # the roof planes over the rafters' line
DOOR_W, DOOR_H = 0.95, 2.1
WIN_W, WIN_H, SILL = 1.0, 1.25, FLOOR + 0.8
STEP = 0.5                 # the flat stone before the door


def main_z(y):
    return RIDGE + LIFT - abs(y) * T


def main_under(y):
    return main_z(y) - 0.02 / cos(PITCH)


def wall(mb, glass, rng, start, end, windows, door=None, gable=None, height=PLATE, rake=None):
    """One side of the house, walked with the outside on the right: its clapboards, water table, brown casings, four-light sashes,
    and in a gable its framing."""
    fr, length = side_frame(start, end)
    mb.push(fr)
    glass.push(fr)
    # The clapboards stop 2 cm in under the casings, so that their cut ends never lie in a casing's own faces.
    under = [(x0 - 0.02, x1 + 0.02, z0, z1) for x0, x1, z0, z1 in list(windows) + ([door] if door else [])]
    # 16 cm courses: no course's lower edge lies in an opening's head (2.1 m door, 2.35 m windows).
    clapboard_wall(mb, rng, length, height, under, "K8_Clapboard", reveal=0.16, z0=FLOOR + 0.12, gable=gable)
    for a, b in ([(-0.02, door[0] - 0.12), (door[1] + 0.12, length + 0.02)] if door else [(-0.02, length + 0.02)]):
        box(mb, a, b, -0.04, 0.0, FLOOR, FLOOR + 0.12, "K8_Trim", 0.006)
    for x0, x1, z0, z1 in windows:
        trim_frame(mb, x0, x1, z0, z1, "K8_Trim", w=0.12)
        reveal_box(mb, x0, x1, z0, z1, 0.198, "K8_Trim")
        sash_window(mb, glass, x0, x1, z0, z1, panes=(2, 2))
    if door:
        x0, x1, z0, z1 = door
        trim_frame(mb, x0, x1, z0, z1, "K8_Trim", w=0.12, sill=False)
        reveal_box(mb, x0, x1, z0, z1, 0.198, "K8_Trim")
    if gable:
        gable_timbers(mb, length / 2, gable[1], PLATE)
    if gable and rake:
        # Rake boards up under the roof's boards, over the courses' cut ends (ART-294 shows them): rake(d) is the boards' underside
        # d along the wall from the peak. The two meet plumb at the peak; their outer ends go into the corner boards.
        px = gable[0]
        y0, y1 = -0.045, -0.001

        def edge(x):
            t = rake(abs(x - px)) - 0.004
            return t, t - 0.25
        for xa, xb, end_x, end_n in ((0.07, px, 0.07, -1), (px, 2 * px - 0.07, 2 * px - 0.07, 1)):
            ta, ba = edge(xa)
            tb, bb = edge(xb)
            oquad(mb, [(xa, y0, ba), (xb, y0, bb), (xb, y0, tb), (xa, y0, ta)], "K8_Trim", (0, -1, 0))
            oquad(mb, [(xa, y0, ta), (xb, y0, tb), (xb, y1, tb), (xa, y1, ta)], "K8_Trim", (0, 0, 1))
            oquad(mb, [(xa, y0, ba), (xb, y0, bb), (xb, y1, bb), (xa, y1, ba)], "K8_Trim", (0, 0, -1))
            te, be = edge(end_x)
            oquad(mb, [(end_x, y0, be), (end_x, y1, be), (end_x, y1, te), (end_x, y0, te)], "K8_Trim", (end_n, 0, 0))
    glass.pop()
    mb.pop()


def rain_barrel(mb, cx, cy):
    """The barrel at the corner the downspout runs into: staves, three iron hoops, water near its brim."""
    mb.push(frame((cx, cy, 0.0), (0.0, 0.0, 1.0)))
    prof = [(0.0, 0.0), (0.27, 0.0), (0.3, 0.14), (0.325, 0.44), (0.31, 0.76), (0.285, 0.9), (0.265, 0.9), (0.29, 0.76), (0.305, 0.44), (0.28, 0.16), (0.0, 0.16)]
    p = ec_kit.P("K8_Deck")
    for r, z in prof:
        p.to(r, z)
    ec_kit.lathe(mb, p, 24)
    for z, r in ((0.12, 0.297), (0.45, 0.328), (0.8, 0.307)):
        tube(mb, [(r * cos(tau * k / 32), r * sin(tau * k / 32), z) for k in range(32)], [(-0.003, -0.018), (0.003, -0.018), (0.003, 0.018), (-0.003, 0.018)], "K8_Iron", closed=True, hard=True, normals=(0.0, 0.0, 1.0))
    for k in range(24):
        a = tau * k / 24
        tube(mb, [(0.302 * cos(a), 0.302 * sin(a), 0.15), (0.327 * cos(a), 0.327 * sin(a), 0.44), (0.312 * cos(a), 0.312 * sin(a), 0.76), (0.287 * cos(a), 0.287 * sin(a), 0.89)],
             [(-0.0018, -0.004), (0.0018, -0.004), (0.0018, 0.004), (-0.0018, 0.004)], "K8_Dark", hard=True, normals=[(cos(a), sin(a), 0.0)] * 4)
    oquad(mb, [(0.281 * cos(tau * k / 24), 0.281 * sin(tau * k / 24), 0.8) for k in range(24)], "K8_Glass", (0, 0, 1))
    mb.pop()


def farmhouse_parts():
    rng = random.Random(24)
    house, glass, door = MB("House"), MB("WindowGlass"), MB("Door")
    # The stone footing under the walls, low and a little proud of them.
    for start, end in around(HX, HY):
        fr, length = side_frame(start, end)
        house.push(fr)
        fieldstone(house, rng, length, -0.02, FLOOR, "K8_Stone")
        house.pop()
    # Walls (ART-294): the front a window either side of the door, the back two, the east gable end one, the west none (the rain
    # barrel stands there). Window places are along each side as it is walked.
    pair = [(HX - 2.4 - WIN_W / 2, HX - 2.4 + WIN_W / 2), (HX + 2.4 - WIN_W / 2, HX + 2.4 + WIN_W / 2)]
    two = [(a, b, SILL, SILL + WIN_H) for a, b in pair]
    wall(house, glass, rng, (HX, HY), (-HX, HY), two, door=(HX - DOOR_W / 2, HX + DOOR_W / 2, FLOOR, FLOOR + DOOR_H))
    wall(house, glass, rng, (-HX, -HY), (HX, -HY), two)
    gable = (HY, RIDGE + LIFT - 0.02, PLATE)
    wall(house, glass, rng, (-HX, HY), (-HX, -HY), [(HY - WIN_W / 2, HY + WIN_W / 2, SILL, SILL + WIN_H)], gable=gable, height=RIDGE + LIFT, rake=main_under)
    wall(house, glass, rng, (HX, -HY), (HX, HY), [], gable=gable, height=RIDGE + LIFT, rake=main_under)
    # Brown corner boards, and the frieze under the eaves.
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(house, sx * (HX + 0.048), sx * (HX - 0.08), sy * (HY + 0.048), sy * (HY - 0.08), FLOOR + 0.003, PLATE + LIFT - 0.003, "K8_Trim", 0.006)
        box(house, -HX - 0.04, HX + 0.04, sx * (HY + 0.045), sx * (HY - 0.04), PLATE - 0.2, PLATE + LIFT, "K8_Trim", 0.004)
    # The inside: dark, so that the door and the windows look into a room.
    ix, iy, top = HX - 0.2, HY - 0.2, PLATE - 0.15
    oquad(house, [(-ix, -iy, FLOOR + 0.004), (ix, -iy, FLOOR + 0.004), (ix, iy, FLOOR + 0.004), (-ix, iy, FLOOR + 0.004)], "K8_Inside", (0, 0, 1))
    oquad(house, [(-ix, -iy, top), (ix, -iy, top), (ix, iy, top), (-ix, iy, top)], "K8_Inside", (0, 0, -1))
    for (x0, y0), (x1, y1) in around(ix, iy):
        oquad(house, [(x0, y0, FLOOR), (x1, y1, FLOOR), (x1, y1, top), (x0, y0, top)], "K8_Inside", (-(x0 + x1), -(y0 + y1), 0))
    # The roof: two slopes of shingles over the gables' rakes; brown barge boards, the rafters' ends under the eaves, the ridge.
    xs = [-HX + 0.08 + k * (2 * HX - 0.16) / 13 for k in range(14)] + [-(HX + RAKE_OUT - 0.06), HX + RAKE_OUT - 0.06]
    for sy in (1, -1):
        a = (-HX - RAKE_OUT, sy * RUN, EAVE_Z + LIFT)
        b = (HX + RAKE_OUT, sy * RUN, EAVE_Z + LIFT)
        shingle_plane(house, rng, a, b, (-HX - RAKE_OUT, 0.0, RIDGE + LIFT), "K8_Shingle", under="K8_Trim")
        for sx in (-1, 1):
            barge(house, (sx * (HX + RAKE_OUT), sy * (RUN + 0.02), EAVE_Z + LIFT - 0.012), (sx * (HX + RAKE_OUT), 0.0, RIDGE + LIFT), (sx, 0, 0), "K8_Trim")
        rafter_tails(house, sy, HY - 0.02, RUN - 0.01, main_under, xs, "K8_Trim")
        eave_board(house, sy, -HX - RAKE_OUT + 0.05, HX + RAKE_OUT - 0.05, RUN, main_z(RUN), main_under(RUN), "K8_Trim")
    ridge = [(-0.17, -0.09), (0.17, -0.09), (0.17, -0.072), (0.0, 0.03), (-0.17, -0.072)]
    tube(house, [(-HX - RAKE_OUT + 0.025, 0.0, RIDGE + LIFT + 0.04), (HX + RAKE_OUT - 0.025, 0.0, RIDGE + LIFT + 0.04)], ridge, "K8_Shingle", hard=True, up=(0.0, 0.0, 1.0))
    # A tin gutter along the front eave, its downspout down the west wall into the rain barrel (ART-294).
    gz = main_z(RUN) - 0.11
    half_round = [(0.065 * cos(a), 0.065 * sin(a)) for a in [pi + pi * k / 8 for k in range(9)]] + [(0.058 * cos(a), 0.058 * sin(a)) for a in [tau - pi * k / 8 for k in range(9)]]
    tube(house, [(-HX - RAKE_OUT + 0.06, RUN + 0.05, gz), (HX + RAKE_OUT - 0.06, RUN + 0.05, gz)], half_round, "K8_Tin", hard=True, up=(0.0, 0.0, 1.0))
    bx, by = HX + 0.48, HY - 0.75
    spout = [(HX + 0.16, RUN + 0.05, gz - 0.03), (HX + 0.16, RUN + 0.05, gz - 0.22), (HX + 0.1, HY - 0.3, gz - 0.62), (HX + 0.1, HY - 0.3, 1.2),
             (bx - 0.12, by + 0.14, 1.0), (bx - 0.12, by + 0.14, 0.94)]
    tube(house, spout, circle(0.04, 10), "K8_Tin")
    for z in (gz - 0.9, 1.6):
        box(house, HX + 0.02, HX + 0.15, HY - 0.36, HY - 0.24, z, z + 0.04, "K8_Tin", 0.004)
    rain_barrel(house, bx, by)
    # The flat stone before the door, and the sill.
    box(house, -0.85, 0.85, HY - 0.05, HY + STEP, 0.0, FLOOR - 0.03, "K8_Stone", 0.03)
    box(house, -0.56, 0.56, HY - 0.14, HY + 0.05, FLOOR - 0.03, FLOOR + 0.02, "K8_Trim", 0.006)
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
        ec_kit.lathe(door, ec_kit.P("K8_Iron").to(0.0, 0.0).to(0.012, 0.0).to(0.01, 0.04).to(0.026, 0.06).to(0.024, 0.075).to(0.0, 0.08), 14)
        door.pop()
        box(door, W - 0.12, W - 0.06, side * TH / 2, side * (TH / 2 + 0.004), 0.86, 1.1, "K8_Iron", 0.002)
    for z in (0.25, H - 0.3):
        box(door, -0.01, 0.1, TH / 2, TH / 2 + 0.004, z, z + 0.1, "K8_Iron", 0.002)
    door.pop()
    return [("House", house, (0.0, 0.0, 0.0)), ("Door", door, hinge), ("WindowGlass", glass, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the barn and the barnyard (ART-294)

BX, BY = 4.5, 3.5          # long east to west (kit x), its gables at the ends
BASE = 0.15
B_EAVE = 3.3
B_PITCH = radians(34.0)
BT = tan(B_PITCH)
B_RIDGE = B_EAVE + BY * BT
B_OVER, B_RAKE, B_LIFT = 0.4, 0.3, 0.08
B_RUN = BY + B_OVER


def barn_z(y):
    return B_RIDGE + B_LIFT - abs(y) * BT


def barn_under(y):
    return barn_z(y) - 0.02 / cos(B_PITCH)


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
    barn = MB("Barn")
    for start, end in around(BX, BY):
        fr, length = side_frame(start, end)
        barn.push(fr)
        fieldstone(barn, rng, length, -0.02, BASE, "K8_Stone", depth=0.25)
        barn.pop()
    # The long sides (south over the barnyard, north behind): red boards and battens up to the plate, a brown plate under the eaves,
    # a brown post in the middle.
    for start, end in (((BX, BY), (-BX, BY)), ((-BX, -BY), (BX, -BY))):
        fr, length = side_frame(start, end)
        barn.push(fr)
        board_and_batten(barn, rng, length, lambda u: B_EAVE + 0.02, [], "K8_BarnRed")
        box(barn, -0.05, length + 0.05, -0.075, -0.002, B_EAVE - 0.24, B_EAVE + 0.04, "K8_BarnTrim", 0.006)
        box(barn, length / 2 - 0.08, length / 2 + 0.08, -0.07, -0.02, BASE + 0.003, B_EAVE - 0.24, "K8_BarnTrim", 0.006)
        barn.pop()
    # The gables: the west one plain with its framing (as ART-294 shows it), the east one with a pair of plank doors under it.
    dw, dh = 1.2, 2.7
    for start, end, doors in (((BX, -BY), (BX, BY), False), ((-BX, BY), (-BX, -BY), True)):
        fr, length = side_frame(start, end)
        barn.push(fr)
        cx = length / 2
        openings = [(cx - dw, cx + dw, BASE, BASE + dh)] if doors else []
        board_and_batten(barn, rng, length, lambda u, cx=cx: B_EAVE + B_LIFT + (cx - abs(u - cx)) * BT - 0.03, openings, "K8_BarnRed")
        gable_timbers(barn, cx, B_RIDGE + B_LIFT - 0.03, B_EAVE, "K8_BarnTrim")
        if doors:
            trim_frame(barn, cx - dw, cx + dw, BASE, BASE + dh, "K8_BarnTrim", w=0.12, sill=False)
            oquad(barn, [(cx - dw, 0.06, BASE), (cx + dw, 0.06, BASE), (cx + dw, 0.06, BASE + dh), (cx - dw, 0.06, BASE + dh)], "K8_Dark", (0, -1, 0))
            for xa in (cx - dw, cx):
                xb = xa + dw
                n = 6
                for i in range(n):
                    box(barn, xa + i * dw / n + 0.004, xa + (i + 1) * dw / n - 0.004, -0.03, 0.0, BASE + 0.02, BASE + dh - 0.01, "K8_BarnRed", 0.003)
                for z0 in (BASE + 0.12, BASE + dh - 0.3):
                    box(barn, xa + 0.04, xb - 0.04, -0.055, -0.03, z0, z0 + 0.16, "K8_BarnTrim", 0.005)
                tube(barn, [(xa + 0.14, -0.0425, BASE + 0.28), (xb - 0.14, -0.0425, BASE + dh - 0.32)], [(-0.07, -0.0125), (0.07, -0.0125), (0.07, 0.0125), (-0.07, 0.0125)], "K8_BarnTrim", hard=True, up=(0.0, 1.0, 0.0))
            # The bar across the two, in its iron brackets, and a ring to pull.
            box(barn, cx - 0.55, cx + 0.55, -0.1, -0.055, BASE + 1.18, BASE + 1.3, "K8_BarnTrim", 0.008)
            for bxx in (cx - 0.42, cx + 0.42):
                box(barn, bxx - 0.03, bxx + 0.03, -0.11, -0.03, BASE + 1.15, BASE + 1.33, "K8_Iron", 0.004)
        barn.pop()
    # Brown posts at the corners.
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(barn, sx * (BX + 0.06), sx * (BX - 0.1), sy * (BY + 0.06), sy * (BY - 0.1), BASE + 0.003, B_EAVE + 0.037, "K8_BarnTrim", 0.006)
    # The roof: a plain gable of shingles over the long sides, overhanging the gables; barge boards, rafters' ends, eave boards, the ridge.
    xs = [-BX + 0.1 + k * (2 * BX - 0.2) / 15 for k in range(16)] + [-(BX + B_RAKE - 0.06), BX + B_RAKE - 0.06]
    for sy in (1, -1):
        a = (-BX - B_RAKE, sy * B_RUN, barn_z(B_RUN))
        b = (BX + B_RAKE, sy * B_RUN, barn_z(B_RUN))
        shingle_plane(barn, rng, a, b, (-BX - B_RAKE, 0.0, B_RIDGE + B_LIFT), "K8_Shingle", under="K8_Fence")
        for sx in (-1, 1):
            barge(barn, (sx * (BX + B_RAKE), sy * (B_RUN + 0.02), barn_z(B_RUN) - 0.012), (sx * (BX + B_RAKE), 0.0, B_RIDGE + B_LIFT), (sx, 0, 0), "K8_BarnTrim")
        rafter_tails(barn, sy, BY - 0.02, B_RUN - 0.01, barn_under, xs, "K8_BarnTrim")
        eave_board(barn, sy, -BX - B_RAKE + 0.05, BX + B_RAKE - 0.05, B_RUN, barn_z(B_RUN), barn_under(B_RUN), "K8_BarnTrim")
    tube(barn, [(-BX - B_RAKE + 0.025, 0.0, B_RIDGE + B_LIFT + 0.04), (BX + B_RAKE - 0.025, 0.0, B_RIDGE + B_LIFT + 0.04)],
         [(-0.17, -0.09), (0.17, -0.09), (0.17, -0.072), (0.0, 0.03), (-0.17, -0.072)], "K8_Shingle", hard=True, up=(0.0, 0.0, 1.0))
    return [("Barn", barn, (0.0, 0.0, 0.0))]


def fence_parts():
    """The barnyard's fence (ART-294): square sawn posts, three plank rails nailed on their outside; the runs Ch8Builder's graybox has,
    in the barn's frame (kit)."""
    rng = random.Random(8)
    mb = MB("BarnFence")
    runs = [((-6.0, 14.0), (6.0, 14.0)), ((-6.0, 14.0), (-6.0, 4.0)), ((6.0, 8.0), (6.0, 4.0))]
    yard = Vector((0.0, 9.0, 0.0))
    placed = set()
    for (x0, y0), (x1, y1) in runs:
        a, b = Vector((x0, y0, 0.0)), Vector((x1, y1, 0.0))
        d = (b - a).normalized()
        out = d.cross(Vector((0.0, 0.0, 1.0)))
        if out.dot((a + b) / 2 - yard) < 0:
            out = -out
        n = max(1, round((b - a).length / 2.0))
        posts = [a.lerp(b, i / n) for i in range(n + 1)]
        for p in posts:
            # Two runs from one corner share its post.
            if (round(p.x, 3), round(p.y, 3)) in placed:
                continue
            placed.add((round(p.x, 3), round(p.y, 3)))
            h = 1.3 + rng.uniform(-0.02, 0.03)
            lean = Vector((rng.uniform(-0.02, 0.02), rng.uniform(-0.02, 0.02), 0.0))
            # A square post, leaning a hair.
            mb.push(frame(tuple(p + Vector((0.0, 0.0, -0.1))), tuple((Vector((0.0, 0.0, h + 0.1)) + lean).normalized()), tuple(d)))
            box(mb, -0.07, 0.07, -0.07, 0.07, 0.0, h + 0.1, "K8_Fence", 0.01)
            mb.pop()
        for i in range(n):
            for z in (0.38, 0.72, 1.06):
                p0 = posts[i] + out * 0.088 + Vector((0.0, 0.0, z + rng.uniform(-0.015, 0.015)))
                p1 = posts[i + 1] + out * 0.088 + Vector((0.0, 0.0, z + rng.uniform(-0.015, 0.015)))
                ends = 0.065 if i == 0 else 0.0
                tube(mb, [tuple(p0 - d * ends), tuple(p1 + d * (0.065 if i == n - 1 else -0.004))], [(-0.0175, -0.075), (0.0175, -0.075), (0.0175, 0.075), (-0.0175, 0.075)], "K8_Fence", hard=True, up=(0.0, 0.0, 1.0))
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


VIEWS = {"SM_NewFarmhouse": [("front", (-4.0, 15.0, 1.7), (0.0, 0.0, 2.4)), ("q", (9.0, 11.0, 2.2), (0.0, 0.0, 2.6)), ("door", (-1.8, 7.5, 1.6), (0.0, 3.6, 1.6)),
                             ("west", (11.0, 6.5, 1.8), (3.5, 0.5, 2.0)), ("eave", (2.5, 6.2, 1.5), (1.0, 3.8, 2.9)), ("back", (8.0, -12.0, 4.0), (0.0, 0.0, 2.6)),
                             ("high", (-12.0, 9.0, 9.0), (0.0, 0.0, 3.0))],
         "SM_Barn": [("front", (-5.0, 16.0, 1.8), (0.0, 0.0, 3.0)), ("q", (13.0, 9.0, 2.2), (0.0, 0.0, 3.0)), ("door", (-11.0, 4.0, 1.7), (-4.5, 0.0, 1.8)),
                     ("back", (-9.0, -12.0, 4.0), (0.0, 0.0, 3.0)), ("top", (6.0, 9.0, 9.5), (0.0, 0.0, 5.2))],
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
