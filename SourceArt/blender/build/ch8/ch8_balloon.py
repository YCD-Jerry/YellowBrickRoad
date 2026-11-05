"""Chapter 8's balloon (book XVII; concept ART-295): Oz has the green silk cut into strips and sewn, the bag coated with glue to make it
airtight, "more than twenty feet long"; a big clothes-basket tied to the bottom with many ropes; filled over a fire of hot air.

Four objects in SM_Balloon.fbx, as Ch8Builder's graybox has them (origin of the asset on the ground at Ch8Layout.BalloonAt):
  Bag      the silk, its knotted net, the gold ring at its mouth and the crown on its top, and the lines down to the basket. Origin
           6.2 m up, where the graybox's Bag is. Its own shape is full; three blend shapes take it down: Deflated (laid out on the
           ground beside the basket), Lying (filling, a fat roll on the ground) and Rising (lifting, slack). BalloonFill.cs goes
           through them from one number; the director keeps Bag where it is.
  Basket   the wicker clothes-basket, 1.4 x 1.1, 0.9 deep, rounded at its corners, a green band with emeralds round it and a gold
           ring at each corner for the lines; origin on the ground at its middle. Oz stands in it.
  Brazier  four iron rods up from the basket's corners to a gold dish of coals over it, under the mouth (ART-295). Origin on the
           ground at the basket's middle, so it goes where the basket goes; hide it for the book's fire on the ground.
  Flame    the fire in the dish, glowing; origin at its foot in the dish, to flicker it by its scale or swap for an effect.

24 strips, light, dark and emerald green in turn, a damask woven in them (T_K8_Damask, --maps). Kit z is up; kit (x, y, z) is
Unity (-x, z, -y); it lies out to kit +x.
Run: blender -b --factory-startup --python ch8_balloon.py -- [--out <folder>] [--sheet <folder>] [--maps <folder>]
"""
import math
import os
import random
import sys
from math import copysign, cos, pi, radians, sin, tau

import bmesh
import bpy
import numpy as np
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ch7_shapes  # the kit's paths
import ec_blend as B
import ec_kit

BAG_Y = 6.2                 # the Bag's origin over the ground, as Ch8Builder has it
GORES = 24
SILK = ["M_Silk_Light", "M_Silk_Dark", "M_Silk_Emerald"]
ROPE, GOLD, WICKER, BAND, GEM, IRON, COAL, FLAME = "M_Rope", "M_BalloonGold", "M_Wicker", "M_BasketBand", "M_Emerald", "M_BrazierIron", "M_Coal", "M_Flame"
# Linear; Ch8PropArt.cs has the same. The silk's are ART-295's: a yellow-green, a forest green and an emerald.
COLOURS = {"M_Silk_Light": (0.3, 0.5, 0.07), "M_Silk_Dark": (0.016, 0.1, 0.024), "M_Silk_Emerald": (0.012, 0.24, 0.07),
           ROPE: (0.56, 0.36, 0.12), GOLD: (0.75, 0.45, 0.1), WICKER: (0.5, 0.29, 0.09), BAND: (0.014, 0.12, 0.035),
           GEM: (0.02, 0.5, 0.16), IRON: (0.05, 0.048, 0.045), COAL: (0.03, 0.025, 0.02), FLAME: (1.0, 0.5, 0.12)}
for _slot in SILK + [ROPE, GOLD, WICKER, BAND, GEM, IRON, COAL, FLAME]:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
DAMASK_METRES = 1.3
# The full shape, in the Bag's space: a round bag on a short neck down to its mouth (ART-295).
CENTRE, RADIUS = 0.45, 3.25
CROWN = CENTRE + RADIUS
MOUTH, MOUTH_R = CENTRE - RADIUS - 0.45, 0.55
NECK = radians(40.0)        # where the round of the bag hands over to its neck, from the bottom
COLS_PER_GORE, ROWS = 12, 96
GROUND = -BAG_Y
# The basket, and the brazier over it.
BASKET_RX, BASKET_RY, BASKET_H = 0.7, 0.55, 0.9
SQ = 5.0                    # the basket's plan: a superellipse, 2 an oval, higher squarer
RIM = BASKET_H + 0.03
DISH_Z, DISH_R = 1.82, 0.24


# ---------------------------------------------------------------- the three shapes

def full_profile(s):
    """Radius and height of the full bag at s, 0 at the mouth to 1 at the crown, by arc length."""
    return _profile_table(s)


def _build_profile():
    pts = []
    # The neck: from the mouth, flaring out into the round, tangent to it where they meet.
    p0, p1 = np.array((MOUTH_R, MOUTH)), np.array((RADIUS * sin(NECK), CENTRE - RADIUS * cos(NECK)))
    t0, t1 = np.array((0.25, 1.0)) * 0.9, np.array((cos(NECK), sin(NECK))) * 1.6
    for i in range(200):
        t = i / 200
        h00, h10, h01, h11 = 2 * t ** 3 - 3 * t ** 2 + 1, t ** 3 - 2 * t ** 2 + t, -2 * t ** 3 + 3 * t ** 2, t ** 3 - t ** 2
        pts.append(h00 * p0 + h10 * t0 + h01 * p1 + h11 * t1)
    for i in range(500):
        f = NECK + (pi - NECK) * i / 499
        pts.append(np.array((RADIUS * sin(f), CENTRE - RADIUS * cos(f))))
    pts = np.array(pts)
    pts[-1, 0] = 1e-3
    seg = np.hypot(*np.diff(pts, axis=0).T)
    arc = np.concatenate(([0.0], np.cumsum(seg)))
    return pts, arc


_PTS, _ARC = _build_profile()
ARC_LEN = float(_ARC[-1])
S_NECK = float(_ARC[199] / ARC_LEN)


def _profile_table(s):
    a = s * ARC_LEN
    r = float(np.interp(a, _ARC, _PTS[:, 0]))
    z = float(np.interp(a, _ARC, _PTS[:, 1]))
    return r, z


def scallop(th):
    """0 on a seam, 1 in the middle of a strip."""
    f = (th / tau * GORES) % 1.0
    return sin(f * pi)


def full(th, s):
    r, z = full_profile(s)
    # Each strip bellies out a little between its seams, and the glued silk is never quite smooth.
    belly = 1.0 + 0.016 * scallop(th) * sin(pi * min(1.0, s * 1.15))
    rough = 1.0 + 0.004 * noise.noise(Vector((cos(th) * 3.0, sin(th) * 3.0, s * 9.0)))
    r *= belly * rough
    return Vector((r * cos(th), r * sin(th), z))


def half(th, s):
    """Lifting off the fire: the mouth up over the brazier's flame, the bag half its height, slack and creased, leaning away from where
    it lay, its top not yet filled."""
    r, z = full_profile(s)
    mouth = GROUND + 2.6
    zz = mouth + (z - MOUTH) * 0.52
    body = sin(pi * min(1.0, s * 1.1))
    sag = 1.0 - 0.26 * (0.5 + 0.5 * cos(3.0 * th + 1.7 + 2.2 * s)) * body - 0.1 * (0.5 + 0.5 * cos(7.0 * th - 3.0 * s)) * body
    folds = 1.0 + 0.07 * noise.noise(Vector((cos(th) * 2.6, sin(th) * 2.6, s * 7.0 + 4.0)))
    rr = r * 0.84 * sag * folds
    lean = (zz - mouth) * 0.42
    # The crown hasn't filled: it lies in over the top, more on the side it leans to.
    dent = 1.1 * max(0.0, (s - 0.78) / 0.22) ** 1.4
    return Vector((rr * cos(th) + lean, rr * sin(th), zz - dent * (0.55 + 0.45 * cos(th))))


def deflated(th, s):
    """Laid out on the ground as they spread it before the fire, from beside the basket out to kit +x: a long heap of folded silk with
    air caught in it here and there, the mouth held open on its ring and facing the basket and the fire."""
    r, _ = full_profile(s)
    along = 1.05 + s * ARC_LEN * 0.74
    width = max(1e-3, min(pi * r / 2.0, 1.15 + 1.05 * sin(pi * min(1.0, s * 1.3)) ** 0.7))
    side, top = cos(th), sin(th)
    # The cloth there is more than the width, so it lies in long folds across, and the air under it makes low mounds.
    spare = max(0.0, pi * r / 2.0 / width - 1.0)
    pleat = (0.04 + 0.05 * min(1.0, spare)) * abs(sin(th * 5.0 + s * 3.0))
    pocket = 0.34 * max(0.0, noise.noise(Vector((s * 4.0, side * 1.4, 7.0))) + 0.25) * (1.0 - side * side) ** 0.5 * min(1.0, s * 6.0)
    lift = 0.015 + (0.06 + pleat + pocket) * (0.5 + 0.5 * top)
    wobble = 0.16 * noise.noise(Vector((s * 4.0, 1.3, 0.0)))
    laid = Vector((along, width * side * 0.98 + wobble, GROUND + lift + 0.02 * noise.noise(Vector((s * 11.0, th * 2.0, 3.0)))))
    # The mouth stands on its ring, open, its last strip of silk pulled up to it.
    if s < 0.1:
        ring = Vector((1.05, MOUTH_R * cos(th), GROUND + MOUTH_R * (1.0 + sin(th)) + 0.04))
        t = (1.0 - s / 0.1) ** 1.5
        return laid.lerp(ring, t)
    return laid


def lying(th, s):
    """Filling, still on the ground: as when the cold air goes in first, a fat sausage of silk lying out from the basket, its mouth up on the ring."""
    r, _ = full_profile(s)
    along = 1.05 + s * ARC_LEN * 0.7
    rl = min(r * 0.5, 1.15) * (1.0 - 0.1 * (0.5 + 0.5 * cos(4.0 * th + 5.0 * s))) * (1.0 + 0.06 * noise.noise(Vector((cos(th) * 2.0, sin(th) * 2.0, s * 6.0))))
    # Round, but it sits on the ground: the bottom is flattened where it rests.
    y, z = rl * cos(th), rl * sin(th)
    z = max(z, -rl * 0.72)
    sway = 0.25 * noise.noise(Vector((s * 3.0, 4.0, 0.0)))
    laid = Vector((along, y + sway, GROUND + rl * 0.72 + z + 0.01))
    if s < 0.1:
        ring = Vector((1.05, MOUTH_R * cos(th), GROUND + MOUTH_R * (1.0 + sin(th)) + 0.04))
        return laid.lerp(ring, (1.0 - s / 0.1) ** 1.5)
    return laid


STATES = {"Full": full, "Rising": half, "Lying": lying, "Deflated": deflated}
# The fill goes Deflated, Lying, Rising, Full, a third of the way each (Scripts/Gameplay/BalloonFill.cs).
KEYS = ["Deflated", "Lying", "Rising"]


def normal_of(fn, th, s, out=1.0):
    e = 1e-3
    p = fn(th, s)
    du = fn(th + e, s) - fn(th - e, s)
    dv = fn(th, min(1.0, s + e)) - fn(th, max(0.0, s - e))
    n = du.cross(dv)
    if n.length < 1e-9:
        n = Vector((p.x, p.y, 0.0))
    n.normalize()
    return n * out


# ---------------------------------------------------------------- the bag as one mesh with shape keys

class Shaped:
    """Vertices given as functions of the state, so that every piece (silk, net, ring, lines) gets all three shapes at once."""

    def __init__(self):
        self.points = {name: [] for name in STATES}
        self.faces, self.mats, self.uvs = [], [], []
        self.slots = []

    def slot(self, name):
        if name not in self.slots:
            self.slots.append(name)
        return self.slots.index(name)

    def v(self, f):
        for name, fn in STATES.items():
            self.points[name].append(f(fn))
        return len(self.points["Full"]) - 1

    def face(self, idx, mat, uv=None):
        self.faces.append(idx)
        self.mats.append(self.slot(mat))
        self.uvs.append(uv or [(0.0, 0.0)] * len(idx))

    def build(self, name):
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(p) for p in self.points["Full"]], [], self.faces)
        layer = me.uv_layers.new(name="UVMap")
        for poly, uv in zip(me.polygons, self.uvs):
            poly.material_index = self.mats[poly.index]
            poly.use_smooth = True
            for li, c in zip(poly.loop_indices, uv):
                layer.data[li].uv = c
        for s in self.slots:
            me.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        ob.shape_key_add(name="Basis", from_mix=False)
        for state in KEYS:
            key = ob.shape_key_add(name=state, from_mix=False)
            for i, p in enumerate(self.points[state]):
                key.data[i].co = p
        return ob


def silk(sh):
    """The strips, outside and in (from below you look up into it through the mouth). UVs in metres: across the strip, up its length."""
    cols = GORES * COLS_PER_GORE
    width = tau * RADIUS / GORES
    for side, off in ((1, 0.0), (-1, -0.012)):
        grid = []
        for j in range(ROWS + 1):
            s = (j / ROWS) ** 0.9
            row = []
            for i in range(cols):
                th = tau * i / cols
                row.append(sh.v(lambda fn, th=th, s=s, off=off: fn(th, s) + normal_of(fn, th, s, off) if off else fn(th, s)))
            grid.append((s, row))
        for j in range(ROWS):
            s0, a = grid[j]
            s1, b = grid[j + 1]
            for i in range(cols):
                i1 = (i + 1) % cols
                gore = i // COLS_PER_GORE
                u0 = (i % COLS_PER_GORE) / COLS_PER_GORE * width
                u1 = ((i % COLS_PER_GORE) + 1) / COLS_PER_GORE * width
                quad = [a[i], a[i1], b[i1], b[i]]
                uv = [(u0, s0 * ARC_LEN), (u1, s0 * ARC_LEN), (u1, s1 * ARC_LEN), (u0, s1 * ARC_LEN)]
                if side < 0:
                    quad, uv = quad[::-1], uv[::-1]
                sh.face(quad, SILK[gore % 3], uv)


def rope_along(sh, path, radius, sides=6, mat=ROPE, closed=False):
    """A rope through points given as functions of the state, its section round each point's own frame in every state."""
    rings = []
    n = len(path)
    for k, f in enumerate(path):
        if closed:
            prev_f, next_f = path[(k - 1) % n], path[(k + 1) % n]
        else:
            prev_f, next_f = path[max(0, k - 1)], path[min(n - 1, k + 1)]
        ring = []
        for q in range(sides):
            a = tau * q / sides

            def at(fn, f=f, prev_f=prev_f, next_f=next_f, a=a):
                p = f(fn)
                t = next_f(fn) - prev_f(fn)
                if t.length < 1e-9:
                    t = Vector((0.0, 0.0, 1.0))
                t.normalize()
                side = t.cross(Vector((0.0, 0.0, 1.0)))
                if side.length < 1e-4:
                    side = t.cross(Vector((1.0, 0.0, 0.0)))
                side.normalize()
                up = side.cross(t)
                return p + (side * cos(a) + up * sin(a)) * radius
            ring.append(sh.v(at))
        rings.append(ring)
    for k in range(n if closed else n - 1):
        k1 = (k + 1) % n
        for q in range(sides):
            q1 = (q + 1) % sides
            # The ring runs clockwise round the rope's way, so q1 before q faces out.
            sh.face([rings[k][q1], rings[k][q], rings[k1][q], rings[k1][q1]], mat, [((q + 1) / sides, k * 0.1), (q / sides, k * 0.1), (q / sides, (k + 1) * 0.1), ((q + 1) / sides, (k + 1) * 0.1)])


def blob(sh, centre, frame, radii, mat, around=6, rings=3):
    """A small squashed ball (a knot) whose centre and frame (t, b, n) are functions of the state."""
    rt, rb, rn = radii

    def pt(fn, u, v):
        c = centre(fn)
        t, b, n = frame(fn)
        return c + t * (rt * cos(v) * cos(u)) + b * (rb * cos(v) * sin(u)) + n * (rn * sin(v))
    top = sh.v(lambda fn: pt(fn, 0.0, pi / 2))
    bottom = sh.v(lambda fn: pt(fn, 0.0, -pi / 2))
    grid = []
    for j in range(rings):
        v = -pi / 2 + pi * (j + 1) / (rings + 1)
        grid.append([sh.v(lambda fn, u=tau * i / around, v=v: pt(fn, u, v)) for i in range(around)])
    for i in range(around):
        i1 = (i + 1) % around
        u0, u1 = i / around * 0.2, (i + 1) / around * 0.2
        sh.face([bottom, grid[0][i1], grid[0][i]], mat, [((u0 + u1) / 2, 0.0), (u1, 0.05), (u0, 0.05)])
        for j in range(rings - 1):
            v0, v1 = (j + 1) * 0.05, (j + 2) * 0.05
            sh.face([grid[j][i], grid[j][i1], grid[j + 1][i1], grid[j + 1][i]], mat, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
        sh.face([grid[-1][i], grid[-1][i1], top], mat, [(u0, rings * 0.05), (u1, rings * 0.05), ((u0 + u1) / 2, (rings + 1) * 0.05)])


NET_N = 16                  # ropes each way round
NET_LIFT = 0.018
S_CROWN_RING = 0.955        # where the net's ropes end in a ring round the crown


def _turn_table():
    """How far round a net rope has turned at s, from the neck up, so that it runs at 45 degrees across the silk: d(turn) = d(arc) / r."""
    ss = np.linspace(S_NECK, S_CROWN_RING, 1200)
    r = np.array([max(0.3, full_profile(s)[0]) for s in ss])
    da = np.diff(ss) * ARC_LEN
    turn = np.concatenate(([0.0], np.cumsum(da / ((r[1:] + r[:-1]) / 2))))
    return ss, turn


_SS, _TURN = _turn_table()


def turn_at(s):
    return float(np.interp(s, _SS, _TURN))


def s_at_turn(t):
    return float(np.interp(t, _TURN, _SS))


def surface_frame(th, s):
    """The silk's frame at (th, s) in any state: round it, up it, out of it."""
    def frame(fn):
        n = normal_of(fn, th, s)
        t = fn(th + 1e-3, s) - fn(th - 1e-3, s)
        if t.length < 1e-9:
            t = Vector((-sin(th), cos(th), 0.0))
        t.normalize()
        b = n.cross(t)
        return t, b, n
    return frame


def net(sh):
    """The net over the bag (ART-295): ropes crossing on the slant both ways in diamonds, knotted where they cross, from a ring round
    the crown down to the neck, where each pair meets and runs on down the neck to the gold ring at the mouth."""
    top_turn = turn_at(S_CROWN_RING)
    for i in range(NET_N):
        base = tau * i / NET_N
        for way in (1, -1):
            samples = [S_NECK + (S_CROWN_RING - S_NECK) * k / 90 for k in range(91)]
            path = [lambda fn, s=s, base=base, way=way: fn(base + way * turn_at(s), s) + normal_of(fn, base + way * turn_at(s), s, NET_LIFT) for s in samples]
            rope_along(sh, path, 0.016)
        # Down the neck from where the pair meets.
        samples = [0.012 + (S_NECK - 0.012) * k / 14 for k in range(15)]
        path = [lambda fn, s=s, base=base: fn(base, s) + normal_of(fn, base, s, NET_LIFT) for s in samples]
        rope_along(sh, path, 0.018)
    # The knots: at every crossing, rows where the turn is a whole number of half-steps.
    step = pi / NET_N
    m = 0
    while m * step <= top_turn - step * 0.3:
        s = s_at_turn(m * step)
        for i in range(NET_N):
            th = tau * i / NET_N + m * step
            blob(sh, lambda fn, th=th, s=s: fn(th, s) + normal_of(fn, th, s, NET_LIFT + 0.012), surface_frame(th, s), (0.066, 0.066, 0.04), ROPE)
        m += 1
    # The ring round the crown that the ropes end in.
    path = [lambda fn, th=th: fn(th, S_CROWN_RING) + normal_of(fn, th, S_CROWN_RING, NET_LIFT + 0.004) for th in [tau * i / 64 for i in range(64)]]
    rope_along(sh, path, 0.024, 6, ROPE, closed=True)
    # The mouth: a ring of gilded iron the silk is lashed to.
    path = [lambda fn, th=th: fn(th, 0.0) + normal_of(fn, th, 0.0, 0.03) - Vector((0.0, 0.0, 0.02)) for th in [tau * i / 72 for i in range(72)]]
    rope_along(sh, path, 0.04, 8, GOLD, closed=True)


def crown(sh):
    """The gold boss on the crown and its emerald point (ART-295), standing out of the silk's top in every state."""
    def axis(fn):
        top = fn(0.0, 1.0)
        rim = sum((fn(tau * k / 8, 0.95) for k in range(8)), Vector()) / 8
        up = top - rim
        if up.length < 1e-6:
            up = Vector((0.0, 0.0, 1.0))
        up.normalize()
        side = up.cross(Vector((1.0, 0.0, 0.0)))
        if side.length < 1e-3:
            side = up.cross(Vector((0.0, 1.0, 0.0)))
        side.normalize()
        return top, up, side, up.cross(side)
    for prof, mat, n in (([(0.0, -0.04), (0.44, -0.04), (0.45, 0.02), (0.36, 0.08), (0.2, 0.14), (0.12, 0.2), (0.13, 0.27), (0.08, 0.3), (0.0, 0.31)], GOLD, 24),
                         ([(0.0, 0.29), (0.075, 0.33), (0.05, 0.55), (0.0, 0.7)], GEM, 8)):
        rings = []
        for r, h in prof:
            if r < 1e-5:
                rings.append([sh.v(lambda fn, h=h: axis(fn)[0] + axis(fn)[1] * h)])
            else:
                rings.append([sh.v(lambda fn, r=r, h=h, a=tau * k / n: (lambda o, up, x, y: o + up * h + (x * cos(a) + y * sin(a)) * r)(*axis(fn))) for k in range(n)])
        for j, (ra, rb) in enumerate(zip(rings, rings[1:])):
            v0, v1 = j * 0.05, (j + 1) * 0.05
            for k in range(n):
                k1 = (k + 1) % n
                u0, u1 = k / n, (k + 1) / n
                if len(ra) == 1:
                    sh.face([ra[0], rb[k1], rb[k]], mat, [((u0 + u1) / 2, v0), (u1, v1), (u0, v1)])
                elif len(rb) == 1:
                    sh.face([ra[k], ra[k1], rb[0]], mat, [(u0, v0), (u1, v0), ((u0 + u1) / 2, v1)])
                else:
                    sh.face([ra[k], ra[k1], rb[k1], rb[k]], mat, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])


def corner_ring(k):
    """Where the lines tie on at the basket's corner k (0..3), in the asset's space."""
    a = corner_angle(k)
    x, y = plan(a, BASKET_RX, BASKET_RY)
    n = plan_normal(a, BASKET_RX, BASKET_RY)
    return Vector((x, y, RIM + 0.034)) + n * 0.03


def lines(sh):
    """From the mouth's ring down to the gold rings on the basket's corners, two to each."""
    for k in range(8):
        th = tau * (k + 0.5) / 8
        end = corner_ring(int(th / tau * 4) % 4) + Vector((0.0, 0.0, -BAG_Y))

        def start(fn, th=th):
            return fn(th, 0.0) + normal_of(fn, th, 0.0, 0.03) - Vector((0.0, 0.0, 0.06))
        path = []
        for i in range(17):
            t = i / 16

            def p(fn, t=t, start=start, end=end):
                a = start(fn)
                q = a + (end - a) * t
                # Slack in them while the bag is down: a sag toward the ground.
                slack = max(0.0, 1.6 - (a - end).length) * 0.25
                return q - Vector((0.0, 0.0, slack * sin(pi * t)))
            path.append(p)
        rope_along(sh, path, 0.013, 6)


# ---------------------------------------------------------------- the basket, the brazier and the flame

def plan(a, rx, ry):
    c, s = cos(a), sin(a)
    return rx * copysign(abs(c) ** (2.0 / SQ), c), ry * copysign(abs(s) ** (2.0 / SQ), s)


def plan_normal(a, rx, ry):
    x, y = plan(a, rx, ry)
    nx = SQ / rx * abs(x / rx) ** (SQ - 1) * copysign(1.0, x)
    ny = SQ / ry * abs(y / ry) ** (SQ - 1) * copysign(1.0, y)
    return Vector((nx, ny, 0.0)).normalized()


def _arc_table():
    """The plan's angle at each fraction of its way round, so that stakes and weavers fall evenly round the corners."""
    aa = np.linspace(0.0, tau, 4001)
    pts = np.array([plan(a, BASKET_RX, BASKET_RY) for a in aa])
    d = np.concatenate(([0.0], np.cumsum(np.hypot(*np.diff(pts, axis=0).T))))
    return aa, d / d[-1]


_AA, _FRAC = _arc_table()


def angle_at(t):
    return float(np.interp(t % 1.0, _FRAC, _AA))


def corner_angle(k):
    """The plan's corner k (0..3) counter-clockwise from +x +y: the middle of its rounding."""
    return pi / 4 + k * pi / 2


def basket():
    """A big wicker clothes-basket (book XVII), as ART-295 draws it: rounded square in plan, a little wider at the top, stakes and weavers
    in and out of them, a rolled rim; a band of green cloth round it with gold edges and emeralds, gold brackets and rings at its
    corners for the lines. Origin on the ground at its middle."""
    bm = bmesh.new()
    uvs = bm.loops.layers.uv.new("UVMap")
    slots = [WICKER, BAND, GOLD, GEM]
    stakes = 72
    flare = 0.9

    def at(t, z, out=0.0):
        a = angle_at(t)
        f = flare + (1.0 - flare) * z / BASKET_H
        x, y = plan(a, BASKET_RX * f, BASKET_RY * f)
        n = plan_normal(a, BASKET_RX, BASKET_RY)
        return Vector((x, y, z)) + n * out, n

    def along(t, z):
        p0, _ = at(t - 1e-4, z)
        p1, _ = at(t + 1e-4, z)
        return (p1 - p0).normalized()

    def face(vs, mat, uv=None):
        f = bm.faces.new(vs)
        f.material_index = slots.index(mat)
        f.smooth = True
        if uv is None:
            f.normal_update()
            nn = [abs(c) for c in f.normal]
            axes = [(1, 2), (0, 2), (0, 1)][nn.index(max(nn))]
            uv = [(l.vert.co[axes[0]], l.vert.co[axes[1]]) for l in f.loops]
        for l, c in zip(f.loops, uv):
            l[uvs].uv = c
        return f

    def tube(points, frames, half_w, half_h, sides=6, closed=False, mat=WICKER):
        rings = []
        for p, (n, t) in zip(points, frames):
            up = t.cross(n).normalized()
            ring = [bm.verts.new(p + n * (half_w * cos(tau * q / sides)) + up * (half_h * sin(tau * q / sides))) for q in range(sides)]
            rings.append(ring)
        m = len(rings)
        for k in range(m if closed else m - 1):
            a, b = rings[k], rings[(k + 1) % m]
            for q in range(sides):
                q1 = (q + 1) % sides
                face((a[q], a[q1], b[q1], b[q]), mat, ((q / sides, k * 0.05), ((q + 1) / sides, k * 0.05), ((q + 1) / sides, (k + 1) * 0.05), (q / sides, (k + 1) * 0.05)))
        if not closed:
            for ring, rev in ((rings[0], True), (rings[-1], False)):
                face(ring[::-1] if rev else ring, mat)
        return rings

    # The weavers: each row a closed round going in and out of the stakes, every other row the other way.
    rows = int((BASKET_H - 0.06) / 0.019)
    rng = random.Random(4)
    for r in range(rows):
        z = 0.05 + r * 0.019
        pts, frames = [], []
        samples = stakes * 4
        for i in range(samples):
            t = i / samples
            weave = 0.0085 * cos(pi * i / 2 + (pi if r % 2 else 0.0))
            p, n = at(t, z, weave)
            pts.append(p + Vector((0.0, 0.0, 0.0015 * rng.uniform(-1, 1))))
            frames.append((n, along(t, z)))
        tube(pts, frames, 0.0045, 0.0094, 6, True)
    # The stakes, upright between them.
    for k in range(stakes):
        t = k / stakes
        pts, frames = [], []
        for i in range(12):
            z = 0.02 + (BASKET_H - 0.02) * i / 11
            p, n = at(t, z, 0.0)
            pts.append(p)
            frames.append((n, Vector((0.0, 0.0, 1.0))))
        tube(pts, frames, 0.0065, 0.0065, 5)
    # The rim: a thick rolled border of rods, wrapped round and round.
    pts, frames = [], []
    for i in range(stakes * 3):
        t = i / (stakes * 3)
        p, n = at(t, BASKET_H, 0.0)
        pts.append(p)
        frames.append((n, along(t, BASKET_H)))
    tube(pts, frames, 0.03, 0.026, 10, True)
    for w in range(stakes * 2):
        t0 = w / (stakes * 2)
        pts, frames = [], []
        for i in range(10):
            spin = tau * i / 9
            t = t0 + 0.004 * i / 9
            p, n = at(t, BASKET_H, 0.0)
            tt = along(t, BASKET_H)
            up = tt.cross(n)
            pts.append(p + n * 0.034 * cos(spin) + up * 0.03 * sin(spin))
            frames.append((n, (up * cos(spin) - n * sin(spin)).normalized()))
        tube(pts, frames, 0.004, 0.004, 4)
    # The band: green cloth over the weave from 0.56 to 0.78, its edges turned in, gold strips along them.
    z0, z1, off, seg = 0.56, 0.78, 0.021, 288
    outer = [[bm.verts.new(at(i / seg, z, off)[0]) for i in range(seg)] for z in (z0, z1)]
    inner = [[bm.verts.new(at(i / seg, z, off - 0.007)[0]) for i in range(seg)] for z in (z0, z1)]
    perim = 2.0 * (BASKET_RX + BASKET_RY) * 1.9
    for i in range(seg):
        i1 = (i + 1) % seg
        u0, u1 = i / seg * perim, (i + 1) / seg * perim
        face((outer[0][i], outer[0][i1], outer[1][i1], outer[1][i]), BAND, ((u0, z0), (u1, z0), (u1, z1), (u0, z1)))
        face((outer[1][i], outer[1][i1], inner[1][i1], inner[1][i]), BAND)
        face((inner[0][i], inner[0][i1], outer[0][i1], outer[0][i]), BAND)
    for z in (z0, z1):
        pts, frames = [], []
        for i in range(seg):
            t = i / seg
            p, n = at(t, z, off + 0.002)
            pts.append(p)
            frames.append((n, along(t, z)))
        tube(pts, frames, 0.007, 0.012, 6, True, GOLD)
    # Emeralds on the band, between the corners, each in a gold setting.
    for k in range(4):
        for j in range(3):
            t = (k + (j + 0.5) / 3) / 4 + 0.0
            p, n = at(t, (z0 + z1) / 2, off)
            tt = along(t, (z0 + z1) / 2)
            up = Vector((0.0, 0.0, 1.0))
            for scale, mat, lift in ((1.25, GOLD, 0.008), (1.0, GEM, 0.022)):
                w, h = 0.032 * scale, 0.05 * scale
                corners = [p + tt * w, p + up * h, p - tt * w, p - up * h]
                apex = bm.verts.new(p + n * lift)
                base = [bm.verts.new(c + n * 0.001) for c in corners]
                for q in range(4):
                    face((base[q], base[(q + 1) % 4], apex), mat)
    # The corners: a gold bracket up the side and over the rim, a ring on top for the lines.
    from ch7_shapes import torus
    for k in range(4):
        a = corner_angle(k)
        t = float(np.interp(a % tau, _AA, _FRAC))
        p, n = at(t, 0.6, 0.03)
        tt = along(t, 0.6)
        strap = []
        for z in (0.56, 0.7, BASKET_H - 0.02):
            q, _ = at(t, z, 0.03)
            strap.append(q)
        strap.append(at(t, RIM, 0.0)[0])
        strap.append(at(t, BASKET_H, -0.05)[0])
        tube(strap, [(n, Vector((0.0, 0.0, 1.0)))] * 3 + [(Vector((0.0, 0.0, 1.0)), -n)] * 2, 0.004, 0.035, 4, False, GOLD)
        c = corner_ring(k)
        mb = ch7_shapes.MB("ring")
        torus(mb, tuple(c), tuple(tt), 0.045, 0.045, 0.009, GOLD, seg=14, sides=6)
        vs = [bm.verts.new(v) for v in mb.vx]
        for f in mb.faces:
            face([vs[i] for i in f], GOLD)
    # The bottom: boards inside, the ground under it.
    fl = 0.035
    ring = [bm.verts.new(at(i / 96, fl, -0.006)[0]) for i in range(96)]
    centre = bm.verts.new((0.0, 0.0, fl))
    for i in range(96):
        face((ring[i], ring[(i + 1) % 96], centre), WICKER, [(v.co.x, v.co.y) for v in (ring[i], ring[(i + 1) % 96], centre)])
    under = [bm.verts.new(at(i / 96, 0.003, -0.004)[0]) for i in range(96)]
    centre_u = bm.verts.new((0.0, 0.0, 0.003))
    for i in range(96):
        face((under[(i + 1) % 96], under[i], centre_u), WICKER, [(v.co.x, v.co.y) for v in (under[(i + 1) % 96], under[i], centre_u)])
    return _finish(bm, "Basket", slots)


def _finish(bm, name, slots):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for s in slots:
        me.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    print(name, "tris", sum(len(p.vertices) - 2 for p in me.polygons))
    return ob


def brazier():
    """Four iron rods from the basket's corners up to a gold dish of coals over its middle, under the bag's mouth (ART-295)."""
    mb = ch7_shapes.MB("Brazier")
    for k in range(4):
        c = corner_ring(k)
        foot = Vector((c.x * 0.93, c.y * 0.93, RIM + 0.02))
        top = Vector((c.x, c.y, 0.0)).normalized() * (DISH_R + 0.02) + Vector((0.0, 0.0, DISH_Z + 0.02))
        mid = foot.lerp(top, 0.5) + Vector((0.0, 0.0, 0.12))
        ch7_shapes.tube(mb, [tuple(foot), tuple(foot.lerp(mid, 0.5)), tuple(mid), tuple(mid.lerp(top, 0.5)), tuple(top)], ch7_shapes.circle(0.011, 6), IRON)
    # A hoop round the rods' heads and the dish in it.
    path = [(cos(tau * i / 32) * (DISH_R + 0.012), sin(tau * i / 32) * (DISH_R + 0.012), DISH_Z + 0.02) for i in range(32)]
    ch7_shapes.tube(mb, path, ch7_shapes.circle(0.014, 6), GOLD, closed=True)
    mb.push(ch7_shapes.frame((0.0, 0.0, DISH_Z - 0.1), (0.0, 0.0, 1.0)))
    ec_kit.lathe(mb, ec_kit.P(GOLD).to(0.0, 0.0).to(0.06, 0.0).to(0.05, 0.03).to(0.14, 0.06).to(DISH_R, 0.12).to(DISH_R + 0.02, 0.15).to(DISH_R - 0.01, 0.15).to(DISH_R - 0.03, 0.12).to(0.12, 0.08).to(0.0, 0.075), 24)
    mb.pop()
    rng = random.Random(6)
    for k in range(14):
        a, r = rng.uniform(0, tau), rng.uniform(0.0, DISH_R - 0.07)
        mb.push(ch7_shapes.frame((r * cos(a), r * sin(a), DISH_Z - 0.03), (0.0, 0.0, 1.0)))
        rr = rng.uniform(0.035, 0.06)
        ec_kit.lathe(mb, ec_kit.P(COAL).to(rr, 0.0).to(rr * rng.uniform(0.6, 0.9), rr * rng.uniform(0.35, 0.65)).to(0.0, rr * rng.uniform(0.6, 0.9)), 6, th0=rng.uniform(0.0, 1.0))
        mb.pop()
    return _from_mb(mb, "Brazier")


def flame():
    """The fire in the dish: three tongues twisted together, its foot at the origin (it is placed in the dish)."""
    bm = bmesh.new()
    rings = []
    n, h = 18, 0.42
    for j in range(12):
        v = j / 12
        ring = []
        for i in range(n):
            a = tau * i / n
            # Wide at the foot, three tongues that thin and twist up to a point.
            r = 0.19 * (1.0 - v) ** 0.75 * (0.75 + 0.25 * cos(3.0 * (a + 1.4 * v))) * (1.0 + 0.6 * v * (1.0 - v))
            ring.append(bm.verts.new((r * cos(a + 0.9 * v), r * sin(a + 0.9 * v), h * v + 0.05 * v * cos(3.0 * a + 2.0 * v))))
        rings.append(ring)
    tip = bm.verts.new((0.0, 0.0, h))
    for ra, rb in zip(rings, rings[1:]):
        for i in range(n):
            bm.faces.new((ra[i], ra[(i + 1) % n], rb[(i + 1) % n], rb[i]))
    for i in range(n):
        bm.faces.new((rings[-1][i], rings[-1][(i + 1) % n], tip))
    bm.faces.new(rings[0][::-1])
    uvs = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            l[uvs].uv = (l.vert.co.x, l.vert.co.y) if len(f.verts) > 4 else (math.atan2(l.vert.co.y, l.vert.co.x) / tau * 0.6, l.vert.co.z)
    return _finish(bm, "Flame", [FLAME])


def _from_mb(mb, name):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in mb.vx], [], [list(f) for f in mb.faces])
    used = sorted(set(mb.mats))
    for old in used:
        nm = ec_kit.MATERIALS[old]
        me.materials.append(bpy.data.materials.get(nm) or bpy.data.materials.new(nm))
    remap = {old: i for i, old in enumerate(used)}
    for poly, m, sm in zip(me.polygons, mb.mats, mb.smooth):
        poly.material_index = remap[m]
        poly.use_smooth = sm
    me.uv_layers.new(name="UVMap")
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    print(name, "tris", sum(len(p.vertices) - 2 for p in me.polygons))
    return ob


def build():
    B.clean_scene()
    sh = Shaped()
    silk(sh)
    net(sh)
    crown(sh)
    lines(sh)
    bag = sh.build("Bag")
    bag.location = (0.0, 0.0, BAG_Y)
    print("Bag verts", len(bag.data.vertices), "tris", sum(len(p.vertices) - 2 for p in bag.data.polygons), "slots", [m.name for m in bag.data.materials])
    fire = flame()
    fire.location = (0.0, 0.0, DISH_Z - 0.03)
    return [bag, basket(), brazier(), fire]


# ---------------------------------------------------------------- the damask, look and export

def maps(out):
    """T_K8_Damask: a woven ogee lattice with a flower in each cell, tone on tone (mean about 0.9), for the silk's colours to tint."""
    os.makedirs(out, exist_ok=True)
    n = 512
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    v = np.full((n, n), 0.92, np.float32)
    # The ogee lattice: two families of waved lines crossing.
    for sign in (1, -1):
        d = np.abs(((y + sign * 0.16 * np.cos(tau * x) + 1.0) % 0.5) - 0.25)
        v -= 0.07 * np.exp(-((0.25 - d) / 0.012) ** 2)
    # In each cell a flower of six petals and its leaves, the cell's centres at (0, 0.25) and (0.5, 0.0), a lattice of half steps.
    for cx, cy in ((0.0, 0.25), (0.5, 0.0), (1.0, 0.25), (0.0, 0.75), (0.5, 0.5), (1.0, 0.75), (0.5, 1.0)):
        dx, dy = x - cx, (y - cy) * 1.3
        r = np.hypot(dx, dy)
        a = np.arctan2(dy, dx)
        petal = (r < 0.075 * (0.55 + 0.45 * np.abs(np.cos(3.0 * a)))).astype(np.float32)
        leaves = (r < 0.13 * np.abs(np.sin(2.0 * a)) ** 3) & (r > 0.07)
        v += 0.06 * petal + 0.04 * leaves
        v -= 0.05 * np.exp(-((r - 0.075 * (0.55 + 0.45 * np.abs(np.cos(3.0 * a)))) / 0.004) ** 2)
    # The weave itself, very faint.
    v += 0.012 * np.sin(tau * x * 128.0) * np.sin(tau * y * 128.0)
    v = np.clip(v, 0.0, 1.0)
    rgba = np.dstack([v, v, v, np.ones_like(v)]).astype(np.float32)
    img = bpy.data.images.new("T_K8_Damask", n, n)
    img.pixels.foreach_set(rgba[::-1].ravel())
    img.filepath_raw = os.path.join(out, "T_K8_Damask.png")
    img.file_format = "PNG"
    img.save()
    print("T_K8_Damask mean", float(v.mean()))


def look_materials():
    damask = None
    for name, c in COLOURS.items():
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        t = m.node_tree
        b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*c, 1.0)
        b.inputs["Roughness"].default_value = 0.42 if name.startswith("M_Silk") else 0.3 if name in (GOLD, GEM) else 0.85
        b.inputs["Metallic"].default_value = 1.0 if name == GOLD else 0.0
        if name.startswith("M_Silk"):
            b.inputs["Sheen Weight"].default_value = 0.4
            if LOOK_DAMASK and os.path.exists(LOOK_DAMASK):
                damask = damask or bpy.data.images.load(LOOK_DAMASK)
                tex = t.nodes.new("ShaderNodeTexImage")
                tex.image = damask
                coords = t.nodes.new("ShaderNodeTexCoord")
                mapping = t.nodes.new("ShaderNodeMapping")
                mapping.inputs["Scale"].default_value = (1 / DAMASK_METRES, 1 / DAMASK_METRES, 1)
                t.links.new(coords.outputs["UV"], mapping.inputs["Vector"])
                t.links.new(mapping.outputs["Vector"], tex.inputs["Vector"])
                mix = t.nodes.new("ShaderNodeMix")
                mix.data_type = "RGBA"
                mix.blend_type = "MULTIPLY"
                mix.inputs[0].default_value = 1.0
                mix.inputs[6].default_value = (*c, 1.0)
                t.links.new(tex.outputs["Color"], mix.inputs[7])
                t.links.new(mix.outputs[2], b.inputs["Base Color"])
        if name == FLAME:
            b.inputs["Emission Color"].default_value = (*c, 1.0)
            b.inputs["Emission Strength"].default_value = 6.0


LOOK_DAMASK = None


def shoot(obs, folder):
    os.makedirs(folder, exist_ok=True)
    look_materials()
    bag = obs[0]
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0.0, 0.0, 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.3, 0.42, 0.32, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.45, 0.62, 0.9), horizon=(0.88, 0.9, 0.84), strength=1.0)
    B.sun(azimuth_deg=210, elevation_deg=46, energy=3.0)
    keys = bag.data.shape_keys.key_blocks

    def fill(f):
        """As BalloonFill.cs sets the weights."""
        w = {k: 0.0 for k in KEYS}
        seg = min(2, int(f * 3.0))
        t = f * 3.0 - seg
        order = KEYS + [None]
        if order[seg]:
            w[order[seg]] = 1.0 - t
        if order[seg + 1]:
            w[order[seg + 1]] = t
        for k in KEYS:
            keys[k].value = w[k]

    for state, f in (("full", 1.0), ("half", 2.0 / 3.0), ("deflated", 0.0), ("lying", 1.0 / 3.0), ("f50", 0.5)):
        fill(f)
        views = [("person", (-3.0, -13.0, 1.6), (2.0, 0.0, 4.2 if state in ("full", "half") else 1.0), 40.0), ("far", (-14.0, -22.0, 3.0), (1.5, 0.0, 4.0), 40.0)]
        if state == "full":
            views += [("concept", (-1.0, -15.0, 2.4), (0.0, 0.0, 4.4), 40.0), ("under", (1.6, -1.8, 1.4), (0.0, 0.0, 3.6), 70.0),
                      ("basket", (1.8, -2.2, 1.7), (0.0, 0.0, 0.7), 45.0), ("net", (-2.0, -7.5, 8.5), (0.0, 0.0, 7.4), 40.0),
                      ("crown", (-1.5, -5.0, 12.5), (0.0, 0.0, 9.9), 45.0)]
        for tag, eye, target, lens in views:
            B.camera(eye, target, lens * 0.62 if lens > 50 else 28.0 if tag not in ("basket", "net", "crown") else 40.0)
            bpy.context.scene.camera.data.clip_start = 0.02
            B.render(f"{folder}/{state}_{tag}.png", 720, 720, 20)
    fill(1.0)


def export(obs, out):
    os.makedirs(out, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    path = os.path.join(out, "SM_Balloon.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", use_mesh_modifiers=False)
    print("SM_Balloon", round(os.path.getsize(path) / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--maps" in args:
        maps(args[args.index("--maps") + 1])
        LOOK_DAMASK = os.path.join(args[args.index("--maps") + 1], "T_K8_Damask.png")
    obs = build()
    if "--out" in args:
        export(obs, args[args.index("--out") + 1])
    if "--sheet" in args:
        shoot(obs, args[args.index("--sheet") + 1])
