"""Chapter 7's maze in the Witch's castle (N-195, Chapter 7's order of 2026-11-07): the pieces that rise out of the yard's floor
when the fight starts, in the castle's yellow dressed stone (ch7_castle.py), and the two things in it.

  SM_MazeWall_2m      2.0 m long along Unity z (Ch7BuilderMaze lays a length along its z, yaw 90 for one along x), 0.5 thick
                      (x), 2.6 high: dressed stone on both faces in the same six courses as the
                      posts, a saddleback coping. Lengths butt end to end in any order and either way round: in every other course
                      a half stone stands flush at each end, so two ends make one stone across the joint, and the courses between
                      have an ordinary joint there. SM_MazeWall_2m_B: the same with other stones, to alternate along a run.
  SM_MazeWall_Post    0.6 x 0.6 x 2.9: a square post for corners and the ends of walls: a block of stone to each of the walls'
                      courses, a moulded cap over the walls' coping, a stone pyramid and ball.
  SM_WitchDais        Where she stands: a drum 3.0 m across and 0.6 high in the castle's own sandstone (v2, the commander's choice B
                      of 2026-11-08; v1 was black stone and verdigris and looked like a machine): a plinth course and a second
                      course of worn, chipped curved stones, their joints broken, a coping round a darker middle stone worn smooth;
                      three steps of 0.2 cut into each of the four sides, 0.8 m wide (so it stays 3 m across in its square of the
                      maze), their risers arcs round the middle, their noses in old brass with brass rivets; an iron ring on the
                      drum in each quarter.
  SM_RainBarrel       At the maze's end: a cask 1.1 m high, staves, four iron hoops, its lid in two halves, the east one folded
                      back over the west one so the water shows on the side she comes from (it stands against the castle's west
                      wall); a brass tap low on the east side.

Every piece has its origin on the ground at the middle of its foot, a flat foot at 0 and nothing below it (they rise out of the
ground). Authored in east, north, up like the castle (Unity gets (east, up, north)). Run:
  blender -b --factory-startup --python ch7_maze.py -- [--out <folder>] [--sheet <folder>] [--only A,B] [--assembly]
"""
import os
import random
import sys
from math import asin, cos, exp, pi, sin, sqrt, tau

import bpy
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_castle as C   # the castle's stone, its kit and its slots
from ch7_castle import B, MB, ec_kit, frame, tube, oquad, side_frame, bake_ao, to_kit, TONES
from ch7_shapes import ball, stud, torus

# The slots past the castle's: Chapter 7's props have all of them but C7_DaisTop (the dais's middle stone; Ch7PropArt adds it).
SLOTS = ["C7_Slate", "C7_Verdigris", "C7_Soot", "C7_Water", "C7_Brass", "C7_Board", "C7_GoldAged", "C7_DaisTop"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
C.LOOK.update({"C7_Slate": (0.08, 0.09, 0.1), "C7_Verdigris": (0.06, 0.24, 0.18), "C7_Soot": (0.09, 0.08, 0.07), "C7_Water": (0.12, 0.2, 0.22),
               "C7_Brass": (0.78, 0.55, 0.2), "C7_Board": (0.38, 0.24, 0.12),
               "C7_GoldAged": (0.32, 0.19, 0.05), "C7_DaisTop": (0.5, 0.36, 0.15)})

G = 0.004            # half a joint: each stone stands back this far from the line between it and the next
CH = 0.028           # a dressed stone's chamfer


def K(e, n, u):
    return to_kit(e, n, u)


def split(rng, a, b, size, avoid=(), clear=0.14):
    """Joints between a and b about `size` apart (a short span is one stone), none within `clear` of one in `avoid` (the course
    below), so no joint runs straight up through two courses."""
    n = max(1, round((b - a) / size))
    cuts = []
    for _ in range(400):
        cuts = [a + (b - a) * (k + rng.uniform(-0.28, 0.28)) / n for k in range(1, n)]
        if all(abs(c - v) > clear for c in cuts for v in avoid):
            break
    return [a] + cuts + [b]


def stone(mb, x0, x1, z0, z1, mat, proud, ch=(CH, CH, CH, CH)):
    """A dressed block's face in a wall's frame (face at y = 0 looking -y), like ch7_castle.stone_face but with each edge's chamfer
    its own (left, right, bottom, top): 0 leaves that edge square, for a stone cut flush at a length's end or set on the ground."""
    cl, cr, cb, ct = ch
    o = [(x0, 0.0, z0), (x1, 0.0, z0), (x1, 0.0, z1), (x0, 0.0, z1)]
    i = [(x0 + cl, -proud, z0 + cb), (x1 - cr, -proud, z0 + cb), (x1 - cr, -proud, z1 - ct), (x0 + cl, -proud, z1 - ct)]
    oquad(mb, i, mat, (0, -1, 0))
    for k, (n, c) in enumerate(zip(((0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0)), (cb, cr, ct, cl))):
        oquad(mb, [o[k], o[(k + 1) % 4], i[(k + 1) % 4], i[k]], mat, (n[0], -1.0 if c > 0 else 0.0, n[2]))


def prism(mb, e0, e1, prof, mat, open_edges=()):
    """A stone along east from e0 to e1 whose cross-section (north, up) is the convex polygon prof; open_edges: sides left out
    (one that lies on another stone)."""
    n = len(prof)
    cn = sum(p[0] for p in prof) / n
    cu = sum(p[1] for p in prof) / n
    for e, s in ((e0, -1), (e1, 1)):
        oquad(mb, [(e, a, b) for a, b in prof], mat, (s, 0, 0))
    for k in range(n):
        if k in open_edges:
            continue
        (a0, b0), (a1, b1) = prof[k], prof[(k + 1) % n]
        oquad(mb, [(e0, a0, b0), (e1, a0, b0), (e1, a1, b1), (e0, a1, b1)], mat, (0, (a0 + a1) / 2 - cn, (b0 + b1) / 2 - cu))


def cblock(mb, x0, x1, y0, y1, z0, z1, mat, ch=0.02, cb=None):
    """A dressed block: its vertical arrises and top edges chamfered by ch, its bottom edges by cb (0: square, set on the ground)."""
    cb = ch if cb is None else cb

    def ring(inset, cut, z):
        a0, a1, b0, b1 = x0 + inset, x1 - inset, y0 + inset, y1 - inset
        return [(a1 - cut, b0, z), (a1, b0 + cut, z), (a1, b1 - cut, z), (a1 - cut, b1, z), (a0 + cut, b1, z), (a0, b1 - cut, z), (a0, b0 + cut, z), (a0 + cut, b0, z)]
    rings = ([ring(cb, ch * 0.42, z0)] if cb > 0 else []) + [ring(0.0, ch, z0 + cb), ring(0.0, ch, z1 - ch), ring(ch, ch * 0.42, z1)]
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(8):
            a, b = r0[k], r0[(k + 1) % 8]
            oquad(mb, [a, b, r1[(k + 1) % 8], r1[k]], mat, ((a[0] + b[0]) / 2 - cx, (a[1] + b[1]) / 2 - cy, 0.0))
    oquad(mb, rings[-1], mat, (0, 0, 1))
    oquad(mb, rings[0], mat, (0, 0, -1))


# ---------------------------------------------------------------- the maze's walls

WALL_L, WALL_T, WALL_H = 2.0, 0.5, 2.6
FACE = 0.21                                    # the mortar's plane either side of the middle; stones to 0.245, the foot's to 0.25
COURSES = (0.34, 0.42, 0.38, 0.44, 0.40, 0.46)  # the same in every wall and post, so the bed joints run on round the maze
COPE = sum(COURSES)                            # 2.44: the coping's bed
END = 0.32                                     # the half stone flush at each end of every other course
END_TONE = "C7_Stone_A"


def wall_face(mb, rng, L):
    """One long face in its frame (x 0..L, face at y = 0 looking -y): the mortar, six courses, the foot course square on the ground."""
    oquad(mb, [(0.0, 0.002, 0.0), (L, 0.002, 0.0), (L, 0.002, COPE), (0.0, 0.002, COPE)], "C7_Mortar", (0, -1, 0))
    z, below = 0.0, []
    for k, h in enumerate(COURSES):
        zb, cb = (z, 0.0) if k == 0 else (z + G, CH)
        zt = z + h - G
        proud = 0.04 if k == 0 else 0.035
        if k % 2:
            # The ends' half stones: square where the next length's half stone stands against them, one tone, one depth.
            stone(mb, 0.0, END - G, zb, zt, END_TONE, proud, (0.0, CH, cb, CH))
            stone(mb, L - END + G, L, zb, zt, END_TONE, proud, (CH, 0.0, cb, CH))
            cuts = split(rng, END, L - END, 0.7, below)
        else:
            cuts = split(rng, 0.0, L, 0.7, below)
        for a, b in zip(cuts, cuts[1:]):
            stone(mb, a + G, b - G, zb, zt, rng.choice(TONES), proud + (rng.uniform(-0.006, 0.006) if k else 0.0), (CH, CH, cb, CH))
        below = cuts
        z += h


def coping(mb, rng, e0, e1, half=0.265, eave=2.54, ridge=WALL_H):
    """Saddleback coping stones along the top from e0 to e1 on a mortar bed, square-edged to the eave and weathered both ways to
    the ridge, a little over the faces as a drip; each stone back from the length's ends like from its neighbours."""
    foot = COPE + 0.02
    prism(mb, e0, e1, [(-0.255, COPE), (0.255, COPE), (0.255, foot), (-0.255, foot)], "C7_Mortar")
    cuts = split(rng, e0, e1, 0.66)
    c = 0.012
    for a, b in zip(cuts, cuts[1:]):
        prof = [(-half, foot), (half, foot), (half, eave - c), (half - c, eave), (0.0, ridge), (-half + c, eave), (-half, eave - c)]
        prism(mb, a + G, b - G, prof, rng.choice(TONES), open_edges=(0,))


def maze_wall(seed, name):
    rng = random.Random(seed)
    mb = MB(name)
    mb.push(to_kit)
    # Built along east, turned to run north (Unity z).
    mb.push(frame((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), (0.0, 1.0, 0.0)))
    h = WALL_L / 2
    # The two long faces, each walked with its face on the right: north (n = +FACE) east to west, south west to east.
    for start, end in (((h, FACE), (-h, FACE)), ((-h, -FACE), (h, -FACE))):
        fr, length = side_frame(start, end)
        mb.push(fr)
        wall_face(mb, rng, length)
        mb.pop()
    # The ends flat at e = +-1, where the next length or a post stands; the foot.
    for e, s in ((h, 1), (-h, -1)):
        oquad(mb, [(e, -FACE, 0.0), (e, FACE, 0.0), (e, FACE, COPE), (e, -FACE, COPE)], "C7_Mortar", (s, 0, 0))
    oquad(mb, [(-h, -FACE, 0.0), (h, -FACE, 0.0), (h, FACE, 0.0), (-h, FACE, 0.0)], "C7_Mortar", (0, 0, -1))
    coping(mb, rng, -h, h)
    mb.pop()
    mb.pop()
    return [(name, mb, (0.0, 0.0, 0.0))]


def maze_post():
    """A square post: a block of stone to each course (the walls' courses), mortar in the joints, a projecting band and a moulded
    cap stone over the walls' coping, a stone pyramid and a ball on its point."""
    rng = random.Random(1951)
    mb = MB("SM_MazeWall_Post")
    mb.push(to_kit)
    core = 0.27
    for x0, y0, x1, y1, n in ((-core, core, core, core, (0, 1, 0)), (core, -core, core, core, (1, 0, 0)), (-core, -core, core, -core, (0, -1, 0)), (-core, -core, -core, core, (-1, 0, 0))):
        oquad(mb, [(x0, y0, 0.3), (x1, y1, 0.3), (x1, y1, COPE + 0.03), (x0, y0, COPE + 0.03)], "C7_Mortar", n)
    z = 0.0
    for k, h in enumerate(COURSES):
        if k == 0:
            cblock(mb, -0.3, 0.3, -0.3, 0.3, 0.0, h - G, rng.choice(TONES), 0.022, 0.0)
        else:
            cblock(mb, -0.29, 0.29, -0.29, 0.29, z + G, z + h - G, rng.choice(TONES), 0.02)
        z += h
    cap = rng.choice(TONES)
    cblock(mb, -0.305, 0.305, -0.305, 0.305, COPE + G, 2.49, rng.choice(TONES), 0.01)
    cblock(mb, -0.325, 0.325, -0.325, 0.325, 2.49, 2.62, cap, 0.025, 0.03)
    # The pyramid from a little in from the cap's edge to a small square top, and the ball on it.
    base, top, r0, r1 = 2.62, 2.83, 0.29, 0.04
    corners = [(r0, r0), (-r0, r0), (-r0, -r0), (r0, -r0)]
    tops = [(r1, r1), (-r1, r1), (-r1, -r1), (r1, -r1)]
    for i in range(4):
        a, b = corners[i], corners[(i + 1) % 4]
        c, d = tops[(i + 1) % 4], tops[i]
        oquad(mb, [(a[0], a[1], base), (b[0], b[1], base), (c[0], c[1], top), (d[0], d[1], top)], cap, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 0.6))
    oquad(mb, [(t[0], t[1], top) for t in tops], cap, (0, 0, 1))
    ball(mb, (0.0, 0.0, top + 0.035), 0.035, cap, n=16, rings=8)
    mb.pop()
    return [("SM_MazeWall_Post", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- her dais

# N-213 v2 (the commander's choice B, 2026-11-08): the castle's own sandstone in broken courses, three steps of 0.2 in each cut,
# old brass on the steps' noses, iron rings; the middle stone darker and worn smooth. No verdigris, no black stone.
DAIS_R, DAIS_H = 1.5, 0.6
STEP_W = 0.4                           # half a step cut's width (the cut's sides are the planes y = +-STEP_W in its quarter's frame)
RC = 1.40                              # the drum's mortar core, the drum stones' backs
F_A, F_B = 1.49, 1.465                 # the plinth course's face, the second course's
Z_A, Z_B = 0.2, 0.52                   # the plinth course's top, the second course's; the coping from Z_B up to DAIS_H
R_MID = 0.95                           # the middle stone's edge (less a joint): the third riser
R_STEP2 = 1.22                         # the second riser; the first is the plinth's face line, F_A
TREAD_W = STEP_W - 0.006               # the treads' half width, clear of the cut's stone sides
STONE_TONES = TONES                    # the walls' three stones
TREAD_TONES = ("C7_Flag_A", "C7_Flag_A", "C7_Flag_B", "C7_Flag_C")   # walked on, like the yard's flags
BRASS, IRON = "C7_GoldAged", "C7_GateIron"

FACE = {"u0": (0, 0), "u1": (0, 1), "r0": (1, 0), "r1": (1, 1), "z0": (2, 0), "z1": (2, 1)}
INWARD = {"u0": (1.0, 0.0, 0.0), "u1": (-1.0, 0.0, 0.0), "r0": (0.0, 1.0, 0.0), "r1": (0.0, -1.0, 0.0), "z0": (0.0, 0.0, 1.0), "z1": (0.0, 0.0, -1.0)}


def grain(p, s, seed):
    """Noise in -1..1-ish at a point (u, r, z) of a block."""
    return noise.fractal(Vector((p[0] * s + seed, p[1] * s - seed, p[2] * s + 0.37 * seed)), 0.6, 2.0, 4)


def side(r, w):
    """The angle at radius r of the plane y = w (a step cut's side)."""
    return asin(max(-1.0, min(1.0, w / r)))


def dblock(mb, srng, r0, r1, e0, e1, z0, z1, mat, ch, hide=(), square=(), chip_edges=(), n_chips=(2, 4), amp=0.0025, dents=(), res=0.03):
    """A dressed stone of the dais in polar terms: radii r0..r1, from angle e0(r) to e1(r) (an end on a step cut's side follows its
    plane), z0..z1. Made as a box in (u along the arc in metres, r, z), its faces gridded about `res` apart with a row `ch` in from
    every edge; then every edge chamfered by ch but those in `square` (pairs of faces), a few chips knocked off the arrises in
    `chip_edges`, worn hollows (`dents`: centre (u, r, z), radius, depth, direction), its faces dressed a little uneven (amp, only ever
    inward, so it never grows past its size), and mapped round. A foot on the ground (z0 = 0) stays flat. hide: faces left out (on the
    core, on a bed, on the ground, against another stone). Faces: u0/u1 its ends, r0/r1 its back and face, z0/z1 its bed and top."""
    rm = (r0 + r1) / 2
    Lu = (e1(rm) - e0(rm)) * rm
    lo, hi = (0.0, r0, z0), (Lu, r1, z1)

    def axis(a, b):
        L = b - a
        k = max(1, round((L - 2 * ch) / res))
        return [a] + [a + ch + (L - 2 * ch) * i / k for i in range(k + 1)] + [b]
    ax = [axis(lo[d], hi[d]) for d in range(3)]
    last = [len(a) - 1 for a in ax]
    sq = {frozenset(e) for e in square}
    seed = srng.uniform(0.0, 100.0)
    chips = []
    for _ in range(srng.randint(*n_chips) if chip_edges else 0):
        f, g = srng.choice(chip_edges)
        p = [None, None, None]
        for face in (f, g):
            d, s = FACE[face]
            p[d] = hi[d] if s else lo[d]
        free = next(d for d in range(3) if p[d] is None)
        span = hi[free] - lo[free]
        p[free] = lo[free] + span * srng.uniform(0.08, 0.92)
        dr = Vector(INWARD[f]) + Vector(INWARD[g])
        chips.append((Vector(p), srng.uniform(0.03, 0.08), srng.uniform(0.01, 0.024), dr.normalized()))
    hollows = [(Vector(c), rad, depth, Vector(dr).normalized()) for c, rad, depth, dr in dents]
    moved = {}

    def place(i, j, k):
        key = (i, j, k)
        if key in moved:
            return moved[key]
        p = Vector((ax[0][i], ax[1][j], ax[2][k]))
        idx = (i, j, k)
        on = [f for f, (d, s) in FACE.items() if idx[d] == (last[d] if s else 0)]
        q = p.copy()
        for f in on:
            if any(frozenset((f, g)) not in sq for g in on if g != f):
                q += Vector(INWARD[f]) * (ch / 2)
        if not (z0 <= 1e-6 and k == 0):
            for c, rad, depth, dr in chips + hollows:
                dd = (p - c).length
                if dd < rad:
                    q += dr * depth * (1 - (dd / rad) ** 2) ** 2
            n = Vector((0.0, 0.0, 0.0))
            for f in on:
                n += Vector(INWARD[f])
            if n.length > 0:
                q += n.normalized() * amp * (0.5 + 0.5 * (0.6 * grain(p, 5.0, seed) + 0.4 * grain(p, 19.0, seed + 3.0)))
        u, r, z = q
        a = e0(r) + (e1(r) - e0(r)) * u / Lu
        out = ((r * cos(a), r * sin(a), z), q)
        moved[key] = out
        return out

    ids = {}

    def vid(key):
        if key not in ids:
            ids[key] = mb.v(*place(*key)[0])
        return ids[key]
    for f, (d, s) in FACE.items():
        if f in hide:
            continue
        a, b = [t for t in range(3) if t != d]
        fixed = last[d] if s else 0
        out = -Vector(INWARD[f])

        def raw(key):
            u, r, z = ax[0][key[0]], ax[1][key[1]], ax[2][key[2]]
            ang = e0(r) + (e1(r) - e0(r)) * u / Lu
            return Vector((r * cos(ang), r * sin(ang), z))

        def keys_at(x, y):
            keys = []
            for xx, yy in ((x, y), (x + 1, y), (x + 1, y + 1), (x, y + 1)):
                key = [0, 0, 0]
                key[d], key[a], key[b] = fixed, xx, yy
                keys.append(tuple(key))
            return keys
        # Which way the face's grid winds, once for the whole face, from the undressed box in the middle of it (a quad folded by a
        # chip must still wind with its neighbours).
        mk = keys_at(last[a] // 2, last[b] // 2)
        pts = [raw(k) for k in mk]
        mid = Vector((ax[0][mk[0][0]], ax[1][mk[0][1]], ax[2][mk[0][2]])) + out * 0.001
        ang = e0(mid[1]) + (e1(mid[1]) - e0(mid[1])) * mid[0] / Lu
        hint = Vector((mid[1] * cos(ang), mid[1] * sin(ang), mid[2])) - pts[0]
        flip = (pts[2] - pts[0]).cross(pts[3] - pts[1]).dot(hint) < 0
        for x in range(last[a]):
            for y in range(last[b]):
                ring = [vid(kk) for kk in keys_at(x, y)]
                mb.face(ring[::-1] if flip else ring, mat)


def nosing(mb, r, z, w):
    """Old brass angle over a step's square nose (radius r, height z) across the cut (half width w): a 35 mm leg on the tread and one
    down the riser, 4 mm thick, clear of the stone by 0.8 mm; brass rivets along the tread's leg."""
    g, th, leg = 0.0008, 0.004, 0.026
    sec = [(-leg, g), (g, g), (g, -leg), (g + th, -leg), (g + th, g + th), (-leg, g + th)]
    lim = side(r, w)
    n = 18
    path = [(r * cos(-lim + 2 * lim * j / n), r * sin(-lim + 2 * lim * j / n), z) for j in range(n + 1)]
    tube(mb, path, sec, BRASS, caps=False, hard=True, up=(0.0, 0.0, 1.0))
    for a, sgn in ((-lim, -1.0), (lim, 1.0)):
        at = lambda s, t: ((r + s) * cos(a), (r + s) * sin(a), z + t)
        tang = (-sin(a) * sgn, cos(a) * sgn, 0.0)
        oquad(mb, [at(-leg, g), at(g + th, g), at(g + th, g + th), at(-leg, g + th)], BRASS, tang)
        oquad(mb, [at(g, -leg), at(g + th, -leg), at(g + th, g), at(g, g)], BRASS, tang)
    k = max(2, round(2 * lim * r / 0.13))
    for j in range(k):
        a = -lim + 2 * lim * (j + 0.5) / k
        stud(mb, ((r - 0.013) * cos(a), (r - 0.013) * sin(a), z + g + th), (0.0, 0.0, 1.0), 0.005, BRASS, n=10)


def iron_ring(mb, a, z, r_face):
    """A tethering ring on the drum's face at angle a, height z: a forged plate, an eye standing out of it, a ring through the eye
    hanging against the stone."""
    n = (cos(a), sin(a), 0.0)
    t = (-sin(a), cos(a), 0.0)
    c = (r_face * cos(a), r_face * sin(a), z)
    mb.push(frame(c, n, t))
    # The plate: x along the face, y up, z out of the face; its back a little into the stone (the face is curved and dressed).
    cblock(mb, -0.034, 0.034, -0.03, 0.03, -0.004, 0.007, IRON, ch=0.003, cb=0.0)
    mb.pop()
    out = 0.016
    eye = (c[0] + n[0] * out, c[1] + n[1] * out, z + 0.004)
    torus(mb, eye, t, 0.011, 0.011, 0.0035, IRON, seg=12, sides=6, x_hint=n)
    # The ring through the eye, its top at the eye's middle, hanging and leaning back till its foot is 4 mm off the stone.
    R, wire = 0.042, 0.0045
    lean = asin((out - (wire + 0.004)) / (2 * R))
    down = (-n[0] * sin(lean), -n[1] * sin(lean), -cos(lean))
    ctr = (eye[0] + down[0] * R, eye[1] + down[1] * R, eye[2] + down[2] * R)
    axis = (n[0] * cos(lean), n[1] * cos(lean), -sin(lean))
    torus(mb, ctr, axis, R, R, wire, IRON, seg=24, sides=8, x_hint=t)


def middle_stone(mb, rng):
    """The round stone she stands on, 1.9 m across, its top at DAIS_H: darker than the rest and worn smooth, a shallow hollow worn
    where she stands, a small chamfer round its edge and a few chips off it (none where the brass is), its side down into the steps'
    cuts."""
    R, ch = R_MID - G, 0.008
    m = 192
    seed = rng.uniform(0.0, 100.0)
    cut = [q * pi / 2 for q in range(4)]
    lim = side(R, STEP_W) + 0.06
    chips = []
    while len(chips) < 5:
        a = rng.uniform(0.0, tau)
        if all(abs((a - c + pi) % tau - pi) > lim for c in cut):
            chips.append((a, rng.uniform(0.03, 0.06), rng.uniform(0.005, 0.012)))

    def chip(a, w):
        d = 0.0
        for ca, rad, depth in chips:
            q = abs((a - ca + pi) % tau - pi) * R
            q = sqrt(q * q + w * w)
            if q < rad:
                d += depth * (1 - (q / rad) ** 2) ** 2
        return d

    def top(r, a):
        x, y = r * cos(a), r * sin(a)
        return (DAIS_H - 0.0035 * exp(-(r / 0.4) ** 2) - 0.0012 * (0.5 + 0.5 * noise.fractal(Vector((x * 3 + seed, y * 3, seed)), 0.6, 2.0, 3))
                - chip(a, R - ch - r))
    radii = [R - ch] + [R - ch - 0.025 * i for i in range(1, 5)] + [R - ch - 0.1 - (R - ch - 0.1 - 0.04) * i / 18 for i in range(1, 19)]
    rings = [[(r * cos(tau * j / m), r * sin(tau * j / m), top(r, tau * j / m)) for j in range(m)] for r in radii]
    ids = [[mb.v(*p) for p in ring] for ring in rings]
    # Outer ring to inner, counter-clockwise: these windings face up.
    for A, Bb in zip(ids, ids[1:]):
        for j in range(m):
            mb.face([A[j], A[(j + 1) % m], Bb[(j + 1) % m], Bb[j]], "C7_DaisTop", smooth=True)
    hub = mb.v(0.0, 0.0, top(0.0, 0.0))
    for j in range(m):
        mb.face([ids[-1][j], ids[-1][(j + 1) % m], hub], "C7_DaisTop", smooth=True)
    # The chamfer and the side, flat shaded, on vertices of their own.
    ang = [tau * j / m for j in range(m)]
    rim_in = [((R - ch) * cos(a), (R - ch) * sin(a), top(R - ch, a)) for a in ang]
    edge = [(R * cos(a), R * sin(a), top(R - ch, a) - ch) for a in ang]
    foot = [(R * cos(a), R * sin(a), 0.3) for a in ang]
    for j in range(m):
        k = (j + 1) % m
        a = tau * (j + 0.5) / m
        oquad(mb, [rim_in[j], rim_in[k], edge[k], edge[j]], "C7_DaisTop", (cos(a), sin(a), 1.0))
        oquad(mb, [edge[j], edge[k], foot[k], foot[j]], "C7_DaisTop", (cos(a), sin(a), 0.0))


def dais():
    """Her dais, 3 m across and 0.6 high, in the castle's own stone: a plinth course and a second course of curved stones, their
    joints broken, the first and last of the second course long enough to make the step cuts' sides; a coping of two slabs to the
    quarter round the middle stone, a little over the drum's face; in each of the four cuts three steps of 0.2 (the third the middle
    stone's edge), their noses in old brass; an iron ring on the drum in each quarter. Mortar behind the joints."""
    rng = random.Random(1952)
    mb = MB("SM_WitchDais")
    mb.push(to_kit)
    W = STEP_W
    for q in range(4):
        # Each quarter in its own frame turned q right angles: its step cut along local x, the quarter's stones from it to the next.
        mb.push(frame((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), (cos(q * pi / 2), sin(q * pi / 2), 0.0)))
        q0 = lambda r: side(r, W)
        q1 = lambda r: pi / 2 - side(r, W)
        # Mortar: the core behind the drum stones, the beds under the second course and the coping (seen in the joints).
        m = 40
        core = [(RC - 0.004) * cos(q0(RC) + (q1(RC) - q0(RC)) * j / m) for j in range(m + 1)], [(RC - 0.004) * sin(q0(RC) + (q1(RC) - q0(RC)) * j / m) for j in range(m + 1)]
        for j in range(m):
            oquad(mb, [(core[0][j], core[1][j], 0.0), (core[0][j + 1], core[1][j + 1], 0.0), (core[0][j + 1], core[1][j + 1], Z_B),
                       (core[0][j], core[1][j], Z_B)], "C7_Mortar", (core[0][j], core[1][j], 0.0))
        for z, r0, r1 in ((Z_A, RC - 0.004, F_B - 0.012), (Z_B, R_MID + G, F_B - 0.012)):
            for j in range(m):
                pa = [(r * cos(q0(r) + (q1(r) - q0(r)) * t), r * sin(q0(r) + (q1(r) - q0(r)) * t), z) for r, t in ((r0, j / m), (r1, j / m), (r1, (j + 1) / m), (r0, (j + 1) / m))]
                oquad(mb, pa, "C7_Mortar", (0, 0, 1))
        # The plinth course, square on the ground, its top showing as a ledge in front of the second course.
        below = []
        lo, hi = q0(F_A), q1(F_A)
        cuts = split(rng, lo, hi, 0.5 / F_A, (), 0.12 / F_A)
        for k in range(len(cuts) - 1):
            e0 = q0 if k == 0 else (lambda c: lambda r: c + G / r)(cuts[k])
            e1 = q1 if k == len(cuts) - 2 else (lambda c: lambda r: c - G / r)(cuts[k + 1])
            ends = ("u0",) if k == 0 else ()
            ends += ("u1",) if k == len(cuts) - 2 else ()
            dblock(mb, random.Random(rng.random()), RC, F_A - rng.uniform(0.0, 0.007), e0, e1, 0.0, Z_A - G, rng.choice(STONE_TONES), rng.uniform(0.016, 0.026),
                   hide=("r0", "z0"), square=[(f, "z0") for f in ("u0", "u1", "r0", "r1")],
                   chip_edges=[("r1", "z1")] + [(f, "z1") for f in ends])
        below = cuts[1:-1]
        # The second course: its two end stones run back to the middle stone and make the cuts' sides above the treads.
        cuts = split(rng, lo, hi, 0.62 / F_B, below, 0.14 / F_B)
        for k in range(len(cuts) - 1):
            first, lastk = k == 0, k == len(cuts) - 2
            e0 = q0 if first else (lambda c: lambda r: c + G / r)(cuts[k])
            e1 = q1 if lastk else (lambda c: lambda r: c - G / r)(cuts[k + 1])
            quoin = first or lastk
            ends = ("u0",) if first else ("u1",) if lastk else ()
            dblock(mb, random.Random(rng.random()), (R_MID + G) if quoin else RC, F_B + rng.uniform(-0.006, 0.004), e0, e1, Z_A + G, Z_B - G, rng.choice(STONE_TONES),
                   rng.uniform(0.016, 0.026), hide=("r0", "z0", "z1"),
                   chip_edges=[("r1", "z1"), ("r1", "z0")] + [(f, "r1") for f in ends] + [(f, "z1") for f in ends])
        # The coping: two slabs to the quarter from the middle stone to the edge, over the drum's face.
        A = pi / 4 + rng.uniform(-0.06, 0.06)
        for e0, e1, ends in ((q0, lambda r: A - G / r, ("u0",)), (lambda r: A + G / r, q1, ("u1",))):
            dblock(mb, random.Random(rng.random()), R_MID + G, DAIS_R, e0, e1, Z_B + G, DAIS_H, rng.choice(STONE_TONES), 0.018,
                   hide=("r0",), chip_edges=[("r1", "z1")] * 2 + [(f, "z1") for f in ends] + [(f, "r1") for f in ends], amp=0.0014,
                   dents=[((0.5 * (e1(1.2) - e0(1.2)) * 1.225, 1.22, DAIS_H), 0.35, 0.003, (0.0, 0.0, -1.0))])
        # The iron ring on the second course, halfway round the quarter.
        iron_ring(mb, pi / 4 + rng.uniform(-0.12, 0.12), 0.405, F_B)
        # The cut at local angle 0: two treads (the third step is the middle stone's edge), square noses under the brass, worn hollow
        # in the middle near their noses.
        t0, t1 = (lambda r: -side(r, TREAD_W)), (lambda r: side(r, TREAD_W))
        # The second tread's back 3 mm off the middle stone's side (which comes down to it), not a whole joint: nothing shows there.
        for r0, r1, z1 in ((R_STEP2 + G, F_A, Z_A), (R_MID - G + 0.003, R_STEP2 - G, 2 * Z_A)):
            mid_u = (t1((r0 + r1) / 2) - t0((r0 + r1) / 2)) * (r0 + r1) / 4
            dblock(mb, random.Random(rng.random()), r0, r1, t0, t1, 0.0, z1, rng.choice(TREAD_TONES), 0.014, hide=("z0",),
                   square=[(f, "z0") for f in ("u0", "u1", "r0", "r1")] + [("r1", "z1")], chip_edges=[("u0", "z1"), ("u1", "z1"), ("r0", "z1")],
                   n_chips=(1, 2), amp=0.0012, dents=[((mid_u, r1 - 0.06, z1), 0.22, 0.004, (0.0, 0.0, -1.0))])
        for r, z in ((F_A, Z_A), (R_STEP2 - G, 2 * Z_A), (R_MID - G, DAIS_H)):
            nosing(mb, r, z, TREAD_W - 0.004)
        mb.pop()
    middle_stone(mb, rng)
    mb.pop()
    return [("SM_WitchDais", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the rain barrel

BARREL_H, R_HEAD, R_BILGE = 1.1, 0.285, 0.335


def r_at(z):
    t = (z / BARREL_H) * 2 - 1
    return R_HEAD + (R_BILGE - R_HEAD) * (1 - t * t)


def board(mb, ya, yb, rim, z0, z1, mat, n=6):
    """A lid's board: the strip ya..yb of a disc of radius `rim`, its ends cut round, z0 to z1."""
    right = [(sqrt(max(rim * rim - y * y, 1e-6)), y) for y in [ya + (yb - ya) * k / n for k in range(n + 1)]]
    poly = right + [(-x, y) for x, y in reversed(right)]
    cy = (ya + yb) / 2
    oquad(mb, [(x, y, z1) for x, y in poly], mat, (0, 0, 1))
    oquad(mb, [(x, y, z0) for x, y in poly], mat, (0, 0, -1))
    for k in range(len(poly)):
        (xa, y0), (xb, y1) = poly[k], poly[(k + 1) % len(poly)]
        oquad(mb, [(xa, y0, z0), (xb, y1, z0), (xb, y1, z1), (xa, y0, z1)], mat, ((xa + xb) / 2, (y0 + y1) / 2 - cy, 0.0))


def rain_barrel():
    """A cask stood on end: its staves bellied, their joints, four iron hoops riveted, the head's chime; inside, water a hand below
    the rim; the lid in two halves of three boards on two battens, the north half folded back on its hinges over the south half;
    a brass tap low down on the south side."""
    mb = MB("SM_RainBarrel")
    mb.push(to_kit)
    H = BARREL_H
    n_st = 22                                   # staves; the lathe has two sides to each, its joints on every other vertex
    water = H - 0.13
    prof = [(0.0, 0.0), (r_at(0.0) - 0.012, 0.0), (r_at(0.0), 0.012)] + [(r_at(H * i / 12), H * i / 12) for i in range(1, 12)]
    prof += [(r_at(H), H - 0.012), (r_at(H) - 0.01, H), (r_at(H) - 0.028, H), (r_at(H) - 0.03, H - 0.03), (r_at(water) - 0.03, water)]
    p = ec_kit.P("C7_GateWood")
    for q in prof:
        p = p.to(*q)
    ec_kit.lathe(mb, p.m("C7_Water").to(0.0, water), 2 * n_st)
    # The staves' joints: dark lines along the outside, sunk a little into it.
    for k in range(n_st):
        a = tau * k / n_st
        path = [((r_at(z) + 0.0004) * cos(a), (r_at(z) + 0.0004) * sin(a), z) for z in [0.014 + (H - 0.028) * i / 12 for i in range(13)]]
        tube(mb, path, [(-0.0022, -0.0012), (0.0022, -0.0012), (0.0022, 0.0012), (-0.0022, 0.0012)], "C7_Soot", hard=True, normals=(cos(a), sin(a), 0.0))
    # The hoops: flat iron bands following the staves' slope, two near each head, six rivets each.
    for zc, w in ((0.085, 0.042), (0.29, 0.036), (H - 0.29, 0.036), (H - 0.085, 0.042)):
        slope = (r_at(zc + 0.01) - r_at(zc - 0.01)) / 0.02
        sec = [(-0.0015 - slope * w / 2, -w / 2), (0.0045 - slope * w / 2, -w / 2), (0.0045 + slope * w / 2, w / 2), (-0.0015 + slope * w / 2, w / 2)]
        rr = r_at(zc)
        m = 64
        tube(mb, [(rr * cos(tau * k / m), rr * sin(tau * k / m), zc) for k in range(m)], sec, "C7_GateIron", closed=True, hard=True, up=(0.0, 0.0, 1.0))
        for k in range(6):
            a = tau * (k + 0.25) / 6
            stud(mb, ((rr + 0.0045) * cos(a), (rr + 0.0045) * sin(a), zc), (cos(a), sin(a), 0.0), 0.007, "C7_GateIron", n=8)
    # The lid and the tap in a frame turned so that its -y is west: the barrel stands against the castle's west wall, so its open
    # half and its tap face east, where she comes from.
    mb.push(frame((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), (0.0, -1.0, 0.0)))
    # The lid. Its west half lies on the chime; the east half, hinged along the middle on its top, is folded back over it, its
    # battens upwards, two hinge leaves between them.
    rim = r_at(H) - 0.004
    lid_t, leaf = 0.022, 0.003

    def half_lid(sign):
        # In the lid's frame: the hinge line along x at y = 0, the half reaching to y = sign * rim, its boards from z 0 to lid_t.
        edges = [k * rim / 3 for k in range(4)]
        for i in range(3):
            ya, yb = sorted((sign * (edges[i] + (0.0015 if i else 0.0)), sign * (edges[i + 1] - (0.0015 if i < 2 else 0.0))))
            board(mb, ya, yb, rim, 0.0, lid_t, "C7_Board")
        for x in (-0.13, 0.13):
            C.box(mb, x - 0.022, x + 0.022, sign * 0.03, sign * 0.19, -0.018, 0.0, "C7_Board", 0.003)
    mb.push(frame((0.0, 0.0, H), (0.0, 0.0, 1.0), (1.0, 0.0, 0.0)))
    half_lid(-1)
    mb.pop()
    top = H + lid_t + 2 * leaf
    mb.push(frame((0.0, 0.0, top + lid_t), (0.0, 0.0, -1.0), (1.0, 0.0, 0.0)))
    half_lid(1)
    mb.pop()
    for x in (-0.13, 0.13):
        C.box(mb, x - 0.02, x + 0.02, -0.075, -0.002, H + lid_t, H + lid_t + leaf, "C7_GateIron", 0.0008)
        C.box(mb, x - 0.02, x + 0.02, -0.075, -0.002, H + lid_t + leaf, top, "C7_GateIron", 0.0008)
        tube(mb, [(x - 0.021, 0.004, H + lid_t + leaf), (x + 0.021, 0.004, H + lid_t + leaf)], C.circle(0.0065, 10), "C7_GateIron")
    # The tap: a wooden boss through a stave, a brass spout bending down, the key on top.
    zt, out = 0.17, (0.0, 1.0, 0.0)
    r0 = r_at(zt)
    P = lambda d, z: (out[0] * (r0 + d), out[1] * (r0 + d), z)
    tube(mb, [P(-0.01, zt), P(0.035, zt)], C.circle(0.03, 14), "C7_GateWood")
    tube(mb, [P(0.03, zt), P(0.08, zt), P(0.1, zt - 0.012), P(0.108, zt - 0.045)], C.circle(0.012, 12), "C7_Brass")
    tube(mb, [P(0.06, zt + 0.008), P(0.06, zt + 0.045)], C.circle(0.006, 8), "C7_Brass")
    C.box(mb, -0.026, 0.026, out[1] * (r0 + 0.06) - 0.004, out[1] * (r0 + 0.06) + 0.004, zt + 0.042, zt + 0.058, "C7_Brass", 0.002)
    mb.pop()
    mb.pop()
    return [("SM_RainBarrel", mb, (0.0, 0.0, 0.0))]


PARTS = {"SM_MazeWall_2m": (lambda: maze_wall(1950, "SM_MazeWall_2m"), 1.5), "SM_MazeWall_2m_B": (lambda: maze_wall(19501, "SM_MazeWall_2m_B"), 1.5),
         "SM_MazeWall_Post": (maze_post, 1.5), "SM_WitchDais": (dais, 1.0), "SM_RainBarrel": (rain_barrel, 0.5)}
VIEWS = {"SM_MazeWall_2m": [("q", K(4.0, -3.2, 2.2), K(0.0, 0.0, 1.3)), ("end", K(-0.5, -3.4, 1.5), K(0.0, 0.0, 1.3)), ("top", K(1.8, -1.2, 3.6), K(0.0, 0.0, 2.5)),
                            ("foot", K(1.6, -1.4, 0.35), K(0.0, 0.0, 0.3))],
         "SM_MazeWall_2m_B": [("q", K(4.0, -3.2, 2.2), K(0.0, 0.0, 1.3))],
         "SM_MazeWall_Post": [("q", K(2.2, -2.6, 2.0), K(0.0, 0.0, 1.45)), ("top", K(0.9, -1.0, 3.5), K(0.0, 0.0, 2.7)), ("foot", K(1.0, -1.2, 0.4), K(0.0, 0.0, 0.35))],
         "SM_WitchDais": [("q", K(3.6, -4.4, 2.6), K(0.0, 0.0, 0.2)), ("steps", K(3.4, -0.9, 0.9), K(1.0, 0.0, 0.2)), ("above", K(0.0, -1.5, 5.5), K(0.0, 0.0, 0.0)),
                          ("eye", K(-3.2, 2.2, 1.6), K(0.0, 0.0, 0.3)), ("edge", K(1.2, -2.1, 0.7), K(0.6, -1.3, 0.3)),
                          ("ring", K(2.0, 1.7, 0.55), K(1.04, 1.04, 0.38)), ("nose", K(2.1, -0.55, 0.75), K(1.15, 0.0, 0.3))],
         "SM_RainBarrel": [("q", K(2.2, -1.6, 1.7), K(0.0, 0.0, 0.7)), ("in", K(0.9, 0.2, 1.95), K(0.0, 0.0, 1.0)), ("tap", K(1.3, -0.3, 0.55), K(0.3, 0.0, 0.25)),
                           ("lid", K(-0.6, -0.9, 1.5), K(-0.05, 0.0, 1.12))]}
ASSEMBLY_VIEWS = [("run", K(0.0, -6.5, 2.3), K(0.0, 0.0, 1.2)), ("seam", K(-1.0, -1.6, 1.4), K(-1.0, 0.0, 1.2)), ("corner", K(5.0, -2.5, 2.4), K(3.0, 0.5, 1.4)),
                  ("along", K(-5.5, -0.9, 1.7), K(3.0, 0.0, 1.3)), ("cap", K(3.9, -0.9, 3.1), K(3.0, 0.0, 2.6))]


def materials():
    mats = C.materials()
    for m in mats:
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        if m.name == "C7_Water":
            b.inputs["Roughness"].default_value = 0.04
        elif m.name == "C7_Brass":
            b.inputs["Metallic"].default_value = 0.9
            b.inputs["Roughness"].default_value = 0.35
        elif m.name in ("C7_GateIron", "C7_Verdigris"):
            b.inputs["Roughness"].default_value = 0.6
        elif m.name == "C7_Slate":
            b.inputs["Roughness"].default_value = 0.55
        elif m.name == "C7_GoldAged":
            b.inputs["Metallic"].default_value = 0.85
            b.inputs["Roughness"].default_value = 0.45
        elif m.name == "C7_DaisTop":
            b.inputs["Roughness"].default_value = 0.4
    return mats


def build(part):
    B.clean_scene()
    mats = materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


def light(folder):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0.0, 0.0, -0.0005))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.42, 0.36, 0.14, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.25, 0.45, 0.9), horizon=(0.75, 0.82, 0.9), strength=1.0)
    B.sun(azimuth_deg=300, elevation_deg=38, energy=3.6)


def shoot(obs, folder, part):
    light(folder)
    for tag, eye, target in VIEWS[part]:
        B.camera(eye, target, 35.0)
        B.render(f"{folder}/{part}_{tag}.png", 960, 640, 24)


def assembly(folder):
    """A run of three lengths (A, B, A turned round) between two posts, turning north at the east post into a fourth length and a
    post at its end: the joints between lengths, at the posts and at a corner."""
    B.clean_scene()
    mats = materials()
    made = {}
    for part in ("SM_MazeWall_2m", "SM_MazeWall_2m_B", "SM_MazeWall_Post"):
        name, mb, _ = PARTS[part][0]()[0]
        made[part] = B.to_object(mb, mats)
    place = [("SM_MazeWall_2m", -2.0, 0.0, pi / 2), ("SM_MazeWall_2m_B", 0.0, 0.0, pi / 2), ("SM_MazeWall_2m", 2.0, 0.0, -pi / 2), ("SM_MazeWall_2m_B", 3.0, 1.0, 0.0),
             ("SM_MazeWall_Post", -3.0, 0.0, 0.0), ("SM_MazeWall_Post", 3.0, 0.0, 0.0), ("SM_MazeWall_Post", 3.0, 2.0, 0.0)]
    used = set()
    for part, e, n, turn in place:
        src = made[part]
        ob = src if part not in used else src.copy()
        if ob is not src:
            bpy.context.scene.collection.objects.link(ob)
        used.add(part)
        ob.location = K(e, n, 0.0)
        ob.rotation_euler = (0.0, 0.0, turn)
    bpy.context.view_layer.update()
    light(folder)
    for tag, eye, target in ASSEMBLY_VIEWS:
        B.camera(eye, target, 35.0)
        B.render(f"{folder}/Assembly_{tag}.png", 960, 640, 24)


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    B.sky_world(strength=1.0)
    for ob in obs:
        bake_ao(ob, samples=128, distance=PARTS[part][1])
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
    if "--assembly" in args and "--sheet" in args:
        assembly(args[args.index("--sheet") + 1])
