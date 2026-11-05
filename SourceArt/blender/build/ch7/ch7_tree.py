"""The tall tree (the modelling list's item 7; book XII: 'the top branches of a tall tree'). The only tree in Chapter 7, and golden, this being the yellow country. It has to fall: Stump stays, Trunk and Leaves go.
All three have their origin on the ground at the trunk's middle, where Ch7Director.k_TreeAt is. Kit (x, y, z) is Unity (-x, z, -y). The limb the clothes hang from runs along kit -x (Unity +x).
Run: blender -b --factory-startup --python ch7_tree.py -- --src <downloads> [--atlas <png>] [--out <folder>] [--sheet <folder>]"""
import os
import random
import sys
from math import acos, atan2, cos, exp, pi, sin, sqrt, tau

import bpy
from mathutils import Matrix, Quaternion, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_shapes  # the kit's paths
import ec_blend as B

BARK_TILE = 1.6     # metres to a repeat of the bark
CUT_Z = 0.62        # where he chops it
LIMB_START = 3.25   # where the clothes' limb leaves the trunk
LIMB_HANG = 1.4     # how far out along it the clothes hang
ATLAS = "T_TallTree_Leaf.png"


class Part:
    """A mesh in arrays: positions, faces, their UVs and which material each takes."""

    def __init__(self, name, slots):
        self.name, self.slots = name, slots
        self.vs, self.faces, self.uvs, self.mats = [], [], [], []

    def v(self, p):
        self.vs.append(tuple(p))
        return len(self.vs) - 1

    def face(self, idx, uv, mat=0):
        self.faces.append(tuple(idx))
        self.uvs.append(uv)
        self.mats.append(mat)

    def to_object(self):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.vs, [], self.faces)
        for s in self.slots:
            me.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))
        layer = me.uv_layers.new(name="UVMap")
        k = 0
        for poly, uv, mat in zip(me.polygons, self.uvs, self.mats):
            poly.material_index = mat
            poly.use_smooth = True
            for corner in uv:
                layer.data[k].uv = corner
                k += 1
        me.update()
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def frame_along(t, up):
    t = t.normalized()
    x = up.cross(t)
    if x.length < 1e-4:
        x = Vector((1.0, 0.0, 0.0)).cross(t)
    x.normalize()
    return x, t.cross(x)


def smooth_path(pts, per=4):
    """Catmull-Rom through the points."""
    out = []
    n = len(pts)
    for i in range(n - 1):
        p0, p1, p2, p3 = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(n - 1, i + 2)]
        for j in range(per):
            t = j / per
            t2, t3 = t * t, t * t * t
            out.append((p1 * 2.0 + (p2 - p0) * t + (p0 * 2.0 - p1 * 5.0 + p2 * 4.0 - p3) * t2 + (p1 * 3.0 - p0 - p2 * 3.0 + p3) * t3) * 0.5)
    out.append(pts[-1])
    return out


def rings(path, radius, sides, seed, shape=None):
    """The points of a limb round a path: radius(t) along it, shape(theta, t, s) a multiplier for its lobes."""
    rows = []
    x, y = frame_along(path[1] - path[0], Vector((0.0, 0.0, 1.0)))
    length = 0.0
    for i, p in enumerate(path):
        a = path[max(0, i - 1)]
        b = path[min(len(path) - 1, i + 1)]
        tangent = (b - a).normalized()
        x = (x - tangent * x.dot(tangent)).normalized()
        y = tangent.cross(x)
        if i:
            length += (p - path[i - 1]).length
        t = i / (len(path) - 1)
        r = radius(t)
        ring = []
        for k in range(sides):
            th = tau * k / sides
            rr = r
            if shape:
                rr *= shape(th, t, length)
            # Its bark, in the shape as well as in the picture: ridges running up it.
            rr *= 1.0 + 0.05 * noise.fractal(Vector((cos(th) * 1.6 + seed, sin(th) * 1.6, length * 0.9)), 1.0, 2.0, 2)
            ring.append(p + (x * cos(th) + y * sin(th)) * rr)
        rows.append((ring, length))
    return rows


def skin(part, rows, sides, around, mat=0):
    """Faces between rings. UVs in repeats of the bark, so that the bark is the same size everywhere."""
    u_scale = max(1.0, round(around / BARK_TILE * 2.0) / 2.0)
    ids = [[part.v(q) for q in ring] for ring, _ in rows]
    for i in range(len(rows) - 1):
        la, lb = rows[i][1], rows[i + 1][1]
        for k in range(sides):
            k1 = (k + 1) % sides
            u0, u1 = k / sides * u_scale, (k + 1) / sides * u_scale
            part.face((ids[i][k], ids[i][k1], ids[i + 1][k1], ids[i + 1][k]), ((u0, la / BARK_TILE), (u1, la / BARK_TILE), (u1, lb / BARK_TILE), (u0, lb / BARK_TILE)), mat)
    return ids


def bark_tube(part, path, radius, sides, seed, shape=None, mat=0):
    rows = rings(path, radius, sides, seed, shape)
    ids = skin(part, rows, sides, 2.0 * pi * max(radius(0.0), 0.04), mat)
    lc = rows[-1][1]
    centre = part.v(path[-1] + (path[-1] - path[-2]).normalized() * radius(1.0))
    for k in range(sides):
        k1 = (k + 1) % sides
        part.face((ids[-1][k], ids[-1][k1], centre), ((k / sides, lc / BARK_TILE), ((k + 1) / sides, lc / BARK_TILE), ((k + 0.5) / sides, (lc + radius(1.0)) / BARK_TILE)), mat)


def trunk_lobes(seed):
    phases = [random.Random(seed + i).uniform(0.0, tau) for i in range(3)]

    def shape(th, z):
        # The roots spread at the foot and go into the ground, and have all gone into the trunk by where he chops.
        fade = max(0.0, 1.0 - max(0.0, z) / CUT_Z) ** 2.6
        root = (0.5 + 0.5 * cos(5.0 * th + phases[0])) ** 2.0 * 0.62 + (0.5 + 0.5 * cos(3.0 * th + phases[1])) ** 2.0 * 0.34
        return 1.0 + fade * (root + 0.1)

    return shape


def grow(rng, tips, wood, origin, direction, length, r0, level):
    """A limb, its side limbs and theirs. Adds to wood, and what will carry leaves to tips. The thick ones reach up; the thin ones spread and at last hang a little."""
    segs = max(3, int(length / (0.34 if level == 0 else 0.46)))
    bend = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0))
    lift = (0.05, 0.015, -0.02, -0.05)[min(level, 3)]
    d = direction.normalized()
    pts = [origin.copy()]
    for i in range(segs):
        d = (d + bend * 0.05 + Vector((rng.uniform(-0.09, 0.09), rng.uniform(-0.09, 0.09), lift))).normalized()
        pts.append(pts[-1] + d * (length / segs))
    path = smooth_path(pts, 2)
    sides = (10, 7, 5, 4)[min(level, 3)]
    r1 = max(0.012, r0 * 0.24)
    bark_tube(wood, path, lambda t: r0 + (r1 - r0) * t ** 0.85, sides, rng.uniform(0, 50))
    tips.append((pts[-1], d))
    if level >= 3:
        return
    count = (5, 4, 3)[level]
    golden = rng.uniform(0.0, tau)
    for i in range(count):
        t = 0.3 + 0.66 * (i + rng.uniform(0.0, 0.6)) / count
        k = min(len(path) - 2, int(t * (len(path) - 1)))
        at = path[k]
        tan = (path[k + 1] - at).normalized()
        golden += 2.39996
        x, y = frame_along(tan, Vector((0.0, 0.0, 1.0)))
        out = x * cos(golden) + y * sin(golden)
        pitch = rng.uniform(0.6, 1.05)
        child = (tan * cos(pitch) + out * sin(pitch) + Vector((0.0, 0.0, 0.08))).normalized()
        grow(rng, tips, wood, at, child, length * rng.uniform(0.46, 0.68) * (1.15 - 0.3 * t), (r0 + (r1 - r0) * t) * 0.64, level + 1)


def build_wood(seed=19):
    rng = random.Random(seed)
    stump = Part("Stump", ["M_TallTree_Bark", "M_TallTree_Cut"])
    trunk = Part("Trunk", ["M_TallTree_Bark", "M_TallTree_Cut"])
    limbs = Part("Limbs", ["M_TallTree_Bark"])
    # The trunk's line, a tall lean S, to where it divides.
    line = [Vector((0.0, 0.0, -0.3)), Vector((0.0, 0.0, CUT_Z)), Vector((0.06, 0.03, 2.2)), Vector((0.15, -0.04, 4.0)), Vector((0.1, -0.1, 5.6)), Vector((0.02, -0.08, 7.0))]
    fine = smooth_path(line, 6)
    r_at = lambda z: 0.27 + 0.27 * max(0.0, 1.0 - z / 7.0) ** 1.1
    shape = trunk_lobes(seed)
    # One tube, cut in two where he chops.
    cut_i = next(i for i, p in enumerate(fine) if p.z >= CUT_Z)
    fine[cut_i] = Vector((fine[cut_i].x, fine[cut_i].y, CUT_Z))
    sides = 32
    rows = rings(fine, lambda t: r_at(fine[int(t * (len(fine) - 1))].z), sides, 3.0, lambda th, t, s: shape(th, fine[int(t * (len(fine) - 1))].z))
    around = 2.0 * pi * r_at(0.0)
    skin(stump, rows[:cut_i + 1], sides, around)
    skin(trunk, rows[cut_i:], sides, around)
    # Its top, inside the limbs.
    last, ll = rows[-1]
    top_ids = [trunk.v(q) for q in last]
    centre = trunk.v(fine[-1] + Vector((0.0, 0.0, 0.2)))
    for k in range(sides):
        trunk.face((top_ids[k], top_ids[(k + 1) % sides], centre), ((k / sides, ll / BARK_TILE), ((k + 1) / sides, ll / BARK_TILE), ((k + 0.5) / sides, ll / BARK_TILE + 0.1)))
    def cut_face(part, flip):
        """The whole ring, closed, in the pale wood: the cut, seen once he's chopped."""
        ring = rows[cut_i][0]
        rim = [part.v(q) for q in ring]
        centre = part.v(fine[cut_i])
        for k in range(sides):
            k1 = (k + 1) % sides
            uv = ((0.5 + 0.5 * cos(tau * k / sides), 0.5 + 0.5 * sin(tau * k / sides)), (0.5 + 0.5 * cos(tau * k1 / sides), 0.5 + 0.5 * sin(tau * k1 / sides)), (0.5, 0.5))
            part.face((rim[k], rim[k1], centre) if not flip else (rim[k1], rim[k], centre), uv if not flip else (uv[1], uv[0], uv[2]), 1)
    cut_face(stump, False)
    cut_face(trunk, True)
    tips = []
    # The limb the clothes hang from: low, long, nearly level, running to kit -x.
    h = Vector((-1.0, 0.0, 0.26)).normalized()
    start = Vector((0.08, -0.03, LIMB_START))
    limb_pts = [start, start + h * 0.7 + Vector((0.0, 0.03, 0.0)), start + h * LIMB_HANG + Vector((0.0, 0.0, 0.0)), start + h * 2.2 + Vector((0.0, -0.05, 0.06)), start + h * 3.0 + Vector((0.0, 0.06, 0.26))]
    limb_path = smooth_path(limb_pts, 4)
    bark_tube(limbs, limb_path, lambda t: 0.08 + 0.1 * (1.0 - min(1.0, t * 7.0)) ** 2 + (0.03 - 0.08) * t ** 0.8, 10, 21.0)
    tips.append((limb_pts[-1], h))
    for t, side in ((0.6, 1), (0.82, -1), (0.94, 1)):
        at = limb_path[int(t * (len(limb_path) - 1))]
        grow(rng, tips, limbs, at, Vector((-0.5, side * 0.7, 0.55)), 0.95, 0.026, 2)
    # A stub the other way, long broken, and a low limb round the back, so the clothes' limb isn't the tree's only one down here.
    for way, reach, r, z in ((Vector((0.8, 0.5, 0.35)), 0.55, 0.075, 2.7), (Vector((0.5, 0.85, 0.5)), 2.3, 0.09, 4.3)):
        at = next(p for p in fine if p.z >= z)
        if reach < 1.0:
            bark_tube(limbs, smooth_path([at, at + way.normalized() * reach * 0.6, at + way.normalized() * reach + Vector((0.0, 0.0, 0.05))], 3), lambda t: r + (r * 0.55 - r) * t, 8, 31.0)
        else:
            grow(rng, tips, limbs, at, way, reach, r, 1)
    # Three wide limbs below the fork; then the trunk divides into four that go up, a vase, and the crown's top is theirs.
    for z, az, reach in ((4.9, 3.6, 4.4), (5.5, 1.1, 4.8), (6.2, 5.0, 4.6)):
        at = next(p for p in fine if p.z >= z)
        grow(rng, tips, limbs, at, Vector((cos(az), sin(az), 0.62)), reach, r_at(z) * 0.5, 0)
    top = fine[-1]
    for az, up, reach in ((0.5, 2.1, 6.4), (2.1, 2.7, 6.9), (3.7, 2.0, 6.2), (5.3, 2.5, 6.6)):
        grow(rng, tips, limbs, top, Vector((cos(az), sin(az), up)), reach, r_at(7.0) * 0.7, 0)
    return stump, trunk, limbs, tips


def build_leaves(tips, seed=8):
    """Cards of sprigs at the ends of everything, their normals turned out from the crown's middle, so that it shades as one soft mass."""
    rng = random.Random(seed)
    part = Part("Leaves", ["M_TallTree_Leaf"])
    normals = []
    crown = Vector((0.0, 0.0, 9.0))
    for at, d in tips:
        low = at.z < 5.0
        for _ in range(3 if low else 6):
            size = rng.uniform(0.46, 0.8) * (0.85 if low else 1.0)
            grow_way = (d + Vector((rng.uniform(-0.9, 0.9), rng.uniform(-0.9, 0.9), rng.uniform(-0.8, 0.5)))).normalized()
            side = grow_way.cross(Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))).normalized()
            base = at + Vector((rng.uniform(-0.28, 0.28), rng.uniform(-0.28, 0.28), rng.uniform(-0.25, 0.25))) * (0.6 if low else 1.0)
            cell = rng.randrange(4)
            cu, cv = (cell % 2) * 0.5, (cell // 2) * 0.5
            corners = [base - side * size * 0.5, base + side * size * 0.5, base + side * size * 0.5 + grow_way * size, base - side * size * 0.5 + grow_way * size]
            ids = [part.v(c) for c in corners]
            part.face(ids, ((cu, cv), (cu + 0.5, cv), (cu + 0.5, cv + 0.5), (cu, cv + 0.5)))
            for c in corners:
                n = (c - crown)
                n.z *= 0.8
                normals.append((n.normalized() + Vector((rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2), 0.25))).normalized())
    ob = part.to_object()
    ob.data.normals_split_custom_set_from_vertices(normals)
    ob.data.update()
    return ob


def leaf_shape(me_v, me_f, me_c, base, way, side, length, width, colour, rng):
    """One leaf in the sprig: ovate, pointed, a little folded along its rib, darker at the rib and at its tip."""
    n = 12
    rib = []
    for i in range(n + 1):
        t = i / n
        w = width * sin(pi * min(1.0, t ** 0.72)) ** 0.85
        c = base + way * (length * t) + side * (rng.uniform(-0.002, 0.002) + 0.05 * length * sin(t * pi))
        rib.append((c, w))
    for sign in (-1, 1):
        for i in range(n):
            a, wa = rib[i]
            b, wb = rib[i + 1]
            ids = len(me_v)
            me_v += [a, b, b + side * (sign * wb), a + side * (sign * wa)]
            me_f.append((ids, ids + 3, ids + 2, ids + 1) if sign > 0 else (ids, ids + 1, ids + 2, ids + 3))
            t0, t1 = i / n, (i + 1) / n
            tip0, tip1 = 1.0 - 0.3 * t0 ** 3, 1.0 - 0.3 * t1 ** 3
            rib_c = [c * 0.72 for c in colour]
            me_c += [[c * tip0 * 0.8 for c in colour], [c * tip1 * 0.8 for c in colour], [c * tip1 * (0.94 if i % 2 else 1.0) for c in colour], [c * tip0 * (0.94 if i % 2 else 1.0) for c in colour]]
    # The rib itself.
    for i in range(n):
        a, _ = rib[i]
        b, _ = rib[i + 1]
        thin0, thin1 = width * 0.05 * (1.0 - i / n), width * 0.05 * (1.0 - (i + 1) / n) + 0.0003
        ids = len(me_v)
        lift = Vector((0.0, 0.0, 0.0005))
        me_v += [a - side * thin0 + lift, a + side * thin0 + lift, b + side * thin1 + lift, b - side * thin1 + lift]
        me_f.append((ids, ids + 1, ids + 2, ids + 3))
        me_c += [[c * 0.62 for c in colour]] * 4


def sprig_atlas(path):
    """Four sprigs of golden leaves, 2048 square, drawn as they are, with nothing lit: the game lights them. Alpha clean at the edges."""
    B.clean_scene()
    rng = random.Random(4)
    vs, fs, cs = [], [], []
    palette = [tuple(c ** 2.2 for c in rgb) for rgb in ((0.96, 0.68, 0.1), (0.98, 0.76, 0.14), (0.9, 0.58, 0.07), (1.0, 0.82, 0.24), (0.86, 0.5, 0.06), (0.93, 0.72, 0.2), (0.76, 0.66, 0.14))]
    for cell in range(4):
        ox, oy = (cell % 2) * 0.5, (cell // 2) * 0.5
        # The stem, from the foot of the cell to near its top.
        lean = rng.uniform(-0.05, 0.05)
        stem = [Vector((ox + 0.25, oy + 0.015, 0.0))]
        for i in range(1, 9):
            t = i / 8
            stem.append(Vector((ox + 0.25 + lean * t + 0.012 * sin(t * 5.0 + cell), oy + 0.015 + 0.34 * t, 0.0)))
        for i in range(8):
            a, b = stem[i], stem[i + 1]
            s = (b - a).normalized().cross(Vector((0, 0, 1)))
            w0, w1 = 0.0042 * (1 - i / 9), 0.0042 * (1 - (i + 1) / 9)
            ids = len(vs)
            vs += [a - s * w0, a + s * w0, b + s * w1, b - s * w1]
            fs.append((ids, ids + 1, ids + 2, ids + 3))
            cs += [[0.28, 0.17, 0.07]] * 4
        count = rng.randrange(9, 13)
        for i in range(count):
            t = (i + rng.uniform(0.0, 0.6)) / count
            at = stem[int(t * 7.99)].lerp(stem[int(t * 7.99) + 1], (t * 7.99) % 1.0)
            sign = 1 if i % 2 else -1
            ang = rng.uniform(0.7, 1.25) * (1.0 - t * 0.55) * sign
            way = Vector((sin(ang), cos(ang), 0.0))
            side = way.cross(Vector((0, 0, 1)))
            length = rng.uniform(0.13, 0.19) * (1.05 - t * 0.3)
            width = length * rng.uniform(0.25, 0.33)
            base = at.copy()
            base.z = rng.uniform(0.0, 0.01)
            leaf_shape(vs, fs, cs, base, way, side, length, width, rng.choice(palette), rng)
    me = bpy.data.meshes.new("Sprigs")
    me.from_pydata([tuple(v) for v in vs], [], fs)
    attr = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    for i, c in enumerate(cs):
        attr.data[i].color = (c[0], c[1], c[2], 1.0)
    ob = bpy.data.objects.new("Sprigs", me)
    bpy.context.scene.collection.objects.link(ob)
    m = bpy.data.materials.new("Sprig")
    m.use_nodes = True
    tree = m.node_tree
    tree.nodes.clear()
    em = tree.nodes.new("ShaderNodeEmission")
    col = tree.nodes.new("ShaderNodeVertexColor")
    col.layer_name = "Col"
    out = tree.nodes.new("ShaderNodeOutputMaterial")
    tree.links.new(col.outputs["Color"], em.inputs["Color"])
    tree.links.new(em.outputs[0], out.inputs[0])
    me.materials.append(m)
    cam = bpy.data.cameras.new("Top")
    cam.type = "ORTHO"
    cam.ortho_scale = 1.0
    co = bpy.data.objects.new("Top", cam)
    co.location = (0.5, 0.5, 1.0)
    bpy.context.scene.collection.objects.link(co)
    scene = bpy.context.scene
    scene.camera = co
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 2048
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("atlas", path, round(os.path.getsize(path) / 1048576, 2), "MB")


def materials_preview(src, atlas):
    bark = bpy.data.materials.get("M_TallTree_Bark")
    if bark:
        bark.use_nodes = True
        b = next(n for n in bark.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        t = bark.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(src, "bark_willow_02", "bark_willow_02_diff_2k.jpg"), check_existing=True)
        bark.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = 0.9
    cut = bpy.data.materials.get("M_TallTree_Cut")
    if cut:
        cut.use_nodes = True
        next(n for n in cut.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.76, 0.6, 0.38, 1)
    leaf = bpy.data.materials.get("M_TallTree_Leaf")
    if leaf and os.path.exists(atlas):
        leaf.use_nodes = True
        b = next(n for n in leaf.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        t = leaf.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(atlas, check_existing=True)
        leaf.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
        leaf.node_tree.links.new(t.outputs["Alpha"], b.inputs["Alpha"])
        b.inputs["Roughness"].default_value = 0.6


def join_wood(trunk_ob, limbs_ob):
    bpy.ops.object.select_all(action="DESELECT")
    trunk_ob.select_set(True)
    limbs_ob.select_set(True)
    bpy.context.view_layer.objects.active = trunk_ob
    bpy.ops.object.join()
    return trunk_ob


def build_all():
    B.clean_scene()
    stump, trunk, limbs, tips = build_wood()
    stump_ob = stump.to_object()
    trunk_ob = join_wood(trunk.to_object(), limbs.to_object())
    trunk_ob.name = trunk_ob.data.name = "Trunk"
    leaves_ob = build_leaves(tips)
    print("tips", len(tips), "stump", len(stump_ob.data.polygons), "trunk", len(trunk_ob.data.polygons), "cards", len(leaves_ob.data.polygons))
    return [stump_ob, trunk_ob, leaves_ob]


def shoot(obs, folder, src, atlas):
    os.makedirs(folder, exist_ok=True)
    materials_preview(src, atlas)
    bpy.ops.mesh.primitive_plane_add(size=120.0, location=(0.0, 0.0, 0.0))
    ground = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.66, 0.5, 0.26, 1)
    ground.data.materials.append(gm)
    B.sky_world(top=(0.42, 0.6, 0.95), horizon=(0.95, 0.85, 0.65), strength=1.0)
    B.sun(azimuth_deg=215, elevation_deg=48, energy=4.0)
    for tag, eye, target, lens in (("a", (-10.0, -24.0, 2.0), (0.0, 0.0, 7.2), 40.0), ("b", (14.0, 19.0, 3.0), (0.0, 0.0, 7.0), 40.0), ("c", (-3.2, -6.2, 1.5), (-1.2, 0.0, 3.3), 42.0), ("d", (1.8, -2.0, 0.9), (0.0, 0.0, 0.5), 40.0)):
        B.camera(eye, target, lens)
        bpy.context.scene.camera.data.clip_start = 0.05
        B.render(f"{folder}/SM_TallTree_{tag}.png", 720, 720, 32)


def export(obs, out):
    os.makedirs(out, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    path = os.path.join(out, "SM_TallTree.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    print("SM_TallTree", round(os.path.getsize(path) / 1048576, 2), "MB", [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in obs])


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    src = args[args.index("--src") + 1]
    atlas = args[args.index("--atlas") + 1] if "--atlas" in args else os.path.join(HERE, ATLAS)
    if "--make-atlas" in args:
        sprig_atlas(atlas)
    obs = build_all()
    if "--out" in args:
        export(obs, args[args.index("--out") + 1])
    if "--sheet" in args:
        shoot(obs, args[args.index("--sheet") + 1], src, atlas)
