"""Checks a bare-head Dorothy FBX against the one it was made from: the same bone names and rest matrices, her own vertices with the
same weights, the hair at most four bones a vertex; then renders it at rest and with her head turned.
blender -b --factory-startup --python verify_barehead.py -- <original fbx> <new fbx> <body tex> <hair tex> <out>"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector, kdtree

orig_fbx, new_fbx, body_tex, hair_tex, out = sys.argv[sys.argv.index("--") + 1:][:5]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def load(fbx, tag):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == "ARMATURE")
    meshes = [o for o in new if o.type == "MESH"]
    body = max(meshes, key=lambda o: len(o.data.vertices))
    arm.name, body.name = tag + "_arm", tag
    return arm, body, meshes


oa, ob, om = load(orig_fbx, "Orig")
na, nb, nm = load(new_fbx, "New")
print("meshes in the new file", [(m.name, len(m.data.vertices)) for m in nm], "materials", [m.name for m in nb.data.materials])
on, nn = {b.name for b in oa.data.bones}, {b.name for b in na.data.bones}
print("bones", len(on), len(nn), "same names", on == nn)
worst = 0.0
for b in oa.data.bones:
    d = np.abs(np.array(b.matrix_local) - np.array(na.data.bones[b.name].matrix_local)).max()
    worst = max(worst, float(d))
print("largest rest-matrix difference", worst)
print("armature objects equal", np.abs(np.array(oa.matrix_world) - np.array(na.matrix_world)).max() < 1e-6)

# Her own vertices: those of slot-0 faces.
ow, nw = ob.matrix_world, nb.matrix_world
kd = kdtree.KDTree(len(ob.data.vertices))
for v in ob.data.vertices:
    kd.insert(ow @ v.co, v.index)
kd.balance()
ogn = {g.index: g.name for g in ob.vertex_groups}
ngn = {g.index: g.name for g in nb.vertex_groups}
own = set()
hair = set()
for p in nb.data.polygons:
    (hair if p.material_index == 1 else own).update(p.vertices)
far, wdiff, checked = 0, 0.0, 0
for i in own:
    v = nb.data.vertices[i]
    co, j, d = kd.find(nw @ v.co)
    if d > 1e-5:
        far += 1
        continue
    a = {ogn[g.group]: g.weight for g in ob.data.vertices[j].groups if g.weight > 1e-6}
    b = {ngn[g.group]: g.weight for g in v.groups if g.weight > 1e-6}
    for k in set(a) | set(b):
        wdiff = max(wdiff, abs(a.get(k, 0) - b.get(k, 0)))
    checked += 1
print("her own vertices", len(own), "checked", checked, "not found in the original", far, "largest weight difference", round(wdiff, 6))
inf = [sum(1 for g in nb.data.vertices[i].groups if g.weight > 1e-6) for i in hair]
tops = {}
for i in hair:
    g = max(nb.data.vertices[i].groups, key=lambda g: g.weight)
    tops[ngn[g.group]] = tops.get(ngn[g.group], 0) + 1
print("hair vertices", len(hair), "most bones", max(inf), "unweighted", sum(1 for n in inf if n == 0), "main bone", tops)

# Renders: rest, and her head turned.
for o in list(bpy.data.objects):
    if o.name.startswith("Orig") or (o.type == "MESH" and o not in (nb,)):
        bpy.data.objects.remove(o)


def tex_mat(m, path):
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(path)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.8


tex_mat(nb.data.materials[0], body_tex)
tex_mat(nb.data.materials[1], hair_tex)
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
cam.data.clip_start = 0.01
bpy.context.view_layer.update()
head = na.matrix_world @ na.pose.bones["mixamorig:Head"].head


def shoot(tag, c, dist, lens, views):
    cam.data.lens = lens
    for name, ang, up in views:
        an = math.radians(ang)
        eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * dist
        cam.location = eye
        cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(out, f"{tag}_{name}.png")
        bpy.ops.render.render(write_still=True)


shoot("full", Vector((head.x, head.y, 0.75)), 3.2, 50, (("front", 0, 0.15), ("q", 40, 0.2), ("back", 180, 0.15)))
pb = na.pose.bones["mixamorig:Head"]
pb.rotation_mode = "XYZ"
pb.rotation_euler = (math.radians(-20), math.radians(35), math.radians(10))
nk = na.pose.bones["mixamorig:Neck"]
nk.rotation_mode = "XYZ"
nk.rotation_euler = (math.radians(10), math.radians(-15), 0)
bpy.context.view_layer.update()
shoot("turned", Vector((head.x, head.y, head.z + 0.08)), 1.1, 85, (("front", 0, 0.1), ("side", 90, 0.1), ("bq", 140, 0.3)))
print("done")
