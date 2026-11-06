"""Chapter 7's maze in the Witch's castle (N-195, Chapter 7's order of 2026-11-07): the pieces that rise out of the yard's floor
when the fight starts, in the castle's yellow dressed stone (ch7_castle.py), and the two things in it.

  SM_MazeWall_2m      2.0 m long along Unity z (Ch7BuilderMaze lays a length along its z, yaw 90 for one along x), 0.5 thick
                      (x), 2.6 high: dressed stone on both faces in the same six courses as the
                      posts, a saddleback coping. Lengths butt end to end in any order and either way round: in every other course
                      a half stone stands flush at each end, so two ends make one stone across the joint, and the courses between
                      have an ordinary joint there. SM_MazeWall_2m_B: the same with other stones, to alternate along a run.
  SM_MazeWall_Post    0.6 x 0.6 x 2.9: a square post for corners and the ends of walls: a block of stone to each of the walls'
                      courses, a moulded cap over the walls' coping, a stone pyramid and ball.
  SM_WitchDais        Where she stands: a drum of black stone 3.0 m across and 0.45 high, two steps cut into it on each of the
                      four sides, 0.8 m wide (so it stays 3 m across in its square of the maze), its steps' risers arcs round the middle;
                      verdigris copper round the top's edge, on the steps' noses and a ring inlaid round the middle stone.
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
from math import asin, cos, pi, sin, sqrt, tau

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_castle as C   # the castle's stone, its kit and its slots
from ch7_castle import B, MB, ec_kit, frame, tube, oquad, side_frame, bake_ao, to_kit, TONES
from ch7_shapes import ball, stud

# The slots past the castle's: Chapter 7's props have all of them but the verdigris (Ch7PropArt adds it for the dais).
SLOTS = ["C7_Slate", "C7_Verdigris", "C7_Soot", "C7_Water", "C7_Brass", "C7_Board"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
C.LOOK.update({"C7_Slate": (0.08, 0.09, 0.1), "C7_Verdigris": (0.06, 0.24, 0.18), "C7_Soot": (0.09, 0.08, 0.07), "C7_Water": (0.12, 0.2, 0.22),
               "C7_Brass": (0.78, 0.55, 0.2), "C7_Board": (0.38, 0.24, 0.12)})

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

DAIS_R, DAIS_H = 1.5, 0.45
STEP_W = 0.4                           # half a step's width
RC = 1.44                              # the drum's core; its stones stand proud of it
R_LAND, R_MID, R_PLINTH = 0.9, 1.2, 1.49   # the top's edge in a step's cut, the risers between the steps, the plinth's face
Z_A, Z_B = 0.15, 0.38                  # the drum's two courses' tops; the top slabs from Z_B to DAIS_H


def rows(r, e0, e1, d, z, m):
    """m + 1 points along the arc of radius r from angle e0(r, d) to e1(r, d) at height z."""
    a0, a1 = e0(r, d), e1(r, d)
    return [(r * cos(a0 + (a1 - a0) * j / m), r * sin(a0 + (a1 - a0) * j / m), z) for j in range(m + 1)]


def strip(mb, A, Bs, mat, hint):
    for j in range(len(A) - 1):
        oquad(mb, [A[j], A[j + 1], Bs[j + 1], Bs[j]], mat, hint(j))


def radial(p, s=1.0, up=0.0):
    return (s * p[0], s * p[1], up)


def arc_slab(mb, r0, r1, e0, e1, z0, z1, mat, ch, inner=True, seg=0.04):
    """A curved stone between radii r0 and r1, from angle e0(r, d) to e1(r, d) (an end can follow a straight cut, such as a step's
    side: d is how far in from it), z0 to z1; its top edges chamfered by ch; its foot open, on what is under it."""
    m = max(2, int(abs(e1(r1, 0.0) - e0(r1, 0.0)) * r1 / seg) + 1)
    top_in, top_out = rows(r0 + ch, e0, e1, ch, z1, m), rows(r1 - ch, e0, e1, ch, z1, m)
    edge_in, edge_out = rows(r0, e0, e1, 0.0, z1 - ch, m), rows(r1, e0, e1, 0.0, z1 - ch, m)
    foot_in, foot_out = rows(r0, e0, e1, 0.0, z0, m), rows(r1, e0, e1, 0.0, z0, m)
    # The top in rings a hand apart, so the shade baked into its corners does not run in streaks across it.
    k = max(1, round((r1 - r0 - 2 * ch) / 0.1))
    tops = [top_in] + [rows(r0 + ch + (r1 - r0 - 2 * ch) * i / k, e0, e1, ch, z1, m) for i in range(1, k)] + [top_out]
    for a, b in zip(tops, tops[1:]):
        strip(mb, a, b, mat, lambda j: (0, 0, 1))
    strip(mb, top_out, edge_out, mat, lambda j: radial(top_out[j], 1.0, 1.0))
    strip(mb, edge_out, foot_out, mat, lambda j: radial(edge_out[j]))
    if inner:
        strip(mb, edge_in, top_in, mat, lambda j: radial(edge_in[j], -1.0, 1.0))
        strip(mb, foot_in, edge_in, mat, lambda j: radial(edge_in[j], -1.0))
    for j, s in ((0, -1.0), (m, 1.0)):
        a = e0(r1, 0.0) if j == 0 else e1(r1, 0.0)
        tang = (-sin(a) * s, cos(a) * s, 0.0)
        oquad(mb, [edge_in[j], edge_out[j], top_out[j], top_in[j]], mat, (tang[0], tang[1], 1.0))
        oquad(mb, [foot_in[j], foot_out[j], edge_out[j], edge_in[j]], mat, tang)


def drum_stone(mb, proud, b0, b1, f0, f1, z0, z1, mat, cb, ct, seg=0.04):
    """A curved stone's face on the drum: its back on the core (radius RC) from angle b0 to b1, its face `proud` of it from f0 to f1
    (where an end's face and back angles differ it is chamfered; a flush end lies in the step cut's plane), z0 to z1, its bottom
    and top chamfered by cb and ct."""
    rf = RC + proud
    m = max(2, int((b1 - b0) * RC / seg) + 1)
    F = lambda t, z: (rf * cos(f0 + (f1 - f0) * t), rf * sin(f0 + (f1 - f0) * t), z)
    Bk = lambda t, z: (RC * cos(b0 + (b1 - b0) * t), RC * sin(b0 + (b1 - b0) * t), z)
    fb = [F(j / m, z0 + cb) for j in range(m + 1)]
    ft = [F(j / m, z1 - ct) for j in range(m + 1)]
    bb = [Bk(j / m, z0) for j in range(m + 1)]
    bt = [Bk(j / m, z1) for j in range(m + 1)]
    strip(mb, fb, ft, mat, lambda j: radial(fb[j]))
    strip(mb, ft, bt, mat, lambda j: radial(ft[j], 1.0, 1.0))
    strip(mb, bb, fb, mat, lambda j: radial(fb[j], 1.0 if cb > 0 else 0.0, -1.0))
    for j, s in ((0, -1.0), (m, 1.0)):
        a = f0 if j == 0 else f1
        oquad(mb, [bb[j], bt[j], ft[j], fb[j]], mat, (-sin(a) * s, cos(a) * s, 0.0))


def dais():
    """The drum in two courses of curved black stones broken at the four step cuts, under a ring of eight slabs round a round middle
    stone; in each cut two steps whose risers are arcs round the middle; verdigris copper round the slabs' edge, on the steps'
    noses and the top's edge in the cuts, and a ring inlaid in the middle stone."""
    rng = random.Random(1952)
    mb = MB("SM_WitchDais")
    mb.push(to_kit)
    W = STEP_W
    plane0 = lambda r, d: asin(min((W + d) / r, 1.0))                # the cut at angle 0: its side y = +W
    plane1 = lambda r, d: pi / 2 - asin(min((W + d) / r, 1.0))       # the cut at 90 degrees: its side x = +W
    for q in range(4):
        # Each quarter in its own frame turned q right angles: its step cut along local x, the quarter's stones from it to the next.
        mb.push(frame((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), (cos(q * pi / 2), sin(q * pi / 2), 0.0)))
        rc = RC - 0.002
        a0, a1 = asin(W / rc), pi / 2 - asin(W / rc)
        core = rows(rc, lambda r, d: a0, lambda r, d: a1, 0.0, 0.0, 48)
        strip(mb, core, [(x, y, Z_B) for x, y, _ in core], "C7_Soot", lambda j: radial(core[j]))
        # The drum's two courses, their joints broken.
        below = []
        for z0, z1, proud, cb, ct, size in ((0.0, Z_A - G, 0.05, 0.0, 0.02, 0.45), (Z_A + G, Z_B - G, 0.03, 0.016, 0.016, 0.65)):
            rf = RC + proud
            lo, hi = asin(W / RC), pi / 2 - asin(W / RC)
            cuts = split(rng, lo, hi, size / RC, below, 0.12 / RC)
            for k in range(len(cuts) - 1):
                b0, f0 = (asin(W / RC), asin(W / rf)) if k == 0 else (cuts[k] + G / RC, cuts[k] + (G + 0.02) / rf)
                last = k == len(cuts) - 2
                b1, f1 = (pi / 2 - asin(W / RC), pi / 2 - asin(W / rf)) if last else (cuts[k + 1] - G / RC, cuts[k + 1] - (G + 0.02) / rf)
                drum_stone(mb, proud, b0, b1, f0, f1, z0, z1, "C7_Slate", cb, ct)
            below = cuts[1:-1]
        # The top: two slabs to the quarter from the middle stone to the edge, a dark bed under their joints.
        bed_in, bed_out = rows(R_LAND, plane0, plane1, 0.0, Z_B + 0.002, 40), rows(RC, plane0, plane1, 0.0, Z_B + 0.002, 40)
        strip(mb, bed_in, bed_out, "C7_Soot", lambda j: (0, 0, 1))
        A = pi / 4 + rng.uniform(-0.06, 0.06)
        arc_slab(mb, R_LAND + G, DAIS_R, plane0, lambda r, d: A - (G + d) / r, Z_B, DAIS_H, "C7_Slate", 0.015)
        arc_slab(mb, R_LAND + G, DAIS_R, lambda r, d: A + (G + d) / r, plane1, Z_B, DAIS_H, "C7_Slate", 0.015)
        # Verdigris round the slabs' edge between the cuts.
        lo, hi = asin(W / DAIS_R), pi / 2 - asin(W / DAIS_R)
        tube(mb, [(DAIS_R * cos(lo + (hi - lo) * j / 40), DAIS_R * sin(lo + (hi - lo) * j / 40), 0.415) for j in range(41)],
             [(-0.002, -0.011), (0.005, -0.011), (0.005, 0.011), (-0.002, 0.011)], "C7_Verdigris", hard=True, up=(0.0, 0.0, 1.0))
        # The step cut at local angle 0: two treads, the cut's stone cheeks, the noses.
        Wt = W - G
        n0 = lambda r, d: -asin(min((Wt - d) / r, 1.0))
        n1 = lambda r, d: asin(min((Wt - d) / r, 1.0))
        arc_slab(mb, R_MID + G, R_PLINTH, n0, n1, 0.0, Z_A, "C7_Slate", 0.012, inner=False)
        arc_slab(mb, R_LAND + G, R_MID - G, n0, n1, 0.0, 0.3, "C7_Slate", 0.012)
        x0, x1 = sqrt(R_LAND ** 2 - W ** 2), sqrt(RC ** 2 - W ** 2)
        for s in (-1, 1):
            oquad(mb, [(x0, s * W, 0.0), (x1, s * W, 0.0), (x1, s * W, Z_B - G), (x0, s * W, Z_B - G)], "C7_Slate", (0, -s, 0))
            oquad(mb, [(x0, s * (W + 0.01), Z_B - 0.012), (x1, s * (W + 0.01), Z_B - 0.012), (x1, s * (W + 0.01), Z_B + 0.006), (x0, s * (W + 0.01), Z_B + 0.006)],
                  "C7_Soot", (0, -s, 0))
        for r, z, w in ((R_PLINTH, Z_A, Wt), (R_MID - G, 0.3, Wt), (R_LAND, DAIS_H, W)):
            lim = asin(w / r)
            tube(mb, [(r * cos(-lim + 2 * lim * j / 16), r * sin(-lim + 2 * lim * j / 16), z) for j in range(17)],
                 [(-0.03, -0.03), (0.004, -0.03), (0.004, 0.004), (-0.03, 0.004)], "C7_Verdigris", hard=True, up=(0.0, 0.0, 1.0))
        mb.pop()
    # The middle stone, its edge down to the ground where the steps' cuts show it, and the ring inlaid in it.
    # Its top in rings to a small middle (not a fan of long thin triangles: the shade baked into their corners ran in wedges).
    ec_kit.lathe(mb, ec_kit.P("C7_Slate").to(R_LAND, 0.0).to(R_LAND, DAIS_H - 0.012).brk().to(R_LAND - 0.012, DAIS_H), 96)
    radii = [R_LAND - 0.012, 0.78, 0.66, 0.54, 0.42, 0.3, 0.18, 0.07]
    ring = lambda r: [(r * cos(tau * k / 96), r * sin(tau * k / 96), DAIS_H) for k in range(96)]
    for ra, rb in zip(radii, radii[1:]):
        A, Bb = ring(ra), ring(rb)
        for k in range(96):
            oquad(mb, [A[k], A[(k + 1) % 96], Bb[(k + 1) % 96], Bb[k]], "C7_Slate", (0, 0, 1))
    oquad(mb, ring(radii[-1])[::4], "C7_Slate", (0, 0, 1))
    inner = ring(radii[-1])
    for k in range(0, 96, 4):
        oquad(mb, [inner[k], inner[k + 1], inner[k + 2], inner[k + 3], inner[(k + 4) % 96]], "C7_Slate", (0, 0, 1))
    tube(mb, [(0.68 * cos(tau * k / 96), 0.68 * sin(tau * k / 96), DAIS_H) for k in range(96)], [(-0.012, -0.002), (0.012, -0.002), (0.012, 0.003), (-0.012, 0.003)],
         "C7_Verdigris", closed=True, hard=True, up=(0.0, 0.0, 1.0))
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
                          ("eye", K(-3.2, 2.2, 1.6), K(0.0, 0.0, 0.3)), ("edge", K(1.2, -2.1, 0.7), K(0.6, -1.3, 0.3))],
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
