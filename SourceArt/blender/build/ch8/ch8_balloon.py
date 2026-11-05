"""Chapter 8's balloon (book XVII): Oz has the green silk cut into strips and sewn, the bag coated with glue to make it airtight,
"more than twenty feet long"; a big clothes-basket tied to the bottom with many ropes; filled over a fire of hot air.

Two objects in SM_Balloon.fbx, as Ch8Builder's graybox has them (origin of the asset on the ground at Ch8Layout.BalloonAt):
  Bag     the silk, its net and the ring at its mouth, and the lines down to the basket. Origin 6.2 m up, where the graybox's
          Bag is. Its own shape is full; three blend shapes take it down: Deflated (laid out on the ground beside the basket),
          Lying (filling, a fat roll on the ground) and Rising (lifting, slack). BalloonFill.cs goes through them from one
          number; the director keeps Bag where it is.
  Basket  the wicker clothes-basket, 1.4 x 1.1, 0.9 deep, origin on the ground at its middle; Oz stands in it.

24 strips, light, dark and emerald green in turn. Kit z is up; kit (x, y, z) is Unity (-x, z, -y); it lies out to kit +x.
Run: blender -b --factory-startup --python ch8_balloon.py -- [--out <folder>] [--sheet <folder>]
"""
import math
import os
import random
import sys
from math import cos, pi, sin, tau

import bmesh
import bpy
import numpy as np
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ch7_shapes  # the kit's paths
import ec_blend as B

BAG_Y = 6.2                 # the Bag's origin over the ground, as Ch8Builder has it
GORES = 24
SILK = ["M_Silk_Light", "M_Silk_Dark", "M_Silk_Emerald"]
ROPE, HOOP, WICKER = "M_Rope", "M_BalloonWood", "M_Wicker"
COLOURS = {"M_Silk_Light": (0.56, 0.82, 0.52), "M_Silk_Dark": (0.12, 0.42, 0.26), "M_Silk_Emerald": (0.05, 0.62, 0.42),
           ROPE: (0.72, 0.66, 0.5), HOOP: (0.4, 0.27, 0.16), WICKER: (0.62, 0.5, 0.3)}
# The full shape, in the Bag's space: the crown, the widest place, the mouth.
CROWN, EQUATOR, RADIUS = 3.8, 1.2, 3.25
MOUTH, MOUTH_R = -3.75, 0.72
COLS_PER_GORE, ROWS = 12, 96
GROUND = -BAG_Y
# The basket.
BASKET_RX, BASKET_RY, BASKET_H = 0.7, 0.55, 0.9


# ---------------------------------------------------------------- the three shapes

def full_profile(s):
    """Radius and height of the full bag at s, 0 at the mouth to 1 at the crown, by arc length."""
    return _profile_table(s)


def _build_profile():
    pts = []
    for i in range(400):
        t = i / 399
        pts.append((MOUTH_R + (RADIUS - MOUTH_R) * sin(t * pi / 2) ** 1.08, MOUTH + (EQUATOR - MOUTH) * t))
    for i in range(1, 300):
        f = i / 299 * pi / 2
        pts.append((RADIUS * cos(f) ** 1.0, EQUATOR + (CROWN - EQUATOR) * sin(f)))
    pts = np.array(pts)
    seg = np.hypot(*np.diff(pts, axis=0).T)
    arc = np.concatenate(([0.0], np.cumsum(seg)))
    return pts, arc


_PTS, _ARC = _build_profile()
ARC_LEN = float(_ARC[-1])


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
    """Lifting off the fire: the mouth up at the basket's lines, the bag half its height, slack and creased, leaning away from where it lay, its top not yet filled."""
    r, z = full_profile(s)
    mouth = GROUND + 1.25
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
    width = min(pi * r / 2.0, 1.15 + 1.05 * sin(pi * min(1.0, s * 1.3)) ** 0.7)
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
        ring = Vector((1.05, MOUTH_R * cos(th), GROUND + MOUTH_R * (1.0 + sin(th)) + 0.02))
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
        ring = Vector((1.05, MOUTH_R * cos(th), GROUND + MOUTH_R * (1.0 + sin(th)) + 0.02))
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
        k = 0
        for poly, uv in zip(me.polygons, self.uvs):
            poly.material_index = self.mats[poly.index]
            poly.use_smooth = True
            for li, c in zip(poly.loop_indices, uv):
                layer.data[li].uv = c
            k += 1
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
    """The strips, outside and in (from below you look up into it through the mouth)."""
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


def rope_along(sh, path, radius, sides=6, mat=ROPE):
    """A rope through points given as functions of the state, its section round each point's own frame in every state."""
    rings = []
    n = len(path)
    for k, f in enumerate(path):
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
    for k in range(n - 1):
        for q in range(sides):
            q1 = (q + 1) % sides
            sh.face([rings[k][q], rings[k][q1], rings[k + 1][q1], rings[k + 1][q]], mat, [(q / sides, k * 0.1), ((q + 1) / sides, k * 0.1), ((q + 1) / sides, (k + 1) * 0.1), (q / sides, (k + 1) * 0.1)])


def net(sh):
    """Ropes on every other seam from the mouth to the crown ring, and rings round the top half: what holds the silk to the basket."""
    lift = 0.016
    for k in range(GORES // 2):
        th = tau * (2 * k) / GORES
        path = [lambda fn, th=th, s=s: fn(th, s) + normal_of(fn, th, s, lift) for s in [i / 60 * 0.965 for i in range(61)]]
        rope_along(sh, path, 0.014)
    for s in (0.965, 0.9, 0.8, 0.68):
        path = [lambda fn, th=th, s=s: fn(th, s) + normal_of(fn, th, s, lift + 0.006) for th in [tau * i / 96 for i in range(97)]]
        rope_along(sh, path, 0.011)
    # The mouth: a ring of bent ash, lashed to the silk.
    path = [lambda fn, th=th: fn(th, 0.0) + normal_of(fn, th, 0.0, 0.03) - Vector((0.0, 0.0, 0.02)) for th in [tau * i / 72 for i in range(73)]]
    rope_along(sh, path, 0.035, 8, HOOP)


BASKET_TOP = (0.0, 0.0, -BAG_Y + BASKET_H)


def lines(sh):
    """From the mouth's ring down to the basket's rim, two to each of its four sides' corners."""
    corners = [Vector((BASKET_RX * 0.72 * cx, BASKET_RY * 0.72 * cy, -BAG_Y + BASKET_H + 0.02)) for cx, cy in ((1, 1), (-1, 1), (-1, -1), (1, -1))]
    for k in range(8):
        th = tau * (k + 0.5) / 8
        end = corners[int(((th / tau) * 4 + 0.0)) % 4]

        def start(fn, th=th):
            return fn(th, 0.0) + normal_of(fn, th, 0.0, 0.03) - Vector((0.0, 0.0, 0.04))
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
        rope_along(sh, path, 0.011, 5)


# ---------------------------------------------------------------- the basket

def basket():
    """A big wicker clothes-basket: oval, a little wider at the top, stakes and weavers in and out of them, a rolled rim, a handle at each end. Origin on the ground at its middle."""
    bm = bmesh.new()
    uvs = bm.loops.layers.uv.new("UVMap")
    stakes = 72
    rx0, ry0 = BASKET_RX * 0.9, BASKET_RY * 0.9

    def at(a, z, out=0.0):
        f = z / BASKET_H
        rx, ry = rx0 + (BASKET_RX - rx0) * f, ry0 + (BASKET_RY - ry0) * f
        n = Vector((cos(a) / rx, sin(a) / ry, 0.0)).normalized()
        return Vector((rx * cos(a), ry * sin(a), z)) + n * out, n

    def tube(points, frames, half_w, half_h, sides=6, closed=False):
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
                f = bm.faces.new((a[q], a[q1], b[q1], b[q]))
                f.smooth = True
                for l, uv in zip(f.loops, ((q / sides, k * 0.05), ((q + 1) / sides, k * 0.05), ((q + 1) / sides, (k + 1) * 0.05), (q / sides, (k + 1) * 0.05))):
                    l[uvs].uv = uv
        return rings

    # The weavers: each row a closed oval going in and out of the stakes, every other row the other way.
    rows = int((BASKET_H - 0.06) / 0.019)
    rng = random.Random(4)
    for r in range(rows):
        z = 0.05 + r * 0.019
        pts, frames = [], []
        samples = stakes * 4
        for i in range(samples):
            a = tau * i / samples
            weave = 0.0085 * cos(pi * i / 2 + (pi if r % 2 else 0.0))
            p, n = at(a, z, weave)
            t = Vector((-sin(a) * BASKET_RX, cos(a) * BASKET_RY, 0.0)).normalized()
            pts.append(p + Vector((0.0, 0.0, 0.0015 * rng.uniform(-1, 1))))
            frames.append((n, t))
        tube(pts, frames, 0.0045, 0.0094, 6, True)
    # The stakes, upright between them, bent over into the rim at the top.
    for k in range(stakes):
        a = tau * k / stakes
        pts, frames = [], []
        for i in range(12):
            z = 0.02 + (BASKET_H - 0.02) * i / 11
            p, n = at(a, z, 0.0)
            pts.append(p)
            frames.append((n, Vector((0.0, 0.0, 1.0))))
        tube(pts, frames, 0.0065, 0.0065, 5)
    # The rim: a thick rolled border of rods wrapped round and round.
    pts, frames = [], []
    for i in range(stakes * 3):
        a = tau * i / (stakes * 3)
        p, n = at(a, BASKET_H, 0.0)
        pts.append(p)
        frames.append((n, Vector((-sin(a) * BASKET_RX, cos(a) * BASKET_RY, 0.0)).normalized()))
    tube(pts, frames, 0.03, 0.026, 10, True)
    for w in range(stakes * 2):
        a0 = tau * w / (stakes * 2)
        pts, frames = [], []
        for i in range(10):
            spin = tau * i / 9
            a = a0 + 0.02 * i / 9
            p, n = at(a, BASKET_H, 0.0)
            t = Vector((-sin(a) * BASKET_RX, cos(a) * BASKET_RY, 0.0)).normalized()
            up = t.cross(n)
            pts.append(p + n * 0.034 * cos(spin) + up * 0.03 * sin(spin))
            frames.append((n, (up * cos(spin) - n * sin(spin)).normalized()))
        tube(pts, frames, 0.004, 0.004, 4)
    # The handles: a loop of twisted rods at each end, standing up from the rim.
    for end in (0.0, pi):
        for strand in range(3):
            pts, frames = [], []
            for i in range(25):
                t = i / 24
                a = end + (t - 0.5) * 0.62
                p, n = at(a, BASKET_H, 0.0)
                h = 0.17 * sin(pi * t)
                twist = tau * 2.0 * t + strand * tau / 3
                p = p + Vector((0.0, 0.0, h)) + n * (0.012 * cos(twist)) + Vector((0.0, 0.0, 0.012 * sin(twist)))
                pts.append(p)
                frames.append((n, Vector((-sin(a), cos(a), cos(pi * t))).normalized()))
            tube(pts, frames, 0.008, 0.008, 5)
    # The bottom: boards inside, the ground under it.
    fl = 0.035
    ring = [bm.verts.new(at(tau * i / 64, fl, -0.006)[0]) for i in range(64)]
    centre = bm.verts.new((0.0, 0.0, fl))
    for i in range(64):
        f = bm.faces.new((ring[i], ring[(i + 1) % 64], centre))
        for l in f.loops:
            l[uvs].uv = (l.vert.co.x, l.vert.co.y)
    under = [bm.verts.new(at(tau * i / 64, 0.003, -0.004)[0]) for i in range(64)]
    centre_u = bm.verts.new((0.0, 0.0, 0.003))
    for i in range(64):
        bm.faces.new((under[(i + 1) % 64], under[i], centre_u))
    me = bpy.data.meshes.new("Basket")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(bpy.data.materials.get(WICKER) or bpy.data.materials.new(WICKER))
    ob = bpy.data.objects.new("Basket", me)
    bpy.context.scene.collection.objects.link(ob)
    print("Basket tris", sum(len(p.vertices) - 2 for p in me.polygons))
    return ob


def build():
    B.clean_scene()
    sh = Shaped()
    silk(sh)
    net(sh)
    lines(sh)
    bag = sh.build("Bag")
    bag.location = (0.0, 0.0, BAG_Y)
    print("Bag verts", len(bag.data.vertices), "tris", sum(len(p.vertices) - 2 for p in bag.data.polygons), "slots", [m.name for m in bag.data.materials])
    return [bag, basket()]


# ---------------------------------------------------------------- look and export

def look_materials():
    for name, c in COLOURS.items():
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*c, 1.0)
        b.inputs["Roughness"].default_value = 0.42 if name.startswith("M_Silk") else 0.85
        if name.startswith("M_Silk"):
            b.inputs["Sheen Weight"].default_value = 0.4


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

    for state, f in (("full", 1.0), ("half", 2.0 / 3.0), ("deflated", 0.0), ("lying", 1.0 / 3.0), ("f17", 0.17), ("f50", 0.5), ("f83", 0.83)):
        fill(f)
        views = [("person", (-3.0, -13.0, 1.6), (2.0, 0.0, 4.2 if state in ("full", "half") else 1.0), 40.0), ("far", (-14.0, -22.0, 3.0), (1.5, 0.0, 4.0), 40.0)]
        if state == "full":
            views += [("under", (1.6, -1.8, 1.4), (0.0, 0.0, 3.6), 70.0), ("basket", (1.8, -2.2, 1.7), (0.0, 0.0, 0.6), 45.0)]
        for tag, eye, target, lens in views:
            B.camera(eye, target, lens * 0.62 if lens > 50 else 28.0 if tag != "basket" else 40.0)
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
    obs = build()
    if "--out" in args:
        export(obs, args[args.index("--out") + 1])
    if "--sheet" in args:
        shoot(obs, args[args.index("--sheet") + 1])
