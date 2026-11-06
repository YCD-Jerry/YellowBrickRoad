"""Fits SM_GoldenCap on the bare-head Dorothy: for each tilt back, the cap comes down her head's up axis until its rim rests on the
hair (the lowest the cap can sit with no hair poking out through it), then the tilt with the rim closest all round. Prints the cap's
pose in her model space (Blender and Unity) and renders four sides.
blender -b --factory-startup --python fit_cap.py -- <dorothy fbx> <body tex> <hair tex> <cap fbx> <out> [pitch...]"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

a = sys.argv[sys.argv.index("--") + 1:]
dor_fbx, body_tex, hair_tex, cap_fbx, out = a[:5]
pitches = [float(x) for x in a[5:]] or [0, -6, -12]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=dor_fbx)
dnew = [o for o in bpy.data.objects if o not in before]
arm = next(o for o in dnew if o.type == "ARMATURE")
body = max((o for o in dnew if o.type == "MESH"), key=lambda o: len(o.data.vertices))
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=cap_fbx)
cap_objs = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
bpy.context.view_layer.update()
print("cap objects", [(o.name, len(o.data.vertices), o.parent.name if o.parent else None) for o in cap_objs])
cap_root = next((o for o in bpy.data.objects if o not in dnew and o.parent is None), cap_objs[0])
print("cap root", cap_root.name, cap_root.type, "matrix", [list(map(lambda x: round(x, 4), r)) for r in cap_root.matrix_world])

# The cap as imported: kit coordinates (Z up, front -y), its origin where its FBX root is. A mount pose M moves it as M @ p.
cap_pts = []
for o in cap_objs:
    cap_pts += [o.matrix_world @ v.co for v in o.data.vertices]
P = np.array([list(p) for p in cap_pts])
print("cap as imported: min", np.round(P.min(0), 4), "max", np.round(P.max(0), 4))

head = arm.matrix_world @ arm.pose.bones["mixamorig:Head"].head
mw = body.matrix_world
hair_faces = [p for p in body.data.polygons if p.material_index == 1]
own_faces = [p for p in body.data.polygons if p.material_index == 0]
verts = [mw @ v.co for v in body.data.vertices]
head_bvh = BVHTree.FromPolygons(verts, [list(p.vertices) for p in body.data.polygons if (verts[p.vertices[0]] - head).length < 0.3])
hair_v = sorted({i for p in hair_faces for i in p.vertices})
top_z = max(verts[i].z for i in hair_v)
print("head bone", tuple(round(c, 4) for c in head), "top of the hair", round(top_z, 4))

# The cap's shell for the inside test: its faces in the cap root frame, posed per trial.
cap_faces, cap_vco = [], []
off = 0
for o in cap_objs:
    cap_vco += [o.matrix_world @ v.co for v in o.data.vertices]
    cap_faces += [[i + off for i in p.vertices] for p in o.data.polygons]
    off += len(o.data.vertices)
lo_cap = min(p.z for p in cap_vco)
rim = [p for p in cap_vco if p.z < lo_cap + 0.006]
rx, ry = max(abs(p.x) for p in rim), max(abs(p.y) for p in rim)
print("cap rim points", len(rim), "band half-width", round(rx, 4), "half-depth", round(ry, 4), "cap height", round(max(p.z for p in cap_vco) - lo_cap, 4))
near_v = [i for i, v in enumerate(verts) if (v - head).length < 0.25 and v.z > head.z + 0.05]
brow_z = head.z + 0.10
front_rim = min(rim, key=lambda p: p.y)


def pose(s, pitch, z, y):
    return Matrix.Translation((head.x, head.y + y, z)) @ Matrix.Rotation(math.radians(pitch), 4, "X") @ Matrix.Scale(s, 4)


def pokes(M):
    Minv = M.inverted()
    shell = BVHTree.FromPolygons([M @ p for p in cap_vco], cap_faces)
    up = (M.to_3x3() @ Vector((0, 0, 1))).normalized()
    n = 0
    for i in near_v:
        v = verts[i]
        loc = Minv @ v
        if loc.z < lo_cap + 0.003 or (loc.x / rx) ** 2 + (loc.y / ry) ** 2 > 1:
            continue
        if shell.ray_cast(v + up * 0.0005, up, 0.3)[0] is None:
            n += 1
    return n


POKE = int(os.environ.get("POKE", "0"))


def trial(s, pitch, y):
    lo, hi = head.z, top_z + 0.05
    for _ in range(13):
        mid = (lo + hi) / 2
        if pokes(pose(s, pitch, mid, y)) > POKE:
            lo = mid
        else:
            hi = mid
    M = pose(s, pitch, hi, y)
    R = M.to_3x3().normalized()
    gaps = [head_bvh.find_nearest(M @ p)[3] for p in rim]
    return hi, float(np.median(gaps)), float(np.percentile(gaps, 90)), (M @ front_rim).z - brow_z


results = []
for s in ([float(x) for x in os.environ["SCALES"].split(",")] if os.environ.get("SCALES") else np.arange(0.44, 0.73, 0.02)):
    for pitch in pitches:
        for y in (-0.01, 0.0, 0.01):
            z, g50, g90, fr = trial(float(s), pitch, y)
            pen = 0.0 if os.environ.get("NO_BROW") or 0.012 <= fr <= 0.05 else 0.05
            results.append((g50 + 0.5 * g90 + pen, float(s), pitch, y, z, g50, g90, fr))
results.sort()
for r in results[:12]:
    print("score %.4f scale %.2f pitch %d y %.2f z %.4f rim gap median %.1f mm 90%% %.1f mm front rim %.1f mm over the brow" % (r[0], r[1], r[2], r[3], r[4], r[5] * 1000, r[6] * 1000, r[7] * 1000))
_, s, pitch, y, z = results[0][:5]
M = pose(s, pitch, z, y)
for o in [o for o in bpy.data.objects if o not in dnew and o.parent is None]:
    o.matrix_world = M @ o.matrix_world
bpy.context.view_layer.update()
T = M.to_translation()
print("cap origin in her model space (Blender, Z up, she faces -y):", tuple(round(c, 4) for c in T), "turned", pitch, "deg about x, scale", round(s, 3))
print("UNITY model space (her root, +z forward): localPosition", (round(-T.x, 4), round(T.z, 4), round(-T.y, 4)),
      "localEulerAngles", (pitch, 0, 0), "localScale", round(s, 3))
print("cap lowest point", round(min((M @ p).z for p in cap_vco), 4), "cap top", round(max((M @ p).z for p in cap_vco), 4))


def tex_mat(m, path):
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(path)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.8


tex_mat(body.data.materials[0], body_tex)
tex_mat(body.data.materials[1], hair_tex)
for o in list(bpy.data.objects):
    if o.type == "MESH" and o is not body and o not in cap_objs:
        bpy.data.objects.remove(o)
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
c = Vector((head.x, head.y, head.z + 0.12))
for name, ang, up in (("front", 0, 0.1), ("side", 90, 0.1), ("q", 35, 0.3), ("back", 180, 0.15)):
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 1.2
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"cap_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
