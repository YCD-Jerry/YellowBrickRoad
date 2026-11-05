"""The raft (ART-233), the dead tree and its stump (ART-234), modelled in code. Sizes come from the chapters (SourceArt/tripo/
HANDOFF_TO_MODELING_2026-11-04.md). The mesh is moved by the bark's own height map, so the outline is bark too, not a smooth tube.
Axes on import to Unity: (x, y, z) in Blender becomes (-x, z, -y). So the raft's bow is -y here, the tree's trunk runs up +z and its upper
side (side_a's top, Unity -z) is +y, the stump's cut looks up +z.
Run: blender -b --factory-startup --python wood_props.py -- <texture folder> --render <folder> [raft,tree,stump] | --export <folder>"""
import json
import math
import os
import random
import sys
from math import cos, sin, pi, tau
import bpy
import numpy as np


class Mesh:
    def __init__(self, tex_w, tex_h):
        self.vx, self.faces, self.uvs, self.smooth = [], [], [], []
        self.w, self.h = tex_w, tex_h

    def uv(self, px, py):
        return (px / self.w, 1.0 - py / self.h)

    def v(self, p):
        self.vx.append(tuple(float(c) for c in p))
        return len(self.vx) - 1

    def face(self, idx, uvs, smooth=True):
        self.faces.append(list(idx))
        self.uvs.append(list(uvs))
        self.smooth.append(smooth)

    def tris(self):
        return sum(len(f) - 2 for f in self.faces)

    def grid(self, P, a, b, flip=False, swap=False):
        """Quads over a grid of points that wraps round its columns. a has one texel value per row, b one per column plus the seam's.
        a is the texture's x and b its y, or the other way round with swap. Returns the first and last rows' vertices."""
        rows, cols = P.shape[:2]
        base = len(self.vx)
        self.vx.extend(map(tuple, P.reshape(-1, 3).tolist()))
        tex = (lambda i, j: self.uv(b[j], a[i])) if swap else (lambda i, j: self.uv(a[i], b[j]))
        for i in range(rows - 1):
            for j in range(cols):
                j1 = (j + 1) % cols
                q0, q1, q2, q3 = base + i * cols + j, base + i * cols + j1, base + (i + 1) * cols + j1, base + (i + 1) * cols + j
                t0, t1, t2, t3 = tex(i, j), tex(i, j + 1), tex(i + 1, j + 1), tex(i + 1, j)
                if flip:
                    self.face([q3, q2, q1, q0], [t3, t2, t1, t0])
                else:
                    self.face([q0, q1, q2, q3], [t0, t1, t2, t3])
        return [[base + i * cols + j for j in range(cols)] for i in (0, rows - 1)]


def frame_along(path):
    """Unit tangents and a side vector carried along a path without twisting."""
    pts = np.array(path, dtype=np.float64)
    tangents = np.gradient(pts, axis=0)
    tangents /= np.linalg.norm(tangents, axis=1, keepdims=True)
    side = np.cross(tangents[0], np.array((0.0, 1.0, 0.0)))
    if np.linalg.norm(side) < 0.1:
        side = np.cross(tangents[0], np.array((1.0, 0.0, 0.0)))
    side /= np.linalg.norm(side)
    out = []
    for t in tangents:
        side = side - t * np.dot(side, t)
        side /= np.linalg.norm(side)
        out.append((t.copy(), side.copy(), np.cross(t, side)))
    return pts, out


def tube(m, path, radius, rect, height, amp, around, torn=0.0, seed=1):
    """Bark on a path. rect (x, y, w, h) in texels, its x along the path, its y round it. torn pulls the far end back into a jagged lip."""
    pts, frames = frame_along(path)
    x0, y0, w, h = rect
    rows = len(pts)
    s = np.linspace(0, 1, rows)
    th = tau * np.arange(around) / around
    px = x0 + s * (w - 1)
    py = y0 + np.arange(around + 1) / around * (h - 1)
    P = np.zeros((rows, around, 3))
    rng = random.Random(seed)
    teeth = np.array([rng.random() ** 1.3 for _ in range(max(6, around // 5))])
    tooth = np.interp(np.arange(around) / around * len(teeth), np.arange(len(teeth) + 1), np.append(teeth, teeth[0]))
    keep = max(4, rows // 12)
    for i in range(rows):
        t, a, b = frames[i]
        r = radius(s[i], th) + amp * (height[py[:-1].astype(int), min(int(px[i]), height.shape[1] - 1)] - 0.5)
        ring = pts[i] + np.outer(r * np.cos(th), a) + np.outer(r * np.sin(th), b)
        if torn > 0 and i >= rows - keep:
            ring = ring - np.outer(tooth * torn * ((i - (rows - keep)) / (keep - 1)), t)
        P[i] = ring
    ends = m.grid(P, px, py)
    return ends, pts, frames


def cap_fan(m, ring_idx, centre, rect, flip=False):
    """Closes a ring with a flat fan, mapped from above onto rect (x, y, w, h)."""
    x0, y0, w, h = rect
    pts = [np.array(m.vx[i]) for i in ring_idx]
    c = np.array(centre, dtype=np.float64)
    r_max = max(np.linalg.norm(p - c) for p in pts)
    e0 = pts[0] - c
    e0 /= np.linalg.norm(e0)
    e1 = np.cross(e0, np.cross(pts[len(pts) // 4] - c, e0))
    e1 /= np.linalg.norm(e1)

    def tex(p):
        d = p - c
        return m.uv(x0 + w / 2 + np.dot(d, e0) / r_max * w * 0.485, y0 + h / 2 + np.dot(d, e1) / r_max * h * 0.485)

    ci = m.v(c)
    fresh = [m.v(p) for p in pts]
    for k in range(len(fresh)):
        k1 = (k + 1) % len(fresh)
        idx = [ci, fresh[k1], fresh[k]] if flip else [ci, fresh[k], fresh[k1]]
        uv = [tex(c), tex(pts[k1]), tex(pts[k])] if flip else [tex(c), tex(pts[k]), tex(pts[k1])]
        m.face(idx, uv, smooth=False)


def splinters(m, end, frame, r, wood, rng, count, reach):
    """A snapped end: long pale shards of different lengths standing out of the break, tallest in the middle, leaning out."""
    x0, y0, w, h = wood
    t, a, b = frame

    def tex(s, q):
        return m.uv(x0 + s * (w - 1), y0 + q * (h - 1))

    for k in range(count):
        th = tau * k / count + rng.uniform(-0.25, 0.25)
        rr = r * (rng.uniform(0.0, 0.4) if k % 3 == 0 else rng.uniform(0.4, 0.82))
        out = a * cos(th) + b * sin(th)
        c = end + out * rr - t * r * (0.7 + 0.02 * k)
        length = reach * rng.uniform(0.55, 1.0) * (1.0 - 0.42 * rr / r) + r * 0.7
        half = min(max(r * rng.uniform(0.3, 0.46), 0.05), 0.17)
        lean = rng.uniform(0.0, 0.16) * (rr / r + 0.15)
        sides = 5
        rows = 5
        s0, q0 = rng.uniform(0, 0.45), rng.uniform(0, 0.75)
        ph = rng.uniform(0, tau)
        grid = []
        for i in range(rows + 1):
            f = i / rows
            centre = c + t * (length * f) + out * (lean * length * f * f) + a * (0.012 * sin(f * 7 + ph)) + b * (0.012 * cos(f * 6 + ph))
            size = half * (1 - f) ** 0.75 + 0.002
            ring = []
            for j in range(sides):
                ang = th + tau * j / sides + 0.3 * sin(j * 2.3 + ph)
                ring.append(m.v(centre + a * (size * cos(ang)) + b * (size * 0.72 * sin(ang))))
            grid.append(ring)
        for i in range(rows):
            for j in range(sides):
                j1 = (j + 1) % sides
                sa, sb = s0 + 0.5 * i / rows, s0 + 0.5 * (i + 1) / rows
                qa, qb = q0 + 0.05 * j, q0 + 0.05 * (j + 1)
                m.face([grid[i][j], grid[i][j1], grid[i + 1][j1], grid[i + 1][j]], [tex(sa, qa), tex(sa, qb), tex(sb, qb), tex(sb, qa)], smooth=False)


# ---------------------------------------------------------------- The raft

def raft(tex):
    region = json.load(open(os.path.join(tex, "regions.json"), encoding="utf-8"))["raft"]
    size, deck_h, rows = region["size"], region["deck_h"], region["rows"]
    height = np.load(os.path.join(tex, "raft_height.npy"))
    m = Mesh(size, size)
    length, wide, top = 6.4, 4.5, 0.40
    r0 = wide / rows / 2
    rng = random.Random(233)
    row_h = deck_h / rows
    around, along = 48, 96
    inset = 3.5
    th = tau * np.arange(around + 1) / around
    # Half way round the log maps the whole strip; the underside mirrors it.
    q = np.where(th <= pi / 2, th / pi + 0.5, np.where(th <= 3 * pi / 2, 1.5 - th / pi, th / pi - 1.5))
    for i in range(rows):
        cx = -wide / 2 + r0 + i * (wide - 2 * r0) / (rows - 1)
        row = rows - 1 - i
        off0, off1 = rng.uniform(0.0, 0.03), rng.uniform(0.0, 0.03)
        phase, sway = rng.uniform(0, tau), rng.uniform(0.004, 0.012)
        fat = rng.uniform(0.985, 1.0)
        v0, v1 = row * row_h + inset, (row + 1) * row_h - inset
        s = np.linspace(0, 1, along + 1)
        px = (1.0 - s) * (size - 1)
        py = v0 + q * (v1 - v0)
        P = np.zeros((along + 1, around, 3))
        cz = top - r0 - 0.002
        for a in range(along + 1):
            r = r0 * fat + 0.03 * height[py[:-1].astype(int), int(px[a])] + 0.004 * sin(s[a] * 13.0 + phase)
            # Log ends are a little eased, the way an adzed end is.
            ease = 1.0 - 0.035 * max(0.0, 1.0 - min(s[a], 1 - s[a]) / 0.012) ** 2
            yy = -length / 2 + off0 + (length - off0 - off1) * s[a]
            P[a, :, 0] = cx + sway * cos(s[a] * 4.0 + phase) + r * ease * np.sin(th[:-1])
            P[a, :, 1] = yy
            P[a, :, 2] = cz + sway * sin(s[a] * 5.0 + phase) + r * ease * np.cos(th[:-1])
        (first, last) = m.grid(P, px, py)
        for ring, flip, cut in ((first, True, region["disc"] if i % 2 else region["disc2"]), (last, False, region["disc2"] if i % 2 else region["disc"])):
            pts = np.array([m.vx[k] for k in ring])
            cap_fan(m, ring, pts.mean(axis=0), (cut[0], cut[1], cut[2], cut[2]), flip=flip)
        # The pegs, proud of the log by a finger, exactly on the picture's.
        for prow, pf, pq, pr in region["pegs"]:
            if prow != row:
                continue
            ang = (pq - 0.5) * pi
            s_ = 1.0 - pf
            yy = -length / 2 + off0 + (length - off0 - off1) * s_
            out = np.array((sin(ang), 0.0, cos(ang)))
            ax = np.array((cos(ang), 0.0, -sin(ang)))
            ay = np.array((0.0, 1.0, 0.0))
            c = np.array((cx, yy, cz))
            rp = pr
            n = 18
            rings = []
            for rad, lift in ((rp * 1.02, r0 - 0.03), (rp, r0 + 0.012), (rp * 0.92, r0 + 0.018)):
                rings.append([m.v(c + out * lift + ax * (rad * cos(tau * k / n)) + ay * (rad * sin(tau * k / n))) for k in range(n)])
            x0, y0, ds = region["disc"]
            def side(k, level):
                return m.uv(x0 + ds * (0.2 + 0.012 * k), y0 + ds * (0.5 + 0.02 * level))
            for a_, b_ in ((0, 1), (1, 2)):
                for k in range(n):
                    k1 = (k + 1) % n
                    m.face([rings[a_][k], rings[a_][k1], rings[b_][k1], rings[b_][k]], [side(k, a_), side(k + 1, a_), side(k + 1, b_), side(k, b_)], smooth=False)
            cap_fan(m, rings[2], c + out * (r0 + 0.018), (x0, y0, ds, ds), flip=False)
    return m


# ---------------------------------------------------------------- The axe's cut, shared by the tree and its stump

# Book V: the Woodman chops it, so the cut is an axe's. The tree falls towards Blender -y (Unity +z), so the deep notch is on that side, the shallow back cut on the other, and a torn hinge stands
# between them along x. Stump and log share this surface and this rim, measured in the stump's axes, so that standing they close with nothing to see but a crack.
CUT_R = 0.665           # the stump's radius at the cut
LOG_AT = (0.02, -0.054) # the log's origin in the stump's Blender axes (OzProps4: Unity x -0.02, z +0.054)
LOG_DOWN = 0.02         # and how far it sits below the stump's top


def rim_radius(phi):
    """The stump's outline at the cut, which the log's foot follows too."""
    return CUT_R + 0.012 * np.sin(3 * phi + 1.0) + 0.0049 * np.sin(23 * phi + 2.0 * np.sin(5 * phi))


def chop(x, y):
    """How far below the top the cut's surface lies at (x, y) in the stump's axes: 0 at the hinge. Each bite of the axe is its own facet, with a little ridge where two meet."""
    y = np.asarray(y, dtype=np.float64) - 0.05
    x = np.asarray(x, dtype=np.float64)
    t = np.clip(np.abs(y) / CUT_R, 0.0, 1.0)
    depth = np.where(y < 0, 0.27, 0.13)
    bites = 4.0
    k = np.floor(t * bites)
    f = t * bites - k
    # Each bite a scoop, ending in a sharp little step up to the next: that is what catches the light.
    profile = (k + f ** 2.4 * 0.72) / bites
    # The bites aren't quite square to the trunk.
    wander = 0.008 * np.sin(x * 9.0 + np.sign(y) * 1.3) + 0.003 * np.sin(x * 31.0 + y * 23.0)
    # The hinge: not cut but torn, a low ragged ridge that wanders along x. Stretches of it stand and stretches of it broke off low, and its teeth are unevenly spaced: even teeth read as a crown.
    teeth = 0.55 * np.abs(np.sin(x * 29.0 + 0.7 + 1.9 * np.sin(x * 6.1 + 0.4))) + 0.3 * np.abs(np.sin(x * 71.0 + 2.1 + 1.3 * np.sin(x * 11.3))) + 0.15 * np.abs(np.sin(x * 151.0))
    stands = np.clip(0.5 + 0.75 * np.sin(x * 5.3 + 1.1) * np.sin(x * 2.9 + 0.4) + 0.3 * np.sin(x * 13.7 + 2.0), 0.0, 1.0)
    ridge = 0.125 * np.exp(-((y - 0.03 * np.sin(x * 4.7 + 0.8)) / 0.06) ** 2) * (0.12 + 0.88 * teeth * stands) * (0.15 + 0.85 * np.clip((0.66 - np.abs(x)) / 0.16, 0.0, 1.0))
    return -depth * profile + wander * np.minimum(t * 5.0, 1.0) + ridge


def chop_cap(m, ring_idx, cx, cy, offset, rect, up, wood=None):
    """The cut's face, from a ring of vertices already on it to its middle, mapped from above so the rings run true. offset: this mesh's point in the stump's axes is (x + offset[0], y + offset[1])."""
    x0, y0, w, h = rect
    pts = [np.array(m.vx[i]) for i in ring_idx]
    levels = 30

    def tex(p):
        return m.uv(x0 + w / 2 + (p[0] - cx) / (CUT_R * 1.04) * w * 0.485, y0 + h / 2 + (p[1] - cy) / (CUT_R * 1.04) * h * 0.485)

    base_z = pts[0][2] - float(chop(pts[0][0] + offset[0], pts[0][1] + offset[1]))
    rows = []
    for lv in range(levels + 1):
        f = 1.0 - lv / levels
        row = []
        for p in pts:
            x, y = cx + (p[0] - cx) * f, cy + (p[1] - cy) * f
            z = p[2] if lv == 0 else base_z + float(chop(x + offset[0], y + offset[1]))
            row.append(np.array((x, y, z)))
        rows.append(row)
    n = len(pts)
    ids = [[m.v(p) for p in row] for row in rows]
    for lv in range(levels):
        for k in range(n):
            k1 = (k + 1) % n
            q = [ids[lv][k], ids[lv][k1], ids[lv + 1][k1], ids[lv + 1][k]]
            uv = [tex(rows[lv][k]), tex(rows[lv][k1]), tex(rows[lv + 1][k1]), tex(rows[lv + 1][k])]
            a, b, c = rows[lv][k], rows[lv][k1], rows[lv + 1][k1]
            if np.cross(b - a, c - a)[2] * up < 0:
                q, uv = list(reversed(q)), list(reversed(uv))
            m.face(q, uv, smooth=False)


def hinge_fibres(m, wood, rng, offset, base_z, up, count, reach):
    """What tore instead of being cut: long fibres standing along the hinge. Those on the stump go up inside the log while it stands, and those on the log down inside the stump, so they only show once it has fallen."""
    x0, y0, w, h = wood

    def tex(s, q):
        return m.uv(x0 + s * (w - 1), y0 + q * (h - 1))

    # In clumps, not spaced along the hinge: most short, a very few long, all pulled the way the tree went.
    # The clumps have their own stream, so that the limbs placed after this, which Chapter 4 fitted to, don't move.
    own = random.Random(count)
    clumps = [own.uniform(-0.55, 0.55) * CUT_R for _ in range(3)]
    for k in range(count):
        x = float(np.clip(clumps[k % len(clumps)] + rng.uniform(-0.09, 0.09), -0.62 * CUT_R, 0.62 * CUT_R))
        limit = (CUT_R * CUT_R - x * x) ** 0.5 * 0.9
        y = 0.05 + rng.uniform(-1.0, 1.0) * min(0.07, limit)
        foot = base_z + float(chop(x, y)) * 1.0 - up * 0.03
        length = reach * rng.uniform(0.25, 1.0) ** 2.2 * (1.0 - 0.5 * abs(x) / CUT_R) + 0.03
        half = rng.uniform(0.02, 0.05)
        ph, s0, q0 = rng.uniform(0, tau), rng.uniform(0, 0.5), rng.uniform(0, 0.8)
        lean = np.array((rng.uniform(-0.25, 0.25), rng.uniform(-1.3, -0.4), 0.0))
        rings = []
        rows_, sides = 5, 5
        for i in range(rows_ + 1):
            f = i / rows_
            c = np.array((x - offset[0], y - offset[1], foot)) + np.array((0, 0, up * length * f)) + lean * length * f * f
            size = half * (1 - f) ** 0.8 + 0.0015
            rings.append([m.v(c + np.array((size * cos(tau * j / sides + ph), size * 0.55 * sin(tau * j / sides + ph), 0.0))) for j in range(sides)])
        for i in range(rows_):
            for j in range(sides):
                j1 = (j + 1) % sides
                sa, sb = s0 + 0.45 * i / rows_, s0 + 0.45 * (i + 1) / rows_
                qa, qb = q0 + 0.04 * j, q0 + 0.04 * (j + 1)
                q = [rings[i][j], rings[i][j1], rings[i + 1][j1], rings[i + 1][j]]
                uv = [tex(sa, qa), tex(sa, qb), tex(sb, qb), tex(sb, qa)]
                # From outside: round anticlockwise going up, whichever way "up" is here.
                m.face(q if up > 0 else list(reversed(q)), uv if up > 0 else list(reversed(uv)), smooth=False)


# ---------------------------------------------------------------- The dead tree

def dead_tree(tex):
    region = json.load(open(os.path.join(tex, "regions.json"), encoding="utf-8"))["tree"]
    height = np.load(os.path.join(tex, "deadtree_height.npy"))
    m = Mesh(region["w"], region["h"])
    rng = random.Random(234)
    LENGTH = 18.5
    ppm = region["ppm"]

    def trunk_r(s_m):
        if s_m < 0.9:
            return CUT_R + (0.6725 - CUT_R) * s_m / 0.9
        if s_m < 15.5:
            return 0.68 - 0.13 * (s_m / 15.5)
        return 0.55 + (0.22 - 0.55) * min(1.0, (s_m - 15.5) / (LENGTH - 15.5)) ** 0.75

    rows, around = 420, 128

    def spine(s_m):
        drop = 0.07 * max(0.0, s_m - 15.5) ** 2
        return np.array((0.05 * sin(s_m * 0.21), 0.07 * sin(s_m * 0.13 + 1.0) - drop, s_m))

    path = [spine(LENGTH * i / rows) for i in range(rows + 1)]
    swell = [(rng.uniform(0, tau), rng.uniform(0.008, 0.02), rng.randint(2, 5)) for _ in range(3)]

    def radius(s, th):
        s_m = s * LENGTH
        r = trunk_r(s_m) * np.ones_like(th)
        for p, a, n in swell:
            r = r * (1.0 + a * min(1.0, s_m / 0.7) * np.sin(n * th + p + s_m * 0.3))
        return r

    w = int(LENGTH * ppm)
    ends, pts, frames = tube(m, path, radius, (0, 0, w, region["strip_h"]), height, 0.075, around, torn=0.22, seed=11)
    cut = region["cut"]
    wood = region["wood"]
    # The foot: its rim brought onto the stump's, and the rows above it following the cut's surface down, the bark's relief fading in over the first hand's breadth.
    first = ends[0][0]
    cols = around
    foot_rows = int(0.5 / (LENGTH / rows)) + 1
    for i in range(foot_rows):
        s_m = LENGTH * i / rows
        reach_ = (1.0 - s_m / 0.5) ** 2
        snap = max(0.0, 1.0 - s_m / 0.14)
        for j in range(cols):
            k = first + i * cols + j
            x, y, z = m.vx[k]
            sx, sy = x + LOG_AT[0], y + LOG_AT[1]
            phi = np.arctan2(sy, sx)
            rim = float(rim_radius(phi))
            sx2, sy2 = rim * cos(phi), rim * sin(phi)
            nx, ny = sx * (1 - snap) + sx2 * snap, sy * (1 - snap) + sy2 * snap
            m.vx[k] = (nx - LOG_AT[0], ny - LOG_AT[1], z + (float(chop(nx, ny)) + LOG_DOWN) * reach_)
    centre = (-LOG_AT[0], -LOG_AT[1])
    chop_cap(m, ends[0], centre[0], centre[1], LOG_AT, (cut[0], cut[1], cut[2], cut[2]), -1.0)
    hinge_fibres(m, wood, rng, LOG_AT, LOG_DOWN, -1.0, 7, 0.16)
    cap_fan(m, ends[1], pts[-1] - frames[-1][0] * 0.2, wood, flip=False)
    splinters(m, pts[-1] - frames[-1][0] * 0.1, frames[-1], trunk_r(LENGTH), wood, rng, 22, 0.62)
    # Three snapped limbs near the tip, none in the first 16 m: where they are in side_a's picture.
    limbs = ((15.75, 1.0, 50.0, 3.75, 0.37, 0.25, 0.05, 1.05, 24), (16.85, 1.0, 50.0, 2.45, 0.22, 0.155, -0.04, 0.72, 18), (16.1, -1.0, 30.0, 2.5, 0.23, 0.135, 0.08, 0.68, 16))
    for k, (s_m, side, angle, length, r0, r1, sideways, reach, count) in enumerate(limbs):
        a = math.radians(angle)
        steps = 90
        lp = [spine(s_m)]
        for i in range(steps):
            t = (i + 0.5) / steps
            ramp = min(1.0, t / 0.34)
            ang = a * ramp * ramp * (3 - 2 * ramp) * (1.0 - 0.1 * t)
            step = length / steps
            lp.append(lp[-1] + np.array((sideways * step, side * sin(ang) * step, cos(ang) * step)))
            # It keeps with the trunk until it leaves it.
            if ramp < 1.0:
                lp[-1][0] += (spine(lp[-1][2])[0] - spine(lp[-2][2])[0]) * (1 - ramp)
                lp[-1][1] += (spine(lp[-1][2])[1] - spine(lp[-2][2])[1]) * (1 - ramp)

        def limb_r(s, th, r0=r0, r1=r1):
            return (r0 + (r1 - r0) * s) * (1.0 + 0.06 * max(0.0, 1.0 - s / 0.5)) * (1.0 + 0.03 * np.sin(3 * th + s * 6.0))

        x0, y0, bw, bh = region["branches"][k]
        e2, p2, f2 = tube(m, lp, limb_r, (x0, y0, bw, bh), height, 0.05, 56, torn=0.16, seed=20 + k)
        cap_fan(m, e2[1], p2[-1] - f2[-1][0] * 0.14, wood, flip=False)
        splinters(m, p2[-1] - f2[-1][0] * 0.06, f2[-1], r1, wood, rng, count, reach)
    return m


# ---------------------------------------------------------------- The stump

def stump(tex):
    """One sheet of bark from the cut's rim, down the wall and out along the roots, so the strands flow into them. Each column of the sheet is
    a curve going down the wall and then along the ground over whatever root is there; the roots then snake sideways, carrying the bark."""
    region = json.load(open(os.path.join(tex, "regions.json"), encoding="utf-8"))["stump"]
    height = np.load(os.path.join(tex, "stump_height.npy"))
    m = Mesh(region["w"], region["h"])
    rng = random.Random(77)
    TOP, RT = 0.8, 0.665
    roots = []
    for k in range(8):
        roots.append(dict(phi=tau * k / 8 + rng.uniform(-0.13, 0.13), reach=rng.uniform(1.28, 1.42), w=rng.uniform(0.15, 0.2), h=rng.uniform(0.85, 1.0),
                          amp=rng.uniform(0.12, 0.2) * (1 if k % 2 else -1), freq=rng.uniform(1.15, 1.7), ph=rng.uniform(-0.4, 0.4)))
    N_phi, N_rho = 620, 150
    phi = tau * np.arange(N_phi) / N_phi
    delta = [((phi - r["phi"] + pi) % tau) - pi for r in roots]

    def wall_R(z):
        down = np.clip((TOP - z) / TOP, 0, 1)
        out = RT + 0.012 * np.sin(3 * phi + 1.0) + 0.17 * down ** 2.6
        for d in delta:
            out = out + 0.27 * np.exp(-(d / 0.19) ** 2) * down ** 1.5
        return out + 0.014 * np.sin(23 * phi + 2.0 * np.sin(5 * phi)) * (0.35 + 0.65 * down)

    def ground_z(R):
        """Over the ground, a column is the highest of the roots there, or the skirt round the foot of the wall."""
        skirt = 0.22 * np.exp(-np.clip(R - 0.78, 0, None) / 0.09) - 0.03
        total = np.maximum(skirt, 0.0) ** 4
        for r, d in zip(roots, delta):
            t = np.clip((R - 0.7) / (r["reach"] - 0.7), 0, 1)
            width = r["w"] * (1 - t) ** 0.42 + 0.03
            across = d * R / width
            top = (0.25 * (1 - t) ** 0.62 + 0.05 + 0.018 * np.sin(t * 11.0 + r["ph"] * 9)) * r["h"] * np.sqrt(np.clip(1 - t ** 7, 0, 1))
            total = total + np.where(np.abs(across) < 1, (top * np.sqrt(np.clip(1 - across * across, 0, 1))) ** 4, 0.0)
        return total ** 0.25

    # Where each column's wall meets the ground's roots.
    zj = np.full(N_phi, 0.2)
    for _ in range(8):
        zj = 0.5 * zj + 0.5 * np.clip(ground_z(wall_R(zj)), 0.0, 0.5)
    Rj = wall_R(zj)
    reach = Rj + 0.22
    for r, d in zip(roots, delta):
        reach = np.maximum(reach, np.where(np.abs(d) < 0.5, r["reach"] + 0.02, 0.0))
    half = N_rho // 2
    P = np.zeros((N_rho + 1, N_phi, 3))
    for i in range(N_rho + 1):
        if i <= half:
            z = TOP + (zj - TOP) * (i / half)
            R = wall_R(z)
        else:
            f = (i - half) / (N_rho - half)
            R = Rj + (reach - Rj) * f
            z = np.where(i == N_rho, -0.12, ground_z(R) - 0.12 * (ground_z(R) <= 0))
        wiggle = np.zeros(N_phi)
        for r, d in zip(roots, delta):
            t = np.clip((R - 0.72) / (r["reach"] - 0.72), 0, 1)
            wiggle = wiggle + np.exp(-(d / 0.34) ** 2) * r["amp"] * np.sin(tau * r["freq"] * t + r["ph"]) * t ** 0.9 / np.maximum(R, 0.5)
        th = phi + wiggle
        P[i, :, 0] = R * np.cos(th)
        P[i, :, 1] = R * np.sin(th)
        P[i, :, 2] = z
    # The bark's height pushes the surface out along its normal, above the ground only.
    strip_w, strip_h = region["strip"]
    around_px = np.linspace(0, strip_w - 1, N_phi + 1)
    down_px = np.linspace(0, strip_h - 1, N_rho + 1)
    # The top follows the axe's surface down, fading out over the upper wall.
    for i in range(half + 1):
        P[i, :, 2] += chop(P[i, :, 0], P[i, :, 1]) * (1.0 - i / half) ** 1.6
    d_rows = np.gradient(P, axis=0)
    d_cols = (np.roll(P, -1, axis=1) - np.roll(P, 1, axis=1)) * 0.5
    normal = np.cross(d_cols, d_rows)
    normal /= np.maximum(np.linalg.norm(normal, axis=2, keepdims=True), 1e-9)
    normal *= -1.0    # Rows run down, columns anticlockwise: the plain cross points in.
    sample = height[np.ix_(down_px.astype(int), around_px[:-1].astype(int))]
    mask = np.clip(P[..., 2] / 0.03, 0, 1)
    mask[:2] = 0.0    # The rim stays on the cut's circle.
    P = P + normal * ((sample - 0.5) * 0.045 * mask)[..., None]
    ends = m.grid(P, down_px, around_px, flip=True, swap=True)
    cut = region["cut"]
    chop_cap(m, ends[0], 0.0, 0.0, (0.0, 0.0), (cut[0], cut[1], cut[2], cut[2]), 1.0)
    hinge_fibres(m, region["wood"], rng, (0.0, 0.0), TOP, 1.0, 8, 0.16)
    # Open underneath: everything wholly under the ground goes, about half the sheet.
    keep = [k for k, f in enumerate(m.faces) if max(m.vx[v][2] for v in f) > -0.05]
    m.faces = [m.faces[k] for k in keep]
    m.uvs = [m.uvs[k] for k in keep]
    m.smooth = [m.smooth[k] for k in keep]
    used = sorted({v for f in m.faces for v in f})
    remap = {v: i for i, v in enumerate(used)}
    m.vx = [m.vx[v] for v in used]
    m.faces = [[remap[v] for v in f] for f in m.faces]
    return m


# ---------------------------------------------------------------- Blender

def to_object(m, name, material):
    me = bpy.data.meshes.new(name)
    me.from_pydata(m.vx, [], m.faces)
    me.update()
    layer = me.uv_layers.new(name="UVMap")
    flat = []
    for f in m.uvs:
        for uv in f:
            flat.extend(uv)
    layer.uv.foreach_set("vector", flat)
    me.polygons.foreach_set("use_smooth", m.smooth)
    me.update()
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def material(tex, base, rough=0.82, normal_strength=1.0):
    mat = bpy.data.materials.new(base)
    mat.use_nodes = True
    t = mat.node_tree
    b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
    col = t.nodes.new("ShaderNodeTexImage")
    col.image = bpy.data.images.load(os.path.join(tex, f"T_{base}_BaseColor.png"))
    t.links.new(col.outputs["Color"], b.inputs["Base Color"])
    nrm = t.nodes.new("ShaderNodeTexImage")
    nrm.image = bpy.data.images.load(os.path.join(tex, f"T_{base}_Normal.png"))
    nrm.image.colorspace_settings.name = "Non-Color"
    nm = t.nodes.new("ShaderNodeNormalMap")
    nm.inputs["Strength"].default_value = normal_strength
    t.links.new(nrm.outputs["Color"], nm.inputs["Color"])
    t.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = rough
    return mat


def clean():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def stage():
    """A plain grey stage under Standard colour, as the reference pictures are: AgX washes warm browns out."""
    scene = bpy.context.scene
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    w = bpy.data.worlds.new("Sky")
    scene.world = w
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1)
    bg.inputs["Strength"].default_value = 0.55
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 1.9
    sun.angle = math.radians(6.0)
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = (math.radians(40), 0, math.radians(35))
    scene.collection.objects.link(so)
    me = bpy.data.meshes.new("Ground")
    me.from_pydata([(-80, -80, 0), (80, -80, 0), (80, 80, 0), (-80, 80, 0)], [], [(0, 1, 2, 3)])
    ob = bpy.data.objects.new("Ground", me)
    g = bpy.data.materials.new("G")
    g.use_nodes = True
    next(n for n in g.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.52, 0.52, 0.52, 1)
    me.materials.append(g)
    scene.collection.objects.link(ob)
    return ob


def shoot(path, eye, target, lens, w=1200, h=800, samples=24):
    from mathutils import Vector
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    cam = bpy.data.cameras.new("Cam")
    cam.lens = lens
    cam.clip_end = 2000
    co = bpy.data.objects.new("Cam", cam)
    scene.collection.objects.link(co)
    co.location = eye
    co.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    scene.camera = co
    scene.render.resolution_x, scene.render.resolution_y = w, h
    scene.render.filepath = path
    scene.render.image_settings.file_format = "PNG"
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(co)


def render_all(tex, folder, only):
    os.makedirs(folder, exist_ok=True)
    if "raft" in only:
        clean()
        stage()
        r = to_object(raft(tex), "Raft", material(tex, "Raft"))
        print("raft tris", sum(len(p.vertices) - 2 for p in r.data.polygons))
        shoot(folder + "/raft_threequarter.png", (5.5, -7.0, 4.4), (0, 0, 0.1), 40)
        shoot(folder + "/raft_eye.png", (-1.1, 3.0, 2.0), (0.0, -0.8, 0.3), 32)
        shoot(folder + "/raft_ends.png", (2.0, -5.2, 0.8), (0.4, -3.2, 0.2), 40)
    if "tree" in only:
        clean()
        stage()
        t = to_object(dead_tree(tex), "DeadTree", material(tex, "DeadTree"))
        # Lying as in the game, over a gap: side_a's top (kit +y) up, so the trunk runs away along -y. High enough for the limb below it.
        t.rotation_euler = (math.radians(90), 0, 0)
        t.location = (0, 0, 2.2)
        print("tree tris", sum(len(p.vertices) - 2 for p in t.data.polygons))
        shoot(folder + "/tree_side.png", (-30.0, -9.6, 2.6), (0, -9.6, 2.6), 34, 1500, 620)
        shoot(folder + "/tree_tip.png", (-6.5, -13.4, 4.8), (0.0, -17.8, 3.2), 30)
        shoot(folder + "/tree_walk.png", (0.25, 1.6, 4.4), (0, -6.0, 2.75), 24)
        shoot(folder + "/tree_near.png", (-1.5, -5.0, 3.6), (0, -6.2, 2.5), 34)
        shoot(folder + "/tree_butt.png", (2.2, 2.8, 2.8), (0, -1.0, 2.2), 30)
    if "stump" in only:
        clean()
        stage()
        s = to_object(stump(tex), "Stump", material(tex, "DeadTreeStump"))
        print("stump tris", sum(len(p.vertices) - 2 for p in s.data.polygons))
        shoot(folder + "/stump_front.png", (0, -5.0, 1.0), (0, 0, 0.42), 40)
        shoot(folder + "/stump_top.png", (2.0, -2.2, 2.6), (0, 0, 0.3), 34)


def export_all(tex, folder):
    os.makedirs(folder, exist_ok=True)
    for name, builder, base in (("SM_Raft", raft, "Raft"), ("SM_DeadTree", dead_tree, "DeadTree"), ("SM_DeadTreeStump", stump, "DeadTreeStump")):
        clean()
        m = builder(tex)
        ob = to_object(m, name, material(tex, base))
        print(f"{name}: {m.tris()} tris")
        ob.select_set(True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
        print(name, round(os.path.getsize(os.path.join(folder, name + ".fbx")) / 1048576, 1), "MB")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:]
    tex = argv[0]
    if "--render" in argv:
        i = argv.index("--render")
        only = argv[i + 2].split(",") if len(argv) > i + 2 and not argv[i + 2].startswith("--") else ["raft", "tree", "stump"]
        render_all(tex, argv[i + 1], only)
    if "--export" in argv:
        export_all(tex, argv[argv.index("--export") + 1])
