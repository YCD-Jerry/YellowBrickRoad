"""What the Monkeys leave (the modelling list's item 8; book XII): the Scarecrow's empty clothes, hung in the tree and then on the ground, and the Tin Woodman 'dented and bent', thrown on the sharp rocks.
Made from their own Tripo meshes, so that their pictures and proportions are their own: changed in the rest pose (flattened, dented), posed, frozen. No bones in what comes out.
Run: blender -b --factory-startup --python ch7_wrecks.py -- [--out <folder>] [--sheet <folder>] [--only A,B]"""
import os
import sys
from math import cos, hypot, pi, radians, sin, sqrt

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_shapes  # the kit's paths
import ec_blend as B

CHARS = "D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Characters/"
TREE_FBX = "D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Environment/Ch7/Tree/SM_TallTree.fbx"


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=CHARS + path)
    bpy.context.view_layer.update()
    ob = next(o for o in bpy.context.scene.objects if o.type == "MESH")
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    # Their FBX carries the height on the armature (1.7, 1.8), the mesh's own points under it. Everything here is in metres.
    ob.data.transform(ob.matrix_world)
    ob.parent = None
    ob.matrix_world = Matrix.Identity(4)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.view_layer.update()
    return ob, arm


def dominant_bones(ob):
    names = [g.name.replace("mixamorig:", "") for g in ob.vertex_groups]
    out = []
    for v in ob.data.vertices:
        best, weight = "", -1.0
        for g in v.groups:
            if g.weight > weight:
                best, weight = names[g.group], g.weight
        out.append(best)
    return out


def bone_segments(arm):
    return {b.name.replace("mixamorig:", ""): (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}


def nearest_on(a, b, p):
    d = b - a
    t = max(0.0, min(1.0, (p - a).dot(d) / max(d.dot(d), 1e-9)))
    return a + d * t


def turn(arm, bone, axis, degrees):
    """Turns a bone about a world axis through its head, children and all."""
    pb = arm.pose.bones["mixamorig:" + bone]
    world = arm.matrix_world @ pb.matrix
    head = world.to_translation()
    r = Matrix.Translation(head) @ Matrix.Rotation(radians(degrees), 4, axis) @ Matrix.Translation(-head)
    pb.matrix = arm.matrix_world.inverted() @ (r @ world)
    bpy.context.view_layer.update()


def freeze(ob, arm):
    """The pose into the mesh, the bones gone."""
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    if ob.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    mod = next((m for m in ob.modifiers if m.type == "ARMATURE"), None)
    if mod:
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.parent = None
    bpy.data.objects.remove(arm)
    ob.vertex_groups.clear()
    ob.matrix_world = Matrix.Identity(4)


def finish(ob, name, xform, sharp_angle=None, slot=None):
    """Its final place, and its normals worked out anew from the shape it has now."""
    me = ob.data
    for v in me.vertices:
        v.co = xform @ v.co
    bm = bmesh.new()
    bm.from_mesh(me)
    for f in bm.faces:
        f.smooth = True
    if sharp_angle:
        for e in bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > radians(sharp_angle):
                e.smooth = False
    bm.to_mesh(me)
    bm.free()
    me.update()
    ob.name = me.name = name
    if slot:
        me.materials[0].name = slot


def plain_soles(ob):
    """Tripo never saw under his boots, and left black gashes in the picture there; they show from below in the tree and when he lies. The soles and their tread take their colour from the darker leather of the boot instead."""
    me = ob.data
    uv = me.uv_layers.active.data
    image = bpy.data.images.load(CHARS + "Scarecrow/T_Scarecrow_BaseColor.jpg", check_existing=True)
    w, h = image.size
    px = np.zeros(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape((h, w, 4))
    leather = []
    for poly in me.polygons:
        if 0.05 < poly.center.z < 0.12 and poly.normal.z > 0.2:
            u, v = uv[poly.loop_indices[0]].uv
            r, g, b = px[int(v % 1.0 * h) % h, int(u % 1.0 * w) % w][:3]
            # Brown, and clear of the picture's edge, whose colours bleed in at a distance.
            if 0.05 < u < 0.95 and 0.05 < v < 0.95 and r > g > b and r > b * 1.5:
                leather.append((r + g + b, u, v))
    leather.sort()
    _, u0, v0 = leather[len(leather) // 2]
    print("sole colour from", round(u0, 3), round(v0, 3), "of", len(leather))
    for poly in me.polygons:
        u, v = uv[poly.loop_indices[0]].uv
        r, g, b = px[int(v % 1.0 * h) % h, int(u % 1.0 * w) % w][:3]
        odd = poly.center.z < 0.13 and not 0.2 < r + g + b < 1.5
        if odd or poly.center.z < 0.05 or (poly.center.z < 0.07 and poly.normal.z < -0.3):
            for li in poly.loop_indices:
                q = me.vertices[me.loops[li].vertex_index].co
                uv[li].uv = (u0 + q.x * 0.008, v0 + q.y * 0.008)


def flatten_scarecrow(ob, arm, depth, head=0.55, hat=1.0, drop=0.0):
    """No straw in him: everything but the boots goes flat front to back, and the body narrows a little. The cloth takes some folds from what's gone, and his gloves go flat the other way, as they hang. `drop`: how far the flat cloth settles backward, between the boots and the hat, which keep their own depth: down, when he lies on his back."""
    plain_soles(ob)
    bones = dominant_bones(ob)
    seg = bone_segments(arm)
    rows = []
    for v, bone in zip(ob.data.vertices, bones):
        p = v.co.copy()
        a, b = seg.get(bone, (p, p))
        c = nearest_on(a, b, p)
        k = depth
        if p.z < 0.2:
            k = 1.0
        elif p.z < 0.3:
            k = depth + (1.0 - depth) * (0.3 - p.z) / 0.1
        if p.z > 1.44:
            k = hat
        elif p.z > 1.28:
            k = head + (hat - head) * (p.z - 1.28) / 0.16
        wide = 1.0
        if 1.27 < p.z < 1.44:
            wide = 0.72
        elif bone in ("Hips", "Spine", "Spine1", "Spine2"):
            wide = 0.8
        elif "UpLeg" in bone or bone.endswith("Leg"):
            wide = 0.82
        elif "Hand" in bone:
            wide = 0.52
            k = max(k, 0.8)
        fold = noise.fractal(Vector((p.x * 7.0, p.y * 3.0, p.z * 8.0)), 1.0, 2.0, 3) * 0.026 + sin(p.z * 34.0 + p.x * 11.0) * 0.005
        side = noise.fractal(Vector((p.x * 3.0 + 7.0, p.y * 3.0, p.z * 6.0)), 1.0, 2.0, 2) * 0.014
        if p.z > 1.44 or p.z < 0.2:
            fold *= 0.25
            side = 0.0
        elif p.z > 1.27:
            # The sack of his head, with nothing in it, in soft creases.
            fold = noise.fractal(Vector((p.x * 12.0, 2.0, p.z * 12.0)), 1.0, 2.0, 2) * 0.03
            side = noise.fractal(Vector((p.x * 9.0 + 3.0, 1.0, p.z * 14.0)), 1.0, 2.0, 2) * 0.016
        settle = drop * max(0.0, min(1.0, (p.z - 0.2) / 0.1)) * max(0.0, min(1.0, (1.44 - p.z) / 0.16))
        rows.append(Vector((c.x + (p.x - c.x) * wide + side, c.y + (p.y - c.y) * k + fold + settle, p.z)))
    for v, co in zip(ob.data.vertices, rows):
        v.co = co
    ob.data.update()


def hat_points(ob):
    """The points of his hat: the separate piece that reaches highest, and the little stitches and patches on it, which are pieces of their own, out on the brim or above his head."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    seen, hat = set(), set()
    top = max(bm.verts, key=lambda v: v.co.z).index
    for v in bm.verts:
        if v.index in seen:
            continue
        seen.add(v.index)
        stack, part = [v], [v.index]
        while stack:
            q = stack.pop()
            for e in q.link_edges:
                o = e.other_vert(q)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
                    part.append(o.index)
        n = len(part)
        mid = sum((bm.verts[k].co for k in part), Vector()) / n
        low = min(bm.verts[k].co.z for k in part)
        if top in part or low > 1.47 or (mid.z > 1.3 and hypot(mid.x, mid.y) > 0.2 and n < 800):
            hat.update(part)
    bm.free()
    print("hat", len(hat), "points")
    return hat


def upper_share(ob):
    """How much of each point follows the body above the waist, by its bones' weights."""
    names = [g.name.replace("mixamorig:", "") for g in ob.vertex_groups]
    out = []
    for v in ob.data.vertices:
        total = up = 0.0
        for g in v.groups:
            total += g.weight
            if any(k in names[g.group] for k in ("Spine", "Neck", "Head", "Shoulder", "Arm", "Hand")):
                up += g.weight
        out.append(up / total if total else 0.0)
    return out


LIMB_SLOPE = 0.26   # ch7_tree.py's limb rises this much for each metre out along kit -x
LIMB_RADIUS = 0.065


def scarecrow_hung():
    """Book XII: they 'made his hat and boots and clothes into a small bundle and threw it into the top branches of a tall tree'. Here they have come down on the low limb, where they can be seen from the ground: flung over it and folded at the waist like washing, the shirt and the sleeves hanging one side, the trousers and boots the other, the hat caught by its brim further out. Never hung by the neck: an empty figure hanging by the neck from a tree isn't a picture this game wants. Origin on the limb's centre line; everything hangs straight down from the limb, which rises to kit -x (Unity +x)."""
    ob, arm = load("Scarecrow/SK_Scarecrow.fbx")
    hat = hat_points(ob)
    share = upper_share(ob)
    flatten_scarecrow(ob, arm, 0.3, head=0.4, hat=0.82)
    worn = {i: ob.data.vertices[i].co.copy() for i in hat}
    x, y, z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
    fold = (arm.matrix_world @ arm.pose.bones["mixamorig:Spine"].head).copy()
    # Over at the waist; with the body upside down, the sleeves are thrown past the head to hang.
    turn(arm, "Spine", x, 166.0)
    turn(arm, "Spine1", y, 5.0)
    turn(arm, "Neck", x, -10.0)
    turn(arm, "Head", x, -12.0)
    turn(arm, "Head", y, 20.0)
    turn(arm, "LeftArm", y, 112.0)
    turn(arm, "LeftForeArm", y, -6.0)
    turn(arm, "LeftHand", x, 14.0)
    turn(arm, "RightArm", y, -126.0)
    turn(arm, "RightForeArm", x, 8.0)
    turn(arm, "RightHand", y, 10.0)
    # The trousers the other way; boots toe down by their own weight.
    turn(arm, "LeftUpLeg", x, 7.0)
    turn(arm, "LeftUpLeg", y, 4.0)
    turn(arm, "LeftLeg", x, 9.0)
    turn(arm, "LeftFoot", x, 72.0)
    turn(arm, "RightUpLeg", x, 4.0)
    turn(arm, "RightUpLeg", y, -6.0)
    turn(arm, "RightLeg", x, 15.0)
    turn(arm, "RightFoot", x, 60.0)
    turn(arm, "RightFoot", z, 24.0)
    freeze(ob, arm)
    me = ob.data
    for i, v in enumerate(me.vertices):
        if i in hat:
            continue
        # Round the limb: what's above the waist down its -y side, what's below down its +y side, the cloth between them over the top.
        w = share[i]
        q = v.co - fold
        q.y += (1.0 - 2.0 * w) * LIMB_RADIUS
        q.z += LIMB_RADIUS * sqrt(max(0.0, 1.0 - (2.0 * w - 1.0) ** 2))
        q.z -= q.x * LIMB_SLOPE
        v.co = q
    # The hat, its brim hooked over the limb further out, its crown hanging on the -y side. Its own shape, as it was worn.
    centre = Vector((0.0, -0.01, 1.45))
    at = Vector((-0.86, -0.03, 0.86 * LIMB_SLOPE - 0.085))
    caught = Matrix.Translation(at) @ Matrix.Rotation(radians(18.0), 4, "Z") @ Matrix.Rotation(radians(150.0), 4, "X") @ Matrix.Translation(-centre)
    for i, co in worn.items():
        me.vertices[i].co = caught @ co
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    uvs = bm.loops.layers.uv.active
    copies = {}
    for f in [f for f in bm.faces if all(v.index in worn for v in f.verts)]:
        loops = list(f.loops)
        for l in loops:
            if l.vert not in copies:
                copies[l.vert] = bm.verts.new(l.vert.co)
        new = bm.faces.new([copies[l.vert] for l in reversed(loops)])
        new.material_index = f.material_index
        for nl, l in zip(new.loops, reversed(loops)):
            nl[uvs].uv = l[uvs].uv
    print("hat inside", len(copies), "points")
    bm.to_mesh(me)
    bm.free()
    finish(ob, "SM_ScarecrowEmptyHung", Matrix.Identity(4))
    return [ob]


def scarecrow_ground():
    """As it fell: flat on its back, arms and legs thrown about, as he lies until they stuff him. Origin on the ground under the middle of it; feet to -y, in kit terms; head to +y."""
    ob, arm = load("Scarecrow/SK_Scarecrow.fbx")
    # Hat and head as flat as the rest: nothing has stayed round.
    flatten_scarecrow(ob, arm, 0.22, head=0.22, hat=0.3, drop=0.075)
    x, y = (1, 0, 0), (0, 1, 0)
    turn(arm, "Head", y, 16.0)
    turn(arm, "LeftArm", y, -22.0)
    turn(arm, "LeftForeArm", y, 28.0)
    turn(arm, "RightArm", y, 40.0)
    turn(arm, "RightForeArm", y, -30.0)
    turn(arm, "LeftUpLeg", y, -12.0)
    turn(arm, "LeftLeg", y, 6.0)
    turn(arm, "LeftFoot", (0, 0, 1), 82.0)
    turn(arm, "RightUpLeg", y, 8.0)
    turn(arm, "RightLeg", y, -9.0)
    turn(arm, "RightFoot", (0, 0, 1), -76.0)
    freeze(ob, arm)
    lying = Matrix.Rotation(radians(-90.0), 4, "X")
    cos_ = [lying @ v.co for v in ob.data.vertices]
    low = min(c.z for c in cos_)
    mid = Vector((sum(c.x for c in cos_) / len(cos_), sum(c.y for c in cos_) / len(cos_), low))
    for v in ob.data.vertices:
        v.co = Matrix.Translation(-mid) @ lying @ v.co
    settle(ob)
    finish(ob, "SM_ScarecrowEmptyGround", Matrix.Identity(4))
    return [ob]


def dent(ob, centre, radius, depth, way):
    c, w = Vector(centre), Vector(way).normalized()
    for v in ob.data.vertices:
        d = (v.co - c).length
        if d < radius:
            t = 1.0 - d / radius
            v.co += w * depth * t ** 1.4


def settle(ob, cell=0.15):
    """Down on the ground, all of it. A pose holds the body up on whatever sticks out lowest (a boot, an elbow); this lets each part down to the ground by a smooth amount that goes with where it lies, as a slack thing lies. Z up, in place."""
    me = ob.data
    n = len(me.vertices)
    co = np.zeros(n * 3, dtype=np.float64)
    me.vertices.foreach_get("co", co)
    co = co.reshape((-1, 3))
    lo = co[:, :2].min(0)
    idx = np.floor((co[:, :2] - lo) / cell).astype(int)
    w, h = idx.max(0) + 2
    low = np.full((w, h), np.inf)
    np.minimum.at(low, (idx[:, 0], idx[:, 1]), co[:, 2])
    seen = np.isfinite(low)
    for _ in range(4):
        # Into the empty cells from the nearest filled ones, and evened out, so that no two neighbours pull apart.
        total = np.zeros((w, h))
        count = np.zeros((w, h))
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                keep = np.roll(np.roll(seen, dx, 0), dy, 1)
                total += np.where(keep, np.roll(np.roll(np.where(seen, low, 0.0), dx, 0), dy, 1), 0.0)
                count += keep
        low = np.where(count > 0, total / np.maximum(count, 1), np.inf)
        seen = np.isfinite(low)
    low = np.where(seen, low, 0.0)
    fx = (co[:, 0] - lo[0]) / cell - 0.5
    fy = (co[:, 1] - lo[1]) / cell - 0.5
    ix = np.clip(np.floor(fx).astype(int), 0, w - 2)
    iy = np.clip(np.floor(fy).astype(int), 0, h - 2)
    tx = np.clip(fx - ix, 0.0, 1.0)
    ty = np.clip(fy - iy, 0.0, 1.0)
    floor = low[ix, iy] * (1 - tx) * (1 - ty) + low[ix + 1, iy] * tx * (1 - ty) + low[ix, iy + 1] * (1 - tx) * ty + low[ix + 1, iy + 1] * tx * ty
    co[:, 2] -= floor
    co[:, 2] -= co[:, 2].min()
    me.vertices.foreach_set("co", co.ravel())
    me.update()


def crease(ob, a, b, width, depth, way):
    """A sharp fold pressed into the tin along a line: a V, not a bowl."""
    a, b, w = Vector(a), Vector(b), Vector(way).normalized()
    for v in ob.data.vertices:
        d = (v.co - nearest_on(a, b, v.co)).length
        if d < width:
            v.co += w * depth * (1.0 - d / width) ** 1.25


def tin_wrecked():
    """Book XII: dropped from a great height on the sharp rocks, 'so battered and dented that he could neither move nor groan'. On his back, flat on the ground as he fell: a knee bent the wrong way, his elbows crooked, his body stove in and creased, his funnel bent. Origin on the ground under his middle."""
    ob, arm = load("TinWoodman/SK_TinWoodman.fbx")
    # His body, squeezed, and the great dents in it, in the rest pose.
    for v in ob.data.vertices:
        p = v.co
        if 0.9 < p.z < 1.32 and abs(p.x) < 0.24:
            k = 0.8 + 0.1 * abs(p.z - 1.1) / 0.22
            p.y *= k
    for centre, radius, depth, way in (((0.09, -0.14, 1.2), 0.15, 0.1, (0.0, 1.0, 0.0)), ((-0.11, -0.13, 1.0), 0.12, 0.08, (0.2, 1.0, 0.0)), ((-0.02, 0.14, 1.1), 0.14, 0.065, (0.0, -1.0, 0.0)), ((0.2, -0.02, 1.08), 0.09, 0.04, (-1.0, 0.0, 0.0)),
                                       ((0.13, -0.07, 1.47), 0.08, 0.035, (-1.0, 0.5, 0.0)), ((0.17, -0.06, 0.62), 0.08, 0.035, (0.0, 1.0, 0.0)), ((-0.19, -0.05, 0.27), 0.07, 0.03, (0.3, 1.0, 0.0)), ((0.39, -0.03, 0.86), 0.06, 0.022, (0.0, 1.0, 0.0)), ((-0.28, 0.03, 1.08), 0.06, 0.022, (0.5, 0.0, -0.4))):
        dent(ob, centre, radius, depth, way)
    for a, b, width, depth, way in (((-0.2, -0.1, 1.05), (0.14, -0.14, 1.16), 0.034, 0.022, (0.0, 1.0, 0.0)), ((-0.04, -0.15, 1.31), (0.19, -0.08, 1.14), 0.03, 0.02, (0.0, 1.0, 0.0)), ((-0.17, -0.11, 1.17), (-0.03, -0.14, 0.97), 0.026, 0.016, (0.0, 1.0, 0.0)),
                                    ((0.1, -0.08, 0.68), (0.25, -0.05, 0.55), 0.03, 0.016, (0.0, 1.0, 0.0)), ((-0.24, -0.06, 0.38), (-0.14, -0.08, 0.26), 0.026, 0.014, (0.0, 1.0, 0.0)), ((0.33, -0.05, 0.93), (0.42, -0.02, 0.8), 0.022, 0.012, (0.0, 1.0, 0.0))):
        crease(ob, a, b, width, depth, way)
    # And the tin crumpled in patches: narrow creases where a slow noise crosses zero, so that they run and meet as folded plate does.
    me = ob.data
    bones = dominant_bones(ob)
    moved = []
    for v, bone in zip(me.vertices, bones):
        if "Hand" in bone or v.co.z > 1.34 or v.co.z < 0.14:
            moved.append(None)
            continue
        where = 0.5 + 0.5 * noise.noise(v.co * 2.4 + Vector((5.0, 1.0, 3.0)))
        mask = max(0.0, min(1.0, (where - 0.36) / 0.12))
        ridge = 1.0 - min(1.0, abs(noise.noise(v.co * 7.5)) / 0.22)
        moved.append(v.normal * (-0.03 * mask * ridge ** 1.2))
    for v, d in zip(me.vertices, moved):
        if d is not None:
            v.co += d
    # His funnel, bent over.
    for v in ob.data.vertices:
        if v.co.z > 1.6:
            t = v.co.z - 1.6
            v.co.x += 1.8 * t * t
            v.co.y += 0.5 * t * t
            v.co.z -= 0.5 * t * t
    ob.data.update()
    # Every turn in the plane of the ground, so that nothing goes through it and lifts him off it.
    y, z = (0, 1, 0), (0, 0, 1)
    turn(arm, "Spine", y, 7.0)
    turn(arm, "Spine1", y, 11.0)
    turn(arm, "Head", y, 34.0)
    # One arm flung over his head, one thrown out and broken at the elbow the wrong way.
    turn(arm, "LeftArm", y, -18.0)
    turn(arm, "LeftForeArm", y, 46.0)
    turn(arm, "LeftHand", y, -38.0)
    turn(arm, "RightArm", y, 104.0)
    turn(arm, "RightForeArm", y, 42.0)
    turn(arm, "RightHand", y, 30.0)
    turn(arm, "LeftUpLeg", y, -14.0)
    turn(arm, "LeftLeg", y, -72.0)
    turn(arm, "LeftFoot", z, 76.0)
    turn(arm, "RightUpLeg", y, 26.0)
    turn(arm, "RightLeg", y, 34.0)
    turn(arm, "RightFoot", z, -80.0)
    # His limbs lie on the ground as his back does; they don't stick out level from his middle.
    x = (1, 0, 0)
    for limb, degrees in (("LeftArm", 8.0), ("RightArm", 9.0), ("LeftUpLeg", 7.0), ("RightUpLeg", 7.0), ("Head", 5.0)):
        turn(arm, limb, x, degrees)
    freeze(ob, arm)
    lying = Matrix.Rotation(radians(-90.0), 4, "X")
    cos_ = [lying @ v.co for v in ob.data.vertices]
    low = min(c.z for c in cos_)
    mid = Vector((sum(c.x for c in cos_) / len(cos_), sum(c.y for c in cos_) / len(cos_), low))
    for v in ob.data.vertices:
        v.co = Matrix.Translation(-mid) @ lying @ v.co
    settle(ob)
    finish(ob, "SM_TinWoodmanWrecked", Matrix.Identity(4), sharp_angle=40.0)
    return [ob]


PARTS = {
    "SM_ScarecrowEmptyHung": (scarecrow_hung, "T_Scarecrow_BaseColor.jpg", "Scarecrow"),
    "SM_ScarecrowEmptyGround": (scarecrow_ground, "T_Scarecrow_BaseColor.jpg", "Scarecrow"),
    "SM_TinWoodmanWrecked": (tin_wrecked, "T_TinWoodman_BaseColor.jpg", "TinWoodman"),
}


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    _, tex, who = PARTS[part]
    ob = obs[0]
    m = ob.data.materials[0]
    m.use_nodes = True
    tree = m.node_tree
    b = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
    t = tree.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(CHARS + who + "/" + tex, check_existing=True)
    tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    tin = who == "TinWoodman"
    b.inputs["Metallic"].default_value = 0.55 if tin else 0.0
    b.inputs["Roughness"].default_value = 0.45 if tin else 0.6
    if "Hung" in part and os.path.exists(TREE_FBX):
        bpy.ops.import_scene.fbx(filepath=TREE_FBX)
        for o in bpy.context.selected_objects:
            o.location = Vector(o.location) + Vector((1.275, 0.03, -3.602))
        bpy.context.view_layer.update()
    pts = [ob.matrix_world @ v.co for v in ob.data.vertices]
    lo = Vector((min(p[i] for p in pts) for i in range(3)))
    hi = Vector((max(p[i] for p in pts) for i in range(3)))
    centre, size = (lo + hi) / 2, (hi - lo).length
    print(part, "size", [round(hi[i] - lo[i], 3) for i in range(3)], "low", round(lo.z, 3), "high", round(hi.z, 3))
    if "Hung" not in part:
        bpy.ops.mesh.primitive_plane_add(size=max(size * 6, 8), location=(centre.x, centre.y, 0.0))
        g = bpy.context.object
        gm = bpy.data.materials.new("Ground")
        gm.use_nodes = True
        next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.66, 0.5, 0.26, 1)
        g.data.materials.append(gm)
    B.sky_world(top=(0.42, 0.6, 0.95), horizon=(0.95, 0.85, 0.65), strength=1.0)
    B.sun(azimuth_deg=215, elevation_deg=48, energy=3.5)
    under = "Hung" in part
    for tag, way, far in (("a", Vector((0.5, -1.0, 0.35)), 1.45), ("b", Vector((-1.0, 0.3, 0.3)), 1.45), ("c", Vector((0.2, 1.0, 0.45)), 1.45), ("d", Vector((0.5, -1.0, -1.1)) if under else Vector((-0.3, -0.5, 1.0)), 1.45 if under else 0.8)):
        B.camera(tuple(centre + way.normalized() * size * far), tuple(centre), 50.0)
        B.render(f"{folder}/{part}_{tag}.png", 620, 620, 24)


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    path = os.path.join(out, part + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    print(part, "tris", sum(len(p.vertices) - 2 for p in obs[0].data.polygons), round(os.path.getsize(path) / 1048576, 2), "MB", "material", obs[0].data.materials[0].name)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    for part, (fn, _, _) in PARTS.items():
        if only and part not in only:
            continue
        obs = fn()
        if "--out" in args:
            export(obs, args[args.index("--out") + 1], part)
        if "--sheet" in args:
            shoot(obs, args[args.index("--sheet") + 1], part)
