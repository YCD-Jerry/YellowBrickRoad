"""Dorothy's house (ART-231, ART-219, sizes in tripo/HANDOFF_TO_MODELING_2026-11-04.md), and its door (ART-232). Every board, shingle, stone and brick is its own solid, so the outline and the shadows are real; one atlas.
Blender (x, y, z) becomes Unity (-x, z, -y). So the door's wall is Blender +y (Unity -z), and the chimney at Unity (+2.7, +1.0) is Blender (-2.7, -1.0).
Walls 7.2 x 6.2, wall 2.8, ridge 4.25, eave edge 2.64; door clear 1.2 wide, floor 0.25 to head 2.40; window 1.0 x 0.8, sill 1.10, its middle 0.3 towards the back wall; step 1.6 x 0.55, top 0.25.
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
DOOR_X, DOOR_TOP, JAMB, LINTEL = 0.6, 2.40, 0.14, 2.55
WIN_Y, WIN_W, WIN_LOW, WIN_HIGH, WIN_FRAME = 0.3, 1.0, 1.1, 1.9, 0.12
STEP_X, STEP_OUT = 0.8, 0.55
CHIMNEY_X, CHIMNEY_Y, CHIMNEY_HALF, CHIMNEY_TOP = 2.7, 1.0, 0.35, 5.0
TAN = (RIDGE - EAVE_H) / EAVE_Y
REVEAL = 0.2
POST = 0.2
PLINTH = 0.14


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

    def solid(self, frame, pts, w0, w1, region, chamfer=0.006, grain_v=False, lean=0.0, closed=False, edge=None):
        """A piece through a plane: the outline pts in (u, v), its front at w1, its sides down to w0, whichever way round the frame and the outline turn.
        lean takes its front back towards the top of v, so that it lies like a lapped board or a shingle. Its chamfer takes another region's wood, so that the edges read worn."""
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

        tex, etex = mapper(region), mapper(edge)
        front_w = lambda v: w1 - lean * (v - vmin) / (sv or 1.0)
        inner = []
        for u, v in pts:
            du, dv = cu - u, cv - v
            inner.append((u + (min(chamfer, su * 0.4) * (1 if du > 0 else -1) if abs(du) > 1e-6 else 0.0), v + (min(chamfer, sv * 0.4) * (1 if dv > 0 else -1) if abs(dv) > 1e-6 else 0.0)))
        front = [m.v(frame(u, v, front_w(v))) for u, v in inner]
        m.face(front, [tex(u, v) for u, v in inner], smooth=False)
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
                m.face([rim[i], rim[j], front[j], front[i]], [etex(*sa), etex(*sb), etex(sb[0] + ou * 0.012, sb[1] + ov * 0.012), etex(sa[0] + ou * 0.012, sa[1] + ov * 0.012)], smooth=False)
            m.face([low[i], low[j], rim[j], rim[i]], [tex(sa[0] + ou * 0.02, sa[1] + ov * 0.02), tex(sb[0] + ou * 0.02, sb[1] + ov * 0.02), tex(*sb), tex(*sa)], smooth=False)
        if closed:
            m.face(low[::-1], [tex(*p) for p in pts[::-1]], smooth=False)

    def nail(self, frame, u, v, w, r=0.0065):
        spot = self.place("iron", 0.04, 0.04)
        ids = [self.m.v(frame(u + du, v + dv, w)) for du, dv in ((-r, -r), (r, -r), (r, r), (-r, r))]
        self.m.face(ids, [spot(0.0, 0.0), spot(0.02, 0.0), spot(0.02, 0.02), spot(0.0, 0.02)], smooth=False)

    def tone(self):
        r = self.rng.random()
        return "light" if r < 0.36 else "mid" if r < 0.92 else "dark"


def walls_frame(ox, oy, nx, ny):
    ux, uy = -ny, nx
    return lambda u, v, w: (ox + u * ux + w * nx, oy + u * uy + w * ny, v)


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
    """A board's shape, cut along the roof's line on a gable, its corners where the line crosses its top."""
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


def wall_boards(k, frame, half, gable, door=False, window_at=None):
    rng = k.rng
    over = not gable
    holes = []
    if door:
        holes.append((-DOOR_X - JAMB + 0.01, DOOR_X + JAMB - 0.01, 0.0, LINTEL))
    if window_at is not None:
        holes.append((window_at - WIN_W / 2 - WIN_FRAME + 0.01, window_at + WIN_W / 2 + WIN_FRAME - 0.01, WIN_LOW - WIN_FRAME, WIN_HIGH + WIN_FRAME))
    v = FLOOR + PLINTH
    while v < (RIDGE - 0.04 if gable else WALL):
        v1 = v + rng.uniform(0.185, 0.215)
        lo, hi = -half + POST - 0.02, half - POST + 0.02
        if gable and v > WALL:
            reach = HALF_Y - (v - WALL) / TAN
            lo, hi = max(lo, -reach), min(hi, reach)
        if hi - lo < 0.02:
            break
        cut = [(a, b) for a, b, h0, h1 in holes if v < h1 and v1 > h0]
        spans = [(a, b, v, v1) for a, b in subtract(lo, hi, cut)]
        for a, b, h0, h1 in holes:
            if v < h1 and v1 > h0:
                # What of this course stays above and below the opening.
                if v1 > h1 + 0.02:
                    spans.append((a, b, h1, v1))
                if v < h0 - 0.02:
                    spans.append((a, b, v, h0))
        for a, b, v0, v2 in spans:
            k.solid(frame, outline(a, b, v0, v2, gable), -0.09, -0.03, "gap", chamfer=0.0)
            u = a
            first = True
            while u < b - 0.01:
                u1 = min(u + (rng.uniform(0.5, 2.6) if first else rng.uniform(1.0, 3.3)), b)
                first = False
                if b - u1 < 0.35:
                    u1 = b
                proud = rng.uniform(0.0, 0.008)
                shape = outline(u + 0.003, u1 - 0.003, v0 + 0.003, v2 - 0.006, gable)
                k.solid(frame, shape, -0.04, proud + 0.012, k.tone(), chamfer=0.009, lean=rng.uniform(0.008, 0.016))
                for x in (u + 0.045, u1 - 0.045):
                    if u1 - u > 0.2 and (not gable or v2 < gable_top(x) - 0.02):
                        k.nail(frame, x, v0 + (v2 - v0) * 0.3, proud + 0.0095)
                        k.nail(frame, x, v0 + (v2 - v0) * 0.72, proud + 0.0045)
                u = u1
        v = v1
    # The plinth along the foot, the corner posts over the boards' ends.
    ends = half + 0.038 if over else half
    for a, b in subtract(-ends, ends, [(-DOOR_X - JAMB, DOOR_X + JAMB)] if door else []):
        k.solid(frame, [(a, FLOOR - 0.01), (b, FLOOR - 0.01), (b, FLOOR + PLINTH), (a, FLOOR + PLINTH)], 0.0 if over else -0.03, 0.038, k.tone(), chamfer=0.012, closed=over)
    ends = half + 0.035 if over else half
    for u0, u1 in ((-ends, -half + POST), (half - POST, ends)):
        k.solid(frame, [(u0, FLOOR + PLINTH), (u1, FLOOR + PLINTH), (u1, WALL), (u0, WALL)], 0.0 if over else -0.03, 0.035, "pale", chamfer=0.016, grain_v=True, closed=over)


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


def doorway(k):
    f = FRONT
    r = k.rng
    head = DOOR_TOP
    for u0, u1 in ((-DOOR_X - JAMB, -DOOR_X), (DOOR_X, DOOR_X + JAMB)):
        k.solid(f, [(u0, FLOOR - 0.01), (u1, FLOOR - 0.01), (u1, head), (u0, head)], -REVEAL, 0.05, "pale", chamfer=0.014, grain_v=True)
    k.solid(f, [(-DOOR_X - JAMB - 0.06, head), (DOOR_X + JAMB + 0.06, head), (DOOR_X + JAMB + 0.06, LINTEL), (-DOOR_X - JAMB - 0.06, LINTEL)], -REVEAL, 0.075, "pale", chamfer=0.016)
    # The threshold board.
    k.solid(f, [(-DOOR_X, FLOOR - 0.04), (DOOR_X, FLOOR - 0.04), (DOOR_X, FLOOR + 0.008), (-DOOR_X, FLOOR + 0.008)], -REVEAL, 0.05, "light", chamfer=0.006)
    # The step: three boards on top, two along its face and its ends, standing on the ground.
    y0, y1 = HALF_Y + 0.02, HALF_Y + STEP_OUT
    rows = 3
    top = lambda u, v, w: (-u, v, FLOOR + w)
    for i in range(rows):
        a, b = y0 + (y1 - y0) * i / rows + 0.002, y0 + (y1 - y0) * (i + 1) / rows - 0.002
        if i == rows - 1:
            b += 0.02
        k.solid(top, [(-STEP_X - 0.02, a), (STEP_X + 0.02, a), (STEP_X + 0.02, b), (-STEP_X - 0.02, b)], -0.05, r.uniform(-0.004, 0.0), k.tone(), chamfer=0.009, closed=True)
    sf = walls_frame(0.0, y1, 0.0, 1.0)
    for v0, v1 in ((-0.1, 0.09), (0.09, FLOOR - 0.05)):
        k.solid(sf, [(-STEP_X - 0.02, v0), (STEP_X + 0.02, v0), (STEP_X + 0.02, v1), (-STEP_X - 0.02, v1)], -0.03, 0.0, k.tone(), chamfer=0.008, closed=True)
    half = (y1 - y0) / 2 - 0.015
    for s in (-1.0, 1.0):
        side = walls_frame(s * STEP_X, (y0 + y1) / 2 - 0.015, s, 0.0)
        for v0, v1 in ((-0.1, 0.09), (0.09, FLOOR - 0.05)):
            k.solid(side, [(-half, v0), (half, v0), (half, v1), (-half, v1)], -0.05, 0.0, k.tone(), chamfer=0.006)


def window(k, frame, c):
    u0, u1 = c - WIN_W / 2, c + WIN_W / 2
    v0, v1 = WIN_LOW, WIN_HIGH
    F = WIN_FRAME
    k.solid(frame, [(u0 - F, v0), (u0, v0), (u0, v1), (u0 - F, v1)], -REVEAL, 0.035, "pale", chamfer=0.012, grain_v=True)
    k.solid(frame, [(u1, v0), (u1 + F, v0), (u1 + F, v1), (u1, v1)], -REVEAL, 0.035, "pale", chamfer=0.012, grain_v=True)
    k.solid(frame, [(u0 - F - 0.04, v1), (u1 + F + 0.04, v1), (u1 + F + 0.04, v1 + F), (u0 - F - 0.04, v1 + F)], -REVEAL, 0.055, "pale", chamfer=0.014)
    k.solid(frame, [(u0 - F - 0.06, v0 - F), (u1 + F + 0.06, v0 - F), (u1 + F + 0.06, v0), (u0 - F - 0.06, v0)], -REVEAL, 0.085, "pale", chamfer=0.014, closed=True)


def stone(u0, v0, u1, v1, r):
    return [(u0 + r, v0), (u1 - r, v0), (u1, v0 + r), (u1, v1 - r), (u1 - r, v1), (u0 + r, v1), (u0, v1 - r), (u0, v0 + r)]


def foundation(k, frame, half, over):
    rng = k.rng
    edge = half + 0.05 if over else half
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
    rows = 7
    expo = slope_len / rows
    for side in (1.0, -1.0):
        # u along the eave, s down the slope from the ridge, w out of the roof.
        def frame(u, s, w, side=side):
            return (-u * side, side * (dy * s + ny * w), RIDGE + dz * s + nz * w)

        # A shingle's outline runs up the slope, so that its lean thins it towards its head.
        shingle = lambda u, v, w, f=frame: f(u, -v, w)
        frame_edge = GABLE_X + 0.02
        k.solid(frame, [(-GABLE_X, 0.0), (GABLE_X, 0.0), (GABLE_X, slope_len), (-GABLE_X, slope_len)], -0.1, 0.0, "dark", chamfer=0.0, grain_v=True, closed=True)
        for r in range(rows):
            s_butt = expo * (r + 1) + 0.015
            s_head = s_butt - expo * 1.45
            u = -frame_edge + (rng.uniform(0.12, 0.26) if r % 2 else 0.0)
            if r % 2:
                k.solid(shingle, [(-frame_edge, -s_butt), (u - 0.008, -s_butt), (u - 0.008, -max(s_head, 0.0)), (-frame_edge, -max(s_head, 0.0))], 0.0, 0.074, "mid", chamfer=0.009, grain_v=True, lean=0.055, closed=True)
            while u < frame_edge:
                u1 = min(u + rng.uniform(0.28, 0.56), frame_edge)
                if frame_edge - u1 < 0.16:
                    u1 = frame_edge
                a, b = u + 0.008, u1 - 0.008
                dark = 0.04 + 0.14 * (1.0 - r / (rows - 1.0))
                t = rng.random()
                region = "dark" if t < dark else "mid" if t < dark + 0.46 else "light"
                j0, j1 = rng.uniform(-0.016, 0.016), rng.uniform(-0.016, 0.016)
                k.solid(shingle, [(a, -s_butt - j0), (b, -s_butt - j1), (b, -max(s_head, 0.0)), (a, -max(s_head, 0.0))], 0.0, rng.uniform(0.068, 0.082), region, chamfer=0.009, grain_v=True, lean=0.055, closed=True)
                u = u1
        # The fascia along the eave.
        fascia = walls_frame(0.0, side * EAVE_Y, 0.0, side)
        k.solid(fascia, [(-GABLE_X, EAVE_H - 0.13), (GABLE_X, EAVE_H - 0.13), (GABLE_X, EAVE_H + 0.015), (-GABLE_X, EAVE_H + 0.015)], -0.06, 0.012, "mid", chamfer=0.01, closed=True)
        # The soffit, from the fascia back to the wall, facing down.
        y0, y1 = HALF_Y - 0.02, EAVE_Y - 0.03
        z0, z1 = RIDGE - y0 * TAN - 0.12, RIDGE - y1 * TAN - 0.12
        ids = [k.m.v((s_x * GABLE_X, side * yy, zz)) for s_x, yy, zz in ((1, y0, z0), (-1, y0, z0), (-1, y1, z1), (1, y1, z1))]
        tex0 = k.place("dark", 8.0, 0.4)
        uvs = [tex0(0.0, 0.0), tex0(7.8, 0.0), tex0(7.8, 0.35), tex0(0.0, 0.35)]
        if side < 0:
            ids, uvs = ids[::-1], uvs[::-1]
        k.m.face(ids, uvs, smooth=False)
        # The rafters' ends under it.
        n_r = 11
        depth = EAVE_Y - 0.05 - HALF_Y
        end = walls_frame(0.0, side * (EAVE_Y - 0.05), 0.0, side)
        for i in range(n_r):
            x = -GABLE_X + 0.2 + i * (2 * GABLE_X - 0.4) / (n_r - 1)
            if side > 0 and abs(x) < 0.95:
                continue
            k.solid(end, [(x - 0.045, EAVE_H - 0.17), (x + 0.045, EAVE_H - 0.17), (x + 0.045, EAVE_H - 0.02), (x - 0.045, EAVE_H - 0.02)], -depth, 0.0, "mid", chamfer=0.007)
    # The ridge: two boards meeting over the top.
    for side in (1.0, -1.0):
        def fr(u, s, w, side=side):
            return (-u * side, side * (dy * s + ny * w), RIDGE + dz * s + nz * w)
        k.solid(fr, [(-GABLE_X - 0.02, 0.0), (GABLE_X + 0.02, 0.0), (GABLE_X + 0.02, 0.22), (-GABLE_X - 0.02, 0.22)], 0.03, 0.1, "mid", chamfer=0.012)
    # The barge boards on the gables, thick against the sky, along each rafter line; a beam's end under each.
    for sx in (1.0, -1.0):
        for side in (1.0, -1.0):
            def fb(u, v, w, sx=sx, side=side):
                return (sx * (GABLE_X - 0.01 + w), side * u, v)
            k.solid(fb, [(EAVE_Y + 0.01, EAVE_H - 0.13), (0.0, RIDGE - 0.14), (0.0, RIDGE + 0.05), (EAVE_Y + 0.01, EAVE_H + 0.05)], -0.07, 0.045, "mid", chamfer=0.013, closed=True)
        beam = walls_frame(sx * (GABLE_X - 0.085), 0.0, sx, 0.0)
        for y in (-1.75, 0.0, 1.75):
            z = RIDGE - abs(y) * TAN - 0.09
            k.solid(beam, [(y - 0.06, z - 0.15), (y + 0.06, z - 0.15), (y + 0.06, z), (y - 0.06, z)], -(GABLE_X - 0.085 - HALF_X), 0.0, "mid", chamfer=0.008)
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
    cx, cy = -CHIMNEY_X, -CHIMNEY_Y
    half = CHIMNEY_HALF
    low = RIDGE - CHIMNEY_Y * TAN - 0.3
    cap_at = CHIMNEY_TOP - 0.2
    # Each frame: the wall, then the point of it where u = 0, its direction along u in y.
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
    slope = lambda y: RIDGE - abs(y) * TAN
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
    y = -HALF_Y - 0.05
    while y < HALF_Y + 0.05:
        y1 = min(y + k.rng.uniform(0.26, 0.4), HALF_Y + 0.05)
        k.solid(under, [(-HALF_X - 0.05, y), (HALF_X + 0.05, y), (HALF_X + 0.05, y1), (-HALF_X - 0.05, y1)], -0.02, 0.0, k.tone(), chamfer=0.008)
        y = y1
    for x in (-1.9, 1.9):
        k.solid(under, [(x - 0.09, -HALF_Y), (x + 0.09, -HALF_Y), (x + 0.09, HALF_Y), (x - 0.09, HALF_Y)], -0.01, 0.1, "dark", chamfer=0.012, grain_v=True)
    return k.m


def door(tex):
    """The leaf, 1.23 x 2.17 x 0.06 (ART-232): six boards, two battens with rivets, two strap hinges, a ring. Origin at its foot on the hinge edge, in the middle of its thickness; it runs towards Unity +x (Blender -x); the outside to Blender +y."""
    k = Kit(tex)
    W_, H_, T = 1.23, 2.17, 0.03
    f = lambda u, v, w: (-u, w, v)
    b = lambda u, v, w: (-(W_ - u), -w, v)
    for fr in (f, b):
        k.solid(fr, [(0.003, 0.003), (W_ - 0.003, 0.003), (W_ - 0.003, H_ - 0.003), (0.003, H_ - 0.003)], -0.004, 0.004, "gap", chamfer=0.0)
    n = 6
    for i in range(n):
        a, c = W_ * i / n + 0.002, W_ * (i + 1) / n - 0.002
        tone = ("mid", "light", "dark", "light", "mid", "mid")[i]
        k.solid(f, [(a, 0.0), (c, 0.0), (c, H_), (a, H_)], 0.0, T - 0.002, tone, chamfer=0.005, grain_v=True)
        k.solid(b, [(W_ - c, 0.0), (W_ - a, 0.0), (W_ - a, H_), (W_ - c, H_)], 0.0, T - 0.002, tone, chamfer=0.005, grain_v=True)

    def rivet(fr, u, v, w, r=0.012):
        ring = [k.m.v(fr(u + r * cos(tau * j / 8), v + r * sin(tau * j / 8), w)) for j in range(8)]
        tip = k.m.v(fr(u, v, w + r * 0.7))
        t_ = k.place("iron", 0.06, 0.06)
        uv = [t_(0.02 + 0.015 * cos(tau * j / 8), 0.02 + 0.015 * sin(tau * j / 8)) for j in range(8)]
        for j in range(8):
            k.m.face([ring[j], ring[(j + 1) % 8], tip], [uv[j], uv[(j + 1) % 8], t_(0.02, 0.02)], smooth=False)

    # Battens, outside and in; a brace on the inside.
    for fr, v0 in ((f, 0.2), (f, 1.87), (b, 0.2), (b, 1.87)):
        k.solid(fr, [(0.0, v0), (W_, v0), (W_, v0 + 0.1), (0.0, v0 + 0.1)], T - 0.003, T + 0.022, "light", chamfer=0.006)
        for i in range(6):
            rivet(fr, 0.07 + i * (W_ - 0.14) / 5, v0 + 0.05, T + 0.022)
    k.solid(b, [(0.12, 0.3), (0.26, 0.3), (W_ - 0.12, 1.87), (W_ - 0.26, 1.87)], T - 0.003, T + 0.016, "mid", chamfer=0.005)
    # Strap hinges with a point, their plates on the frame side; a ring in its plate at the latch.
    for v in (0.44, 1.64):
        k.solid(f, [(0.0, v - 0.03), (0.6, v - 0.03), (0.68, v), (0.6, v + 0.03), (0.0, v + 0.03)], T - 0.002, T + 0.01, "iron", chamfer=0.003)
        for i in range(4):
            rivet(f, 0.1 + i * 0.16, v, T + 0.01, 0.01)
        k.solid(f, [(-0.015, v - 0.11), (0.03, v - 0.11), (0.03, v + 0.11), (-0.015, v + 0.11)], T - 0.002, T + 0.022, "iron", chamfer=0.004)
    k.solid(f, [(W_ - 0.13, 0.94), (W_ - 0.05, 0.94), (W_ - 0.05, 1.06), (W_ - 0.13, 1.06)], T - 0.002, T + 0.008, "iron", chamfer=0.002)
    rc = np.array((-(W_ - 0.09), T + 0.03, 0.91))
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
        shoot(folder + "/h_three.png", (9.0, 11.0, 3.2), (0, 0, 2.0), 36, 1400, 900, 32)
        shoot(folder + "/h_back.png", (-9.0, -11.0, 5.0), (0, 0, 2.0), 36, 1200, 800, 24)
        shoot(folder + "/h_door.png", (1.8, 6.6, 1.6), (0, 3.1, 1.4), 40, 1000, 900, 28)
        shoot(folder + "/h_eave.png", (5.6, 5.2, 1.0), (3.4, 3.1, 3.0), 36, 1000, 800, 24)
        shoot(folder + "/h_gable.png", (10.0, -0.6, 2.2), (0, -0.3, 2.3), 45, 1000, 760, 24)
        show_backs(ob)
        shoot(folder + "/b_a.png", (9.0, 11.0, 6.0), (0, 0, 2.0), 36, 800, 520, 8)
        shoot(folder + "/b_b.png", (-9.0, -11.0, 7.0), (0, 0, 2.0), 36, 800, 520, 8)
        shoot(folder + "/b_c.png", (10.0, -9.0, -4.0), (0, 0, 1.0), 36, 800, 520, 8)
        clean()
        stage()
        ob = to_object(door(tex), "Door", material(tex, "HouseV2"))
        shoot(folder + "/d_out.png", (-0.6, 3.6, 1.1), (-0.6, 0, 1.08), 50, 640, 1000, 24)
        shoot(folder + "/d_in.png", (-0.6, -3.6, 1.1), (-0.6, 0, 1.08), 50, 640, 1000, 24)
        show_backs(ob)
        shoot(folder + "/b_d.png", (-3.0, 3.0, 1.6), (-0.6, 0, 1.08), 50, 500, 600, 8)
        shoot(folder + "/b_e.png", (1.8, -3.0, 0.6), (-0.6, 0, 1.08), 50, 500, 600, 8)
    if "--export" in argv:
        folder = argv[argv.index("--export") + 1]
        os.makedirs(folder, exist_ok=True)
        to_export("SM_HouseV2", house, tex, folder)
        to_export("SM_HouseDoorV2", door, tex, folder)
