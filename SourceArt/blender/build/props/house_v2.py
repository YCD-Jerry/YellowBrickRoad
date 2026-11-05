"""Dorothy's house (ART-231, ART-219, sizes in tripo/HANDOFF_TO_MODELING_2026-11-04.md), and its door (ART-232). Every board, shingle, stone and brick is its own solid, so the outline and the shadows are real; one atlas.
Blender (x, y, z) becomes Unity (-x, z, -y). So the door's wall is Blender +y (Unity -z), and the chimney at Unity (-2.7, -1.0) is Blender (+2.7, +1.0). That is on the left from the door's side and on the door's slope, as on the old shell and on the Prologue's first page (ART-240); ART-231 has it on the right.
Walls 7.2 x 6.2, wall 2.8, ridge 4.25, eave edge 2.64; door clear 1.2 wide, floor 0.25 to head 2.128, the opening the Prologue and Chapter 1 really have (Ch0GrayboxBuilder.SealDoorway closes HS_'s hole, which goes to 2.40, down to that); window 1.0 x 0.8, sill 1.10, its middle 0.3 towards the back wall; step 1.6 x 0.55, top 0.25.
The door's and windows' openings go right through. The shell has no back faces: indoors the HS_ walls are shown instead (HouseShellSwap).
Run: blender -b --factory-startup --python house_v2.py -- <texture folder> --render <folder> | --export <folder>"""
import json
import os
import random
import sys
from math import cos, sin, tau
import numpy as np
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from wood_props import Mesh, to_object, material, stage, shoot, clean

HALF_X, HALF_Y = 3.6, 3.1
WALL, RIDGE, FLOOR = 2.8, 4.25, 0.25
EAVE_Y, EAVE_H, GABLE_X = 3.45, 2.64, 3.9
DOOR_X, DOOR_TOP, JAMB, LINTEL = 0.6, 2.128, 0.14, 2.28
WIN_Y, WIN_W, WIN_LOW, WIN_HIGH, WIN_FRAME = 0.3, 1.0, 1.1, 1.9, 0.17
STEP_X, STEP_OUT = 0.8, 0.55
CHIMNEY_X, CHIMNEY_Y, CHIMNEY_HALF, CHIMNEY_TOP = 2.7, -1.0, 0.35, 5.0
TAN = (RIDGE - EAVE_H) / EAVE_Y
REVEAL = 0.2
POST = 0.22
PLINTH = 0.16


def wave(seed):
    """A slow wander, the same for the same seed."""
    a, b, c = seed * 12.9898 % 6.28, seed * 78.233 % 6.28, seed * 37.719 % 6.28
    return lambda u: 0.5 * sin(u * 3.1 + a) + 0.3 * sin(u * 7.3 + b) + 0.2 * sin(u * 17.0 + c)


class Kit:
    def __init__(self, tex):
        self.reg = json.load(open(os.path.join(tex, "house_v2_regions.json"), encoding="utf-8"))
        self.ppm = self.reg["ppm"]
        self.m = Mesh(self.reg["w"], self.reg["h"])
        self.rng = random.Random(231)

    def place(self, region, size_u, size_v):
        """A random patch of a region for a thing size_u x size_v metres: returns a function from metres to texels."""
        x0, y0, w, h = self.reg[region]
        px_u, px_v = size_u * self.ppm, size_v * self.ppm
        ox = x0 + self.rng.uniform(2, max(3, w - px_u - 2))
        oy = y0 + self.rng.uniform(2, max(3, h - px_v - 2))
        return lambda u, v: self.m.uv(max(min(ox + u * self.ppm, x0 + w - 1), x0), max(min(oy + v * self.ppm, y0 + h - 1), y0))

    def solid(self, frame, pts, w0, w1, region, chamfer=0.006, grain_v=False, lean=0.0, closed=False, edge=None, tex=None, side_tex=None):
        """A piece through a plane: the outline pts in (u, v), its front at w1, its sides down to w0, whichever way round the frame and the outline turn.
        lean takes its front back towards the top of v, so that it lies like a lapped board or a shingle. tex, if given, maps (u, v) to texels instead of a random patch, and side_tex does for its edges."""
        m = self.m
        n = len(pts)
        cu, cv = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
        origin = np.array(frame(cu, cv, 0.0))
        hand = np.dot(np.cross(np.array(frame(cu + 1.0, cv, 0.0)) - origin, np.array(frame(cu, cv + 1.0, 0.0)) - origin), np.array(frame(cu, cv, 1.0)) - origin)
        area = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))
        if hand * area < 0:
            pts = pts[::-1]
        us = [p[0] for p in pts]
        vs = [p[1] for p in pts]
        umin, vmin = min(us), min(vs)
        su, sv = max(us) - umin, max(vs) - vmin
        if edge is None:
            edge = {"dark": "mid"}.get(region, region)

        def mapper(reg):
            if grain_v:
                t0 = self.place(reg, sv + 0.1, su + 0.1)
                return lambda u, v: t0(v - vmin, u - umin)
            t0 = self.place(reg, su + 0.1, sv + 0.1)
            return lambda u, v: t0(u - umin, v - vmin)

        tx = tex or mapper(region)
        etx = side_tex or tex or mapper(edge)
        stx = side_tex or tx
        front_w = lambda v: w1 - lean * (v - vmin) / (sv or 1.0)
        inner = []
        for u, v in pts:
            du, dv = cu - u, cv - v
            inner.append((u + (min(chamfer, su * 0.4) * (1 if du > 0 else -1) if abs(du) > 1e-6 else 0.0), v + (min(chamfer, sv * 0.4) * (1 if dv > 0 else -1) if abs(dv) > 1e-6 else 0.0)))
        front = [m.v(frame(u, v, front_w(v))) for u, v in inner]
        m.face(front, [tx(u, v) for u, v in inner], smooth=False)
        rim = [m.v(frame(u, v, front_w(v) - chamfer)) for u, v in pts]
        low = [m.v(frame(u, v, w0)) for u, v in pts]
        for i in range(n):
            j = (i + 1) % n
            a, b = pts[i], pts[j]
            # Along a butt or an edge the grain would come out as fine stripes, as on the end of a stack of straws: spread it, so that an edge reads as one piece of wood.
            mu, mv = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            sa = (mu + (a[0] - mu) * 0.15, mv + (a[1] - mv) * 0.15)
            sb = (mu + (b[0] - mu) * 0.15, mv + (b[1] - mv) * 0.15)
            # Each strip takes a little of the texture across the edge too: a face with no area in the texture has no tangent, and the normal map goes wrong on it.
            eu, ev = sb[0] - sa[0], sb[1] - sa[1]
            el = (eu * eu + ev * ev) ** 0.5 or 1.0
            ou, ov = -ev / el, eu / el
            if chamfer > 0:
                m.face([rim[i], rim[j], front[j], front[i]], [etx(*sa), etx(*sb), etx(sb[0] + ou * 0.012, sb[1] + ov * 0.012), etx(sa[0] + ou * 0.012, sa[1] + ov * 0.012)], smooth=False)
            m.face([low[i], low[j], rim[j], rim[i]], [stx(sa[0] + ou * 0.02, sa[1] + ov * 0.02), stx(sb[0] + ou * 0.02, sb[1] + ov * 0.02), stx(*sb), stx(*sa)], smooth=False)
        if closed:
            m.face(low[::-1], [tx(*p) for p in pts[::-1]], smooth=False)

    def hewn(self, frame, u0, u1, v0, v1, region, proud=0.0, bulge=0.03, back=-0.04, top=None, breaks=(), wander=0.009):
        """A timber shaped by hand: its grain along u, its front rounded across v and wandering along u, its long edges not quite straight, its ends eased. top(u), if given, cuts its upper edge (a gable's slope).
        Rounded and smooth-shaded, which is what gives a wall volume: a flat plank catches the light all at once."""
        m = self.m
        origin = np.array(frame(u0, v0, 0.0))
        hand = np.dot(np.cross(np.array(frame(u0 + 1.0, v0, 0.0)) - origin, np.array(frame(u0, v0 + 1.0, 0.0)) - origin), np.array(frame(u0, v0, 1.0)) - origin)
        seed = self.rng.uniform(0.0, 100.0)
        low_edge, high_edge, face = wave(seed), wave(seed + 7.0), wave(seed + 13.0)
        length = u1 - u0
        ease = min(0.035, length * 0.2)
        cols = [u0, u0 + ease]
        steps = max(1, int((length - 2 * ease) / 0.3))
        cols += [u0 + ease + (length - 2 * ease) * i / steps for i in range(1, steps)]
        cols += [u1 - ease, u1]
        cols = sorted(set(cols) | {b for b in breaks if u0 + 1e-3 < b < u1 - 1e-3})
        rows = 4
        tex = self.place(region, length + 0.1, (v1 - v0) + 0.1)

        def flip(ids, uvs, smooth):
            m.face(ids if hand > 0 else ids[::-1], uvs if hand > 0 else uvs[::-1], smooth=smooth)

        grid = []
        for u in cols:
            end = min(u - u0, u1 - u) / (ease or 1.0)
            a = v0 + wander * low_edge(u)
            b = v1 + wander * high_edge(u)
            if top is not None:
                b = min(b, top(u) - 0.004)
            b = max(b, a + 0.006)
            col = []
            for r in range(rows + 1):
                f = r / rows
                v = a + (b - a) * f
                rise = (1.0 - (2.0 * f - 1.0) ** 2) ** 0.6
                w = proud + bulge * rise * min(1.0, 0.45 + 0.55 * end) * (1.0 + 0.25 * face(u + f * 0.6)) - (1.0 - min(1.0, end)) * 0.012
                col.append((u, v, w))
            grid.append(col)
        ids = [[m.v(frame(*p)) for p in col] for col in grid]
        for i in range(len(cols) - 1):
            for r in range(rows):
                p = grid[i][r], grid[i + 1][r], grid[i + 1][r + 1], grid[i][r + 1]
                flip([ids[i][r], ids[i + 1][r], ids[i + 1][r + 1], ids[i][r + 1]], [tex(q[0] - u0, q[1] - v0) for q in p], True)
        # Its long edges and ends, back into the wall.
        foot = [[m.v(frame(col[0][0], col[0][1], back)), m.v(frame(col[-1][0], col[-1][1], back))] for col in grid]
        for i in range(len(cols) - 1):
            a, b = grid[i][0], grid[i + 1][0]
            flip([foot[i][0], foot[i + 1][0], ids[i + 1][0], ids[i][0]], [tex(a[0] - u0, 0.03), tex(b[0] - u0, 0.03), tex(b[0] - u0, 0.0), tex(a[0] - u0, 0.0)], False)
            a, b = grid[i][-1], grid[i + 1][-1]
            flip([ids[i][-1], ids[i + 1][-1], foot[i + 1][1], foot[i][1]], [tex(a[0] - u0, v1 - v0), tex(b[0] - u0, v1 - v0), tex(b[0] - u0, v1 - v0 + 0.03), tex(a[0] - u0, v1 - v0 + 0.03)], False)
        for k, sign in ((0, -1), (len(cols) - 1, 1)):
            col = grid[k]
            cap = [foot[k][0]] + ids[k] + [foot[k][1]]
            uvs = [tex(0.02, 0.0)] + [tex(0.0 if q[2] > 0 else 0.01, q[1] - v0) for q in col] + [tex(0.02, v1 - v0)]
            flip(cap if sign < 0 else cap[::-1], uvs if sign < 0 else uvs[::-1], False)

    def log(self, frame, u0, u1, v0, v1, proud=0.0, bulge=0.075, back=-0.04, top=None, breaks=()):
        """A whole log, its round face out and smooth-shaded, its grain along u. Its texture is one of the log strips, its top at the strip's top, so that the light and shade painted across a strip lie across the log. top(u), if given, cuts its upper edge (a gable's slope)."""
        m = self.m
        origin = np.array(frame(u0, v0, 0.0))
        hand = np.dot(np.cross(np.array(frame(u0 + 1.0, v0, 0.0)) - origin, np.array(frame(u0, v0 + 1.0, 0.0)) - origin), np.array(frame(u0, v0, 1.0)) - origin)
        seed = self.rng.uniform(0.0, 100.0)
        low_edge, high_edge, face = wave(seed), wave(seed + 7.0), wave(seed + 13.0)
        x0, y0, w, h = self.reg["log"]
        sh = self.reg["log_strip"]
        length = u1 - u0
        ox = x0 + self.rng.uniform(2.0, w - length * self.ppm - 2.0)
        ys = y0 + self.rng.randrange(h // sh) * sh
        tex = lambda u, f: m.uv(ox + (u - u0) * self.ppm, ys + 1.0 + (1.0 - min(max(f, 0.0), 1.0)) * (sh - 3.0))
        steps = max(2, int(length / 0.28))
        cols = sorted({u0 + length * i / steps for i in range(steps + 1)} | {b for b in breaks if u0 + 1e-3 < b < u1 - 1e-3})
        rows = 10

        def flip(ids, uvs, smooth):
            m.face(ids if hand > 0 else ids[::-1], uvs if hand > 0 else uvs[::-1], smooth=smooth)

        grid = []
        for u in cols:
            a = v0 + 0.009 * low_edge(u)
            b = v1 + 0.009 * high_edge(u)
            if top is not None:
                b = min(b, top(u) - 0.004)
            b = max(b, a + 0.006)
            scale = min(1.0, (b - a) / (v1 - v0)) ** 0.5
            col = []
            for r in range(rows + 1):
                f = r / rows
                rise = (1.0 - abs(2.0 * f - 1.0) ** 2.3) ** (1.0 / 2.3)
                col.append((u, a + (b - a) * f, proud + bulge * scale * rise * (1.0 + 0.14 * face(u + f * 0.6))))
            grid.append(col)
        ids = [[m.v(frame(*p)) for p in col] for col in grid]
        for i in range(len(cols) - 1):
            for r in range(rows):
                p = grid[i][r], grid[i + 1][r], grid[i + 1][r + 1], grid[i][r + 1]
                flip([ids[i][r], ids[i + 1][r], ids[i + 1][r + 1], ids[i][r + 1]], [tex(q[0], (q[1] - v0) / (v1 - v0)) for q in p], True)
        # Its long edges, back into the wall; its ends are behind the posts and jambs, closed for the look through a window.
        foot = [[m.v(frame(col[0][0], col[0][1], back)), m.v(frame(col[-1][0], col[-1][1], back))] for col in grid]
        for i in range(len(cols) - 1):
            a, b = grid[i][0][0], grid[i + 1][0][0]
            flip([foot[i][0], foot[i + 1][0], ids[i + 1][0], ids[i][0]], [tex(a, 0.0), tex(b, 0.0), tex(b, 0.02), tex(a, 0.02)], False)
            flip([ids[i][-1], ids[i + 1][-1], foot[i + 1][1], foot[i][1]], [tex(a, 1.0), tex(b, 1.0), tex(b, 0.98), tex(a, 0.98)], False)
        for k, sign in ((0, -1), (len(cols) - 1, 1)):
            col = grid[k]
            cap = [foot[k][0]] + ids[k] + [foot[k][1]]
            uvs = [tex(col[0][0], 0.0)] + [tex(q[0] + 0.02 * (q[2] > 0), (q[1] - v0) / (v1 - v0)) for q in col] + [tex(col[0][0], 1.0)]
            flip(cap if sign < 0 else cap[::-1], uvs if sign < 0 else uvs[::-1], False)

    def facing(self, ids, pts, uvs, out, smooth):
        """A face turned towards out, a vector in the same space as pts."""
        n = np.cross(np.array(pts[1]) - np.array(pts[0]), np.array(pts[2]) - np.array(pts[0]))
        if np.dot(n, out) < 0:
            ids, uvs = ids[::-1], uvs[::-1]
        self.m.face(ids, uvs, smooth=smooth)

    def shingle(self, frame, a, b, s_head, s_butt, cut=0.0):
        """A long thin shingle, a bent sheet with a thin edge: rising towards its butt, which curls up a little off the row below, leaving a line of shadow under it; a slight crown across it; its corners eased. Its head at the top of the texture's strip and its butt at the bottom. cut: where the ridge stops it, down from its head."""
        m = self.m
        x0_, y0_, w_, h_ = self.reg["shingle"]
        rng = self.rng
        # One tile of the strip to a shingle, however wide it is: its own tone, its dark edges at its own edges.
        tile = self.reg["shingle_tile"]
        ox = x0_ + rng.randrange(w_ // tile) * tile + 1.0
        tile_w = (tile - 2.0) / (b - a)
        thick = 0.024
        twist = rng.uniform(-0.007, 0.007)
        across = (0.0, 0.05, 0.28, 0.5, 0.72, 0.95, 1.0)
        nu, ns = len(across) - 1, 6
        t0 = max(cut, 0.0)
        o = np.array(frame(a, s_head, 0.0))
        along, down, out = np.array(frame(a + 1.0, s_head, 0.0)) - o, np.array(frame(a, s_head + 1.0, 0.0)) - o, np.array(frame(a, s_head, 1.0)) - o

        def top(i, j):
            f, t = across[i], t0 + (1.0 - t0) * j / ns
            off = 2.0 * f - 1.0
            # Only its corners eased: anything more and a row becomes fish scales.
            s = s_head + (s_butt - s_head) * t - (0.02 if i in (0, nu) else 0.0) * t ** 10
            return (a + (b - a) * f, s, 0.016 + 0.04 * t + 0.016 * t ** 6 + 0.006 * (1.0 - off * off) + twist * off * t), t

        def uv(u, t):
            return m.uv(ox + (u - a) * tile_w, y0_ + 1.0 + min(max(t, 0.0), 1.0) * (h_ - 3.0))

        tops = [[top(i, j) for j in range(ns + 1)] for i in range(nu + 1)]
        up = [[m.v(frame(*tops[i][j][0])) for j in range(ns + 1)] for i in range(nu + 1)]
        low = [[m.v(frame(tops[i][j][0][0], tops[i][j][0][1], tops[i][j][0][2] - thick)) for j in range(ns + 1)] for i in range(nu + 1)]
        world = lambda p: frame(*p)
        for i in range(nu):
            for j in range(ns):
                q = tops[i][j], tops[i + 1][j], tops[i + 1][j + 1], tops[i][j + 1]
                self.facing([up[i][j], up[i + 1][j], up[i + 1][j + 1], up[i][j + 1]], [world(p[0]) for p in q], [uv(p[0][0], p[1]) for p in q], out, True)
                self.facing([low[i][j], low[i + 1][j], low[i + 1][j + 1], low[i][j + 1]], [world(p[0]) for p in q], [uv(p[0][0], 0.02) for p in q], -out, False)
        # Its thin butt catches the light; its long edges are darker.
        lip = lambda u, d: m.uv(ox + (u - a) * tile_w, y0_ + (0.62 + d) * (h_ - 3.0))
        for i in range(nu):
            p, q = tops[i][ns][0], tops[i + 1][ns][0]
            self.facing([low[i][ns], low[i + 1][ns], up[i + 1][ns], up[i][ns]], [frame(p[0], p[1], p[2] - thick), frame(q[0], q[1], q[2] - thick), world(q), world(p)], [lip(p[0], 0.0), lip(q[0], 0.0), lip(q[0], 0.06), lip(p[0], 0.06)], down, False)
        for i, sign in ((0, -1.0), (nu, 1.0)):
            for j in range(ns):
                p, q = tops[i][j][0], tops[i][j + 1][0]
                self.facing([low[i][j], low[i][j + 1], up[i][j + 1], up[i][j]], [frame(p[0], p[1], p[2] - thick), frame(q[0], q[1], q[2] - thick), world(q), world(p)], [uv(p[0] + 0.01, tops[i][j][1] * 0.6), uv(p[0] + 0.01, tops[i][j + 1][1] * 0.6), uv(p[0], tops[i][j + 1][1] * 0.6), uv(p[0], tops[i][j][1] * 0.6)], along * sign, False)

    def tone(self):
        r = self.rng.random()
        return "light" if r < 0.3 else "mid" if r < 0.9 else "dark"


def walls_frame(ox, oy, nx, ny):
    ux, uy = -ny, nx
    return lambda u, v, w: (ox + u * ux + w * nx, oy + u * uy + w * ny, v)


def upright(frame):
    """The same wall with u and v changed over, for timbers that stand: hewn runs its grain along its first axis."""
    return lambda a, b, w: frame(b, a, w)


FRONT = walls_frame(0.0, HALF_Y, 0.0, 1.0)      # u: -Blender x, Unity +x: the viewer's right, outside the door
BACK = walls_frame(0.0, -HALF_Y, 0.0, -1.0)
LEFT = walls_frame(HALF_X, 0.0, 1.0, 0.0)       # Unity -x: u towards the door's wall
RIGHT = walls_frame(-HALF_X, 0.0, -1.0, 0.0)    # Unity +x: u towards the back wall


def subtract(lo, hi, holes):
    """The parts of [lo, hi] outside the holes."""
    out = [(lo, hi)]
    for a, b in holes:
        fresh = []
        for x0, x1 in out:
            if b <= x0 or a >= x1:
                fresh.append((x0, x1))
            else:
                if a > x0:
                    fresh.append((x0, a))
                if b < x1:
                    fresh.append((b, x1))
        out = fresh
    return out


def gable_top(x):
    return WALL + (HALF_Y - abs(x)) * TAN


def outline(u, u1, v, v1, gable):
    """A flat shape, cut along the roof's line on a gable, its corners where the line crosses its top."""
    if not gable:
        top = min(v1, WALL)
        return [(u, v), (u1, v), (u1, top), (u, top)]
    breaks = [u1]
    reach = HALF_Y - (v1 - WALL) / TAN
    for x in (reach, 0.0, -reach):
        if u + 1e-4 < x < u1 - 1e-4:
            breaks.append(x)
    breaks.append(u)
    shape = [(u, v), (u1, v)] + [(x, max(min(v1, gable_top(x)), v)) for x in breaks]
    # Where the slope comes down to the board's foot, a corner would be doubled.
    return [p for i, p in enumerate(shape) if abs(p[0] - shape[i - 1][0]) + abs(p[1] - shape[i - 1][1]) > 0.003]


def courses(k, stops):
    """The logs' heights, a little uneven, their joints at the heights given: a course that ends at an opening's head or sill leaves no strip of log above or below it. stops: (height, how many logs up to it)."""
    out = []
    for (v0, _), (v1, n) in zip(stops, stops[1:]):
        edges = [v0 + (v1 - v0) * i / n + (k.rng.uniform(-0.018, 0.018) if 0 < i < n else 0.0) for i in range(n + 1)]
        out += list(zip(edges, edges[1:]))
    return out


def wall_boards(k, frame, half, gable, door=False, window_at=None):
    """Whole logs, one to a course, from corner to corner: an opening is the only thing that stops one, and the courses run on at the same height on its far side."""
    rng = k.rng
    over = not gable
    holes = []
    if door:
        holes.append((-DOOR_X - JAMB + 0.01, DOOR_X + JAMB - 0.01, 0.0, LINTEL))
    if window_at is not None:
        holes.append((window_at - WIN_W / 2 - WIN_FRAME + 0.01, window_at + WIN_W / 2 + WIN_FRAME - 0.01, WIN_LOW - WIN_FRAME, WIN_HIGH + WIN_FRAME))
    foot = FLOOR + PLINTH
    if door:
        stops = [(foot, 0), (LINTEL, 7), (WALL, 2)]
    elif window_at is not None:
        stops = [(foot, 0), (WIN_LOW - WIN_FRAME, 2), (WIN_HIGH + WIN_FRAME, 4), (WALL, 3), (RIDGE - 0.04, 5)]
    else:
        stops = [(foot, 0), (WALL, 9)] if not gable else [(foot, 0), (WALL, 9), (RIDGE - 0.04, 5)]
    for v, v1 in courses(k, stops):
        lo, hi = -half + POST - 0.03, half - POST + 0.03
        if gable and v > WALL:
            reach = HALF_Y - (v - WALL) / TAN
            lo, hi = max(lo, -reach), min(hi, reach)
        if hi - lo < 0.02:
            break
        cut = [(a, b) for a, b, h0, h1 in holes if v < h1 - 0.03 and v1 > h0 + 0.03]
        for a, b in subtract(lo, hi, cut):
            k.solid(frame, outline(a, b, v, v1, gable), -0.09, -0.03, "gap", chamfer=0.0)
            top = gable_top if gable else None
            reach2 = HALF_Y - (v1 - WALL) / TAN if gable and v1 > WALL else None
            breaks = (reach2, -reach2, 0.0) if reach2 is not None else ()
            k.log(frame, a, b, v + 0.006, v1 - 0.006, proud=rng.uniform(-0.005, 0.007), bulge=rng.uniform(0.066, 0.085), top=top, breaks=breaks)
    # The plinth along the foot, the corner posts over the logs' ends. The front and back walls' run past the corner; the gable walls' stop against them.
    ends = half + 0.05 if over else half
    for a, b in subtract(-ends, ends, [(-DOOR_X - JAMB, DOOR_X + JAMB)] if door else []):
        k.hewn(frame, a, b, FLOOR - 0.01, FLOOR + PLINTH, "mid", proud=0.06, bulge=0.04, back=0.0 if over else -0.03, wander=0.005)
    ends = half + 0.06 if over else half
    for u0, u1 in ((-ends, -half + POST), (half - POST, ends)):
        k.hewn(upright(frame), FLOOR + PLINTH - 0.01, WALL, u0, u1, "pale", proud=0.062, bulge=0.042, back=0.0 if over else -0.03, wander=0.006)


def doorway(k):
    f = FRONT
    r = k.rng
    head = DOOR_TOP
    for u0, u1 in ((-DOOR_X - JAMB, -DOOR_X), (DOOR_X, DOOR_X + JAMB)):
        k.hewn(upright(f), FLOOR - 0.01, head, u0, u1, "pale", proud=0.062, bulge=0.04, back=-REVEAL, wander=0.0)
    k.hewn(f, -DOOR_X - JAMB - 0.1, DOOR_X + JAMB + 0.1, head, LINTEL + 0.03, "pale", proud=0.095, bulge=0.04, back=-REVEAL, wander=0.004)
    # The threshold board.
    k.solid(f, [(-DOOR_X, FLOOR - 0.04), (DOOR_X, FLOOR - 0.04), (DOOR_X, FLOOR + 0.008), (-DOOR_X, FLOOR + 0.008)], -REVEAL, 0.05, "light", chamfer=0.006)
    # The step: three thick boards on top, two along its face and its ends, standing on the ground.
    y0, y1 = HALF_Y + 0.02, HALF_Y + STEP_OUT
    rows = 3
    top = lambda u, v, w: (-u, v, FLOOR + w)
    for i in range(rows):
        a, b = y0 + (y1 - y0) * i / rows + 0.004, y0 + (y1 - y0) * (i + 1) / rows - 0.004
        if i == rows - 1:
            b += 0.03
        k.hewn(top, -STEP_X - 0.03, STEP_X + 0.03, a, b, k.tone(), proud=-0.018, bulge=0.018, back=-0.07, wander=0.004)
    sf = walls_frame(0.0, y1, 0.0, 1.0)
    for v0, v1 in ((-0.1, 0.09), (0.09, FLOOR - 0.065)):
        k.solid(sf, [(-STEP_X - 0.02, v0), (STEP_X + 0.02, v0), (STEP_X + 0.02, v1), (-STEP_X - 0.02, v1)], -0.03, 0.0, k.tone(), chamfer=0.01, closed=True)
    half = (y1 - y0) / 2 - 0.015
    for s in (-1.0, 1.0):
        side = walls_frame(s * STEP_X, (y0 + y1) / 2 - 0.015, s, 0.0)
        for v0, v1 in ((-0.1, 0.09), (0.09, FLOOR - 0.065)):
            k.solid(side, [(-half, v0), (half, v0), (half, v1), (-half, v1)], -0.05, 0.0, k.tone(), chamfer=0.008)


def window(k, frame, c):
    u0, u1 = c - WIN_W / 2, c + WIN_W / 2
    v0, v1 = WIN_LOW, WIN_HIGH
    F = WIN_FRAME
    k.hewn(upright(frame), v0, v1, u0 - F, u0, "pale", proud=0.062, bulge=0.04, back=-REVEAL, wander=0.0)
    k.hewn(upright(frame), v0, v1, u1, u1 + F, "pale", proud=0.062, bulge=0.04, back=-REVEAL, wander=0.0)
    k.hewn(frame, u0 - F - 0.07, u1 + F + 0.07, v1, v1 + F + 0.03, "pale", proud=0.09, bulge=0.04, back=-REVEAL, wander=0.004)
    k.hewn(frame, u0 - F - 0.09, u1 + F + 0.09, v0 - F, v0, "pale", proud=0.12, bulge=0.035, back=-REVEAL, wander=0.004)
    # Its bars: four panes, the glass is the scene's.
    for u_a, u_b, v_a, v_b in (((u0 + u1) / 2 - 0.022, (u0 + u1) / 2 + 0.022, v0, v1), (u0, u1, (v0 + v1) / 2 - 0.022, (v0 + v1) / 2 + 0.022)):
        k.solid(frame, [(u_a, v_a), (u_b, v_a), (u_b, v_b), (u_a, v_b)], -0.09, -0.04, "dark", chamfer=0.006)


def stone(u0, v0, u1, v1, r):
    return [(u0 + r, v0), (u1 - r, v0), (u1, v0 + r), (u1, v1 - r), (u1 - r, v1), (u0 + r, v1), (u0, v1 - r), (u0, v0 + r)]


def foundation(k, frame, half, over):
    rng = k.rng
    edge = half + 0.06 if over else half
    back = -0.005 if over else -0.04
    k.solid(frame, [(-edge, -0.14), (edge, -0.14), (edge, FLOOR), (-edge, FLOOR)], 0.0 if over else -0.1, 0.012, "gap", chamfer=0.0)
    for c, (v0, v1) in enumerate(((-0.14, 0.015), (0.022, 0.13), (0.137, FLOOR - 0.004))):
        u = -edge + (0.14 if c == 1 else 0.0)
        if c == 1:
            k.solid(frame, stone(-edge + 0.003, v0, u - 0.008, v1, 0.018), back, rng.uniform(0.03, 0.05), "stone_a", chamfer=0.016, closed=over)
        while u < edge - 0.01:
            u1 = min(u + rng.uniform(0.22, 0.44), edge)
            if edge - u1 < 0.14:
                u1 = edge
            k.solid(frame, stone(u + 0.005, v0 + rng.uniform(0.0, 0.006), u1 - 0.005, v1 - rng.uniform(0.0, 0.006), 0.018), back, rng.uniform(0.03, 0.055), "stone_a" if rng.random() < 0.62 else "stone_b", chamfer=0.016, closed=over)
            u = u1


def roof(k):
    rng = k.rng
    slope_len = (EAVE_Y ** 2 + (RIDGE - EAVE_H) ** 2) ** 0.5
    ny, nz = (RIDGE - EAVE_H) / slope_len, EAVE_Y / slope_len    # the +y slope's outward normal
    dy, dz = EAVE_Y / slope_len, -(RIDGE - EAVE_H) / slope_len   # down the slope
    rows = 8
    expo = slope_len / rows
    for side in (1.0, -1.0):
        # u along the eave, s down the slope from the ridge, w out of the roof.
        def frame(u, s, w, side=side):
            return (-u * side, side * (dy * s + ny * w), RIDGE + dz * s + nz * w)

        frame_edge = GABLE_X + 0.02
        k.solid(frame, [(-GABLE_X, 0.0), (GABLE_X, 0.0), (GABLE_X, slope_len), (-GABLE_X, slope_len)], -0.1, 0.0, "dark", chamfer=0.0, grain_v=True, closed=True)

        # Regular rows, each one's joints over the middles of the last's, every butt on the row's line.
        for r in range(rows):
            s_butt = expo * (r + 1) + (0.07 if r == rows - 1 else 0.012)
            s_head = s_butt - expo * 1.45
            cut = max(0.0, -s_head / (s_butt - s_head))
            u = -frame_edge - (0.22 if r % 2 else 0.0)
            while u < frame_edge:
                u1 = u + rng.uniform(0.38, 0.5)
                if frame_edge - u1 < 0.2:
                    u1 = frame_edge
                a, b = max(u, -frame_edge) + 0.009, min(u1, frame_edge) - 0.009
                if b - a > 0.05:
                    jog = rng.uniform(-0.006, 0.006)
                    k.shingle(frame, a, b, s_head + jog, s_butt + jog, cut=cut)
                u = u1
        # The fascia along the eave, a heavy board.
        fascia = walls_frame(0.0, side * EAVE_Y, 0.0, side)
        # Its top stays under the shingles, or it stands on the roof as a bar; its foot clear of the door's lintel from the yard.
        k.hewn(fascia, -GABLE_X, GABLE_X, EAVE_H - 0.17, EAVE_H - 0.005, "mid", proud=0.0, bulge=0.035, back=-0.08, wander=0.003)
        # The soffit, from the fascia back to the wall, facing down.
        y0, y1 = HALF_Y - 0.02, EAVE_Y - 0.03
        z0, z1 = RIDGE - y0 * TAN - 0.12, RIDGE - y1 * TAN - 0.12
        ids = [k.m.v((s_x * GABLE_X, side * yy, zz)) for s_x, yy, zz in ((1, y0, z0), (-1, y0, z0), (-1, y1, z1), (1, y1, z1))]
        tex0 = k.place("dark", 8.0, 0.4)
        uvs = [tex0(0.0, 0.0), tex0(7.8, 0.0), tex0(7.8, 0.35), tex0(0.0, 0.35)]
        if side < 0:
            ids, uvs = ids[::-1], uvs[::-1]
        k.m.face(ids, uvs, smooth=False)
        # The rafters' ends, thick stubs under the fascia and out past it.
        n_r = 11
        end = walls_frame(0.0, side * (EAVE_Y + 0.05), 0.0, side)
        depth = EAVE_Y + 0.05 - HALF_Y
        for i in range(n_r):
            x = -GABLE_X + 0.2 + i * (2 * GABLE_X - 0.4) / (n_r - 1)
            k.solid(end, stone(x - 0.06, EAVE_H - 0.3, x + 0.06, EAVE_H - 0.17, 0.042), -depth, 0.0, "mid", chamfer=0.012)
    # The ridge: two heavy boards meeting over the top.
    for side in (1.0, -1.0):
        def fr(u, s, w, side=side):
            return (-u * side, side * (dy * s + ny * w), RIDGE + dz * s + nz * w)
        k.solid(fr, [(-GABLE_X, 0.0), (GABLE_X, 0.0), (GABLE_X, 0.25), (-GABLE_X, 0.25)], 0.05, 0.105, "mid", chamfer=0.014)
    # The barge boards on the gables, thick against the sky, along each rafter line; a beam's end under each.
    for sx in (1.0, -1.0):
        for side in (1.0, -1.0):
            def fb(u, v, w, sx=sx, side=side):
                return (sx * (GABLE_X - 0.01 + w), side * u, v)
            # Its grain along its own length, down the slope.
            patch = k.place("mid", slope_len + 0.1, 0.45)
            along = lambda u, v: patch((EAVE_Y + 0.01 - u) * dy + (v - EAVE_H) * (-dz), 0.2 + (EAVE_Y + 0.01 - u) * dz + (v - EAVE_H) * dy)
            k.solid(fb, [(EAVE_Y + 0.01, EAVE_H - 0.2), (0.0, RIDGE - 0.21), (0.0, RIDGE + 0.115), (EAVE_Y + 0.01, EAVE_H + 0.105)], -0.08, 0.05, "mid", chamfer=0.018, closed=True, tex=along)
        beam = walls_frame(sx * (GABLE_X - 0.09), 0.0, sx, 0.0)
        for y in (-1.75, 0.0, 1.75):
            z = RIDGE - abs(y) * TAN - 0.14
            k.solid(beam, stone(y - 0.09, z - 0.2, y + 0.09, z, 0.03), -(GABLE_X - 0.09 - HALF_X), 0.0, "mid", chamfer=0.012)
    # The roof's underside at the gable ends, facing down, beyond the walls.
    for sx in (1.0, -1.0):
        for side in (1.0, -1.0):
            x0, x1 = sx * HALF_X, sx * (GABLE_X - 0.06)
            drop = -0.1 * nz
            pts = [(x0, 0.0, RIDGE + drop), (x1, 0.0, RIDGE + drop), (x1, side * EAVE_Y, RIDGE - EAVE_Y * TAN + drop), (x0, side * EAVE_Y, RIDGE - EAVE_Y * TAN + drop)]
            n_ = np.cross(np.array(pts[1]) - np.array(pts[0]), np.array(pts[2]) - np.array(pts[0]))
            tex0 = k.place("dark", 4.0, 0.5)
            uvs = [tex0(0.0, 0.0), tex0(0.0, 0.3), tex0(3.8, 0.3), tex0(3.8, 0.0)]
            ids = [k.m.v(p) for p in pts]
            if n_[2] > 0:
                ids, uvs = ids[::-1], uvs[::-1]
            k.m.face(ids, uvs, smooth=False)


def chimney(k):
    rng = k.rng
    cx, cy = CHIMNEY_X, -CHIMNEY_Y
    half = CHIMNEY_HALF
    low = RIDGE - abs(CHIMNEY_Y) * TAN - 0.3
    cap_at = CHIMNEY_TOP - 0.2
    faces = (walls_frame(cx, cy + half, 0.0, 1.0), walls_frame(cx, cy - half, 0.0, -1.0), walls_frame(cx + half, cy, 1.0, 0.0), walls_frame(cx - half, cy, -1.0, 0.0))
    for f in faces:
        k.solid(f, [(-half, low), (half, low), (half, cap_at), (-half, cap_at)], -0.04, -0.012, "mortar", chamfer=0.0)
    course = 0.117
    n = int((cap_at - low) / course)
    h_ = (cap_at - low) / n
    for i in range(n):
        v0 = low + i * h_
        for fi, f in enumerate(faces):
            u = -half - (0.1167 if (i + fi) % 2 else 0.0)
            while u < half - 0.01:
                u1 = u + 0.2333
                a, b = max(u, -half), min(u1, half)
                if b - a > 0.03:
                    k.solid(f, [(a + 0.004, v0 + 0.006), (b - 0.004, v0 + 0.006), (b - 0.004, v0 + h_ - 0.006), (a + 0.004, v0 + h_ - 0.006)], -0.03, rng.uniform(0.0, 0.007), "brick", chamfer=0.007)
                u = u1
    # Flashing where it comes through the roof, its foot on the slope.
    slope = lambda y: RIDGE - abs(y) * TAN + 0.09
    for f, y_at in ((faces[0], lambda u: cy + half), (faces[1], lambda u: cy - half), (faces[2], lambda u: cy + u), (faces[3], lambda u: cy - u)):
        k.solid(f, [(-half - 0.02, slope(y_at(-half - 0.02)) - 0.03), (half + 0.02, slope(y_at(half + 0.02)) - 0.03), (half + 0.02, slope(y_at(half + 0.02)) + 0.11), (-half - 0.02, slope(y_at(-half - 0.02)) + 0.11)], -0.02, 0.018, "iron", chamfer=0.004)
    # The cap: stones round a dark mouth, two courses, the top one wider.
    top = lambda u, v, w: (cx - u, cy + v, cap_at + w)
    for w0, w1, H, t in ((0.0, 0.09, half + 0.02, 0.2), (0.09, 0.2, half + 0.07, 0.23)):
        k.solid(top, [(-H + t, -H + t), (H - t, -H + t), (H - t, H - t), (-H + t, H - t)], w0 - 0.1, w0 + 0.01, "gap", chamfer=0.0)
        for s in (-1.0, 1.0):
            # Along two sides, a stone's length each; then the two sides between them.
            u = -H
            while u < H - 0.02:
                u1 = min(u + rng.uniform(0.22, 0.36), H)
                if H - u1 < 0.12:
                    u1 = H
                a, b = sorted((s * (H - t), s * H))
                k.solid(top, [(u + 0.004, a), (u1 - 0.004, a), (u1 - 0.004, b), (u + 0.004, b)], w0, w1 - rng.uniform(0.0, 0.012), "stone_a" if rng.random() < 0.6 else "stone_b", chamfer=0.012, closed=True)
                u = u1
            v = -H + t
            while v < H - t - 0.02:
                v1 = min(v + rng.uniform(0.2, 0.32), H - t)
                if H - t - v1 < 0.1:
                    v1 = H - t
                a, b = sorted((s * (H - t), s * H))
                k.solid(top, [(a, v + 0.004), (b, v + 0.004), (b, v1 - 0.004), (a, v1 - 0.004)], w0, w1 - rng.uniform(0.0, 0.012), "stone_a" if rng.random() < 0.6 else "stone_b", chamfer=0.012, closed=True)
                v = v1


def lining(k, frame, half, gable, holes):
    """The boards' inner side, for what shows from the yard through the door and the windows, when the HS_ room walls are hidden. Faces in, 0.1 behind the wall's face."""
    inner = lambda u, v, w: frame(u, v, -0.1 - w)
    lo, hi = -half + 0.08, half - 0.08
    v = FLOOR
    while v < (RIDGE - 0.1 if gable else WALL):
        v1 = v + k.rng.uniform(0.24, 0.3)
        a0, b0 = lo, hi
        if gable and v > WALL:
            reach = HALF_Y - (v - WALL) / TAN
            a0, b0 = max(lo, -reach), min(hi, reach)
        if b0 - a0 < 0.05:
            break
        spans = [(a, b, v, v1) for a, b in subtract(a0, b0, [(a, b) for a, b, h0, h1 in holes if v < h1 and v1 > h0])]
        for a, b, h0, h1 in holes:
            if v < h1 and v1 > h0:
                if v1 > h1 + 0.02:
                    spans.append((a, b, h1, v1))
                if v < h0 - 0.02:
                    spans.append((a, b, v, h0))
        for a, b, v0, v2 in spans:
            k.solid(inner, outline(a, b, v0 + 0.003, v2 - 0.003, gable), -0.015, 0.0, k.tone(), chamfer=0.005)
        v = v1


def house(tex):
    k = Kit(tex)
    wall_boards(k, FRONT, HALF_X, False, door=True)
    wall_boards(k, BACK, HALF_X, False)
    wall_boards(k, LEFT, HALF_Y, True, window_at=-WIN_Y)
    wall_boards(k, RIGHT, HALF_Y, True, window_at=WIN_Y)
    doorway(k)
    window(k, LEFT, -WIN_Y)
    window(k, RIGHT, WIN_Y)
    lining(k, FRONT, HALF_X, False, [(-DOOR_X, DOOR_X, 0.0, DOOR_TOP)])
    lining(k, BACK, HALF_X, False, [])
    lining(k, LEFT, HALF_Y, True, [(-WIN_Y - WIN_W / 2, -WIN_Y + WIN_W / 2, WIN_LOW, WIN_HIGH)])
    lining(k, RIGHT, HALF_Y, True, [(WIN_Y - WIN_W / 2, WIN_Y + WIN_W / 2, WIN_LOW, WIN_HIGH)])
    for f, half, over in ((FRONT, HALF_X, True), (BACK, HALF_X, True), (LEFT, HALF_Y, False), (RIGHT, HALF_Y, False)):
        foundation(k, f, half, over)
    roof(k)
    chimney(k)
    # The underside, for when she's in the air: rough planks and two joists, facing down.
    under = lambda u, v, w: (-u, v, -0.14 - w)
    y = -HALF_Y - 0.06
    while y < HALF_Y + 0.06:
        y1 = min(y + k.rng.uniform(0.26, 0.4), HALF_Y + 0.06)
        k.solid(under, [(-HALF_X - 0.06, y), (HALF_X + 0.06, y), (HALF_X + 0.06, y1), (-HALF_X - 0.06, y1)], -0.02, 0.0, k.tone(), chamfer=0.008)
        y = y1
    for x in (-1.9, 1.9):
        k.solid(under, [(x - 0.09, -HALF_Y), (x + 0.09, -HALF_Y), (x + 0.09, HALF_Y), (x - 0.09, HALF_Y)], -0.01, 0.1, "dark", chamfer=0.012, grain_v=True)
    return k.m


def door(tex):
    """The leaf, 1.198 x 1.878 x 0.06, the size Ch0GrayboxBuilder gives the door now (k_DoorLeafWidth, k_DoorLeafHeight), not ART-232's 1.23 x 2.17: six boards, two battens with rivets, two strap hinges, a ring. Origin at its foot on the hinge edge, in the middle of its thickness, as HS_Door's; it runs towards Unity +x (Blender -x); the outside to Blender +y."""
    k = Kit(tex)
    W_, H_, T = 1.198, 1.878, 0.03
    f = lambda u, v, w: (-u, w, v)
    b = lambda u, v, w: (-(W_ - u), -w, v)
    for fr in (f, b):
        k.solid(fr, [(0.003, 0.003), (W_ - 0.003, 0.003), (W_ - 0.003, H_ - 0.003), (0.003, H_ - 0.003)], -0.004, 0.004, "gap", chamfer=0.0)
    n = 6
    for i in range(n):
        a, c = W_ * i / n + 0.003, W_ * (i + 1) / n - 0.003
        tone = ("light", "mid", "light", "mid", "light", "mid")[i]
        k.solid(f, [(a, 0.0), (c, 0.0), (c, H_), (a, H_)], 0.0, T - 0.002, tone, chamfer=0.007, grain_v=True)
        k.solid(b, [(W_ - c, 0.0), (W_ - a, 0.0), (W_ - a, H_), (W_ - c, H_)], 0.0, T - 0.002, tone, chamfer=0.007, grain_v=True)

    def rivet(fr, u, v, w, r=0.012):
        ring = [k.m.v(fr(u + r * cos(tau * j / 8), v + r * sin(tau * j / 8), w)) for j in range(8)]
        tip = k.m.v(fr(u, v, w + r * 0.7))
        t_ = k.place("iron", 0.06, 0.06)
        uv = [t_(0.02 + 0.015 * cos(tau * j / 8), 0.02 + 0.015 * sin(tau * j / 8)) for j in range(8)]
        for j in range(8):
            k.m.face([ring[j], ring[(j + 1) % 8], tip], [uv[j], uv[(j + 1) % 8], t_(0.02, 0.02)], smooth=False)

    # Battens, outside and in.
    for fr, v0 in ((f, 0.18), (f, H_ - 0.3), (b, 0.18), (b, H_ - 0.3)):
        k.solid(fr, [(0.0, v0), (W_, v0), (W_, v0 + 0.12), (0.0, v0 + 0.12)], T - 0.003, T + 0.026, "mid", chamfer=0.008)
        for i in range(6):
            rivet(fr, 0.07 + i * (W_ - 0.14) / 5, v0 + 0.06, T + 0.026)
    # Strap hinges with a point, their plates on the frame side; a ring in its plate at the latch.
    for v in (0.42, H_ - 0.42):
        k.solid(f, [(0.0, v - 0.03), (0.6, v - 0.03), (0.68, v), (0.6, v + 0.03), (0.0, v + 0.03)], T - 0.002, T + 0.01, "iron", chamfer=0.003)
        for i in range(4):
            rivet(f, 0.1 + i * 0.16, v, T + 0.01, 0.01)
        k.solid(f, [(-0.015, v - 0.11), (0.03, v - 0.11), (0.03, v + 0.11), (-0.015, v + 0.11)], T - 0.002, T + 0.022, "iron", chamfer=0.004)
    k.solid(f, [(W_ - 0.13, 0.84), (W_ - 0.05, 0.84), (W_ - 0.05, 0.96), (W_ - 0.13, 0.96)], T - 0.002, T + 0.008, "iron", chamfer=0.002)
    rc = np.array((-(W_ - 0.09), T + 0.03, 0.81))
    tube_r, ring_r, around, sides = 0.009, 0.05, 20, 6
    rows = []
    for i in range(around):
        th = tau * i / around
        c = rc + np.array((ring_r * cos(th), 0.0, ring_r * sin(th)))
        out_ = np.array((cos(th), 0.0, sin(th)))
        rows.append([k.m.v(c + out_ * (tube_r * cos(tau * j / sides)) + np.array((0.0, tube_r * sin(tau * j / sides), 0.0))) for j in range(sides)])
    t_ = k.place("iron", 0.4, 0.1)
    for i in range(around):
        i1 = (i + 1) % around
        for j in range(sides):
            j1 = (j + 1) % sides
            a_, b_ = 0.015 * i, 0.015 * (i + 1)
            c_, d_ = 0.01 * j, 0.01 * (j + 1)
            k.m.face([rows[i][j], rows[i][j1], rows[i1][j1], rows[i1][j]], [t_(a_, c_), t_(a_, d_), t_(b_, d_), t_(b_, c_)])
    return k.m


def show_backs(ob):
    """Back faces in magenta: Unity doesn't draw them."""
    t = ob.data.materials[0].node_tree
    out = next(n for n in t.nodes if n.type == "OUTPUT_MATERIAL")
    bsdf = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
    geo = t.nodes.new("ShaderNodeNewGeometry")
    em = t.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (1, 0, 1, 1)
    mix = t.nodes.new("ShaderNodeMixShader")
    t.links.new(geo.outputs["Backfacing"], mix.inputs[0])
    t.links.new(bsdf.outputs[0], mix.inputs[1])
    t.links.new(em.outputs[0], mix.inputs[2])
    t.links.new(mix.outputs[0], out.inputs[0])


def to_export(name, builder, tex, folder):
    clean()
    m = builder(tex)
    ob = to_object(m, name, material(tex, "HouseV2"))
    print(f"{name}: {m.tris()} tris")
    ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:]
    tex = argv[0]
    if "--render" in argv:
        folder = argv[argv.index("--render") + 1]
        os.makedirs(folder, exist_ok=True)
        clean()
        stage()
        m = house(tex)
        print("house tris", m.tris())
        ob = to_object(m, "House", material(tex, "HouseV2"))
        shoot(folder + "/h_three.png", (9.5, 12.5, 1.7), (0, 0, 2.1), 40, 1280, 720, 24)
        shoot(folder + "/h_door.png", (2.2, 7.2, 1.6), (0, 3.1, 1.5), 36, 1280, 720, 24)
        show_backs(ob)
        shoot(folder + "/b_a.png", (9.0, 11.0, 6.0), (0, 0, 2.0), 36, 800, 520, 8)
        shoot(folder + "/b_b.png", (-9.0, -11.0, 7.0), (0, 0, 2.0), 36, 800, 520, 8)
        shoot(folder + "/b_c.png", (10.0, -9.0, -4.0), (0, 0, 1.0), 36, 800, 520, 8)
    if "--export" in argv:
        folder = argv[argv.index("--export") + 1]
        os.makedirs(folder, exist_ok=True)
        to_export("SM_HouseV2", house, tex, folder)
        to_export("SM_HouseDoorV2", door, tex, folder)
