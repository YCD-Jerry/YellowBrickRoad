"""Tries the Kansas Dorothy's hair on the Oz Dorothy: the Oz head with its bonnet gone, the Kansas head fitted onto it by the faces
(similarity ICP over the skin in front), and the Kansas hair cap (hair-coloured faces grown from the crown, down to `low` above her
head bone) rendered together from four sides.
blender -b --factory-startup --python graft_try.py -- <oz fbx> <oz tex> <kansas fbx> <kansas tex> <bonnet faces .npy> <out> [low]"""
import colorsys
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, kdtree

a = sys.argv[sys.argv.index("--") + 1:]
oz_fbx, oz_tex, ks_fbx, ks_tex, bonnet_npy, out = a[:6]
low = float(a[6]) if len(a) > 6 else 0.06
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def load(fbx, tag):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == "ARMATURE")
    body = max((o for o in new if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    arm.name, body.name = tag + "_arm", tag
    return arm, body


def pixels(path):
    img = bpy.data.images.load(path)
    W, H = img.size
    return img, np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)


def face_colours(bm, px):
    H, W = px.shape[:2]
    uvl = bm.loops.layers.uv.active
    out = {}
    for f in bm.faces:
        uvs = [l[uvl].uv for l in f.loops]
        mid = sum(uvs, Vector((0.0, 0.0))) / len(uvs)
        s = []
        for u in [mid] + [mid.lerp(x, 0.6) for x in uvs]:
            s.append(px[min(H - 1, max(0, int(u[1] * H))), min(W - 1, max(0, int(u[0] * W))), :3])
        out[f.index] = np.mean(s, axis=0)
    return out


def hsv(c):
    h, s, v = colorsys.rgb_to_hsv(*[float(x) for x in c])
    return h * 360, s, v


def is_skin(c):
    h, s, v = hsv(c)
    return 8 <= h <= 35 and 0.15 <= s <= 0.5 and v >= 0.62


def is_hair(c):
    h, s, v = hsv(c)
    return (h <= 32 or h >= 350) and s >= 0.42 and 0.12 <= v <= 0.75


oz_arm, oz = load(oz_fbx, "Oz")
ks_arm, ks = load(ks_fbx, "Kansas")
bpy.context.view_layer.update()
oz_img, oz_px = pixels(oz_tex)
ks_img, ks_px = pixels(ks_tex)
oz_head = oz_arm.matrix_world @ oz_arm.pose.bones["mixamorig:Head"].head
ks_head = ks_arm.matrix_world @ ks_arm.pose.bones["mixamorig:Head"].head

# The Oz head without the bonnet.
bm = bmesh.new()
bm.from_mesh(oz.data)
bm.faces.ensure_lookup_table()
bon = set(int(i) for i in np.load(bonnet_npy))
bmesh.ops.delete(bm, geom=[bm.faces[i] for i in bon], context="FACES")
bm.to_mesh(oz.data)
bm.faces.ensure_lookup_table()
oz_cols = face_colours(bm, oz_px)
omw = oz.matrix_world


def face_points(bm, cols, mw, head, test):
    pts = []
    for f in bm.faces:
        c = mw @ f.calc_center_median()
        # The face proper: in front of the head bone, between chin and brow, skin-coloured.
        if head.z + 0.03 < c.z < head.z + 0.17 and c.y < head.y - 0.02 and abs(c.x - head.x) < 0.075 and test(cols[f.index]):
            pts.append(c)
    return pts


oz_face = face_points(bm, oz_cols, omw, oz_head, is_skin)
bm.free()
kb = bmesh.new()
kb.from_mesh(ks.data)
kb.faces.ensure_lookup_table()
ks_cols = face_colours(kb, ks_px)
kmw = ks.matrix_world
ks_face = face_points(kb, ks_cols, kmw, ks_head, is_skin)
print("face points oz", len(oz_face), "kansas", len(ks_face))

# Similarity ICP: Kansas face onto Oz face.
tree = kdtree.KDTree(len(oz_face))
for i, p in enumerate(oz_face):
    tree.insert(p, i)
tree.balance()
src = np.array([list(p) for p in ks_face])
T = np.eye(4)
T[:3, 3] = np.array(list(oz_head - ks_head))
for it in range(40):
    cur = (np.c_[src, np.ones(len(src))] @ T.T)[:, :3]
    dst = np.array([list(tree.find(Vector(p))[0]) for p in cur])
    d = np.linalg.norm(cur - dst, axis=1)
    keep = d < np.percentile(d, 85)
    A, Bp = cur[keep], dst[keep]
    ma, mb = A.mean(0), Bp.mean(0)
    Aa, Bb = A - ma, Bp - mb
    U, S, Vt = np.linalg.svd(Bb.T @ Aa)
    D = np.eye(3)
    D[2, 2] = np.sign(np.linalg.det(U @ Vt))
    R = U @ D @ Vt
    s = (S * np.diag(D)).sum() / (Aa ** 2).sum()
    step = np.eye(4)
    step[:3, :3] = s * R
    step[:3, 3] = mb - s * R @ ma
    T = step @ T
    if it % 10 == 9 or it == 0:
        print("icp", it, "mean err mm", round(float(d[keep].mean()) * 1000, 2), "scale", round(float(np.cbrt(np.linalg.det(T[:3, :3]))), 4))
np.save(os.path.join(out, "kansas_to_oz.npy"), T)

# The Kansas hair cap: hair faces grown from the crown, above head.z + low.
top = max(kb.faces, key=lambda f: (kmw @ f.calc_center_median()).z)
cap = {top.index}
todo = [top]
cz = {f.index: (kmw @ f.calc_center_median()).z for f in kb.faces}
while todo:
    f = todo.pop()
    for e in f.edges:
        for g in e.link_faces:
            if g.index not in cap and cz[g.index] > ks_head.z + low and is_hair(ks_cols[g.index]):
                cap.add(g.index)
                todo.append(g)
print("cap faces", len(cap))
np.save(os.path.join(out, "cap_faces.npy"), np.array(sorted(cap)))
bmesh.ops.delete(kb, geom=[f for f in kb.faces if f.index not in cap], context="FACES")
kb.to_mesh(ks.data)
kb.free()
ks.data.transform(kmw)
ks.parent = None
ks.modifiers.clear()
ks.matrix_world = Matrix(T.tolist())
bpy.context.view_layer.update()
print("cap bounds z", round(min((ks.matrix_world @ v.co).z for v in ks.data.vertices), 3), round(max((ks.matrix_world @ v.co).z for v in ks.data.vertices), 3))


def textured(ob, img):
    for m in ob.data.materials:
        m.use_nodes = True
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = img
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = 0.8


textured(oz, oz_img)
textured(ks, ks_img)
for o in list(bpy.data.objects):
    if o.type == "MESH" and o not in (oz, ks):
        bpy.data.objects.remove(o)
ks_arm.hide_render = True
w = bpy.data.worlds.new("W")
bpy.context.scene.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.8, 0.8, 0.82, 1)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
bpy.context.scene.collection.objects.link(sun)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 24
sc.render.resolution_x = sc.render.resolution_y = 640
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.01
c = Vector((oz_head.x, oz_head.y, oz_head.z + 0.1))
for name, ang, up in (("front", 0, 0.1), ("side", 90, 0.1), ("back", 180, 0.1), ("q", 35, 0.25)):
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 1.0
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"graft_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
